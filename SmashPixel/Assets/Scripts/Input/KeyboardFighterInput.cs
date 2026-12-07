using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    public sealed class KeyboardFighterInput : FighterInputSource
    {
        [SerializeField] private int playerIndex;
        private float move;
        private bool pendingJump, pendingDrop, crouchHeld;

        public void Configure(int index) => playerIndex = index;

        public static bool IsRecoveryChord(bool jumpHeld, bool strongHeld, bool jumpPressed, bool strongPressed)
            => jumpHeld && strongHeld && (jumpPressed || strongPressed);

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !Application.isFocused) { Clear(); return; }
            ApplyKeyboardState(FighterKeybinds.Read(keyboard, playerIndex));
        }
        public void ApplyKeyboardState(FighterKeyboardState input)
        {
            move = input.Horizontal;
            var combat = GetComponent<FighterCombat>();
            if ((combat.CharacterIndex == 1 || combat.MarioArt != null) && input.Modifier) move *= .45f;
            bool recovery = input.RecoveryPressed;
            if (recovery || input.SmashPressed(GetComponent<FighterMotor>().Grounded)) pendingJump = false;
            else pendingJump |= input.Up.Pressed;
            pendingDrop |= input.Down.Pressed;
            crouchHeld = input.Down.Held;
        }

        public override FighterCommand ConsumeCommand()
        {
            var command = new FighterCommand(move, pendingJump, pendingDrop, crouchHeld);
            pendingJump = false;
            pendingDrop = false;
            return command;
        }

        private void OnDisable() => Clear();
        private void OnApplicationFocus(bool focused) { if (!focused) Clear(); }
        private void Clear() { move = 0; crouchHeld = false; pendingJump = false; pendingDrop = false; }
    }
}
