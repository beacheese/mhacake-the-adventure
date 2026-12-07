using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Soldier Ant (spec §7): HP 2, patrols back and forth, contact damage. It walks along the ground
    /// (flat, 45° slopes and pink platforms) and turns only at real walls (steeper than 45°) and real
    /// ledges (no ground within one tile below the next step). A punch shoves it back (never over a
    /// ledge). Teaches punching.
    /// </summary>
    public class SoldierAnt : EnemyBase
    {
        const float HalfWidth = 0.38f;
        const float Gravity = 30f;
        const float MaxFallSpeed = 20f;

        [Header("Soldier Ant")]
        [SerializeField] float walkSpeedPx = 30f;
        [Tooltip("1 = starts walking right, -1 = left.")]
        [SerializeField] int startFacing = -1;

        bool grounded;
        float fallSpeed;
        float turnBlockedUntil;

        public override bool Telegraphs => false; // it only patrols

        protected override void ResetState()
        {
            facing = startFacing >= 0 ? 1 : -1;
            grounded = false;
            fallSpeed = 0f;
            Play("walk", true);
        }

        protected override void Tick(float dt)
        {
            aggroed = PlayerWithin(aggroRange * 0.7f);

            if (!grounded)
            {
                Fall(body.position, dt);
                return;
            }

            if (SlideFromKnockback(HalfWidth, dt)) return;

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
