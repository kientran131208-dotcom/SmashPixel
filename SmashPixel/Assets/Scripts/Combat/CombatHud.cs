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
            fighters = FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            round = FindFirstObjectByType<RoundController>();
        }
        private static void Patch(Rect box, Texture texture, Rect pixels)
        {
            GUI.DrawTextureWithTexCoords(box, texture, new Rect(pixels.x / texture.width,
                1 - pixels.yMax / texture.height, pixels.width / texture.width, pixels.height / texture.height));
        }
        private void OnGUI()
        {
            if (BattleMenu.Active != null && BattleMenu.Active.IsOpen) return;
            if (round != null && round.Finished) return;
            if (fighters == null || counters == null || counters.Length < 10) return;
            EnsureMasks();
            if (digitMasks == null) return;
            Matrix4x4 oldMatrix = GUI.matrix;
            Color oldColor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
                new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            foreach (var fighter in fighters)
            {
                if (fighter == null) continue;
                bool first = fighter.PlayerIndex == 0;
                float x = first ? 230 : 800;
                if (round != null) GUI.Label(new Rect(x + 5, 565, 220, 25),
                    "STOCKS  " + round.Stocks(fighter.PlayerIndex),
                    new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold });
                GUI.color = new Color(0.03f, 0.03f, 0.06f, 0.85f);
                GUI.DrawTexture(new Rect(x, 590, 250, 110), Texture2D.whiteTexture);
                GUI.color = Color.white;
                var portrait = fighter.CharacterIndex == 0 ? mario : link;
                if (portrait != null) GUI.DrawTexture(new Rect(x, 584, 108, 108), portrait, ScaleMode.ScaleAndCrop);
                GUI.color = first ? new Color(0.85f, 0.08f, 0.12f) : new Color(0.08f, 0.35f, 0.85f);
                GUI.DrawTexture(new Rect(x, 676, 250, 24), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 9, 676, 230, 24), fighter.CharacterName,
                    new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold });

                if (fighter.StrongCharging)
                {
                    GUI.color = new Color(.1f, .1f, .1f, .9f);
                    GUI.DrawTexture(new Rect(x, 490, 250, 6), Texture2D.whiteTexture);
                    GUI.color = new Color(1, .8f, .15f);
                    GUI.DrawTexture(new Rect(x, 490, 250 * fighter.StrongCharge, 6), Texture2D.whiteTexture);
                    GUI.Label(new Rect(x, 466, 290, 24), fighter.StrongCharge >= 1 ? "FULL CHARGE" : "CHARGING",
                        new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold });
                    GUI.color = Color.white;
                }
                var defense = fighter.GetComponent<FighterDefense>();
                if (defense != null)
                {
                    GUI.color = new Color(.08f, .08f, .12f);
                    GUI.DrawTexture(new Rect(x, 704, 250, 7), Texture2D.whiteTexture);
                    GUI.color = defense.ShieldBroken ? Color.yellow : first ? new Color(1, .3f, .35f) : Color.cyan;
                    GUI.DrawTexture(new Rect(x, 704, 250 * defense.ShieldHealth / 100, 7), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    if (defense.ShieldBroken)
                        GUI.Label(new Rect(x, 515, 280, 22), "SHIELD BREAK",
                            new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold });
                }
                string value = Mathf.Clamp(Mathf.FloorToInt(fighter.Damage), 0, 999).ToString();
                float digitWidth = value.Length == 3 ? 34 : 45;
                float start = x + 108;
                GUI.color = DamageTint(fighter.Damage);
                for (int i = 0; i < value.Length; i++)
                {
                    int digit = value[i] - '0';
                    Rect region = digit == 0 ? new Rect(0, 0, 128, 167) : digit == 1 ? new Rect(156, 22, 92, 168) : new Rect(149, 22, 122, 168);
                    Patch(new Rect(start + i * digitWidth, 606, digitWidth, 62), digitMasks[digit], region);
                }
                Patch(new Rect(start + value.Length * digitWidth, 641, 28, 28), digitMasks[0], new Rect(129, 94, 69, 73));
                GUI.color = Color.white;
            }
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }
    }
}
