using System;

namespace Bingo.Core
{
    /// <summary><see cref="IRandom"/> backed by System.Random (pass a seed for repeatable games).</summary>
    public sealed class DefaultRandom : IRandom
    {
        readonly Random _random;

        public DefaultRandom() { _random = new Random(); }
        public DefaultRandom(int seed) { _random = new Random(seed); }

        public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
    }
}
