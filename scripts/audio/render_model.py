"""Render any model in assets/audio/models/ to a WAV: the reference renderer, and the spec the HROT C# port must match.
   python render_model.py <model.json> <out.wav> [--rounds N] [--secs S] [--seed K]
   python render_model.py <model.json> --bands <out.json> [--seeds N]    (the numbers the C# port's rails compare with: 1/3-octave band POWER per frame, in dB, mean power over N seeds — NO audio is written)
   kinds: auto (automatic fire, N rounds + the tail) | single (one shot / blast / footstep / glass; optional rings = the modal part) | engine (a loop, S seconds; optional pops = sparse clicks) | burst (a flamethrower: ignition + held texture + cut-off, S seconds) | voice (an animal's calls) | jet (jet.py presets)"""
import sys, os, json, argparse, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from scipy.io import wavfile
SR = 48000
def render(M, rounds=8, secs=6.0, seed=1):
    k = M["kind"]
    if k == "auto":
        import v2auto, param
        m = {"src": M["src"], "spacing": M["spacing"], "jitter": M["jitter"], "pre_ms": M["pre_ms"], "W": M["W"], "rough": M["rough"], "tail_step_ms": M["tail_step_ms"], "f": M["f"]}
        m["round"], m["tail"] = param.to_tables(M, M["n_tail"])
        return v2auto.render(m, rounds, seed)
    if k == "single":
        import v2, param_single, drive, texture
        m = {"src": M["src"], "pre_ms": M["pre_ms"], "step_ms": M["step_ms"], "att_ms": M["att_ms"], "f": M["f"], "rough": M["rough"], "crest_db": M["crest_db"],
             "att": [[0.0] * (M["pre_ms"] + M["att_ms"])] * 30, "env": [[0.0] * M["n_env"]] * 30}
        mm = param_single.to_v2(M, m)
        if M.get("texture"): mm["env"] = texture.apply(np.array(mm["env"]), M["texture"], seed).tolist()
        y = v2.render(mm, seed)
        if M.get("rings"):   # the modal part (glass, metal): decaying sines over the band noise, at the measured balance
            import rings; y = y / 0.89 * M["noise_peak"] + rings.render(M["rings"], len(y), seed)
        y, _ = drive.drive(y, v2.SR, M["crest_db"]); return y
    if k == "engine":
        import engine_texture; y = engine_texture.render(M, secs, seed)
        if M.get("pops"): import pops; y = pops.render(M["pops"], y, seed)   # the sparse clicks (a wood fire)
        return y
    if k == "voice":
        import voice
        from scipy.signal import resample_poly
        parts = []
        for i, fr in enumerate(M["calls"]):
            y = voice.render_call(fr, seed=seed + i, rough=M["rough"])
            if M.get("eq_db"): y = voice.eq_apply(y, M["eq_db"])
            parts += [y / (np.abs(y).max() + 1e-9), np.zeros(int(.25 * voice.FS))]
        return resample_poly(np.concatenate(parts), 3, 1)
    if k == "burst":   # a sustained jet (the flamethrower): the ignition shot, then the held texture (crossfaded), then the cut-off
        ig = render(M["ignition"], seed=seed); n = int(secs * SR); xf = int(M["xfade_s"] * SR); a = int(M["ign_s"] * SR)
        h = render(M["hold"], secs=max(secs - M["ign_s"], 0.5) + M["xfade_s"] + 1.0, seed=seed)
        r = lambda y: float(np.sqrt(np.mean(y ** 2)) + 1e-12)
        h = h / r(h) * r(ig[:a]) * 10 ** (M["hold_db"] / 20)
        y = np.zeros(n + SR); y[:len(ig)] += ig[:n + SR] * np.concatenate([np.ones(max(0, a - xf)), np.linspace(1, 0, xf), np.zeros(max(0, len(ig) - a))])[:len(ig)][:n + SR]
        m = min(len(h), len(y) - (a - xf)); y[a - xf:a - xf + m] += h[:m] * np.concatenate([np.linspace(0, 1, xf), np.ones(m - xf)])
        t = np.arange(len(y)) / SR - secs; y *= np.where(t > 0, 10 ** (M["cutoff_db_per_s"] * np.maximum(t, 0) / 20), 1.0)
        return y[:n + int(0.8 * SR)]
    raise ValueError(k)
FR, HOP = 4096, 2048
def band_power(y, sr=SR):
    """The mean POWER per 1/3-octave band per frame (Hann 4096 periodic, hop 2048, bins [f*2^-1/6, f*2^1/6)); a sine of amplitude 1 = 0.5. Same definition as ModelDsp.BandPower in C#."""
    import math
    nfr = max(1, (len(y) - FR) // HOP + 1); win = 0.5 - 0.5 * np.cos(2 * np.pi * np.arange(FR) / FR); wsum = win.sum(); bin_hz = sr / FR
    out = np.zeros((nfr, 30))
    for f in range(nfr):
        seg = np.zeros(FR); part = y[f * HOP:f * HOP + FR]; seg[:len(part)] = part
        p = np.abs(np.fft.rfft(seg * win)) ** 2
        for b in range(30):
            c = 25.0 * 2 ** (b / 3.0); k0 = math.ceil(c * 2 ** (-1 / 6) / bin_hz); k1 = math.ceil(c * 2 ** (1 / 6) / bin_hz)
            if k1 - k0 < 2 or k1 > FR // 2: continue
            out[f, b] = 2 * p[k0:k1].sum() / wsum ** 2
    return out
def bands_json(M, seeds):
    ys = [render(M, seed=s) for s in range(1, seeds + 1)]; ys = [y / (np.abs(y).max() + 1e-9) * 0.89 for y in ys]; ps = [band_power(y) for y in ys]; n = min(len(p) for p in ps)
    mean = np.mean([p[:n] for p in ps], axis=0)
    return {"model": M.get("src", ""), "kind": M["kind"], "sr": SR, "frame": FR, "hop": HOP, "seeds": seeds, "samples": [len(y) for y in ys],
            "centres_hz": [round(25.0 * 2 ** (b / 3.0), 2) for b in range(30)], "power_db": [[round(float(10 * np.log10(v + 1e-12)), 1) for v in row] for row in mean]}
if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("model"); ap.add_argument("out", nargs="?"); ap.add_argument("--bands"); ap.add_argument("--seeds", type=int, default=4); ap.add_argument("--rounds", type=int, default=8); ap.add_argument("--secs", type=float, default=6.0); ap.add_argument("--seed", type=int, default=1)
    a = ap.parse_args()
    if a.bands: json.dump(bands_json(json.load(open(a.model)), a.seeds), open(a.bands, "w"), separators=(",", ":")); sys.exit(0)
    y = render(json.load(open(a.model)), a.rounds, a.secs, a.seed); y = y / (np.abs(y).max() + 1e-9) * 0.89
    wavfile.write(a.out, SR, (y * 32767).astype(np.int16))
