using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Switches the fight-music layer on while two or more enemies are aggroed, and off when the
    /// fight is over (spec §11). Arenas (elite, boss) switch it themselves. Silent until music
    /// files exist (Milestone 7).
    /// </summary>
    public class FightMusic : MonoBehaviour
    {
        const float CheckInterval = 0.25f;
        const float CalmDelay = 1.5f; // stay on a moment after the last enemy calms down

        bool on;
        float nextCheck;
        float calmSince = -1f;

        void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckInterval;

            bool fighting = EnemyRegistry.AggroedCount() >= 2;
            if (fighting)
            {
                calmSince = -1f;
                if (!on) Set(true);
            }
            else if (on)
            {
                if (calmSince < 0f) calmSince = Time.unscaledTime;
                if (Time.unscaledTime - calmSince >= CalmDelay) Set(false);
            }
        }

        void Set(bool value)
        {
            on = value;
            AudioManager.Instance?.SetFightMode(value);
        }

        void OnDestroy()
        {
            if (on) AudioManager.Instance?.SetFightMode(false);
        }
    }
}
