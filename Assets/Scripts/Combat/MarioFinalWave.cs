using System.Collections.Generic;
using UnityEngine;
namespace SmashPixel
{
    // Two interweaving flames, swept hit detection, repeated low-knockback hits carry the victim.
    public sealed class MarioFinalWave : MonoBehaviour
    {
        public FighterCombat Owner { get; private set; }
        private float born;
        private int facing;
        private SpriteRenderer[] flames;
        private readonly Dictionary<FighterCombat, float> nextHit = new Dictionary<FighterCombat, float>();
        public static MarioFinalWave Spawn(FighterCombat owner, int direction)
        {
            var obj = new GameObject("Mario Finale"); obj.transform.position = owner.transform.position + new Vector3(direction * .7f, .65f);
            var wave = obj.AddComponent<MarioFinalWave>(); wave.Owner = owner; wave.facing = direction; wave.born = Time.time;
            wave.flames = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var flame = new GameObject("Final flame " + i); flame.transform.SetParent(obj.transform, false);
                var renderer = flame.AddComponent<SpriteRenderer>(); renderer.sharedMaterial = owner.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
                renderer.sortingOrder = 24; renderer.flipX = direction < 0; renderer.color = i == 0 ? new Color(1, .7f, .15f) : new Color(1, .35f, .1f);
                renderer.transform.localScale = new Vector3(4, 4, 1); wave.flames[i] = renderer;
            }
            return wave;
        }
        private void Update()
        {
            if (Owner == null || Owner.RoundLocked || !Owner.isActiveAndEnabled || Time.time - born > 2.3f) { Retire(); return; }
            var frames = Owner.ProjectileFrames;
            for (int i = 0; i < flames.Length; i++)
            {
                if (frames != null && frames.Length > 0) flames[i].sprite = frames[(int)((Time.time - born) * 16) % frames.Length];
                flames[i].transform.localPosition = new Vector3(i * facing * .5f, Mathf.Sin((Time.time - born) * 7 + i * Mathf.PI) * .45f);
            }
        }
        private void FixedUpdate()
        {
            if (Owner == null || Owner.RoundLocked) { Retire(); return; }
            Vector2 step = new Vector2(facing * 5 * Time.fixedDeltaTime, 0);
            foreach (var hit in Physics2D.BoxCastAll(transform.position, new Vector2(1.6f, 1.8f), 0, step.normalized, step.magnitude))
            {
                var target = hit.collider.GetComponentInParent<FighterCombat>();
                if (target == null || target == Owner || (nextHit.TryGetValue(target, out float next) && Time.time < next)) continue;
                nextHit[target] = Time.time + .12f;
                target.ReceiveHit(2, facing, new HitReaction(new Vector2(4, .6f), Vector2.zero, .16f));
            }
            transform.position += (Vector3)step;
        }
        public void Retire() { gameObject.SetActive(false); Destroy(gameObject); }
    }
}
