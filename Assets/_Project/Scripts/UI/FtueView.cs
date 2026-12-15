using System;
using Bingo.App;
using Bingo.App.Views;
using Bingo.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>
    /// The tutorial overlay. It dims the screen except for a "hole" around the thing being explained (the dimming pieces
    /// also block taps, so the player can only touch what the lesson allows), outlines the hole, points at it with a hand
    /// and shows a message bubble with Continue and Skip.
    /// </summary>
    public sealed class FtueView : MonoBehaviour, IFtueView
    {
        [Header("Overlay")]
        [SerializeField] RectTransform overlay;                 // full-screen root; hole maths happens in its space
        [SerializeField] GameObject root;                       // switched on while a step is shown
        [SerializeField] RectTransform dimTop;
        [SerializeField] RectTransform dimBottom;
        [SerializeField] RectTransform dimLeft;
        [SerializeField] RectTransform dimRight;
        [SerializeField] GameObject dimFull;                    // used when there is nothing to spotlight
        [SerializeField] RectTransform highlight;               // gold outline around the hole
        [SerializeField] RectTransform hand;

        [Header("Message bubble")]
        [SerializeField] RectTransform bubble;
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text bodyLabel;
        [SerializeField] TMP_Text counterLabel;
        [SerializeField] GameObject continueRow;               // the row holding the Continue button (hidden for hint steps)
        [SerializeField] Button continueButton;
        [SerializeField] TMP_Text continueLabel;
        [SerializeField] Button skipButton;

        [Header("Power-up guide rows")]
        [SerializeField] RectTransform listPanel;
        [SerializeField] Image[] rowIcons;
        [SerializeField] TMP_Text[] rowNames;
        [SerializeField] TMP_Text[] rowDescriptions;
        [SerializeField] PowerUpSkinSet skins;

        [Header("What the tutorial can point at")]
        [SerializeField] BoardView board;
        [SerializeField] PowerUpBarView powerUpBar;
        [SerializeField] RectTransform liveBallTarget;
        [SerializeField] RectTransform objectiveTarget;
        [SerializeField] RectTransform hudTopTarget;
        [SerializeField] RectTransform comboTarget;

        [Header("Layout")]
        [SerializeField] float holePadding = 22f;
        [SerializeField] float bubbleMargin = 30f;

        public event Action ContinueClicked;
        public event Action SkipClicked;

        bool _hasHole;
        bool _showHand;

        /// <summary>The title of the step on screen (handy for tests).</summary>
        public string CurrentTitle => titleLabel != null ? titleLabel.text : "";
        public bool IsShowing => root != null && root.activeSelf;
        /// <summary>The step on screen (handy for tests).</summary>
        public FtueStepInfo Current { get; private set; }

        void Awake()
        {
            continueButton.onClick.AddListener(() => ContinueClicked?.Invoke());
            skipButton.onClick.AddListener(() => SkipClicked?.Invoke());
            root.SetActive(false);
        }

        // The scene may already be gone when the game flow shuts down (leaving the game mid-tutorial).
        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        public void Show(FtueStepInfo step)
        {
            Current = step;
            root.SetActive(true);

            titleLabel.text = step.Title ?? "";
            bodyLabel.text = step.Body ?? "";
            counterLabel.text = step.Total > 0 ? $"{step.Number}/{step.Total}" : "";
            titleLabel.gameObject.SetActive(!string.IsNullOrEmpty(step.Title));
            continueRow.SetActive(step.ShowContinue);
            continueLabel.text = string.IsNullOrEmpty(step.ContinueLabel) ? "CONTINUE" : step.ContinueLabel;
            skipButton.gameObject.SetActive(true);
            ShowPowerUpRows(step);

            // A target to spotlight? Hint-only steps (waiting for a ball) have no dimming at all.
            Rect hole = default;
            _hasHole = step.Dim && TryGetTargetRect(step, out hole);
            _showHand = _hasHole && step.ShowHand;

            bool fullDim = step.Dim && !_hasHole;
            dimFull.SetActive(fullDim);
            SetDimStrips(_hasHole, hole);
            highlight.gameObject.SetActive(_hasHole);
            hand.gameObject.SetActive(_showHand);

            if (_hasHole) PlaceHighlight(hole);
            PlaceBubble(step, _hasHole ? hole : (Rect?)null);
        }

        void Update()
        {
            if (!root.activeSelf) return;

            // Gentle pulse on the outline and a bobbing hand, so the eye goes to the right place.
            if (_hasHole)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                highlight.localScale = Vector3.one * Mathf.Lerp(1f, 1.04f, pulse);
            }
            if (_showHand)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 6f) * 14f;
                hand.anchoredPosition = _handRest + new Vector2(0f, bob);
            }
        }

        // ───────────────────────── spotlight ─────────────────────────

        Vector2 _handRest;

        bool TryGetTargetRect(FtueStepInfo step, out Rect rect)
        {
            RectTransform target = null;
            switch (step.Target)
            {
                case FtueTarget.Board: target = board != null ? (RectTransform)board.transform : null; break;
                case FtueTarget.Cell: target = board != null ? board.CellRect(step.CellIndex) : null; break;
                case FtueTarget.PowerUpBar: target = powerUpBar != null ? powerUpBar.BarRect : null; break;
                case FtueTarget.PowerUpButton: target = powerUpBar != null ? powerUpBar.RectOf(step.PowerUp) : null; break;
                case FtueTarget.LiveBall: target = liveBallTarget; break;
                case FtueTarget.Objective: target = objectiveTarget; break;
                case FtueTarget.HudTop: target = hudTopTarget; break;
                case FtueTarget.Combo: target = comboTarget; break;
            }

            if (target == null)
            {
                rect = default;
                return false;
            }
            rect = ToOverlayRect(target);
            return true;
        }

        /// <summary>The target's bounds in overlay space (the overlay is centred, so (0,0) is the middle of the screen).</summary>
        Rect ToOverlayRect(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);

            var targetCanvas = target.GetComponentInParent<Canvas>();
            Camera camera = targetCanvas != null ? targetCanvas.rootCanvas.worldCamera : null;
            if (targetCanvas != null && targetCanvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) camera = null;

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (var corner in corners)
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, corner);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, screen, OverlayCamera(), out Vector2 local);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            min -= Vector2.one * holePadding;
            max += Vector2.one * holePadding;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>The camera that renders the overlay canvas (null for a normal Screen Space - Overlay canvas).</summary>
        Camera OverlayCamera()
        {
            var canvas = overlay.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            canvas = canvas.rootCanvas;
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        /// <summary>Four dark rectangles around the hole. Taps on them are blocked; taps inside the hole reach the game.</summary>
        void SetDimStrips(bool active, Rect hole)
        {
            foreach (var strip in new[] { dimTop, dimBottom, dimLeft, dimRight }) strip.gameObject.SetActive(active);
            if (!active) return;

            Rect screen = overlay.rect;
            SetRect(dimTop, screen.xMin, hole.yMax, screen.xMax, screen.yMax);
            SetRect(dimBottom, screen.xMin, screen.yMin, screen.xMax, hole.yMin);
            SetRect(dimLeft, screen.xMin, hole.yMin, hole.xMin, hole.yMax);
            SetRect(dimRight, hole.xMax, hole.yMin, screen.xMax, hole.yMax);
        }

        static void SetRect(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            rt.sizeDelta = new Vector2(Mathf.Max(0f, xMax - xMin), Mathf.Max(0f, yMax - yMin));
        }

        void PlaceHighlight(Rect hole)
        {
            SetRect(highlight, hole.xMin, hole.yMin, hole.xMax, hole.yMax);
            highlight.localScale = Vector3.one;

            // The hand points up at the bottom edge of the hole.
            hand.anchorMin = hand.anchorMax = new Vector2(0.5f, 0.5f);
            _handRest = new Vector2(hole.center.x + hole.width * 0.18f, hole.yMin - hand.rect.height * 0.35f);
            hand.anchoredPosition = _handRest;
        }

        // ───────────────────────── message bubble ─────────────────────────

        /// <summary>The bubble sits in the half of the screen that does not contain the spotlight. Its height follows its content.</summary>
        void PlaceBubble(FtueStepInfo step, Rect? hole)
        {
            bool hasList = step.PowerUpRows != null && step.PowerUpRows.Count > 0;
            bool hintOnly = !step.Dim;

            // Spotlight in the upper half: bubble below it. Everything else (and hints): bubble at the top.
            bool atBottom = !hasList && !hintOnly && hole.HasValue && hole.Value.center.y > 0f;

            bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, atBottom ? 0f : 1f);
            bubble.pivot = new Vector2(0.5f, atBottom ? 0f : 1f);
            bubble.anchoredPosition = new Vector2(0f, atBottom ? bubbleMargin : -bubbleMargin);
            skipButton.gameObject.SetActive(!hintOnly);

            LayoutRebuilder.ForceRebuildLayoutImmediate(bubble);   // size the bubble to its text now, not next frame
        }

        void ShowPowerUpRows(FtueStepInfo step)
        {
            bool list = step.PowerUpRows != null && step.PowerUpRows.Count > 0;
            listPanel.gameObject.SetActive(list);
            if (!list) return;

            for (int i = 0; i < rowIcons.Length; i++)
            {
                bool used = i < step.PowerUpRows.Count;
                rowIcons[i].transform.parent.gameObject.SetActive(used);
                if (!used) continue;

                var row = step.PowerUpRows[i];
                var skin = skins != null ? skins.Get(row.Id) : default;
                rowIcons[i].sprite = skin.icon;
                rowIcons[i].enabled = skin.icon != null;
                rowNames[i].text = row.Name;
                rowDescriptions[i].text = row.Description;
            }
        }
    }
}
