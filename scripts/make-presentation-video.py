#!/usr/bin/env python3
"""Make the narrated presentation videos from NARRATION.md: each slide shown for as long as its narration speaks.

    python3 scripts/make-presentation-video.py --piper <piper-exe> --voice <voice.onnx> --out <folder> [--part M|D|all]

  M   = the overview (management deck, mgmt-dark/)       -> <out>/hrot-overview.mp4
  D   = the deep dive (detailed deck, diagrams-dark/)     -> <out>/hrot-deep-dive.mp4

Needs: Piper (pip install piper-tts) and a voice (e.g. en_US-lessac-medium from rhasspy/piper-voices), ffmpeg, and Node with
Playwright's Chromium (scripts/render-slides.js). Videos are NOT committed (no renders in git): send or upload them instead.
"""
import argparse
import os
import re
import subprocess

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
PRES = os.path.join(ROOT, "docs", "presentation")
SPOKEN = {"HROT": "H-rot"}          # how the voice should say a word (edit here, not in the narration)
PAUSE = 0.8                          # seconds of silence after each slide's narration


def slides():
    """[(id, svg path, spoken text)] in the order of NARRATION.md."""
    text = open(os.path.join(PRES, "NARRATION.md"), encoding="utf-8").read()
    out = []
    for block in re.split(r"^### ", text, flags=re.M)[1:]:
        lines = block.splitlines()
        sid = lines[0].split("·")[0].strip()
        m = re.search(r"^slide: `([^`]+)`", block, flags=re.M)
        body = [l for l in lines[1:] if l.strip() and not l.startswith("slide:") and not l.startswith("---") and not l.startswith("## ")]
        spoken = " ".join(re.sub(r"^\s*(?:[-*]|\d+\.)\s+", "", l) for l in body)
        spoken = re.sub(r"\*\*|`", "", spoken)
        for k, v in SPOKEN.items():
            spoken = re.sub(rf"\b{k}\b", v, spoken)
        out.append((sid, os.path.join(PRES, m.group(1)), spoken))
    return out


def run(cmd, **kw):
    subprocess.run(cmd, check=True, **kw)


def duration(path):
    r = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path],
                       capture_output=True, text=True, check=True)
    return float(r.stdout.strip())


def build(part, items, a, work):
    segs = []
    for sid, svg, spoken in items:
        png = os.path.join(work, "img", os.path.basename(os.path.dirname(svg)), os.path.basename(svg).replace(".svg", ".png"))
        wav = os.path.join(work, f"{sid}.wav")
        run([a.piper, "-m", a.voice, "-f", wav], input=spoken.encode("utf-8"), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        seg = os.path.join(work, f"{sid}.mp4")
        d = duration(wav) + PAUSE
        run(["ffmpeg", "-y", "-loglevel", "error", "-loop", "1", "-i", png, "-i", wav, "-filter_complex",
             f"[0:v]scale=1920:1080,format=yuv420p[v];[1:a]apad=pad_dur={PAUSE}[a]", "-map", "[v]", "-map", "[a]",
             "-t", f"{d:.3f}", "-r", "30", "-c:v", "libx264", "-tune", "stillimage", "-c:a", "aac", "-b:a", "128k", "-ar", "44100", seg])
        segs.append(seg)
        print(f"{sid}  {d:5.1f} s")
    lst = os.path.join(work, f"{part}.txt")
    with open(lst, "w") as f:
        f.writelines(f"file '{s}'\n" for s in segs)
    name = {"M": "hrot-overview.mp4", "D": "hrot-deep-dive.mp4"}[part]
    out = os.path.join(a.out, name)
    run(["ffmpeg", "-y", "-loglevel", "error", "-f", "concat", "-safe", "0", "-i", lst, "-c", "copy", "-movflags", "+faststart", out])
    print(f"{out}  {duration(out) / 60:.1f} min")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--piper", required=True)
    ap.add_argument("--voice", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--part", default="all", choices=["M", "D", "all"])
    a = ap.parse_args()
    work = os.path.join(a.out, "work")
    os.makedirs(work, exist_ok=True)
    for folder in ("mgmt-dark", "diagrams-dark"):        # render the slides once, at 3200 x 1800
        run(["node", os.path.join(ROOT, "scripts", "render-slides.js"), os.path.join(PRES, folder), os.path.join(work, "img", folder), "2"],
            stdout=subprocess.DEVNULL)
    items = slides()
    for part in (["M", "D"] if a.part == "all" else [a.part]):
        build(part, [i for i in items if i[0].startswith(part)], a, work)


if __name__ == "__main__":
    main()
