using System;
using System.Collections;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>One cell of the card: its number, its look (idle, marked, free) and its little animations.</summary>
    public sealed class CellView : MonoBehaviour
    {
        static readonly Color IdleBackground = new Color(1f, 1f, 1f, 0.97f);
        static readonly Color IdleText = new Color(0.29f, 0.19f, 0.62f);
        static readonly Color MarkedBackground = new Color(0.42f, 0.30f, 0.80f);
        static readonly Color MarkedText = new Color(1f, 1f, 1f, 0.32f);
        static readonly Color FreeBackground = new Color(1f, 0.97f, 0.88f);
        static readonly Color WrongFlash = new Color(1f, 0.45f, 0.45f);

        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] Image stamp;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text label;
        [Tooltip("Golden halo behind the tile while this cell would complete a line.")]
        [SerializeField] Image nearWinGlow;

        [Header("Optional per-state art (otherwise the white tile is tinted)")]
        [SerializeField] Sprite idleSprite;
        [SerializeField] Sprite markedSprite;
        [SerializeField] Sprite freeSprite;
        [SerializeField] Color idleLabelColor = new Color(0.29f, 0.19f, 0.62f);
        [SerializeField] Color markedLabelColor = new Color(1f, 1f, 1f, 0.32f);

        Action<int> _onClick;
        Color _currentBackground = IdleBackground;
        Coroutine _anim;
        CellVisualState _state = CellVisualState.Idle;

        public int Index { get; private set; }

        public void Init(int index, Action<int> onClick)
        {
            Index = index;
            _onClick = onClick;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => _onClick?.Invoke(Index));
        }

        public void SetNumber(string text) => label.text = text;
        public void SetInteractable(bool value) => button.interactable = value;

        bool UsesStateSprites => idleSprite != null;

        bool _nearWin;

        /// <summary>This cell would complete a line (or the goal) if marked now: its halo pulses.</summary>
        public void SetNearWin(bool on)
        {
            _nearWin = on && _state == CellVisualState.Idle;
            if (nearWinGlow != null) nearWinGlow.gameObject.SetActive(_nearWin);
        }

        void Update()
        {
            if (!_nearWin || nearWinGlow == null) return;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            var c = nearWinGlow.color;
            c.a = Mathf.Lerp(0.55f, 1f, pulse);
            nearWinGlow.color = c;
            nearWinGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, pulse);
        }

        public void SetState(CellVisualState state)
        {
            _state = state;
            if (state != CellVisualState.Idle) SetNearWin(false);
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;

            if (UsesStateSprites)
            {
                // Art carries the look: swap the sprite, keep the tint neutral.
                background.sprite = state == CellVisualState.Marked ? markedSprite
                                  : state == CellVisualState.Free && freeSprite != null ? freeSprite : idleSprite;
                _currentBackground = Color.white;
                icon.gameObject.SetActive(false);
                label.gameObject.SetActive(state != CellVisualState.Free);
                label.color = state == CellVisualState.Marked ? markedLabelColor : idleLabelColor;
                stamp.gameObject.SetActive(false);
                if (state == CellVisualState.Marked) Tween.Play(this, ref _anim, Pop());
                background.color = _currentBackground;
                return;
            }

            icon.gameObject.SetActive(state == CellVisualState.Free);
            label.gameObject.SetActive(state != CellVisualState.Free);

            switch (state)
            {
                case CellVisualState.Idle:
                    _currentBackground = IdleBackground;
                    label.color = IdleText;
                    stamp.transform.localScale = Vector3.zero;
                    break;
                case CellVisualState.Marked:
                    _currentBackground = MarkedBackground;
                    label.color = MarkedText;
                    Tween.Play(this, ref _anim, Pop());
                    break;
                case CellVisualState.Free:
                    _currentBackground = FreeBackground;
                    stamp.transform.localScale = Vector3.zero;
                    break;
            }
            background.color = _currentBackground;
        }

        public void PlayWrong() => Tween.Play(this, ref _anim, Shake());
        public void ShowHint(float seconds)
        {
            if (_state == CellVisualState.Idle) Tween.Play(this, ref _anim, Hint(seconds));
        }

        public void PlayShield() => Tween.Play(this, ref _anim, ShieldFlash());

        public void PlayHighlight() => Tween.Play(this, ref _anim, Highlight());

        IEnumerator ShieldFlash()
        {
            var ice = new Color(0.45f, 0.85f, 1f);
            yield return Tween.Run(0.45f, k =>
            {
                background.color = Color.Lerp(ice, _currentBackground, k);
                transform.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.12f);
            });
            background.color = _currentBackground;
            transform.localScale = Vector3.one;
        }

        IEnumerator Hint(float seconds)
        {
            var glow = new Color(1f, 0.90f, 0.40f);
            yield return Tween.Run(seconds, k =>
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(k * seconds * 9f);
                background.color = Color.Lerp(_currentBackground, glow, pulse);
                transform.localScale = Vector3.one * (1f + pulse * 0.07f);
            });
            background.color = _currentBackground;
            transform.localScale = Vector3.one;
        }

        IEnumerator Pop()
        {
            if (!UsesStateSprites) stamp.transform.localScale = Vector3.zero;
            yield return Tween.Run(0.28f, k =>
            {
                if (!UsesStateSprites) stamp.transform.localScale = Vector3.one * k;
                transform.localScale = Vector3.one * Mathf.Lerp(1.18f, 1f, k);
            }, Tween.OutBack);
        }

        IEnumerator Shake()
        {
            background.color = WrongFlash;
            yield return Tween.Run(0.25f, k =>
            {
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 4f) * 8f * (1f - k));
                background.color = Color.Lerp(WrongFlash, _currentBackground, k);
            });
            transform.localRotation = Quaternion.identity;
        }

        IEnumerator Highlight()
        {
            yield return Tween.Run(0.45f, k => transform.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.18f));
            transform.localScale = Vector3.one;
        }
    }
}
