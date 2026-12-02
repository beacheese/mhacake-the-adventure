using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CakeDog
{
    /// <summary>
    /// A checkpoint: a giant birthday candle in a cupcake (spec section 5).
    /// Touch an unlit one to light it (counts as a rest). Press E at a lit one to rest: hearts and
    /// medicine refill, progress is saved, regular enemies respawn, and this becomes the respawn point.
    /// </summary>
    public class Campfire : MonoBehaviour
    {
        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public bool Lit { get; private set; }

        /// <summary>Where Brownie's feet go when he rests or arrives here.</summary>
        public Vector2 FeetPosition => new Vector2(transform.position.x, transform.position.y - 0.5f);

        GameObject visual;
        CombatTuning tuning;
        bool busy;
        RestMenu menu;

        public static Campfire Spawn(Vector2 tileCenter, CampfireInfo info, AssetCatalog catalog, Transform parent)
        {
            GameObject go = SpriteFactory.CreateAnimated("campfire", "Campfire_" + info.id, catalog, 1, "unlit");
            go.transform.SetParent(parent, false);
            go.transform.position = tileCenter;

            var fire = go.AddComponent<Campfire>();
            fire.Id = info.id;
            fire.DisplayName = info.name;
            fire.visual = go;
            fire.tuning = Tuning.Combat;

            GameState state = GameState.Instance;
            fire.Lit = state != null && state.litCampfires.Contains(info.id);
            SpriteFactory.Play(go, fire.Lit ? "lit" : "unlit");
            return fire;
        }

        void Update()
        {
            PlayerController player = PlayerController.Current;
            if (player == null || busy) return;
            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health != null && health.IsDead) return;

            float dx = Mathf.Abs(player.FeetPosition.x - FeetPosition.x);
            float dy = Mathf.Abs(player.FeetPosition.y - FeetPosition.y);
            if (dy > 1.5f) return;

            if (!Lit)
            {
                if (dx <= tuning.campfireTouchRadius && player.CanAct) Light(player);
                return;
            }

            if (dx <= tuning.campfireRestRadius && player.CanAct && player.Grounded)
            {
                HUD.Hint("[E] Rest at " + DisplayName);
                if (GameInput.Interact.WasPressedThisFrame()) TryRest(player);
            }
        }

        // --- Lighting ---

        void Light(PlayerController player)
        {
            Lit = true;
            SpriteFactory.Play(visual, "lit");
            AudioManager.Instance?.PlaySfx("campfire_light");

            player.PlayYay();
            HUD.Banner("CANDLE LIT");

            // Lighting counts as a rest.
            ApplyRest(player);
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

        /// <summary>Heal, refill, save, respawn enemies and set the respawn point.</summary>
        void ApplyRest(PlayerController player)
        {
            GameState state = GameState.Instance;
            if (state == null) return;

            state.hearts = state.maxHearts;
            state.medicine = state.medicineCapacity;
            state.SaveSnapshot(SceneManager.GetActiveScene().name, Id);
            state.NotifyChanged();

            EnemyRegistry.RespawnAll();
            player.RespawnPoint = FeetPosition;
        }

        void OnDestroy()
        {
            if (menu != null) menu.Close();
        }
    }
}
