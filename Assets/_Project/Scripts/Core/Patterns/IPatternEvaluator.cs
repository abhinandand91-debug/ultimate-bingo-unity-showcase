using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>Open/closed extension point: add a new win pattern by adding an evaluator, not by editing the session.</summary>
    public interface IPatternEvaluator
    {
        IEnumerable<PatternMatch> FindMatches(BingoCard card);
    }
}
