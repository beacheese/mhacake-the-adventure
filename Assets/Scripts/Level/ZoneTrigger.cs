using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A zone of a level (spec §6): the Dessert Forest, the Town and so on. When Creampup walks into
    /// its rectangle it shows the title card (only the first time in a run), switches the ambient loop
    /// and crossfades to the zone's background. Enemies placed inside it use its difficulty, unless an
    /// enemy has its own Difficulty Key.
    ///
    /// Leaving a zone changes nothing until Creampup is in another one, so gaps between zones are fine,
    /// and where two overlap the one he came from stays active (no flicker at the border).
    /// </summary>
    public class ZoneTrigger : RectArea
    {
        [Tooltip("Remembers that the title card was shown. Zones with the same id share it.")]
        [SerializeField] string zoneId = "meadow";
        [Tooltip("Title card text. Empty = no card.")]
        [SerializeField] string title = "DESSERT FOREST";
        [Tooltip("File name of the ambient loop in Assets/Audio/Ambient. Empty = silence.")]
        [SerializeField] string ambient = "ambient_meadow";
        [Tooltip("Key in difficulty.json for the enemies placed in this zone.")]
        [SerializeField] string difficultyKey = "meadow";
        [Tooltip("The background group in the scene to show here. Empty = leave the background as it is.")]
        [SerializeField] ParallaxGroup background;

        /// <summary>The zone Creampup is in, or null before he has entered one.</summary>
        public static ZoneTrigger Current { get; private set; }

        public string ZoneId => string.IsNullOrEmpty(zoneId) ? title : zoneId;
        public string Title => title;
        public string Ambient => ambient;
        public string DifficultyKey => difficultyKey;
        public ParallaxGroup Background => background;

        public override Color GizmoColor => new Color(1f, 0.55f, 0.85f, 0.9f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Start()
        {
            foreach (EnemyBase enemy in FindObjectsByType<EnemyBase>())
            {
                if (!string.IsNullOrEmpty(enemy.DifficultyKey)) continue;
                if (Bounds.Contains((Vector2)enemy.transform.position + new Vector2(0f, 0.1f)))
                    enemy.DifficultyKey = difficultyKey;
            }
        }

        void Update()
        {
            PlayerController player = PlayerController.Current;
            if (player == null || Current == this) return;

            Vector2 body = player.FeetPosition + new Vector2(0f, 0.5f);
            if (!Bounds.Contains(body)) return;
            if (Current != null && Current.Bounds.Contains(body)) return;
            Enter();
        }

        void Enter()
        {
            bool levelStart = Current == null;
            Current = this;

            // The first zone of a level is simply there; later ones crossfade.
            if (background != null) ParallaxGroup.ShowOnly(background, levelStart);
            AudioManager.Instance?.SetAmbient(ambient);

            GameState state = GameState.Instance;
            if (state != null && !string.IsNullOrEmpty(title) && !state.Progress.seenZones.Contains(ZoneId))
            {
                state.Progress.seenZones.Add(ZoneId);
                HUD.TitleCard(title);
            }

            Debug.Log("Zone: entered '" + title + "' (difficulty '" + difficultyKey + "', ambient '" + ambient + "').", this);
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

#if UNITY_EDITOR
        protected override void OnDrawGizmos()
        {
            base.OnDrawGizmos();
            Rect rect = Bounds;
            UnityEditor.Handles.Label(new Vector3(rect.xMin + 0.3f, rect.yMax - 0.3f, 0f), "Zone: " + title);
        }
#endif
    }
}
