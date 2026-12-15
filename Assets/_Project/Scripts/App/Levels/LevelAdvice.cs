using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Which power-ups tend to help with a given kind of goal (shown as a tip on the loadout screen).</summary>
    public static class LevelAdvice
    {
        public static PowerUpId[] Recommended(ObjectiveKind kind)
        {
            switch (kind)
            {
                case ObjectiveKind.Corners: return new[] { PowerUpId.GoldenBall, PowerUpId.FreeDaub };
                case ObjectiveKind.XShape: return new[] { PowerUpId.FreeDaub, PowerUpId.GoldenBall };
                case ObjectiveKind.Blackout: return new[] { PowerUpId.ExtraTime, PowerUpId.AutoMark };
                case ObjectiveKind.Score: return new[] { PowerUpId.Multiplier, PowerUpId.Shield };
                default: return new[] { PowerUpId.FreeDaub, PowerUpId.AutoMark };
            }
        }
    }
}
