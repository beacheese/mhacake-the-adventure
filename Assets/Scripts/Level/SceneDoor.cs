using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A door to another scene (map character 'D'): the castle gate at the top of the Town, later the
    /// throne-room doors (spec §6, §9). Creampup stands in front of it and presses E: the door swaps to
    /// its open picture and SceneFlow loads <see cref="targetScene"/> with a fade.
    /// While the target scene is empty or not in Build Settings (the Castle comes in Milestone 4c), E
    /// only shows <see cref="notReadyMessage"/>. The root sits at the door's feet, in the middle.
    /// </summary>
    public class SceneDoor : MonoBehaviour
    {
        [Tooltip("Scene to load (by name, as in Build Settings). Empty = the door only shows the message below.")]
        [SerializeField] string targetScene = "";

        [SerializeField] string promptText = "[E] Enter the castle";

        [Tooltip("Shown on E while the target scene doesn't exist yet.")]
        [SerializeField] string notReadyMessage = "The door is shut.";

        [Tooltip("Creampup can use the door within this many tiles of its middle.")]
        [SerializeField] float useRange = 1.1f;

        [SerializeField] SpriteRenderer closedPicture;
        [SerializeField] SpriteRenderer openPicture;
        [SerializeField] SpriteRenderer prompt;

        bool used;

        /// <summary>
        /// The world order: a door whose Target Scene is left empty leads to the next scene after the one it
        /// is in (the castle gate in Outdoor → Castle, the throne-room door in the Castle → BossRoom).
        /// </summary>
        static string NextScene(string current)
        {
            switch (current)
            {
                case "Outdoor": return "Castle";
                case "Castle": return "BossRoom";
                default: return "";
            }
        }

        void Awake()
        {
            ShowOpen(false);
            if (prompt != null) prompt.enabled = false;

            if (string.IsNullOrEmpty(targetScene))
                targetScene = NextScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            if (targetScene == "BossRoom" && promptText == "[E] Enter the castle") promptText = "[E] Enter the throne room";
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
    }
}
