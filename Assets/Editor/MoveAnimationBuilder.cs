using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class MoveAnimationBuilder
    {
        private const string Root = "Assets/Art/Generated/MoveAnimations";

        [MenuItem("SmashPixel/Sprites/Build Move Animations")]
        public static void Build()
        {
            BuildFighter("Mario", new[] { 0, 30, 31, 32, 33, 34, 35, 36, 0 },
                new[] { 1, 37, 38, 39, 40, 41, 2 }, new[] { 0, 14, 15, 16, 17, 0 },
                new[] { 2, 1, 3, 1, 2 });
            BuildFighter("Link", new[] { 0, 17, 18, 19, 20, 21, 0 },
                new[] { 25, 25, 25, 26, 25, 26, 25, 26, 26 }, new[] { 0, 11, 12, 13, 0 },
                new[] { 26, 25, 17, 18, 19, 26 });

            LinkSpinPreview.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("Generated ten move animation clips.");
        }

        private static void BuildFighter(string fighter, int[] strong, int[] aerial,
            int[] special, int[] recovery)
        {
            string folder = Root + "/" + fighter;
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var poses = AssetDatabase.LoadAllAssetsAtPath(
                $"Assets/Art/Generated/ScratchFighters/{fighter}/catalog/sheet.png")
                .OfType<Sprite>().OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
            var projectile = AssetDatabase.LoadAllAssetsAtPath($"{Root}/{fighter}Projectile/sheet.png")
                .OfType<Sprite>().OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
            if (projectile.Length != 4) throw new InvalidDataException($"Missing {fighter} projectile frames");
            Write(folder, "Strong", 12, false, strong.Select(i => poses[i]).ToArray());
            Write(folder, "Aerial", 16, false, aerial.Select(i => poses[i]).ToArray());
            if (fighter == "Link")
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "/Aerial.anim");
                clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", null);
                clip.SetCurve("", typeof(Transform), "m_LocalPosition.y", new AnimationCurve(
                    new Keyframe(0, 0), new Keyframe(0.15f, 0.35f),
                    new Keyframe(0.3f, 0.55f), new Keyframe(0.48f, 0.35f), new Keyframe(0.5625f, 0)));
                clip.SetCurve("", typeof(Transform), "m_LocalScale.x", null);
                var spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var spriteKeys = AnimationUtility.GetObjectReferenceCurve(clip, spriteBinding);
                AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, null);
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("Body", typeof(SpriteRenderer), "m_Sprite"), spriteKeys);
                clip.SetCurve("Body", typeof(Transform), "localEulerAnglesRaw.y", null);
                var width = new AnimationCurve();
                var facing = new AnimationCurve();
                width.AddKey(new Keyframe(0, 1));
                facing.AddKey(new Keyframe(0, 0));
                for (int i = 0; i <= 8; i++)
                {
                    float time = 0.125f + i * 0.0390625f;
                    width.AddKey(new Keyframe(time, i % 2 == 0 ? 1 : 0.65f));
                    int index = facing.AddKey(new Keyframe(time, i % 4 >= 2 ? 1 : 0));
                    AnimationUtility.SetKeyLeftTangentMode(facing, index, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyRightTangentMode(facing, index, AnimationUtility.TangentMode.Constant);
                }
                width.AddKey(new Keyframe(0.5625f, 1));
                facing.AddKey(new Keyframe(0.5625f, 0));
                clip.SetCurve("Body", typeof(Transform), "m_LocalScale.x", width);
                clip.SetCurve("Body", typeof(SpriteRenderer), "m_FlipX", facing);
                EditorUtility.SetDirty(clip);
            }
            Write(folder, "Special", 14, false, special.Select(i => poses[i]).ToArray());
            Write(folder, "Recovery", 16, false, recovery.Select(i => poses[i]).ToArray());
            Write(folder, "Projectile", 16, true, projectile);
        }

        private static void Write(string folder, string name, int fps, bool loop, Sprite[] frames)
        {
            string path = $"{folder}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = fps;
            var keys = frames.Select((sprite, index) =>
                new ObjectReferenceKeyframe { time = (float)index / fps, value = sprite }).ToList();
            keys.Add(new ObjectReferenceKeyframe { time = (float)frames.Length / fps, value = loop ? frames[0] : frames[frames.Length - 1] });
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            var saved = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (saved.Length != frames.Length + 1 || saved.Any(key => key.value == null))
                throw new InvalidDataException($"Invalid sprite curve in {path}");
        }
    }
}
