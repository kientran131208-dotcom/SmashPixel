using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class DrawnAerialBuilder
    {
        public static void Build()
        {
            const string folder = "Assets/Art/Generated/LinkAerialDrawn";
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(folder + "/sheet.png");
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.SaveAndReimport();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(folder + "/sheet.png")
                .OfType<Sprite>().OrderBy(s => s.name).ToArray();
            var layout = JsonUtility.FromJson<LinkCostumeAerial.Layout>(File.ReadAllText(folder + "/animation.json"));
            if (!sprites.Select(s => s.name).SequenceEqual(layout.frames.Select(f => f.name)) ||
                layout.frames.Any(f => f.duration_seconds <= 0))
                throw new InvalidDataException("Costume aerial frames or timings do not match the sheet");
            var clip = new AnimationClip { name = "DrawSpinSheathe", frameRate = layout.fps };
            var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
            float time = 0;
            for (int i = 0; i < sprites.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = time, value = sprites[i] };
                time += layout.frames[i].duration_seconds;
            }
            keys[sprites.Length] = new ObjectReferenceKeyframe { time = time, value = sprites[sprites.Length - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            const string clipPath = folder + "/DrawSpinSheathe.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (existing == null) AssetDatabase.CreateAsset(clip, clipPath);
            else { EditorUtility.CopySerialized(clip, existing); Object.DestroyImmediate(clip); clip = existing; }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "/Preview.controller");
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(folder + "/Preview.controller", clip);
            var root = new GameObject("Link Draw Spin Sheathe", typeof(SpriteRenderer), typeof(Animator));
            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PixelSprite.mat");
            renderer.sprite = sprites[0];
            root.GetComponent<Animator>().runtimeAnimatorController = controller;
            PrefabUtility.SaveAsPrefabAsset(root, folder + "/DrawSpinSheathe.prefab");
            var cameraObject = new GameObject("Preview Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            float worldHeight = sprites[0].rect.height / sprites[0].pixelsPerUnit;
            camera.orthographicSize = worldHeight / 2;
            camera.transform.position = new Vector3(0, (sprites[0].rect.height / 2f - sprites[0].pivot.y) / sprites[0].pixelsPerUnit, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(26, 32, 48, 255);
            camera.cullingMask = 1 << 30;
            root.layer = 30;
            var target = new RenderTexture(384, 384, 24);
            camera.targetTexture = target;
            var previous = RenderTexture.active;
            Directory.CreateDirectory("Artifacts/MovePreviews/Link/DrawnFrames");
            for (int i = 0; i < sprites.Length; i++)
            {
                clip.SampleAnimation(root, keys[i].time + layout.frames[i].duration_seconds * .5f);
                if (renderer.sprite != sprites[i]) throw new InvalidDataException($"Unexpected sprite at pose {i}");
                var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target };
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                var image = new Texture2D(384, 384, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 384, 384), 0, 0);
                image.Apply();
                File.WriteAllBytes($"Artifacts/MovePreviews/Link/DrawnFrames/{i:00}.png", image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraObject);
            AssetDatabase.SaveAssets();
            Debug.Log($"COSTUME_AERIAL_READY: {sprites.Length} frames from the original costume, duration {time:F2}s");
        }
    }
}
