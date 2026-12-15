using System.Collections.Generic;
using Bingo.App.Views;

namespace Bingo.App.Flow
{
    /// <summary>
    /// The shop. It only lists what is for sale and starts purchases the player asks for: no pop-ups, no countdown
    /// offers. Contents and price are shown before buying, and a confirm step repeats them once more.
    /// </summary>
    public sealed class ShopState : IGameState
    {
        readonly IShopView _view;
        readonly ShopCatalog _catalog;
        readonly IPurchaseService _store;
        readonly PurchaseProcessor _processor;
        readonly IPurchaseLedger _ledger;
        readonly IDialogService _dialogs;
        readonly IScreenService _screens;
        readonly IAudioService _audio;
        readonly IAnalyticsService _analytics;
        readonly IStateSwitcher _switcher;

        bool _busy;

        public ShopState(IShopView view, ShopCatalog catalog, IPurchaseService store, PurchaseProcessor processor,
            IPurchaseLedger ledger, IDialogService dialogs, IScreenService screens, IAudioService audio,
            IAnalyticsService analytics, IStateSwitcher switcher)
        {
            _view = view ?? new NullShopView();
            _catalog = catalog;
            _store = store;
            _processor = processor;
            _ledger = ledger;
            _dialogs = dialogs ?? new NullDialogService();
            _screens = screens ?? new NullScreenService();
            _audio = audio ?? new NullAudioService();
            _analytics = analytics ?? new NullAnalyticsService();
            _switcher = switcher;
        }

        public void Enter()
        {
            _busy = false;
            Refresh();
            _screens.ShowOnly(ScreenId.Shop);
            _analytics.Track(AnalyticsEvents.ShopOpened);

            _view.BuyClicked += OnBuy;
            _view.RestoreClicked += OnRestore;
            _view.BackClicked += OnBack;
            _processor.Processed += OnProcessed;
            _store.ReadyChanged += Refresh;
            _store.RestoreCompleted += OnRestoreCompleted;
        }

        public void Exit()
        {
            _view.BuyClicked -= OnBuy;
            _view.RestoreClicked -= OnRestore;
            _view.BackClicked -= OnBack;
            _processor.Processed -= OnProcessed;
            _store.ReadyChanged -= Refresh;
            _store.RestoreCompleted -= OnRestoreCompleted;
        }

        /// <summary>Rebuilds the list: real store prices when known, the catalog's fallback otherwise.</summary>
        void Refresh()
        {
            var prices = new Dictionary<string, string>();
            foreach (var info in _store.Products) prices[info.ProductId] = info.LocalizedPrice;

            var tiles = new List<ShopTileInfo>();
            foreach (var product in _catalog.Products)
            {
                string price = prices.TryGetValue(product.id, out var localized) ? localized : product.fallbackPrice;
                bool owned = product.oneTime && _ledger.OwnsOneTime(product.id);
                tiles.Add(new ShopTileInfo(product.id, product.title, ShopCatalog.Describe(product), price, product.badge, canBuy: !owned, items: ItemsOf(product)));
            }
            _view.Show(tiles, _store.IsReady);
        }

        static List<ShopTileItem> ItemsOf(ShopProduct product)
        {
            var items = new List<ShopTileItem>();
            foreach (var content in product.contents) items.Add(new ShopTileItem(content.powerUp, content.amount));
            return items;
        }

        void OnBuy(string productId)
        {
            if (_busy) return;
            var product = _catalog.Find(productId);
            if (product == null) return;

            _audio.Play(SfxId.ButtonClick);
            _dialogs.Confirm("BUY NOW?",
                $"{product.title}: {ShopCatalog.Describe(product)}.",
                accepted =>
                {
                    if (!accepted) return;
                    SetBusy(true);
                    _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.PurchaseStarted).With("product", product.id));
                    _store.Purchase(productId);
                });
        }

        void OnRestore()
        {
            if (_busy) return;
            _audio.Play(SfxId.ButtonClick);
            SetBusy(true);
            _store.Restore();
        }

        void OnProcessed(PurchaseResult result, string message)
        {
            SetBusy(false);
            if (!string.IsNullOrEmpty(message)) _view.ShowMessage(message);
            if (result.Status == PurchaseStatus.Success) _audio.Play(SfxId.Win);
            Refresh();
        }

        void OnRestoreCompleted(bool ok, int count)
        {
            SetBusy(false);
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.PurchasesRestored).With("ok", ok).With("count", count));
            _view.ShowMessage(!ok ? "Could not reach the store." : count == 0 ? "Nothing to restore." : $"Restored {count} purchase(s).");
            Refresh();
        }

        void SetBusy(bool busy)
        {
            _busy = busy;
            _view.SetBusy(busy);
        }

        void OnBack()
        {
            _audio.Play(SfxId.ButtonClick);
            _switcher.Change<MenuState>();
        }
    }
}
