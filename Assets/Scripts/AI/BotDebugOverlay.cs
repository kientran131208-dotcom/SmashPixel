using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    // Read-only diagnostics. Disabling this view never changes policy decisions or combat.
    public sealed class BotDebugOverlay : MonoBehaviour
    {
        private sealed class FlightTrace
        {
            public readonly Vector2[] points = new Vector2[41];
            public int count;
            public float impact;
            public FighterCombat hit;
            public bool preview, botOwned;
        }
        private AIMatchModes modes;
        private Camera view;
        private readonly FlightTrace[] traces = new FlightTrace[10];
        private int traceCount;
        private float nextRefresh;
        private GUIStyle textStyle, labelStyle, buttonStyle;
        public bool Shown { get; set; } = true;
        public string PanelText { get; private set; } = "";
        public int TrajectoryCount => traceCount;
        public bool Available => modes != null && modes.Mode == OpponentMode.Utility && modes.Utility != null &&
            modes.Utility.isActiveAndEnabled && modes.Bot != null && !modes.Bot.RoundLocked &&
            (BattleMenu.Active == null || !BattleMenu.Active.IsOpen);
        public bool Visible => Shown && Available && !SkillHelpPanel.IsOpen;
        private void Awake()
        {
            modes = GetComponent<AIMatchModes>();
            for (int i = 0; i < traces.Length; i++) traces[i] = new FlightTrace();
        }
        private void Update()
        {
            if (Available && Keyboard.current != null && Application.isFocused && Keyboard.current.nKey.wasPressedThisFrame)
                Shown = !Shown;
            if (!Visible) { traceCount = 0; return; }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .1f;
            RefreshNow();
        }
        public void RefreshNow()
        {
            traceCount = 0;
            if (!Visible) { PanelText = ""; return; }
            view = Camera.main;
            foreach (var arrow in FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None))
            {
                if (!arrow.IsArrow || traceCount >= traces.Length - 2) continue;
                var trace = traces[traceCount++]; trace.preview = false; trace.botOwned = arrow.Owner == modes.Bot;
                trace.count = arrow.PredictTrajectory(trace.points, out trace.impact, out trace.hit);
            }
            AddBowPreview(modes.Bot);
            AddBowPreview(modes.Utility.Opponent);
            PanelText = BuildPanelText();
        }
        private void AddBowPreview(FighterCombat fighter)
        {
            if (fighter == null || fighter.CharacterIndex != 1 || !fighter.BowCharging || traceCount >= traces.Length) return;
            var trace = traces[traceCount++]; trace.preview = true; trace.botOwned = fighter == modes.Bot;
            trace.count = FighterProjectile.PreviewArrow(fighter, fighter.ArrowOrigin, fighter.BowDirection, fighter.BowCharge,
                trace.points, out trace.impact, out trace.hit);
        }
        private static string Seconds(float seconds) => seconds > .005f ? seconds.ToString("0.00") + "s" : "sẵn sàng";
        private static string StateName(FighterAIState state) => state == FighterAIState.Attack ? "TẤN CÔNG" :
            state == FighterAIState.Defend ? "PHÒNG THỦ" : state == FighterAIState.Recover ? "HỒI SÂN" :
            state == FighterAIState.Approach ? "TIẾP CẬN" : "CHỜ";
        private static string CombatState(FighterCombat fighter)
        {
            if (fighter == null) return "--";
            if (fighter.Stunned) return "Khựng " + fighter.HitstunRemaining.ToString("0.00") + "s";
            if (fighter.Captured) return "Bị bắt";
            if (fighter.BowCharging) return "Gồng cung " + (fighter.BowCharge * 100).ToString("0") + "%";
            if (fighter.StrongCharging) return "Gồng mạnh " + (fighter.StrongCharge * 100).ToString("0") + "%";
            if (fighter.MarioSkills != null && fighter.MarioSkills.Active)
                return fighter.MarioSkills.Current + " · " + fighter.MarioSkills.MoveRemaining.ToString("0.00") + "s";
            if (fighter.LinkSkills != null && fighter.LinkSkills.Active)
                return fighter.LinkSkills.Current + " · " + fighter.LinkSkills.MoveRemaining.ToString("0.00") + "s";
            var defense = fighter.GetComponent<FighterDefense>();
            if (defense.Dodging) return "Lăn / né";
            if (defense.Shielding) return "Giữ khiên";
            if (fighter.Attacking) return "Đang ra đòn / thu đòn";
            var motor = fighter.GetComponent<FighterMotor>();
            return motor.Crouching ? "Ngồi" : motor.Grounded ? "Trên đất" : "Trên không";
        }
        private string BuildPanelText()
        {
            var brain = modes.Utility; var bot = modes.Bot;
            var defense = bot.GetComponent<FighterDefense>(); var motor = bot.GetComponent<FighterMotor>();
            Vector2 delta = brain.Opponent != null ? brain.Opponent.transform.position - bot.transform.position : Vector3.zero;
            var b = new StringBuilder();
            b.AppendLine("BOT " + bot.CharacterName.ToUpperInvariant() + "  /  " + StateName(brain.State));
            b.AppendLine("Vừa chọn: " + brain.DecisionReason);
            b.AppendLine("Đối thủ: " + CombatState(brain.Opponent));
            b.AppendLine($"Khoảng cách {delta.magnitude:0.00}u · ΔX {delta.x:0.00} · ΔY {delta.y:0.00}");
            b.AppendLine($"Quyết định sau {brain.DecisionRemaining:0.00}s · phản ứng {brain.ReactionRemaining:0.00}s");
            b.AppendLine(float.IsPositiveInfinity(brain.ThreatImpactSeconds) ? "AI chưa báo nguy cơ đạn (ngưỡng 0,45s)" : $"AI ước tính đạn chạm sau ~{brain.ThreatImpactSeconds:0.00}s");
            b.AppendLine("Động tác: " + CombatState(bot));
            b.AppendLine("Hồi né: " + Seconds(defense.DodgeCooldownRemaining) + $" · Khiên {defense.ShieldHealth:0}%");
            b.AppendLine("Hồi sân: " + (bot.RecoveryAvailable ? "còn lượt" : "đã dùng") + " · Nhảy trên không: " + (!motor.AirJumpUsed ? "còn lượt" : "đã dùng"));
            b.AppendLine("Nhịp AI: special " + Seconds(brain.SpecialRemaining) + " · grab " + Seconds(brain.GrabRetryRemaining));
            if (bot.CharacterIndex == 1 && bot.LinkSkills != null)
            {
                var link = bot.LinkSkills;
                b.AppendLine("Bom " + Seconds(link.BombCooldownRemaining) + " · Boomerang " + Seconds(link.BoomerangCooldownRemaining));
                b.AppendLine("Tên bom " + Seconds(link.BombArrowCooldownRemaining) + (link.HoldingBomb ? $" · Ngòi {link.BombFuseRemaining:0.00}s" : ""));
            }
            else if (bot.MarioSkills != null)
                b.AppendLine("Chăn " + Seconds(bot.MarioSkills.CapeCooldownRemaining) + " · Spin " + Seconds(bot.MarioSkills.SpinCooldownRemaining));
            b.AppendLine(brain.HasUtilityScores ? $"Điểm vừa chấm: thường {brain.AttackScore:0.00} / mạnh {brain.StrongScore:0.00} / special {brain.SpecialScore:0.00} / grab {brain.GrabScore:0.00}" : "Ưu tiên tình huống; không chấm utility lúc này");
            b.AppendLine("Hồi xong vẫn cần hết khựng / động tác.");
            b.Append("Đường tên: ước tính nếu giữ vị trí, trước va chạm đầu.");
            return b.ToString();
        }
        private Vector2 ScreenPoint(Vector2 world)
        {
            Vector3 p = view.WorldToViewportPoint(world);
            return new Vector2(p.x * 1280, (1 - p.y) * 720);
        }
        private static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
        }
        private static void Line(Vector2 a, Vector2 b, Color color, float width = 1.5f)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < .01f) return;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg), Vector3.one);
            Fill(new Rect(0, -width * .5f, delta.magnitude, width), color); GUI.matrix = old;
        }
        private void Label(Vector2 point, string text, Color color, float width = 170)
        {
            Rect r = new Rect(Mathf.Clamp(point.x - width * .5f, 4, 1276 - width), Mathf.Clamp(point.y, 4, 692), width, 24);
            Fill(r, new Color(.025f, .04f, .07f, .85f));
            Color old = GUI.color; GUI.color = color; GUI.Label(r, text, labelStyle); GUI.color = old;
        }
        private void DrawWorld()
        {
            var bot = modes.Bot; var opponent = modes.Utility.Opponent;
            Color cyan = new Color(.3f, .95f, 1, .9f);
            if (opponent != null)
            {
                Vector2 a = ScreenPoint((Vector2)bot.transform.position + Vector2.up * .65f);
                Vector2 b = ScreenPoint((Vector2)opponent.transform.position + Vector2.up * .65f);
                Vector2 corner = new Vector2(b.x, a.y);
                Line(a, b, cyan); Line(a, corner, new Color(.3f,.95f,1,.35f), 1); Line(corner, b, new Color(.3f,.95f,1,.35f), 1);
                Label((a + b) * .5f + Vector2.up * -32, Vector2.Distance(bot.transform.position, opponent.transform.position).ToString("0.00") + "u", cyan, 90);
                if (modes.Utility.Stage != null)
                {
                    Bounds stage = modes.Utility.Stage.bounds;
                    float edge = Mathf.Abs(bot.transform.position.x - stage.min.x) < Mathf.Abs(bot.transform.position.x - stage.max.x) ? stage.min.x : stage.max.x;
                    Vector2 e = ScreenPoint(new Vector2(edge, stage.max.y)); Vector2 feet = ScreenPoint(bot.transform.position);
                    Color edgeColor = Mathf.Abs(bot.transform.position.x - edge) < 1 ? Color.red : new Color(.7f,.75f,.8f,.5f);
                    Line(feet + Vector2.down * 10, e + Vector2.down * 10, edgeColor, 1);
                    Label((feet + e) * .5f + Vector2.down * 13, "Mép " + Mathf.Abs(bot.transform.position.x - edge).ToString("0.00") + "u", edgeColor, 100);
                }
            }
            for (int i = 0; i < traceCount; i++)
            {
                var trace = traces[i]; if (trace.count < 2) continue;
                Color color = trace.preview ? new Color(.95f,.85f,.3f,.75f) : trace.botOwned ? cyan : new Color(1,.4f,.3f,.95f);
                for (int j = 1; j < trace.count; j++)
                    if (!trace.preview || j % 2 != 0) Line(ScreenPoint(trace.points[j - 1]), ScreenPoint(trace.points[j]), color, 2);
                Vector2 end = ScreenPoint(trace.points[trace.count - 1]);
                Line(end - Vector2.one * 4, end + Vector2.one * 4, color);
                Line(end + new Vector2(-4,4), end + new Vector2(4,-4), color);
                string caption = trace.preview ? "Nếu thả: " : "Tên: ";
                caption += float.IsPositiveInfinity(trace.impact) ? "quỹ đạo dự báo" : (trace.hit != null ? trace.hit.CharacterName : "sân") + $" ~{trace.impact:0.00}s";
                Label(end + Vector2.up * -30, caption, color, 185);
            }
            var decision = bot.GetComponent<FighterAgentControl>().LastDecision;
            if (Mathf.Abs(decision.Move) > .01f)
            {
                Vector2 a = ScreenPoint((Vector2)bot.transform.position + Vector2.up * 1.45f);
                Vector2 b = a + new Vector2(decision.Move * 45, decision.Jump ? -30 : 0);
                Line(a, b, Color.green, 2); Line(b, b + new Vector2(-Mathf.Sign(decision.Move) * 8, -6), Color.green, 2);
                Line(b, b + new Vector2(-Mathf.Sign(decision.Move) * 8, 6), Color.green, 2);
            }
        }
        private void OnGUI()
        {
            if (!Available || SkillHelpPanel.IsOpen) return;
            if (textStyle == null)
            {
                textStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = false };
                textStyle.normal.textColor = new Color(.93f,.96f,1);
                labelStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 14 };
                buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            }
            Matrix4x4 old = GUI.matrix; Color oldColor = GUI.color; int oldDepth = GUI.depth;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1)); GUI.depth = -40;
            if (GUI.Button(new Rect(1035, 14, 230, 30), Shown ? "N · ẨN BOT DEBUG" : "N · HIỆN BOT DEBUG", buttonStyle)) Shown = !Shown;
            if (Visible && view != null)
            {
                DrawWorld();
                float height = textStyle.CalcHeight(new GUIContent(PanelText), 322) + 20;
                Rect panel = new Rect(928, 106, 340, height);
                Fill(panel, new Color(.02f,.035f,.065f,.91f)); Fill(new Rect(panel.x, panel.y, 3, panel.height), new Color(.25f,.9f,1));
                GUI.Label(new Rect(panel.x + 10, panel.y + 8, 322, height - 12), PanelText, textStyle);
            }
            GUI.depth = oldDepth; GUI.color = oldColor; GUI.matrix = old;
        }
    }
}
