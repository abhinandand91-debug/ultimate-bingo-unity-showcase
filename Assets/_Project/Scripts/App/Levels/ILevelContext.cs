namespace Bingo.App
{
    /// <summary>Which level is being played. Scene-scoped: created by the gameplay installer.</summary>
    public interface ILevelContext
    {
        int Count { get; }
        int CurrentIndex { get; }
        /// <summary>The selected level, or null when there are no levels (free play).</summary>
        LevelDefinition Current { get; }
        bool HasNext { get; }
        LevelDefinition Get(int index);
        void Select(int index);
    }
}
