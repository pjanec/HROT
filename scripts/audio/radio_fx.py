"""Make a clean voice clip (a TTS render) sound like a squad radio transmission - automatically, no hand editing.

    python scripts/audio/radio_fx.py in.wav out.wav [--preset vhf|hf|intercom] [--seed N] [--no-squelch]

The chain (every number a preset field, below):
  key-up   a short click + the carrier opening (a few ms of hiss rising)
  voice    band-pass (the radio's 300..3000 Hz) -> a presence lift -> a fast compressor (radios run hot) -> soft clipping
           -> a mild sample-rate crush (the vocoder's grit) -> the channel hiss under it, slowly wandering; rare short fades
  key-down the SQUELCH TAIL: a burst of band-limited noise ("kshh") as the receiver's squelch closes
Everything is generated here - no pack clip is needed for the click or the squelch.
"""
import argparse, numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, resample_poly

SR = 48000
PRESETS = {
    # a squad / platoon VHF set: clear, narrow, a little hiss, a crisp squelch tail
    "vhf": dict(lo=320, hi=3100, presence_hz=1900, presence_db=5, comp_db=14, drive=2.2, crush_hz=11025,
                hiss_db=-34, hiss_wander_db=4, fades=0.0, keyup_ms=70, tail_ms=170, tail_db=-1),
    # long range HF to a higher HQ: narrower, noisier, fading
    "hf": dict(lo=380, hi=2600, presence_db=4, presence_hz=1700, comp_db=16, drive=2.8, crush_hz=8000,
               hiss_db=-26, hiss_wander_db=7, fades=0.25, keyup_ms=90, tail_ms=200, tail_db=0),
    # the vehicle intercom: wider, almost no hiss, no squelch tail
    "intercom": dict(lo=200, hi=4200, presence_hz=2200, presence_db=3, comp_db=10, drive=1.6, crush_hz=16000,
                     hiss_db=-48, hiss_wander_db=2, fades=0.0, keyup_ms=0, tail_ms=0, tail_db=-60),
}

def _bp(x, lo, hi, order=4):
    return sosfilt(butter(order, [lo, hi], btype="band", fs=SR, output="sos"), x)

def _peak(x, f, db, q=1.0):
    # a presence lift: add a band-passed copy (a simple, stable peaking shelf)
    bw = f / q
    return x + (10 ** (db / 20) - 1) * _bp(x, f - bw / 2, f + bw / 2, 2)

def _compress(x, amount_db, attack_ms=2, release_ms=60):
    a, r = np.exp(-1 / (SR * attack_ms / 1000)), np.exp(-1 / (SR * release_ms / 1000))
    env = np.zeros_like(x); e = 0.0
    ax = np.abs(x)
    for i in range(len(x)):                       # fine for clip-length offline work
        v = ax[i]; e = a * e + (1 - a) * v if v > e else r * e + (1 - r) * v; env[i] = e
    ref = np.percentile(env[env > 1e-6], 95) if (env > 1e-6).any() else 1.0
    lvl = 20 * np.log10(env / ref + 1e-9)
    thr = -amount_db
    gain_db = np.where(lvl > thr, (thr - lvl) * 0.8, 0.0) + amount_db * 0.8   # ratio 5:1 above the threshold, make-up gain
    return x * 10 ** (gain_db / 20)

def _hiss(n, rng, db, wander_db):
    h = _bp(rng.standard_normal(n), 300, 2200, 3)   # a dull hiss (heard 2026-12-12: the brighter 400-4200 one was "too high pitch")
    h /= h.std() + 1e-12
    w = np.interp(np.arange(n), np.linspace(0, n, max(2, n // (SR // 4))), rng.normal(0, wander_db / 2, max(2, n // (SR // 4))))
    return h * 10 ** ((db + w) / 20)

def transmit(voice, preset="vhf", seed=1, squelch=True):
    P = PRESETS[preset]; rng = np.random.default_rng(seed)
    v = voice / (np.abs(voice).max() + 1e-9)
    v = _bp(v, P["lo"], P["hi"])
    v = _peak(v, P["presence_hz"], P["presence_db"])
    v = _compress(v, P["comp_db"])
    v = np.tanh(P["drive"] * v / (np.abs(v).max() + 1e-9)) / np.tanh(P["drive"])
    if P["crush_hz"] < SR / 2:                       # the vocoder's grit: down without a good filter, back up
        k = int(round(SR / P["crush_hz"])); v = np.repeat(v[::k], k)[:len(v)]
        v = sosfilt(butter(8, P["hi"] * 1.1, btype="low", fs=SR, output="sos"), _bp(v, P["lo"], P["hi"], 4))   # the radio's band only
    if P["fades"] > 0:                               # HF: slow fading
        n = len(v); t = np.arange(n) / SR
        v *= 1 - P["fades"] * (0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(0.3, 0.8) * t + rng.uniform(0, 6.3)))
    ku, tl = int(P["keyup_ms"] / 1000 * SR), int(P["tail_ms"] / 1000 * SR) if squelch else 0
    n = ku + len(v) + tl
    out = np.zeros(n)
    out[ku:ku + len(v)] += 0.8 * v
    out += _hiss(n, rng, P["hiss_db"], P["hiss_wander_db"]) * (np.arange(n) < ku + len(v))   # the carrier is up while keyed
    if ku:                                           # key-up: a click and the carrier opening
        c = int(0.004 * SR); out[:c] += 0.5 * rng.standard_normal(c) * np.exp(-np.arange(c) / (c / 5))
        out[:ku] *= np.linspace(0.2, 1, ku)
    if tl:                                           # key-down: the squelch tail ("kshh")
        # heard 2026-12-12: a soft decaying "kshh" was "too soft, need something sharper" => the hard squelch burst of a real set:
        # an instant, LOUD, bright, flat roar of open-receiver noise, cut off abruptly with a click as the squelch shuts
        s = _bp(rng.standard_normal(tl), 600, 6500, 4); s = np.tanh(2.5 * s / (np.abs(s).max() + 1e-9))   # clipped: a hard, dense roar
        a, r = int(0.0015 * SR), int(0.004 * SR)
        env = np.ones(tl); env[:a] = np.linspace(0, 1, a); env[-r:] = np.linspace(1, 0, r)
        env *= 1 - 0.25 * np.arange(tl) / tl                                                             # barely falls: no fade-out
        out[ku + len(v):] += 10 ** (P["tail_db"] / 20) * s * env
        c = int(0.003 * SR); k = ku + len(v) + tl - r                                                      # the squelch shutting: a click
        out[k:k + c] += 0.6 * np.sign(rng.standard_normal()) * np.exp(-np.arange(min(c, n - k)) / (c / 4))
    return out / (np.abs(out).max() + 1e-9) * 0.89

def load_mono48(path):
    sr, x = wavfile.read(path)
    x = x.astype(np.float64) / (32768.0 if x.dtype == np.int16 else 2 ** 31 if x.dtype == np.int32 else 1.0)
    if x.ndim > 1: x = x.mean(1)
    if sr != SR:
        from math import gcd
        g = gcd(SR, sr); x = resample_poly(x, SR // g, sr // g)
    return x

if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("inp"); ap.add_argument("out")
    ap.add_argument("--preset", default="vhf", choices=list(PRESETS)); ap.add_argument("--seed", type=int, default=1)
    ap.add_argument("--no-squelch", action="store_true")
    a = ap.parse_args()
    y = transmit(load_mono48(a.inp), a.preset, a.seed, not a.no_squelch)
    wavfile.write(a.out, SR, (y * 32767).astype(np.int16))
