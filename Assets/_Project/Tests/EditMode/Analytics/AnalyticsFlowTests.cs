using System.Linq;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.App.Presenters;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class AnalyticsFlowTests
    {
        sealed class Capture : IAnalyticsService
        {
            public readonly System.Collections.Generic.List<AnalyticsEvent> Events = new System.Collections.Generic.List<AnalyticsEvent>();
            public void Track(AnalyticsEvent e) => Events.Add(e);
            public void Flush() { }
            public AnalyticsEvent Last(string name) => Events.LastOrDefault(e => e.Name == name);
            public int Count(string name) => Events.Count(e => e.Name == name);
        }

        [Test]
        public void ThePresenter_ReportsPowerUpsAndPatterns()
        {
            var bus = new EventBus();
            var capture = new Capture();
            using (new AnalyticsPresenter(capture, bus, id => 4))
            {
                bus.Publish(new PowerUpUsed(PowerUpId.Freeze));
                bus.Publish(new PowerUpDenied(PowerUpId.Shield, outOfCharges: true));
                bus.Publish(new PatternCompleted(new PatternMatch("row-0", PatternKind.Line, new[] { 0, 1, 2, 3, 4 }, false), 250));
            }

            var used = capture.Last(AnalyticsEvents.PowerUpUsed);
            Assert.AreEqual("Freeze", used.Params["power_up"]);
            Assert.AreEqual(4, used.Params["charges_left"]);
            Assert.AreEqual(true, capture.Last(AnalyticsEvents.PowerUpDenied).Params["out_of_charges"]);
            Assert.AreEqual("Line", capture.Last(AnalyticsEvents.PatternCompleted).Params["kind"]);
        }

        [Test]
        public void ThePresenter_StopsReporting_WhenDisposed()
        {
            var bus = new EventBus();
            var capture = new Capture();
            new AnalyticsPresenter(capture, bus, null).Dispose();
            bus.Publish(new PowerUpUsed(PowerUpId.Freeze));
            Assert.AreEqual(0, capture.Events.Count);
        }

        [Test]
        public void ARound_ReportsItsStartAndItsFinish_WithTheResult()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            try
            {
                catalog.Levels = new[]
                {
                    new LevelDefinition { title = "One", objective = ObjectiveKind.Lines, target = 1, roundSeconds = 5f, callIntervalSeconds = 1f }
                };
                config.levels = catalog;
                config.resultDelaySeconds = 0.1f;

                var bus = new EventBus();
                var levels = new LevelContext(catalog);
                var capture = new Capture();
                var ticks = new TickRunner();
                var machine = new GameStateMachine();
                var dialogs = new NullDialogService();
                machine.Register(new PlayState(new GameSessionFactory(config, bus, null, levels), new PowerUpFactory(config, bus),
                    GameplayViews.Headless(), null, new FakeProgress(), null, dialogs, bus, ticks, machine, config, levels, null, capture));
                machine.Register(new ResultState(dialogs, null, null, machine, levels));

                levels.Select(0);
                machine.Change<PlayState>();
                for (int i = 0; i < 200; i++) ticks.Tick(0.1f);            // nobody plays: time runs out
                machine.Exit();

                var start = capture.Last(AnalyticsEvents.RoundStart);
                Assert.AreEqual(0, start.Params["level"]);
                Assert.AreEqual("Lines", start.Params["objective"]);

                var finish = capture.Last(AnalyticsEvents.RoundFinish);
                Assert.AreEqual(1, capture.Count(AnalyticsEvents.RoundFinish));
                Assert.AreEqual(false, finish.Params["objective_met"]);
                Assert.AreEqual(true, finish.Params["time_up"]);
                Assert.AreEqual(0, finish.Params["stars"]);
                Assert.AreEqual(0, finish.Params["level"]);
            }
            finally
            {
                Object.DestroyImmediate(config);
                Object.DestroyImmediate(catalog);
            }
        }

        sealed class FakeProgress : IProgressService
        {
            public int HighScore => 0;
            public int GamesPlayed => 0;
            public int UnlockedLevelCount => 1;
            public int StarsFor(int levelIndex) => 0;
            public void RecordLevel(int levelIndex, int stars) { }
            public bool RecordGame(int score) => false;
        }
    }

    public class AnalyticsConsentPromptTests
    {
        sealed class MenuSpy : Bingo.App.Views.IMenuView
        {
            public event System.Action PlayClicked { add { } remove { } }
            public event System.Action SoundToggled { add { } remove { } }
            public event System.Action TutorialClicked { add { } remove { } }
            public event System.Action ShopClicked { add { } remove { } }
            public void SetHighScore(int highScore) { }
            public void SetSoundOn(bool soundOn) { }
        }

        sealed class AskedDialogs : IDialogService
        {
            public int Asked;
            public System.Action<bool> Answer;
            public void ShowPause(System.Action onResume, System.Action onQuit) { }
            public void ShowResult(Bingo.App.Flow.GameResult result, System.Action onPlayAgain, System.Action onMenu, System.Action onNext = null) { }
            public void Confirm(string title, string message, System.Action<bool> onAnswered) { Asked++; Answer = onAnswered; }
            public void CloseAll() { }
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

        sealed class Switcher : IStateSwitcher
        {
            public void Change<TState>() where TState : class, IGameState { }
            public void Change<TState, TPayload>(TPayload payload) where TState : class, IPayloadState<TPayload> { }
        }

        MenuState Menu(MemoryAnalyticsConsent consent, AskedDialogs dialogs) =>
            new MenuState(new MenuSpy(), null, new Progress(), null, new Switcher(), null, null, false, false, consent, dialogs);

        [Test]
        public void ANewPlayer_IsAskedOnce_AndYesStartsTheRecording()
        {
            var consent = new MemoryAnalyticsConsent();
            var dialogs = new AskedDialogs();
            var menu = Menu(consent, dialogs);

            menu.Enter();
            Assert.AreEqual(1, dialogs.Asked);
            Assert.AreEqual(ConsentState.Unknown, consent.State, "nothing is decided until they answer");

            dialogs.Answer(true);
            Assert.AreEqual(ConsentState.Granted, consent.State);

            menu.Exit();
            menu.Enter();
            Assert.AreEqual(1, dialogs.Asked, "never asked twice");
        }

        [Test]
        public void No_IsRespected()
        {
            var consent = new MemoryAnalyticsConsent();
            var dialogs = new AskedDialogs();
            Menu(consent, dialogs).Enter();
            dialogs.Answer(false);
            Assert.AreEqual(ConsentState.Denied, consent.State);
        }

        [Test]
        public void ThoseWhoAlreadyAnswered_AreNotAskedAgain()
        {
            foreach (var state in new[] { ConsentState.Granted, ConsentState.Denied })
            {
                var dialogs = new AskedDialogs();
                Menu(new MemoryAnalyticsConsent(state), dialogs).Enter();
                Assert.AreEqual(0, dialogs.Asked);
            }
        }
    }
}
