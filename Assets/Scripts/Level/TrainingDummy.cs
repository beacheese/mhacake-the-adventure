using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A test target for the combat milestone. The passive version ('d' in a level map) just takes
    /// hits; the spiky version ('z') also hurts on touch, so damage, knockback, healing and death can
    /// be tested. Both come back when Brownie rests at a campfire. Replaced by real enemies in Milestone 3.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class TrainingDummy : MonoBehaviour, IDamageable, IRespawnable
    {
        const int MaxHealth = 8;
        const int DeathCrumbs = 2;

        int health;
        int contactDamage;
        SpriteRenderer sprite;
        Color baseColor;
        BoxCollider2D box;
        float flashUntil;
        float shakeUntil;
        Vector3 homePosition;
        PlayerHealth playerHealth;
        ContactFilter2D playerFilter;
        readonly System.Collections.Generic.List<Collider2D> overlaps = new System.Collections.Generic.List<Collider2D>();

        public bool BlocksRest => false;   // test objects never stop you resting
        public bool IsAlive => health > 0;
        public bool IsAggroed => false;
        public Vector2 Position => homePosition;

        public static TrainingDummy Spawn(bool spiky, Vector2 feetPosition, Transform parent)
        {
            var go = new GameObject(spiky ? "SpikyDummy" : "TrainingDummy");
            go.transform.SetParent(parent, false);
            go.transform.position = feetPosition;
            int layer = Layers.Enemy;
            if (layer >= 0) go.layer = layer;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.Box();
            renderer.sortingOrder = 5;
            renderer.color = spiky ? new Color(0.85f, 0.25f, 0.3f) : new Color(0.8f, 0.65f, 0.4f);
            go.transform.localScale = new Vector3(0.75f, 0.9f, 1f);

            var collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(1f, 1f);
            collider.offset = new Vector2(0f, 0.5f);

            var dummy = go.AddComponent<TrainingDummy>();
            dummy.contactDamage = spiky ? 1 : 0;
            return dummy;
        }

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            box = GetComponent<BoxCollider2D>();
            baseColor = sprite.color;
            homePosition = transform.position;
            health = MaxHealth;

            playerFilter = new ContactFilter2D { useTriggers = false };
            playerFilter.SetLayerMask(LayerMask.GetMask(Layers.PlayerName));
            EnemyRegistry.Register(this);
        }

        void OnDestroy()
        {
            EnemyRegistry.Unregister(this);
        }

        public HitResult ReceiveHit(HitInfo hit)
        {
            if (health <= 0) return HitResult.Ignored;

            health -= hit.damage;
            flashUntil = Time.time + 0.08f;
            shakeUntil = Time.time + 0.12f;
            HUD.Popup(transform.position + Vector3.up * 1.2f, "-" + hit.damage, Color.white);
            AudioManager.Instance?.PlaySfx("enemy_hit");

            if (health <= 0)
            {
                GameState.Instance?.AddCrumbs(DeathCrumbs);
                HUD.Popup(transform.position + Vector3.up * 0.8f, "+" + DeathCrumbs + " crumbs", new Color(1f, 0.88f, 0.6f));
                AudioManager.Instance?.PlaySfx("enemy_die");
                gameObject.SetActive(false);
            }
            return HitResult.Hit;
        }

        public void Respawn()
        {
            health = MaxHealth;
            transform.position = homePosition;
            sprite.color = baseColor;
            gameObject.SetActive(true);
        }

        void Update()
        {
            // White flash on a hit, and a little jitter.
            bool flashing = Time.time < flashUntil;
            sprite.color = flashing ? Color.white : baseColor;
            float jitter = Time.time < shakeUntil ? Mathf.Sin(Time.time * 90f) * 0.05f : 0f;
            transform.position = homePosition + new Vector3(jitter, 0f, 0f);
        }

        void FixedUpdate()
        {
            if (contactDamage <= 0 || health <= 0) return;

            if (playerHealth == null)
            {
                PlayerController player = PlayerController.Current;
                if (player == null) return;
                playerHealth = player.GetComponent<PlayerHealth>();
            }

            overlaps.Clear();
            Physics2D.OverlapBox(box.bounds.center, box.bounds.size, 0f, playerFilter, overlaps);
            if (overlaps.Count > 0) playerHealth.TakeDamage(contactDamage, homePosition);
        }
    }
}
