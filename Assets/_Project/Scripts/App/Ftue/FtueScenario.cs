using Bingo.Core;

namespace Bingo.App
{
    /// <summary>
    /// The fixed round the tutorial is played on: one known card and a scripted call order, so every new player sees the
    /// same lessons. It still uses the normal rules (<see cref="BingoSession"/>); only the card and the balls are scripted.
    /// </summary>
    public static class FtueScenario
    {
        /// <summary>The card, row by row. 0 is the free centre cell.</summary>
        public static readonly int[] Card =
        {
             6, 28, 37, 46, 73,
             3, 29, 36, 57, 66,
             4, 16,  0, 54, 72,
             8, 19, 31, 51, 70,
             2, 20, 32, 47, 69
        };

        /// <summary>The first balls, in order: 37 / 36 / 31 / 32 are on the card, 12 is not.</summary>
        public static readonly int[] Calls = { 37, 12, 36, 31, 32 };

        /// <summary>Short on purpose: the round only advances while the tutorial lets it run.</summary>
        public const float CallIntervalSeconds = 2f;
        public const float RoundSeconds = 180f;

        public static readonly LevelObjective Objective = new LevelObjective(ObjectiveKind.Lines, 1);

        /// <summary>The power-ups on the bar during the tutorial (the player owns one charge of each, just for this).</summary>
        public static readonly PowerUpId[] Loadout =
        {
            PowerUpId.FreeDaub, PowerUpId.Freeze, PowerUpId.Shield, PowerUpId.GoldenBall, PowerUpId.ExtraTime
        };
    }
}
