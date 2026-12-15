using System;
using System.Collections.Generic;
using Bingo.App.Presenters;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;

namespace Bingo.App.Flow
{
    /// <summary>
    /// One round of play. Creates the session and the presenters that connect it to the screen, runs the round every
    /// frame, handles pause/quit, and hands the finished result to <see cref="ResultState"/>.
    /// </summary>
    public sealed class PlayState : IGameState, ITickable
    {
        // Services this state needs.
        readonly IGameSessionFactory _sessionFactory;
        readonly IPowerUpFactory _powerUpFactory;
        readonly GameplayViews _views;
        readonly IScreenService _screens;
        readonly IProgressService _progress;
        readonly IAudioService _audio;
        readonly IDialogService _dialogs;
        readonly IEventSubscriber _events;
        readonly ITickRunner _ticks;
        readonly IStateSwitcher _switcher;
        readonly GameConfig _config;
        readonly ILevelContext _levels;
        readonly IPowerUpInventory _inventory;
        readonly IAnalyticsService _analytics;
        readonly Action _prepareRound;

        // Everything below exists only while a round is running (created in Enter, cleared in Exit).
        IBingoSession _session;
        RoundScreen _round;           // connects the session to everything on screen
        IDisposable _finishedSubscription;
        AnalyticsPresenter _analyticsPresenter;
        bool _paused;
        GameResult? _pendingResult;   // set when the round ends; shown after a short delay
        float _resultDelay;

        public PlayState(
            IGameSessionFactory sessionFactory, IPowerUpFactory powerUpFactory, GameplayViews views,
            IScreenService screens, IProgressService progress, IAudioService audio, IDialogService dialogs,
            IEventSubscriber events, ITickRunner ticks, IStateSwitcher switcher, GameConfig config, ILevelContext levels = null,
            IPowerUpInventory inventory = null, IAnalyticsService analytics = null, Action prepareRound = null)
        {
            _prepareRound = prepareRound;
            _analytics = analytics ?? new NullAnalyticsService();
            _sessionFactory = sessionFactory;
            _powerUpFactory = powerUpFactory;
            _progress = progress;
            _events = events;
            _ticks = ticks;
            _switcher = switcher;
            _config = config;
            _levels = levels;
            _inventory = inventory;

            // Anything optional falls back to a do-nothing version, so a missing UI never breaks the flow.
            _views = views ?? GameplayViews.Headless();
            _screens = screens ?? new NullScreenService();
            _audio = audio ?? new NullAudioService();
            _dialogs = dialogs ?? new NullDialogService();
        }

        public void Enter()
        {
            _audio.StopMusic();
            _prepareRound?.Invoke();      // continuous play: restock the power-ups before every game
            _pendingResult = null;
            _paused = false;
            _resultDelay = _config.resultDelaySeconds;
            _session = _sessionFactory.Create();

            _screens.ShowOnly(ScreenId.Gameplay);
            _round = new RoundScreen(_session, _views, _events, _audio, _powerUpFactory.Create(_session), new OpenInputGate());
            _finishedSubscription = _events.Subscribe<GameFinished>(OnFinished);
            _analyticsPresenter = new AnalyticsPresenter(_analytics, _events, id => _inventory?.CountOf(id) ?? -1);
            TrackRoundStart();

            _views.Hud.PauseClicked += OnPause;
            _ticks.Add(this);
            _session.Start();
        }

        public void Exit()
        {
            _ticks.Remove(this);
            _views.Hud.PauseClicked -= OnPause;
            _dialogs.CloseAll();
            _paused = false;

            _finishedSubscription?.Dispose();
            _analyticsPresenter?.Dispose();
            _analyticsPresenter = null;
            _round?.Dispose();
            _round = null;
            _session = null;
        }

        public void Tick(float deltaTime)
        {
            if (_paused) return;

            _session.Tick(deltaTime);
            _round.Tick(deltaTime);

            // After the round ends, wait a moment (so the last celebration is seen), then show the result.
            if (!_pendingResult.HasValue) return;

            _resultDelay -= deltaTime;
            if (_resultDelay <= 0f) _switcher.Change<ResultState, GameResult>(_pendingResult.Value);
        }

        // ───────────────────────── pause and quit ─────────────────────────

        void OnPause()
        {
            if (_paused || _pendingResult.HasValue) return;
            _audio.Play(SfxId.ButtonClick);
            SetPaused(true);
        }

        void OnResume()
        {
            _audio.Play(SfxId.ButtonClick);
            SetPaused(false);
        }

        void OnQuitRequested()
        {
            _audio.Play(SfxId.ButtonClick);
            _dialogs.Confirm("QUIT GAME?", "Your current round will be lost.", OnQuitAnswered);
        }

        void OnQuitAnswered(bool quit)
        {
            if (!_paused) return;   // the state was already left (e.g. the round ended meanwhile)

            if (quit) _switcher.Change<MenuState>();
            else _dialogs.ShowPause(OnResume, OnQuitRequested);
        }

        void SetPaused(bool paused)
        {
            _paused = paused;
            _views.Board.SetInteractable(!paused);
            _views.PowerUpBar.SetInteractable(!paused);

            if (paused) _dialogs.ShowPause(OnResume, OnQuitRequested);
            else _dialogs.CloseAll();
        }

        // ───────────────────────── end of round ─────────────────────────

        void OnFinished(GameFinished e)
        {
            bool newHighScore = _progress.RecordGame(e.Score);
            var level = _levels?.Current;

            var result = level == null
                ? BuildFreePlayResult(e, newHighScore)
                : BuildLevelResult(e, newHighScore, level);
            _pendingResult = result;
            TrackRoundFinish(e, result);
        }

        void TrackRoundStart()
        {
            var level = _levels?.Current;
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.RoundStart)
                .With("level", level == null ? -1 : _levels.CurrentIndex)
                .With("objective", _session.Objective.Kind.ToString())
                .With("time_limit_s", _session.TimeLimitSeconds));
        }

        void TrackRoundFinish(GameFinished e, GameResult result) =>
            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.RoundFinish)
                .With("level", result.LevelIndex)
                .With("score", e.Score)
                .With("stars", result.Stars)
                .With("objective_met", result.ObjectiveMet)
                .With("time_up", e.TimeUp)
                .With("balls_called", e.BallsCalled)
                .With("patterns", e.PatternsCompleted)
                .With("duration_s", _session.ElapsedSeconds));

        /// <summary>No levels are configured: stars come from the config's score thresholds.</summary>
        GameResult BuildFreePlayResult(GameFinished e, bool newHighScore) =>
            new GameResult(e.Score, _progress.HighScore, newHighScore, e.PatternsCompleted,
                e.Blackout, e.TimeUp, e.BallsCalled, StarRating.Calculate(e.Score, _config.starScores));

        /// <summary>A level round: stars come from the level, progress is saved, and a first clear pays its reward.</summary>
        GameResult BuildLevelResult(GameFinished e, bool newHighScore, LevelDefinition level)
        {
            int index = _levels.CurrentIndex;
            int stars = level.StarsFor(e.ObjectiveMet, e.Score);
            _progress.RecordLevel(index, stars);

            string reward = TryPayFirstClearReward(level, index, e.ObjectiveMet);
            bool hasNextLevel = e.ObjectiveMet && _levels.HasNext;

            return new GameResult(e.Score, _progress.HighScore, newHighScore, e.PatternsCompleted,
                e.Blackout, e.TimeUp, e.BallsCalled, stars, e.ObjectiveMet, index, level.title,
                ObjectiveText.Full(level.Objective), hasNextLevel, reward);
        }

        /// <summary>Pays the level's reward once. The grant id makes a replay pay nothing. Returns text like "+1 Freeze", or "".</summary>
        string TryPayFirstClearReward(LevelDefinition level, int levelIndex, bool objectiveMet)
        {
            if (!objectiveMet || _inventory == null || level.rewardCharges <= 0) return "";

            bool paid = _inventory.Grant(level.rewardPowerUp, level.rewardCharges, $"level.{levelIndex}.firstclear");
            if (!paid) return "";

            _analytics.Track(AnalyticsEvent.Create(AnalyticsEvents.RewardGranted)
                .With("source", "level_first_clear").With("level", levelIndex)
                .With("power_up", level.rewardPowerUp.ToString()).With("amount", level.rewardCharges));
            return $"+{level.rewardCharges} {PowerUpNames.Display(level.rewardPowerUp)}";
        }
    }
}
