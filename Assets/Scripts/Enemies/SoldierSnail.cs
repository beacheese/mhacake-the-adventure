using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Soldier Snail (spec §7): HP 3, patrols back and forth, contact damage. It walks along the ground
    /// (flat, 45° slopes and pink platforms) and turns only at real walls (steeper than 45°) and real
    /// ledges (no ground within one tile below the next step). Teaches punching, and not mashing it.
    ///
    /// It never starts a fight. When a punch, pogo or bark hits it and it survives, it counter-attacks:
    /// it turns to face Creampup and winds up (attack frames 1-2, glowing, for the zone's telegraph
    /// time), then headbutts ~1.5 tiles forward (frames 3-4) and stands still for a short recovery.
    /// Hits during the counter still hurt it (it can die in the wind-up) but don't stop or shove it,
    /// so mashing punch gets you headbutted. The lunge only goes forward, so shooting from range or
    /// pogoing from above is the safe answer. A cooldown after each counter keeps hits from chaining
    /// counters, which leaves a window to finish it off.
    /// </summary>
    public class SoldierSnail : EnemyBase
    {
        protected override int ScorePoints(ScoreTable table) => table.soldierSnail;

        enum Mode { Patrol, WindUp, Lunge, Recover }

        const float HalfWidth = 0.425f; // half the 0.85-tile box (wall and ledge checks)
        const float Gravity = 30f;
        const float MaxFallSpeed = 20f;

        [Header("Soldier Snail")]
        [SerializeField] float walkSpeedPx = 20f;
        [Tooltip("1 = starts walking right, -1 = left.")]
        [SerializeField] int startFacing = -1;

        [Header("Counter-attack")]
        [Tooltip("How far (tiles) the headbutt lunges forward.")]
        [SerializeField] float lungeDistance = 1.5f;
        [Tooltip("Seconds the lunge takes at zone speed 1 (slower zones stretch it).")]
        [SerializeField] float lungeTime = 0.35f;
        [Tooltip("Standing still after the headbutt: the time to punish it.")]
        [SerializeField] float recoverTime = 0.5f;
        [Tooltip("After a counter ends, hits don't start another one for this long.")]
        [SerializeField] float counterCooldown = 1.5f;
        [SerializeField] int headbuttDamage = 1;

        Mode mode;
        float modeTime;
        float counterReadyAt;
        bool headbuttHit;
        bool grounded;
        float fallSpeed;
        float turnBlockedUntil;
        ContactFilter2D playerOnly;
        readonly List<Collider2D> headbuttHits = new List<Collider2D>();

        protected override void Awake()
        {
            playerOnly = new ContactFilter2D { useTriggers = false };
            playerOnly.SetLayerMask(LayerMask.GetMask(Layers.PlayerName));
            base.Awake();
        }

        protected override void ResetState()
        {
            facing = startFacing >= 0 ? 1 : -1;
            grounded = false;
            fallSpeed = 0f;
            counterReadyAt = 0f;
            SetMode(Mode.Patrol);
            Play("walk", true);
        }

        protected override void OnHit(HitInfo hit)
        {
            if (mode != Mode.Patrol)
            {
                knockUntil = 0f; // planted: hits during the counter don't shove it or stop it
                return;
            }
            if (health <= 0 || !grounded || Time.time < counterReadyAt) return;
            if (hit.kind != HitKind.Punch && hit.kind != HitKind.Pogo && hit.kind != HitKind.Bark) return;

            // Turn to face Creampup (where the hit came from if he is gone). The punch's shove still plays out.
            float targetX = Player != null ? Player.FeetPosition.x : hit.origin.x;
            float dx = targetX - Position.x;
            if (Mathf.Abs(dx) > 0.05f) facing = dx > 0f ? 1 : -1;
            SetMode(Mode.WindUp);
        }

        protected override void Tick(float dt)
        {
            modeTime += dt;

            if (!grounded)
            {
                Fall(body.position, dt);
                return;
            }

            switch (mode)
            {
                case Mode.Patrol:
                    aggroed = PlayerWithin(aggroRange * 0.7f);
                    if (SlideFromKnockback(HalfWidth, dt)) break;
                    Patrol(dt);
                    Play("walk");
                    break;

                case Mode.WindUp:
                {
                    aggroed = true;
                    SlideFromKnockback(HalfWidth, dt); // the shove from the hit that started it
                    TelegraphGlow(true);
                    float telegraph = Mathf.Max(0.05f, difficulty.telegraph);
                    ShowFrame("attack", modeTime < telegraph * 0.5f ? 0 : 1);
                    if (modeTime >= telegraph)
                    {
                        headbuttHit = false;
                        SetMode(Mode.Lunge);
                        AudioManager.Instance?.PlaySfx("snail_headbutt", 1f, 0.05f);
                    }
                    break;
                }

                case Mode.Lunge:
                {
                    aggroed = true;
                    float time = LungeSeconds;
                    if (!WallAhead(facing, HalfWidth) && !LedgeAhead(facing, HalfWidth))
                        StepAlongGround(facing * lungeDistance / time, dt);
                    ShowFrame("attack", modeTime < time * 0.5f ? 2 : 3);
                    HeadbuttCheck();
                    if (modeTime >= time) SetMode(Mode.Recover);
                    break;
                }

                case Mode.Recover:
                    // Head out for a moment, then back to the walk pose, standing still.
                    if (modeTime < recoverTime * 0.4f) ShowFrame("attack", 3);
                    else ShowFrame("walk", 0);
                    if (modeTime >= recoverTime)
                    {
                        counterReadyAt = Time.time + counterCooldown;
                        SetMode(Mode.Patrol);
                        Play("walk", true);
                    }
                    break;
            }
        }

        /// <summary>The lunge is the same distance in every zone; slower zones make it slower.</summary>
        float LungeSeconds => Mathf.Max(0.05f, lungeTime / Mathf.Max(0.1f, difficulty.speed));

        void SetMode(Mode next)
        {
            mode = next;
            modeTime = 0f;
            if (next != Mode.WindUp) TelegraphGlow(false);
        }

        void Patrol(float dt)
        {
            if (Time.time >= turnBlockedUntil && (WallAhead(facing, HalfWidth) || LedgeAhead(facing, HalfWidth)))
            {
                facing = -facing;
                turnBlockedUntil = Time.time + 0.2f; // no flip-flopping in a tight spot
            }

            float speed = walkSpeedPx / Tuning.PixelsPerUnit * difficulty.speed;
            if (!StepAlongGround(facing * speed, dt))
            {
                // Nothing under the next step (the ground was removed under it): fall.
                grounded = false;
                fallSpeed = 0f;
            }
        }

        /// <summary>
        /// The head reaches about 0.6 tiles in front of the snail's middle during the headbutt. It hurts
        /// even inside the touch grace after a hit (so mashing doesn't make the headbutt harmless). Once per lunge.
        /// </summary>
        void HeadbuttCheck()
        {
            if (headbuttHit) return;
            var center = Position + new Vector2(facing * 0.4f, 0.32f);
            headbuttHits.Clear();
            if (Physics2D.OverlapBox(center, new Vector2(0.55f, 0.5f), 0f, playerOnly, headbuttHits) == 0) return;

            PlayerHealth health = Player != null ? Player.GetComponent<PlayerHealth>() : null;
            if (health != null && health.TakeDamage(headbuttDamage, Position)) headbuttHit = true;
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
    }
}
