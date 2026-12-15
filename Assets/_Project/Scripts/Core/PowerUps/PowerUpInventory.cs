using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bingo.Core
{
    /// <summary>
    /// Inventory logic with a small versioned text save ("version=1", "count=Freeze:3", "grant=level.0.first").
    /// Grants are recorded in the same write as the counts, so a crash can never pay a reward without remembering it.
    /// A save written by a newer version is read but never overwritten.
    /// </summary>
    public sealed class PowerUpInventory : IPowerUpInventory
    {
        public const int CurrentVersion = 1;
        public const int MaxPerPowerUp = 99;

        readonly IInventoryStore _store;
        readonly Dictionary<PowerUpId, int> _counts = new Dictionary<PowerUpId, int>();
        readonly HashSet<string> _grants = new HashSet<string>();
        readonly bool _readOnly;

        public event Action<PowerUpId, int> Changed;

        public PowerUpInventory(IInventoryStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _readOnly = !Load(_store.Load());
        }

        public int CountOf(PowerUpId id) => _counts.TryGetValue(id, out var n) ? n : 0;

        public bool Grant(PowerUpId id, int amount, string grantId = null)
        {
            if (amount <= 0) return false;
            if (grantId != null && _grants.Contains(grantId)) return false;

            int before = CountOf(id);
            int after = Math.Min(MaxPerPowerUp, before + amount);

            if (grantId != null) _grants.Add(grantId);      // remembered even when the stack was already full
            _counts[id] = after;
            Save();
            if (after != before) Changed?.Invoke(id, after);
            return after != before;
        }

        public bool TryConsume(PowerUpId id)
        {
            int before = CountOf(id);
            if (before <= 0) return false;

            _counts[id] = before - 1;
            Save();
            Changed?.Invoke(id, before - 1);
            return true;
        }

        // ───────────────────────── persistence ─────────────────────────

        /// <returns>False when the save came from a newer version (then it is kept untouched).</returns>
        bool Load(string data)
        {
            if (string.IsNullOrEmpty(data)) return true;

            int version = 0;
            foreach (var raw in data.Split('\n'))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                string key = line.Substring(0, eq), value = line.Substring(eq + 1);
                switch (key)
                {
                    case "version":
                        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out version);
                        break;
                    case "count":
                        int colon = value.IndexOf(':');
                        if (colon > 0
                            && Enum.TryParse(value.Substring(0, colon), out PowerUpId id)
                            && int.TryParse(value.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                            _counts[id] = Math.Max(0, Math.Min(MaxPerPowerUp, n));
                        break;
                    case "grant":
                        if (value.Length > 0) _grants.Add(value);
                        break;
                }
            }
            return version <= CurrentVersion;
        }

        void Save()
        {
            if (_readOnly) return;

            var sb = new StringBuilder();
            sb.Append("version=").Append(CurrentVersion).Append('\n');
            foreach (var pair in _counts)
                sb.Append("count=").Append(pair.Key).Append(':').Append(pair.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (var grant in _grants) sb.Append("grant=").Append(grant).Append('\n');
            _store.Save(sb.ToString());
        }
    }
}
