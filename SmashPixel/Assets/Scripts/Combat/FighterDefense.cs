using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(FighterCombat), typeof(FighterMotor))]
    public sealed class FighterDefense : MonoBehaviour
    {
        public const float RollSpeed = 6;
        public const float DodgeDuration = .4f;
        public const float DodgeInvulnerability = .22f;
        [SerializeField] private Sprite blockPose;
        [SerializeField] private Material ringMaterial;
        [SerializeField] private Sprite[] rollFrames, spotFrames, dizzyFrames;
        public void ConfigureNativeDodge(Sprite[] roll, Sprite[] spot, Sprite[] dizzy)
        { rollFrames = roll; spotFrames = spot; dizzyFrames = dizzy; }
        private FighterCombat combat;
        private FighterMotor motor;
        private SpriteRenderer visual;
        private LineRenderer ring;
        private Quaternion baseRotation;
        private Vector3 basePosition;
        [SerializeField] private Rect rollBounds = new Rect(-.35f, 0, .7f, 1);
        private CapsuleCollider2D bodyShape;
        private float dodgeStart = -100, nextDodge, brokenUntil, lastShieldUse;
        private int rollDirection;
        [field: SerializeField, HideInInspector] public bool ExternalControl { get; set; }
        public float ShieldHealth { get; private set; } = 100;
        public float DodgeCooldownRemaining => Mathf.Max(0, nextDodge - Time.time);
        public bool Shielding { get; private set; }
        public int DodgeDirection => rollDirection;
        public float DodgeElapsed => Time.time - dodgeStart;
        public bool Dodging => Time.time - dodgeStart < DodgeDuration;
        public bool DodgeInvulnerable => Dodging && Time.time - dodgeStart < DodgeInvulnerability;
        public bool ShieldBroken => Time.time < brokenUntil;
        public bool Active => Shielding || Dodging || ShieldBroken;
        public bool CanDodge => !combat.RoundLocked && !combat.Attacking && !combat.StrongCharging && !combat.Stunned &&
            !ShieldBroken && !Dodging && Time.time >= nextDodge && motor.Grounded && !combat.EntrancePlaying;

        public void Configure(Sprite pose, Material material, Rect opaqueBounds)
        {
            blockPose = pose;
            rollBounds = opaqueBounds;
            ringMaterial = material;
        }

        public void CopyAppearanceFrom(FighterDefense source)
        {
            Configure(source.blockPose, source.ringMaterial, source.rollBounds);
            ConfigureNativeDodge(source.rollFrames, source.spotFrames, source.dizzyFrames);
        }

        private void Awake()
        {
            combat = GetComponent<FighterCombat>();
            motor = GetComponent<FighterMotor>();
            visual = GetComponentInChildren<SpriteRenderer>();
            bodyShape = GetComponent<CapsuleCollider2D>();
            if (visual != null)
            {
                baseRotation = visual.transform.localRotation;
                basePosition = visual.transform.localPosition;
            }
        }

        public bool SetShield(bool held)
        {
            if (!held)
            {
                Shielding = false;
                return true;
            }
            if (Shielding) return true;
            if (!combat.CanStartAction || !motor.Grounded || ShieldHealth <= 0) return false;
            Shielding = true;
            lastShieldUse = Time.time;
            motor.ControlLocked = true;
            motor.Launch(new Vector2(0, motor.Velocity.y));
            return true;
        }

        public bool TryDodge(int direction)
        {
            if (combat.LinkSkills != null && combat.LinkSkills.Available)
            {
                if (combat.LinkSkills.LedgeWindow) return combat.LinkSkills.TryMove(LinkMove.LedgeRoll);
                if (combat.Stunned && motor.Grounded) return combat.LinkSkills.TryTech(direction);
                if (!motor.Grounded) return combat.LinkSkills.TryAirDodge(direction);
            }
            if (combat.MarioSkills != null && combat.MarioSkills.Available)
            {
                if (combat.MarioSkills.Current == MarioMove.LedgeHang) return combat.MarioSkills.TryMove(MarioMove.LedgeRoll, true);
                if (combat.Stunned && motor.Grounded) return combat.MarioSkills.TryTech(direction);
                if (!motor.Grounded) return combat.MarioSkills.TryAirDodge(direction);
            }
            if (!CanDodge) return false;
            Shielding = false;
            rollDirection = (int)Mathf.Sign(direction);
            if (direction == 0) rollDirection = 0;
            dodgeStart = Time.time;
            nextDodge = Time.time + .7f;
            motor.ControlLocked = true;
            motor.Launch(new Vector2(rollDirection * RollSpeed, motor.Velocity.y));
            return true;
        }

        public bool BlockHit(float damage)
        {
            if (!Shielding) return false;
            ShieldHealth = Mathf.Max(0, ShieldHealth - Mathf.Max(0, damage) * 3 - 5);
            lastShieldUse = Time.time;
            if (ShieldHealth <= 0) BreakShield();
            return true;
        }

        private void BreakShield()
        {
            ShieldHealth = 0;
            Shielding = false;
            brokenUntil = Time.time + 1.5f;
            motor.Launch(Vector2.zero);
        }

        private void Update()
        {
            if (ExternalControl) return;
            var keyboard = Keyboard.current;
            if (!Application.isFocused || keyboard == null)
                SetShield(false);
            else ApplyKeyboardState(FighterKeybinds.Read(keyboard, combat.PlayerIndex));
        }
        public void ApplyKeyboardState(FighterKeyboardState input)
        {
            SetShield(input.Shield.Held && !input.GrabPressed);
            if (input.DodgePressed(motor.Grounded, combat.CanLandingTech)) TryDodge(input.Horizontal);
        }

        private void FixedUpdate()
        {
            if (combat.RoundLocked) { CancelActions(); return; }
            if (Shielding)
            {
                if (!motor.Grounded || combat.Stunned) Shielding = false;
                else
                {
                    lastShieldUse = Time.time;
                    ShieldHealth = Mathf.Max(0, ShieldHealth - 12 * Time.fixedDeltaTime);
                    motor.Launch(new Vector2(0, motor.Velocity.y));
                    if (ShieldHealth <= 0) BreakShield();
                }
            }
            else if (!ShieldBroken && Time.time - lastShieldUse > .6f)
                ShieldHealth = Mathf.Min(100, ShieldHealth + 18 * Time.fixedDeltaTime);
            if (Dodging && !motor.Grounded)
            {
                Interrupt();
                motor.Launch(new Vector2(0, motor.Velocity.y));
            }
            if (Dodging)
                motor.Launch(new Vector2(rollDirection * RollSpeed, motor.Velocity.y));
            else if (rollDirection != 0)
            {
                rollDirection = 0;
                motor.Launch(new Vector2(0, motor.Velocity.y));
            }
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            if (Active)
            {
                Sprite[] native = ShieldBroken ? dizzyFrames : Dodging ? (rollDirection != 0 ? rollFrames : spotFrames) : null;
                if (native != null && native.Length > 0)
                    visual.sprite = native[Mathf.Min(native.Length - 1, (int)((ShieldBroken ? Mathf.Repeat(Time.time, 1) : DodgeElapsed / DodgeDuration) * native.Length))];
                else if (blockPose != null) visual.sprite = blockPose;
                visual.color = ShieldBroken ? new Color(1, .7f, .2f) :
                    Dodging ? new Color(1, 1, 1, DodgeInvulnerable ? .4f : .8f) : Color.white;
            }
            if (visual.transform != transform)
            {
                visual.transform.localRotation = baseRotation;
                visual.transform.localPosition = basePosition;
                if (Dodging && rollDirection != 0 && (rollFrames == null || rollFrames.Length == 0) && !(combat.LinkSkills != null && combat.LinkSkills.Available))
                {
                    var turn = Quaternion.Euler(0, 0, -rollDirection * 360 * (Time.time - dodgeStart) / DodgeDuration);
                    Vector3 center = rollBounds.center;
                    if (visual.flipX) center.x = -center.x;
                    center = Vector3.Scale(center, visual.transform.localScale);
                    visual.transform.localRotation = baseRotation * turn;
                    visual.transform.localPosition = basePosition + baseRotation * (center - turn * center);
                    float lowest = float.PositiveInfinity;
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i & 1) == 0 ? rollBounds.xMin : rollBounds.xMax;
                        float y = (i & 2) == 0 ? rollBounds.yMin : rollBounds.yMax;
                        Vector3 corner = visual.transform.TransformPoint(new Vector3(visual.flipX ? -x : x, y));
                        lowest = Mathf.Min(lowest, corner.y);
                    }
                    // The rectangle contains opaque pixels, excluding sheet padding.
                    Vector3 position = visual.transform.position;
                    position.y += bodyShape.bounds.min.y - lowest;
                    visual.transform.position = position;
                }
            }
            if (ring == null && ringMaterial != null)
            {
                var obj = new GameObject("Shield Ring", typeof(LineRenderer));
                obj.transform.SetParent(transform, false);
                obj.transform.localPosition = new Vector3(0, .55f, 0);
                ring = obj.GetComponent<LineRenderer>();
                ring.sharedMaterial = ringMaterial;
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = 24;
                ring.widthMultiplier = .035f;
                ring.sortingOrder = 30;
            }
            if (ring == null) return;
            ring.enabled = Shielding;
            if (!Shielding) return;
            float radius = .43f + .24f * ShieldHealth / 100;
            Color color = combat.PlayerIndex == 0 ? new Color(1, .25f, .3f) : new Color(.25f, .7f, 1);
            ring.startColor = ring.endColor = color;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2 / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius));
            }
        }

        public void Interrupt()
        {
            Shielding = false;
            dodgeStart = -100;
            rollDirection = 0;
            if (visual != null && visual.transform != transform)
            {
                visual.transform.localRotation = baseRotation;
                visual.transform.localPosition = basePosition;
            }
        }

        public void CancelActions()
        {
            Interrupt();
            brokenUntil = 0;
            if (ring != null) ring.enabled = false;
        }

        public void ResetDefense()
        {
            CancelActions();
            ShieldHealth = 100;
            nextDodge = lastShieldUse = 0;
        }

        private void OnDisable() => CancelActions();
    }
}
