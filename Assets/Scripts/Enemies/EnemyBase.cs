using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// What every regular enemy shares (spec §3, §7): health, contact damage, a white flash when hit,
    /// a glow while telegraphing an attack, a puff and crumbs when defeated, and coming back when
    /// Creampup rests at a campfire. Each enemy reads its difficulty values (speed, attack rate,
    /// telegraph length) from difficulty.json by <see cref="DifficultyKey"/>.
    ///
    /// The body is a kinematic Rigidbody2D with a trigger box on the Enemy layer: enemies move
    /// themselves (subclasses call <c>body.MovePosition</c>) and never push or block Creampup.
    /// Everything is set up in Awake from serialized fields, so the same component works when spawned
    /// from code and when placed as a prefab.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable, IRespawnable
    {
        static readonly int FlashId = Shader.PropertyToID("_Flash");

        [Header("Enemy")]
        [SerializeField] protected int maxHealth = 2;
        [SerializeField] protected int contactDamage = 1;
        [SerializeField] protected int crumbDrop = 3;

        [Tooltip("Key in difficulty.json (meadow, cave, approach, castle_hall). Empty = the default.")]
        [SerializeField] protected string difficultyKey = "";

        [Tooltip("Within this many tiles of Creampup the enemy notices him (attacks, counts as aggroed).")]
        [SerializeField] protected float aggroRange = 6f;

        [Tooltip("A punch pushes this enemy back. On for normal enemies; elite enemies and bosses turn it off.")]
        [SerializeField] protected bool punchKnockback = true;

        [Tooltip("How far (tiles) a punch pushes the enemy away from Creampup.")]
        [SerializeField] protected float knockbackDistance = 0.8f;

        [Tooltip("Seconds the shove takes.")]
        [SerializeField] protected float knockbackTime = 0.15f;

        [Tooltip("After being hit, touching the enemy does no damage for this long.")]
        [SerializeField] protected float touchGraceAfterHit = 0.4f;

        static AssetCatalog catalog;
        protected static AssetCatalog Catalog
        {
            get
            {
                if (catalog == null) catalog = Resources.Load<AssetCatalog>("AssetCatalog");
                return catalog;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => catalog = null;

        protected Rigidbody2D body;
        protected BoxCollider2D box;
        protected SpriteRenderer sprite;
        protected Animator animator;
        protected DifficultyValues difficulty;

        protected Vector2 home;
        protected int health;
        protected int facing = 1;
        protected bool aggroed;

        float flashUntil;
        float telegraphGlow;
        float touchHarmlessUntil;

        // Dying: the die animation plays with colliders off, then the puff and crumbs.
        bool dying;
        float dieEndsAt;
        Vector2 deathCenter;
        Collider2D[] colliders;

        /// <summary>Knockback in progress: velocity and when it ends. Each enemy applies it in its own way.</summary>
        protected Vector2 knockVelocity;
        protected float knockUntil;
        protected bool Knocked => Time.time < knockUntil;
        MaterialPropertyBlock block;
        string currentAnimation;
        PlayerHealth playerHealth;
        ContactFilter2D playerFilter;
        readonly List<Collider2D> overlaps = new List<Collider2D>();

        public bool IsAlive => health > 0;
        public bool IsAggroed => IsAlive && aggroed;
        public bool BlocksRest => true;
        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;

        /// <summary>The values in use right now (what Tick reads).</summary>
        public DifficultyValues Difficulty => difficulty;

        /// <summary>Points for defeating this enemy, from score.json. Each enemy returns its own entry.</summary>
        protected virtual int ScorePoints(ScoreTable table) => 0;

        /// <summary>False for enemies with no attack warning, so their telegraph value is never used.</summary>
        public virtual bool Telegraphs => true;

        /// <summary>The difficulty.json key this enemy uses. Setting it reloads the values.</summary>
        public string DifficultyKey
        {
            get => difficultyKey;
            set
            {
                difficultyKey = value;
                difficulty = DifficultyConfig.Get(value);
                OnDifficultyChanged();
            }
        }

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            animator = GetComponentInChildren<Animator>();

            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.freezeRotation = true;
            box.isTrigger = true;
            colliders = GetComponentsInChildren<Collider2D>(true);

            Material flash = Catalog != null ? Catalog.FlashMaterial : null;
            if (flash != null && sprite != null) sprite.sharedMaterial = flash;
            block = new MaterialPropertyBlock();

            playerFilter = new ContactFilter2D { useTriggers = false };
            playerFilter.SetLayerMask(LayerMask.GetMask(Layers.PlayerName));

            home = transform.position;
            difficulty = DifficultyConfig.Get(difficultyKey);
            OnDifficultyChanged();
            health = maxHealth;
            EnemyRegistry.Register(this);
            ResetState();
        }

        protected virtual void OnDestroy()
        {
            EnemyRegistry.Unregister(this);
        }

        // --- What each enemy fills in ---

        /// <summary>Movement and attacks for one physics step. Only called while alive.</summary>
        protected abstract void Tick(float dt);

        /// <summary>Back to the starting behaviour (after spawning and when respawning).</summary>
        protected abstract void ResetState();

        /// <summary>Called when the difficulty values are (re)loaded: in Awake and when a zone assigns its key. Elites change HP and size here.</summary>
        protected virtual void OnDifficultyChanged() { }

        /// <summary>Called after a hit lands (and before death is checked). Knockback, interrupts.</summary>
        protected virtual void OnHit(HitInfo hit) { }

        /// <summary>True if this hit is stopped by a shield (no damage, no sugar). The rat guard's cracker shield.</summary>
        protected virtual bool Blocks(HitInfo hit) => false;

        /// <summary>Called when <see cref="Blocks"/> stopped a hit.</summary>
        protected virtual void OnBlocked(HitInfo hit) { }

        // --- Loop ---

        protected virtual void Update()
        {
            if (dying && Time.time >= dieEndsAt)
            {
                FinishDeath();
                return;
            }
            if (sprite == null) return;

            float amount = Time.time < flashUntil ? 1f : telegraphGlow;
            sprite.GetPropertyBlock(block);
            block.SetFloat(FlashId, amount);
            sprite.SetPropertyBlock(block);
            sprite.flipX = facing < 0;
        }

        protected virtual void FixedUpdate()
        {
            if (!IsAlive) return;
            Tick(Time.fixedDeltaTime);
            DoContactDamage();
        }

        void DoContactDamage()
        {
            if (contactDamage <= 0 || Time.time < touchHarmlessUntil) return;

            overlaps.Clear();
            Physics2D.OverlapBox(box.bounds.center, box.bounds.size, 0f, playerFilter, overlaps);
            if (overlaps.Count == 0) return;

            if (playerHealth == null && PlayerController.Current != null)
                playerHealth = PlayerController.Current.GetComponent<PlayerHealth>();
            if (playerHealth != null) playerHealth.TakeDamage(contactDamage, Position);
        }

        // --- Damage, death, respawn ---

        public HitResult ReceiveHit(HitInfo hit)
        {
            if (!IsAlive) return HitResult.Ignored;

            if (Blocks(hit))
            {
                OnBlocked(hit);
                return HitResult.Blocked;
            }

            health -= hit.damage;
            flashUntil = Time.time + 0.1f;
            AudioManager.Instance?.PlaySfx("enemy_hit", 1f, 0.08f);

            // Every hit makes the enemy harmless to touch for a moment, and a punch shoves a normal
            // enemy away from Creampup, so a hit never turns into an accidental touch.
            // Bark, bombs and pogo never push; elites and bosses (punchKnockback off) are never pushed.
            touchHarmlessUntil = Time.time + touchGraceAfterHit;
            if (punchKnockback && hit.kind == HitKind.Punch && knockbackDistance > 0f && knockbackTime > 0f)
            {
                float away = Position.x >= hit.origin.x ? 1f : -1f;
                knockVelocity = new Vector2(away * knockbackDistance / knockbackTime, 0f);
                knockUntil = Time.time + knockbackTime;
            }

            OnHit(hit);

            if (health <= 0) Die();
            return HitResult.Hit;
        }

        /// <summary>
        /// Out of the fight at once: no more Tick (AI), contact damage or hits, colliders off. Then the
        /// "die" animation plays where it stands, if the enemy has one, and only after it the puff and
        /// the crumbs come out and the enemy is hidden until a rest brings it back.
        /// </summary>
        protected virtual void Die()
        {
            health = 0;
            aggroed = false;
            telegraphGlow = 0f;
            knockUntil = 0f;
            AudioManager.Instance?.PlaySfx("enemy_die");

            deathCenter = box.bounds.center; // read before the box is turned off
            SetCollidersEnabled(false);

            // Points at the moment of the kill (a respawned enemy gives them again).
            ScoreTable.Award(ScorePoints(ScoreTable.Get()), deathCenter + Vector2.up * 0.6f);

            float length = ClipLength("die");
            if (length > 0f)
            {
                dying = true;
                dieEndsAt = Time.time + length;
                Play("die", true);
            }
            else
            {
                FinishDeath();
            }
        }

        void FinishDeath()
        {
            dying = false;
            DropTable.Puff(deathCenter, Catalog);
            DropTable.DropCrumbs(deathCenter, crumbDrop, Catalog);
            gameObject.SetActive(false);
        }

        void SetCollidersEnabled(bool enabled)
        {
            if (colliders == null) return;
            foreach (Collider2D collider in colliders)
            {
                if (collider != null) collider.enabled = enabled;
            }
        }

        public void Respawn()
        {
            // Rested while it was still dying: it still gives its puff and crumbs first.
            if (dying) FinishDeath();
            SetCollidersEnabled(true);
            health = maxHealth;
            aggroed = false;
            flashUntil = 0f;
            telegraphGlow = 0f;
            knockUntil = 0f;
            touchHarmlessUntil = 0f;
            currentAnimation = null;
            transform.position = home;
            body.position = home;
            gameObject.SetActive(true);
            ResetState();
        }

        // --- Helpers for subclasses ---

        protected PlayerController Player => PlayerController.Current;

        /// <summary>Middle of Creampup's body (his feet are at the bottom).</summary>
        protected Vector2 PlayerCenter => Player != null ? Player.FeetPosition + new Vector2(0f, 0.35f) : Position;

        /// <summary>True if Creampup exists, is alive, and is within <paramref name="range"/> world units.</summary>
        protected bool PlayerWithin(float range)
        {
            PlayerController player = Player;
            if (player == null || player.State == PlayerState.Dead) return false;
            return Vector2.Distance(player.FeetPosition, Position) <= range;
        }

        /// <summary>Plays an animation unless it is already playing.</summary>
        protected void Play(string animation, bool restart = false)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            if (!restart && animation == currentAnimation) return;
            animator.speed = 1f;
            animator.Play(animation, 0, 0f);
            currentAnimation = animation;
        }

        /// <summary>
        /// Shows one frame (0-based) of an animation and holds it: the animator stops advancing until
        /// the next <see cref="Play"/>. For attacks whose frames follow the enemy's own timers.
        /// </summary>
        protected void ShowFrame(string animation, int frame)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            string key = animation + "#" + frame;
            if (key == currentAnimation) return;
            int frames = FrameCount(animation);
            animator.speed = 0f;
            animator.Play(animation, 0, (Mathf.Clamp(frame, 0, frames - 1) + 0.5f) / frames);
            currentAnimation = key;
        }

        /// <summary>Seconds an animation's clip lasts, or 0 if the animator has no such state.</summary>
        protected float ClipLength(string animation)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return 0f;
            if (!animator.HasState(0, Animator.StringToHash(animation))) return 0f;
            string suffix = "_" + animation;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name.EndsWith(suffix)) return clip.length;
            }
            return 0f;
        }

        /// <summary>How many frames an animation's clip has (its clip is &lt;set&gt;_&lt;animation&gt;). 1 if unknown.</summary>
        protected int FrameCount(string animation)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return 1;
            string suffix = "_" + animation;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                // The generator adds a closing key one frame after the last one, so length * rate = frames.
                if (clip != null && clip.name.EndsWith(suffix))
                    return Mathf.Max(1, Mathf.RoundToInt(clip.length * clip.frameRate));
            }
            return 1;
        }

        // --- Walking on the ground (shared by the snail's patrol and the beetle's knockback) ---

        /// <summary>A wall (steeper than 45°) right in front, for a walker this wide (half-width in tiles).</summary>
        protected bool WallAhead(int direction, float halfWidth)
        {
            return GroundProbe.WallAhead(Position + new Vector2(0f, 0.3f), direction, halfWidth + 0.08f);
        }

        /// <summary>No ground within one tile below the spot just ahead (a slope going down still counts as ground).</summary>
        protected bool LedgeAhead(int direction, float halfWidth)
        {
            Vector2 feet = Position;
            var probe = new Vector2(feet.x + direction * (halfWidth + 0.05f), feet.y + 0.5f);
            return !GroundProbe.FindGround(probe, 1.5f, out _, out _, feet.y + 0.05f);
        }

        /// <summary>
        /// Moves sideways by <paramref name="vx"/> for one step, following the ground up and down
        /// slopes and onto pink platforms. Returns false (and doesn't move) if there is no ground there.
        /// </summary>
        protected bool StepAlongGround(float vx, float dt)
        {
            Vector2 feet = Position;
            float nextX = feet.x + vx * dt;
            if (!GroundProbe.FindGround(new Vector2(nextX, feet.y + 0.6f), 1.2f, out float height, out _, feet.y + 0.05f))
                return false;
            body.MovePosition(new Vector2(nextX, height));
            return true;
        }

        /// <summary>
        /// Applies the knockback to a walker: slides along the ground away from the hit, but stops
        /// at a wall or a ledge, so a punch never knocks an enemy into a pit. Returns true while sliding.
        /// </summary>
        protected bool SlideFromKnockback(float halfWidth, float dt)
        {
            if (!Knocked) return false;
            int direction = knockVelocity.x >= 0f ? 1 : -1;
            if (WallAhead(direction, halfWidth) || LedgeAhead(direction, halfWidth) || !StepAlongGround(knockVelocity.x, dt))
                knockUntil = 0f;
            return true;
        }

        /// <summary>A pulsing glow while an attack is being telegraphed. Call each step; pass false to stop.</summary>
        protected void TelegraphGlow(bool on)
        {
            telegraphGlow = on ? 0.25f + 0.35f * (0.5f + 0.5f * Mathf.Sin(Time.time * 30f)) : 0f;
        }
    }
}
