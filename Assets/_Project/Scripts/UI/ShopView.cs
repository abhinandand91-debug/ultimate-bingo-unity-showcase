using System;
using System.Collections;
using System.Collections.Generic;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>The shop screen: a scrolling list of offers, a restore button and a short status message.</summary>
    public sealed class ShopView : MonoBehaviour, IShopView
    {
        [SerializeField] ShopTileView tilePrefab;
        [SerializeField] RectTransform content;
        [SerializeField] TMP_Text messageLabel;
        [SerializeField] TMP_Text storeStatusLabel;
        [SerializeField] Button restoreButton;
        [SerializeField] Button backButton;
        [Tooltip("Covers the list and blocks taps while a purchase is in progress.")]
        [SerializeField] GameObject busyOverlay;

        readonly List<ShopTileView> _tiles = new List<ShopTileView>();
        readonly List<bool> _canBuy = new List<bool>();
        Coroutine _message;

        public event Action<string> BuyClicked;
        public event Action RestoreClicked;
        public event Action BackClicked;

        void Awake()
        {
            restoreButton.onClick.AddListener(() => RestoreClicked?.Invoke());
            backButton.onClick.AddListener(() => BackClicked?.Invoke());
            busyOverlay.SetActive(false);
            messageLabel.text = "";
        }

        public void Show(IReadOnlyList<ShopTileInfo> tiles, bool storeAvailable)
        {
            while (_tiles.Count < tiles.Count)
            {
                var tile = Instantiate(tilePrefab, content);
                tile.Clicked += id => BuyClicked?.Invoke(id);
                _tiles.Add(tile);
            }

            for (int i = 0; i < _tiles.Count; i++)
            {
                bool used = i < tiles.Count;
                _tiles[i].gameObject.SetActive(used);
                if (used) _tiles[i].Bind(tiles[i], storeAvailable);
            }
            storeStatusLabel.text = storeAvailable ? "" : "The store is not available right now.";
            restoreButton.interactable = storeAvailable;
        }

        public void ShowMessage(string message) => Tween.Play(this, ref _message, MessageRoutine(message));

        public void SetBusy(bool busy) => busyOverlay.SetActive(busy);

        IEnumerator MessageRoutine(string message)
        {
            messageLabel.text = message;
            yield return new WaitForSecondsRealtime(4f);
            messageLabel.text = "";
        }
    }
}
