using Bingo.Core;

namespace Bingo.App.Views
{
    /// <summary>What one power-up tile on the loadout screen shows.</summary>
    public readonly struct LoadoutTileInfo
    {
        public PowerUpId Id { get; }
        public string Name { get; }
        public string Description { get; }
        public int Owned { get; }
        public bool Equipped { get; }
        public bool Recommended { get; }

        public LoadoutTileInfo(PowerUpId id, string name, string description, int owned, bool equipped, bool recommended)
        {
            Id = id;
            Name = name;
            Description = description;
            Owned = owned;
            Equipped = equipped;
            Recommended = recommended;
        }
    }
}
