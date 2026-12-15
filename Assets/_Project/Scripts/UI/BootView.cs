using System;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>The loading screen: a progress bar, then (optionally) a start button, or an error with a retry button.</summary>
    public sealed class BootView : MonoBehaviour, IBootView
    {
        [SerializeField] RectTransform progressFill;
        [SerializeField] TMP_Text statusLabel;
        [SerializeField] GameObject loadingGroup;
        [SerializeField] Button playButton;
        [SerializeField] GameObject errorGroup;
        [SerializeField] TMP_Text errorLabel;
        [SerializeField] Button retryButton;

        public event Action PlayClicked;
        public event Action RetryClicked;

        void Awake()
        {
            playButton.onClick.AddListener(() => PlayClicked?.Invoke());
            retryButton.onClick.AddListener(() => RetryClicked?.Invoke());
            playButton.gameObject.SetActive(false);
            errorGroup.SetActive(false);
        }

        public void SetProgress(float normalized, string label)
        {
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
            statusLabel.text = label;
        }

        public void ShowReady()
        {
            loadingGroup.SetActive(false);
            playButton.gameObject.SetActive(true);
        }

        public void ShowError(string message)
        {
            errorLabel.text = message;
            errorGroup.SetActive(true);
        }

        public void HideError() => errorGroup.SetActive(false);
    }
}
