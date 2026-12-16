using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// The object every gameplay scene needs. The scene holds level content only (painted tilemaps,
    /// placed prefabs, background, PlayerStart, CameraBounds; spec §3). On Play this reads it through
    /// <see cref="LevelRuntime"/> and creates the runtime objects: the camera with its follow, Creampup,
    /// the HUD and the EventSystem, and puts Creampup at the PlayerStart (or resting at a campfire after
    /// a retry, Continue or fast travel). It never builds a level from ASCII.
    ///
    /// It never makes a second copy: if a camera, a Creampup or a HUD already exists, that one is used.
    /// Only one bootstrap per scene runs. One frame after starting it logs a short check
    /// (Creampups, cameras, audio listeners, camera following Creampup).
    /// </summary>
    public class LevelBootstrap : MonoBehaviour
    {
        [Tooltip("Camera background colour (the camera is made on Play).")]
        [SerializeField] Color skyColor = new Color(0.62f, 0.82f, 0.95f);

        public PlayerController Player { get; private set; }

        static LevelBootstrap active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active = null;

        void Start()
        {
            if (active != null && active != this)
            {
                Debug.LogWarning("LevelBootstrap: a second LevelBootstrap ('" + name + "') was found in the scene; only the first one runs.");
                return;
            }
            active = this;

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

            CameraFollow follow = SetUpCamera();
            if (GetComponent<FightMusic>() == null) gameObject.AddComponent<FightMusic>();

            // Coming from a paused game (Quit To Menu, then a new level) nothing may stay switched off.
            GameTimer.Paused = false;
            GameInput.SetGameplayEnabled(true);

            UIFactory.EnsureEventSystem();
            if (HUD.Instance == null) HUD.Create();
            if (PauseMenu.Instance == null && FindAnyObjectByType<PauseMenu>() == null)
            {
                GameObject pausePrefab = catalog.FindPrefab("PauseMenu");
                if (pausePrefab != null) Instantiate(pausePrefab).name = "PauseMenu";
                else Debug.LogWarning("LevelBootstrap: no PauseMenu prefab in the catalog. Run Tools > Cake Dog > Build All.");
            }

            Player = FindAnyObjectByType<PlayerController>();
            if (Player != null)
            {
                Debug.LogWarning("LevelBootstrap: a Creampup was already in the scene; using it instead of making another.");
                Player.TeleportTo(level.playerStart);
            }
            else
            {
                Player = PlayerFactory.Create(level.playerStart, catalog);
            }
            Player.RespawnPoint = level.playerStart;
            Player.KillY = level.levelBounds.yMin - 3f;

            bool campfireArrival = state != null && !string.IsNullOrEmpty(state.PendingArrivalCampfire);
            ArriveAtCampfire(state);
            if (state != null)
            {
                // Came through a door: stand in front of the matching door (a campfire arrival wins).
                string door = state.PendingArrivalDoor;
                state.PendingArrivalDoor = null;
                if (!campfireArrival) SceneDoor.ArriveAt(door, Player, level.levelBounds.center.x);
            }

            follow.Bounds = level.cameraBounds;
            follow.Target = Player.transform;
            follow.SnapToTarget();

            StartCoroutine(CheckNextFrame(follow));
        }

        void OnDestroy()
        {
            if (active == this) active = null;
        }

        /// <summary>
        /// Uses the camera already in the scene if there is one (a scene may carry its own), otherwise
        /// makes the game camera. Gives it the follow script once and keeps exactly one audio listener.
        /// </summary>
        CameraFollow SetUpCamera()
        {
            // Prefer a normal (visible, saved) camera; hidden leftovers are never used.
            Camera camera = null;
            foreach (Camera candidate in LiveInScenes<Camera>())
            {
                if (candidate.gameObject.hideFlags != HideFlags.None) continue;
                if (camera == null || candidate.CompareTag("MainCamera")) camera = candidate;
            }
            if (camera == null) camera = GameCamera.Create(skyColor);

            camera.orthographic = true;
            camera.orthographicSize = GameCamera.OrthographicSize;
            if (!camera.CompareTag("MainCamera")) camera.tag = "MainCamera";

            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null) follow = camera.gameObject.AddComponent<CameraFollow>();

            if (camera.GetComponent<AudioListener>() == null) camera.gameObject.AddComponent<AudioListener>();

            // Exactly one camera and one listener: switch off any other (for example a leftover from an
            // editor tool), so nothing draws over the game view.
            foreach (Camera other in LiveInScenes<Camera>())
            {
                if (other == camera) continue;
                other.enabled = false;
                Debug.LogWarning("LevelBootstrap: turned off an extra camera '" + other.name + "'.");
            }
            foreach (AudioListener listener in LiveInScenes<AudioListener>())
            {
                if (listener.gameObject == camera.gameObject) continue;
                listener.enabled = false;
                Debug.LogWarning("LevelBootstrap: turned off an extra audio listener on '" + listener.name + "'.");
            }
            return follow;
        }

        /// <summary>
        /// Enabled, active components of type T in the loaded scenes, including hidden ones (editor-only
        /// objects) that FindObjectsByType does not return.
        /// </summary>
        static List<T> LiveInScenes<T>() where T : Component
        {
            var live = new List<T>();
            foreach (T component in Resources.FindObjectsOfTypeAll<T>())
            {
                if (component == null || !component.gameObject.scene.IsValid() || !component.gameObject.activeInHierarchy) continue;
                if (component is Behaviour behaviour && !behaviour.enabled) continue;
                live.Add(component);
            }
            return live;
        }

        /// <summary>After a retry the game asks for Creampup to be resting at a campfire. Put him there.</summary>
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

        /// <summary>Logs how many Creampups, cameras and listeners exist, and whether the camera follows Creampup.</summary>
        IEnumerator CheckNextFrame(CameraFollow follow)
        {
            yield return null;

            int creampups = LiveInScenes<PlayerController>().Count;
            int cameras = LiveInScenes<Camera>().Count;
            int listeners = LiveInScenes<AudioListener>().Count;
            bool following = follow != null && Player != null && follow.Target == Player.transform && Camera.main == follow.GetComponent<Camera>();

            string report = "LevelBootstrap check: " + creampups + " Creampup(s), " + cameras + " camera(s), " +
                            listeners + " audio listener(s), camera follows Creampup: " + (following ? "yes" : "NO");
            if (creampups == 1 && cameras == 1 && listeners == 1 && following) Debug.Log(report);
            else Debug.LogError(report);
        }
    }
}
