using System;
using Bingo.Core;

namespace Bingo.App.Views
{
    /// <summary>The pre-round power-up picker.</summary>
    public interface ILoadoutView
    {
        event Action<PowerUpId> ToggleClicked;
        event Action StartClicked;
        event Action BackClicked;
        void Show(LoadoutScreenInfo info);
        /// <summary>A short hint such as "No charges left" (disappears by itself).</summary>
        void ShowMessage(string message);
    }
}
