#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace SmashPixel.Editor
{
    // Uses the Sprite Editor Data Provider API from com.unity.2d.sprite.
    // Only project-managed sheet.png files with a sibling animation.json are affected.
    public sealed class PixelSpriteImporter : AssetPostprocessor
    {
        private static readonly string[] ManagedRoots = { "Assets/Art/Generated/", "Assets/Art/Prototype/" };

        private void OnPreprocessTexture()
        {
            if (!IsManagedSheet(assetPath)) return;
            string metadataPath = Path.Combine(Path.GetDirectoryName(assetPath), "animation.json").Replace('\\', '/');
            if (!File.Exists(metadataPath)) return;
            SheetMetadata metadata = ReadMetadata(metadataPath);
            context.DependsOnSourceAsset(metadataPath);

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = metadata.pixels_per_unit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = Math.Max(32, Mathf.NextPowerOfTwo(metadata.sheet_size.Max()));
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            importer.SetTextureSettings(settings);

            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null) throw new InvalidDataException($"Sprite data provider missing: {assetPath}");
            provider.InitSpriteEditorDataProvider();
            string assetGuid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(assetGuid)) assetGuid = assetPath;
            var rects = metadata.frames.Select(frame => new SpriteRect
            {
                name = frame.name,
                rect = new Rect(frame.rect_unity_bottom_left.x, frame.rect_unity_bottom_left.y,
                                frame.rect_unity_bottom_left.width, frame.rect_unity_bottom_left.height),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(metadata.pivot_normalized_bottom_left[0], metadata.pivot_normalized_bottom_left[1]),
                spriteID = new GUID(Hash128.Compute(assetGuid + ":" + frame.name).ToString())
            }).ToArray();
            RegisterLedgeFeet(assetPath, rects);
            provider.SetSpriteRects(rects);
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameProvider == null) throw new InvalidDataException("Sprite name/file ID provider missing");
            nameProvider.SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
        }

        private static void RegisterLedgeFeet(string path, SpriteRect[] rects)
        {
            string group = Path.GetFileName(Path.GetDirectoryName(path));
            bool mario = path.Contains("/MarioSSF2/") && new[] { "lh", "lc", "lr", "ledgeatk" }.Contains(group);
            bool link = path.Contains("/LinkMoves/") && new[] { "hang", "hangclimb", "hangroll", "hangattack" }.Contains(group);
            if (!mario && !link) return;
            // Native sheets already contain root translation. Register each pose's feet so
            // the motor owns the climb path instead of adding that motion a second time.
            var image = new Texture2D(2, 2);
            try
            {
                image.LoadImage(File.ReadAllBytes(path));
                foreach (var frame in rects)
                {
                    Rect r = frame.rect;
                    int bottom = -1, minX = (int)r.width, maxX = -1;
                    for (int y = 0; y < (int)r.height && bottom < 0; y++)
                        for (int x = 0; x < (int)r.width; x++)
                            if (image.GetPixel((int)r.x + x, (int)r.y + y).a > .1f) { bottom = y; break; }
                    if (bottom < 0) continue;
                    for (int y = bottom; y < Mathf.Min(bottom + 4, r.height); y++)
                        for (int x = 0; x < (int)r.width; x++)
                            if (image.GetPixel((int)r.x + x, (int)r.y + y).a > .1f) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); }
                    frame.pivot = new Vector2((minX + maxX + 1f) / (2 * r.width), bottom / r.height);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(image); }
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!IsManagedSheet(assetPath)) return;
            string path = Path.Combine(Path.GetDirectoryName(assetPath), "animation.json");
            if (!File.Exists(path)) return;
            SheetMetadata metadata = ReadMetadata(path);
            if (texture.width != metadata.sheet_size[0] || texture.height != metadata.sheet_size[1])
                throw new InvalidDataException($"Sheet dimensions differ from metadata (check platform overrides): {assetPath}");
        }

        private static bool IsManagedPath(string path) => ManagedRoots.Any(root => path.StartsWith(root, StringComparison.Ordinal));

        private static bool IsManagedSheet(string path) =>
            IsManagedPath(path) &&
            Path.GetFileName(path) == "sheet.png";

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            // Reimport the paired PNG when metadata changes, even when pixel data does not.
            foreach (string path in imported)
            {
                if (!IsManagedPath(path) ||
                    Path.GetFileName(path) != "animation.json") continue;
                string sheet = Path.Combine(Path.GetDirectoryName(path), "sheet.png").Replace('\\', '/');
                if (File.Exists(sheet)) AssetDatabase.ImportAsset(sheet, ImportAssetOptions.ForceUpdate);
            }
        }

        private static SheetMetadata ReadMetadata(string path)
        {
            var data = JsonUtility.FromJson<SheetMetadata>(File.ReadAllText(path));
            bool ValidNumber(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
            if (data == null || data.schema_version != 1 || data.image != "sheet.png" ||
                data.sheet_size == null || data.sheet_size.Length != 2 ||
                data.sheet_size.Any(n => n <= 0 || n > 8192) ||
                !ValidNumber(data.fps) || data.fps <= 0 ||
                !ValidNumber(data.pixels_per_unit) || data.pixels_per_unit <= 0 ||
                data.pivot_normalized_bottom_left == null || data.pivot_normalized_bottom_left.Length != 2 ||
                data.pivot_normalized_bottom_left.Any(n => !ValidNumber(n) || n < 0 || n > 1) ||
                data.frames == null || data.frames.Length == 0)
                throw new InvalidDataException($"Invalid sprite metadata: {path}");
            var names = new HashSet<string>();
            foreach (FrameMetadata frame in data.frames)
            {
                PixelRect rect = frame?.rect_unity_bottom_left;
                if (frame == null || string.IsNullOrEmpty(frame.name) || !names.Add(frame.name) ||
                    rect == null || rect.x < 0 || rect.y < 0 || rect.width <= 0 || rect.height <= 0 ||
                    (long)rect.x + rect.width > data.sheet_size[0] || (long)rect.y + rect.height > data.sheet_size[1])
                    throw new InvalidDataException($"Invalid sprite frame in {path}");
            }
            return data;
        }

        [MenuItem("SmashPixel/Sprites/Reimport Prototype and Generated Sheets")]
        public static void ReimportGeneratedSheets()
        {
            foreach (string root in ManagedRoots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (string sheet in Directory.GetFiles(root, "sheet.png", SearchOption.AllDirectories))
                    AssetDatabase.ImportAsset(sheet.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            }
        }

        [Serializable]
        private sealed class SheetMetadata
        {
            public int schema_version;
            public string image;
            public int[] sheet_size;
            public float fps;
            public float pixels_per_unit;
            public float[] pivot_normalized_bottom_left;
            public FrameMetadata[] frames;
        }

        [Serializable]
        private sealed class FrameMetadata
        {
            public string name;
            public PixelRect rect_unity_bottom_left;
        }

        [Serializable]
        private sealed class PixelRect
        {
            public int x, y, width, height;
        }
    }
}
#endif
