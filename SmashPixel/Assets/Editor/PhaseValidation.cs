using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SmashPixel.Editor
{
    public static class PhaseValidation
    {
        // Use -executeMethod SmashPixel.Editor.PhaseValidation.Run in a fresh Editor process.
        public static void Run()
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                PixelSpriteImporter.ReimportGeneratedSheets();
                foreach (string variant in new[] { "striker", "sentinel" })
                    foreach (int size in new[] { 96, 128, 192 }) ValidateSheet(variant, size);
                PrototypeSceneBuilder.CreateOrOpen();
                Require(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset, "Universal 3D URP asset");
                Require(UnityEngine.Object.FindObjectsByType<FighterMotor>(FindObjectsSortMode.None).Length == 2, "two Physics2D fighters");
                Require(UnityEngine.Object.FindObjectsByType<SpriteIdlePlayer>(FindObjectsSortMode.None).All(p => p.FrameCount == 4), "four-frame idle clips");
                Require(GameObject.Find("StageCollision").GetComponentsInChildren<BoxCollider2D>().Length == 4, "four independent stage colliders");
                Require(UnityEngine.Object.FindObjectsByType<PlatformEffector2D>(FindObjectsSortMode.None).Length == 3, "three one-way platforms");
                Require(UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length == 0, "no 3D physics colliders");
                Require(Camera.main != null && Camera.main.orthographic, "orthographic camera");
                Shader shader = Shader.Find("SmashPixel/PixelSprite");
                Require(shader != null && !ShaderUtil.ShaderHasError(shader), "sprite shader compiles");
                Directory.CreateDirectory("Artifacts/Unity");
                Capture(Camera.main, "Artifacts/Unity/HD2DPrototype.png");
                var report = new Report { editor = Application.unityVersion, validation_passed = true,
                    scene = PrototypeSceneBuilder.ScenePath, validated_sprite_sheets = 6, fighter_count = 2,
                    stage_platform_count = 4, one_way_platform_count = 3, production_art = false };
                File.WriteAllText("Artifacts/Unity/phase_validation.json", JsonUtility.ToJson(report, true));
                Debug.Log("SMASHPIXEL_PHASE_VALIDATION_PASSED");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        private static void ValidateSheet(string variant, int size)
        {
            string path = $"Assets/Art/Prototype/{variant}/{size}/sprites/sheet.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Require(importer != null && importer.filterMode == FilterMode.Point && !importer.mipmapEnabled,
                    "point filtering and no mipmaps: " + path);
            Require(importer.textureCompression == TextureImporterCompression.Uncompressed && importer.spritePixelsPerUnit == 64,
                    "uncompressed and fixed PPU: " + path);
            var frames = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            Require(frames.Length == 4, "four sliced sprites: " + path);
            foreach (Sprite sprite in frames)
                Require(sprite.rect.size == new Vector2(size, size) &&
                        sprite.pivot == new Vector2(size * 0.5f, size * 0.125f), "canvas and foot pivot: " + path);
        }

        internal static void Capture(Camera camera, string path)
        {
            var target = new RenderTexture(1280, 720, 24);
            var previous = RenderTexture.active;
            Texture2D image = null;
            try
            {
                target.Create();
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                if (image != null) UnityEngine.Object.DestroyImmediate(image);
            }
        }

        private static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidDataException("Phase validation failed: " + description);
        }

        [Serializable]
        private sealed class Report
        {
            public string editor, scene;
            public bool validation_passed, production_art;
            public int validated_sprite_sheets, fighter_count, stage_platform_count, one_way_platform_count;
        }
    }
}
