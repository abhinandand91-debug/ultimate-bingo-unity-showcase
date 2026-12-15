using System;
using Bingo.Core;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>Icon / label / colour for each power-up button. Swap the asset to re-skin.</summary>
    [CreateAssetMenu(menuName = "Bingo/Power-Up Skin Set", fileName = "PowerUpSkins")]
    public sealed class PowerUpSkinSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public PowerUpId id;
            public Sprite icon;
            public string label;
            public Color color;
            [Tooltip("Button face; leave empty to use the prefab default.")] public Sprite face;
            public Sprite facePressed;
        }

        public Entry[] entries;

        public Entry Get(PowerUpId id)
        {
            if (entries != null)
                foreach (var e in entries)
                    if (e.id == id) return e;
            return new Entry { id = id, label = id.ToString(), color = Color.gray };
        }
    }
}
