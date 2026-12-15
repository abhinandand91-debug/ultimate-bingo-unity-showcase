
namespace Bingo.App.Flow
{
    /// <summary>A screen-level step of the app (menu, level select, play, ...). Enter when it becomes active, Exit when it stops.</summary>
    public interface IGameState
    {
        void Enter();
        void Exit();
    }
}
