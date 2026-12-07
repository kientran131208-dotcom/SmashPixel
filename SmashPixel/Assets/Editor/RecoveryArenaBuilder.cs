using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace SmashPixel.Editor
{
    public static class RecoveryArenaBuilder
    {
        public static void RepairCameraReference(string path)
        {
            string guid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Visuals/RecoveryArenaCamera.cs");
            string text = File.ReadAllText(path);
            string repaired = Regex.Replace(text, @"m_Script: \{fileID: 11500000, guid: [a-f0-9]+, type: 3\}\n  m_Name: \n  m_EditorClassIdentifier: SmashPixel.Runtime::SmashPixel.RecoveryArenaCamera",
                "m_Script: {fileID: 11500000, guid: " + guid + ", type: 3}\n  m_Name: \n  m_EditorClassIdentifier: SmashPixel.Runtime::SmashPixel.RecoveryArenaCamera");
            if (repaired == text) return;
            File.WriteAllText(path, repaired); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        private static Sprite ImportScenery(string name)
        {
            string path = "Assets/Art/Generated/RecoveryScenery/" + name + ".png";
            if (!File.Exists(path)) return null;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 112; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 4096;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteAlignment = 9; settings.spritePivot = new Vector2(.5f, .5f);
            importer.SetTextureSettings(settings); importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        public static void Apply()
        {
            var camera = Camera.main; var floor = GameObject.Find("StageCollision")?.GetComponent<Collider2D>();
            if (camera == null || floor == null) throw new InvalidOperationException("Recovery arena needs a camera and floor.");
            foreach (var motor in UnityEngine.Object.FindObjectsByType<FighterMotor>(FindObjectsSortMode.None))
            { motor.SetStageBounds(RecoveryArenaCamera.RecoveryBounds); EditorUtility.SetDirty(motor); }
            if (!camera.TryGetComponent<RecoveryArenaCamera>(out var framing)) framing = camera.gameObject.AddComponent<RecoveryArenaCamera>();
            var sky = ImportScenery("StormBackdrop"); var island = ImportScenery("StageIsland");
            SpriteRenderer background = null;
            if (sky != null && island != null)
            {
                var stageArt = GameObject.Find("StageVisual").GetComponent<SpriteRenderer>();
                stageArt.sprite = island; EditorUtility.SetDirty(stageArt);
                var obj = GameObject.Find("ArenaScenery") ?? new GameObject("ArenaScenery", typeof(SpriteRenderer));
                background = obj.GetComponent<SpriteRenderer>(); background.sprite = sky;
                background.sharedMaterial = stageArt.sharedMaterial; background.sortingOrder = -50;
                EditorUtility.SetDirty(background);
            }
            framing.Configure(floor, background); camera.orthographicSize = RecoveryArenaCamera.MinimumSize;
            camera.transform.position = new Vector3(0, .6f, camera.transform.position.z);
            framing.SnapToFighters();
            EditorUtility.SetDirty(camera); EditorUtility.SetDirty(framing); EditorUtility.SetDirty(camera.transform);
        }
        [MenuItem("SmashPixel/Prototype/Expand Recovery Arena")]
        public static void BuildScenes()
        {
            try
            {
                RepairCameraReference("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity");
                var scene = EditorSceneManager.OpenScene("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity");
                Apply(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                Directory.CreateDirectory("Artifacts/Unity");
                float aspect = Camera.main.aspect; Camera.main.aspect = 16f / 9f;
                Camera.main.GetComponent<RecoveryArenaCamera>().SnapToFighters();
                PhaseValidation.Capture(Camera.main, "Artifacts/Unity/RecoverySceneryPreview.png");
                Camera.main.aspect = aspect;
                BattleMenuBuilder.Build(); Debug.Log("SMASHPIXEL_RECOVERY_ARENA_READY");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
        }
    }
}
