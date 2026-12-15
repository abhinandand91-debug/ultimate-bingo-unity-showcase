using Bingo.Core;

namespace Bingo.App
{
    /// <summary>What the tutorial points at (the view turns this into a spotlight on the right part of the screen).</summary>
    public enum FtueTarget { None, Objective, HudTop, Board, Cell, LiveBall, Combo, PowerUpBar, PowerUpButton }

    /// <summary>What has to happen for the tutorial to move to the next step.</summary>
    public enum FtueAdvance
    {
        /// <summary>The player presses the Continue button. The game is paused meanwhile.</summary>
        Continue,
        /// <summary>The player marks one specific number. The game is paused until they do.</summary>
        MarkNumber,
        /// <summary>The player uses one specific power-up. The game is paused until they do.</summary>
        UsePowerUp,
        /// <summary>The game runs until this ball is called.</summary>
        WaitForBall,
        /// <summary>The game runs for a few seconds.</summary>
        WaitSeconds
    }

    /// <summary>One lesson of the tutorial: what to say, what to point at, and how to move on.</summary>
    public sealed class FtueStep
    {
        public string Title = "";
        public string Body = "";

        /// <summary>What to spotlight. For <see cref="FtueTarget.Cell"/> use <see cref="TargetNumber"/>, for a button use <see cref="TargetPowerUp"/>.</summary>
        public FtueTarget Target = FtueTarget.None;
        public int TargetNumber;
        public PowerUpId TargetPowerUp;

        public FtueAdvance Advance = FtueAdvance.Continue;
        /// <summary>The number to mark / the ball to wait for.</summary>
        public int Number;
        public PowerUpId PowerUp;
        public float Seconds;

        public string ContinueLabel = "CONTINUE";
        /// <summary>When set, the step shows these power-ups with their descriptions (a page of the power-up guide).</summary>
        public PowerUpId[] ListedPowerUps;

        /// <summary>True while the round should keep running (waiting for a ball); false while the player reads or acts.</summary>
        public bool GameRuns => Advance == FtueAdvance.WaitForBall || Advance == FtueAdvance.WaitSeconds;
    }
}
