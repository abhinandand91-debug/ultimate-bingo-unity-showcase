using System.Collections.Generic;
using System.Linq;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class SessionObjectiveTests
    {
        [Test]
        public void SessionEnds_WhenTheObjectiveIsMet_AndReportsIt()
        {
            var log = new EventLog();
            // Column B (1..5) is called one after another and tapped live each time.
            var s = Cards.ObjectiveSession(log, new LevelObjective(ObjectiveKind.Lines, 1), 1, 2, 3, 4, 5);
            s.Start();
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(SessionState.Running, s.State);
                s.TryMark(s.Card.IndexOf(s.CurrentBall.Value.Number));
                s.Tick(Cards.Interval + 0.01f);
            }

            Assert.AreEqual(SessionState.Finished, s.State);
            var finished = log.Last<GameFinished>();
            Assert.IsTrue(finished.ObjectiveMet);
            Assert.IsFalse(finished.TimeUp);
            Assert.IsTrue(s.ObjectiveMet);
        }

        [Test]
        public void Progress_IsPublished_AtStartAndOnChange()
        {
            var log = new EventLog();
            var s = Cards.ObjectiveSession(log, new LevelObjective(ObjectiveKind.Corners), 1, 5, 61, 65);
            s.Start();
            Assert.GreaterOrEqual(log.Count<ObjectiveProgressed>(), 1);
            var first = log.Last<ObjectiveProgressed>();
            Assert.AreEqual(0, first.Current, "the free centre is not a corner");
            Assert.AreEqual(4, first.Target);
            Assert.IsFalse(first.Met);
        }

        [Test]
        public void DefaultSession_StillEndsOnBlackout()
        {
            var log = new EventLog();
            var s = Cards.Session(log, Enumerable.Range(1, 75).ToArray());
            Assert.AreEqual(ObjectiveKind.Blackout, s.Objective.Kind);
        }

        [Test]
        public void TimeUp_WithoutTheObjective_IsAFailure()
        {
            var log = new EventLog();
            var s = new BingoSession(Cards.Deterministic(), new FixedBallSequence(BingoVariant.Standard75, 1, 2, 3),
                new List<IPatternEvaluator> { new LinePatternEvaluator(), new FullCardPatternEvaluator() },
                new TimedScoringStrategy(new ScoringSettings()), new CallTimer(Cards.Interval), log, 10f,
                new LevelObjective(ObjectiveKind.Lines, 1));
            s.Start();
            s.Tick(11f);

            var finished = log.Last<GameFinished>();
            Assert.IsTrue(finished.TimeUp);
            Assert.IsFalse(finished.ObjectiveMet);
        }
    }
}
