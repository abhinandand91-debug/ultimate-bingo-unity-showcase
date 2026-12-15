using System.Collections.Generic;
using System.Linq;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    /// <summary>Whole level loop with no UI: play a level, win it, go to the next, lose that one.</summary>
    public class LevelFlowTests
    {
        sealed class LevelProgress : IProgressService
        {
            readonly Dictionary<int, int> _stars = new Dictionary<int, int>();
            public int HighScore { get; private set; }
            public int GamesPlayed { get; private set; }
            public int UnlockedLevelCount { get; private set; } = 1;
            public int StarsFor(int levelIndex) => _stars.TryGetValue(levelIndex, out var s) ? s : 0;
            public void RecordLevel(int levelIndex, int stars)
            {
                if (stars <= 0) return;
                _stars[levelIndex] = System.Math.Max(StarsFor(levelIndex), stars);
                UnlockedLevelCount = System.Math.Max(UnlockedLevelCount, levelIndex + 2);
            }
            public bool RecordGame(int score)
            {
                GamesPlayed++;
                bool best = score > HighScore;
                if (best) HighScore = score;
                return best;
            }
        }

        sealed class CapturingFactory : IGameSessionFactory
        {
            readonly IGameSessionFactory _inner;
            public IBingoSession Last;
            public int Created;
            public CapturingFactory(IGameSessionFactory inner) { _inner = inner; }
            public IBingoSession Create() { Created++; return Last = _inner.Create(); }
        }

        sealed class SpyDialogs : IDialogService
        {
            public GameResult? Result;
            public System.Action Next, Retry;
            public void ShowPause(System.Action onResume, System.Action onQuit) => onResume?.Invoke();
            public void ShowResult(GameResult result, System.Action onPlayAgain, System.Action onMenu, System.Action onNext = null)
            {
                Result = result;
                Next = onNext;
                Retry = onPlayAgain;
            }
            public void Confirm(string title, string message, System.Action<bool> onAnswered) => onAnswered?.Invoke(true);
            public void CloseAll() { }
        }

        GameConfig _config;
        LevelCatalog _catalog;
        LevelContext _levels;
        LevelProgress _progress;
        CapturingFactory _factory;
        SpyDialogs _dialogs;
        TickRunner _ticks;
        GameStateMachine _machine;
        EventBus _bus;
        PowerUpInventory _inventory;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _config.callCardNumbersFirst = true;
            _config.resultDelaySeconds = 0.2f;

            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _catalog.Levels = new[]
            {
                new LevelDefinition { title = "One", objective = ObjectiveKind.Lines, target = 1, roundSeconds = 60f, callIntervalSeconds = 1f, cardBias = 1f, secondStarScore = 200, thirdStarScore = 99999, rewardPowerUp = PowerUpId.FreeDaub, rewardCharges = 2 },
                new LevelDefinition { title = "Two", objective = ObjectiveKind.Lines, target = 2, roundSeconds = 10f, callIntervalSeconds = 1f, cardBias = 1f },
            };
            _config.levels = _catalog;
            _levels = new LevelContext(_catalog);

            _bus = new EventBus();
            _progress = new LevelProgress();
            _inventory = new PowerUpInventory(new MemoryInventoryStore());
            _dialogs = new SpyDialogs();
            _ticks = new TickRunner();
            _machine = new GameStateMachine();
            _factory = new CapturingFactory(new GameSessionFactory(_config, _bus, null, _levels));

            var screens = new NullScreenService();
            var audio = new NullAudioService();
            _machine.Register(new PlayState(_factory, new PowerUpFactory(_config, _bus), GameplayViews.Headless(), screens, _progress, audio,
                _dialogs, _bus, _ticks, _machine, _config, _levels, _inventory));
            _machine.Register(new ResultState(_dialogs, screens, audio, _machine, _levels));
        }

        [TearDown]
        public void TearDown()
        {
            _machine.Exit();
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_config);
        }

        /// <summary>Plays like a perfect player: taps each called number the moment it appears.</summary>
        void PlayUntilResult(bool tap)
        {
            for (int i = 0; i < 4000 && _dialogs.Result == null; i++)
            {
                var session = _factory.Last;
                if (tap && session != null && session.State == SessionState.Running && session.CurrentBall.HasValue)
                {
                    int cell = session.Card.IndexOf(session.CurrentBall.Value.Number);
                    if (cell >= 0 && !session.Card.IsMarked(cell)) session.TryMark(cell);
                }
                _ticks.Tick(0.05f);
            }
        }

        [Test]
        public void WinningALevel_RecordsStars_UnlocksTheNext_AndOffersIt()
        {
            _levels.Select(0);
            _machine.Change<PlayState>();
            PlayUntilResult(tap: true);

            Assert.IsTrue(_dialogs.Result.HasValue, "round never ended");
            var r = _dialogs.Result.Value;
            Assert.IsTrue(r.ObjectiveMet);
            Assert.AreEqual(0, r.LevelIndex);
            Assert.AreEqual("One", r.LevelTitle);
            Assert.GreaterOrEqual(r.Stars, 1);
            Assert.IsTrue(r.HasNextLevel);
            Assert.IsNotNull(_dialogs.Next, "the Next button must be offered after a win");
            Assert.AreEqual(2, _progress.UnlockedLevelCount);
            Assert.GreaterOrEqual(_progress.StarsFor(0), 1);
        }

        [Test]
        public void TheFirstClear_PaysItsRewardOnce_AndAReplayPaysNothing()
        {
            _levels.Select(0);
            _machine.Change<PlayState>();
            PlayUntilResult(tap: true);

            Assert.AreEqual("+2 Free Daub", _dialogs.Result.Value.RewardText);
            Assert.AreEqual(2, _inventory.CountOf(PowerUpId.FreeDaub));

            _dialogs.Result = null;
            _dialogs.Retry();                       // play level 1 again and win it again
            PlayUntilResult(tap: true);

            Assert.IsTrue(_dialogs.Result.Value.ObjectiveMet);
            Assert.AreEqual("", _dialogs.Result.Value.RewardText, "a replay must not pay again");
            Assert.AreEqual(2, _inventory.CountOf(PowerUpId.FreeDaub));
        }

        [Test]
        public void Next_StartsTheFollowingLevel_WithItsOwnObjective()
        {
            _levels.Select(0);
            _machine.Change<PlayState>();
            PlayUntilResult(tap: true);

            _dialogs.Result = null;
            _dialogs.Next();

            Assert.AreEqual(1, _levels.CurrentIndex);
            Assert.AreEqual(2, _factory.Created);
            Assert.AreEqual(2, _factory.Last.Objective.Target);
            Assert.AreEqual(ObjectiveKind.Lines, _factory.Last.Objective.Kind);
        }

        [Test]
        public void LosingALevel_GivesNoStars_NoUnlock_AndNoNextButton()
        {
            _levels.Select(1);
            _machine.Change<PlayState>();
            PlayUntilResult(tap: false);

            Assert.IsTrue(_dialogs.Result.HasValue);
            var r = _dialogs.Result.Value;
            Assert.IsFalse(r.ObjectiveMet);
            Assert.IsTrue(r.TimeUp);
            Assert.AreEqual(0, r.Stars);
            Assert.IsFalse(r.HasNextLevel);
            Assert.IsNull(_dialogs.Next);
            Assert.AreEqual(1, _progress.UnlockedLevelCount);
            Assert.IsNotNull(_dialogs.Retry, "retry must always be offered");
        }

        [Test]
        public void FreePlay_WithoutLevels_StillWorks()
        {
            _config.levels = null;
            var emptyLevels = new LevelContext(null);
            var bus = new EventBus();
            var factory = new CapturingFactory(new GameSessionFactory(_config, bus, null, emptyLevels));
            var machine = new GameStateMachine();
            var dialogs = new SpyDialogs();
            var ticks = new TickRunner();
            machine.Register(new PlayState(factory, new PowerUpFactory(_config, bus), GameplayViews.Headless(), null, _progress, null,
                dialogs, bus, ticks, machine, _config, emptyLevels));
            machine.Register(new ResultState(dialogs, null, null, machine, emptyLevels));

            _config.roundSeconds = 3f;
            machine.Change<PlayState>();
            for (int i = 0; i < 400 && dialogs.Result == null; i++) ticks.Tick(0.05f);

            Assert.IsTrue(dialogs.Result.HasValue);
            Assert.AreEqual(-1, dialogs.Result.Value.LevelIndex);
            Assert.AreEqual(ObjectiveKind.Blackout, factory.Last.Objective.Kind);
            machine.Exit();
        }
    }
}
