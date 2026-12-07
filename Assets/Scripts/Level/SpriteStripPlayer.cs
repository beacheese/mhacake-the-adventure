using System;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Plays a list of sprites on a SpriteRenderer at a fixed frame rate, once or looping. Used for the
    /// real-art object strips (campfire ignite / lit, sparkle) that are not character sprite sheets,
    /// so they need no Animator. Uses scaled time, so it freezes while the game is paused.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteStripPlayer : MonoBehaviour
    {
        SpriteRenderer spriteRenderer;
        Sprite[] frames;
        float fps;
        bool loop;
        float time;
        Action onDone;

        public bool Playing => frames != null;

        void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>Starts a strip. <paramref name="done"/> runs after the last frame of a one-shot strip.</summary>
        public void Play(Sprite[] strip, float framesPerSecond, bool looping, Action done = null)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            onDone = null;
            if (strip == null || strip.Length == 0)
            {
                frames = null;
                done?.Invoke();
                return;
            }

            frames = strip;
            fps = Mathf.Max(0.1f, framesPerSecond);
            loop = looping;
            onDone = done;
            time = 0f;
            spriteRenderer.sprite = frames[0];
        }

        /// <summary>Stops and shows one still sprite.</summary>
        public void Show(Sprite sprite)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            frames = null;
            onDone = null;
            spriteRenderer.sprite = sprite;
        }

        void Update()
        {
            if (frames == null) return;

            time += Time.deltaTime;
            int frame = (int)(time * fps);
            if (frame >= frames.Length)
            {
                if (loop)
                {
                    frame %= frames.Length;
                }
                else
                {
                    spriteRenderer.sprite = frames[frames.Length - 1];
                    frames = null;
                    Action done = onDone;
                    onDone = null;
                    done?.Invoke();
                    return;
                }
            }
            spriteRenderer.sprite = frames[frame];
        }
    }
}
