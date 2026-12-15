using System;
using System.Collections.Generic;
using Bingo.App;

namespace Bingo.Infrastructure
{
    /// <summary>
    /// A pretend store for the editor, development builds and tests: every purchase succeeds at once (or fails/cancels
    /// when told to) and prices come from the catalog. Never used in a release build (see the Boot scene setup).
    /// </summary>
    public sealed class FakePurchaseService : IPurchaseService
    {
        readonly List<StoreProductInfo> _products = new List<StoreProductInfo>();
        readonly Dictionary<string, ShopProduct> _byId = new Dictionary<string, ShopProduct>();
        readonly HashSet<string> _ownedOneTime = new HashSet<string>();
        int _transactions;

        public bool IsReady { get; private set; }
        public IReadOnlyList<StoreProductInfo> Products => _products;

        /// <summary>What the next purchase does. Set it from a test or a debug menu.</summary>
        public PurchaseStatus NextOutcome = PurchaseStatus.Success;

        public event Action<PurchaseResult> PurchaseCompleted;
        public event Action<bool, int> RestoreCompleted;
        public event Action ReadyChanged;

        public void Initialize(ShopCatalog catalog)
        {
            _products.Clear();
            _byId.Clear();
            foreach (var product in catalog.Products)
            {
                _byId[product.id] = product;
                _products.Add(new StoreProductInfo(product.id, product.fallbackPrice));
            }
            IsReady = true;
            ReadyChanged?.Invoke();
        }

        public void Purchase(string productId)
        {
            if (!IsReady || !_byId.TryGetValue(productId, out var product))
            {
                PurchaseCompleted?.Invoke(new PurchaseResult(productId, PurchaseStatus.Failed, null, "The store is not available."));
                return;
            }

            switch (NextOutcome)
            {
                case PurchaseStatus.Cancelled:
                    PurchaseCompleted?.Invoke(new PurchaseResult(productId, PurchaseStatus.Cancelled));
                    break;
                case PurchaseStatus.Failed:
                    PurchaseCompleted?.Invoke(new PurchaseResult(productId, PurchaseStatus.Failed, null, "The (pretend) payment failed."));
                    break;
                default:
                    if (product.oneTime) _ownedOneTime.Add(productId);
                    PurchaseCompleted?.Invoke(new PurchaseResult(productId, PurchaseStatus.Success, "fake-" + (++_transactions)));
                    break;
            }
        }

        /// <summary>Re-delivers every one-time product "bought" this session, like a real store restoring non-consumables.</summary>
        public void Restore()
        {
            int count = 0;
            foreach (var productId in _ownedOneTime)
            {
                PurchaseCompleted?.Invoke(new PurchaseResult(productId, PurchaseStatus.Success, "fake-restore-" + (++_transactions)));
                count++;
            }
            RestoreCompleted?.Invoke(true, count);
        }
    }
}
