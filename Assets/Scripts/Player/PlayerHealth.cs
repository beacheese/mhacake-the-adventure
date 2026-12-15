using System;
using System.Collections;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Hearts, damage and death. Everything that hurts Creampup calls <see cref="TakeDamage"/>.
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
        BoxCollider2D body;
        ContactFilter2D hazardFilter;
        readonly System.Collections.Generic.List<Collider2D> hazards = new System.Collections.Generic.List<Collider2D>();
        bool dying;

        /// <summary>Only the middle of Creampup's body touches hazards (a forgiving hit box).</summary>
        const float HazardBodyScale = 0.75f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => DamageModifier = null;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            tuning = Tuning.Combat;
            body = GetComponent<BoxCollider2D>();
            hazardFilter = new ContactFilter2D { useTriggers = true };
            hazardFilter.SetLayerMask(LayerMask.GetMask(Layers.HazardName));
        }

        public bool IsDead => dying;

        /// <summary>
        /// Rock-candy spikes and the chocolate river (trigger strips on the Hazard layer, built on Play
        /// from the Hazard tilemap): touching one is like falling into a pit.
        /// </summary>
        void FixedUpdate()
        {
            if (dying || body == null || controller.State == PlayerState.Dead) return;

            Bounds b = body.bounds;
            hazards.Clear();
            if (Physics2D.OverlapBox(b.center, (Vector2)b.size * HazardBodyScale, 0f, hazardFilter, hazards) > 0)
                FallIntoHazard(1);
        }

        /// <summary>
        /// Hurts Creampup. <paramref name="sourcePosition"/> decides the knockback direction.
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
        /// A pit, spikes or the chocolate river: Creampup goes back to the last safe ground
        /// and loses <paramref name="amount"/> hearts, also while dashing. Exception: while he still
        /// flickers from a hit (an enemy knocked him in), the hit already cost its heart, so he is
        /// only put back on safe ground.
        /// </summary>
        public void FallIntoHazard(int amount)
        {
            GameState state = GameState.Instance;
            if (dying || state == null) return;

            bool knockedIn = controller.HitInvincible;
            combat?.Interrupt();
            // Move him first, so a death here happens on solid ground rather than falling on.
            controller.ReturnToSafeGround(tuning.invincibleTime);
            if (knockedIn) return;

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
