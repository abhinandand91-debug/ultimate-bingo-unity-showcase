
namespace Bingo.App.Flow
{
    /// <summary>What states are allowed to see of the machine (so they can request transitions, nothing more).</summary>
    public interface IStateSwitcher
    {
        void Change<TState>() where TState : class, IGameState;
        void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload>;
    }
}
