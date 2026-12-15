using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Bakes an ASCII level draft into the open scene: painted tilemaps (LevelLoader) plus linked
    /// prefab instances for every entity and deco piece, a zone and background per zone, a PlayerStart and a
    /// CameraBounds. Level content only: no camera, no Creampup, no HUD or EventSystem; those are made
    /// by LevelBootstrap on Play, which then reads what is in the scene.
    ///
    /// The test room is rebuilt whole from testroom.txt on every Build All (a dev scene nobody edits
    /// by hand). The real scenes are baked <b>one zone at a time</b> (<see cref="BakeZone"/>, from
    /// Tools > Cake Dog > Bake ASCII Level to Scene) and never touched by Build All.
    /// </summary>
    public static partial class LevelBaker
    {
        public const string TestRoomLevel = "testroom";
        const string TestRoomTheme = "meadow";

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
                Debug.LogWarning("LevelBaker: the test room's ground collider came out empty; Creampup would fall through it.");

            var placer = new Placer(catalog);
            Transform entities = Child(level.root.transform, "Entities");
            Transform deco = Child(level.root.transform, "Deco");

            PlaceEntities(placer, level, level.spawns, TestRoomLevel, null, entities);
            PlaceRopes(placer, level.ropes, TestRoomLevel, entities);
            foreach (LevelLoader.Deco piece in level.decos)
                placer.Place("Deco_" + piece.name, piece.position, deco);
            PlacePlayerStart(placer, level);
            PlaceCameraBounds(placer, level);

            // The background is placed for where the camera will start on Play, so the editor shows it
            // behind the start area. (No camera is saved: the bootstrap makes it.)
            Vector2 cameraPosition = CameraFollow.ClampToBounds(level.playerStart + CameraFollow.DefaultOffset,
                                                                level.bounds, GameCamera.OrthographicSize, Aspect);
            PlaceZones(placer, level, cameraPosition);

            Debug.Log("LevelBaker: test room baked (" + level.bounds.width + " x " + level.bounds.height + " tiles, " +
                      placer.Placed + " prefab instances" + (placer.Missing > 0 ? ", " + placer.Missing + " missing prefab(s)" : "") + ").");
        }

        /// <summary>
        /// Campfires (named left to right from campfires.json), signs (signs.json), enemies, pickups,
        /// dummies. With a <paramref name="zoneId"/>, names and texts come from that zone's entries and
        /// signs are counted left to right; without one, signs are counted in reading order.
        /// </summary>
        static void PlaceEntities(Placer placer, LevelLoader.Result level, List<LevelLoader.Spawn> spawns,
                                  string levelName, string zoneId, Transform parent)
        {
            List<LevelLoader.Spawn> fires = spawns.Where(s => s.symbol == 'C')
                .OrderBy(s => s.x).ThenByDescending(s => s.y).ToList();
            for (int i = 0; i < fires.Count; i++)
            {
                GameObject go = placer.Place("Campfire", FeetOf(fires[i]), parent);
                if (go == null) continue;
                CampfireInfo info = zoneId == null ? CampfireDirectory.Get(levelName, i)
                                                   : CampfireDirectory.GetForZone(levelName, zoneId, i);
                SetFields(go.GetComponent<Campfire>(), ("campfireId", info.id), ("displayName", info.name));
            }

            int signIndex = 0;
            IEnumerable<LevelLoader.Spawn> ordered = zoneId == null ? spawns : spawns.OrderBy(s => s.x).ThenByDescending(s => s.y);
            foreach (LevelLoader.Spawn spawn in ordered)
            {
                switch (spawn.symbol)
                {
                    case 'S':
                        GameObject sign = placer.Place("Sign", FeetOf(spawn), parent);
                        SignInfo text = zoneId == null ? SignDirectory.Get(levelName, signIndex++)
                                                       : SignDirectory.GetForZone(levelName, zoneId, signIndex++);
                        if (sign != null) SetFields(sign.GetComponent<TutorialSign>(), ("signId", text.id), ("text", text.text));
                        break;
                    case 'a':
                        placer.Place("SoldierSnail", FeetOf(spawn), parent);
                        break;
                    case 'b':
                        // Bees hover around the middle of their tile.
                        placer.Place("MercenaryBee", FeetOf(spawn) + new Vector2(0f, 0.3f), parent);
                        break;
                    case 't':
                        placer.Place("BitterBeetle", FeetOf(spawn), parent);
                        break;
                    case 'r':
                        placer.Place("RatGuard", FeetOf(spawn), parent);
                        break;
                    case 'K':
                        placer.Place("KingCheddar", FeetOf(spawn), parent);
                        break;
                    case 'D':
                        // A 2-tile-wide door: its feet sit between the D cell and the one to its right.
                        placer.Place("SceneDoor", FeetOf(spawn) + new Vector2(0.5f, 0f), parent);
                        break;
                    case 'J':
                        placer.Place("JellyPad", FeetOf(spawn), parent);
                        break;
                    case 'I':
                        placer.Place("MeltingPlatform", TileCenter(spawn), parent);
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

        /// <summary>A HangingRope prefab per @rope line, with its length, closed flag and a stable shortcut id.</summary>
        static void PlaceRopes(Placer placer, IEnumerable<LevelLoader.Rope> ropes, string levelName, Transform parent)
        {
            foreach (LevelLoader.Rope spec in ropes)
            {
                GameObject go = placer.Place("HangingRope", new Vector2(spec.x + 0.5f, spec.top), parent);
                if (go == null) continue;
                var rope = go.GetComponent<HangingRope>();
                var so = new SerializedObject(rope);
                so.FindProperty("length").intValue = spec.length;
                so.FindProperty("startsClosed").boolValue = spec.closed;
                so.FindProperty("shortcutId").stringValue = levelName + ":rope:" + spec.x + "," + Mathf.RoundToInt(spec.top);
                so.ApplyModifiedPropertiesWithoutUndo();

                // Redraw now rather than in OnValidate's delayed call, which would run after the scene
                // is saved and leave it "modified" the next time it is opened. The redraw touches the
                // child pieces and the climb box, so their overrides are recorded too.
                rope.RedrawInEditor();
                foreach (Component part in go.GetComponentsInChildren<Component>(true))
                    if (part != null) PrefabUtility.RecordPrefabInstancePropertyModifications(part);
            }
        }

        /// <summary>The PlayerStart prefab at 'P' (it shows Creampup standing there in the editor).</summary>
        static void PlacePlayerStart(Placer placer, LevelLoader.Result level)
        {
            if (level.foundStart) placer.Place("PlayerStart", level.playerStart, level.root.transform);
        }

        /// <summary>The camera stays inside the painted level.</summary>
        static void PlaceCameraBounds(Placer placer, LevelLoader.Result level)
        {
            GameObject go = placer.Place("CameraBounds", level.bounds.center, level.root.transform);
            if (go == null) return;
            var cameraBounds = go.GetComponent<CameraBounds>();
            cameraBounds.Bounds = level.bounds;
            PrefabUtility.RecordPrefabInstancePropertyModifications(cameraBounds);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        /// <summary>The background group of each zone id (Docs/Art/BACKGROUNDS.md).</summary>
        static string BackgroundFor(string zoneId)
        {
            switch (zoneId)
            {
                case "town": return "BG_Town";
                case "cave": return "BG_Cave";
                case "approach": return "BG_Approach";
                case "castle_hall":
                case "boss": return "BG_Castle";
                default: return "BG_Meadow";
            }
        }

        /// <summary>
        /// For each '@zone' line: a Zone prefab over its rectangle and its background group, anchored at
        /// the zone's lowest camera position (BACKGROUNDS.md). The editor shows the background of the
        /// zone Creampup starts in; the others are switched off until their zone is entered.
        /// </summary>
        static void PlaceZones(Placer placer, LevelLoader.Result level, Vector2 cameraPosition)
        {
            if (level.zones.Count == 0)
                Debug.LogWarning("LevelBaker: the level has no '@zone' line, so it gets no background.");

            foreach (LevelLoader.Zone zone in level.zones)
            {
                bool atStart = zone.rect.Contains(level.playerStart + new Vector2(0f, 0.5f));
                PlaceZone(placer, zone, "Zone_" + zone.id, cameraPosition, atStart, level.root.transform);
            }
        }

        /// <summary>One zone's background group and its trigger.</summary>
        static void PlaceZone(Placer placer, LevelLoader.Zone zone, string triggerName, Vector2 cameraPosition,
                              bool shownInEditor, Transform parent)
        {
            GameObject background = placer.Place(BackgroundFor(zone.id), Vector2.zero, parent);
            if (background != null)
            {
                var anchor = new Vector2(zone.rect.center.x, zone.rect.yMin + GameCamera.OrthographicSize);
                SetUpBackground(background, anchor, cameraPosition, shownInEditor);
            }

            GameObject go = placer.Place("Zone", zone.rect.center, parent);
            if (go == null) return;
            go.name = triggerName;

            var trigger = go.GetComponent<ZoneTrigger>();
            trigger.Bounds = zone.rect;
            var so = new SerializedObject(trigger);
            so.FindProperty("background").objectReferenceValue = background != null ? background.GetComponent<ParallaxGroup>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
            SetFields(trigger, ("zoneId", zone.id), ("title", zone.title), ("ambient", zone.ambient), ("difficultyKey", zone.difficulty));
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }

        static void SetUpBackground(GameObject go, Vector2 anchor, Vector2 cameraPosition, bool shownInEditor)
        {
            foreach (ParallaxLayer layer in go.GetComponentsInChildren<ParallaxLayer>(true))
            {
                var so = new SerializedObject(layer);
                so.FindProperty("anchor").vector2Value = anchor;
                so.ApplyModifiedPropertiesWithoutUndo();
                layer.PlaceFor(cameraPosition);
                PrefabUtility.RecordPrefabInstancePropertyModifications(layer.transform);

                var renderer = layer.GetComponent<SpriteRenderer>();
                renderer.enabled = shownInEditor;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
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
