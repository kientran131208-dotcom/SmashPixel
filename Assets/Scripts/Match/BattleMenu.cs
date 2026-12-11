using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    public enum BattleMenuPage { Title, Selection, Battle }

    // The menu scene retains the arena. Character templates contain art/data only and stay inactive.
    [DefaultExecutionOrder(300)]
    public sealed class BattleMenu : MonoBehaviour
    {
        [SerializeField] private Texture2D marioPortrait, linkPortrait;
        [SerializeField] private Texture2D titleReference, selectionReference;
        [SerializeField] private Texture2D sharpLogo;
        public void ConfigureSharpLogo(Texture2D logo) => sharpLogo = logo;
        [SerializeField] private int activeSlot;
        public void ConfigureReferences(Texture2D title, Texture2D selection)
        { titleReference = title; selectionReference = selection; }
        [SerializeField] private BattleMenuPage page;
        [SerializeField] private int firstCharacter, secondCharacter = 1;
        [SerializeField] private OpponentMode selectedMode = OpponentMode.Utility;
        [SerializeField] private FighterCombat[] fighters, templates;
        [SerializeField] private bool selectedInfiniteTime;
        public bool SelectedInfiniteTime => selectedInfiniteTime;
        public void SelectInfiniteTime(bool enabled) { if (IsOpen) selectedInfiniteTime = enabled; }
        private RoundController round;
        private AIMatchModes modes;
        private MatchState state;
        public static BattleMenu Active { get; private set; }
        public bool IsOpen => page != BattleMenuPage.Battle;
        public BattleMenuPage Page => page;
        public OpponentMode SelectedMode => selectedMode;
        public int SelectedCharacter(int slot) => slot == 0 ? firstCharacter : secondCharacter;
        public void Configure(Texture2D mario, Texture2D link) { marioPortrait = mario; linkPortrait = link; }
        private void OnEnable() => Active = this;
        private void OnDisable() { if (Active == this) Active = null; }
        private void Start()
        {
            round = GetComponent<RoundController>();
            modes = GetComponent<AIMatchModes>();
            state = GetComponent<MatchState>();
            fighters = FindObjectsByType<FighterCombat>(FindObjectsSortMode.None).OrderBy(f => f.PlayerIndex).ToArray();
            var holder = new GameObject("Character Templates");
            holder.SetActive(false);
            templates = fighters.Select(f => Instantiate(f.gameObject, holder.transform).GetComponent<FighterCombat>()).ToArray();
            OpenSelection();
            page = BattleMenuPage.Title;
        }
        public void SelectCharacter(int slot, int character)
        {
            if (slot < 0 || slot > 1 || character < 0 || character > 1 || !IsOpen) return;
            if (slot == 0) firstCharacter = character; else secondCharacter = character;
        }
        public void SelectMode(OpponentMode mode)
        {
            if (IsOpen && (mode == OpponentMode.Local || mode == OpponentMode.Utility)) selectedMode = mode;
        }
        public void OpenSelection()
        {
            if (fighters == null || fighters.Length != 2) return;
            modes.Select(OpponentMode.Local, false);
            state.ResetToPreview();
            GetComponent<MatchPresentation>()?.ClearEffects();
            foreach (var fighter in fighters)
            {
                fighter.StopActions();
                fighter.RoundLocked = true;
                fighter.GetComponent<Rigidbody2D>().simulated = false;
                fighter.GetComponent<KeyboardFighterInput>().enabled = false;
                fighter.GetComponent<FighterDefense>().ExternalControl = true;
                fighter.GetComponentInChildren<SpriteRenderer>().enabled = false;
            }
            page = BattleMenuPage.Selection;
        }
        public bool StartBattle()
        {
            if (!IsOpen || templates == null || templates.Length != 2) return false;
            for (int slot = 0; slot < 2; slot++)
            {
                var fighter = fighters[slot];
                var source = templates[SelectedCharacter(slot)];
                fighter.StopActions();
                fighter.CopyCharacterFrom(source);
                fighter.GetComponent<FighterMotor>().CopyCharacterTuningFrom(source.GetComponent<FighterMotor>());
                fighter.GetComponent<FighterDefense>().CopyAppearanceFrom(source.GetComponent<FighterDefense>());
                fighter.GetComponentInChildren<FighterLocomotionSprites>().CopyAppearanceFrom(
                    source.GetComponentInChildren<FighterLocomotionSprites>(true));
                fighter.GetComponentInChildren<SpriteIdlePlayer>().CopyAppearanceFrom(source.GetComponentInChildren<SpriteIdlePlayer>(true));
                var visual = fighter.GetComponentInChildren<SpriteRenderer>();
                visual.transform.localScale = source.GetComponentInChildren<SpriteRenderer>(true).transform.localScale;
                visual.flipX = slot == 1;
                visual.enabled = true;
                fighter.ExternalControl = false;
                fighter.GetComponent<FighterDefense>().ExternalControl = false;
                fighter.GetComponent<KeyboardFighterInput>().enabled = true;
                fighter.GetComponent<FighterMotor>().SetInputSource(fighter.GetComponent<KeyboardFighterInput>());
            }
            modes.Select(selectedMode, false);
            round.SetInfiniteTime(selectedInfiniteTime);
            round.Restart();
            page = BattleMenuPage.Battle;
            return true;
        }
        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !Application.isFocused) return;
            if (page == BattleMenuPage.Title)
            {
                if (keyboard.anyKey.wasPressedThisFrame) page = BattleMenuPage.Selection;
                return;
            }
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (page == BattleMenuPage.Battle) OpenSelection(); else page = BattleMenuPage.Title;
                return;
            }
            if (page != BattleMenuPage.Selection) return;
            if (keyboard.aKey.wasPressedThisFrame) firstCharacter = 0;
            if (keyboard.dKey.wasPressedThisFrame) firstCharacter = 1;
            if (keyboard.leftArrowKey.wasPressedThisFrame) secondCharacter = 0;
            if (keyboard.rightArrowKey.wasPressedThisFrame) secondCharacter = 1;
            if (keyboard.tabKey.wasPressedThisFrame)
                selectedMode = selectedMode == OpponentMode.Local ? OpponentMode.Utility : OpponentMode.Local;
            if (keyboard.tKey.wasPressedThisFrame) SelectInfiniteTime(!selectedInfiniteTime);
            if (keyboard.enterKey.wasPressedThisFrame) StartBattle();
        }
        private static readonly Color Ink = new Color32(17, 18, 23, 255);
        private static readonly Color Paper = new Color32(238, 237, 229, 255);
        private static readonly Color Red = new Color32(228, 35, 45, 255);
        private static readonly Color Blue = new Color32(33, 104, 229, 255);
        private static readonly Color Gold = new Color32(255, 211, 51, 255);
        private static void Fill(Rect r, Color color)
        { GUI.color = color; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }
        private static GUIStyle Text(int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
            => new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold,
                alignment = align, normal = { textColor = color } };
        private static void Label(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
            => GUI.Label(r, text, Text(size, color, align));
        private static bool Button(Rect r, string label, Color color, int size = 24)
        {
            Fill(new Rect(r.x + 4, r.y + 5, r.width, r.height), Ink);
            Fill(r, color);
            var style = Text(size, Ink, TextAnchor.MiddleCenter);
            style.hover.textColor = color == Red ? Color.white : Red;
            style.active.textColor = Color.white;
            return GUI.Button(r, label, style);
        }
        private void Portrait(Rect r, int character)
        {
            Texture2D texture = character == 0 ? marioPortrait : linkPortrait;
            if (texture != null) GUI.DrawTexture(r, texture, ScaleMode.ScaleAndCrop);
        }
        private static void Outline(Rect rect, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            for (int x = -2; x <= 2; x += 2)
                for (int y = -2; y <= 2; y += 2)
                    if (x != 0 || y != 0) Label(new Rect(rect.x + x, rect.y + y, rect.width, rect.height), text, size, Color.black, anchor);
            Label(rect, text, size, color, anchor);
        }
        private static void Slice(Rect area, Texture2D texture, Rect pixels)
        {
            GUI.DrawTextureWithTexCoords(area, texture, new Rect(pixels.x / texture.width,
                1 - pixels.yMax / texture.height, pixels.width / texture.width, pixels.height / texture.height));
        }
        private static bool Hit(Rect rect) => GUI.Button(rect, GUIContent.none, GUIStyle.none);
        private void RosterTile(int character, float x)
        {
            Rect box = new Rect(x, 116, 310, 230);
            Fill(new Rect(x - 5, 111, 320, 240), Gold);
            Portrait(box, character);
            Fill(new Rect(x, 305, 310, 41), new Color(0, 0, 0, .82f));
            Outline(new Rect(x + 10, 305, 290, 41), character == 0 ? "MARIO" : "LINK", 26, Color.white, TextAnchor.MiddleCenter);
            if (Hit(box)) SelectCharacter(activeSlot, character);
            if (firstCharacter == character)
            {
                Fill(new Rect(x + 9, 124, 65, 38), Red);
                Outline(new Rect(x + 9, 124, 65, 38), "P1", 25, Color.white, TextAnchor.MiddleCenter);
            }
            if (secondCharacter == character)
            {
                Fill(new Rect(x + 231, 124, 70, 38), selectedMode == OpponentMode.Utility ? Color.gray : Blue);
                Outline(new Rect(x + 231, 124, 70, 38), selectedMode == OpponentMode.Utility ? "CPU" : "P2", 23, Color.white, TextAnchor.MiddleCenter);
            }
        }
        private void Showcase(Rect area, int character)
        {
            if (templates == null || templates.Length != 2) return;
            var sprite = templates[character].GetComponentInChildren<SpriteIdlePlayer>(true).StandingPose;
            if (sprite == null) return;
            // Both models use 192px cells; Link now uses the original SSF2 model.
            Rect crop = character == 0 ? (templates[character].MarioArt?.Find("idle")?.crop ?? new Rect(85, 24, 24, 38)) : new Rect(77, 24, 38, 57);
            Rect uv = new Rect((sprite.rect.x + crop.x) / sprite.texture.width,
                (sprite.rect.y + crop.y) / sprite.texture.height, crop.width / sprite.texture.width, crop.height / sprite.texture.height);
            float width = area.height * crop.width / crop.height;
            GUI.DrawTextureWithTexCoords(new Rect(area.center.x - width / 2, area.y, width, area.height), sprite.texture, uv);
        }
        private void PlayerPanel(int slot)
        {
            float x = slot == 0 ? 22 : 650;
            int selected = SelectedCharacter(slot);
            bool cpu = slot == 1 && selectedMode == OpponentMode.Utility;
            Color color = slot == 0 ? Red : cpu ? new Color32(145, 145, 150, 255) : Blue;
            Fill(new Rect(x - 6, 449, 614, 242), activeSlot == slot ? Gold : Color.white);
            Fill(new Rect(x - 2, 453, 606, 234), Ink);
            for (int i = 0; i < 20; i++)
                Fill(new Rect(x + 3, 458 + i * 11, 596, 11), Color.Lerp(color * .65f, color, 1 - i / 24f));
            Showcase(new Rect(x + 3, 467, 242, 211), selected);
            Outline(new Rect(x + 264, 491, 325, 62), selected == 0 ? "Mario" : "Link", 49, Color.white, TextAnchor.MiddleRight);
            Fill(new Rect(x + 257, 560, 333, 37), new Color(0, 0, 0, .3f));
            Label(new Rect(x + 265, 560, 315, 37), cpu ? "UTILITY AI" : "PLAYER " + (slot + 1), 20, Color.white, TextAnchor.MiddleCenter);
            if (Hit(new Rect(x + 3, 458, 596, 141))) activeSlot = slot;
            if (Button(new Rect(x + 260, 610, 46, 48), "◀", Paper, 22)) { activeSlot = slot; SelectCharacter(slot, 1 - selected); }
            Fill(new Rect(x + 313, 608, 222, 52), Ink);
            Fill(new Rect(x + 317, 612, 214, 44), color);
            Outline(new Rect(x + 317, 612, 214, 44), slot == 0 ? "P1" : cpu ? "CPU" : "P2", 31, Color.white, TextAnchor.MiddleCenter);
            if (Hit(new Rect(x + 313, 608, 222, 52))) activeSlot = slot;
            if (Button(new Rect(x + 544, 610, 46, 48), "▶", Paper, 22)) { activeSlot = slot; SelectCharacter(slot, 1 - selected); }
        }
        private void OnGUI()
        {
            Matrix4x4 old = GUI.matrix;
            Color previous = GUI.color;
            int depth = GUI.depth;
            GUI.depth = -100;
            if (IsOpen)
            {
                // Fit the complete menu into any Game view aspect ratio without clipping the footer.
                Fill(new Rect(0, 0, Screen.width, Screen.height), Color.black);
                float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
                GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2,
                    (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            }
            else GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            if (page == BattleMenuPage.Battle)
            {
                if (Button(new Rect(18, 16, 180, 37), "MENU  [ESC]", Paper, 18)) OpenSelection();
            }
            else if (page == BattleMenuPage.Title)
            {
                Fill(new Rect(0, 0, 1280, 720), Color.black);
                if (titleReference != null) GUI.DrawTexture(new Rect(0, 0, 1280, 720), titleReference, ScaleMode.ScaleToFit);
                if (sharpLogo != null)
                {
                    Fill(new Rect(0, 36, 1280, 517), new Color32(237, 237, 237, 255));
                    GUI.DrawTexture(new Rect(220, 123, 850, 332), sharpLogo, ScaleMode.ScaleToFit);
                    Label(new Rect(1128, 45, 115, 20), "Ver. 7.0.0", 14, Color.gray, TextAnchor.MiddleRight);
                    Fill(new Rect(0, 553, 1280, 34), Color.red);
                    Label(new Rect(842, 553, 411, 34), "P R E S S  A N Y  B U T T O N", 21, Color.white, TextAnchor.MiddleRight);
                }
                if (Hit(new Rect(0, 0, 1280, 720))) page = BattleMenuPage.Selection;
            }
            else
            {
                Fill(new Rect(0, 0, 1280, 720), new Color32(13, 17, 22, 255));
                if (selectionReference != null)
                    Slice(new Rect(0, 0, 1280, 60), selectionReference, new Rect(10, 8, 486, 23));
                Fill(new Rect(234, 7, 429, 42), Gold);
                Label(new Rect(244, 7, 409, 42), selectedMode == OpponentMode.Utility ? "Solo Battle  ▾" : "Smash  •  2 Players  ▾", 25, Ink, TextAnchor.MiddleCenter);
                if (Hit(new Rect(234, 7, 429, 42)))
                    SelectMode(selectedMode == OpponentMode.Utility ? OpponentMode.Local : OpponentMode.Utility);
                if (Hit(new Rect(0, 0, 108, 60))) page = BattleMenuPage.Title;
                Label(new Rect(729, 12, 515, 32), "TAB  CHANGE MODE     •     ESC  BACK", 17, Color.white, TextAnchor.MiddleRight);
                RosterTile(0, 312); RosterTile(1, 658);
                if (Button(new Rect(930, 73, 320, 32), selectedInfiniteTime ? "TIME: ∞  [T]" : "TIME: 3 MIN  [T]", selectedInfiniteTime ? Gold : Paper, 17))
                    SelectInfiniteTime(!selectedInfiniteTime);
                Label(new Rect(30, 77, 1220, 26), "CHOOSE YOUR FIGHTER", 20, Color.white, TextAnchor.MiddleCenter);
                Label(new Rect(30, 359, 1220, 30), "A / D: P1     •     ← / →: P2", 17, Color.white, TextAnchor.MiddleCenter);
                if (Button(new Rect(310, 398, 660, 39), "READY TO FIGHT!   [ENTER]", Gold, 25)) StartBattle();
                PlayerPanel(0); PlayerPanel(1);
                Label(new Rect(25, 695, 1230, 23), "3 STOCKS  •  " + (selectedInfiniteTime ? "NO TIME LIMIT" : "3 MINUTES") + "     •     M: MOVE LIST", 15, Color.white, TextAnchor.MiddleCenter);
            }
            GUI.matrix = old;
            GUI.color = previous;
            GUI.depth = depth;
        }
    }
}
