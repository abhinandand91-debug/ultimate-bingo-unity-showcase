using System;
using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.App
{
    /// <summary>
    /// The power-ups of continuous play: nothing is saved or bought. Every game starts by refilling each power-up to the
    /// same number of charges, so a new game always begins with the full set.
    /// </summary>
    public sealed class ContinuousInventory : IPowerUpInventory
    {
        readonly PowerUpId[] _powerUps;
        readonly int _chargesPerGame;
        readonly Dictionary<PowerUpId, int> _counts = new Dictionary<PowerUpId, int>();

        public event Action<PowerUpId, int> Changed;

        public ContinuousInventory(IEnumerable<PowerUpId> powerUps, int chargesPerGame)
        {
            _powerUps = new List<PowerUpId>(powerUps).ToArray();
            _chargesPerGame = Math.Max(0, chargesPerGame);
            Refill();
        }

        /// <summary>Gives every power-up its full set of charges again (call at the start of each game).</summary>
        public void Refill()
        {
            foreach (var id in _powerUps)
            {
                _counts[id] = _chargesPerGame;
                Changed?.Invoke(id, _chargesPerGame);
            }
        }

        public int CountOf(PowerUpId id) => _counts.TryGetValue(id, out var n) ? n : 0;

        public bool Grant(PowerUpId id, int amount, string grantId = null)
        {
            if (amount <= 0) return false;
            _counts[id] = CountOf(id) + amount;
            Changed?.Invoke(id, _counts[id]);
            return true;
        }

        public bool TryConsume(PowerUpId id)
        {
            int before = CountOf(id);
            if (before <= 0) return false;
            _counts[id] = before - 1;
            Changed?.Invoke(id, before - 1);
            return true;
        }
    }
}
