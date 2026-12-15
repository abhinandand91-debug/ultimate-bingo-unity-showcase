namespace Bingo.Core
{
    /// <summary>Source of called balls. Swap for a server-fed or scripted sequence without touching the session.</summary>
    public interface IBallSequence
    {
        int Remaining { get; }
        int Total { get; }
        bool TryNext(out BingoBall ball);
        /// <summary>Looks at the next ball without drawing it.</summary>
        bool TryPeek(out BingoBall ball);
        /// <summary>Moves a not-yet-drawn number to the front so it is called next. False if it was already drawn.</summary>
        bool TryPrioritize(int number);
    }
}
