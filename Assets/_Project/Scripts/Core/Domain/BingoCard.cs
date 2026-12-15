using System;

namespace Bingo.Core
{
    /// <summary>A player's card. Cell index = row * Columns + column. A value of 0 is the free cell.</summary>
    public sealed class BingoCard
    {
        public const int FreeNumber = 0;

        readonly int[] _numbers;
        readonly bool[] _marked;

        public BingoVariant Variant { get; }
        public int Size => _numbers.Length;
        public int MarkedCount { get; private set; }
        public bool IsComplete => MarkedCount == Size;

        public BingoCard(BingoVariant variant, int[] numbers)
        {
            if (variant == null) throw new ArgumentNullException(nameof(variant));
            if (numbers == null || numbers.Length != variant.CellCount)
                throw new ArgumentException("Card must contain exactly one number per cell.", nameof(numbers));

            Variant = variant;
            _numbers = (int[])numbers.Clone();
            _marked = new bool[_numbers.Length];

            for (int i = 0; i < _numbers.Length; i++)
            {
                if (_numbers[i] != FreeNumber) continue;
                _marked[i] = true;
                MarkedCount++;
            }
        }

        public int NumberAt(int index) => _numbers[index];
        public bool IsFree(int index) => _numbers[index] == FreeNumber;
        public bool IsMarked(int index) => _marked[index];

        /// <returns>The cell holding <paramref name="number"/>, or -1.</returns>
        public int IndexOf(int number)
        {
            if (number == FreeNumber) return -1;
            for (int i = 0; i < _numbers.Length; i++)
                if (_numbers[i] == number) return i;
            return -1;
        }

        /// <returns>True when the cell was newly marked.</returns>
        public bool Mark(int index)
        {
            if (_marked[index]) return false;
            _marked[index] = true;
            MarkedCount++;
            return true;
        }
    }
}
