using UnityEngine;

namespace SmashPixel
{
    public sealed class FighterProjectile : MonoBehaviour
    {
        private FighterCombat owner;
        private SpriteRenderer visual;
        private Sprite[] frames;
        private Vector2 velocity;
        private float damage, born, gravity, lifetime = 1.5f;
        private Vector2 hitSize = new Vector2(.35f, .3f);
        private bool spent, fireball;
        private int bounces;
        private LinkSkillLibrary explosionArt;
        private float explosionDamage;
        public void MakeExplosive(LinkSkillLibrary library, float hitDamage) { explosionArt = library; explosionDamage = hitDamage; }
        public FighterCombat Owner => owner;
        public Vector2 Velocity => velocity;
        public void Reflect(FighterCombat source, int facing)
        {
            if (spent || source == null || source == owner) return;
            owner = source; velocity.x = Mathf.Max(4, Mathf.Abs(velocity.x)) * facing;
            damage *= 1.2f; visual.flipX = facing < 0; OrientArrow();
        }

        public void Configure(FighterCombat source, Sprite[] poses, Material material,
                              int direction, float speed, float hitDamage)
        {
            owner = source;
            frames = poses;
            damage = hitDamage;
            velocity = Vector2.right * direction * speed;
            born = Time.time;
            visual = gameObject.AddComponent<SpriteRenderer>();
            visual.sharedMaterial = material;
            visual.sprite = frames[0];
            visual.flipX = direction < 0;
            visual.sortingOrder = 20;
        }

        public void ConfigureFireball(FighterCombat source, Sprite[] poses, Material material, int direction)
        {
            Configure(source, poses, material, direction, 7, 6);
            fireball = true; gravity = 7; velocity.y = -1.3f; lifetime = 1.8f;
        }
        public void ConfigureArrow(FighterCombat source, Sprite[] poses, Material material, int direction, float charge)
        {
            charge = Mathf.Clamp01(charge);
            Configure(source, poses, material, direction, Mathf.Lerp(4, 12, charge), Mathf.Lerp(6, 16, charge));
            velocity = ArrowLaunchVelocity(direction, charge);
            gravity = ArrowGravity;
            lifetime = 2.5f;
            hitSize = new Vector2(.65f, .14f);
            OrientArrow();
        }
        public const float ArrowGravity = 12;
        public bool IsArrow => gravity > 0 && !fireball;
        public static Vector2 ArrowLaunchVelocity(int direction, float charge) =>
            new Vector2(Mathf.Lerp(4, 12, Mathf.Clamp01(charge)) * direction, Mathf.Lerp(1.2f, 3.8f, Mathf.Clamp01(charge)));
        public int PredictTrajectory(Vector2[] points, out float impactSeconds, out FighterCombat hitFighter) =>
            TraceTrajectory(owner, transform.position, velocity, gravity, hitSize, points,
                Mathf.Max(0, lifetime - (Time.time - born)), out impactSeconds, out hitFighter);
        public static int PreviewArrow(FighterCombat source, Vector2 origin, int direction, float charge,
            Vector2[] points, out float impactSeconds, out FighterCombat hitFighter) =>
            TraceTrajectory(source, origin, ArrowLaunchVelocity(direction, charge), ArrowGravity, new Vector2(.65f, .14f),
                points, 2.5f, out impactSeconds, out hitFighter);
        private static int TraceTrajectory(FighterCombat source, Vector2 origin, Vector2 initialVelocity, float acceleration,
            Vector2 size, Vector2[] points, float lifetimeSeconds, out float impactSeconds, out FighterCombat hitFighter)
        {
            impactSeconds = float.PositiveInfinity; hitFighter = null;
            if (points == null || points.Length == 0) return 0;
            points[0] = origin; float previousTime = 0;
            for (int i = 1; i < points.Length; i++)
            {
                float t = Mathf.Min(i * .05f, lifetimeSeconds);
                Vector2 next = origin + initialVelocity * t + Vector2.down * (.5f * acceleration * t * t);
                Vector2 step = next - points[i - 1];
                Vector2 currentVelocity = initialVelocity + Vector2.down * acceleration * previousTime;
                float angle = acceleration > 0 ? Mathf.Atan2(currentVelocity.y, Mathf.Abs(currentVelocity.x)) * Mathf.Rad2Deg * Mathf.Sign(currentVelocity.x) : 0;
                foreach (var hit in Physics2D.BoxCastAll(points[i - 1], size, angle, step.normalized, step.magnitude))
                {
                    var target = hit.collider.GetComponentInParent<FighterCombat>();
                    if (hit.collider.isTrigger || (target != null && target == source)) continue;
                    points[i] = hit.centroid;
                    impactSeconds = Mathf.Lerp(previousTime, t, step.magnitude > 0 ? hit.distance / step.magnitude : 0);
                    hitFighter = target;
                    return i + 1;
                }
                points[i] = next;
                if (t >= lifetimeSeconds) return i + 1;
                previousTime = t;
            }
            return points.Length;
        }
        public Vector2 PredictPosition(float seconds) => (Vector2)transform.position + velocity * seconds +
            Vector2.down * (.5f * gravity * seconds * seconds);
        private void OrientArrow()
        {
            if (gravity > 0 && !fireball)
                transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, Mathf.Abs(velocity.x)) * Mathf.Rad2Deg * Mathf.Sign(velocity.x));
        }
        private void Update()
        {
            if (frames != null && frames.Length > 0)
                visual.sprite = frames[(int)((Time.time - born) * 16) % frames.Length];
        }

        private void FixedUpdate()
        {
            if (spent) return;
            if (owner == null || !owner.isActiveAndEnabled || owner.RoundLocked || Time.time - born >= lifetime)
            {
                Retire();
                return;
            }
            float dt = Time.fixedDeltaTime;
            Vector2 step = velocity * dt + Vector2.down * (.5f * gravity * dt * dt);
            // Resolve a cape interception before any swept hurtbox hit, independent of
            // MonoBehaviour execution order. Keep the arrow's charge and falling arc.
            foreach (var cape in FindObjectsByType<MarioSkillController>(FindObjectsSortMode.None))
                if (cape.isActiveAndEnabled && cape.TryReflectProjectile(this, transform.position, (Vector2)transform.position + step))
                {
                    step = velocity * dt + Vector2.down * (.5f * gravity * dt * dt);
                    break;
                }
            velocity.y -= gravity * dt;
            OrientArrow();
            // Sweep the entire step so fast shots cannot cross a fighter between ticks.
            var hits = Physics2D.BoxCastAll(transform.position, hitSize,
                                           gravity > 0 && !fireball ? transform.eulerAngles.z : 0, step.normalized, step.magnitude);
            foreach (var hit in hits)
            {
                var target = hit.collider.GetComponentInParent<FighterCombat>();
                if (target == owner || hit.collider.isTrigger) continue;
                if (fireball && target == null && hit.normal.y > .65f && velocity.y < 0 && bounces < 3)
                {
                    bounces++; velocity.y = 3.2f;
                    transform.position = new Vector3(hit.centroid.x, hit.point.y + hitSize.y * .5f + .02f, transform.position.z);
                    return;
                }
                if (explosionArt != null)
                    LinkWeapon.Explode(owner, (Vector2)transform.position + step, explosionArt, explosionDamage);
                else if (target != null && target.ReceiveHit(damage, velocity.x < 0 ? -1 : 1, .8f))
                    owner.AwardFinal(damage);
                Retire();
                return;
            }
            transform.position += (Vector3)step;
        }

        public void Retire()
        {
            spent = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
