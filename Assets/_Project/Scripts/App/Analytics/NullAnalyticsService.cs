namespace Bingo.App
{
    /// <summary>Does-nothing analytics, used when no analytics service is wired up.</summary>
    public sealed class NullAnalyticsService : IAnalyticsService
    {
        public void Track(AnalyticsEvent analyticsEvent) { }
        public void Flush() { }
    }
}
