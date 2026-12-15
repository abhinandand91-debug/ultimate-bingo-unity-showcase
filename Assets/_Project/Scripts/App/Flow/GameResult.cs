using System;

namespace Bingo.App.Flow
{
    /// <summary>Everything the result screen needs to know about a finished round.</summary>
    public readonly struct GameResult
    {
        public int Score { get; }
        public int HighScore { get; }
        public bool IsNewHighScore { get; }
        public int PatternsCompleted { get; }
        public bool Blackout { get; }
        public bool TimeUp { get; }
        public int BallsCalled { get; }
        public int Stars { get; }
        /// <summary>True when the level objective was reached (free play counts a blackout).</summary>
        public bool ObjectiveMet { get; }
        /// <summary>Index of the level that was played, or -1 in free play.</summary>
        public int LevelIndex { get; }
        public string LevelTitle { get; }
        public string ObjectiveText { get; }
        public bool HasNextLevel { get; }
        /// <summary>E.g. "+1 Freeze" when the first clear of a level paid a power-up charge; empty otherwise.</summary>
        public string RewardText { get; }

        public GameResult(int score, int highScore, bool isNewHighScore, int patternsCompleted,
            bool blackout, bool timeUp, int ballsCalled, int stars,
            bool objectiveMet = true, int levelIndex = -1, string levelTitle = null, string objectiveText = null, bool hasNextLevel = false, string rewardText = null)
        {
            RewardText = rewardText ?? "";
            ObjectiveMet = objectiveMet;
            LevelIndex = levelIndex;
            LevelTitle = levelTitle;
            ObjectiveText = objectiveText;
            HasNextLevel = hasNextLevel;
            Score = score;
            HighScore = highScore;
            IsNewHighScore = isNewHighScore;
            PatternsCompleted = patternsCompleted;
            Blackout = blackout;
            TimeUp = timeUp;
            BallsCalled = ballsCalled;
            Stars = stars;
        }
    }
}
