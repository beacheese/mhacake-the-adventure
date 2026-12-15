using UnityEngine;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// Plays a character's Animator inside the UI (Creampup idling on the main menu). The Animator drives
    /// a hidden SpriteRenderer on this object (that is what the generated clips animate), and every frame
    /// its sprite is copied into the Image. Frame count, speed and stand-ins follow the controller, so a
    /// redrawn idle needs no change here.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class UIAnimatorImage : MonoBehaviour
    {
        public string startState = "idle";

        Image image;
        SpriteRenderer source;

        void Awake()
        {
            image = GetComponent<Image>();
            source = GetComponent<SpriteRenderer>();
            if (source != null) source.enabled = false;

            var animator = GetComponent<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Play(startState, 0, 0f);
            }
        }

        void LateUpdate()
        {
            if (source != null && source.sprite != null && image.sprite != source.sprite) image.sprite = source.sprite;
        }
    }
}
