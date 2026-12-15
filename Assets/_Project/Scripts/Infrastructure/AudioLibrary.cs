using System;
using System.Collections.Generic;
using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>Maps each sound id to its audio clips and volume. Swap the asset to change sounds.</summary>
    [CreateAssetMenu(menuName = "Bingo/Audio Library", fileName = "AudioLibrary")]
    public sealed class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public SfxId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            [Tooltip("Layered entries always play together with the rest. Non-layered entries for the same id are alternatives: one is picked at random each time.")]
            public bool layered;
        }

        [Serializable]
        public struct MusicEntry
        {
            public MusicId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        public List<Entry> entries = new List<Entry>();
        public List<MusicEntry> music = new List<MusicEntry>();
    }
}
