using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SmashPixel.Tests
{
    public sealed class CombatIntegrationTests
    {
        private GameObject first, second;
        private float previousMaximumDelta;
        [SetUp] public void BoundTestFrameTime()
        {
            previousMaximumDelta = Time.maximumDeltaTime;
            Time.maximumDeltaTime = .05f;
        }
        private FighterCombat Make(string name, float x)
        {
            var root = new GameObject(name);
            root.transform.position = new Vector2(x, 0);
            root.AddComponent<Rigidbody2D>().gravityScale = 0;
            var shape = root.AddComponent<CapsuleCollider2D>();
            shape.size = new Vector2(0.4f, 1);
            shape.offset = new Vector2(0, 0.5f);
            root.AddComponent<FighterMotor>();
            root.AddComponent<SpriteRenderer>();
            var combat = root.AddComponent<FighterCombat>();
            combat.ExternalControl = true;
            return combat;
        }
        [TearDown] public void Cleanup()
        { Object.DestroyImmediate(first); Object.DestroyImmediate(second); Time.maximumDeltaTime = previousMaximumDelta; }

        [UnityTest] public IEnumerator AttackHitsOnceAndRejectsRetriggerDuringRecovery()
        {
            var attacker = Make("Attacker", 0); first = attacker.gameObject;
            var target = Make("Target", 0.8f); second = target.gameObject;
            Assert.IsTrue(attacker.TryAttack());
            Assert.IsFalse(attacker.TryAttack());
            yield return new WaitForSeconds(0.22f);
            Assert.AreEqual(7, target.Damage);
            Assert.IsTrue(target.Stunned);
            Assert.IsFalse(target.TryAttack());
            Assert.Greater(second.GetComponent<Rigidbody2D>().linearVelocity.x, 0);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(7, target.Damage);
            Assert.IsFalse(target.Stunned);
            Assert.IsTrue(attacker.TryAttack());
            target.ResetCombat();
            Assert.AreEqual(0, target.Damage);
        }
        [UnityTest] public IEnumerator LinkAerialKickHitsAheadInBothDirectionsButNotBehind()
        {
            var attacker = Make("Link", 0); first = attacker.gameObject;
            var target = Make("Target", -.8f); second = target.gameObject;
            attacker.Configure(1, null, null);
            var durations = new float[27];
            for (int i = 0; i < durations.Length; i++) durations[i] = .03f;
            attacker.ConfigureAerial(new Sprite[27], durations);
            Assert.IsTrue(attacker.TryAttack());
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(0, target.Damage, "A forward kick must not hit behind Link.");
            var body = second.GetComponent<Rigidbody2D>();
            foreach (int facing in new[] { 1, -1 })
            {
                first.GetComponent<SpriteRenderer>().flipX = facing < 0;
                body.position = new Vector2(facing * .8f, 0);
                body.linearVelocity = Vector2.zero;
                target.ResetCombat();
                Assert.IsTrue(attacker.TryAttack());
                yield return new WaitForSeconds(.06f);
                Assert.AreEqual(0, target.Damage);
                yield return new WaitForSeconds(.18f);
                Assert.AreEqual(11, target.Damage);
                Assert.Greater(body.linearVelocity.x * facing, 0);
                Assert.AreEqual(facing < 0, first.GetComponent<SpriteRenderer>().flipX);
                yield return new WaitForSeconds(.24f);
                Assert.AreEqual(11, target.Damage);
            }
            Assert.IsTrue(attacker.TryAttack());
            attacker.ReceiveHit(7, 1);
            Assert.IsFalse(attacker.AerialAttacking);
            attacker.ResetCombat();
            Assert.IsFalse(attacker.Busy);
        }

        [UnityTest] public IEnumerator LinkCompletesKickAndRetractsWithoutLanding()
        {
            var attacker = Make("Airborne Link", 0); first = attacker.gameObject;
            attacker.Configure(1, null, null);
            first.transform.position = new Vector2(0, 2);
            var texture = new Texture2D(1, 1);
            var poses = new Sprite[27];
            var durations = new float[27];
            for (int i = 0; i < poses.Length; i++)
            {
                poses[i] = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
                durations[i] = .03f;
            }
            try
            {
                attacker.ConfigureAerial(poses, durations);
                Assert.IsTrue(attacker.TryAttack());
                bool sawRetractionPose = false;
                float until = Time.time + .48f;
                while (Time.time < until)
                {
                    yield return null;
                    sawRetractionPose |= System.Array.IndexOf(poses, first.GetComponent<SpriteRenderer>().sprite) >= 19;
                }
                Assert.IsTrue(sawRetractionPose, "The retraction frames should play without touching the ground.");
                Assert.IsFalse(first.GetComponent<FighterMotor>().Grounded);
                Assert.IsFalse(attacker.Busy, "The aerial must finish even if Link never lands.");
                Assert.IsFalse(attacker.AerialAttacking);
                Assert.IsTrue(attacker.TryAttack(), "Link can act again after the complete aerial.");
            }
            finally
            {
                foreach (var sprite in poses) Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        [UnityTest] public IEnumerator LinkRetractionFramesCannotHitANewTarget()
        {
            var attacker = Make("Airborne Link", 0); first = attacker.gameObject;
            attacker.Configure(1, null, null);
            var durations = new float[27];
            for (int i = 0; i < durations.Length; i++) durations[i] = .03f;
            attacker.ConfigureAerial(new Sprite[27], durations);
            Assert.IsTrue(attacker.TryAttack());
            yield return new WaitForSeconds(.31f);
            var target = Make("Late Target", .8f); second = target.gameObject;
            yield return new WaitForSeconds(.18f);
            Assert.AreEqual(0, target.Damage, "The kick hit window ends before retraction, even in midair.");
        }

        [UnityTest] public IEnumerator MarioAerialKicksForwardOnce()
        {
            var attacker = Make("Mario", 0); first = attacker.gameObject;
            var target = Make("Target", .8f); second = target.gameObject;
            attacker.ConfigureMoves(new Sprite[2], new Sprite[7]);
            Assert.IsTrue(attacker.TryAttack());
            Assert.IsTrue(attacker.AerialAttacking);
            yield return new WaitForSeconds(.18f);
            Assert.AreEqual(10, target.Damage);
            Assert.IsFalse(first.GetComponent<SpriteRenderer>().flipX);
            Assert.Greater(second.GetComponent<Rigidbody2D>().linearVelocity.x, 0);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(10, target.Damage);
            Assert.IsFalse(attacker.Busy);
            first.GetComponent<SpriteRenderer>().flipX = true;
            second.GetComponent<Rigidbody2D>().position = new Vector2(-.8f, 0);
            second.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            target.ResetCombat();
            Assert.IsTrue(attacker.TryAttack());
            yield return new WaitForSeconds(.18f);
            Assert.IsTrue(first.GetComponent<SpriteRenderer>().flipX);
            Assert.AreEqual(10, target.Damage);
            Assert.Less(second.GetComponent<Rigidbody2D>().linearVelocity.x, 0);
        }

        [UnityTest] public IEnumerator StrongRequiresGroundAndRecoversMoreSlowly()
        {
            var attacker = Make("Mario", 0); first = attacker.gameObject;
            var target = Make("Target", .8f); second = target.gameObject;
            attacker.ConfigureMoves(new Sprite[9], null);
            Assert.IsFalse(attacker.TryStrongAttack());
            typeof(FighterMotor).GetProperty("Grounded").SetValue(first.GetComponent<FighterMotor>(), true);
            Assert.IsTrue(attacker.TryStrongAttack());
            Assert.IsFalse(attacker.TryAttack());
            yield return new WaitForSeconds(.24f);
            Assert.AreEqual(14, target.Damage);
            Assert.Greater(second.GetComponent<Rigidbody2D>().linearVelocity.x, 6);
            yield return new WaitForSeconds(.19f);
            Assert.IsTrue(attacker.Busy);
            yield return new WaitForSeconds(.34f);
            Assert.IsFalse(attacker.Busy);
            attacker.Configure(1, null, null);
            second.GetComponent<Rigidbody2D>().position = new Vector2(.8f, 0);
            second.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            target.ResetCombat();
            Assert.IsTrue(attacker.TryStrongAttack());
            yield return new WaitForSeconds(.24f);
            Assert.AreEqual(16, target.Damage);
        }

        [UnityTest] public IEnumerator SpecialsFireOnceAtRangeInBothDirectionsAndClearOnReset()
        {
            var attacker = Make("Shooter", 0); first = attacker.gameObject;
            var target = Make("Target", 2); second = target.gameObject;
            attacker.ConfigureSpecial(new Sprite[6], new Sprite[4]);
            Assert.IsTrue(attacker.TrySpecialAttack());
            Assert.IsFalse(attacker.TrySpecialAttack());
            yield return new WaitForSeconds(.06f);
            Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(0, target.Damage);
            yield return new WaitForSeconds(.32f);
            Assert.AreEqual(6, target.Damage);
            Assert.AreEqual(0, attacker.Damage);
            yield return new WaitForSeconds(.15f);
            Assert.AreEqual(6, target.Damage);

            attacker.Configure(1, null, null);
            first.GetComponent<SpriteRenderer>().flipX = true;
            target.ResetCombat();
            second.GetComponent<Rigidbody2D>().position = new Vector2(-2, 0);
            second.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Assert.IsTrue(attacker.TrySpecialAttack());
            yield return new WaitForSeconds(.55f);
            Assert.AreEqual(6, target.Damage);
            Assert.Less(second.GetComponent<Rigidbody2D>().linearVelocity.x, 0);

            yield return new WaitForSeconds(.1f);
            second.GetComponent<Rigidbody2D>().position = new Vector2(4, 0);
            Assert.IsTrue(attacker.TrySpecialAttack());
            yield return new WaitForSeconds(.28f);
            Assert.AreEqual(1, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
            attacker.ResetCombat();
            Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
        }

        [UnityTest] public IEnumerator BowChargeHoldsUntilReleaseScalesDamageAndCancelsOnHit()
        {
            var link = Make("Archer", 0); first = link.gameObject;
            var target = Make("Target", 1.7f); second = target.gameObject;
            link.Configure(1, null, null);
            link.ConfigureSpecial(new Sprite[22], new Sprite[2]);
            first.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            second.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            // Tap: a mandatory draw delay, a weak short shot, and one hit.
            Assert.IsTrue(link.TryBeginBowCharge());
            link.ReleaseBow();
            yield return new WaitForSeconds(.1f);
            Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
            yield return new WaitForSeconds(.55f);
            Assert.AreEqual(6, target.Damage);
            link.ResetCombat(); target.ResetCombat();
            second.GetComponent<Rigidbody2D>().position = new Vector2(1.7f, 0);
            second.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Assert.IsTrue(link.TryBeginBowCharge());
            yield return new WaitForSeconds(.6f);
            Assert.IsTrue(link.BowCharging);
            Assert.IsTrue(link.Busy);
            Assert.IsFalse(link.TryAttack());
            Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
            Assert.That(link.BowCharge, Is.InRange(.3f, .7f));
            link.ReleaseBow();
            yield return new WaitForSeconds(.3f);
            Assert.Greater(target.Damage, 9);
            Assert.Less(target.Damage, 16);
            link.ResetCombat(); target.ResetCombat();
            second.GetComponent<Rigidbody2D>().position = new Vector2(1.7f, 0);
            second.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Assert.IsTrue(link.TrySpecialAttack(1.08f));
            yield return new WaitForSeconds(1.35f);
            Assert.AreEqual(16, target.Damage);
            link.ResetCombat(); target.ResetCombat();
            Assert.IsTrue(link.TryBeginBowCharge());
            yield return new WaitForSeconds(.25f);
            link.ReceiveHit(3, -1);
            Assert.IsFalse(link.BowCharging);
            link.ReleaseBow();
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
            link.ResetCombat();
            Assert.IsTrue(link.TryBeginBowCharge());
            link.ResetCombat();
            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(link.Busy);
            Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
        }

        [UnityTest] public IEnumerator FullChargeWaitsForReleaseAndArrowFollowsMirroredBallisticArc()
        {
            var link = Make("Archer", 0); first = link.gameObject;
            link.Configure(1, null, null);
            link.ConfigureSpecial(new Sprite[22], new Sprite[2]);
            var body = first.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.position = new Vector2(0, 5);
            foreach (int facing in new[] { 1, -1 })
            {
                first.GetComponent<SpriteRenderer>().flipX = facing < 0;
                Assert.IsTrue(link.TryBeginBowCharge());
                yield return new WaitForSeconds(.8f);
                Assert.IsTrue(link.BowCharging);
                Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
                yield return new WaitForSeconds(.36f);
                Assert.IsTrue(link.BowCharging);
                Assert.AreEqual(1, link.BowCharge);
                Assert.AreEqual(0, Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Length);
                link.ReleaseBow();
                yield return new WaitForSeconds(.04f);
                Assert.IsFalse(link.BowCharging);
                var shot = Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None)[0];
                Assert.AreEqual(facing * 12, shot.Velocity.x, .01f);
                Assert.Greater(shot.Velocity.y, 0);
                Vector2 expected = shot.PredictPosition(.5f);
                Vector2 origin = shot.transform.position;
                yield return new WaitForSeconds(.5f);
                Assert.Less(shot.Velocity.y, 0);
                Assert.Greater((shot.transform.position.x - origin.x) * facing, 5.8f);
                Assert.AreEqual(expected.y, shot.transform.position.y, .25f);
                // The artwork turns nose-down with its velocity in either direction.
                float angle = Mathf.DeltaAngle(0, shot.transform.eulerAngles.z);
                Assert.Less(angle * facing, 0);
                Assert.IsFalse(link.Busy);
                link.ResetCombat();
                yield return null;
            }
        }

        [UnityTest] public IEnumerator ShieldBlocksBreaksAndResets()
        {
            var fighter = Make("Defender", 0); first = fighter.gameObject;
            var defense = first.AddComponent<FighterDefense>();
            yield return null;
            typeof(FighterMotor).GetProperty("Grounded").SetValue(first.GetComponent<FighterMotor>(), true);
            Assert.IsTrue(defense.SetShield(true));
            Assert.IsFalse(fighter.TryAttack());
            fighter.ReceiveHit(6, 1);
            Assert.AreEqual(0, fighter.Damage);
            Assert.AreEqual(77, defense.ShieldHealth);
            fighter.ReceiveHit(16, 1);
            fighter.ReceiveHit(14, 1);
            Assert.IsTrue(defense.ShieldBroken);
            Assert.AreEqual(0, fighter.Damage);
            Assert.IsFalse(defense.SetShield(true));
            Assert.IsFalse(defense.TryDodge(1));
            fighter.ReceiveHit(9, 1);
            Assert.AreEqual(9, fighter.Damage);
            Assert.IsTrue(defense.ShieldBroken);
            fighter.ResetCombat();
            Assert.AreEqual(100, defense.ShieldHealth);
            Assert.IsFalse(defense.Active);
        }

        [UnityTest] public IEnumerator DodgeInvulnerabilityExpiresAndCannotBeChained()
        {
            var fighter = Make("Defender", 0); first = fighter.gameObject;
            var defense = first.AddComponent<FighterDefense>();
            yield return null;
            Assert.IsFalse(defense.TryDodge(1));
            typeof(FighterMotor).GetProperty("Grounded").SetValue(first.GetComponent<FighterMotor>(), true);
            Assert.IsTrue(defense.TryDodge(-1));
            Assert.IsFalse(fighter.TrySpecialAttack());
            fighter.ReceiveHit(9, 1);
            Assert.AreEqual(0, fighter.Damage);
            Assert.IsFalse(defense.TryDodge(1));
            yield return new WaitForSeconds(.27f);
            Assert.Less(first.transform.position.x, -.5f);
            fighter.ReceiveHit(9, 1);
            Assert.AreEqual(9, fighter.Damage);
            Assert.IsFalse(defense.Dodging);
            yield return new WaitForSeconds(.3f);
            Assert.IsFalse(defense.TryDodge(1));
            yield return new WaitForSeconds(.2f);
            Assert.IsTrue(defense.TryDodge(0));
            Assert.AreEqual(0, first.GetComponent<Rigidbody2D>().linearVelocity.x);
        }

        [UnityTest] public IEnumerator ReleasedShieldRegenerates()
        {
            var fighter = Make("Defender", 0); first = fighter.gameObject;
            var defense = first.AddComponent<FighterDefense>();
            yield return null;
            typeof(FighterMotor).GetProperty("Grounded").SetValue(first.GetComponent<FighterMotor>(), true);
            defense.SetShield(true);
            fighter.ReceiveHit(9, 1);
            float health = defense.ShieldHealth;
            defense.SetShield(false);
            yield return new WaitForSeconds(.9f);
            Assert.Greater(defense.ShieldHealth, health);
            Assert.LessOrEqual(defense.ShieldHealth, 100);
            Assert.IsTrue(fighter.TryAttack());
        }

        [UnityTest] public IEnumerator LinkCanCancelTheCompletedKickIntoRecovery()
        {
            var attacker = Make("Link", 0); first = attacker.gameObject;
            attacker.Configure(1, null, null);
            var durations = new float[27];
            for (int i = 0; i < durations.Length; i++) durations[i] = .03f;
            attacker.ConfigureAerial(new Sprite[27], durations);
            attacker.ConfigureRecovery(new Sprite[5]);
            Assert.IsTrue(attacker.TryAttack());
            Assert.IsFalse(attacker.TryRecovery());
            yield return new WaitForSeconds(.33f);
            Assert.IsTrue(attacker.AerialAttacking);
            Assert.IsTrue(attacker.TryRecovery());
            Assert.IsFalse(attacker.AerialAttacking);
            Assert.Greater(first.GetComponent<Rigidbody2D>().linearVelocity.y, 10);
        }

        [UnityTest] public IEnumerator RecoveryRisesAndDealsStrongDamageAboveTheFighter()
        {
            var attacker = Make("Mario", 0); first = attacker.gameObject;
            var target = Make("Target", .2f); second = target.gameObject;
            second.transform.position = new Vector2(.2f, 3);
            Physics2D.SyncTransforms();
            attacker.ConfigureMoves(new Sprite[9], null);
            attacker.ConfigureRecovery(new Sprite[5]);
            Assert.IsTrue(attacker.TryRecovery());
            Assert.Greater(first.GetComponent<Rigidbody2D>().linearVelocity.y, 10);
            yield return new WaitForSeconds(.24f);
            Assert.AreEqual(14, target.Damage);
            Assert.IsTrue(attacker.Busy);
            Assert.IsFalse(attacker.RecoveryAvailable);
            yield return new WaitForSeconds(.5f);
            Assert.IsFalse(attacker.Busy);
        }

        [UnityTest] public IEnumerator RecoveryChordCanReplaceStrongStartupButNotAnActiveStrongAttack()
        {
            var attacker = Make("Mario", 0); first = attacker.gameObject;
            attacker.ConfigureMoves(new Sprite[9], null);
            attacker.ConfigureRecovery(new Sprite[5]);
            var motor = attacker.GetComponent<FighterMotor>();
            typeof(FighterMotor).GetProperty("Grounded").SetValue(motor, true);
            Assert.IsTrue(attacker.TryStrongAttack());
            yield return new WaitForSeconds(.04f);
            Assert.IsTrue(attacker.TryRecovery());
            Assert.Greater(motor.Velocity.y, 10);
            Assert.IsFalse(attacker.RecoveryAvailable);
            attacker.ResetCombat();
            Assert.IsTrue(attacker.TryStrongAttack());
            yield return new WaitForSeconds(.13f);
            Assert.IsFalse(attacker.TryRecovery());
            Assert.IsTrue(attacker.RecoveryAvailable);
        }

        [UnityTest] public IEnumerator MarioRecoveryCarriesOpponentAndReleasesAtTheEnd()
        {
            var attacker = Make("Mario", 0); first = attacker.gameObject;
            var target = Make("Target", .5f); second = target.gameObject;
            second.transform.position = new Vector2(.5f, 1);
            first.layer = second.layer = 9; // Match the gameplay fighter collision layer.
            Physics2D.SyncTransforms();
            attacker.ConfigureRecovery(new Sprite[5]);
            Assert.IsTrue(attacker.TryRecovery());
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(14, target.Damage);
            Assert.Greater(target.transform.position.y, 3);
            Assert.Less(Mathf.Abs(target.transform.position.x - attacker.transform.position.x), .7f);
            Assert.AreEqual(attacker.GetComponent<FighterMotor>().Velocity.y,
                target.GetComponent<FighterMotor>().Velocity.y, 1);
            Assert.IsTrue(target.Stunned);
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(14, target.Damage);
            Assert.AreEqual(3.5f, target.GetComponent<FighterMotor>().Velocity.x, .05f);
            yield return new WaitForSeconds(.12f);
            Assert.IsFalse(target.Stunned);
        }

        [UnityTest] public IEnumerator MarioRecoveryCannotCarryInvulnerableTargetsAndStopsOnInterruption()
        {
            var attacker = Make("Mario", 0); first = attacker.gameObject;
            var target = Make("Target", .5f); second = target.gameObject;
            second.transform.position = new Vector2(.5f, 1);
            first.layer = second.layer = 9; // Match the gameplay fighter collision layer.
            Physics2D.SyncTransforms();
            attacker.ConfigureRecovery(new Sprite[5]);
            target.ProtectRespawn();
            attacker.TryRecovery();
            yield return new WaitForSeconds(.15f);
            Assert.AreEqual(0, target.Damage);
            Assert.AreEqual(0, target.GetComponent<FighterMotor>().Velocity.y);
            attacker.ResetCombat();
            target.ResetCombat();
            first.GetComponent<Rigidbody2D>().position = Vector2.zero;
            first.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            first.layer = second.layer = 9; // Match the gameplay fighter collision layer.
            Physics2D.SyncTransforms();
            attacker.TryRecovery();
            yield return new WaitForSeconds(.15f);
            Assert.AreEqual(14, target.Damage);
            attacker.ReceiveHit(7, -1);
            target.GetComponent<FighterMotor>().Launch(new Vector2(-2, 1));
            yield return new WaitForSeconds(.08f);
            Assert.AreEqual(new Vector2(-2, 1), target.GetComponent<FighterMotor>().Velocity);
            target.ResetCombat();
            Assert.IsFalse(target.Busy);
        }

        [UnityTest] public IEnumerator LinkRecoveryKeepsItsNormalKnockbackWithoutCarrying()
        {
            var attacker = Make("Link", 0); first = attacker.gameObject;
            var target = Make("Target", .2f); second = target.gameObject;
            second.transform.position = new Vector2(.2f, 3);
            first.layer = second.layer = 9; // Match the gameplay fighter collision layer.
            Physics2D.SyncTransforms();
            attacker.Configure(1, null, null);
            attacker.ConfigureRecovery(new Sprite[5]);
            Assert.IsTrue(attacker.TryRecovery());
            yield return new WaitForSeconds(.24f);
            Assert.AreEqual(14, target.Damage);
            Assert.Greater(target.GetComponent<FighterMotor>().Velocity.x, 6);
            Assert.Less(target.GetComponent<FighterMotor>().Velocity.y, 6);
        }

        [UnityTest] public IEnumerator AttackCannotHitBehindOrOutsideReach()
        {
            var attacker = Make("Attacker", 0); first = attacker.gameObject;
            var target = Make("Target", -0.8f); second = target.gameObject;
            attacker.TryAttack();
            yield return new WaitForSeconds(0.65f);
            Assert.AreEqual(0, target.Damage);
            second.GetComponent<Rigidbody2D>().position = new Vector2(3, 0);
            attacker.TryAttack();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, target.Damage);
        }
    }
}
