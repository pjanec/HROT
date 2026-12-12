"""Render the squad radio's lines (radio_lines.json) with Piper TTS, one voice per callsign, and pass every clip through radio_fx.

    python scripts/audio/radio_voices.py --model <voice.onnx> --out <dir> [--pick-speakers 40] [--demo]

Output (for the Unreal client's private audio folder - the clips are generated, never committed):
    <out>/<callsign>/<key>_NN.wav   every frame piece and line, in that callsign's voice, radio-processed (no key-up / tail)
    <out>/radio/keyup_NN.wav, <out>/radio/squelch_NN.wav   the procedural transmission edges (played by the client around a transmission)
    <out>/speakers.json             which Piper speaker id speaks for which callsign
    --demo: <out>/demo_*.wav        a few whole transmissions, assembled the way the client chains them, to listen to

Licences: Piper itself is GPL-3.0 - fine for an OFFLINE tool (the clips it makes are not covered by it). The voice model has its own
licence: en_US-libritts_r-medium = CC BY 4.0 (LibriTTS-R; credit it). ⛔ en_US-ryan-* is CC BY-NC-SA (non-commercial): do not use.
"""
import argparse, json, os, sys, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from scipy.io import wavfile
from scipy.signal import resample_poly
import radio_fx

HERE = os.path.dirname(os.path.abspath(__file__))

def tts(voice, text, speaker, length_scale=0.92):
    from piper import SynthesisConfig
    cfg = SynthesisConfig(speaker_id=speaker, length_scale=length_scale, noise_scale=0.6, noise_w_scale=0.7)
    a = np.concatenate([c.audio_int16_array for c in voice.synthesize(text, syn_config=cfg)]).astype(np.float64) / 32768
    sr = voice.config.sample_rate
    y = resample_poly(a, 160, 147) if sr == 22050 else resample_poly(a, radio_fx.SR, sr)   # 22050 -> 24000 -> x2 below
    if sr == 22050: y = resample_poly(y, 2, 1)
    nz = np.flatnonzero(np.abs(y) > 0.02 * np.abs(y).max())                                # trim the silence
    return y[max(0, nz[0] - 480): nz[-1] + 960] if len(nz) else y

def f0_median(y):
    """a crude pitch: the autocorrelation peak in 70..300 Hz over the voiced frames (to pick low, male-sounding speakers)"""
    sr = radio_fx.SR; w = int(0.04 * sr); out = []
    for i in range(0, len(y) - w, w):
        s = y[i:i + w]
        if np.sqrt(np.mean(s ** 2)) < 0.05: continue
        ac = np.correlate(s, s, "full")[w - 1:]; lo, hi = sr // 300, sr // 70
        k = lo + int(np.argmax(ac[lo:hi])); out.append(sr / k) if ac[k] > 0.3 * ac[0] else None
    return float(np.median(out)) if out else 999.0

def save(path, y):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    wavfile.write(path, radio_fx.SR, (y / (np.abs(y).max() + 1e-9) * 0.89 * 32767).astype(np.int16))

def edges(out, n=4, squelch_dir="", squelch_db=-10.0):
    """the key-up and the squelch tail alone: transmit() of silence, cut at the voice. ⭐ squelch_dir: real squelch clips (any WAVs) used instead
    of the generated tail (user 2026-12-12: the generated one "too strong, unpleasant" - a recorded one, given by the user), set squelch_db below
    the voice's peak"""
    if squelch_dir:
        import glob
        fs = sorted(glob.glob(os.path.join(squelch_dir, "*.wav")))
        for i, f in enumerate(fs):
            y = radio_fx.load_mono48(f); y = y / (np.abs(y).max() + 1e-9) * 0.89 * 10 ** (squelch_db / 20)
            os.makedirs(f"{out}/radio", exist_ok=True)
            wavfile.write(f"{out}/radio/squelch_{i + 1:02d}.wav", radio_fx.SR, (y * 32767).astype(np.int16))
    P = radio_fx.PRESETS["vhf"]; ku, tl = int(P["keyup_ms"] / 1000 * radio_fx.SR), int(P["tail_ms"] / 1000 * radio_fx.SR)
    for i in range(n):
        y = radio_fx.transmit(np.full(int(0.05 * radio_fx.SR), 1e-4), "vhf", seed=100 + i)
        save(f"{out}/radio/keyup_{i + 1:02d}.wav", y[:ku])
        if not squelch_dir: save(f"{out}/radio/squelch_{i + 1:02d}.wav", y[-tl:])

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--model", required=True); ap.add_argument("--out", required=True)
    ap.add_argument("--lines", default=os.path.join(HERE, "radio_lines.json"))
    ap.add_argument("--pick-speakers", type=int, default=40, help="how many of the model's speakers to audition for the lowest voices")
    ap.add_argument("--demo", action="store_true"); ap.add_argument("--squelch-dir", default=""); ap.add_argument("--squelch-db", type=float, default=-10.0)
    ap.add_argument("--demo-only", action="store_true", help="assemble the demos from clips already rendered"); ap.add_argument("--only", default="", help="comma list of line keys (a quick test)")
    a = ap.parse_args()
    L = json.load(open(a.lines, encoding="utf-8"))
    if a.demo_only:
        edges(a.out, squelch_dir=a.squelch_dir, squelch_db=a.squelch_db); demo(a.out, L["callsigns"]["units"], L["callsigns"]["hq"]); return
    from piper import PiperVoice
    voice = PiperVoice.load(a.model)
    calls = L["callsigns"]["units"]; hq = L["callsigns"]["hq"]
    nspk = voice.config.num_speakers
    # one distinct, low (male, radio-operator) voice per callsign: audition speakers, keep the lowest-pitched
    if nspk > 1:
        rng = np.random.default_rng(7); cand = rng.choice(nspk, min(a.pick_speakers, nspk), replace=False)
        pitch = sorted((f0_median(tts(voice, "This is Hammer, in position, over.", int(s))), int(s)) for s in cand)
        chosen = [s for f, s in pitch if f < 150][:len(calls) + 1] or [s for f, s in pitch][:len(calls) + 1]
        print("speakers (f0 Hz):", [(s, round(f)) for f, s in pitch if s in chosen])
    else:
        chosen = [None] * (len(calls) + 1)
    spk = {c: chosen[i % len(chosen)] for i, c in enumerate(calls)}; spk[hq] = chosen[len(calls) % len(chosen)]
    json.dump({k: v for k, v in spk.items()}, open(os.path.join(a.out, "speakers.json") if os.path.isdir(a.out) else (os.makedirs(a.out, exist_ok=True) or os.path.join(a.out, "speakers.json")), "w"), indent=1)
    only = set(filter(None, a.only.split(",")))
    lines = {k: v for k, v in L["lines"].items() if not only or k in only}
    seed = 1
    for me in calls + [hq]:
        d = os.path.join(a.out, me.lower().replace(" ", "_"))
        for to in calls + [hq]:                                                    # "<to>," in my voice
            save(f"{d}/to_{to.lower().replace(' ', '_')}_01.wav", radio_fx.transmit(tts(voice, f"{to},", spk[me]), "vhf", seed, False)[int(0.07 * radio_fx.SR):]); seed += 1
        save(f"{d}/this_is_01.wav", radio_fx.transmit(tts(voice, f"this is {me}.", spk[me]), "vhf", seed, False)[int(0.07 * radio_fx.SR):]); seed += 1
        for key in ("over", "out"):
            for i, t in enumerate(L["frame"][key]["text"][:1]):
                save(f"{d}/{key}_{i + 1:02d}.wav", radio_fx.transmit(tts(voice, t, spk[me]), "vhf", seed, False)[int(0.07 * radio_fx.SR):]); seed += 1
        for key, row in lines.items():
            for i, t in enumerate(row["text"]):
                save(f"{d}/{key}_{i + 1:02d}.wav", radio_fx.transmit(tts(voice, t, spk[me]), "vhf", seed, False)[int(0.07 * radio_fx.SR):]); seed += 1
        print("rendered", me)
    edges(a.out, squelch_dir=a.squelch_dir, squelch_db=a.squelch_db)
    if a.demo: demo(a.out, calls, hq)

def demo(out, calls, hq):
    """whole transmissions the way the client chains them: keyup, to, this is, body..., over|out, squelch tail (+ the answer)"""
    def clip(p):
        sr, x = wavfile.read(p); return x.astype(np.float64) / 32768
    def tx(me, to, parts, end):
        d = f"{out}/{me.lower().replace(' ', '_')}"
        seq = [clip(f"{out}/radio/keyup_01.wav"), clip(f"{d}/to_{to.lower().replace(' ', '_')}_01.wav"), clip(f"{d}/this_is_01.wav")]
        seq += [clip(f"{d}/{p}.wav") for p in parts] + [clip(f"{d}/{end}_01.wav"), clip(f"{out}/radio/squelch_{1 + next(_sq) % _nsq:02d}.wav")]
        y = list(seq)   # back to back: every piece carries the channel hiss, so a gap would drop it
        return np.concatenate(y)
    import itertools, glob as _g
    global _sq, _nsq
    _sq = itertools.count(); _nsq = max(1, len(_g.glob(f"{out}/radio/squelch_*.wav")))
    pause = np.zeros(int(0.9 * radio_fx.SR))
    A, B = calls[0], calls[1]
    def safe(f):
        try: return f()
        except FileNotFoundError: return None   # a quick render (--only) may lack an example's clips
    ex = [(n, p) for n, p in ((n, safe(f)) for n, f in [
        ("demo_1_order_and_answer", lambda: [tx(A, B, ["ord_move_01"], "over"), pause, tx(B, A, ["ack_move_02"], "out")]),
        ("demo_2_spot", lambda: [tx(B, hq, ["rep_spot_squad_01", "spot_eq_mg_01", "spot_act_moving_01"], "over"), pause, tx(hq, B, ["hq_ack_01"], "out")]),
        ("demo_3_contact_and_losses", lambda: [tx(A, hq, ["rep_contact_mg_01"], "over"), pause, tx(A, hq, ["rep_lace_heavy_01", "req_casevac_01"], "over"), pause, tx(hq, A, ["hq_ack_02"], "out")]),
        ("demo_4_progress", lambda: [tx(B, A, ["rep_buildingclear_01"], "out"), pause, tx(calls[2], A, ["rep_set_03"], "out")]),
    ]) if p]
    for name, parts in ex: save(f"{out}/{name}.wav", np.concatenate(parts))


if __name__ == "__main__":
    main()
