using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    [RequireComponent(typeof(MatchState))]
    public sealed class RoundController : MonoBehaviour
    {
        [SerializeField, Min(1)] private int startingStocks = 3;
        [SerializeField, Min(1)] private float durationSeconds = 180;
        [SerializeField] private bool infiniteTime;
        public bool InfiniteTime => infiniteTime;
        public void SetInfiniteTime(bool enabled) => infiniteTime = enabled;
        public string TimerText
        {
            get
            {
                if (InfiniteTime) return "∞";
                int seconds = Mathf.CeilToInt(Remaining);
                return $"{seconds / 60:00}:{seconds % 60:00}";
            }
        }
        private FighterCombat[] fighters;
        private FighterMotor[] motors;
        private Rigidbody2D[] bodies;
        private MatchState state;
        private MatchPresentation presentation;
        private float finishedAt;
        [SerializeField, HideInInspector] private int[] stocks = new int[2];
        [SerializeField, HideInInspector] private bool[] pendingKO = new bool[2];
        [field: SerializeField, HideInInspector] public float Remaining { get; private set; }
        [field: SerializeField, HideInInspector] public int Winner { get; private set; } = -1;
        public bool Finished => state != null && state.Phase == MatchPhase.Results;
        public int Stocks(int player) => stocks[player];
        private void Start()
        {
            fighters = FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                .OrderBy(f => f.PlayerIndex).ToArray();
            if (fighters.Length != 2 || fighters[0].PlayerIndex != 0 || fighters[1].PlayerIndex != 1)
                throw new InvalidOperationException("Round requires two player slots");
            state = GetComponent<MatchState>();
            presentation = GetComponent<MatchPresentation>();
            motors = fighters.Select(f => f.GetComponent<FighterMotor>()).ToArray();
            bodies = fighters.Select(f => f.GetComponent<Rigidbody2D>()).ToArray();
            BindKOEvents();
            Restart();
        }
        private void OnEnable()
        {
            // Unity does not restore event delegates after a script/domain reload.
            // Object references and the live round state survive hot reload.
            BindKOEvents();
        }
        private void BindKOEvents()
        {
            if (motors == null || motors.Length != 2) return;
            motors[0].Respawned -= MarioKO;
            motors[1].Respawned -= LinkKO;
            motors[0].Respawned += MarioKO;
            motors[1].Respawned += LinkKO;
        }
        private void MarioKO() => QueueKO(0);
        private void LinkKO() => QueueKO(1);
        private void QueueKO(int player)
        {
            if (Finished || pendingKO[player]) return;
            pendingKO[player] = true;
            presentation?.ShowKO(motors[player].LastKOPosition);
        }
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (Finished && Application.isFocused && keyboard != null && keyboard.rKey.wasPressedThisFrame)
                Restart();
        }
        private void LateUpdate() => Advance(Time.deltaTime);
        public void Advance(float seconds)
        {
            if (state == null || state.Phase != MatchPhase.Playing) return;
            for (int i = 0; i < 2; i++)
            {
                if (!pendingKO[i]) continue;
                pendingKO[i] = false;
                stocks[i] = Mathf.Max(0, stocks[i] - 1);
                if (stocks[i] > 0) fighters[i].ProtectRespawn();
            }
            // Resolve both KOs together, so simultaneous final KOs produce a draw.
            if (stocks[0] == 0 || stocks[1] == 0)
            {
                Finish(stocks[0] == stocks[1] ? -1 : stocks[0] > 0 ? 0 : 1);
                return;
            }
            if (InfiniteTime) return; // Stock loss still resolves above, including simultaneous final KOs.
            Remaining = Mathf.Max(0, Remaining - Mathf.Max(0, seconds));
            if (Remaining > 0) return;
            int comparison = stocks[0].CompareTo(stocks[1]);
            if (comparison == 0) comparison = fighters[1].Damage.CompareTo(fighters[0].Damage);
            Finish(comparison == 0 ? -1 : comparison > 0 ? 0 : 1);
        }
        private void Finish(int winner)
        {
            Winner = winner;
            finishedAt = Time.unscaledTime;
            state.EndMatch();
            for (int i = 0; i < 2; i++)
            {
                fighters[i].StopActions();
                fighters[i].RoundLocked = true;
                bodies[i].linearVelocity = Vector2.zero;
                bodies[i].simulated = false;
            }
        }
        public void Restart()
        {
            if (state == null) return;
            Winner = -1;
            presentation?.ClearEffects();
            Remaining = durationSeconds;
            for (int i = 0; i < 2; i++)
            {
                pendingKO[i] = false;
                stocks[i] = startingStocks;
                fighters[i].RoundLocked = false;
                bodies[i].simulated = true;
                motors[i].ResetToSpawn();
                fighters[i].GetComponentInChildren<SpriteIdlePlayer>()?.ReplayEntrance();
            }
            state.ResetToPreview();
            state.StartMatch();
        }
        private void OnDisable()
        {
            if (motors == null) return;
            if (motors[0] != null) motors[0].Respawned -= MarioKO;
            if (motors[1] != null) motors[1].Respawned -= LinkKO;
        }
        private void OnGUI()
        {
            if (state == null || (BattleMenu.Active != null && BattleMenu.Active.IsOpen)) return;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            int oldDepth = GUI.depth;
            GUI.depth = -20;
            if (Finished)
            {
                if (presentation != null && presentation.DrawResults(Winner, Time.unscaledTime - finishedAt)) Restart();
                else if (presentation == null && GUI.Button(new Rect(390, 260, 500, 100), "GAME OVER — PLAY AGAIN")) Restart();
            }
            else
            {
                GUI.Box(new Rect(553, 20, 174, 46), TimerText,
                    new GUIStyle(GUI.skin.box) { fontSize = InfiniteTime ? 36 : 28, fontStyle = FontStyle.Bold });
            }
            GUI.depth = oldDepth;
            GUI.matrix = old;
        }
    }
}
