using System;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>The main menu screen.</summary>
    public sealed class MenuView : MonoBehaviour, IMenuView
    {
        [SerializeField] Button playButton;
        [SerializeField] TMP_Text highScoreLabel;
        [SerializeField] Button soundButton;
        [Tooltip("Optional \"how to play\" button: replays the tutorial.")]
        [SerializeField] Button tutorialButton;
        [Tooltip("Optional shop button.")]
        [SerializeField] Button shopButton;
        [Tooltip("Everything that belongs to the optional extras (their buttons and labels), hidden together in continuous play.")]
        [SerializeField] GameObject[] extras = new GameObject[0];
        [SerializeField] Image soundIcon;
        [SerializeField] Sprite soundOnSprite;
        [SerializeField] Sprite soundOffSprite;

        public event Action PlayClicked;
        public event Action SoundToggled;
        public event Action TutorialClicked;
        public event Action ShopClicked;

        void Awake()
        {
            playButton.onClick.AddListener(() => PlayClicked?.Invoke());
            soundButton.onClick.AddListener(() => SoundToggled?.Invoke());
            if (tutorialButton != null) tutorialButton.onClick.AddListener(() => TutorialClicked?.Invoke());
            if (shopButton != null) shopButton.onClick.AddListener(() => ShopClicked?.Invoke());
        }

        /// <summary>Hides the tutorial and shop buttons (continuous play has neither).</summary>
        public void HideExtras()
        {
            foreach (var extra in extras)
                if (extra != null) extra.SetActive(false);
        }

        public void SetSoundOn(bool soundOn) => soundIcon.sprite = soundOn ? soundOnSprite : soundOffSprite;

        public void SetHighScore(int highScore) => highScoreLabel.text = $"BEST  {highScore}";
    }
}
