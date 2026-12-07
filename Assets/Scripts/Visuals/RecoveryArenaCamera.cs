using UnityEngine;
namespace SmashPixel
{
    [RequireComponent(typeof(Camera))]
    public sealed class RecoveryArenaCamera : MonoBehaviour
    {
        public static Rect RecoveryBounds => Rect.MinMaxRect(-15, -8, 15, 13);
        public const float MinimumSize = 4.2f;
        public const float MaximumSize = 14;
        [SerializeField] private Collider2D stage;
        [SerializeField] private SpriteRenderer backdrop;
        private Camera view;
        private FighterCombat[] fighters;
        public void Configure(Collider2D floor, SpriteRenderer scenery = null) { stage = floor; backdrop = scenery; }
        private void Awake() => view = GetComponent<Camera>();
        private void Start() => fighters = FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
        private void Frame(out Vector3 center, out float size)
        {
            if (view == null) view = GetComponent<Camera>();
            if (fighters == null) fighters = FindObjectsByType<FighterCombat>(FindObjectsSortMode.None);
            Bounds floor = stage != null ? stage.bounds : new Bounds(Vector3.zero, new Vector3(14, .3f));
            float minX = floor.min.x - .15f, maxX = floor.max.x + .15f, minY = -3, maxY = 4.2f;
            foreach (var fighter in fighters)
            {
                if (fighter == null || !fighter.isActiveAndEnabled || fighter.RoundLocked) continue;
                Vector2 p = fighter.transform.position;
                if (!RecoveryBounds.Contains(p)) continue;
                minX = Mathf.Min(minX, p.x - 1.5f); maxX = Mathf.Max(maxX, p.x + 1.5f);
                minY = Mathf.Min(minY, p.y - 1.8f); maxY = Mathf.Max(maxY, p.y + 2.2f);
            }
            center = new Vector3((minX + maxX) * .5f, (minY + maxY) * .5f, transform.position.z);
            size = Mathf.Clamp(Mathf.Max((maxY - minY) * .5f, (maxX - minX) * .5f / Mathf.Max(.3f, view.aspect)), MinimumSize, MaximumSize);
        }
        public void SnapToFighters()
        {
            Frame(out var center, out float size); transform.position = center; view.orthographicSize = size; UpdateBackdrop();
        }
        private void UpdateBackdrop()
        {
            if (backdrop == null || backdrop.sprite == null || view == null) return;
            Vector2 nativeSize = backdrop.sprite.bounds.size;
            float height = view.orthographicSize * 2 * 1.04f;
            float scale = Mathf.Max(height / nativeSize.y, height * view.aspect / nativeSize.x);
            backdrop.transform.localScale = new Vector3(scale, scale, 1);
            backdrop.transform.position = new Vector3(transform.position.x, transform.position.y, 2);
        }
        private void LateUpdate()
        {
            Frame(out var center, out float size);
            float blend = 1 - Mathf.Exp(-12 * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, center, blend);
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, size > view.orthographicSize ? 1 - Mathf.Exp(-18 * Time.deltaTime) : blend);
            UpdateBackdrop();
        }
    }
}
