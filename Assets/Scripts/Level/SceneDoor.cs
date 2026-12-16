using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// A door to another scene (map character 'D'). Creampup stands in front of it and presses E: the door
    /// swaps to its open picture and SceneFlow loads <see cref="targetScene"/> with a fade. In the new scene
    /// he appears in front of the door whose <see cref="DoorId"/> equals this door's
    /// <see cref="arriveAtDoorId"/>, facing into the room; with no such door, at the PlayerStart.
    /// Dying never uses doors: Retry still goes to the last campfire.
    ///
    /// Fields left empty in the Inspector are filled from <see cref="ApplyDefaults"/> on Play, so the doors
    /// already placed need no scene edit:
    /// <list type="bullet">
    /// <item>Outdoor: "town_gate" → Castle, arriving at "castle_entrance".</item>
    /// <item>Castle, the door near the PlayerStart: "castle_entrance" → Outdoor, arriving at "town_gate",
    /// "[E] Back to town".</item>
    /// <item>Castle, any other door: "castle_end" → BossRoom.</item>
    /// </list>
    /// A door in any other scene with an empty Target Scene only shows <see cref="notReadyMessage"/>.
    /// The root sits at the door's feet, in the middle.
    /// </summary>
    public class SceneDoor : MonoBehaviour
    {
        const string DefaultPrompt = "[E] Enter the castle";

        [Tooltip("This door's name, so a door in another scene can lead here. Empty = filled on Play (see the class notes).")]
        [SerializeField] string doorId = "";

        [Tooltip("Scene to load (by name, as in Build Settings). Empty = filled on Play for Outdoor and Castle doors.")]
        [SerializeField] string targetScene = "";

        [Tooltip("Door Id in the target scene where Creampup appears. Empty or no match = the PlayerStart.")]
        [SerializeField] string arriveAtDoorId = "";

        [SerializeField] string promptText = DefaultPrompt;

        [Tooltip("Shown on E while the target scene is empty or not in Build Settings.")]
        [SerializeField] string notReadyMessage = "The door is shut.";

        [Tooltip("Creampup can use the door within this many tiles of its middle.")]
        [SerializeField] float useRange = 1.1f;

        [Tooltip("Arriving through this door: Creampup stands this many tiles from its middle, on the room's side.")]
        [SerializeField] float arriveStepOut = 1.2f;

        [Tooltip("Castle only: a door this close (tiles, sideways) to the PlayerStart is the entrance back to the Town.")]
        [SerializeField] float entranceRange = 8f;

        [Tooltip("Throne-room door only: where Mr. Maneki stands (tiles to the left) when the scene has none placed by hand.")]
        [SerializeField] float manekiOffset = 3.5f;

        [SerializeField] SpriteRenderer closedPicture;
        [SerializeField] SpriteRenderer openPicture;
        [SerializeField] SpriteRenderer prompt;

        bool used;

        public string DoorId => doorId;

        void Awake()
        {
            ShowOpen(false);
            if (prompt != null) prompt.enabled = false;
            ApplyDefaults();
        }

        /// <summary>Fills the empty fields for the doors of the submission build (Outdoor ↔ Castle → BossRoom).</summary>
        void ApplyDefaults()
        {
            switch (SceneManager.GetActiveScene().name)
            {
                case "Outdoor":
                    Fill("town_gate", "Castle", "castle_entrance", null);
                    break;
                case "Castle":
                    if (NearPlayerStart()) Fill("castle_entrance", "Outdoor", "town_gate", "[E] Back to town");
                    else Fill("castle_end", "BossRoom", "", "[E] Enter the throne room");
                    break;
            }
        }

        void Fill(string id, string target, string arriveAt, string promptForDoor)
        {
            if (string.IsNullOrEmpty(doorId)) doorId = id;
            if (string.IsNullOrEmpty(targetScene)) targetScene = target;
            if (string.IsNullOrEmpty(arriveAtDoorId)) arriveAtDoorId = arriveAt;
            if (promptForDoor != null && (string.IsNullOrEmpty(promptText) || promptText == DefaultPrompt)) promptText = promptForDoor;
        }

        bool NearPlayerStart()
        {
            PlayerStart start = FindAnyObjectByType<PlayerStart>();
            return start != null && Mathf.Abs(start.transform.position.x - transform.position.x) <= entranceRange;
        }

        void Start()
        {
            // The throne-room door: Mr. Maneki waits a few steps before it, unless one was placed by hand.
            if (targetScene != "BossRoom" || FindAnyObjectByType<MrManeki>() != null) return;
            AssetCatalog catalog = AssetCatalog.Load();
            GameObject prefab = catalog != null ? catalog.FindPrefab("MrManeki") : null;
            if (prefab == null) return;
            GameObject maneki = Instantiate(prefab, transform.position + new Vector3(-manekiOffset, 0f, 0f), Quaternion.identity);
            maneki.name = "MrManeki";
        }

        void Update()
        {
            bool showPrompt = false;
            PlayerController player = PlayerController.Current;
            if (player != null && !used && !SceneFlow.IsTransitioning)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                bool alive = health == null || !health.IsDead;
                Vector2 offset = player.FeetPosition - (Vector2)transform.position;
                if (alive && player.CanAct && Mathf.Abs(offset.x) <= useRange && Mathf.Abs(offset.y) <= 1f)
                {
                    showPrompt = true;
                    HUD.Hint(promptText);
                    if (GameInput.Interact.WasPressedThisFrame()) Use();
                }
            }
            if (prompt != null) prompt.enabled = showPrompt;
        }

        void Use()
        {
            if (!SceneReady())
            {
                HUD.Say(notReadyMessage, 2.5f);
                return;
            }

            used = true;
            ShowOpen(true);
            AudioManager.Instance?.PlaySfx("door_open");
            if (GameState.Instance != null) GameState.Instance.PendingArrivalDoor = arriveAtDoorId;
            SceneFlow.Instance.LoadScene(targetScene);
        }

        bool SceneReady()
        {
            return !string.IsNullOrEmpty(targetScene) && SceneFlow.Instance != null
                   && Application.CanStreamedLevelBeLoaded(targetScene);
        }

        void ShowOpen(bool open)
        {
            if (closedPicture != null) closedPicture.enabled = !open || openPicture == null;
            if (openPicture != null) openPicture.enabled = open;
        }

        /// <summary>
        /// Puts Creampup in front of the door with this id, on the side toward <paramref name="roomCenterX"/>,
        /// facing into the room. False (he stays at the PlayerStart) if the scene has no such door.
        /// </summary>
        public static bool ArriveAt(string id, PlayerController player, float roomCenterX)
        {
            if (string.IsNullOrEmpty(id) || player == null) return false;
            foreach (SceneDoor door in FindObjectsByType<SceneDoor>())
            {
                if (door.doorId != id) continue;
                Vector2 doorFeet = door.transform.position;
                int facing = roomCenterX >= doorFeet.x ? 1 : -1;
                Vector2 feet = doorFeet + new Vector2(facing * door.arriveStepOut, 0f);
                player.TeleportTo(feet);
                player.RespawnPoint = feet;
                player.SetFacing(facing);
                return true;
            }
            Debug.LogWarning("SceneDoor: no door with Door Id '" + id + "' in " + SceneManager.GetActiveScene().name + "; starting at the PlayerStart.");
            return false;
        }
    }
}
