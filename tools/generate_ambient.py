#!/usr/bin/env python3
"""Generate a looping aquarium ambient sound (water flow + bubbles).

No external samples: filtered noise for the water, random sine-chirp
"blips" for bubbles. The loop seam is hidden with an equal-power
crossfade of the tail into the head.

Usage: python3 generate_ambient.py [output.wav]
Requires: numpy
"""
import sys
import wave

import numpy as np

SAMPLE_RATE = 44100
DURATION_SEC = 30.0
SEED = 20261211


def filtered_noise(rng, n, low_hz, high_hz):
    """Band-limited noise via FFT shaping."""
    white = rng.standard_normal(n)
    spectrum = np.fft.rfft(white)
    freqs = np.fft.rfftfreq(n, d=1.0 / SAMPLE_RATE)
    # Smooth band-pass: 1/f rolloff above low_hz, cut below low_hz.
    shape = np.zeros_like(freqs)
    audible = freqs >= low_hz
    shape[audible] = (low_hz / np.maximum(freqs[audible], low_hz)) ** 0.7
    shape[freqs > high_hz] *= np.exp(-(freqs[freqs > high_hz] - high_hz) / 800.0)
    shaped = np.fft.irfft(spectrum * shape, n=n)
    return shaped / (np.max(np.abs(shaped)) + 1e-9)


def add_bubble(track, rng):
    """Add one bubble blip: a short sine chirp sweeping upward."""
    start = int(rng.uniform(0, len(track) - SAMPLE_RATE))
    dur = rng.uniform(0.05, 0.16)
    n = int(dur * SAMPLE_RATE)
    t = np.arange(n) / SAMPLE_RATE
    f0 = rng.uniform(500, 1100)
    f1 = f0 * rng.uniform(1.4, 2.2)
    freq = f0 + (f1 - f0) * (t / dur)
    phase = 2 * np.pi * np.cumsum(freq) / SAMPLE_RATE
    envelope = np.sin(np.pi * t / dur) ** 1.5
    amp = rng.uniform(0.02, 0.09)
    track[start:start + n] += np.sin(phase) * envelope * amp


def make_channel(rng, n):
    water = filtered_noise(rng, n, low_hz=120, high_hz=2400) * 0.32
    # Slow amplitude swell so it feels alive.
    t = np.arange(n) / SAMPLE_RATE
    swell = 0.85 + 0.15 * np.sin(2 * np.pi * 0.05 * t + rng.uniform(0, 6.28))
    track = water * swell
    for _ in range(int(DURATION_SEC * 2.2)):
        add_bubble(track, rng)
    return track


def crossfade_loop(track, fade_sec=2.0):
    """Blend the tail into the head so the loop point is inaudible."""
    fade = int(fade_sec * SAMPLE_RATE)
    head = track[:fade].copy()
    tail = track[-fade:].copy()
    w = np.linspace(0.0, 1.0, fade)
    # Equal-power crossfade.
    track[:fade] = head * np.sin(w * np.pi / 2) + tail * np.cos(w * np.pi / 2)
    return track[:-fade]


def main():
    out_path = sys.argv[1] if len(sys.argv) > 1 else "aquarium_ambient.wav"
    rng = np.random.default_rng(SEED)
    n = int(DURATION_SEC * SAMPLE_RATE) + int(2.0 * SAMPLE_RATE)

    left = crossfade_loop(make_channel(rng, n))
    right = crossfade_loop(make_channel(rng, n))

    stereo = np.stack([left, right], axis=1)
    peak = np.max(np.abs(stereo))
    if peak > 0:
        stereo *= 0.75 / peak
    pcm = (stereo * 32767).astype(np.int16)

    with wave.open(out_path, "wb") as wav:
        wav.setnchannels(2)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(pcm.tobytes())

    print(f"wrote {out_path}: {len(pcm) / SAMPLE_RATE:.1f}s stereo {SAMPLE_RATE}Hz, peak {peak:.3f}")


if __name__ == "__main__":
    main()
