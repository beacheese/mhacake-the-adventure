using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Mercenary Bee (spec §7): HP 2. Hovers around its spawn point in a sine wave. When Creampup is
    /// near, it glows (the telegraph), then swoops at the spot where he was when the glow started,
    /// so moving away dodges it. At the end of the swoop it hangs still for a moment (a window to hit
    /// it), then flies back and hovers until it can attack again.
    /// Flies through terrain. Teaches shooting.
    /// </summary>
    public class MercenaryBee : EnemyBase
    {
        protected override int ScorePoints(ScoreTable table) => table.mercenaryBee;

        enum Mode { Hover, Telegraph, Swoop, Pause, Return }

        [Header("Mercenary Bee")]
        [SerializeField] float swoopSpeedPx = 100f;
        [SerializeField] float returnSpeedPx = 50f;
        [Tooltip("Seconds between swoops at attack rate 1.")]
        [SerializeField] float attackCooldown = 3.5f;
        [Tooltip("Seconds the bee hangs still at the end of a swoop before flying back: a window to hit it.")]
        [SerializeField] float swoopEndPause = 0.5f;
        [SerializeField] float hoverWidth = 1.2f;
        [SerializeField] float hoverBob = 0.35f;

        /// <summary>The bee's position is the bottom of its sprite; its body is about this far above.</summary>
        const float BodyHeight = 0.4f;

        Mode mode;
        float modeTime;
        float hoverTime;
        float nextAttackAt;
        Vector2 target;

        protected override void ResetState()
        {
            mode = Mode.Hover;
            modeTime = 0f;
            hoverTime = Random.value * 10f;
            nextAttackAt = Time.time + 1f;
            TelegraphGlow(false);
            Play("fly", true);
        }

        Vector2 HoverPoint(float t)
        {
            return home + new Vector2(Mathf.Sin(t * 0.9f) * hoverWidth, Mathf.Sin(t * 2.3f) * hoverBob);
        }

        protected override void Tick(float dt)
        {
            modeTime += dt;
            Vector2 position = body.position;
            float speedScale = difficulty.speed;
            aggroed = mode == Mode.Telegraph || mode == Mode.Swoop || PlayerWithin(aggroRange);

            // Knocked back by a hit: drift away from Creampup, then fly back to the hover path.
            if (Knocked)
            {
                body.MovePosition(position + knockVelocity * dt);
                return;
            }

            switch (mode)
            {
                case Mode.Hover:
                {
                    hoverTime += dt * speedScale;
                    Vector2 next = HoverPoint(hoverTime);
                    if (Mathf.Abs(next.x - position.x) > 0.001f) facing = next.x > position.x ? 1 : -1;
                    body.MovePosition(next);

                    if (Time.time >= nextAttackAt && PlayerWithin(aggroRange))
                    {
                        // Aim at where Creampup is now; the swoop goes there even if he moves.
                        target = PlayerCenter - new Vector2(0f, BodyHeight);
                        facing = target.x >= position.x ? 1 : -1;
                        SetMode(Mode.Telegraph, "telegraph");
                    }
                    break;
                }

                case Mode.Telegraph:
                    TelegraphGlow(true);
                    if (modeTime >= difficulty.telegraph)
                    {
                        TelegraphGlow(false);
                        SetMode(Mode.Swoop, "swoop");
                        AudioManager.Instance?.PlaySfx("bee_swoop");
                    }
                    break;

                case Mode.Swoop:
                {
                    float step = swoopSpeedPx / Tuning.PixelsPerUnit * speedScale * dt;
                    Vector2 next = Vector2.MoveTowards(position, target, step);
                    body.MovePosition(next);
                    if ((next - target).sqrMagnitude < 0.0025f || modeTime > 3f) SetMode(Mode.Pause, "fly");
                    break;
                }

                case Mode.Pause:
                    // Hangs where the swoop ended (still hurts on touch), then heads home.
                    body.MovePosition(position);
                    if (modeTime >= swoopEndPause) SetMode(Mode.Return, "fly");
                    break;

                case Mode.Return:
                {
                    Vector2 goal = HoverPoint(hoverTime);
                    float step = returnSpeedPx / Tuning.PixelsPerUnit * speedScale * dt;
                    Vector2 next = Vector2.MoveTowards(position, goal, step);
                    if (Mathf.Abs(goal.x - position.x) > 0.01f) facing = goal.x > position.x ? 1 : -1;
                    body.MovePosition(next);
                    if ((next - goal).sqrMagnitude < 0.01f)
                    {
                        nextAttackAt = Time.time + attackCooldown / Mathf.Max(0.1f, difficulty.attackRate);
                        SetMode(Mode.Hover, "fly");
                    }
                    break;
                }
            }
        }

        void SetMode(Mode next, string animation)
        {
            mode = next;
            modeTime = 0f;
            Play(animation, true);
        }

        protected override void OnHit(HitInfo hit)
        {
            // A hit breaks off the attack; the knockback itself is applied in Tick.
            TelegraphGlow(false);
            // After the knockback it flies back to its hover path (instead of jumping there).
            if (mode != Mode.Return) SetMode(Mode.Return, "fly");

            // Bees also get a little lift, so they float up and away rather than only sideways.
            if (Knocked) knockVelocity.y = 2f;
        }
    }
}
