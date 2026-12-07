using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SmashPixel
{
    public readonly struct FighterButton
    {
        public readonly bool Held, Pressed;
        public FighterButton(KeyControl key, KeyControl alternative = null)
        {
            Held = key.isPressed || (alternative != null && alternative.isPressed);
            Pressed = key.wasPressedThisFrame || (alternative != null && alternative.wasPressedThisFrame);
        }
    }
    public readonly struct FighterKeyboardState
    {
        public readonly FighterButton Left, Right, Up, Down, Attack, Special, Shield, Grab, Taunt;
        public readonly bool Modifier;
        public FighterKeyboardState(Keyboard keys, int player)
        {
            bool first = player == 0;
            Left = new FighterButton(first ? keys.aKey : keys.leftArrowKey);
            Right = new FighterButton(first ? keys.dKey : keys.rightArrowKey);
            Up = new FighterButton(first ? keys.wKey : keys.upArrowKey);
            Down = new FighterButton(first ? keys.sKey : keys.downArrowKey);
            Attack = new FighterButton(first ? keys.pKey : keys.jKey, first ? null : keys.numpad3Key);
            Special = new FighterButton(first ? keys.oKey : keys.kKey, first ? null : keys.numpad2Key);
            Shield = new FighterButton(first ? keys.iKey : keys.lKey, first ? null : keys.numpad1Key);
            Grab = new FighterButton(first ? keys.uKey : keys.hKey);
            Taunt = new FighterButton(first ? keys.digit1Key : keys.digit2Key, first ? null : keys.numpad4Key);
            Modifier = (first ? keys.leftShiftKey : keys.rightShiftKey).isPressed;
        }
        public int Horizontal => (Right.Held ? 1 : 0) - (Left.Held ? 1 : 0);
        public Vector2 Aim => new Vector2(Horizontal, (Up.Held ? 1 : 0) - (Down.Held ? 1 : 0));
        public bool DirectionPressed => Left.Pressed || Right.Pressed || Up.Pressed || Down.Pressed;
        public bool GrabPressed => Grab.Pressed || (Shield.Held && Attack.Pressed);
        public bool StrongChordPressed => Attack.Held && Special.Held && (Attack.Pressed || Special.Pressed);
        public bool RecoveryPressed => !Modifier && Up.Held && Special.Held && (Up.Pressed || Special.Pressed);
        public bool SmashPressed(bool grounded) => !Shield.Held && (StrongChordPressed ||
            (grounded && !Modifier && Attack.Pressed && DirectionPressed));
        public bool DodgePressed(bool grounded, bool canTech) => Shield.Held &&
            ((Shield.Pressed && (!grounded || canTech || Down.Held || Horizontal != 0)) ||
             Left.Pressed || Right.Pressed || Down.Pressed);
    }
    public static class FighterKeybinds
    {
        public static FighterKeyboardState Read(Keyboard keyboard, int player) => new FighterKeyboardState(keyboard, player);
    }
}
