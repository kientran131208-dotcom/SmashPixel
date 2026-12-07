using UnityEngine;

namespace SmashPixel
{
    public readonly struct FighterCommand
    {
        public readonly float Move;
        public readonly bool JumpPressed;
        public readonly bool DropPressed;
        public readonly bool CrouchHeld;
        public FighterCommand(float move, bool jumpPressed, bool dropPressed = false, bool crouchHeld = false)
        {
            Move = Mathf.Clamp(move, -1, 1);
            JumpPressed = jumpPressed;
            DropPressed = dropPressed;
            CrouchHeld = crouchHeld;
        }
    }

    // Human input and later AI both provide the same command to the motor.
    public abstract class FighterInputSource : MonoBehaviour
    {
        public abstract FighterCommand ConsumeCommand();
    }
}
