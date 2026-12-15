namespace Bingo.App
{
    /// <summary>Persistent player progress. Swap the implementation for cloud saves later.</summary>
    public interface IProgressService
    {
        int HighScore { get; }
        int GamesPlayed { get; }

        /// <returns>True if <paramref name="score"/> is a new high score.</returns>
        bool RecordGame(int score);

        /// <summary>How many levels the player may start (always at least 1).</summary>
        int UnlockedLevelCount { get; }
        /// <summary>Best stars earned on a level, 0 to 3.</summary>
        int StarsFor(int levelIndex);
        /// <summary>Stores the best result; winning a level unlocks the next one.</summary>
        void RecordLevel(int levelIndex, int stars);
    }
}
