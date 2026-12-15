using System;

namespace Bingo.Core
{
    /// <summary>
    /// Describes the shape of a bingo game (grid size, number ranges, letters).
    /// Everything else in Core is written against this, so other variants
    /// (e.g. a 3x9 / 90-ball style) only need a new instance.
    /// </summary>
    public sealed class BingoVariant
    {
        public static readonly BingoVariant Standard75 = new BingoVariant(5, 5, 15, "BINGO", freeCellIndex: 12);

        public int Rows { get; }
        public int Columns { get; }
        public int NumbersPerColumn { get; }
        public string Letters { get; }
        /// <summary>Index of the pre-marked free cell, or -1 for none.</summary>
        public int FreeCellIndex { get; }

        public int CellCount => Rows * Columns;
        public int MaxNumber => Columns * NumbersPerColumn;

        public BingoVariant(int rows, int columns, int numbersPerColumn, string letters, int freeCellIndex)
        {
            if (rows <= 0 || columns <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
            if (numbersPerColumn < rows) throw new ArgumentException("A column needs at least `rows` distinct numbers.");
            if (letters == null || letters.Length != columns) throw new ArgumentException("One letter per column is required.");
            if (freeCellIndex >= rows * columns) throw new ArgumentOutOfRangeException(nameof(freeCellIndex));

            Rows = rows;
            Columns = columns;
            NumbersPerColumn = numbersPerColumn;
            Letters = letters;
            FreeCellIndex = freeCellIndex;
        }

        public int ColumnOf(int number) => (number - 1) / NumbersPerColumn;

        public BingoBall CreateBall(int number)
        {
            if (number < 1 || number > MaxNumber) throw new ArgumentOutOfRangeException(nameof(number));
            int column = ColumnOf(number);
            return new BingoBall(number, column, Letters[column]);
        }

        public int IndexOf(int row, int column) => row * Columns + column;
    }
}
