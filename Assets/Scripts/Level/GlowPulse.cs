using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A soft glow that breathes, like the campfire glow (OBJECTS.md): scale 0.95-1.05 and a little
    /// alpha, with a random phase so neighbouring lamps don't pulse in step. Put it on the glow sprite.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class GlowPulse : MonoBehaviour
    {
        [Tooltip("Pulses per second, in radians (2.2 = the campfire's).")]
        [SerializeField] float speed = 1.6f;
        [Tooltip("How much the size changes (0.05 = 95% to 105%).")]
        [SerializeField] float scaleAmount = 0.05f;
        [Tooltip("How much the alpha drops at the low point (0.15 = to 70% of its colour's alpha).")]
        [SerializeField] float alphaAmount = 0.15f;

        SpriteRenderer glow;
        Vector3 baseScale;
        float baseAlpha;
        float phase;

        void Awake()
        {
            glow = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
            baseAlpha = glow.color.a;
            phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float wave = Mathf.Sin(Time.time * speed + phase);
            transform.localScale = baseScale * (1f + scaleAmount * wave);
            Color c = glow.color;
            c.a = baseAlpha * (1f - alphaAmount + alphaAmount * wave);
            glow.color = c;
        }
    }
}
