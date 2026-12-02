using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Smooth follow camera with level bounds and pixel snapping. It looks a little ahead of the
    /// direction Brownie faces, never shows anything outside <see cref="Bounds"/>, and snaps its
    /// final position to the 16 pixels-per-unit grid so sprites do not shimmer.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        const float PixelsPerUnit = GameCamera.PixelsPerUnit;

        public Transform Target { get; set; }

        /// <summary>World rectangle the camera view must stay inside. Set a smaller one to lock it (boss arena).</summary>
        public Rect Bounds { get; set; } = new Rect(-1000f, -1000f, 2000f, 2000f);

        [SerializeField] Vector2 offset = new Vector2(0f, 1f);
        [SerializeField] float smoothTime = 0.12f;
        [SerializeField] float lookAheadDistance = 1.5f;
        [SerializeField] float lookAheadSmoothTime = 0.3f;

        static CameraFollow instance;
        float shakeAmount;
        float shakeEndsAt;
        float shakeDuration = 0.1f;

        /// <summary>Small screen shake on hits. Shakes on whole pixels, so the picture stays crisp.</summary>
        public static void Shake(float amount, float seconds)
        {
            if (instance == null) return;
            if (amount < instance.shakeAmount && Time.unscaledTime < instance.shakeEndsAt) return;
            instance.shakeAmount = amount;
            instance.shakeDuration = Mathf.Max(0.01f, seconds);
            instance.shakeEndsAt = Time.unscaledTime + seconds;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        Camera cam;
        PlayerController player;
        Vector2 smoothedPosition;
        Vector2 velocity;
        float lookAhead;
        float lookAheadVelocity;

        void Awake()
        {
            cam = GetComponent<Camera>();
            instance = this;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Jumps straight to the target with no smoothing (use after spawning or teleporting).</summary>
        public void SnapToTarget()
        {
            if (Target == null) return;
            player = Target.GetComponent<PlayerController>();
            lookAhead = 0f;
            velocity = Vector2.zero;
            smoothedPosition = Clamp((Vector2)Target.position + offset);
            Apply();
        }

        void LateUpdate()
        {
            if (Target == null) return;
            if (player == null) player = Target.GetComponent<PlayerController>();

            float facing = player != null ? player.Facing : 1f;
            lookAhead = Mathf.SmoothDamp(lookAhead, facing * lookAheadDistance, ref lookAheadVelocity, lookAheadSmoothTime);

            Vector2 desired = (Vector2)Target.position + offset + new Vector2(lookAhead, 0f);
            smoothedPosition = Vector2.SmoothDamp(smoothedPosition, desired, ref velocity, smoothTime);
            smoothedPosition = Clamp(smoothedPosition);
            Apply();
        }

        Vector2 Clamp(Vector2 position)
        {
            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            return new Vector2(
                ClampAxis(position.x, Bounds.xMin + halfWidth, Bounds.xMax - halfWidth, Bounds.center.x),
                ClampAxis(position.y, Bounds.yMin + halfHeight, Bounds.yMax - halfHeight, Bounds.center.y));
        }

        // If the level is smaller than the view on this axis, centre on it instead.
        static float ClampAxis(float value, float min, float max, float center)
        {
            return min > max ? center : Mathf.Clamp(value, min, max);
        }

        void Apply()
        {
            float shakeX = 0f, shakeY = 0f;
            if (Time.unscaledTime < shakeEndsAt)
            {
                // Fade the shake out, and jump by whole pixels.
                float strength = shakeAmount * ((shakeEndsAt - Time.unscaledTime) / shakeDuration);
                shakeX = Mathf.Round(Random.Range(-strength, strength) * PixelsPerUnit) / PixelsPerUnit;
                shakeY = Mathf.Round(Random.Range(-strength, strength) * PixelsPerUnit) / PixelsPerUnit;
            }

            float x = Mathf.Round(smoothedPosition.x * PixelsPerUnit) / PixelsPerUnit + shakeX;
            float y = Mathf.Round(smoothedPosition.y * PixelsPerUnit) / PixelsPerUnit + shakeY;
            transform.position = new Vector3(x, y, transform.position.z);
        }
    }
}
