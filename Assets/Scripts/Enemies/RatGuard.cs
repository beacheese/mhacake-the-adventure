using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Rat Guard (spec §4, §7; Castle Approach): HP 5. Patrols until Creampup comes near, then walks
    /// toward him holding a cracker shield that blocks punches and barks from the front. When close,
    /// it stops, glows (the telegraph) and lunges forward with its spear.
    ///
    /// The answer is to get behind it or above it: jump over it, dash through it (the dash is
    /// invincible), or pogo off its head (pogo is never blocked). It is slow to turn around
    /// (<see cref="turnDelay"/>), which leaves time for a couple of punches in its back, and the lunge
    /// ends in a recovery where it stands still.
    /// </summary>
    public class RatGuard : EnemyBase
    {
        protected override int ScorePoints(ScoreTable table) => table.ratGuard;

        enum Mode { Patrol, Chase, Turn, Telegraph, Lunge, Recover }

        const float BaseHalfWidth = 0.38f;
        /// <summary>Half the body width in tiles, grown with the elite scale (the Castle draws it 1.3x).</summary>
        float HalfWidth => BaseHalfWidth * Mathf.Abs(transform.localScale.x);
        const float Gravity = 30f;
        const float MaxFallSpeed = 20f;

        [Header("Rat Guard")]
        [SerializeField] float patrolSpeedPx = 18f;
        [SerializeField] float chaseSpeedPx = 30f;
        [Tooltip("1 = starts facing right, -1 = left.")]
        [SerializeField] int startFacing = -1;
        [Tooltip("Seconds it needs to turn around once Creampup is behind it. The forgiving part: 0 = turns at once.")]
        [SerializeField] float turnDelay = 0.6f;
        [Tooltip("Starts the lunge when Creampup is in front within this many tiles.")]
        [SerializeField] float lungeRange = 2.4f;
        [SerializeField] float lungeDistance = 1.8f;
        [SerializeField] float lungeTime = 0.22f;
        [Tooltip("Standing still after a lunge: the time to punish it (at attack rate 1).")]
        [SerializeField] float recoverTime = 0.8f;
        [Tooltip("Seconds between lunges at attack rate 1.")]
        [SerializeField] float attackCooldown = 1.8f;
        [Tooltip("Added to the zone's telegraph, so the lunge is easy to read.")]
        [SerializeField] float extraTelegraph = 0.15f;
        [SerializeField] int lungeDamage = 1;
        [Tooltip("A blocked punch pushes Creampup back this fast (tiles per second) for a moment.")]
        [SerializeField] float blockPushSpeed = 5f;
        [Tooltip("How long the block animation (shield up) shows after a frontal hit is blocked.")]
        [SerializeField] float blockAnimTime = 0.5f;

        [Header("Parts")]
        [Tooltip("Placeholder shield drawn in front of the rat. Delete it once the real art has a shield.")]
        [SerializeField] Transform shield;

        Mode mode;
        float modeTime;
        float nextAttackAt;
        float blockAnimUntil;
        bool grounded;
        float fallSpeed;
        float turnBlockedUntil;
        bool lungeHit;
        ContactFilter2D spearFilter;
        readonly List<Collider2D> spearHits = new List<Collider2D>();

        protected override void Awake()
        {
            spearFilter = new ContactFilter2D { useTriggers = false };
            spearFilter.SetLayerMask(LayerMask.GetMask(Layers.PlayerName));
            base.Awake();
        }

        protected override void ResetState()
        {
            facing = startFacing >= 0 ? 1 : -1;
            mode = Mode.Patrol;
            modeTime = 0f;
            nextAttackAt = Time.time + 0.8f;
            blockAnimUntil = 0f;
            grounded = false;
            fallSpeed = 0f;
            TelegraphGlow(false);
            Play("walk", true);
        }

        // --- Shield ---

        /// <summary>Punches and barks that come at its face are blocked. Pogo (from above) never is.</summary>
        int baseHealth = -1;

        /// <summary>
        /// The Rat Guard is the elite enemy: its HP and size come from the zone (difficulty.json eliteHealth and
        /// eliteScale): 6 HP in the Town, 10 HP and 1.3x bigger in the Castle.
        /// </summary>
        protected override void OnDifficultyChanged()
        {
            if (baseHealth < 0) baseHealth = maxHealth;
            bool unhurt = health <= 0 || health >= maxHealth;
            maxHealth = Difficulty != null && Difficulty.eliteHealth > 0 ? Difficulty.eliteHealth : baseHealth;
            if (unhurt || health > maxHealth) health = maxHealth;

            float scale = Difficulty != null && Difficulty.eliteScale > 0f ? Difficulty.eliteScale : 1f;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        protected override bool Blocks(HitInfo hit)
        {
            if (hit.kind != HitKind.Punch && hit.kind != HitKind.Bark) return false;
            float towardIt = hit.direction.x != 0f ? hit.direction.x : Position.x - hit.origin.x;
            return towardIt * facing < 0f; // travelling against the way it faces = into the shield
        }

        protected override void OnBlocked(HitInfo hit)
        {
            blockAnimUntil = Time.time + blockAnimTime;
            Play("block", true);
            Fx.Burst(Position + new Vector2(facing * 0.45f, 0.45f), new Color(0.95f, 0.88f, 0.7f), 5);

            // A blocked punch shoves Creampup back a little, so standing in front and mashing goes nowhere.
            if (hit.kind == HitKind.Punch && Player != null)
            {
                float away = Player.FeetPosition.x >= Position.x ? 1f : -1f;
                Player.SetForcedVelocityX(away * blockPushSpeed, 0.12f);
            }
        }

        protected override void OnHit(HitInfo hit)
        {
            // Hit in the back: start turning round (it still takes turnDelay).
            if (mode == Mode.Patrol || mode == Mode.Chase) StartTurnIfBehind();
        }

        // --- Behaviour ---

        protected override void Tick(float dt)
        {
            modeTime += dt;

            if (!grounded)
            {
                Fall(body.position, dt);
                return;
            }
            if (SlideFromKnockback(HalfWidth, dt)) return;

            PlayerController player = Player;
            bool near = player != null && player.State != PlayerState.Dead
                        && Mathf.Abs(player.FeetPosition.y - Position.y) <= 3f && PlayerWithin(aggroRange);
            aggroed = near || mode == Mode.Telegraph || mode == Mode.Lunge;
            float dx = player != null ? player.FeetPosition.x - Position.x : 0f;
            float dy = player != null ? player.FeetPosition.y - Position.y : 0f;

            switch (mode)
            {
                case Mode.Patrol:
                    Walk(patrolSpeedPx, dt, true);
                    if (near) SetMode(Mode.Chase);
                    break;

                case Mode.Chase:
                    if (!near)
                    {
                        SetMode(Mode.Patrol);
                        break;
                    }
                    if (StartTurnIfBehind()) break;
                    if (Mathf.Abs(dx) <= lungeRange && Mathf.Abs(dy) <= 1.2f && Time.time >= nextAttackAt)
                    {
                        SetMode(Mode.Telegraph);
                        break;
                    }
                    if (Mathf.Abs(dx) > 1.1f) Walk(chaseSpeedPx, dt, false);
                    break;

                case Mode.Turn:
                    if (dx * facing > 0.1f)
                    {
                        SetMode(Mode.Chase); // he came back round to the front
                        break;
                    }
                    if (modeTime >= turnDelay)
                    {
                        facing = -facing;
                        SetMode(Mode.Chase);
                    }
                    break;

                case Mode.Telegraph:
                    TelegraphGlow(true);
                    if (modeTime >= difficulty.telegraph + extraTelegraph)
                    {
                        TelegraphGlow(false);
                        lungeHit = false;
                        SetMode(Mode.Lunge);
                        AudioManager.Instance?.PlaySfx("rat_lunge");
                    }
                    break;

                case Mode.Lunge:
                    float speed = lungeDistance / Mathf.Max(0.05f, lungeTime);
                    if (!WallAhead(facing, HalfWidth) && !LedgeAhead(facing, HalfWidth)) StepAlongGround(facing * speed, dt);
                    SpearCheck();
                    if (modeTime >= lungeTime) SetMode(Mode.Recover);
                    break;

                case Mode.Recover:
                    if (modeTime >= recoverTime / Mathf.Max(0.1f, difficulty.attackRate))
                    {
                        nextAttackAt = Time.time + attackCooldown / Mathf.Max(0.1f, difficulty.attackRate);
                        SetMode(near ? Mode.Chase : Mode.Patrol);
                    }
                    break;
            }

            if (Time.time >= blockAnimUntil) Play(AnimationFor(mode));
        }

        bool StartTurnIfBehind()
        {
            PlayerController player = Player;
            if (player == null) return false;
            float dx = player.FeetPosition.x - Position.x;
            if (dx * facing >= -0.2f) return false;
            if (turnDelay <= 0f)
            {
                facing = -facing;
                return false;
            }
            SetMode(Mode.Turn);
            return true;
        }

        /// <summary>Walks the way it faces; on patrol it turns at walls and ledges, when chasing it just stops there.</summary>
        void Walk(float speedPx, float dt, bool turnAtEdges)
        {
            bool blocked = WallAhead(facing, HalfWidth) || LedgeAhead(facing, HalfWidth);
            if (blocked)
            {
                if (turnAtEdges && Time.time >= turnBlockedUntil)
                {
                    facing = -facing;
                    turnBlockedUntil = Time.time + 0.3f;
                }
                return;
            }

            float speed = speedPx / Tuning.PixelsPerUnit * difficulty.speed;
            if (!StepAlongGround(facing * speed, dt))
            {
                grounded = false;
                fallSpeed = 0f;
            }
        }

        /// <summary>The spear reaches about a tile in front of the rat while it lunges. Hits once per lunge.</summary>
        void SpearCheck()
        {
            if (lungeHit) return;
            var center = Position + new Vector2(facing * (HalfWidth + 0.45f), 0.4f);
            spearHits.Clear();
            if (Physics2D.OverlapBox(center, new Vector2(0.9f, 0.35f), 0f, spearFilter, spearHits) == 0) return;

            PlayerHealth health = Player != null ? Player.GetComponent<PlayerHealth>() : null;
            if (health != null && health.TakeDamage(lungeDamage, Position)) lungeHit = true;
        }

        void Fall(Vector2 feet, float dt)
        {
            fallSpeed = Mathf.Min(fallSpeed + Gravity * dt, MaxFallSpeed);
            float drop = fallSpeed * dt;
            if (GroundProbe.FindGround(new Vector2(feet.x, feet.y + 0.05f), drop + 0.05f, out float height, out _, feet.y + 0.05f))
            {
                grounded = true;
                fallSpeed = 0f;
                body.MovePosition(new Vector2(feet.x, height));
            }
            else
            {
                body.MovePosition(new Vector2(feet.x, feet.y - drop));
            }
        }

        void SetMode(Mode next)
        {
            mode = next;
            modeTime = 0f;
            if (next != Mode.Telegraph) TelegraphGlow(false);
        }

        static string AnimationFor(Mode mode)
        {
            switch (mode)
            {
                case Mode.Telegraph: return "telegraph";
                case Mode.Lunge: return "lunge";
                default: return "walk";
            }
        }

        protected override void Update()
        {
            base.Update();
            if (shield != null)
            {
                Vector3 p = shield.localPosition;
                shield.localPosition = new Vector3(Mathf.Abs(p.x) * facing, p.y, p.z);
            }
        }
    }
}
