namespace Bingo.Core
{
    /// <summary>Decides how many points marks and patterns are worth.</summary>
    public interface IScoringStrategy
    {
        int WrongMarkPenalty { get; }
        /// <summary>Flat points for a cell marked by a Free Daub (no speed bonus).</summary>
        int FreeDaubPoints { get; }
        int ScoreCorrectMark(in MarkContext context);
        int ScorePattern(PatternMatch match);
    }
}
