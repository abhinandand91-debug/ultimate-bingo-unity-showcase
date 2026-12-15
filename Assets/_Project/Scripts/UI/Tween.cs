using System;
using System.Collections;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>Tiny coroutine tweens so the project has no third-party animation dependency.</summary>
    public static class Tween
    {
        public static IEnumerator Run(float duration, Action<float> onProgress, Func<float, float> ease = null)
        {
            if (duration <= 0f) { onProgress(1f); yield break; }

            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                onProgress(ease != null ? ease(k) : k);
                yield return null;
            }
            onProgress(1f);
        }

        public static float OutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float x = k - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        public static float OutCubic(float k) => 1f - Mathf.Pow(1f - k, 3f);

        /// <summary>Starts a tween on <paramref name="host"/>, replacing whatever coroutine was in <paramref name="slot"/>.</summary>
        public static void Play(MonoBehaviour host, ref Coroutine slot, IEnumerator routine)
        {
            if (slot != null) host.StopCoroutine(slot);
            slot = host.StartCoroutine(routine);
        }
    }
}
