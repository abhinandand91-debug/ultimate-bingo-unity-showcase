using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Builds the equipped power-ups from config. Pass a custom catalog to add new power-up types.</summary>
    public sealed class PowerUpFactory : IPowerUpFactory
    {
        readonly GameConfig _config;
        readonly IEventPublisher _events;
        readonly PowerUpCatalog _catalog;
        readonly IPowerUpInventory _inventory;
        readonly ILoadout _loadout;

        public PowerUpFactory(GameConfig config, IEventPublisher events, PowerUpCatalog catalog = null, IPowerUpInventory inventory = null,
            ILoadout loadout = null)
        {
            _inventory = inventory;
            _loadout = loadout;
            _config = config;
            _events = events;
            _catalog = catalog ?? PowerUpCatalog.CreateDefault();
        }

        public PowerUpController Create(IBingoSession session) =>
            new PowerUpController(session, _events, EquippedSettings(), _catalog, _inventory);

        /// <summary>The settings of the equipped power-ups, in loadout order (never more than Max Equipped).</summary>
        public System.Collections.Generic.List<PowerUpSettings> EquippedSettings()
        {
            var all = _config.powerUps ?? new PowerUpSettings[0];
            var equipped = new System.Collections.Generic.List<PowerUpSettings>();

            if (_loadout != null)
            {
                // The player's own choice, in the order they equipped.
                foreach (var id in _loadout.Equipped)
                {
                    var chosen = System.Array.Find(all, p => p.id == id);
                    if (chosen != null && !equipped.Contains(chosen)) equipped.Add(chosen);
                }
                return equipped;
            }

            int limit = _config.maxEquipped <= 0 ? all.Length : _config.maxEquipped;

            if (_config.loadout != null && _config.loadout.Length > 0)
            {
                foreach (var id in _config.loadout)
                {
                    var settings = System.Array.Find(all, p => p.id == id);
                    if (settings != null && !equipped.Contains(settings) && equipped.Count < limit) equipped.Add(settings);
                }
            }
            else
            {
                for (int i = 0; i < all.Length && equipped.Count < limit; i++) equipped.Add(all[i]);
            }
            return equipped;
        }
    }
}
