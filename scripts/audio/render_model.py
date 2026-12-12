"""Render any model in scripts/audio/models/ to a WAV: the reference renderer, and the spec the HROT C# port must match.
   python render_model.py <model.json> <out.wav> [--rounds N] [--secs S] [--seed K]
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
if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("model"); ap.add_argument("out"); ap.add_argument("--rounds", type=int, default=8); ap.add_argument("--secs", type=float, default=6.0); ap.add_argument("--seed", type=int, default=1)
    a = ap.parse_args(); y = render(json.load(open(a.model)), a.rounds, a.secs, a.seed); y = y / (np.abs(y).max() + 1e-9) * 0.89
    wavfile.write(a.out, SR, (y * 32767).astype(np.int16))
