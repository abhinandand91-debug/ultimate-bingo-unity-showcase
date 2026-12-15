namespace Bingo.Core
{
    /// <summary>What the scoring strategy is told about a mark: was it the live ball, how fast, and the current streak.</summary>
    public readonly struct MarkContext
    {
        /// <summary>True when the marked number is the ball currently on screen.</summary>
        public bool WasLiveBall { get; }
        /// <summary>1 = ball just called, 0 = about to expire.</summary>
        public float TimeRemainingNormalized { get; }
        /// <summary>Consecutive correct live marks, including this one.</summary>
        public int Streak { get; }

        public MarkContext(bool wasLiveBall, float timeRemainingNormalized, int streak)
        {
            WasLiveBall = wasLiveBall;
            TimeRemainingNormalized = timeRemainingNormalized;
            Streak = streak;
        }
    }
}
