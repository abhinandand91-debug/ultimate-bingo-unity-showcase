using System;

namespace Bingo.Core
{
    /// <summary>Plain serializable tuning values; lives in Core so config assets can embed it.</summary>
    [Serializable]
    public sealed class ScoringSettings
    {
        public int MaxLiveBallPoints = 100;
        public int LateMarkPoints = 10;
        public int WrongMarkPenalty = 25;
        public int StreakThreshold = 3;
        public int StreakBonusPerStep = 10;
        public int LinePoints = 250;
        public int FullCardPoints = 1000;
        public int FreeDaubPoints = 50;
    }
}
