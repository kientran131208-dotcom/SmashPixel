using UnityEngine;

namespace SmashPixel
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    public sealed class FighterMotor : MonoBehaviour
    {
        [SerializeField] private FighterInputSource inputSource;
        [SerializeField] private FighterTuning tuning;
        [SerializeField] private LayerMask groundLayers;
        [SerializeField] private Rect stageBounds;
        private Rigidbody2D body;
        private CapsuleCollider2D shape;
        private Vector2 standingSize, standingOffset;
        private bool controlLocked;
        public const float CrouchHeightRatio = .55f;
        private void SetCrouching(bool crouching)
        {
            Crouching = crouching;
            if (shape == null) return;
            float height = crouching ? Mathf.Max(standingSize.x, standingSize.y * CrouchHeightRatio) : standingSize.y;
            Vector2 size = new Vector2(standingSize.x, height);
            Vector2 offset = standingOffset - Vector2.up * ((standingSize.y - height) * .5f);
            // Keep the feet and ground probe fixed; do not rebuild contacts on every held tick.
            if (shape.size != size) shape.size = size;
            if (shape.offset != offset) shape.offset = offset;
        }
        public void ClearCrouch() => SetCrouching(false);
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private Vector2 spawn;
        [SerializeField, HideInInspector] private bool airJumpUsed;
        private Collider2D dropPlatform;
        private bool airSuspended;
        private float gravityBeforeSuspension;
        public void SetAirSuspended(bool suspended)
        {
            if (body == null || airSuspended == suspended) return;
            airSuspended = suspended;
            if (suspended) ClearCrouch();
            if (suspended)
            {
                gravityBeforeSuspension = body.gravityScale;
                body.gravityScale = 0;
                body.linearVelocity = Vector2.zero;
            }
            else body.gravityScale = tuning != null ? tuning.gravityScale : gravityBeforeSuspension;
        }
        // Scripted ledge travel clears the vertical wall before moving over the floor.
        // MovePosition on a dynamic body can be stopped by that wall during a diagonal climb.
        public void GetLedgePositions(Bounds floor, int toward, out Vector2 outside, out Vector2 inside)
        {
            float edge = toward > 0 ? floor.min.x : floor.max.x;
            float clearance = Mathf.Max(.35f, shape.size.x * Mathf.Abs(transform.lossyScale.x) * .5f + .06f);
            float footOffset = shape.offset.y * transform.lossyScale.y - shape.size.y * Mathf.Abs(transform.lossyScale.y) * .5f;
            float standingY = floor.max.y - footOffset + .04f;
            outside = new Vector2(edge - toward * clearance, floor.max.y - .75f);
            inside = new Vector2(edge + toward * Mathf.Max(.65f, clearance), standingY);
        }
        public void MoveLedgeClimb(Vector2 outside, Vector2 inside, float progress)
        {
            SetAirSuspended(true);
            Vector2 aboveEdge = new Vector2(outside.x, inside.y);
            float t = Mathf.Clamp01(progress);
            body.position = t < .6f
                ? Vector2.Lerp(outside, aboveEdge, Mathf.SmoothStep(0, 1, t / .6f))
                : Vector2.Lerp(aboveEdge, inside, Mathf.SmoothStep(0, 1, (t - .6f) / .4f));
            body.linearVelocity = Vector2.zero;
        }
        public event System.Action Respawned;
        public Vector2 LastKOPosition { get; private set; }
        public bool Grounded { get; private set; }
        public bool Crouching { get; private set; }
        public bool AirJumpUsed => airJumpUsed;
        public bool CanJump => Grounded || !airJumpUsed;
        public bool ControlLocked
        {
            get => controlLocked;
            set { controlLocked = value; if (value) ClearCrouch(); }
        }
        public void Launch(Vector2 velocity) => body.linearVelocity = velocity;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;

        public void CopyCharacterTuningFrom(FighterMotor source)
        {
            tuning = source.tuning;
            // The inactive character template has not initialized its cached standing dimensions.
            var capsule = source.GetComponent<CapsuleCollider2D>();
            standingSize = capsule.size;
            standingOffset = capsule.offset;
            ClearCrouch();
        }

        public void SetInputSource(FighterInputSource source) => inputSource = source;

        public Rect StageBounds => stageBounds;
        public void SetStageBounds(Rect bounds) => stageBounds = bounds;

        public void Configure(FighterInputSource input, FighterTuning settings, LayerMask ground)
        {
            inputSource = input;
            tuning = settings;
            groundLayers = ground;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            shape = GetComponent<CapsuleCollider2D>();
            standingSize = shape.size; standingOffset = shape.offset;
            spawn = body.position;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void FixedUpdate()
        {
            if (tuning == null) { ClearCrouch(); return; }
            if (stageBounds.width > 0 ? !stageBounds.Contains(body.position) : body.position.y < -6)
            {
                LastKOPosition = body.position;
                ResetToSpawn();
                Respawned?.Invoke();
                return;
            }
            if (airSuspended)
            {
                inputSource?.ConsumeCommand();
                body.gravityScale = 0;
                body.linearVelocity = Vector2.zero;
                return;
            }
            if (dropPlatform != null)
            {
                Bounds fighterBounds = shape.bounds;
                Bounds platformBounds = dropPlatform.bounds;
                // Restoring while the capsule overlaps the platform can eject it upward.
                // A low platform may remain ignored until the next jump clears its top.
                if (fighterBounds.max.y < platformBounds.min.y ||
                    fighterBounds.min.y > platformBounds.max.y + tuning.groundProbe ||
                    fighterBounds.max.x < platformBounds.min.x || fighterBounds.min.x > platformBounds.max.x)
                    RestoreDropCollision();
            }
            body.gravityScale = tuning.gravityScale;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(groundLayers);
            Collider2D support = null;
            int count = shape.Cast(Vector2.down, filter, hits, tuning.groundProbe);
            for (int i = 0; i < count; i++)
            {
                Collider2D candidate = hits[i].collider;
                if (candidate == dropPlatform || hits[i].normal.y < 0.65f || body.linearVelocity.y > 0.1f ||
                    (candidate.usedByEffector && shape.bounds.min.y < candidate.bounds.max.y - tuning.groundProbe))
                    continue;
                support = candidate;
                break;
            }
            Grounded = support != null;
            if (Grounded) airJumpUsed = false;
            FighterCommand command = inputSource != null ? inputSource.ConsumeCommand() : default;
            var fighter = GetComponent<FighterCombat>();
            if (fighter != null && fighter.ControlsReversed)
                command = new FighterCommand(-command.Move, command.JumpPressed, command.DropPressed, command.CrouchHeld);
            var mario = fighter != null ? fighter.MarioSkills : null;
            bool spinning = mario != null && mario.Active && mario.Current == MarioMove.StarSpin && !mario.SpinHolding &&
                !fighter.RoundLocked && !fighter.Stunned && !fighter.Captured;
            if (ControlLocked && !spinning) { ClearCrouch(); return; }
            if (spinning) command = new FighterCommand(command.Move, false);
            Crouching = Grounded && command.CrouchHeld && !command.JumpPressed;
            Vector2 velocity = body.linearVelocity;
            float acceleration = Grounded
                ? (command.Move == 0 ? tuning.groundBraking : tuning.groundAcceleration)
                : tuning.airAcceleration;
            float speed = tuning.moveSpeed;
            if (spinning) speed *= .8f;
            else if (Grounded && mario != null && mario.Available) speed *= 1.08f;
            velocity.x = Mathf.MoveTowards(velocity.x, command.Move * speed, acceleration * Time.fixedDeltaTime);
            if (Crouching) velocity.x = 0;
            if (command.DropPressed && support != null && support.usedByEffector &&
                support.TryGetComponent(out PlatformEffector2D effector) && effector.useOneWay)
            {
                RestoreDropCollision();
                dropPlatform = support;
                Physics2D.IgnoreCollision(shape, support, true);
                velocity.y = Mathf.Min(velocity.y, -1.5f);
                Grounded = false;
                Crouching = false;
            }
            else if (command.JumpPressed && CanJump)
            {
                if (!Grounded) airJumpUsed = true;
                velocity.y = tuning.jumpSpeed;
                Grounded = false;
                Crouching = false;
            }
            SetCrouching(Crouching);
            body.linearVelocity = velocity;
        }

        public void ResetToSpawn()
        {
            SetAirSuspended(false);
            RestoreDropCollision();
            GetComponent<FighterCombat>()?.ResetCombat();
            body.position = spawn;
            airJumpUsed = false;
            body.linearVelocity = Vector2.zero;
            Grounded = false;
            ClearCrouch();
        }

        private void OnDisable()
        {
            ClearCrouch();
            SetAirSuspended(false);
            RestoreDropCollision();
        }

        private void RestoreDropCollision()
        {
            if (dropPlatform != null && shape != null)
                Physics2D.IgnoreCollision(shape, dropPlatform, false);
            dropPlatform = null;
        }
    }
}
