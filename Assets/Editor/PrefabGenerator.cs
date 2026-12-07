using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Builds the entity prefabs in Assets/Prefabs from the real art (Docs/Art/) and the placeholder
    /// character animators. Drag them into scenes; the ASCII test room spawns the same prefabs.
    /// <list type="bullet">
    /// <item>Entities/Campfire, Entities/Sign</item>
    /// <item>Level/PlayerStart, Level/CameraBounds, Level/Zone, Level/Pit</item>
    /// <item>Pickups/Pickup_Crumb, Pickup_GoldenCherry, Pickup_Medicine</item>
    /// <item>Enemies/SoldierAnt, MercenaryBee, BitterBeetle</item>
    /// <item>Dev/TrainingDummy, Dev/SpikyDummy (test room only)</item>
    /// <item>Deco/Deco_meadow_* (all 14 Meadow deco pieces)</item>
    /// <item>Backgrounds/BG_Meadow, BG_Cave, BG_Approach, BG_Hall, BG_Boss (parallax groups)</item>
    /// </list>
    /// Re-running replaces each prefab's contents at the same path (same GUID), so instances already
    /// placed in scenes stay linked to it.
    /// </summary>
    public static class PrefabGenerator
    {
        public const string PrefabsRoot = "Assets/Prefabs";

        static int built;
        static int skipped;

        public static void Run()
        {
            built = 0;
            skipped = 0;

            BuildCampfire();
            BuildSign();
            BuildPlayerStart();
            BuildCameraBounds();
            BuildZone();
            BuildPit();
            BuildPickup(PickupKind.Crumb, "Pickup_Crumb", new[] { "item_crumb_a", "item_crumb_b", "item_crumb_c" }, 0.22f, null);
            BuildPickup(PickupKind.GoldenCherry, "Pickup_GoldenCherry", new[] { "item_golden_cherry" }, 0.3f, new Color32(0xF7, 0xCF, 0x3A, 140));
            BuildPickup(PickupKind.Medicine, "Pickup_Medicine", new[] { "item_medicine" }, 0.3f, new Color32(0xF0, 0x7F, 0xA8, 140));
            // HP (spec §7) and crumbs dropped (spec §8 balance).
            BuildEnemy(EnemyKind.SoldierAnt, "SoldierAnt", "ant_walk", 2, 3);
            BuildEnemy(EnemyKind.MercenaryBee, "MercenaryBee", "bee_fly", 2, 4);
            BuildEnemy(EnemyKind.BitterBeetle, "BitterBeetle", "beetle_idle", 3, 5);
            BuildDummy("TrainingDummy", false, new Color(0.8f, 0.65f, 0.4f));
            BuildDummy("SpikyDummy", true, new Color(0.85f, 0.25f, 0.3f));
            foreach (DecoSpec deco in ArtSpecs.MeadowDeco) BuildDeco(deco);
            foreach (var group in ArtSpecs.BackgroundGroups) BuildBackground(group.name, group.startVisible, group.layers);

            AssetDatabase.SaveAssets();
            Debug.Log("PrefabGenerator: " + built + " prefab(s) up to date in " + PrefabsRoot +
                      (skipped > 0 ? ", " + skipped + " skipped (art missing, see the warnings)." : "."));
        }

        // --- Entities ---

        static void BuildCampfire()
        {
            Sprite unlit = LoadSprite(ArtSpecs.ObjectsFolder + "/obj_campfire_unlit.png");
            Sprite[] ignite = LoadFrames(ArtSpecs.ObjectsFolder + "/obj_campfire_ignite.png");
            Sprite[] lit = LoadFrames(ArtSpecs.ObjectsFolder + "/obj_campfire_lit.png");
            Sprite glowSprite = LoadSprite(ArtSpecs.ObjectsFolder + "/obj_campfire_glow.png");
            Sprite promptSprite = LoadSprite(ArtSpecs.ObjectsFolder + "/ui_prompt_e.png");
            if (unlit == null || ignite.Length == 0 || lit.Length == 0)
            {
                Skip("Campfire", "obj_campfire_unlit / _ignite / _lit");
                return;
            }

            var root = new GameObject("Campfire");
            var fire = root.AddComponent<Campfire>();

            // The candle stands on the cell bottom and sinks 1/32 tile into the frosting.
            SpriteRenderer visual = AddSprite(root.transform, "Visual", unlit, SortOrder.Props, new Vector2(0f, -LevelLoader.GroundSink));
            var player = visual.gameObject.AddComponent<SpriteStripPlayer>();

            SpriteRenderer glow = AddSprite(visual.transform, "Glow", glowSprite, SortOrder.CampfireGlow, new Vector2(0f, 2.03f));
            glow.enabled = false;

            // World-space "E": 0.25 tile above the candle's top (2.5 tiles tall).
            SpriteRenderer prompt = AddSprite(root.transform, "Prompt", promptSprite, SortOrder.Prompts, new Vector2(0f, 2.75f));
            prompt.enabled = false;

            var so = new SerializedObject(fire);
            so.FindProperty("visual").objectReferenceValue = player;
            so.FindProperty("glow").objectReferenceValue = glow;
            so.FindProperty("prompt").objectReferenceValue = prompt;
            so.FindProperty("unlitSprite").objectReferenceValue = unlit;
            SetArray(so.FindProperty("igniteFrames"), ignite);
            SetArray(so.FindProperty("litFrames"), lit);
            so.ApplyModifiedPropertiesWithoutUndo();

            Save(root, "Entities");
        }

        static void BuildSign()
        {
            Sprite board = LoadSprite(ArtSpecs.ObjectsFolder + "/obj_sign.png");
            if (board == null)
            {
                Skip("Sign", "obj_sign");
                return;
            }

            var root = new GameObject("Sign");
            root.AddComponent<TutorialSign>();
            AddSprite(root.transform, "Visual", board, SortOrder.Props, new Vector2(0f, -LevelLoader.GroundSink));
            Save(root, "Entities");
        }

        // --- Level markers ---

        /// <summary>
        /// Where Brownie starts, with his first idle frame as an editor-only picture so the start shows
        /// in the scene; PlayerStart deletes the picture when Play starts.
        /// </summary>
        static void BuildPlayerStart()
        {
            var root = new GameObject("PlayerStart");
            root.AddComponent<PlayerStart>();

            Sprite idle = AssetDatabase.LoadAllAssetsAtPath(ArtCatalog.SpritesRoot + "/Brownie/brownie_idle.png")
                .OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
            if (idle != null)
            {
                SpriteRenderer picture = AddSprite(root.transform, "Brownie (editor only)", idle, SortOrder.Characters, Vector2.zero);
                picture.gameObject.tag = "EditorOnly";
            }
            Save(root, "Level");
        }

        static void BuildCameraBounds()
        {
            var root = new GameObject("CameraBounds");
            root.AddComponent<CameraBounds>();
            Save(root, "Level");
        }

        static void BuildZone()
        {
            var root = new GameObject("Zone");
            root.AddComponent<ZoneTrigger>();
            Save(root, "Level");
        }

        static void BuildPit()
        {
            var root = new GameObject("Pit");
            var pit = root.AddComponent<Pit>();
            pit.Bounds = new Rect(-1.5f, -0.75f, 3f, 1.5f);
            Save(root, "Level");
        }

        static void BuildPickup(PickupKind kind, string prefabName, string[] spriteFiles, float radius, Color32? glowColor)
        {
            Sprite[] sprites = spriteFiles.Select(f => LoadSprite(ArtSpecs.ItemsFolder + "/" + f + ".png")).Where(s => s != null).ToArray();
            if (sprites.Length == 0)
            {
                Skip(prefabName, string.Join(", ", spriteFiles));
                return;
            }

            var root = new GameObject(prefabName);
            int layer = LayerMask.NameToLayer(Layers.PickupName);
            if (layer >= 0) root.layer = layer;

            var circle = root.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = radius;
            var pickup = root.AddComponent<Pickup>();

            SpriteRenderer visual = AddSprite(root.transform, "Visual", sprites[0], SortOrder.Pickup, Vector2.zero);
            var bob = visual.gameObject.AddComponent<PickupBob>();
            if (glowColor.HasValue)
            {
                var bobSo = new SerializedObject(bob);
                bobSo.FindProperty("glowSprite").objectReferenceValue = LoadSprite(ArtSpecs.ItemsFolder + "/fx_pickup_glow.png");
                bobSo.FindProperty("glowColor").colorValue = glowColor.Value;
                bobSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var so = new SerializedObject(pickup);
            so.FindProperty("kind").enumValueIndex = (int)kind;
            so.FindProperty("visual").objectReferenceValue = visual;
            SetArray(so.FindProperty("variants"), sprites.Length > 1 ? sprites : new Sprite[0]);
            so.ApplyModifiedPropertiesWithoutUndo();

            Save(root, "Pickups");
        }

        static void BuildEnemy(EnemyKind kind, string prefabName, string previewStrip, int health, int crumbs)
        {
            string setId = EnemyFactory.SpriteSetId(kind);
            string controllerPath = AssetDatabase.FindAssets(setId + " t:AnimatorController", new[] { ArtCatalog.AnimationsRoot })
                .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
                .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == setId);
            var controller = controllerPath != null ? AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath) : null;
            if (controller == null)
            {
                Skip(prefabName, setId + ".controller (run the Animators step)");
                return;
            }

            GameObject root = EnemyFactory.Build(kind, controller);
            root.name = prefabName;
            root.SetActive(true);

            var stats = new SerializedObject(root.GetComponent<EnemyBase>());
            stats.FindProperty("maxHealth").intValue = health;
            stats.FindProperty("crumbDrop").intValue = crumbs;
            stats.ApplyModifiedPropertiesWithoutUndo();

            // Show the first frame in the Scene view (the animator takes over in Play mode).
            string folder = ArtCatalog.FindSet(setId)?.folder;
            Sprite[] preview = folder != null ? LoadFrames(ArtCatalog.SpritesRoot + "/" + folder + "/" + previewStrip + ".png") : new Sprite[0];
            if (preview.Length > 0) root.GetComponent<SpriteRenderer>().sprite = preview[0];

            Save(root, "Enemies");
        }

        /// <summary>Test-room dummies: a tinted box (1 x 1 tile collider, scaled down a little).</summary>
        static void BuildDummy(string prefabName, bool spiky, Color color)
        {
            var root = new GameObject(prefabName);
            int layer = LayerMask.NameToLayer(Layers.EnemyName);
            if (layer >= 0) root.layer = layer;
            root.transform.localScale = new Vector3(0.75f, 0.9f, 1f);

            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = DevBoxSprite();
            renderer.color = color;
            renderer.sortingOrder = SortOrder.Characters;

            var collider = root.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(1f, 1f);
            collider.offset = new Vector2(0f, 0.5f);

            var dummy = root.AddComponent<TrainingDummy>();
            var so = new SerializedObject(dummy);
            so.FindProperty("spiky").boolValue = spiky;
            so.ApplyModifiedPropertiesWithoutUndo();

            Save(root, "Dev");
        }

        /// <summary>A plain white 1 x 1 tile square (Assets/Art/Dev/dev_box.png, bottom pivot), made once.</summary>
        static Sprite DevBoxSprite()
        {
            const string folder = ArtSpecs.ArtRoot + "/Dev";
            const string path = folder + "/dev_box.png";
            if (!System.IO.File.Exists(EditorUtil.FullPath(path)))
            {
                EditorUtil.EnsureFolder(folder);
                var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
                var pixels = new Color32[16 * 16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                texture.SetPixels32(pixels);
                texture.Apply();
                System.IO.File.WriteAllBytes(EditorUtil.FullPath(path), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || !Mathf.Approximately(importer.spritePixelsPerUnit, 16f)))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void BuildDeco(DecoSpec spec)
        {
            Sprite sprite = LoadSprite(ArtSpecs.DecoFolder + "/" + spec.file + ".png");
            string prefabName = "Deco_" + spec.file.Substring("deco_".Length);
            if (sprite == null)
            {
                Skip(prefabName, spec.file);
                return;
            }

            // Visual only: no collider, Default layer. Pivot is the bottom centre (sway turns around it).
            var root = new GameObject(prefabName);
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = spec.sortingOrder;

            if (spec.swayDegrees > 0f)
            {
                var sway = root.AddComponent<DecoSway>();
                var so = new SerializedObject(sway);
                so.FindProperty("degrees").floatValue = spec.swayDegrees;
                so.FindProperty("period").floatValue = spec.swayPeriod;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Save(root, "Deco");
        }

        static void BuildBackground(string prefabName, bool startVisible, LayerSpec[] layers)
        {
            var root = new GameObject(prefabName);
            var group = root.AddComponent<ParallaxGroup>();
            group.startVisible = startVisible;

            int added = 0;
            foreach (LayerSpec spec in layers)
            {
                Sprite sprite = LoadSprite(ArtSpecs.BackgroundsFolder + "/" + spec.file + ".png");
                if (sprite == null)
                {
                    Debug.LogWarning("PrefabGenerator: background " + spec.file + ".png is missing; " + prefabName + " is built without it.");
                    continue;
                }

                var child = new GameObject(spec.file);
                child.transform.SetParent(root.transform, false);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = spec.order;

                var layer = child.AddComponent<ParallaxLayer>();
                layer.speed = spec.speed;
                layer.wrapX = spec.wrapX;
                layer.wrapY = spec.wrapY;
                layer.extendBottom = spec.extendBottom;
                layer.screenOffset = spec.screenOffset;
                added++;
            }

            if (added == 0)
            {
                Object.DestroyImmediate(root);
                Skip(prefabName, "its background files");
                return;
            }
            Save(root, "Backgrounds");
        }

        // --- Helpers ---

        static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, int order, Vector2 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        /// <summary>The sprite of a single-sprite image (or the first slice of a sheet).</summary>
        static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            Sprite[] frames = LoadFrames(path);
            return frames.Length > 0 ? frames[0] : null;
        }

        /// <summary>The slices &lt;file&gt;_0, _1, ... of a sheet, in order.</summary>
        static Sprite[] LoadFrames(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(s => FrameIndex(s.name))
                .ToArray();
        }

        static int FrameIndex(string spriteName)
        {
            int underscore = spriteName.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out int index) ? index : 0;
        }

        static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static void Save(GameObject root, string folder)
        {
            string folderPath = PrefabsRoot + "/" + folder;
            EditorUtil.EnsureFolder(folderPath);
            PrefabUtility.SaveAsPrefabAsset(root, folderPath + "/" + root.name + ".prefab");
            Object.DestroyImmediate(root);
            built++;
        }

        static void Skip(string prefabName, string what)
        {
            Debug.LogWarning("PrefabGenerator: " + prefabName + " skipped, missing " + what + " (run the sprite import step).");
            skipped++;
        }
    }
}
