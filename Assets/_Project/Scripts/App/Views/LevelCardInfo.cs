using System;

namespace Bingo.App.Views
{
    /// <summary>What one tile on the level-select screen shows.</summary>
    public readonly struct LevelCardInfo
    {
        public int Index { get; }
        public string Title { get; }
        public string ObjectiveText { get; }
        public int Stars { get; }
        public bool Unlocked { get; }

        public LevelCardInfo(int index, string title, string objectiveText, int stars, bool unlocked)
        {
            Index = index;
            Title = title;
            ObjectiveText = objectiveText;
            Stars = stars;
            Unlocked = unlocked;
        }
    }
}
