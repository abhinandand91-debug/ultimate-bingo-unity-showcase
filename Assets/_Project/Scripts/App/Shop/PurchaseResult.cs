namespace Bingo.App
{
    public enum PurchaseStatus
    {
        /// <summary>The store confirmed the payment.</summary>
        Success,
        /// <summary>The player backed out. Not an error: no message needed.</summary>
        Cancelled,
        /// <summary>Something went wrong (no network, store problem, ...).</summary>
        Failed
    }

    /// <summary>What the store reported for one purchase attempt.</summary>
    public readonly struct PurchaseResult
    {
        /// <summary>Our product id (not the store's).</summary>
        public string ProductId { get; }
        public PurchaseStatus Status { get; }
        /// <summary>The store's id for this payment. The same payment always has the same id, which is what makes a grant safe to repeat.</summary>
        public string TransactionId { get; }
        public string Message { get; }

        public PurchaseResult(string productId, PurchaseStatus status, string transactionId = null, string message = null)
        {
            ProductId = productId;
            Status = status;
            TransactionId = transactionId;
            Message = message;
        }
    }

    /// <summary>A product as the store describes it (its price is in the player's own currency).</summary>
    public readonly struct StoreProductInfo
    {
        public string ProductId { get; }
        public string LocalizedPrice { get; }

        public StoreProductInfo(string productId, string localizedPrice)
        {
            ProductId = productId;
            LocalizedPrice = localizedPrice;
        }
    }
}
