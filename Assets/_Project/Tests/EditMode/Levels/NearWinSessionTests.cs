using System.Collections.Generic;
using System.Linq;
using Bingo.App.Presenters;
using Bingo.App.Views;
using Bingo.Core;
using Bingo.Core.Events;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class NearWinSessionTests
    {
        sealed class SpyBoard : IBoardView
        {
            public event System.Action<int> CellClicked { add { } remove { } }
            public IReadOnlyList<int> Near = new int[0];
            public void Build(int rows, int columns, string columnLetters) { }
            public void SetNumber(int index, string text) { }
            public void SetState(int index, CellVisualState state) { }
            public void PlayWrongFeedback(int index) { }
            public void HighlightCells(IReadOnlyList<int> indices) { }
            public void SetInteractable(bool interactable) { }
            public void ShowHint(IReadOnlyList<int> indices, float seconds) { }
            public void PlayShieldFeedback(int index) { }
            public void SetNearWinCells(IReadOnlyList<int> indices) => Near = indices.ToArray();
        }

        sealed class SpyCaller : ICallerView
        {
            public bool Hot;
            public void PushBall(BingoBall ball, bool golden) { }
            public void ShowNextPreview(BingoBall ball, bool golden) { }
            public void SetFrozen(bool frozen) { }
            public void SetLiveBallHot(bool hot) => Hot = hot;
            public void SetTimer(float normalized) { }
            public void Clear() { }
        }

        static BingoSession Session(EventBus bus, LevelObjective objective, params int[] calls) =>
            new BingoSession(Cards.Deterministic(), new FixedBallSequence(BingoVariant.Standard75, calls),
                new List<IPatternEvaluator> { new LinePatternEvaluator(), new FullCardPatternEvaluator() },
                new TimedScoringStrategy(new ScoringSettings()), new CallTimer(Cards.Interval), bus, 0f, objective);

        static void MarkLiveAndAdvance(BingoSession s)
        {
            s.TryMark(s.Card.IndexOf(s.CurrentBall.Value.Number));
            s.Tick(Cards.Interval + 0.01f);
        }

        [Test]
        public void TheBoardPulsesTheWaitingCell_AndTheLiveBallGlowsWhenItIsThatNumber()
        {
            var bus = new EventBus();
            var session = Session(bus, new LevelObjective(ObjectiveKind.Lines, 2), 1, 2, 3, 4, 5, 70);
            var board = new SpyBoard();
            var caller = new SpyCaller();
            using (new BoardPresenter(session, board, bus))
            using (new CallerPresenter(session, caller, bus))
            {
                session.Start();
                for (int i = 0; i < 4; i++) MarkLiveAndAdvance(session);   // 1..4 marked, the 5 is now live

                Assert.AreEqual(5, session.CurrentBall.Value.Number);
                CollectionAssert.AreEquivalent(new[] { session.Card.IndexOf(5) }, board.Near);
                Assert.IsTrue(caller.Hot, "the 5 completes the column, so its ball must glow");

                session.TryMark(session.Card.IndexOf(5));                    // line complete
                Assert.IsEmpty(board.Near);
                Assert.IsFalse(caller.Hot);
            }
        }

        [Test]
        public void ABallThatIsNotTheWaitingNumber_DoesNotGlow()
        {
            var bus = new EventBus();
            var session = Session(bus, new LevelObjective(ObjectiveKind.Lines, 2), 1, 2, 3, 4, 70);
            var caller = new SpyCaller();
            using (new BoardPresenter(session, new SpyBoard(), bus))
            using (new CallerPresenter(session, caller, bus))
            {
                session.Start();
                for (int i = 0; i < 4; i++) MarkLiveAndAdvance(session);

                Assert.AreEqual(70, session.CurrentBall.Value.Number);
                Assert.IsFalse(caller.Hot);
            }
        }

        [Test]
        public void TheEventIsOnlyPublishedWhenTheSetChanges()
        {
            var log = new EventLog();
            var s = Cards.ObjectiveSession(log, new LevelObjective(ObjectiveKind.Lines, 2), 1, 2, 3, 4, 5);
            s.Start();
            int before = log.Count<NearWinChanged>();
            for (int i = 0; i < 3; i++) MarkLiveAndAdvance(s);
            Assert.AreEqual(before, log.Count<NearWinChanged>(), "three marks in a line are not near yet");
            MarkLiveAndAdvance(s);
            Assert.AreEqual(before + 1, log.Count<NearWinChanged>());
        }
    }
}
