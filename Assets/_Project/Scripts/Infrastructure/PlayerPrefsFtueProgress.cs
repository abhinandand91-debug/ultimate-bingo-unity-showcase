using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>
    /// Remembers the tutorial as done. The saved number is the tutorial version, so a bigger
    /// <see cref="CurrentVersion"/> in a later update would show a revised tutorial once.
    /// </summary>
    public sealed class PlayerPrefsFtueProgress : IFtueProgress
    {
        public const int CurrentVersion = 1;

        readonly string _key;

        public PlayerPrefsFtueProgress(string key = "bingo.ftueVersion") { _key = key; }

        public bool IsCompleted => PlayerPrefs.GetInt(_key, 0) >= CurrentVersion;

        public void MarkCompleted()
        {
            PlayerPrefs.SetInt(_key, CurrentVersion);
            PlayerPrefs.Save();
        }

        public void Reset() => PlayerPrefs.DeleteKey(_key);
    }
}
