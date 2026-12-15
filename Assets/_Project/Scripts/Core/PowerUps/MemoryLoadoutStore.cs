using System.Text;

namespace Bingo.Core
{
    /// <summary>Keeps the loadout save in memory only. For tests and for runs without Boot.</summary>
    public sealed class MemoryLoadoutStore : ILoadoutStore
    {
        public string Data;
        public string Load() => Data;
        public void Save(string data) => Data = data;
    }
}
