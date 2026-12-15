using System.Linq;
using Bingo.App;
using Bingo.Core;
using UnityEngine;
using Bingo.Core.Events;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class PowerUpTests
    {
        static int Cell(int row, int col) => BingoVariant.Standard75.IndexOf(row, col);
        static int Num(int row, int col) => col * 15 + row + 1;

        static PowerUpController Controller(BingoSession s, EventLog log, params PowerUpSettings[] settings) =>
            new PowerUpController(s, log, settings, PowerUpCatalog.CreateDefault());

        [Test]
        public void AutoMark_MarksLiveCell_AndScoresLikeATap()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.AutoMark });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.AutoMark));
            Assert.IsTrue(s.Card.IsMarked(Cell(0, 0)));
            Assert.AreEqual(100, s.Score);
            Assert.AreEqual(1, log.Count<PowerUpUsed>());
        }

        [Test]
        public void AutoMark_FallsBackToEarlierCalledCell_WhenLiveBallIsNotOnCard()
        {
            var log = new EventLog();
            // Ball 1 is on the card but left unmarked; the live ball (75) is not on the card at all.
            var s = Cards.Session(log, Num(0, 0), 75);
            s.Start();
            s.Tick(Cards.Interval);

            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.AutoMark });
            Assert.IsTrue(c.TryUse(PowerUpId.AutoMark));
            Assert.IsTrue(s.Card.IsMarked(Cell(0, 0)));
        }

        [Test]
        public void AutoMark_NotReady_WhenNothingToMark()
        {
            var log = new EventLog();
            var s = Cards.Session(log, 75); // 75 is not on the deterministic card (its highest number is 65)
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.AutoMark });
            s.Start();

            Assert.IsFalse(c.StatusAt(0).Ready);
            Assert.IsFalse(c.TryUse(PowerUpId.AutoMark));
            Assert.AreEqual(0, log.Count<PowerUpUsed>());
        }

        [Test]
        public void Multiplier_MultipliesPoints_ThenExpires()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1), Num(0, 2));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Multiplier, magnitude = 4, durationSeconds = 2f });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.Multiplier));
            Assert.AreEqual(4, s.ScoreMultiplier);
            s.TryMark(Cell(0, 0));
            Assert.AreEqual(400, s.Score);

            s.Tick(2.1f);
            Assert.AreEqual(1, s.ScoreMultiplier);
            Assert.AreEqual(2, log.Count<MultiplierChanged>()); // on, off
        }

        [Test]
        public void Multiplier_CannotStack()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Multiplier, magnitude = 4, durationSeconds = 5f, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.Multiplier));
            Assert.IsFalse(c.TryUse(PowerUpId.Multiplier));
        }

        [Test]
        public void Compass_PublishesCalledUnmarkedCells()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Compass, durationSeconds = 2f });
            s.Start();
            s.Tick(Cards.Interval); // both balls called, none marked

            Assert.IsTrue(c.TryUse(PowerUpId.Compass));
            var hint = log.Last<HintShown>();
            CollectionAssert.AreEquivalent(new[] { Cell(0, 0), Cell(0, 1) }, hint.Cells);
        }

        [Test]
        public void Cooldown_BlocksReuse_UntilElapsed()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1), Num(0, 2));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Compass, cooldownSeconds = 10f, usesPerGame = 0, durationSeconds = 1f });
            s.Start();
            s.Tick(Cards.Interval);

            Assert.IsTrue(c.TryUse(PowerUpId.Compass));
            Assert.IsFalse(c.TryUse(PowerUpId.Compass));
            Assert.AreEqual(1f, c.StatusAt(0).Cooldown01, 0.001f);

            c.Tick(10f);
            Assert.IsTrue(c.TryUse(PowerUpId.Compass));
        }

        [Test]
        public void Charges_RunOut()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Compass, cooldownSeconds = 0f, usesPerGame = 2, durationSeconds = 1f });
            s.Start();
            s.Tick(Cards.Interval);

            Assert.IsTrue(c.TryUse(PowerUpId.Compass));
            Assert.IsTrue(c.TryUse(PowerUpId.Compass));
            Assert.IsFalse(c.TryUse(PowerUpId.Compass));
            Assert.AreEqual(0, c.StatusAt(0).UsesLeft);
        }

        [Test]
        public void Freeze_HoldsTheBallTimer_ThenResumes()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1), Num(0, 2));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Freeze, durationSeconds = 3f, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.Freeze));
            Assert.IsTrue(s.IsFrozen);

            s.Tick(2.9f);                       // still frozen: the ball must not change
            Assert.AreEqual(Num(0, 0), s.CurrentBall.Value.Number);
            Assert.IsTrue(s.IsFrozen);

            s.Tick(0.2f);                       // freeze ends
            Assert.IsFalse(s.IsFrozen);
            Assert.AreEqual(2, log.Count<FreezeChanged>());

            s.Tick(Cards.Interval);             // normal countdown again
            Assert.AreEqual(Num(0, 1), s.CurrentBall.Value.Number);
        }

        [Test]
        public void Freeze_CannotStack()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Freeze, durationSeconds = 5f, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.Freeze));
            Assert.IsFalse(c.TryUse(PowerUpId.Freeze));
        }

        [Test]
        public void Shield_AbsorbsOneWrongTap_KeepingScoreAndStreak()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Shield, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();
            s.TryMark(Cell(0, 0));                       // +100, streak 1
            Assert.IsTrue(c.TryUse(PowerUpId.Shield));
            Assert.IsTrue(s.ShieldActive);

            Assert.AreEqual(MarkOutcome.Shielded, s.TryMark(Cell(1, 1)));
            Assert.AreEqual(100, s.Score);
            Assert.AreEqual(1, s.Streak);
            Assert.IsFalse(s.ShieldActive);
            Assert.AreEqual(1, log.Count<ShieldBlocked>());

            Assert.AreEqual(MarkOutcome.Wrong, s.TryMark(Cell(2, 1)));   // shield is gone
            Assert.AreEqual(75, s.Score);
            Assert.AreEqual(0, s.Streak);
        }

        [Test]
        public void Shield_CannotBeArmedTwice_AndStaysUntilUsed()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.Shield, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.Shield));
            Assert.IsFalse(c.TryUse(PowerUpId.Shield));
            s.Tick(Cards.Interval);
            Assert.IsTrue(s.ShieldActive);
            Assert.AreEqual(1f, c.StatusAt(0).Active01);
        }

        [Test]
        public void RevealNext_PublishesTheUpcomingBall_AndIsOncePerBall()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1), Num(0, 2));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.RevealNext, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.RevealNext));
            Assert.AreEqual(Num(0, 1), log.Last<NextBallRevealed>().Ball.Number);
            Assert.IsFalse(c.TryUse(PowerUpId.RevealNext));              // already revealed for this ball

            s.Tick(Cards.Interval);                                      // revealed ball becomes live
            Assert.AreEqual(Num(0, 1), s.CurrentBall.Value.Number);
            Assert.IsTrue(c.TryUse(PowerUpId.RevealNext));
            Assert.AreEqual(Num(0, 2), log.Last<NextBallRevealed>().Ball.Number);
        }

        [Test]
        public void RevealNext_NotReady_OnTheLastBall()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.RevealNext, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsFalse(c.StatusAt(0).Ready);
            Assert.IsFalse(c.TryUse(PowerUpId.RevealNext));
        }

        [Test]
        public void GoldenBall_MakesTheNextCallACardNumber_PayingTriple()
        {
            var log = new EventLog();
            // Calls: 1 (live), 2, 3 ... Golden should pull the best-line number (row 2's first cell = 3) forward.
            var s = Cards.Session(log, Num(0, 0), Num(1, 0), Num(2, 0), Num(3, 0));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.GoldenBall, magnitude = 3, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.GoldenBall));
            Assert.IsTrue(log.Last<NextBallRevealed>().IsGolden);
            Assert.AreEqual(Num(2, 0), log.Last<NextBallRevealed>().Ball.Number);

            s.Tick(Cards.Interval);                         // the golden ball is called
            Assert.IsTrue(s.IsCurrentGolden);
            Assert.AreEqual(Num(2, 0), s.CurrentBall.Value.Number);
            Assert.IsTrue(log.Last<BallCalled>().IsGolden);

            s.TryMark(Cell(2, 0));                           // 100 for a full-time live tap x3
            Assert.AreEqual(300, s.Score);

            s.Tick(Cards.Interval);                         // the next ball is a normal one again
            Assert.IsFalse(s.IsCurrentGolden);
        }

        [Test]
        public void GoldenBall_CannotBeQueuedTwice()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(1, 0), Num(2, 0), Num(3, 0));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.GoldenBall, magnitude = 3, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.GoldenBall));
            Assert.IsFalse(c.TryUse(PowerUpId.GoldenBall));
        }

        [Test]
        public void GoldenBall_TappedLate_GetsNoBonus()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(1, 0), Num(2, 0), Num(3, 0));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.GoldenBall, magnitude = 3, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();
            c.TryUse(PowerUpId.GoldenBall);
            s.Tick(Cards.Interval);          // golden is live
            s.Tick(Cards.Interval);          // ...and has now passed

            s.TryMark(Cell(2, 0));           // late
            Assert.AreEqual(10, s.Score);
        }

        [Test]
        public void FreeDaub_MarksCellsOnTheBestLine_WithoutThemBeingCalled()
        {
            var log = new EventLog();
            var s = Cards.Session(log, 75);  // nothing on the card is called
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.FreeDaub, magnitude = 2, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.FreeDaub));
            Assert.IsTrue(s.Card.IsMarked(Cell(2, 0)));      // row 2 already has the free centre: it is the nearest line
            Assert.IsTrue(s.Card.IsMarked(Cell(2, 1)));
            Assert.AreEqual(100, s.Score);                    // 2 x 50 flat points
            Assert.AreEqual(2, log.All.OfType<CellMarked>().Count(e => e.IsFreeDaub));
        }

        [Test]
        public void FreeDaub_CompletingALine_PaysTheLineBonus()
        {
            var log = new EventLog();
            var s = Cards.Session(log, 75);
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.FreeDaub, magnitude = 4, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();

            c.TryUse(PowerUpId.FreeDaub);                     // row 2 needs exactly 4 cells (free centre)
            Assert.AreEqual(4 * 50 + 250, s.Score);
            Assert.AreEqual(1, log.Count<PatternCompleted>());
        }

        [Test]
        public void FreeDaub_IsMultipliedByTheScoreMultiplier()
        {
            var log = new EventLog();
            var s = Cards.Session(log, 75);
            s.Start();
            s.ActivateMultiplier(4, 10f);
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.FreeDaub, magnitude = 1, cooldownSeconds = 0f, usesPerGame = 0 });

            c.TryUse(PowerUpId.FreeDaub);
            Assert.AreEqual(200, s.Score);
        }

        [Test]
        public void ExtraTime_AddsSecondsToTheRoundClock()
        {
            var log = new EventLog();
            var s = Cards.TimedSession(log, 10f, Num(0, 0), Num(0, 1), Num(0, 2), Num(0, 3));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.ExtraTime, durationSeconds = 15f, cooldownSeconds = 0f, usesPerGame = 0 });
            s.Start();
            s.Tick(8f);
            Assert.AreEqual(2f, s.RemainingSeconds, 0.001f);

            Assert.IsTrue(c.TryUse(PowerUpId.ExtraTime));
            Assert.AreEqual(17f, s.RemainingSeconds, 0.001f);
            Assert.AreEqual(15f, log.Last<TimeAdded>().Seconds, 0.001f);

            s.Tick(10f);
            Assert.AreEqual(SessionState.Running, s.State);   // would have ended at 10s without the bonus
            s.Tick(7f);
            Assert.AreEqual(SessionState.Finished, s.State);
            Assert.IsTrue(log.Last<GameFinished>().TimeUp);
        }

        [Test]
        public void ExtraTime_NotAvailable_WithoutARoundClock()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0));
            var c = Controller(s, log, new PowerUpSettings { id = PowerUpId.ExtraTime, durationSeconds = 15f });
            s.Start();

            Assert.IsFalse(c.StatusAt(0).Ready);
        }

        [Test]
        public void Loadout_LimitsTheEquippedPowerUps_AndKeepsTheConfiguredOrder()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.powerUps = PowerUpSettings.Defaults();
            config.maxEquipped = 3;
            config.loadout = new[] { PowerUpId.ExtraTime, PowerUpId.Shield, PowerUpId.GoldenBall, PowerUpId.Freeze };
            var factory = new PowerUpFactory(config, new EventBus());

            var ids = factory.EquippedSettings().Select(p => p.id).ToArray();
            CollectionAssert.AreEqual(new[] { PowerUpId.ExtraTime, PowerUpId.Shield, PowerUpId.GoldenBall }, ids);
        }

        [Test]
        public void EmptyLoadout_FallsBackToTheFirstEntriesOfTheList()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.powerUps = PowerUpSettings.Defaults();
            config.maxEquipped = 2;
            config.loadout = new PowerUpId[0];
            var factory = new PowerUpFactory(config, new EventBus());

            var ids = factory.EquippedSettings().Select(p => p.id).ToArray();
            CollectionAssert.AreEqual(new[] { PowerUpId.AutoMark, PowerUpId.Multiplier }, ids);
        }

        [Test]
        public void CustomPowerUp_CanBeRegistered_WithoutTouchingTheCore()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0));
            var catalog = PowerUpCatalog.CreateDefault().Register(PowerUpId.Compass, _ => new AutoMarkPowerUp());
            var c = new PowerUpController(s, log, new[] { new PowerUpSettings { id = PowerUpId.Compass } }, catalog);
            s.Start();

            Assert.IsTrue(c.TryUse(PowerUpId.Compass));
            Assert.IsTrue(s.Card.IsMarked(Cell(0, 0)));
        }
    }
}
