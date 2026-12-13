using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Smooth follow camera with level bounds. It looks a little ahead of the direction Creampup
    /// faces and never shows anything outside <see cref="Bounds"/>. No pixel snapping: the art is
    /// HD and filtered, so the camera moves smoothly (spec §2).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform Target { get; set; }

        /// <summary>World rectangle the camera view must stay inside. Set a smaller one to lock it (boss arena).</summary>
        public Rect Bounds { get; set; } = new Rect(-1000f, -1000f, 2000f, 2000f);

        [SerializeField] Vector2 offset = DefaultOffset;
        [SerializeField] float smoothTime = 0.12f;
        [SerializeField] float lookAheadDistance = 1.5f;
        [SerializeField] float lookAheadSmoothTime = 0.3f;

        static CameraFollow instance;
        float shakeAmount;
        float shakeEndsAt;
        float shakeDuration = 0.1f;

        /// <summary>Small screen shake on hits (amount in tiles).</summary>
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

        Vector2 Clamp(Vector2 position) => ClampToBounds(position, Bounds, cam.orthographicSize, cam.aspect);

        /// <summary>The camera position closest to <paramref name="position"/> whose view stays inside <paramref name="bounds"/>.</summary>
        public static Vector2 ClampToBounds(Vector2 position, Rect bounds, float halfHeight, float aspect)
        {
            float halfWidth = halfHeight * aspect;
            return new Vector2(
                ClampAxis(position.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth, bounds.center.x),
                ClampAxis(position.y, bounds.yMin + halfHeight, bounds.yMax - halfHeight, bounds.center.y));
        }

        /// <summary>Where the camera looks relative to Creampup's feet (before look-ahead).</summary>
        public static readonly Vector2 DefaultOffset = new Vector2(0f, 1f);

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
                // Fade the shake out.
                float strength = shakeAmount * ((shakeEndsAt - Time.unscaledTime) / shakeDuration);
                shakeX = Random.Range(-strength, strength);
                shakeY = Random.Range(-strength, strength);
            }

            transform.position = new Vector3(smoothedPosition.x + shakeX, smoothedPosition.y + shakeY, transform.position.z);
        }
    }
}
