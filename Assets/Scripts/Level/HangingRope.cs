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
            SizeClimbBox(zone, Length);
            if (zone.enabled != open) zone.enabled = open;
        }

        // The setters below only assign when the value changes. In the editor a redraw that changes
        // nothing then leaves a saved scene clean (no new prefab overrides, no "modified" mark).

        static void SizeClimbBox(BoxCollider2D box, int length)
        {
            var size = new Vector2(LevelRuntime.LadderWidth, length);
            var offset = new Vector2(0f, -length / 2f);
            if (box.size != size) box.size = size;
            if (box.offset != offset) box.offset = offset;
        }

        static void SetLocalY(Transform t, float y)
        {
            var p = new Vector3(0f, y, 0f);
            if (t.localPosition != p) t.localPosition = p;
        }

        /// <summary>Top piece in the first cell, the end piece in the last, the middle tiled between.</summary>
        void Layout(float tiles)
        {
            tiles = Mathf.Max(1f, tiles);
            if (top != null) SetLocalY(top.transform, -0.5f);

            float middleTiles = Mathf.Max(0f, tiles - 2f);
            if (middle != null)
            {
                bool visible = middleTiles > 0.01f;
                if (middle.enabled != visible) middle.enabled = visible;
                if (middle.drawMode != SpriteDrawMode.Tiled) middle.drawMode = SpriteDrawMode.Tiled;
                var size = new Vector2(1f, Mathf.Max(0.01f, middleTiles));
                if (middle.size != size) middle.size = size;
                SetLocalY(middle.transform, -1f - middleTiles / 2f);
            }
            if (end != null) SetLocalY(end.transform, -Mathf.Max(1.5f, tiles - 0.5f));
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
        /// <summary>
        /// Draws the rope in the editor as it starts on Play (coiled if closed) and keeps the climb box in
        /// step. The level baker calls this right after setting the length, before the scene is saved,
        /// so the saved scene already holds the final layout and the delayed OnValidate redraw that
        /// follows changes nothing.
        /// </summary>
        public void RedrawInEditor()
        {
            if (this == null || Application.isPlaying || started) return;
            Layout(startsClosed ? 1f : Length);
            var box = GetComponent<BoxCollider2D>();
            if (box != null)
            {
                if (!box.isTrigger) box.isTrigger = true;
                SizeClimbBox(box, Length);
            }
        }

        void LayoutInEditor() => RedrawInEditor();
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
