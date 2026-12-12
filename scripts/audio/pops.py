# POPS - the sparse clicks of a texture (wood fire crackle): random times (Poisson), each a short noise burst with a measured spectrum,
# decay and loudness spread. measure() also returns the RESIDUAL (the clicks pulled down to the bed), which the texture model then measures,
# so the bed and the pops are not counted twice. Loudness is relative to the bed's own 1-12 kHz level, so render() calibrates on the bed it is given.
import numpy as np
from scipy.signal import butter, sosfilt, sosfiltfilt, medfilt
SR = 48000; F = [25 * 2 ** (k / 3) for k in range(30)]
HP = butter(4, [1000, 12000], btype="band", fs=SR, output="sos")


def _bsos(f): return butter(3, [f * 2 ** (-1 / 6), min(f * 2 ** (1 / 6), SR / 2 * .95)], btype="band", fs=SR, output="sos")


def _env_db(y):
    ms = SR // 1000; n = len(y) // ms; return 10 * np.log10(np.mean(y[:n * ms].reshape(n, ms) ** 2, 1) + 1e-16)


def measure(x, thr_db=9.0):
    h = sosfiltfilt(HP, x); e = _env_db(h); bed = medfilt(e, 201); ex = e - bed
    idx = [i for i in range(2, len(ex) - 2) if ex[i] > thr_db and ex[i] == ex[i - 2:i + 3].max()]
    if not idx: return None, x
    spec, dec, exc = [], [], []
    g = np.ones(len(x)); ms = SR // 1000
    for i in idx:
        k = int(np.argmax(ex[i:i + 60] < ex[i] - 10)) or 60; dec.append(k); exc.append(ex[i])
        w = x[max(0, (i - 1) * ms):(i + 12) * ms]
        spec.append([10 * np.log10(np.mean(sosfilt(_bsos(f), w) ** 2) + 1e-16) for f in F])
        a, b = max(0, (i - 1) * ms), min(len(x), (i + k + 2) * ms)   # pull the click down to the bed
        g[a:b] = np.minimum(g[a:b], 10 ** (-ex[i] / 20))
    S = np.array(spec); S -= S.max(1, keepdims=True); res = x * sosfiltfilt(butter(1, 400, fs=SR, output="sos"), g)
    bed_db = float(10 * np.log10(np.mean(sosfiltfilt(HP, res) ** 2) + 1e-16))
    return {"rate_hz": round(len(idx) / (len(x) / SR), 2), "excess_db": [round(float(np.mean(exc)), 1), round(float(np.std(exc)), 1)],
            "excess_max_db": round(float(np.max(exc)), 1), "decay_ms": [round(float(np.median(dec)), 1), round(float(np.std(dec)), 1)],
            "spec_db": [round(float(v), 1) for v in np.median(S, 0)], "bed_db": round(bed_db, 1),
            "gain_db": round(float(10 * np.log10(np.mean(sosfiltfilt(HP, x) ** 2) / np.mean(sosfiltfilt(HP, res) ** 2))), 2),
            "band_gain_db": [round(float(10 * np.log10(np.mean(sosfiltfilt(_bsos(f), x) ** 2) / (np.mean(sosfiltfilt(_bsos(f), res) ** 2) + 1e-30))), 2) for f in F]}, res


def render(P, bed, seed=1):
    """bed: the rendered texture. The pops' relative loudness is the measured spread; the whole pop track is then scaled so it raises the
    bed's 1-12 kHz energy by the measured gain_db (calibrating each pop against the bed overshot by 4 dB)"""
    rng = np.random.default_rng(seed + 4111); L = len(bed); y = np.zeros(L)
    ref = np.sqrt(np.mean(sosfilt(HP, bed) ** 2))   # rms of the bed in the click band
    t = 0.0; n = int(0.04 * SR)
    shape = sum(sosfilt(_bsos(f), rng.standard_normal(n)) * 10 ** (d / 20) for f, d in zip(F, P["spec_db"]) if d > -40)
    while True:
        t += rng.exponential(1 / P["rate_hz"])
        i = int(t * SR)
        if i >= L - n: break
        exc = min(rng.normal(*P["excess_db"]), P["excess_max_db"] + 3)
        dec = max(1.0, rng.normal(*P["decay_ms"])) / 1000
        tt = np.arange(n) / SR; env = np.exp(-tt / (dec / 2.3)) * np.minimum(1, tt / 0.0003)
        b = np.roll(shape, rng.integers(0, n)) * env
        hb = sosfilt(HP, b); pk = np.sqrt(np.max(np.convolve(hb ** 2, np.ones(48) / 48, "same")))
        y[i:i + n] += b / (pk + 1e-12) * ref * 10 ** (exc / 20)
    if "band_gain_db" in P:   # per 1/3-octave band: the pops raise the bed by exactly the measured gain (the clicks' woody body included)
        z = np.zeros(L)
        for f, g in zip(F, P["band_gain_db"]):
            if g < 0.05: continue
            yb = sosfilt(_bsos(f), y); eb = np.mean(sosfilt(_bsos(f), bed) ** 2)
            z += yb * np.sqrt(eb * (10 ** (g / 10) - 1) / (np.mean(yb ** 2) + 1e-30))
        y = z
    elif "gain_db" in P:
        eb, ep = np.mean(sosfilt(HP, bed) ** 2), np.mean(sosfilt(HP, y) ** 2)
        y *= np.sqrt(eb * (10 ** (P["gain_db"] / 10) - 1) / (ep + 1e-30))
    return bed + y
