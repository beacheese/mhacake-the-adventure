using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Menu items under Tools > Cake Dog. Build All runs the setup steps in order and is safe to
    /// re-run after every pull or art change.
    ///
    /// <b>Skipping:</b> each step lists the folders it reads and writes (<see cref="Step.inputs"/>). If
    /// none of those files changed since the last successful Build All (<see cref="BuildCache"/>), the
    /// step is skipped. All code (Scripts, Editor, Shaders) is an input of every step, so after a code
    /// change everything runs again. Steps with no inputs are cheap and always run.
    /// "Build All (Full Rebuild)" ignores the cache.
    /// </summary>
    public static class BuildAll
    {
        const string Menu = "Tools/Cake Dog/";

        class Step
        {
            public string name;
            public Action run;
            /// <summary>Project-relative folders or files. Null = always run.</summary>
            public string[] inputs;
        }

        static readonly string[] Code = { "Assets/Scripts", "Assets/Editor", "Assets/Shaders", "Packages/manifest.json" };

        static string[] With(params string[] more) => Code.Concat(more).ToArray();

        static Step[] Steps => new[]
        {
            new Step { name = "Project setup", run = ProjectSetup.Run },
            new Step { name = "Layers", run = LayerSetup.Run },
            new Step { name = "Placeholder art", run = PlaceholderArt.Run, inputs = With("Assets/Art/Sprites") },
            new Step { name = "Character frames", run = CharacterFrameImporter.Run, inputs = With("Assets/ArtSource", "Assets/Art/Sprites", "Assets/Art/Items") },
            new Step { name = "Sprite import", run = SpriteImportSetup.Run, inputs = With("Assets/Art") },
            new Step { name = "Tiles", run = TileGenerator.Run, inputs = With("Assets/Art/Tiles") },
            new Step { name = "Hand-made tile colliders", run = HandTileSetup.Run, inputs = With(HandTileSetup.Folder) },
            new Step { name = "Tile palette", run = PaletteGenerator.Run, inputs = With("Assets/Art/Tiles") },
            new Step { name = "Animators", run = AnimatorGenerator.Run, inputs = With("Assets/Art/Sprites", "Assets/Art/Animations", "Assets/ArtSource") }, // ArtSource: stand-ins end when a folder appears
            new Step { name = "Prefabs", run = PrefabGenerator.Run, inputs = With("Assets/Art", "Assets/Prefabs") },
            // Menu prefabs (Prefabs/UI): made once if missing, never overwritten; cheap, so it always runs.
            new Step { name = "Menu UI", run = MenuUIGenerator.Run },
            new Step
            {
                name = "Asset catalog", run = CatalogGenerator.Run,
                inputs = With("Assets/Art", "Assets/Prefabs", "Assets/Audio", "Assets/Resources/AssetCatalog.asset")
            },
            new Step
            {
                name = "Scenes", run = SceneGenerator.Run,
                inputs = With("Assets/Art", "Assets/Prefabs", "Assets/Resources", "Assets/Scenes/Dev",
                              SceneGenerator.DefeatScenePath, SceneGenerator.WinScenePath, MenuUIGenerator.MainMenuScenePath, "ProjectSettings/TagManager.asset")
            },
            new Step { name = "Font metadata", run = ProjectSetup.FixLegacyFontMetas },
        };

        [MenuItem(Menu + "Build All", false, 0)]
        public static void Run() => Run(false);

        [MenuItem(Menu + "Build All (Full Rebuild)", false, 0)]
        static void RunFull() => Run(true);

        static void Run(bool force)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Build All: stop Play mode first.");
                return;
            }
            if (force) BuildCache.Clear();

            // The scenes step closes the open scene; whichever one it was is opened again at the very
            // end, from disk, so a re-baked test room never shows a stale copy.
            string openScene = SceneManager.GetActiveScene().path;

            Step[] steps = Steps;
            var ran = new List<string>();
            var skipped = new List<string>();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            bool finished = false;
            try
            {
                for (int i = 0; i < steps.Length; i++)
                {
                    Step step = steps[i];
                    EditorUtility.DisplayProgressBar("Cake Dog: Build All", step.name, (float)i / steps.Length);

                    if (step.inputs != null && BuildCache.IsUpToDate(step.name, BuildCache.Fingerprint(step.inputs)))
                    {
                        skipped.Add(step.name);
                        continue;
                    }

                    step.run();
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    ran.Add(step.name);
                }
                finished = true;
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

            if (!finished) return;

            // Remember the files as they are now that every step is satisfied (a later step may touch an
            // earlier step's files, for example the slope outlines the tile step writes into tile .meta files).
            foreach (Step step in steps)
            {
                if (step.inputs != null) BuildCache.Store(step.name, BuildCache.Fingerprint(step.inputs));
            }
            BuildCache.Save();

            if (skipped.Contains("Scenes")) SceneGenerator.SyncBuildSettings();
            else SceneGenerator.ReopenFromDisk(openScene);

            Debug.Log("Build All finished in " + watch.Elapsed.TotalSeconds.ToString("0.0") + " s. Ran: " +
                      string.Join(", ", ran) + (skipped.Count > 0 ? ". Skipped, unchanged: " + string.Join(", ", skipped) : "") + ".");
        }

        [MenuItem(Menu + "Bake Test Room Only", false, 4)]
        static void BakeTestRoom() => SceneGenerator.BakeTestRoomOnly();

        [MenuItem(Menu + "Open Animation Preview", false, 1)]
        static void OpenPreview() => SceneGenerator.OpenPreview();

        [MenuItem(Menu + "Open Test Room", false, 2)]
        static void OpenTestRoom() => SceneGenerator.OpenTestRoom();

        [MenuItem(Menu + "Open Main Menu", false, 3)]
        static void OpenMainMenu() => SceneGenerator.OpenMainMenu();

        [MenuItem(Menu + "Open Outdoor", false, 3)]
        static void OpenOutdoor() => SceneGenerator.OpenOutdoor();

        [MenuItem(Menu + "Bake ASCII Level to Scene", false, 10)]
        static void Bake() => BakeLevelWindow.Open();

        /// <summary>The same window: its lower list has a Clear button for each zone of the open scene.</summary>
        [MenuItem(Menu + "Clear Zone...", false, 11)]
        static void ClearZone() => BakeLevelWindow.Open();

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

        [MenuItem(Menu + "Steps/Hand-Made Tile Colliders", false, 24)]
        static void StepHandTiles() => HandTileSetup.Run();

        [MenuItem(Menu + "Steps/Animators", false, 25)]
        static void StepAnimators() => AnimatorGenerator.Run();

        [MenuItem(Menu + "Steps/Tile Palette", false, 26)]
        static void StepPalette() => PaletteGenerator.Run();

        [MenuItem(Menu + "Steps/Prefabs", false, 27)]
        static void StepPrefabs() => PrefabGenerator.Run();

        [MenuItem(Menu + "Steps/Menu UI (missing prefabs only)", false, 27)]
        static void StepMenuUI() => MenuUIGenerator.Run();

        [MenuItem(Menu + "Steps/Asset Catalog", false, 28)]
        static void StepCatalog() => CatalogGenerator.Run();

        [MenuItem(Menu + "Steps/Scenes", false, 29)]
        static void StepScenes() => SceneGenerator.Run();

        [MenuItem(Menu + "Steps/Font Metadata", false, 30)]
        static void StepFonts() => ProjectSetup.FixLegacyFontMetas();
    }
}
