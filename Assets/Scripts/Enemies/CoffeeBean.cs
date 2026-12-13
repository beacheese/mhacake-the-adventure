using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// The Bitter Beetle's shot. Flies straight, hurts Creampup on contact (the dash passes through it
    /// unharmed) and stops at walls or after its range. Moves in FixedUpdate and checks overlaps by
    /// hand, like the bark wave, so it needs no Rigidbody.
    /// </summary>
    public class CoffeeBean : MonoBehaviour
    {
        const float Size = 0.35f;
        const float Range = 14f;

        Vector2 velocity;
        int damage;
        float travelled;
        ContactFilter2D filter;
        readonly List<Collider2D> hits = new List<Collider2D>();

        public static CoffeeBean Spawn(Vector2 position, Vector2 direction, float speed, int damage, AssetCatalog catalog)
        {
            GameObject go = SpriteFactory.CreateAnimated("bean", "CoffeeBean", catalog, SortOrder.Projectiles, "fly");
            go.transform.position = position;
            int layer = Layers.EnemyAttack;
            if (layer >= 0) go.layer = layer;
            go.GetComponent<SpriteRenderer>().flipX = direction.x < 0f;

            var bean = go.AddComponent<CoffeeBean>();
            bean.velocity = direction * speed;
            bean.damage = Mathf.Max(1, damage);
            return bean;
        }

        void Awake()
        {
            filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(LayerMask.GetMask(Layers.PlayerName, Layers.GroundName));
        }

        void FixedUpdate()
        {
            Vector2 step = velocity * Time.fixedDeltaTime;
            transform.position += (Vector3)step;
            travelled += step.magnitude;

            hits.Clear();
            Physics2D.OverlapBox(transform.position, new Vector2(Size, Size), 0f, filter, hits);
            foreach (Collider2D collider in hits)
            {
                if (collider.gameObject.layer == Layers.Ground)
                {
                    Destroy(gameObject);
                    return;
                }

                var health = collider.GetComponentInParent<PlayerHealth>();
                if (health != null && health.TakeDamage(damage, transform.position))
                {
                    Destroy(gameObject);
                    return;
                }
                // Creampup was invincible (dashing or flickering): the bean flies on through him.
            }

            if (travelled >= Range) Destroy(gameObject);
        }
    }
}
