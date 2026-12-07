using System;
using System.Collections;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Hearts, damage and death. Everything that hurts Brownie calls <see cref="TakeDamage"/>.
    /// Hearts live in GameState so the HUD and the campfire snapshot see them.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour
    {
        /// <summary>
        /// Lets later systems change incoming damage (Assist Mode halves it, the Whipped Cream Shield
        /// blocks the first hit). Return the damage to apply; 0 means the hit does nothing.
        /// </summary>
        public static Func<int, int> DamageModifier;

        public const string DefeatScene = "DefeatScreen";

        PlayerController controller;
        PlayerCombat combat;
        CombatTuning tuning;
        bool dying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => DamageModifier = null;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            tuning = Tuning.Combat;
        }

        public bool IsDead => dying;

        /// <summary>
        /// Hurts Brownie. <paramref name="sourcePosition"/> decides the knockback direction.
        /// Returns false if the hit was ignored (invincible, dead, or reduced to zero).
        /// </summary>
        public bool TakeDamage(int amount, Vector2 sourcePosition)
        {
            if (dying || controller.Invincible) return false;
            GameState state = GameState.Instance;
            if (state == null) return false;

            if (DamageModifier != null) amount = DamageModifier(amount);
            if (amount <= 0) return false;

            state.hearts = Mathf.Max(0, state.hearts - amount);
            state.NotifyChanged();

            combat?.Interrupt(); // a hit cancels healing; the sugar or flask stays lost

            HitStop.Do(tuning.hitStop);
            CameraFollow.Shake(tuning.shakeAmount, tuning.shakeTime);
            AudioManager.Instance?.PlaySfx("hurt");

            if (state.hearts <= 0)
            {
                StartCoroutine(DieRoutine());
                return true;
            }

            float away = controller.FeetPosition.x >= sourcePosition.x ? 1f : -1f;
            controller.Hurt(away, tuning.hurtStun, tuning.invincibleTime);
            return true;
        }

        /// <summary>
        /// A pit (later also spikes and the chocolate river): Brownie goes back to the last safe ground
        /// and loses <paramref name="amount"/> hearts, every time, even while flickering or dashing.
        /// </summary>
        public void FallIntoHazard(int amount)
        {
            GameState state = GameState.Instance;
            if (dying || state == null) return;

            combat?.Interrupt();
            // Move him first, so a death here happens on solid ground rather than falling on.
            controller.ReturnToSafeGround(tuning.invincibleTime);

            if (DamageModifier != null) amount = DamageModifier(amount);
            if (amount <= 0) return;

            state.hearts = Mathf.Max(0, state.hearts - amount);
            state.NotifyChanged();
            CameraFollow.Shake(tuning.shakeAmount, tuning.shakeTime);
            AudioManager.Instance?.PlaySfx("hurt");
            if (state.hearts <= 0) StartCoroutine(DieRoutine());
        }

        IEnumerator DieRoutine()
        {
            dying = true;
            controller.Die();
            AudioManager.Instance?.PlaySfx("die");
            AudioManager.Instance?.SetFightMode(false);

            yield return new WaitForSeconds(tuning.dieDelay);

            if (SceneFlow.Instance != null) SceneFlow.Instance.LoadScene(DefeatScene);
        }
    }
}
