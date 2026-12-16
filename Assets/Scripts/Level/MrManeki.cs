using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Mr. Maneki, the lucky-cat merchant (spec §8), just before the throne-room door in the Castle.
    /// He idles (looping); with Creampup close, E plays his interact animation and shows his greeting
    /// (menu.json "manekiGreeting"). No shop yet.
    ///
    /// Drag the prefab (Prefabs/Entities/MrManeki) into the Castle where he should stand. If the Castle has
    /// none, the door to the Boss Room places one a few tiles to its left on Play (SceneDoor).
    /// </summary>
    public class MrManeki : MonoBehaviour
    {
        [Tooltip("Creampup can talk to him within this many tiles (sideways).")]
        [SerializeField] float talkRange = 1.8f;
        [Tooltip("Empty = the greeting from menu.json.")]
        [SerializeField] string greeting = "";
        [SerializeField] float greetingSeconds = 4f;
        [SerializeField] SpriteRenderer prompt;
        [Tooltip("E opens his shop (shop.json). Off = he only says his greeting.")]
        [SerializeField] bool openShop = true;

        Animator animator;
        float interactEndsAt;

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Play("idle");
            if (prompt != null) prompt.enabled = false;
        }

        void Update()
        {
            if (interactEndsAt > 0f && Time.time >= interactEndsAt)
            {
                interactEndsAt = 0f;
                Play("idle");
            }

            PlayerController player = PlayerController.Current;
            bool near = false;
            if (player != null && player.CanAct && !SceneFlow.IsTransitioning)
            {
                Vector2 offset = player.FeetPosition - (Vector2)transform.position;
                near = Mathf.Abs(offset.x) <= talkRange && Mathf.Abs(offset.y) <= 1.5f;
            }
            if (prompt != null) prompt.enabled = near;
            if (!near) return;

            HUD.Hint(openShop ? "[E] Shop" : "[E] Talk");
            if (GameInput.Interact.WasPressedThisFrame()) Talk();
        }

        void Talk()
        {
            if (ShopMenu.IsOpen) return;
            Play("interact");
            interactEndsAt = Time.time + Mathf.Max(0.5f, ClipLength("interact"));
            string text = string.IsNullOrEmpty(greeting) ? MenuText.Get().manekiGreeting : greeting;
            AudioManager.Instance?.PlaySfx("maneki_bell");
            // His shop (paused while open); the greeting shows under its title.
            if (openShop) ShopMenu.Open(text);
            else HUD.Say(text, greetingSeconds);
        }

        void Play(string state)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            if (animator.HasState(0, Animator.StringToHash(state))) animator.Play(state, 0, 0f);
        }

        float ClipLength(string state)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return 0f;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && clip.name.EndsWith("_" + state)) return clip.length;
            }
            return 0f;
        }
    }
}
