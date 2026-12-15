using System.Collections.Generic;
using System.Text;

namespace Bingo.App
{
    /// <summary>Remembers which one-time products the player already owns, so the shop can stop offering them.</summary>
    public interface IPurchaseLedger
    {
        bool OwnsOneTime(string productId);
        void MarkOwned(string productId);
    }

    /// <summary>In-memory ledger, for tests and for runs without a save.</summary>
    public sealed class MemoryPurchaseLedger : IPurchaseLedger
    {
        readonly HashSet<string> _owned = new HashSet<string>();

        public bool OwnsOneTime(string productId) => _owned.Contains(productId);
        public void MarkOwned(string productId) => _owned.Add(productId);
    }
}
