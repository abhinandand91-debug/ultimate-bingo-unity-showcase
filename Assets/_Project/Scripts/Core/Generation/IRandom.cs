
namespace Bingo.Core
{
    /// <summary>Abstraction over randomness so generation is deterministic in tests and replays.</summary>
    public interface IRandom
    {
        /// <summary>Returns a value in [minInclusive, maxExclusive).</summary>
        int Next(int minInclusive, int maxExclusive);
    }
}
