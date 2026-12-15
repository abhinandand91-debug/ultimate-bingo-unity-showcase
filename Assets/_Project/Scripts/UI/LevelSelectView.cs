using System;
using System.Collections.Generic;
using Bingo.App.Views;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>The scrollable grid of level tiles.</summary>
    public sealed class LevelSelectView : MonoBehaviour, ILevelSelectView
    {
        [SerializeField] LevelButtonView buttonPrefab;
        [SerializeField] RectTransform content;
        [SerializeField] Button backButton;

        readonly List<LevelButtonView> _buttons = new List<LevelButtonView>();

        public event Action<int> LevelChosen;
        public event Action BackClicked;

        void Awake() => backButton.onClick.AddListener(() => BackClicked?.Invoke());

        public void Show(IReadOnlyList<LevelCardInfo> levels)
        {
            while (_buttons.Count < levels.Count)
            {
                var button = Instantiate(buttonPrefab, content);
                button.Clicked += index => LevelChosen?.Invoke(index);
                _buttons.Add(button);
            }

            for (int i = 0; i < _buttons.Count; i++)
            {
                bool used = i < levels.Count;
                _buttons[i].gameObject.SetActive(used);
                if (used) _buttons[i].Bind(levels[i]);
            }
        }
    }
}
