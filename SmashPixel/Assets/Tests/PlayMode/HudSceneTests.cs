#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace SmashPixel.Tests
{
    public sealed class HudSceneTests
    {
        [UnityTest] public IEnumerator CounterDigitsUseNeutralMasksAndOneSharedDamagePalette()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(.2f);
            var hud = Object.FindFirstObjectByType<CombatHud>(); Assert.IsNotNull(hud);
            var masks = new RenderTexture[10]; RenderTexture previous = RenderTexture.active;
            try
            {
                for (int digit = 0; digit < 10; digit++)
                {
                    var texture = hud.CounterMask(digit) as RenderTexture; masks[digit] = texture;
                    Assert.IsNotNull(texture); Assert.IsTrue(texture.IsCreated()); Assert.AreSame(texture, hud.CounterMask(digit));
                    Assert.AreSame(previous, RenderTexture.active, "Preparing the HUD must not change the active render target.");
                    RenderTexture.active = texture;
                    var sample = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
                    sample.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0); sample.Apply();
                    int white = 0, transparent = 0, outline = 0;
                    foreach (var pixel in sample.GetPixels32())
                    {
                        if (pixel.a < 10) { transparent++; continue; }
                        Assert.LessOrEqual(Mathf.Abs(pixel.r - pixel.g), 1, "Digit " + digit + " retained a baked fill color.");
                        Assert.LessOrEqual(Mathf.Abs(pixel.r - pixel.b), 1);
                        if (pixel.r > 245 && pixel.a > 245) white++;
                        if (pixel.r < 50 && pixel.a > 245) outline++;
                    }
                    Assert.Greater(white, 500, "Keep the original glyph's white fill.");
                    Assert.Greater(outline, 100, "Keep the dark outline."); Assert.Greater(transparent, 100);
                    Object.Destroy(sample); RenderTexture.active = previous;
                }
            }
            finally { RenderTexture.active = previous; }
            Assert.AreEqual(Color.white, CombatHud.DamageTint(0));
            float green = 1;
            foreach (float damage in new[] { 0, 10, 30, 50, 70, 100, 120, 180, 999 })
            {
                Color tint = CombatHud.DamageTint(damage); Assert.AreEqual(1, tint.a);
                Assert.LessOrEqual(tint.g, green); green = tint.g;
            }
            Assert.AreEqual(CombatHud.DamageTint(120), CombatHud.DamageTint(999));
            Object.Destroy(hud); yield return null;
            foreach (var mask in masks) Assert.IsTrue(mask == null, "Release cached GPU masks with the HUD.");
        }
        private static IEnumerator LoadCrouchBattle()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            Object.FindFirstObjectByType<AIMatchModes>().Select(OpponentMode.Local, false);
            foreach (var combat in Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None))
            {
                combat.ExternalControl = true; combat.GetComponent<KeyboardFighterInput>().enabled = false;
                combat.GetComponent<FighterDefense>().ExternalControl = true;
                combat.ResetCombat(); combat.GetComponent<FighterMotor>().SetInputSource(null);
            }
        }
        [UnityTest] public IEnumerator CrouchHurtboxesKeepFeetFixedAndDuckHighArrowsButNotLowArrows()
        {
            yield return LoadCrouchBattle();
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            float floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
            var arrowArt = fighters.Single(f => f.CharacterIndex == 1).LinkSkills.Library.Frames("bombarrow");
            foreach (var victim in fighters)
            {
                var shooter = fighters.Single(f => f != victim);
                var motor = victim.GetComponent<FighterMotor>(); var body = victim.GetComponent<Rigidbody2D>();
                var capsule = victim.GetComponent<CapsuleCollider2D>();
                Vector2 standingSize = capsule.size, standingOffset = capsule.offset;
                var input = victim.gameObject.AddComponent<TestFighterInput>(); motor.SetInputSource(input);
                foreach (int side in new[] { 1, -1 })
                {
                    victim.ResetCombat(); shooter.ResetCombat(); body.position = new Vector2(0, floor + .02f); body.linearVelocity = Vector2.zero;
                    shooter.GetComponent<Rigidbody2D>().position = new Vector2(side * 4, floor + .02f);
                    input.Next = default; yield return new WaitForSeconds(.12f);
                    float feet = capsule.bounds.min.y;
                    input.Next = new FighterCommand(0, false, false, true);
                    yield return new WaitForSeconds(.12f);
                    Assert.IsTrue(motor.Crouching); Assert.IsTrue(motor.Grounded);
                    Assert.Less(capsule.size.y, standingSize.y * .65f); Assert.AreEqual(standingSize.x, capsule.size.x);
                    Assert.AreEqual(feet, capsule.bounds.min.y, .025f, "Crouching must keep the feet on the floor.");
                    var high = new GameObject("High arrow over crouch").AddComponent<FighterProjectile>();
                    high.ConfigureArrow(shooter, arrowArt, null, -side, 1);
                    high.transform.position = new Vector2(side * .9f, floor + .78f);
                    yield return new WaitForSeconds(.18f);
                    Assert.AreEqual(0, victim.Damage, victim.CharacterName + " should duck the high arrow.");
                    Assert.IsTrue(high != null); Assert.Less(high.transform.position.x * side, 0); high.Retire();
                    input.Next = default; yield return new WaitForFixedUpdate();
                    Assert.AreEqual(standingSize, capsule.size); Assert.AreEqual(standingOffset, capsule.offset);
                    var standing = new GameObject("Same high arrow against standing fighter").AddComponent<FighterProjectile>();
                    standing.ConfigureArrow(shooter, arrowArt, null, -side, 1);
                    standing.transform.position = new Vector2(side * .9f, floor + .78f);
                    yield return new WaitForSeconds(.18f);
                    Assert.AreEqual(16, victim.Damage, "The same arrow must hit a standing fighter.");
                    victim.ResetCombat(); body.position = new Vector2(0, floor + .02f); body.linearVelocity = Vector2.zero;
                    input.Next = new FighterCommand(0, false, false, true); yield return new WaitForSeconds(.12f);
                    var low = new GameObject("Low arrow against crouch").AddComponent<FighterProjectile>();
                    low.ConfigureArrow(shooter, arrowArt, null, -side, 0);
                    low.transform.position = new Vector2(side * .9f, floor + .3f);
                    yield return new WaitForSeconds(.22f);
                    Assert.AreEqual(6, victim.Damage, victim.CharacterName + " must still be vulnerable to low arrows from side " + side);
                    Assert.IsFalse(motor.Crouching); Assert.AreEqual(standingSize, capsule.size);
                }
                input.Next = default; motor.SetInputSource(null); victim.ResetCombat(); Object.Destroy(input);
            }
        }
        [UnityTest] public IEnumerator CrouchHurtboxRestoresImmediatelyForJumpActionCaptureResetAndDisable()
        {
            yield return LoadCrouchBattle();
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            float floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
            foreach (var fighter in fighters)
            {
                var motor = fighter.GetComponent<FighterMotor>(); var body = fighter.GetComponent<Rigidbody2D>();
                var shape = fighter.GetComponent<CapsuleCollider2D>(); Vector2 size = shape.size, offset = shape.offset;
                var input = fighter.gameObject.AddComponent<TestFighterInput>(); motor.SetInputSource(input);
                foreach (string exit in new[] { "jump", "attack", "capture", "reset", "respawn", "disable" })
                {
                    fighter.ResetCombat(); body.position = new Vector2(0, floor + .02f); body.linearVelocity = Vector2.zero;
                    input.Next = new FighterCommand(0, false, false, true); yield return new WaitForSeconds(.12f);
                    Assert.IsTrue(motor.Crouching, exit);
                    switch (exit)
                    {
                        case "jump": input.Next = new FighterCommand(0, true, false, true); yield return new WaitForFixedUpdate(); break;
                        case "attack": Assert.IsTrue(fighter.TryAttack()); break;
                        case "capture": Assert.IsTrue(fighter.TryCapture(fighters.Single(f => f != fighter))); break;
                        case "reset": fighter.ResetCombat(); break;
                        case "respawn": motor.ResetToSpawn(); break;
                        case "disable": motor.enabled = false; break;
                    }
                    Assert.IsFalse(motor.Crouching, exit); Assert.AreEqual(size, shape.size, exit); Assert.AreEqual(offset, shape.offset, exit);
                    input.Next = default; motor.enabled = true; fighter.ResetCombat();
                }
                motor.SetInputSource(null); Object.Destroy(input);
            }
        }
        [UnityTest] public IEnumerator BothFightersHoldCrouchWithoutWalkingUntilDownIsReleased()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            Object.FindFirstObjectByType<AIMatchModes>().Select(OpponentMode.Local, false);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            foreach (var combat in fighters)
            {
                combat.ExternalControl = true; combat.GetComponent<KeyboardFighterInput>().enabled = false;
                combat.GetComponent<FighterDefense>().ExternalControl = true;
                combat.ResetCombat(); combat.GetComponent<FighterMotor>().SetInputSource(null);
            }
            foreach (var combat in fighters)
            {
                var motor = combat.GetComponent<FighterMotor>(); var body = combat.GetComponent<Rigidbody2D>();
                var input = combat.gameObject.AddComponent<TestFighterInput>(); motor.SetInputSource(input);
                yield return new WaitForFixedUpdate();
                foreach (int direction in new[] { 1, -1 })
                {
                    body.linearVelocity = new Vector2(direction * 4, 0);
                    input.Next = new FighterCommand(direction, false, false, true);
                    yield return new WaitForFixedUpdate(); yield return null;
                    Assert.IsTrue(motor.Crouching, combat.CharacterName);
                    float start = body.position.x;
                    yield return new WaitForSeconds(1.2f);
                    Assert.AreEqual(start, body.position.x, .025f, "Holding down must pin horizontal movement despite left/right input.");
                    Assert.AreEqual(0, body.linearVelocity.x, .01f); Assert.IsTrue(motor.Crouching);
                    var visual = combat.GetComponentInChildren<SpriteRenderer>();
                    Assert.AreSame(combat.CharacterIndex == 0 ? combat.MarioArt.Pose("c", 1) : combat.LinkSkills.Library.Pose("crouch", 1), visual.sprite);
                    input.Next = new FighterCommand(direction, false);
                    yield return new WaitForSeconds(.15f); Assert.IsFalse(motor.Crouching); Assert.Greater(body.linearVelocity.x * direction, .1f);
                    input.Next = new FighterCommand(direction, true, false, true);
                    yield return new WaitForFixedUpdate(); Assert.IsFalse(motor.Crouching); Assert.Greater(body.linearVelocity.y, 0);
                    input.Next = default; yield return new WaitForSeconds(1);
                }
                motor.SetInputSource(null); Object.Destroy(input);
            }
        }
        [UnityTest] public IEnumerator MarioUsesNativeSpritesForCombatMovementDefenseAndMenuSwaps()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(.3f);
            var menu = BattleMenu.Active; menu.OpenSelection(); menu.SelectMode(OpponentMode.Local);
            menu.SelectCharacter(0, 0); menu.SelectCharacter(1, 0); Assert.IsTrue(menu.StartBattle());
            yield return new WaitForSeconds(.7f);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None).OrderBy(f => f.PlayerIndex).ToArray();
            foreach (var mario in fighters)
            {
                mario.ExternalControl = true; mario.GetComponent<KeyboardFighterInput>().enabled = false;
                mario.GetComponent<FighterMotor>().SetInputSource(null); mario.GetComponent<FighterDefense>().ExternalControl = true;
                Assert.IsTrue(mario.GetComponents<Component>().All(c => c != null), "Mario must not have a stale script reference.");
                Assert.IsNotNull(mario.MarioArt); Assert.AreEqual(90, mario.MarioArt.clips.Length);
                Assert.AreEqual(855, mario.MarioArt.clips.SelectMany(c => c.frames).Distinct().Count());
                Assert.IsTrue(mario.MarioArt.clips.All(c => c.frames.All(p => p != null && p.pixelsPerUnit == 53)));
            }
            var attacker = fighters[0]; var body = attacker.GetComponent<Rigidbody2D>();
            var visual = attacker.GetComponentInChildren<SpriteRenderer>();
            float floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
            body.bodyType = RigidbodyType2D.Kinematic; body.linearVelocity = Vector2.zero; body.position = new Vector2(0, floor + .01f);
            fighters[1].GetComponent<Rigidbody2D>().position = new Vector2(5, floor + .01f);
            yield return new WaitForFixedUpdate(); yield return null;
            StringAssert.StartsWith("idle_", visual.sprite.name);
            Assert.IsTrue(attacker.TryAttack()); yield return new WaitForSeconds(.12f); StringAssert.StartsWith("a_", visual.sprite.name);
            yield return new WaitForSeconds(.35f);
            Assert.IsTrue(attacker.TryBeginStrongCharge(Vector2.zero)); yield return new WaitForSeconds(.15f);
            StringAssert.StartsWith("sf_", visual.sprite.name); Assert.IsTrue(attacker.ReleaseStrongCharge());
            yield return new WaitForSeconds(.8f);
            Assert.IsTrue(attacker.TrySpecialAttack()); yield return new WaitForSeconds(.14f); StringAssert.StartsWith("b_", visual.sprite.name);
            yield return new WaitForSeconds(.35f); attacker.ResetCombat();
            var defense = attacker.GetComponent<FighterDefense>(); Assert.IsTrue(defense.TryDodge(1));
            yield return new WaitForSeconds(.1f); StringAssert.StartsWith("dr_", visual.sprite.name);
            Assert.That(visual.transform.localRotation, Is.EqualTo(Quaternion.identity));
            var roll = attacker.MarioArt.Find("dr"); Assert.GreaterOrEqual(roll.crop.y, roll.frames[0].pivot.y);
            yield return new WaitForSeconds(.4f);
            body.position = new Vector2(0, floor + 3); body.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate(); Assert.IsTrue(attacker.TryAttack());
            yield return new WaitForSeconds(.15f); StringAssert.StartsWith("an_", visual.sprite.name); Assert.IsFalse(visual.flipX);
            menu.OpenSelection(); menu.SelectCharacter(0, 1); menu.SelectCharacter(1, 0); Assert.IsTrue(menu.StartBattle());
            yield return new WaitForSeconds(.7f);
            Assert.IsNull(fighters[0].MarioArt); Assert.IsNotNull(fighters[1].MarioArt);
            StringAssert.StartsWith("idle_", fighters[1].GetComponentInChildren<SpriteIdlePlayer>().StandingPose.name);
        }
        [UnityTest] public IEnumerator LinkBowReleasesNativeArrowAfterDrawingInBothDirections()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            foreach (var fighter in fighters)
            {
                fighter.ExternalControl = true;
                fighter.GetComponent<KeyboardFighterInput>().enabled = false;
                fighter.GetComponent<FighterMotor>().SetInputSource(null);
            }
            var link = fighters.Single(f => f.CharacterIndex == 1);
            var body = link.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero;
            body.position = new Vector2(0, 3);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(link.GetComponent<FighterMotor>().Grounded);
            var visual = link.GetComponentInChildren<SpriteRenderer>();
            foreach (int facing in new[] { 1, -1 })
            {
                visual.flipX = facing < 0;
                Assert.IsTrue(link.TrySpecialAttack());
                yield return new WaitForSeconds(.12f);
                StringAssert.StartsWith("bowair_", visual.sprite.name);
                Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
                yield return new WaitForSeconds(.17f);
                var shot = Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Single();
                Assert.AreSame(link, shot.Owner);
                Assert.AreEqual("Link Arrow", shot.name);
                Assert.AreEqual(facing * 4, shot.Velocity.x);
                var arrow = shot.GetComponent<SpriteRenderer>();
                StringAssert.StartsWith("Arrow_", arrow.sprite.name);
                Assert.AreEqual(facing < 0, arrow.flipX);
                // Every source arrow is anchored at flight height, not the fighter's feet.
                Assert.That(shot.transform.position.y, Is.InRange(body.position.y + .5f, body.position.y + .8f));
                yield return new WaitForSeconds(.2f);
                Assert.AreSame(shot, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Single());
                Assert.Less(shot.Velocity.y, 0, "A tapped arrow should already be falling.");
                link.ResetCombat();
                yield return null;
            }
        }

        [UnityTest] public IEnumerator LinkUsesTheNewKickFramesInTheArena()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var link = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None).Single(f => f.CharacterIndex == 1);
            StringAssert.StartsWith("Idle_", link.GetComponentInChildren<SpriteIdlePlayer>().StandingPose.name);
            Assert.AreEqual(53, link.GetComponentInChildren<SpriteIdlePlayer>().StandingPose.pixelsPerUnit);
            link.ExternalControl = true;
            link.GetComponent<KeyboardFighterInput>().enabled = false;
            link.GetComponent<FighterMotor>().SetInputSource(null);
            var body = link.GetComponent<Rigidbody2D>();
            body.position = new Vector2(0, 3);
            body.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(link.TryAttack());
            yield return new WaitForSeconds(.2f);
            Assert.IsTrue(link.AerialAttacking);
            StringAssert.StartsWith("Kick_", link.GetComponentInChildren<SpriteRenderer>().sprite.name);
            Assert.Greater(body.gravityScale, 0);
            Assert.Less(body.linearVelocity.y, 0);
            Assert.Less(body.position.y, 3);
        }

        [UnityTest]
        public IEnumerator FullJumpComboDoesNotCrossTheUpperBlastZone()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var mario = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .Single(f => f.PlayerIndex == 0);
            mario.ExternalControl = true;
            mario.GetComponent<KeyboardFighterInput>().enabled = false;
            var input = mario.gameObject.AddComponent<TestFighterInput>();
            var motor = mario.GetComponent<FighterMotor>();
            motor.SetInputSource(input);
            input.Next = new FighterCommand(0, true);
            yield return new WaitForSeconds(.35f);
            input.Next = new FighterCommand(0, true);
            yield return new WaitForSeconds(.35f);
            Assert.IsTrue(mario.TryRecovery());
            float highest = mario.transform.position.y;
            float until = Time.time + .9f;
            while (Time.time < until)
            {
                yield return new WaitForFixedUpdate();
                highest = Mathf.Max(highest, mario.transform.position.y);
            }
            Assert.Greater(highest, 6);
            Assert.AreEqual(3, Object.FindFirstObjectByType<RoundController>().Stocks(0));
        }

        [UnityTest]
        public IEnumerator ExpandedSceneHasTwoLiveCountersAndUpdatesDamage()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForSeconds(1);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .OrderBy(f => f.PlayerIndex).ToArray();
            Assert.AreEqual(2, fighters.Length);
            Assert.AreEqual(0, fighters[0].PlayerIndex);
            Assert.AreEqual(1, fighters[1].PlayerIndex);
            var hud = Object.FindObjectsByType<CombatHud>(FindObjectsSortMode.None);
            Assert.AreEqual(1, hud.Length);
            var settings = new UnityEditor.SerializedObject(hud[0]);
            var textures = settings.FindProperty("counters");
            Assert.AreEqual(16, textures.arraySize);
            for (int i = 0; i < 16; i++) Assert.IsNotNull(textures.GetArrayElementAtIndex(i).objectReferenceValue);
            Assert.IsNotNull(settings.FindProperty("mario").objectReferenceValue);
            Assert.IsNotNull(settings.FindProperty("link").objectReferenceValue);
            fighters[0].ReceiveHit(9, -1);
            fighters[1].ReceiveHit(7, 1);
            yield return null;
            Assert.AreEqual(9, fighters[0].Damage);
            Assert.AreEqual(7, fighters[1].Damage);
            System.IO.Directory.CreateDirectory("Artifacts/Unity");
            yield return new WaitForSeconds(0.5f);
            fighters[0].ResetCombat(); fighters[1].ResetCombat();
            Assert.AreEqual(0, fighters[0].Damage);
            Assert.AreEqual(0, fighters[1].Damage);
        }
    }
}
#endif
