using System.Collections.Generic;
using Bingo.Core;

namespace Bingo.App.Views
{
    /// <summary>Purely decorative feedback (particles, popups, screen flashes). Gameplay never depends on it.</summary>
    public interface IEffectsView
    {
        void CellMarked(int index, int points, bool liveBall, bool freeDaub);
        void CellRejected(int index);
        void ShieldBlocked(int index);
        void LineCompleted(IReadOnlyList<int> cells, bool blackout);
        void GoldenBallCalled();
        void PowerUpUsed(PowerUpId id);
        /// <summary>The ball calls froze (true) or the ice melted (false).</summary>
        void FreezeChanged(bool frozen);
        /// <summary>The shield is armed (true) or gone (false).</summary>
        void ShieldChanged(bool active);
        /// <summary>The score multiplier started (factor above 1) or ended (1).</summary>
        void MultiplierChanged(int factor);
        /// <summary>The compass points out these cells.</summary>
        void CompassHint(IReadOnlyList<int> cells);
        /// <summary>The next ball was shown before being called.</summary>
        void NextBallRevealed();
        /// <summary>The round clock gained time.</summary>
        void TimeAdded(int seconds);
        void StreakMilestone(int streak);
        void SetTimePressure(bool on);
        void Clear();
    }
}
