using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>Pure rules for measuring an objective against a card. No Unity, no UI.</summary>
    public static class ObjectiveEvaluator
    {
        public static void Progress(LevelObjective objective, BingoCard card, int score, out int current, out int target)
        {
            var v = card.Variant;
            switch (objective.Kind)
            {
                case ObjectiveKind.Lines:
                    target = objective.Target > 0 ? objective.Target : 1;
                    current = CompletedLines(card);
                    break;
                case ObjectiveKind.Corners:
                    Count(card, Corners(v), out current, out target);
                    break;
                case ObjectiveKind.XShape:
                    Count(card, XCells(v), out current, out target);
                    break;
                case ObjectiveKind.Score:
                    target = objective.Target > 0 ? objective.Target : 1;
                    current = score;
                    break;
                default:
                    target = card.Size;
                    current = card.MarkedCount;
                    break;
            }
            if (current > target) current = target;
        }

        public static bool IsMet(LevelObjective objective, BingoCard card, int score)
        {
            Progress(objective, card, score, out int current, out int target);
            return current >= target;
        }

        /// <summary>The cells a Corners / X objective is about (empty for the others).</summary>
        public static IReadOnlyList<int> TargetCells(LevelObjective objective, BingoVariant v)
        {
            switch (objective.Kind)
            {
                case ObjectiveKind.Corners: return Corners(v);
                case ObjectiveKind.XShape: return XCells(v);
                default: return new int[0];
            }
        }

        /// <summary>
        /// Cells that would finish something right now: the last open cell of any line (for line and score goals),
        /// or the last open cell of a corners / X / blackout goal. The free cell never counts.
        /// </summary>
        public static List<int> NearCompleteCells(LevelObjective objective, BingoCard card)
        {
            var result = new List<int>();
            switch (objective.Kind)
            {
                case ObjectiveKind.Corners:
                case ObjectiveKind.XShape:
                    AddIfOneOpen(card, TargetCells(objective, card.Variant), result);
                    break;
                case ObjectiveKind.Blackout:
                    var all = new List<int>(card.Size);
                    for (int i = 0; i < card.Size; i++) all.Add(i);
                    AddIfOneOpen(card, all, result);
                    break;
                default:
                    foreach (var line in LineGeometry.Lines(card.Variant)) AddIfOneOpen(card, line.Cells, result);
                    break;
            }
            return result;
        }

        static void AddIfOneOpen(BingoCard card, IReadOnlyList<int> cells, List<int> result)
        {
            int open = -1, count = 0;
            foreach (int cell in cells)
            {
                if (card.IsMarked(cell)) continue;
                open = cell;
                count++;
                if (count > 1) return;
            }
            if (count == 1 && !result.Contains(open)) result.Add(open);
        }

        static int CompletedLines(BingoCard card)
        {
            int done = 0;
            foreach (var line in LineGeometry.Lines(card.Variant))
            {
                bool all = true;
                foreach (int cell in line.Cells)
                    if (!card.IsMarked(cell)) { all = false; break; }
                if (all) done++;
            }
            return done;
        }

        static void Count(BingoCard card, IReadOnlyList<int> cells, out int current, out int target)
        {
            target = cells.Count;
            current = 0;
            foreach (int cell in cells) if (card.IsMarked(cell)) current++;
        }

        static int[] Corners(BingoVariant v) => new[]
        {
            v.IndexOf(0, 0), v.IndexOf(0, v.Columns - 1), v.IndexOf(v.Rows - 1, 0), v.IndexOf(v.Rows - 1, v.Columns - 1)
        };

        static List<int> XCells(BingoVariant v)
        {
            var cells = new List<int>();
            for (int i = 0; i < v.Rows; i++)
            {
                int main = v.IndexOf(i, i), anti = v.IndexOf(i, v.Columns - 1 - i);
                if (!cells.Contains(main)) cells.Add(main);
                if (!cells.Contains(anti)) cells.Add(anti);
            }
            return cells;
        }
    }
}
