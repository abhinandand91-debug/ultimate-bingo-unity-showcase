namespace Bingo.App
{
    public enum ConsentState { Unknown, Granted, Denied }

    /// <summary>Whether the player agreed to share anonymous play statistics. Nothing is recorded until they say yes.</summary>
    public interface IAnalyticsConsent
    {
        ConsentState State { get; }
        void Grant();
        void Deny();
    }

    /// <summary>In-memory consent, for tests and for running the Gameplay scene on its own.</summary>
    public sealed class MemoryAnalyticsConsent : IAnalyticsConsent
    {
        public MemoryAnalyticsConsent(ConsentState state = ConsentState.Unknown) { State = state; }

        public ConsentState State { get; private set; }
        public void Grant() => State = ConsentState.Granted;
        public void Deny() => State = ConsentState.Denied;
    }
}
