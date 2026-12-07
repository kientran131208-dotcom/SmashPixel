using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Policies;

namespace SmashPixel.Editor
{
    public static class BattleMenuBuilder
    {
        public const string ScenePath = "Assets/Scenes/MainMenu.unity";
        [MenuItem("SmashPixel/Play Main Menu")]
        public static void Play()
        {
            Open();
            EditorApplication.delayCall += () =>
            {
                EditorApplication.isPlaying = true;
                EditorApplication.ExecuteMenuItem("Window/General/Game");
            };
        }
        [MenuItem("SmashPixel/Prototype/Open Main Menu")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }
        public static void Build()
        {
            RecoveryArenaBuilder.RepairCameraReference("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity");
            var scene = EditorSceneManager.OpenScene("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity");
            foreach (var agent in UnityEngine.Object.FindObjectsByType<SmashPixelAgent>(FindObjectsSortMode.None))
            {
                var obj = agent.gameObject;
                if (obj.TryGetComponent<FighterDecisionRequester>(out var custom)) UnityEngine.Object.DestroyImmediate(custom);
                if (obj.TryGetComponent<DecisionRequester>(out var legacy)) UnityEngine.Object.DestroyImmediate(legacy);
                UnityEngine.Object.DestroyImmediate(agent);
                if (obj.TryGetComponent<BehaviorParameters>(out var behavior)) UnityEngine.Object.DestroyImmediate(behavior);
            }
            RecoveryArenaBuilder.Apply();
            var match = UnityEngine.Object.FindFirstObjectByType<RoundController>();
            var menu = match.gameObject.AddComponent<BattleMenu>();
            const string portraits = "Assets/Art/Generated/HealthCounter/";
            menu.Configure(AssetDatabase.LoadAssetAtPath<Texture2D>(portraits + "MarioPortrait.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(portraits + "LinkPortrait.png"));
            const string references = "Assets/Art/Generated/MenuReferences/";
            foreach (string file in new[] { "TitleScreen.png", "CharacterSelect.png", "UltimateLogoHD.png" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(references + file);
                importer.textureType = TextureImporterType.Default;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            menu.ConfigureSharpLogo(AssetDatabase.LoadAssetAtPath<Texture2D>(references + "UltimateLogoHD.png"));
            menu.ConfigureReferences(AssetDatabase.LoadAssetAtPath<Texture2D>(references + "TitleScreen.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(references + "CharacterSelect.png"));
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("SMASHPIXEL_MENU_READY");
        }
        public static void BuildBatch()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
