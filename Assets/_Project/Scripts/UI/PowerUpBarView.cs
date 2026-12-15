using System;
using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>
    /// The row of power-up buttons. However many are equipped, they are laid out edge to edge and uniformly
    /// scaled down if they wouldn't fit, so the bar never spills off the screen.
    /// </summary>
    public sealed class PowerUpBarView : MonoBehaviour, IPowerUpBarView
    {
        [SerializeField] PowerUpSkinSet skins;
        [SerializeField] PowerUpButtonView buttonPrefab;
        [SerializeField] RectTransform root;
        [Tooltip("The size the button prefab was designed at.")]
        [SerializeField] float designSize = 170f;
        [SerializeField] float maxButtonSize = 170f;
        [SerializeField] float gap = 22f;

        readonly Dictionary<PowerUpId, PowerUpButtonView> _buttons = new Dictionary<PowerUpId, PowerUpButtonView>();
        readonly List<PowerUpId> _builtIds = new List<PowerUpId>();

        public event Action<PowerUpId> Clicked;

        public void Build(IReadOnlyList<PowerUpId> ids)
        {
            if (SameIds(ids)) return;

            foreach (var button in _buttons.Values) Destroy(button.gameObject);
            _buttons.Clear();
            _builtIds.Clear();

            foreach (var id in ids)
            {
                var id1 = id;
                var button = Instantiate(buttonPrefab, root);
                button.name = $"PowerUp_{id}";
                button.Bind(skins.Get(id));
                button.Clicked += () => Clicked?.Invoke(id1);
                _buttons[id] = button;
                _builtIds.Add(id);
            }
            Layout();
        }

        public void SetStatus(PowerUpId id, bool ready, float cooldown01, int usesLeft, float active01)
        {
            if (_buttons.TryGetValue(id, out var b)) b.SetStatus(ready, cooldown01, usesLeft, active01);
        }

        /// <summary>The whole row of buttons (for the tutorial spotlight).</summary>
        public RectTransform BarRect => root;

        public RectTransform RectOf(PowerUpId id) => _buttons.TryGetValue(id, out var b) ? (RectTransform)b.transform : null;

        public void PlayUsed(PowerUpId id)
        {
            if (_buttons.TryGetValue(id, out var b)) b.PlayUsed();
        }

        public void PlayDenied(PowerUpId id)
        {
            if (_buttons.TryGetValue(id, out var b)) b.PlayDenied();
        }

        public void SetInteractable(bool interactable)
        {
            foreach (var b in _buttons.Values) b.SetInteractable(interactable);
        }

        /// <summary>Centres the buttons in the bar, shrinking them uniformly when the row would be too wide.</summary>
        void Layout()
        {
            int count = _builtIds.Count;
            if (count == 0) return;

            float size = Mathf.Min(maxButtonSize, (root.rect.width - gap * (count - 1)) / count);
            float scale = size / designSize;
            float total = count * size + (count - 1) * gap;
            float x = -total * 0.5f + size * 0.5f;

            foreach (var id in _builtIds)
            {
                var rt = (RectTransform)_buttons[id].transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(designSize, designSize);
                _buttons[id].SetRestScale(scale);
                rt.anchoredPosition = new Vector2(x, 0f);
                x += size + gap;
            }
        }

        bool SameIds(IReadOnlyList<PowerUpId> ids)
        {
            if (ids.Count != _builtIds.Count) return false;
            for (int i = 0; i < ids.Count; i++)
                if (ids[i] != _builtIds[i]) return false;
            return true;
        }
    }
}
