using System;
using Bingo.App.Views;
using Bingo.Core;

namespace Bingo.App.Flow
{
    /// <summary>
    /// The first-time tutorial: a short scripted round played on the real rules (same session, same screen), guided by
    /// the <see cref="FtueDirector"/>. The player uses a throw-away power-up inventory, so nothing they own is spent.
    /// Finishing or skipping marks the tutorial done and moves on to the levels.
    /// </summary>
    public sealed class TutorialState : IGameState, ITickable
    {
        readonly GameConfig _config;
        readonly GameplayViews _views;
        readonly IFtueView _ftueView;
        readonly IScreenService _screens;
        readonly IAudioService _audio;
        readonly IEventPublisher _publisher;
        readonly IEventSubscriber _subscriber;
        readonly ITickRunner _ticks;
        readonly IStateSwitcher _switcher;
        readonly IFtueProgress _progress;
        readonly ILevelContext _levels;
        readonly IAnalyticsService _analytics;

        IBingoSession _session;
        FtueDirector _director;
        RoundScreen _round;
        Action _leave;   // set by the director's events, run on the next tick (never switch state from inside an event)

        public TutorialState(GameConfig config, GameplayViews views, IFtueView ftueView, IScreenService screens, IAudioService audio,
            IEventPublisher publisher, IEventSubscriber subscriber, ITickRunner ticks, IStateSwitcher switcher,
            IFtueProgress progress, ILevelContext levels = null, IAnalyticsService analytics = null)
        {
            _analytics = analytics ?? new NullAnalyticsService();
            _config = config;
            _views = views ?? GameplayViews.Headless();
            _ftueView = ftueView ?? new NullFtueView();
            _screens = screens ?? new NullScreenService();
            _audio = audio ?? new NullAudioService();
            _publisher = publisher;
            _subscriber = subscriber;
            _ticks = ticks;
            _switcher = switcher;
            _progress = progress;
            _levels = levels;
        }

        public void Enter()
        {
            _audio.StopMusic();
            _leave = null;
            _session = new ScriptedSessionFactory(_publisher).Create();
            _screens.ShowOnly(ScreenId.Gameplay);

            _director = new FtueDirector(FtueScript.Standard(), _session, _subscriber, _ftueView);
            _director.StepShown += OnStepShown;
            _director.Completed += OnCompleted;
            _director.Skipped += OnSkipped;
            _director.ButtonPressed += OnButtonPressed;

            _round = new RoundScreen(_session, _views, _subscriber, _audio, CreateTutorialPowerUps(), _director);

            _ticks.Add(this);
            _session.Start();
            _director.Start();
        }

        public void Exit()
        {
            _ticks.Remove(this);
            _director?.Dispose();
            _round?.Dispose();
            _ftueView.Hide();
            _director = null;
            _round = null;
            _session = null;
        }

        public void Tick(float deltaTime)
        {
            if (_leave != null)
            {
                var leave = _leave;
                _leave = null;
                leave();
                return;
            }

            _director.Tick(deltaTime);
            if (_director.GameIsPaused) return;   // the player is reading or has to act: the round stands still

            _session.Tick(deltaTime);
            _round.Tick(deltaTime);
        }

        /// <summary>One charge of each tutorial power-up, owned only for this lesson.</summary>
        PowerUpController CreateTutorialPowerUps()
        {
            var inventory = new PowerUpInventory(new MemoryInventoryStore());
            foreach (var id in FtueScenario.Loadout) inventory.Grant(id, 1);

            var loadout = new PowerUpLoadout(new MemoryLoadoutStore(), FtueScenario.Loadout.Length, FtueScenario.Loadout);
            return new PowerUpFactory(_config, _publisher, null, inventory, loadout).Create(_session);
        }

        void OnButtonPressed() => _audio.Play(SfxId.ButtonClick);

        void OnStepShown(int number) =>
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.FtueStep).With("step", number));

        void OnCompleted()
        {
            _analytics.Track(AnalyticsEvents.FtueCompleted);
            FinishTutorial();
        }

        void OnSkipped()
        {
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.FtueSkipped).With("step", _director.CurrentNumber));
            FinishTutorial();
        }

        void FinishTutorial()
        {
            _progress.MarkCompleted();
            _leave = () =>
            {
                if (_levels != null && _levels.Count > 0) _switcher.Change<LevelSelectState>();
                else _switcher.Change<PlayState>();
            };
        }
    }
}
