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
    public sealed class UtilityAITests
    {
        private float previousMaximumDelta;
        [SetUp] public void BoundTestFrameTime()
        {
            previousMaximumDelta = Time.maximumDeltaTime;
            Time.maximumDeltaTime = .05f;
        }
        [TearDown] public void RestoreTestFrameTime() => Time.maximumDeltaTime = previousMaximumDelta;

        [UnityTest] public IEnumerator BotOverlayOnlyShowsDuringBotBattlesAndDoesNotChangeDecisions()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(.4f);
            var modes = Object.FindFirstObjectByType<AIMatchModes>();
            var overlay = modes.GetComponent<BotDebugOverlay>(); Assert.IsNotNull(overlay); Assert.IsFalse(overlay.Visible);
            var menu = BattleMenu.Active; menu.OpenSelection(); menu.SelectMode(OpponentMode.Utility);
            menu.SelectCharacter(0, 1); menu.SelectCharacter(1, 0); Assert.IsTrue(menu.StartBattle());
            yield return new WaitForSeconds(1);
            Assert.IsTrue(overlay.Visible); overlay.RefreshNow();
            StringAssert.Contains("BOT MARIO", overlay.PanelText); StringAssert.Contains("Chăn", overlay.PanelText);
            var before = modes.Bot.GetComponent<FighterAgentControl>().LastDecision;
            var position = modes.Bot.transform.position; float damage = modes.Bot.Damage;
            string randomState = JsonUtility.ToJson(Random.state);
            for (int i = 0; i < 4; i++) overlay.RefreshNow();
            Assert.AreEqual(randomState, JsonUtility.ToJson(Random.state), "Diagnostics must not consume policy randomness.");
            Assert.AreEqual(position, modes.Bot.transform.position); Assert.AreEqual(damage, modes.Bot.Damage);
            var after = modes.Bot.GetComponent<FighterAgentControl>().LastDecision;
            Assert.AreEqual(before.Action, after.Action); Assert.AreEqual(before.Move, after.Move);
            overlay.Shown = false; overlay.RefreshNow(); Assert.IsFalse(overlay.Visible); Assert.AreEqual(0, overlay.TrajectoryCount);
            overlay.Shown = true; modes.Select(OpponentMode.Local, false); Assert.IsFalse(overlay.Visible);
            modes.Select(OpponentMode.Utility, false); Assert.IsTrue(overlay.Visible);
            menu.OpenSelection(); Assert.IsFalse(overlay.Visible);
        }
        [UnityTest] public IEnumerator BotOverlayReportsRealCooldownsAndChargingBowPreview()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var modes = Object.FindFirstObjectByType<AIMatchModes>(); modes.Select(OpponentMode.Utility, false);
            typeof(UtilityFighterAI).GetField("nextDecision", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(modes.Utility, Time.time + 10);
            var bot = modes.Bot; bot.ResetCombat();
            var skills = bot.LinkSkills;
            Assert.IsTrue(skills.TryMove(LinkMove.Boomerang)); Assert.Greater(skills.BoomerangCooldownRemaining, .75f); skills.Cancel();
            Assert.IsTrue(skills.TryMove(LinkMove.Bomb)); Assert.Greater(skills.BombCooldownRemaining, 1.35f); skills.Cancel();
            Assert.IsTrue(skills.ReserveBombArrow()); Assert.Greater(skills.BombArrowCooldownRemaining, 2.95f);
            var defense = bot.GetComponent<FighterDefense>(); Assert.IsTrue(defense.TryDodge(0));
            float cooldown = defense.DodgeCooldownRemaining; Assert.Greater(cooldown, .65f);
            yield return new WaitForSeconds(.12f); Assert.Less(defense.DodgeCooldownRemaining, cooldown);
            var overlay = modes.GetComponent<BotDebugOverlay>(); overlay.RefreshNow();
            StringAssert.Contains("Hồi né:", overlay.PanelText); StringAssert.Contains("Tên bom", overlay.PanelText);
            yield return new WaitForSeconds(.4f);
            Assert.IsTrue(bot.TryBeginBowCharge()); yield return new WaitForSeconds(.25f);
            overlay.RefreshNow(); Assert.Greater(overlay.TrajectoryCount, 0); StringAssert.Contains("Gồng cung", overlay.PanelText);
            Assert.Greater(bot.BowCharge, 0); bot.CancelBowCharge();
        }
        [UnityTest] public IEnumerator ArrowTrajectoryPreviewStopsAtFirstSurfaceAndMatchesLiveFlight()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            Object.FindFirstObjectByType<AIMatchModes>().Select(OpponentMode.Local, false);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            var source = fighters.Single(f => f.CharacterIndex == 1); var other = fighters.Single(f => f != source);
            foreach (var fighter in fighters)
            {
                fighter.ExternalControl = true; fighter.GetComponent<FighterDefense>().ExternalControl = true;
                fighter.GetComponent<KeyboardFighterInput>().enabled = false; fighter.GetComponent<FighterMotor>().SetInputSource(null);
                fighter.ResetCombat(); fighter.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            }
            other.GetComponent<Rigidbody2D>().position = new Vector2(0, 10);
            float floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
            var points = new Vector2[51];
            foreach (int direction in new[] { 1, -1 })
            {
                float tapRange = 0;
                foreach (float charge in new[] { 0f, 1f })
                {
                    source.GetComponent<Rigidbody2D>().position = new Vector2(-direction * 5, floor + .01f);
                    yield return new WaitForFixedUpdate();
                    Vector2 origin = (Vector2)source.transform.position + new Vector2(direction * .55f, .65f);
                    int count = FighterProjectile.PreviewArrow(source, origin, direction, charge, points, out float eta, out var hit);
                    Assert.Greater(count, 2); Assert.IsFalse(float.IsInfinity(eta)); Assert.IsNull(hit);
                    float range = Mathf.Abs(points[count - 1].x - origin.x);
                    if (charge == 0) tapRange = range; else Assert.Greater(range, tapRange * 2);
                    var shot = new GameObject("Live arrow matching debug preview").AddComponent<FighterProjectile>();
                    shot.ConfigureArrow(source, source.ProjectileFrames, null, direction, charge); shot.transform.position = origin;
                    float began = Time.fixedTime; Vector2 last = origin;
                    while (shot != null && shot.isActiveAndEnabled && Time.fixedTime - began < 2)
                    { last = shot.transform.position; yield return new WaitForFixedUpdate(); }
                    Assert.IsTrue(shot == null || !shot.isActiveAndEnabled);
                    Assert.AreEqual(eta, Time.fixedTime - began, .08f, "Predicted first surface contact must agree with real arrow physics.");
                    Assert.Less(Vector2.Distance(last, points[count - 1]), .5f);
                    Assert.AreEqual(0, source.Damage); Assert.AreEqual(0, other.Damage);
                }
            }
        }
        [UnityTest]
        public IEnumerator ProjectileDefenseBypassesAttackDelayAndKeepsRollsOnStage()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .OrderBy(f => f.PlayerIndex).ToArray();
            var modes = Object.FindFirstObjectByType<AIMatchModes>();
            modes.Select(OpponentMode.Utility);
            yield return new WaitForSeconds(1); // Complete the replayed entrance before measuring combat reaction.
            fighters[0].GetComponent<KeyboardFighterInput>().enabled = false;
            fighters[0].GetComponent<FighterMotor>().SetInputSource(null);
            fighters[0].ExternalControl = true;
            fighters[0].GetComponent<FighterDefense>().ExternalControl = true;
            var brain = fighters[1].GetComponent<UtilityFighterAI>();
            var body = fighters[1].GetComponent<Rigidbody2D>();
            var defense = fighters[1].GetComponent<FighterDefense>();
            var floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds;
            var nextDecision = typeof(UtilityFighterAI).GetField("nextDecision",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            float oldMaximum = Time.maximumDeltaTime;
            FighterProjectile shot = null;
            IEnumerator Place(float x)
            {
                brain.enabled = false;
                typeof(UtilityFighterAI).GetField("shape",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .SetValue(brain, null);
                fighters[1].ResetCombat();
                body.position = new Vector2(x, floor.max.y);
                body.linearVelocity = Vector2.zero;
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                brain.enabled = true;
                // An ordinary combat decision is far away. Urgent defense must still run.
                nextDecision.SetValue(brain, Time.time + 10);
            }
            FighterProjectile Fire(float x, float y, int direction)
            {
                var obj = new GameObject("Projectile Defense Test");
                obj.transform.position = new Vector2(x, y);
                var projectile = obj.AddComponent<FighterProjectile>();
                projectile.Configure(fighters[0], new Sprite[1], null, direction, 7, 6);
                return projectile;
            }
            try
            {
                Time.maximumDeltaTime = .04f;
                fighters[0].GetComponent<Rigidbody2D>().position = new Vector2(-4, floor.max.y);
                yield return Place(0);
                shot = Fire(-1.7f, floor.max.y + .55f, 1);
                bool rolled = false;
                float until = Time.time + .35f;
                while (Time.time < until)
                {
                    yield return null;
                    rolled |= defense.Dodging && body.linearVelocity.x < -1;
                }
                Assert.IsTrue(rolled, "An approaching shot should trigger a roll before the attack timer.");
                Assert.AreEqual(0, fighters[1].Damage);

                yield return Place(floor.min.x + .5f);
                float edgeX = body.position.x;
                shot = Fire(edgeX - 1.7f, floor.max.y + .55f, 1);
                bool spotted = false;
                until = Time.time + .35f;
                while (Time.time < until)
                {
                    yield return null;
                    spotted |= defense.Dodging && Mathf.Abs(body.linearVelocity.x) < .1f;
                }
                Assert.IsTrue(spotted, "At the edge, dodge in place instead of rolling off.");
                Assert.GreaterOrEqual(body.position.x, edgeX - .05f);
                Assert.AreEqual(0, fighters[1].Damage);

                yield return Place(0);
                shot = Fire(-1.7f, floor.max.y + .55f, -1);
                yield return new WaitForSeconds(.2f);
                Assert.IsFalse(defense.Dodging, "Ignore shots moving away.");
                Object.DestroyImmediate(shot.gameObject);
                shot = Fire(-1.7f, floor.max.y + 3, 1);
                yield return new WaitForSeconds(.2f);
                Assert.IsFalse(defense.Dodging, "Ignore shots passing above the fighter.");
            }
            finally
            {
                Time.maximumDeltaTime = oldMaximum;
                if (shot != null) Object.DestroyImmediate(shot.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator UtilityApproachesAttacksRecoversAndSwitchesBackToHuman()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .OrderBy(f => f.PlayerIndex).ToArray();
            var modes = Object.FindFirstObjectByType<AIMatchModes>();
            Assert.IsNotNull(modes);
            Assert.IsFalse(modes.Select(OpponentMode.Hybrid));
            Assert.AreEqual(modes.RLAvailable, modes.Select(OpponentMode.ReinforcementLearning));
            modes.Select(OpponentMode.Local);
            Assert.AreEqual(OpponentMode.Local, modes.Mode);
            Assert.IsTrue(modes.Select(OpponentMode.Utility));
            // Keep the target stationary, independent of keys held in the desktop editor.
            fighters[0].GetComponent<KeyboardFighterInput>().enabled = false;
            fighters[0].GetComponent<FighterMotor>().SetInputSource(null);
            fighters[0].ExternalControl = true;
            fighters[0].GetComponent<FighterDefense>().ExternalControl = true;
            Assert.IsTrue(fighters[1].ExternalControl);
            Assert.IsFalse(fighters[1].GetComponent<KeyboardFighterInput>().enabled);
            float mostDamage = 0;
            float until = Time.time + 4;
            while (Time.time < until)
            {
                yield return new WaitForSeconds(.05f);
                mostDamage = Mathf.Max(mostDamage, fighters[0].Damage);
            }
            Assert.Greater(mostDamage, 0, "Utility policy should use its normal attack entry points.");

            var brain = fighters[1].GetComponent<UtilityFighterAI>();
            var body = fighters[1].GetComponent<Rigidbody2D>();
            var floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds;
            // Isolate recovery from prior combat actions and the randomized scheduler.
            // Check launch direction while the action starts, not at an arbitrary point after its jump apex.
            brain.enabled = false;
            fighters[1].GetComponent<FighterMotor>().ResetToSpawn();
            body.position = new Vector2(floor.max.x + .5f, floor.max.y - .6f);
            body.linearVelocity = new Vector2(0, -2);
            yield return new WaitForFixedUpdate();
            brain.enabled = true;
            brain.Decide();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(fighters[1].GetComponent<FighterMotor>().CanJump);
            Assert.IsTrue(fighters[1].RecoveryAvailable);
            Assert.Greater(body.linearVelocity.y, 0);
            body.position = new Vector2(floor.max.x + .5f, floor.max.y - .6f);
            body.linearVelocity = new Vector2(0, -2);
            yield return new WaitForFixedUpdate();
            brain.Decide();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(fighters[1].RecoveryAvailable);
            Assert.Greater(body.linearVelocity.y, 0);
            Assert.Less(body.linearVelocity.x, 0, "Recovery launch should point toward the physical stage edge.");
            float recoveryX = body.position.x;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Less(body.position.x, recoveryX, "Active recovery should move toward the physical stage edge.");

            Assert.IsTrue(modes.Select(OpponentMode.Local));
            Assert.IsFalse(brain.enabled);
            Assert.IsFalse(fighters[1].ExternalControl);
            Assert.IsTrue(fighters[1].GetComponent<KeyboardFighterInput>().enabled);
            Assert.AreEqual(0, fighters[0].Damage);
        }
    }
}
#endif
