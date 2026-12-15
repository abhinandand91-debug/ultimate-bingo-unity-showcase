using System;
using System.Collections.Generic;

namespace Bingo.App.Views
{
    /// <summary>The level grid.</summary>
    public interface ILevelSelectView
    {
        event Action<int> LevelChosen;
        event Action BackClicked;
        void Show(IReadOnlyList<LevelCardInfo> levels);
    }
}
