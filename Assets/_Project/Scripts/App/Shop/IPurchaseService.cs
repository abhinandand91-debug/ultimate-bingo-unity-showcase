using System;
using System.Collections.Generic;

namespace Bingo.App
{
    /// <summary>
    /// Talks to the platform store (App Store / Google Play). The rest of the game only knows this interface, so the
    /// shop can be tested with a pretend store and the real billing SDK stays in one place.
    /// </summary>
    public interface IPurchaseService
    {
        /// <summary>The store connection is up and prices are known.</summary>
        bool IsReady { get; }
        IReadOnlyList<StoreProductInfo> Products { get; }

        /// <summary>Raised for every finished attempt, and also for purchases that finish later (for example after a restart).</summary>
        event Action<PurchaseResult> PurchaseCompleted;
        /// <summary>Raised when a restore finished: whether it worked and how many purchases came back.</summary>
        event Action<bool, int> RestoreCompleted;
        /// <summary>Raised when the store becomes ready (or stops being ready).</summary>
        event Action ReadyChanged;

        /// <summary>Connects to the store and asks for the prices of the catalog's products.</summary>
        void Initialize(ShopCatalog catalog);

        /// <summary>Starts a purchase by our product id. The outcome arrives through <see cref="PurchaseCompleted"/>.</summary>
        void Purchase(string productId);

        /// <summary>Asks the store for purchases this player already made (required on iOS for one-time products).</summary>
        void Restore();
    }
}
