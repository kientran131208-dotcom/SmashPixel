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
    public sealed class RoundIntegrationTests
    {
        private RoundController round;
        private FighterCombat[] fighters;
        [UnitySetUp] public IEnumerator LoadRound()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForSeconds(0.9f);
            round = Object.FindFirstObjectByType<RoundController>();
            Assert.IsNotNull(round);
            Assert.IsTrue(round.GetComponent<MatchPresentation>().Ready);
            fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .OrderBy(f => f.PlayerIndex).ToArray();
        }
        private IEnumerator KO(int player)
        {
            fighters[player].GetComponent<Rigidbody2D>().position = new Vector2(100, 0);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
        }
        [UnityTest] public IEnumerator KOConsumesOneStockProtectsRespawnAndRestartRestoresRound()
        {
            fighters[0].ReceiveHit(70, -1);
            yield return KO(0);
            Assert.AreEqual(2, round.Stocks(0));
            Assert.AreEqual(1, Object.FindObjectsByType<KoBurst>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(3, round.Stocks(1));
            Assert.AreEqual(0, fighters[0].Damage);
            Assert.IsTrue(fighters[0].Invulnerable);
            fighters[0].ReceiveHit(9, -1);
            Assert.AreEqual(0, fighters[0].Damage);
            yield return KO(0); yield return KO(0);
            Assert.IsTrue(round.Finished);
            Assert.AreEqual(1, round.Winner);
            Assert.IsFalse(fighters[1].TryAttack());
            Assert.IsFalse(fighters[1].GetComponent<Rigidbody2D>().simulated);
            round.Restart();
            Assert.IsFalse(round.Finished);
            Assert.AreEqual(3, round.Stocks(0));
            Assert.AreEqual(3, round.Stocks(1));
            Assert.AreEqual(180, round.Remaining);
            Assert.AreEqual(0, Object.FindObjectsByType<KoBurst>(FindObjectsSortMode.None).Length);
            Assert.IsTrue(fighters[1].GetComponent<Rigidbody2D>().simulated);
        }
        [UnityTest] public IEnumerator SimultaneousFinalKOsProduceDraw()
        {
            for (int i = 0; i < 2; i++) { yield return KO(0); yield return KO(1); }
            foreach (var f in fighters) f.GetComponent<Rigidbody2D>().position = new Vector2(100, 0);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(round.Finished);
            Assert.AreEqual(0, round.Stocks(0));
            Assert.AreEqual(0, round.Stocks(1));
            Assert.AreEqual(-1, round.Winner);
            yield return new WaitForSeconds(0.8f);
        }
        [UnityTest] public IEnumerator LostKODelegatesAreReboundAfterHotReloadEnable()
        {
            yield return KO(0);
            Assert.AreEqual(2, round.Stocks(0));
            float remaining = round.Remaining;
            string savedRound = JsonUtility.ToJson(round);
            round.enabled = false;
            // Domain reload discards managed event subscriptions; emulate that loss.
            var eventField = typeof(FighterMotor).GetField("Respawned",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(eventField);
            foreach (var fighter in fighters) eventField.SetValue(fighter.GetComponent<FighterMotor>(), null);
            JsonUtility.FromJsonOverwrite(savedRound, round);
            round.enabled = true;
            Assert.AreEqual(2, round.Stocks(0));
            Assert.That(round.Remaining, Is.EqualTo(remaining).Within(0.1f));
            yield return KO(0);
            Assert.AreEqual(1, round.Stocks(0));
            round.enabled = false;
            round.enabled = true;
            round.enabled = false;
            round.enabled = true;
            yield return KO(0);
            Assert.AreEqual(0, round.Stocks(0));
            Assert.IsTrue(round.Finished);
            Assert.AreEqual(1, round.Winner);
        }

        [UnityTest] public IEnumerator InfiniteTimeIgnoresTimeoutButStillUsesStocksAndPersistsOnRestart()
        {
            round.SetInfiniteTime(true); round.Restart();
            float remaining = round.Remaining; Assert.AreEqual("∞", round.TimerText);
            round.Advance(86400);
            Assert.IsFalse(round.Finished); Assert.AreEqual(remaining, round.Remaining);
            yield return KO(1); Assert.AreEqual(2, round.Stocks(1)); Assert.IsFalse(round.Finished);
            yield return KO(1); yield return KO(1);
            Assert.IsTrue(round.Finished); Assert.AreEqual(0, round.Winner);
            round.Restart(); Assert.IsTrue(round.InfiniteTime); Assert.AreEqual("∞", round.TimerText);
            Assert.AreEqual(3, round.Stocks(0)); Assert.AreEqual(3, round.Stocks(1));
            for (int i = 0; i < 2; i++) { yield return KO(0); yield return KO(1); }
            foreach (var fighter in fighters) fighter.GetComponent<Rigidbody2D>().position = new Vector2(100, 0);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
            Assert.IsTrue(round.Finished); Assert.AreEqual(-1, round.Winner, "Infinite time still supports a simultaneous final-KO draw.");
            round.SetInfiniteTime(false); round.Restart(); Assert.AreEqual("03:00", round.TimerText);
            round.Advance(181); Assert.IsTrue(round.Finished); Assert.AreEqual(-1, round.Winner);
        }

        [UnityTest] public IEnumerator TimeoutUsesStocksThenDamageAndAllowsDraw()
        {
            fighters[0].ReceiveHit(10, -1);
            round.Advance(181);
            Assert.IsTrue(round.Finished);
            Assert.AreEqual(1, round.Winner);
            yield return new WaitForSeconds(0.8f);
            round.Restart();
            round.Advance(181);
            Assert.AreEqual(-1, round.Winner);
            yield return new WaitForSeconds(0.8f);
            round.Restart();
            yield return KO(1);
            fighters[0].ReceiveHit(100, -1);
            round.Advance(181);
            Assert.AreEqual(0, round.Winner);
            yield return new WaitForSeconds(0.8f);
        }
    }
}
#endif
