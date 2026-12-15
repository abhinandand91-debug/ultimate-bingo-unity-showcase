using System;

namespace Bingo.App.Views
{
    /// <summary>The loading screen: progress, the start button and error/retry.</summary>
    public interface IBootView
    {
        /// <summary>The player agreed to continue (the Play / tap-to-start button).</summary>
        event Action PlayClicked;
        event Action RetryClicked;
        void SetProgress(float normalized, string label);
        void ShowReady();
        void ShowError(string message);
        void HideError();
    }
}
