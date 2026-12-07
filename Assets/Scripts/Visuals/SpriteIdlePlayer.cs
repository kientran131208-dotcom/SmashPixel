using System;
using UnityEngine;

namespace SmashPixel
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteIdlePlayer : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float framesPerSecond = 8;
        [SerializeField] private Sprite standingPose;
        private SpriteRenderer spriteRenderer;
        private double elapsed;
        public int CurrentFrameIndex { get; private set; }
        public int FrameCount => frames.Length;
        public Sprite StandingPose => standingPose;

        public void Configure(Sprite[] sequence, float fps)
        {
            if (sequence == null || sequence.Length == 0 || Array.Exists(sequence, s => s == null) ||
                float.IsNaN(fps) || float.IsInfinity(fps) || fps <= 0)
                throw new ArgumentException("A nonempty sprite sequence and positive finite FPS are required");
            frames = (Sprite[])sequence.Clone();
            framesPerSecond = fps;
            standingPose = null;
            ResetPlayback();
        }

        public void ConfigureEntrance(Sprite[] greeting, Sprite standing, float fps)
        {
            if (standing == null)
                throw new ArgumentNullException(nameof(standing));
            if (greeting == null || Array.Exists(greeting, sprite => sprite == null) ||
                float.IsNaN(fps) || float.IsInfinity(fps) || fps <= 0)
                throw new ArgumentException("Valid greeting frames and positive finite FPS are required");
            frames = (Sprite[])greeting.Clone();
            standingPose = standing;
            framesPerSecond = fps;
            ResetPlayback();
        }

        public void CopyAppearanceFrom(SpriteIdlePlayer source)
            => ConfigureEntrance(source.frames, source.standingPose, source.framesPerSecond);
        public void ReplayEntrance() => ResetPlayback();

        private void Awake() => ResetPlayback();
        private void OnEnable()
        {
            if (standingPose == null)
                ResetPlayback();
        }

        private void ResetPlayback()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            elapsed = 0;
            CurrentFrameIndex = frames.Length == 0 && standingPose != null ? -1 : 0;
            if (frames.Length > 0) spriteRenderer.sprite = frames[0];
            else if (standingPose != null) spriteRenderer.sprite = standingPose;
        }

        public void Advance(float seconds)
        {
            if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (frames.Length == 0 || CurrentFrameIndex == -1) return;
            double duration = frames.Length / (double)framesPerSecond;
            elapsed += seconds;
            if (standingPose != null && elapsed >= duration)
            {
                CurrentFrameIndex = -1;
                spriteRenderer.sprite = standingPose;
                return;
            }
            elapsed %= duration;
            CurrentFrameIndex = (int)(elapsed * framesPerSecond) % frames.Length;
            spriteRenderer.sprite = frames[CurrentFrameIndex];
        }

        private void Update() => Advance(Time.deltaTime);
    }
}
