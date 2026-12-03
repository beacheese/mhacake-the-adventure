using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// The only object a gameplay scene needs. It builds the level from its ASCII map, creates the
    /// camera and the HUD, spawns the entities and puts Brownie at the map's 'P' (or resting at a
    /// campfire after a retry, Continue or fast travel).
    /// </summary>
    public class LevelBootstrap : MonoBehaviour
    {
        [SerializeField] string levelName = "testroom";
        [SerializeField] string theme = "meadow";
        [SerializeField] Color skyColor = new Color(0.62f, 0.82f, 0.95f);
        [Tooltip("difficulty.json key for the enemies in this level (zones take over in Milestone 3b).")]
        [SerializeField] string difficultyKey = "meadow";

        public PlayerController Player { get; private set; }

        void Start()
        {
            var catalog = Resources.Load<AssetCatalog>("AssetCatalog");
            if (catalog == null)
            {
                Debug.LogError("LevelBootstrap: no AssetCatalog. Run Tools > Cake Dog > Build All.");
                return;
            }

            LevelLoader.Result level = LevelLoader.Build(levelName, theme, catalog);
            if (level == null) return;

            Time.timeScale = 1f;
            GameState state = GameState.Instance;
            if (state != null) state.LastLevelScene = SceneManager.GetActiveScene().name;

            Camera camera = GameCamera.Create(skyColor);
            var follow = camera.gameObject.AddComponent<CameraFollow>();
            gameObject.AddComponent<FightMusic>();

            UIFactory.EnsureEventSystem();
            HUD.Create();

            Player = PlayerFactory.Create(level.playerStart, catalog);
            Player.RespawnPoint = level.playerStart;
            Player.KillY = level.bounds.yMin - 3f;

            EntitySpawner.Result entities = EntitySpawner.Spawn(level, levelName, difficultyKey, catalog);
            ArriveAtCampfire(entities, state);

            follow.Bounds = level.bounds;
            follow.Target = Player.transform;
            follow.SnapToTarget();
        }

        /// <summary>After a retry the game asks for Brownie to be resting at a campfire. Put him there.</summary>
        void ArriveAtCampfire(EntitySpawner.Result entities, GameState state)
        {
            if (state == null || string.IsNullOrEmpty(state.PendingArrivalCampfire)) return;

            string wanted = state.PendingArrivalCampfire;
            state.PendingArrivalCampfire = null;

            foreach (Campfire fire in entities.campfires)
            {
                if (fire.Id != wanted) continue;
                Player.TeleportTo(fire.FeetPosition);
                Player.RespawnPoint = fire.FeetPosition;
                Player.EnterRest(1);
                return;
            }

            Debug.LogWarning("LevelBootstrap: campfire '" + wanted + "' was not found in this level; starting at the map start.");
        }
    }
}
