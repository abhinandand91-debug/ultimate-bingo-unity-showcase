using System.Collections.Generic;
using System.Linq;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class SessionTests
    {
        static int Cell(int row, int col) => BingoVariant.Standard75.IndexOf(row, col);
        static int Num(int row, int col) => col * 15 + row + 1;

        [Test]
        public void Start_CallsFirstBall_AndPublishesIt()
        {
            var log = new EventLog();
            var s = Cards.Session(log, 1, 2);
            s.Start();

            Assert.AreEqual(SessionState.Running, s.State);
            Assert.AreEqual(1, s.CurrentBall.Value.Number);
            Assert.AreEqual(1, log.Count<BallCalled>());
        }

        [Test]
        public void LiveMark_AtFullTime_ScoresMaxPoints()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), 2);
            s.Start();

            Assert.AreEqual(MarkOutcome.Live, s.TryMark(Cell(0, 0)));
            Assert.AreEqual(100, s.Score);
            Assert.AreEqual(1, s.Streak);
        }

        [Test]
        public void WrongMark_PenalisesButNeverBelowZero_AndResetsStreak()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), 2);
            s.Start();

            Assert.AreEqual(MarkOutcome.Wrong, s.TryMark(Cell(1, 1)));
            Assert.AreEqual(0, s.Score);

            s.TryMark(Cell(0, 0));
            Assert.AreEqual(MarkOutcome.Wrong, s.TryMark(Cell(1, 1)));
            Assert.AreEqual(75, s.Score);
            Assert.AreEqual(0, s.Streak);
        }

        [Test]
        public void MarkingAnEarlierBall_IsLate_AndResetsStreak()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1));
            s.Start();
            s.Tick(Cards.Interval); // first ball expires (missed), second becomes live

            Assert.AreEqual(1, log.Count<BallMissed>());
            Assert.AreEqual(MarkOutcome.Late, s.TryMark(Cell(0, 0)));
            Assert.AreEqual(10, s.Score);
            Assert.AreEqual(0, s.Streak);
        }

        [Test]
        public void Tick_AccumulatesElapsedTime_OnlyWhileRunning()
        {
            var log = new EventLog();
            var s = Cards.Session(log, 1, 2);
            s.Tick(1f);
            Assert.AreEqual(0f, s.ElapsedSeconds);

            s.Start();
            s.Tick(1.5f);
            s.Tick(0.5f);
            Assert.AreEqual(2f, s.ElapsedSeconds, 0.001f);
        }

        [Test]
        public void AlreadyMarkedCell_IsIgnored()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0));
            s.Start();
            s.TryMark(Cell(0, 0));

            Assert.AreEqual(MarkOutcome.Ignored, s.TryMark(Cell(0, 0)));
            Assert.AreEqual(MarkOutcome.Ignored, s.TryMark(BingoVariant.Standard75.FreeCellIndex));
        }

        [Test]
        public void CompletingARow_AwardsLineBonus_Once()
        {
            var log = new EventLog();
            var calls = new[] { Num(0, 0), Num(0, 1), Num(0, 2), Num(0, 3), Num(0, 4), Num(1, 0) };
            var s = Cards.Session(log, calls);
            s.Start();

            for (int c = 0; c < 5; c++)
            {
                s.TryMark(Cell(0, c));
                s.Tick(Cards.Interval);
            }

            // 5 live taps @100, streak bonus 10+20+30 on taps 3..5, + 250 line.
            Assert.AreEqual(500 + 60 + 250, s.Score);
            Assert.AreEqual(1, log.Count<PatternCompleted>());
            Assert.AreEqual(1, s.PatternsCompleted);
        }

        [Test]
        public void MissedBall_ResetsStreak()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Num(0, 0), Num(0, 1), Num(0, 2));
            s.Start();
            s.TryMark(Cell(0, 0));
            s.Tick(Cards.Interval);
            Assert.AreEqual(1, s.Streak);

            s.Tick(Cards.Interval); // second ball never marked
            Assert.AreEqual(0, s.Streak);
        }

        [Test]
        public void ExhaustedSequence_FinishesGame()
        {
            var log = new EventLog();
            var s = Cards.Session(log, 1);
            s.Start();
            s.Tick(Cards.Interval);

            Assert.AreEqual(SessionState.Finished, s.State);
            Assert.IsFalse(log.Last<GameFinished>().Blackout);
        }

        [Test]
        public void FullCard_EndsGameAsBlackout()
        {
            var v = BingoVariant.Standard75;
            var calls = new List<int>();
            var cells = new List<int>();
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < 5; c++)
                {
                    if (r == 2 && c == 2) continue;
                    calls.Add(Num(r, c));
                    cells.Add(Cell(r, c));
                }

            var log = new EventLog();
            var s = Cards.Session(log, calls.ToArray());
            s.Start();

            for (int i = 0; i < cells.Count; i++)
            {
                s.TryMark(cells[i]);
                if (i < cells.Count - 1) s.Tick(Cards.Interval);
            }

            Assert.AreEqual(SessionState.Finished, s.State);
            Assert.IsTrue(log.Last<GameFinished>().Blackout);
            Assert.AreEqual(MarkOutcome.Ignored, s.TryMark(0));
        }
    }
}
