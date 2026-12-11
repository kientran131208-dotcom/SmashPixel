using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    public enum LinkMove
    {
        None, Jab, ForwardTilt, UpTilt, DownTilt, DashAttack, ForwardSmash, UpSmash, DownSmash,
        ForwardAir, BackAir, UpAir, DownAir, Boomerang, Bomb, Grab, Hold, Pummel,
        ForwardThrow, BackThrow, UpThrow, DownThrow, ZAir, Tether, AirDodge, Tech, GetUpAttack,
        LedgeAttack, LedgeRoll, Taunt, Final, BombThrow
    }

    // All optional Link actions share the fighter's action gate, damage and round lifecycle.
    [DefaultExecutionOrder(150)]
    public sealed class LinkSkillController : MonoBehaviour
    {
        [SerializeField] private LinkSkillLibrary library;
        private FighterCombat combat;
        private FighterMotor motor;
        private Rigidbody2D body;
        private SpriteRenderer visual;
        private FighterDefense defense;
        private string clip;
        private float began, duration, nextBomb, nextBoomerang, nextBombArrow, capturedAt;
        private int facing, stage, jabIndex, jabQueued, lastJabIndex, lastJabFacing;
        private float jabChainUntil = -100;
        public int JabStep => Current == LinkMove.Jab ? jabIndex : 0;
        public int BufferedJabPresses => jabQueued;
        public bool CanQueueJab => Available && Current == LinkMove.Jab && jabIndex < 3 &&
            jabQueued < 3 - jabIndex && motor.Grounded && !combat.Stunned && !combat.Captured && !combat.RoundLocked;
        private FighterCombat captive;
        private LinkWeapon heldBomb;
        private Vector2 bombThrowVelocity;
        public bool HoldingBomb => Available && heldBomb != null && heldBomb.IsHeld;
        public float BombCooldownRemaining => Mathf.Max(0, nextBomb - Time.time);
        public float BoomerangCooldownRemaining => Mathf.Max(0, nextBoomerang - Time.time);
        public float BombArrowCooldownRemaining => Mathf.Max(0, nextBombArrow - Time.time);
        public float MoveRemaining => Active && !Holding ? Mathf.Max(0, duration - (Time.time - began)) : 0;
        public float BombFuseRemaining => HoldingBomb ? heldBomb.RemainingFuse : 0;
        public Vector2 BombHandOffset
        {
            get
            {
                int direction = Current == LinkMove.BombThrow ? facing : Facing;
                if (Current == LinkMove.BombThrow)
                {
                    float elapsed = Time.time - began;
                    return elapsed < .06f ? new Vector2(-direction * .4f, .95f) : elapsed < .12f ? new Vector2(0, 1.2f) : new Vector2(direction * .65f, .8f);
                }
                if (!motor.Grounded) return new Vector2(0, 1.15f);
                return new Vector2(direction * .48f, Current == LinkMove.Bomb ? .5f : .78f);
            }
        }
        public Vector2 BombHandPosition => body.position + BombHandOffset;
        public bool TryThrowBomb(Vector2 aim)
        {
            if (!HoldingBomb || !combat.CanStartAction || !TryMove(LinkMove.BombThrow)) return false;
            if (Mathf.Abs(aim.x) > .1f) facing = aim.x < 0 ? -1 : 1;
            bombThrowVelocity = aim.y > .5f ? new Vector2(facing * 3.5f, 6.5f) :
                aim.y < -.5f ? new Vector2(facing * 2, -2) : new Vector2(facing * 4.5f, 4);
            return true;
        }
        public void DropHeldBomb()
        {
            if (HoldingBomb) heldBomb.DropBomb(new Vector2(motor.Velocity.x * .4f, 0));
            heldBomb = null;
        }
        private bool hookPulling;
        private int pummelHits;
        private bool pummelFinishing;
        public int PummelHits => pummelHits;
        private static readonly HitReaction PummelFinishReaction = new HitReaction(
            new Vector2(4.5f, 2.5f), new Vector2(.025f, .02f), .25f, .0005f);
        private Vector2 hookPullFrom;
        private const float HookPullSeconds = .24f;
        private bool fired, airDodgeUsed, wasGrounded;
        private Vector2 ledgeOutside, ledgeInside, tetherStart, tetherAnchor;
        private Sprite[] tetherBodies;
        private Sprite tetherTip;
        private LineRenderer tetherChain;
        private Material chainMaterial;
        private SpriteRenderer tetherHook;
        // Character rectangles in the original 256px tether cells, measured from the top left.
        // Separate registration preserves the native pixels while the chain endpoint follows the ledge.
        private static readonly RectInt[] TetherBodyRects = {
            new RectInt(18,47,75,47), new RectInt(37,98,75,43), new RectInt(79,126,68,48),
            new RectInt(124,138,54,61), new RectInt(169,145,44,70), new RectInt(191,146,42,80),
            new RectInt(195,146,32,81), new RectInt(189,126,42,80), new RectInt(189,106,42,80),
            new RectInt(189,86,42,80), new RectInt(189,56,42,80)
        };
        private static readonly Vector2[] TetherHands = {
            new Vector2(.61f,.49f), new Vector2(.61f,.43f), new Vector2(.53f,.55f),
            new Vector2(.36f,.85f), new Vector2(.34f,1.02f), new Vector2(.08f,1.26f),
            new Vector2(.09f,1.32f), new Vector2(.11f,1.3f), new Vector2(.11f,1.3f),
            new Vector2(.11f,1.3f), new Vector2(.11f,1.3f)
        };
        private float passiveBegan, idleSince, ledgeAt = -100, lastVerticalSpeed;
        private string passiveClip;
        private readonly HashSet<(FighterCombat, int)> struck = new HashSet<(FighterCombat, int)>();
        private static bool help => SkillHelpPanel.IsOpen;
        public LinkMove Current { get; private set; }
        public LinkSkillLibrary Library => library;
        public bool Available => combat != null && combat.CharacterIndex == 1 && library != null;
        public bool Active => Available && Current != LinkMove.None;
        public bool LedgeWindow => Available && Time.time - ledgeAt < .5f && motor.Grounded;
        public float HoldRemaining => Holding ? Mathf.Max(0, 2.5f - (Time.time - capturedAt)) : 0;
        public bool Holding => Active && (Current == LinkMove.Hold || Current == LinkMove.Pummel) && captive != null;
        public bool Invulnerable => Active && (Current == LinkMove.AirDodge || Current == LinkMove.Tech || Current == LinkMove.LedgeRoll) && Time.time - began < .22f;
        public float FinalMeter { get; private set; }
        public bool FinalReady => FinalMeter >= 100;
        public int Facing => visual != null && visual.flipX ? -1 : 1;
        public void Configure(LinkSkillLibrary data) { library = data; if (Application.isPlaying && data == null) ResetSkills(); }
        private void Awake()
        {
            combat = GetComponent<FighterCombat>(); motor = GetComponent<FighterMotor>();
            body = GetComponent<Rigidbody2D>(); visual = GetComponentInChildren<SpriteRenderer>();
            defense = GetComponent<FighterDefense>();
            began = passiveBegan = idleSince = Time.time;
        }
        public void AwardFinal(float amount) { if (Available) FinalMeter = Mathf.Clamp(FinalMeter + Mathf.Max(0, amount), 0, 100); }
        public bool ReserveBombArrow()
        {
            if (!Available || Time.time < nextBombArrow) return false;
            nextBombArrow = Time.time + 3; return true;
        }
        public bool TryNormal(Vector2 aim, bool back = false)
        {
            if (Holding) return TryPummel();
            if (HoldingBomb) return TryThrowBomb(aim);
            if (Current == LinkMove.Jab && aim.sqrMagnitude < .1f && !back) return TryJab();
            if (LedgeWindow) return TryMove(LinkMove.LedgeAttack);
            if (combat.CanLandingTech) { combat.ClearHitstunForTech(); return TryMove(LinkMove.GetUpAttack); }
            if (!motor.Grounded)
            {
                if (back) return TryMove(LinkMove.BackAir);
                if (aim.y > .5f) return TryMove(LinkMove.UpAir);
                if (aim.y < -.5f) return TryMove(LinkMove.DownAir);
                if (Mathf.Abs(aim.x) > .5f) return TryMove(LinkMove.ForwardAir);
                return combat.TryNeutralAerial();
            }
            if (aim.y > .5f) return TryMove(LinkMove.UpTilt);
            if (aim.y < -.5f) return TryMove(LinkMove.DownTilt);
            if (Mathf.Abs(motor.Velocity.x) > 3) return TryMove(LinkMove.DashAttack);
            return TryMove(Mathf.Abs(aim.x) > .5f ? LinkMove.ForwardTilt : LinkMove.Jab);
        }
        public bool TryStrong(Vector2 aim) => TryMove(aim.y > .5f ? LinkMove.UpSmash : aim.y < -.5f ? LinkMove.DownSmash : LinkMove.ForwardSmash);
        public bool TryGrab()
        {
            if (Holding) return TryPummel();
            if (motor.Grounded) return TryMove(LinkMove.Grab);
            if (TryTether()) return true;
            return TryMove(LinkMove.ZAir);
        }
        public bool TryTether()
        {
            if (!Available || !combat.CanStartAction || motor.Grounded) return false;
            var floor = GameObject.Find("StageCollision")?.GetComponent<Collider2D>();
            if (floor == null) return false;
            Bounds b = floor.bounds;
            bool left = body.position.x < b.center.x;
            float edge = left ? b.min.x : b.max.x, toward = left ? 1 : -1;
            if (body.position.y > b.max.y + .25f || body.position.y < b.max.y - 3 ||
                (left ? body.position.x > edge + .15f : body.position.x < edge - .15f) ||
                Vector2.Distance(body.position, new Vector2(edge, b.max.y)) > 3.2f) return false;
            motor.GetLedgePositions(b, (int)toward, out ledgeOutside, out ledgeInside);
            tetherStart = body.position;
            tetherAnchor = new Vector2(edge, b.max.y);
            if (!TryMove(LinkMove.Tether)) return false;
            facing = (int)toward;
            motor.SetAirSuspended(true);
            return true;
        }
        public bool TryAirDodge(int direction)
        {
            if (airDodgeUsed || motor.Grounded || !TryMove(LinkMove.AirDodge)) return false;
            airDodgeUsed = true;
            motor.Launch(new Vector2(direction * 3.5f, Mathf.Max(0, motor.Velocity.y) * .4f));
            return true;
        }
        public bool TryTech(int direction)
        {
            if (!Available || !combat.CanLandingTech || combat.RoundLocked) return false;
            combat.ClearHitstunForTech();
            if (!TryMove(LinkMove.Tech)) return false;
            clip = direction == 0 ? "tech" : "techroll";
            motor.Launch(new Vector2(direction * 3, 0));
            return true;
        }
        public bool TryMove(LinkMove move)
        {
            if (move == LinkMove.Jab) return TryJab();
            if (move == LinkMove.Bomb && HoldingBomb) return TryThrowBomb(Vector2.zero);
            if (move == LinkMove.BombThrow && !HoldingBomb) return false;
            if (!Available || move == LinkMove.None || !combat.CanStartAction ||
                library.Frames(ClipFor(move)).Length == 0) return false;
            bool groundOnly = move == LinkMove.Grab || move == LinkMove.Jab || move == LinkMove.ForwardTilt ||
                move == LinkMove.UpTilt || move == LinkMove.DownTilt || move == LinkMove.DashAttack ||
                move == LinkMove.ForwardSmash || move == LinkMove.UpSmash || move == LinkMove.DownSmash ||
                move == LinkMove.GetUpAttack || move == LinkMove.LedgeAttack || move == LinkMove.LedgeRoll;
            if (groundOnly && !motor.Grounded) return false;
            if (move == LinkMove.Final && !FinalReady) return false;
            if (move == LinkMove.Bomb)
            {
                if (Time.time < nextBomb) return false;
                foreach (var weapon in FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None))
                    if (weapon.Owner == combat && weapon.Kind == LinkWeaponKind.Bomb) return false;
            }
            if (move == LinkMove.Boomerang && Time.time < nextBoomerang) return false;
            if (move == LinkMove.Boomerang)
                foreach (var weapon in FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None))
                    if (weapon.Owner == combat && weapon.Kind == LinkWeaponKind.Boomerang) return false;
            ResetJabSequence();
            Current = move; clip = ClipFor(move); began = Time.time; duration = Duration(move);
            facing = Facing; struck.Clear(); stage = 0; fired = false; hookPulling = false;
            if (!motor.Grounded && move == LinkMove.Bomb) clip = "bombairdraw";
            if (!motor.Grounded && move == LinkMove.BombThrow) clip = "bombairthrow";
            if (!motor.Grounded && move == LinkMove.Boomerang) clip = "boomerangair";
            combat.CancelLegacyAction();
            motor.ControlLocked = true;
            motor.Launch(new Vector2(move == LinkMove.DashAttack ? facing * 3.5f : 0, motor.Velocity.y));
            if (move == LinkMove.Bomb) nextBomb = Time.time + 1.75f;
            if (move == LinkMove.Boomerang) nextBoomerang = Time.time + 1.05f;
            if (move == LinkMove.Final) { FinalMeter = 0; motor.SetAirSuspended(true); }
            return true;
        }
        public bool TryJab()
        {
            if (!Available || library.jabs == null || library.jabs.Length != 3) return false;
            if (Current == LinkMove.Jab)
            {
                if (!CanQueueJab) return false;
                jabQueued++;
                return true;
            }
            if (!combat.CanStartAction || !motor.Grounded) return false;
            int next = lastJabIndex > 0 && lastJabIndex < 3 && Time.time <= jabChainUntil && Facing == lastJabFacing ? lastJabIndex + 1 : 1;
            jabQueued = 0;
            facing = Facing;
            BeginJab(next);
            return true;
        }
        private void BeginJab(int index)
        {
            jabIndex = index;
            var data = library.jabs[index - 1];
            Current = LinkMove.Jab; clip = data.clip; duration = data.duration; began = Time.time;
            struck.Clear(); combat.CancelLegacyAction();
            motor.ControlLocked = true; motor.Launch(new Vector2(0, motor.Velocity.y));
        }
        private void ResetJabSequence()
        { jabIndex = jabQueued = lastJabIndex = 0; jabChainUntil = -100; }
        private void TickJab(float elapsed)
        {
            if (!motor.Grounded) { Cancel(); return; }
            var data = library.jabs[jabIndex - 1];
            if (elapsed >= data.activeStart && elapsed < data.activeEnd)
            {
                Vector2 center = body.position + new Vector2(facing * .825f, .6f);
                foreach (var shape in Physics2D.OverlapBoxAll(center, new Vector2(1.35f, .85f), 0))
                {
                    var target = shape.GetComponentInParent<FighterCombat>();
                    if (target == null || target == combat || !struck.Add((target, 0))) continue;
                    if (target.ReceiveHit(data.damage, facing, data.reaction)) AwardFinal(data.damage);
                }
            }
            if (jabQueued > 0 && jabIndex < 3 && elapsed >= data.chainOpen)
            {
                jabQueued--; BeginJab(jabIndex + 1); return;
            }
            if (elapsed < duration) return;
            lastJabIndex = jabIndex < 3 ? jabIndex : 0;
            lastJabFacing = facing;
            jabChainUntil = Time.time + library.jabContinuationWindow;
            jabQueued = 0; jabIndex = 0;
            Current = LinkMove.None;
            motor.ControlLocked = combat.Busy;
        }
        private string ClipFor(LinkMove move)
        {
            switch (move)
            {
                case LinkMove.Jab: return "jab"; case LinkMove.ForwardTilt: return "ftilt";
                case LinkMove.UpTilt: return "utilt"; case LinkMove.DownTilt: return "dtilt";
                case LinkMove.DashAttack: return "dash"; case LinkMove.ForwardSmash: return "fsmash";
                case LinkMove.UpSmash: return "usmash"; case LinkMove.DownSmash: return "dsmash";
                case LinkMove.ForwardAir: return "fair"; case LinkMove.BackAir: return "bair";
                case LinkMove.UpAir: return "uair"; case LinkMove.DownAir: return "dair";
                case LinkMove.Boomerang: return "boomerang"; case LinkMove.Bomb: return "bombdraw";
                case LinkMove.BombThrow: return "bombthrow";
                case LinkMove.Grab: return "grabcast"; case LinkMove.Hold: return "grabhold"; case LinkMove.Pummel: return "pummel";
                case LinkMove.ForwardThrow: return "fthrow"; case LinkMove.BackThrow: return "bthrow";
                case LinkMove.UpThrow: return "uthrow"; case LinkMove.DownThrow: return "dthrow";
                case LinkMove.ZAir: return "zaircast"; case LinkMove.Tether: return "tether";
                case LinkMove.AirDodge: return "airdodge"; case LinkMove.Tech: return "tech";
                case LinkMove.GetUpAttack: return "getup"; case LinkMove.LedgeAttack: return "hangattack";
                case LinkMove.LedgeRoll: return "hangroll"; case LinkMove.Taunt: return "tauntside";
                case LinkMove.Final: return "final"; default: return "jab";
            }
        }
        private static float Duration(LinkMove move)
        {
            switch (move)
            {
                case LinkMove.ForwardSmash: case LinkMove.UpSmash: case LinkMove.DownSmash: return .78f;
                case LinkMove.Final: return 1.8f;
                case LinkMove.Taunt: return 1.2f;
                case LinkMove.Tether: return .85f;
                case LinkMove.Grab: return .48f;
                case LinkMove.Bomb: return .3f;
                case LinkMove.BombThrow: return .35f;
                case LinkMove.AirDodge: case LinkMove.Tech: return .35f;
                default: return .44f;
            }
        }
        public bool TryTaunt(int vertical)
        {
            if (!TryMove(LinkMove.Taunt)) return false;
            clip = vertical > 0 ? "tauntup" : vertical < 0 ? "tauntdown" : "tauntside";
            return true;
        }
        public bool TryPummel()
        {
            if (!Holding || Current == LinkMove.Pummel || pummelHits >= 4) return false;
            pummelFinishing = pummelHits == 3;
            Current = pummelFinishing ? LinkMove.ForwardThrow : LinkMove.Pummel;
            clip = pummelFinishing ? "fthrow" : "pummel";
            began = Time.time; duration = pummelFinishing ? .4f : .28f; fired = false;
            return true;
        }
        public bool TryThrow(Vector2 aim)
        {
            if (!Holding || Current == LinkMove.Pummel) return false;
            Current = aim.y > .5f ? LinkMove.UpThrow : aim.y < -.5f ? LinkMove.DownThrow :
                aim.x * facing < 0 ? LinkMove.BackThrow : LinkMove.ForwardThrow;
            pummelFinishing = false;
            clip = ClipFor(Current); began = Time.time; duration = .45f; fired = false;
            return true;
        }
        public void ReleaseTarget()
        {
            if (captive != null) { var target = captive; captive = null; target.ReleaseCapture(combat); }
        }
        public void Cancel()
        {
            if (tetherChain != null) tetherChain.enabled = false;
            if (tetherHook != null) tetherHook.enabled = false;
            ReleaseTarget(); Current = LinkMove.None; hookPulling = false; pummelHits = 0; pummelFinishing = false; ResetJabSequence();
            if (motor != null) { motor.SetAirSuspended(false); motor.ControlLocked = combat.Busy; }
        }
        public void ResetSkills()
        {
            Cancel(); heldBomb = null; FinalMeter = 0; nextBomb = nextBoomerang = nextBombArrow = 0; airDodgeUsed = false;
            foreach (var weapon in FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None))
                if (weapon.Owner == combat) weapon.Retire();
        }
        private void Update()
        {
            if (!Available) return;
            var keys = Keyboard.current;
            SkillHelpPanel.ReadKeys();
            if (combat.ExternalControl || combat.RoundLocked || !Application.isFocused || keys == null) return;
            ApplyKeyboardState(FighterKeybinds.Read(keys, combat.PlayerIndex));
        }
        public void ApplyKeyboardState(FighterKeyboardState input)
        {
            if (!Available || combat.RoundLocked || combat.Captured) return;
            Vector2 aim = input.Aim;
            if (combat.ControlsReversed) aim.x = -aim.x;
            if (Holding)
            {
                if (input.Attack.Pressed || input.GrabPressed) TryPummel();
                else if (input.DirectionPressed) TryThrow(aim);
                return;
            }
            if (input.GrabPressed) { defense.SetShield(false); TryGrab(); }
            if (input.Taunt.Pressed) TryTaunt(Mathf.RoundToInt(aim.y));
            if (LedgeWindow)
            {
                if (input.Attack.Pressed) TryMove(LinkMove.LedgeAttack);
                if (input.Shield.Pressed) TryMove(LinkMove.LedgeRoll);
            }
        }

        private void FixedUpdate()
        {
            if (!Available) return;
            if (motor.Grounded) airDodgeUsed = false;
            if (combat.RoundLocked || combat.Stunned || combat.Captured) { if (Active) Cancel(); return; }
            if (!Active) return;
            float elapsed = Time.time - began;
            motor.ControlLocked = true;
            if (captive != null)
            {
                if (Current != LinkMove.Final && Time.time - capturedAt >= 2.5f) { Cancel(); return; }
                if (captive.RoundLocked || captive.CaptureOwner != combat) { ReleaseTarget(); Cancel(); return; }
                var targetBody = captive.GetComponent<Rigidbody2D>();
                Vector2 holdOffset = Current == LinkMove.Final ? new Vector2(facing * .65f, .15f) : new Vector2(facing * .72f, 0);
                Vector2 offset = Current == LinkMove.Grab && hookPulling
                    ? Vector2.Lerp(hookPullFrom, holdOffset, Mathf.SmoothStep(0, 1, elapsed / HookPullSeconds)) : holdOffset;
                // The captive's motor suspends gravity; MovePosition alone owns the pull velocity.
                targetBody.MovePosition(body.position + offset);
            }
            if (Current == LinkMove.Hold)
            {
                if (captive == null || elapsed >= 2.5f) Cancel();
                return;
            }
            if (Current == LinkMove.Jab) { TickJab(elapsed); return; }
            if (Current == LinkMove.Tether)
            {
                if (elapsed < .6f)
                {
                    body.position = Vector2.Lerp(tetherStart, ledgeOutside, Mathf.SmoothStep(0, 1, (elapsed - .12f) / .43f));
                    body.linearVelocity = Vector2.zero;
                }
                else motor.MoveLedgeClimb(ledgeOutside, ledgeInside, (elapsed - .6f) / .25f);
            }
            else if (Current == LinkMove.Bomb)
            {
                if (!fired && elapsed >= .16f)
                { fired = true; heldBomb = LinkWeapon.SpawnHeldBomb(combat, library); }
            }
            else if (Current == LinkMove.BombThrow)
            {
                if (!fired && elapsed >= .14f)
                {
                    fired = true;
                    if (HoldingBomb) heldBomb.ThrowBomb(bombThrowVelocity);
                    heldBomb = null;
                }
            }
            else if (Current == LinkMove.Boomerang)
            {
                if (!fired && elapsed >= .18f)
                {
                    fired = true;
                    LinkWeapon.Spawn(combat, LinkWeaponKind.Boomerang, body.position + new Vector2(facing * .6f, .7f), facing, library);
                }
            }
            else if (Current == LinkMove.Grab && !hookPulling && captive == null && elapsed >= .16f && elapsed <= .28f)
            {
                if (Catch(1.9f)) return; // Catch switches the timeline to retraction; don't reuse cast elapsed time.
            }
            else if (Current == LinkMove.Pummel && !fired && elapsed >= .1f)
            { StrikePummel(); }
            else if (IsThrow(Current) && !fired && elapsed >= .18f) Throw();
            else if (Current == LinkMove.Final) TickFinal(elapsed);
            else TickMelee(elapsed);
            if (elapsed < duration) return;
            if ((Current == LinkMove.Grab || Current == LinkMove.Pummel) && captive != null)
            { Current = LinkMove.Hold; clip = "grabhold"; hookPulling = false; began = Time.time; return; }
            bool climbed = Current == LinkMove.Tether;
            Cancel();
            if (climbed) { ledgeAt = Time.time; passiveClip = null; motor.Launch(Vector2.zero); }
        }
        private bool Catch(float reach)
        {
            Vector2 center = body.position + new Vector2(facing * reach * .5f, .6f);
            foreach (var shape in Physics2D.OverlapBoxAll(center, new Vector2(reach, .9f), 0))
            {
                var target = shape.GetComponentInParent<FighterCombat>();
                if (target == null || target == combat || !target.TryCapture(combat)) continue;
                captive = target; capturedAt = Time.time;
                if (Current == LinkMove.Grab)
                {
                    pummelHits = 0;
                    hookPullFrom = target.GetComponent<Rigidbody2D>().position - body.position;
                    hookPulling = true; clip = "grabpull"; began = Time.time; duration = HookPullSeconds;
                }
                return true;
            }
            return false;
        }
        private void StrikePummel()
        {
            fired = true;
            if (captive == null) return;
            pummelHits++;
            captive.ApplyCapturedDamage(1);
            AwardFinal(1);
        }
        private static bool IsThrow(LinkMove move) => move == LinkMove.ForwardThrow || move == LinkMove.BackThrow || move == LinkMove.UpThrow || move == LinkMove.DownThrow;
        private void Throw()
        {
            fired = true;
            if (captive == null) return;
            var target = captive;
            if (pummelFinishing)
            {
                pummelHits++;
                ReleaseTarget();
                if (target.ReceiveHit(1, facing, PummelFinishReaction)) AwardFinal(1);
                pummelFinishing = false;
                return; // This finisher must not also apply the normal throw's damage.
            }
            int direction = Current == LinkMove.BackThrow ? -facing : facing;
            ReleaseTarget();
            bool up = Current == LinkMove.UpThrow;
            bool down = Current == LinkMove.DownThrow;
            float damage = up ? 9 : 8;
            Vector2 velocity = up ? new Vector2(1, 6.3f) : down ? new Vector2(2, -6) : new Vector2(4.4f, 2.6f);
            Vector2 growth = up ? new Vector2(.006f, .025f) : down ? Vector2.zero : new Vector2(.03f, .02f);
            if (target.ReceiveHit(damage, direction, new HitReaction(velocity, growth, .32f)))
                AwardFinal(damage);
        }
        private void TickFinal(float elapsed)
        {
            if (captive == null && elapsed >= .12f && elapsed < .3f) Catch(4);
            if (captive != null && stage < 4 && elapsed >= .35f + stage * .22f)
            { captive.ApplyCapturedDamage(4); stage++; }
            if (!fired && elapsed >= 1.4f)
            {
                fired = true;
                if (captive != null)
                {
                    var target = captive; ReleaseTarget();
                    target.ReceiveHit(20, facing, 2);
                }
            }
        }
        private void TickMelee(float elapsed)
        {
            if (Current == LinkMove.AirDodge || Current == LinkMove.Tech || Current == LinkMove.LedgeRoll ||
                Current == LinkMove.Taunt || Current == LinkMove.Tether || Current == LinkMove.Grab ||
                Current == LinkMove.Pummel || IsThrow(Current)) return;
            int hits = Current == LinkMove.UpSmash ? 3 :
                Current == LinkMove.DownSmash || Current == LinkMove.ForwardSmash || Current == LinkMove.ForwardAir || Current == LinkMove.BackAir ? 2 : 1;
            float activeStart = Current == LinkMove.ZAir ? .11f : duration * .27f;
            float activeEnd = Current == LinkMove.ZAir ? .25f : duration * .78f;
            if (elapsed < activeStart || elapsed > activeEnd) return;
            int hitIndex = Mathf.Min(hits - 1, (int)((elapsed - activeStart) / (activeEnd - activeStart) * hits));
            bool up = Current == LinkMove.UpTilt || Current == LinkMove.UpSmash || Current == LinkMove.UpAir;
            bool down = Current == LinkMove.DownAir;
            int direction = Current == LinkMove.BackAir || (Current == LinkMove.DownSmash && hitIndex == 1) ? -facing : facing;
            float reach = Current == LinkMove.ZAir ? 2.6f : 1.35f;
            Vector2 center = body.position + (up ? new Vector2(direction * .1f, 1.25f) : down ? new Vector2(0, -.05f) : new Vector2(direction * (reach * .5f + .15f), .6f));
            Vector2 size = up || down ? new Vector2(1.05f, 1.35f) : new Vector2(reach, .85f);
            if (Current == LinkMove.GetUpAttack || Current == LinkMove.LedgeAttack) { center.x = body.position.x; size.x = 2.5f; }
            foreach (var shape in Physics2D.OverlapBoxAll(center, size, 0))
            {
                var target = shape.GetComponentInParent<FighterCombat>();
                if (target == null || target == combat || !struck.Add((target, hitIndex))) continue;
                float damage = Current == LinkMove.Jab ? 3 : Current == LinkMove.UpSmash ? 5 :
                    Current == LinkMove.ForwardSmash ? (hitIndex == 0 ? 6 : 9) :
                    Current == LinkMove.DownSmash ? (hitIndex == 0 ? 11 : 10) :
                    Current == LinkMove.ForwardAir ? 5 : Current == LinkMove.BackAir ? 4 :
                    Current == LinkMove.DownAir ? 13 : Current == LinkMove.UpAir ? 11 :
                    Current == LinkMove.ZAir ? 5 : Current == LinkMove.DownTilt ? 7 : 9;
                bool linkingHit = Current != LinkMove.DownSmash && hitIndex < hits - 1;
                bool smash = Current == LinkMove.ForwardSmash || Current == LinkMove.UpSmash || Current == LinkMove.DownSmash;
                HitReaction reaction = linkingHit ? library.linkerHit : smash ? library.smashHit : up ? library.launcherHit : library.lightHit;
                if (up && linkingHit) reaction.baseVelocity = new Vector2(.35f, 2.6f);
                if (up && !linkingHit && smash) { reaction.baseVelocity = new Vector2(1.2f, 7); reaction.growthPerPercent = new Vector2(.01f, .035f); }
                if (down) { reaction.baseVelocity = new Vector2(1.5f, target.GetComponent<FighterMotor>().Grounded ? 6 : -7); reaction.growthPerPercent = new Vector2(.01f, -.015f); }
                if (smash)
                {
                    damage *= combat.StrongPower;
                    // Keep connecting hits close; only the finisher gains launch strength.
                    if (!linkingHit) { reaction.baseVelocity *= combat.StrongPower; reaction.growthPerPercent *= combat.StrongPower; }
                }
                if (!target.ReceiveHit(damage, direction, reaction)) continue;
                AwardFinal(damage);
            }
        }
        private void UpdateTetherVisual(float age)
        {
            if (tetherBodies == null)
            {
                var source = library.Frames("tether");
                tetherBodies = new Sprite[source.Length];
                for (int i = 0; i < source.Length; i++)
                {
                    Rect r = source[i].rect; RectInt b = TetherBodyRects[i];
                    tetherBodies[i] = Sprite.Create(source[i].texture,
                        new Rect(r.x + b.x, r.y + r.height - b.yMax, b.width, b.height),
                        new Vector2(.5f, 4f / b.height), source[i].pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    tetherBodies[i].name = "tether_body_" + i.ToString("00");
                }
                Rect first = source[0].rect;
                tetherTip = Sprite.Create(source[0].texture, new Rect(first.x + 222, first.y + 200, 14, 14),
                    new Vector2(.5f, .5f), source[0].pixelsPerUnit, 0, SpriteMeshType.FullRect);
                var chainObject = new GameObject("TetherChain"); chainObject.transform.SetParent(transform, false);
                tetherChain = chainObject.AddComponent<LineRenderer>();
                chainMaterial = new Material(Shader.Find("SmashPixel/SwordTrail"));
                tetherChain.sharedMaterial = chainMaterial; tetherChain.useWorldSpace = true;
                tetherChain.startWidth = tetherChain.endWidth = 1f / source[0].pixelsPerUnit;
                tetherChain.startColor = tetherChain.endColor = new Color(.65f, .8f, .8f, 1);
                tetherChain.sortingLayerID = visual.sortingLayerID; tetherChain.sortingOrder = visual.sortingOrder + 1;
                var hookObject = new GameObject("TetherHook"); hookObject.transform.SetParent(transform, false);
                tetherHook = hookObject.AddComponent<SpriteRenderer>(); tetherHook.sprite = tetherTip;
                tetherHook.sharedMaterial = visual.sharedMaterial; tetherHook.sortingLayerID = visual.sortingLayerID;
                tetherHook.sortingOrder = visual.sortingOrder + 1;
            }
            bool visible = age < .45f;
            tetherChain.enabled = tetherHook.enabled = visible;
            if (!visible) return;
            float progress = Mathf.Clamp01(age / .45f);
            int frame = Mathf.Min((int)(progress * tetherBodies.Length), tetherBodies.Length - 1);
            visual.sprite = tetherBodies[frame];
            Vector2 handOffset = TetherHands[frame]; handOffset.x *= facing;
            Vector2 hand = body.position + handOffset;
            Vector2 end = Vector2.Lerp(hand, tetherAnchor, Mathf.Clamp01(age / .12f));
            Vector2 normal = Vector2.Perpendicular(end - hand).normalized;
            int count = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(hand, end) * 25));
            tetherChain.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                Vector2 point = Vector2.Lerp(hand, end, (float)i / (count - 1));
                if (i > 0 && i < count - 1) point += normal * (i % 2 == 0 ? .012f : -.012f);
                tetherChain.SetPosition(i, new Vector3(point.x, point.y, visual.transform.position.z));
            }
            tetherHook.transform.position = new Vector3(end.x, end.y, visual.transform.position.z);
        }
        private void OnDestroy()
        {
            if (tetherBodies != null) foreach (var sprite in tetherBodies) Destroy(sprite);
            if (tetherTip != null) Destroy(tetherTip);
            if (chainMaterial != null) Destroy(chainMaterial);
        }
        private void LateUpdate()
        {
            if (!Available || visual == null || !visual.enabled || (BattleMenu.Active != null && BattleMenu.Active.IsOpen)) return;
            if (Active)
            {
                string poseClip = clip;
                float progress = (Time.time - began) / duration;
                if (Current == LinkMove.Hold) progress = 1;
                if (Current == LinkMove.Tether)
                {
                    float age = Time.time - began;
                    poseClip = age < .45f ? "tether" : age < .6f ? "hang" : "hangclimb";
                    progress = age < .45f ? age / .45f : age < .6f ? (age - .45f) / .15f : (age - .6f) / .25f;
                }
                if (Current == LinkMove.UpAir)
                {
                    // The final four source cells are an alternate backwards/horizontal thrust.
                    // Keep this up-air on the original forward-facing rise, stab and recovery.
                    var frames = library.Frames("uair");
                    int count = Mathf.Min(15, frames.Length);
                    visual.sprite = count > 0 ? frames[Mathf.Clamp((int)(Mathf.Clamp01(progress) * count), 0, count - 1)] : null;
                }
                else visual.sprite = library.Pose(poseClip, progress);
                visual.flipX = facing < 0;
                if (Current == LinkMove.Tether) UpdateTetherVisual(Time.time - began);
                return;
            }
            if (combat.Captured)
            {
                var captor = combat.CaptureOwner;
                bool spinHeld = captor != null && captor.MarioSkills != null && captor.MarioSkills.SpinHolding;
                string capturedClip = spinHeld && library.Frames("dizzy").Length > 0 ? "dizzy" : "caught";
                float progress = capturedClip == "dizzy" ? Mathf.Repeat(Time.time * 3, 1) : (Time.time * 12 % 8) / 8;
                visual.sprite = library.Pose(capturedClip, progress);
                return;
            }
            if (combat.Stunned) { visual.sprite = library.Pose(combat.Damage > 80 ? (motor.Velocity.y < 0 ? "tumble" : "flying") : "hurt", Mathf.Repeat(Time.time * 3, 1)); return; }
            if (defense == null) defense = GetComponent<FighterDefense>();
            if (defense != null && defense.Active)
            {
                string id = defense.ShieldBroken ? "dizzy" : defense.Dodging ? (defense.DodgeDirection == 0 ? "spot" : "roll") : "guard";
                visual.sprite = library.Pose(id, defense.Dodging ? defense.DodgeElapsed / FighterDefense.DodgeDuration : Mathf.Repeat(Time.time * 3, 1));
                return;
            }
            if (combat.Busy || combat.RoundLocked || combat.EntrancePlaying) return;
            if (HoldingBomb && (!motor.Grounded || Mathf.Abs(motor.Velocity.x) < .05f))
            {
                visual.sprite = library.Pose(motor.Grounded ? "bombhold" : "bombairhold", Mathf.Repeat(Time.time * 2, 1));
                return;
            }
            if (motor.Grounded && !wasGrounded && Time.time - ledgeAt >= .2f) { passiveClip = lastVerticalSpeed < -8 ? "hardland" : "land"; passiveBegan = Time.time; }
            lastVerticalSpeed = motor.Velocity.y;
            wasGrounded = motor.Grounded;
            if (Time.time - passiveBegan < .16f && passiveClip != null) { visual.sprite = library.Pose(passiveClip, (Time.time - passiveBegan) / .16f); return; }
            if (motor.Crouching) { visual.sprite = library.Pose("crouch", 1); return; }
            if (!motor.Grounded)
            {
                bool backward = motor.Velocity.x * Facing < -.1f;
                string id = motor.AirJumpUsed ? (backward ? "doublebackjump" : "doublejump") : backward ? "backjump" : "fall";
                if (id != "fall" || motor.Velocity.y <= 0) visual.sprite = library.Pose(id, Mathf.Clamp01((motor.Velocity.y + 10) / 20));
                idleSince = Time.time; return;
            }
            if (Mathf.Abs(motor.Velocity.x) > .05f)
            {
                idleSince = Time.time;
                if (Mathf.Abs(motor.Velocity.x) < 2.5f) visual.sprite = library.Pose("walk", Mathf.Repeat(Time.time * 1.5f, 1));
            }
            else if (Time.time - idleSince > 5) visual.sprite = library.Pose("idlewait", Mathf.Repeat((Time.time - idleSince - 5) / 1.2f, 1));
        }
        private void OnDisable() { if (combat != null) ResetSkills(); }
        private void OnGUI()
        {
            if (!Available || combat.RoundLocked || (BattleMenu.Active != null && BattleMenu.Active.IsOpen)) return;
            var old = GUI.matrix;
            Color oldColor = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            float x = combat.PlayerIndex == 0 ? 40 : 940;
            GUI.color = new Color(.035f, .04f, .07f, .94f);
            GUI.DrawTexture(new Rect(x, 75, 300, 32), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 8, 78, 285, 26), FinalReady ? "FINAL READY  [" + (combat.PlayerIndex == 0 ? "O" : "K") + "]" : "FINAL " + Mathf.FloorToInt(FinalMeter) + "%   |   M: MOVES",
                new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold });
            GUI.color = new Color(1, .82f, .2f);
            GUI.DrawTexture(new Rect(x, 105, 300 * FinalMeter / 100, 3), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (HoldingBomb && !help)
                GUI.Label(new Rect(x, 112, 340, 26), "BOMB " + BombFuseRemaining.ToString("0.0") + "s  |  " +
                    (combat.PlayerIndex == 0 ? "O / P" : "K / J") + " THROW",
                    new GUIStyle(GUI.skin.label) { fontSize = 17, normal = { textColor = BombFuseRemaining < .75f ? new Color(1, .4f, .25f) : new Color(1, .85f, .3f) } });
            if (help && combat.PlayerIndex == SkillHelpPanel.Player)
            {
                GUI.color = new Color(.035f, .04f, .07f, .97f);
                GUI.DrawTexture(new Rect(180, 115, 920, 435), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(195, 125, 890, 32), "LINK — MOVE LIST (M CLOSE / TAB PLAYER)",
                    new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter });
                GUI.Label(new Rect(210, 165, 865, 380),
                    "P1 / P2: move A,D,W,S / arrows. Attack P/J | Smash P+O / J+K | Special O/K\n\n" +
                    "Tap attack 3 times: jab 1 > jab 2 > finisher. Holding does not auto-combo.\n" +
                    "Held direction + attack: directional sword attacks. Moving fast: dash slash.\n" +
                    "Air: attack alone = kick; up = sword up; down = sword dive; side = forward slash; Shift = back kick.\n" +
                    "Tap direction+attack or P+O / J+K to charge smash; release attack. Aim up/down changes smash. Up+special = recovery.\n\n" +
                    "Hold special = charge bow. Side + special = boomerang. Down + special = draw a bomb.\n" +
                    "Holding a bomb: special or attack throws it. 3s fuse keeps running; blast hurts either fighter.\n" +
                    "Shift + special = explosive arrow (3s cooldown). Up + special = recovery spin.\n\n" +
                    "Grab U/H (or shield+attack): hook grab on floor; hook strike in air; near a ledge = tether/climb.\n" +
                    "While holding: attack/grab = 1% pummel, max 4 hits; fourth knocks out. Direction = throw early.\n" +
                    "Hold expires after 2.5s.\n\n" +
                    "Shield I/L: hold to block; shield+side/down = roll/spot; press shield in air/on landing for dodge/tech.\n" +
                    "Taunt 1/2 (+ up/down). Neutral O/K = Final when meter reaches 100. Meter grows by dealing/taking damage.",
                    new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true });
            }
            GUI.color = oldColor;
            GUI.matrix = old;
        }
    }
}
