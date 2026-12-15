using UnityEngine;
using UnityEngine.InputSystem;

namespace CakeDog
{
    /// <summary>
    /// All gameplay input, defined in code with the Input System package (spec section 2).
    /// Read the actions with ReadValue, IsPressed, WasPressedThisFrame and WasReleasedThisFrame.
    /// F3 (debug overlay) and F9 (assist mode) are polled directly where they are used.
    /// </summary>
    public static class GameInput
    {
        static InputActionMap map;

        /// <summary>Vector2: x = left/right (A/D, arrows), y = up/down (W/S, arrows; also climb and pogo).</summary>
        public static InputAction Move { get; private set; }
        public static InputAction Jump { get; private set; }
        public static InputAction Punch { get; private set; }
        public static InputAction Shoot { get; private set; }
        public static InputAction Dash { get; private set; }
        public static InputAction Medicine { get; private set; }
        public static InputAction JellyBomb { get; private set; }
        public static InputAction MeteorSprinkle { get; private set; }
        public static InputAction Interact { get; private set; }
        public static InputAction Pause { get; private set; }

        public static bool IsReady => map != null;

        /// <summary>
        /// Turns all gameplay actions off (pause menu) or back on. While off, every action reads as
        /// not pressed, so nothing in the level reacts. Menus read the keyboard directly (MenuKeys).
        /// Button actions don't fire for a key that is already held when they are turned back on.
        /// </summary>
        public static void SetGameplayEnabled(bool on)
        {
            if (map == null) return;
            if (on) map.Enable();
            else map.Disable();
        }

        /// <summary>The action with this name (for example "Jump"), or null. Used by the controls list.</summary>
        public static InputAction Find(string actionName) => map?.FindAction(actionName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            map?.Disable();
            map = null;
        }

        /// <summary>Creates and enables the actions. Safe to call more than once.</summary>
        public static void Init()
        {
            if (map != null) return;

            map = new InputActionMap("Gameplay");

            Move = map.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");

            Jump = map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            Punch = map.AddAction("Punch", InputActionType.Button, "<Keyboard>/j");
            Punch.AddBinding("<Mouse>/leftButton");
            Shoot = map.AddAction("Shoot", InputActionType.Button, "<Keyboard>/k");
            Shoot.AddBinding("<Mouse>/rightButton");

            Dash = map.AddAction("Dash", InputActionType.Button, "<Keyboard>/l");
            Dash.AddBinding("<Keyboard>/leftShift");
            Dash.AddBinding("<Keyboard>/rightShift");

            Medicine = map.AddAction("Medicine", InputActionType.Button, "<Keyboard>/r");
            JellyBomb = map.AddAction("JellyBomb", InputActionType.Button, "<Keyboard>/f");
            MeteorSprinkle = map.AddAction("MeteorSprinkle", InputActionType.Button, "<Keyboard>/g");
            Interact = map.AddAction("Interact", InputActionType.Button, "<Keyboard>/e");
            Pause = map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");

            map.Enable();
        }
    }
}
