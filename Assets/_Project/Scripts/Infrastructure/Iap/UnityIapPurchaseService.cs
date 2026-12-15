using System;
using System.Collections.Generic;
using System.Linq;
using Bingo.App;
using UnityEngine;
using UnityEngine.Purchasing;
using IPurchaseService = Bingo.App.IPurchaseService;

namespace Bingo.Infrastructure.Iap
{
    /// <summary>
    /// The real store (App Store / Google Play) through Unity IAP 5. It lives in its own assembly that only exists while
    /// the com.unity.purchasing package is installed, and offers itself through <see cref="PurchaseServiceRegistry"/>.
    ///
    /// Order of events for a purchase: the store reports a PENDING order, we grant the contents first (the grant is safe
    /// to repeat), and only then confirm the order. If the grant fails the order stays pending and the store delivers it
    /// again next start, so a player is never charged without getting what they paid for.
    /// </summary>
    public sealed class UnityIapPurchaseService : IPurchaseService
    {
        StoreController _store;
        ShopCatalog _catalog;
        readonly List<StoreProductInfo> _products = new List<StoreProductInfo>();
        int _restoredInThisRestore;
        bool _restoring;

        public bool IsReady { get; private set; }
        public IReadOnlyList<StoreProductInfo> Products => _products;

        public event Action<PurchaseResult> PurchaseCompleted;
        public event Action<bool, int> RestoreCompleted;
        public event Action ReadyChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegisterWithTheGame() => PurchaseServiceRegistry.Register(() => new UnityIapPurchaseService());

        public async void Initialize(ShopCatalog catalog)
        {
            _catalog = catalog;
            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnStoreConnected += OnStoreConnected;
                _store.OnStoreDisconnected += description => SetReady(false, "Store disconnected: " + description.message);
                _store.OnProductsFetched += OnProductsFetched;
                _store.OnProductsFetchFailed += failure => SetReady(false, "Could not load products: " + failure.FailureReason);
                _store.OnPurchasePending += OnPurchasePending;
                _store.OnPurchaseFailed += OnPurchaseFailed;
                _store.OnPurchaseConfirmed += _ => { };

                await _store.Connect();
            }
            catch (Exception e)
            {
                SetReady(false, "Store unavailable: " + e.Message);
            }
        }

        public void Purchase(string productId)
        {
            var product = _catalog?.Find(productId);
            if (!IsReady || product == null)
            {
                PurchaseCompleted?.Invoke(new PurchaseResult(productId, PurchaseStatus.Failed, null, "The store is not available right now."));
                return;
            }
            _store.PurchaseProduct(product.storeProductId);
        }

        public void Restore()
        {
            if (_store == null)
            {
                RestoreCompleted?.Invoke(false, 0);
                return;
            }

            _restoring = true;
            _restoredInThisRestore = 0;
            _store.RestoreTransactions((success, error) =>
            {
                _restoring = false;
                RestoreCompleted?.Invoke(success, _restoredInThisRestore);
            });
        }

        // ───────────────────────── store callbacks ─────────────────────────

        void OnStoreConnected()
        {
            var definitions = _catalog.Products
                .Select(p => new ProductDefinition(p.storeProductId, p.oneTime ? ProductType.NonConsumable : ProductType.Consumable))
                .ToList();
            _store.FetchProducts(definitions);
        }

        void OnProductsFetched(List<Product> fetched)
        {
            _products.Clear();
            foreach (var product in fetched)
            {
                var ours = _catalog.FindByStoreId(product.definition.id);
                if (ours != null) _products.Add(new StoreProductInfo(ours.id, product.metadata.localizedPriceString));
            }
            SetReady(true, null);
        }

        void OnPurchasePending(PendingOrder order)
        {
            var storeId = order.CartOrdered.Items().First().Product.definition.id;
            var ours = _catalog.FindByStoreId(storeId);
            if (ours == null)
            {
                Debug.LogWarning("IAP: a purchase arrived for an unknown product: " + storeId);
                return;                                                      // left pending on purpose: never confirm what we cannot deliver
            }

            try
            {
                if (_restoring) _restoredInThisRestore++;
                PurchaseCompleted?.Invoke(new PurchaseResult(ours.id, PurchaseStatus.Success, order.Info.TransactionID));
                _store.ConfirmPurchase(order);                               // only after the contents were granted
            }
            catch (Exception e)
            {
                Debug.LogError("IAP: granting a purchase failed, it stays pending and will be delivered again: " + e);
            }
        }

        void OnPurchaseFailed(FailedOrder order)
        {
            var storeId = order.CartOrdered.Items().FirstOrDefault()?.Product?.definition.id;
            var ours = storeId == null ? null : _catalog.FindByStoreId(storeId);
            string id = ours?.id ?? storeId ?? "";

            var status = order.FailureReason == PurchaseFailureReason.UserCancelled ? PurchaseStatus.Cancelled : PurchaseStatus.Failed;
            PurchaseCompleted?.Invoke(new PurchaseResult(id, status, null, Friendly(order.FailureReason)));
        }

        static string Friendly(PurchaseFailureReason reason)
        {
            switch (reason)
            {
                case PurchaseFailureReason.PaymentDeclined: return "The payment was declined. You were not charged.";
                case PurchaseFailureReason.ExistingPurchasePending: return "Another purchase is still being processed.";
                case PurchaseFailureReason.ProductUnavailable: return "This item is not available right now.";
                case PurchaseFailureReason.PurchasingUnavailable:
                case PurchaseFailureReason.StoreNotConnected: return "The store is not available right now.";
                default: return "The purchase did not go through. You were not charged.";
            }
        }

        void SetReady(bool ready, string problem)
        {
            if (!string.IsNullOrEmpty(problem)) Debug.LogWarning("IAP: " + problem);
            if (IsReady == ready) return;
            IsReady = ready;
            ReadyChanged?.Invoke();
        }
    }
}
