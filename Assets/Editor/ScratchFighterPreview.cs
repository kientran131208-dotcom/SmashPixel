using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SmashPixel.Editor
{
    public static class ScratchFighterPreview
    {
        private const string ArtRoot = "Assets/Art/Generated/ScratchFighters";
        private const string ScenePath = ArtRoot + "/ScratchFighterPreview.unity";

        [MenuItem("SmashPixel/Prototype/Open Scratch Fighter Preview")]
        public static void Open() => OpenScene(ScenePath);

        [MenuItem("SmashPixel/Prototype/Open Cascade Pixel Stage")]
        public static void OpenCascade() => OpenScene(ArtRoot + "/CascadePixelPreview.unity", "cascade");

        [MenuItem("SmashPixel/Prototype/Open Ember Foundry")]
        public static void OpenFoundry() => OpenScene(ArtRoot + "/EmberFoundryPreview.unity", "ember_foundry");

        [MenuItem("SmashPixel/Prototype/Open Supplied Stage")]
        public static void OpenSuppliedStage() => OpenScene(ArtRoot + "/SuppliedStagePreview.unity", "supplied");

        [MenuItem("SmashPixel/Prototype/Open Expanded Stage")]
        public static void OpenExpandedStage() => OpenScene(ArtRoot + "/ExpandedStagePreview.unity", "expanded");

        private static void OpenScene(string path, string stage = null)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before updating the Scratch fighter preview.");
                return;
            }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            bool success = false;
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Sprite[] mario = Load("Mario", "ready", 8, 128);
                Sprite[] link = Load("Link", "ready", 1, 128);
                Sprite[] marioCatalog = Load("Mario", "catalog", 59, 192);
                Sprite[] linkCatalog = Load("Link", "catalog", 27, 192);
                Sprite marioStanding = Find(marioCatalog, "000_MarioStanding");
                if (!File.Exists(path))
                {
                    var source = EditorSceneManager.OpenScene(PrototypeSceneBuilder.ScenePath);
                    if (!EditorSceneManager.SaveScene(source, path, saveAsCopy: true))
                        throw new IOException("Could not create Scratch preview scene");
                }
                var scene = EditorSceneManager.OpenScene(path);
                Apply("striker", mario, marioStanding, false);
                Apply("sentinel", Array.Empty<Sprite>(), link[0], true);
                if (stage != null)
                {
                    ConfigureMovement("striker", marioStanding, marioCatalog, "MarioRunning",
                                      "001_MarioJump1", "002_MarioJump2");
                    ConfigureMovement("sentinel", link[0], linkCatalog, "Link_Walk",
                                      "025_Link_Jump1_Test", "026_Link_Jump2_Test");
                    ConfigureCombat("striker", 0, marioCatalog.Skip(13).Take(6).ToArray(), Find(marioCatalog, "046_MarioHit1"));
                    ConfigureCombat("sentinel", 1, linkCatalog.Skip(11).Take(6).ToArray(), Find(linkCatalog, "022_Link_Hit1"));
                    if (stage == "supplied" || stage == "expanded")
                        SuppliedStagePreview.Apply(stage == "expanded");
                    else CascadePixelStage.Apply(stage);
                }
                ConfigureHud();
                var match = GameObject.Find("MatchState");
                if (!match.TryGetComponent<RoundController>(out _)) match.AddComponent<RoundController>();
                ConfigurePresentation(match, marioStanding, SSF2LinkModel.Standing);
                if (stage == "expanded")
                {
                    var bot = GameObject.Find("FighterRoot_sentinel");
                    var human = GameObject.Find("FighterRoot_striker").GetComponent<FighterCombat>();
                    if (!bot.TryGetComponent<FighterAgentControl>(out var agent)) agent = bot.AddComponent<FighterAgentControl>();
                    if (!bot.TryGetComponent<UtilityFighterAI>(out var brain)) brain = bot.AddComponent<UtilityFighterAI>();
                    brain.Configure(human, GameObject.Find("StageCollision").GetComponent<Collider2D>());
                    brain.enabled = false;
                    if (!match.TryGetComponent<AIMatchModes>(out var modes)) modes = match.AddComponent<AIMatchModes>();
                    modes.Configure(bot.GetComponent<FighterCombat>(), brain, agent, bot.GetComponent<KeyboardFighterInput>());
                    RLTrainingBuilder.ConfigureInference(bot, human, GameObject.Find("StageCollision").GetComponent<Collider2D>(),
                        match.GetComponent<RoundController>(), modes);
                    EditorUtility.SetDirty(brain);
                    EditorUtility.SetDirty(modes);
                }
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save Scratch fighter visuals");
                Directory.CreateDirectory("Artifacts/Unity");
                File.WriteAllText("Artifacts/Unity/scratch_fighters_validation.json",
                    "{\"passed\":true,\"mario_costumes\":59,\"link_costumes\":27,\"mario_greeting_frames\":8,\"mario_greeting_loops\":false,\"link_stance_frames\":1}");
                Debug.Log("SMASHPIXEL_SCRATCH_FIGHTERS_READY");
                if (stage != null)
                {
                    string preview = Path.GetFileNameWithoutExtension(path);
                    PhaseValidation.Capture(Camera.main, "Artifacts/Unity/" + preview + ".png");
                    Debug.Log($"SMASHPIXEL_PIXEL_STAGE_READY: {stage}");
                }
                success = true;
                if (File.Exists("Artifacts/Unity/preview_error.txt")) File.Delete("Artifacts/Unity/preview_error.txt");
            }
            catch (Exception error)
            {
                Directory.CreateDirectory("Artifacts/Unity");
                File.WriteAllText("Artifacts/Unity/preview_error.txt", error.ToString());
                Debug.LogException(error);
                throw;
            }
            finally
            {
                if (Application.isBatchMode)
                    EditorApplication.Exit(success ? 0 : 1);
            }
        }

        private static Sprite[] Load(string character, string group, int count, int size)
        {
            string path = $"{ArtRoot}/{character}/{group}/sheet.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.filterMode != FilterMode.Point || importer.mipmapEnabled ||
                importer.spritePixelsPerUnit != 48 || importer.textureCompression != TextureImporterCompression.Uncompressed)
                throw new InvalidDataException($"Missing or invalid sprite import settings: {path}");
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
            if (sprites.Length != count || sprites.Any(sprite =>
                sprite.rect.size != new Vector2(size, size) ||
                sprite.pivot != new Vector2(size / 2f, size / 8f)))
                throw new InvalidDataException($"Incorrect costume count or pivot: {path}");
            return sprites;
        }

        private static void Apply(string fighter, Sprite[] greeting, Sprite standing, bool flip)
        {
            var root = GameObject.Find("FighterRoot_" + fighter);
            if (root == null || !root.TryGetComponent(out Rigidbody2D _))
                throw new InvalidDataException($"Missing Physics2D fighter: {fighter}");
            var idle = root.GetComponentInChildren<SpriteIdlePlayer>();
            var renderer = idle.GetComponent<SpriteRenderer>();
            idle.ConfigureEntrance(greeting, standing, 10);
            if (greeting.Length > 0 && renderer.sprite != greeting[0])
                throw new InvalidDataException("Greeting did not start on frame one");
            idle.Advance(0.81f);
            if (renderer.sprite != standing)
                throw new InvalidDataException("Fighter did not settle into the standing pose");
            idle.Advance(2f);
            if (renderer.sprite != standing)
                throw new InvalidDataException("Greeting replayed while standing");
            idle.ConfigureEntrance(greeting, standing, 10);
            renderer.flipX = flip;
            EditorUtility.SetDirty(idle);
            EditorUtility.SetDirty(renderer);
        }

        private static void ConfigurePresentation(GameObject match, Sprite mario, Sprite link)
        {
            const string root = "Assets/Art/Generated/MatchEffects/";
            const string source = root + "ko/source.png";
            var deathImporter = (TextureImporter)AssetImporter.GetAtPath(source);
            deathImporter.textureType = TextureImporterType.Sprite;
            deathImporter.textureShape = TextureImporterShape.Texture2D;
            deathImporter.spriteImportMode = SpriteImportMode.Single;
            deathImporter.spritePixelsPerUnit = 200;
            deathImporter.npotScale = TextureImporterNPOTScale.None;
            deathImporter.mipmapEnabled = false;
            deathImporter.alphaIsTransparency = true;
            deathImporter.filterMode = FilterMode.Point;
            deathImporter.textureCompression = TextureImporterCompression.Uncompressed;
            deathImporter.SaveAndReimport();
            var death = AssetDatabase.LoadAssetAtPath<Sprite>(source);
            var shader = Shader.Find("SmashPixel/KoCutout");
            if (shader == null || ShaderUtil.ShaderHasError(shader))
                throw new InvalidDataException("KO shader is unavailable or invalid");
            const string path = "Assets/Materials/KoCutout.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            foreach (string image in new[] { "p1_results.png", "p2_results.png" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(root + image);
                importer.textureType = TextureImporterType.Default;
                importer.textureShape = TextureImporterShape.Texture2D;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            if (!match.TryGetComponent<MatchPresentation>(out var presentation))
                presentation = match.AddComponent<MatchPresentation>();
            presentation.Configure(death, material,
                AssetDatabase.LoadAssetAtPath<Texture2D>(root + "p1_results.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(root + "p2_results.png"), mario, link);
            if (!presentation.Ready) throw new InvalidDataException("Missing match effects assets: " +
                "death=" + (death != null) + ", material=" + (material != null) + ", mario=" + (mario != null) +
                ", link=" + (link != null) + ", p1=" + (AssetDatabase.LoadAssetAtPath<Texture2D>(root + "p1_results.png") != null) +
                ", p2=" + (AssetDatabase.LoadAssetAtPath<Texture2D>(root + "p2_results.png") != null) +
                ", subassets=" + string.Join(",", AssetDatabase.LoadAllAssetsAtPath(source).Select(a => a.GetType().Name)));
            EditorUtility.SetDirty(presentation);
        }

        private static void ConfigureHud()
        {
            var old = GameObject.Find("CombatHUD");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            const string folder = "Assets/Art/Generated/HealthCounter/";
            foreach (string image in Directory.GetFiles(folder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(image);
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var textures = Enumerable.Range(0, 16).Select(i =>
                AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "costume_" + i + ".png")).ToArray();
            if (textures.Any(t => t == null)) throw new InvalidDataException("Missing health counter costume");
            new GameObject("CombatHUD").AddComponent<CombatHud>().Configure(textures,
                AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "MarioPortrait.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "LinkPortrait.png"));
        }

        private static void ConfigureCombat(string fighter, int player, Sprite[] frames, Sprite hurt)
        {
            var root = GameObject.Find("FighterRoot_" + fighter);
            if (!root.TryGetComponent<FighterCombat>(out var combat)) combat = root.AddComponent<FighterCombat>();
            combat.Configure(player, frames, hurt);
            string character = player == 0 ? "Mario" : "Link";
            Sprite[] MoveFrames(string move)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    $"Assets/Art/Generated/MoveAnimations/{character}/{move}.anim");
                var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                return keys.Take(keys.Length - 1).Select(k => (Sprite)k.value).ToArray();
            }
            combat.ConfigureMoves(MoveFrames("Strong"), player == 0 ? MoveFrames("Aerial") : null);
            combat.ConfigureSpecial(MoveFrames("Special"), MoveFrames("Projectile"));
            combat.ConfigureRecovery(MoveFrames("Recovery"));
            if (!root.TryGetComponent<FighterDefense>(out var defense))
                defense = root.AddComponent<FighterDefense>();
            const string ringPath = "Assets/Materials/DefenseRing.mat";
            var ringMaterial = AssetDatabase.LoadAssetAtPath<Material>(ringPath);
            if (ringMaterial == null)
            {
                ringMaterial = new Material(Shader.Find("SmashPixel/SwordTrail"));
                AssetDatabase.CreateAsset(ringMaterial, ringPath);
            }
            var catalog = AssetDatabase.LoadAllAssetsAtPath(
                $"Assets/Art/Generated/ScratchFighters/{character}/catalog/sheet.png")
                .OfType<Sprite>().OrderBy(s => s.name).ToArray();
            var block = catalog[player == 0 ? 49 : 24];
            var readable = new Texture2D(2, 2);
            ImageConversion.LoadImage(readable, System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(block)));
            Rect pixels = block.rect;
            int left = (int)pixels.width, bottom = (int)pixels.height, right = 0, top = 0;
            for (int y = 0; y < pixels.height; y++)
                for (int x = 0; x < pixels.width; x++)
                    if (readable.GetPixel((int)pixels.x + x, (int)pixels.y + y).a > .05f)
                    {
                        left = Mathf.Min(left, x); bottom = Mathf.Min(bottom, y);
                        right = Mathf.Max(right, x + 1); top = Mathf.Max(top, y + 1);
                    }
            UnityEngine.Object.DestroyImmediate(readable);
            var bounds = Rect.MinMaxRect((left - block.pivot.x) / block.pixelsPerUnit,
                (bottom - block.pivot.y) / block.pixelsPerUnit,
                (right - block.pivot.x) / block.pixelsPerUnit,
                (top - block.pivot.y) / block.pixelsPerUnit);
            defense.Configure(block, ringMaterial, bounds);
            EditorUtility.SetDirty(defense);
            if (player == 1) SSF2LinkModel.Apply(root);
            else if (File.Exists(SSF2MarioModel.LibraryPath)) SSF2MarioModel.Apply(root);
            EditorUtility.SetDirty(combat);
        }

        private static Sprite Find(Sprite[] sprites, string name) =>
            sprites.Single(sprite => sprite.name == name);

        private static void ConfigureMovement(string fighter, Sprite standing, Sprite[] catalog,
                                              string runPrefix, string rising, string falling)
        {
            var root = GameObject.Find("FighterRoot_" + fighter);
            var motor = root.GetComponent<FighterMotor>();
            motor.SetStageBounds(Rect.MinMaxRect(-5.7f, -3.25f, 5.7f, 6));
            var visual = root.GetComponentInChildren<SpriteIdlePlayer>().gameObject;
            if (!visual.TryGetComponent(out FighterLocomotionSprites motion))
                motion = visual.AddComponent<FighterLocomotionSprites>();
            Sprite[] run = catalog.Where(sprite => sprite.name.Substring(4)
                .StartsWith(runPrefix, StringComparison.Ordinal)).ToArray();
            if (run.Length == 0)
                throw new InvalidDataException("Missing movement costumes for " + fighter);
            motion.Configure(motor, standing, run, Find(catalog, rising), Find(catalog, falling));
            EditorUtility.SetDirty(motion);
            EditorUtility.SetDirty(motor);
        }
    }
}
