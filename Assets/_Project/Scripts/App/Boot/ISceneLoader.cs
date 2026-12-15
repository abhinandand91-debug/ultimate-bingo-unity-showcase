namespace Bingo.App
{
    /// <summary>Loads a scene in the background and switches to it only when told to.</summary>
    public interface ISceneLoader
    {
        /// <summary>0..1 while loading in the background.</summary>
        float Progress { get; }
        /// <summary>The scene is fully loaded and waits for <see cref="Activate"/>.</summary>
        bool IsReady { get; }
        void Preload(string sceneName);
        void Activate();
    }
}
