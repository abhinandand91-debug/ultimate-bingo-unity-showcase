#!/usr/bin/env python3
"""
Synthesises the game's UI / feedback sound effects (no external assets, deterministic).

Usage:  python3 Tools/GenerateSfx.py [output_dir]
Default output: Assets/_Project/Audio/Generated

Everything is built from a few primitives: oscillators with pitch/amplitude curves, inharmonic "bell"
partials, filtered noise. To swap any sound for a real recording, replace the .wav in the Audio
Library asset (or drop a new file in with the same name).
"""
import math, os, random, struct, sys, wave

SR = 44100
TAU = 2 * math.pi
random.seed(7)


def n_samples(seconds):
    return int(SR * seconds)


def osc(duration, freq, amp, shape="sin"):
    """Oscillator with phase accumulation. freq/amp are functions of time (seconds)."""
    out, phase = [], 0.0
    for i in range(n_samples(duration)):
        t = i / SR
        phase += TAU * freq(t) / SR
        if shape == "sin":
            v = math.sin(phase)
        elif shape == "tri":
            v = (2 / math.pi) * math.asin(math.sin(phase))
        elif shape == "saw":
            v = 2 * ((phase / TAU) % 1.0) - 1
        else:
            raise ValueError(shape)
        out.append(v * amp(t) * min(1.0, t / 0.002))   # 2 ms attack avoids clicks
    return out


def bell(freq, duration, decay, gain=1.0, partials=((1, 1.0, 1.0), (2.76, 0.5, 0.6), (5.4, 0.25, 0.35), (8.93, 0.12, 0.2))):
    """Inharmonic additive bell: (frequency ratio, amplitude, decay multiplier) per partial."""
    out = []
    for i in range(n_samples(duration)):
        t = i / SR
        v = sum(a * math.sin(TAU * freq * r * t) * math.exp(-t / (decay * d)) for r, a, d in partials)
        out.append(v * gain * min(1.0, t / 0.002))
    return out


def noise(duration, amp, lowpass=None, highpass=False, sweep=None):
    """White noise with optional one-pole low-pass (fixed `lowpass` coefficient or a `sweep(t)` function)."""
    out, y = [], 0.0
    for i in range(n_samples(duration)):
        t = i / SR
        x = random.uniform(-1, 1)
        a = sweep(t) if sweep else lowpass
        if a is not None:
            y += a * (x - y)
            v = (x - y) if highpass else y
        else:
            v = x
        out.append(v * amp(t))
    return out


def mix(*parts):
    """parts: (offset_seconds, samples)."""
    length = max(int(SR * off) + len(s) for off, s in parts)
    buf = [0.0] * length
    for off, s in parts:
        base = int(SR * off)
        for i, v in enumerate(s):
            buf[base + i] += v
    return buf


def finish(samples, peak=0.8):
    m = max(1e-9, max(abs(v) for v in samples))
    scale = peak / m
    fade = int(SR * 0.008)
    out = []
    for i, v in enumerate(samples):
        v *= scale
        if i >= len(samples) - fade:
            v *= (len(samples) - i) / fade
        out.append(max(-1.0, min(1.0, v)))
    return out


def save(path, samples):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(v * 32767)) for v in samples))


E = math.exp

SOUNDS = {
    # soft pop for buttons
    "ui_click": lambda: mix(
        (0, osc(0.08, lambda t: 520 + 520 * E(-t * 55), lambda t: E(-t / 0.02))),
        (0, noise(0.006, lambda t: 0.25, lowpass=0.5)),
    ),
    # "ka-ding" on a correct tap
    "correct": lambda: mix(
        (0.00, bell(1318.5, 0.5, 0.11, 0.9)),
        (0.06, bell(1760.0, 0.5, 0.12, 0.8)),
    ),
    # low buzz for a wrong tap
    "wrong": lambda: osc(
        0.26,
        lambda t: 150 - 70 * t / 0.26,
        lambda t: max(0.0, 1 - t / 0.26) * (0.65 + 0.35 * math.sin(TAU * 28 * t)),
        shape="saw",
    ),
    # gentle "womp" when a ball is missed
    "missed": lambda: osc(0.24, lambda t: 140 + 220 * E(-t * 9), lambda t: 0.7 * E(-t / 0.1)),
    # line / bingo: sparkling arpeggio into a chord
    "line": lambda: mix(
        (0.00, bell(1046.5, 0.8, 0.22, 0.8)),
        (0.07, bell(1318.5, 0.8, 0.22, 0.8)),
        (0.14, bell(1568.0, 0.8, 0.22, 0.8)),
        (0.21, bell(2093.0, 0.8, 0.25, 0.8)),
        (0.30, bell(1046.5, 0.9, 0.35, 0.5)),
        (0.30, bell(1318.5, 0.9, 0.35, 0.5)),
        (0.30, bell(1568.0, 0.9, 0.35, 0.5)),
    ),
    # generic power-up: rising sweep + sparkle
    "powerup": lambda: mix(
        (0.00, osc(0.3, lambda t: 400 * E(t * 4.8), lambda t: math.sin(math.pi * t / 0.3) * 0.7)),
        (0.16, bell(2093.0, 0.4, 0.1, 0.55)),
        (0.23, bell(2637.0, 0.4, 0.1, 0.5)),
    ),
    # last-seconds countdown tick (woodblock)
    "tick": lambda: mix(
        (0, osc(0.07, lambda t: 1800, lambda t: E(-t / 0.012))),
        (0, osc(0.07, lambda t: 900, lambda t: 0.5 * E(-t / 0.02))),
    ),
    # freeze: icy shimmer
    "freeze": lambda: mix(
        *[(0.0, osc(0.75, (lambda f: (lambda t: f * (1 - 0.1 * t)))(f),
                    lambda t: E(-t / 0.25) * (0.6 + 0.4 * math.sin(TAU * 22 * t)) * 0.5))
          for f in (3136.0, 3951.0, 4699.0)],
        (0.0, noise(0.5, lambda t: E(-t / 0.15) * 0.3, lowpass=0.35, highpass=True)),
    ),
    # shield armed: bright metallic "shing"
    "shield_up": lambda: mix(
        (0.00, osc(0.14, lambda t: 500 + 550 * t / 0.14, lambda t: math.sin(math.pi * t / 0.14) * 0.35)),
        (0.08, bell(698.5, 0.6, 0.2, 0.9, partials=((1, 1.0, 1.0), (2.4, 0.6, 0.7), (4.1, 0.4, 0.5), (6.3, 0.2, 0.3)))),
        (0.08, noise(0.04, lambda t: E(-t / 0.01) * 0.3, lowpass=0.6, highpass=True)),
    ),
    # shield blocked a wrong tap: clang
    "shield_block": lambda: mix(
        (0, bell(311.0, 0.55, 0.16, 1.0,
                 partials=((1, 1.0, 1.0), (2.0, 0.8, 0.7), (3.0, 0.6, 0.5), (4.17, 0.5, 0.4), (5.43, 0.4, 0.3)))),
        (0, noise(0.02, lambda t: E(-t / 0.006) * 0.6, lowpass=0.4)),
    ),
    # reveal next: whoosh then two pings
    "reveal": lambda: mix(
        (0.00, noise(0.3, lambda t: math.sin(math.pi * t / 0.3) * 0.55, sweep=lambda t: 0.03 + 0.5 * t / 0.3)),
        (0.22, bell(1760.0, 0.35, 0.1, 0.7)),
        (0.30, bell(2349.0, 0.4, 0.12, 0.7)),
    ),
    # ───────────── ball call: a throw, a landing, and the history balls hopping along ─────────────
    # whoosh as the new ball is thrown in: airy noise that swells and fades, pitch of the air rising
    "ball_whoosh": lambda: mix(
        (0.00, noise(0.46, lambda t: math.sin(math.pi * t / 0.46) ** 1.5 * 0.7, sweep=lambda t: 0.04 + 0.34 * t / 0.46)),
        (0.00, osc(0.46, lambda t: 260 + 520 * t / 0.46, lambda t: math.sin(math.pi * t / 0.46) * 0.12)),
    ),
    # the ball lands: a soft wooden thump with a tiny glassy click on top
    "ball_thump": lambda: mix(
        (0.00, osc(0.2, lambda t: 150 * E(-t * 6) + 55, lambda t: 0.9 * E(-t / 0.07))),
        (0.00, noise(0.02, lambda t: E(-t / 0.005) * 0.35, lowpass=0.35)),
        (0.012, bell(2093.0, 0.18, 0.04, 0.22)),
    ),
    # an older ball hopping one slot along: a light tick
    "ball_shift": lambda: mix(
        (0, osc(0.06, lambda t: 820 - 220 * t / 0.06, lambda t: E(-t / 0.011) * 0.7)),
        (0, noise(0.008, lambda t: 0.18, lowpass=0.5)),
    ),

    # ───────────── power-ups: each sound says what the power-up does ─────────────
    # freeze: ice cracking over (random glassy crackle) with a cold high shimmer
    "freeze_crackle": lambda: mix(
        *[(0.02 + 0.045 * k + random.uniform(0, 0.02), noise(0.025, lambda t: E(-t / 0.006) * 0.55, lowpass=0.6, highpass=True))
          for k in range(9)],
        (0.00, bell(3136.0, 0.9, 0.35, 0.35, partials=((1, 1.0, 1.0), (1.5, 0.6, 0.8), (2.2, 0.4, 0.6)))),
        (0.12, bell(4186.0, 0.8, 0.3, 0.28, partials=((1, 1.0, 1.0), (1.5, 0.6, 0.8), (2.2, 0.4, 0.6)))),
    ),
    # the freeze wears off: two drips and a warm little drop
    "thaw": lambda: mix(
        (0.00, osc(0.09, lambda t: 1500 - 900 * t / 0.09, lambda t: E(-t / 0.03) * 0.8)),
        (0.16, osc(0.09, lambda t: 1250 - 750 * t / 0.09, lambda t: E(-t / 0.03) * 0.7)),
        (0.32, osc(0.14, lambda t: 700 + 500 * t / 0.14, lambda t: E(-t / 0.05) * 0.6)),
    ),
    # score multiplier: a rising power-up chord, brighter at the top
    "multiplier_on": lambda: mix(
        (0.00, osc(0.34, lambda t: 220 * E(t * 4.4), lambda t: math.sin(math.pi * t / 0.34) * 0.5, shape="saw")),
        (0.14, bell(784.0, 0.6, 0.18, 0.7)),
        (0.22, bell(988.0, 0.6, 0.18, 0.7)),
        (0.30, bell(1175.0, 0.6, 0.2, 0.7)),
        (0.38, bell(1568.0, 0.9, 0.3, 0.9)),
    ),
    # compass: a sonar ping with its echo
    "compass_ping": lambda: mix(
        (0.00, bell(1245.0, 0.9, 0.3, 0.9, partials=((1, 1.0, 1.0), (2.0, 0.35, 0.5)))),
        (0.30, bell(1245.0, 0.9, 0.3, 0.35, partials=((1, 1.0, 1.0), (2.0, 0.35, 0.5)))),
    ),
    # auto mark: a quick zap that ends in a pop
    "automark_zap": lambda: mix(
        (0.00, osc(0.14, lambda t: 2600 * E(-t * 14) + 300, lambda t: E(-t / 0.07) * 0.7, shape="saw")),
        (0.12, osc(0.08, lambda t: 500 + 900 * t / 0.08, lambda t: E(-t / 0.025) * 0.8)),
        (0.12, bell(1976.0, 0.3, 0.07, 0.5)),
    ),
    # free daub: three different bubble pops (one is picked at random, so a run of daubs does not repeat)
    "daub_pop_1": lambda: mix(
        (0, osc(0.08, lambda t: 380 + 700 * t / 0.08, lambda t: E(-t / 0.02) * 0.85)),
        (0, noise(0.01, lambda t: 0.22, lowpass=0.5)),
    ),
    "daub_pop_2": lambda: mix(
        (0, osc(0.08, lambda t: 460 + 820 * t / 0.08, lambda t: E(-t / 0.02) * 0.85)),
        (0, noise(0.01, lambda t: 0.22, lowpass=0.5)),
    ),
    "daub_pop_3": lambda: mix(
        (0, osc(0.08, lambda t: 560 + 940 * t / 0.08, lambda t: E(-t / 0.02) * 0.85)),
        (0, noise(0.01, lambda t: 0.22, lowpass=0.5)),
    ),
    # extra time: clock tick-tock, then a rising chime
    "extra_time": lambda: mix(
        (0.00, osc(0.05, lambda t: 1500, lambda t: E(-t / 0.01) * 0.8)),
        (0.12, osc(0.05, lambda t: 1100, lambda t: E(-t / 0.01) * 0.8)),
        (0.26, bell(1046.5, 0.7, 0.2, 0.7)),
        (0.34, bell(1568.0, 0.8, 0.25, 0.8)),
    ),
    # golden ball: a fast glittering run up the scale
    "golden_chime": lambda: mix(
        *[(0.045 * k, bell(f, 0.6, 0.16, 0.55 + 0.04 * k)) for k, f in enumerate((1318.5, 1568.0, 1760.0, 2093.0, 2349.0, 2637.0, 3136.0))],
        (0.30, bell(1568.0, 1.0, 0.45, 0.45)),
        (0.30, bell(2093.0, 1.0, 0.45, 0.4)),
    ),

    # round over: three descending triangle notes
    "timeup": lambda: mix(
        (0.00, osc(0.3, lambda t: 392.0, lambda t: E(-t / 0.12), shape="tri")),
        (0.20, osc(0.3, lambda t: 329.6, lambda t: E(-t / 0.12), shape="tri")),
        (0.40, osc(0.45, lambda t: 261.6, lambda t: E(-t / 0.18), shape="tri")),
    ),
}


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Audio", "Generated")
    os.makedirs(out_dir, exist_ok=True)
    for name, build in SOUNDS.items():
        samples = finish(build())
        path = os.path.join(out_dir, name + ".wav")
        save(path, samples)
        print(f"{name:14s} {len(samples) / SR:5.2f}s -> {os.path.normpath(path)}")


if __name__ == "__main__":
    main()
