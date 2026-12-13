using UnityEngine;

namespace CakeDog
{
    /// <summary>One crumb flying from a defeated enemy to Creampup.</summary>
    public class CrumbDrop : MonoBehaviour
    {
        const float PopTime = 0.25f;
        const float FlySpeed = 14f;

        Vector2 velocity;
        float age;

        public static void Spawn(Vector2 position, int index, int count, AssetCatalog catalog)
        {
            var go = new GameObject("CrumbDrop");
            go.transform.position = position + Vector2.up * 0.4f;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = SortOrder.Fx;
            string[] variants = { "item_crumb_a", "item_crumb_b", "item_crumb_c" };
            renderer.sprite = catalog != null ? catalog.FindSprite(variants[Random.Range(0, variants.Length)]) : null;
            if (renderer.sprite == null) renderer.sprite = SpriteFactory.Box();

            // Fan the crumbs out in a little fountain.
            float spread = count > 1 ? (index / (float)(count - 1) - 0.5f) : 0f;
            var drop = go.AddComponent<CrumbDrop>();
            drop.velocity = new Vector2(spread * 5f, 5f + Random.value * 1.5f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            PlayerController player = PlayerController.Current;

            if (age < PopTime || player == null)
            {
                velocity.y -= 25f * dt;
                transform.position += (Vector3)(velocity * dt);
                if (player == null && age > 3f) Destroy(gameObject);
                return;
            }

            Vector2 target = player.FeetPosition + new Vector2(0f, 0.4f);
            Vector2 to = target - (Vector2)transform.position;
            float step = FlySpeed * dt;
            if (to.magnitude <= step + 0.05f)
            {
                GameState.Instance?.AddCrumbs(1);
                AudioManager.Instance?.PlaySfx("crumb_pickup", 0.6f, 0.1f);
                Destroy(gameObject);
                return;
            }
            transform.position += (Vector3)(to.normalized * step);
        }
    }
}
