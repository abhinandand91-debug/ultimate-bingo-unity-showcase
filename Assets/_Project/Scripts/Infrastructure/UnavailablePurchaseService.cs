using System;
using System.Collections.Generic;
using Bingo.App;

namespace Bingo.Infrastructure
{
    /// <summary>Used when no store is available (no billing SDK in this build): the shop shows "store unavailable" and nothing breaks.</summary>
    public sealed class UnavailablePurchaseService : IPurchaseService
    {
        public bool IsReady => false;
        public IReadOnlyList<StoreProductInfo> Products => new StoreProductInfo[0];

        public event Action<PurchaseResult> PurchaseCompleted;
        public event Action<bool, int> RestoreCompleted;
        public event Action ReadyChanged { add { } remove { } }

        public void Initialize(ShopCatalog catalog) { }

        public void Purchase(string productId) =>
            PurchaseCompleted?.Invoke(new PurchaseResult(productId, PurchaseStatus.Failed, null, "The store is not available right now."));

        public void Restore() => RestoreCompleted?.Invoke(false, 0);
    }
}
