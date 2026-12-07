using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Visual-only idle motion for pickups (crumbs, golden cherry, medicine): vertical bob, gentle tilt
    /// and an optional pulsing glow behind the sprite.
    /// Put it on the child that holds the SpriteRenderer ("Visual"), NOT on the root that holds the
    /// collider / Rigidbody2D / pickup logic, so the bob never moves the trigger or fights physics.
    /// </summary>
    [DisallowMultipleComponent]
    public class PickupBob : MonoBehaviour
    {
        [Header("Bob (units: 128 px = 1 unit)")]
        [SerializeField] private float bobHeight = 0.06f;
        [SerializeField] private float bobPeriod = 1.6f;
        [SerializeField] private float tiltDegrees = 4f;

        [Header("Glow (optional, uses fx_pickup_glow)")]
        [SerializeField] private Sprite glowSprite;
        [SerializeField] private Color glowColor = new Color(0.97f, 0.81f, 0.23f, 0.55f); // golden cherry
        [SerializeField] private float glowScale = 1.25f;
        [SerializeField] private float glowPulse = 0.12f;

        private Vector3 basePos;
        private float phase;
        private Transform glow;
        private bool started;

        private void Awake()
        {
            phase = Random.value * Mathf.PI * 2f; // pickups placed side by side don't bob in sync

            if (glowSprite == null) return;
            var go = new GameObject("Glow");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = glowSprite;
            sr.color = glowColor;
            var main = GetComponent<SpriteRenderer>();
            if (main != null)
            {
                sr.sortingLayerID = main.sortingLayerID;
                sr.sortingOrder = main.sortingOrder - 1;
            }
            glow = go.transform;
            glow.localScale = Vector3.one * glowScale;
        }

        private void Start()
        {
            // Read the rest position here, not in Awake: a spawned pickup is placed after Awake runs.
            basePos = transform.localPosition;
            started = true;
        }

        private void Update()
        {
            if (!started) return;
            float t = Time.time * (2f * Mathf.PI / bobPeriod) + phase;
            transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t) * bobHeight);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f) * tiltDegrees);

            if (glow != null)
            {
                float s = glowScale * (1f + Mathf.Sin(t * 1.3f) * glowPulse);
                glow.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
