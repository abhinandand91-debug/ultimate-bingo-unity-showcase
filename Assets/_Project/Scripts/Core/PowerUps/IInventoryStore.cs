using System.Globalization;
using System.Text;

namespace Bingo.Core
{
    /// <summary>Where the inventory is persisted. One string in, one string out, so a save is a single atomic write.</summary>
    public interface IInventoryStore
    {
        /// <returns>The saved text, or null when nothing was saved yet.</returns>
        string Load();
        void Save(string data);
    }
}
