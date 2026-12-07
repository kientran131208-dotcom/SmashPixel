using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    [RequireComponent(typeof(SpriteRenderer), typeof(SpriteIdlePlayer))]
    public sealed class FighterLocomotionSprites : MonoBehaviour
    {
        [SerializeField] private FighterMotor motor;
        [SerializeField] private Sprite standing, rising, falling;
        [SerializeField] private Sprite[] running;
        private SpriteRenderer spriteRenderer;
        private SpriteIdlePlayer entrance;
        private float runTime;

        public void Configure(FighterMotor source, Sprite stand, Sprite[] run, Sprite rise, Sprite fall)
        {
            motor = source;
            standing = stand;
            running = run;
            rising = rise;
            falling = fall;
        }

        public void CopyAppearanceFrom(FighterLocomotionSprites source)
            => Configure(motor, source.standing, source.running, source.rising, source.falling);

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            entrance = GetComponent<SpriteIdlePlayer>();
        }

        private void LateUpdate()
        {
            if (motor == null || entrance.CurrentFrameIndex >= 0 ||
                (motor.TryGetComponent<FighterCombat>(out var combat) && combat.Busy))
                return;

            Vector2 velocity = motor.Velocity;
            bool backwardJump = combat != null && combat.CharacterIndex == 1 && !motor.Grounded &&
                !combat.ExternalControl && Keyboard.current != null && FighterKeybinds.Read(Keyboard.current, combat.PlayerIndex).Modifier;
            if (Mathf.Abs(velocity.x) > 0.05f && !backwardJump)
                spriteRenderer.flipX = velocity.x < 0;

            if (!motor.Grounded)
            {
                runTime = 0;
                spriteRenderer.sprite = velocity.y > 0 ? rising : falling;
            }
            else if (Mathf.Abs(velocity.x) > 0.15f)
            {
                float fps = 12f * (combat != null ? combat.AnimationSpeed : 1f);
                runTime = (runTime + Time.deltaTime) % (running.Length / fps);
                spriteRenderer.sprite = running[(int)(runTime * fps) % running.Length];
            }
            else
            {
                runTime = 0;
                spriteRenderer.sprite = standing;
            }
        }
    }
}
