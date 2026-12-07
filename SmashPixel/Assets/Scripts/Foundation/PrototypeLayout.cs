using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmashPixel
{
    [Serializable]
    public sealed class PrototypeLayout
    {
        public int schema_version;
        public PlatformSpec[] platforms;
        public SpawnSpec[] spawns;

        public void Validate()
        {
            if (schema_version != 1 || platforms == null || platforms.Length != 4 ||
                spawns == null || spawns.Length != 2)
                throw new ArgumentException("Prototype requires schema 1, four platforms and two spawns");
            var ids = new HashSet<string>();
            int solid = 0;
            foreach (PlatformSpec p in platforms)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.id) || !ids.Add(p.id) ||
                    !Finite(p.x) || !Finite(p.top) || !Positive(p.width) ||
                    !Positive(p.height) || !Positive(p.depth))
                    throw new ArgumentException("Invalid or duplicate platform");
                if (!p.one_way) solid++;
            }
            if (solid != 1) throw new ArgumentException("Exactly one solid main platform is required");
            ids.Clear();
            foreach (SpawnSpec spawn in spawns)
                if (spawn == null || string.IsNullOrWhiteSpace(spawn.id) || !ids.Add(spawn.id) ||
                    !Finite(spawn.x) || !Finite(spawn.y))
                    throw new ArgumentException("Invalid or duplicate spawn");
        }

        private static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        private static bool Positive(float n) => Finite(n) && n > 0;
    }

    [Serializable]
    public sealed class PlatformSpec
    {
        public string id;
        public float x, top, width, height, depth;
        public bool one_way;
    }

    [Serializable]
    public sealed class SpawnSpec
    {
        public string id;
        public float x, y;
    }
}
