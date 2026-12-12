# RINGS - the modal part of an impact (glass, metal): narrow spectral peaks that ring and decay. Each ring = frequency, level, start, decay;
# rendered as a decaying sine (a fresh phase and a small detune per variant). measure() also returns the RESIDUAL (the recording minus its
# rings), which the band-noise model (v2 / param_single) then measures - so the noise model never tries to make the tones.
import numpy as np
from scipy.signal import butter, sosfiltfilt, hilbert, medfilt
SR = 48000


def _peaks(x, sr, o, lo=500, hi=16000, prom=12.0, most=10):
    found = []
    for a, b in ((0.0, 0.05), (0.03, 0.3)):
        s = x[o + int(a * sr):o + int(b * sr)]
        if len(s) < 256: continue
        n = 1 << 15; S = 20 * np.log10(np.abs(np.fft.rfft(s * np.hanning(len(s)), n)) + 1e-9); f = np.fft.rfftfreq(n, 1 / sr)
        pr = S - medfilt(S, 81); k = (f > lo) & (f < hi)
        for j in np.argsort(-np.where(k, pr, -99))[:60]:
            if pr[j] < prom: break
            if all(abs(f[j] - g) > max(30, 0.015 * g) for g, _ in found): found.append((float(f[j]), float(pr[j])))
    return sorted(found, key=lambda t: -t[1])[:most]


def measure(x, sr, onset):
    """x normalised to peak 1; onset = sample index the noise model calls 0 (its onset minus pre). -> (rings, residual)"""
    r = x.copy(); out = []
    for f0, pr in _peaks(x, sr, onset):
        w = max(25.0, 0.01 * f0)
        y = sosfiltfilt(butter(2, [f0 - w, f0 + w], btype="band", fs=sr, output="sos"), x)
        e = np.abs(hilbert(y)); i0 = int(np.argmax(e)); A = float(e[i0])
        tail = 20 * np.log10(e[i0:] / A + 1e-9); k = int(np.argmax(tail < -30)) or len(tail)
        t = np.arange(k) / sr
        tau = float(-1 / np.polyfit(t, np.log(np.maximum(e[i0:i0 + k] / A, 1e-6)), 1)[0]) if k > 50 else 0.01
        out.append({"f": round(f0, 1), "amp": round(A, 4), "t0_ms": round((i0 - onset) / sr * 1000, 1), "tau_ms": round(min(max(tau, 0.002), 3.0) * 1000, 1),
                    "prom_db": round(pr, 1)})
        r = r - y
    return out, r


def render(rings, L, seed=1, detune=0.01):
    rng = np.random.default_rng(seed + 977); t = np.arange(L) / SR; y = np.zeros(L)
    for g in rings:
        f = g["f"] * (1 + rng.uniform(-detune, detune)); t0 = max(0.0, g["t0_ms"] / 1000); tau = g["tau_ms"] / 1000
        tt = t - t0; env = np.where(tt >= 0, np.exp(-np.maximum(tt, 0) / tau), 0.0) * np.minimum(1, np.maximum(tt, 0) / 0.0005)
        y += g["amp"] * env * np.sin(2 * np.pi * f * tt + rng.uniform(0, 2 * np.pi))
    return y
