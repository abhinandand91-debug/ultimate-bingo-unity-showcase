using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Player-facing names for power-ups.</summary>
    public static class PowerUpNames
    {
        public static string Display(PowerUpId id)
        {
            switch (id)
            {
                case PowerUpId.AutoMark: return "Auto Mark";
                case PowerUpId.Multiplier: return "Multiplier";
                case PowerUpId.Compass: return "Compass";
                case PowerUpId.Freeze: return "Freeze";
                case PowerUpId.Shield: return "Shield";
                case PowerUpId.RevealNext: return "Reveal Next";
                case PowerUpId.GoldenBall: return "Golden Ball";
                case PowerUpId.FreeDaub: return "Free Daub";
                case PowerUpId.ExtraTime: return "Extra Time";
                default: return id.ToString();
            }
        }
    
        public static string Description(PowerUpId id)
        {
            switch (id)
            {
                case PowerUpId.AutoMark: return "Marks one called number for you.";
                case PowerUpId.Multiplier: return "Scores x4 for a few seconds.";
                case PowerUpId.Compass: return "Shows cells that are close to a line.";
                case PowerUpId.Freeze: return "Pauses the ball calls for a moment.";
                case PowerUpId.Shield: return "Blocks your next wrong tap.";
                case PowerUpId.RevealNext: return "Shows the next ball before it is called.";
                case PowerUpId.GoldenBall: return "The next ball is on your card and pays extra.";
                case PowerUpId.FreeDaub: return "Marks the best open cells on a line.";
                case PowerUpId.ExtraTime: return "Adds seconds to the round clock.";
                default: return "";
            }
        }
    }
}
