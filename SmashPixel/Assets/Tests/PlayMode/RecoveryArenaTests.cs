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
    public sealed class RecoveryArenaTests
    {
        private FighterCombat[] fighters;
        private RoundController round;
        private float delta;
        [UnitySetUp] public IEnumerator Setup()
        {
            delta = Time.maximumDeltaTime; Time.maximumDeltaTime = .05f;
            EditorSceneManager.LoadSceneInPlayMode("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSeconds(1);
            Object.FindFirstObjectByType<AIMatchModes>().Select(OpponentMode.Local, false);
            fighters = Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None).OrderBy(f => f.PlayerIndex).ToArray();
            round = Object.FindFirstObjectByType<RoundController>();
            foreach (var f in fighters)
            {
                f.ExternalControl = true; f.GetComponent<KeyboardFighterInput>().enabled = false;
                f.GetComponent<FighterDefense>().ExternalControl = true; f.GetComponent<FighterMotor>().SetInputSource(null);
                f.ResetCombat(); f.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic; f.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            }
        }
        [TearDown] public void Cleanup() => Time.maximumDeltaTime = delta;
        [UnityTest] public IEnumerator GeneratedSceneryCoversViewportAtCloseAndOffstageCameraPositions()
        {
            var camera = Camera.main; camera.aspect = 16f / 9f;
            var framing = camera.GetComponent<RecoveryArenaCamera>();
            var scenery = GameObject.Find("ArenaScenery").GetComponent<SpriteRenderer>();
            Assert.IsNotNull(scenery.sprite); Assert.Less(scenery.sortingOrder, GameObject.Find("StageVisual").GetComponent<SpriteRenderer>().sortingOrder);
            StringAssert.Contains("StageIsland.png", UnityEditor.AssetDatabase.GetAssetPath(GameObject.Find("StageVisual").GetComponent<SpriteRenderer>().sprite));
            framing.SnapToFighters(); Assert.AreEqual(4.2f, camera.orthographicSize, .01f, "Normal fights should zoom back in.");
            foreach (var p in new[] { new Vector2(0, 0), new Vector2(-14, -7), new Vector2(14, 12) })
            {
                fighters[0].GetComponent<Rigidbody2D>().position = p;
                yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); framing.SnapToFighters();
                Bounds bounds = scenery.bounds;
                foreach (var uv in new[] { Vector2.zero, Vector2.one, Vector2.up, Vector2.right })
                {
                    Vector3 corner = camera.ViewportToWorldPoint(new Vector3(uv.x, uv.y, scenery.transform.position.z - camera.transform.position.z));
                    Assert.That(corner.x, Is.InRange(bounds.min.x, bounds.max.x)); Assert.That(corner.y, Is.InRange(bounds.min.y, bounds.max.y));
                }
            }
        }
        [UnityTest] public IEnumerator OffstageRoomIsVisibleAndDoesNotLoseStockInsideExtendedBounds()
        {
            var framing = Camera.main.GetComponent<RecoveryArenaCamera>(); Assert.IsNotNull(framing);
            foreach (var f in fighters) Assert.AreEqual(RecoveryArenaCamera.RecoveryBounds, f.GetComponent<FighterMotor>().StageBounds);
            foreach (var p in new[] { new Vector2(-10, -6.5f), new Vector2(10, -6.5f), new Vector2(-14, 12), new Vector2(14, 12) })
            {
                fighters[0].GetComponent<Rigidbody2D>().position = p;
                yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
                Assert.AreEqual(3, round.Stocks(0), "Inside blast bounds, including below the old -6 cutoff.");
                Assert.AreEqual(p.x, fighters[0].transform.position.x, .03f);
                framing.SnapToFighters(); Vector3 screen = Camera.main.WorldToViewportPoint(p);
                Assert.That(screen.x, Is.InRange(.02f, .98f)); Assert.That(screen.y, Is.InRange(.02f, .98f));
            }
            fighters[0].GetComponent<Rigidbody2D>().position = new Vector2(0, -8.1f);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null;
            Assert.AreEqual(2, round.Stocks(0));
        }
        [UnityTest] public IEnumerator BothFightersCanJumpAndRecoverBackFromEitherSide()
        {
            float surface = GameObject.Find("StageCollision").GetComponent<Collider2D>().bounds.max.y;
            foreach (var f in fighters)
            foreach (int side in new[] { -1, 1 })
            {
                f.ResetCombat(); var body = f.GetComponent<Rigidbody2D>(); var motor = f.GetComponent<FighterMotor>();
                body.bodyType = RigidbodyType2D.Dynamic; body.position = new Vector2(side * 9, surface - 1.5f); body.linearVelocity = Vector2.zero;
                var input = f.gameObject.AddComponent<TestFighterInput>(); motor.SetInputSource(input);
                input.Next = new FighterCommand(-side, true);
                yield return new WaitForSeconds(.1f); f.Face(-side); Assert.IsTrue(f.TryRecovery(), f.CharacterName);
                float until = Time.time + 2; bool landed = false;
                while (Time.time < until)
                {
                    yield return new WaitForFixedUpdate();
                    if (motor.Grounded && Mathf.Abs(body.position.x) < 7) { landed = true; break; }
                }
                Assert.IsTrue(landed, f.CharacterName + " side " + side);
                Assert.AreEqual(3, round.Stocks(f.PlayerIndex));
                motor.SetInputSource(null); Object.Destroy(input); body.bodyType = RigidbodyType2D.Kinematic; body.linearVelocity = Vector2.zero;
                body.position = new Vector2(-side * 3, surface + .01f);
            }
        }
    }
}
#endif
