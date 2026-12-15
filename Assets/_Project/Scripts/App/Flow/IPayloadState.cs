
namespace Bingo.App.Flow
{
    /// <summary>Like <see cref="IGameState"/>, but it is given data when it starts (for example the finished round for the result screen).</summary>
    public interface IPayloadState<in TPayload>
    {
        void Enter(TPayload payload);
        void Exit();
    }
}
