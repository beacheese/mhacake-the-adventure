using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Bitter Beetle (spec §7): HP 5, a stationary turret. While Creampup is in range it turns to face
    /// him, glows (the telegraph), then fires a coffee bean straight at him, about every 2.6 s (a slow bean).
    /// Teaches dashing through bullets (the dash is invincible).
    /// </summary>
    public class BitterBeetle : EnemyBase
    {
        protected override int ScorePoints(ScoreTable table) => table.bitterBeetle;

        enum Mode { Idle, Telegraph, Recover }

        [Header("Bitter Beetle")]
        [Tooltip("Creampup must be within this many tiles left/right...")]
        [SerializeField] float rangeX = 8f;
        [Tooltip("...and this many tiles up/down.")]
        [SerializeField] float rangeY = 4f;
        [Tooltip("Seconds from one shot to the next at attack rate 1 (the telegraph is part of it).")]
        [SerializeField] float shotInterval = 2.6f;
        [SerializeField] float beanSpeedPx = 65f;

        const float HalfWidth = 0.45f;

        Mode mode;
        float modeTime;
        float nextShotAt;

        protected override void ResetState()
        {
            mode = Mode.Idle;
            modeTime = 0f;
            nextShotAt = Time.time + 0.5f;
            TelegraphGlow(false);
            Play("idle", true);
        }

        bool PlayerInRange()
        {
            PlayerController player = Player;
            if (player == null || player.State == PlayerState.Dead) return false;
            Vector2 d = player.FeetPosition - body.position;
            return Mathf.Abs(d.x) <= rangeX && Mathf.Abs(d.y) <= rangeY;
        }

        protected override void Tick(float dt)
        {
            modeTime += dt;
            SlideFromKnockback(HalfWidth, dt); // a punch shoves it back along the ground (never off a ledge)
            bool inRange = PlayerInRange();
            aggroed = inRange;
            if (inRange && Mode.Telegraph != mode) facing = Player.FeetPosition.x >= body.position.x ? 1 : -1;

            switch (mode)
            {
                case Mode.Idle:
                    if (inRange && Time.time >= nextShotAt) SetMode(Mode.Telegraph, "telegraph");
                    break;

                case Mode.Telegraph:
                    TelegraphGlow(true);
                    if (modeTime >= difficulty.telegraph)
                    {
                        TelegraphGlow(false);
                        Fire();
                        SetMode(Mode.Recover, "shoot");
                    }
                    break;

                case Mode.Recover:
                    if (modeTime >= 0.35f) SetMode(Mode.Idle, "idle");
                    break;
            }
        }

        void Fire()
        {
            Vector2 from = body.position + new Vector2(facing * 0.4f, 0.35f);
            Vector2 direction = PlayerCenter - from;
            if (direction.sqrMagnitude < 0.0001f) direction = new Vector2(facing, 0f);

            float speed = beanSpeedPx / Tuning.PixelsPerUnit * difficulty.speed;
            CoffeeBean.Spawn(from, direction.normalized, speed, contactDamage, Catalog);
            AudioManager.Instance?.PlaySfx("beetle_shoot");

            // The whole cycle (wait + telegraph) takes shotInterval at attack rate 1.
            float interval = shotInterval / Mathf.Max(0.1f, difficulty.attackRate);
            nextShotAt = Time.time + Mathf.Max(0.5f, interval - difficulty.telegraph);
        }

        void SetMode(Mode next, string animation)
        {
            mode = next;
            modeTime = 0f;
            Play(animation, true);
        }

        protected override void OnHit(HitInfo hit)
        {
            // A hit also cancels a shot that is winding up (the shove is applied in Tick).
            if (mode == Mode.Telegraph)
            {
                TelegraphGlow(false);
                SetMode(Mode.Idle, "idle");
                nextShotAt = Time.time + 0.6f;
            }
        }
    }
}
