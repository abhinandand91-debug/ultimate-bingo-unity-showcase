using Bingo.Core;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>Keeps the inventory save as one PlayerPrefs string, so every write is atomic.</summary>
    public sealed class PlayerPrefsInventoryStore : IInventoryStore
    {
        readonly string _key;

        public PlayerPrefsInventoryStore(string key = "bingo.inventory") { _key = key; }

        public string Load() => PlayerPrefs.HasKey(_key) ? PlayerPrefs.GetString(_key) : null;

        public void Save(string data)
        {
            PlayerPrefs.SetString(_key, data);
            PlayerPrefs.Save();
        }

        public void Wipe() => PlayerPrefs.DeleteKey(_key);
    }
}
