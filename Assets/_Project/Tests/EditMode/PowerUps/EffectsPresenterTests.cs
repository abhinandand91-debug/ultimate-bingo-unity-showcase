using System.Collections.Generic;
using Bingo.App.Presenters;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class EffectsPresenterTests
    {
        sealed class SpyEffects : IEffectsView
        {
            public readonly List<string> Calls = new List<string>();
            public void CellMarked(int index, int points, bool liveBall, bool freeDaub) => Calls.Add($"mark{index}:{points}:{liveBall}:{freeDaub}");
            public void CellRejected(int index) => Calls.Add($"reject{index}");
            public void ShieldBlocked(int index) => Calls.Add($"shield{index}");
            public void LineCompleted(IReadOnlyList<int> cells, bool blackout) => Calls.Add($"line{cells.Count}:{blackout}");
            public void GoldenBallCalled() => Calls.Add("golden");
            public void PowerUpUsed(PowerUpId id) => Calls.Add($"power{id}");
            public void FreezeChanged(bool frozen) => Calls.Add($"freeze{frozen}");
            public void ShieldChanged(bool active) => Calls.Add($"shieldOn{active}");
            public void MultiplierChanged(int factor) => Calls.Add($"multiplier{factor}");
            public void CompassHint(IReadOnlyList<int> cells) => Calls.Add($"compass{cells.Count}");
            public void NextBallRevealed() => Calls.Add("reveal");
            public void TimeAdded(int seconds) => Calls.Add($"time{seconds}");
            public void StreakMilestone(int streak) => Calls.Add($"streak{streak}");
            public void SetTimePressure(bool on) => Calls.Add($"pressure{on}");
            public void Clear() => Calls.Add("clear");
        }

        EventBus _bus;
        SpyEffects _spy;
        EffectsPresenter _presenter;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _spy = new SpyEffects();
            _presenter = new EffectsPresenter(_spy, _bus);
        }

        [TearDown]
        public void TearDown() => _presenter.Dispose();

        [Test]
        public void ClearsTheViewWhenCreated() => CollectionAssert.AreEqual(new[] { "clear" }, _spy.Calls);

        [Test]
        public void Mark_ForwardsPointsAndFlags()
        {
            _bus.Publish(new CellMarked(7, 120, true, 1));
            CollectionAssert.Contains(_spy.Calls, "mark7:120:True:False");
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        [TestCase(10, true)]
        [TestCase(11, false)]
        [TestCase(15, true)]
        public void StreakMilestones_OnlyAtTheRightCounts(int streak, bool expected)
        {
            _bus.Publish(new CellMarked(0, 100, true, streak));
            Assert.AreEqual(expected, _spy.Calls.Contains($"streak{streak}"));
        }

        [Test]
        public void FreeDaub_NeverCountsAsAStreakMilestone()
        {
            _bus.Publish(new CellMarked(0, 0, false, 3, isFreeDaub: true));
            CollectionAssert.DoesNotContain(_spy.Calls, "streak3");
        }

        [Test]
        public void TimePressure_StartsOnWarning_EndsOnExtraTimeOrFinish()
        {
            _bus.Publish(new TimeWarning(9));
            _bus.Publish(new TimeAdded(15f, 30f));
            _bus.Publish(new TimeWarning(9));
            _bus.Publish(new GameFinished(0, 0, false, 0, true));
            var pressure = _spy.Calls.FindAll(c => c.StartsWith("pressure"));
            CollectionAssert.AreEqual(new[] { "pressureTrue", "pressureFalse", "pressureTrue", "pressureFalse" }, pressure);
        }

        [Test]
        public void PowerUpResults_ReachTheView()
        {
            _bus.Publish(new FreezeChanged(true, 5f));
            _bus.Publish(new ShieldChanged(true));
            _bus.Publish(new MultiplierChanged(4, 10f));
            _bus.Publish(new HintShown(new[] { 2, 5, 9 }, 3f));
            _bus.Publish(new NextBallRevealed(BingoVariant.Standard75.CreateBall(7)));
            _bus.Publish(new TimeAdded(15f, 40f));

            CollectionAssert.IsSubsetOf(
                new[] { "freezeTrue", "shieldOnTrue", "multiplier4", "compass3", "reveal", "time15" }, _spy.Calls);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            _presenter.Dispose();
            _bus.Publish(new WrongMark(1, 10));
            CollectionAssert.DoesNotContain(_spy.Calls, "reject1");
            _presenter = new EffectsPresenter(_spy, _bus);
        }
    }
}
