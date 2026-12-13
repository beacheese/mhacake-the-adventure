using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Jelly bounce pad (spec §3 'J', Docs/Art/TILESET.md). A solid jelly block on the Ground layer;
    /// landing on it launches Creampup straight up (about 7 tiles) and gives back the double jump and
    /// the air dash. PlayerController does the launch when it finds itself standing on this collider
    /// (<see cref="LaunchHeight"/>); this component only plays the squash, stretch, idle frames.
    /// The root sits at the cell's bottom centre.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BouncePad : MonoBehaviour
    {
        [Tooltip("How high a bounce throws Creampup, in tiles (a normal jump is about 3.25).")]
        [SerializeField] float bounceHeight = 7f;

        [Header("Art (set by the setup tool)")]
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Sprite idleSprite;
        [SerializeField] Sprite squashSprite;
        [SerializeField] Sprite stretchSprite;
        [SerializeField] float squashTime = 0.06f;
        [SerializeField] float stretchTime = 0.14f;

        float bouncedAt = -10f;

        public float LaunchHeight => bounceHeight;

        /// <summary>Called by PlayerController at the moment of the launch.</summary>
        public void Bounced()
        {
            bouncedAt = Time.time;
            AudioManager.Instance?.PlaySfx("jelly_bounce", 1f, 0.06f);
            Fx.Burst((Vector2)transform.position + new Vector2(0f, 0.6f), new Color(0.95f, 0.5f, 0.85f), 6);
        }

        void Update()
        {
            if (visual == null) return;
            float t = Time.time - bouncedAt;
            Sprite sprite = t < squashTime ? squashSprite : t < squashTime + stretchTime ? stretchSprite : idleSprite;
            if (sprite != null && visual.sprite != sprite) visual.sprite = sprite;
        }
    }
}
