using System.Collections.Generic;

namespace Bingo.Core
{
    /// <summary>A completed pattern on a card. <see cref="Id"/> is stable so a pattern is only paid once.</summary>
    public sealed class PatternMatch
    {
        public string Id { get; }
        public PatternKind Kind { get; }
        public IReadOnlyList<int> Cells { get; }
        /// <summary>When true, completing this pattern finishes the game.</summary>
        public bool EndsGame { get; }

        public PatternMatch(string id, PatternKind kind, IReadOnlyList<int> cells, bool endsGame)
        {
            Id = id;
            Kind = kind;
            Cells = cells;
            EndsGame = endsGame;
        }
    }
}
