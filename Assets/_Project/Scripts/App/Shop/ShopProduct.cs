using System;
using Bingo.Core;
using UnityEngine;

namespace Bingo.App
{
    /// <summary>A number of charges of one power-up inside a product.</summary>
    [Serializable]
    public struct ProductContent
    {
        public PowerUpId powerUp;
        [Min(1)] public int amount;
    }

    /// <summary>
    /// One thing the player can buy. The contents are shown in full before buying (no mystery boxes), and nothing in a
    /// product is needed to progress: every power-up can also be earned by playing.
    /// </summary>
    [Serializable]
    public sealed class ShopProduct
    {
        [Tooltip("Our own stable id, used in saves and analytics. Never change it once released.")]
        public string id = "product";
        [Tooltip("The id this product has in the App Store / Google Play. Create it there with the same price tier.")]
        public string storeProductId = "com.company.bingo.product";
        public string title = "Pack";
        public ProductContent[] contents = new ProductContent[0];
        [Tooltip("Shown only when the store gives no price (offline or in the editor).")]
        public string fallbackPrice = "$0.99";
        [Tooltip("Can only ever be bought once (for example a starter bundle).")]
        public bool oneTime;
        [Tooltip("A short label on the tile, for example BEST VALUE. Leave empty for none.")]
        public string badge = "";
    }
}
