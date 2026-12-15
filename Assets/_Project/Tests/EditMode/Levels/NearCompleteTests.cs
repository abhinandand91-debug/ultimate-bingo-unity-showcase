using System.Collections.Generic;
using Bingo.Core;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class NearCompleteTests
    {
        static BingoCard Card(params int[] marked)
        {
            var card = Cards.Deterministic();
            foreach (int n in marked) card.Mark(card.IndexOf(n));
            return card;
        }

        static List<int> Near(LevelObjective o, BingoCard card) => ObjectiveEvaluator.NearCompleteCells(o, card);

        [Test]
        public void Lines_TheLastOpenCellOfAnyLine()
        {
            var card = Card(1, 2, 3, 4);                 // column B needs the 5
            CollectionAssert.AreEquivalent(new[] { card.IndexOf(5) }, Near(new LevelObjective(ObjectiveKind.Lines, 1), card));
        }

        [Test]
        public void Lines_TheFreeCellCountsAsMarked()
        {
            var card = Card(3, 18, 48);                  // middle row: 3, 18, FREE, 48, 63
            CollectionAssert.AreEquivalent(new[] { card.IndexOf(63) }, Near(new LevelObjective(ObjectiveKind.Lines, 1), card));
        }

        [Test]
        public void Lines_TwoOpenCellsIsNotNearYet()
        {
            Assert.IsEmpty(Near(new LevelObjective(ObjectiveKind.Lines, 1), Card(1, 2, 3)));
        }

        [Test]
        public void Lines_SeveralLinesCanWaitOnDifferentCells()
        {
            // Column B missing 5 and row 0 (1,16,31,46,61) missing 61.
            var card = Card(1, 2, 3, 4, 16, 31, 46);
            CollectionAssert.AreEquivalent(new[] { card.IndexOf(5), card.IndexOf(61) }, Near(new LevelObjective(ObjectiveKind.Lines, 2), card));
        }

        [Test]
        public void Corners_OnlyWhenThreeOfFourAreMarked()
        {
            var o = new LevelObjective(ObjectiveKind.Corners);
            Assert.IsEmpty(Near(o, Card(1, 5)));
            var card = Card(1, 5, 61);
            CollectionAssert.AreEquivalent(new[] { card.IndexOf(65) }, Near(o, card));
        }

        [Test]
        public void XShape_TheLastOpenCellOfTheX()
        {
            var card = Card(1, 17, 49, 65, 61, 47, 19);   // missing the 5
            CollectionAssert.AreEquivalent(new[] { card.IndexOf(5) }, Near(new LevelObjective(ObjectiveKind.XShape), card));
        }

        [Test]
        public void Blackout_TheLastOpenCellOnTheCard()
        {
            var card = Cards.Deterministic();
            int last = -1;
            for (int i = 0; i < card.Size; i++)
            {
                if (card.IsFree(i)) continue;
                if (last < 0) { last = i; continue; }
                card.Mark(i);
            }
            CollectionAssert.AreEquivalent(new[] { last }, Near(LevelObjective.Blackout, card));
        }
    }
}
