using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class SSF2LinkModel
    {
        private const string Folder = "Assets/Art/Generated/LinkSSF2/";
        [Serializable] private sealed class Model { public float[] standing_crop, block_crop; }
        public static Sprite Standing => Frames("Idle")[0];
        private static Sprite[] Frames(string group) => AssetDatabase.LoadAllAssetsAtPath(Folder + "sheet.png")
            .OfType<Sprite>().Where(s => s.name.StartsWith(group + "_", StringComparison.Ordinal)).OrderBy(s => s.name).ToArray();
        public static void Apply(GameObject root)
        {
            var motor = root.GetComponent<FighterMotor>();
            var stand = Standing;
            var idle = root.GetComponentInChildren<SpriteIdlePlayer>();
            idle.ConfigureEntrance(Array.Empty<Sprite>(), stand, 10);
            var jumps = Frames("Jump");
            root.GetComponentInChildren<FighterLocomotionSprites>().Configure(motor, stand, Frames("Run"), jumps[2], jumps[6]);
            var combat = root.GetComponent<FighterCombat>();
            combat.Configure(1, Frames("Normal"), Frames("Hurt")[0]);
            combat.ConfigureMoves(Frames("Strong"), null);
            combat.ConfigureSpecial(Frames("Special"), Frames("Arrow"));
            combat.ConfigureRecovery(Frames("Recovery"));
            combat.ConfigureAerial(Frames("Kick"), Enumerable.Repeat(1f / 30, 27).ToArray());
            var info = JsonUtility.FromJson<Model>(File.ReadAllText(Folder + "model.json"));
            float ppu = stand.pixelsPerUnit;
            float[] b = info.block_crop;
            root.GetComponent<FighterDefense>().Configure(Frames("Block")[0],
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DefenseRing.mat"),
                new Rect((b[0] - 96) / ppu, (b[1] - 24) / ppu, b[2] / ppu, b[3] / ppu));
            var library = AssetDatabase.LoadAssetAtPath<LinkSkillLibrary>(LinkSkillsBuilder.LibraryPath);
            if (library != null)
            {
                root.GetComponent<FighterCombat>().ConfigureLinkSkills(library);
                idle.ConfigureEntrance(library.Frames("entry"), stand, 30);
                combat.Configure(1, library.Frames("jab1"), library.Frames("hurt")[0]);
                combat.ConfigureMoves(library.Frames("fsmash"), null);
                combat.ConfigureRecovery(library.Frames("spinair"));
            }
            EditorUtility.SetDirty(idle);
            EditorUtility.SetDirty(combat);
            EditorUtility.SetDirty(root.GetComponent<FighterDefense>());
            EditorUtility.SetDirty(root.GetComponentInChildren<FighterLocomotionSprites>());
        }
    }
}
