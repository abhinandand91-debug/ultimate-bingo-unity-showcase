using System;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>One offer in the shop: name, an icon with a count for every power-up inside, a price button and an optional badge.</summary>
    public sealed class ShopTileView : MonoBehaviour
    {
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] PowerUpSkinSet skins;
        [Tooltip("One slot per kind of power-up the tile can show.")]
        [SerializeField] GameObject[] itemSlots;
        [SerializeField] Image[] itemIcons;
        [SerializeField] TMP_Text[] itemCounts;
        [SerializeField] Button buyButton;
        [SerializeField] TMP_Text priceLabel;
        [SerializeField] GameObject badge;
        [SerializeField] TMP_Text badgeLabel;

        public event Action<string> Clicked;

        string _id;

        void Awake() => buyButton.onClick.AddListener(() => Clicked?.Invoke(_id));

        public void Bind(ShopTileInfo info, bool interactable)
        {
            _id = info.Id;
            titleLabel.text = info.Title;
            priceLabel.text = info.CanBuy ? info.Price : "OWNED";
            buyButton.interactable = info.CanBuy && interactable;
            badge.SetActive(!string.IsNullOrEmpty(info.Badge));
            badgeLabel.text = info.Badge ?? "";
            ShowItems(info);
        }

        void ShowItems(ShopTileInfo info)
        {
            for (int i = 0; i < itemSlots.Length; i++)
            {
                bool used = i < info.Items.Count;
                itemSlots[i].SetActive(used);
                if (!used) continue;

                var item = info.Items[i];
                var skin = skins != null ? skins.Get(item.PowerUp) : default;
                itemIcons[i].sprite = skin.icon;
                itemIcons[i].enabled = skin.icon != null;
                itemCounts[i].text = "x" + item.Amount;
            }
        }
    }
}
