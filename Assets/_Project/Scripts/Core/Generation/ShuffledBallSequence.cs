using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>Every ball exactly once, in random order (Fisher-Yates). Optionally some numbers are forced to come first, in order.</summary>
    public sealed class ShuffledBallSequence : IBallSequence
    {
        BingoVariant _variant;
        int[] _order;
        int _next;

        public int Total => _order.Length;
        public int Remaining => _order.Length - _next;

        /// <param name="firstNumbers">Called first, in this order (e.g. the numbers on the card, for testing); the rest stay shuffled.</param>
        /// <param name="favoured">Numbers (e.g. those on the card) that should tend to come earlier.</param>
        /// <param name="bias">0 = plain shuffle; 1 = every favoured number before any other. Between: each call is a favoured number with that chance.</param>
        public ShuffledBallSequence(BingoVariant variant, IRandom random, IReadOnlyList<int> firstNumbers = null,
            IReadOnlyList<int> favoured = null, float bias = 0f)
        {
            Build(variant, random, firstNumbers, favoured, bias);
        }

        void Build(BingoVariant variant, IRandom random, IReadOnlyList<int> firstNumbers, IReadOnlyList<int> favoured, float bias)
        {
            _variant = variant;
            _order = new int[variant.MaxNumber];
            for (int i = 0; i < _order.Length; i++) _order[i] = i + 1;

            for (int i = _order.Length - 1; i > 0; i--)
            {
                int j = random.Next(0, i + 1);
                (_order[i], _order[j]) = (_order[j], _order[i]);
            }

            int slot = 0;
            if (firstNumbers != null)
            foreach (int number in firstNumbers)
            {
                for (int i = slot; i < _order.Length; i++)
                {
                    if (_order[i] != number) continue;
                    (_order[i], _order[slot]) = (_order[slot], _order[i]);
                    slot++;
                    break;
                }
            }

            if (favoured == null || favoured.Count == 0 || bias <= 0f) return;

            // Re-merge the not-yet-fixed tail so favoured numbers surface earlier, keeping each group's shuffled order.
            var favouredSet = new HashSet<int>(favoured);
            var fav = new List<int>();
            var other = new List<int>();
            for (int i = slot; i < _order.Length; i++) (favouredSet.Contains(_order[i]) ? fav : other).Add(_order[i]);

            int f = 0, o = 0, write = slot;
            int threshold = (int)(System.Math.Min(1f, bias) * 1000f);
            while (f < fav.Count || o < other.Count)
            {
                bool takeFav = f < fav.Count && (o >= other.Count || random.Next(0, 1000) < threshold);
                _order[write++] = takeFav ? fav[f++] : other[o++];
            }
        }

        public bool TryPrioritize(int number)
        {
            for (int i = _next; i < _order.Length; i++)
            {
                if (_order[i] != number) continue;
                (_order[i], _order[_next]) = (_order[_next], _order[i]);
                return true;
            }
            return false;
        }

        public bool TryPeek(out BingoBall ball)
        {
            if (_next >= _order.Length)
            {
                ball = default;
                return false;
            }
            ball = _variant.CreateBall(_order[_next]);
            return true;
        }

        public bool TryNext(out BingoBall ball)
        {
            if (_next >= _order.Length)
            {
                ball = default;
                return false;
            }
            ball = _variant.CreateBall(_order[_next++]);
            return true;
        }
    }
}
