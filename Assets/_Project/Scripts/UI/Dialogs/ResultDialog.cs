using System;
using System.Collections;
using AfterHours.UIKit;
using Bingo.App.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI.Dialogs
{
    /// <summary>What the result dialog needs: the result and what each button does.</summary>
    public sealed class ResultDialogData
    {
        public GameResult Result;
        public Action OnPlayAgain;
        public Action OnMenu;
        public Action OnNext;
        public Func<bool> IsStillWanted;
    }

    /// <summary>The end-of-round popup: title, stars, score, goal, reward and the buttons.</summary>
    public sealed class ResultDialog : Dialog
    {
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text scoreLabel;
        [SerializeField] TMP_Text detailLabel;
        [SerializeField] Button playAgainButton;
        [SerializeField] Button menuButton;
        [SerializeField] Button nextButton;
        [SerializeField] TMP_Text objectiveLabel;
        [SerializeField] Image[] stars;
        [SerializeField] Sprite starFilled;
        [SerializeField] Sprite starEmpty;

        ResultDialogData _data;
        Vector2 _playAgainRest;
        bool _playAgainRestSet;
        Coroutine _starAnim;

        void Awake()
        {
            // "LEVEL CLEAR!" is wider than the title pill at full size, so let the text shrink to fit.
            titleLabel.enableAutoSizing = true;
            titleLabel.fontSizeMax = 72f;
            titleLabel.fontSizeMin = 40f;
            titleLabel.overflowMode = TextOverflowModes.Truncate;

            playAgainButton.onClick.AddListener(() => _data?.OnPlayAgain?.Invoke());
            menuButton.onClick.AddListener(() => _data?.OnMenu?.Invoke());
            if (nextButton != null) nextButton.onClick.AddListener(() => _data?.OnNext?.Invoke());
        }

        public override void UpdateDetails(object data)
        {
            _data = data as ResultDialogData;
            if (_data == null) return;
            if (_data.IsStillWanted != null && !_data.IsStillWanted()) { OnCloseDialog(); return; }

            var r = _data.Result;
            bool isLevel = r.LevelIndex >= 0;
            titleLabel.text = isLevel
                ? (r.ObjectiveMet ? "LEVEL CLEAR!" : r.TimeUp ? "TIME'S UP!" : "LEVEL FAILED")
                : r.Blackout ? "BLACKOUT!" : r.TimeUp ? "TIME'S UP!" : "GAME OVER";
            if (objectiveLabel != null)
            {
                objectiveLabel.gameObject.SetActive(isLevel);
                if (isLevel) objectiveLabel.text = $"{r.LevelTitle}: {r.ObjectiveText}";
            }
            if (nextButton != null) nextButton.gameObject.SetActive(_data.OnNext != null);
            menuButton.gameObject.SetActive(_data.OnMenu != null);

            // With no Menu button (continuous play) the one remaining button moves up into the Next slot, close to the score.
            var playAgainRect = (RectTransform)playAgainButton.transform;
            if (!_playAgainRestSet) { _playAgainRest = playAgainRect.anchoredPosition; _playAgainRestSet = true; }
            playAgainRect.anchoredPosition = _data.OnMenu == null && nextButton != null
                ? ((RectTransform)nextButton.transform).anchoredPosition
                : _playAgainRest;
            playAgainLabelSet(r);
            scoreLabel.text = r.Score.ToString("N0");
            detailLabel.text = (r.IsNewHighScore ? "NEW BEST!\n" : $"Best {r.HighScore:N0}\n") +
                               $"Bingos {r.PatternsCompleted}   Balls {r.BallsCalled}" +
                               (string.IsNullOrEmpty(r.RewardText) ? "" : $"\nREWARD  {r.RewardText}");
            Tween.Play(this, ref _starAnim, RevealStars(r.Stars));
        }

        // Back must not skip the choice: the round is over, so go to the menu.
        public override void OnBackButtonClicked() => _data?.OnMenu?.Invoke();

        void playAgainLabelSet(GameResult r)
        {
            var label = playAgainButton.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = r.LevelIndex >= 0 ? "RETRY" : "PLAY AGAIN";
        }

        IEnumerator RevealStars(int earned)
        {
            var lit = Color.white;
            var dark = new Color(0.30f, 0.26f, 0.45f, 0.55f);

            bool useSprites = starFilled != null && starEmpty != null;
            for (int i = 0; i < stars.Length; i++)
            {
                if (useSprites) { stars[i].sprite = starEmpty; stars[i].color = Color.white; }
                else stars[i].color = dark;
                stars[i].transform.localScale = Vector3.one;
            }

            for (int i = 0; i < stars.Length && i < earned; i++)
            {
                yield return new WaitForSecondsRealtime(0.28f);
                var star = stars[i];
                if (useSprites) star.sprite = starFilled;
                star.color = lit;
                yield return Tween.Run(0.35f, k => star.transform.localScale = Vector3.one * Mathf.LerpUnclamped(1.8f, 1f, k), Tween.OutBack);
            }
        }
    }
}
