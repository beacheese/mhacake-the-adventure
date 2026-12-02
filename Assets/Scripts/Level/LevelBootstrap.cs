using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The only object a gameplay scene needs. It builds the level from its ASCII map, creates the
    /// camera and spawns Brownie at the map's 'P'.
    /// </summary>
    public class LevelBootstrap : MonoBehaviour
    {
        [SerializeField] string levelName = "testroom";
        [SerializeField] string theme = "meadow";
        [SerializeField] Color skyColor = new Color(0.62f, 0.82f, 0.95f);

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

            Camera camera = GameCamera.Create(skyColor);
            var follow = camera.gameObject.AddComponent<CameraFollow>();

            Player = PlayerFactory.Create(level.playerStart, catalog);
            Player.RespawnPoint = level.playerStart;
            Player.KillY = level.bounds.yMin - 3f;

            follow.Bounds = level.bounds;
            follow.Target = Player.transform;
            follow.SnapToTarget();
        }
    }
}
