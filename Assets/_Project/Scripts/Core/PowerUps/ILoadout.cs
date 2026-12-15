using System;
using System.Collections.Generic;
using System.Text;

namespace Bingo.Core
{
    /// <summary>Which power-ups the player brings into a round (at most <see cref="MaxSlots"/>).</summary>
    public interface ILoadout
    {
        int MaxSlots { get; }
        IReadOnlyList<PowerUpId> Equipped { get; }
        event Action Changed;

        bool IsEquipped(PowerUpId id);
        /// <returns>False when it is already equipped or every slot is taken.</returns>
        bool TryEquip(PowerUpId id);
        bool Unequip(PowerUpId id);
    }
}
