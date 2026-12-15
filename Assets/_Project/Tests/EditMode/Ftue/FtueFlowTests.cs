using System.Collections.Generic;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;
using Bingo.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class ScriptedBallSequenceTests
    {
        [Test]
        public void CallsTheScriptFirst_ThenEveryOtherNumberOnce()
        {
            var seq = new ScriptedBallSequence(BingoVariant.Standard75, new[] { 37, 12, 36 });
            var order = new List<int>();
            while (seq.TryNext(out var ball)) order.Add(ball.Number);

            CollectionAssert.AreEqual(new[] { 37, 12, 36 }, order.GetRange(0, 3));
            Assert.AreEqual(75, order.Count);
            Assert.AreEqual(75, new HashSet<int>(order).Count);
        }

        [Test]
        public void IgnoresNumbersOutOfRangeAndRepeats()
        {
            var seq = new ScriptedBallSequence(BingoVariant.Standard75, new[] { 5, 5, 0, 99, 6 });
            seq.TryNext(out var first);
            seq.TryNext(out var second);
            seq.TryNext(out var third);
            Assert.AreEqual(5, first.Number);
            Assert.AreEqual(6, second.Number);
            Assert.AreEqual(1, third.Number);
            Assert.AreEqual(75, seq.Total);
        }

        [Test]
        public void PeekDoesNotConsume()
        {
            var seq = new ScriptedBallSequence(BingoVariant.Standard75, new[] { 40 });
            seq.TryPeek(out var peeked);
            seq.TryNext(out var next);
            Assert.AreEqual(peeked.Number, next.Number);
            Assert.AreEqual(74, seq.Remaining);
        }
    }

    public class FtueProgressTests
    {
        [Test]
        public void PlayerPrefsProgress_RemembersCompletion_AndCanBeReset()
        {
            string key = "bingo.test.ftue." + System.Guid.NewGuid().ToString("N");
            var progress = new PlayerPrefsFtueProgress(key);
            try
            {
                Assert.IsFalse(progress.IsCompleted);
                progress.MarkCompleted();
                Assert.IsTrue(new PlayerPrefsFtueProgress(key).IsCompleted, "must survive a restart");
                progress.Reset();
                Assert.IsFalse(new PlayerPrefsFtueProgress(key).IsCompleted);
            }
            finally { progress.Reset(); }
        }

        [Test]
        public void AnOlderTutorialVersion_CountsAsNotSeen()
        {
            string key = "bingo.test.ftue." + System.Guid.NewGuid().ToString("N");
            try
            {
                PlayerPrefs.SetInt(key, PlayerPrefsFtueProgress.CurrentVersion - 1);
                Assert.IsFalse(new PlayerPrefsFtueProgress(key).IsCompleted);
            }
            finally { PlayerPrefs.DeleteKey(key); }
        }
    }

    public class TutorialStateTests
    {
        sealed class Switcher : IStateSwitcher
        {
            public string Last;
            public void Change<TState>() where TState : class, IGameState => Last = typeof(TState).Name;
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> => Last = typeof(TState).Name;
        }

        GameConfig _config;
        LevelCatalog _catalog;
        EventBus _bus;
        TickRunner _ticks;
        SpyFtueView _view;
        Switcher _switcher;
        MemoryFtueProgress _progress;
        TutorialState _state;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _catalog.Levels = new[] { new LevelDefinition() };
            _bus = new EventBus();
            _ticks = new TickRunner();
            _view = new SpyFtueView();
            _switcher = new Switcher();
            _progress = new MemoryFtueProgress();
            _state = new TutorialState(_config, GameplayViews.Headless(), _view, null, null, _bus, _bus, _ticks, _switcher,
                _progress, new LevelContext(_catalog));
        }

        [TearDown]
        public void TearDown()
        {
            _state.Exit();
            Object.DestroyImmediate(_config);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Entering_ShowsTheFirstStep_WithoutTouchingTheSavedProgress()
        {
            _state.Enter();
            Assert.AreEqual("Welcome to Bingo!", _view.Last.Title);
            Assert.IsFalse(_progress.IsCompleted);
        }

        [Test]
        public void TheRoundStandsStill_WhileThePlayerReads()
        {
            _state.Enter();
            int shown = _view.Shown.Count;
            for (int i = 0; i < 200; i++) _ticks.Tick(0.1f);    // 20 seconds pass
            Assert.AreEqual(shown, _view.Shown.Count, "nothing may advance on its own during a reading step");
        }

        [Test]
        public void Skipping_MarksTheTutorialDone_AndGoesToTheLevels_OnTheNextTick()
        {
            _state.Enter();
            _view.PressSkip();

            Assert.IsTrue(_progress.IsCompleted);
            Assert.IsNull(_switcher.Last, "the state must not switch from inside the event");
            _ticks.Tick(0.016f);
            Assert.AreEqual(nameof(LevelSelectState), _switcher.Last);
        }

        [Test]
        public void WithoutLevels_TheTutorialLeadsToFreePlay()
        {
            var state = new TutorialState(_config, GameplayViews.Headless(), _view, null, null, _bus, _bus, _ticks, _switcher, _progress, null);
            state.Enter();
            _view.PressSkip();
            _ticks.Tick(0.016f);
            Assert.AreEqual(nameof(PlayState), _switcher.Last);
            state.Exit();
        }

        [Test]
        public void LeavingTheState_HidesTheOverlay_AndStopsTicking()
        {
            _state.Enter();
            int hides = _view.HideCalls;
            _state.Exit();
            Assert.Greater(_view.HideCalls, hides);
            Assert.DoesNotThrow(() => _ticks.Tick(0.1f));
        }
    }

    public class MenuTutorialTests
    {
        sealed class MenuSpy : IMenuView
        {
            public event System.Action PlayClicked;
            public event System.Action SoundToggled { add { } remove { } }
            public event System.Action TutorialClicked;
            public event System.Action ShopClicked { add { } remove { } }
            public void SetHighScore(int highScore) { }
            public void SetSoundOn(bool soundOn) { }
            public void Play() => PlayClicked?.Invoke();
            public void Tutorial() => TutorialClicked?.Invoke();
        }

        sealed class Switcher : IStateSwitcher
        {
            public string Last;
            public void Change<TState>() where TState : class, IGameState => Last = typeof(TState).Name;
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> => Last = typeof(TState).Name;
        }

        sealed class Progress : IProgressService
        {
            public int HighScore => 0;
            public int GamesPlayed => 0;
            public int UnlockedLevelCount => 1;
            public int StarsFor(int levelIndex) => 0;
            public void RecordLevel(int levelIndex, int stars) { }
            public bool RecordGame(int score) => false;
        }

        LevelCatalog _catalog;
        MenuSpy _view;
        Switcher _switcher;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _catalog.Levels = new[] { new LevelDefinition() };
            _view = new MenuSpy();
            _switcher = new Switcher();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_catalog);

        MenuState Menu(bool seen, bool available)
        {
            var state = new MenuState(_view, null, new Progress(), null, _switcher, new LevelContext(_catalog),
                new MemoryFtueProgress(seen), available);
            state.Enter();
            return state;
        }

        [Test]
        public void ANewPlayer_PressingPlay_GetsTheTutorial()
        {
            Menu(seen: false, available: true);
            _view.Play();
            Assert.AreEqual(nameof(TutorialState), _switcher.Last);
        }

        [Test]
        public void APlayerWhoHasSeenIt_GoesStraightToTheLevels()
        {
            Menu(seen: true, available: true);
            _view.Play();
            Assert.AreEqual(nameof(LevelSelectState), _switcher.Last);
        }

        [Test]
        public void HowToPlay_ReplaysTheTutorialAnytime()
        {
            Menu(seen: true, available: true);
            _view.Tutorial();
            Assert.AreEqual(nameof(TutorialState), _switcher.Last);
        }

        [Test]
        public void WithoutATutorialInTheScene_NothingChanges()
        {
            Menu(seen: false, available: false);
            _view.Play();
            Assert.AreEqual(nameof(LevelSelectState), _switcher.Last);

            _switcher.Last = null;
            _view.Tutorial();
            Assert.IsNull(_switcher.Last);
        }
    }
}
