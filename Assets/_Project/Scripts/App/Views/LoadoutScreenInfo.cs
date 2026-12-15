using System.Collections.Generic;

namespace Bingo.App.Views
{
    /// <summary>Everything the loadout screen shows (title, goal, slot count and the power-up tiles).</summary>
    public sealed class LoadoutScreenInfo
    {
        public string Title { get; }
        public string Goal { get; }
        public int EquippedCount { get; }
        public int MaxSlots { get; }
        public IReadOnlyList<LoadoutTileInfo> Tiles { get; }

        public LoadoutScreenInfo(string title, string goal, int equippedCount, int maxSlots, IReadOnlyList<LoadoutTileInfo> tiles)
        {
            Title = title;
            Goal = goal;
            EquippedCount = equippedCount;
            MaxSlots = maxSlots;
            Tiles = tiles;
        }
    }
}
