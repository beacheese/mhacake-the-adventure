using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Generates the scenes and keeps Build Settings in sync: the animation preview scene, the test room
    /// (re-baked from Resources/Data/levels/testroom.txt on every run, so it shows in the editor without
    /// pressing Play), the Defeat Screen, and the MainMenu scene (only if missing). More game scenes are added in later milestones and listed in
    /// <see cref="GameScenes"/>.
    /// </summary>
    public static class SceneGenerator
    {
        public const string DevFolder = "Assets/Scenes/Dev";
        public const string PreviewScenePath = DevFolder + "/AnimPreview.unity";
        public const string TestRoomScenePath = DevFolder + "/TestRoom.unity";
        public const string GameFolder = "Assets/Scenes";
        public const string DefeatScenePath = GameFolder + "/DefeatScreen.unity";
        public const string WinScenePath = GameFolder + "/WinScreen.unity";

        /// <summary>Game scenes in Build Settings order (the first one is the one a build starts in).</summary>
        static readonly string[] GameScenes =
        {
            "MainMenu", "Cutscene", "Outdoor", "Castle", "BossRoom", "DefeatScreen", "WinScreen"
        };

        /// <summary>
        /// Dev scenes that must be loadable through SceneFlow while the real levels do not exist yet
        /// (the Defeat Screen's Retry reloads the test room). Milestone 8 drops them from release builds.
        /// </summary>
        static readonly string[] DevScenesInBuild = { TestRoomScenePath };

        public static void Run()
        {
            EditorUtil.EnsureFolder(DevFolder);

            // Cancelling the save prompt stops Build All, so this step isn't remembered as done.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new System.OperationCanceledException("the scenes were not rebuilt because the open scene's save prompt was cancelled.");

            string previousScene = SceneManager.GetActiveScene().path;

            CreateScene(PreviewScenePath, "AnimPreview", root => root.AddComponent<AnimPreview>());
            // The test room is a dev scene nobody edits by hand: it is re-baked from testroom.txt every run.
            // (Outdoor, CastleHall and BossRoom are baked once in later milestones and never overwritten.)
            CreateScene(TestRoomScenePath, "LevelBootstrap", root =>
            {
                root.AddComponent<LevelBootstrap>();
                LevelBaker.BakeTestRoom();
            });

            // Game scenes (more arrive in later milestones).
            EditorUtil.EnsureFolder(GameFolder);
            CreateScene(DefeatScenePath, "DefeatScreen", root => root.AddComponent<DefeatScreen>());
            CreateScene(WinScenePath, "WinScreen", root => root.AddComponent<WinScreen>());

            // The main menu is a real Canvas made once and then edited by hand: created only if missing
            // (Tools > Cake Dog > Regenerate Menu UI... rebuilds it after asking).
            if (!File.Exists(EditorUtil.FullPath(MenuUIGenerator.MainMenuScenePath))) MenuUIGenerator.CreateMainMenuScene();

            // Put the user back where they were (the regenerated scenes are saved, so reopening shows the new version).
            if (!string.IsNullOrEmpty(previousScene) && File.Exists(EditorUtil.FullPath(previousScene)))
                EditorSceneManager.OpenScene(previousScene);

            SyncBuildSettings();
            Debug.Log("SceneGenerator: scenes are up to date (dev scenes in " + DevFolder + ", game scenes in " + GameFolder + ").");
        }

        /// <summary>
        /// Tools > Cake Dog > Bake Test Room Only: re-bakes TestRoom.unity from testroom.txt (with the
        /// current prefabs and tiles) without the rest of Build All. If the test room was the open scene,
        /// it is opened again from disk afterwards, so the editor shows the new version.
        /// </summary>
        public static void BakeTestRoomOnly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("SceneGenerator: stop Play mode first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string previousScene = SceneManager.GetActiveScene().path;
            EditorUtil.EnsureFolder(DevFolder);
            AssetDatabase.Refresh(); // pick up edits to testroom.txt, campfires.json and signs.json
            CreateScene(TestRoomScenePath, "LevelBootstrap", root =>
            {
                root.AddComponent<LevelBootstrap>();
                LevelBaker.BakeTestRoom();
            });
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (string.IsNullOrEmpty(previousScene) || previousScene == TestRoomScenePath) ReopenFromDisk(TestRoomScenePath);
            else if (File.Exists(EditorUtil.FullPath(previousScene))) EditorSceneManager.OpenScene(previousScene);
            Debug.Log("SceneGenerator: test room re-baked from testroom.txt.");
        }

        /// <summary>
        /// Opens a scene the scenes step rebuilt (test room, animation preview, Defeat Screen) again from
        /// disk, if it is the one the user had open. Other scenes are left as they are.
        /// </summary>
        public static void ReopenFromDisk(string scenePath)
        {
            bool rebuilt = scenePath == TestRoomScenePath || scenePath == PreviewScenePath || scenePath == DefeatScenePath || scenePath == WinScenePath;
            if (!rebuilt || !File.Exists(EditorUtil.FullPath(scenePath))) return;
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            SceneView.RepaintAll();
        }

        static void CreateScene(string path, string rootName, System.Action<GameObject> setup)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(rootName);
            setup(root);
            EditorSceneManager.SaveScene(scene, path);
        }

        public static void OpenPreview() => OpenScene(PreviewScenePath);

        public static void OpenTestRoom() => OpenScene(TestRoomScenePath);

        public static void OpenMainMenu() => OpenScene(MenuUIGenerator.MainMenuScenePath);

        public static void OpenOutdoor() => OpenScene(GameFolder + "/Outdoor.unity",
                                                      "Bake it with Tools > Cake Dog > Bake ASCII Level to Scene.");

        static void OpenScene(string path, string howToMake = "Run Tools > Cake Dog > Build All first.")
        {
            if (!File.Exists(EditorUtil.FullPath(path)))
            {
                Debug.LogWarning("SceneGenerator: " + path + " does not exist yet. " + howToMake);
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(path);
        }

        /// <summary>
        /// Lists the existing game scenes in Build Settings. Does nothing until at least one game
        /// scene exists, so it never wipes the list while the project only has development scenes.
        /// </summary>
        public static void SyncBuildSettings()
        {
            var entries = new List<EditorBuildSettingsScene>();
            foreach (string sceneName in GameScenes)
            {
                string path = "Assets/Scenes/" + sceneName + ".unity";
                if (File.Exists(EditorUtil.FullPath(path)))
                    entries.Add(new EditorBuildSettingsScene(path, true));
            }

            foreach (string devPath in DevScenesInBuild)
            {
                if (File.Exists(EditorUtil.FullPath(devPath)))
                    entries.Add(new EditorBuildSettingsScene(devPath, true));
            }

            if (entries.Count == 0) return;
            EditorBuildSettings.scenes = entries.ToArray();
        }
    }
}
