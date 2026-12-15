using System.Collections.Generic;
using Bingo.App;
using UnityEngine;

namespace Bingo.Infrastructure
{
    /// <summary>
    /// Plays one-shot SFX and looping music from an <see cref="AudioLibrary"/>.
    /// Missing clips are silently skipped, and "Muted" is saved between runs.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioService : MonoBehaviour, IAudioService
    {
        const string MutedKey = "bingo.muted";

        [SerializeField] AudioLibrary library;

        readonly Dictionary<SfxId, List<AudioLibrary.Entry>> _sfx = new Dictionary<SfxId, List<AudioLibrary.Entry>>();
        readonly Dictionary<MusicId, AudioLibrary.MusicEntry> _music = new Dictionary<MusicId, AudioLibrary.MusicEntry>();
        AudioSource _sfxSource;
        AudioSource _musicSource;

        public bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                if (_musicSource != null) _musicSource.mute = value;
            }
        }

        void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.mute = Muted;

            if (library == null) return;
            foreach (var entry in library.entries)
            {
                // Clips from licensed packs are not in the public copy
                if (entry.clip == null)
                {
                    continue;
                }

                if (!_sfx.TryGetValue(entry.id, out var list)) _sfx[entry.id] = list = new List<AudioLibrary.Entry>();
                list.Add(entry);
            }
            foreach (var entry in library.music) _music[entry.id] = entry;
        }

        public void Play(SfxId sfx)
        {
            if (Muted) return;
            if (!_sfx.TryGetValue(sfx, out var entries)) return;

            foreach (var entry in SfxSelection.Pick(entries, n => Random.Range(0, n)))
                _sfxSource.PlayOneShot(entry.clip, entry.volume <= 0f ? 1f : entry.volume);
        }

        public void PlayDelayed(SfxId sfx, float seconds)
        {
            if (Muted || !_sfx.ContainsKey(sfx)) return;
            if (seconds <= 0f) { Play(sfx); return; }
            StartCoroutine(PlayAfter(sfx, seconds));
        }

        System.Collections.IEnumerator PlayAfter(SfxId sfx, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Play(sfx);
        }

        public void PlayMusic(MusicId music)
        {
            if (!_music.TryGetValue(music, out var entry) || entry.clip == null) return;
            if (_musicSource.isPlaying && _musicSource.clip == entry.clip) return;

            _musicSource.clip = entry.clip;
            _musicSource.volume = entry.volume <= 0f ? 0.5f : entry.volume;
            _musicSource.mute = Muted;
            _musicSource.Play();
        }

        public void StopMusic()
        {
            if (_musicSource != null) _musicSource.Stop();
        }
    }
}
