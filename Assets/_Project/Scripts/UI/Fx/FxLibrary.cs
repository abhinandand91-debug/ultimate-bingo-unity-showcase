using System;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>Every place the game plays a prefab-based visual effect.</summary>
    public enum FxId
    {
        CellMarkLive, CellMarkLate, CellMarkFree,
        LineCell, LineBurst,
        BlackoutShower, BlackoutCoins, BlackoutRays,
        GoldenCall,
        PowerAutoMark, PowerMultiplier, PowerGeneric, PowerFreeze, PowerShield, PowerExtraTime, PowerFreeDaub,
        MenuDust,
        PowerGolden,
        MenuBalls,
        FreezeShatter, RevealPoof, DaubArrive
    }

    /// <summary>Maps effect slots to particle prefabs. Anything left empty simply falls back to the built-in effects.</summary>
    [CreateAssetMenu(menuName = "Bingo/Fx Library", fileName = "FxLibrary")]
    public sealed class FxLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public FxId id;
            [Tooltip("Several entries may share one id: they all play together.")]
            public GameObject prefab;
            [Tooltip("The prefabs are authored for a 3D scene; the canvas is ~10 units tall, so this is usually below 1.")]
            public float scale = 0.6f;
            [Tooltip("Looping prefabs stop emitting after this many seconds. 0 = play as authored.")]
            public float emitSeconds;
            public int sortingOrder = 110;
            [Tooltip("Multiplies the prefab's start speed (1 = as authored).")]
            public float speedScale = 1f;
            [Tooltip("Multiplies the prefab's particle lifetime (1 = as authored).")]
            public float lifetimeScale = 1f;
            [Tooltip("Extra upward drift in world units per second, on top of the prefab's own motion (0 = none).")]
            public float riseSpeed;
        }

        [SerializeField] Entry[] entries = new Entry[0];

        public Entry[] Entries { get => entries; set => entries = value; }

        /// <summary>Adds every entry for <paramref name="id"/> to <paramref name="result"/>; false if there are none.</summary>
        public bool Find(FxId id, System.Collections.Generic.List<Entry> result)
        {
            result.Clear();
            foreach (var e in entries)
                if (e != null && e.id == id && e.prefab != null) result.Add(e);
            return result.Count > 0;
        }
    }
}
