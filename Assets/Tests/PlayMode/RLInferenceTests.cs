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
    [Ignore("RL is paused by the project owner; retained for the future training phase.")]
    public sealed class RLInferenceTests
    {
        [UnityTest]
        public IEnumerator TrialPolicyCompletesFiveShortMatchesAgainstUtility()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var modes = Object.FindFirstObjectByType<AIMatchModes>();
            var round = Object.FindFirstObjectByType<RoundController>();
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .OrderBy(f => f.PlayerIndex).ToArray();
            Assert.IsTrue(modes.Select(OpponentMode.ReinforcementLearning));
            var mario = fighters[0].gameObject;
            var control = mario.AddComponent<FighterAgentControl>();
            var utility = mario.AddComponent<UtilityFighterAI>();
            utility.Configure(fighters[1], GameObject.Find("StageCollision").GetComponent<Collider2D>());
            mario.GetComponent<KeyboardFighterInput>().enabled = false;
            mario.GetComponent<FighterMotor>().SetInputSource(control);
            fighters[0].ExternalControl = true;
            mario.GetComponent<FighterDefense>().ExternalControl = true;
            var settings = new UnityEditor.SerializedObject(round);
            settings.FindProperty("durationSeconds").floatValue = 30;
            settings.ApplyModifiedPropertiesWithoutUndo();
            int wins = 0, losses = 0, draws = 0;
            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 10;
                Random.InitState(1234);
                for (int game = 0; game < 5; game++)
                {
                    round.Restart();
                    float deadline = Time.time + 32;
                    while (!round.Finished && Time.time < deadline) yield return null;
                    Assert.IsTrue(round.Finished);
                    if (round.Winner == 1) wins++;
                    else if (round.Winner == 0) losses++;
                    else draws++;
                }
                System.IO.Directory.CreateDirectory("Artifacts/Training");
                System.IO.File.WriteAllText("Artifacts/Training/rl-smoke-evaluation.json",
                    $"{{\"matches\":5,\"seconds_per_match\":30,\"seed\":1234,\"rl_wins\":{wins},\"rl_losses\":{losses},\"draws\":{draws}}}");
            }
            finally { Time.timeScale = previousScale; }
        }

        [UnityTest]
        public IEnumerator TrainedPolicyDecidesAndCanReturnControlToTheKeyboard()
        {
            EditorSceneManager.LoadSceneInPlayMode(
                "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            var modes = Object.FindFirstObjectByType<AIMatchModes>();
            Assert.IsTrue(modes.RLAvailable);
            Assert.IsTrue(modes.Select(OpponentMode.ReinforcementLearning));
            var link = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .Single(f => f.PlayerIndex == 1);
            var agent = link.GetComponent<SmashPixelAgent>();
            int initial = agent.DecisionsReceived;
            yield return new WaitForSeconds(.8f);
            Assert.Greater(agent.DecisionsReceived, initial);
            var requester = link.GetComponent<FighterDecisionRequester>();
            requester.enabled = false;
            yield return new WaitForSeconds(.15f);
            int paused = agent.DecisionsReceived;
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(paused, agent.DecisionsReceived);
            typeof(FighterDecisionRequester).GetField("agent",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(requester, null);
            requester.enabled = true;
            yield return new WaitForSeconds(.3f);
            Assert.Greater(agent.DecisionsReceived, paused);
            modes.enabled = false;
            modes.enabled = true;
            yield return new WaitForSeconds(.3f);
            int restored = agent.DecisionsReceived;
            yield return new WaitForSeconds(.3f);
            Assert.Greater(agent.DecisionsReceived, restored);
            Assert.IsTrue(link.ExternalControl);
            Assert.IsFalse(link.GetComponent<UtilityFighterAI>().enabled);
            Assert.IsFalse(link.GetComponent<KeyboardFighterInput>().enabled);
            modes.Select(OpponentMode.Local);
            Assert.IsFalse(agent.enabled);
            Assert.IsFalse(link.ExternalControl);
            Assert.IsTrue(link.GetComponent<KeyboardFighterInput>().enabled);
            yield return new WaitForSeconds(.15f);
            int stopped = agent.DecisionsReceived;
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(stopped, agent.DecisionsReceived);
        }
    }
}
#endif
