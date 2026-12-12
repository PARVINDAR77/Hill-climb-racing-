using System;

namespace HillRacing.Core
{
    public interface IGameStateService
    {
        GameState CurrentState { get; }
        event Action<GameState, GameState> StateChanged;
        bool SetState(GameState nextState);
    }
}
