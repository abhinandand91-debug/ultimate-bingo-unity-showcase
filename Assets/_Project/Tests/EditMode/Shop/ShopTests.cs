using System.Collections.Generic;
using System.Linq;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    /// <summary>Shared setup: a small catalog, a pretend store, an inventory, and the processor that connects them.</summary>
    public abstract class ShopTestBase
    {
        protected ShopCatalog Catalog;
        protected FakePurchaseService Store;
        protected PowerUpInventory Inventory;
        protected MemoryPurchaseLedger Ledger;
        protected PurchaseProcessor Processor;
        protected MemoryAnalyticsSink Sink;
        protected AnalyticsService Analytics;

        [SetUp]
        public void BaseSetUp()
        {
            Catalog = ScriptableObject.CreateInstance<ShopCatalog>();
            Catalog.Products = new[]
            {
                new ShopProduct
                {
                    id = "freeze_pack", storeProductId = "store.freeze", title = "Freeze Pack", fallbackPrice = "$0.99",
                    contents = new[] { new ProductContent { powerUp = PowerUpId.Freeze, amount = 5 } }
                },
                new ShopProduct
                {
                    id = "starter", storeProductId = "store.starter", title = "Starter", fallbackPrice = "$1.99", oneTime = true, badge = "ONE TIME",
                    contents = new[]
                    {
                        new ProductContent { powerUp = PowerUpId.FreeDaub, amount = 3 },
                        new ProductContent { powerUp = PowerUpId.Shield, amount = 3 }
                    }
                }
            };
            Store = new FakePurchaseService();
            Inventory = new PowerUpInventory(new MemoryInventoryStore());
            Ledger = new MemoryPurchaseLedger();
            Sink = new MemoryAnalyticsSink();
            Analytics = new AnalyticsService(new MemoryAnalyticsConsent(ConsentState.Granted), new[] { Sink });
            Processor = new PurchaseProcessor(Store, Catalog, Inventory, Ledger, Analytics);
            Store.Initialize(Catalog);
        }

        [TearDown]
        public void BaseTearDown()
        {
            Processor.Dispose();
            Object.DestroyImmediate(Catalog);
        }

        protected int EventCount(string name)
        {
            Analytics.Flush();
            return Sink.Events.Count(e => e.Contains("\"event\":\"" + name + "\""));
        }
    }

    public class PurchaseProcessorTests : ShopTestBase
    {
        [Test]
        public void ASuccessfulPurchase_AddsTheContents()
        {
            Store.Purchase("freeze_pack");
            Assert.AreEqual(5, Inventory.CountOf(PowerUpId.Freeze));
            Assert.AreEqual(1, EventCount(AnalyticsEvents.PurchaseSucceeded));
        }

        [Test]
        public void TheSamePaymentDeliveredTwice_PaysOnce()
        {
            var again = new PurchaseResult("freeze_pack", PurchaseStatus.Success, "tx-1");
            Store.PurchaseCompleted += _ => { };
            RaiseTwice(again);

            Assert.AreEqual(5, Inventory.CountOf(PowerUpId.Freeze));
        }

        void RaiseTwice(PurchaseResult result)
        {
            // Call the processor the way a store re-delivery would: the same transaction id, twice.
            var field = typeof(FakePurchaseService).GetField("PurchaseCompleted", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var handler = (System.Action<PurchaseResult>)field.GetValue(Store);
            handler(result);
            handler(result);
        }

        [Test]
        public void TwoDifferentPayments_BothPay()
        {
            Store.Purchase("freeze_pack");
            Store.Purchase("freeze_pack");
            Assert.AreEqual(10, Inventory.CountOf(PowerUpId.Freeze));
        }

        [Test]
        public void AOneTimeProduct_PaysOnlyOnce_EvenIfARestoreDeliversItAgain()
        {
            Store.Purchase("starter");
            Assert.AreEqual(3, Inventory.CountOf(PowerUpId.FreeDaub));
            Assert.IsTrue(Ledger.OwnsOneTime("starter"));

            Store.Restore();                                    // a different transaction id, same product
            Assert.AreEqual(3, Inventory.CountOf(PowerUpId.FreeDaub), "a restore must never pay a one-time product again");
            Assert.AreEqual(3, Inventory.CountOf(PowerUpId.Shield));
        }

        [Test]
        public void AFailedOrCancelledPurchase_GrantsNothing()
        {
            Store.NextOutcome = PurchaseStatus.Failed;
            Store.Purchase("freeze_pack");
            Store.NextOutcome = PurchaseStatus.Cancelled;
            Store.Purchase("freeze_pack");

            Assert.AreEqual(0, Inventory.CountOf(PowerUpId.Freeze));
            Assert.AreEqual(1, EventCount(AnalyticsEvents.PurchaseFailed), "a cancel is not a failure");
        }

        [Test]
        public void TheMessageTellsThePlayerWhatTheyGot_OrThatNothingWasCharged()
        {
            var messages = new List<string>();
            Processor.Processed += (r, m) => messages.Add(m);

            Store.Purchase("freeze_pack");
            Store.NextOutcome = PurchaseStatus.Failed;
            Store.Purchase("freeze_pack");
            Store.NextOutcome = PurchaseStatus.Cancelled;
            Store.Purchase("freeze_pack");

            StringAssert.Contains("5 Freeze", messages[0]);
            Assert.IsNotEmpty(messages[1], "a failure must explain itself");
            Assert.AreEqual("", messages[2], "cancelling is silent");
        }

        [Test]
        public void AnUnknownProduct_IsRefusedWithoutGranting()
        {
            string message = null;
            Processor.Processed += (r, m) => message = m;
            RaiseTwice(new PurchaseResult("does_not_exist", PurchaseStatus.Success, "tx-9"));
            Assert.IsNotEmpty(message);
            Assert.AreEqual(0, Inventory.CountOf(PowerUpId.Freeze));
        }
    }

    public class FakePurchaseServiceTests : ShopTestBase
    {
        [Test]
        public void ItBecomesReady_AndListsEveryProductWithItsFallbackPrice()
        {
            Assert.IsTrue(Store.IsReady);
            CollectionAssert.AreEqual(new[] { "freeze_pack", "starter" }, Store.Products.Select(p => p.ProductId).ToArray());
            Assert.AreEqual("$0.99", Store.Products[0].LocalizedPrice);
        }

        [Test]
        public void PurchasingBeforeItIsReady_Fails_WithoutThrowing()
        {
            var store = new FakePurchaseService();
            PurchaseResult? result = null;
            store.PurchaseCompleted += r => result = r;
            store.Purchase("freeze_pack");
            Assert.AreEqual(PurchaseStatus.Failed, result.Value.Status);
        }

        [Test]
        public void Restore_ReportsHowManyCameBack()
        {
            Store.Purchase("starter");
            int restored = -1;
            Store.RestoreCompleted += (ok, count) => restored = count;
            Store.Restore();
            Assert.AreEqual(1, restored);
        }

        [Test]
        public void TheUnavailableStore_FailsEveryRequestPolitely()
        {
            var store = new UnavailablePurchaseService();
            PurchaseResult? result = null;
            bool? restoreOk = null;
            store.PurchaseCompleted += r => result = r;
            store.RestoreCompleted += (ok, n) => restoreOk = ok;

            store.Purchase("x");
            store.Restore();
            Assert.IsFalse(store.IsReady);
            Assert.AreEqual(PurchaseStatus.Failed, result.Value.Status);
            Assert.IsFalse(restoreOk.Value);
        }
    }

    public class ShopStateTests : ShopTestBase
    {
        sealed class SpyShop : IShopView
        {
            public event System.Action<string> BuyClicked;
            public event System.Action RestoreClicked;
            public event System.Action BackClicked;
            public IReadOnlyList<ShopTileInfo> Tiles;
            public bool StoreAvailable;
            public string Message;
            public bool Busy;
            public void Show(IReadOnlyList<ShopTileInfo> tiles, bool storeAvailable) { Tiles = tiles; StoreAvailable = storeAvailable; }
            public void ShowMessage(string message) => Message = message;
            public void SetBusy(bool busy) => Busy = busy;
            public void Buy(string id) => BuyClicked?.Invoke(id);
            public void Restore() => RestoreClicked?.Invoke();
            public void Back() => BackClicked?.Invoke();
        }

        sealed class AnswerDialogs : IDialogService
        {
            public bool Accept = true;
            public string LastTitle, LastMessage;
            public void ShowPause(System.Action onResume, System.Action onQuit) { }
            public void ShowResult(GameResult result, System.Action onPlayAgain, System.Action onMenu, System.Action onNext = null) { }
            public void Confirm(string title, string message, System.Action<bool> onAnswered)
            {
                LastTitle = title;
                LastMessage = message;
                onAnswered(Accept);
            }
            public void CloseAll() { }
        }

        sealed class Switcher : IStateSwitcher
        {
            public string Last;
            public void Change<TState>() where TState : class, IGameState => Last = typeof(TState).Name;
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> => Last = typeof(TState).Name;
        }

        SpyShop _view;
        AnswerDialogs _dialogs;
        Switcher _switcher;
        ShopState _state;

        [SetUp]
        public void SetUp()
        {
            _view = new SpyShop();
            _dialogs = new AnswerDialogs();
            _switcher = new Switcher();
            _state = new ShopState(_view, Catalog, Store, Processor, Ledger, _dialogs, null, null, Analytics, _switcher);
            _state.Enter();
        }

        [TearDown]
        public void TearDown() => _state.Exit();

        [Test]
        public void ShowsEveryOffer_WithItsContentsAndPrice()
        {
            Assert.AreEqual(2, _view.Tiles.Count);
            Assert.AreEqual("5 Freeze", _view.Tiles[0].Contents);
            Assert.AreEqual("3 Free Daub, 3 Shield", _view.Tiles[1].Contents);
            Assert.AreEqual("$0.99", _view.Tiles[0].Price);
            Assert.AreEqual("ONE TIME", _view.Tiles[1].Badge);
            Assert.IsTrue(_view.StoreAvailable);
            Assert.AreEqual(1, EventCount(AnalyticsEvents.ShopOpened));
        }

        [Test]
        public void BuyingAsksFirst_ThenGrants_ThenTellsThePlayer()
        {
            _view.Buy("freeze_pack");

            StringAssert.Contains("Freeze Pack", _dialogs.LastMessage);
            StringAssert.Contains("5 Freeze", _dialogs.LastMessage);
            Assert.AreEqual(5, Inventory.CountOf(PowerUpId.Freeze));
            StringAssert.Contains("5 Freeze", _view.Message);
            Assert.IsFalse(_view.Busy, "the screen is usable again once it is done");
            Assert.AreEqual(1, EventCount(AnalyticsEvents.PurchaseStarted));
        }

        [Test]
        public void SayingNoToTheConfirmation_BuysNothing()
        {
            _dialogs.Accept = false;
            _view.Buy("freeze_pack");

            Assert.AreEqual(0, Inventory.CountOf(PowerUpId.Freeze));
            Assert.AreEqual(0, EventCount(AnalyticsEvents.PurchaseStarted));
            Assert.IsFalse(_view.Busy);
        }

        [Test]
        public void AFailedPurchase_ShowsAKindMessage_AndKeepsTheShopOpen()
        {
            Store.NextOutcome = PurchaseStatus.Failed;
            _view.Buy("freeze_pack");

            Assert.AreEqual(0, Inventory.CountOf(PowerUpId.Freeze));
            Assert.IsNotEmpty(_view.Message);
            Assert.IsFalse(_view.Busy);
            Assert.IsNull(_switcher.Last);
        }

        [Test]
        public void AOneTimeProductBecomesUnavailable_AfterItIsBought()
        {
            Assert.IsTrue(_view.Tiles[1].CanBuy);
            _view.Buy("starter");
            Assert.IsFalse(_view.Tiles[1].CanBuy);
            Assert.IsTrue(_view.Tiles[0].CanBuy, "repeatable packs stay available");
        }

        [Test]
        public void Restore_ShowsTheOutcome_AndRecordsIt()
        {
            _view.Buy("starter");
            _view.Restore();

            StringAssert.Contains("Restored", _view.Message);
            Assert.AreEqual(1, EventCount(AnalyticsEvents.PurchasesRestored));
            Assert.AreEqual(3, Inventory.CountOf(PowerUpId.FreeDaub), "restoring must not pay again");
            Assert.IsFalse(_view.Busy);
        }

        [Test]
        public void BackReturnsToTheMenu()
        {
            _view.Back();
            Assert.AreEqual(nameof(MenuState), _switcher.Last);
        }

        [Test]
        public void WithoutAStore_TheShopStillOpens_AndSaysSo()
        {
            _state.Exit();
            var unavailable = new UnavailablePurchaseService();
            var processor = new PurchaseProcessor(unavailable, Catalog, Inventory, Ledger, Analytics);
            var state = new ShopState(_view, Catalog, unavailable, processor, Ledger, _dialogs, null, null, Analytics, _switcher);
            state.Enter();

            Assert.IsFalse(_view.StoreAvailable);
            _view.Buy("freeze_pack");
            Assert.AreEqual(0, Inventory.CountOf(PowerUpId.Freeze));
            StringAssert.Contains("not available", _view.Message);
            state.Exit();
            processor.Dispose();
            _state.Enter();
        }
    }
}
