using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Creampup's shot (the bark), drawn as the cherry bullet (Art/Items/bullet.png). Flies straight,
    /// hits the first enemy (2 damage) or wall it meets, and fades out after its range. Moves in FixedUpdate and checks
    /// overlaps by hand, so it needs no Rigidbody.
    /// </summary>
    public class BarkWave : MonoBehaviour
    {
        const float HalfWidth = 0.35f;
        const float HalfHeight = 0.25f;

        int damage;
        int direction;
        float speed;
        float remainingRange;
        ContactFilter2D filter;
        readonly System.Collections.Generic.List<Collider2D> hits = new System.Collections.Generic.List<Collider2D>();

        public static BarkWave Spawn(Vector2 position, int direction, int damage, AssetCatalog catalog)
        {
            var go = new GameObject("BarkWave");
            go.transform.position = position;
            int layer = Layers.PlayerAttack;
            if (layer >= 0) go.layer = layer;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = SortOrder.Projectiles;
            renderer.sprite = catalog != null ? catalog.FindSprite("bullet") : null;
            if (renderer.sprite == null)
            {
                Debug.LogWarning("BarkWave: no 'bullet' sprite in the catalog. Run Tools > Cake Dog > Build All.");
                renderer.sprite = SpriteFactory.Box();
                go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            }
            renderer.flipX = direction < 0;

            var wave = go.AddComponent<BarkWave>();
            CombatTuning tuning = Tuning.Combat;
            wave.damage = damage;
            wave.direction = direction;
            wave.speed = tuning.barkSpeedPx / Tuning.PixelsPerUnit;
            wave.remainingRange = tuning.barkRangePx / Tuning.PixelsPerUnit;
            return wave;
        }

        void Awake()
        {
            filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(LayerMask.GetMask(Layers.EnemyName, Layers.GroundName));
        }

        void FixedUpdate()
        {
            float step = speed * Time.fixedDeltaTime;
            transform.position += new Vector3(direction * step, 0f, 0f);
            remainingRange -= step;

            hits.Clear();
            Physics2D.OverlapBox(transform.position, new Vector2(HalfWidth * 2f, HalfHeight * 2f), 0f, filter, hits);
            foreach (Collider2D collider in hits)
            {
                if (collider.gameObject.layer == Layers.Ground)
                {
                    Pop();
                    return;
                }

                IDamageable target = collider.GetComponentInParent<IDamageable>();
                if (target == null) continue;

                HitResult result = target.ReceiveHit(new HitInfo
                {
                    damage = damage,
                    kind = HitKind.Bark,
                    origin = transform.position,
                    direction = new Vector2(direction, 0f)
                });

                if (result != HitResult.Ignored)
                {
                    if (result == HitResult.Hit) CameraFollow.Shake(Tuning.Combat.shakeAmount * 0.5f, Tuning.Combat.shakeTime);
                    if (result == HitResult.Blocked) AudioManager.Instance?.PlaySfx("shield_block");
                    Pop();
                    return;
                }
            }

            if (remainingRange <= 0f) Destroy(gameObject);
        }

        void Pop()
        {
            Destroy(gameObject);
        }
    }
}
