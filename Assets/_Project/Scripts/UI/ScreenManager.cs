using System.Collections.Generic;
using Bingo.App;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>Shows the requested screens and hides the rest (screens fade rather than switch off).</summary>
    public sealed class ScreenManager : MonoBehaviour, IScreenService
    {
        [SerializeField] List<UIScreen> screens = new List<UIScreen>();

        bool _initialised;

        public void ShowOnly(params ScreenId[] visible)
        {
            foreach (var screen in screens)
            {
                bool show = System.Array.IndexOf(visible, screen.Id) >= 0;
                screen.SetVisible(show, instant: !_initialised);
            }
            _initialised = true;
        }
    }
}
