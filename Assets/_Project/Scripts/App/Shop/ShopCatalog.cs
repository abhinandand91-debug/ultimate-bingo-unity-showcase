using System.Collections.Generic;
using System.Linq;
using Bingo.Core;
using UnityEngine;

namespace Bingo.App
{
    /// <summary>The list of things for sale. Edit it in the Inspector; the store ids must match the store listings.</summary>
    [CreateAssetMenu(menuName = "Bingo/Shop Catalog", fileName = "ShopCatalog")]
    public sealed class ShopCatalog : ScriptableObject
    {
        [SerializeField] ShopProduct[] products = new ShopProduct[0];

        public ShopProduct[] Products { get => products; set => products = value; }
        public int Count => products?.Length ?? 0;

        public ShopProduct Find(string id) => products?.FirstOrDefault(p => p.id == id);
        public ShopProduct FindByStoreId(string storeId) => products?.FirstOrDefault(p => p.storeProductId == storeId);

        /// <summary>"3 Free Daub, 3 Freeze": what a product contains, in plain words.</summary>
        public static string Describe(ShopProduct product)
        {
            var parts = new List<string>();
            foreach (var content in product.contents) parts.Add($"{content.amount} {PowerUpNames.Display(content.powerUp)}");
            return string.Join(", ", parts);
        }
    }
}
