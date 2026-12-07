using System;
using UnityEngine;

namespace SmashPixel
{
    // Damage, launch velocity and hitstun are independent so linking hits need not eject a target.
    [Serializable]
    public struct HitReaction
    {
        public Vector2 baseVelocity;
        public Vector2 growthPerPercent;
        public float baseHitstun;
        public float hitstunPerPercent;
        public float maxKnockbackPercent;
        public HitReaction(Vector2 velocity, Vector2 growth, float stun, float stunGrowth = 0, float percentCap = 250)
        { baseVelocity = velocity; growthPerPercent = growth; baseHitstun = stun; hitstunPerPercent = stunGrowth; maxKnockbackPercent = percentCap; }
        public Vector2 Velocity(float percent, int facing)
        {
            float growth = maxKnockbackPercent > 0 ? Mathf.Min(percent, maxKnockbackPercent) : percent;
            Vector2 result = baseVelocity + growthPerPercent * Mathf.Max(0, growth);
            result.x *= facing < 0 ? -1 : 1;
            return result;
        }
        public float Hitstun(float percent) => Mathf.Clamp(baseHitstun + Mathf.Min(Mathf.Max(0, percent), 200) * hitstunPerPercent, .04f, .65f);
        public static HitReaction Legacy(float scale) => new HitReaction(new Vector2(4, 3) * scale,
            new Vector2(.05f, .025f) * scale, .25f, .001f, 0);
    }
}
