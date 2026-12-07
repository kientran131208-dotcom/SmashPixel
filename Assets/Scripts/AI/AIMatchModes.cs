using System.Collections;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using Unity.InferenceEngine;

namespace SmashPixel
{
    public enum OpponentMode { Local, Utility, ReinforcementLearning, Hybrid }

    [DefaultExecutionOrder(-300)]
    public sealed class AIMatchModes : MonoBehaviour
    {
        [SerializeField] private FighterCombat link;
        [SerializeField] private UtilityFighterAI utility;
        [SerializeField] private FighterAgentControl agent;
        [SerializeField] private KeyboardFighterInput keyboard;
        [SerializeField] private SmashPixelAgent learned;
        [SerializeField] private ModelAsset rlModel;
        public UtilityFighterAI Utility => utility;
        public FighterCombat Bot => link;
        private void Awake()
        {
            if (!TryGetComponent<BotDebugOverlay>(out _)) gameObject.AddComponent<BotDebugOverlay>();
        }
        public bool RLAvailable => false; // Paused until the next training phase.
        public void ConfigureLearned(SmashPixelAgent policy, ModelAsset model)
        { learned = policy; rlModel = model; }
        [field: SerializeField, HideInInspector] public OpponentMode Mode { get; private set; }
        public void Configure(FighterCombat fighter, UtilityFighterAI brain, FighterAgentControl input, KeyboardFighterInput human)
        { link = fighter; utility = brain; agent = input; keyboard = human; }

        // Gameplay runs exported policies locally. Training scenes omit this component.
        private void OnEnable()
        {
            CommunicatorFactory.Enabled = false;
            if (Application.isPlaying && Mode != OpponentMode.Local)
                StartCoroutine(RestoreControl());
        }
        private IEnumerator RestoreControl()
        {
            yield return null;
            if (!isActiveAndEnabled) yield break;
            Select(Mode, false);
            if (Mode != OpponentMode.ReinforcementLearning) yield break;
            yield return new WaitForSecondsRealtime(.5f);
            if (Mode == OpponentMode.ReinforcementLearning && learned != null && learned.enabled)
                Debug.Log($"SMASHPIXEL_RL_CONTROL_RESTORED decisions={learned.DecisionsReceived}");
        }
        private void Start() => Select(OpponentMode.Local, false);
        public bool Select(OpponentMode mode, bool restart = true)
        {
            // Learned modes become selectable once a trained policy is connected.
            if (mode == OpponentMode.Hybrid || (mode == OpponentMode.ReinforcementLearning && !RLAvailable)) return false;
            CommunicatorFactory.Enabled = false;
            if (learned != null)
            {
                if (!learned.TryGetComponent<FighterDecisionRequester>(out var requester))
                    requester = learned.gameObject.AddComponent<FighterDecisionRequester>();
                if (learned.TryGetComponent<DecisionRequester>(out var legacyRequester))
                    Destroy(legacyRequester);
                requester.enabled = false;
                learned.enabled = false;
            }
            utility.enabled = false;
            agent.Clear();
            Mode = mode;
            bool automated = mode != OpponentMode.Local;
            keyboard.enabled = !automated;
            link.ExternalControl = automated;
            link.GetComponent<FighterDefense>().ExternalControl = automated;
            link.GetComponent<FighterMotor>().SetInputSource(automated ? (FighterInputSource)agent : keyboard);
            utility.enabled = mode == OpponentMode.Utility;
            if (mode == OpponentMode.ReinforcementLearning)
            {
                var behavior = learned.GetComponent<BehaviorParameters>();
                behavior.Model = rlModel;
                behavior.InferenceDevice = InferenceDevice.Burst;
                behavior.BehaviorType = BehaviorType.InferenceOnly;
                learned.enabled = true;
                learned.GetComponent<FighterDecisionRequester>().enabled = true;
            }
            if (restart) GetComponent<RoundController>().Restart();
            return true;
        }
    }
}
