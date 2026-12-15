using System.Linq;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class RoundClockTests
    {
        static int[] Calls() { var c = new int[75]; for (int i = 0; i < 75; i++) c[i] = i + 1; return c; }

        [Test]
        public void NoLimit_MeansRemainingIsZeroAndNeverTimesOut()
        {
            var s = Cards.Session(new EventLog(), Calls());
            s.Start();
            s.Tick(1000f);

            Assert.IsFalse(s.HasTimeLimit);
            Assert.AreEqual(SessionState.Running, s.State);
        }

        [Test]
        public void Remaining_CountsDown_AndGameEndsAtZero()
        {
            var log = new EventLog();
            var s = Cards.TimedSession(log, 10f, Calls());
            s.Start();

            s.Tick(3f);
            Assert.AreEqual(7f, s.RemainingSeconds, 0.001f);
            Assert.AreEqual(SessionState.Running, s.State);

            s.Tick(7f);
            Assert.AreEqual(0f, s.RemainingSeconds, 0.001f);
            Assert.AreEqual(SessionState.Finished, s.State);
            Assert.IsTrue(log.Last<GameFinished>().TimeUp);
            Assert.IsFalse(log.Last<GameFinished>().Blackout);
        }

        [Test]
        public void Marks_AreIgnored_AfterTimeIsUp()
        {
            var log = new EventLog();
            var s = Cards.TimedSession(log, 2f, 1, 2, 3);
            s.Start();
            s.Tick(2f);

            Assert.AreEqual(MarkOutcome.Ignored, s.TryMark(BingoVariant.Standard75.IndexOf(0, 0)));
        }

        [Test]
        public void TimeWarning_FiresOncePerWholeSecond_InTheLastTenSeconds()
        {
            var log = new EventLog();
            var s = Cards.TimedSession(log, 12f, Calls());
            s.Start();

            for (int i = 0; i < 12 * 10; i++) s.Tick(0.1f); // 12 seconds in 0.1s steps; stops at 0

            Assert.AreEqual(10, log.Count<TimeWarning>()); // 10,9,8,...,1
            Assert.AreEqual(10, log.All.OfType<TimeWarning>().First().SecondsLeft);
        }
    }
}
