using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Loops a deco sprite strip (e.g. deco_meadow_flower_pink_0..3) on a SpriteRenderer.
    /// Each instance starts at a random phase and runs at a slightly random speed,
    /// so a field of flowers never sways in sync. No Animator needed.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DecoSway : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 4f;
        [SerializeField, Range(0f, 0.5f)] private float speedJitter = 0.2f;

        private SpriteRenderer sr;
        private float t;
        private float rate;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            rate = fps * (1f + Random.Range(-speedJitter, speedJitter));
            t = Random.Range(0f, frames != null && frames.Length > 0 ? frames.Length : 1f);
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            t += Time.deltaTime * rate; // scaled time: deco freezes while the game is paused
            sr.sprite = frames[(int)t % frames.Length];
        }
    }
}
