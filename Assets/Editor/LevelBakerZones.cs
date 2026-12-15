using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Baking one zone of a real level (spec §3). A bake touches only the zone's rectangle in the
    /// tilemaps and its own "Zone_&lt;id&gt;" object, so other zones keep their hand edits:
    /// <code>
    ///   LevelBootstrap
    ///   Level_outdoor          Solid / OneWay / Ladder tilemaps (shared by all zones)
    ///     PlayerStart          added once, never moved by a later bake
    ///     CameraBounds         added once, only ever grown to take in a newly baked zone
    ///     Zone_meadow          replaced whole by a re-bake
    ///       BG_Meadow, ZoneTrigger, Entities, Deco, Pits
    /// </code>
    /// </summary>
    public static partial class LevelBaker
    {
        /// <summary>The levels with a draft: the map in Resources/Data/levels and the scene it bakes into.</summary>
        public static readonly (string level, string scene)[] Levels =
        {
            ("outdoor", "Outdoor"), ("castle", "Castle"), ("boss_room", "BossRoom")
        };

        public static string ScenePath(string sceneName) => SceneGenerator.GameFolder + "/" + sceneName + ".unity";

        /// <summary>
        /// The tile sheet a zone is painted with. The Town uses the Castle Approach sheet until Town
        /// tiles are drawn (spec §6).
        /// </summary>
        static string ThemeFor(string zoneId)
        {
            switch (zoneId)
            {
                case "castle_hall":
                case "boss": return "castle";
                case "town": return "approach";
                default: return zoneId;
            }
        }

        public static void BakeZone(string levelName, string sceneName, string zoneId)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("LevelBaker: stop Play mode first.");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>("Assets/Resources/AssetCatalog.asset");
            string[] needed = { "Zone", "Pit", "PlayerStart", "CameraBounds", "Campfire", "Sign", BackgroundFor(zoneId) };
            if (catalog == null || needed.Any(n => catalog.FindPrefab(n) == null) || catalog.FindTile(ThemeFor(zoneId) + "_ground") == null)
            {
                Debug.LogError("LevelBaker: tiles or prefabs are missing. Run Tools > Cake Dog > Build All, then bake again.");
                return;
            }

            LevelLoader.Zone zone = LevelLoader.ReadZones(levelName).FirstOrDefault(z => z.id == zoneId);
            if (zone == null)
            {
                Debug.LogError("LevelBaker: level '" + levelName + "' has no '@zone " + zoneId + "' line.");
                return;
            }
            if (zone.handBuilt)
            {
                Debug.LogError("LevelBaker: " + zone.title + " is built by hand in the scene ('hand' in its @zone line), so it is never baked.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string path = ScenePath(sceneName);
            Scene scene = File.Exists(EditorUtil.FullPath(path))
                ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Looked up before the draft is loaded, which makes a temporary object of the same name.
            string rootName = "Level_" + levelName;
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == rootName);
            Transform old = root != null ? root.transform.Find("Zone_" + zoneId) : null;

            if ((old != null || HasTilesIn(root, zone.rect)) &&
                !EditorUtility.DisplayDialog("Bake " + zone.title,
                    zone.title + " is already baked in " + sceneName + ".\n\nBaking again replaces your hand edits in this zone: " +
                    "the tiles inside its rectangle and everything under Zone_" + zoneId + ".",
                    "Replace", "Cancel"))
                return;

            // Read the data files fresh, so edits to the draft, campfires.json and signs.json show up.
            AssetDatabase.Refresh();
            CampfireDirectory.ClearCache();
            SignDirectory.ClearCache();
            // Opening a scene can unload assets, so fetch the catalog again.
            catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>("Assets/Resources/AssetCatalog.asset");

            LevelLoader.Result draft = LevelLoader.Build(levelName, ThemeFor(zoneId), catalog);
            if (draft == null) return;

            if (!scene.GetRootGameObjects().Any(g => g.GetComponentInChildren<LevelBootstrap>(true) != null))
                new GameObject("LevelBootstrap").AddComponent<LevelBootstrap>();

            if (root == null)
            {
                root = new GameObject(rootName);
                root.AddComponent<Grid>();
            }

            Tilemap solid = FindOrCreateTilemap(root, "Solid", Layers.GroundName, SortOrder.Tilemap, true);
            Tilemap oneWay = FindOrCreateTilemap(root, "OneWay", Layers.OneWayName, SortOrder.OneWay, false);
            Tilemap ladder = FindOrCreateTilemap(root, "Ladder", Layers.ClimbableName, SortOrder.Tilemap, false);
            Tilemap hazard = FindOrCreateTilemap(root, "Hazard", Layers.HazardName, SortOrder.Hazard, false);
            CopyTiles(draft.solid, solid, zone.rect);
            CopyTiles(draft.oneWay, oneWay, zone.rect);
            CopyTiles(draft.ladder, ladder, zone.rect);
            CopyTiles(draft.hazard, hazard, zone.rect);
            Object.DestroyImmediate(draft.root);

            solid.RefreshAllTiles();
            if (!LevelRuntime.RebuildGroundCollider(solid))
                Debug.LogWarning("LevelBaker: the ground collider came out empty; Creampup would fall through it.");

            if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform container = Child(root.transform, "Zone_" + zoneId);
            var placer = new Placer(catalog);

            PlayerStart start = FindInScene<PlayerStart>(scene);
            if (start == null && draft.foundStart && InZone(zone.rect, draft.playerStart))
            {
                GameObject go = placer.Place("PlayerStart", draft.playerStart, root.transform);
                if (go != null) start = go.GetComponent<PlayerStart>();
            }

            CameraBounds cameraBounds = GrowCameraBounds(placer, scene, zone.rect, root.transform);

            Vector2 startPosition = start != null ? (Vector2)start.transform.position : draft.playerStart;
            Vector2 cameraPosition = CameraFollow.ClampToBounds(startPosition + CameraFollow.DefaultOffset,
                cameraBounds != null ? cameraBounds.Bounds : zone.rect, GameCamera.OrthographicSize, Aspect);
            PlaceZone(placer, zone, "ZoneTrigger", cameraPosition, InZone(zone.rect, startPosition), container);

            List<LevelLoader.Spawn> spawns = draft.spawns.Where(s => zone.rect.Contains(TileCenter(s))).ToList();
            Transform entities = Child(container, "Entities");
            PlaceEntities(placer, draft, spawns, levelName, zoneId, entities);
            PlaceRopes(placer, draft.ropes.Where(r => InZone(zone.rect, new Vector2(r.x + 0.5f, r.top))), levelName, entities);

            Transform deco = Child(container, "Deco");
            foreach (LevelLoader.Deco piece in draft.decos.Where(d => InZone(zone.rect, d.position)))
                placer.Place("Deco_" + piece.name, piece.position, deco);

            Transform pits = Child(container, "Pits");
            foreach (Rect rect in draft.pits.Where(p => zone.rect.Contains(p.center)))
            {
                GameObject go = placer.Place("Pit", rect.center, pits);
                if (go == null) continue;
                var pit = go.GetComponent<Pit>();
                pit.Bounds = rect;
                PrefabUtility.RecordPrefabInstancePropertyModifications(pit);
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorUtil.EnsureFolder(SceneGenerator.GameFolder);
            EditorSceneManager.SaveScene(scene, path);
            SceneGenerator.SyncBuildSettings(); // Retry loads the scene by name

            Debug.Log("LevelBaker: " + zone.title + " baked into " + path + " (" + zone.rect.width + " x " + zone.rect.height +
                      " tiles, " + placer.Placed + " prefab instances" +
                      (placer.Missing > 0 ? ", " + placer.Missing + " missing prefab(s)" : "") + ").");
        }

        /// <summary>A position counts as inside a zone if the spot just above it is (feet on the bottom edge).</summary>
        static bool InZone(Rect zone, Vector2 feet) => zone.Contains(feet + new Vector2(0f, 0.5f));

        static bool HasTilesIn(GameObject root, Rect rect)
        {
            if (root == null) return false;
            foreach (Tilemap map in root.GetComponentsInChildren<Tilemap>(true))
            {
                foreach (Vector3Int cell in Cells(rect))
                {
                    if (map.HasTile(cell)) return true;
                }
            }
            return false;
        }

        static IEnumerable<Vector3Int> Cells(Rect rect)
        {
            for (int y = Mathf.FloorToInt(rect.yMin); y < Mathf.CeilToInt(rect.yMax); y++)
            {
                for (int x = Mathf.FloorToInt(rect.xMin); x < Mathf.CeilToInt(rect.xMax); x++)
                    yield return new Vector3Int(x, y, 0);
            }
        }

        /// <summary>
        /// Replaces the rectangle in <paramref name="to"/> with the same cells of the draft (empty ones
        /// too), keeping each tile's rotation (spikes on walls and ceilings).
        /// </summary>
        static void CopyTiles(Tilemap from, Tilemap to, Rect rect)
        {
            foreach (Vector3Int cell in Cells(rect))
            {
                TileBase tile = from.GetTile(cell);
                to.SetTile(cell, tile);
                if (tile == null) continue;
                Matrix4x4 turn = from.GetTransformMatrix(cell);
                if (turn == Matrix4x4.identity) continue;
                to.SetTileFlags(cell, TileFlags.None);
                to.SetTransformMatrix(cell, turn);
            }
            to.CompressBounds();
        }

        static Tilemap FindOrCreateTilemap(GameObject root, string name, string layerName, int sortingOrder, bool collide)
        {
            Transform child = root.transform.Find(name);
            Tilemap map = child != null ? child.GetComponent<Tilemap>() : null;
            return map != null ? map : LevelLoader.CreateTilemap(root.transform, name, layerName, sortingOrder, collide);
        }

        static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                var found = go.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        static CameraBounds GrowCameraBounds(Placer placer, Scene scene, Rect zone, Transform parent)
        {
            CameraBounds bounds = FindInScene<CameraBounds>(scene);
            Rect rect = zone;
            if (bounds != null)
            {
                Rect old = bounds.Bounds;
                rect = Rect.MinMaxRect(Mathf.Min(old.xMin, zone.xMin), Mathf.Min(old.yMin, zone.yMin),
                                       Mathf.Max(old.xMax, zone.xMax), Mathf.Max(old.yMax, zone.yMax));
            }
            else
            {
                GameObject go = placer.Place("CameraBounds", zone.center, parent);
                if (go == null) return null;
                bounds = go.GetComponent<CameraBounds>();
            }

            bounds.Bounds = rect;
            PrefabUtility.RecordPrefabInstancePropertyModifications(bounds);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bounds.transform);
            return bounds;
        }
    }
}
