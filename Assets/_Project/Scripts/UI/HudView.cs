using System;
using System.Collections;
using Bingo.App.Views;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>The heads-up display: score count-up, round clock, objective line, combo bar and toast messages.</summary>
    public sealed class HudView : MonoBehaviour, IHudView
    {
        const int ComboBarFull = 10;

        [SerializeField] TMP_Text scoreLabel;
        [SerializeField] TMP_Text timerLabel;
        [SerializeField] TMP_Text progressLabel;
        [SerializeField] TMP_Text toastLabel;
        [Tooltip("Frame behind the toast text; shown only while a toast is visible.")]
        [SerializeField] GameObject toastBackground;
        [SerializeField] TMP_Text comboLabel;
        [SerializeField] Image comboFill;
        [SerializeField] Button pauseButton;

        int _displayedScore;
        int _shownSeconds = -1;
        float _comboTarget;
        Coroutine _scoreAnim, _toastAnim, _clockAnim;

        static readonly Color NormalClock = new Color(1f, 0.88f, 0.25f);
        static readonly Color UrgentClock = new Color(1f, 0.32f, 0.32f);

        public event Action PauseClicked;

        /// <summary>Hides the pause button (inside the Swip feed, which has its own pause).</summary>
        public void HidePause() => pauseButton.gameObject.SetActive(false);

        void Awake() => pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());

        void Update() => comboFill.fillAmount = Mathf.MoveTowards(comboFill.fillAmount, _comboTarget, Time.unscaledDeltaTime * 2f);

        public void SetScore(int score) => Tween.Play(this, ref _scoreAnim, CountTo(score));

        public void SetStreak(int streak)
        {
            comboLabel.text = $"x{Mathf.Max(1, streak)}";
            _comboTarget = Mathf.Clamp01(streak / (float)ComboBarFull);
        }

        public void SetClock(int seconds, bool urgent)
        {
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;

            timerLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";
            timerLabel.color = urgent ? UrgentClock : NormalClock;
            if (urgent) Tween.Play(this, ref _clockAnim, ClockPulse());
            else timerLabel.rectTransform.localScale = Vector3.one;
        }

        string _objective = "", _balls = "";

        public void SetProgress(int called, int total)
        {
            _balls = $"{called}/{total}";
            RefreshProgressLabel();
        }

        public void SetObjective(string text)
        {
            _objective = text ?? "";
            RefreshProgressLabel();
        }

        void RefreshProgressLabel() => progressLabel.text = _objective.Length == 0 ? _balls : $"{_objective}   \u2022   BALL {_balls}";

        public void ShowToast(string message, ToastKind kind)
        {
            toastLabel.text = message;
            toastLabel.color = ColorFor(kind);
            if (toastBackground != null)
            {
                // Hug the text so short toasts get a small frame and don't cover neighbouring UI.
                toastLabel.ForceMeshUpdate();
                var frame = (RectTransform)toastBackground.transform;
                frame.sizeDelta = new Vector2(Mathf.Clamp(toastLabel.preferredWidth + 100f, 260f, 900f), frame.sizeDelta.y);
                toastBackground.SetActive(true);
            }
            Tween.Play(this, ref _toastAnim, ToastRoutine(kind == ToastKind.Bingo ? 1.8f : 0.9f));
        }

        public void Clear()
        {
            _displayedScore = 0;
            _shownSeconds = -1;
            _comboTarget = 0f;
            comboFill.fillAmount = 0f;
            scoreLabel.text = "0";
            timerLabel.text = "00:00";
            timerLabel.color = NormalClock;
            timerLabel.rectTransform.localScale = Vector3.one;
            comboLabel.text = "x1";
            progressLabel.text = "";
            toastLabel.text = "";
            if (toastBackground != null) toastBackground.SetActive(false);
        }

        IEnumerator ClockPulse()
        {
            var rt = timerLabel.rectTransform;
            yield return Tween.Run(0.4f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.4f, 1f, k), Tween.OutBack);
        }

        IEnumerator CountTo(int target)
        {
            int from = _displayedScore;
            yield return Tween.Run(0.25f, k =>
            {
                _displayedScore = Mathf.RoundToInt(Mathf.Lerp(from, target, k));
                scoreLabel.text = _displayedScore.ToString("N0");
            }, Tween.OutCubic);
        }

        IEnumerator ToastRoutine(float hold)
        {
            var rt = toastLabel.rectTransform;
            yield return Tween.Run(0.2f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, k), Tween.OutBack);
            yield return new WaitForSecondsRealtime(hold);
            toastLabel.text = "";
            if (toastBackground != null) toastBackground.SetActive(false);
        }

        static Color ColorFor(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Positive: return Color.white;
                case ToastKind.Negative: return new Color(1f, 0.4f, 0.4f);
                case ToastKind.Bingo: return new Color(1f, 0.9f, 0.2f);
                default: return new Color(0.8f, 0.8f, 0.8f);
            }
        }
    }
}
