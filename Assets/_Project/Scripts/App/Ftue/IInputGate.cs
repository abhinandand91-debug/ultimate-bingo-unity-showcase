using Bingo.Core;

namespace Bingo.App
{
    /// <summary>
    /// Decides whether a tap is allowed right now. Normal play allows everything; the tutorial only allows the one
    /// action the current step is teaching, so a new player cannot get lost.
    /// </summary>
    public interface IInputGate
    {
        bool CanTapCell(int cellIndex);
        bool CanUsePowerUp(PowerUpId id);
    }

    /// <summary>The gate of normal play: everything is allowed.</summary>
    public sealed class OpenInputGate : IInputGate
    {
        public bool CanTapCell(int cellIndex) => true;
        public bool CanUsePowerUp(PowerUpId id) => true;
    }
}
