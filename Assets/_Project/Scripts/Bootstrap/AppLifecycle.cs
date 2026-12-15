using Bingo.App;
using UnityEngine;

namespace Bingo.Bootstrap
{
    /// <summary>
    /// Lives as long as the app and makes sure analytics events are sent: regularly, when the app goes to the
    /// background (on phones that can be the last chance), and when it quits.
    /// </summary>
    public sealed class AppLifecycle : MonoBehaviour
    {
        const float FlushEverySeconds = 30f;

        float _timer;

        void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer < FlushEverySeconds) return;

            _timer = 0f;
            AppContext.Analytics?.Flush();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) AppContext.Analytics?.Flush();
        }

        void OnApplicationQuit() => AppContext.Analytics?.Flush();
    }
}
