using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Bakes an ASCII level draft into the open scene: painted tilemaps (LevelLoader) plus linked
    /// prefab instances for every entity and deco piece, the background group, a PlayerStart and a
    /// CameraBounds. Level content only: no camera, no Brownie, no HUD or EventSystem; those are made
    /// by LevelBootstrap on Play, which then reads what is in the scene.
    ///
    /// Milestone 3b part 1 uses it for the test room only: SceneGenerator rebuilds TestRoom.unity
    /// from testroom.txt on every Build All (a dev scene nobody edits by hand). The real scenes
    /// (Outdoor, CastleHall, BossRoom) are baked once, zone by zone, in part 2 and never overwritten.
    /// </summary>
    public static class LevelBaker
    {
        public const string TestRoomLevel = "testroom";
        const string TestRoomTheme = "meadow";
        const string TestRoomDifficulty = "meadow";
        const string TestRoomBackground = "BG_Meadow";

        const float Aspect = 16f / 9f; // the game is played at 1280x720

        /// <summary>Bakes the test room into the active scene (which should be empty apart from the bootstrap).</summary>
        public static void BakeTestRoom()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>("Assets/Resources/AssetCatalog.asset");
            if (catalog == null)
            {
                Debug.LogWarning("LevelBaker: no asset catalog yet; the test room is left empty. Run Build All again.");
                return;
            }

            // Read the data files fresh, so edits to campfires.json and signs.json show up.
            CampfireDirectory.ClearCache();
            SignDirectory.ClearCache();

            LevelLoader.Result level = LevelLoader.Build(TestRoomLevel, TestRoomTheme, catalog);
            if (level == null) return;
            if (!LevelRuntime.RebuildGroundCollider(level.solid))
                Debug.LogWarning("LevelBaker: the test room's ground collider came out empty; Brownie would fall through it.");

            var placer = new Placer(catalog);
            Transform entities = Child(level.root.transform, "Entities");
            Transform deco = Child(level.root.transform, "Deco");

            PlaceEntities(placer, level, TestRoomLevel, TestRoomDifficulty, entities);
            foreach (LevelLoader.Deco piece in level.decos)
                placer.Place("Deco_" + piece.name, piece.position, deco);
            PlacePlayerStart(level);
            PlaceCameraBounds(level);

            // The background is placed for where the camera will start on Play, so the editor shows it
            // behind the start area. (No camera is saved: the bootstrap makes it.)
            Vector2 cameraPosition = CameraFollow.ClampToBounds(level.playerStart + CameraFollow.DefaultOffset,
                                                                level.bounds, GameCamera.OrthographicSize, Aspect);
            PlaceBackground(placer, TestRoomBackground, level, cameraPosition);

            Debug.Log("LevelBaker: test room baked (" + level.bounds.width + " x " + level.bounds.height + " tiles, " +
                      placer.Placed + " prefab instances" + (placer.Missing > 0 ? ", " + placer.Missing + " missing prefab(s)" : "") + ").");
        }

        /// <summary>Campfires (named left to right from campfires.json), signs (reading order, signs.json), enemies, pickups, dummies.</summary>
        static void PlaceEntities(Placer placer, LevelLoader.Result level, string levelName, string difficulty, Transform parent)
        {
            List<LevelLoader.Spawn> fires = level.spawns.Where(s => s.symbol == 'C')
                .OrderBy(s => s.x).ThenByDescending(s => s.y).ToList();
            for (int i = 0; i < fires.Count; i++)
            {
                GameObject go = placer.Place("Campfire", FeetOf(fires[i]), parent);
                if (go == null) continue;
                CampfireInfo info = CampfireDirectory.Get(levelName, i);
                SetFields(go.GetComponent<Campfire>(), ("campfireId", info.id), ("displayName", info.name));
            }

            int signIndex = 0;
            foreach (LevelLoader.Spawn spawn in level.spawns)
            {
                switch (spawn.symbol)
                {
                    case 'S':
                        GameObject sign = placer.Place("Sign", FeetOf(spawn), parent);
                        SignInfo text = SignDirectory.Get(levelName, signIndex++);
                        if (sign != null) SetFields(sign.GetComponent<TutorialSign>(), ("signId", text.id), ("text", text.text));
                        break;
                    case 'a':
                        PlaceEnemy(placer, "SoldierAnt", FeetOf(spawn), difficulty, parent);
                        break;
                    case 'b':
                        // Bees hover around the middle of their tile.
                        PlaceEnemy(placer, "MercenaryBee", FeetOf(spawn) + new Vector2(0f, 0.3f), difficulty, parent);
                        break;
                    case 't':
                        PlaceEnemy(placer, "BitterBeetle", FeetOf(spawn), difficulty, parent);
                        break;
                    case 'd':
                        placer.Place("TrainingDummy", FeetOf(spawn), parent);
                        break;
                    case 'z':
                        placer.Place("SpikyDummy", FeetOf(spawn), parent);
                        break;
                    case '$':
                        placer.Place("Pickup_Crumb", TileCenter(spawn), parent);
                        break;
                    case '*':
                        placer.Place("Pickup_GoldenCherry", TileCenter(spawn), parent);
                        break;
                    case 'm':
                        placer.Place("Pickup_Medicine", TileCenter(spawn), parent);
                        break;
                }
            }
        }

        static void PlaceEnemy(Placer placer, string prefabName, Vector2 feet, string difficulty, Transform parent)
        {
            GameObject go = placer.Place(prefabName, feet, parent);
            if (go != null) SetFields(go.GetComponent<EnemyBase>(), ("difficultyKey", difficulty));
        }

        /// <summary>
        /// A PlayerStart at 'P', with Brownie's first idle frame as an editor-only picture so the start
        /// shows in the scene; PlayerStart deletes the picture when Play starts.
        /// </summary>
        static void PlacePlayerStart(LevelLoader.Result level)
        {
            if (!level.foundStart) return;
            var go = new GameObject("PlayerStart");
            go.transform.SetParent(level.root.transform, false);
            go.transform.position = level.playerStart;
            go.AddComponent<PlayerStart>();

            Sprite idle = AssetDatabase.LoadAllAssetsAtPath(ArtCatalog.SpritesRoot + "/Brownie/brownie_idle.png")
                .OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
            if (idle == null) return;
            var picture = new GameObject("Brownie (editor only)") { tag = "EditorOnly" };
            picture.transform.SetParent(go.transform, false);
            var renderer = picture.AddComponent<SpriteRenderer>();
            renderer.sprite = idle;
            renderer.sortingOrder = SortOrder.Characters;
        }

        /// <summary>The camera stays inside the painted level.</summary>
        static void PlaceCameraBounds(LevelLoader.Result level)
        {
            var go = new GameObject("CameraBounds");
            go.transform.SetParent(level.root.transform, false);
            go.AddComponent<CameraBounds>().Bounds = level.bounds;
        }

        /// <summary>
        /// The background group, anchored at the lowest camera position (BACKGROUNDS.md) and placed for
        /// the starting camera, so the editor shows it as Play starts.
        /// </summary>
        static void PlaceBackground(Placer placer, string prefabName, LevelLoader.Result level, Vector2 cameraPosition)
        {
            GameObject go = placer.Place(prefabName, Vector2.zero, level.root.transform);
            if (go == null) return;

            var anchor = new Vector2(level.bounds.center.x, level.bounds.yMin + GameCamera.OrthographicSize);
            foreach (ParallaxLayer layer in go.GetComponentsInChildren<ParallaxLayer>(true))
            {
                var so = new SerializedObject(layer);
                so.FindProperty("anchor").vector2Value = anchor;
                so.ApplyModifiedPropertiesWithoutUndo();
                layer.PlaceFor(cameraPosition);
                PrefabUtility.RecordPrefabInstancePropertyModifications(layer.transform);
            }
        }

        /// <summary>Sets string fields on a component of a prefab instance, as instance overrides.</summary>
        static void SetFields(Component component, params (string name, string value)[] fields)
        {
            if (component == null) return;
            var so = new SerializedObject(component);
            foreach (var (name, value) in fields)
            {
                SerializedProperty property = so.FindProperty(name);
                if (property != null) property.stringValue = value;
                else Debug.LogWarning("LevelBaker: " + component.GetType().Name + " has no field '" + name + "'.");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Vector2 TileCenter(LevelLoader.Spawn spawn) => new Vector2(spawn.x + 0.5f, spawn.y + 0.5f);

        static Vector2 FeetOf(LevelLoader.Spawn spawn) => new Vector2(spawn.x + 0.5f, spawn.y);

        /// <summary>Places linked prefab instances found by name in the asset catalog.</summary>
        class Placer
        {
            readonly AssetCatalog catalog;
            readonly HashSet<string> warned = new HashSet<string>();

            public int Placed { get; private set; }
            public int Missing { get; private set; }

            public Placer(AssetCatalog catalog)
            {
                this.catalog = catalog;
            }

            public GameObject Place(string prefabName, Vector2 position, Transform parent)
            {
                GameObject prefab = catalog.FindPrefab(prefabName);
                if (prefab == null)
                {
                    Missing++;
                    if (warned.Add(prefabName))
                        Debug.LogWarning("LevelBaker: no prefab '" + prefabName + "' in the catalog (run Build All again).");
                    return null;
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.position = new Vector3(position.x, position.y, 0f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                Placed++;
                return go;
            }
        }
    }
}
