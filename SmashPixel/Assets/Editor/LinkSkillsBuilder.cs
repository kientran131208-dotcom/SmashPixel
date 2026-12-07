using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class LinkSkillsBuilder
    {
        public const string LibraryPath = "Assets/Art/Generated/LinkMoves/LinkSkills.asset";
        [Serializable] private sealed class Records { public Record[] clips; }
        [Serializable] private sealed class Record { public string id; public float[] crop; }
        public static LinkSkillLibrary BuildLibrary()
        {
            // Repair generated library references when a validation checkout imports new script metadata.
            if (File.Exists(LibraryPath))
            {
                string guid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Combat/LinkSkillLibrary.cs");
                string text = File.ReadAllText(LibraryPath);
                text = Regex.Replace(text, @"m_Script: \{fileID: 11500000, guid: [a-f0-9]+, type: 3\}",
                    "m_Script: {fileID: 11500000, guid: " + guid + ", type: 3}");
                File.WriteAllText(LibraryPath, text);
                AssetDatabase.ImportAsset(LibraryPath, ImportAssetOptions.ForceSynchronousImport);
            }
            var library = AssetDatabase.LoadAssetAtPath<LinkSkillLibrary>(LibraryPath);
            if (library == null) { library = ScriptableObject.CreateInstance<LinkSkillLibrary>(); AssetDatabase.CreateAsset(library, LibraryPath); }
            var records = JsonUtility.FromJson<Records>(File.ReadAllText("Assets/Art/Generated/LinkMoves/moves.json"));
            library.clips = records.clips.Select(r => new LinkSkillLibrary.Clip { id = r.id,
                crop = new Rect(r.crop[0], r.crop[1], r.crop[2], r.crop[3]),
                frames = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Generated/LinkMoves/" + r.id + "/sheet.png")
                    .OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray() }).ToArray();
            var jab = library.Find("jab");
            var split = new[] {
                new LinkSkillLibrary.Clip { id = "jab1", frames = jab.frames.Take(9).ToArray(), crop = jab.crop },
                new LinkSkillLibrary.Clip { id = "jab2", frames = jab.frames.Skip(9).Take(9).ToArray(), crop = jab.crop },
                new LinkSkillLibrary.Clip { id = "jab3", frames = jab.frames.Skip(18).Take(8).ToArray(), crop = jab.crop }
            };
            var grab = library.Find("grab");
            var zair = library.Find("zair");
            var hooks = new[] {
                new LinkSkillLibrary.Clip { id = "grabcast", frames = grab.frames.Take(20).ToArray(), crop = grab.crop },
                new LinkSkillLibrary.Clip { id = "grabpull", frames = grab.frames.Skip(9).Take(11).ToArray(), crop = grab.crop },
                new LinkSkillLibrary.Clip { id = "grabhold", frames = new[] { grab.frames[25] }, crop = grab.crop },
                new LinkSkillLibrary.Clip { id = "zaircast", frames = zair.frames.Take(19).ToArray(), crop = zair.crop }
            };
            var airThrow = library.Find("bombairthrow");
            var bombs = new[] {
                new LinkSkillLibrary.Clip { id = "bombairdraw", frames = airThrow.frames.Take(2).ToArray(), crop = airThrow.crop },
                new LinkSkillLibrary.Clip { id = "bombairhold", frames = new[] { airThrow.frames[1] }, crop = airThrow.crop }
            };
            library.clips = library.clips.Concat(split).Concat(hooks).Concat(bombs).ToArray();
            if (library.jabs == null || library.jabs.Length != 3) library.jabs = LinkSkillLibrary.DefaultJabs();
            if (library.linkerHit.baseHitstun <= 0) library.linkerHit = new HitReaction(new Vector2(.85f, 0), Vector2.zero, .23f);
            if (library.lightHit.baseHitstun <= 0) library.lightHit = new HitReaction(new Vector2(2, 1), new Vector2(.015f, .015f), .23f, .0006f);
            if (library.launcherHit.baseHitstun <= 0) library.launcherHit = new HitReaction(new Vector2(.6f, 4.4f), new Vector2(.006f, .025f), .25f, .0008f);
            if (library.smashHit.baseHitstun <= 0) library.smashHit = new HitReaction(new Vector2(5, 3.3f), new Vector2(.035f, .028f), .28f, .0008f);
            if (library.clips.Any(c => c.frames.Length == 0)) throw new InvalidDataException("Missing Link skill frames");
            EditorUtility.SetDirty(library); AssetDatabase.SaveAssets(); return library;
        }
        [MenuItem("SmashPixel/Sprites/Build Full Link Moveset")]
        public static void BuildScenes()
        {
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var library = BuildLibrary();
                var scene = EditorSceneManager.OpenScene("Assets/Art/Generated/ScratchFighters/ExpandedStagePreview.unity");
                var link = UnityEngine.Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None).Single(f => f.CharacterIndex == 1);
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(link.gameObject);
                SSF2LinkModel.Apply(link.gameObject);
                link.ConfigureLinkSkills(library);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
                BattleMenuBuilder.Build();
                Debug.Log("SMASHPIXEL_FULL_LINK_MOVESET_READY");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1); else throw;
            }
        }
    }
}
