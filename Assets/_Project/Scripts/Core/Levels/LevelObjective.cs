
namespace Bingo.Core
{
    /// <summary>What the player has to achieve to win a level.</summary>
    public readonly struct LevelObjective
    {
        public ObjectiveKind Kind { get; }
        public int Target { get; }

        public LevelObjective(ObjectiveKind kind, int target = 0)
        {
            Kind = kind;
            Target = target;
        }

        /// <summary>The classic goal: fill the whole card.</summary>
        public static LevelObjective Blackout => new LevelObjective(ObjectiveKind.Blackout);
    }
}
