
namespace Bingo.Core
{
    /// <summary>The kinds of level goal.</summary>
    public enum ObjectiveKind
    {
        /// <summary>Complete <see cref="LevelObjective.Target"/> lines (rows, columns or diagonals).</summary>
        Lines,
        /// <summary>Mark the four corner cells.</summary>
        Corners,
        /// <summary>Mark both diagonals (an X).</summary>
        XShape,
        /// <summary>Mark every cell on the card.</summary>
        Blackout,
        /// <summary>Reach <see cref="LevelObjective.Target"/> points.</summary>
        Score
    }
}
