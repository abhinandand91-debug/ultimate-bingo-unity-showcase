using System.Globalization;
using System.Text;

namespace Bingo.Core
{
    /// <summary>Keeps the inventory save in memory only. For tests and for runs without Boot.</summary>
    public sealed class MemoryInventoryStore : IInventoryStore
    {
        public string Data;
        public string Load() => Data;
        public void Save(string data) => Data = data;
    }
}
