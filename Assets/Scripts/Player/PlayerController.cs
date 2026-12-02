using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CakeDog
{
    /// <summary>
    /// Brownie's movement: walk, fixed-height jump plus one double jump (coyote time, jump buffer),
    /// dash with invincibility, ladder climbing, and dropping through pink one-way platforms with Down.
    /// Combat states (attack, shoot, heal, hurt, die, yay, rest) exist as placeholders: in the editor
    /// and development builds the number keys 1-8 play them and 0 revives Brownie. Real combat
    /// arrives in Milestone 2.
    ///
    /// Physics runs in FixedUpdate. Gravity is applied by hand (gravityScale is 0) so each state
    /// controls it exactly. All values come from tuning.json (see <see cref="PlayerTuning"/>).
    ///
    /// Pink one-way platforms are trigger boxes that physics never collides with. Standing on them,
    /// landing on them and dropping through them is decided here, in one place
    /// (<see cref="FindPlatformSupport"/>), so there is nothing to disagree and nothing to flicker.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        const float GroundCheckDistance = 0.06f;
        const float LadderGrabDownReach = 0.15f;
        const float StickToGroundSpeed = -0.5f;

        /// <summary>
        /// Landing assist: when Brownie comes down (or ends a dash) with his feet inside a pink
        /// platform, at most this far below its top, he is put on top of it.
        /// </summary>
        const float OneWaySnapReach = 0.3f;

        /// <summary>
        /// Brownie stands this far above a pink platform's top (about 1/3 pixel). Standing exactly on
        /// it put his feet level with the top edge of any solid tile beside the platform, and physics
        /// then treated that tile's corner as a wall.
        /// </summary>
        const float PlatformStandOffset = 0.02f;

        /// <summary>Brownie's centre must be this close to a ladder's middle to grab it.</summary>
        const float LadderGrabMaxOffset = 0.4f;

        /// <summary>Safety limit: a platform Brownie dropped through counts again after this long at most.</summary>
        const float DropThroughTimeout = 0.6f;

        public PlayerStateMachine Machine { get; } = new PlayerStateMachine();
        public PlayerState State => Machine.Current;

        /// <summary>1 = facing right, -1 = facing left.</summary>
        public int Facing { get; private set; } = 1;
        public bool Grounded { get; private set; }
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;

        /// <summary>True while hits must be ignored (the dash). Hurt flicker joins this in Milestone 2.</summary>
        public bool Invincible => State == PlayerState.Dash;

        /// <summary>Where Brownie reappears after falling out of the level.</summary>
        public Vector2 RespawnPoint { get; set; }

        /// <summary>Falling below this height respawns Brownie (stand-in for pits until Milestone 3).</summary>
        public float KillY { get; set; } = -50f;

        PlayerTuning tuning;
        Rigidbody2D rb;
        BoxCollider2D box;
        Animator animator;
        SpriteRenderer spriteRenderer;

        // Tuning converted to world units.
        float walkSpeed, groundAccel, groundDecel, airAccel;
        float gravity, maxFallSpeed, jumpVelocity, airJumpVelocity, dashSpeed, climbSpeed;

        // Input samples taken in Update and used in FixedUpdate.
        Vector2 move;
        float jumpPressedAt = -10f;
        float dashPressedAt = -10f;
        float downPressedAt = -10f;
        bool downHeld;

        // Timers and flags.
        float lastGroundedAt = -10f;
        float lastDashStartAt = -10f;
        float dashEndsAt;
        int dashDirection = 1;
        bool airDashAvailable = true;
        bool airJumpAvailable = true;
        float grabBlockedUntil;
        float timedStateEndsAt;

        // Pink platforms.
        bool onPlatform;          // standing on a pink platform this step (not solid ground)
        bool platformsIgnored;    // true while climbing: ladders pass through platforms
        readonly HashSet<Collider2D> droppingThrough = new HashSet<Collider2D>();
        readonly List<Collider2D> platformBuffer = new List<Collider2D>();
        float dropEndsAt;

        string currentAnimation;
        readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();

        ContactFilter2D groundFilter;
        ContactFilter2D ladderFilter;
        ContactFilter2D platformFilter;
        readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[8];
        readonly List<Collider2D> overlapBuffer = new List<Collider2D>();

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();

            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            tuning = Tuning.Player;
            ApplyTuning();

            // Solid ground only; pink platforms are handled by FindPlatformSupport.
            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(LayerMask.GetMask(Layers.GroundName));
            ladderFilter = new ContactFilter2D { useTriggers = true };
            ladderFilter.SetLayerMask(LayerMask.GetMask(Layers.ClimbableName));
            platformFilter = new ContactFilter2D { useTriggers = true };
            platformFilter.SetLayerMask(LayerMask.GetMask(Layers.OneWayName));

            CacheClipLengths();
            RespawnPoint = rb.position;
        }

        void ApplyTuning()
        {
            const float px = Tuning.PixelsPerUnit;
            walkSpeed = tuning.walkSpeedPx / px;
            groundAccel = tuning.groundAccelPx / px;
            groundDecel = tuning.groundDecelPx / px;
            airAccel = tuning.airAccelPx / px;
            gravity = tuning.gravityPx / px;
            maxFallSpeed = tuning.maxFallSpeedPx / px;
            climbSpeed = tuning.climbSpeedPx / px;
            dashSpeed = walkSpeed * tuning.dashSpeedMultiplier;
            // v = sqrt(2 * g * h) gives exactly the requested jump height.
            jumpVelocity = Mathf.Sqrt(2f * gravity * (tuning.jumpHeightPx / px));
            airJumpVelocity = Mathf.Sqrt(2f * gravity * (tuning.airJumpHeightPx / px));

            box.size = new Vector2(tuning.bodyWidthPx / px, tuning.bodyHeightPx / px);
            box.offset = new Vector2(0f, box.size.y / 2f);
        }

        void CacheClipLengths()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                int underscore = clip.name.IndexOf('_');
                string animName = underscore >= 0 ? clip.name.Substring(underscore + 1) : clip.name;
                clipLengths[animName] = clip.length;
            }
        }

        void OnDisable()
        {
            GameTimer.ControlActive = false;
        }

        // --- Input sampling ---

        void Update()
        {
            move = GameInput.Move.ReadValue<Vector2>();
            if (GameInput.Jump.WasPressedThisFrame()) jumpPressedAt = Time.time;
            if (GameInput.Dash.WasPressedThisFrame()) dashPressedAt = Time.time;

            // A fresh press of Down (S or the down arrow), used to drop through pink platforms.
            bool down = move.y < -0.5f;
            if (down && !downHeld) downPressedAt = Time.time;
            downHeld = down;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            HandleDebugKeys();
#endif

            // The gameplay timer runs while Brownie can be controlled.
            GameTimer.ControlActive = State != PlayerState.Dead;
        }

        bool JumpBuffered => Time.time - jumpPressedAt <= tuning.jumpBuffer;
        bool DashBuffered => Time.time - dashPressedAt <= tuning.dashBuffer;

        // --- Physics ---

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 v = rb.linearVelocity;

            UpdateDropThrough();

            bool onSolid = CheckSolidGround(v.y);
            onPlatform = false;
            if (!onSolid && FindPlatformSupport(v.y, dt, out float platformTop))
            {
                onPlatform = true;
                float standY = platformTop + PlatformStandOffset;
                if (Mathf.Abs(rb.position.y - standY) > 0.001f)
                    rb.position = new Vector2(rb.position.x, standY);
                if (v.y < 0f) v.y = 0f;
            }
            Grounded = onSolid || onPlatform;

            if (Grounded)
            {
                lastGroundedAt = Time.time;
                if (State != PlayerState.Dash) airDashAvailable = true;
                airJumpAvailable = true;
            }

            if (rb.position.y < KillY)
            {
                Respawn();
                return;
            }

            switch (State)
            {
                case PlayerState.Dash:
                    v = TickDash();
                    break;
                case PlayerState.Climb:
                    v = TickClimb();
                    break;
                case PlayerState.Attack:
                case PlayerState.AttackDown:
                case PlayerState.Shoot:
                case PlayerState.Heal:
                case PlayerState.Hurt:
                case PlayerState.Yay:
                case PlayerState.Rest:
                case PlayerState.Dead:
                    v = TickPlaceholder(v, dt);
                    break;
                default:
                    v = TickLocomotion(v, dt);
                    break;
            }

            rb.linearVelocity = v;
            UpdateAnimation();
        }

        /// <summary>True when standing on solid ground (the # tiles).</summary>
        bool CheckSolidGround(float verticalSpeed)
        {
            if (verticalSpeed > 0.1f) return false;

            int count = box.Cast(Vector2.down, groundFilter, hitBuffer, GroundCheckDistance);
            for (int i = 0; i < count; i++)
            {
                if (hitBuffer[i].normal.y > 0.6f) return true;
            }
            return false;
        }

        /// <summary>
        /// Finds the pink platform Brownie stands on this step: one whose top is at his feet, one
        /// his feet have sunk into by at most <see cref="OneWaySnapReach"/> (landing assist), or one
        /// whose top he will fall past during this step. Never while rising, climbing, or for a
        /// platform he is dropping through. Returns the highest such top.
        /// </summary>
        bool FindPlatformSupport(float verticalSpeed, float dt, out float top)
        {
            top = 0f;
            if (platformsIgnored || verticalSpeed > 0.1f) return false;

            Bounds bounds = box.bounds;
            float feetY = rb.position.y;
            float nextFeetY = feetY + Mathf.Min(verticalSpeed, 0f) * dt;

            float yMin = nextFeetY - GroundCheckDistance;
            float yMax = feetY + OneWaySnapReach;
            var center = new Vector2(bounds.center.x, (yMin + yMax) / 2f);
            var size = new Vector2(bounds.size.x - 0.02f, yMax - yMin);

            platformBuffer.Clear();
            Physics2D.OverlapBox(center, size, 0f, platformFilter, platformBuffer);

            float best = float.MinValue;
            foreach (Collider2D platform in platformBuffer)
            {
                if (droppingThrough.Contains(platform)) continue;

                float platformTop = platform.bounds.max.y;
                bool atOrSunk = feetY <= platformTop + GroundCheckDistance && feetY >= platformTop - OneWaySnapReach;
                bool passingTop = feetY >= platformTop && nextFeetY <= platformTop;
                if (atOrSunk || passingTop) best = Mathf.Max(best, platformTop);
            }

            if (best == float.MinValue) return false;
            top = best;
            return true;
        }

        Vector2 ApplyGravity(Vector2 v, float dt)
        {
            if (Grounded && v.y <= 0f)
            {
                // On a pink platform nothing pushes back, so stay exactly still instead of pressing down.
                v.y = onPlatform ? 0f : StickToGroundSpeed;
                return v;
            }

            float g = v.y > 0f ? gravity : gravity * tuning.fallGravityMultiplier;
            v.y = Mathf.Max(v.y - g * dt, -maxFallSpeed);
            return v;
        }

        // --- Walk, jump, fall ---

        Vector2 TickLocomotion(Vector2 v, float dt)
        {
            float inputX = Mathf.Abs(move.x) > 0.3f ? Mathf.Sign(move.x) : 0f;
            if (inputX != 0f) Facing = (int)inputX;

            float accel = !Grounded ? airAccel : (inputX != 0f ? groundAccel : groundDecel);
            v.x = Mathf.MoveTowards(v.x, inputX * walkSpeed, accel * dt);

            // Ladder: Up or Down while overlapping a ladder grabs it.
            if (Time.time >= grabBlockedUntil && Mathf.Abs(move.y) > 0.5f && TryGrabLadder(move.y < 0f))
                return Vector2.zero;

            // Down on a pink platform: drop straight through it (no hop).
            if (onPlatform && Time.time - downPressedAt <= tuning.jumpBuffer && StartDropThrough())
            {
                downPressedAt = -10f;
                lastGroundedAt = -10f; // no coyote jump back up
                Grounded = false;
                onPlatform = false;
                v.y = 0f;
            }

            // Dash.
            if (DashBuffered && Time.time - lastDashStartAt >= tuning.dashCooldown && (Grounded || airDashAvailable))
            {
                StartDash(inputX);
                return new Vector2(dashDirection * dashSpeed, 0f);
            }

            // Jump (fixed height) with coyote time and a buffered press; a second press in the air
            // is the double jump. Landing, or grabbing a ladder, gives the double jump back.
            if (JumpBuffered)
            {
                bool canGroundJump = Grounded || Time.time - lastGroundedAt <= tuning.coyoteTime;
                if (canGroundJump)
                {
                    v.y = jumpVelocity;
                    jumpPressedAt = -10f;
                    lastGroundedAt = -10f;
                    Grounded = false;
                    onPlatform = false;
                }
                else if (airJumpAvailable)
                {
                    v.y = airJumpVelocity;
                    jumpPressedAt = -10f;
                    airJumpAvailable = false;
                    currentAnimation = null; // replay the jump animation for the second jump
                }
            }

            v = ApplyGravity(v, dt);

            if (Grounded) Machine.Set(Mathf.Abs(v.x) > 0.1f || inputX != 0f ? PlayerState.Walk : PlayerState.Idle);
            else Machine.Set(v.y > 0.05f ? PlayerState.Jump : PlayerState.Fall);
            return v;
        }

        // --- Dropping through pink platforms ---

        /// <summary>Marks the pink platform(s) under Brownie's feet as "dropping through".</summary>
        bool StartDropThrough()
        {
            Bounds bounds = box.bounds;
            float feetY = rb.position.y;
            var center = new Vector2(bounds.center.x, feetY);
            var size = new Vector2(bounds.size.x - 0.02f, GroundCheckDistance * 2f);

            platformBuffer.Clear();
            Physics2D.OverlapBox(center, size, 0f, platformFilter, platformBuffer);

            bool any = false;
            foreach (Collider2D platform in platformBuffer)
            {
                if (Mathf.Abs(platform.bounds.max.y - feetY) > GroundCheckDistance) continue;
                droppingThrough.Add(platform);
                any = true;
            }

            if (any) dropEndsAt = Time.time + DropThroughTimeout;
            return any;
        }

        /// <summary>Forgets dropped-through platforms once Brownie is below them (or after the timeout).</summary>
        void UpdateDropThrough()
        {
            if (droppingThrough.Count == 0) return;
            if (Time.time > dropEndsAt)
            {
                droppingThrough.Clear();
                return;
            }

            float feetY = rb.position.y;
            droppingThrough.RemoveWhere(platform => platform == null || feetY < platform.bounds.min.y - 0.05f);
        }

        // --- Dash ---

        void StartDash(float inputX)
        {
            dashDirection = inputX != 0f ? (int)inputX : Facing;
            Facing = dashDirection;
            lastDashStartAt = Time.time;
            dashEndsAt = Time.time + tuning.dashDuration;
            dashPressedAt = -10f;
            if (!Grounded) airDashAvailable = false;
            Machine.Set(PlayerState.Dash);
        }

        Vector2 TickDash()
        {
            if (Time.time >= dashEndsAt)
            {
                Machine.Set(Grounded ? PlayerState.Walk : PlayerState.Fall);
                return new Vector2(dashDirection * walkSpeed, 0f);
            }
            return new Vector2(dashDirection * dashSpeed, 0f);
        }

        // --- Climb ---

        /// <summary>Overlap box around the body, optionally reaching a little below the feet.</summary>
        int FindLadders(bool reachBelow)
        {
            Bounds bounds = box.bounds;
            Vector2 center = bounds.center;
            Vector2 size = bounds.size;
            if (reachBelow)
            {
                center.y -= LadderGrabDownReach / 2f;
                size.y += LadderGrabDownReach;
            }

            overlapBuffer.Clear();
            return Physics2D.OverlapBox(center, size, 0f, ladderFilter, overlapBuffer);
        }

        bool TryGrabLadder(bool pressingDown)
        {
            if (FindLadders(pressingDown) == 0) return false;

            // Pressing Down only grabs a ladder that continues below Brownie's feet (the top of a
            // ladder, standing on its platform). At the foot of a ladder it would just flicker.
            if (pressingDown)
            {
                float bottom = float.MaxValue;
                foreach (Collider2D ladder in overlapBuffer) bottom = Mathf.Min(bottom, ladder.bounds.min.y);
                if (bottom > rb.position.y - 0.05f) return false;
            }

            // Only grab when Brownie is roughly in front of the ladder, then snap onto its middle.
            float ladderX = overlapBuffer[0].bounds.center.x;
            if (Mathf.Abs(rb.position.x - ladderX) > LadderGrabMaxOffset) return false;
            rb.position = new Vector2(ladderX, rb.position.y);
            platformsIgnored = true;
            onPlatform = false;
            airJumpAvailable = true; // a ladder counts like landing for the double jump
            Machine.Set(PlayerState.Climb);
            return true;
        }

        Vector2 TickClimb()
        {
            float inputX = Mathf.Abs(move.x) > 0.3f ? Mathf.Sign(move.x) : 0f;

            // Jump to let go.
            if (JumpBuffered)
            {
                jumpPressedAt = -10f;
                LeaveClimb(PlayerState.Jump);
                return new Vector2(inputX * walkSpeed, jumpVelocity * tuning.climbJumpMultiplier);
            }

            if (FindLadders(false) == 0)
            {
                LeaveClimb(PlayerState.Fall);
                return Vector2.zero;
            }

            float top = float.MinValue;
            float bottom = float.MaxValue;
            foreach (Collider2D ladder in overlapBuffer)
            {
                top = Mathf.Max(top, ladder.bounds.max.y);
                bottom = Mathf.Min(bottom, ladder.bounds.min.y);
            }

            float climb = move.y > 0.3f ? climbSpeed : (move.y < -0.3f ? -climbSpeed : 0f);
            float feetY = rb.position.y;

            // Reaching the top steps Brownie onto the platform at the top of the ladder.
            if (climb > 0f && feetY >= top - 0.02f)
            {
                rb.position = new Vector2(rb.position.x, top + PlatformStandOffset);
                LeaveClimb(PlayerState.Idle);
                return Vector2.zero;
            }

            // Reaching the bottom: stand on the ground, or let go and fall.
            if (climb < 0f && Grounded)
            {
                LeaveClimb(PlayerState.Idle);
                return Vector2.zero;
            }
            if (climb < 0f && feetY <= bottom + 0.02f)
            {
                LeaveClimb(PlayerState.Fall);
                return Vector2.zero;
            }

            return new Vector2(0f, climb);
        }

        void LeaveClimb(PlayerState next)
        {
            platformsIgnored = false;
            grabBlockedUntil = Time.time + tuning.climbGrabCooldown;
            Machine.Set(next);
        }

        // --- Placeholder states (combat comes in Milestone 2) ---

        Vector2 TickPlaceholder(Vector2 v, float dt)
        {
            v.x = Mathf.MoveTowards(v.x, 0f, groundDecel * dt);
            v = ApplyGravity(v, dt);

            switch (State)
            {
                case PlayerState.Dead:
                    break;
                case PlayerState.Rest:
                    // Resting ends on any movement or jump input.
                    if (Mathf.Abs(move.x) > 0.3f || Mathf.Abs(move.y) > 0.3f || JumpBuffered)
                        Machine.Set(PlayerState.Idle);
                    break;
                default:
                    if (Time.time >= timedStateEndsAt) Machine.Set(Grounded ? PlayerState.Idle : PlayerState.Fall);
                    break;
            }
            return v;
        }

        void PlayPlaceholder(PlayerState state)
        {
            if (State == PlayerState.Climb) LeaveClimb(PlayerState.Fall);
            clipLengths.TryGetValue(PlayerStateNames.Animation(state), out float length);
            timedStateEndsAt = Time.time + Mathf.Max(length, 0.6f);
            Machine.Set(state);
            currentAnimation = null; // restart the animation even if the same state is replayed
        }

        // --- Animation ---

        void UpdateAnimation()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            string animation = PlayerStateNames.Animation(State);
            if (animation != currentAnimation)
            {
                animator.Play(animation, 0, 0f);
                currentAnimation = animation;
            }

            // Pause the climb animation while Brownie hangs still on the ladder.
            bool hanging = State == PlayerState.Climb && Mathf.Abs(rb.linearVelocity.y) < 0.01f;
            animator.speed = hanging ? 0f : 1f;

            if (spriteRenderer != null) spriteRenderer.flipX = Facing < 0;
        }

        public void Respawn()
        {
            platformsIgnored = false;
            droppingThrough.Clear();
            rb.position = RespawnPoint;
            rb.linearVelocity = Vector2.zero;
            Machine.Set(PlayerState.Idle);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>1 attack, 2 attack_down, 3 shoot, 4 heal, 5 hurt, 6 die, 7 yay, 8 rest, 0 revive.</summary>
        void HandleDebugKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.digit1Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.Attack);
            if (keyboard.digit2Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.AttackDown);
            if (keyboard.digit3Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.Shoot);
            if (keyboard.digit4Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.Heal);
            if (keyboard.digit5Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.Hurt);
            if (keyboard.digit6Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.Dead);
            if (keyboard.digit7Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.Yay);
            if (keyboard.digit8Key.wasPressedThisFrame) PlayPlaceholder(PlayerState.Rest);
            if (keyboard.digit0Key.wasPressedThisFrame) Machine.Set(PlayerState.Idle);
        }
#endif
    }
}
