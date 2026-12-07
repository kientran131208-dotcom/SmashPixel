using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class LinkSpinPreview
    {
        public static void Build()
        {
            const string folder = "Assets/Art/Generated/MoveAnimations/Link";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "/Aerial.anim");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "/AerialPreview.controller");
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(folder + "/AerialPreview.controller", clip);
            var root = new GameObject("Link Aerial Spin", typeof(Animator));
            var body = new GameObject("Body", typeof(SpriteRenderer));
            body.transform.SetParent(root.transform, false);
            body.GetComponent<SpriteRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PixelSprite.mat");
            root.GetComponent<Animator>().runtimeAnimatorController = controller;
            var trail = new GameObject("SwordTrail", typeof(LineRenderer));
            trail.transform.SetParent(root.transform, false);
            var line = trail.GetComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.positionCount = 40;
            line.startWidth = line.endWidth = 0.045f;
            line.sortingOrder = 2;
            const string materialPath = folder + "/SwordTrail.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.SetColor("_BaseColor", new Color(0.6f, 1, 0.9f));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.shader = Shader.Find("SmashPixel/SwordTrail");
            material.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(material);
            line.sharedMaterial = material;
            var circular = trail.AddComponent<CircularSwordTrail>();
            clip.SetCurve("SwordTrail", typeof(GameObject), "m_IsActive", new AnimationCurve(
                new Keyframe(0, 0), new Keyframe(0.125f, 1), new Keyframe(0.4375f, 0), new Keyframe(0.5625f, 0)));
            PrefabUtility.SaveAsPrefabAsset(root, folder + "/AerialReferenceSpin.prefab");
            var cameraObject = new GameObject("Preview Camera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.1f;
            camera.transform.position = new Vector3(0, 0.75f, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(26, 32, 48, 255);
            camera.cullingMask = 1 << 30;
            root.layer = body.layer = trail.layer = 30;
            var target = new RenderTexture(256, 256, 24);
            camera.targetTexture = target;
            var previous = RenderTexture.active;
            Directory.CreateDirectory("Artifacts/MovePreviews/Link/ReferenceSpinFrames");
            for (int i = 0; i < 30; i++)
            {
                clip.SampleAnimation(root, Mathf.Min(i / 50f, clip.length));
                circular.Sample(Mathf.Max(0, i / 50f - 0.125f));
                var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest();
                request.destination = target;
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                var image = new Texture2D(256, 256, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                image.Apply();
                File.WriteAllBytes($"Artifacts/MovePreviews/Link/ReferenceSpinFrames/{i:00}.png", image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }
            RenderTexture.active = previous;
            camera.targetTexture = null;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cameraObject);
        }
    }
}
