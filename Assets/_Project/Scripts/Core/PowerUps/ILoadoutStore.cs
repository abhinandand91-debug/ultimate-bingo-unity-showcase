using System.Text;

namespace Bingo.Core
{
    /// <summary>Where the loadout is saved (one string).</summary>
    public interface ILoadoutStore
    {
        string Load();
        void Save(string data);
    }
}
