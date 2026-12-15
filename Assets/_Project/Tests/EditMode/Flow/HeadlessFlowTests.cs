using System.Linq;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Views;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    /// <summary>The whole game flow must run with no UI at all: no views, no screens, no dialogs, no audio.</summary>
    public class HeadlessFlowTests
    {
        sealed class MemoryProgress : IProgressService
        {
            public int HighScore { get; private set; }
            public int GamesPlayed { get; private set; }
            public int UnlockedLevelCount => 1;
            public int StarsFor(int levelIndex) => 0;
            public void RecordLevel(int levelIndex, int stars) { }
            public bool RecordGame(int score)
            {
                GamesPlayed++;
                bool best = score > HighScore;
                if (best) HighScore = score;
                return best;
            }
        }

        GameConfig _config;
        TickRunner _ticks;
        GameStateMachine _machine;
        ResultState _result;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _config.roundSeconds = 4f;
            _config.resultDelaySeconds = 0.2f;
            _config.randomSeed = 7;

            var bus = new EventBus();
            _ticks = new TickRunner();
            _machine = new GameStateMachine();
            var dialogs = new NullDialogService();
            var screens = new NullScreenService();
            var audio = new NullAudioService();
            var progress = new MemoryProgress();

            _result = new ResultState(dialogs, screens, audio, _machine);
            _machine.Register(new MenuState(null, screens, progress, audio, _machine));
            _machine.Register(new PlayState(new GameSessionFactory(_config, bus), new PowerUpFactory(_config, bus),
                GameplayViews.Headless(), screens, progress, audio, dialogs, bus, _ticks, _machine, _config));
            _machine.Register(_result);
        }

        [TearDown]
        public void TearDown()
        {
            _machine.Exit();
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void MenuWithoutView_Enters()
        {
            Assert.DoesNotThrow(() => _machine.Change<MenuState>());
        }

        [Test]
        public void RoundRunsToTheResult_WithNoUiAtAll()
        {
            _machine.Change<MenuState>();
            _machine.Change<PlayState>();

            for (int i = 0; i < 400 && _result.Current == null; i++) _ticks.Tick(0.05f);

            Assert.IsNotNull(_result.Current, "round never finished");
            Assert.IsTrue(_result.Current.Value.TimeUp);
        }

        [Test]
        public void GameplayViews_ReplacesMissingViewsWithNullObjects()
        {
            var views = new GameplayViews();
            Assert.IsNotNull(views.Board);
            Assert.IsNotNull(views.Caller);
            Assert.IsNotNull(views.Hud);
            Assert.IsNotNull(views.PowerUpBar);
            Assert.IsNotNull(views.Celebration);
        }

        [Test]
        public void NullDialogs_NeverBlockTheFlow()
        {
            var dialogs = new NullDialogService();
            bool resumed = false, answer = false;
            dialogs.ShowPause(() => resumed = true, null);
            dialogs.Confirm("t", "m", yes => answer = yes);
            Assert.IsTrue(resumed);
            Assert.IsTrue(answer);
        }

        [Test]
        public void Session_NeedsNoUi_ToPlayACard()
        {
            var bus = new EventBus();
            var session = new GameSessionFactory(_config, bus).Create();
            session.Start();
            for (int i = 0; i < 40; i++) session.Tick(0.2f);
            Assert.Greater(session.CalledBalls.Count, 0);
            Assert.DoesNotThrow(() => session.TryMark(0));
        }
    }
}
