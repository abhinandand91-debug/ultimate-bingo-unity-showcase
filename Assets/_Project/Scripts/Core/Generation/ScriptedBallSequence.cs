using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>
    /// Calls the given numbers first, in order (a scripted scenario such as the tutorial), then every other number
    /// once in ascending order. Like every sequence it never repeats a ball.
    /// </summary>
    public sealed class ScriptedBallSequence : IBallSequence
    {
        readonly BingoVariant _variant;
        readonly List<int> _order = new List<int>();
        int _next;

        public int Total => _order.Count;
        public int Remaining => _order.Count - _next;

        public ScriptedBallSequence(BingoVariant variant, IReadOnlyList<int> script)
        {
            _variant = variant;

            var used = new HashSet<int>();
            foreach (int number in script)
                if (number >= 1 && number <= variant.MaxNumber && used.Add(number)) _order.Add(number);

            for (int number = 1; number <= variant.MaxNumber; number++)
                if (used.Add(number)) _order.Add(number);
        }

        public bool TryPeek(out BingoBall ball)
        {
            if (_next >= _order.Count)
            {
                ball = default;
                return false;
            }
            ball = _variant.CreateBall(_order[_next]);
            return true;
        }

        public bool TryNext(out BingoBall ball)
        {
            if (!TryPeek(out ball)) return false;
            _next++;
            return true;
        }

        public bool TryPrioritize(int number)
        {
            // Move a not-yet-drawn number to the front of what is left.
            for (int i = _next; i < _order.Count; i++)
            {
                if (_order[i] != number) continue;
                (_order[i], _order[_next]) = (_order[_next], _order[i]);
                return true;
            }
            return false;
        }
    }
}
