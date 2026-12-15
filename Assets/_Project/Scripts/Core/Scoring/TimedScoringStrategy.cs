using System;

namespace Bingo.Core
{
    /// <summary>Faster taps on the live ball earn more; streaks add a bonus; late taps pay a flat amount.</summary>
    public sealed class TimedScoringStrategy : IScoringStrategy
    {
        readonly ScoringSettings _s;

        public TimedScoringStrategy(ScoringSettings settings) { _s = settings; }

        public int WrongMarkPenalty => _s.WrongMarkPenalty;
        public int FreeDaubPoints => _s.FreeDaubPoints;

        public int ScoreCorrectMark(in MarkContext c)
        {
            if (!c.WasLiveBall) return _s.LateMarkPoints;

            float t = Math.Min(1f, Math.Max(0f, c.TimeRemainingNormalized));
            int points = Math.Max(_s.LateMarkPoints, (int)Math.Round(_s.MaxLiveBallPoints * t));

            if (c.Streak >= _s.StreakThreshold)
                points += _s.StreakBonusPerStep * (c.Streak - _s.StreakThreshold + 1);

            return points;
        }

        public int ScorePattern(PatternMatch match) =>
            match.Kind == PatternKind.FullCard ? _s.FullCardPoints : _s.LinePoints;
    }
}
