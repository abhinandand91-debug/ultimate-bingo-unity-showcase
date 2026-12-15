using System;
using System.Globalization;
using System.Text;

namespace Bingo.Core
{
    /// <summary>The player's owned power-up charges. Rewards add to it; using a power-up spends from it.</summary>
    public interface IPowerUpInventory
    {
        /// <summary>Raised after a count changed: the id and its new count.</summary>
        event Action<PowerUpId, int> Changed;

        int CountOf(PowerUpId id);

        /// <summary>
        /// Adds charges. Pass a stable <paramref name="grantId"/> for rewards that must only ever pay once
        /// (a level's first clear, the starter pack): repeating the same id changes nothing.
        /// </summary>
        /// <returns>True when charges were actually added.</returns>
        bool Grant(PowerUpId id, int amount, string grantId = null);

        /// <summary>Spends one charge. False (and nothing spent) when there are none.</summary>
        bool TryConsume(PowerUpId id);
    }
}
