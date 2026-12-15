using Bingo.Core;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class ScoringTests
    {
        readonly TimedScoringStrategy _s = new TimedScoringStrategy(new ScoringSettings());

        [Test] public void InstantLiveTap_ScoresMax() =>
            Assert.AreEqual(100, _s.ScoreCorrectMark(new MarkContext(true, 1f, 1)));

        [Test] public void HalfTime_ScoresHalf() =>
            Assert.AreEqual(50, _s.ScoreCorrectMark(new MarkContext(true, 0.5f, 1)));

        [Test] public void LastMoment_ScoresAtLeastLateValue() =>
            Assert.AreEqual(10, _s.ScoreCorrectMark(new MarkContext(true, 0f, 1)));

        [Test] public void LateMark_IsFlat() =>
            Assert.AreEqual(10, _s.ScoreCorrectMark(new MarkContext(false, 1f, 0)));

        [Test] public void Streak_AddsBonusFromThreshold() =>
            Assert.AreEqual(110, _s.ScoreCorrectMark(new MarkContext(true, 1f, 3)));
    }
}
