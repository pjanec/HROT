#!/usr/bin/env python3
"""Store an import input set's heights at their SOURCE resolution, then re-hash its manifest (CE-12020).

The OSM pipeline (hrot-terrain-osm) writes heights/heights.f32 at 1 m, bicubic from a 30 m DEM: 64 MB for 4 x 4 km. A COMMITTED input set
(assets/terrain-input/<name>/, imported on first use - CE-11037) keeps the DEM's own posts instead: every Nth post of the 1 m grid, N = the
manifest's heights.sourceResolution (30 m for Copernicus GLO-30), the grid starting at the south-west post and reaching past the north-east
bounds by less than one cell (the edge post repeated). The importer resamples it to 1 m again on import. Precedent: Stechovice, 59c97eccc (by hand).

    python scripts/input-set-native-heights.py <input-set-folder>      # rewrites heights.f32/.hdr/.json, then rehash
    python scripts/input-set-native-heights.py <input-set-folder> --rehash-only

The rehash rewrites manifest.json's "files" for EVERY file in the folder (sha256, bytes, + features / rows / cols as Manifest.Write records them),
so a file an authoring script added (e.g. ground/ground.geojson) is listed too. The importer re-imports a terrain whose manifest changed.
"""
import hashlib
import json
import os
import sys

import numpy as np


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def rehash(folder):
    mpath = os.path.join(folder, "manifest.json")
    with open(mpath, encoding="utf-8") as f:
        m = json.load(f)
    hj = json.load(open(os.path.join(folder, "heights", "heights.json"), encoding="utf-8"))
    files = {}
    for root, _, names in os.walk(folder):
        for n in sorted(names):
            p = os.path.join(root, n)
            rel = os.path.relpath(p, folder).replace(os.sep, "/")
            if rel == "manifest.json":
                continue
            e = {"sha256": sha256(p), "bytes": os.path.getsize(p)}
            if rel.endswith(".geojson"):
                e["features"] = len(json.load(open(p, encoding="utf-8"))["features"])
            elif rel == "heights/heights.f32":
                e["rows"], e["cols"] = hj["rows"], hj["cols"]
            elif rel == "trees/trees.csv":
                with open(p, encoding="utf-8") as f:
                    e["rows"] = sum(1 for line in f if line.strip() and not line.startswith(("#", "x")))
            files[rel] = e
    m["files"] = dict(sorted(files.items()))
    with open(mpath, "w", encoding="utf-8", newline="\n") as f:
        json.dump(m, f, indent=2)
        f.write("\n")
    print(f"manifest: {len(files)} files hashed")


def native(folder):
    hdir = os.path.join(folder, "heights")
    hj = json.load(open(os.path.join(hdir, "heights.json"), encoding="utf-8"))
    step = int(round(hj.get("sourceResolution") or 0))
    if hj["cellSize"] != 1 or step <= 1:
        sys.exit(f"heights are at {hj['cellSize']} m with source resolution {hj.get('sourceResolution')} - nothing to do")
    rows, cols = hj["rows"], hj["cols"]
    a = np.fromfile(os.path.join(hdir, "heights.f32"), "<f4").reshape(rows, cols)[::-1]   # south first
    nc, nr = -(-(cols - 1) // step) + 1, -(-(rows - 1) // step) + 1                         # reach the far edge
    ci = np.minimum(np.arange(nc) * step, cols - 1)
    ri = np.minimum(np.arange(nr) * step, rows - 1)
    b = a[np.ix_(ri, ci)][::-1].astype("<f4")                                                # north first again
    b.tofile(os.path.join(hdir, "heights.f32"))
    hj.update(cellSize=step, cols=nc, rows=nr, minZ=float(b.min()), maxZ=float(b.max()))
    with open(os.path.join(hdir, "heights.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(hj, f, indent=2)
        f.write("\n")
    hdr = open(os.path.join(hdir, "heights.hdr"), encoding="ascii").read().splitlines()
    vals = {"NROWS": nr, "NCOLS": nc, "BANDROWBYTES": nc * 4, "TOTALROWBYTES": nc * 4,
            "ULYMAP": int(hj["originY"] + (nr - 1) * step), "XDIM": step, "YDIM": step}
    out = [(k + " " + str(vals[k])) if (k := l.split(" ")[0]) in vals else l for l in hdr]
    with open(os.path.join(hdir, "heights.hdr"), "w", encoding="ascii", newline="\n") as f:
        f.write("\n".join(out) + "\n")
    print(f"heights: {cols} x {rows} at 1 m -> {nc} x {nr} at {step} m ({b.nbytes} bytes)")


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    if "--rehash-only" not in sys.argv:
        native(sys.argv[1])
    rehash(sys.argv[1])
