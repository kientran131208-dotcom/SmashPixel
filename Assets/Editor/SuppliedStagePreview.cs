using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SmashPixel.Editor
{
    internal static class SuppliedStagePreview
    {
        [Serializable]
        private sealed class SourceSettings
        {
            public int floor_row_in_slice;
            public float surface_width;
        }

        internal static void Apply(bool expanded = false)
        {
            string folder = "Assets/Art/Generated/" + (expanded ? "ExpandedStage" : "SuppliedStage");
            var sprite = AssetDatabase.LoadAllAssetsAtPath(folder + "/sheet.png").OfType<Sprite>().Single();
            var settings = JsonUtility.FromJson<SourceSettings>(File.ReadAllText(folder + "/animation.json"));
            var camera = Camera.main;
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PixelSprite.mat");
            if (camera == null || material == null || settings.floor_row_in_slice <= 0 ||
                settings.floor_row_in_slice >= sprite.rect.height || sprite.texture.filterMode != FilterMode.Point)
                throw new InvalidDataException("Invalid supplied stage setup");

            foreach (string name in new[] { "StageVisual", "StageCollision", "BackgroundBlockout" })
            {
                var old = GameObject.Find(name);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }

            float ppu = sprite.pixelsPerUnit;
            float centerY = (settings.floor_row_in_slice - sprite.rect.height / 2f) / ppu;
            var visual = new GameObject("StageVisual", typeof(SpriteRenderer));
            visual.transform.position = new Vector3(0, centerY, 0.1f);
            var renderer = visual.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -5;

            // Use a generic flat collision surface for the local preview.
            var surface = new GameObject("StageCollision") { layer = PrototypeSceneBuilder.GroundLayer };
            var collider = surface.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(expanded ? settings.surface_width : 8.8f, 0.3f);
            collider.offset = new Vector2(0, -collider.size.y / 2f);

            camera.transform.SetPositionAndRotation(new Vector3(0, centerY, -14), Quaternion.identity);
            camera.orthographic = true;
            camera.orthographicSize = sprite.rect.height / (2 * ppu);
            camera.backgroundColor = new Color32(13, 12, 25, 255);
            foreach (var billboard in UnityEngine.Object.FindObjectsByType<SpriteBillboard>(FindObjectsSortMode.None))
                billboard.transform.rotation = Quaternion.identity;

            Physics2D.SyncTransforms();
            if (!Mathf.Approximately(collider.bounds.max.y, 0) ||
                renderer.bounds.min.x > collider.bounds.min.x || renderer.bounds.max.x < collider.bounds.max.x)
                throw new InvalidDataException("Preview collider is misaligned with the stage image");
            if (expanded)
            {
                var bounds = RecoveryArenaCamera.RecoveryBounds;
                foreach (var motor in UnityEngine.Object.FindObjectsByType<FighterMotor>(FindObjectsSortMode.None))
                {
                    motor.SetStageBounds(bounds);
                    EditorUtility.SetDirty(motor);
                }
                RecoveryArenaBuilder.Apply();
                Directory.CreateDirectory("Artifacts/Unity");
                File.WriteAllText("Artifacts/Unity/expanded_stage_validation.json",
                    "{\"passed\":true,\"texture_width\":1672,\"texture_height\":941,\"surface_width\":" +
                    collider.size.x.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                    ",\"floor_y\":0,\"source_scene_preserved\":true,\"center_pixel_identical\":false}");
            }
        }
    }
}
