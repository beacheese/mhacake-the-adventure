using System;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Player movement values. Speeds and distances are in game pixels (16 game px = 1 tile = 1 world
    /// unit) so they match the spec. Game pixels are a unit of distance, not the art resolution.
    /// Every field has a default, so a missing key in tuning.json is fine.
    /// </summary>
    [Serializable]
    public class PlayerTuning
    {
        // Walking and air control
        public float walkSpeedPx = 90f;
        public float groundAccelPx = 1120f;
        public float groundDecelPx = 1440f;
        public float airAccelPx = 720f;

        // Jump: fixed height, plus one double jump in the air (press Space again)
        public float jumpHeightPx = 52f;
        public float airJumpHeightPx = 42f;
        public float gravityPx = 640f;
        public float fallGravityMultiplier = 1.4f;
        public float maxFallSpeedPx = 352f;
        public float coyoteTime = 0.1f;
        public float jumpBuffer = 0.1f;

        // Dash
        public float dashSpeedMultiplier = 3f;
        public float dashDuration = 0.15f;
        public float dashCooldown = 0.6f;
        public float dashBuffer = 0.1f;

        // Climb
        public float climbSpeedPx = 60f;
        public float climbGrabCooldown = 0.2f;
        public float climbJumpMultiplier = 0.8f;

        // Body (collider) size in pixels
        public float bodyWidthPx = 11f;
        public float bodyHeightPx = 11f;
        // Rounded corners of the body (edge radius), so tiny steps and seams in the ground don't catch it. 0 = sharp box.
        public float bodyCornerRadiusPx = 2f;
    }

    /// <summary>Combat values (Milestone 2). Distances in pixels, times in seconds.</summary>
    [Serializable]
    public class CombatTuning
    {
        // Punch: 2-hit combo, then a recovery that mashing cannot skip
        public int punchDamage = 1;
        public float punchReachPx = 20f;
        public float punchHeightPx = 12f;
        // The drawn swing is 6 frames at 30 fps (ArtCatalog "attack"): frames 1-3 wind up, the hit lands
        // on frame 4 (0.100-0.133 s), frames 5-6 follow through. Change the fps there and these together.
        public float punchHitTime = 0.2f;        // length of one swing (6 frames at 30 fps)
        public float punchActiveFrom = 0.1f;     // the hitbox is live from here (start of frame 4)...
        public float punchActiveTo = 0.134f;     // ...until here (end of frame 4), seconds into the swing
        public float comboWindow = 0.3f;         // press again within this long after hit 1 to chain hit 2
        public float comboRecovery = 0.3f;       // after hit 2
        public float singleRecovery = 0.3f;      // after hit 1, before a fresh combo may start (hit 2 can chain earlier)
        public float recoilPx = 3f;              // light push back when a punch connects (0 turns it off)
        public float recoilTime = 0.06f;

        // Pogo: punch in the air with an enemy close below (or hold Down + Punch)
        public float pogoAutoWidthPx = 20f;      // how wide the "enemy below" check is
        public float pogoAutoDepthPx = 32f;      // how far below the feet it looks (2 tiles)
        public float pogoReachPx = 14f;
        public float pogoWidthPx = 12f;
        public float pogoActiveFrom = 0.04f;     // the downward hitbox is live from here (seconds into the pogo)
        public float pogoTime = 0.35f;           // the downward hitbox stays live this long while falling
        public float pogoHeightFraction = 0.8f;  // of a full jump
        public float pogoMissRecovery = 0.2f;

        // Shoot (bark wave)
        public int shootCost = 3;
        public int shootDamage = 2;
        public float shootTime = 0.28f;
        public float shootCooldown = 0.4f;
        public float barkSpeedPx = 200f;
        public float barkRangePx = 224f;

        // Healing (medicine only)
        public float medicineTime = 0.8f;
        public float medicineMoveMultiplier = 0.5f; // walking speed while drinking (1 = full, 0 = stand still)
        public float medicineJumpHeightFraction = 0.55f; // jump height while drinking, as a share of a normal jump

        // Moving while attacking (1 = full walk speed, 0 = rooted) on the ground
        public float attackMoveMultiplier = 0.4f;

        // Taking damage
        public float hurtStun = 0.35f;
        public float invincibleTime = 1.4f;
        public float knockbackPx = 70f;
        public float knockbackUpPx = 70f;
        public float hitStop = 0.05f;
        public float shakeAmount = 0.12f;
        public float shakeTime = 0.12f;

        // Death
        public float dieDelay = 1.4f;            // seconds from the hit to the Defeat Screen

        // Campfires
        public float restBlockRadiusTiles = 8f;
        public float campfireTouchRadius = 0.9f;
        public float campfireRestRadius = 1.4f;
        public float restDimSeconds = 0.5f;
    }

    [Serializable]
    public class TuningData
    {
        public PlayerTuning player = new PlayerTuning();
        public CombatTuning combat = new CombatTuning();
    }

    /// <summary>Loads Resources/Data/tuning.json once and hands out the values.</summary>
    public static class Tuning
    {
        /// <summary>Game pixels per tile: the unit of every gameplay distance (spec §2). The HD art is 128 px per tile.</summary>
        public const float PixelsPerUnit = 16f;

        static TuningData data;

        public static PlayerTuning Player
        {
            get
            {
                if (data == null) Reload();
                return data.player;
            }
        }

        public static CombatTuning Combat
        {
            get
            {
                if (data == null) Reload();
                return data.combat;
            }
        }

        public static void Reload()
        {
            data = DataLoader.Load<TuningData>("tuning") ?? new TuningData();
            if (data.player == null) data.player = new PlayerTuning();
            if (data.combat == null) data.combat = new CombatTuning();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => data = null;
    }
}
