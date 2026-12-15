using System.Linq;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class ObjectiveEvaluatorTests
    {
        static BingoCard Card(params int[] marked)
        {
            var card = Cards.Deterministic();
            foreach (int n in marked) card.Mark(card.IndexOf(n));
            return card;
        }

        static (int current, int target) Progress(LevelObjective o, BingoCard card, int score = 0)
        {
            ObjectiveEvaluator.Progress(o, card, score, out int c, out int t);
            return (c, t);
        }

        [Test]
        public void Lines_CountsCompletedRowsColumnsAndDiagonals()
        {
            var o = new LevelObjective(ObjectiveKind.Lines, 2);
            Assert.AreEqual((0, 2), Progress(o, Card()));
            // Column B is 1..5; row 0 is 1,16,31,46,61: marking them completes one line each (1 is shared).
            Assert.AreEqual((1, 2), Progress(o, Card(1, 2, 3, 4, 5)));
            Assert.AreEqual((2, 2), Progress(o, Card(1, 2, 3, 4, 5, 16, 31, 46, 61)));
            Assert.IsTrue(ObjectiveEvaluator.IsMet(o, Card(1, 2, 3, 4, 5, 16, 31, 46, 61), 0));
        }

        [Test]
        public void FreeCell_CountsAsMarked_ForLinesThroughTheCentre()
        {
            // Middle row: 3, 18, FREE, 48, 63.
            Assert.AreEqual((1, 1), Progress(new LevelObjective(ObjectiveKind.Lines, 1), Card(3, 18, 48, 63)));
        }

        [Test]
        public void Corners_NeedAllFour()
        {
            var o = new LevelObjective(ObjectiveKind.Corners);
            Assert.AreEqual((3, 4), Progress(o, Card(1, 5, 61)));
            Assert.IsTrue(ObjectiveEvaluator.IsMet(o, Card(1, 5, 61, 65), 0));
        }

        [Test]
        public void XShape_NeedsBothDiagonals()
        {
            var o = new LevelObjective(ObjectiveKind.XShape);
            var empty = Progress(o, Card());
            Assert.AreEqual((1, 9), empty);
            // Main diagonal 1,17,FREE,49,65; anti diagonal 61,47,FREE,19,5.
            Assert.IsTrue(ObjectiveEvaluator.IsMet(o, Card(1, 17, 49, 65, 61, 47, 19, 5), 0));
        }

        [Test]
        public void Score_UsesThePointsNotTheCard()
        {
            var o = new LevelObjective(ObjectiveKind.Score, 500);
            Assert.AreEqual((499, 500), Progress(o, Card(), 499));
            Assert.IsTrue(ObjectiveEvaluator.IsMet(o, Card(), 800));
            Assert.AreEqual((500, 500), Progress(o, Card(), 800), "progress is capped at the target");
        }

        [Test]
        public void TargetCells_ForCornersAndX()
        {
            var v = BingoVariant.Standard75;
            CollectionAssert.AreEquivalent(new[] { 0, 4, 20, 24 }, ObjectiveEvaluator.TargetCells(new LevelObjective(ObjectiveKind.Corners), v).ToArray());
            Assert.AreEqual(9, ObjectiveEvaluator.TargetCells(new LevelObjective(ObjectiveKind.XShape), v).Count);
            Assert.AreEqual(0, ObjectiveEvaluator.TargetCells(new LevelObjective(ObjectiveKind.Lines, 1), v).Count);
        }
    }
}
