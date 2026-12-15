using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>The lines of a card: every row, every column and (for square cards) both diagonals.</summary>
    public static class LineGeometry
    {
        public readonly struct Line
        {
            public string Id { get; }
            public int[] Cells { get; }
            public Line(string id, int[] cells) { Id = id; Cells = cells; }
        }

        public static List<Line> Lines(BingoVariant v)
        {
            var lines = new List<Line>();

            for (int r = 0; r < v.Rows; r++)
            {
                var cells = new int[v.Columns];
                for (int c = 0; c < v.Columns; c++) cells[c] = v.IndexOf(r, c);
                lines.Add(new Line($"row-{r}", cells));
            }

            for (int c = 0; c < v.Columns; c++)
            {
                var cells = new int[v.Rows];
                for (int r = 0; r < v.Rows; r++) cells[r] = v.IndexOf(r, c);
                lines.Add(new Line($"col-{c}", cells));
            }

            if (v.Rows == v.Columns)
            {
                var main = new int[v.Rows];
                var anti = new int[v.Rows];
                for (int i = 0; i < v.Rows; i++)
                {
                    main[i] = v.IndexOf(i, i);
                    anti[i] = v.IndexOf(i, v.Columns - 1 - i);
                }
                lines.Add(new Line("diag-main", main));
                lines.Add(new Line("diag-anti", anti));
            }
            return lines;
        }
    }
}
