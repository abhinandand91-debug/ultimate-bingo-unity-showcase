using System.Collections.Generic;
using Bingo.App;
using UnityEngine;
using NUnit.Framework;

namespace Bingo.Tests
{
    sealed class FakeAudio : IAudioService
    {
        public readonly List<SfxId> Played = new List<SfxId>();
        public readonly List<MusicId> Music = new List<MusicId>();
        public int MusicStops;
        public bool Muted { get; set; }
        public void Play(SfxId sfx) { if (!Muted) Played.Add(sfx); }
        public void PlayDelayed(SfxId sfx, float seconds) { if (!Muted) { Played.Add(sfx); Delays[sfx] = seconds; } }
        public readonly Dictionary<SfxId, float> Delays = new Dictionary<SfxId, float>();
        public void PlayMusic(MusicId music) => Music.Add(music);
        public void StopMusic() => MusicStops++;
    }
}
