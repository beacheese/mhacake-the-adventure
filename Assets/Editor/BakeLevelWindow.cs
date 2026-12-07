using System.IO;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Tools > Cake Dog > Bake ASCII Level to Scene: lists every zone of every level draft with its own
    /// Bake button, so a zone can be baked without touching the others.
    /// </summary>
    public class BakeLevelWindow : EditorWindow
    {
        public static void Open() => GetWindow<BakeLevelWindow>(true, "Bake ASCII Level to Scene");

        void OnGUI()
        {
            EditorGUILayout.HelpBox("A bake replaces one zone with its text draft. Other zones are left alone. " +
                                    "Baking a zone again asks first, because it removes hand edits in that zone.", MessageType.Info);

            foreach (var (level, scene) in LevelBaker.Levels)
            {
                bool exists = File.Exists(EditorUtil.FullPath(LevelBaker.ScenePath(scene)));
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(scene + "  (" + level + ".txt)" + (exists ? "" : "  - scene not made yet"), EditorStyles.boldLabel);

                foreach (LevelLoader.Zone zone in LevelLoader.ReadZones(level))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(zone.title + "  (" + zone.rect.width + " x " + zone.rect.height + ")");
                        if (GUILayout.Button("Bake", GUILayout.Width(80f)))
                        {
                            // After this GUI pass: baking opens scenes and dialogs.
                            string levelName = level, sceneName = scene, zoneId = zone.id;
                            EditorApplication.delayCall += () => LevelBaker.BakeZone(levelName, sceneName, zoneId);
                        }
                    }
                }
            }
        }
    }
}
