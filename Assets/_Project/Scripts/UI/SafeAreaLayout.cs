using Bingo.App;
using Swip;
using UnityEngine;

namespace Bingo.UI
{
    /// <summary>
    /// Keeps a screen's content inside the device safe area and inside the canvas, whatever the aspect ratio.
    /// Put it on a stretched container: the container is fitted to <see cref="Screen.safeArea"/>, and the optional
    /// top/bottom groups (designed for a 1080-wide layout) are scaled uniformly so nothing is cropped on narrow
    /// screens and nothing collides when the notch or home-indicator insets eat vertical space.
    /// </summary>
    public sealed class SafeAreaLayout : MonoBehaviour
    {
        [Tooltip("Pinned to the top of the safe area, scaled to fit.")]
        [SerializeField] RectTransform topGroup;
        [Tooltip("Pinned to the bottom of the safe area, scaled to fit.")]
        [SerializeField] RectTransform bottomGroup;
        [SerializeField] float designWidth = 1080f;
        [Tooltip("Height the top and bottom groups' content needs together, in design units.")]
        [SerializeField] float designContentHeight = 1930f;

        RectTransform _rect;
        Canvas _canvas;
        Rect? _simulatedSafe;
        Vector2? _simulatedScreen;
        Rect _lastSafe;
        Vector2 _lastScreen, _lastCanvas;

        void Awake()
        {
            _rect = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
        }

        void OnEnable() => Apply(force: true);

        /// <summary>For tests / design previews: pretend the device has this safe area (pixels) on a screen of this size.</summary>
        public void Simulate(Rect safeArea, Vector2 screenSize)
        {
            _simulatedSafe = safeArea;
            _simulatedScreen = screenSize;
            Apply(force: true);
        }

        void Update() => Apply(force: false);

        void Apply(bool force)
        {
            if (_rect == null) Awake();

            var safe = _simulatedSafe ?? Screen.safeArea;
            var screen = _simulatedScreen ?? new Vector2(Screen.width, Screen.height);
            if (SwipBridge.IsEmbedded)
            {
                // Inside the Swip feed: stay clear of its controls (top band for the lock button, bottom band for title and navigation).
                safe = Rect.MinMaxRect(safe.xMin, safe.yMin + screen.y * SwipLayout.BottomFraction, safe.xMax, safe.yMax - screen.y * SwipLayout.TopFraction);
            }
            var canvasSize = _canvas != null ? ((RectTransform)_canvas.rootCanvas.transform).rect.size : screen;

            if (!force && safe == _lastSafe && screen == _lastScreen && canvasSize == _lastCanvas) return;
            _lastSafe = safe; _lastScreen = screen; _lastCanvas = canvasSize;

            var n = SafeAreaMath.Normalize(safe, screen.x, screen.y);
            _rect.anchorMin = n.min;
            _rect.anchorMax = n.max;
            _rect.offsetMin = _rect.offsetMax = Vector2.zero;

            float scale = SafeAreaMath.FitScale(canvasSize.x * n.width, canvasSize.y * n.height, designWidth, designContentHeight);
            if (topGroup != null) topGroup.localScale = Vector3.one * scale;
            if (bottomGroup != null) bottomGroup.localScale = Vector3.one * scale;
        }
    }
}
