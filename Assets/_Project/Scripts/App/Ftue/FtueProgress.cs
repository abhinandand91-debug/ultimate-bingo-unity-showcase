namespace Bingo.App
{
    /// <summary>Remembers whether the player has finished (or skipped) the tutorial.</summary>
    public interface IFtueProgress
    {
        bool IsCompleted { get; }
        void MarkCompleted();
        /// <summary>Forget it, so the tutorial plays again.</summary>
        void Reset();
    }

    /// <summary>In-memory progress, for tests and for running the Gameplay scene on its own.</summary>
    public sealed class MemoryFtueProgress : IFtueProgress
    {
        public MemoryFtueProgress(bool completed = false) { IsCompleted = completed; }

        public bool IsCompleted { get; private set; }
        public void MarkCompleted() => IsCompleted = true;
        public void Reset() => IsCompleted = false;
    }
}
