using UnityEngine;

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
    /// Its id (level + grid position) is stored in GameState, so a collected pickup stays gone after
    /// the campfire snapshot that includes it (and comes back if Brownie dies before resting).
    /// </summary>
    public class Pickup : MonoBehaviour
    {
        public const int CrumbValue = 2;
        const float CollectRadius = 0.7f;

        PickupKind kind;
        string id;
        Vector3 basePosition;
        float bobOffset;

        public static Pickup Spawn(PickupKind kind, string id, Vector2 tileCenter, AssetCatalog catalog, Transform parent)
        {
            string set = kind == PickupKind.Crumb ? "crumb" : kind == PickupKind.GoldenCherry ? "cherry" : "medicine";
            GameObject go = SpriteFactory.CreateAnimated(set, "Pickup_" + set, catalog, 2, "idle");
            go.transform.SetParent(parent, false);
            go.transform.position = tileCenter;
            int layer = Layers.Pickup;
            if (layer >= 0) go.layer = layer;

            // Crumbs are small; the others are drawn at full size.
            if (kind == PickupKind.Crumb) go.transform.localScale = new Vector3(0.6f, 0.6f, 1f);

            var pickup = go.AddComponent<Pickup>();
            pickup.kind = kind;
            pickup.id = id;
            pickup.basePosition = tileCenter;
            pickup.bobOffset = Random.value * 6.28f;
            return pickup;
        }

        void Update()
        {
            // A gentle bob.
            transform.position = basePosition + new Vector3(0f, Mathf.Sin(Time.time * 3f + bobOffset) * 0.06f, 0f);

            PlayerController player = PlayerController.Current;
            if (player == null || player.State == PlayerState.Dead) return;

            Vector2 center = player.FeetPosition + new Vector2(0f, 0.4f);
            if (Vector2.Distance(center, basePosition) > CollectRadius) return;

            Collect(player);
        }

        void Collect(PlayerController player)
        {
            GameState state = GameState.Instance;
            if (state == null) return;

            switch (kind)
            {
                case PickupKind.Crumb:
                    state.AddCrumbs(CrumbValue);
                    HUD.Popup(basePosition, "+" + CrumbValue, new Color(1f, 0.88f, 0.6f));
                    AudioManager.Instance?.PlaySfx("crumb_pickup", 1f, 0.08f);
                    break;

                case PickupKind.GoldenCherry:
                    state.AddGoldenCherries(1);
                    HUD.Popup(basePosition, "+1 golden cherry", new Color(1f, 0.82f, 0.25f));
                    AudioManager.Instance?.PlaySfx("cherry_pickup");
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
                    HUD.Popup(basePosition, "+1 medicine", new Color(0.6f, 1f, 0.65f));
                    AudioManager.Instance?.PlaySfx("pickup_medicine");
                    break;
            }

            state.MarkCollected(id);
            Destroy(gameObject);
        }
    }
}
