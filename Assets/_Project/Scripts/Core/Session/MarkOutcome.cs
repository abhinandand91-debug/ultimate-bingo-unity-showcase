namespace Bingo.Core
{
    /// <summary>What happened when the player tapped a cell.</summary>
    public enum MarkOutcome
    {
        /// <summary>Game not running, cell already marked, or index invalid.</summary>
        Ignored,
        /// <summary>Marked the ball that is currently live.</summary>
        Live,
        /// <summary>Marked a number that was called earlier.</summary>
        Late,
        /// <summary>Number has not been called yet; penalised.</summary>
        Wrong,
        /// <summary>Not called yet, but the shield absorbed the penalty.</summary>
        Shielded
    }
}
