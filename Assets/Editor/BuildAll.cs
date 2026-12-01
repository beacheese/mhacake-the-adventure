using System;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Menu items under Tools > Cake Dog. Build All runs every setup step in order and is safe to
    /// re-run after every pull or art change.
    /// </summary>
    public static class BuildAll
    {
        const string Menu = "Tools/Cake Dog/";

        [MenuItem(Menu + "Build All", false, 0)]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Build All: stop Play mode first.");
                return;
            }

            var steps = new (string name, Action run)[]
            {
                ("Project setup", ProjectSetup.Run),
                ("Layers", LayerSetup.Run),
                ("Placeholder art", PlaceholderArt.Run),
                ("Sprite import", SpriteImportSetup.Run),
                ("Animators", AnimatorGenerator.Run),
                ("Asset catalog", CatalogGenerator.Run),
                ("Scenes", SceneGenerator.Run),
            };

            try
            {
                for (int i = 0; i < steps.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Cake Dog: Build All", steps[i].name, (float)i / steps.Length);
                    steps[i].run();
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
                Debug.Log("Build All finished.");
            }
            catch (Exception exception)
            {
                Debug.LogError("Build All stopped: " + exception.Message);
                Debug.LogException(exception);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem(Menu + "Open Animation Preview", false, 1)]
        static void OpenPreview() => SceneGenerator.OpenPreview();

        [MenuItem(Menu + "Steps/Project Setup", false, 20)]
        static void StepProject() => ProjectSetup.Run();

        [MenuItem(Menu + "Steps/Layers", false, 21)]
        static void StepLayers() => LayerSetup.Run();

        [MenuItem(Menu + "Steps/Placeholder Art (missing files only)", false, 22)]
        static void StepArt()
        {
            PlaceholderArt.Run();
        }

        [MenuItem(Menu + "Steps/Sprite Import", false, 23)]
        static void StepImport() => SpriteImportSetup.Run();

        [MenuItem(Menu + "Steps/Animators", false, 24)]
        static void StepAnimators() => AnimatorGenerator.Run();

        [MenuItem(Menu + "Steps/Asset Catalog", false, 25)]
        static void StepCatalog() => CatalogGenerator.Run();

        [MenuItem(Menu + "Steps/Scenes", false, 26)]
        static void StepScenes() => SceneGenerator.Run();
    }
}
