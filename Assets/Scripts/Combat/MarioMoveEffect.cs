using UnityEngine;
namespace SmashPixel
{
    public sealed class MarioMoveEffect : MonoBehaviour
    {
        private FighterCombat owner;
        private string clip;
        private float began, duration;
        private SpriteRenderer visual;
        public static void Attach(FighterCombat source, string id, Vector2 offset, float seconds)
        {
            var obj = new GameObject("Mario " + id); obj.transform.SetParent(source.transform, false); obj.transform.localPosition = offset;
            var effect = obj.AddComponent<MarioMoveEffect>(); effect.owner = source; effect.clip = id; effect.began = Time.time; effect.duration = seconds;
            effect.visual = obj.AddComponent<SpriteRenderer>(); effect.visual.sharedMaterial = source.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            effect.visual.sortingOrder = 24;
        }
        private void LateUpdate()
        {
            if (owner == null || owner.MarioArt == null || owner.RoundLocked || Time.time - began >= duration) { Destroy(gameObject); return; }
            visual.sprite = owner.MarioArt.Pose(clip, Mathf.Repeat((Time.time - began) * 2, 1));
        }
    }
}
