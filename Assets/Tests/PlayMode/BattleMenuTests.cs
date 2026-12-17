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
    public sealed class BattleMenuTests
    {
        private float maximumDelta;
        [SetUp] public void Setup() { maximumDelta = Time.maximumDeltaTime; Time.maximumDeltaTime = .05f; }
        [TearDown] public void Cleanup() { Time.maximumDeltaTime = maximumDelta; }
        private IEnumerator Load()
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(.2f);
        }
        private FighterCombat[] Fighters() => Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
            .OrderBy(f => f.PlayerIndex).ToArray();

        [UnityTest] public IEnumerator InfiniteTimeSelectionWorksForLocalAndBotAndCanReturnToThreeMinutes()
        {
            yield return Load();
            var menu = BattleMenu.Active; var round = Object.FindFirstObjectByType<RoundController>();
            Assert.IsFalse(menu.SelectedInfiniteTime);
            foreach (var mode in new[] { OpponentMode.Local, OpponentMode.Utility })
            {
                menu.OpenSelection(); menu.SelectMode(mode); menu.SelectInfiniteTime(true);
                Assert.IsTrue(menu.SelectedInfiniteTime); Assert.IsTrue(menu.StartBattle());
                Assert.IsTrue(round.InfiniteTime); Assert.AreEqual("∞", round.TimerText);
                round.Advance(10000); Assert.IsFalse(round.Finished); Assert.AreEqual(180, round.Remaining);
                menu.SelectInfiniteTime(false); Assert.IsTrue(menu.SelectedInfiniteTime, "Only change the rule in the menu.");
                round.Restart(); Assert.IsTrue(round.InfiniteTime);
                menu.OpenSelection(); Assert.IsTrue(menu.SelectedInfiniteTime);
                menu.SelectInfiniteTime(false); Assert.IsTrue(menu.StartBattle());
                Assert.IsFalse(round.InfiniteTime); Assert.AreEqual("03:00", round.TimerText);
                round.Advance(181); Assert.IsTrue(round.Finished);
            }
        }
        [UnityTest] public IEnumerator TitleKeepsTheMatchFrozenAndRlIsUnavailable()
        {
            yield return Load();
            var menu = BattleMenu.Active;
            var round = Object.FindFirstObjectByType<RoundController>();
            Assert.AreEqual(BattleMenuPage.Title, menu.Page);
            float remaining = round.Remaining;
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(remaining, round.Remaining);
            Assert.IsTrue(Fighters().All(f => f.RoundLocked && !f.GetComponent<Rigidbody2D>().simulated));
            var modes = Object.FindFirstObjectByType<AIMatchModes>();
            Assert.IsFalse(modes.RLAvailable);
            Assert.IsFalse(modes.Select(OpponentMode.ReinforcementLearning));
            Assert.IsFalse(modes.Select(OpponentMode.Hybrid));
        }
        [UnityTest] public IEnumerator ConfirmTitleWaitsForTheFlashBeforeShowingSelection()
        {
            yield return Load();
            var menu = BattleMenu.Active;
            menu.ConfirmTitle();
            Assert.AreEqual(BattleMenuPage.Title, menu.Page);
            yield return new WaitForSecondsRealtime(.1f);
            Assert.AreEqual(BattleMenuPage.Title, menu.Page);
            Assert.IsTrue(Fighters().All(f => f.RoundLocked));

            float deadline = Time.unscaledTime + 1;
            while (menu.Page == BattleMenuPage.Title && Time.unscaledTime < deadline)
                yield return null;

            Assert.AreEqual(BattleMenuPage.Selection, menu.Page);
            Assert.IsTrue(Fighters().All(f => f.RoundLocked));
        }

        [UnityTest] public IEnumerator SwappedCharactersKeepTheirMovesAndPlayerSlots()
        {
            yield return Load();
            var menu = BattleMenu.Active;
            menu.OpenSelection();
            menu.SelectCharacter(0, 1);
            menu.SelectCharacter(1, 0);
            menu.SelectMode(OpponentMode.Local);
            Assert.IsTrue(menu.StartBattle());
            yield return new WaitForSeconds(1);
            var fighters = Fighters();
            Assert.AreEqual(1, fighters[0].CharacterIndex);
            Assert.IsTrue(fighters[0].LinkSkills.Available);
            Assert.AreEqual(76, fighters[0].LinkSkills.Library.clips.Length);
            Assert.AreEqual(0, fighters[1].CharacterIndex);
            Assert.IsTrue(fighters.All(f => !f.ExternalControl && f.GetComponent<KeyboardFighterInput>().enabled));
            Assert.Greater(Object.FindFirstObjectByType<RoundController>().Remaining, 178);
            foreach (var fighter in fighters)
            {
                fighter.ExternalControl = true;
                fighter.GetComponent<KeyboardFighterInput>().enabled = false;
                fighter.GetComponent<FighterMotor>().SetInputSource(null);
            }
            var first = fighters[0].GetComponent<Rigidbody2D>();
            var second = fighters[1].GetComponent<Rigidbody2D>();
            first.position = new Vector2(.2f, 1);
            second.position = Vector2.zero;
            first.linearVelocity = second.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            Assert.IsTrue(fighters[1].TryRecovery()); // Mario in player 2 keeps his recovery.
            yield return new WaitForSeconds(.15f);
            Assert.Greater(second.linearVelocity.y, 0);
            Assert.AreEqual(14, fighters[0].Damage);
            Assert.Greater(first.linearVelocity.y, 0);
            Assert.IsFalse(menu.StartBattle());
        }
        [UnityTest] public IEnumerator MirrorMatchAndUtilityCanBeReconfiguredWithoutChangingTheRoster()
        {
            yield return Load();
            var menu = BattleMenu.Active;
            menu.OpenSelection();
            menu.SelectCharacter(0, 0); menu.SelectCharacter(1, 0);
            menu.SelectMode(OpponentMode.Utility);
            Assert.IsTrue(menu.StartBattle());
            yield return new WaitForSeconds(1);
            var fighters = Fighters();
            Assert.AreEqual(0, fighters[0].CharacterIndex);
            Assert.AreEqual(0, fighters[1].CharacterIndex);
            Assert.IsTrue(fighters[1].GetComponent<UtilityFighterAI>().enabled);
            Assert.IsTrue(fighters[1].ExternalControl);
            menu.OpenSelection();
            float remaining = Object.FindFirstObjectByType<RoundController>().Remaining;
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(remaining, Object.FindFirstObjectByType<RoundController>().Remaining);
            menu.SelectCharacter(0, 1); menu.SelectCharacter(1, 1);
            menu.SelectMode(OpponentMode.Local);
            Assert.IsTrue(menu.StartBattle());
            yield return new WaitForSeconds(.2f);
            Assert.IsTrue(Fighters().All(f => f.CharacterIndex == 1));
            Assert.IsTrue(Fighters().All(f => f.LinkSkills != null && f.LinkSkills.Available));
            Assert.IsFalse(fighters[1].GetComponent<UtilityFighterAI>().enabled);
            Assert.IsTrue(fighters[1].GetComponent<KeyboardFighterInput>().enabled);
            Assert.AreEqual(3, Object.FindFirstObjectByType<RoundController>().Stocks(0));
        }
    }
}
#endif
