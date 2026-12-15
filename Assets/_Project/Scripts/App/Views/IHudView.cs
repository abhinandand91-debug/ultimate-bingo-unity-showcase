using System;

namespace Bingo.App.Views
{
    /// <summary>The heads-up display: score, clock, objective text, toasts and the pause button.</summary>
    public interface IHudView
    {
        event Action PauseClicked;

        void SetScore(int score);
        void SetStreak(int streak);
        /// <summary>Round clock in whole seconds (counts down when the round has a limit).</summary>
        void SetClock(int seconds, bool urgent);
        void SetProgress(int called, int total);
        /// <summary>The level goal and how far along it is, e.g. "LINES 1/2".</summary>
        void SetObjective(string text);
        void ShowToast(string message, ToastKind kind);
        void Clear();
    }
}
