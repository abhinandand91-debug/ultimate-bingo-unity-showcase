using System;
using Bingo.App.Flow;

namespace Bingo.App
{
    /// <summary>
    /// Modal popups the game flow needs. The flow only asks; whether anything is drawn (and by which UI plugin)
    /// is the implementation's business, so the game runs identically with no UI at all.
    /// </summary>
    public interface IDialogService
    {
        void ShowPause(Action onResume, Action onQuit);
        /// <param name="onNext">Null when there is no next level (or the level was lost): the button is hidden.</param>
        void ShowResult(GameResult result, Action onPlayAgain, Action onMenu, Action onNext = null);
        /// <summary>Yes/no question; <paramref name="onAnswered"/> receives true when accepted.</summary>
        void Confirm(string title, string message, Action<bool> onAnswered);
        /// <summary>Dismisses everything without invoking callbacks.</summary>
        void CloseAll();
    }
}
