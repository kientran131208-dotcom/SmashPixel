using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    [RequireComponent(typeof(FighterMotor))]
    public sealed class FighterCombat : MonoBehaviour
    {
        [SerializeField] private LinkSkillLibrary skillLibrary;
        [SerializeField] private LinkSkillLibrary marioArt;
        public LinkSkillLibrary MarioArt => CharacterIndex == 0 ? marioArt : null;
        public void ConfigureMarioArt(LinkSkillLibrary library)
        {
            marioArt = library;
            if (library != null && MarioSkills == null) gameObject.AddComponent<MarioSkillController>();
        }
        public MarioSkillController MarioSkills => GetComponent<MarioSkillController>();
        public Sprite[] ProjectileFrames => projectileFrames;
        private float reversedUntil;
        public bool ControlsReversed => Time.time < reversedUntil;
        public void ReverseControls(float seconds)
        {
            reversedUntil = Time.time + seconds;
            if (visual != null) visual.flipX = !visual.flipX;
        }
        public void AwardFinal(float amount) { LinkSkills?.AwardFinal(amount); MarioSkills?.AwardFinal(amount); }
        public void ConfigureSpecialPoses(Sprite[] poses) => specialFrames = poses;
        private const float GrabEscapeSeconds = 1.1f;
        private FighterCombat captor;
        private float grabProtectedUntil;
        public bool GrabProtected => Time.time < grabProtectedUntil;
        private bool explosiveArrow, bowInAir;
        public LinkSkillController LinkSkills => GetComponent<LinkSkillController>();
        public bool Captured => captor != null;
        public FighterCombat CaptureOwner => captor;
        public void ConfigureLinkSkills(LinkSkillLibrary library)
        {
            skillLibrary = library;
            if (library == null && LinkSkills == null) return;
            var skills = LinkSkills != null ? LinkSkills : gameObject.AddComponent<LinkSkillController>();
            skills.Configure(library);
        }
        public void ClearHitstunForTech() => stunnedUntil = 0;
        public void CancelLegacyAction()
        {
            StrongCharging = false; strongPower = 1;
            bowActive = bowCharging = bowReleaseRequested = false;
            aerial = marioAerial = strong = special = recovering = false;
            attackStart = -100;
        }
        public bool TryCapture(FighterCombat source)
        {
            if (source == null || source == this || Captured || GrabProtected || RoundLocked || Invulnerable || EntrancePlaying) return false;
            LinkSkills?.DropHeldBomb(); LinkSkills?.Cancel(); MarioSkills?.Cancel(); CancelLegacyAction(); defense?.Interrupt();
            captor = source; motor.SetAirSuspended(true); motor.ControlLocked = true;
            return true;
        }
        public void ReleaseCapture(FighterCombat source)
        {
            if (captor != source) return;
            captor = null;
            grabProtectedUntil = Time.time + GrabEscapeSeconds;
            motor.SetAirSuspended(false); motor.Launch(Vector2.zero); motor.ControlLocked = Busy;
        }
        private void DetachFromCaptor()
        {
            var owner = captor;
            if (owner == null) return;
            owner.LinkSkills?.ReleaseTarget();
            owner.MarioSkills?.ReleaseTarget();
            ReleaseCapture(owner);
        }
        public void ApplyCapturedDamage(float amount)
        {
            if (!Captured || RoundLocked) return;
            Damage += Mathf.Max(0, amount); DamageTaken?.Invoke(Mathf.Max(0, amount));
            AwardFinal(amount * .65f);
        }
        [SerializeField] private int playerIndex;
        [SerializeField] private int characterIndex = -1;
        public int CharacterIndex => characterIndex < 0 ? playerIndex : characterIndex;
        public string CharacterName => CharacterIndex == 0 ? "MARIO" : "LINK";
        public void CopyCharacterFrom(FighterCombat source)
        {
            characterIndex = source.CharacterIndex;
            ConfigureMarioArt(source.marioArt);
            ConfigureLinkSkills(source.skillLibrary);
            attacks = source.attacks; hurt = source.hurt; strongFrames = source.strongFrames;
            marioAerialFrames = source.marioAerialFrames; specialFrames = source.specialFrames;
            projectileFrames = source.projectileFrames; recoveryFrames = source.recoveryFrames;
            aerialFrames = source.aerialFrames; aerialDurations = source.aerialDurations;
        }
        [SerializeField] private Sprite[] attacks;
        [SerializeField] private Sprite hurt;
        [SerializeField] private Sprite[] strongFrames;
        [SerializeField] private Sprite[] marioAerialFrames;
        [SerializeField] private Sprite[] specialFrames, projectileFrames;
        [SerializeField] private Sprite[] recoveryFrames;
        public const float StrongChargeSeconds = 1.0f;
        public bool StrongCharging { get; private set; }
        private float strongChargeStarted, strongPower = 1;
        private Vector2 strongAim;
        public float StrongCharge => StrongCharging ? Mathf.Clamp01((Time.time - strongChargeStarted) / StrongChargeSeconds) : 0;
        public float StrongPower => strongPower;
        public bool TryBeginStrongCharge(Vector2 aim)
        {
            if (!CanStartAction || !motor.Grounded) return false;
            bool native = LinkSkills != null && LinkSkills.Available;
            if (!native && (strongFrames == null || strongFrames.Length == 0)) return false;
            StrongCharging = true; strongAim = aim; strongChargeStarted = Time.time; strongPower = 1;
            direction = visual != null && visual.flipX ? -1 : 1;
            motor.ControlLocked = true; motor.Launch(Vector2.zero);
            return true;
        }
        public bool ReleaseStrongCharge()
        {
            if (!StrongCharging) return false;
            float power = Mathf.Lerp(1, 1.5f, StrongCharge);
            StrongCharging = false;
            if (RoundLocked || Stunned || Captured || !motor.Grounded) { CancelStrongCharge(); return false; }
            bool started = LinkSkills != null && LinkSkills.Available ? LinkSkills.TryStrong(strongAim) : MarioSkills != null && MarioSkills.Available ? MarioSkills.TryStrong(strongAim) : BeginAttack(true);
            strongPower = started ? power : 1;
            return started;
        }
        public void CancelStrongCharge()
        {
            StrongCharging = false; strongPower = 1;
            if (motor != null) motor.ControlLocked = Busy;
        }
        private bool strong, marioAerial, special, projectileReleased, recovering, recoveryUsed;
        private bool bowActive, bowCharging, bowReleaseRequested;
        private float bowShotAt = -100, bowChargeAtRelease, bowAutoReleaseAt;
        public const float BowDrawSeconds = .18f;
        public const float BowChargeSeconds = .9f;
        private const float BowRecoverySeconds = .24f;
        public bool BowCharging => bowActive && bowCharging;
        public float BowCharge => BowCharging
            ? Mathf.Clamp01((Time.time - attackStart - BowDrawSeconds) / BowChargeSeconds) : 0;
        public bool RecoveryAvailable => !recoveryUsed;
        public void ConfigureRecovery(Sprite[] frames) => recoveryFrames = frames;
        public void ConfigureSpecial(Sprite[] poses, Sprite[] shots)
        {
            specialFrames = poses;
            projectileFrames = shots;
        }
        public void ConfigureMoves(Sprite[] strongPoses, Sprite[] airPoses)
        {
            strongFrames = strongPoses;
            marioAerialFrames = airPoses;
        }
        [SerializeField] private Sprite[] aerialFrames;
        [SerializeField] private float[] aerialDurations;
        private bool aerial;
        private float aerialDuration, aerialActiveStart, aerialActiveEnd;
        public bool AerialAttacking => (MarioSkills != null && MarioSkills.AerialActive) || (aerial || marioAerial) && Attacking;
        public void ConfigureAerial(Sprite[] frames, float[] durations)
        {
            aerialFrames = frames;
            aerialDurations = durations;
        }
        private void ReadAerialTiming()
        {
            aerialDuration = aerialActiveStart = aerialActiveEnd = 0;
            if (aerialFrames == null || aerialFrames.Length != 27 ||
                aerialDurations == null || aerialDurations.Length != aerialFrames.Length) return;
            for (int i = 0; i < aerialDurations.Length; i++)
            {
                aerialDuration += aerialDurations[i];
                if (i < 8) aerialActiveStart += aerialDurations[i];
                if (i < 19) aerialActiveEnd += aerialDurations[i];
            }
        }
        private const float NormalAttackDuration = 0.6f;
        private const float AttackSpeed = 1.5f;
        private const float StrongAttackDuration = 0.7f;
        private float AerialSpeed => aerialDuration / (NormalAttackDuration / AttackSpeed);
        private float AerialElapsed => (Time.time - attackStart) * AerialSpeed;
        private FighterDefense defense;
        private FighterMotor motor;
        private SpriteRenderer visual;
        private SpriteIdlePlayer entrance;
        private float attackStart = -100, stunnedUntil;
        private bool hitWentAirborne, hitLandingRecorded;
        private float hitLandedAt = -100;
        public bool CanLandingTech => Stunned && motor.Grounded && hitWentAirborne && hitLandingRecorded && Time.time - hitLandedAt <= .15f;
        private int direction = 1;
        private float protectedUntil;
        [field: SerializeField, HideInInspector] public bool ExternalControl { get; set; }
        public void Face(int facing)
        {
            if ((CanStartAction || CanStartRecovery) && facing != 0 && visual != null) visual.flipX = facing < 0;
        }
        public bool RoundLocked { get; set; }
        public bool Invulnerable => Time.time < protectedUntil || (defense != null && defense.DodgeInvulnerable) || (LinkSkills != null && LinkSkills.Invulnerable) || (MarioSkills != null && MarioSkills.Invulnerable);
        public void ProtectRespawn() => protectedUntil = Time.time + 1.25f;
        private FighterCombat liftedBy;
        private readonly Dictionary<FighterCombat, Vector2> liftedTargets = new Dictionary<FighterCombat, Vector2>();
        private readonly List<FighterCombat> releasedTargets = new List<FighterCombat>();
        private readonly HashSet<FighterCombat> struck = new HashSet<FighterCombat>();
        public event System.Action<float> DamageTaken;
        public float Damage { get; private set; }
        public int PlayerIndex => playerIndex;
        public float AnimationSpeed => CharacterIndex == 1 ? 1.5f : 1f;
        private float AttackElapsed => (Time.time - attackStart) * ((strong || recovering) ? NormalAttackDuration / StrongAttackDuration : AttackSpeed);
        public bool Attacking => MarioSkills != null && MarioSkills.Active ? true : LinkSkills != null && LinkSkills.Active ? true : bowActive ? (bowCharging || Time.time < bowShotAt + BowRecoverySeconds) : aerial ? AerialElapsed < aerialDuration : AttackElapsed < NormalAttackDuration;
        public float HitstunRemaining => Mathf.Max(0, stunnedUntil - Time.time);
        public int BowDirection => direction;
        public Vector2 ArrowOrigin => (Vector2)transform.position + new Vector2(direction * .55f, .65f);
        public bool Stunned => Time.time < stunnedUntil;
        public bool Busy => StrongCharging || Captured || Attacking || Stunned || (defense != null && defense.Active);
        public bool EntrancePlaying => entrance != null && entrance.CurrentFrameIndex >= 0;
        public bool CanStartRecovery => RecoveryAvailable && (CanStartAction ||
            (!RoundLocked && !Stunned && !EntrancePlaying && Attacking &&
                ((aerial && AerialElapsed >= aerialActiveEnd) || (strong && Time.time - attackStart <= .1f))));
        public bool CanStartAction => !RoundLocked && !Busy && !EntrancePlaying;
        public void Configure(int player, Sprite[] frames, Sprite hurtPose)
        { playerIndex = player; attacks = frames; hurt = hurtPose; }
        private void Awake()
        {
            defense = GetComponent<FighterDefense>();
            motor = GetComponent<FighterMotor>();
            visual = GetComponentInChildren<SpriteRenderer>();
            entrance = GetComponentInChildren<SpriteIdlePlayer>();
            if (skillLibrary != null) ConfigureLinkSkills(skillLibrary);
            if (marioArt != null) ConfigureMarioArt(marioArt);
        }
        private void Start() => defense = GetComponent<FighterDefense>();
        private void Update()
        {
            if (ExternalControl) return;
            var keyboard = Keyboard.current;
            if (!Application.isFocused || keyboard == null) { CancelBowCharge(); CancelStrongCharge(); return; }
            ApplyKeyboardState(FighterKeybinds.Read(keyboard, playerIndex));
        }
        public void ApplyKeyboardState(FighterKeyboardState input)
        {
            if (BowCharging && !input.Special.Held) ReleaseBow();
            if (RoundLocked || Captured || EntrancePlaying) return;
            bool shift = input.Modifier;
            Vector2 aim = input.Aim;
            if (ControlsReversed) aim.x = -aim.x;
            bool marioMoves = MarioSkills != null && MarioSkills.Available;
            bool linkMoves = LinkSkills != null && LinkSkills.Available;
            if ((linkMoves && LinkSkills.Holding) || (marioMoves && (MarioSkills.Holding || MarioSkills.Current == MarioMove.LedgeHang)) || input.GrabPressed) return;
            if (linkMoves && LinkSkills.HoldingBomb && (input.Special.Pressed || input.Attack.Pressed))
            {
                LinkSkills.TryThrowBomb(aim); return;
            }
            if ((linkMoves || marioMoves) && aim.x != 0 && !shift) Face(Mathf.RoundToInt(aim.x));
            if (input.RecoveryPressed)
            {
                CancelStrongCharge(); TryRecovery();
            }
            else if (StrongCharging)
            {
                if (!input.Attack.Held) ReleaseStrongCharge();
                return;
            }
            else if (input.SmashPressed(motor.Grounded) && motor.Grounded)
                TryBeginStrongCharge(aim);
            else if (input.Special.Pressed && !input.Shield.Held)
            {
                if (!shift && aim.sqrMagnitude < .1f && ((marioMoves && MarioSkills.FinalReady) || (linkMoves && LinkSkills.FinalReady)))
                {
                    if (marioMoves) MarioSkills.TryMove(MarioMove.Final); else LinkSkills.TryMove(LinkMove.Final);
                }
                else if (marioMoves) MarioSkills.TrySpecial(aim);
                else if (linkMoves && aim.y > .5f) TryRecovery();
                else if (linkMoves && aim.y < -.5f) LinkSkills.TryMove(LinkMove.Bomb);
                else if (linkMoves && Mathf.Abs(aim.x) > .5f && !shift) LinkSkills.TryMove(LinkMove.Boomerang);
                else if (CharacterIndex == 1) TryBeginBowCharge(linkMoves && shift);
                else TrySpecialAttack();
            }
            else if (input.Attack.Pressed && !input.Shield.Held)
            {
                if (linkMoves) LinkSkills.TryNormal(aim, shift); else if (marioMoves) MarioSkills.TryNormal(aim, shift); else TryAttack();
            }
        }

        public bool TryAttack() => LinkSkills != null && LinkSkills.Available ? LinkSkills.TryNormal(Vector2.zero) : MarioSkills != null && MarioSkills.Available ? MarioSkills.TryNormal(Vector2.zero) : BeginAttack(false);
        public bool TryNeutralAerial() => BeginAttack(false);
        public bool TryStrongAttack() => LinkSkills != null && LinkSkills.Available ? LinkSkills.TryStrong(Vector2.zero) : MarioSkills != null && MarioSkills.Available ? MarioSkills.TryStrong(Vector2.zero) : BeginAttack(true);
        // A discrete command is a tap; AI may request a finite hold. Human input releases explicitly.
        public bool TrySpecialAttack(float holdSeconds = 0)
        {
            if (MarioSkills != null && MarioSkills.Available) return MarioSkills.TrySpecial(Vector2.zero);
            if (LinkSkills != null && LinkSkills.HoldingBomb) return LinkSkills.TryThrowBomb(Vector2.zero);
            if (!BeginAttack(false, true)) return false;
            if (bowActive && holdSeconds > 0)
            {
                bowReleaseRequested = false;
                bowAutoReleaseAt = attackStart + Mathf.Clamp(holdSeconds, 0, BowDrawSeconds + BowChargeSeconds);
            }
            return true;
        }
        public bool TryLegacySpecial() => BeginAttack(false, true);
        public bool TryBeginBowCharge(bool explosive = false)
        {
            if (CharacterIndex != 1 || (explosive && (LinkSkills == null || !CanStartAction)) || !BeginAttack(false, true)) return false;
            if (explosive && !LinkSkills.ReserveBombArrow()) { CancelBowCharge(); return false; }
            explosiveArrow = explosive;
            bowReleaseRequested = false;
            bowAutoReleaseAt = float.PositiveInfinity;
            return true;
        }
        public void ReleaseBow()
        {
            if (!BowCharging || bowReleaseRequested) return;
            bowChargeAtRelease = BowCharge;
            bowReleaseRequested = true;
        }
        public void CancelBowCharge()
        {
            if (!BowCharging) return;
            bowActive = bowCharging = special = false;
            attackStart = -100;
            motor.ControlLocked = Busy;
        }
        private void OnApplicationFocus(bool focused) { if (!focused && !ExternalControl) { CancelBowCharge(); CancelStrongCharge(); } }
        public bool TryRecovery() => BeginAttack(false, false, true);

        private bool BeginAttack(bool heavy, bool ranged = false, bool recovery = false)
        {
            if (!(recovery ? CanStartRecovery : CanStartAction)) return false;
            if (heavy && (!motor.Grounded || strongFrames == null || strongFrames.Length == 0)) return false;
            if (ranged && (specialFrames == null || specialFrames.Length == 0 ||
                projectileFrames == null || projectileFrames.Length == 0)) return false;
            if (recovery && (recoveryUsed || recoveryFrames == null || recoveryFrames.Length == 0)) return false;
            int facing = marioAerial ? direction : visual != null && visual.flipX ? -1 : 1;
            strongPower = 1;
            strong = heavy;
            special = ranged;
            explosiveArrow = false;
            bowInAir = !motor.Grounded;
            if (recovery && skillLibrary != null) recoveryFrames = skillLibrary.Frames(motor.Grounded ? "spin" : "spinair");
            bowActive = ranged && CharacterIndex == 1;
            bowCharging = bowActive;
            bowReleaseRequested = true;
            bowChargeAtRelease = 0;
            bowAutoReleaseAt = float.PositiveInfinity;
            bowShotAt = -100;
            recovering = recovery;
            if (recovery) recoveryUsed = true;
            projectileReleased = false;
            marioAerial = !heavy && !ranged && !recovery && CharacterIndex == 0 && !motor.Grounded &&
                marioAerialFrames != null && marioAerialFrames.Length > 0;
            ReadAerialTiming();
            aerial = !heavy && !ranged && !recovery && CharacterIndex == 1 && !motor.Grounded && aerialDuration > 0;
            protectedUntil = 0;
            direction = facing;
            attackStart = Time.time;
            struck.Clear();
            motor.ControlLocked = true;
            motor.SetAirSuspended(false);
            motor.Launch(recovery ? new Vector2(direction * 2.5f, 11.5f) : new Vector2(0, motor.Velocity.y));
            return true;
        }
        private void FixedUpdate()
        {
            UpdateLiftedTargets();
            if (Stunned)
            {
                if (!motor.Grounded) hitWentAirborne = true;
                else if (hitWentAirborne && !hitLandingRecorded) { hitLandingRecorded = true; hitLandedAt = Time.time; }
            }
            motor.ControlLocked = Busy;
            if (!Busy && motor.Grounded && motor.Velocity.y <= .1f)
                recoveryUsed = false;
            if (StrongCharging)
            {
                if (RoundLocked || Stunned || Captured || !motor.Grounded) CancelStrongCharge();
                return;
            }
            if (Captured || (LinkSkills != null && LinkSkills.Active) || (MarioSkills != null && MarioSkills.Active)) return;
            float elapsed = AttackElapsed;
            if (Stunned || RoundLocked) { CancelBowCharge(); CancelStrongCharge(); return; }
            if (special)
            {
                if (bowActive)
                {
                    if (BowCharging && Time.time >= bowAutoReleaseAt) ReleaseBow();
                    if (BowCharging && bowReleaseRequested && Time.time - attackStart >= BowDrawSeconds)
                    {
                        bowCharging = false;
                        bowShotAt = Time.time;
                        FireProjectile(bowChargeAtRelease);
                    }
                }
                else if (Attacking && elapsed >= .16f && !projectileReleased) FireProjectile(0);
                return;
            }
            if (aerial)
            {
                if (!Attacking || AerialElapsed < aerialActiveStart || AerialElapsed >= aerialActiveEnd) return;
            }
            else if (recovering && CharacterIndex == 0)
            {
                // Catch nearby opponents early enough to rise together.
                if (elapsed < .04f || elapsed >= .48f || motor.Velocity.y <= 0) return;
            }
            else if (elapsed < 0.16f || elapsed >= 0.32f) return;
            float reach = CharacterIndex == 0 || aerial ? 0.85f : 1.3f;
            if (strong) reach += 0.3f;
            int attackDirection = direction;
            Vector2 center = (Vector2)transform.position + new Vector2(attackDirection * (reach / 2 + 0.2f), 0.55f);
            Vector2 hitSize = new Vector2(reach, .85f);
            if (recovering)
            {
                center = (Vector2)transform.position + new Vector2(direction * .25f, .95f);
                hitSize = new Vector2(CharacterIndex == 0 ? .85f : 1.1f, 1.4f);
            }
            foreach (var shape in Physics2D.OverlapBoxAll(center, hitSize, 0))
            {
                var target = shape.GetComponentInParent<FighterCombat>();
                if (target == null || target == this || !struck.Add(target)) continue;
                int hitDirection = attackDirection;
                float damage = recovering ? 14 : strong ? (CharacterIndex == 0 ? 14 : 16) :
                    aerial ? 11 : marioAerial ? 10 : CharacterIndex == 0 ? 7 : 9;
                if (strong) damage *= strongPower;
                bool landed = target.ReceiveHit(damage, hitDirection, (strong || recovering) ? 1.35f * (strong ? strongPower : 1) : 1);
                if (landed) AwardFinal(damage);
                if (landed && recovering && CharacterIndex == 0)
                {
                    Vector2 offset = target.transform.position - transform.position;
                    offset.x = Mathf.Clamp(offset.x, -.45f, .45f);
                    offset.y = Mathf.Clamp(offset.y, .2f, .9f);
                    liftedTargets[target] = offset;
                    target.liftedBy = this;
                    target.stunnedUntil = attackStart + StrongAttackDuration + .1f;
                    target.motor.Launch(motor.Velocity);
                }
            }
        }
        private void FireProjectile(float charge)
        {
            projectileReleased = true;
            var shot = new GameObject(CharacterIndex == 0 ? "Mario Fireball" : "Link Arrow");
            shot.transform.position = transform.position + new Vector3(direction * .55f, CharacterIndex == 1 ? .65f : .55f);
            var projectile = shot.AddComponent<FighterProjectile>();
            var material = visual != null ? visual.sharedMaterial : null;
            if (CharacterIndex == 1)
            {
                var poses = explosiveArrow && skillLibrary != null ? skillLibrary.Frames("bombarrow") : projectileFrames;
                projectile.ConfigureArrow(this, poses, material, direction, charge);
                if (explosiveArrow) projectile.MakeExplosive(skillLibrary, Mathf.Lerp(10, 20, charge));
            }
            else if (MarioArt != null) projectile.ConfigureFireball(this, projectileFrames, material, direction);
            else projectile.Configure(this, projectileFrames, material, direction, 7, 6);
        }
        private void UpdateLiftedTargets()
        {
            releasedTargets.Clear();
            foreach (var pair in liftedTargets)
            {
                FighterCombat target = pair.Key;
                if (target == null || target.liftedBy != this)
                {
                    releasedTargets.Add(target);
                    continue;
                }
                if (!recovering || !Attacking || Stunned || RoundLocked || target.RoundLocked || motor.Velocity.y <= 0)
                {
                    target.liftedBy = null;
                    if (!target.RoundLocked)
                        target.motor.Launch(new Vector2(direction * 3.5f, Mathf.Max(4, motor.Velocity.y)));
                    releasedTargets.Add(target);
                    continue;
                }
                Vector2 correction = (Vector2)transform.position + pair.Value - (Vector2)target.transform.position;
                target.motor.Launch(motor.Velocity + Vector2.ClampMagnitude(correction * 12, 6));
            }
            foreach (var target in releasedTargets) liftedTargets.Remove(target);
        }
        private void ReleaseLiftedTargets()
        {
            foreach (var pair in liftedTargets)
                if (pair.Key != null && pair.Key.liftedBy == this) pair.Key.liftedBy = null;
            liftedTargets.Clear();
        }
        public bool ReceiveHit(float damage, int facing, float launchScale = 1)
            => ReceiveHit(damage, facing, HitReaction.Legacy(launchScale));
        public bool ReceiveHit(float damage, int facing, HitReaction reaction)
        {
            if (RoundLocked || Invulnerable) return false;
            if (defense != null && defense.BlockHit(damage)) return false;
            DetachFromCaptor();
            LinkSkills?.DropHeldBomb(); LinkSkills?.Cancel(); MarioSkills?.Cancel();
            liftedBy = null;
            ReleaseLiftedTargets();
            motor.SetAirSuspended(false);
            defense?.Interrupt();
            Damage += Mathf.Max(0, damage);
            DamageTaken?.Invoke(Mathf.Max(0, damage));
            AwardFinal(Mathf.Max(0, damage) * .65f);
            if (marioAerial && visual != null) visual.flipX = direction < 0;
            StrongCharging = false; strongPower = 1;
            bowActive = bowCharging = bowReleaseRequested = false;
            aerial = marioAerial = strong = special = recovering = false;
            attackStart = -100;
            stunnedUntil = Time.time + reaction.Hitstun(Damage);
            hitWentAirborne = !motor.Grounded;
            hitLandingRecorded = false; hitLandedAt = -100;
            motor.ControlLocked = true;
            Vector2 launch = reaction.Velocity(Damage, facing);
            // Link is harder to knock off the sides, while vertical launches remain unchanged.
            if (CharacterIndex == 1 && LinkSkills != null && LinkSkills.Available) launch.x *= .89f;
            motor.Launch(launch);
            return true;
        }
        private void LateUpdate()
        {
            if (visual == null || (LinkSkills != null && LinkSkills.Active) || (MarioSkills != null && MarioSkills.Active)) return;
            if (Captured) { if (hurt != null) visual.sprite = hurt; return; }
            if (marioAerial && !Attacking)
            {
                visual.flipX = direction < 0;
                marioAerial = false;
            }
            visual.color = Invulnerable ? new Color(0.6f, 0.85f, 1, 0.65f) :
                Stunned ? new Color(1, 0.55f, 0.55f) : Color.white;
            if (Stunned && hurt != null) visual.sprite = hurt;
            else if (StrongCharging)
            {
                Sprite[] poses = LinkSkills != null && LinkSkills.Available
                    ? skillLibrary.Frames(strongAim.y > .5f ? "usmash" : strongAim.y < -.5f ? "dsmash" : "fsmash") : MarioSkills != null && MarioSkills.Available ? marioArt.Frames(MarioSkills.ChargeClip(strongAim)) : strongFrames;
                if (poses != null && poses.Length > 0) visual.sprite = poses[Mathf.Min(1, poses.Length - 1)];
                visual.flipX = direction < 0;
            }
            else if (aerial && Attacking)
            {
                float time = AerialElapsed;
                int frame = 0;
                while (frame < aerialDurations.Length - 1 && time >= aerialDurations[frame])
                    time -= aerialDurations[frame++];
                visual.flipX = direction < 0;
                visual.sprite = aerialFrames[frame];
            }
            else if (Attacking)
            {
                Sprite[] frames = recovering ? (MarioArt != null ? MarioArt.Frames(motor.Grounded ? "bu" : "bua") : recoveryFrames) : special ? (bowInAir && skillLibrary != null ? skillLibrary.Frames("bowair") : MarioArt != null ? MarioArt.Frames(bowInAir ? "ba" : "b") : specialFrames) : strong ? strongFrames : marioAerial ? marioAerialFrames : attacks;
                if (frames == null || frames.Length == 0) return;
                visual.flipX = direction < 0;
                int frame = Mathf.Min((int)(AttackElapsed / NormalAttackDuration * frames.Length), frames.Length - 1);
                if (bowActive)
                {
                    if (!bowCharging) frame = 13 + Mathf.Min(8, (int)((Time.time - bowShotAt) / BowRecoverySeconds * 9));
                    else if (bowReleaseRequested) frame = Mathf.Min(12, (int)((Time.time - attackStart) / BowDrawSeconds * 13));
                    else if (Time.time - attackStart < BowDrawSeconds) frame = Mathf.Min(6, (int)((Time.time - attackStart) / BowDrawSeconds * 7));
                    else frame = 6 + Mathf.Min(6, (int)(BowCharge * 7));
                }
                visual.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
            }
        }

        public void ResetCombat()
        {
            Damage = 0;
            recoveryUsed = false;
            defense?.ResetDefense();
            StopActions();
        }
        public void StopActions()
        {
            DetachFromCaptor();
            captor = null;
            grabProtectedUntil = 0;
            LinkSkills?.ResetSkills();
            MarioSkills?.ResetSkills();
            reversedUntil = 0;
            liftedBy = null;
            ReleaseLiftedTargets();
            defense?.CancelActions();
            protectedUntil = 0;
            foreach (var shot in FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None))
                if (shot.Owner == this) shot.Retire();
            foreach (var weapon in FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None))
                if (weapon.Owner == this) weapon.Retire();
            if (marioAerial && visual != null) visual.flipX = direction < 0;
            StrongCharging = false; strongPower = 1;
            bowActive = bowCharging = bowReleaseRequested = false;
            aerial = marioAerial = strong = special = recovering = false;
            attackStart = -100; stunnedUntil = 0;
            hitWentAirborne = hitLandingRecorded = false; hitLandedAt = -100;
            struck.Clear();
            if (motor != null)
            {
                motor.ClearCrouch();
                motor.SetAirSuspended(false);
                motor.ControlLocked = false;
            }
            if (visual != null) visual.color = Color.white;
        }
        private void OnDisable() => ResetCombat();
    }
}
