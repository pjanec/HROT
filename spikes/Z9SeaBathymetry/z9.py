#!/usr/bin/env python3
"""zones spike Z9 (CE-5104, DESIGN_Sparse_Terrain_Build §19) - what the importer's sea carve does to each committed sea input set today, and what the
proposed rule would keep: a post inside a SEA polygon is ISLAND (> level + 0.3 m), BATHYMETRY (< level - 0.5 m: already a seabed) or SURFACE (the DEM shows
the water's surface: the only posts the proposed rule still carves). Today (WaterBedCarver.cs:168) every one of them is carved. THROWAWAY."""
import json, sys, numpy as np
def load(name):
    d = f"assets/terrain-input/{name}"
    h = json.load(open(f"{d}/heights/heights.json"))
    cols, rows, cell, ox, oy = h["cols"], h["rows"], h["cellSize"], h["originX"], h["originY"]
    raw = open(f"{d}/heights/heights.f32", "rb").read()
    z = np.frombuffer(raw[len(raw) - cols * rows * 4:], dtype="<f4").reshape(rows, cols)[::-1]   # first row is north -> flip to south-up
    xs = ox + np.arange(cols) * cell; ys = oy + np.arange(rows) * cell
    X, Y = np.meshgrid(xs, ys)
    return json.load(open(f"{d}/water/water.geojson")), X, Y, z
def inside(ring, X, Y):
    r = np.asarray(ring); x0, y0 = r[:-1, 0], r[:-1, 1]; x1, y1 = r[1:, 0], r[1:, 1]
    res = np.zeros(X.shape, bool)
    for a, b, c, d in zip(x0, y0, x1, y1):
        cond = ((b > Y) != (d > Y)) & (X < (c - a) * (Y - b) / np.where(d - b == 0, 1e-12, d - b) + a)
        res ^= cond
    return res
for name in sys.argv[1:]:
    gj, X, Y, z = load(name)
    for f in gj["features"]:
        p = f["properties"]; kind = p.get("kind") or p.get("water") or "?"
        if kind != "sea": continue
        level = float(p.get("level", 0) or 0)
        m = inside(f["geometry"]["coordinates"][0], X, Y)
        v = z[m]
        if v.size == 0: continue
        island = (v > level + 0.3).sum(); bath = (v < level - 0.5).sum(); surf = v.size - island - bath
        print(f"{name}: sea polygon, {v.size} posts — ISLAND {island} ({100*island/v.size:.1f} %), BATHYMETRY {bath} ({100*bath/v.size:.1f} %, depths {(-v[v < level - 0.5]).min() if bath else 0:.1f}..{(-v[v < level - 0.5]).max() if bath else 0:.1f} m), SURFACE {surf} ({100*surf/v.size:.1f} %)")
