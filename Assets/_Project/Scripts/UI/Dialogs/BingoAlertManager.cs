using AfterHours.UIKit;
using UnityEngine;

namespace Bingo.UI.Dialogs
{
    /// <summary>The UIKit alert manager, configured with our canvas.</summary>
    sealed class BingoAlertManager : AlertManager
    {
        public void Setup(Canvas canvas) => SetUpAlertManager(canvas, null, null);
    }
}
