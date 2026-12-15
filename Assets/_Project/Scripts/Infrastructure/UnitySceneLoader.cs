using Bingo.App;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bingo.Infrastructure
{
    /// <summary>Background scene load that holds at 90% until <see cref="Activate"/> (Unity's allowSceneActivation).</summary>
    public sealed class UnitySceneLoader : ISceneLoader
    {
        AsyncOperation _operation;

        public float Progress => _operation == null ? 0f : Mathf.Clamp01(_operation.progress / 0.9f);
        public bool IsReady => _operation != null && _operation.progress >= 0.9f;

        public void Preload(string sceneName)
        {
            if (_operation != null) return;
            _operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            _operation.allowSceneActivation = false;
        }

        public void Activate()
        {
            if (_operation != null) _operation.allowSceneActivation = true;
        }
    }
}
