using NUnit.Framework;

namespace Bingo.Tests
{
    public class StarRatingTests
    {
        static readonly int[] Thresholds = { 600, 1500, 3000 };

        [Test] public void BelowFirstThreshold_IsZeroStars() => Assert.AreEqual(0, Bingo.App.Flow.StarRating.Calculate(599, Thresholds));
        [Test] public void AtThreshold_Counts() => Assert.AreEqual(1, Bingo.App.Flow.StarRating.Calculate(600, Thresholds));
        [Test] public void Middle_IsTwoStars() => Assert.AreEqual(2, Bingo.App.Flow.StarRating.Calculate(2000, Thresholds));
        [Test] public void AboveAll_IsThreeStars() => Assert.AreEqual(3, Bingo.App.Flow.StarRating.Calculate(99999, Thresholds));
        [Test] public void NullThresholds_IsZero() => Assert.AreEqual(0, Bingo.App.Flow.StarRating.Calculate(5000, null));
    }
}
