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
    /// Zone tools beside the baker (Bake window):
    /// <list type="bullet">
    /// <item><b>Set Up</b> a hand-built zone (<c>@zone ... hand</c>): only its trigger, its background
    /// group and a wider CameraBounds. No tiles, no entities: the team builds the rest in the scene.
    /// The background takes its anchor from the trigger on Play, so resizing the trigger by hand moves it too.</item>
    /// <item><b>Clear</b> a zone of the open scene: erases the tiles inside its trigger's rectangle on every
    /// tilemap, deletes its Zone_&lt;id&gt; object, and cuts CameraBounds back to the zones that are left.
    /// Undoable; the scene is not saved.</item>
    /// </list>
    /// </summary>
    public static partial class LevelBaker
    {
        public static void SetUpHandZone(string levelName, string sceneName, string zoneId)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("LevelBaker: stop Play mode first.");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>("Assets/Resources/AssetCatalog.asset");
            string[] needed = { "Zone", "CameraBounds", BackgroundFor(zoneId) };
            if (catalog == null || needed.Any(n => catalog.FindPrefab(n) == null))
            {
                Debug.LogError("LevelBaker: prefabs are missing. Run Tools > Cake Dog > Build All, then set up again.");
                return;
            }

            LevelLoader.Zone zone = LevelLoader.ReadZones(levelName).FirstOrDefault(z => z.id == zoneId);
            if (zone == null || !zone.handBuilt)
            {
                Debug.LogError("LevelBaker: level '" + levelName + "' has no hand-built '@zone " + zoneId + " ... hand' line.");
                return;
            }

            string path = ScenePath(sceneName);
            if (!File.Exists(EditorUtil.FullPath(path)))
            {
                Debug.LogError("LevelBaker: " + path + " doesn't exist yet. Bake its first zone before setting up a hand-built one.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Level_" + levelName);
            if (root == null)
            {
                Debug.LogError("LevelBaker: " + sceneName + " has no Level_" + levelName + " object. Bake its first zone first.");
                return;
            }
            if (root.transform.Find("Zone_" + zoneId) != null)
            {
                EditorUtility.DisplayDialog("Set Up " + zone.title,
                    "Zone_" + zoneId + " is already in " + sceneName + ". Set Up never replaces it.\n\n" +
                    "To resize it, select its ZoneTrigger and drag the handles. To start over, Clear it first.", "OK");
                return;
            }

            catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>("Assets/Resources/AssetCatalog.asset");
            var placer = new Placer(catalog);
            Transform container = Child(root.transform, "Zone_" + zoneId);

            CameraBounds cameraBounds = GrowCameraBounds(placer, scene, zone.rect, root.transform);
            Vector2 cameraPosition = CameraFollow.ClampToBounds(new Vector2(zone.rect.xMin, zone.rect.yMin),
                cameraBounds != null ? cameraBounds.Bounds : zone.rect, GameCamera.OrthographicSize, Aspect);
            PlaceZone(placer, zone, "ZoneTrigger", cameraPosition, false, container);

            // The background follows the trigger: its layers read the anchor from it on Play.
            foreach (ParallaxLayer layer in container.GetComponentsInChildren<ParallaxLayer>(true))
            {
                var so = new SerializedObject(layer);
                so.FindProperty("anchorFromZone").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(layer);
            }

            // Empty folders for what the team drags in.
            Child(container, "Entities");
            Child(container, "Deco");
            Child(container, "Pits");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("LevelBaker: " + zone.title + " set up in " + path + " (hand-built, " + zone.rect.width + " x " + zone.rect.height +
                      " from " + zone.rect.xMin + "," + zone.rect.yMin + "): trigger, background and camera bounds, no tiles.");
        }

        /// <summary>The Zone_&lt;id&gt; objects of the open scene, under its Level_* roots.</summary>
        public static List<GameObject> ZonesInOpenScene()
        {
            var zones = new List<GameObject>();
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid()) return zones;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (!go.name.StartsWith("Level_")) continue;
                foreach (Transform child in go.transform)
                {
                    if (child.name.StartsWith("Zone_")) zones.Add(child.gameObject);
                }
            }
            return zones;
        }

        public static void ClearZone(GameObject zoneObject)
        {
            if (zoneObject == null) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("LevelBaker: stop Play mode first.");
                return;
            }

            ZoneTrigger trigger = zoneObject.GetComponentInChildren<ZoneTrigger>(true);
            if (trigger == null)
            {
                Debug.LogError("LevelBaker: " + zoneObject.name + " has no ZoneTrigger, so its rectangle is unknown. Nothing cleared.");
                return;
            }

            Rect rect = trigger.Bounds;
            Transform levelRoot = zoneObject.transform.parent;
            if (!EditorUtility.DisplayDialog("Clear " + zoneObject.name,
                    "This erases every tile inside " + zoneObject.name + "'s rectangle (x " + rect.xMin + " to " + rect.xMax +
                    ", y " + rect.yMin + " to " + rect.yMax + ") on all tilemaps, and deletes " + zoneObject.name +
                    " with everything under it.\n\nThe scene is not saved: Undo or close without saving to get it back.",
                    "Clear", "Cancel"))
                return;

            Undo.SetCurrentGroupName("Clear " + zoneObject.name);
            int group = Undo.GetCurrentGroup();

            int erased = 0;
            Tilemap[] maps = levelRoot != null ? levelRoot.GetComponentsInChildren<Tilemap>(true) : new Tilemap[0];
            foreach (Tilemap map in maps)
            {
                Undo.RegisterCompleteObjectUndo(map, "Clear " + zoneObject.name);
                foreach (Vector3Int cell in Cells(rect))
                {
                    if (!map.HasTile(cell)) continue;
                    map.SetTile(cell, null);
                    erased++;
                }
                map.CompressBounds();
            }
            foreach (Tilemap map in maps)
            {
                if (map.GetComponent<CompositeCollider2D>() != null) LevelRuntime.RebuildGroundCollider(map);
            }

            Scene scene = zoneObject.scene;
            Undo.DestroyObjectImmediate(zoneObject);

            // Cut the camera area back to the zones that are left (keeping hand changes inside them).
            CameraBounds cameraBounds = FindInScene<CameraBounds>(scene);
            List<Rect> left = Object.FindObjectsByType<ZoneTrigger>(FindObjectsInactive.Include)
                .Where(z => z.gameObject.scene == scene).Select(z => z.Bounds).ToList();
            if (cameraBounds != null && left.Count > 0)
            {
                Rect all = left.Aggregate((a, b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                                                                     Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax)));
                Rect old = cameraBounds.Bounds;
                Rect cut = Rect.MinMaxRect(Mathf.Max(old.xMin, all.xMin), Mathf.Max(old.yMin, all.yMin),
                                           Mathf.Min(old.xMax, all.xMax), Mathf.Min(old.yMax, all.yMax));
                if (cut.width >= 1f && cut.height >= 1f && cut != old)
                {
                    Undo.RecordObjects(new Object[] { cameraBounds, cameraBounds.transform }, "Clear " + zoneObject.name);
                    cameraBounds.Bounds = cut;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(cameraBounds);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(cameraBounds.transform);
                    Debug.Log("LevelBaker: CameraBounds cut back to x " + cut.xMin + "-" + cut.xMax + ", y " + cut.yMin + "-" + cut.yMax + ".");
                }
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("LevelBaker: cleared " + erased + " tile(s) and the zone object. Save the scene to keep it (or Undo).");
        }
    }
}
