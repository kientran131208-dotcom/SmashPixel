#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SmashPixel.Tests
{
    public sealed class LinkSkillsTests
    {
        private FighterCombat link, target;
        private LinkSkillController skills;
        private Rigidbody2D body, other;
        private Bounds floor;
        private float maxDelta;
        [UnitySetUp] public IEnumerator Setup()
        {
            maxDelta = Time.maximumDeltaTime; Time.maximumDeltaTime = .05f;
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            Object.FindFirstObjectByType<AIMatchModes>().Select(OpponentMode.Local, false);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            link = fighters.Single(f => f.CharacterIndex == 1); target = fighters.Single(f => f.CharacterIndex == 0);
            foreach (var fighter in fighters)
            {
                fighter.ExternalControl = true; fighter.GetComponent<FighterDefense>().ExternalControl = true;
                fighter.GetComponent<KeyboardFighterInput>().enabled = false;
                fighter.GetComponent<FighterMotor>().SetInputSource(null);
                fighter.ResetCombat();
            }
            skills = link.LinkSkills; body = link.GetComponent<Rigidbody2D>(); other = target.GetComponent<Rigidbody2D>();
            floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds;
            body.bodyType = other.bodyType = RigidbodyType2D.Kinematic;
            body.position = new Vector2(0, floor.max.y + .01f); other.position = new Vector2(4, floor.max.y + .01f);
            body.linearVelocity = other.linearVelocity = Vector2.zero;
            link.GetComponentInChildren<SpriteRenderer>().flipX = false;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
        }
        [TearDown] public void Cleanup() { Time.maximumDeltaTime = maxDelta; }
        private void PlaceTarget(float x, float y = 0)
        {
            target.ResetCombat(); other.linearVelocity = Vector2.zero;
            other.position = new Vector2(x, floor.max.y + .01f + y);
            Physics2D.SyncTransforms();
        }
        [UnityTest] public IEnumerator StrongChargeWaitsForReleaseScalesAndCancelsForBothFighters()
        {
            foreach (var attacker in new[] { link, target })
            {
                var victim = attacker == link ? target : link;
                var a = attacker.GetComponent<Rigidbody2D>(); var b = victim.GetComponent<Rigidbody2D>();
                attacker.ResetCombat(); victim.ResetCombat();
                a.linearVelocity = b.linearVelocity = Vector2.zero;
                a.position = new Vector2(0, floor.max.y + .01f); b.position = new Vector2(.8f, floor.max.y + .01f);
                attacker.GetComponentInChildren<SpriteRenderer>().flipX = false;
                Physics2D.SyncTransforms(); yield return new WaitForFixedUpdate();
                Assert.IsTrue(attacker.TryBeginStrongCharge(Vector2.zero));
                Assert.IsTrue(attacker.Busy); Assert.IsFalse(attacker.TryAttack());
                yield return new WaitForSeconds(1.1f);
                Assert.AreEqual(0, victim.Damage, "Holding must never fire a hitbox.");
                Assert.IsTrue(attacker.StrongCharging); Assert.AreEqual(1, attacker.StrongCharge);
                Assert.IsTrue(attacker.ReleaseStrongCharge()); Assert.IsFalse(attacker.ReleaseStrongCharge());
                Assert.AreEqual(1.5f, attacker.StrongPower, .001f);
                yield return new WaitForSeconds(.8f);
                Assert.AreEqual(22.5f, victim.Damage, .01f, "Full charge should deal the same damage for both fighters.");
                attacker.ResetCombat(); victim.ResetCombat();
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(attacker.TryBeginStrongCharge(Vector2.zero));
                Assert.IsTrue(attacker.ReceiveHit(1, -1));
                Assert.IsFalse(attacker.StrongCharging); Assert.IsFalse(attacker.ReleaseStrongCharge());
                attacker.ResetCombat(); a.linearVelocity = Vector2.zero; a.position = new Vector2(0, floor.max.y + .01f);
                Physics2D.SyncTransforms(); yield return new WaitForFixedUpdate();
                Assert.IsTrue(attacker.TryBeginStrongCharge(Vector2.zero)); attacker.ResetCombat();
                Assert.IsFalse(attacker.StrongCharging); Assert.AreEqual(1, attacker.StrongPower);
            }
        }
        [UnityTest] public IEnumerator LibraryContainsCompleteNativeMoveFamilies()
        {
            Assert.IsNotNull(skills);
            foreach (var clip in skills.Library.clips)
            {
                Assert.Greater(clip.frames.Length, 0, clip.id);
                Assert.IsTrue(clip.frames.All(s => s != null), clip.id);
                Assert.IsTrue(clip.frames.All(s => s.pixelsPerUnit == 53), clip.id);
            }
            Assert.AreEqual(76, skills.Library.clips.Length);
            Assert.AreEqual(34, skills.Library.Frames("fsmash").Length);
            Assert.AreEqual(23, skills.Library.Frames("spinair").Length);
            Assert.AreEqual(53, skills.Library.Frames("final").Length);
            Assert.IsTrue(link.GetComponentInChildren<SpriteIdlePlayer>().FrameCount > 0);
            yield return null;
        }
        [UnityTest] public IEnumerator GroundDirectionalMovesHaveFiniteAnimationsAndHitboxes()
        {
            foreach (var move in new[] { LinkMove.Jab, LinkMove.ForwardTilt, LinkMove.UpTilt, LinkMove.DownTilt,
                LinkMove.DashAttack, LinkMove.ForwardSmash, LinkMove.UpSmash, LinkMove.DownSmash, LinkMove.GetUpAttack })
            {
                link.ResetCombat(); body.position = new Vector2(0, floor.max.y + .01f); body.linearVelocity = Vector2.zero;
                PlaceTarget(move == LinkMove.UpTilt || move == LinkMove.UpSmash ? .1f : 1, move == LinkMove.UpTilt || move == LinkMove.UpSmash ? .7f : 0);
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(skills.TryMove(move), move.ToString());
                if (move == LinkMove.Jab)
                {
                    Assert.IsTrue(skills.TryMove(move), "A second press queues the next jab, rather than restarting the first.");
                    Assert.AreEqual(1, skills.JabStep);
                    Assert.AreEqual(1, skills.BufferedJabPresses);
                }
                else Assert.IsFalse(skills.TryMove(move), "A move cannot be restarted while active.");
                yield return new WaitForSeconds(.08f);
                Assert.IsTrue(skills.Active);
                Assert.IsNotNull(link.GetComponentInChildren<SpriteRenderer>().sprite);
                yield return new WaitForSeconds(.72f);
                Assert.IsFalse(skills.Active, move.ToString());
                Assert.Greater(target.Damage, 0, move.ToString());
            }
        }
        [UnityTest] public IEnumerator AerialVariantsStrikeTheirOwnDirectionAndKeepGravity()
        {
            foreach (var move in new[] { LinkMove.ForwardAir, LinkMove.BackAir, LinkMove.UpAir, LinkMove.DownAir, LinkMove.ZAir })
            {
                link.ResetCombat(); body.position = new Vector2(0, floor.max.y + 3); body.linearVelocity = Vector2.zero;
                link.GetComponentInChildren<SpriteRenderer>().flipX = false;
                PlaceTarget(move == LinkMove.BackAir ? -1 : move == LinkMove.UpAir || move == LinkMove.DownAir ? 0 : 1,
                    move == LinkMove.UpAir ? 4 : move == LinkMove.DownAir ? 1.8f : 3);
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(skills.TryMove(move));
                Assert.Greater(body.gravityScale, 0);
                yield return new WaitForSeconds(.5f);
                Assert.IsFalse(skills.Active);
                Assert.Greater(target.Damage, 0, move.ToString());
            }
        }
        [UnityTest] public IEnumerator BoomerangReturnsBombExplodesAndResetClearsWeapons()
        {
            PlaceTarget(2);
            Assert.IsTrue(skills.TryMove(LinkMove.Boomerang));
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Any(w => w.Owner == link && w.Kind == LinkWeaponKind.Boomerang));
            yield return new WaitForSeconds(.9f);
            Assert.Greater(target.Damage, 0);
            Assert.IsFalse(Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Any(w => w.Owner == link && w.Kind == LinkWeaponKind.Boomerang));
            PlaceTarget(4.2f);
            Assert.IsTrue(skills.TryMove(LinkMove.Bomb));
            yield return new WaitForSeconds(.35f);
            Assert.IsTrue(Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Any(w => w.Owner == link && w.Kind == LinkWeaponKind.Bomb));
            Assert.IsTrue(skills.HoldingBomb);
            var bomb = Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Single(w => w.Owner == link && w.Kind == LinkWeaponKind.Bomb);
            Assert.IsTrue(skills.TryThrowBomb(Vector2.right));
            yield return new WaitForSeconds(.2f);
            Assert.IsFalse(bomb.IsHeld);
            while (bomb.RemainingFuse > .2f) yield return null;
            PlaceTarget(bomb.transform.position.x);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(12, target.Damage);
            Assert.AreEqual(0, link.Damage);
            link.ResetCombat();
            Assert.IsFalse(Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Any(w => w.Owner == link));
        }
        [UnityTest] public IEnumerator HeldBombWaitsForThrowAndFuseDoesNotReset()
        {
            foreach (int facing in new[] { 1, -1 })
            {
                link.ResetCombat(); body.position = new Vector2(0, floor.max.y + .01f); body.linearVelocity = Vector2.zero;
                PlaceTarget(5);
                link.GetComponentInChildren<SpriteRenderer>().flipX = facing < 0;
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(skills.TryMove(LinkMove.Bomb));
                yield return new WaitForSeconds(.35f);
                Assert.IsTrue(skills.HoldingBomb);
                var bomb = Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Single(w => w.Owner == link && w.Kind == LinkWeaponKind.Bomb);
                Assert.IsTrue(bomb.IsHeld); Assert.IsTrue(link.CanStartAction);
                body.position += Vector2.up * .25f;
                yield return new WaitForSeconds(.5f);
                Assert.IsTrue(bomb.IsHeld, "Drawing a bomb must not automatically throw it.");
                Assert.Less(Vector2.Distance(bomb.transform.position, skills.BombHandPosition), .05f);
                float before = bomb.RemainingFuse;
                Assert.IsTrue(skills.TryThrowBomb(new Vector2(facing, 0)));
                Assert.IsFalse(skills.TryThrowBomb(Vector2.zero));
                yield return new WaitForSeconds(.22f);
                Assert.IsFalse(skills.HoldingBomb); Assert.IsFalse(bomb.IsHeld);
                Assert.Less(bomb.RemainingFuse, before - .15f, "Throwing preserves the live fuse.");
                float x = bomb.transform.position.x;
                yield return new WaitForSeconds(.2f);
                Assert.Greater((bomb.transform.position.x - x) * facing, .2f);
                Assert.AreEqual(1, Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Count(w => w.Owner == link && w.Kind == LinkWeaponKind.Bomb));
                link.ResetCombat();
            }
        }
        [UnityTest] public IEnumerator UnthrownBombExplodesInHandAndHurtsEitherFighterInRange()
        {
            foreach (bool nearby in new[] { true, false })
            {
                link.ResetCombat(); body.position = new Vector2(0, floor.max.y + .01f); body.linearVelocity = Vector2.zero;
                PlaceTarget(nearby ? 1 : 4);
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(skills.TryMove(LinkMove.Bomb));
                yield return new WaitForSeconds(.35f);
                Assert.IsTrue(skills.HoldingBomb);
                var bomb = Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Single(w => w.Owner == link && w.Kind == LinkWeaponKind.Bomb);
                Assert.AreEqual(0, link.Damage); Assert.AreEqual(0, target.Damage);
                yield return new WaitForSeconds(bomb.RemainingFuse + .12f);
                Assert.IsFalse(skills.HoldingBomb);
                Assert.AreEqual(12, link.Damage, "A bomb held past its fuse must hurt its owner.");
                Assert.AreEqual(nearby ? 12 : 0, target.Damage);
                yield return new WaitForSeconds(.3f);
                Assert.AreEqual(12, link.Damage, "A blast hits each fighter only once.");
                body.linearVelocity = other.linearVelocity = Vector2.zero;
            }
        }
        [UnityTest] public IEnumerator HeldBombDropsOnHitAndResetRemovesTheLiveFuseSafely()
        {
            PlaceTarget(4);
            Assert.IsTrue(skills.TryMove(LinkMove.Bomb));
            yield return new WaitForSeconds(.35f);
            var bomb = Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Single(w => w.Owner == link && w.Kind == LinkWeaponKind.Bomb);
            float fuse = bomb.RemainingFuse;
            link.ReceiveHit(2, 1);
            Assert.IsFalse(skills.HoldingBomb); Assert.IsFalse(bomb.IsHeld);
            Assert.IsTrue(bomb.isActiveAndEnabled);
            yield return new WaitForSeconds(.15f);
            Assert.Less(bomb.RemainingFuse, fuse);
            link.ResetCombat();
            Assert.IsFalse(Object.FindObjectsByType<LinkWeapon>(FindObjectsSortMode.None).Any(w => w.Owner == link));
            Assert.AreEqual(0, link.Damage); Assert.AreEqual(0, target.Damage);
        }

        [UnityTest] public IEnumerator HookWhiffAndAirHookOnlyPlayOneCast()
        {
            PlaceTarget(5);
            var renderer = link.GetComponentInChildren<SpriteRenderer>();
            var rawGrab = skills.Library.Frames("grab");
            Assert.AreEqual(20, skills.Library.Frames("grabcast").Length);
            Assert.AreEqual(11, skills.Library.Frames("grabpull").Length);
            Assert.AreEqual(1, skills.Library.Frames("grabhold").Length);
            Assert.IsTrue(skills.TryGrab());
            Assert.IsFalse(skills.TryGrab(), "The same cast cannot be triggered again while active.");
            int extensions = 0; bool extending = false;
            float until = Time.time + .56f;
            while (Time.time < until)
            {
                yield return null;
                if (!skills.Active) continue;
                int frame = System.Array.IndexOf(rawGrab, renderer.sprite);
                Assert.That(frame, Is.InRange(0, 19), "The alternate hit branch must not play after a whiff.");
                bool longHook = frame >= 7 && frame <= 12;
                if (longHook && !extending) extensions++;
                extending = longHook;
            }
            Assert.AreEqual(1, extensions);
            Assert.IsFalse(skills.Active);
            Assert.IsFalse(target.Captured);
            body.position = new Vector2(0, floor.max.y + 3);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(skills.TryGrab()); Assert.AreEqual(LinkMove.ZAir, skills.Current);
            var rawAir = skills.Library.Frames("zair");
            until = Time.time + .46f;
            while (Time.time < until)
            {
                yield return null;
                if (skills.Active) Assert.That(System.Array.IndexOf(rawAir, renderer.sprite), Is.InRange(0, 18));
            }
            Assert.IsFalse(skills.Active);
        }
        [UnityTest] public IEnumerator HookCatchPullsGraduallyThenHoldsAndReleasesGravity()
        {
            PlaceTarget(1.6f);
            other.bodyType = RigidbodyType2D.Dynamic;
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(skills.TryGrab());
            Vector2 previous = other.position;
            float largestStep = 0, until = Time.time + .65f;
            bool caught = false, sawRetraction = false;
            var renderer = link.GetComponentInChildren<SpriteRenderer>();
            while (Time.time < until)
            {
                yield return new WaitForFixedUpdate();
                largestStep = Mathf.Max(largestStep, Vector2.Distance(previous, other.position));
                previous = other.position;
                caught |= target.Captured;
                if (target.Captured)
                {
                    Assert.AreEqual(0, other.gravityScale);
                    sawRetraction |= skills.Library.Frames("grabpull").Contains(renderer.sprite);
                }
            }
            Assert.IsTrue(caught); Assert.IsTrue(sawRetraction);
            Assert.IsTrue(skills.Holding);
            Assert.Less(largestStep, .25f, "Catching must not snap a distant opponent next to Link.");
            Assert.AreEqual(body.position.x + .72f, other.position.x, .04f);
            Assert.AreEqual(body.position.y, other.position.y, .04f);
            Assert.AreSame(skills.Library.Frames("grabhold")[0], renderer.sprite);
            Assert.IsTrue(skills.TryPummel());
            yield return new WaitForSeconds(.34f);
            Assert.IsTrue(skills.Holding);
            Assert.AreSame(skills.Library.Frames("grabhold")[0], renderer.sprite, "Pummel returns to a retracted hold, not another hook cast.");
            link.StopActions();
            Assert.IsFalse(target.Captured); Assert.Greater(other.gravityScale, 0);
            Assert.Less(other.linearVelocity.sqrMagnitude, .01f);
        }

        [UnityTest] public IEnumerator HookGrabPummelAndFourThrowsReleaseTheOpponent()
        {
            foreach (var aim in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                link.ResetCombat(); body.position = new Vector2(0, floor.max.y + .01f); body.linearVelocity = Vector2.zero;
                PlaceTarget(1.2f);
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(skills.TryGrab());
                yield return new WaitForSeconds(.6f);
                Assert.IsTrue(target.Captured); Assert.IsTrue(skills.Holding);
                Assert.IsFalse(target.TryAttack());
                Assert.IsTrue(skills.TryPummel());
                yield return new WaitForSeconds(.32f);
                Assert.AreEqual(1, target.Damage);
                Assert.IsTrue(skills.TryThrow(aim));
                yield return new WaitForSeconds(.26f);
                Assert.IsFalse(target.Captured);
                Assert.AreEqual(aim == Vector2.up ? 10 : 9, target.Damage);
                if (aim == Vector2.left) Assert.Less(other.linearVelocity.x, 0);
                if (aim == Vector2.right) Assert.Greater(other.linearVelocity.x, 0);
                if (aim == Vector2.up) Assert.Greater(other.linearVelocity.y, 0);
            }
        }
        [UnityTest] public IEnumerator UpThrowPreventsImmediateRegrabButAllowsNormalHitsForBothFighters()
        {
            foreach (var attacker in new[] { target, link })
            {
                var victim = attacker == link ? target : link;
                attacker.ResetCombat(); victim.ResetCombat();
                attacker.GetComponent<Rigidbody2D>().position = new Vector2(0, floor.max.y + .01f);
                victim.GetComponent<Rigidbody2D>().position = new Vector2(.55f, floor.max.y + .01f);
                attacker.Face(1);
                Physics2D.SyncTransforms();
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(attacker == link ? link.LinkSkills.TryGrab() : attacker.MarioSkills.TryGrab());
                yield return new WaitForSeconds(.55f);
                Assert.IsTrue(victim.Captured, attacker.CharacterName);
                Assert.IsTrue(attacker == link ? link.LinkSkills.TryThrow(Vector2.up) : attacker.MarioSkills.TryThrow(Vector2.up));
                yield return new WaitForSeconds(.3f);
                Assert.IsFalse(victim.Captured);
                Assert.IsTrue(victim.GrabProtected);
                Assert.IsFalse(victim.TryCapture(attacker));
                Assert.IsTrue(victim.ReceiveHit(1, 1), "A normal follow-up should still hit during grab protection.");
                yield return new WaitForSeconds(1.15f);
                Assert.IsFalse(victim.GrabProtected);
                Assert.IsTrue(victim.TryCapture(attacker), "Grab should work again after protection expires.");
                victim.ReleaseCapture(attacker);
                victim.ResetCombat();
                Assert.IsFalse(victim.GrabProtected, "Protection must reset for a new stock or round.");
            }
        }
        [UnityTest] public IEnumerator PummelDoesOnePercentAndFourthHitReleasesInBothDirections()
        {
            foreach (int facing in new[] { 1, -1 })
            {
                link.ResetCombat(); body.position = new Vector2(0, floor.max.y + .01f); body.linearVelocity = Vector2.zero;
                PlaceTarget(facing * 1.2f);
                link.GetComponentInChildren<SpriteRenderer>().flipX = facing < 0;
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(skills.TryGrab());
                yield return new WaitForSeconds(.5f);
                Assert.IsTrue(skills.Holding); Assert.AreEqual(0, skills.PummelHits);
                for (int hit = 1; hit <= 4; hit++)
                {
                    Assert.IsTrue(skills.TryPummel());
                    Assert.IsFalse(skills.TryPummel(), "One press must not start two pummels.");
                    yield return new WaitForSeconds(hit == 4 ? .22f : .14f);
                    Assert.AreEqual(hit, target.Damage, "Every strike, including the finisher, does exactly 1%.");
                    Assert.AreEqual(hit, skills.PummelHits);
                    if (hit < 4)
                    {
                        Assert.IsTrue(target.Captured);
                        yield return new WaitForSeconds(.18f);
                        Assert.IsTrue(skills.Holding);
                    }
                }
                Assert.IsFalse(target.Captured); Assert.IsFalse(skills.Holding);
                Assert.Greater(other.gravityScale, 0);
                Assert.Greater(other.linearVelocity.x * facing, 0);
                Assert.AreEqual(LinkMove.ForwardThrow, skills.Current);
                Assert.IsFalse(skills.TryPummel()); Assert.IsFalse(skills.TryThrow(Vector2.up));
                yield return new WaitForSeconds(.4f);
                Assert.AreEqual(4, target.Damage, "The automatic release must not add the normal throw's 8% damage.");
                Assert.IsFalse(skills.Active);
            }
            link.ResetCombat(); body.position = new Vector2(0, floor.max.y + .01f); body.linearVelocity = Vector2.zero;
            PlaceTarget(1.2f); link.GetComponentInChildren<SpriteRenderer>().flipX = false;
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(skills.TryGrab()); yield return new WaitForSeconds(.5f);
            Assert.AreEqual(0, skills.PummelHits);
            Assert.IsTrue(skills.TryPummel()); yield return new WaitForSeconds(.14f);
            Assert.AreEqual(1, target.Damage); Assert.IsTrue(target.Captured);
            link.ReceiveHit(3, 1);
            Assert.IsFalse(target.Captured); Assert.AreEqual(0, skills.PummelHits);
        }

        [UnityTest] public IEnumerator GrabAndFinalCannotLeaveCapturesAfterInterruptOrRoundReset()
        {
            PlaceTarget(1.2f);
            Assert.IsTrue(skills.TryGrab()); yield return new WaitForSeconds(.3f);
            Assert.IsTrue(target.Captured);
            link.ReceiveHit(5, -1);
            Assert.IsFalse(target.Captured); Assert.IsFalse(skills.Active);
            link.ResetCombat(); body.linearVelocity = Vector2.zero; PlaceTarget(1.2f);
            Assert.IsFalse(skills.TryMove(LinkMove.Final));
            skills.AwardFinal(100); Assert.IsTrue(skills.TryMove(LinkMove.Final));
            yield return new WaitForSeconds(.8f);
            Assert.IsTrue(target.Captured); Assert.GreaterOrEqual(target.Damage, 4);
            yield return new WaitForSeconds(1.15f);
            Assert.IsFalse(target.Captured); Assert.AreEqual(36, target.Damage);
            Assert.IsFalse(skills.Active); Assert.AreEqual(0, skills.FinalMeter);
            Assert.Greater(body.gravityScale, 0);
            link.ResetCombat(); PlaceTarget(1.2f);
            skills.AwardFinal(100); Assert.IsTrue(skills.TryMove(LinkMove.Final));
            yield return new WaitForSeconds(.3f);
            link.StopActions();
            Assert.IsFalse(target.Captured); Assert.IsFalse(skills.Active);
            Assert.Greater(body.gravityScale, 0);
        }
        [UnityTest] public IEnumerator DynamicTetherAnchorsChainAndClearsBothLedgesWithoutReplayingClimb()
        {
            body.bodyType = RigidbodyType2D.Dynamic;
            var wall = GameObject.Find("StageCollision").GetComponent<Collider2D>();
            foreach (int toward in new[] { 1, -1 })
            foreach (float depth in new[] { .4f, 2.4f })
            {
                link.ResetCombat();
                float edge = toward > 0 ? floor.min.x : floor.max.x;
                body.position = new Vector2(edge - toward * .8f, floor.max.y - depth); body.linearVelocity = Vector2.zero;
                yield return new WaitForFixedUpdate(); Assert.IsTrue(skills.TryTether());
                yield return new WaitForSeconds(.2f);
                var chain = link.GetComponentsInChildren<LineRenderer>().Single(r => r.name == "TetherChain"); Assert.IsNotNull(chain); Assert.IsTrue(chain.enabled);
                Assert.Less(Vector2.Distance(chain.GetPosition(chain.positionCount - 1), new Vector2(edge, floor.max.y)), .01f);
                StringAssert.StartsWith("tether_body_", link.GetComponentInChildren<SpriteRenderer>().sprite.name);
                for (int i = 0; i < 36; i++)
                {
                    yield return new WaitForFixedUpdate();
                    Assert.GreaterOrEqual(Physics2D.Distance(link.GetComponent<Collider2D>(), wall).distance, -.015f, "Tether entered the wall at " + body.position);
                }
                Assert.IsFalse(skills.Active); Assert.Greater((body.position.x - edge) * toward, .4f);
                Assert.GreaterOrEqual(body.position.y, floor.max.y - .03f); Assert.Greater(body.gravityScale, 0);
                Assert.IsFalse(chain.enabled);
                Assert.IsFalse(link.GetComponentInChildren<SpriteRenderer>().sprite.name.StartsWith("hangclimb_"));
            }
            link.ResetCombat(); body.position = new Vector2(floor.min.x - .8f, floor.max.y - 1);
            yield return new WaitForFixedUpdate(); Assert.IsTrue(skills.TryTether()); yield return new WaitForSeconds(.2f);
            skills.Cancel(); yield return null;
            Assert.IsFalse(link.GetComponentsInChildren<LineRenderer>().Single(r => r.name == "TetherChain").enabled); Assert.Greater(body.gravityScale, 0);
        }
        [UnityTest] public IEnumerator TetherClimbsTheLedgeAndAirDodgeIsOncePerJump()
        {
            PlaceTarget(4);
            body.position = new Vector2(floor.min.x - .9f, floor.max.y - 1);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(skills.TryTether());
            yield return new WaitForSeconds(1.05f);
            Assert.IsFalse(skills.Active);
            Assert.Greater(body.position.x, floor.min.x);
            Assert.GreaterOrEqual(body.position.y, floor.max.y - .03f);
            Assert.Greater(body.gravityScale, 0);
            body.position = new Vector2(0, floor.max.y + 3);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(skills.TryAirDodge(1)); Assert.IsTrue(link.Invulnerable);
            yield return new WaitForSeconds(.4f);
            Assert.IsFalse(link.Invulnerable); Assert.IsFalse(skills.TryAirDodge(1));
            link.ResetCombat();
            Assert.IsTrue(skills.TryTaunt(1));
            yield return new WaitForSeconds(.1f);
            StringAssert.StartsWith("tauntup_", link.GetComponentInChildren<SpriteRenderer>().sprite.name);
            link.ReceiveHit(3, 1); Assert.IsFalse(skills.Active);
        }
        [UnityTest] public IEnumerator ExplosiveArrowUsesOwnSpriteAndAreaDamage()
        {
            PlaceTarget(1.5f);
            Assert.IsTrue(link.TryBeginBowCharge(true)); link.ReleaseBow();
            yield return new WaitForSeconds(.2f);
            var shot = Object.FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None).Single(p => p.Owner == link);
            StringAssert.StartsWith("bombarrow_", shot.GetComponent<SpriteRenderer>().sprite.name);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(10, target.Damage);
            Assert.AreEqual(0, link.Damage);
            Assert.IsFalse(link.TryBeginBowCharge(true), "Explosive arrows have a cooldown.");
            link.ResetCombat();
            Assert.IsTrue(link.TryBeginBowCharge(true));
            link.StopActions();
            Assert.IsFalse(link.BowCharging);
        }
    }
}
#endif
