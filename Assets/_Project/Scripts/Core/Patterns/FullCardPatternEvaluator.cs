using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>Blackout: every cell marked. Ends the game.</summary>
    public sealed class FullCardPatternEvaluator : IPatternEvaluator
    {
        public IEnumerable<PatternMatch> FindMatches(BingoCard card)
        {
            if (!card.IsComplete) yield break;

            var cells = new int[card.Size];
            for (int i = 0; i < cells.Length; i++) cells[i] = i;
            yield return new PatternMatch("full-card", PatternKind.FullCard, cells, true);
        }
    }
}
