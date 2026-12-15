
namespace Bingo.App
{
    /// <summary>Something that can run <see cref="ITickable"/>s every frame.</summary>
    public interface ITickRunner
    {
        void Add(ITickable tickable);
        void Remove(ITickable tickable);
    }
}
