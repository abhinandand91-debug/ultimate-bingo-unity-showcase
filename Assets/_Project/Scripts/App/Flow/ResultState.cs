using System;

namespace Bingo.App.Flow
{
    /// <summary>Shows the finished round in a dialog and offers Next level, Retry and Menu.</summary>
    public sealed class ResultState : IPayloadState<GameResult>
    {
        readonly IDialogService _dialogs;
        readonly IScreenService _screens;
        readonly IAudioService _audio;
        readonly IStateSwitcher _switcher;
        readonly ILevelContext _levels;
        readonly bool _continuous;
        readonly bool _embedded;

        public GameResult? Current { get; private set; }

        public ResultState(IDialogService dialogs, IScreenService screens, IAudioService audio, IStateSwitcher switcher,
            ILevelContext levels = null, bool continuous = false, bool embedded = false)
        {
            _embedded = embedded;
            _continuous = continuous;
            _levels = levels;
            _dialogs = dialogs ?? new NullDialogService();
            _screens = screens ?? new NullScreenService();
            _audio = audio ?? new NullAudioService();
            _switcher = switcher;
        }

        public void Enter(GameResult result)
        {
            Current = result;
            _screens.ShowOnly(ScreenId.Gameplay);
            _audio.Play(result.Stars > 0 ? SfxId.Win : SfxId.Lose);
            if (_embedded) return;     // inside the Swip feed, the feed shows the game-over screen and asks for a restart
            // Continuous play only offers Play Again: the next game starts straight away, with a fresh set of power-ups.
            _dialogs.ShowResult(result, OnPlayAgain, _continuous ? null : (System.Action)OnMenu, result.HasNextLevel ? (System.Action)OnNext : null);
        }

        public void Exit()
        {
            Current = null;
            _dialogs.CloseAll();
        }

        void OnPlayAgain()
        {
            _audio.Play(SfxId.ButtonClick);
            _switcher.Change<PlayState>();
        }

        void OnNext()
        {
            _audio.Play(SfxId.ButtonClick);
            if (_levels != null) _levels.Select(_levels.CurrentIndex + 1);
            _switcher.Change<PlayState>();
        }

        void OnMenu()
        {
            _audio.Play(SfxId.ButtonClick);
            _switcher.Change<MenuState>();
        }
    }
}
