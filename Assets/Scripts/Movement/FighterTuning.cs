using UnityEngine;

namespace SmashPixel
{
    [CreateAssetMenu(menuName = "SmashPixel/Fighter Tuning")]
    public sealed class FighterTuning : ScriptableObject
    {
        [Min(0.01f)] public float moveSpeed = 4.5f;
        [Min(0.01f)] public float jumpSpeed = 9.5f;
        [Min(0.01f)] public float gravityScale = 2.5f;
        [Min(0.001f)] public float groundProbe = 0.04f;
        [Min(0.01f)] public float groundAcceleration = 48f;
        [Min(0.01f)] public float airAcceleration = 25f;
        [Min(0.01f)] public float groundBraking = 55f;
    }
}
