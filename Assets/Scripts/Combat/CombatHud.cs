using UnityEngine;

namespace SmashPixel
{
    public sealed class CombatHud : MonoBehaviour
    {
        [SerializeField] private Texture2D[] counters;
        [SerializeField] private Texture2D mario, link;
        private FighterCombat[] fighters;
        private RoundController round;
        private RenderTexture[] digitMasks;
        private Texture2D portraits;
        private GUIStyle nameStyle, stockStyle, statusStyle;
        private const float CardWidth = 224;
        private const float CardTop = 617;
        private const float CardHeight = 88;
        private static readonly Color Panel = new Color32(10, 13, 23, 244);
        private static readonly Color Border = new Color32(44, 48, 64, 255);
        private static readonly Color MutedText = new Color32(195, 204, 219, 255);
        private static readonly Color RedAccent = new Color32(219, 57, 82, 255);
        private static readonly Color BlueAccent = new Color32(54, 154, 224, 255);
        private static readonly Color ChargeGold = new Color32(232, 184, 42, 255);
        public static Color DamageTint(float damage)
        {
            float value = float.IsNaN(damage) ? 0 : Mathf.Max(0, damage);
            Color yellow = new Color(1, .85f, .3f), orange = new Color(1, .42f, .1f), red = new Color(1, .12f, .12f);
            if (value < 30) return Color.Lerp(Color.white, yellow, value / 30);
            if (value < 70) return Color.Lerp(yellow, orange, (value - 30) / 40);
            if (value < 120) return Color.Lerp(orange, red, (value - 70) / 50);
            return red;
        }
        public Texture CounterMask(int digit)
        {
            EnsureMasks();
            return digitMasks != null && digit >= 0 && digit < digitMasks.Length ? digitMasks[digit] : null;
        }
        private void EnsureMasks()
        {
            if (digitMasks != null || counters == null || counters.Length < 10) return;
            var shader = Resources.Load<Shader>("CounterMask");
            if (shader == null) return;
            var material = new Material(shader);
            digitMasks = new RenderTexture[10];
            RenderTexture previous = RenderTexture.active;
            bool previousSrgb = GL.sRGBWrite;
            try
            {
                for (int i = 0; i < digitMasks.Length; i++)
                {
                    if (counters[i] == null) continue;
                    var source = counters[i];
                    var mask = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32)
                        { name = "CounterMask_" + i, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                    mask.Create(); Graphics.Blit(source, mask, material); digitMasks[i] = mask;
                }
            }
            finally { RenderTexture.active = previous; GL.sRGBWrite = previousSrgb; Destroy(material); }
        }
        private void ReleaseMasks()
        {
            if (digitMasks == null) return;
            foreach (var mask in digitMasks) if (mask != null) { mask.Release(); Destroy(mask); }
            digitMasks = null;
        }
        private void OnDestroy() => ReleaseMasks();
        public void Configure(Texture2D[] numbers, Texture2D marioPortrait, Texture2D linkPortrait)
        { ReleaseMasks(); counters = numbers; mario = marioPortrait; link = linkPortrait; }
        private void Start()
        {
            portraits = Resources.Load<Texture2D>("CombatHudPortraits");
            fighters = FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            round = FindFirstObjectByType<RoundController>();
        }
        private static void Patch(Rect box, Texture texture, Rect pixels)
        {
            GUI.DrawTextureWithTexCoords(box, texture, new Rect(pixels.x / texture.width,
                1 - pixels.yMax / texture.height, pixels.width / texture.width, pixels.height / texture.height));
        }
        private static GUIStyle HudText(int size, Color color, TextAnchor align) =>
            new GUIStyle(GUI.skin.label)
            {
                alignment = align,
                fontSize = size,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(),
                normal = { textColor = color }
            };

        private static void Fill(Rect box, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void Meter(Rect track, float amount, Color fill)
        {
            Fill(track, Border);
            track.width *= Mathf.Clamp01(amount);
            if (track.width > 0) Fill(track, fill);
        }

        private void DrawDamage(FighterCombat fighter, float x)
        {
            string value = Mathf.Clamp(Mathf.FloorToInt(fighter.Damage), 0, 999).ToString();
            const float digitWidth = 31;
            float right = x + 185;
            float start = right - value.Length * digitWidth;
            GUI.color = DamageTint(fighter.Damage);
            for (int i = 0; i < value.Length; i++)
            {
                int digit = value[i] - '0';
                if (digitMasks[digit] == null) continue;
                Rect region = digit == 0 ? new Rect(0, 0, 128, 167)
                    : digit == 1 ? new Rect(156, 22, 92, 168) : new Rect(149, 22, 122, 168);
                Patch(new Rect(start + i * digitWidth, CardTop + 28, digitWidth, 44), digitMasks[digit], region);
            }
            if (digitMasks[0] != null)
                Patch(new Rect(right, CardTop + 48, 23, 23), digitMasks[0], new Rect(129, 94, 69, 73));
            GUI.color = Color.white;
        }

        private void DrawPlayer(FighterCombat fighter)
        {
            bool first = fighter.PlayerIndex == 0;
            float x = first ? 234 : 822;
            Color accent = first ? RedAccent : BlueAccent;
            Fill(new Rect(x, CardTop, CardWidth, CardHeight), Border);
            Fill(new Rect(x + 1, CardTop + 1, CardWidth - 2, CardHeight - 2), Panel);
            Fill(new Rect(x + 8, CardTop + 8, 64, 64), accent);
            var portraitBox = new Rect(x + 10, CardTop + 10, 60, 60);
            if (portraits != null)
                Patch(portraitBox, portraits, new Rect(fighter.CharacterIndex == 0 ? 0 : 192, 0, 192, 192));
            else
            {
                var portrait = fighter.CharacterIndex == 0 ? mario : link;
                if (portrait != null) GUI.DrawTexture(portraitBox, portrait, ScaleMode.ScaleAndCrop);
            }

            GUI.Label(new Rect(x + 82, CardTop + 7, 72, 19), fighter.CharacterName, nameStyle);
            if (round != null)
                GUI.Label(new Rect(x + 153, CardTop + 7, 63, 19), "STOCKS " + round.Stocks(fighter.PlayerIndex), stockStyle);
            Fill(new Rect(x + 82, CardTop + 27, 134, 1), Border);
            DrawDamage(fighter, x);

            var defense = fighter.GetComponent<FighterDefense>();
            if (defense != null)
            {
                Meter(new Rect(x + 8, CardTop + 77, CardWidth - 16, 4), defense.ShieldHealth / 100,
                    defense.ShieldBroken ? ChargeGold : accent);
            }
            if (defense != null && defense.ShieldBroken)
                GUI.Label(new Rect(x, CardTop - 45, CardWidth, 19), "SHIELD BREAK", statusStyle);

            if (fighter.StrongCharging)
            {
                var chargeLabel = fighter.StrongCharge >= 1 ? "FULL CHARGE" : "CHARGING";
                Fill(new Rect(x, CardTop - 24, CardWidth, 20), Panel);
                GUI.Label(new Rect(x + 8, CardTop - 24, CardWidth - 16, 15), chargeLabel, statusStyle);
                Meter(new Rect(x + 8, CardTop - 9, CardWidth - 16, 3), fighter.StrongCharge, ChargeGold);
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (BattleMenu.Active != null && BattleMenu.Active.IsOpen) return;
            if (round != null && round.Finished) return;
            if (fighters == null || counters == null || counters.Length < 10) return;
            EnsureMasks();
            if (digitMasks == null) return;

            nameStyle ??= HudText(15, Color.white, TextAnchor.MiddleLeft);
            stockStyle ??= HudText(11, MutedText, TextAnchor.MiddleRight);
            statusStyle ??= HudText(12, ChargeGold, TextAnchor.MiddleCenter);

            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2,
                Screen.height - 720 * scale, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.color = Color.white;
            foreach (var fighter in fighters)
                if (fighter != null) DrawPlayer(fighter);
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }
    }
}
