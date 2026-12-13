using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Gameplay timer. It counts only while the player has control: it stops during cutscenes,
    /// menus, pause, scene transitions and the defeat/win screens. The Win screen shows the total.
    /// </summary>
    public class GameTimer : MonoBehaviour
    {
        public static GameTimer Instance { get; private set; }

        /// <summary>Set to true by the player controller while Creampup can be controlled.</summary>
        public static bool ControlActive;

        /// <summary>Set to true by the pause menu and other modal UI.</summary>
        public static bool Paused;

        /// <summary>Total counted seconds.</summary>
        public float Elapsed { get; private set; }

        /// <summary>True while time is currently being added.</summary>
        public bool Counting => ControlActive && !Paused && !SceneFlow.IsTransitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ControlActive = false;
            Paused = false;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            // Unscaled time, so hit-stop and pause scaling do not change the total.
            if (Counting) Elapsed += Time.unscaledDeltaTime;
        }

        public void ResetTimer() => Elapsed = 0f;

        public void SetElapsed(float seconds) => Elapsed = Mathf.Max(0f, seconds);

        /// <summary>Formats seconds as mm:ss.t.</summary>
        public static string Format(float seconds)
        {
            int minutes = (int)(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return minutes.ToString("00") + ":" + rest.ToString("00.0");
        }
    }
}
