using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Creates the power-up controller for a round from the player's loadout.</summary>
    public interface IPowerUpFactory
    {
        PowerUpController Create(IBingoSession session);
    }
}
