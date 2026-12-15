using Bingo.Core;

namespace Bingo.Tests
{
    /// <summary>Plays back a fixed list of numbers so session tests are fully deterministic.</summary>
    public sealed class FixedBallSequence : IBallSequence
    {
        readonly BingoVariant _variant;
        readonly int[] _numbers;
        int _next;

        public FixedBallSequence(BingoVariant variant, params int[] numbers)
        {
            _variant = variant;
            _numbers = numbers;
        }

        public int Total => _numbers.Length;
        public int Remaining => _numbers.Length - _next;

        public bool TryPrioritize(int number)
        {
            for (int i = _next; i < _numbers.Length; i++)
            {
                if (_numbers[i] != number) continue;
                (_numbers[i], _numbers[_next]) = (_numbers[_next], _numbers[i]);
                return true;
            }
            return false;
        }

        public bool TryPeek(out BingoBall ball)
        {
            if (_next >= _numbers.Length) { ball = default; return false; }
            ball = _variant.CreateBall(_numbers[_next]);
            return true;
        }

        public bool TryNext(out BingoBall ball)
        {
            if (_next >= _numbers.Length) { ball = default; return false; }
            ball = _variant.CreateBall(_numbers[_next++]);
            return true;
        }
    }
}
