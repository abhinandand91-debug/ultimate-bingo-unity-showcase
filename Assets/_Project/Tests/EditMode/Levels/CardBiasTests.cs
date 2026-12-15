using System.Collections.Generic;
using System.Linq;
using Bingo.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bingo.Tests
{
    public class CardBiasTests
    {
        [Test]
        public void FullBias_CallsEveryFavouredNumberFirst_AndEverythingOnce()
        {
            var favoured = new[] { 1, 2, 3, 4, 5, 70, 71 };
            var seq = new ShuffledBallSequence(BingoVariant.Standard75, new DefaultRandom(3), null, favoured, 1f);
            var order = new List<int>();
            while (seq.TryNext(out var ball)) order.Add(ball.Number);

            Assert.AreEqual(75, order.Count);
            Assert.AreEqual(75, order.Distinct().Count());
            CollectionAssert.AreEquivalent(favoured, order.Take(favoured.Length).ToArray());
        }

        [Test]
        public void ZeroBias_IsTheNormalShuffle()
        {
            var a = new ShuffledBallSequence(BingoVariant.Standard75, new DefaultRandom(8));
            var b = new ShuffledBallSequence(BingoVariant.Standard75, new DefaultRandom(8), null, new[] { 1, 2, 3 }, 0f);
            while (a.TryNext(out var x))
            {
                b.TryNext(out var y);
                Assert.AreEqual(x.Number, y.Number);
            }
        }

        [Test]
        public void PartialBias_PutsMoreFavouredNumbersEarly_OnAverage()
        {
            var favoured = Enumerable.Range(1, 24).ToArray();
            int plain = 0, biased = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                plain += FavouredInFirst(seed, favoured, 0f);
                biased += FavouredInFirst(seed, favoured, 0.6f);
            }
            Assert.Greater((double)biased, plain * 1.4);
        }

        static int FavouredInFirst(int seed, int[] favoured, float bias)
        {
            var seq = new ShuffledBallSequence(BingoVariant.Standard75, new DefaultRandom(seed), null, favoured, bias);
            int hits = 0;
            for (int i = 0; i < 20; i++)
            {
                seq.TryNext(out var ball);
                if (System.Array.IndexOf(favoured, ball.Number) >= 0) hits++;
            }
            return hits;
        }
    }
}
