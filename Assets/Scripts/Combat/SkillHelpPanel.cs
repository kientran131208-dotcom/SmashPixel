using UnityEngine;
using UnityEngine.InputSystem;
namespace SmashPixel
{
    public static class SkillHelpPanel
    {
        private static int frame = -1;
        public static bool IsOpen { get; private set; }
        public static int Player { get; private set; }
        public static void ReadKeys()
        {
            if (frame == Time.frameCount) return; frame = Time.frameCount;
            var keys = Keyboard.current; if (keys == null || !Application.isFocused) return;
            if (keys.mKey.wasPressedThisFrame) IsOpen = !IsOpen;
            if (IsOpen && keys.tabKey.wasPressedThisFrame) Player = 1 - Player;
        }
    }
}
