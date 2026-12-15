using System.Collections.Generic;
using System.Linq;
using Bingo.Core;
using NUnit.Framework;

namespace Bingo.Tests
{
    public class CardGenerationTests
    {
        [Test]
        public void GeneratedCards_RespectColumnRanges_AreUnique_AndHaveFreeCentre()
        {
            var v = BingoVariant.Standard75;
            var generator = new StandardCardGenerator(new DefaultRandom(7));

            for (int run = 0; run < 100; run++)
            {
                var card = generator.Generate(v);
                var seen = new HashSet<int>();

                Assert.IsTrue(card.IsFree(v.FreeCellIndex));
                Assert.IsTrue(card.IsMarked(v.FreeCellIndex));
                Assert.AreEqual(1, card.MarkedCount);

                for (int i = 0; i < card.Size; i++)
                {
                    if (card.IsFree(i)) continue;
                    int n = card.NumberAt(i);
                    Assert.AreEqual(i % v.Columns, v.ColumnOf(n), $"{n} is in the wrong column");
                    Assert.IsTrue(seen.Add(n), $"duplicate {n}");
                }
            }
        }

        [Test]
        public void ShuffledSequence_DrawsEveryBallExactlyOnce()
        {
            var seq = new ShuffledBallSequence(BingoVariant.Standard75, new DefaultRandom(3));
            var seen = new HashSet<int>();

            while (seq.TryNext(out var ball)) Assert.IsTrue(seen.Add(ball.Number));

            Assert.AreEqual(75, seen.Count);
            Assert.AreEqual(0, seq.Remaining);
        }
    }
}
