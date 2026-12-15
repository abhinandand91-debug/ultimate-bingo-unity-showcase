using Bingo.Core;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>Saves the loadout as one PlayerPrefs string.</summary>
    public sealed class PlayerPrefsLoadoutStore : ILoadoutStore
    {
        readonly string _key;

        public PlayerPrefsLoadoutStore(string key = "bingo.loadout") { _key = key; }

        public string Load() => PlayerPrefs.HasKey(_key) ? PlayerPrefs.GetString(_key) : null;

        public void Save(string data)
        {
            PlayerPrefs.SetString(_key, data);
            PlayerPrefs.Save();
        }

        public void Wipe() => PlayerPrefs.DeleteKey(_key);
    }
}
