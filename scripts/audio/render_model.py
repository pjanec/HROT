"""Render any model in scripts/audio/models/ to a WAV: the reference renderer, and the spec the HROT C# port must match.
   python render_model.py <model.json> <out.wav> [--rounds N] [--secs S] [--seed K]
   kinds: auto (automatic fire, N rounds + the tail) | single (one shot / blast) | engine (a loop, S seconds) | voice (an animal's calls) | jet (jet.py presets)"""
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
        y, _ = drive.drive(v2.render(mm, seed), v2.SR, M["crest_db"]); return y
    if k == "engine":
        import engine_texture; return engine_texture.render(M, secs, seed)
    if k == "voice":
        import voice
        from scipy.signal import resample_poly
        parts = []
        for i, fr in enumerate(M["calls"]):
            y = voice.render_call(fr, seed=seed + i, rough=M["rough"])
            if M.get("eq_db"): y = voice.eq_apply(y, M["eq_db"])
            parts += [y / (np.abs(y).max() + 1e-9), np.zeros(int(.25 * voice.FS))]
        return resample_poly(np.concatenate(parts), 3, 1)
    raise ValueError(k)
if __name__ == "__main__":
    ap = argparse.ArgumentParser(); ap.add_argument("model"); ap.add_argument("out"); ap.add_argument("--rounds", type=int, default=8); ap.add_argument("--secs", type=float, default=6.0); ap.add_argument("--seed", type=int, default=1)
    a = ap.parse_args(); y = render(json.load(open(a.model)), a.rounds, a.secs, a.seed); y = y / (np.abs(y).max() + 1e-9) * 0.89
    wavfile.write(a.out, SR, (y * 32767).astype(np.int16))
