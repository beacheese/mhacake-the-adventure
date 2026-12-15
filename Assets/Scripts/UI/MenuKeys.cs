using UnityEngine;
using UnityEngine.InputSystem;

namespace CakeDog
{
    /// <summary>
    /// Keyboard reading for the menus (main menu, Options, pause, confirm dialog). It reads the keyboard
    /// directly, so it works while the gameplay actions are switched off by the pause menu.
    /// W/S or Up/Down and A/D or Left/Right repeat while held. Enter, E and Space confirm; Esc is Back.
    ///
    /// <see cref="Consume"/>: a menu that acted on a key calls it, so no other menu acts on the same
    /// press this frame (for example the Enter that opens Options doesn't also move into its panel).
    /// </summary>
    public static class MenuKeys
    {
        const float RepeatDelay = 0.4f;
        const float RepeatEvery = 0.08f;

        static readonly float[] heldSince = { -1f, -1f, -1f, -1f };
        static readonly float[] nextRepeat = new float[4];
        static readonly bool[] fired = new bool[4];
        static int tickedFrame = -1;
        static int consumedFrame = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            for (int i = 0; i < 4; i++)
            {
                heldSince[i] = -1f;
                fired[i] = false;
            }
            tickedFrame = -1;
            consumedFrame = -1;
        }

        public static bool Up => Direction(0);
        public static bool Down => Direction(1);
        public static bool Left => Direction(2);
        public static bool Right => Direction(3);

        public static bool Confirm
        {
            get
            {
                Keyboard k = Keyboard.current;
                if (k == null || Consumed) return false;
                return k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
                       || k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            }
        }

        public static bool Back
        {
            get
            {
                Keyboard k = Keyboard.current;
                return k != null && !Consumed && k.escapeKey.wasPressedThisFrame;
            }
        }

        /// <summary>No menu acts on another key press for the rest of this frame.</summary>
        public static void Consume() => consumedFrame = Time.frameCount;

        static bool Consumed => consumedFrame == Time.frameCount;

        static bool Direction(int index)
        {
            Tick();
            return !Consumed && fired[index];
        }

        static void Tick()
        {
            if (tickedFrame == Time.frameCount) return;
            tickedFrame = Time.frameCount;

            Keyboard k = Keyboard.current;
            float now = Time.unscaledTime;
            for (int i = 0; i < 4; i++)
            {
                bool held = k != null && IsHeld(k, i);
                if (!held)
                {
                    heldSince[i] = -1f;
                    fired[i] = false;
                }
                else if (heldSince[i] < 0f)
                {
                    heldSince[i] = now;
                    nextRepeat[i] = now + RepeatDelay;
                    fired[i] = true;
                }
                else if (now >= nextRepeat[i])
                {
                    nextRepeat[i] = now + RepeatEvery;
                    fired[i] = true;
                }
                else
                {
                    fired[i] = false;
                }
            }
        }

        static bool IsHeld(Keyboard k, int index)
        {
            switch (index)
            {
                case 0: return k.wKey.isPressed || k.upArrowKey.isPressed;
                case 1: return k.sKey.isPressed || k.downArrowKey.isPressed;
                case 2: return k.aKey.isPressed || k.leftArrowKey.isPressed;
                default: return k.dKey.isPressed || k.rightArrowKey.isPressed;
            }
        }

        /// <summary>The small click for moving around a menu (silent until there is a ui_click file).</summary>
        public static void Click() => AudioManager.Instance?.PlaySfx("ui_click");

        /// <summary>The confirm sound (silent until there is a ui_confirm file).</summary>
        public static void ConfirmSound() => AudioManager.Instance?.PlaySfx("ui_confirm");
    }
}
