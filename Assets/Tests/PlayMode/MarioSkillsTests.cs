#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace SmashPixel.Tests
{
    public sealed class MarioSkillsTests
    {
        private FighterCombat mario, target;
        private MarioSkillController skills;
        private Rigidbody2D body, other;
        private float floor, previousDelta;
        [UnitySetUp] public IEnumerator Setup()
        {
            previousDelta = Time.maximumDeltaTime; Time.maximumDeltaTime = .05f;
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            Object.FindFirstObjectByType<AIMatchModes>().Select(OpponentMode.Local, false);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            mario = fighters.Single(f => f.CharacterIndex == 0); target = fighters.Single(f => f.CharacterIndex == 1);
            foreach (var fighter in fighters)
            {
                fighter.ExternalControl = true; fighter.GetComponent<FighterDefense>().ExternalControl = true;
                fighter.GetComponent<KeyboardFighterInput>().enabled = false; fighter.GetComponent<FighterMotor>().SetInputSource(null); fighter.ResetCombat();
            }
            skills = mario.MarioSkills; body = mario.GetComponent<Rigidbody2D>(); other = target.GetComponent<Rigidbody2D>();
            floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
            body.bodyType = other.bodyType = RigidbodyType2D.Kinematic;
            Place(1); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
        }
        [TearDown] public void Cleanup() { Time.maximumDeltaTime = previousDelta; }
        private void Place(float x, float y = 0, int direction = 1)
        {
            mario.ResetCombat(); target.ResetCombat(); body.position = new Vector2(0, floor + .01f); other.position = new Vector2(x, floor + .01f + y);
            body.linearVelocity = other.linearVelocity = Vector2.zero;
            mario.GetComponentInChildren<SpriteRenderer>().flipX = direction < 0; Physics2D.SyncTransforms();
        }
        [UnityTest] public IEnumerator JabNeedsThreePressesAndKeepsDistinctNativePoses()
        {
            Place(.6f); yield return new WaitForFixedUpdate();
            Assert.IsTrue(mario.TryAttack()); Assert.AreEqual(1, skills.JabStep);
            yield return new WaitForSeconds(.38f); Assert.AreEqual(3, target.Damage);
            Assert.IsFalse(skills.Active, "Holding cannot generate additional jabs.");
            Assert.IsTrue(mario.TryAttack()); Assert.AreEqual(2, skills.JabStep);
            yield return new WaitForSeconds(.38f); Assert.AreEqual(5, target.Damage);
            Assert.IsTrue(mario.TryAttack()); Assert.AreEqual(3, skills.JabStep);
            Assert.IsFalse(mario.TryAttack());
            yield return new WaitForSeconds(.5f); Assert.AreEqual(10, target.Damage);
            Assert.AreEqual(9, skills.Library.Frames("jab1").Length); Assert.AreEqual(8, skills.Library.Frames("jab2").Length); Assert.AreEqual(15, skills.Library.Frames("jab3").Length);
            Assert.IsFalse(skills.Active);
        }
        [UnityTest] public IEnumerator DirectionalGroundAndSmashActionsHitOncePerWindowAndEnd()
        {
            foreach (var move in new[] { MarioMove.ForwardTilt, MarioMove.UpTilt, MarioMove.DownTilt, MarioMove.DashAttack, MarioMove.ForwardSmash, MarioMove.UpSmash, MarioMove.DownSmash, MarioMove.GetUpAttack })
            {
                Place(move == MarioMove.UpTilt || move == MarioMove.UpSmash ? .1f : .8f, move == MarioMove.UpTilt || move == MarioMove.UpSmash ? .6f : 0);
                yield return new WaitForFixedUpdate(); Assert.IsTrue(skills.TryMove(move), move.ToString()); Assert.IsFalse(skills.TryMove(move));
                yield return new WaitForSeconds(.8f); Assert.IsFalse(skills.Active); Assert.Greater(target.Damage, 0, move.ToString());
                float damage = target.Damage; yield return new WaitForSeconds(.1f); Assert.AreEqual(damage, target.Damage);
            }
        }
        [UnityTest] public IEnumerator AirVariantsHonorDirectionAndKeepGravity()
        {
            foreach (int direction in new[] { 1, -1 })
            foreach (var move in new[] { MarioMove.NeutralAir, MarioMove.ForwardAir, MarioMove.BackAir, MarioMove.UpAir, MarioMove.DownAir })
            {
                Place(move == MarioMove.BackAir ? -direction * .8f : move == MarioMove.UpAir || move == MarioMove.DownAir ? 0 : direction * .8f, 3, direction);
                body.position += Vector2.up * 3; if (move == MarioMove.UpAir) other.position += Vector2.up * .7f;
                if (move == MarioMove.DownAir) other.position += Vector2.down * .5f;
                yield return new WaitForFixedUpdate(); Assert.IsTrue(skills.TryMove(move));
                Assert.Greater(body.gravityScale, 0); yield return new WaitForSeconds(.6f);
                Assert.Greater(target.Damage, 0, move + " facing " + direction); Assert.IsFalse(skills.Active);
                Assert.AreEqual(direction < 0, mario.GetComponentInChildren<SpriteRenderer>().flipX);
            }
        }
        [UnityTest] public IEnumerator NativeFireballFallsBouncesAndKeepsOwnerCleanup()
        {
            foreach (int direction in new[] { 1, -1 })
            {
                Place(5, 0, direction); yield return new WaitForFixedUpdate();
                Assert.IsTrue(mario.TrySpecialAttack()); yield return new WaitForSeconds(.15f);
                var shot = Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Single();
                Assert.Less(shot.Velocity.y, 0); Assert.AreEqual(direction * 7, shot.Velocity.x);
                yield return new WaitForSeconds(.27f); Assert.IsTrue(shot != null); Assert.Greater(shot.Velocity.y, 0, "Fireball should bounce up from the floor.");
                mario.ResetCombat(); yield return null; Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
            }
        }
        [UnityTest] public IEnumerator CapeInterceptsTapAndChargedArrowsBeforeHurtboxHitsInBothDirections()
        {
            foreach (int direction in new[] { 1, -1 })
            foreach (float charge in new[] { 0f, 1f })
            {
                Place(direction * 2, 0, direction);
                yield return new WaitForSeconds(.7f);
                Assert.IsTrue(skills.TryMove(MarioMove.Cape));
                yield return new WaitForSeconds(.14f);
                var arrow = new GameObject("Close incoming Link arrow").AddComponent<FighterProjectile>();
                arrow.ConfigureArrow(target, target.LinkSkills.Library.Frames("bombarrow"), null, -direction, charge);
                arrow.transform.position = new Vector2(direction * .35f, floor + .6f);
                yield return new WaitForFixedUpdate(); yield return null;
                Assert.AreEqual(0, mario.Damage, "Cape must intercept before the arrow cancels it through hurtbox collision.");
                Assert.IsTrue(arrow != null); Assert.AreSame(mario, arrow.Owner);
                Assert.Greater(arrow.Velocity.x * direction, 0);
                yield return new WaitForSeconds(.6f);
                Assert.AreEqual(Mathf.Lerp(6, 16, charge) * 1.2f, target.Damage, .01f);
                Assert.AreEqual(0, mario.Damage);
            }
            Place(4); yield return new WaitForSeconds(.7f);
            Assert.IsTrue(skills.TryMove(MarioMove.Cape)); yield return new WaitForSeconds(.4f);
            var late = new GameObject("Arrow after Cape window").AddComponent<FighterProjectile>();
            late.ConfigureArrow(target, target.LinkSkills.Library.Frames("bombarrow"), null, -1, 0);
            late.transform.position = new Vector2(.35f, floor + .6f);
            yield return new WaitForSeconds(.08f);
            Assert.AreEqual(6, mario.Damage, "Cape recovery must remain vulnerable.");
        }
        [UnityTest] public IEnumerator CapeReflectsArrowAndBombOnceAndReversesFoe()
        {
            Place(.8f); yield return new WaitForFixedUpdate();
            var projectile = new GameObject("Test Arrow").AddComponent<FighterProjectile>();
            projectile.ConfigureArrow(target, target.LinkSkills.Library.Frames("bombarrow"), null, -1, 0);
            projectile.transform.position = new Vector2(1.6f, floor + .65f);
            var bomb = LinkWeapon.Spawn(target, LinkWeaponKind.Bomb, new Vector2(1.5f, floor + .5f), -1, target.LinkSkills.Library);
            Assert.IsTrue(skills.TryMove(MarioMove.Cape)); yield return new WaitForSeconds(.2f);
            Assert.AreSame(mario, projectile.Owner); Assert.Greater(projectile.Velocity.x, 0);
            Assert.AreSame(mario, bomb.Owner); Assert.IsTrue(target.ControlsReversed); Assert.AreEqual(15.2f, target.Damage, .01f, "Cape 8% plus the reflected tap arrow 7.2%.");
            float fuse = bomb.RemainingFuse; yield return new WaitForSeconds(.08f); Assert.Less(bomb.RemainingFuse, fuse);
            Assert.AreEqual(15.2f, target.Damage, .01f, "Cape 8% plus the reflected tap arrow 7.2%."); mario.ResetCombat(); yield return null;
            Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Count());
            Assert.AreEqual(0, Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Count());
        }
        [UnityTest] public IEnumerator GrabPummelThrowsAndInterruptsReleaseGravity()
        {
            foreach (var aim in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                Place(.6f); yield return new WaitForFixedUpdate(); Assert.IsTrue(skills.TryGrab()); yield return new WaitForSeconds(.15f);
                Assert.IsTrue(skills.Holding); Assert.IsTrue(target.Captured); Assert.AreEqual(0, other.gravityScale);
                Assert.IsTrue(skills.TryPummel()); yield return new WaitForSeconds(.3f); Assert.AreEqual(1, target.Damage);
                Assert.IsTrue(skills.TryThrow(aim)); yield return new WaitForSeconds(.7f);
                Assert.IsFalse(target.Captured); Assert.Greater(other.gravityScale, 0);
                Assert.AreEqual(aim == Vector2.left ? 13 : aim == Vector2.up ? 9 : 10, target.Damage);
            }
            Place(.6f); yield return new WaitForFixedUpdate(); Assert.IsTrue(skills.TryGrab()); yield return new WaitForSeconds(.15f);
            Assert.IsTrue(mario.ReceiveHit(1, -1)); Assert.IsFalse(target.Captured); Assert.Greater(other.gravityScale, 0); Assert.IsFalse(skills.Active);
        }
        [UnityTest] public IEnumerator StarSpinIsFiniteMultiHitAndFinalRequiresMeterThenCleansUp()
        {
            Place(.6f); yield return new WaitForFixedUpdate();
            Assert.IsFalse(skills.TryMove(MarioMove.Final)); Assert.IsTrue(skills.TryMove(MarioMove.StarSpin));
            yield return new WaitForSeconds(.25f);
            Assert.IsTrue(skills.SpinHolding); Assert.IsTrue(target.Captured);
            Assert.AreEqual(0, target.Damage, "Damage resolves on the finishing throw.");
            yield return new WaitForSeconds(.7f);
            Assert.AreEqual(16, target.Damage); Assert.IsFalse(skills.Active);
            Assert.IsFalse(target.Captured); Assert.Greater(other.linearVelocity.x, 5);
            Assert.IsFalse(skills.TryMove(MarioMove.StarSpin));
            mario.ResetCombat(); target.ResetCombat(); other.position = new Vector2(2, floor + .01f); other.linearVelocity = Vector2.zero;
            skills.AwardFinal(100); Assert.IsTrue(skills.TryMove(MarioMove.Final)); Assert.AreEqual(0, skills.FinalMeter);
            yield return new WaitForSeconds(.7f); Assert.Greater(target.Damage, 0); Assert.AreEqual(1, Object.FindObjectsByType<MarioFinalWave>(FindObjectsSortMode.None).Length);
            mario.ResetCombat(); yield return null; Assert.AreEqual(0, Object.FindObjectsByType<MarioFinalWave>(FindObjectsSortMode.None).Length); Assert.Greater(body.gravityScale, 0);
        }
        [UnityTest] public IEnumerator DynamicLedgeOptionsClearBothWallsAndDoNotRecatchAfterDrop()
        {
            body.bodyType = RigidbodyType2D.Dynamic;
            var wall = GameObject.Find("StageCollision").GetComponent<Collider2D>();
            foreach (int toward in new[] { 1, -1 })
            foreach (var option in new[] { MarioMove.LedgeClimb, MarioMove.LedgeRoll, MarioMove.LedgeAttack })
            {
                Place(4); yield return new WaitForSeconds(.55f);
                float edge = toward > 0 ? wall.bounds.min.x : wall.bounds.max.x;
                body.position = new Vector2(edge - toward * .4f, floor - .5f); body.linearVelocity = Vector2.down;
                yield return new WaitForSeconds(.08f);
                Assert.AreEqual(MarioMove.LedgeHang, skills.Current);
                Assert.IsTrue(skills.TryMove(option, true));
                for (int i = 0; i < 23; i++)
                {
                    yield return new WaitForFixedUpdate();
                    Assert.GreaterOrEqual(Physics2D.Distance(mario.GetComponent<Collider2D>(), wall).distance, -.015f, option + " entered the wall at " + body.position);
                }
                Assert.IsFalse(skills.Active); Assert.Greater((body.position.x - edge) * toward, .4f);
                Assert.GreaterOrEqual(body.position.y, floor - .03f); Assert.Greater(body.gravityScale, 0);
            }
            Place(4); yield return new WaitForSeconds(.55f);
            body.position = new Vector2(wall.bounds.min.x - .4f, floor - .5f); body.linearVelocity = Vector2.down;
            yield return new WaitForSeconds(.08f); Assert.AreEqual(MarioMove.LedgeHang, skills.Current);
            skills.Cancel(); body.position += Vector2.down * .1f;
            yield return new WaitForSeconds(.15f);
            Assert.AreNotEqual(MarioMove.LedgeHang, skills.Current, "Dropping must not immediately catch the same ledge again.");
        }
        [UnityTest] public IEnumerator AirDodgeLedgeAndAllItemStatusAdaptersHaveFiniteCleanup()
        {
            body.position += Vector2.up * 3; yield return new WaitForFixedUpdate();
            Assert.IsTrue(skills.TryAirDodge(1)); Assert.IsFalse(skills.TryAirDodge(1)); Assert.IsTrue(skills.Invulnerable);
            yield return new WaitForSeconds(.4f); Assert.IsFalse(skills.Invulnerable); Assert.IsFalse(skills.TryAirDodge(1));
            Place(4); yield return new WaitForFixedUpdate();
            foreach (string id in MarioSkillController.ItemClips) { Assert.IsTrue(skills.TryItemAnimation(id), id); yield return new WaitForSeconds(.5f); Assert.IsFalse(skills.Active); }
            foreach (string id in MarioSkillController.StatusClips) { Assert.IsTrue(skills.TryStatusAnimation(id, .1f), id); yield return new WaitForSeconds(.15f); Assert.IsFalse(skills.Active); }
            var stage = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds;
            body.position = new Vector2(stage.max.x + .3f, stage.max.y - .5f); body.linearVelocity = Vector2.down;
            yield return new WaitForSeconds(.1f); Assert.AreEqual(MarioMove.LedgeHang, skills.Current);
            Assert.IsTrue(skills.TryMove(MarioMove.LedgeAttack, true)); yield return new WaitForSeconds(.5f); Assert.IsFalse(skills.Active);
            Assert.Greater(body.gravityScale, 0); Assert.Less(body.position.x, stage.max.x);
        }
    }
}
#endif
