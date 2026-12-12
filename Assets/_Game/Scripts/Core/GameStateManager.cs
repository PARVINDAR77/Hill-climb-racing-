using System;

namespace HillRacing.Core
{
    public sealed class GameStateManager : IGameStateService
    {
        public GameState CurrentState { get; private set; }

        public event Action<GameState, GameState> StateChanged;

        public GameStateManager(GameState initialState = GameState.Uninitialized)
        {
            CurrentState = initialState;
        }

        public bool SetState(GameState nextState)
        {
            if (CurrentState == nextState)
            {
                return false;
            }

            GameState previousState = CurrentState;
            CurrentState = nextState;
            StateChanged?.Invoke(previousState, nextState);
            return true;
        }
    }
}
