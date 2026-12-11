using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SmashPixel
{
    public enum MarioMove
    {
        None, Jab, ForwardTilt, UpTilt, DownTilt, DashAttack, ForwardSmash, UpSmash, DownSmash,
        NeutralAir, ForwardAir, BackAir, UpAir, DownAir, Cape, StarSpin, Grab, Hold, Pummel,
        ForwardThrow, BackThrow, UpThrow, DownThrow, AirDodge, Tech, GetUpAttack,
        LedgeHang, LedgeClimb, LedgeRoll, LedgeAttack, Taunt, Final, ItemAction, Status
    }

    // Native Mario actions use the same combat gates, hurtboxes and round lifecycle as Link.
    [DefaultExecutionOrder(160)]
    public sealed class MarioSkillController : MonoBehaviour
    {
        private FighterCombat combat, captive;
        private FighterMotor motor;
        private Rigidbody2D body;
        private SpriteRenderer visual;
        private FighterDefense defense;
        private string clip;
        private float began, duration, capturedAt, nextSpin, nextCape;
        private int facing, jabStep, queuedJabs, lastJab, lastFacing, pummels;
        private float chainUntil = -100;
        private bool fired, airDodgeUsed, capeLiftUsed, spinLiftUsed, wasGrounded, spinningLanding;
        private Vector2 ledgeOutside, ledgeInside;
        private float nextLedgeCatch;
        private float passiveBegan = -100, lastY, lastX, drillLandUntil = -100;
        private bool entranceEffects;
        private string passiveClip;
        private readonly HashSet<(FighterCombat, int)> struck = new HashSet<(FighterCombat, int)>();
        private readonly HashSet<int> reflected = new HashSet<int>();
        private static bool help => SkillHelpPanel.IsOpen;
        private static int galleryIndex, galleryFrame = -1;
        public MarioMove Current { get; private set; }
        public LinkSkillLibrary Library => combat != null ? combat.MarioArt : null;
        public bool Available => combat != null && Library != null;
        public bool Active => Available && Current != MarioMove.None;
        public bool SpinHolding => Current == MarioMove.StarSpin && captive != null;
        public int PummelHits => pummels;
        public float HoldRemaining => Holding ? Mathf.Max(0, 2.5f - (Time.time - capturedAt)) : 0;
        public bool Holding => captive != null && (Current == MarioMove.Hold || Current == MarioMove.Pummel);
        public int JabStep => Current == MarioMove.Jab ? jabStep : 0;
        public bool CanQueueJab => Current == MarioMove.Jab && jabStep < 3 && queuedJabs < 3 - jabStep;
        public bool AerialActive => Current >= MarioMove.NeutralAir && Current <= MarioMove.DownAir;
        public bool Invulnerable => Active && (Current == MarioMove.AirDodge || Current == MarioMove.Tech || Current == MarioMove.LedgeRoll || Current == MarioMove.LedgeClimb) && Time.time - began < .22f;
        public float FinalMeter { get; private set; }
        public float CapeCooldownRemaining => Mathf.Max(0, nextCape - Time.time);
        public float SpinCooldownRemaining => Mathf.Max(0, nextSpin - Time.time);
        public float MoveRemaining => Active && !Holding ? Mathf.Max(0, duration - (Time.time - began)) : 0;
        public bool FinalReady => FinalMeter >= 100;
        public int Facing => visual != null && visual.flipX ? -1 : 1;
        public string ChargeClip(Vector2 aim) => aim.y > .5f ? "su" : aim.y < -.5f ? "sl" : "sf";
        private void Awake()
        {
            combat = GetComponent<FighterCombat>(); motor = GetComponent<FighterMotor>();
            body = GetComponent<Rigidbody2D>(); visual = GetComponentInChildren<SpriteRenderer>();
            defense = GetComponent<FighterDefense>();
        }
        public void AwardFinal(float damage) { if (Available) FinalMeter = Mathf.Clamp(FinalMeter + Mathf.Max(0, damage), 0, 100); }
        public bool TryNormal(Vector2 aim, bool back = false)
        {
            if (Holding) return TryPummel();
            if (Current == MarioMove.LedgeHang) return TryMove(MarioMove.LedgeAttack, true);
            if (combat.CanLandingTech) { combat.ClearHitstunForTech(); return TryMove(MarioMove.GetUpAttack); }
            if (!motor.Grounded)
                return TryMove(back ? MarioMove.BackAir : aim.y > .5f ? MarioMove.UpAir : aim.y < -.5f ? MarioMove.DownAir : Mathf.Abs(aim.x) > .5f ? MarioMove.ForwardAir : MarioMove.NeutralAir);
            if (aim.sqrMagnitude < .1f && !back) return TryJab();
            if (aim.y > .5f) return TryMove(MarioMove.UpTilt);
            if (aim.y < -.5f) return TryMove(MarioMove.DownTilt);
            return TryMove(Mathf.Abs(motor.Velocity.x) > 3 ? MarioMove.DashAttack : MarioMove.ForwardTilt);
        }
        public bool TryStrong(Vector2 aim) => TryMove(aim.y > .5f ? MarioMove.UpSmash : aim.y < -.5f ? MarioMove.DownSmash : MarioMove.ForwardSmash);
        public bool TrySpecial(Vector2 aim)
        {
            if (Current == MarioMove.StarSpin) { BoostSpin(); return true; }
            if (aim.y > .5f) return combat.TryRecovery();
            if (aim.y < -.5f) return TryMove(MarioMove.StarSpin);
            if (Mathf.Abs(aim.x) > .5f) return TryMove(MarioMove.Cape);
            return combat.TryLegacySpecial();
        }
        public bool TryJab()
        {
            if (!Available) return false;
            if (CanQueueJab) { queuedJabs++; return true; }
            if (!combat.CanStartAction || !motor.Grounded) return false;
            int next = lastJab > 0 && lastJab < 3 && Time.time <= chainUntil && Facing == lastFacing ? lastJab + 1 : 1;
            facing = Facing; queuedJabs = 0; BeginJab(next); return true;
        }
        private void BeginJab(int step)
        {
            combat.CancelLegacyAction(); Current = MarioMove.Jab; jabStep = step; began = Time.time;
            duration = step == 3 ? .45f : .34f; clip = "jab" + step; struck.Clear();
            motor.ControlLocked = true; motor.Launch(new Vector2(0, motor.Velocity.y));
        }
        private void TickJab(float elapsed)
        {
            if (!motor.Grounded) { Cancel(); return; }
            if (elapsed >= (jabStep == 3 ? .12f : .09f) && elapsed < (jabStep == 3 ? .215f : .17f))
                Hit(body.position + new Vector2(facing * .72f, .55f), new Vector2(1.1f, .8f), 0,
                    jabStep == 1 ? 3 : jabStep == 2 ? 2 : 5, facing, jabStep == 3 ? new HitReaction(new Vector2(3.2f, 1.7f), new Vector2(.018f, .012f), .25f) : new HitReaction(new Vector2(.85f, 0), Vector2.zero, .34f));
            if (queuedJabs > 0 && jabStep < 3 && elapsed >= .23f) { queuedJabs--; BeginJab(jabStep + 1); return; }
            if (elapsed < duration) return;
            lastJab = jabStep < 3 ? jabStep : 0; lastFacing = facing; chainUntil = Time.time + .25f;
            Current = MarioMove.None; jabStep = queuedJabs = 0; motor.ControlLocked = combat.Busy;
        }
        public static string ClipFor(MarioMove move)
        {
            switch (move)
            {
                case MarioMove.ForwardTilt: return "tf"; case MarioMove.UpTilt: return "tu"; case MarioMove.DownTilt: return "td";
                case MarioMove.DashAttack: return "da"; case MarioMove.ForwardSmash: return "sf"; case MarioMove.UpSmash: return "su"; case MarioMove.DownSmash: return "sl";
                case MarioMove.NeutralAir: return "an"; case MarioMove.ForwardAir: return "af"; case MarioMove.BackAir: return "ab"; case MarioMove.UpAir: return "au"; case MarioMove.DownAir: return "dair";
                case MarioMove.Cape: return "bs"; case MarioMove.StarSpin: return "bd";
                case MarioMove.Grab: return "grab"; case MarioMove.Hold: return "grab"; case MarioMove.Pummel: return "pummel";
                case MarioMove.ForwardThrow: return "thf"; case MarioMove.BackThrow: return "thb"; case MarioMove.UpThrow: return "thu"; case MarioMove.DownThrow: return "thd";
                case MarioMove.AirDodge: return "ds"; case MarioMove.Tech: return "techg"; case MarioMove.GetUpAttack: return "gua";
                case MarioMove.LedgeHang: return "lh"; case MarioMove.LedgeClimb: return "lc"; case MarioMove.LedgeRoll: return "lr"; case MarioMove.LedgeAttack: return "ledgeatk";
                case MarioMove.Taunt: return "taunts"; case MarioMove.Final: return "fs";
                default: return "idle";
            }
        }
        public bool TryMove(MarioMove move, bool fromLedge = false)
        {
            if (move == MarioMove.Jab) return TryJab();
            if (!Available || move == MarioMove.None || (!fromLedge && !combat.CanStartAction)) return false;
            if (fromLedge && Current != MarioMove.LedgeHang) return false;
            bool groundOnly = (move >= MarioMove.ForwardTilt && move <= MarioMove.DownSmash) || move == MarioMove.Grab || move == MarioMove.GetUpAttack;
            if (groundOnly && !motor.Grounded) return false;
            if (move >= MarioMove.NeutralAir && move <= MarioMove.DownAir && motor.Grounded) return false;
            if (move == MarioMove.Final && !FinalReady) return false;
            if (move == MarioMove.StarSpin && Time.time < nextSpin || move == MarioMove.Cape && Time.time < nextCape) return false;
            string id = ClipFor(move); if (Library.Frames(id).Length == 0) return false;
            combat.CancelLegacyAction(); Current = move; clip = id; facing = Facing; began = Time.time;
            duration = IsSmash(move) ? .78f : move == MarioMove.Final ? 1.8f : move == MarioMove.StarSpin ? .85f : move == MarioMove.Taunt ? 1.2f : .44f;
            if (move >= MarioMove.ForwardTilt && move <= MarioMove.DashAttack) duration = .40f;
            if (move == MarioMove.ForwardAir) duration = .52f;
            if (move == MarioMove.Grab) { duration = .42f; if (Mathf.Abs(motor.Velocity.x) > 3) clip = "dshgrab"; }
            if (move == MarioMove.Cape) { clip = motor.Grounded ? "bs" : "bsa"; duration = .48f; nextCape = Time.time + .65f; }
            lastJab = jabStep = queuedJabs = 0; struck.Clear(); reflected.Clear(); fired = false;
            motor.ControlLocked = true; motor.SetAirSuspended(false);
            motor.Launch(new Vector2(move == MarioMove.StarSpin ? motor.Velocity.x : move == MarioMove.DashAttack ? facing * 3.5f : 0, motor.Velocity.y));
            if (move == MarioMove.StarSpin) { nextSpin = Time.time + 1.65f; if (!motor.Grounded && !spinLiftUsed) BoostSpin(); }
            if (move == MarioMove.Cape && !motor.Grounded && !capeLiftUsed) { capeLiftUsed = true; motor.Launch(new Vector2(facing * 1.8f, Mathf.Max(1, motor.Velocity.y))); }
            if (move == MarioMove.Final) { FinalMeter = 0; motor.SetAirSuspended(true); }
            return true;
        }
        private static bool IsSmash(MarioMove move) => move >= MarioMove.ForwardSmash && move <= MarioMove.DownSmash;
        private static bool IsThrow(MarioMove move) => move >= MarioMove.ForwardThrow && move <= MarioMove.DownThrow;
        private void BoostSpin()
        {
            if (!Active || Current != MarioMove.StarSpin || spinLiftUsed) return;
            spinLiftUsed = true; motor.Launch(new Vector2(motor.Velocity.x, Mathf.Max(motor.Velocity.y, 4.5f)));
        }
        public bool TryGrab() => Holding ? TryPummel() : TryMove(MarioMove.Grab);
        public bool TryPummel()
        {
            if (!Holding || Current == MarioMove.Pummel || pummels >= 4) return false;
            Current = MarioMove.Pummel; clip = "pummel"; began = Time.time; duration = .28f; fired = false; return true;
        }
        public bool TryThrow(Vector2 aim)
        {
            if (!Holding || Current == MarioMove.Pummel) return false;
            Current = aim.y > .5f ? MarioMove.UpThrow : aim.y < -.5f ? MarioMove.DownThrow : aim.x * facing < 0 ? MarioMove.BackThrow : MarioMove.ForwardThrow;
            clip = ClipFor(Current); began = Time.time; duration = Current == MarioMove.BackThrow ? .65f : .45f; fired = false; return true;
        }
        public void ReleaseTarget()
        {
            if (captive == null) return;
            var target = captive; captive = null; target.ReleaseCapture(combat);
        }
        public void Cancel()
        {
            if (Current >= MarioMove.LedgeHang && Current <= MarioMove.LedgeAttack) nextLedgeCatch = Time.time + .5f;
            ReleaseTarget(); Current = MarioMove.None; lastJab = jabStep = queuedJabs = pummels = 0;
            if (motor != null) { motor.SetAirSuspended(false); motor.ControlLocked = combat.Busy; }
            foreach (var effect in GetComponentsInChildren<MarioMoveEffect>()) Destroy(effect.gameObject);
        }
        public void ResetSkills()
        {
            Cancel(); FinalMeter = 0; nextSpin = nextCape = 0; airDodgeUsed = capeLiftUsed = spinLiftUsed = false;
            passiveBegan = -100; passiveClip = null; spinningLanding = false; entranceEffects = false;
            foreach (var wave in FindObjectsByType<MarioFinalWave>(FindObjectsSortMode.None)) if (wave.Owner == combat) wave.Retire();
        }
        public bool TryAirDodge(int direction)
        {
            if (!Available || motor.Grounded || airDodgeUsed || !TryMove(MarioMove.AirDodge)) return false;
            airDodgeUsed = true; clip = "ds"; duration = .35f;
            motor.Launch(new Vector2(direction * 3.5f, Mathf.Max(0, motor.Velocity.y) * .4f)); return true;
        }
        public bool TryTech(int direction)
        {
            if (!Available || !combat.CanLandingTech) return false;
            combat.ClearHitstunForTech(); if (!TryMove(MarioMove.Tech)) return false;
            clip = direction == 0 ? "techg" : "tcr"; duration = .35f;
            motor.Launch(new Vector2(direction * 3, 0)); return true;
        }
        public bool TryTaunt(int vertical)
        {
            if (!motor.Grounded || !TryMove(MarioMove.Taunt)) return false;
            clip = vertical > 0 ? "tauntu" : vertical < 0 ? "tauntd" : "taunts"; return true;
        }
        private void Update()
        {
            if (!Available) return;
            var keys = Keyboard.current;
            SkillHelpPanel.ReadKeys();
            if (keys != null && Application.isFocused && help && galleryFrame != Time.frameCount)
            {
                galleryFrame = Time.frameCount;
                if (keys.pageDownKey.wasPressedThisFrame) galleryIndex++;
                if (keys.pageUpKey.wasPressedThisFrame) galleryIndex--;
            }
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
            if (Current == MarioMove.LedgeHang)
            {
                if (input.Attack.Pressed) TryMove(MarioMove.LedgeAttack, true);
                else if (input.Shield.Pressed) TryMove(MarioMove.LedgeRoll, true);
                else if (input.Up.Pressed || Mathf.Abs(aim.x) > .1f) TryMove(MarioMove.LedgeClimb, true);
                else if (input.Down.Pressed) { Cancel(); body.position += Vector2.down * .5f; }
                return;
            }
            if (input.GrabPressed) { defense.SetShield(false); TryGrab(); }
            if (input.Taunt.Pressed) TryTaunt(Mathf.RoundToInt(aim.y));
        }

        private void FixedUpdate()
        {
            if (!Available) return;
            if (motor.Grounded) airDodgeUsed = capeLiftUsed = spinLiftUsed = false;
            if (combat.RoundLocked || combat.Stunned || combat.Captured) { if (Active) Cancel(); return; }
            if (!Active) { TryLedgeCatch(); return; }
            float elapsed = Time.time - began; motor.ControlLocked = true;
            if (Current == MarioMove.DownAir && motor.Grounded)
            {
                Hit(body.position + Vector2.up * .2f, new Vector2(1.4f, .5f), 99, 2, facing, new HitReaction(new Vector2(1, 2), Vector2.zero, .2f));
                Cancel(); passiveClip = "landdrill"; passiveBegan = Time.time; spinningLanding = false; return;
            }
            if (captive != null)
            {
                if (Time.time - capturedAt > 2.5f || captive.RoundLocked || captive.CaptureOwner != combat) { Cancel(); return; }
                captive.GetComponent<Rigidbody2D>().MovePosition(body.position + new Vector2(facing * .65f, 0));
            }
            if (Current == MarioMove.Hold) return;
            if (Current == MarioMove.Jab) { TickJab(elapsed); return; }
            if (Current == MarioMove.LedgeHang)
            {
                body.position = ledgeOutside;
                if (elapsed > 1.25f) TryMove(MarioMove.LedgeClimb, true);
                return;
            }
            if (Current == MarioMove.LedgeClimb || Current == MarioMove.LedgeRoll || Current == MarioMove.LedgeAttack)
            {
                motor.SetAirSuspended(true);
                motor.MoveLedgeClimb(ledgeOutside, ledgeInside, elapsed / duration);
                if (Current == MarioMove.LedgeAttack) TickMelee(elapsed);
            }
            else if (Current == MarioMove.StarSpin)
            {
                if (elapsed >= .12f && elapsed < .59f && captive == null && !fired)
                {
                    foreach (var shape in Physics2D.OverlapBoxAll(body.position + Vector2.up * .55f, new Vector2(2, .9f), 0))
                    {
                        var target = shape.GetComponentInParent<FighterCombat>();
                        if (target == null || target == combat || !target.TryCapture(combat)) continue;
                        captive = target; capturedAt = Time.time;
                        motor.Launch(new Vector2(0, motor.Velocity.y));
                        MarioMoveEffect.Attach(combat, "luma", new Vector2(0, .65f), Mathf.Max(.1f, duration - elapsed));
                        break;
                    }
                }
                if (SpinHolding)
                {
                    motor.Launch(new Vector2(0, motor.Velocity.y));
                    captive.GetComponent<Rigidbody2D>().MovePosition(body.position +
                        new Vector2(facing * .65f, 0));
                    if (elapsed >= duration)
                    {
                        var target = captive;
                        ReleaseTarget(); fired = true;
                        if (target.ReceiveHit(16, facing,
                            new HitReaction(new Vector2(6, 3.2f), new Vector2(.04f, .025f), .34f)))
                            AwardFinal(16);
                    }
                }
            }
            else if (Current == MarioMove.Grab)
            {
                if (!fired && elapsed >= .1f && elapsed < .23f)
                {
                    foreach (var shape in Physics2D.OverlapBoxAll(body.position + new Vector2(facing * .55f, .6f), new Vector2(.85f, .9f), 0))
                    {
                        var target = shape.GetComponentInParent<FighterCombat>();
                        if (target == null || target == combat || !target.TryCapture(combat)) continue;
                        captive = target; capturedAt = Time.time; pummels = 0; Current = MarioMove.Hold; clip = "grab"; return;
                    }
                }
            }
            else if (Current == MarioMove.Pummel && !fired && elapsed >= .1f)
            {
                fired = true; pummels++; captive?.ApplyCapturedDamage(1); AwardFinal(1);
                if (pummels == 4 && captive != null)
                {
                    var target = captive; ReleaseTarget();
                    target.GetComponent<FighterMotor>().Launch(new Vector2(facing * 4.5f, 2.5f));
                }
            }
            else if (IsThrow(Current) && !fired && elapsed >= duration * .5f) Throw();
            else if (Current == MarioMove.Cape)
            {
                if (elapsed >= .12f && elapsed < .29f) ReflectCape();
            }
            else if (Current == MarioMove.Final)
            {
                if (!fired && elapsed >= .3f) { fired = true; MarioFinalWave.Spawn(combat, facing); }
            }
            else TickMelee(elapsed);
            if (elapsed < duration) return;
            if (Current == MarioMove.DownAir) { spinningLanding = true; drillLandUntil = Time.time + .2f; }
            if ((Current == MarioMove.Pummel || Current == MarioMove.Grab) && captive != null) { Current = MarioMove.Hold; clip = "grab"; return; }
            Cancel();
        }
        private void Throw()
        {
            fired = true; if (captive == null) return; var target = captive;
            bool back = Current == MarioMove.BackThrow, up = Current == MarioMove.UpThrow, down = Current == MarioMove.DownThrow;
            ReleaseTarget(); int direction = back ? -facing : facing;
            float damage = back ? 12 : up ? 8 : 9;
            var reaction = new HitReaction(up ? new Vector2(.5f, 6) : down ? new Vector2(1.5f, 3.5f) : new Vector2(back ? 5.5f : 4, 2.5f),
                up ? new Vector2(.005f, .025f) : down ? new Vector2(.005f, .012f) : new Vector2(.035f, .02f), .28f);
            if (target.ReceiveHit(damage, direction, reaction)) AwardFinal(damage);
        }
        // Projectiles check this before resolving their swept hit. Otherwise a fast arrow
        // can hit Mario and cancel Cape before this controller's later FixedUpdate runs.
        public bool TryReflectProjectile(FighterProjectile projectile, Vector2 from, Vector2 to)
        {
            if (!Available || Current != MarioMove.Cape || combat.RoundLocked || combat.Stunned || combat.Captured ||
                projectile.Owner == combat) return false;
            float age = Time.time - began;
            if (age < .08f || age >= .38f) return false;
            Vector2 center = body.position + new Vector2(facing * .7f, .6f);
            Vector2 step = to - from;
            float t = step.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(center - from, step) / step.sqrMagnitude) : 0;
            Vector2 nearest = from + step * t;
            if ((nearest.x - body.position.x) * facing < 0 || Vector2.Distance(nearest, center) > 1.15f ||
                !reflected.Add(projectile.GetInstanceID())) return false;
            projectile.Reflect(combat, facing);
            return true;
        }
        private void ReflectCape()
        {
            Vector2 center = body.position + new Vector2(facing * .7f, .6f);
            foreach (var projectile in FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None))
                if (projectile.Owner != combat && Vector2.Distance(projectile.transform.position, center) < 1.15f && reflected.Add(projectile.GetInstanceID())) projectile.Reflect(combat, facing);
            foreach (var weapon in FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None))
                if (weapon.Owner != combat && !weapon.IsHeld && weapon.Kind != LinkWeaponKind.Explosion && Vector2.Distance(weapon.transform.position, center) < 1.15f && reflected.Add(weapon.GetInstanceID())) weapon.Reflect(combat, facing);
            foreach (var shape in Physics2D.OverlapBoxAll(center, new Vector2(1.3f, 1), 0))
            {
                var target = shape.GetComponentInParent<FighterCombat>();
                if (target == null || target == combat || !struck.Add((target, 0))) continue;
                if (!target.ReceiveHit(8, facing, new HitReaction(new Vector2(.5f, .2f), Vector2.zero, .12f))) continue;
                target.ReverseControls(.65f); AwardFinal(8);
            }
        }
        private void Hit(Vector2 center, Vector2 size, int index, float damage, int direction, HitReaction reaction)
        {
            foreach (var shape in Physics2D.OverlapBoxAll(center, size, 0))
            {
                var target = shape.GetComponentInParent<FighterCombat>();
                if (target == null || target == combat || !struck.Add((target, index))) continue;
                if (target.ReceiveHit(damage, direction, reaction)) AwardFinal(damage);
            }
        }
        private void TickMelee(float elapsed)
        {
            if (!((Current >= MarioMove.ForwardTilt && Current <= MarioMove.DownAir) || Current == MarioMove.GetUpAttack || Current == MarioMove.LedgeAttack)) return;
            bool drill = Current == MarioMove.DownAir;
            float begin = Current == MarioMove.ForwardAir ? .22f : IsSmash(Current) ? .18f : .09f;
            float end = drill ? .32f : IsSmash(Current) ? .4f : .24f;
            if (elapsed < begin || elapsed >= end) return;
            int count = drill ? 5 : Current == MarioMove.DownSmash ? 2 : 1;
            int index = Mathf.Min(count - 1, (int)((elapsed - begin) / (end - begin) * count));
            bool linking = drill && index < count - 1;
            bool up = Current == MarioMove.UpTilt || Current == MarioMove.UpAir || Current == MarioMove.UpSmash;
            int dir = Current == MarioMove.BackAir || (Current == MarioMove.DownSmash && index == 1) ? -facing : facing;
            Vector2 center = body.position + new Vector2(up ? 0 : dir * .65f, up ? 1.15f : drill ? -.05f : .55f);
            Vector2 size = up ? new Vector2(1.1f, 1.2f) : new Vector2(1.2f, .9f);
            if (Current == MarioMove.GetUpAttack) { center = body.position + Vector2.up * .55f; size.x = 2; }
            float damage = Current == MarioMove.ForwardTilt ? 9 : Current == MarioMove.UpTilt ? 8 : Current == MarioMove.DownTilt ? 10 :
                Current == MarioMove.DashAttack ? 9 : Current == MarioMove.UpSmash ? 15 : Current == MarioMove.ForwardSmash ? 15 : Current == MarioMove.DownSmash ? (index == 0 ? 13 : 11) :
                Current == MarioMove.NeutralAir ? 10 : Current == MarioMove.ForwardAir ? 16 : Current == MarioMove.BackAir ? 13 : Current == MarioMove.UpAir ? 9 : drill ? 2 : Current == MarioMove.LedgeAttack ? 6 : 8;
            var reaction = linking ? new HitReaction(new Vector2(.4f, .1f), Vector2.zero, .18f) :
                IsSmash(Current) ? new HitReaction(up ? new Vector2(.8f, 7) : new Vector2(5, 3), new Vector2(.035f, .03f), .28f) :
                up ? new HitReaction(new Vector2(.6f, 4.4f), new Vector2(.006f, .025f), .25f) : new HitReaction(new Vector2(3, 1.8f), new Vector2(.02f, .015f), .24f);
            if (Current == MarioMove.ForwardAir && !motor.Grounded) { reaction.baseVelocity.y = -6; reaction.growthPerPercent.y = -.02f; }
            if (IsSmash(Current)) { damage *= combat.StrongPower; reaction.baseVelocity *= combat.StrongPower; reaction.growthPerPercent *= combat.StrongPower; }
            Hit(center, size, index, damage, dir, reaction);
        }
        private void TryLedgeCatch()
        {
            if (Time.time < nextLedgeCatch || !combat.CanStartAction || motor.Grounded || motor.Velocity.y > 0) return;
            var floor = GameObject.Find("StageCollision")?.GetComponent<Collider2D>(); if (floor == null) return;
            Bounds bounds = floor.bounds; float edge = body.position.x < bounds.center.x ? bounds.min.x : bounds.max.x;
            int toward = body.position.x < bounds.center.x ? 1 : -1;
            if ((body.position.x - edge) * toward > .1f || Mathf.Abs(body.position.x - edge) > .65f || body.position.y > bounds.max.y + .15f || body.position.y < bounds.max.y - 1.1f) return;
            motor.GetLedgePositions(bounds, toward, out ledgeOutside, out ledgeInside);
            if (!TryMove(MarioMove.LedgeHang)) return;
            facing = toward; motor.SetAirSuspended(true); body.position = ledgeOutside;
        }
        // External status/item systems select registered native poses through named, gated adapters.
        public bool TryItemAnimation(string id)
        {
            if (Array.IndexOf(ItemClips, id) < 0 || !TryMove(MarioMove.ItemAction)) return false;
            clip = id; duration = .45f; return true;
        }
        public bool TryStatusAnimation(string id, float seconds)
        {
            if (Array.IndexOf(StatusClips, id) < 0 || !TryMove(MarioMove.Status)) return false;
            clip = id; duration = Mathf.Clamp(seconds, .1f, 3); return true;
        }
        public static readonly string[] ItemClips = { "ra", "itempick", "ir", "isr", "ist", "isw", "itb", "itba", "itd", "itda", "itf", "itfa", "itu", "itua" };
        public static readonly string[] StatusClips = { "sleep", "dm", "hb", "ko", "ds", "gu", "gur", "ls", "tcr", "techg", "edgelean", "wait1_", "rs", "rt", "la" };
        private void LateUpdate()
        {
            if (!Available || !visual.enabled || combat.RoundLocked || (BattleMenu.Active != null && BattleMenu.Active.IsOpen)) return;
            if (Active)
            {
                visual.color = Invulnerable ? new Color(.6f, .85f, 1, .65f) : Color.white;
                visual.sprite = Library.Pose(clip, Current == MarioMove.Hold ? 1 : (Time.time - began) / duration); visual.flipX = facing < 0; return;
            }
            if (combat.Captured) { visual.sprite = Library.Pose("h", 0); return; }
            if (combat.Stunned) { visual.sprite = Library.Pose(combat.Damage > 80 ? (motor.Velocity.y < 0 ? "tumble" : "flying") : "h", Mathf.Repeat(Time.time * 3, 1)); return; }
            if (combat.EntrancePlaying)
            {
                if (!entranceEffects)
                {
                    entranceEffects = true;
                    MarioMoveEffect.Attach(combat, "pipeb", Vector2.zero, .5f);
                    MarioMoveEffect.Attach(combat, "pipef", Vector2.zero, .5f);
                }
                return;
            }
            entranceEffects = false;
            if (combat.Busy || defense.Active) return;
            if (motor.Grounded && !wasGrounded)
            {
                spinningLanding &= Time.time <= drillLandUntil;
                passiveClip = spinningLanding ? "landdrill" : lastY < -8 ? "l" : "l"; passiveBegan = Time.time;
                if (spinningLanding) Hit(body.position + Vector2.up * .2f, new Vector2(1.4f, .5f), 99, 2, Facing, new HitReaction(new Vector2(1, 2), Vector2.zero, .2f));
            }
            wasGrounded = motor.Grounded; lastY = motor.Velocity.y;
            if (motor.Grounded || Time.time > drillLandUntil) spinningLanding = false;
            if (Time.time - passiveBegan < .15f && passiveClip != null) { visual.sprite = Library.Pose(passiveClip, (Time.time - passiveBegan) / .15f); return; }
            if (motor.Crouching) { visual.sprite = Library.Pose("c", 1); return; }
            if (!motor.Grounded)
            {
                visual.sprite = Library.Pose(motor.AirJumpUsed ? "jj" : motor.Velocity.y <= 0 ? "f" : "j", Mathf.Clamp01((10 - motor.Velocity.y) / 20)); return;
            }
            if (motor.Grounded && Mathf.Abs(lastX) > 3 && Mathf.Abs(motor.Velocity.x) < 2)
            { passiveClip = "rt"; passiveBegan = Time.time; }
            else if (motor.Grounded && Mathf.Abs(lastX) < .1f && Mathf.Abs(motor.Velocity.x) > .5f)
            { passiveClip = "rs"; passiveBegan = Time.time; }
            lastX = motor.Velocity.x;
            if (Mathf.Abs(motor.Velocity.x) < .1f)
            {
                var floor = GameObject.Find("StageCollision")?.GetComponent<Collider2D>();
                if (floor != null && Mathf.Min(Mathf.Abs(body.position.x - floor.bounds.min.x), Mathf.Abs(body.position.x - floor.bounds.max.x)) < .3f)
                    visual.sprite = Library.Pose("edgelean", .5f);
            }
            if (Mathf.Abs(motor.Velocity.x) > .1f && Mathf.Abs(motor.Velocity.x) < 2.5f) visual.sprite = Library.Pose("w", Mathf.Repeat(Time.time * 1.5f, 1));
        }
        private void OnDisable() { if (combat != null) ResetSkills(); }
        private void OnGUI()
        {
            if (!Available || combat.RoundLocked || (BattleMenu.Active != null && BattleMenu.Active.IsOpen)) return;
            var matrix = GUI.matrix; var color = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
            float x = combat.PlayerIndex == 0 ? 40 : 940;
            GUI.Box(new Rect(x, 75, 300, 32), FinalReady ? "FINAL READY  [" + (combat.PlayerIndex == 0 ? "O" : "K") + "]" : "FINAL " + Mathf.FloorToInt(FinalMeter) + "% | M: MOVES");
            GUI.color = new Color(1, .7f, .15f); GUI.DrawTexture(new Rect(x, 105, 300 * FinalMeter / 100, 3), Texture2D.whiteTexture); GUI.color = Color.white;
            if (help && combat.PlayerIndex == SkillHelpPanel.Player)
            {
                GUI.Box(new Rect(180, 115, 920, 440), "MARIO — M CLOSE / TAB PLAYER");
                GUI.Label(new Rect(200, 155, 650, 360),
                    "P/J: 3 taps = punch > punch > kick. Held direction + attack = tilt. Run + attack = slide.\n\n" +
                    "Air: neutral kick; side = forward punch; Shift = back kick; up = flip kick; down = drill.\n\n" +
                    "P+O / J+K or tap direction+attack = charge smash; release attack. Up/down aim changes smash.\n" +
                    "W+O / Up+K: recovery uppercut (carries the opponent, project rule).\n\n" +
                    "O/K: fireball. Side+O/K: Cape (reflect / reverse). Down+O/K: Star Spin.\n" +
                    "U/H: grab (or shield+attack). While holding: P/J = 1% pummel (max 4), direction = throw.\n\n" +
                    "I/L: shield. Shield+side/down: roll/spot. Air shield: air dodge; shield on landing: tech.\n" +
                    "Ledge: up/side = climb; attack = ledge kick; dodge = roll; down = drop.\n\n" +
                    "1/2 (+direction): taunt. Neutral O/K: Mario Finale at 100 meter.\n" +
                    "PgUp/PgDn: inspect all native sprite groups at right.", new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true });
                int index = (galleryIndex % Library.clips.Length + Library.clips.Length) % Library.clips.Length;
                var record = Library.clips[index]; Sprite pose = record.Pose(Mathf.Repeat(Time.unscaledTime * .7f, 1)); Rect crop = record.crop;
                if (GUI.Button(new Rect(870, 490, 85, 30), "Previous")) galleryIndex--;
                if (GUI.Button(new Rect(965, 490, 85, 30), "Next")) galleryIndex++;
                GUI.Label(new Rect(870, 165, 210, 45), record.id + " / " + record.frames.Length + " frames");
                float h = Mathf.Min(240, 190 * crop.height / Mathf.Max(1, crop.width));
                GUI.DrawTextureWithTexCoords(new Rect(870, 225, 190, h), pose.texture, new Rect((pose.rect.x + crop.x) / pose.texture.width, (pose.rect.y + crop.y) / pose.texture.height, crop.width / pose.texture.width, crop.height / pose.texture.height));
            }
            GUI.color = color; GUI.matrix = matrix;
        }
    }
}
