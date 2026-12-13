using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// A licorice rope hanging from a ledge (spec §6: ropes, one-way shortcuts). Climbed like a
    /// ladder: the root carries a trigger box on the Climbable layer that PlayerController grabs. The
    /// root is the top anchor (put it in the empty column next to a ledge, at the ledge's surface
    /// height); the rope hangs <see cref="length"/> tiles down. Climbing to the top hops Creampup onto
    /// the ledge beside it.
    ///
    /// <b>Shortcut:</b> with <see cref="startsClosed"/> on, the rope is coiled at the top and can't be
    /// climbed until Creampup stands next to the anchor and presses E; it then drops and stays open for
    /// the rest of the game (opened shortcuts are kept in the progress that survives retries).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HangingRope : MonoBehaviour
    {
        [Tooltip("Tiles from the anchor to the rope's end (at least 2).")]
        [SerializeField] int length = 6;
        [Tooltip("Coiled at the top until Creampup drops it with E from up there (a one-way shortcut).")]
        [SerializeField] bool startsClosed;
        [Tooltip("Remembers that this shortcut was opened. Empty = made from the scene and position.")]
        [SerializeField] string shortcutId = "";
        [Tooltip("Creampup can drop it within this many tiles of the anchor.")]
        [SerializeField] float interactRange = 1.4f;
        [SerializeField] float dropTime = 0.4f;

        [Header("Parts (set by the setup tool)")]
        [SerializeField] SpriteRenderer top;
        [SerializeField] SpriteRenderer middle;
        [SerializeField] SpriteRenderer end;
        [SerializeField] SpriteRenderer prompt;

        BoxCollider2D zone;
        bool open;
        float shown;          // tiles of rope currently drawn (animates while dropping)
        bool started;

        public string Id => shortcutId;
        public bool IsOpen => open;
        public int Length => Mathf.Max(2, length);

        void Awake()
        {
            zone = GetComponent<BoxCollider2D>();
            zone.isTrigger = true;
            int layer = Layers.Climbable;
            if (layer >= 0) gameObject.layer = layer;
            if (string.IsNullOrEmpty(shortcutId))
            {
                Vector3 p = transform.position;
                shortcutId = SceneManager.GetActiveScene().name + ":rope:" + Mathf.FloorToInt(p.x) + "," + Mathf.RoundToInt(p.y);
            }
        }

        void Start()
        {
            started = true;
            GameState state = GameState.Instance;
            open = !startsClosed || (state != null && state.Progress.openedShortcuts.Contains(shortcutId));
            shown = open ? Length : 1f;
            ApplyZone();
            Layout(shown);
            if (prompt != null) prompt.enabled = false;
        }

        void Update()
        {
            if (open && shown < Length)
            {
                shown = Mathf.MoveTowards(shown, Length, Length / Mathf.Max(0.05f, dropTime) * Time.deltaTime);
                Layout(shown);
            }

            bool showPrompt = false;
            if (!open)
            {
                PlayerController player = PlayerController.Current;
                if (player != null && player.Grounded && player.CanAct)
                {
                    Vector2 d = player.FeetPosition - (Vector2)transform.position;
                    if (Mathf.Abs(d.x) <= interactRange && d.y >= -0.3f && d.y <= 1.2f)
                    {
                        showPrompt = true;
                        HUD.Hint("[E] Drop the rope");
                        if (GameInput.Interact.WasPressedThisFrame()) Open();
                    }
                }
            }
            if (prompt != null) prompt.enabled = showPrompt;
        }

        /// <summary>Drops the rope and remembers it for the rest of the game.</summary>
        public void Open()
        {
            if (open) return;
            open = true;
            ApplyZone();
            AudioManager.Instance?.PlaySfx("rope_drop");
            HUD.Say("A shortcut opened");

            GameState state = GameState.Instance;
            if (state != null && !state.Progress.openedShortcuts.Contains(shortcutId))
            {
                state.Progress.openedShortcuts.Add(shortcutId);
                state.NotifyChanged();
            }
        }

        void ApplyZone()
        {
            if (zone == null) zone = GetComponent<BoxCollider2D>();
            zone.size = new Vector2(LevelRuntime.LadderWidth, Length);
            zone.offset = new Vector2(0f, -Length / 2f);
            zone.enabled = open;
        }

        /// <summary>Top piece in the first cell, the end piece in the last, the middle tiled between.</summary>
        void Layout(float tiles)
        {
            tiles = Mathf.Max(1f, tiles);
            if (top != null) top.transform.localPosition = new Vector3(0f, -0.5f, 0f);

            float middleTiles = Mathf.Max(0f, tiles - 2f);
            if (middle != null)
            {
                middle.enabled = middleTiles > 0.01f;
                middle.drawMode = SpriteDrawMode.Tiled;
                middle.size = new Vector2(1f, Mathf.Max(0.01f, middleTiles));
                middle.transform.localPosition = new Vector3(0f, -1f - middleTiles / 2f, 0f);
            }
            if (end != null) end.transform.localPosition = new Vector3(0f, -Mathf.Max(1.5f, tiles - 0.5f), 0f);
        }

        void OnValidate()
        {
            length = Mathf.Max(2, length);
#if UNITY_EDITOR
            // Setting SpriteRenderer.size (or its draw mode) inside OnValidate makes Unity warn "SendMessage
            // cannot be called during Awake, CheckConsistency, or OnValidate", so the editor preview is
            // laid out right after the Inspector change instead. At runtime Start does the layout.
            if (Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall -= LayoutInEditor;
            UnityEditor.EditorApplication.delayCall += LayoutInEditor;
#endif
        }

#if UNITY_EDITOR
        /// <summary>In the editor, show the rope as it will look when open, and keep the climb box in step.</summary>
        void LayoutInEditor()
        {
            if (this == null || Application.isPlaying || started) return;
            Layout(startsClosed ? 1f : Length);
            var box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.isTrigger = true;
                box.size = new Vector2(LevelRuntime.LadderWidth, Length);
                box.offset = new Vector2(0f, -Length / 2f);
            }
        }
#endif

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = startsClosed ? new Color(1f, 0.6f, 0.2f, 0.9f) : new Color(0.9f, 0.3f, 0.6f, 0.9f);
            Vector3 p = transform.position;
            Gizmos.DrawLine(p, p + Vector3.down * Length);
            if (startsClosed) UnityEditor.Handles.Label(p + new Vector3(0.3f, 0.3f, 0f), "Shortcut (closed)");
        }
#endif
    }
}
