using UnityEngine;

namespace SmashPixel
{
    public sealed class KoBurst : MonoBehaviour
    {
        private float age;
        private SpriteRenderer visual;
        private void Awake() => visual = GetComponent<SpriteRenderer>();
        private void Update()
        {
            age += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(age / 0.65f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.65f, 1 - Mathf.Pow(1 - progress, 3));
            visual.color = new Color(1, 1, 1, 1 - progress * progress);
            if (progress >= 1) Destroy(gameObject);
        }
    }
}
