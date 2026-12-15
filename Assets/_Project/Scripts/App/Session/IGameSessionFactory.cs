using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Creates a fresh round (session) for the selected level.</summary>
    public interface IGameSessionFactory
    {
        IBingoSession Create();
    }
}
