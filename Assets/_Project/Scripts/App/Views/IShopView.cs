using System;
using System.Collections.Generic;

namespace Bingo.App.Views
{
    /// <summary>One kind of power-up inside an offer, shown as an icon with a count.</summary>
    public readonly struct ShopTileItem
    {
        public Bingo.Core.PowerUpId PowerUp { get; }
        public int Amount { get; }

        public ShopTileItem(Bingo.Core.PowerUpId powerUp, int amount)
        {
            PowerUp = powerUp;
            Amount = amount;
        }
    }

    /// <summary>What one offer on the shop screen shows.</summary>
    public readonly struct ShopTileInfo
    {
        public string Id { get; }
        public string Title { get; }
        public string Contents { get; }
        public string Price { get; }
        public string Badge { get; }
        /// <summary>False for a one-time product the player already owns.</summary>
        public bool CanBuy { get; }
        public IReadOnlyList<ShopTileItem> Items { get; }

        public ShopTileInfo(string id, string title, string contents, string price, string badge, bool canBuy,
            IReadOnlyList<ShopTileItem> items = null)
        {
            Items = items ?? new ShopTileItem[0];
            Id = id;
            Title = title;
            Contents = contents;
            Price = price;
            Badge = badge;
            CanBuy = canBuy;
        }
    }

    public interface IShopView
    {
        event Action<string> BuyClicked;
        event Action RestoreClicked;
        event Action BackClicked;

        void Show(IReadOnlyList<ShopTileInfo> tiles, bool storeAvailable);
        /// <summary>A short note (such as "Added to your inventory") that fades by itself.</summary>
        void ShowMessage(string message);
        /// <summary>Stops the buttons while a purchase is in progress.</summary>
        void SetBusy(bool busy);
    }
}
