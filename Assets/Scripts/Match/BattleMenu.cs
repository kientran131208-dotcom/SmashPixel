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
        [SerializeField] private Texture2D titleReference;
        [SerializeField] private Texture2D sharpLogo;
        public void ConfigureSharpLogo(Texture2D logo) => sharpLogo = logo;
        [SerializeField] private int activeSlot;
        public void ConfigureTitle(Texture2D title) => titleReference = title;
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
        private const float TitleTransitionSeconds = .26f;
        private static readonly Rect TitleArea = new Rect(0, 0, 1280, 720);
        private static readonly Rect PlayArea = new Rect(530, 518, 220, 116);
        private Texture2D arcadeTitle;
        private Texture selectionArt, selectionOptions;
        private Material titleEffects;
        private RenderTexture titleFrame;
        private float titleConfirmedAt = -1;
        public static BattleMenu Active { get; private set; }
        public bool IsOpen => page != BattleMenuPage.Battle;
        public BattleMenuPage Page => page;
        public OpponentMode SelectedMode => selectedMode;
        public int SelectedCharacter(int slot) => slot == 0 ? firstCharacter : secondCharacter;
        private void OnEnable() => Active = this;
        private void OnDisable() { if (Active == this) Active = null; }
        private void OnDestroy()
        {
            if (titleFrame != null) Destroy(titleFrame);
            if (titleEffects != null) Destroy(titleEffects);
            if (selectionArt is RenderTexture art) Destroy(art);
            if (selectionOptions is RenderTexture options) Destroy(options);
        }
        private void Start()
        {
            arcadeTitle = Resources.Load<Texture2D>("ArcadeTitle");
            selectionArt = Resources.Load<Texture2D>("ArcadeSelection");
            selectionOptions = Resources.Load<Texture2D>("ArcadeSelectionOptions");
            var shader = Resources.Load<Shader>("ArcadeTitleEffects");
            if (arcadeTitle != null && shader != null && shader.isSupported && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                titleEffects = new Material(shader);
                titleFrame = new RenderTexture(arcadeTitle.width, arcadeTitle.height, 0,
                    RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
                selectionArt = PrepareSelectionTexture(selectionArt);
                selectionOptions = PrepareSelectionTexture(selectionOptions);
            }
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
        private Texture PrepareSelectionTexture(Texture source)
        {
            var display = new RenderTexture(source.width, source.height, 0,
                RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
            {
                filterMode = source.filterMode,
                wrapMode = TextureWrapMode.Clamp
            };
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, display, titleEffects, 1);
            RenderTexture.active = previous;
            return display;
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
            titleConfirmedAt = -1;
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
        public void ConfirmTitle()
        {
            if (page == BattleMenuPage.Title && titleConfirmedAt < 0)
                titleConfirmedAt = Time.unscaledTime;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (page == BattleMenuPage.Title)
            {
                if (titleConfirmedAt >= 0 && Time.unscaledTime - titleConfirmedAt >= TitleTransitionSeconds)
                    OpenSelection();
                else if (keyboard != null && Application.isFocused &&
                    (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                    ConfirmTitle();
                return;
            }
            if (keyboard == null || !Application.isFocused) return;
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
        private static void Slice(Rect area, Texture texture, Rect pixels)
        {
            GUI.DrawTextureWithTexCoords(area, texture, new Rect(pixels.x / texture.width,
                1 - pixels.yMax / texture.height, pixels.width / texture.width, pixels.height / texture.height));
        }
        private static bool Hit(Rect rect) => GUI.Button(rect, GUIContent.none, GUIStyle.none);
        private void Showcase(Rect area, int character, bool flip)
        {
            if (templates == null || templates.Length != 2) return;
            var sprite = templates[character].GetComponentInChildren<SpriteIdlePlayer>(true).StandingPose;
            if (sprite == null) return;
            // Both models use 192px cells; Link now uses the original SSF2 model.
            Rect crop = character == 0 ? (templates[character].MarioArt?.Find("idle")?.crop ?? new Rect(85, 24, 24, 38)) : new Rect(77, 24, 38, 57);
            Rect uv = new Rect((sprite.rect.x + crop.x) / sprite.texture.width,
                (sprite.rect.y + crop.y) / sprite.texture.height, crop.width / sprite.texture.width, crop.height / sprite.texture.height);
            if (flip)
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }
            float width = area.height * crop.width / crop.height;
            GUI.DrawTextureWithTexCoords(new Rect(area.center.x - width / 2, area.y, width, area.height), sprite.texture, uv);
        }
        // Coordinates are measured in the approved selection artwork's pixels.
        private static Rect SelectionArea(float x, float y, float width, float height)
            => new Rect(x * (1280f / 1672), y * (720f / 941), width * (1280f / 1672), height * (720f / 941));

        private void SelectionOption(float x, float y, Rect source)
            => Slice(SelectionArea(x, y, source.width, source.height), selectionOptions, source);

        private void DrawSelectionPlayer(int slot)
        {
            bool second = slot == 1;
            int character = SelectedCharacter(slot);
            int x = second ? 502 : 48;
            var role = second
                ? (selectedMode == OpponentMode.Utility ? new Rect(115, 128, 128, 50) : new Rect(245, 128, 128, 50))
                : new Rect(0, 128, 113, 50);
            var name = character == 0 ? new Rect(0, 182, 166, 50) : new Rect(170, 182, 123, 50);
            float spriteHeight = character == 0 ? 304 : 325;
            Showcase(SelectionArea(x + 35, 775 - spriteHeight, 368, spriteHeight), character, second);
            SelectionOption(x + (second ? 64 : 56), 813, role);
            SelectionOption(x + 282 - name.width / 2, 813, name);
            if (activeSlot == slot) Fill(SelectionArea(x + 35, 795, 368, 5), Gold);

            var card = SelectionArea(x, 388, 438, 488);
            if (Hit(card)) activeSlot = slot;
        }

        private void DrawSelection()
        {
            if (Event.current.type == EventType.Repaint)
            {
                GUI.DrawTexture(TitleArea, selectionArt, ScaleMode.StretchToFill);
                if (selectedMode == OpponentMode.Local)
                    SelectionOption(151, 19, new Rect(0, 0, 392, 55));
                if (selectedInfiniteTime)
                    SelectionOption(1268, 430, new Rect(0, 56, 337, 70));
            }
            DrawSelectionPlayer(0);
            DrawSelectionPlayer(1);
            if (Hit(SelectionArea(261, 126, 210, 216))) SelectCharacter(activeSlot, 0);
            if (Hit(SelectionArea(477, 126, 212, 216))) SelectCharacter(activeSlot, 1);
            if (Hit(SelectionArea(150, 15, 399, 62)))
                SelectMode(selectedMode == OpponentMode.Utility ? OpponentMode.Local : OpponentMode.Utility);
            if (Hit(SelectionArea(998, 416, 624, 100))) SelectInfiniteTime(!selectedInfiniteTime);
            if (Hit(SelectionArea(981, 707, 663, 120))) StartBattle();
            if (Hit(SelectionArea(25, 13, 111, 63))) page = BattleMenuPage.Title;
        }

        private void DrawTitle()
        {
            if (arcadeTitle != null)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    Texture frame = arcadeTitle;
                    if (titleFrame != null)
                    {
                        float progress = Mathf.Clamp01((Time.unscaledTime - titleConfirmedAt) / TitleTransitionSeconds);
                        float flash = titleConfirmedAt < 0 ? 0 : Mathf.Sin(progress * Mathf.PI);
                        titleEffects.SetFloat("_Clock", Time.unscaledTime);
                        titleEffects.SetFloat("_PlayFlash", flash);
                        RenderTexture previous = RenderTexture.active;
                        Graphics.Blit(arcadeTitle, titleFrame, titleEffects, 0);
                        RenderTexture.active = previous;
                        frame = titleFrame;
                    }
                    GUI.DrawTexture(TitleArea, frame, ScaleMode.ScaleToFit);
                }
                if (Hit(PlayArea)) ConfirmTitle();
                return;
            }

            if (titleReference != null) GUI.DrawTexture(TitleArea, titleReference, ScaleMode.ScaleToFit);
            if (sharpLogo != null)
            {
                Fill(new Rect(0, 36, 1280, 517), new Color32(237, 237, 237, 255));
                GUI.DrawTexture(new Rect(220, 123, 850, 332), sharpLogo, ScaleMode.ScaleToFit);
                Fill(new Rect(0, 553, 1280, 34), Color.red);
                Label(new Rect(842, 553, 411, 34), "PRESS ENTER", 21, Color.white, TextAnchor.MiddleRight);
            }
            if (Hit(TitleArea)) ConfirmTitle();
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
                DrawTitle();
            }
            else
            {
                DrawSelection();
            }
            GUI.matrix = old;
            GUI.color = previous;
            GUI.depth = depth;
        }
    }
}
