using System.Collections;
using System.Collections.Generic;
using Bingo.App.Views;
using Bingo.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bingo.UI
{
    /// <summary>
    /// Decorative feedback for the gameplay screen: world-space particle bursts (the canvas is Screen Space – Camera,
    /// so particles sort above it), pooled floating score text, board shake, screen flashes and a time-pressure
    /// vignette. Particle systems are built in code from a few sprites, so there are no extra prefabs to maintain.
    /// Every reference is optional: whatever is missing is simply skipped.
    /// </summary>
    public sealed class EffectsView : MonoBehaviour, IEffectsView
    {
        [Header("Scene references")]
        [SerializeField] PrefabFxPlayer fx;
        [SerializeField] BoardView board;
        [SerializeField] PowerUpBarView powerUpBar;
        [SerializeField] RectTransform goldenAnchor;
        [SerializeField] TMP_Text popupTemplate;
        [SerializeField] Image flash;
        [SerializeField] Image vignette;

        [Header("Power-up scene references")]
        [Tooltip("The round clock: extra time shows up here.")]
        [SerializeField] RectTransform timerAnchor;
        [Tooltip("The score: the multiplier glows here.")]
        [SerializeField] RectTransform scoreAnchor;
        [Tooltip("The small 'next ball' preview: a revealed ball sparkles here.")]
        [SerializeField] RectTransform previewAnchor;
        [Tooltip("Icy screen edges while the ball calls are frozen.")]
        [SerializeField] Image frost;
        [Tooltip("An outline around the board while the shield is armed.")]
        [SerializeField] Image shieldAura;
        [Tooltip("An outline around the score while the multiplier runs.")]
        [SerializeField] Image scoreGlow;

        [Header("Particle art")]
        [SerializeField] Material particleMaterial;
        [SerializeField] Sprite sparkSprite;
        [SerializeField] Sprite ringSprite;
        [SerializeField] Sprite starSprite;

        [Header("Tuning")]
        [SerializeField] int sortingOrder = 100;
        [SerializeField] float shakeSeconds = 0.28f;
        [SerializeField] float shakePixels = 18f;
        [SerializeField] float popupRise = 130f;

        static readonly Color Gold = new Color(1f, 0.85f, 0.25f);
        static readonly Color Mint = new Color(0.45f, 1f, 0.65f);
        static readonly Color Ice = new Color(0.55f, 0.85f, 1f);
        static readonly Color Rose = new Color(1f, 0.4f, 0.45f);
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f);
        static readonly Color Violet = new Color(0.75f, 0.62f, 1f);
        static readonly Color Cyan = new Color(0.5f, 0.95f, 1f);

        ParticleSystem _sparks, _rings, _stars, _snow, _radar;
        readonly Queue<TMP_Text> _popupPool = new Queue<TMP_Text>();
        RectTransform _boardRect;
        Vector2 _boardRest;
        Coroutine _shake, _flash, _pressure;
        bool _pressureOn;
        Coroutine _frozenRoutine, _shieldRoutine, _multiplierRoutine;

        // Marks made by a power-up in this frame, so the power-up's effect can fly to them (see PowerUpUsed).
        readonly List<int> _markedThisFrame = new List<int>();
        int _markFrame = -1;
        readonly List<int> _pendingDaub = new List<int>();

        void Awake()
        {
            if (particleMaterial != null)
            {
                _sparks = MakeSystem("Sparks", sparkSprite, 0.7f, 0.1f, 0.22f, 2.2f, 4.6f, 1.1f, true);
                _rings = MakeSystem("Rings", ringSprite, 0.45f, 0.5f, 0.5f, 0f, 0f, 0f, false);
                _stars = MakeSystem("Stars", starSprite, 0.9f, 0.28f, 0.5f, 1.6f, 3.6f, 1.4f, true);

                // Snow drifts down slowly; the radar ring is one very large ring that grows across the whole board.
                _snow = MakeSystem("Snow", sparkSprite, 2.6f, 0.07f, 0.17f, 0f, 0.4f, 0.12f, false);
                _radar = MakeSystem("Radar", ringSprite, 0.9f, 1.0f, 1.0f, 0f, 0f, 0f, false);
                var radarSize = _radar.sizeOverLifetime;
                radarSize.enabled = true;
                radarSize.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.1f, 1f, 7f));

                // Rings grow and fade instead of travelling.
                var size = _rings.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 2.6f));
            }

            if (board != null) { _boardRect = (RectTransform)board.transform; _boardRest = _boardRect.anchoredPosition; }
            if (popupTemplate != null) popupTemplate.gameObject.SetActive(false);
            if (flash != null) flash.color = Clear0(flash.color);
            if (vignette != null) vignette.color = Clear0(vignette.color);
            if (frost != null) frost.color = Clear0(frost.color);
            if (shieldAura != null) shieldAura.color = Clear0(shieldAura.color);
            if (scoreGlow != null) scoreGlow.color = Clear0(scoreGlow.color);
        }

        // ───────────────────────── IEffectsView ─────────────────────────

        public void CellMarked(int index, int points, bool liveBall, bool freeDaub)
        {
            var cell = board != null ? board.CellRect(index) : null;
            if (cell == null) return;

            // Remember what was marked this frame: the power-up that caused it announces itself right after.
            if (_markFrame != Time.frameCount) { _markedThisFrame.Clear(); _markFrame = Time.frameCount; }
            _markedThisFrame.Add(index);

            // A free daub's cells light up when the power-up's orbs arrive (see PowerUpUsed); if no power-up claims
            // them this frame, they light up normally one frame later.
            if (freeDaub)
            {
                _pendingDaub.Add(index);
                if (_pendingDaub.Count == 1) StartCoroutine(FlushPendingDaubs());
                return;
            }

            Color tint = freeDaub ? Ice : liveBall ? Gold : Color.white;
            var id = freeDaub ? FxId.CellMarkFree : liveBall ? FxId.CellMarkLive : FxId.CellMarkLate;
            if (!PlayFx(id, cell.position))
            {
                Burst(_sparks, cell.position, liveBall ? 14 : 8, tint);
                Burst(_rings, cell.position, 1, new Color(tint.r, tint.g, tint.b, 0.8f));
            }
            if (!freeDaub) Popup(cell, $"+{points}", liveBall ? Gold : Color.white, liveBall ? 1f : 0.8f);
        }

        public void CellRejected(int index)
        {
            var cell = board != null ? board.CellRect(index) : null;
            if (cell != null) Burst(_sparks, cell.position, 8, Rose);
            Shake();
        }

        public void ShieldBlocked(int index)
        {
            var cell = board != null ? board.CellRect(index) : null;
            if (cell == null) return;
            Burst(_rings, cell.position, 2, Mint);
            Burst(_stars, cell.position, 10, Mint);          // the shield shatters
            if (shieldAura != null) Flash(Mint, 0.22f);
        }

        public void LineCompleted(IReadOnlyList<int> cells, bool blackout)
        {
            if (board == null || cells == null) return;
            StartCoroutine(LineSweep(cells, blackout));
            Flash(blackout ? Gold : Mint, 0.3f);
            PlayFx(FxId.LineBurst, BoardCentre());
            if (blackout)
            {
                PlayFx(FxId.BlackoutShower, ScreenTop());
                PlayFx(FxId.BlackoutCoins, BoardBottom());
                PlayFx(FxId.BlackoutRays, BoardCentre());
            }
        }

        public void GoldenBallCalled()
        {
            if (goldenAnchor == null) return;
            if (!PlayFx(FxId.GoldenCall, goldenAnchor.position))
            {
                Burst(_stars, goldenAnchor.position, 10, Gold);
                Burst(_rings, goldenAnchor.position, 2, Gold);
                Burst(_sparks, goldenAnchor.position, 16, Gold);
            }
            Flash(Gold, 0.18f);
        }

        public void PowerUpUsed(PowerUpId id)
        {
            var button = powerUpBar != null ? powerUpBar.RectOf(id) : null;
            Color tint = TintFor(id);
            if (button != null)
            {
                // Effects must never sit on top of the thing the player needs to read, so button effects rise from just
                // above the button, and the freeze effect rings the live ball instead of filling it.
                Vector3 above = AboveButton(button);
                bool played = false;
                switch (id)
                {
                    // Freeze: an icy nova rings the live ball (the frost and snow come with FreezeChanged).
                    case PowerUpId.Freeze: played = goldenAnchor != null && PlayFx(FxId.PowerFreeze, goldenAnchor.position); break;
                    case PowerUpId.Shield: played = PlayFx(FxId.PowerShield, above); break;
                    // Free daub / auto mark: the button charges up, then orbs fly from it to the cells it marks.
                    case PowerUpId.FreeDaub:
                        played = PlayFx(FxId.PowerFreeDaub, above);
                        FlyOrbsToMarkedCells(button, Violet);
                        break;
                    case PowerUpId.AutoMark:
                        played = PlayFx(FxId.PowerAutoMark, above);
                        FlyOrbsToMarkedCells(button, Gold);
                        break;
                    // Multiplier: the buff lands on the score (the glow comes with MultiplierChanged).
                    case PowerUpId.Multiplier: played = PlayFx(FxId.PowerMultiplier, scoreAnchor != null ? scoreAnchor.position : above); break;
                    // Extra time shows on the clock itself (TimeAdded); golden ball glows above its button.
                    case PowerUpId.ExtraTime: played = true; break;
                    case PowerUpId.GoldenBall: played = PlayFx(FxId.PowerGolden, above); break;
                    default: played = PlayFx(FxId.PowerGeneric, above); break;
                }
                if (!played)
                {
                    Burst(_rings, above, 1, tint);
                    Burst(_stars, above, 6, tint);
                }
            }
            Flash(tint, id == PowerUpId.Freeze ? 0.3f : 0.16f);
        }

        // ───────────────────────── power-up effects: each one shows what the power-up does ─────────────────────────

        // Freeze: icy edges fade in, snow drifts down over the board for as long as the calls are held, and when the
        // ice melts it cracks into shards.
        public void FreezeChanged(bool frozen)
        {
            if (_frozenRoutine != null) StopCoroutine(_frozenRoutine);
            if (frozen)
            {
                _frozenRoutine = StartCoroutine(FrozenRoutine());
                return;
            }
            _frozenRoutine = StartCoroutine(FadeImage(frost, 0.5f));
            if (goldenAnchor != null)
            {
                if (!PlayFx(FxId.FreezeShatter, goldenAnchor.position)) Burst(_stars, goldenAnchor.position, 12, Ice);   // shards
                Burst(_rings, goldenAnchor.position, 2, Cyan);
            }
        }

        IEnumerator FrozenRoutine()
        {
            if (frost != null) frost.color = new Color(Ice.r, Ice.g, Ice.b, 0f);
            float next = 0f;
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                if (frost != null)
                {
                    float fade = Mathf.Clamp01(t / 0.4f);
                    frost.color = new Color(Ice.r, Ice.g, Ice.b, fade * (0.42f + 0.1f * Mathf.Sin(t * 3f)));
                }
                if (t >= next)
                {
                    next = t + 0.07f;
                    var corners = new Vector3[4];
                    ((RectTransform)(board != null ? board.transform : transform)).GetWorldCorners(corners);
                    // Snowflakes appear along the board's top edge and sink slowly.
                    var top = Vector3.Lerp(corners[1], corners[2], Random.value);
                    Burst(_snow, top + Vector3.up * 0.3f, 1, new Color(0.85f, 0.95f, 1f, 0.95f));
                }
                yield return null;
            }
        }

        // Shield: a mint outline hugs the board while the shield is armed; a block (see ShieldBlocked) shatters it.
        public void ShieldChanged(bool active)
        {
            if (_shieldRoutine != null) StopCoroutine(_shieldRoutine);
            if (shieldAura == null || board == null) return;
            if (active)
            {
                FitOutline(shieldAura, (RectTransform)board.transform, 36f);
                _shieldRoutine = StartCoroutine(PulseOutline(shieldAura, Mint, 0.55f, 0.9f, 2.2f));
            }
            else
            {
                _shieldRoutine = StartCoroutine(FadeImage(shieldAura, 0.35f));
            }
        }

        // Multiplier: the score glows orange and throws off flames for as long as the multiplier lasts.
        public void MultiplierChanged(int factor)
        {
            if (_multiplierRoutine != null) StopCoroutine(_multiplierRoutine);
            if (scoreAnchor == null) return;
            if (factor > 1)
            {
                FitOutline(scoreGlow, scoreAnchor, 26f);
                Popup(scoreAnchor, $"x{factor}", Orange, 2.2f, new Vector2(0f, -scoreAnchor.rect.height * 1.3f));
                _multiplierRoutine = StartCoroutine(MultiplierRoutine());
            }
            else
            {
                Burst(_rings, scoreAnchor.position, 1, Orange);
                _multiplierRoutine = StartCoroutine(FadeImage(scoreGlow, 0.4f));
            }
        }

        IEnumerator MultiplierRoutine()
        {
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                if (scoreGlow != null)
                    scoreGlow.color = new Color(Orange.r, Orange.g, Orange.b, 0.55f + 0.35f * Mathf.Sin(t * 7f));
                // Sparks rise from the score like a flame.
                var corners = new Vector3[4];
                scoreAnchor.GetWorldCorners(corners);
                Burst(_sparks, Vector3.Lerp(corners[0], corners[3], Random.value), 1, Orange);
                yield return new WaitForSecondsRealtime(0.06f);
                t += 0.06f;
            }
        }

        // Compass: a ping sweeps out from the middle of the board and each cell it points at answers with a ring,
        // nearest first, like a sonar.
        public void CompassHint(IReadOnlyList<int> cells)
        {
            if (board == null || cells == null) return;
            Burst(_radar, BoardCentre(), 1, new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f));
            StartCoroutine(CompassPings(cells));
        }

        IEnumerator CompassPings(IReadOnlyList<int> cells)
        {
            var centre = BoardCentre();
            var ordered = new List<RectTransform>();
            foreach (int index in cells)
            {
                var rect = board.CellRect(index);
                if (rect != null) ordered.Add(rect);
            }
            ordered.Sort((a, b) => Vector3.Distance(a.position, centre).CompareTo(Vector3.Distance(b.position, centre)));

            float elapsed = 0f;
            foreach (var rect in ordered)
            {
                float arrival = 0.45f * Vector3.Distance(rect.position, centre) / 5f;   // the ring reaches farther cells later
                if (arrival > elapsed) { yield return new WaitForSecondsRealtime(arrival - elapsed); elapsed = arrival; }
                if (rect == null) continue;
                Burst(_rings, rect.position, 1, Cyan);
                Burst(_sparks, rect.position, 4, Color.white);
            }
        }

        // Reveal next: a sparkle bursts around the little "next ball" preview.
        public void NextBallRevealed()
        {
            if (previewAnchor == null) return;
            Burst(_rings, previewAnchor.position, 1, Violet);
            if (!PlayFx(FxId.RevealPoof, previewAnchor.position))
            {
                Burst(_stars, previewAnchor.position, 6, Violet);
                Burst(_sparks, previewAnchor.position, 10, Color.white);
            }
        }

        // Extra time: the effect is on the clock itself, with the bonus floating up from it.
        public void TimeAdded(int seconds)
        {
            if (timerAnchor == null) return;
            if (!PlayFx(FxId.PowerExtraTime, timerAnchor.position))
            {
                Burst(_rings, timerAnchor.position, 2, Gold);
                Burst(_sparks, timerAnchor.position, 12, Gold);
            }
            // Nudged right: the clock sits at the screen edge.
            Popup(timerAnchor, $"+{seconds}s", Gold, 1.8f, new Vector2(timerAnchor.rect.width * 0.45f, -timerAnchor.rect.height * 1.6f));
        }

        // Orbs of light fly from the power-up button to every cell it marked, then each cell lights up where its orb lands.
        void FlyOrbsToMarkedCells(RectTransform button, Color colour)
        {
            if (board == null || _markFrame != Time.frameCount) return;
            var targets = new List<int>(_markedThisFrame);
            _pendingDaub.Clear();
            for (int i = 0; i < targets.Count; i++)
            {
                var cell = board.CellRect(targets[i]);
                if (cell != null) StartCoroutine(OrbFlight(button.position, cell, colour, i * 0.11f, targets[i]));
            }
        }

        IEnumerator OrbFlight(Vector3 from, RectTransform cell, Color colour, float delay, int index)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            const float seconds = 0.4f;
            var control = (from + cell.position) * 0.5f + Vector3.up * 1.2f;    // bends upwards, so it arcs
            yield return Tween.Run(seconds, k =>
            {
                var a = Vector3.Lerp(from, control, k);
                var b = Vector3.Lerp(control, cell.position, k);
                var at = Vector3.Lerp(a, b, k);
                Burst(_sparks, at, 3, Color.Lerp(colour, Color.white, 0.5f));  // a bright head (plain circles keep the colour clean)
                Burst(_sparks, at, 1, new Color(colour.r, colour.g, colour.b, 0.7f));   // the trail
            });
            if (cell == null) yield break;
            Burst(_rings, cell.position, 1, colour);
            if (!PlayFx(FxId.DaubArrive, cell.position) && !PlayFx(FxId.CellMarkFree, cell.position)) Burst(_stars, cell.position, 5, colour);
        }

        IEnumerator FlushPendingDaubs()
        {
            yield return null;     // a power-up announcing itself this frame empties the list first
            foreach (int index in _pendingDaub)
            {
                var cell = board != null ? board.CellRect(index) : null;
                if (cell == null) continue;
                if (!PlayFx(FxId.CellMarkFree, cell.position)) Burst(_sparks, cell.position, 8, Ice);
            }
            _pendingDaub.Clear();
        }

        /// <summary>Sizes an outline image to a rectangle, a little bigger on every side.</summary>
        void FitOutline(Image outline, RectTransform target, float margin)
        {
            if (outline == null || target == null) return;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            var rt = outline.rectTransform;
            rt.position = (corners[0] + corners[2]) * 0.5f;
            var scale = rt.lossyScale;
            rt.sizeDelta = new Vector2(
                (corners[2].x - corners[0].x) / Mathf.Max(0.0001f, scale.x) + margin * 2f,
                (corners[2].y - corners[0].y) / Mathf.Max(0.0001f, scale.y) + margin * 2f);
        }

        IEnumerator PulseOutline(Image outline, Color colour, float low, float high, float speed)
        {
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float fade = Mathf.Clamp01(t / 0.25f);
                outline.color = new Color(colour.r, colour.g, colour.b, fade * Mathf.Lerp(low, high, 0.5f + 0.5f * Mathf.Sin(t * speed * Mathf.PI)));
                yield return null;
            }
        }

        IEnumerator FadeImage(Image image, float seconds)
        {
            if (image == null) yield break;
            Color start = image.color;
            yield return Tween.Run(seconds, k => image.color = new Color(start.r, start.g, start.b, start.a * (1f - k)));
        }

        public void StreakMilestone(int streak)
        {
            if (board == null) return;
            var rect = (RectTransform)board.transform;
            Popup(rect, $"STREAK x{streak}!", Gold, 1.6f, new Vector2(0f, rect.rect.height * 0.5f + 20f));
            Flash(Gold, 0.14f);
        }

        public void SetTimePressure(bool on)
        {
            if (_pressureOn == on) return;
            _pressureOn = on;
            if (vignette == null) return;
            if (_pressure != null) StopCoroutine(_pressure);
            _pressure = StartCoroutine(on ? PressurePulse() : FadeVignette());
        }

        public void Clear()
        {
            StopAllCoroutines();
            _shake = _flash = _pressure = null;
            _pressureOn = false;
            if (popupTemplate != null)
            {
                _popupPool.Clear();
                foreach (Transform child in popupTemplate.transform.parent)
                {
                    var label = child.GetComponent<TMP_Text>();
                    if (label == null || label == popupTemplate) continue;
                    label.gameObject.SetActive(false);
                    _popupPool.Enqueue(label);
                }
            }
            if (_boardRect != null) _boardRect.anchoredPosition = _boardRest;
            _frozenRoutine = _shieldRoutine = _multiplierRoutine = null;
            _pendingDaub.Clear();
            if (frost != null) frost.color = Clear0(frost.color);
            if (shieldAura != null) shieldAura.color = Clear0(shieldAura.color);
            if (scoreGlow != null) scoreGlow.color = Clear0(scoreGlow.color);
            if (flash != null) flash.color = Clear0(flash.color);
            if (vignette != null) vignette.color = Clear0(vignette.color);
        }

        // ───────────────────────── prefab effects ─────────────────────────

        bool PlayFx(FxId id, Vector3 position) => fx != null && fx.Play(id, position);

        /// <summary>A point just above a button (one button-height up), so an effect rises from it without covering it.</summary>
        static Vector3 AboveButton(RectTransform button) =>
            button.position + button.up * (button.rect.height * button.lossyScale.y * 0.85f);

        Vector3 BoardCentre()
        {
            if (board == null) return transform.position;
            var corners = new Vector3[4];
            ((RectTransform)board.transform).GetWorldCorners(corners);     // the board's pivot is its bottom edge, so use the true centre
            return (corners[0] + corners[2]) * 0.5f;
        }

        Vector3 BoardBottom()
        {
            if (board == null) return transform.position;
            var corners = new Vector3[4];
            ((RectTransform)board.transform).GetWorldCorners(corners);
            return (corners[0] + corners[3]) * 0.5f;
        }

        /// <summary>Middle of the top edge of this (full-screen) layer, for effects that fall from above.</summary>
        Vector3 ScreenTop()
        {
            var corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);
            return (corners[1] + corners[2]) * 0.5f;
        }

        // ───────────────────────── building blocks ─────────────────────────

        ParticleSystem MakeSystem(string name, Sprite sprite, float lifetime, float sizeMin, float sizeMax,
            float speedMin, float speedMax, float gravity, bool spin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.gravityModifier = gravity;
            main.maxParticles = 400;
            if (spin) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.02f;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            if (spin)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
                var shrink = ps.sizeOverLifetime;
                shrink.enabled = true;
                shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            }

            if (sprite != null)
            {
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.mode = ParticleSystemAnimationMode.Sprites;
                sheet.AddSprite(sprite);
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = sortingOrder;
            return ps;
        }

        static void Burst(ParticleSystem ps, Vector3 worldPosition, int count, Color color)
        {
            if (ps == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = worldPosition,
                startColor = color,
                applyShapeToPosition = true
            };
            ps.Emit(p, count);
        }

        void Popup(RectTransform at, string text, Color color, float scale, Vector2? offset = null)
        {
            if (popupTemplate == null || at == null) return;

            TMP_Text label = _popupPool.Count > 0 ? _popupPool.Dequeue() : Instantiate(popupTemplate, popupTemplate.transform.parent);
            label.gameObject.SetActive(true);
            label.text = text;
            label.color = color;
            var rt = (RectTransform)label.transform;
            rt.position = at.position;
            rt.anchoredPosition += offset ?? Vector2.zero;
            StartCoroutine(PopupRoutine(label, rt, scale));
        }

        IEnumerator PopupRoutine(TMP_Text label, RectTransform rt, float scale)
        {
            Vector2 start = rt.anchoredPosition;
            Color c = label.color;
            yield return Tween.Run(0.9f, k =>
            {
                rt.anchoredPosition = start + Vector2.up * (popupRise * Tween.OutCubic(k));
                float pop = k < 0.2f ? Tween.OutBack(k / 0.2f) : 1f;
                rt.localScale = Vector3.one * (scale * pop);
                label.color = new Color(c.r, c.g, c.b, k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f);
            });
            label.gameObject.SetActive(false);
            _popupPool.Enqueue(label);
        }

        void Shake()
        {
            if (_boardRect == null) return;
            if (_shake != null) { StopCoroutine(_shake); _boardRect.anchoredPosition = _boardRest; }
            _shake = StartCoroutine(Tween.Run(shakeSeconds, k =>
            {
                float damp = 1f - k;
                _boardRect.anchoredPosition = _boardRest + new Vector2(Mathf.Sin(k * 48f) * shakePixels * damp, 0f);
                if (k >= 1f) _boardRect.anchoredPosition = _boardRest;
            }));
        }

        void Flash(Color color, float peakAlpha)
        {
            if (flash == null) return;
            if (_flash != null) StopCoroutine(_flash);
            _flash = StartCoroutine(Tween.Run(0.35f, k =>
                flash.color = new Color(color.r, color.g, color.b, peakAlpha * (1f - k))));
        }

        IEnumerator LineSweep(IReadOnlyList<int> cells, bool blackout)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                var cell = board.CellRect(cells[i]);
                if (cell != null && !PlayFx(FxId.LineCell, cell.position))
                {
                    Burst(_stars, cell.position, blackout ? 3 : 2, Gold);
                    Burst(_sparks, cell.position, 6, Color.white);
                }
                yield return new WaitForSecondsRealtime(blackout ? 0.025f : 0.06f);
            }
        }

        IEnumerator PressurePulse()
        {
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float a = 0.18f + 0.22f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f));
                vignette.color = new Color(1f, 0.1f, 0.1f, a);
                yield return null;
            }
        }

        IEnumerator FadeVignette()
        {
            Color start = vignette.color;
            yield return Tween.Run(0.4f, k => vignette.color = new Color(start.r, start.g, start.b, start.a * (1f - k)));
        }

        static Color Clear0(Color c) => new Color(c.r, c.g, c.b, 0f);

        static Color TintFor(PowerUpId id)
        {
            switch (id)
            {
                case PowerUpId.Freeze: return Ice;
                case PowerUpId.Shield: return Mint;
                case PowerUpId.GoldenBall: return Gold;
                case PowerUpId.Multiplier: return new Color(1f, 0.6f, 0.2f);
                case PowerUpId.ExtraTime: return new Color(1f, 0.75f, 0.45f);
                case PowerUpId.FreeDaub: return new Color(0.7f, 0.6f, 1f);
                default: return Color.white;
            }
        }
    }
}
