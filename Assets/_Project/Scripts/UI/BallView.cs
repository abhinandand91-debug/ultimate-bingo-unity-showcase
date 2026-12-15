using System;
using System.Collections;
using Bingo.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>
    /// One ball on the strip. Fakes depth in 2D: arc + overshoot scale for travel towards the camera,
    /// a ground shadow that shrinks with height, distance shading, face spin and a landing squash.
    /// Knows nothing about game rules.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BallView : MonoBehaviour
    {
        const float FarShade = 0.62f;     // brightness multiplier at shade = 0
        const float ShadowMaxLift = 170f; // arc height at which the shadow is at its smallest

        [SerializeField] RectTransform body;      // rotates/squashes; holds the face
        [SerializeField] Image image;
        [SerializeField] TMP_Text letterLabel;
        [SerializeField] TMP_Text numberLabel;
        [SerializeField] Image shadow;
        [Tooltip("Soft halo behind a golden ball; optional.")]
        [SerializeField] Image glow;
        [Tooltip("Small stars that twinkle around a golden ball; optional.")]
        [SerializeField] Image[] sparkles;

        RectTransform _rect;
        CanvasGroup _group;
        Coroutine _move;
        Vector2 _shadowRest;
        float _shadowAlpha;
        float _shade = 1f;
        bool _golden;
        bool _hot;
        Color _glowBase;

        void Awake()
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            if (glow != null) _glowBase = glow.color;
            if (shadow != null)
            {
                _shadowRest = shadow.rectTransform.anchoredPosition;
                _shadowAlpha = shadow.color.a;
            }
        }

        public void Show(BingoBall ball, Sprite sprite, bool golden = false)
        {
            gameObject.SetActive(true);
            _golden = golden;
            _hot = false;
            if (glow != null)
            {
                glow.color = _glowBase;
                glow.gameObject.SetActive(golden);
            }
            if (sparkles != null)
                foreach (var sparkle in sparkles) sparkle.gameObject.SetActive(golden);
            if (sprite != null) image.sprite = sprite;
            letterLabel.text = ball.Letter.ToString();
            numberLabel.text = ball.Number.ToString();
            _group.alpha = 1f;
        }

        /// <summary>The number this ball shows is exactly what a line is waiting for: an orange halo pulses around it.</summary>
        public void SetHot(bool hot)
        {
            if (_golden || glow == null || _hot == hot) return;
            _hot = hot;
            glow.gameObject.SetActive(hot);
            if (hot) glow.color = new Color(1f, 0.62f, 0.05f, 1f);
        }

        void Update()
        {
            if (_hot && glow != null && !_golden)
            {
                float hotPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                var hc = glow.color;
                hc.a = Mathf.Lerp(0.6f, 1f, hotPulse);
                glow.color = hc;
                glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1.65f, hotPulse);
                return;
            }

            if (!_golden || glow == null) return;

            // Slow pulse on the halo so a golden ball clearly stands out.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            var c = glow.color;
            c.a = Mathf.Lerp(0.6f, 1f, pulse);
            glow.color = c;
            glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.1f, 1.35f, pulse);

            // Each sparkle twinkles on its own phase: grows, fades and turns.
            if (sparkles == null) return;
            for (int i = 0; i < sparkles.Length; i++)
            {
                float t = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (3.2f + i * 0.7f) + i * 2.1f);
                var rt = sparkles[i].rectTransform;
                rt.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.1f, t);
                rt.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 40f * (i % 2 == 0 ? 1f : -1f));
                var sparkleColor = sparkles[i].color;
                sparkleColor.a = Mathf.Lerp(0.2f, 1f, t);
                sparkles[i].color = sparkleColor;
            }
        }

        public void SnapTo(Vector2 position, float scale, float shade = 1f)
        {
            StopMove();
            _rect.anchoredPosition = position;
            _rect.localScale = Vector3.one * scale;
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one;
            ApplyShade(shade);
            ApplyShadow(0f, scale);
        }

        public void Animate(BallMotion motion)
        {
            StopMove();
            _move = StartCoroutine(Run(motion));
        }

        /// <summary>Plain slide (kept for simple callers such as the next-ball preview).</summary>
        public void MoveTo(Vector2 position, float scale, float seconds, bool fadeOut = false, Action onDone = null) =>
            Animate(new BallMotion { To = position, Scale = scale, Seconds = seconds, Shade = _shade, FadeOut = fadeOut, OnDone = onDone });

        public void Hide()
        {
            StopMove();
            gameObject.SetActive(false);
        }

        void StopMove()
        {
            if (_move != null) StopCoroutine(_move);
            _move = null;
        }

        IEnumerator Run(BallMotion m)
        {
            if (m.Delay > 0f) yield return Tween.Run(m.Delay, _ => { });

            Vector2 from = _rect.anchoredPosition;
            float fromScale = _rect.localScale.x;
            float fromShade = _shade;
            float fromAlpha = _group.alpha;
            float startRotation = Mathf.DeltaAngle(0f, body.localEulerAngles.z) + m.SpinDegrees;
            body.localScale = Vector3.one;

            yield return Tween.Run(m.Seconds, t =>
            {
                float eased = Tween.OutCubic(t);
                float arc = m.ArcHeight * 4f * t * (1f - t);                       // parabola: 0 -> peak -> 0

                _rect.anchoredPosition = Vector2.LerpUnclamped(from, m.To, eased) + Vector2.up * arc;
                float scale = Mathf.LerpUnclamped(fromScale, m.Scale, Tween.OutBack(t));   // overshoots: "arrives" at the camera
                _rect.localScale = Vector3.one * scale;
                body.localRotation = Quaternion.Euler(0f, 0f, startRotation * (1f - eased));

                ApplyShade(Mathf.Lerp(fromShade, m.Shade, eased));
                ApplyShadow(arc, scale);
                if (m.FadeOut) _group.alpha = Mathf.Lerp(fromAlpha, 0f, eased);
            });

            if (m.SquashOnLand)
            {
                yield return Tween.Run(0.24f, k =>
                    body.localScale = new Vector3(Mathf.LerpUnclamped(1.15f, 1f, k), Mathf.LerpUnclamped(0.84f, 1f, k), 1f), Tween.OutBack);
                body.localScale = Vector3.one;
            }

            _move = null;
            m.OnDone?.Invoke();
        }

        void ApplyShade(float shade)
        {
            _shade = shade;
            float v = Mathf.Lerp(FarShade, 1f, Mathf.Clamp01(shade));
            image.color = new Color(v, v, v, 1f);
        }

        /// <summary>The shadow stays on the "ground": it doesn't rise with the ball, and gets smaller/fainter the higher the ball is.</summary>
        void ApplyShadow(float height, float scale)
        {
            if (shadow == null) return;

            float lift = Mathf.Clamp01(height / ShadowMaxLift);
            var rt = shadow.rectTransform;
            rt.anchoredPosition = _shadowRest - Vector2.up * (height / Mathf.Max(0.3f, scale));
            rt.localScale = Vector3.one * (1f - 0.4f * lift);

            var c = shadow.color;
            c.a = _shadowAlpha * (1f - 0.65f * lift);
            shadow.color = c;
        }
    }
}
