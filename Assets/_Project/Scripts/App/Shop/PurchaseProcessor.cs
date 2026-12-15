using System;
using Bingo.Core;

namespace Bingo.App
{
    /// <summary>
    /// Turns a confirmed payment into power-up charges. It lives for the whole app, so a purchase that finishes late
    /// (a payment that was pending, or one the store re-delivers after a restart) is still granted exactly once.
    ///
    /// Why it is safe to repeat: every grant has an id built from the store's transaction id (or, for one-time
    /// products, the product id), and the inventory pays a given id only once. Granting twice therefore changes nothing.
    /// </summary>
    public sealed class PurchaseProcessor : IDisposable
    {
        readonly ShopCatalog _catalog;
        readonly IPowerUpInventory _inventory;
        readonly IPurchaseLedger _ledger;
        readonly IAnalyticsService _analytics;
        readonly IPurchaseService _store;

        /// <summary>Raised after every finished attempt with the result and a message for the player (empty for a cancel).</summary>
        public event Action<PurchaseResult, string> Processed;

        public PurchaseProcessor(IPurchaseService store, ShopCatalog catalog, IPowerUpInventory inventory,
            IPurchaseLedger ledger, IAnalyticsService analytics)
        {
            _store = store;
            _catalog = catalog;
            _inventory = inventory;
            _ledger = ledger;
            _analytics = analytics ?? new NullAnalyticsService();
            _store.PurchaseCompleted += OnPurchaseCompleted;
        }

        public void Dispose() => _store.PurchaseCompleted -= OnPurchaseCompleted;

        void OnPurchaseCompleted(PurchaseResult result)
        {
            var product = _catalog.Find(result.ProductId);
            string message = Handle(result, product);
            Processed?.Invoke(result, message);
        }

        string Handle(PurchaseResult result, ShopProduct product)
        {
            if (product == null) return "That item is no longer available.";

            switch (result.Status)
            {
                case PurchaseStatus.Cancelled:
                    return "";
                case PurchaseStatus.Failed:
                    _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.PurchaseFailed).With("product", product.id));
                    return string.IsNullOrEmpty(result.Message) ? "The purchase did not go through. You were not charged." : result.Message;
            }

            // Success: pay the contents. Repeating this (same transaction) pays nothing the second time.
            bool newlyGranted = Grant(result, product);
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.PurchaseSucceeded).With("product", product.id).With("new", newlyGranted));
            return newlyGranted ? $"Added to your inventory: {ShopCatalog.Describe(product)}." : "You already have this.";
        }

        bool Grant(PurchaseResult result, ShopProduct product)
        {
            string key = product.oneTime
                ? $"purchase.onetime.{product.id}"                       // a restore or re-delivery must never pay a one-time product twice
                : $"purchase.{result.TransactionId ?? Guid.NewGuid().ToString("N")}";

            bool any = false;
            foreach (var content in product.contents)
                any |= _inventory.Grant(content.powerUp, content.amount, $"{key}.{content.powerUp}");

            if (product.oneTime) _ledger.MarkOwned(product.id);
            return any;
        }
    }
}
