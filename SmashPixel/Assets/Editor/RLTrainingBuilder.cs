using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.InferenceEngine;

namespace SmashPixel.Editor
{
    public static class RLTrainingBuilder
    {
        public const string Scene = "Assets/Art/Generated/ScratchFighters/RLTraining.unity";
        private static SmashPixelAgent ConfigureAgent(GameObject root, FighterCombat enemy,
            Collider2D floor, RoundController round, bool training, int team)
        {
            if (!root.TryGetComponent<FighterAgentControl>(out var control))
                control = root.AddComponent<FighterAgentControl>();
            if (!root.TryGetComponent<SmashPixelAgent>(out var agent)) agent = root.AddComponent<SmashPixelAgent>();
            agent.enabled = false;
            agent.Configure(enemy, floor, round);
            var behavior = root.GetComponent<BehaviorParameters>();
            behavior.BehaviorName = "SmashPixel";
            behavior.TeamId = team;
            behavior.BrainParameters.VectorObservationSize = SmashPixelAgent.ObservationCount;
            behavior.BrainParameters.NumStackedVectorObservations = 1;
            behavior.BrainParameters.ActionSpec = ActionSpec.MakeDiscrete(3, 8);
            behavior.BehaviorType = training ? BehaviorType.Default : BehaviorType.InferenceOnly;
            if (root.TryGetComponent<DecisionRequester>(out var legacyRequester))
                Object.DestroyImmediate(legacyRequester);
            if (!root.TryGetComponent<FighterDecisionRequester>(out var requester))
                requester = root.AddComponent<FighterDecisionRequester>();
            requester.enabled = training;
            agent.MaxStep = 0;
            if (training)
            {
                root.GetComponent<KeyboardFighterInput>().enabled = false;
                root.GetComponent<FighterMotor>().SetInputSource(control);
                root.GetComponent<FighterCombat>().ExternalControl = true;
                root.GetComponent<FighterDefense>().ExternalControl = true;
                if (root.TryGetComponent<UtilityFighterAI>(out var brain)) brain.enabled = false;
                agent.enabled = true;
            }
            EditorUtility.SetDirty(behavior);
            EditorUtility.SetDirty(agent);
            return agent;
        }

        public static void ConfigureInference(GameObject root, FighterCombat enemy, Collider2D floor,
            RoundController round, AIMatchModes modes)
        {
            var agent = ConfigureAgent(root, enemy, floor, round, false, 1);
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>("Assets/AI/Models/SmashPixelRL.onnx");
            modes.ConfigureLearned(agent, model);
        }

        public static void Prepare()
        {
            const string source = "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity";
            var scene = EditorSceneManager.OpenScene(source);
            var actors = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .OrderBy(f => f.PlayerIndex).ToArray();
            var round = Object.FindFirstObjectByType<RoundController>();
            var modes = round.GetComponent<AIMatchModes>();
            if (modes != null) Object.DestroyImmediate(modes);
            var floor = GameObject.Find("StageCollision").GetComponent<Collider2D>();
            var agents = new SmashPixelAgent[2];
            for (int i = 0; i < 2; i++)
                agents[i] = ConfigureAgent(actors[i].gameObject, actors[1 - i], floor, round, true, i);
            if (!round.TryGetComponent<RLTrainingArena>(out var arena)) arena = round.gameObject.AddComponent<RLTrainingArena>();
            arena.Configure(agents, actors, round, floor);
            EditorSceneManager.SaveScene(scene, Scene, true);
        }

        [MenuItem("SmashPixel/AI/Play RL Training")]
        public static void Play()
        {
            EditorSceneManager.OpenScene(Scene);
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [MenuItem("SmashPixel/AI/Build RL Training Player")]
        public static void Build()
        {
            Prepare();
            Directory.CreateDirectory("Artifacts/Training");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Scene },
                locationPathName = "Artifacts/Training/SmashPixelTraining.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.InvalidOperationException("Training player build failed");
            Debug.Log("RL_TRAINING_PLAYER_READY");
        }
    }
}
