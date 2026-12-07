using UnityEngine;

namespace SmashPixel
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class CircularSwordTrail : MonoBehaviour
    {
        private float elapsed;
        private LineRenderer line;
        private void OnEnable() => elapsed = 0;
        private void Update()
        {
            elapsed += Time.deltaTime;
            Sample(elapsed);
        }
        public void Sample(float seconds)
        {
            if (line == null)
            {
                line = GetComponent<LineRenderer>();
                line.loop = false;
                line.useWorldSpace = false;
                line.positionCount = 28;
                line.widthMultiplier = 0.035f;
                line.widthCurve = new AnimationCurve(new Keyframe(0, 0.03f), new Keyframe(0.75f, 0.8f), new Keyframe(1, 1));
                var gradient = new Gradient();
                gradient.SetKeys(new[] {
                    new GradientColorKey(Color.white, 0),
                    new GradientColorKey(Color.white, 0.6f),
                    new GradientColorKey(Color.white, 1)
                }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.45f), new GradientAlphaKey(1, 1) });
                line.colorGradient = gradient;
            }
            float phase = -seconds * Mathf.PI * 2 / 0.16f;
            float scaleX = transform.parent.localScale.x;
            line.sortingOrder = Mathf.Sin(phase) < 0 ? 3 : -1;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = phase - (1 - i / 27f) * Mathf.PI * 1.15f;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.83f / (Mathf.Abs(scaleX) < 0.08f ? 0.08f : scaleX),
                    0.45f + Mathf.Sin(angle) * 0.11f, 0));
            }
        }
    }
}
