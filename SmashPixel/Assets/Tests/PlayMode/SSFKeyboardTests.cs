#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SmashPixel.Tests
{
    public sealed class SSFKeyboardTests
    {
        private Keyboard keyboard, previousKeyboard;
        private InputSettings.BackgroundBehavior backgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode editorBehavior;
        private FighterCombat fighter, target;
        private KeyboardFighterInput input;
        private Rigidbody2D body, other;
        private float floor, maximumDelta;
        private Key Attack => fighter.PlayerIndex == 0 ? Key.P : Key.J;
        private Key Special => fighter.PlayerIndex == 0 ? Key.O : Key.K;
        private Key Shield => fighter.PlayerIndex == 0 ? Key.I : Key.L;
        private Key Grab => fighter.PlayerIndex == 0 ? Key.U : Key.H;
        private Key Right => fighter.PlayerIndex == 0 ? Key.D : Key.RightArrow;
        private Key Up => fighter.PlayerIndex == 0 ? Key.W : Key.UpArrow;
        private Key Down => fighter.PlayerIndex == 0 ? Key.S : Key.DownArrow;
        [UnitySetUp] public IEnumerator Setup()
        {
            maximumDelta = Time.maximumDeltaTime; Time.maximumDeltaTime = .05f;
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(.4f);
            // Batch tests have no focused Game view. Process synthetic device events in the
            // player update rather than the Editor-only input buffer, then restore both settings.
            backgroundBehavior = InputSystem.settings.backgroundBehavior;
            editorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            previousKeyboard = Keyboard.current; keyboard = InputSystem.AddDevice<Keyboard>();
            // KeyControl starts edge tracking lazily; arm every binding before injecting the first key-down.
            FighterKeybinds.Read(keyboard, 0); FighterKeybinds.Read(keyboard, 1);
            floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
        }
        [TearDown] public void Cleanup()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
            InputSystem.settings.backgroundBehavior = backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorBehavior;
            Time.maximumDeltaTime = maximumDelta;
        }
        private IEnumerator Choose(int slot, int character)
        {
            SetKeys();
            var menu = BattleMenu.Active; menu.OpenSelection(); menu.SelectMode(OpponentMode.Local);
            menu.SelectCharacter(slot, character); menu.SelectCharacter(1 - slot, 1 - character); menu.StartBattle();
            yield return new WaitForSeconds(1);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            fighter = fighters.Single(f => f.PlayerIndex == slot); target = fighters.Single(f => f != fighter);
            foreach (var f in fighters)
            {
                f.ExternalControl = true; f.GetComponent<FighterDefense>().ExternalControl = true;
                f.GetComponent<KeyboardFighterInput>().enabled = false; f.GetComponent<FighterMotor>().SetInputSource(null);
            }
            input = fighter.GetComponent<KeyboardFighterInput>(); body = fighter.GetComponent<Rigidbody2D>(); other = target.GetComponent<Rigidbody2D>();
            yield return ResetPose();
        }
        private IEnumerator ResetPose(float gap = 3)
        {
            SetKeys(); fighter.ResetCombat(); target.ResetCombat();
            body.position = new Vector2(0, floor + .02f); other.position = new Vector2(gap, floor + .02f);
            body.linearVelocity = other.linearVelocity = Vector2.zero;
            fighter.GetComponentInChildren<SpriteRenderer>().flipX = false;
            input.ApplyKeyboardState(FighterKeybinds.Read(keyboard, fighter.PlayerIndex)); input.ConsumeCommand();
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
        }
        private void SetKeys(params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); InputSystem.Update();
        }
        private FighterKeyboardState Dispatch(params Key[] keys)
        {
            SetKeys(keys); var state = FighterKeybinds.Read(keyboard, fighter.PlayerIndex);
            input.ApplyKeyboardState(state); fighter.ApplyKeyboardState(state);
            fighter.GetComponent<FighterDefense>().ApplyKeyboardState(state);
            fighter.LinkSkills?.ApplyKeyboardState(state); fighter.MarioSkills?.ApplyKeyboardState(state);
            return state;
        }
        [UnityTest] public IEnumerator PlayerBindingsNeverShareActionKeysAndSupportMacAndNumpad()
        {
            SetKeys(Key.P, Key.O, Key.I, Key.U, Key.Digit1, Key.LeftShift);
            var p1 = FighterKeybinds.Read(keyboard, 0); var p2 = FighterKeybinds.Read(keyboard, 1);
            Assert.IsTrue(p1.Attack.Held && p1.Special.Held && p1.Shield.Held && p1.Grab.Held && p1.Taunt.Held && p1.Modifier);
            Assert.IsFalse(p2.Attack.Held || p2.Special.Held || p2.Shield.Held || p2.Grab.Held || p2.Taunt.Held || p2.Modifier);
            SetKeys(Key.J, Key.K, Key.L, Key.H, Key.Digit2, Key.RightShift);
            p1 = FighterKeybinds.Read(keyboard, 0); p2 = FighterKeybinds.Read(keyboard, 1);
            Assert.IsFalse(p1.Attack.Held || p1.Special.Held || p1.Shield.Held || p1.Grab.Held || p1.Taunt.Held || p1.Modifier);
            Assert.IsTrue(p2.Attack.Held && p2.Special.Held && p2.Shield.Held && p2.Grab.Held && p2.Taunt.Held && p2.Modifier);
            SetKeys(Key.Numpad3, Key.Numpad2, Key.Numpad1, Key.Numpad4);
            p2 = FighterKeybinds.Read(keyboard, 1); Assert.IsTrue(p2.Attack.Held && p2.Special.Held && p2.Shield.Held && p2.Taunt.Held);
            yield return null;
        }
        [UnityTest] public IEnumerator NormalTiltSmashChargeAndUpSpecialRouteForBothCharactersAndSlots()
        {
            foreach (int slot in new[] { 0, 1 }) foreach (int character in new[] { 0, 1 })
            {
                yield return Choose(slot, character);
                var initial = Dispatch(Attack); Assert.IsTrue(character == 0 ? fighter.MarioSkills.Current == MarioMove.Jab : fighter.LinkSkills.JabStep == 1,
                    $"Slot {slot} char {character}: attack held={initial.Attack.Held} pressed={initial.Attack.Pressed} aim={initial.Aim} grounded={fighter.GetComponent<FighterMotor>().Grounded} canStart={fighter.CanStartAction} entrance={fighter.EntrancePlaying} locked={fighter.RoundLocked}");
                yield return ResetPose();
                Dispatch(Right); yield return null; Dispatch(Right, Attack);
                Assert.IsFalse(fighter.StrongCharging); Assert.IsTrue(character == 0 ? fighter.MarioSkills.Current == MarioMove.ForwardTilt : fighter.LinkSkills.Current == LinkMove.ForwardTilt);
                yield return ResetPose();
                Dispatch(Right, Attack); Assert.IsTrue(fighter.StrongCharging);
                yield return new WaitForSeconds(.25f); Assert.IsTrue(fighter.StrongCharging); Dispatch(Right);
                Assert.IsFalse(fighter.StrongCharging); Assert.IsTrue(character == 0 ? fighter.MarioSkills.Current == MarioMove.ForwardSmash : fighter.LinkSkills.Current == LinkMove.ForwardSmash);
                yield return ResetPose();
                Dispatch(Attack, Special); Assert.IsTrue(fighter.StrongCharging); Assert.IsFalse(fighter.BowCharging); Dispatch();
                Assert.IsTrue(character == 0 ? fighter.MarioSkills.Current == MarioMove.ForwardSmash : fighter.LinkSkills.Current == LinkMove.ForwardSmash);
                yield return ResetPose();
                Dispatch(Up, Attack); Assert.IsTrue(fighter.StrongCharging); Assert.IsFalse(input.ConsumeCommand().JumpPressed);
                Dispatch(Up); Assert.IsTrue(character == 0 ? fighter.MarioSkills.Current == MarioMove.UpSmash : fighter.LinkSkills.Current == LinkMove.UpSmash);
                yield return ResetPose();
                Dispatch(Up, Special); Assert.Greater(body.linearVelocity.y, 0); Assert.IsFalse(fighter.RecoveryAvailable);
                Assert.IsFalse(input.ConsumeCommand().JumpPressed, "Recovery cannot spend a double jump at the same time.");
            }
        }
        [UnityTest] public IEnumerator ShieldRollAirDodgeGrabPummelThrowAndFinalUseNewKeys()
        {
            foreach (int slot in new[] { 0, 1 }) foreach (int character in new[] { 0, 1 })
            {
                yield return Choose(slot, character);
                var defense = fighter.GetComponent<FighterDefense>();
                Dispatch(Shield); Assert.IsTrue(defense.Shielding); Dispatch(Shield, Right);
                Assert.IsTrue(defense.Dodging); Assert.AreEqual(1, defense.DodgeDirection);
                yield return ResetPose(); Dispatch(Shield, Down); Assert.IsTrue(defense.Dodging); Assert.AreEqual(0, defense.DodgeDirection);
                yield return ResetPose(); body.position += Vector2.up * 3; yield return new WaitForFixedUpdate(); yield return null;
                Dispatch(Shield); Assert.IsTrue(character == 0 ? fighter.MarioSkills.Current == MarioMove.AirDodge : fighter.LinkSkills.Current == LinkMove.AirDodge);
                yield return ResetPose(.65f); Dispatch(Grab); yield return new WaitForSeconds(.55f);
                Assert.IsTrue(target.Captured); Dispatch(Attack); yield return new WaitForSeconds(.15f); Assert.AreEqual(1, target.Damage);
                Dispatch(); yield return new WaitForSeconds(.2f); Dispatch(Right); yield return new WaitForSeconds(.5f);
                Assert.IsFalse(target.Captured); Assert.Greater(target.Damage, 1);
                yield return ResetPose(.65f); Dispatch(Shield); Dispatch(Shield, Attack); yield return new WaitForSeconds(.55f);
                Assert.IsTrue(target.Captured, "Shield+attack must grab out of shield.");
                yield return ResetPose();
                if (character == 0) fighter.MarioSkills.AwardFinal(100); else fighter.LinkSkills.AwardFinal(100);
                Dispatch(Special); Assert.IsTrue(character == 0 ? fighter.MarioSkills.Current == MarioMove.Final : fighter.LinkSkills.Current == LinkMove.Final);
            }
        }
        [UnityTest] public IEnumerator HeldBombUsesAttackOrSpecialBeforeRecoveryAndFinalShortcuts()
        {
            foreach (int slot in new[] { 0, 1 })
            {
                yield return Choose(slot, 1);
                Assert.IsTrue(fighter.LinkSkills.TryMove(LinkMove.Bomb)); yield return new WaitForSeconds(.5f);
                Assert.IsTrue(fighter.LinkSkills.HoldingBomb); fighter.LinkSkills.AwardFinal(100);
                Dispatch(Up, Special);
                Assert.AreEqual(LinkMove.BombThrow, fighter.LinkSkills.Current);
                Assert.IsTrue(fighter.RecoveryAvailable); Assert.AreEqual(100, fighter.LinkSkills.FinalMeter);
                yield return new WaitForSeconds(.2f);
                Assert.IsFalse(fighter.LinkSkills.HoldingBomb);
                Assert.IsTrue(Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Any(w => w.Owner == fighter && !w.IsHeld));
                yield return ResetPose();
                Assert.IsTrue(fighter.LinkSkills.TryMove(LinkMove.Bomb)); yield return new WaitForSeconds(.5f);
                fighter.LinkSkills.AwardFinal(100); Dispatch(Special);
                Assert.AreEqual(LinkMove.BombThrow, fighter.LinkSkills.Current); Assert.AreEqual(100, fighter.LinkSkills.FinalMeter);
                yield return ResetPose();
                Assert.IsTrue(fighter.LinkSkills.TryMove(LinkMove.Bomb)); yield return new WaitForSeconds(.5f);
                Dispatch(Attack); Assert.AreEqual(LinkMove.BombThrow, fighter.LinkSkills.Current);
                Assert.IsFalse(fighter.StrongCharging);
            }
        }
        [UnityTest] public IEnumerator NewSpecialKeyChargesAndReleasesBowAndCastsMarioFireball()
        {
            foreach (int slot in new[] { 0, 1 }) foreach (int character in new[] { 0, 1 })
            {
                yield return Choose(slot, character); Dispatch(Special);
                if (character == 1) { Assert.IsTrue(fighter.BowCharging); yield return new WaitForSeconds(.4f); Assert.Greater(fighter.BowCharge, 0); Dispatch(); }
                else yield return new WaitForSeconds(.2f);
                yield return new WaitForSeconds(.12f);
                Assert.IsTrue(Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Any(p => p.Owner == fighter));
            }
        }
    }
}
#endif
