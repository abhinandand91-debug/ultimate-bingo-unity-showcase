using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>Each column draws distinct numbers from its own range (B 1-15, I 16-30, ...).</summary>
    public sealed class StandardCardGenerator : ICardGenerator
    {
        readonly IRandom _random;

        public StandardCardGenerator(IRandom random) { _random = random; }

        public BingoCard Generate(BingoVariant variant)
        {
            var numbers = new int[variant.CellCount];
            var pool = new List<int>(variant.NumbersPerColumn);

            for (int c = 0; c < variant.Columns; c++)
            {
                pool.Clear();
                for (int n = 1; n <= variant.NumbersPerColumn; n++) pool.Add(c * variant.NumbersPerColumn + n);

                for (int r = 0; r < variant.Rows; r++)
                {
                    int pick = _random.Next(0, pool.Count);
                    numbers[variant.IndexOf(r, c)] = pool[pick];
                    pool.RemoveAt(pick);
                }
            }

            if (variant.FreeCellIndex >= 0) numbers[variant.FreeCellIndex] = BingoCard.FreeNumber;
            return new BingoCard(variant, numbers);
        }
    }
}
