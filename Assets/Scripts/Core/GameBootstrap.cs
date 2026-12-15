using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Creates the singleton managers before any scene loads, so pressing Play in any scene works.
    /// All managers live on one persistent "[Managers]" object.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            GameInput.Init();

            if (GameState.Instance != null) return;

            var root = new GameObject("[Managers]");
            Object.DontDestroyOnLoad(root);

            // Order matters a little: the state exists before anything that reads it.
            root.AddComponent<GameState>();
            root.AddComponent<GameTimer>();
            root.AddComponent<SceneFlow>();
            root.AddComponent<AudioManager>();
            root.AddComponent<DebugOverlay>();

            // Options (volumes, window mode and size) from settings.json, applied before the first scene.
            GameSettings.LoadAndApply();
        }
    }
}
