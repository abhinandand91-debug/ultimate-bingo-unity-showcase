using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>Remembers the player's analytics choice (unknown until they answer once).</summary>
    public sealed class PlayerPrefsAnalyticsConsent : IAnalyticsConsent
    {
        public const string DefaultKey = "bingo.analyticsConsent";

        readonly string _key;

        public PlayerPrefsAnalyticsConsent(string key = DefaultKey) { _key = key; }

        public ConsentState State
        {
            get
            {
                switch (PlayerPrefs.GetInt(_key, 0))
                {
                    case 1: return ConsentState.Granted;
                    case 2: return ConsentState.Denied;
                    default: return ConsentState.Unknown;
                }
            }
        }

        public void Grant() => Save(1);
        public void Deny() => Save(2);
        public void Reset() => PlayerPrefs.DeleteKey(_key);

        void Save(int value)
        {
            PlayerPrefs.SetInt(_key, value);
            PlayerPrefs.Save();
        }
    }
}
