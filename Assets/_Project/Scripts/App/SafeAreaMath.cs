using UnityEngine;

namespace Bingo.App
{
    /// <summary>Pure maths for fitting UI into a device's safe area (notches, rounded corners, home indicator).</summary>
    public static class SafeAreaMath
    {
        /// <summary>Safe area (pixels) as a 0..1 rectangle of the screen. A zero-sized screen yields the full rectangle.</summary>
        public static Rect Normalize(Rect safe, float screenWidth, float screenHeight)
        {
            if (screenWidth <= 0f || screenHeight <= 0f) return new Rect(0f, 0f, 1f, 1f);

            return new Rect(
                Mathf.Clamp01(safe.xMin / screenWidth),
                Mathf.Clamp01(safe.yMin / screenHeight),
                Mathf.Clamp01(safe.width / screenWidth),
                Mathf.Clamp01(safe.height / screenHeight));
        }

        /// <summary>
        /// Uniform scale that makes a design-sized layout fit the available area without cropping.
        /// Capped at <paramref name="maxScale"/> so wide/tall screens don't blow the layout up.
        /// </summary>
        public static float FitScale(float availableWidth, float availableHeight, float designWidth, float designHeight, float maxScale = 1f)
        {
            if (designWidth <= 0f || designHeight <= 0f || availableWidth <= 0f || availableHeight <= 0f) return maxScale;
            return Mathf.Min(maxScale, availableWidth / designWidth, availableHeight / designHeight);
        }
    }
}
