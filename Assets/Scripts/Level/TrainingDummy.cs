using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A test target (test room only). The passive version ('d' in the test map, prefab TrainingDummy)
    /// just takes hits; the spiky version ('z', prefab SpikyDummy) also hurts on touch, so damage,
    /// knockback, healing and death can be tested. Both come back when Creampup rests at a campfire.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class TrainingDummy : MonoBehaviour, IDamageable, IRespawnable
    {
        const int MaxHealth = 8;
        const int DeathCrumbs = 2;

        [Tooltip("Spiky dummies hurt on touch.")]
        [SerializeField] bool spiky;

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

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (sprite.sprite == null) sprite.sprite = SpriteFactory.Box();
            contactDamage = spiky ? 1 : 0;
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
