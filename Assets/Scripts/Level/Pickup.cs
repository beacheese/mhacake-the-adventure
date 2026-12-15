using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    public enum PickupKind
    {
        Crumb,
        GoldenCherry,
        Medicine
    }

    /// <summary>
    /// A crumb, golden cherry or medicine bottle lying in the level. Walk into it to collect it.
    /// Its id (level + grid cell) is stored in GameState, so a collected pickup stays gone after
    /// the campfire snapshot that includes it (and comes back if Creampup dies before resting).
    ///
    /// Built as a prefab by the setup tool (Docs/Art/ITEMS.md): the root holds this component and a
    /// trigger circle on the Pickup layer; the "Visual" child holds the sprite and <see cref="PickupBob"/>
    /// (bob, tilt, glow), so the bob never moves the pickup itself. Crumbs pick one of three sprites.
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        public const int CrumbValue = 2;
        const float CollectRadius = 0.7f;

        [SerializeField] PickupKind kind = PickupKind.Crumb;
        [Tooltip("Crumbs pick one of these at random.")]
        [SerializeField] Sprite[] variants;
        [SerializeField] SpriteRenderer visual;

        string id;

        /// <summary>The collected-pickup id for the pickup in this grid cell of this level.</summary>
        public static string MakeId(string levelName, int x, int y) => levelName + ":" + x + "," + y;

        /// <summary>Sets the id before the first frame (used when spawned from a level map).</summary>
        public void Init(string pickupId)
        {
            id = pickupId;
        }

        void Awake()
        {
            if (visual != null && variants != null && variants.Length > 0)
                visual.sprite = variants[Random.Range(0, variants.Length)];
        }

        void Start()
        {
            if (!string.IsNullOrEmpty(id)) return;

            // Placed by hand in a scene: the id comes from the scene and the cell it sits in.
            Vector3 p = transform.position;
            id = MakeId(SceneManager.GetActiveScene().name, Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
            GameState state = GameState.Instance;
            if (state != null && state.IsCollected(id)) Destroy(gameObject);
        }

        void Update()
        {
            PlayerController player = PlayerController.Current;
            if (player == null || player.State == PlayerState.Dead) return;

            Vector2 center = player.FeetPosition + new Vector2(0f, 0.4f);
            if (Vector2.Distance(center, transform.position) > CollectRadius) return;

            Collect(player);
        }

        void Collect(PlayerController player)
        {
            GameState state = GameState.Instance;
            if (state == null) return;
            Vector2 position = transform.position;
            ScoreTable score = ScoreTable.Get();

            switch (kind)
            {
                case PickupKind.Crumb:
                    state.AddCrumbs(CrumbValue);
                    HUD.Popup(position, "+" + CrumbValue, new Color(1f, 0.88f, 0.6f));
                    ScoreTable.Award(score.crumb, position);
                    AudioManager.Instance?.PlaySfx("crumb_pickup", 1f, 0.08f);
                    break;

                case PickupKind.GoldenCherry:
                    state.AddGoldenCherries(1);
                    ScoreTable.Award(score.goldenCherry, position);
                    HUD.Popup(position, "+1 golden cherry", new Color(1f, 0.82f, 0.25f));
                    AudioManager.Instance?.PlaySfx("cherry_pickup");
                    Fx.Sparkle(position, 1.5f);
                    Fx.Burst(position, new Color(0.97f, 0.81f, 0.23f), 16);
                    if (player.CanAct) player.PlayYay();
                    break;

                case PickupKind.Medicine:
                    // A bottle refills one flask; with full flasks it stays where it is for later.
                    if (state.medicine >= state.medicineCapacity)
                    {
                        HUD.Hint("Medicine flasks are full");
                        return;
                    }
                    state.medicine++;
                    state.NotifyChanged();
                    HUD.Popup(position, "+1 medicine", new Color(0.6f, 1f, 0.65f));
                    ScoreTable.Award(score.medicine, position);
                    AudioManager.Instance?.PlaySfx("pickup_medicine");
                    Fx.Burst(position, new Color(0.5f, 0.84f, 0.5f), 10);
                    break;
            }

            state.MarkCollected(id);
            Destroy(gameObject);
        }
    }
}
