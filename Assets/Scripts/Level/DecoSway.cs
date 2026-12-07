using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Gentle sway for deco (flowers, grass tufts): rotates the object back and forth around its
    /// pivot, which is at the bottom centre, so the base stays planted (Docs/Art/DECO.md v2).
    /// Each instance starts at a random phase and runs at a slightly random speed, so a field of
    /// flowers never sways in sync. Uses scaled time: deco freezes while the game is paused.
    /// </summary>
    [DisallowMultipleComponent]
    public class DecoSway : MonoBehaviour
    {
        [Tooltip("Largest tilt either way, in degrees (flowers 4, grass 2.5).")]
        [SerializeField] float degrees = 4f;

        [Tooltip("Seconds for one full sway (flowers 2.4, grass 2.0).")]
        [SerializeField] float period = 2.4f;

        [Tooltip("Random speed difference per instance (0.2 = up to 20% faster or slower).")]
        [SerializeField, Range(0f, 0.5f)] float speedJitter = 0.2f;

        Quaternion baseRotation;
        float phase;
        float rate;

        void Start()
        {
            baseRotation = transform.localRotation;
            phase = Random.value * Mathf.PI * 2f;
            rate = 2f * Mathf.PI / Mathf.Max(0.1f, period) * (1f + Random.Range(-speedJitter, speedJitter));
        }

        void Update()
        {
            float angle = Mathf.Sin(Time.time * rate + phase) * degrees;
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
