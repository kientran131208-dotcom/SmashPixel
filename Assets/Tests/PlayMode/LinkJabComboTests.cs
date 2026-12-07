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
    public sealed class LinkJabComboTests
    {
        private FighterCombat link, target;
        private LinkSkillController skills;
        private Rigidbody2D body, victim;
        private float floor, maxDelta;
        [UnitySetUp] public IEnumerator Setup()
        {
            maxDelta = Time.maximumDeltaTime; Time.maximumDeltaTime = .04f;
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            Object.FindFirstObjectByType<AIMatchModes>().Select(OpponentMode.Local, false);
            var fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            link = fighters.Single(f => f.CharacterIndex == 1); target = fighters.Single(f => f.CharacterIndex == 0);
            target.CopyCharacterFrom(link); // Both can attempt Link's get-up/tech: ground jab stun must remain real.
            foreach (var fighter in fighters)
            {
                fighter.ExternalControl = true; fighter.GetComponent<FighterDefense>().ExternalControl = true;
                fighter.GetComponent<KeyboardFighterInput>().enabled = false;
                fighter.GetComponent<FighterMotor>().SetInputSource(null);
                fighter.ResetCombat();
            }
            skills = link.LinkSkills; body = link.GetComponent<Rigidbody2D>(); victim = target.GetComponent<Rigidbody2D>();
            floor = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
            body.position = new Vector2(0, floor + .01f); victim.position = new Vector2(1, floor + .01f);
            body.linearVelocity = victim.linearVelocity = Vector2.zero;
            link.GetComponentInChildren<SpriteRenderer>().flipX = false;
            yield return new WaitForSeconds(.08f);
            Assert.IsTrue(link.GetComponent<FighterMotor>().Grounded);
            Assert.IsTrue(target.GetComponent<FighterMotor>().Grounded);
        }
        [TearDown] public void Cleanup() { Time.maximumDeltaTime = maxDelta; }
        [UnityTest] public IEnumerator APressOnlyPlaysOneJabAndTwoPressesDoNotAutoFinish()
        {
            Assert.AreEqual(9, skills.Library.Frames("jab1").Length);
            Assert.AreEqual(9, skills.Library.Frames("jab2").Length);
            Assert.AreEqual(8, skills.Library.Frames("jab3").Length);
            Assert.IsTrue(link.TryAttack());
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(3, target.Damage);
            Assert.IsFalse(skills.Active);
            link.ResetCombat(); target.ResetCombat();
            body.position = new Vector2(0, floor + .01f); victim.position = new Vector2(1, floor + .01f);
            body.linearVelocity = victim.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(link.TryAttack());
            yield return new WaitForSeconds(.08f);
            Assert.IsTrue(link.TryAttack());
            yield return new WaitForSeconds(.65f);
            Assert.AreEqual(6, target.Damage);
            Assert.IsFalse(skills.Active);
            Assert.IsFalse(target.Stunned);
        }
        [UnityTest] public IEnumerator ThreeBufferedPressesUseThreeClipsAndConnectWithRealPhysics()
        {
            Assert.IsTrue(link.TryAttack());
            Assert.IsTrue(link.TryAttack());
            Assert.IsTrue(link.TryAttack());
            Assert.IsFalse(link.TryAttack(), "Only two follow-ups may be buffered, never a fourth automatic hit.");
            yield return new WaitForSeconds(.15f);
            Assert.AreEqual(1, skills.JabStep);
            Assert.Contains(link.GetComponentInChildren<SpriteRenderer>().sprite, skills.Library.Frames("jab1"));
            Assert.AreEqual(3, target.Damage);
            Assert.IsTrue(target.Stunned);
            Assert.IsFalse(target.CanLandingTech);
            Assert.IsFalse(target.LinkSkills.TryNormal(Vector2.zero), "Ground jab stun cannot be cancelled into a get-up attack.");
            Assert.IsFalse(target.GetComponent<FighterDefense>().TryDodge(0));
            Assert.Less(Mathf.Abs(victim.linearVelocity.x), 1.5f);
            Assert.Less(victim.position.y, floor + .08f);
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(2, skills.JabStep);
            Assert.Contains(link.GetComponentInChildren<SpriteRenderer>().sprite, skills.Library.Frames("jab2"));
            Assert.AreEqual(6, target.Damage);
            float maximumFinishSpeed = 0;
            float until = Time.time + .65f;
            bool sawThird = false;
            while (Time.time < until)
            {
                yield return new WaitForFixedUpdate();
                sawThird |= skills.JabStep == 3 && skills.Library.Frames("jab3").Contains(link.GetComponentInChildren<SpriteRenderer>().sprite);
                if (target.Damage >= 10) maximumFinishSpeed = Mathf.Max(maximumFinishSpeed, victim.linearVelocity.x);
            }
            Assert.IsTrue(sawThird);
            Assert.AreEqual(10, target.Damage, "All three hits must connect without teleporting or capturing the victim.");
            Assert.Greater(maximumFinishSpeed, 2);
            Assert.IsFalse(target.Captured);
            Assert.IsFalse(skills.Active);
            Assert.AreEqual(0, skills.BufferedJabPresses);
        }
        [UnityTest] public IEnumerator EarlyHitsStayCloseAtHighDamageAndBothFacingDirections()
        {
            foreach (int facing in new[] { 1, -1 })
            {
                link.ResetCombat(); target.ResetCombat();
                target.ReceiveHit(150, 1); target.StopActions();
                body.position = new Vector2(0, floor + .01f); victim.position = new Vector2(facing, floor + .01f);
                body.linearVelocity = victim.linearVelocity = Vector2.zero;
                link.GetComponentInChildren<SpriteRenderer>().flipX = facing < 0;
                yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
                Assert.IsTrue(link.TryAttack()); Assert.IsTrue(link.TryAttack()); Assert.IsTrue(link.TryAttack());
                yield return new WaitForSeconds(.15f);
                Assert.AreEqual(153, target.Damage);
                Assert.Less(Mathf.Abs(victim.linearVelocity.x), 1.5f, "Linking knockback should not grow with percent.");
                float finishSpeed = 0;
                float until = Time.time + .85f;
                while (Time.time < until)
                {
                    yield return new WaitForFixedUpdate();
                    if (target.Damage >= 160) finishSpeed = Mathf.Max(finishSpeed, victim.linearVelocity.x * facing);
                }
                Assert.AreEqual(160, target.Damage);
                Assert.Greater(finishSpeed, 4, "The third hit should scale and launch away from Link.");
            }
        }
        [UnityTest] public IEnumerator LatePressDirectionChangeAndInterruptResetTheSequence()
        {
            victim.position = new Vector2(5, floor + .01f);
            Assert.IsTrue(link.TryAttack());
            yield return new WaitForSeconds(.65f);
            Assert.IsTrue(link.TryAttack()); Assert.AreEqual(1, skills.JabStep);
            yield return new WaitForSeconds(.42f);
            Assert.IsTrue(skills.TryNormal(Vector2.up));
            yield return new WaitForSeconds(.45f);
            Assert.IsTrue(link.TryAttack()); Assert.AreEqual(1, skills.JabStep);
            Assert.IsTrue(link.TryAttack()); Assert.IsTrue(link.TryAttack());
            link.ReceiveHit(3, -1);
            Assert.AreEqual(0, skills.JabStep); Assert.AreEqual(0, skills.BufferedJabPresses);
            yield return new WaitForSeconds(.65f);
            Assert.AreEqual(0, target.Damage);
            link.ResetCombat(); body.position = new Vector2(0, floor + .01f); body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(.15f);
            Assert.IsTrue(link.TryAttack()); Assert.AreEqual(1, skills.JabStep);
            link.StopActions();
            Assert.IsFalse(skills.Active); Assert.AreEqual(0, skills.BufferedJabPresses);
        }
        [UnityTest] public IEnumerator ShieldedComboDoesNotApplyDamageOrContinueWithoutPresses()
        {
            Assert.IsTrue(target.GetComponent<FighterDefense>().SetShield(true));
            Assert.IsTrue(link.TryAttack()); Assert.IsTrue(link.TryAttack()); Assert.IsTrue(link.TryAttack());
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, target.Damage);
            Assert.Less(target.GetComponent<FighterDefense>().ShieldHealth, 100);
            Assert.IsFalse(skills.Active); Assert.AreEqual(0, skills.BufferedJabPresses);
        }
    }
}
#endif
