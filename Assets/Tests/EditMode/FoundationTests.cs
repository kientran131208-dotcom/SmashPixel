using System;
using NUnit.Framework;
using UnityEngine;

namespace SmashPixel.Tests
{
    public sealed class FoundationTests
    {
        [Test]
        public void LayoutRejectsMissingMainPlatformAndDuplicateIds()
        {
            var layout = JsonUtility.FromJson<PrototypeLayout>(System.IO.File.ReadAllText("Assets/Config/PrototypeLayout.json"));
            Assert.DoesNotThrow(layout.Validate);
            layout.platforms[0].one_way = true;
            Assert.Throws<ArgumentException>(layout.Validate);
            layout.platforms[0].one_way = false;
            layout.platforms[1].id = layout.platforms[0].id;
            Assert.Throws<ArgumentException>(layout.Validate);
        }

        [Test]
        public void MatchTransitionsRejectInvalidOrderAndNotifyOnce()
        {
            var go = new GameObject("MatchTest");
            try
            {
                var state = go.AddComponent<MatchState>();
                int notifications = 0;
                state.Changed += _ => notifications++;
                Assert.IsFalse(state.EndMatch());
                Assert.IsTrue(state.StartMatch());
                Assert.IsFalse(state.StartMatch());
                Assert.IsTrue(state.EndMatch());
                state.ResetToPreview();
                Assert.AreEqual(3, notifications);
                Assert.AreEqual(MatchPhase.Preview, state.Phase);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void IdlePlaybackLoopsAndPreservesRendererPivot()
        {
            var go = new GameObject("IdleTest", typeof(SpriteRenderer));
            var texture = new Texture2D(8, 8);
            Sprite a = Sprite.Create(texture, new Rect(0, 0, 4, 8), new Vector2(0.5f, 0.125f), 64);
            Sprite b = Sprite.Create(texture, new Rect(4, 0, 4, 8), new Vector2(0.5f, 0.125f), 64);
            try
            {
                var player = go.AddComponent<SpriteIdlePlayer>();
                player.Configure(new[] { a, b }, 8);
                player.Advance(0.125f);
                Assert.AreSame(b, go.GetComponent<SpriteRenderer>().sprite);
                player.Advance(0.125f);
                Assert.AreSame(a, go.GetComponent<SpriteRenderer>().sprite);
                Assert.AreEqual(new Vector2(2, 1), a.pivot);
                Assert.Throws<ArgumentOutOfRangeException>(() => player.Advance(-1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
