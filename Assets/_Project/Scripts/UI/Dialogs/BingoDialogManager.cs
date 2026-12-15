using AfterHours.UIKit;
using UnityEngine;

namespace Bingo.UI.Dialogs
{
    /// <summary>The UIKit dialog manager, configured with our canvases.</summary>
    sealed class BingoDialogManager : DialogManager
    {
        public void Setup(CanvasReferenceHolder canvases)
        {
            SetUpDialogManager(null, canvases);
            SetDefaultValues(0f);
        }
    }
}
