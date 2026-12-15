using System;
using System.Collections.Generic;
using Bingo.App;
using Bingo.App.Flow;
using Bingo.Bootstrap;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;
using Swip;

namespace Bingo.Tests
{
    /// <summary>The game talks to the Swip feed: what it reports, and that the feed (not the game) shows game over.</summary>
    public class SwipBridgeTests
    {
        readonly List<(string type, int score)> _posted = new List<(string, int)>();
        Action<string, int> _listener;

        [SetUp]
        public void SetUp()
        {
            _posted.Clear();
            _listener = (type, score) => _posted.Add((type, score));
            SwipBridge.Posted += _listener;
        }

        [TearDown]
        public void TearDown()
        {
            SwipBridge.Posted -= _listener;
            SwipBridge.EmbeddedOverride = null;
        }

        [Test]
        public void Presenter_ReportsStart_Score_AndGameOver()
        {
            var bus = new EventBus();
            using (new SwipPresenter(bus))
            {
                bus.Publish(new GameStarted(null));
                bus.Publish(new ScoreChanged(120, 2));
                bus.Publish(new GameFinished(450, 3, false, 40, true));
            }

            CollectionAssert.AreEqual(new[] { ("SWIP_STARTED", 0), ("SWIP_SCORE", 120), ("SWIP_GAME_OVER", 450) }, _posted);
        }

        [Test]
        public void Presenter_StopsReporting_WhenDisposed()
        {
            var bus = new EventBus();
            new SwipPresenter(bus).Dispose();
            bus.Publish(new ScoreChanged(5, 0));
            Assert.IsEmpty(_posted);
        }

        sealed class SpyDialogs : IDialogService
        {
            public bool ResultShown;
            public void ShowPause(Action onResume, Action onQuit) { }
            public void ShowResult(GameResult result, Action onPlayAgain, Action onMenu, Action onNext = null) => ResultShown = true;
            public void Confirm(string title, string message, Action<bool> onAnswered) { }
            public void CloseAll() { }
        }

        [Test]
        public void Result_ShowsNoDialog_WhenEmbedded_ButDoesInTheNormalGame()
        {
            var result = new GameResult(100, 100, false, 1, false, true, 10, 1);

            var embedded = new SpyDialogs();
            new ResultState(embedded, null, null, new GameStateMachine(), null, continuous: true, embedded: true).Enter(result);
            Assert.IsFalse(embedded.ResultShown, "the feed draws the game-over screen");

            var normal = new SpyDialogs();
            new ResultState(normal, null, null, new GameStateMachine(), null, continuous: true).Enter(result);
            Assert.IsTrue(normal.ResultShown);
        }

        [Test]
        public void EmbeddedOverride_DecidesWhetherTheGameIsEmbedded()
        {
            SwipBridge.EmbeddedOverride = true;
            Assert.IsTrue(SwipBridge.IsEmbedded);
            SwipBridge.EmbeddedOverride = false;
            Assert.IsFalse(SwipBridge.IsEmbedded);
        }

        [Test]
        public void PauseAndResume_StopAndRestartTime()
        {
            try
            {
                SwipBridge.SimulatePause();
                Assert.AreEqual(0f, UnityEngine.Time.timeScale);
                Assert.IsTrue(UnityEngine.AudioListener.pause);

                SwipBridge.SimulateResume();
                Assert.AreEqual(1f, UnityEngine.Time.timeScale);
                Assert.IsFalse(UnityEngine.AudioListener.pause);
            }
            finally
            {
                UnityEngine.Time.timeScale = 1f;
                UnityEngine.AudioListener.pause = false;
            }
        }

        [Test]
        public void Restart_IsPassedOn()
        {
            int restarts = 0;
            Action handler = () => restarts++;
            SwipBridge.RestartRequested += handler;
            SwipBridge.SimulateRestart();
            SwipBridge.RestartRequested -= handler;
            Assert.AreEqual(1, restarts);
        }
    }
}
