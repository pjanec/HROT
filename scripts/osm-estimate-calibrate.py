#!/usr/bin/env python3
"""CE-5518 part 2 (DESIGN_Terrain_From_OSM §15.5, PLAN_Build_OSM_Coarse_Insets step 10) — MEASURE the OSM import on small sizes, for the estimate's calibration rail.

Runs hrot-terrain-osm --import on each case over ONE local .osm (the PLAN §4 area; the OSM main API's map call — Overpass is unreachable from the cloud VM),
and prints a JSON table: the case, its fine area A (insets with their 100 m rings, km²), the coarse area O (km²), its cell, the buildings B the CLI reported,
the import WALL time (s), the import peak memory (GB, the child's max RSS) and the terrain folder's size on disk (MB). The table is committed as
Hrot/Engine/Hrot.Terrain.Osm.Tests/Calibration/osm-import-measured.json and ImportEstimateCalibrationTests holds the estimate to it.

  scripts/osm-estimate-calibrate.py OSMFILE WORKDIR > table.json

⚠ Measure on a quiet machine (no build, no scenario run): the times are wall-clock. netconvert (SUMO) must be on PATH, or the roads stage is skipped."""
import json, os, re, resource, shutil, subprocess, sys, time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CLI = os.path.join(ROOT, "Hrot/Tools/Hrot.Tools.TerrainOsm/bin/Debug/net8.0/hrot-terrain-osm.dll")
AREA = "49.846,14.400,49.874,14.416"
CASES = [   # name, bbox, insets ("" = dense), coarse cell
    ("cal-one-box", "49.8495,14.4030,49.8525,14.4080", [], None),
    ("cal-two-insets", AREA, ["stechovice:49.8497,14.4034,49.8523,14.4076", "hradistko:49.8676,14.4070,49.8702,14.4112"], 20),
    ("cal-dense-area", AREA, [], None),
]


def size_mb(path):
    return sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(path) for f in fs) / 1e6


def main(osm, work):
    rows = []
    for name, bbox, insets, cell in CASES:
        out, terrains = os.path.join(work, "set", name), os.path.join(work, "terrains")
        shutil.rmtree(out, ignore_errors=True)
        argv = ["dotnet", CLI, "--bbox", bbox, "--name", name, "--osm-file", osm, "--out", out, "--import", "--replace", "--terrains", terrains]
        for i in insets: argv += ["--inset", i]
        if cell: argv += ["--coarse-cell", str(cell)]
        before = resource.getrusage(resource.RUSAGE_CHILDREN).ru_maxrss
        t = time.time()
        p = subprocess.run(argv, capture_output=True, text=True)
        wall = time.time() - t
        peak = resource.getrusage(resource.RUSAGE_CHILDREN).ru_maxrss   # KB, the largest child so far (each case is larger than the last)
        if p.returncode != 0: sys.exit(f"{name}: exit {p.returncode}\n{p.stdout[-2000:]}\n{p.stderr[-2000:]}")
        est = re.search(r"estimate: 1 m ground ([0-9.]+) km², coarse ([0-9.]+) km²", p.stdout)
        b = re.search(r"enterable buildings ([0-9]+)", p.stdout)
        rows.append({"case": name, "fineKm2": float(est.group(1)), "coarseKm2": float(est.group(2)), "cellM": cell or 1,
                     "buildings": int(b.group(1)) if b else None, "importSeconds": round(wall, 1),
                     "importPeakGb": round(max(peak, before) / 1e6, 2), "diskMb": round(size_mb(os.path.join(terrains, name)), 1),
                     "netconvert": shutil.which("netconvert") is not None})
        print(f"{name}: {rows[-1]}", file=sys.stderr)
    json.dump({"$doc": "CE-5518 — measured by scripts/osm-estimate-calibrate.py on the PLAN_Build_OSM_Coarse_Insets §4 area; the estimate's calibration rail reads it",
               "measured": time.strftime("%Y-%m-%d"), "cases": rows}, sys.stdout, indent=2)


if __name__ == "__main__":
    if len(sys.argv) != 3: print(__doc__); sys.exit(2)
    main(os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2]))
