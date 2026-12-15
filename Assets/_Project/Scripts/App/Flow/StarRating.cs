
namespace Bingo.App.Flow
{
    /// <summary>Turns a score into 0-3 stars using ascending score thresholds (used when there are no levels).</summary>
    public static class StarRating
    {
        /// <returns>How many of the (ascending) thresholds the score reaches, 0..thresholds.Length.</returns>
        public static int Calculate(int score, int[] thresholds)
        {
            int stars = 0;
            if (thresholds == null) return stars;
            foreach (int t in thresholds) if (score >= t) stars++;
            return stars;
        }
    }
}
