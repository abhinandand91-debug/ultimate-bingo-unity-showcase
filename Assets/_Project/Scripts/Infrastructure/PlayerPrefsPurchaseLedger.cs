using System.Collections.Generic;
using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>Saves the one-time products the player owns, as a comma-separated PlayerPrefs string.</summary>
    public sealed class PlayerPrefsPurchaseLedger : IPurchaseLedger
    {
        readonly string _key;
        readonly HashSet<string> _owned = new HashSet<string>();

        public PlayerPrefsPurchaseLedger(string key = "bingo.ownedOneTime")
        {
            _key = key;
            foreach (var id in PlayerPrefs.GetString(_key, "").Split(','))
                if (id.Length > 0) _owned.Add(id);
        }

        public bool OwnsOneTime(string productId) => _owned.Contains(productId);

        public void MarkOwned(string productId)
        {
            if (!_owned.Add(productId)) return;
            PlayerPrefs.SetString(_key, string.Join(",", _owned));
            PlayerPrefs.Save();
        }

        public void Wipe() => PlayerPrefs.DeleteKey(_key);
    }
}
