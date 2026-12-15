using System;
using System.Collections;
using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>The pre-round screen where the player picks power-ups.</summary>
    public sealed class LoadoutView : MonoBehaviour, ILoadoutView
    {
        [SerializeField] LoadoutTileView tilePrefab;
        [SerializeField] RectTransform grid;
        [SerializeField] PowerUpSkinSet skins;
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text goalLabel;
        [SerializeField] TMP_Text slotsLabel;
        [SerializeField] TMP_Text messageLabel;
        [SerializeField] Button startButton;
        [SerializeField] Button backButton;

        readonly Dictionary<PowerUpId, LoadoutTileView> _tiles = new Dictionary<PowerUpId, LoadoutTileView>();
        Coroutine _message;

        public event Action<PowerUpId> ToggleClicked;
        public event Action StartClicked;
        public event Action BackClicked;

        void Awake()
        {
            startButton.onClick.AddListener(() => StartClicked?.Invoke());
            backButton.onClick.AddListener(() => BackClicked?.Invoke());
            messageLabel.text = "";
        }

        public void Show(LoadoutScreenInfo info)
        {
            titleLabel.text = info.Title;
            goalLabel.text = info.Goal;
            slotsLabel.text = $"EQUIPPED  {info.EquippedCount}/{info.MaxSlots}";

            foreach (var tile in info.Tiles)
            {
                if (!_tiles.TryGetValue(tile.Id, out var view))
                {
                    view = Instantiate(tilePrefab, grid);
                    view.Clicked += id => ToggleClicked?.Invoke(id);
                    _tiles[tile.Id] = view;
                }
                view.Bind(tile, skins != null ? skins.Get(tile.Id) : default);
            }
        }

        public void ShowMessage(string message) => Tween.Play(this, ref _message, MessageRoutine(message));

        IEnumerator MessageRoutine(string message)
        {
            messageLabel.text = message;
            yield return new WaitForSecondsRealtime(2.2f);
            messageLabel.text = "";
        }
    }
}
