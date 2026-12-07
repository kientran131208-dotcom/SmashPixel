using System.Collections.Generic;
using UnityEngine;

namespace SmashPixel
{
    public enum LinkWeaponKind { Boomerang, Bomb, Explosion }
    [DefaultExecutionOrder(200)]
    public sealed class LinkWeapon : MonoBehaviour
    {
        public FighterCombat Owner { get; private set; }
        public LinkWeaponKind Kind { get; private set; }
        public const float BombFuseSeconds = 3;
        public bool IsHeld { get; private set; }
        public float RemainingFuse => Kind == LinkWeaponKind.Bomb ? Mathf.Max(0, BombFuseSeconds - (Time.time - born)) : 0;
        public static LinkWeapon SpawnHeldBomb(FighterCombat owner, LinkSkillLibrary library)
        {
            var bomb = Spawn(owner, LinkWeaponKind.Bomb, owner.LinkSkills.BombHandPosition, 1, library);
            bomb.IsHeld = true; bomb.velocity = Vector2.zero;
            return bomb;
        }
        public void ThrowBomb(Vector2 launchVelocity)
        {
            if (finished || Kind != LinkWeaponKind.Bomb || !IsHeld) return;
            transform.position = Owner.LinkSkills.BombHandPosition;
            IsHeld = false; velocity = launchVelocity; // Preserve born: throwing never resets the fuse.
        }
        public void DropBomb(Vector2 launchVelocity) => ThrowBomb(launchVelocity);
        private LinkSkillLibrary art;
        private SpriteRenderer visual;
        private Vector2 velocity;
        private float born;
        private bool returning, bounced, finished;
        private readonly HashSet<FighterCombat> outwardHits = new HashSet<FighterCombat>();
        private readonly HashSet<FighterCombat> returnHits = new HashSet<FighterCombat>();
        public static LinkWeapon Spawn(FighterCombat owner, LinkWeaponKind kind, Vector2 position, int facing, LinkSkillLibrary library)
        {
            var obj = new GameObject("Link " + kind);
            obj.transform.position = position;
            var weapon = obj.AddComponent<LinkWeapon>();
            weapon.Owner = owner; weapon.Kind = kind; weapon.art = library; weapon.born = Time.time;
            weapon.velocity = kind == LinkWeaponKind.Bomb ? new Vector2(facing * 4.5f, 4) : new Vector2(facing * 8, .4f);
            weapon.visual = obj.AddComponent<SpriteRenderer>();
            weapon.visual.sharedMaterial = owner.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
            weapon.visual.sortingOrder = 25;
            weapon.visual.sprite = library.Pose(kind == LinkWeaponKind.Bomb ? "bombprop" : kind == LinkWeaponKind.Boomerang ? "boomerangprop" : "explosion", 0);
            if (kind == LinkWeaponKind.Explosion) obj.transform.localScale = Vector3.one * 2;
            return weapon;
        }
        public static LinkWeapon Explode(FighterCombat owner, Vector2 position, LinkSkillLibrary library, float damage = 12, bool damageOwner = false)
        {
            var effect = Spawn(owner, LinkWeaponKind.Explosion, position, 1, library);
            var hit = new HashSet<FighterCombat>();
            foreach (var shape in Physics2D.OverlapCircleAll(position, 1.25f))
            {
                var target = shape.GetComponentInParent<FighterCombat>();
                if (target == null || (!damageOwner && target == owner) || !hit.Add(target)) continue;
                int facing = target.transform.position.x < position.x ? -1 : 1;
                if (target.ReceiveHit(damage, facing, 1.2f) && target != owner) owner.AwardFinal(damage);
            }
            return effect;
        }
        private void Update()
        {
            if (Owner == null || Owner.RoundLocked || !Owner.isActiveAndEnabled) { Retire(); return; }
            float age = Time.time - born;
            string clip = Kind == LinkWeaponKind.Boomerang ? "boomerangprop" : Kind == LinkWeaponKind.Bomb ? "bombprop" : "explosion";
            var poses = art.Frames(clip);
            if (poses.Length > 0) visual.sprite = poses[Mathf.Min((int)(age * 24) % poses.Length, poses.Length - 1)];
            if (Kind == LinkWeaponKind.Bomb)
                visual.color = RemainingFuse < .75f && (int)(Time.time * 12) % 2 == 0 ? new Color(1, .4f, .25f) : Color.white;
            if (Kind == LinkWeaponKind.Explosion)
            {
                visual.sprite = art.Pose("explosion", age / .35f);
                if (age >= .35f) Retire();
            }
        }
        private void FixedUpdate()
        {
            if (finished || Owner == null || Owner.RoundLocked) { Retire(); return; }
            float age = Time.time - born, dt = Time.fixedDeltaTime;
            if (Kind == LinkWeaponKind.Explosion) return;
            Vector2 position = transform.position;
            if (Kind == LinkWeaponKind.Bomb)
            {
                if (IsHeld) { position = Owner.LinkSkills.BombHandPosition; transform.position = position; }
                if (age >= BombFuseSeconds)
                {
                    IsHeld = false;
                    Retire(); // Retire first so self-damage cannot drop or detonate this bomb a second time.
                    Explode(Owner, position, art, 12, true);
                    return;
                }
                if (IsHeld) return;
                velocity.y -= 12 * dt;
                Vector2 delta = velocity * dt;
                foreach (var hit in Physics2D.CircleCastAll(position, .13f, delta.normalized, delta.magnitude))
                {
                    if (hit.collider.isTrigger || hit.collider.GetComponentInParent<FighterCombat>() != null) continue;
                    if (hit.normal.y > .5f) velocity = new Vector2(velocity.x * .55f, bounced ? 0 : 2);
                    else velocity.x = -velocity.x * .3f;
                    bounced = true;
                    transform.position = hit.centroid + hit.normal * .015f;
                    return;
                }
                transform.position += (Vector3)delta;
                return;
            }
            if (age >= .45f) returning = true;
            Vector2 catchPoint = (Vector2)Owner.transform.position + Vector2.up * .65f;
            if (returning)
            {
                if (Vector2.Distance(position, catchPoint) < .45f) { Retire(); return; }
                velocity = (catchPoint - position).normalized * 10;
            }
            Vector2 step = velocity * dt;
            foreach (var hit in Physics2D.CircleCastAll(position, .22f, step.normalized, step.magnitude))
            {
                if (hit.collider.isTrigger) continue;
                var target = hit.collider.GetComponentInParent<FighterCombat>();
                if (target == Owner) continue;
                if (target == null) { if (!returning) returning = true; continue; }
                var hits = returning ? returnHits : outwardHits;
                if (hits.Add(target) && target.ReceiveHit(returning ? 4 : 6, velocity.x < 0 ? -1 : 1, .65f))
                    Owner.AwardFinal(returning ? 4 : 6);
            }
            transform.position += (Vector3)step;
            if (age >= 2.5f) Retire();
        }
        private void LateUpdate()
        {
            if (!finished && IsHeld && Owner != null && Owner.LinkSkills != null)
                transform.position = Owner.transform.position + (Vector3)Owner.LinkSkills.BombHandOffset;
        }
        public void Reflect(FighterCombat source, int facing)
        {
            if (finished || IsHeld || source == Owner || Kind == LinkWeaponKind.Explosion) return;
            Owner = source; velocity.x = Mathf.Max(4, Mathf.Abs(velocity.x)) * facing;
            returning = false; outwardHits.Clear(); returnHits.Clear();
        }
        public void Retire() { if (finished) return; finished = true; IsHeld = false; gameObject.SetActive(false); Destroy(gameObject); }
    }
}
