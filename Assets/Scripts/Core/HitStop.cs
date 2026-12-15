using System.Collections;
using UnityEngine;

namespace CakeDog
{
    /// <summary>A very short freeze on a hit (spec section 5). Runs on real time so it always ends.</summary>
    public static class HitStop
    {
        static bool active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active = false;

        public static void Do(float seconds)
        {
            if (active || seconds <= 0f || GameState.Instance == null) return;
            if (Time.timeScale <= 0f) return; // already paused by something else
            GameState.Instance.StartCoroutine(Freeze(seconds));
        }

        static IEnumerator Freeze(float seconds)
        {
            active = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(seconds);
            // The pause menu may have opened during the freeze; it restores the time scale when it closes.
            if (!PauseMenu.IsOpen) Time.timeScale = 1f;
            active = false;
        }
    }
}
