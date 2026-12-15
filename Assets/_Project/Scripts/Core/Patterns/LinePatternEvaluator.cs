using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>Rows, columns and (for square cards) both diagonals.</summary>
    public sealed class LinePatternEvaluator : IPatternEvaluator
    {
        public IEnumerable<PatternMatch> FindMatches(BingoCard card)
        {
            foreach (var line in LineGeometry.Lines(card.Variant))
                if (AllMarked(card, line.Cells))
                    yield return new PatternMatch(line.Id, PatternKind.Line, line.Cells, false);
        }

        static bool AllMarked(BingoCard card, int[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
                if (!card.IsMarked(cells[i])) return false;
            return true;
        }
    }
}
