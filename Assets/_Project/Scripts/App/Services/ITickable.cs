
namespace Bingo.App
{
    /// <summary>Anything that wants a call every frame (with the time since the last frame).</summary>
    public interface ITickable
    {
        void Tick(float deltaTime);
    }
}
