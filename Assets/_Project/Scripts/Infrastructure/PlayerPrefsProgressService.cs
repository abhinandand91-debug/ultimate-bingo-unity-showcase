using System;
using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>Saves high score, games played, level stars and unlocked levels in PlayerPrefs.</summary>
    public sealed class PlayerPrefsProgressService : IProgressService
    {
        readonly string _prefix;

        /// <param name="keyPrefix">Namespace for the saved keys (tests use their own so they never touch the real save).</param>
        public PlayerPrefsProgressService(string keyPrefix = "bingo")
        {
            _prefix = keyPrefix;
        }

        string HighScoreKey => _prefix + ".highScore";
        string GamesPlayedKey => _prefix + ".gamesPlayed";
        string UnlockedKey => _prefix + ".unlockedLevels";
        string StarsKey(int level) => _prefix + ".levelStars." + level;

        public int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);
        public int GamesPlayed => PlayerPrefs.GetInt(GamesPlayedKey, 0);
        public int UnlockedLevelCount => Math.Max(1, PlayerPrefs.GetInt(UnlockedKey, 1));

        public bool RecordGame(int score)
        {
            PlayerPrefs.SetInt(GamesPlayedKey, GamesPlayed + 1);

            bool isNewHigh = score > HighScore;
            if (isNewHigh) PlayerPrefs.SetInt(HighScoreKey, score);

            PlayerPrefs.Save();
            return isNewHigh;
        }

        public int StarsFor(int levelIndex) => levelIndex < 0 ? 0 : PlayerPrefs.GetInt(StarsKey(levelIndex), 0);

        public void RecordLevel(int levelIndex, int stars)
        {
            if (levelIndex < 0 || stars <= 0) return;

            if (stars > StarsFor(levelIndex)) PlayerPrefs.SetInt(StarsKey(levelIndex), Math.Min(3, stars));
            if (levelIndex + 1 >= UnlockedLevelCount) PlayerPrefs.SetInt(UnlockedKey, levelIndex + 2);
            PlayerPrefs.Save();
        }

        /// <summary>Removes every key this service wrote (used by tests).</summary>
        public void Wipe(int maxLevels = 64)
        {
            PlayerPrefs.DeleteKey(HighScoreKey);
            PlayerPrefs.DeleteKey(GamesPlayedKey);
            PlayerPrefs.DeleteKey(UnlockedKey);
            for (int i = 0; i < maxLevels; i++) PlayerPrefs.DeleteKey(StarsKey(i));
        }
    }
}
