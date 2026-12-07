using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SmashPixel.Editor
{
    public static class PrototypeSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/HD2DPrototype.unity";
        public const int GroundLayer = 8;
        public const int FighterLayer = 9;
        public const int HitboxLayer = 10;
        public const int HurtboxLayer = 11;
        public const int VisualLayer = 12;

        [MenuItem("SmashPixel/Prototype/Create or Open HD-2D Scene")]
        public static void CreateOrOpen()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath)) { EditorSceneManager.OpenScene(ScenePath); return; }
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Config/PrototypeLayout.json");
            var layout = JsonUtility.FromJson<PrototypeLayout>(text.text);
            layout.Validate();
            Sprite[][] sequences = layout.spawns.Select(spawn => LoadFrames(spawn.id)).ToArray();
            ConfigureLayers();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory("Assets/Materials");
            var stone = Material("Stone", "Universal Render Pipeline/Lit", new Color(0.23f, 0.31f, 0.40f));
            var rim = Material("PlatformRim", "Universal Render Pipeline/Lit", new Color(0.27f, 0.68f, 0.68f));
            var spriteMaterial = Material("PixelSprite", "SmashPixel/PixelSprite", Color.white);
            var backgroundMaterial = Material("DistantRuins", "Universal Render Pipeline/Lit", new Color(0.44f, 0.62f, 0.69f));
            var visuals = new GameObject("StageVisual").transform;
            var collision = new GameObject("StageCollision").transform;
            foreach (PlatformSpec spec in layout.platforms)
            {
                Vector3 position = new Vector3(spec.x, spec.top - spec.height * 0.5f, 0);
                MeshBox(spec.id + "_Mesh", visuals, position,
                        new Vector3(spec.width, spec.height, spec.depth), stone);
                MeshBox(spec.id + "_Rim", visuals, new Vector3(spec.x, spec.top - 0.025f, 0),
                        new Vector3(spec.width, 0.05f, spec.depth), rim);
                var surface = new GameObject(spec.id + "_Collision") { layer = GroundLayer };
                surface.transform.SetParent(collision);
                surface.transform.position = position;
                var collider = surface.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(spec.width, spec.height);
                if (spec.one_way)
                {
                    var effector = surface.AddComponent<PlatformEffector2D>();
                    effector.useOneWay = true;
                    effector.useOneWayGrouping = true;
                    effector.surfaceArc = 170;
                    collider.usedByEffector = true;
                }
            }
            // Original geometric blockout only: these meshes are not the Battlefield asset.
            MeshBox("FloatingIslandCore", visuals, new Vector3(0, -0.9f, 0.2f), new Vector3(6, 1.0f, 1.6f), stone);
            var backdrop = new GameObject("BackgroundBlockout").transform;
            for (int i = 0; i < 5; i++)
            {
                float x = -8 + i * 4;
                MeshBox("DistantIsland_" + i, backdrop, new Vector3(x, 3.8f + (i % 2), 9 + i),
                        new Vector3(2.2f, 0.3f, 1.4f), backgroundMaterial);
                MeshBox("Ruin_" + i, backdrop, new Vector3(x, 4.4f + (i % 2), 9 + i),
                        new Vector3(0.4f, 1.2f, 0.5f), backgroundMaterial);
            }
            var cameraObject = new GameObject("CameraRig", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3.2f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.56f, 0.77f, 0.87f);
            camera.transform.position = new Vector3(0, 2.6f, -14);
            camera.transform.LookAt(new Vector3(0, 1.5f, 0));
            var light = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.transform.rotation = Quaternion.Euler(45, -35, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.75f);
            var tuning = AssetDatabase.LoadAssetAtPath<FighterTuning>("Assets/Config/PrototypeFighterTuning.asset");
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<FighterTuning>();
                AssetDatabase.CreateAsset(tuning, "Assets/Config/PrototypeFighterTuning.asset");
            }
            for (int i = 0; i < layout.spawns.Length; i++)
            {
                SpawnSpec spawn = layout.spawns[i];
                float height = spawn.id == "sentinel" ? 1.15f : 1.0f;
                var root = new GameObject("FighterRoot_" + spawn.id) { layer = FighterLayer };
                root.transform.position = new Vector3(spawn.x, spawn.y, -0.4f);
                var body = root.AddComponent<Rigidbody2D>();
                body.gravityScale = tuning.gravityScale;
                body.constraints = RigidbodyConstraints2D.FreezeRotation;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                var shape = root.AddComponent<CapsuleCollider2D>();
                shape.size = new Vector2(0.48f, height);
                shape.offset = new Vector2(0, height * 0.5f);
                var input = root.AddComponent<KeyboardFighterInput>();
                input.Configure(i);
                root.AddComponent<FighterMotor>().Configure(input, tuning, 1 << GroundLayer);
                var visual = new GameObject("FighterVisual", typeof(SpriteRenderer)) { layer = VisualLayer };
                visual.transform.SetParent(root.transform, false);
                visual.transform.rotation = camera.transform.rotation;
                var renderer = visual.GetComponent<SpriteRenderer>();
                renderer.sharedMaterial = spriteMaterial;
                renderer.sortingOrder = 10;
                visual.AddComponent<SpriteIdlePlayer>().Configure(sequences[i], 8);
                visual.AddComponent<SpriteBillboard>().Configure(camera);
            }
            new GameObject("MatchState").AddComponent<MatchState>();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save prototype scene");
            AssetDatabase.SaveAssets();
            Debug.Log("SmashPixel: HD-2D blockout created. P1 A/D + Space; P2 arrows + Up. No combat yet.");
        }

        private static Sprite[] LoadFrames(string variant)
        {
            string path = $"Assets/Art/Prototype/{variant}/128/sprites/sheet.png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
            if (sprites.Length != 4) throw new InvalidDataException($"Expected four imported idle sprites: {path}. Run the Blender pipeline first.");
            return sprites;
        }

        private static Material Material(string name, string shaderName, Color color)
        {
            string path = "Assets/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Missing shader: " + shaderName);
            material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void MeshBox(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = VisualLayer;
            box.transform.SetParent(parent);
            box.transform.position = position;
            box.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void ConfigureLayers()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
            var tags = new SerializedObject(asset);
            var layers = tags.FindProperty("layers");
            string[] names = { "Ground", "Fighter", "Hitbox", "Hurtbox", "StageVisual" };
            for (int i = 0; i < names.Length; i++)
            {
                string previous = layers.GetArrayElementAtIndex(i + GroundLayer).stringValue;
                if (!string.IsNullOrEmpty(previous) && previous != names[i])
                    throw new InvalidOperationException("Layer is already used: " + (i + GroundLayer));
            }
            for (int i = 0; i < names.Length; i++) layers.GetArrayElementAtIndex(i + GroundLayer).stringValue = names[i];
            tags.ApplyModifiedPropertiesWithoutUndo();
            for (int a = GroundLayer; a <= VisualLayer; a++)
                for (int b = a; b <= VisualLayer; b++)
                {
                    bool collide = (a == GroundLayer && b == FighterLayer) || (a == HitboxLayer && b == HurtboxLayer);
                    Physics2D.IgnoreLayerCollision(a, b, !collide);
                }
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset")[0]);
        }
    }
}
