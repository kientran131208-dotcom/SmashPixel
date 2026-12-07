using UnityEngine;

namespace SmashPixel
{
    // Data contract only. Hit resolution and Ultimate-inspired movesets come in later phases.
    [CreateAssetMenu(menuName = "SmashPixel/Attack Definition")]
    public sealed class AttackDefinition : ScriptableObject
    {
        public string attackId;
        [Min(0)] public float startupSeconds;
        [Min(0)] public float activeSeconds;
        [Min(0)] public float recoverySeconds;
        [Min(0)] public float damage;
        public Vector2 knockback;
        [Min(0)] public float hitstunSeconds;
    }
}
