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
                ("Character frames", CharacterFrameImporter.Run),
                ("Sprite import", SpriteImportSetup.Run),
                ("Tiles", TileGenerator.Run),
                ("Tile palette", PaletteGenerator.Run),
                ("Animators", AnimatorGenerator.Run),
                ("Prefabs", PrefabGenerator.Run),
                ("Asset catalog", CatalogGenerator.Run),
                ("Scenes", SceneGenerator.Run),
                ("Font metadata", ProjectSetup.FixLegacyFontMetas),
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

        [MenuItem(Menu + "Open Test Room", false, 2)]
        static void OpenTestRoom() => SceneGenerator.OpenTestRoom();

        [MenuItem(Menu + "Open Outdoor", false, 3)]
        static void OpenOutdoor() => SceneGenerator.OpenOutdoor();

        [MenuItem(Menu + "Bake ASCII Level to Scene", false, 10)]
        static void Bake() => BakeLevelWindow.Open();

        [MenuItem(Menu + "Steps/Project Setup", false, 20)]
        static void StepProject() => ProjectSetup.Run();

        [MenuItem(Menu + "Steps/Layers", false, 21)]
        static void StepLayers() => LayerSetup.Run();

        [MenuItem(Menu + "Steps/Placeholder Art (missing files only)", false, 22)]
        static void StepArt()
        {
            PlaceholderArt.Run();
        }

        [MenuItem(Menu + "Steps/Character Frames (ArtSource)", false, 22)]
        static void StepFrames() => CharacterFrameImporter.Run();

        [MenuItem(Menu + "Steps/Sprite Import", false, 23)]
        static void StepImport() => SpriteImportSetup.Run();

        [MenuItem(Menu + "Steps/Tiles", false, 24)]
        static void StepTiles() => TileGenerator.Run();

        [MenuItem(Menu + "Steps/Animators", false, 25)]
        static void StepAnimators() => AnimatorGenerator.Run();

        [MenuItem(Menu + "Steps/Tile Palette", false, 26)]
        static void StepPalette() => PaletteGenerator.Run();

        [MenuItem(Menu + "Steps/Prefabs", false, 27)]
        static void StepPrefabs() => PrefabGenerator.Run();

        [MenuItem(Menu + "Steps/Asset Catalog", false, 28)]
        static void StepCatalog() => CatalogGenerator.Run();

        [MenuItem(Menu + "Steps/Scenes", false, 29)]
        static void StepScenes() => SceneGenerator.Run();

        [MenuItem(Menu + "Steps/Font Metadata", false, 30)]
        static void StepFonts() => ProjectSetup.FixLegacyFontMetas();
    }
}
