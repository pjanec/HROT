#!/usr/bin/env python3
"""R-3130 / DESIGN_Scenario_Regression §2 — an OUTCOME BAND over several runs of one fight (never a blocker).

Runs the named scenario variants (one per seed / approach) through scripts/scenario-regression.sh, then counts the share of runs in which the
row named ROW passed, and says whether the share lies in [LO, HI]. Exit 0 always (an outcome band informs; it never fails a build).

  python3 scripts/outcome-band.py "<row name substring>" <lo> <hi> <scenario>[,<scenario>...]
  📌 python3 scripts/outcome-band.py "the defenders down the FPV" 0.10 0.40 front-fpv-vs-rifles-share-1,...,-5   (CE-13081, DW-13)
"""
import glob, json, os, subprocess, sys

if len(sys.argv) != 5:
    print(__doc__); sys.exit(2)
row, lo, hi, names = sys.argv[1], float(sys.argv[2]), float(sys.argv[3]), sys.argv[4]
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
subprocess.run(["bash", os.path.join(root, "scripts", "scenario-regression.sh"), names], cwd=root)
runs = sorted(glob.glob(os.path.join(root, "artifacts", "scenario-regression", "2*", "summary.json")), key=os.path.getmtime)
if not runs:
    print("no summary.json — the run did not report"); sys.exit(0)
summary = json.load(open(runs[-1]))
hits, total = 0, 0
for sc in summary.get("scenarios", []):
    verdicts = [v for v in sc.get("verdicts", []) if row in v.get("name", "")]
    if not verdicts: continue
    total += 1
    ok = any(v.get("ok") for v in verdicts)
    hits += 1 if ok else 0
    print(f"  {sc.get('scenario')}: {'yes' if ok else 'no'}")
share = hits / total if total else 0.0
inside = lo <= share <= hi
print(f"[Band] '{row}': {hits} of {total} runs = {share:.0%} — band {lo:.0%}..{hi:.0%}: {'INSIDE' if inside else 'OUTSIDE'} (an outcome band, R-3130: informs, never blocks)")
