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
    /// pressing Play) and the Defeat Screen. More game scenes are added in later milestones and listed in
    /// <see cref="GameScenes"/>.
    /// </summary>
    public static class SceneGenerator
    {
        public const string DevFolder = "Assets/Scenes/Dev";
        public const string PreviewScenePath = DevFolder + "/AnimPreview.unity";
        public const string TestRoomScenePath = DevFolder + "/TestRoom.unity";
        public const string GameFolder = "Assets/Scenes";
        public const string DefeatScenePath = GameFolder + "/DefeatScreen.unity";

        /// <summary>Game scenes in Build Settings order (the first one is the one a build starts in).</summary>
        static readonly string[] GameScenes =
        {
            "MainMenu", "Cutscene", "Outdoor", "CastleHall", "BossRoom", "DefeatScreen", "WinScreen"
        };

        /// <summary>
        /// Dev scenes that must be loadable through SceneFlow while the real levels do not exist yet
        /// (the Defeat Screen's Retry reloads the test room). Milestone 8 drops them from release builds.
        /// </summary>
        static readonly string[] DevScenesInBuild = { TestRoomScenePath };

        public static void Run()
        {
            EditorUtil.EnsureFolder(DevFolder);

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("SceneGenerator: cancelled, the open scene has unsaved changes.");
                return;
            }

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

            // Put the user back where they were (the regenerated scenes are saved, so reopening shows the new version).
            if (!string.IsNullOrEmpty(previousScene) && File.Exists(EditorUtil.FullPath(previousScene)))
                EditorSceneManager.OpenScene(previousScene);

            SyncBuildSettings();
            Debug.Log("SceneGenerator: scenes are up to date (dev scenes in " + DevFolder + ", game scenes in " + GameFolder + ").");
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
