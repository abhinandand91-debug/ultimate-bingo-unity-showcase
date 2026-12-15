namespace Bingo.App
{
    /// <summary>Plays sound effects and music. Muting is remembered between sessions.</summary>
    public interface IAudioService
    {
        bool Muted { get; set; }
        void Play(SfxId sfx);
        /// <summary>Plays a sound after a short wait (for example a ball landing at the end of its throw).</summary>
        void PlayDelayed(SfxId sfx, float seconds);
        void PlayMusic(MusicId music);
        void StopMusic();
    }
}
