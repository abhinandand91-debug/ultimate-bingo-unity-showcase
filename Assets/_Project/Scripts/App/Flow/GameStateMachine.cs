using System;
using System.Collections.Generic;

namespace Bingo.App.Flow
{
    /// <summary>Runs the app flow: exactly one state is active at a time, and states ask to switch through <see cref="IStateSwitcher"/>.</summary>
    public sealed class GameStateMachine : IStateSwitcher
    {
        readonly Dictionary<Type, object> _states = new Dictionary<Type, object>();
        Action _exitCurrent;

        public void Register<TState>(TState state) where TState : class => _states[typeof(TState)] = state;

        public void Change<TState>() where TState : class, IGameState
        {
            var state = Resolve<TState>();
            Exit();
            _exitCurrent = state.Exit;
            state.Enter();
        }

        public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload>
        {
            var state = Resolve<TState>();
            Exit();
            _exitCurrent = state.Exit;
            state.Enter(payload);
        }

        public void Exit()
        {
            var exit = _exitCurrent;
            _exitCurrent = null;
            exit?.Invoke();
        }

        TState Resolve<TState>() where TState : class
        {
            if (!_states.TryGetValue(typeof(TState), out var state))
                throw new InvalidOperationException($"State {typeof(TState).Name} is not registered.");
            return (TState)state;
        }
    }
}
