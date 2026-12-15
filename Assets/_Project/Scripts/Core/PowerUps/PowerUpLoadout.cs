using System;
using System.Collections.Generic;
using System.Text;

namespace Bingo.Core
{
    /// <summary>
    /// The saved choice. The first run (nothing saved) starts from <c>defaults</c>. Unknown or duplicate entries in a
    /// save are dropped and the list is cut to the slot limit, so a damaged save can never break a round.
    /// </summary>
    public sealed class PowerUpLoadout : ILoadout
    {
        readonly ILoadoutStore _store;
        readonly List<PowerUpId> _equipped = new List<PowerUpId>();

        public int MaxSlots { get; }
        public IReadOnlyList<PowerUpId> Equipped => _equipped;
        public event Action Changed;

        public PowerUpLoadout(ILoadoutStore store, int maxSlots, IEnumerable<PowerUpId> defaults = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            MaxSlots = Math.Max(1, maxSlots);

            string saved = _store.Load();
            if (saved == null)
            {
                if (defaults != null)
                    foreach (var id in defaults)
                        if (!_equipped.Contains(id) && _equipped.Count < MaxSlots) _equipped.Add(id);
                return;
            }

            foreach (var raw in saved.Split('\n'))
            {
                string line = raw.Trim();
                if (!line.StartsWith("slot=")) continue;
                if (Enum.TryParse(line.Substring(5), out PowerUpId id) && !_equipped.Contains(id) && _equipped.Count < MaxSlots)
                    _equipped.Add(id);
            }
        }

        public bool IsEquipped(PowerUpId id) => _equipped.Contains(id);

        public bool TryEquip(PowerUpId id)
        {
            if (_equipped.Contains(id) || _equipped.Count >= MaxSlots) return false;
            _equipped.Add(id);
            Persist();
            return true;
        }

        public bool Unequip(PowerUpId id)
        {
            if (!_equipped.Remove(id)) return false;
            Persist();
            return true;
        }

        void Persist()
        {
            var sb = new StringBuilder("version=1\n");
            foreach (var id in _equipped) sb.Append("slot=").Append(id).Append('\n');
            _store.Save(sb.ToString());
            Changed?.Invoke();
        }
    }
}
