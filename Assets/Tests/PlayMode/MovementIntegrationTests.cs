using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SmashPixel.Tests
{
    public sealed class TestFighterInput : FighterInputSource
    {
        public FighterCommand Next;
        public override FighterCommand ConsumeCommand()
        {
            FighterCommand value = Next;
            Next = new FighterCommand(value.Move, false, false, value.CrouchHeld);
            return value;
        }
    }

    public sealed class MovementIntegrationTests
    {
        private GameObject platform, fighter;
        private FighterTuning tuning;
        private bool previousIgnore;

        [SetUp]
        public void SetUp()
        {
            previousIgnore = Physics2D.GetIgnoreLayerCollision(8, 9);
            Physics2D.IgnoreLayerCollision(8, 9, false);
            tuning = ScriptableObject.CreateInstance<FighterTuning>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(platform);
            Object.DestroyImmediate(fighter);
            Object.DestroyImmediate(tuning);
            Physics2D.IgnoreLayerCollision(8, 9, previousIgnore);
        }

        private FighterCombat ConfigureLinkAerial()
        {
            fighter.AddComponent<SpriteRenderer>();
            var combat = fighter.AddComponent<FighterCombat>();
            combat.ExternalControl = true;
            combat.Configure(1, null, null);
            var durations = new float[27];
            for (int i = 0; i < durations.Length; i++) durations[i] = .03f;
            combat.ConfigureAerial(new Sprite[27], durations);
            combat.ConfigureRecovery(new Sprite[5]);
            return combat;
        }

        [UnityTest] public IEnumerator LinkAerialPreservesVerticalMomentumAndFallsDuringTheAnimation()
        {
            // Start high enough to observe the whole kick before reaching any loaded stage floor.
            var body = MakeFighter(5);
            body.position = new Vector2(20, 5); // Keep the trajectory clear of fighters left by scene tests.
            var combat = ConfigureLinkAerial();
            yield return new WaitForFixedUpdate();
            body.linearVelocity = new Vector2(3, -4);
            Vector2 start = body.position;
            Assert.IsTrue(combat.TryAttack());
            Assert.AreEqual(-4, body.linearVelocity.y, .01f);
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
            yield return new WaitForSeconds(.24f);
            Assert.Less(body.position.y, start.y - .5f);
            Assert.Less(body.linearVelocity.y, -4);
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
            Assert.IsTrue(combat.AerialAttacking);
            yield return new WaitForSeconds(.3f);
            Assert.IsFalse(combat.AerialAttacking);
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
            Assert.Less(body.linearVelocity.y, -.1f);
            Assert.Less(body.position.y, start.y);
        }

        [UnityTest] public IEnumerator LinkAerialKeepsRisingMomentumAndPassesTheJumpApex()
        {
            var body = MakeFighter(3);
            var combat = ConfigureLinkAerial();
            yield return new WaitForFixedUpdate();
            body.linearVelocity = new Vector2(0, 4);
            float start = body.position.y;
            Assert.IsTrue(combat.TryAttack());
            Assert.AreEqual(4, body.linearVelocity.y, .01f);
            yield return new WaitForSeconds(.06f);
            Assert.Greater(body.position.y, start);
            Assert.IsTrue(combat.AerialAttacking);
            yield return new WaitForSeconds(.23f);
            Assert.Less(body.linearVelocity.y, 0);
            Assert.IsTrue(combat.AerialAttacking);
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
        }

        [UnityTest] public IEnumerator LinkAerialKeepsGravityThroughHitResetAndRecovery()
        {
            var body = MakeFighter(3);
            var combat = ConfigureLinkAerial();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(combat.TryAttack());
            yield return new WaitForSeconds(.08f);
            combat.ReceiveHit(7, 1);
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
            Assert.Greater(body.linearVelocity.x, 0);
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocity.y, 0);
            combat.ResetCombat();
            Assert.IsTrue(combat.TryAttack());
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
            combat.ResetCombat();
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
            Assert.IsTrue(combat.TryAttack());
            yield return new WaitForSeconds(.31f);
            Assert.IsTrue(combat.TryRecovery());
            Assert.AreEqual(tuning.gravityScale, body.gravityScale);
            Assert.Greater(body.linearVelocity.y, 10);
        }

        [UnityTest]
        public IEnumerator RollVisualStaysAboveFloorAndRestoresItsTransform()
        {
            MakePlatform(0, false);
            MakeFighter(1);
            var texture = new Texture2D(16, 24);
            var pixels = new Color[16 * 24];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.green;
            texture.SetPixels(pixels);
            texture.Apply();
            var pose = Sprite.Create(texture, new Rect(0, 0, 16, 24), new Vector2(.5f, 0), 24);
            try
            {
                var child = new GameObject("Visual", typeof(SpriteRenderer));
                child.transform.SetParent(fighter.transform, false);
                var renderer = child.GetComponent<SpriteRenderer>();
                renderer.sprite = pose;
                fighter.AddComponent<FighterCombat>();
                var defense = fighter.AddComponent<FighterDefense>();
                defense.Configure(pose, null, new Rect(-1f / 3, 0, 2f / 3, 1));
                yield return new WaitForSeconds(.7f);
                Assert.IsTrue(fighter.GetComponent<FighterMotor>().Grounded);
                Assert.IsTrue(defense.TryDodge(1));
                float until = Time.time + .45f;
                while (Time.time < until)
                {
                    yield return null;
                    Assert.GreaterOrEqual(renderer.bounds.min.y, -.025f);
                }
                Assert.IsFalse(defense.Dodging);
                Assert.That(child.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(Quaternion.Angle(child.transform.localRotation, Quaternion.identity), Is.LessThan(.01f));
            }
            finally
            {
                Object.DestroyImmediate(pose);
                Object.DestroyImmediate(texture);
            }
        }

        [UnityTest]
        public IEnumerator RecoveryReversesFallAndRechargesOnlyAfterLanding()
        {
            MakePlatform(0, false);
            var body = MakeFighter(1);
            fighter.AddComponent<SpriteRenderer>();
            var combat = fighter.AddComponent<FighterCombat>();
            combat.ConfigureRecovery(new Sprite[5]);
            body.linearVelocity = new Vector2(0, -3);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(combat.TryRecovery());
            Assert.Greater(body.linearVelocity.y, 10);
            Assert.IsFalse(combat.RecoveryAvailable);
            yield return new WaitForSeconds(.75f);
            Assert.IsFalse(combat.Busy);
            Assert.IsFalse(combat.TryRecovery());
            yield return new WaitForSeconds(.9f);
            Assert.IsTrue(fighter.GetComponent<FighterMotor>().Grounded);
            Assert.IsTrue(combat.RecoveryAvailable);
            combat.Configure(1, null, null);
            fighter.GetComponent<SpriteRenderer>().flipX = true;
            Assert.IsTrue(combat.TryRecovery());
            Assert.Greater(body.linearVelocity.y, 10);
            Assert.Less(body.linearVelocity.x, 0);
            combat.ReceiveHit(7, 1);
            Assert.IsFalse(combat.RecoveryAvailable);
            combat.ResetCombat();
            Assert.IsTrue(combat.RecoveryAvailable);
        }

        [UnityTest]
        public IEnumerator FighterDoubleJumpsRejectsThirdJumpAndRechargesOnLanding()
        {
            MakePlatform(0, false);
            var body = MakeFighter(2);
            yield return new WaitForSeconds(0.8f);
            Assert.That(body.position.y, Is.EqualTo(0).Within(0.06f));
            Assert.IsTrue(fighter.GetComponent<FighterMotor>().Grounded);
            var input = fighter.GetComponent<TestFighterInput>();
            input.Next = new FighterCommand(1, true);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocity.y, 0);
            Assert.Greater(body.linearVelocity.x, 0);
            yield return new WaitForSeconds(.1f);
            float risingSpeed = body.linearVelocity.y;
            input.Next = new FighterCommand(0, true);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocity.y, risingSpeed);
            Assert.IsFalse(fighter.GetComponent<FighterMotor>().CanJump);
            float secondSpeed = body.linearVelocity.y;
            input.Next = new FighterCommand(0, true);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Less(body.linearVelocity.y, secondSpeed);
            yield return new WaitForSeconds(1.4f);
            Assert.IsTrue(fighter.GetComponent<FighterMotor>().Grounded);
            Assert.IsTrue(fighter.GetComponent<FighterMotor>().CanJump);
        }

        [UnityTest]
        public IEnumerator FallingFighterCanAirJumpAndResetRestoresTheJump()
        {
            MakePlatform(0, false);
            var body = MakeFighter(2);
            var motor = fighter.GetComponent<FighterMotor>();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Less(body.linearVelocity.y, 0);
            fighter.GetComponent<TestFighterInput>().Next = new FighterCommand(0, true);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(body.linearVelocity.y, 8);
            Assert.IsFalse(motor.CanJump);
            motor.ResetToSpawn();
            Assert.IsTrue(motor.CanJump);
        }

        [UnityTest]
        public IEnumerator HeldAgentJumpDoesNotConsumeBothJumps()
        {
            MakePlatform(0, false);
            MakeFighter(0);
            fighter.AddComponent<SpriteRenderer>();
            fighter.AddComponent<FighterCombat>().ExternalControl = true;
            fighter.AddComponent<FighterDefense>().ExternalControl = true;
            var control = fighter.AddComponent<FighterAgentControl>();
            var motor = fighter.GetComponent<FighterMotor>();
            motor.SetInputSource(control);
            yield return new WaitForSeconds(.1f);
            var held = new FighterDecision(0, true, false, 1, FighterAction.None);
            control.Apply(held);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            for (int i = 0; i < 4; i++)
            {
                control.Apply(held);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(motor.CanJump);
            control.Apply(new FighterDecision(0, false, false, 1, FighterAction.None));
            control.Apply(held);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(motor.CanJump);
        }

        [UnityTest]
        public IEnumerator OneWayPlatformAllowsAscentAndCatchesDescent()
        {
            MakePlatform(1.7f, true);
            var body = MakeFighter(0.2f);
            body.linearVelocity = new Vector2(0, 9.5f);
            float highest = body.position.y;
            float start = Time.time;
            while (Time.time - start < 1.2f)
            {
                yield return new WaitForFixedUpdate();
                highest = Mathf.Max(highest, body.position.y);
            }
            Assert.Greater(highest, 1.8f);
            Assert.That(body.position.y, Is.EqualTo(1.7f).Within(0.06f));
            Assert.IsTrue(fighter.GetComponent<FighterMotor>().Grounded);
        }

        [UnityTest]
        public IEnumerator DropThroughReleasesOnlyTheSupportingOneWayPlatform()
        {
            MakePlatform(0.75f, true);
            var oneWay = platform;
            MakePlatform(0, false);
            try
            {
                var body = MakeFighter(0.8f);
                var input = fighter.GetComponent<TestFighterInput>();
                yield return new WaitForSeconds(0.35f);
                Assert.That(body.position.y, Is.EqualTo(0.75f).Within(0.06f));
                input.Next = new FighterCommand(0, false, true);
                yield return new WaitForSeconds(0.75f);
                Assert.That(body.position.y, Is.EqualTo(0).Within(0.06f));
                input.Next = new FighterCommand(0, false, true);
                yield return new WaitForFixedUpdate();
                Assert.That(body.position.y, Is.EqualTo(0).Within(0.06f));
                input.Next = new FighterCommand(0, true);
                yield return new WaitForSeconds(1f);
                Assert.That(body.position.y, Is.EqualTo(0.75f).Within(0.06f));
                Assert.IsFalse(Physics2D.GetIgnoreCollision(fighter.GetComponent<CapsuleCollider2D>(),
                    oneWay.GetComponent<BoxCollider2D>()));
            }
            finally { Object.DestroyImmediate(oneWay); }
        }

        [UnityTest]
        public IEnumerator LeavingStageBoundsResetsToSpawn()
        {
            MakePlatform(0, false);
            var body = MakeFighter(0.06f);
            fighter.GetComponent<FighterMotor>().SetStageBounds(Rect.MinMaxRect(-4, -3, 4, 4));
            body.position = new Vector2(4.25f, 2);
            body.linearVelocity = new Vector2(5, 3);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(body.position.x, Is.EqualTo(0).Within(0.01f));
            Assert.That(body.position.y, Is.LessThan(0.1f));
            Assert.That(body.linearVelocity.x, Is.EqualTo(0).Within(0.01f));
        }

        private void MakePlatform(float top, bool oneWay)
        {
            platform = new GameObject("TestPlatform") { layer = 8 };
            platform.transform.position = new Vector3(0, top - 0.1f, 0);
            var shape = platform.AddComponent<BoxCollider2D>();
            shape.size = new Vector2(6, 0.2f);
            if (oneWay)
            {
                platform.AddComponent<PlatformEffector2D>().useOneWay = true;
                shape.usedByEffector = true;
            }
        }

        private Rigidbody2D MakeFighter(float y)
        {
            fighter = new GameObject("TestFighter") { layer = 9 };
            fighter.transform.position = new Vector3(0, y, 0);
            var body = fighter.AddComponent<Rigidbody2D>();
            var shape = fighter.AddComponent<CapsuleCollider2D>();
            shape.size = new Vector2(0.48f, 1);
            shape.offset = new Vector2(0, 0.5f);
            var input = fighter.AddComponent<TestFighterInput>();
            fighter.AddComponent<FighterMotor>().Configure(input, tuning, 1 << 8);
            Physics2D.SyncTransforms();
            return body;
        }
    }
}
