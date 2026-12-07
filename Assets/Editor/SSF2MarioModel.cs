using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class SSF2MarioModel
    {
        public const string Folder = "Assets/Art/Generated/MarioSSF2/";
        public const string LibraryPath = Folder + "MarioSprites.asset";
        [Serializable] private sealed class Records { public Record[] clips; }
        [Serializable] private sealed class Record { public string id; public float[] crop; }
        public static LinkSkillLibrary BuildLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<LinkSkillLibrary>(LibraryPath);
            if (library == null) { library = ScriptableObject.CreateInstance<LinkSkillLibrary>(); AssetDatabase.CreateAsset(library, LibraryPath); }
            var records = JsonUtility.FromJson<Records>(File.ReadAllText(Folder + "moves.json"));
            library.clips = records.clips.Select(r => new LinkSkillLibrary.Clip {
                id = r.id, crop = new Rect(r.crop[0], r.crop[1], r.crop[2], r.crop[3]),
                frames = AssetDatabase.LoadAllAssetsAtPath(Folder + r.id + "/sheet.png").OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray()
            }).ToArray();
            var jab = library.Find("a");
            library.clips = library.clips.Concat(new[] {
                new LinkSkillLibrary.Clip { id = "jab1", crop = jab.crop, frames = jab.frames.Take(9).ToArray() },
                new LinkSkillLibrary.Clip { id = "jab2", crop = jab.crop, frames = jab.frames.Skip(9).Take(8).ToArray() },
                new LinkSkillLibrary.Clip { id = "jab3", crop = jab.crop, frames = jab.frames.Skip(17).Take(15).ToArray() },
                new LinkSkillLibrary.Clip { id = "landdrill", crop = library.Find("dair").crop, frames = library.Frames("dair").Skip(10).ToArray() }
            }).ToArray();
            if (library.clips.Any(c => c.frames.Length == 0)) throw new InvalidDataException("Missing Mario sprite frames");
            EditorUtility.SetDirty(library); AssetDatabase.SaveAssets(); return library;
        }
        public static void Apply(GameObject root)
        {
            var library = AssetDatabase.LoadAssetAtPath<LinkSkillLibrary>(LibraryPath) ?? BuildLibrary();
            var motor = root.GetComponent<FighterMotor>();
            var idle = root.GetComponentInChildren<SpriteIdlePlayer>();
            idle.ConfigureEntrance(library.Frames("en"), library.Frames("idle")[0], 30);
            root.GetComponentInChildren<FighterLocomotionSprites>().Configure(motor, library.Frames("idle")[0], library.Frames("r"), library.Frames("j")[2], library.Frames("f")[0]);
            var combat = root.GetComponent<FighterCombat>();
            combat.Configure(0, library.Frames("a").Take(9).ToArray(), library.Frames("h")[0]);
            combat.ConfigureMarioArt(library);
            combat.ConfigureMoves(library.Frames("sf"), library.Frames("an"));
            // The established fireball projectile retains its gameplay/effect; replace the casting poses.
            combat.ConfigureSpecialPoses(library.Frames("b"));
            combat.ConfigureRecovery(library.Frames("bu"));
            var guard = library.Find("grd");
            float ppu = guard.frames[0].pixelsPerUnit, cell = guard.frames[0].rect.width;
            root.GetComponent<FighterDefense>().Configure(guard.frames[0], AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DefenseRing.mat"),
                new Rect((guard.crop.x - cell / 2) / ppu, (guard.crop.y - cell / 8) / ppu, guard.crop.width / ppu, guard.crop.height / ppu));
            root.GetComponent<FighterDefense>().ConfigureNativeDodge(library.Frames("dr"), library.Frames("sd"), library.Frames("dz"));
            foreach (var component in root.GetComponentsInChildren<Component>()) if (component != null) EditorUtility.SetDirty(component);
        }
        [MenuItem("SmashPixel/Sprites/Build SSF2 Mario Model")]
        public static void BuildScenes()
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); BuildLibrary();
                const string stagePath = "Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity";
                string guid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Combat/MarioSkillController.cs");
                string text = File.ReadAllText(stagePath);
                text = Regex.Replace(text, @"m_Script: \{fileID: 11500000, guid: [a-f0-9]+, type: 3\}\n  m_Name: \n  m_EditorClassIdentifier: SmashPixel.Runtime::SmashPixel.MarioSkillController",
                    "m_Script: {fileID: 11500000, guid: " + guid + ", type: 3}\n  m_Name: \n  m_EditorClassIdentifier: SmashPixel.Runtime::SmashPixel.MarioSkillController");
                File.WriteAllText(stagePath, text); AssetDatabase.ImportAsset(stagePath, ImportAssetOptions.ForceSynchronousImport);
                var scene = EditorSceneManager.OpenScene(stagePath);
                var mario = UnityEngine.Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None).Single(f => f.CharacterIndex == 0);
                Apply(mario.gameObject);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                Directory.CreateDirectory("Artifacts/Unity");
                if (Camera.main != null) PhaseValidation.Capture(Camera.main, "Artifacts/Unity/MarioFullMovesetStage.png");
                BattleMenuBuilder.Build();
                Debug.Log("SMASHPIXEL_SSF2_MARIO_READY");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
        }
    }
}
