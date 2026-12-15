using System.IO;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Tools > Cake Dog > Bake ASCII Level to Scene (and Clear Zone): lists every zone of every level
    /// draft with its own button, so a zone can be baked without touching the others. A hand-built zone
    /// (<c>@zone ... hand</c>) gets Set Up instead of Bake. Below, the zones of the open scene, each with
    /// a Clear button.
    /// </summary>
    public class BakeLevelWindow : EditorWindow
    {
        public static void Open() => GetWindow<BakeLevelWindow>(true, "Bake ASCII Level to Scene");

        Vector2 scroll;

        void OnHierarchyChange() => Repaint();

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("A bake replaces one zone with its text draft. Other zones are left alone. " +
                                    "Baking a zone again asks first, because it removes hand edits in that zone.\n" +
                                    "A zone built by hand is never baked: Set Up only adds its trigger, background and camera area.",
                                    MessageType.Info);

            foreach (var (level, scene) in LevelBaker.Levels)
            {
                bool exists = File.Exists(EditorUtil.FullPath(LevelBaker.ScenePath(scene)));
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(scene + "  (" + level + ".txt)" + (exists ? "" : "  - scene not made yet"), EditorStyles.boldLabel);

                foreach (LevelLoader.Zone zone in LevelLoader.ReadZones(level))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        string size = zone.rect.width + " x " + zone.rect.height + (zone.handBuilt ? ", built by hand" : "");
                        EditorGUILayout.LabelField(zone.title + "  (" + size + ")");
                        string levelName = level, sceneName = scene, zoneId = zone.id;
                        // After this GUI pass: both open scenes and dialogs.
                        if (zone.handBuilt)
                        {
                            if (GUILayout.Button("Set Up", GUILayout.Width(80f)))
                                EditorApplication.delayCall += () => LevelBaker.SetUpHandZone(levelName, sceneName, zoneId);
                        }
                        else if (GUILayout.Button("Bake", GUILayout.Width(80f)))
                        {
                            EditorApplication.delayCall += () => LevelBaker.BakeZone(levelName, sceneName, zoneId);
                        }
                    }
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Zones in the open scene", EditorStyles.boldLabel);
            var zones = LevelBaker.ZonesInOpenScene();
            if (zones.Count == 0) EditorGUILayout.LabelField("(none: open a level scene)");
            foreach (GameObject zone in zones)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    ZoneTrigger trigger = zone.GetComponentInChildren<ZoneTrigger>(true);
                    string where = trigger != null
                        ? "x " + trigger.Bounds.xMin + "-" + trigger.Bounds.xMax + ", y " + trigger.Bounds.yMin + "-" + trigger.Bounds.yMax
                        : "no trigger";
                    EditorGUILayout.LabelField(zone.name + "  (" + where + ")");
                    if (GUILayout.Button("Clear", GUILayout.Width(80f)))
                    {
                        GameObject target = zone;
                        EditorApplication.delayCall += () => LevelBaker.ClearZone(target);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
