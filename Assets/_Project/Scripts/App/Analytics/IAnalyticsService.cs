namespace Bingo.App
{
    /// <summary>
    /// Records what players do so the game can be balanced. Used by the game flow; implementations decide where the
    /// data goes (and drop it when the player has not agreed to share it).
    /// </summary>
    public interface IAnalyticsService
    {
        void Track(AnalyticsEvent analyticsEvent);

        /// <summary>Sends anything still waiting (call when the app pauses or quits).</summary>
        void Flush();
    }

    public static class AnalyticsServiceExtensions
    {
        /// <summary>Shorthand for events without extra values.</summary>
        public static void Track(this IAnalyticsService analytics, string name) => analytics.Track(AnalyticsEvent.Create(name));
    }
}
