using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>
    /// Ball caller strip. The live ball is large on the right; a new ball is thrown in from far away
    /// (small and dim, arcing and spinning, growing towards the viewer) and lands with a squash.
    /// Earlier balls hop one slot to the left in a wave at one constant, smaller size (they shrink once, on leaving
    /// the live slot, and never rescale after that), and the oldest fades out. Balls are pooled.
    /// </summary>
    public sealed class BallStripView : MonoBehaviour, ICallerView
    {
        static readonly Color TimerLow = new Color(1f, 0.30f, 0.30f);
        static readonly Color TimerHigh = new Color(0.40f, 1f, 0.55f);
        static readonly Color TimerFrozen = new Color(0.55f, 0.88f, 1f);

        struct Slot
        {
            public Vector2 Position;
            public float Scale;
            public float Shade;
        }

        [SerializeField] BallPalette palette;
        [SerializeField] BallView ballPrefab;
        [SerializeField] RectTransform ringRoot;
        [SerializeField] Image timerRing;
        [SerializeField] BallView nextPreview;
        [SerializeField] GameObject nextPreviewLabel;

        [Header("Layout (strip-local units)")]
        [SerializeField] float ballSize = 230f;
        [SerializeField] float gap = 30f;                 // between history balls
        [SerializeField] float liveGap = 28f;             // extra room between the live ball (and its ring) and the first history ball
        [SerializeField] float currentX = 375f;
        [SerializeField] int visibleHistory = 4;
        [SerializeField] float previewScale = 0.32f;
        [SerializeField] float previewY = -184f;

        [Header("History look")]
        [Tooltip("Every history ball uses this one scale. A ball shrinks once, when it leaves the live slot, and then keeps it.")]
        [SerializeField] float historyScale = 0.70f;
        [SerializeField] float liftPerSlot = 0f;          // 0 = every history ball sits at the same height
        [SerializeField] float shadeStep = 0.06f;         // each older ball is a little darker

        [Header("Motion")]
        [SerializeField] float spawnX = 720f;
        [SerializeField] float spawnY = 110f;
        [SerializeField] float spawnScale = 0.42f;
        [SerializeField] float throwSeconds = 0.62f;
        [SerializeField] float throwArc = 150f;
        [SerializeField] float throwSpin = 540f;
        [Header("History balls: the same throw as the new ball, one slot at a time")]
        [SerializeField] float shiftSeconds = 0.55f;
        [SerializeField] float shiftArc = 85f;
        [SerializeField] float shiftSpin = 360f;
        [SerializeField] float waveDelay = 0.06f;

        readonly List<BallView> _active = new List<BallView>();   // index 0 = live ball
        readonly Stack<BallView> _pool = new Stack<BallView>();
        Slot[] _slots;
        bool _frozen;

        void Awake()
        {
            BuildSlots();
            ringRoot.anchoredPosition = new Vector2(currentX, 0f);
            ringRoot.sizeDelta = Vector2.one * ballSize * 1.22f;
            ringRoot.SetAsFirstSibling();
            HideNextPreview();
        }

        /// <summary>Slot 0 is the live ball, 1..visibleHistory the history, and the last entry is where the oldest ball exits.</summary>
        void BuildSlots()
        {
            _slots = new Slot[visibleHistory + 2];
            _slots[0] = new Slot { Position = new Vector2(currentX, 0f), Scale = 1f, Shade = 1f };

            for (int i = 1; i < _slots.Length; i++)
            {
                float scale = historyScale;
                float previousHalf = ballSize * _slots[i - 1].Scale * 0.5f;
                float spacing = gap + (i == 1 ? liveGap : 0f);
                float x = _slots[i - 1].Position.x - previousHalf - spacing - ballSize * scale * 0.5f;

                _slots[i] = new Slot
                {
                    Position = new Vector2(x, liftPerSlot * i),
                    Scale = scale,
                    Shade = Mathf.Max(0.35f, 1f - shadeStep * i)
                };
            }
        }

        public void PushBall(BingoBall ball, bool golden)
        {
            // Older balls hop one slot left in a wave (nearest the front goes first); the oldest fades away.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var view = _active[i];
                int slot = i + 1;
                bool exiting = slot > visibleHistory;
                var target = _slots[Mathf.Min(slot, _slots.Length - 1)];

                var motion = new BallMotion
                {
                    To = target.Position,
                    Scale = target.Scale,
                    Shade = target.Shade,
                    Seconds = shiftSeconds,
                    Delay = waveDelay * i,
                    ArcHeight = shiftArc,
                    SpinDegrees = shiftSpin,
                    SquashOnLand = !exiting,
                    FadeOut = exiting
                };

                if (exiting)
                {
                    _active.RemoveAt(i);
                    var captured = view;
                    motion.OnDone = () => Release(captured);
                }
                view.Animate(motion);
            }

            HideNextPreview(); // the revealed ball is about to become the live one

            var incoming = Acquire();
            incoming.Show(ball, SpriteFor(ball, golden), golden);
            incoming.SnapTo(new Vector2(spawnX, spawnY), spawnScale, 0.3f);
            incoming.transform.SetAsLastSibling();      // the new ball is nearest the viewer
            incoming.Animate(new BallMotion
            {
                To = _slots[0].Position,
                Scale = 1f,
                Shade = 1f,
                Seconds = throwSeconds,
                ArcHeight = throwArc,
                SpinDegrees = throwSpin,
                SquashOnLand = true
            });
            _active.Insert(0, incoming);
        }

        public void ShowNextPreview(BingoBall ball, bool golden)
        {
            nextPreview.Show(ball, SpriteFor(ball, golden), golden);
            nextPreview.SnapTo(new Vector2(currentX, previewY), previewScale * 1.7f);
            nextPreview.Animate(new BallMotion
            {
                To = new Vector2(currentX, previewY),
                Scale = previewScale,
                Shade = 1f,
                Seconds = 0.35f,
                ArcHeight = 14f,
                SquashOnLand = true
            });
            if (nextPreviewLabel != null) nextPreviewLabel.SetActive(true);
        }

        public void SetFrozen(bool frozen) => _frozen = frozen;

        public void SetLiveBallHot(bool hot)
        {
            if (_active.Count > 0) _active[0].SetHot(hot);
        }

        public void SetTimer(float normalized)
        {
            timerRing.fillAmount = normalized;
            timerRing.color = _frozen ? TimerFrozen : Color.Lerp(TimerLow, TimerHigh, normalized);
        }

        void HideNextPreview()
        {
            if (nextPreview != null) nextPreview.Hide();
            if (nextPreviewLabel != null) nextPreviewLabel.SetActive(false);
        }

        public void Clear()
        {
            foreach (var view in _active) Release(view);
            _active.Clear();
            timerRing.fillAmount = 1f;
            _frozen = false;
            HideNextPreview();
        }

        Sprite SpriteFor(BingoBall ball, bool golden) =>
            golden && palette.GoldenSprite != null ? palette.GoldenSprite : palette.BallSprite(ball.Column);

        BallView Acquire()
        {
            if (_pool.Count > 0) return _pool.Pop();
            return Instantiate(ballPrefab, transform);
        }

        void Release(BallView view)
        {
            view.Hide();
            _pool.Push(view);
        }
    }
}
