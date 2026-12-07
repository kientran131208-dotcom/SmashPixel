using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SmashPixel.Editor
{
    internal static class CascadePixelStage
    {
        private const string Art = "Assets/Art/PixelConcept/";

        [Serializable]
        private sealed class Layout
        {
            public int width, height, pixelsPerUnit, groundRow;
            public Platform[] platforms;
        }

        [Serializable]
        private sealed class Platform
        {
            public string id;
            public int left, right, top, thickness;
            public bool oneWay;
        }

        internal static void Apply(string key)
        {
            Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Art + key + "_layout.json"));
            Validate(layout);
            Sprite background = LoadSprite(key + "_bg", layout);
            Sprite terrain = LoadSprite(key + "_platforms", layout);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PixelSprite.mat");
            if (material == null || Camera.main == null)
                throw new InvalidDataException("Stage requires the prototype camera and sprite material");

            foreach (string name in new[] { "StageVisual", "StageCollision", "BackgroundBlockout" })
            {
                var old = GameObject.Find(name);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }

            float ppu = layout.pixelsPerUnit;
            var visuals = new GameObject("StageVisual").transform;
            var surfaces = new GameObject("StageCollision").transform;
            float centerY = (layout.groundRow - layout.height / 2f) / ppu;
            AddLayer("PixelBackground", background, visuals, centerY, 3, -20, material);
            AddLayer("PixelPlatforms", terrain, visuals, centerY, 0.1f, -5, material);
            foreach (Platform platform in layout.platforms)
            {
                var surface = new GameObject(platform.id + "_Collision") { layer = PrototypeSceneBuilder.GroundLayer };
                surface.transform.SetParent(surfaces, false);
                float left = (platform.left - layout.width / 2f) / ppu;
                float right = (platform.right - layout.width / 2f) / ppu;
                float top = (layout.groundRow - platform.top) / ppu;
                float thickness = platform.thickness / ppu;
                surface.transform.position = new Vector3((left + right) / 2f, top - thickness / 2f, 0);
                var collider = surface.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(right - left, thickness);
                if (platform.oneWay)
                {
                    var effector = surface.AddComponent<PlatformEffector2D>();
                    effector.useOneWay = true;
                    effector.useOneWayGrouping = true;
                    effector.surfaceArc = 170;
                    collider.usedByEffector = true;
                }
            }

            Camera camera = Camera.main;
            camera.transform.SetPositionAndRotation(new Vector3(0, centerY, -14), Quaternion.identity);
            camera.orthographic = true;
            camera.orthographicSize = layout.height / (2 * ppu);
            camera.backgroundColor = key == "cascade"
                ? new Color32(31, 53, 89, 255)
                : new Color32(15, 21, 49, 255);
            foreach (var billboard in UnityEngine.Object.FindObjectsByType<SpriteBillboard>(FindObjectsSortMode.None))
                billboard.transform.rotation = Quaternion.identity;

            Physics2D.SyncTransforms();
            var colliders = surfaces.GetComponentsInChildren<BoxCollider2D>();
            foreach (var platform in layout.platforms)
            {
                var collider = colliders.Single(item => item.name == platform.id + "_Collision");
                float left = (platform.left - layout.width / 2f) / ppu;
                float right = (platform.right - layout.width / 2f) / ppu;
                float top = (layout.groundRow - platform.top) / ppu;
                if (!Mathf.Approximately(collider.bounds.min.x, left) ||
                    !Mathf.Approximately(collider.bounds.max.x, right) ||
                    !Mathf.Approximately(collider.bounds.max.y, top) ||
                    collider.usedByEffector != platform.oneWay)
                    throw new InvalidDataException($"Collider does not match {key} platform {platform.id}");
            }
            Debug.Log($"{key} verified: 2 pixel layers, {colliders.Length} aligned colliders");
        }

        private static void Validate(Layout layout)
        {
            if (layout == null || layout.width <= 0 || layout.height <= 0 || layout.pixelsPerUnit <= 0 ||
                layout.platforms == null || layout.platforms.Length == 0 ||
                layout.platforms.Any(p => p == null || string.IsNullOrWhiteSpace(p.id) ||
                    p.left < 0 || p.left >= p.right || p.right > layout.width ||
                    p.top < 0 || p.top >= layout.height || p.thickness <= 0 || p.thickness > layout.height - p.top) ||
                layout.platforms.Select(p => p.id).Distinct().Count() != layout.platforms.Length ||
                layout.platforms.Count(p => !p.oneWay) != 1 ||
                layout.platforms.Single(p => !p.oneWay).top != layout.groundRow)
                throw new InvalidDataException("Invalid pixel stage layout");
        }

        private static Sprite LoadSprite(string name, Layout layout)
        {
            string path = Art + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("Missing Cascade pixel layer", path);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.spritePixelsPerUnit != layout.pixelsPerUnit ||
                importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = layout.pixelsPerUnit;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null || sprite.rect.size != new Vector2(layout.width, layout.height) ||
                sprite.pivot != new Vector2(layout.width / 2f, layout.height / 2f))
                throw new InvalidDataException($"Incorrect Cascade layer geometry: {path}");
            return sprite;
        }

        private static void AddLayer(string name, Sprite sprite, Transform parent, float y, float z, int order, Material material)
        {
            var layer = new GameObject(name) { layer = PrototypeSceneBuilder.VisualLayer };
            layer.transform.SetParent(parent, false);
            layer.transform.position = new Vector3(0, y, z);
            var renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.sharedMaterial = material;
        }
    }
}
