using System;

namespace CakeDog
{
    /// <summary>Every state Creampup can be in. Each one maps to an animation of the same name.</summary>
    public enum PlayerState
    {
        Idle,
        Walk,
        Jump,
        Fall,
        Dash,
        Attack,
        AttackDown,
        Shoot,
        Heal,
        Climb,
        Hurt,
        Dead,
        Yay,
        Rest
    }

    public static class PlayerStateNames
    {
        /// <summary>The animation (and Animator state) name for a player state, for example "attack_down".</summary>
        public static string Animation(PlayerState state)
        {
            switch (state)
            {
                case PlayerState.AttackDown: return "attack_down";
                default: return state.ToString().ToLowerInvariant();
            }
        }
    }

    /// <summary>Holds the current state and when it started. Transitions are decided by the controller.</summary>
    public class PlayerStateMachine
    {
        float enteredAt;

        public PlayerState Current { get; private set; } = PlayerState.Idle;
        public PlayerState Previous { get; private set; } = PlayerState.Idle;

        public float TimeInState => UnityEngine.Time.time - enteredAt;

        public event Action<PlayerState, PlayerState> Changed;

        /// <summary>Switches state. Returns false if it was already in that state.</summary>
        public bool Set(PlayerState next)
        {
            if (next == Current) return false;
            Previous = Current;
            Current = next;
            enteredAt = UnityEngine.Time.time;
            Changed?.Invoke(Previous, Current);
            return true;
        }
    }
}
