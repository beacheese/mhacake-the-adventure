using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// A checkpoint: a giant birthday candle in a cupcake (spec section 5).
    /// Touch an unlit one to light it: it becomes the respawn point, nothing else changes (no heal,
    /// no refill, sugar kept, enemies stay as they are). Press E at a lit one to rest: hearts and
    /// medicine refill, progress is saved, regular enemies respawn, and this becomes the respawn point.
    ///
    /// Built as a prefab by the setup tool (Docs/Art/OBJECTS.md): the root sits at the candle's feet,
    /// the "Visual" child plays unlit / ignite (12 fps once) / lit (10 fps loop), the pink glow pulses
    /// behind the flame while lit, and a world-space "E" prompt shows when Creampup can rest.
    /// Id and name are set per instance in the Inspector, or by the spawner from campfires.json.
    /// </summary>
    public class Campfire : MonoBehaviour
    {
        [SerializeField] string campfireId = "";
        /// <summary>The prefab's name: counts as "not set", so a known id can fill in its real name.</summary>
        const string DefaultName = "Campfire";

        [Tooltip("Shown in the rest prompt and the travel list. Empty (or \"Campfire\") = the name of this id in campfires.json.")]
        [SerializeField] string displayName = DefaultName;

        [Header("Art (set by the setup tool)")]
        [SerializeField] SpriteStripPlayer visual;
        [SerializeField] SpriteRenderer glow;
        [SerializeField] SpriteRenderer prompt;
        [SerializeField] Sprite unlitSprite;
        [SerializeField] Sprite[] igniteFrames;
        [SerializeField] Sprite[] litFrames;
        [SerializeField] float igniteFps = 12f;
        [SerializeField] float litFps = 10f;

        public string Id => campfireId;
        public string DisplayName => displayName;
        public bool Lit { get; private set; }

        /// <summary>Where the candle stands (the root sits at its feet).</summary>
        public Vector2 FeetPosition => transform.position;

        /// <summary>Where Creampup sits when he arrives here: just left of the candle, facing it.</summary>
        public Vector2 RestPosition => FeetPosition + new Vector2(-1.1f, 0f);

        CombatTuning tuning;
        bool busy;
        RestMenu menu;
        float glowPhase;

        /// <summary>Sets id and name before the first frame (used when spawned from a level map).</summary>
        public void Init(CampfireInfo info)
        {
            campfireId = info.id;
            displayName = info.name;
        }

        void Awake()
        {
            // Dragged into a scene by hand with no id: use the scene and the cell it stands in, so it
            // lights and saves on its own. Init (or a value typed in the Inspector) wins.
            if (string.IsNullOrEmpty(campfireId))
            {
                Vector3 p = transform.position;
                campfireId = SceneManager.GetActiveScene().name + ":fire:" + Mathf.FloorToInt(p.x) + "," + Mathf.FloorToInt(p.y);
            }

            // Placed by hand with only its id typed in: the name comes from campfires.json.
            if (string.IsNullOrEmpty(displayName) || displayName == DefaultName)
            {
                CampfireInfo info = CampfireDirectory.FindById(campfireId);
                if (info != null && !string.IsNullOrEmpty(info.name)) displayName = info.name;
            }
        }

        void Start()
        {
            tuning = Tuning.Combat;
            GameState state = GameState.Instance;
            Lit = state != null && state.litCampfires.Contains(campfireId);

            if (visual != null)
            {
                if (Lit) visual.Play(litFrames, litFps, true);
                else visual.Show(unlitSprite);
            }
            if (glow != null) glow.enabled = Lit;
            if (prompt != null) prompt.enabled = false;
            glowPhase = Random.value * 6f;
        }

        void Update()
        {
            PulseGlow();
            bool showPrompt = false;

            PlayerController player = PlayerController.Current;
            if (player != null && !busy && tuning != null)
            {
                PlayerHealth health = player.GetComponent<PlayerHealth>();
                bool alive = health == null || !health.IsDead;

                float dx = Mathf.Abs(player.FeetPosition.x - FeetPosition.x);
                float dy = Mathf.Abs(player.FeetPosition.y - FeetPosition.y);
                if (alive && dy <= 1.5f)
                {
                    if (!Lit)
                    {
                        if (dx <= tuning.campfireTouchRadius && player.CanAct) Light(player);
                    }
                    else if (dx <= tuning.campfireRestRadius && player.CanAct && player.Grounded)
                    {
                        showPrompt = true;
                        HUD.Hint("[E] Rest at " + DisplayName);
                        if (GameInput.Interact.WasPressedThisFrame()) TryRest(player);
                    }
                }
            }

            if (prompt != null) prompt.enabled = showPrompt;
        }

        /// <summary>The glow breathes: scale 0.95-1.05 and a little alpha (OBJECTS.md).</summary>
        void PulseGlow()
        {
            if (glow == null || !glow.enabled) return;
            float wave = Mathf.Sin(Time.time * 2.2f + glowPhase);
            float scale = 1f + 0.05f * wave;
            glow.transform.localScale = new Vector3(scale, scale, 1f);
            Color c = glow.color;
            c.a = 0.85f + 0.15f * wave;
            glow.color = c;
        }

        // --- Lighting ---

        void Light(PlayerController player)
        {
            Lit = true;
            if (visual != null) visual.Play(igniteFrames, igniteFps, false, () => visual.Play(litFrames, litFps, true));
            if (glow != null) glow.enabled = true;
            AudioManager.Instance?.PlaySfx("campfire_light");

            Vector2 flame = FeetPosition + new Vector2(0f, 2.1f);
            Fx.Sparkle(flame, 1.5f);
            Fx.Burst(flame, new Color(1f, 0.6f, 0.8f), 14);

            player.PlayYay();
            HUD.Banner("CANDLE LIT");

            // Lighting only makes this the checkpoint (your change, Dec 7): Retry comes back here with the
            // crumbs and pickups you have now. No heal, no refill, sugar kept, enemies not respawned;
            // press E to rest for those.
            GameState state = GameState.Instance;
            if (state != null)
            {
                state.SaveSnapshot(SceneManager.GetActiveScene().name, Id);
                state.NotifyChanged();
            }
            player.RespawnPoint = RestPosition;
        }

        // --- Resting ---

        void TryRest(PlayerController player)
        {
            float radius = tuning.restBlockRadiusTiles;
            if (EnemyRegistry.AnyBlockingRest(player.FeetPosition, radius))
            {
                HUD.Say("You can't rest with enemies nearby");
                return;
            }
            StartCoroutine(RestRoutine(player));
        }

        IEnumerator RestRoutine(PlayerController player)
        {
            busy = true;
            if (prompt != null) prompt.enabled = false;

            float facing = Mathf.Sign(FeetPosition.x - player.FeetPosition.x);
            player.EnterRest(facing == 0f ? player.Facing : (int)facing);
            AudioManager.Instance?.PlaySfx("campfire_rest");

            // The screen dims, the rest takes effect at the darkest moment, then it clears.
            float half = tuning.restDimSeconds / 2f;
            yield return HUD.DimTo(0.6f, half);
            ApplyRest(player);
            yield return HUD.DimTo(0f, half);

            menu = RestMenu.Open(DisplayName, false);
            menu.StandChosen += player.StandUp;
            menu.TravelChosen += () => HUD.Say("Fast travel arrives in Milestone 6");

            while (player != null && player.State == PlayerState.Rest) yield return null;

            menu.Close();
            menu = null;
            busy = false;
        }

        /// <summary>Heal, refill medicine, empty sugar, save, respawn enemies and set the respawn point.</summary>
        void ApplyRest(PlayerController player)
        {
            GameState state = GameState.Instance;
            if (state == null) return;

            state.hearts = state.maxHearts;
            state.medicine = state.medicineCapacity;
            state.sugar = 0; // sugar never carries over a rest (spec §5)
            state.SaveSnapshot(SceneManager.GetActiveScene().name, Id);
            state.NotifyChanged();

            EnemyRegistry.RespawnAll();
            player.RespawnPoint = RestPosition;
        }

        void OnDestroy()
        {
            if (menu != null) menu.Close();
        }
    }
}
