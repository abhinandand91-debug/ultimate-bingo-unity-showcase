using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Swip
{
    /// <summary>
    /// The link between a game and the Swip feed it is embedded in (a WebGL build inside an iframe). The game tells the feed
    /// when it started, the score and when it is over; the feed tells the game to pause, resume or restart.
    /// Outside a WebGL build every call is a harmless no-op, so the same game code runs in the editor and on other platforms.
    /// </summary>
    public sealed class SwipBridge : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void SwipInit(string gameObjectName);
        [DllImport("__Internal")] static extern void SwipPost(string type, int score);
#else
        static void SwipInit(string gameObjectName) { }
        static void SwipPost(string type, int score) { }
#endif

        public static event Action Paused, Resumed, RestartRequested;

        /// <summary>Raised for every message sent to the feed (type, score). Lets tests see what the game reported.</summary>
        public static event Action<string, int> Posted;

        /// <summary>Test / editor switch: pretend to be embedded (true) or not (false). Null = decide from the platform.</summary>
        public static bool? EmbeddedOverride;

        /// <summary>True when running inside the Swip feed: the feed draws the pause and game-over screens, not the game.</summary>
        public static bool IsEmbedded => EmbeddedOverride ?? Application.platform == RuntimePlatform.WebGLPlayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            var go = new GameObject("SwipBridge");
            go.AddComponent<SwipBridge>();
            DontDestroyOnLoad(go);
            SwipInit(go.name);
        }

        public static void Ready() => Post("SWIP_STARTED", 0);
        public static void Score(int score) => Post("SWIP_SCORE", score);
        public static void GameOver(int score) => Post("SWIP_GAME_OVER", score);

        static void Post(string type, int score)
        {
            SwipPost(type, score);
            Posted?.Invoke(type, score);
        }

        // Called by the page through Unity's SendMessage, so these names must not change.
        void OnSwipPause()
        {
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Paused?.Invoke();
        }

        void OnSwipResume()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Resumed?.Invoke();
        }

        void OnSwipRestart() => RestartRequested?.Invoke();

        /// <summary>For tests and the editor: act as if the feed sent these messages.</summary>
        public static void SimulatePause() => FindOrCreate().OnSwipPause();
        public static void SimulateResume() => FindOrCreate().OnSwipResume();
        public static void SimulateRestart() => FindOrCreate().OnSwipRestart();

        static SwipBridge FindOrCreate()
        {
            var found = FindFirstObjectByType<SwipBridge>();
            if (found != null) return found;
            var go = new GameObject("SwipBridge");
            return go.AddComponent<SwipBridge>();
        }
    }
}
