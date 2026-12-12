using System;

namespace HillRacing.Gameplay
{
    /// <summary>
    /// Strict explicit finite state machine governing a single gameplay run.
    /// Rejects illegal state transitions and ensures gameplay controls are active only in Playing.
    /// </summary>
    public sealed class GameplayStateMachine
    {
        public GameplayRunState CurrentState { get; private set; }
        public bool IsPlayable => CurrentState == GameplayRunState.Playing;
        public bool IsRunActive => CurrentState == GameplayRunState.Playing || CurrentState == GameplayRunState.OutOfFuel;

        public event Action<GameplayRunState, GameplayRunState> StateChanged;

        public GameplayStateMachine(GameplayRunState initialState = GameplayRunState.Initializing)
        {
            CurrentState = initialState;
        }

        public bool CanTransitionTo(GameplayRunState target)
        {
            if (target == CurrentState)
            {
                return true;
            }

            return CurrentState switch
            {
                GameplayRunState.Initializing => target == GameplayRunState.Loading || target == GameplayRunState.Ready || target == GameplayRunState.Playing || target == GameplayRunState.Restarting,
                GameplayRunState.Loading => target == GameplayRunState.Ready || target == GameplayRunState.Playing || target == GameplayRunState.Restarting,
                GameplayRunState.Ready => target == GameplayRunState.Playing || target == GameplayRunState.Restarting,
                GameplayRunState.Playing => target == GameplayRunState.Paused || target == GameplayRunState.OutOfFuel || target == GameplayRunState.Crashing || target == GameplayRunState.GameOver || target == GameplayRunState.Restarting,
                GameplayRunState.OutOfFuel => target == GameplayRunState.Playing || target == GameplayRunState.Paused || target == GameplayRunState.Crashing || target == GameplayRunState.GameOver || target == GameplayRunState.Restarting,
                GameplayRunState.Paused => target == GameplayRunState.Playing || target == GameplayRunState.OutOfFuel || target == GameplayRunState.Restarting || target == GameplayRunState.GameOver,
                GameplayRunState.Crashing => target == GameplayRunState.GameOver || target == GameplayRunState.Restarting,
                GameplayRunState.GameOver => target == GameplayRunState.Results || target == GameplayRunState.Restarting,
                GameplayRunState.Results => target == GameplayRunState.Restarting,
                GameplayRunState.Restarting => target == GameplayRunState.Initializing || target == GameplayRunState.Loading || target == GameplayRunState.Ready || target == GameplayRunState.Playing,
                _ => false
            };
        }

        public bool TryTransitionTo(GameplayRunState target)
        {
            if (!CanTransitionTo(target))
            {
                return false;
            }

            if (target == CurrentState)
            {
                return true;
            }

            GameplayRunState previous = CurrentState;
            CurrentState = target;
            StateChanged?.Invoke(previous, target);
            return true;
        }

        public void ForceReset(GameplayRunState state = GameplayRunState.Initializing)
        {
            GameplayRunState previous = CurrentState;
            CurrentState = state;
            if (previous != state)
            {
                StateChanged?.Invoke(previous, state);
            }
        }
    }
}
