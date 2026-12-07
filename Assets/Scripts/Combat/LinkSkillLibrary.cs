using System;
using UnityEngine;

namespace SmashPixel
{
    [CreateAssetMenu(menuName = "SmashPixel/Link Skill Library")]
    public sealed class LinkSkillLibrary : ScriptableObject
    {
        [Serializable] public sealed class Clip
        {
            public string id;
            public Sprite[] frames;
            public Rect crop;
            public Sprite Pose(float progress) => frames == null || frames.Length == 0 ? null :
                frames[Mathf.Clamp((int)(Mathf.Clamp01(progress) * frames.Length), 0, frames.Length - 1)];
        }
        [Serializable] public sealed class JabStage
        {
            public string clip;
            public float duration, activeStart, activeEnd, chainOpen, damage;
            public HitReaction reaction;
        }
        public JabStage[] jabs = DefaultJabs();
        public float jabContinuationWindow = .25f;
        public HitReaction linkerHit = new HitReaction(new Vector2(.85f, 0), Vector2.zero, .23f);
        public HitReaction lightHit = new HitReaction(new Vector2(2, 1), new Vector2(.015f, .015f), .23f, .0006f);
        public HitReaction launcherHit = new HitReaction(new Vector2(.6f, 4.4f), new Vector2(.006f, .025f), .25f, .0008f);
        public HitReaction smashHit = new HitReaction(new Vector2(5, 3.3f), new Vector2(.035f, .028f), .28f, .0008f);
        public static JabStage[] DefaultJabs() => new[] {
            new JabStage { clip = "jab1", duration = .34f, activeStart = .09f, activeEnd = .17f, chainOpen = .23f, damage = 3,
                reaction = new HitReaction(new Vector2(1, 0), Vector2.zero, .34f) },
            new JabStage { clip = "jab2", duration = .34f, activeStart = .09f, activeEnd = .17f, chainOpen = .23f, damage = 3,
                reaction = new HitReaction(new Vector2(1, 0), Vector2.zero, .34f) },
            new JabStage { clip = "jab3", duration = .45f, activeStart = .12f, activeEnd = .215f, chainOpen = .45f, damage = 4,
                reaction = new HitReaction(new Vector2(3.2f, 1.7f), new Vector2(.018f, .012f), .25f, .0006f) }
        };
        public Clip[] clips;
        public Clip Find(string id) => Array.Find(clips, c => c.id == id);
        public Sprite[] Frames(string id) => Find(id)?.frames ?? Array.Empty<Sprite>();
        public Sprite Pose(string id, float progress) => Find(id)?.Pose(progress);
    }
}
