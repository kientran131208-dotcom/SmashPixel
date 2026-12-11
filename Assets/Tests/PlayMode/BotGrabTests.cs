#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SmashPixel.Tests
{
    public sealed class BotGrabTests
    {
        private FighterCombat bot, victim;
        private UtilityFighterAI brain;
        private Rigidbody2D body, other;
        private AIMatchModes modes;
        private float floor, previousDelta;
        private Random.State randomState;
        private bool Holding => bot.CharacterIndex == 1 ? bot.LinkSkills.Holding : bot.MarioSkills.Holding;
        private int Hits => bot.CharacterIndex == 1 ? bot.LinkSkills.PummelHits : bot.MarioSkills.PummelHits;
        private bool Grabbing => bot.CharacterIndex == 1 ? bot.LinkSkills.Current == LinkMove.Grab : bot.MarioSkills.Current == MarioMove.Grab;
        [UnitySetUp] public IEnumerator Setup()
        {
            previousDelta = Time.maximumDeltaTime; Time.maximumDeltaTime = .05f; randomState = Random.state;
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(.4f);
            modes = Object.FindFirstObjectByType<AIMatchModes>();
            floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
        }
        [TearDown] public void Cleanup() { Time.maximumDeltaTime = previousDelta; Random.state = randomState; }
        private IEnumerator Choose(int character)
        {
            var menu = BattleMenu.Active; menu.OpenSelection(); menu.SelectMode(OpponentMode.Utility);
            menu.SelectCharacter(0, 1 - character); menu.SelectCharacter(1, character); Assert.IsTrue(menu.StartBattle());
            yield return new WaitForSeconds(1);
            bot = modes.Bot; brain = modes.Utility; brain.enabled = false;
            victim = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None).Single(f => f != bot);
            body = bot.GetComponent<Rigidbody2D>(); other = victim.GetComponent<Rigidbody2D>();
            victim.ExternalControl = true; victim.GetComponent<KeyboardFighterInput>().enabled = false;
            victim.GetComponent<FighterMotor>().SetInputSource(null); victim.GetComponent<FighterDefense>().ExternalControl = true;
        }
        private IEnumerator Place(float x = 0, float gap = .65f, bool resetRetry = true)
        {
            bot.ResetCombat(); victim.ResetCombat(); body.position = new Vector2(x, floor + .02f);
            other.position = new Vector2(x + gap, floor + .02f); body.linearVelocity = other.linearVelocity = Vector2.zero;
            if (resetRetry) typeof(UtilityFighterAI).GetField("nextGrab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(brain, 0f);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
        }
        private IEnumerator CatchShieldingTarget()
        {
            victim.GetComponent<FighterDefense>().SetShield(true); Assert.IsTrue(victim.GetComponent<FighterDefense>().Shielding);
            brain.Decide();
            if (bot.MarioSkills != null && bot.MarioSkills.Current == MarioMove.StarSpin)
            {
                // Star Spin can replace an ordinary grab. Put it on cooldown to exercise pummel and directional throws.
                bot.MarioSkills.Cancel();
                brain.Decide();
            }
            Assert.IsTrue(Grabbing, bot.CharacterName);
            Assert.AreEqual(FighterAction.Grab, bot.GetComponent<FighterAgentControl>().LastDecision.Action);
            yield return new WaitForSeconds(.55f); Assert.IsTrue(Holding, bot.CharacterName); Assert.IsTrue(victim.Captured);
        }
        [UnityTest] public IEnumerator BothBotsSelectGrabWithoutShieldAndRespectRetryRangeAndInvulnerability()
        {
            foreach (int character in new[] { 0, 1 })
            {
                yield return Choose(character);
                foreach (int direction in new[] { 1, -1 })
                {
                    yield return Place(0, direction * .65f);
                    bool selectedNeutralGrab = false;
                    for (int seed = 0; seed < 20; seed++)
                    {
                        yield return Place(0, direction * .65f); Random.InitState(seed); brain.Decide();
                        Assert.Greater(brain.GrabScore, 0, "Neutral grab must be eligible without requiring a shield.");
                        if (Grabbing) { selectedNeutralGrab = true; break; }
                    }
                    Assert.IsTrue(selectedNeutralGrab, bot.CharacterName + " never selected a neutral grab.");
                    yield return new WaitForSeconds(.55f); Assert.IsTrue(Holding); Assert.IsTrue(victim.Captured);
                    yield return Place(0, direction * .65f, false);
                    victim.GetComponent<FighterDefense>().SetShield(true); brain.Decide();
                    Assert.Greater(brain.GrabRetryRemaining, 0); Assert.IsFalse(Grabbing, "No immediate repeated grab after a miss/cancel.");
                    yield return Place(0, direction * 3); victim.GetComponent<FighterDefense>().SetShield(true); brain.Decide();
                    Assert.Less(brain.GrabScore, 0); Assert.IsFalse(Grabbing);
                    yield return Place(0, direction * .65f); victim.ProtectRespawn(); brain.Decide();
                    Assert.Less(brain.GrabScore, 0); Assert.IsFalse(Grabbing, "Do not grab an invulnerable target.");
                }
            }
        }
        [UnityTest] public IEnumerator BothBotsPummelThenThrowOutwardAtEitherEdgeAndUpAtHighPercent()
        {
            foreach (int character in new[] { 0, 1 })
            {
                yield return Choose(character);
                foreach (int side in new[] { -1, 1 })
                {
                    yield return Place(side * 5.8f); yield return CatchShieldingTarget();
                    brain.Decide(); yield return new WaitForSeconds(.15f);
                    Assert.AreEqual(1, victim.Damage); Assert.AreEqual(1, Hits); Assert.IsTrue(Holding);
                    brain.Decide(); yield return new WaitForSeconds(.18f); Assert.AreEqual(1, victim.Damage, "Wait for the first pummel animation instead of overlapping pummels.");
                    brain.Decide(); StringAssert.Contains("ném ra ngoài", brain.DecisionReason);
                    float until = Time.time + .8f;
                    while (victim.Captured && Time.time < until) yield return new WaitForFixedUpdate();
                    Assert.IsFalse(victim.Captured); Assert.Greater(other.linearVelocity.x * side, 0, "Throw must point out of the nearest edge regardless of facing.");
                    Assert.AreEqual(character == 1 ? 9 : side < 0 ? 13 : 10, victim.Damage);
                }
                yield return Place();
                victim.ReceiveHit(100, 1, new HitReaction(Vector2.zero, Vector2.zero, 0)); victim.ClearHitstunForTech(); other.linearVelocity = Vector2.zero;
                yield return CatchShieldingTarget(); brain.Decide();
                StringAssert.Contains("ném lên", brain.DecisionReason); Assert.AreEqual(0, Hits);
                Assert.IsTrue(character == 1 ? bot.LinkSkills.Current == LinkMove.UpThrow : bot.MarioSkills.Current == MarioMove.UpThrow);
                float deadline = Time.time + .8f;
                while (victim.Captured && Time.time < deadline) yield return new WaitForFixedUpdate();
                Assert.IsFalse(victim.Captured); Assert.Greater(other.linearVelocity.y, 0); Assert.AreEqual(character == 1 ? 109 : 108, victim.Damage);
            }
        }
        [UnityTest] public IEnumerator LowPercentFourPummelPlanFinishesWithoutExtraThrowDamageOrStuckCapture()
        {
            foreach (int character in new[] { 0, 1 })
            {
                yield return Choose(character); yield return Place(); yield return CatchShieldingTarget();
                int planSeed = 0;
                for (; planSeed < 100; planSeed++) { Random.InitState(planSeed); if (Random.value < .4f) break; }
                Random.InitState(planSeed); brain.Decide();
                float until = Time.time + 2.4f, nextThink = Time.time + .18f;
                int maxHits = 0;
                while (victim.Captured && Time.time < until)
                {
                    maxHits = Mathf.Max(maxHits, Hits);
                    if (Time.time >= nextThink) { brain.Decide(); nextThink = Time.time + .18f; }
                    yield return new WaitForFixedUpdate();
                }
                Assert.IsFalse(victim.Captured); Assert.AreEqual(4, victim.Damage, "Four 1% hits, with no extra normal throw damage.");
                Assert.GreaterOrEqual(maxHits, 3); Assert.LessOrEqual(maxHits, 4); Assert.Greater(other.gravityScale, 0);
            }
        }
    }
}
#endif
