using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// The object every gameplay scene needs. The level itself is baked into the scene (painted
    /// tilemaps and placed prefabs, spec §3); on Play this reads it through <see cref="LevelRuntime"/>,
    /// sets up the camera and the HUD, and puts Brownie at the PlayerStart (or resting at a campfire
    /// after a retry, Continue or fast travel). It never builds a level from ASCII.
    /// </summary>
    public class LevelBootstrap : MonoBehaviour
    {
        [Tooltip("Camera background, used only if the scene has no camera of its own.")]
        [SerializeField] Color skyColor = new Color(0.62f, 0.82f, 0.95f);

        public PlayerController Player { get; private set; }

        void Start()
        {
            AssetCatalog catalog = AssetCatalog.Load();
            if (catalog == null)
            {
                Debug.LogError("LevelBootstrap: no AssetCatalog. Run Tools > Cake Dog > Build All.");
                return;
            }

            LevelRuntime.Result level = LevelRuntime.Read();
            if (level == null)
            {
                Debug.LogError("LevelBootstrap: this scene has no painted ground tilemap. Bake it first (the test room is baked by Tools > Cake Dog > Build All).");
                return;
            }

            Time.timeScale = 1f;
            GameState state = GameState.Instance;
            if (state != null) state.LastLevelScene = SceneManager.GetActiveScene().name;

            // The baked scene keeps its camera; build one only if it has none.
            Camera camera = Camera.main;
            if (camera == null) camera = GameCamera.Create(skyColor);
            camera.orthographic = true;
            camera.orthographicSize = GameCamera.OrthographicSize;
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null) follow = camera.gameObject.AddComponent<CameraFollow>();
            gameObject.AddComponent<FightMusic>();

            UIFactory.EnsureEventSystem();
            HUD.Create();

            Player = PlayerFactory.Create(level.playerStart, catalog);
            Player.RespawnPoint = level.playerStart;
            Player.KillY = level.bounds.yMin - 3f;

            ArriveAtCampfire(state);

            follow.Bounds = level.bounds;
            follow.Target = Player.transform;
            follow.SnapToTarget();
        }

        /// <summary>After a retry the game asks for Brownie to be resting at a campfire. Put him there.</summary>
        void ArriveAtCampfire(GameState state)
        {
            if (state == null || string.IsNullOrEmpty(state.PendingArrivalCampfire)) return;

            string wanted = state.PendingArrivalCampfire;
            state.PendingArrivalCampfire = null;

            foreach (Campfire fire in FindObjectsByType<Campfire>())
            {
                if (fire.Id != wanted) continue;
                Player.TeleportTo(fire.RestPosition);
                Player.RespawnPoint = fire.RestPosition;
                Player.EnterRest(1);
                return;
            }

            Debug.LogWarning("LevelBootstrap: campfire '" + wanted + "' was not found in this level; starting at the player start.");
        }
    }
}
