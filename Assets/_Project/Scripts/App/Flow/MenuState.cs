using Bingo.App.Views;

namespace Bingo.App.Flow
{
    /// <summary>The main menu: high score, sound toggle and the PLAY button.</summary>
    public sealed class MenuState : IGameState
    {
        readonly IMenuView _view;
        readonly IScreenService _screens;
        readonly IProgressService _progress;
        readonly IAudioService _audio;
        readonly IStateSwitcher _switcher;
        readonly ILevelContext _levels;
        readonly IFtueProgress _ftue;
        readonly bool _tutorialAvailable;
        readonly bool _shopAvailable;
        readonly IAnalyticsConsent _consent;
        readonly IDialogService _dialogs;
        bool _askedForConsent;

        public MenuState(IMenuView view, IScreenService screens, IProgressService progress, IAudioService audio, IStateSwitcher switcher,
            ILevelContext levels = null, IFtueProgress ftue = null, bool tutorialAvailable = false,
            bool shopAvailable = false, IAnalyticsConsent consent = null, IDialogService dialogs = null)
        {
            _shopAvailable = shopAvailable;
            _consent = consent;
            _dialogs = dialogs;
            _levels = levels;
            _ftue = ftue;
            _tutorialAvailable = tutorialAvailable;
            _view = view ?? new NullMenuView();
            _screens = screens ?? new NullScreenService();
            _progress = progress;
            _audio = audio ?? new NullAudioService();
            _switcher = switcher;
        }

        public void Enter()
        {
            _view.SetHighScore(_progress.HighScore);
            _view.SetSoundOn(!_audio.Muted);
            _screens.ShowOnly(ScreenId.Menu);
            _audio.PlayMusic(MusicId.Menu);
            _view.PlayClicked += OnPlay;
            _view.SoundToggled += OnSoundToggled;
            _view.TutorialClicked += OnTutorial;
            _view.ShopClicked += OnShop;
            AskForAnalyticsConsentOnce();
        }

        public void Exit()
        {
            _view.PlayClicked -= OnPlay;
            _view.SoundToggled -= OnSoundToggled;
            _view.TutorialClicked -= OnTutorial;
            _view.ShopClicked -= OnShop;
        }

        void OnSoundToggled()
        {
            _audio.Muted = !_audio.Muted;
            _view.SetSoundOn(!_audio.Muted);
            _audio.Play(SfxId.ButtonClick);
        }

        void OnPlay()
        {
            _audio.Play(SfxId.ButtonClick);

            // A brand-new player gets the tutorial first; everyone else goes straight on.
            if (_tutorialAvailable && _ftue != null && !_ftue.IsCompleted) _switcher.Change<TutorialState>();
            else if (_levels != null && _levels.Count > 0) _switcher.Change<LevelSelectState>();
            else _switcher.Change<PlayState>();
        }

        void OnShop()
        {
            if (!_shopAvailable) return;
            _audio.Play(SfxId.ButtonClick);
            _switcher.Change<ShopState>();
        }

        /// <summary>
        /// Before anything is recorded the player is asked once whether they are happy to share anonymous play
        /// statistics. Until they answer, analytics keeps nothing.
        /// </summary>
        void AskForAnalyticsConsentOnce()
        {
            if (_askedForConsent || _consent == null || _dialogs == null || _consent.State != ConsentState.Unknown) return;

            _askedForConsent = true;
            _dialogs.Confirm("SHARE STATS?", "Share anonymous play statistics? No personal information is collected.",
                accepted => { if (accepted) _consent.Grant(); else _consent.Deny(); });
        }

        /// <summary>The "how to play" button: watch the tutorial again.</summary>
        void OnTutorial()
        {
            if (!_tutorialAvailable) return;
            _audio.Play(SfxId.ButtonClick);
            _switcher.Change<TutorialState>();
        }
    }
}
