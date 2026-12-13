"""Measure the foley / weather sounds the Unreal client plays into models (user 2026-12-12: "convert to procedural synthetized sounds also the
currently used sound of footsteps, glass breaking, flames, flamethrower"). Wind and thunder were tried the same day and judged "unusable"
(the user) - removed; the texture's mb_lo (slow gusts) and param_single's long knots stay as general options.

    python measure_foley.py <out dir> [name ...]        (no names = all)

Writes <name>.json (a model for render_model.py) and pair_<name>.wav (the original(s), a beep, the model's renders) into <out dir>.
  single  - footsteps (6 surfaces x 4 takes), glass breaks (3 takes, + rings): v2 -> param_single,
            the drive matched to the original's crest, a texture when the knot curve smooths the original's swings away
  engine  - (the texture model) the fire crackle (+ pops)
  burst   - the flamethrower from the pack's whole bursts: ignition + held jet + cut-off
The recordings stay local (D:/Work/Unreal/sounds, the purchased packs); only the numbers are kept."""
import sys, os, json, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from scipy.io import wavfile
from lib import load
import v2, param_single, drive, texture, engine_texture, crest_lib, rings, pops
SR = 48000
C = "D:/Work/Unreal/sounds/"
SURF = ("dirt", "street", "mud", "sand", "metal", "glass")
# name: (takes, what, texture, rings) - rings = the modal part (glass, metal) measured first, the band noise from what is left
SINGLES = {**{f"foot_{s}": ([f"military_cut/foot/{s}_{i:02d}.wav" for i in range(1, 5)], f"footstep on {s}", False, s in ("metal", "glass")) for s in SURF},
           "glass_break": ([f"hrot_cut/hit/glass_{i:02d}.wav" for i in range(1, 4)], "glass breaking (a round through a pane, a pane shattering)", True, True)}
# name: (loop, seconds, slowest modulation Hz, tile, what, pops) - pops = the sparse clicks measured first, the texture from what is left
TEXTURES = {"fire_crackle": ("hrot_cut/scene/fire_crackle.wav", 10, 0.25, 1, "a fire (crackling wood)", True),
            "flame_roar": ("military_cut/scene/flame_roar.wav", 2.5, 0.25, 4, "the steady 2.5 s flamethrower loop Unreal plays (superseded by the bursts below)", False)}



def beep(): return 0.2 * np.sin(2 * np.pi * 1000 * np.arange(int(.12 * SR)) / SR)
def gap(s=0.6): return np.zeros(int(s * SR))
def wr(p, y): wavfile.write(p, SR, (np.clip(y, -1, 1) * 32767).astype(np.int16))


def single(path, what, tex, out, name, ring=False):
    x, _ = load(path); secs = len(x) / SR - 0.06; crest = round(crest_lib.orig_crest(path), 1); R = None; src = path
    if ring:
        pad = int(.05 * SR); x2 = np.concatenate([np.zeros(pad), x / np.abs(x).max()]); o = v2.onset(x2, SR); pre = 5 * SR // 1000
        R, res = rings.measure(x2, SR, o - pre)
        o_r = v2.onset(np.concatenate([np.zeros(pad), res / np.abs(res).max()]), SR) - pad   # the residual's own onset (v2.measure pads again)
        for g in R: g["t0_ms"] = round(g["t0_ms"] + (o - pad - o_r) / SR * 1000, 1)
        src = f"{out}/_res_{name}.wav"; wr(src, res[pad:] / np.abs(res).max() * 0.89); noise_peak = float(np.abs(res).max())
    m = v2.measure(src, secs); m["crest_db"] = crest; m["src"] = path.split("/")[-1]
    P = param_single.distil(m)
    M = {"src": m["src"], "pre_ms": m["pre_ms"], "knots_ms": P["knots_ms"], "bands": P["bands"], "rough": m["rough"], "crest_db": m["crest_db"],
         "kind": "single", "what": what, "step_ms": m["step_ms"], "att_ms": m["att_ms"], "n_env": len(m["env"][0]), "f": m["f"]}
    if R is not None: M["rings"] = R; M["noise_peak"] = round(noise_peak, 4)
    if tex:   # the swings the knot curve smooths away (shards, crackle): measured against the knot model's own render
        mm = param_single.to_v2(P, m); syn = f"{out}/_knot_{name}.wav"; wr(syn, v2.render(mm, 1))
        M["texture"] = texture.measure(src, syn, m, P, np.array(mm["env"])); os.remove(syn)
    if src != path: os.remove(src)
    return M, x


def run_singles(out, names):
    import render_model
    for nm, (paths, what, tex, ring) in SINGLES.items():
        if names and nm not in names: continue
        A, B = [], []
        for i, p in enumerate(paths, 1):
            M, x = single(C + p, what, tex, out, f"{nm}_{i}", ring)
            json.dump(M, open(f"{out}/{nm}_{i:02d}.json", "w"))
            y = render_model.render(M, seed=i)
            A += [x / np.abs(x).max() * 0.89, gap(0.4)]; B += [y / np.abs(y).max() * 0.89, gap(0.4)]
            print(f"{nm}_{i:02d}: crest {M['crest_db']} dB{', texture' if 'texture' in M else ''}{', rings ' + str([int(g['f']) for g in M['rings']]) if 'rings' in M else ''}")
        wr(f"{out}/pair_{nm}.wav", np.concatenate(A + [beep(), gap()] + B))


def run_textures(out, names):
    import render_model
    for nm, (p, secs, lo, tile, what, pop) in TEXTURES.items():
        if names and nm not in names: continue
        x, sr = load(C + p); assert sr == SR
        xa = np.tile(x, tile)   # a short seamless loop is tiled so the analysis has room (it drops 1 s at each end)
        Pp = None
        if pop: Pp, xa = pops.measure(xa)
        M = engine_texture.analyse(C + p, secs * tile, lo, xa, rhythm=not (nm.startswith("wind") or nm.startswith("fire"))); M["kind"] = "engine"; M["what"] = what
        if Pp: M["pops"] = Pp
        json.dump(M, open(f"{out}/{nm}.json", "w"))
        n = min(len(x), 8 * SR); s = render_model.render(M, secs=n / SR); xs = x[:n]
        s = s / np.sqrt(np.mean(s ** 2)) * np.sqrt(np.mean(xs ** 2)); pk = max(np.abs(s).max(), np.abs(xs).max())
        wr(f"{out}/pair_{nm}.wav", np.concatenate([xs / pk * 0.89, gap(), beep(), gap(), s / pk * 0.89]))
        P = M["periodic"]
        print(f"{nm}: rhythm {P['f'] if P else '-'} Hz, tones {[t[0] for t in M['tones']][:5]}{', pops ' + str(Pp['rate_hz']) + '/s' if Pp else ''}")


# THE FLAMETHROWER (user 2026-12-12: "when the flamethrower blasts the fire, that's pretty different sound"): Unreal loops the STEADIEST 2.5 s of the
# pack's "Flamethrower burst" - the surges are gone from that window. Modelled from the WHOLE bursts instead: the ignition (single), the jet held
# (texture over 6-8 s, its 0.5-2 Hz surges kept) and the cut-off (its measured decay).
FLAME_DIR = "military_raw/Military Warfare SFX Pack/Weapons/Flamethrower/"
FLAMES = {"flamethrower_1": "FIREBrst_Flamethrower burst_GfxSounds_MilitaryWarfare.wav", "flamethrower_5": "FIREBrst_Flamethrower burst 5_GfxSounds_MilitaryWarfare.wav",
          "flamethrower_3": "FIREBrst_Flamethrower burst 3_GfxSounds_MilitaryWarfare.wav"}
IGN = 0.6   # s of ignition modelled as a single shot


def live(x):
    hop = SR // 20; e = 10 * np.log10(np.array([np.mean(x[i:i + hop] ** 2) for i in range(0, len(x) - hop, hop)]) + 1e-14); e -= e.max()
    return int(np.argmax(e > -20)) * hop, (len(e) - int(np.argmax(e[::-1] > -20))) * hop, e


def run_flames(out, names):
    import render_model
    for nm, f in FLAMES.items():
        if names and nm not in names: continue
        p = C + FLAME_DIR + f; x, _ = load(p); x = x / np.abs(x).max(); a, b, e = live(x)
        ign, _ = single(p, "flamethrower ignition", True, out, nm + "_ign")
        hold = x[a + int(1.0 * SR):b - int(0.4 * SR)]
        T = engine_texture.analyse(p, len(hold) / SR, 0.25, hold); T["kind"] = "engine"
        rms = lambda y: float(np.sqrt(np.mean(y ** 2)))
        hop = SR // 20; k = b // hop; tail = e[max(0, k - 12):k + 1]   # the cut-off: dB per second over the last 0.6 s above -20
        slope = float(np.polyfit(np.arange(len(tail)) / 20, tail, 1)[0]) if len(tail) > 3 else -60.0
        M = {"kind": "burst", "what": "a flamethrower firing (ignition, the jet held, the cut-off)", "src": f, "ignition": ign, "hold": T,
             "hold_db": round(20 * np.log10(rms(hold) / rms(x[a:a + int(IGN * SR)])), 2), "ign_s": IGN, "xfade_s": 0.15,
             "cutoff_db_per_s": round(min(slope, -20.0), 1)}
        json.dump(M, open(f"{out}/{nm}.json", "w"))
        y = render_model.render(M, secs=(b - a) / SR, seed=1); xs = x[a:b + SR // 2]
        y = y / rms(y) * rms(xs); pk = max(np.abs(y).max(), np.abs(xs).max())
        wr(f"{out}/pair_{nm}.wav", np.concatenate([xs / pk * .89, gap(), beep(), gap(), y / pk * .89]))
        print(f"{nm}: live {(b - a) / SR:.1f} s, hold {M['hold_db']} dB vs the ignition, cut-off {M['cutoff_db_per_s']} dB/s, rhythm {T['periodic']['f'] if T['periodic'] else '-'}")


if __name__ == "__main__":
    out = sys.argv[1]; names = set(sys.argv[2:]); os.makedirs(out, exist_ok=True)
    run_singles(out, names); run_textures(out, names); run_flames(out, names)
