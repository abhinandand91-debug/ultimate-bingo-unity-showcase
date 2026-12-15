using Bingo.Core;

namespace Bingo.App
{
    /// <summary>Player-facing wording for objectives.</summary>
    public static class ObjectiveText
    {
        public static string Short(LevelObjective o)
        {
            switch (o.Kind)
            {
                case ObjectiveKind.Lines: return o.Target == 1 ? "LINE" : "LINES";
                case ObjectiveKind.Corners: return "CORNERS";
                case ObjectiveKind.XShape: return "X SHAPE";
                case ObjectiveKind.Score: return "SCORE";
                default: return "BLACKOUT";
            }
        }

        public static string Full(LevelObjective o)
        {
            switch (o.Kind)
            {
                case ObjectiveKind.Lines: return o.Target == 1 ? "Complete 1 line" : $"Complete {o.Target} lines";
                case ObjectiveKind.Corners: return "Mark all 4 corners";
                case ObjectiveKind.XShape: return "Mark both diagonals";
                case ObjectiveKind.Score: return $"Reach {o.Target:N0} points";
                default: return "Mark every number";
            }
        }

        /// <summary>HUD line, e.g. "LINES 1/2".</summary>
        public static string Progress(LevelObjective o, int current, int target) =>
            o.Kind == ObjectiveKind.Score ? $"SCORE {current:N0}/{target:N0}" : $"{Short(o)} {current}/{target}";
    }
}
