using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Creampup's movement: walk, fixed-height jump plus one double jump (coyote time, jump buffer),
    /// dash with invincibility, ladder climbing, and dropping through pink one-way platforms with Down.
    /// Action states (attack, shoot, heal, hurt, die, yay, rest) are started by PlayerCombat,
    /// PlayerHealth and Campfire through the public methods near the bottom of this class;
    /// this class only moves the body and plays the animation for them.
    ///
    /// Physics runs in FixedUpdate. Gravity is applied by hand (gravityScale is 0) so each state
    /// controls it exactly. All values come from tuning.json (see <see cref="PlayerTuning"/>).
    ///
    /// Pink one-way platforms are trigger boxes that physics never collides with. Standing on them,
    /// landing on them and dropping through them is decided here, in one place
    /// (<see cref="FindPlatformSupport"/>), so there is nothing to disagree and nothing to flicker.
    ///
    /// 45° slopes are part of the solid ground. The states work out a plain horizontal speed as on
    /// flat ground; when Creampup stands on a slope, that speed is turned into movement along the
    /// slope surface (<see cref="FollowSlope"/>), so walking is equally fast up and down, standing
    /// still never slides, and the dash follows the slope. Running down a slope (or over the edge
    /// where flat ground turns into a downward slope) snaps him back onto the surface each step
    /// (<see cref="TrySnapDown"/>), so he never bounces off. Because the body is a box, it rests on
    /// its uphill corner on a slope; the sprite (on a child object) is lowered to the surface.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        const float GroundCheckDistance = 0.06f;
        const float LadderGrabDownReach = 0.15f;
        const float StickToGroundSpeed = -0.5f;

        /// <summary>
        /// Landing assist: when Creampup comes down (or ends a dash) with his feet inside a pink
        /// platform, at most this far below its top, he is put on top of it.
        /// </summary>
        const float OneWaySnapReach = 0.3f;

        /// <summary>
        /// Creampup stands this far above a pink platform's top (about 1/3 pixel). Standing exactly on
        /// it put his feet level with the top edge of any solid tile beside the platform, and physics
        /// then treated that tile's corner as a wall.
        /// </summary>
        const float PlatformStandOffset = 0.02f;

        /// <summary>Creampup's centre must be this close to a ladder's middle to grab it.</summary>
        const float LadderGrabMaxOffset = 0.4f;

        /// <summary>Safety limit: a platform Creampup dropped through counts again after this long at most.</summary>
        const float DropThroughTimeout = 0.6f;

        /// <summary>
        /// After standing on solid ground, ground at most this far below the feet pulls Creampup down
        /// onto it (running down slopes, over the top of a downward slope, small steps down). Even a
        /// dash down a 45° slope drops less than this per physics step.
        /// </summary>
        const float SlopeSnapDistance = 0.5f;

        /// <summary>A ground normal with y above this counts as flat (no slope handling).</summary>
        const float FlatNormalY = 0.995f;

        /// <summary>
        /// For this long after a jump, bounce or knockback, ground underneath is ignored, so the
        /// take-off isn't cancelled by the ground he is leaving.
        /// </summary>
        const float TakeOffTime = 0.1f;

        /// <summary>The one Creampup in the scene (null before he spawns).</summary>
        public static PlayerController Current { get; private set; }

        public PlayerStateMachine Machine { get; } = new PlayerStateMachine();
        public PlayerState State => Machine.Current;

        /// <summary>1 = facing right, -1 = facing left.</summary>
        public int Facing { get; private set; } = 1;
        public bool Grounded { get; private set; }
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;

        /// <summary>Standing on a slope (solid ground that isn't flat).</summary>
        public bool OnSlope => onSolidGround && groundNormal.y < FlatNormalY;

        /// <summary>The solid collider Creampup stands on this step (tilemap, jelly pad...), or null.</summary>
        public Collider2D GroundCollider => onSolidGround ? groundCollider : null;

        /// <summary>True while hits must be ignored: the dash, the flicker after a hit, and while dead.</summary>
        public bool Invincible => State == PlayerState.Dash || State == PlayerState.Dead || Time.time < invincibleUntil;

        /// <summary>
        /// True during the flicker that follows a hit (not a dash, not the flicker after a hazard).
        /// A hit that knocks Creampup into a pit, spikes or the river then costs no second heart.
        /// </summary>
        public bool HitInvincible => State != PlayerState.Dead && Time.time < hitInvincibleUntil;

        /// <summary>True when Creampup is free to start a punch, shot, heal or medicine.</summary>
        public bool CanAct => State == PlayerState.Idle || State == PlayerState.Walk
                              || State == PlayerState.Jump || State == PlayerState.Fall;

        /// <summary>Creampup's feet (the physics position, correct even with interpolation).</summary>
        public Vector2 FeetPosition => rb != null ? rb.position : (Vector2)transform.position;

        /// <summary>The Down key is held (pogo punch, dropping through platforms).</summary>
        public bool DownHeld => downHeld;

        /// <summary>Raw move input, for menus and combat.</summary>
        public Vector2 MoveInput => move;

        /// <summary>Where Creampup reappears after falling out of the level.</summary>
        public Vector2 RespawnPoint { get; set; }

        /// <summary>
        /// Falling below this height counts as falling into a pit: 1 heart and back to safe ground. So any
        /// hole painted down through the bottom of the level is a pit, with or without a <see cref="Pit"/>.
        /// </summary>
        public float KillY { get; set; } = -50f;

        /// <summary>The last flat solid ground with room on both sides: where a pit puts him back.</summary>
        public Vector2 SafePosition { get; private set; }

        /// <summary>Safe ground must reach this far to both sides, so he isn't put back on a ledge's edge.</summary>
        const float SafeMargin = 0.8f;

        /// <summary>Safe ground must be at least this far (tiles, sideways) from spikes or the river.</summary>
        const float SafeHazardDistance = 1.2f;

        /// <summary>Climbing off the top of a hanging rope hops this high (tiles) onto the ledge beside it.</summary>
        const float RopeTopHopHeight = 0.7f;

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
        float invincibleUntil;
        float hitInvincibleUntil;
        float forcedVx;
        float forcedUntil;
        CombatTuning combat;

        // Solid ground and slopes.
        bool onSolidGround;       // standing on solid ground (flat or slope) this step
        bool wasOnSolidGround;    // ...and last step
        Vector2 groundNormal = Vector2.up;
        Collider2D groundCollider; // the solid collider under him (set with groundNormal)
        bool slopeProjected;      // last step's velocity was turned along a slope
        float slopeAlongSpeed;    // the horizontal speed it came from
        Vector2 lastSetVelocity;  // what we gave the rigidbody last step
        float ignoreGroundUntil;  // take-off: ground is ignored until then
        Transform visual;         // child holding the sprite and animator
        float visualOffset;       // how far the sprite is lowered onto a slope

        // Pink platforms.
        bool onPlatform;          // standing on a pink platform this step (not solid ground)
        bool platformsIgnored;    // true while climbing: ladders pass through platforms
        readonly HashSet<Collider2D> droppingThrough = new HashSet<Collider2D>();
        readonly List<Collider2D> platformBuffer = new List<Collider2D>();
        float dropEndsAt;

        string currentAnimation;
        bool loopStarted;         // the "<anim>_loop" follow-up of the current animation is playing

        // Stand-ins until the art is drawn (ArtCatalog.StandIns, built by the animator generator only while
        // ArtSource/Creampup/<anim>/ is missing): "<anim>_standin" plays instead of "<anim>" when it exists.
        const string StandInSuffix = "_standin";
        const string LoopSuffix = "_loop";
        const float PogoStandInAngle = 45f;   // the borrowed punch frames are tilted this far down
        const float VisualPivotHeight = 0.5f; // tiles above the feet: the body centre the tilt turns around
        readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();

        ContactFilter2D groundFilter;
        ContactFilter2D ladderFilter;
        ContactFilter2D platformFilter;
        ContactFilter2D hazardFilter;
        readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[8];
        readonly List<Collider2D> overlapBuffer = new List<Collider2D>();

        void Awake()
        {
            Current = this;
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            // The sprite and animator live on a child ("Visual"), so the picture can be lowered
            // onto a slope without moving the physics body.
            animator = GetComponentInChildren<Animator>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null && spriteRenderer.transform != transform) visual = spriteRenderer.transform;

            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            tuning = Tuning.Player;
            combat = Tuning.Combat;
            ApplyTuning();

            // Solid ground only; pink platforms are handled by FindPlatformSupport.
            groundFilter = new ContactFilter2D { useTriggers = false };
            groundFilter.SetLayerMask(LayerMask.GetMask(Layers.GroundName));
            ladderFilter = new ContactFilter2D { useTriggers = true };
            ladderFilter.SetLayerMask(LayerMask.GetMask(Layers.ClimbableName));
            platformFilter = new ContactFilter2D { useTriggers = true };
            platformFilter.SetLayerMask(LayerMask.GetMask(Layers.OneWayName));
            hazardFilter = new ContactFilter2D { useTriggers = true };
            hazardFilter.SetLayerMask(LayerMask.GetMask(Layers.HazardName));

            CacheClipLengths();
            RespawnPoint = rb.position;
            SafePosition = rb.position;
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

            // Rounded corners (edge radius) so a tiny step or seam in the ground can't catch the box.
            // The radius grows the shape on every side, so the box is made smaller by the same amount:
            // the outer size stays bodyWidthPx x bodyHeightPx and the feet stay at the root.
            var outer = new Vector2(tuning.bodyWidthPx / px, tuning.bodyHeightPx / px);
            float radius = Mathf.Clamp(tuning.bodyCornerRadiusPx / px, 0f, Mathf.Min(outer.x, outer.y) * 0.4f);
            box.edgeRadius = radius;
            box.size = outer - 2f * radius * Vector2.one;
            box.offset = new Vector2(0f, outer.y / 2f);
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

        void OnDestroy()
        {
            if (Current == this) Current = null;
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

            // Flicker while invincible after a hit (not during the dash, which has its own look).
            if (spriteRenderer != null)
            {
                bool flicker = State != PlayerState.Dash && State != PlayerState.Dead && Time.time < invincibleUntil;
                spriteRenderer.enabled = !flicker || ((int)(Time.time * 20f) % 2 == 0);
            }

            // The gameplay timer runs while Creampup can be controlled (not dead, not at the rest menu).
            GameTimer.ControlActive = State != PlayerState.Dead && State != PlayerState.Rest;
        }

        bool JumpBuffered => Time.time - jumpPressedAt <= tuning.jumpBuffer;
        bool DashBuffered => Time.time - dashPressedAt <= tuning.dashBuffer;

        // --- Physics ---

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 v = rb.linearVelocity;

            // Last step's slope movement goes back to a plain horizontal speed, so every state works
            // as on flat ground. Only if nothing else changed the velocity since (a hit, a pogo).
            if (slopeProjected && (v - lastSetVelocity).sqrMagnitude < 0.0004f)
                v = new Vector2(slopeAlongSpeed, 0f);
            slopeProjected = false;

            UpdateDropThrough();

            bool onSolid = CheckSolidGround(v.y);
            if (!onSolid) onSolid = TrySnapDown(v.y);
            onSolidGround = onSolid;
            if (!onSolid) groundNormal = Vector2.up;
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

            if (onSolid && CanAct && groundNormal.y >= FlatNormalY && IsSafeGround()
                && HasGroundBeside(-SafeMargin) && HasGroundBeside(SafeMargin))
                SafePosition = rb.position;

            // Landing on a jelly pad throws Creampup up.
            if (onSolid && v.y <= 0.01f && TryPadBounce(ref v)) onSolid = false;

            if (rb.position.y < KillY)
            {
                PlayerHealth health = GetComponent<PlayerHealth>();
                if (health == null) Respawn();
                else if (!health.IsDead) health.FallIntoHazard(1);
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
                    v = TickAction(v, dt);
                    break;
                default:
                    v = TickLocomotion(v, dt);
                    break;
            }

            v = FollowSlope(v);
            rb.linearVelocity = v;
            lastSetVelocity = v;
            wasOnSolidGround = onSolidGround && Grounded;
            UpdateSlopeVisual();
            UpdateAnimation();
            ApplyVisualPose();
        }

        bool HasGroundBeside(float offset)
        {
            Vector2 from = rb.position + new Vector2(offset, 0.3f);
            return GroundProbe.FindGround(from, 0.5f, out _, out _);
        }

        /// <summary>
        /// Ground a hazard may put Creampup back on: not a jelly pad or other <see cref="UnsafeGround"/>,
        /// and no spikes or river close beside it. (Pink and melting platforms never count: they aren't solid.)
        /// </summary>
        bool IsSafeGround()
        {
            if (groundCollider != null && groundCollider.GetComponentInParent<UnsafeGround>() != null) return false;

            overlapBuffer.Clear();
            var center = rb.position + new Vector2(0f, 0.5f);
            var size = new Vector2(SafeHazardDistance * 2f + box.bounds.size.x, 1.8f);
            return Physics2D.OverlapBox(center, size, 0f, hazardFilter, overlapBuffer) == 0;
        }

        /// <summary>
        /// Standing on a jelly pad: launch straight up, give back the double jump and air dash. A jump
        /// pressed while landing is used up, so it never replaces the (much higher) bounce.
        /// </summary>
        bool TryPadBounce(ref Vector2 v)
        {
            if (groundCollider == null || Time.time < ignoreGroundUntil) return false;
            if (State == PlayerState.Climb || State == PlayerState.Dead || State == PlayerState.Rest) return false;
            BouncePad pad = groundCollider.GetComponentInParent<BouncePad>();
            if (pad == null) return false;

            v.y = Mathf.Sqrt(2f * gravity * Mathf.Max(0.5f, pad.LaunchHeight));
            ignoreGroundUntil = Time.time + TakeOffTime;
            jumpPressedAt = -10f;
            lastGroundedAt = -10f;
            airJumpAvailable = true;
            airDashAvailable = true;
            Grounded = false;
            onSolidGround = false;
            onPlatform = false;
            if (State != PlayerState.Heal) Machine.Set(PlayerState.Jump);
            currentAnimation = null;
            pad.Bounced();
            return true;
        }

        /// <summary>
        /// Puts Creampup back on <see cref="SafePosition"/> (out of a pit) and makes him briefly
        /// invincible, with the usual flicker.
        /// </summary>
        public void ReturnToSafeGround(float invincibleSeconds)
        {
            platformsIgnored = false;
            droppingThrough.Clear();
            TeleportTo(SafePosition);
            forcedUntil = 0f;
            jumpPressedAt = -10f;
            dashPressedAt = -10f;
            invincibleUntil = Mathf.Max(invincibleUntil, Time.time + invincibleSeconds);
            Machine.Set(PlayerState.Idle);
        }

        /// <summary>
        /// True when standing on solid ground (# tiles and slopes). Records the ground's normal.
        /// While rising it only counts if Creampup was already on the ground last step and didn't
        /// just take off: walking up onto a slope makes the body rise, and that is still walking.
        /// </summary>
        bool CheckSolidGround(float verticalSpeed)
        {
            if (Time.time < ignoreGroundUntil) return false;
            if (verticalSpeed > 0.1f && !wasOnSolidGround) return false;

            int count = box.Cast(Vector2.down, groundFilter, hitBuffer, GroundCheckDistance);
            return PickGround(count, out groundNormal, out _);
        }

        /// <summary>
        /// Of the cast hits, picks the walkable one (not steeper than 45°) that touches highest:
        /// that is the surface the body rests on, for example the slope once a corner reaches it.
        /// </summary>
        bool PickGround(int count, out Vector2 normal, out float distance)
        {
            normal = Vector2.up;
            distance = 0f;
            bool found = false;
            float bestY = float.MinValue;
            Collider2D best = null;
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = hitBuffer[i];
                if (hit.normal.y <= GroundProbe.MinWalkableNormalY) continue;
                if (found && hit.point.y <= bestY + 0.001f) continue;
                found = true;
                bestY = hit.point.y;
                normal = hit.normal;
                distance = hit.distance;
                best = hit.collider;
            }
            if (found) groundCollider = best;
            return found;
        }

        /// <summary>
        /// Keeps Creampup on the ground when it drops away under him: running down a slope, over
        /// the top edge of a downward slope, or down a small step. Only right after standing on solid
        /// ground, never while rising, climbing or dropping through a platform.
        /// </summary>
        bool TrySnapDown(float verticalSpeed)
        {
            if (!wasOnSolidGround || verticalSpeed > 0.01f || Time.time < ignoreGroundUntil) return false;
            if (platformsIgnored || State == PlayerState.Climb || State == PlayerState.Dead) return false;

            int count = box.Cast(Vector2.down, groundFilter, hitBuffer, SlopeSnapDistance);
            if (!PickGround(count, out Vector2 normal, out float distance)) return false;

            // Land a hair above the surface, like resting contact.
            float drop = Mathf.Max(0f, distance - 0.005f);
            rb.position += new Vector2(0f, -drop);
            groundNormal = normal;
            return true;
        }

        /// <summary>
        /// On a slope, turns the horizontal speed the states asked for into movement along the slope
        /// surface at the same speed (up or down). Standing still gives zero speed: no sliding.
        /// Leaves jumps, knockback and anything airborne alone.
        /// </summary>
        Vector2 FollowSlope(Vector2 v)
        {
            if (!onSolidGround || !Grounded || groundNormal.y >= FlatNormalY) return v;
            if (v.y > 0.01f || State == PlayerState.Climb) return v;

            // Tangent pointing right along the surface: (1,1)/sqrt2 on '/', (1,-1)/sqrt2 on '\'.
            var tangent = new Vector2(groundNormal.y, -groundNormal.x);
            slopeAlongSpeed = v.x;
            slopeProjected = true;
            return tangent * v.x;
        }

        /// <summary>
        /// The body is a box, so on a slope it rests on its uphill corner and its centre floats a few
        /// pixels above the surface. Lower the sprite by that gap.
        /// </summary>
        void UpdateSlopeVisual()
        {
            if (visual == null) return;

            float target = 0f;
            if (OnSlope && Grounded)
            {
                Vector2 feet = rb.position;
                RaycastHit2D hit = Physics2D.Raycast(feet + Vector2.up * 0.5f, Vector2.down, 1.2f, LayerMask.GetMask(Layers.GroundName));
                if (hit.collider != null) target = Mathf.Clamp(hit.point.y - feet.y, -0.45f, 0f);
            }

            visualOffset = target; // applied with the pose in ApplyVisualPose
        }

        /// <summary>
        /// Finds the pink platform Creampup stands on this step: one whose top is at his feet, one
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
            if (Time.time < forcedUntil) v.x = forcedVx; // knockback or punch recoil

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
                    ignoreGroundUntil = Time.time + TakeOffTime;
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

        /// <summary>Marks the pink platform(s) under Creampup's feet as "dropping through".</summary>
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

        /// <summary>Forgets dropped-through platforms once Creampup is below them (or after the timeout).</summary>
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

            // Pressing Down only grabs a ladder that continues below Creampup's feet (the top of a
            // ladder, standing on its platform). At the foot of a ladder it would just flicker.
            if (pressingDown)
            {
                float bottom = float.MaxValue;
                foreach (Collider2D ladder in overlapBuffer) bottom = Mathf.Min(bottom, ladder.bounds.min.y);
                if (bottom > rb.position.y - 0.05f) return false;
            }

            // Only grab when Creampup is roughly in front of the ladder, then snap onto its middle.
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
                ignoreGroundUntil = Time.time + TakeOffTime;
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

            // Reaching the top steps Creampup onto the platform at the top of the ladder. A rope hanging
            // beside a ledge has nothing to stand on at its top: hop onto the ledge instead.
            if (climb > 0f && feetY >= top - 0.02f)
            {
                if (HasSupportAt(rb.position.x, top))
                {
                    rb.position = new Vector2(rb.position.x, top + PlatformStandOffset);
                    LeaveClimb(PlayerState.Idle);
                    return Vector2.zero;
                }

                int side = LedgeSideAt(top, inputX);
                if (side == 0) return Vector2.zero; // nowhere to go: hang at the top

                Facing = side;
                ignoreGroundUntil = Time.time + TakeOffTime;
                LeaveClimb(PlayerState.Jump);
                SetForcedVelocityX(side * walkSpeed, 0.2f);
                return new Vector2(side * walkSpeed, Mathf.Sqrt(2f * gravity * RopeTopHopHeight));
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

        /// <summary>Solid ground or a pink platform right at height <paramref name="y"/> under x.</summary>
        static bool HasSupportAt(float x, float y)
        {
            return GroundProbe.FindGround(new Vector2(x, y + 0.2f), 0.35f, out _, out _, y + 0.01f);
        }

        /// <summary>
        /// The side (+1 right, -1 left) with ground level with the top of a rope, preferring the side
        /// held (then the side faced). 0 if neither side has any.
        /// </summary>
        int LedgeSideAt(float top, float inputX)
        {
            int first = inputX != 0f ? (int)inputX : Facing;
            foreach (int side in new[] { first, -first })
            {
                Vector2 probe = new Vector2(rb.position.x + side * 0.9f, top + 0.4f);
                if (GroundProbe.FindGround(probe, 0.8f, out float height, out _, top + 0.41f) && Mathf.Abs(height - top) <= 0.4f)
                    return side;
            }
            return 0;
        }

        void LeaveClimb(PlayerState next)
        {
            platformsIgnored = false;
            grabBlockedUntil = Time.time + tuning.climbGrabCooldown;
            Machine.Set(next);
        }

        // --- Action states: attack, shoot, heal, hurt, yay, rest, dead ---

        Vector2 TickAction(Vector2 v, float dt)
        {
            bool mobile = State == PlayerState.Attack || State == PlayerState.AttackDown || State == PlayerState.Shoot;
            bool drinking = State == PlayerState.Heal;
            if (mobile || drinking)
            {
                // Punching and shooting keep some control: slower on the ground, full in the air.
                // Drinking medicine slows Creampup down everywhere, and he may turn around.
                float inputX = Mathf.Abs(move.x) > 0.3f ? Mathf.Sign(move.x) : 0f;
                float speed = drinking ? walkSpeed * combat.medicineMoveMultiplier
                            : Grounded ? walkSpeed * combat.attackMoveMultiplier : walkSpeed;
                float accel = !Grounded ? airAccel : (inputX != 0f ? groundAccel : groundDecel);
                v.x = Mathf.MoveTowards(v.x, inputX * speed, accel * dt);
                if (drinking && inputX != 0f) Facing = (int)inputX;
            }
            else
            {
                // Hurt, yay, rest, dead: slide to a stop.
                v.x = Mathf.MoveTowards(v.x, 0f, groundDecel * dt);
            }

            // Drinking allows a lower jump from the ground (coyote time included) but no double
            // jump: the jump uses up the double jump for this airtime.
            if (drinking && JumpBuffered && (Grounded || Time.time - lastGroundedAt <= tuning.coyoteTime))
            {
                v.y = jumpVelocity * Mathf.Sqrt(Mathf.Clamp01(combat.medicineJumpHeightFraction)); // v scales with sqrt(height)
                ignoreGroundUntil = Time.time + TakeOffTime;
                jumpPressedAt = -10f;
                lastGroundedAt = -10f;
                Grounded = false;
                onPlatform = false;
                airJumpAvailable = false;
            }

            if (Time.time < forcedUntil) v.x = forcedVx;
            v = ApplyGravity(v, dt);

            switch (State)
            {
                case PlayerState.Dead:
                case PlayerState.Heal: // ended by PlayerCombat
                    break;
                case PlayerState.Rest:
                    // Standing up: any sideways input or a jump. Up and Down belong to the rest menu.
                    if (Mathf.Abs(move.x) > 0.3f || JumpBuffered) StandUp();
                    break;
                default:
                    if (Time.time >= timedStateEndsAt) EndAction();
                    break;
            }
            return v;
        }

        /// <summary>Starts a timed action state (Attack, AttackDown, Shoot, Yay). It ends by itself after <paramref name="seconds"/>.</summary>
        public void BeginAction(PlayerState state, float seconds)
        {
            timedStateEndsAt = Time.time + seconds;
            Machine.Set(state);
            currentAnimation = null; // restart the animation even if the same state is replayed
        }

        /// <summary>Starts the Heal state, which lasts until <see cref="EndAction"/> is called.</summary>
        public void BeginHeal()
        {
            Machine.Set(PlayerState.Heal);
            currentAnimation = null;
        }

        /// <summary>Leaves an action state and returns to Idle (on the ground) or Fall.</summary>
        public void EndAction()
        {
            Machine.Set(Grounded ? PlayerState.Idle : PlayerState.Fall);
        }

        /// <summary>Overrides horizontal speed for a moment (knockback, punch recoil). Positive = right.</summary>
        public void SetForcedVelocityX(float unitsPerSecond, float seconds)
        {
            forcedVx = unitsPerSecond;
            forcedUntil = Time.time + seconds;
        }

        /// <summary>Pogo bounce: launches Creampup upward and gives back both the double jump and the air dash.</summary>
        public void Bounce(float heightFractionOfJump)
        {
            float v = jumpVelocity * Mathf.Sqrt(heightFractionOfJump); // v scales with sqrt(height)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, v);
            ignoreGroundUntil = Time.time + TakeOffTime;
            airJumpAvailable = true;
            airDashAvailable = true;
            Grounded = false;
            lastGroundedAt = -10f;
            Machine.Set(PlayerState.Jump);
        }

        /// <summary>Takes a hit: knockback, stun, invincibility flicker. Leaves ladders.</summary>
        public void Hurt(float knockbackDirection, float stunSeconds, float invincibleSeconds)
        {
            if (State == PlayerState.Climb) LeaveClimb(PlayerState.Fall);
            Vector2 push = new Vector2(knockbackDirection * combat.knockbackPx / Tuning.PixelsPerUnit,
                                       combat.knockbackUpPx / Tuning.PixelsPerUnit);
            rb.linearVelocity = push;
            ignoreGroundUntil = Time.time + TakeOffTime;
            SetForcedVelocityX(push.x, stunSeconds);
            Grounded = false;
            lastGroundedAt = -10f;
            invincibleUntil = Time.time + invincibleSeconds;
            hitInvincibleUntil = invincibleUntil;
            BeginAction(PlayerState.Hurt, stunSeconds);
        }

        /// <summary>Plays the death animation and stops all control.</summary>
        public void Die()
        {
            if (State == PlayerState.Climb) LeaveClimb(PlayerState.Fall);
            invincibleUntil = 0f;
            hitInvincibleUntil = 0f;
            Machine.Set(PlayerState.Dead);
            currentAnimation = null;
        }

        /// <summary>Length of an animation in seconds (0 if unknown).</summary>
        public float AnimationLength(string animation)
        {
            return clipLengths.TryGetValue(animation, out float length) ? length : 0f;
        }

        /// <summary>The happy jump. Plays for the animation's length.</summary>
        public void PlayYay()
        {
            BeginAction(PlayerState.Yay, Mathf.Max(AnimationLength("yay"), 0.6f));
            Fx.Burst(FeetPosition + new Vector2(0f, 0.7f), new Color(1f, 0.75f, 0.9f), 8);
        }

        /// <summary>Sits down by the fire. Stays until <see cref="StandUp"/> or sideways input.</summary>
        public void EnterRest(int facing)
        {
            if (State == PlayerState.Climb) LeaveClimb(PlayerState.Fall);
            if (facing != 0) Facing = facing;
            jumpPressedAt = -10f;
            rb.linearVelocity = Vector2.zero;
            Machine.Set(PlayerState.Rest);
            currentAnimation = null;
        }

        public void StandUp()
        {
            if (State == PlayerState.Rest) Machine.Set(PlayerState.Idle);
            jumpPressedAt = -10f;
        }

        /// <summary>Turns Creampup to face right (1) or left (-1), for example when he arrives through a door.</summary>
        public void SetFacing(int direction)
        {
            if (direction != 0) Facing = direction > 0 ? 1 : -1;
        }

        /// <summary>Moves Creampup so his feet are at <paramref name="feet"/> and clears his speed.</summary>
        public void TeleportTo(Vector2 feet)
        {
            rb.position = feet;
            transform.position = feet;
            rb.linearVelocity = Vector2.zero;
            SafePosition = feet;
            ClearGroundMemory();
        }

        // --- Animation ---

        void UpdateAnimation()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            string animation = ResolveAnimation(PlayerStateNames.Animation(State));
            if (animation != currentAnimation)
            {
                animator.Play(animation, 0, 0f);
                currentAnimation = animation;
                loopStarted = false;
            }
            else if (!loopStarted && clipLengths.ContainsKey(animation + LoopSuffix))
            {
                // Played once (the rest stand-in: the whole drink), now loop the follow-up until the state ends.
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash == Animator.StringToHash(animation) && info.normalizedTime >= 1f)
                {
                    animator.Play(animation + LoopSuffix, 0, 0f);
                    loopStarted = true;
                }
            }

            // Pause the climb animation while Creampup hangs still on the ladder.
            bool hanging = State == PlayerState.Climb && Mathf.Abs(rb.linearVelocity.y) < 0.01f;
            animator.speed = hanging ? 0f : 1f;

            if (spriteRenderer != null) spriteRenderer.flipX = Facing < 0;
        }

        /// <summary>The state to play for an animation: its stand-in while the real art isn't drawn yet.</summary>
        string ResolveAnimation(string animation)
        {
            string standIn = animation + StandInSuffix;
            return clipLengths.ContainsKey(standIn) ? standIn : animation;
        }

        /// <summary>
        /// Places the Visual child: lowered onto slopes, and during the pogo stand-in tilted 45° down toward
        /// the facing side around the body centre (not the feet pivot). Any other animation: upright.
        /// </summary>
        void ApplyVisualPose()
        {
            if (visual == null) return;

            float angle = currentAnimation == "attack_down" + StandInSuffix ? -PogoStandInAngle * Facing : 0f;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            var pivot = new Vector3(0f, VisualPivotHeight, 0f);
            visual.localRotation = rotation;
            visual.localPosition = new Vector3(0f, visualOffset, 0f) + pivot - rotation * pivot;
        }

        public void Respawn()
        {
            platformsIgnored = false;
            droppingThrough.Clear();
            rb.position = RespawnPoint;
            rb.linearVelocity = Vector2.zero;
            ClearGroundMemory();
            Machine.Set(PlayerState.Idle);
        }

        /// <summary>Forget last step's ground and slope state (after a teleport, so nothing carries over).</summary>
        void ClearGroundMemory()
        {
            slopeProjected = false;
            wasOnSolidGround = false;
            onSolidGround = false;
            groundNormal = Vector2.up;
            groundCollider = null;
            lastSetVelocity = Vector2.zero;
        }
    }
}
