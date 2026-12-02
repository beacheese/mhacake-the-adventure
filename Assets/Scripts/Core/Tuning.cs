using System;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Player movement values. Speeds and distances are in pixels (16 pixels = 1 world unit) so
    /// they match the spec. Every field has a default, so a missing key in tuning.json is fine.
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
    }

    [Serializable]
    public class TuningData
    {
        public PlayerTuning player = new PlayerTuning();
    }

    /// <summary>Loads Resources/Data/tuning.json once and hands out the values.</summary>
    public static class Tuning
    {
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

        public static void Reload()
        {
            data = DataLoader.Load<TuningData>("tuning") ?? new TuningData();
            if (data.player == null) data.player = new PlayerTuning();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => data = null;
    }
}
