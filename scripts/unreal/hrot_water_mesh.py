#!/usr/bin/env python3
"""hrot_water_mesh.py - CE-4651 (U-19h): a terrain's WATER as mesh tiles for the Unreal look level (the user, 2026-11-23: "There is no water in
Vltava, just grass (dry river)").

    python scripts/unreal/hrot_water_mesh.py <export folder> [--cell 3] [--lift 0.3] [--tile 500] [--fine "x0,y0,x1,y1[;x0,y0,x1,y1...]" --far-cell 20]

--fine / --far-cell (b17, 2026-12-25, sparse-sea-mini: a 20 km sea at 2 m was ~100 M cells - 25 min and 5 GB before it was stopped): the fine grid
only inside the box (HROT local metres: the inset and its ring), `far-cell` metres outside it; a far cell touching the box is left to the fine grid.

Reads the terrain-to-unreal export (<name>.vectors.geojson: surfaces of class "water"; <name>.height.tif: the ground the Unreal landscape is
built from; <name>.frame.json: localToProjected). A grid of `cell` metres is laid over each water polygon; a cell whose centre lies inside is
two triangles whose corners sit `lift` metres above THAT ground - the public height data measures the water's surface, so the sheet follows
the river's slope instead of being one flat plane. ⭐ U-40: a body with HROT's `level` (W1: the bed carved below it) is FLAT at that level, one
cell past the shore, and each vertex carries (shoal = clamp((level - bed) / 3, 0, 1), waves = 1 on a sea / lake) in UV1 for the wave material. Written as HrotTerrain.BuildMesh tiles (int32 vertices, int32 triangles, float32 xyz in
Unreal cm relative to the tile origin, int32 a b c, uint8 slot per triangle) + <name>.water-mesh.json, beside the export (never in git).
The mapping is the client's: Unreal (x, -y, z) * 100 of HROT's local metres.
"""
import argparse, json, math, os, struct
import numpy as np
import rasterio
import shapely
from shapely.geometry import shape


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("export"); ap.add_argument("--cell", type=float, default=3.0); ap.add_argument("--lift", type=float, default=0.3)
    ap.add_argument("--tile", type=float, default=500.0)
    ap.add_argument("--fine", default=None); ap.add_argument("--far-cell", type=float, default=0.0)
    a = ap.parse_args()
    name = os.path.basename(os.path.normpath(a.export))
    frame = json.load(open(os.path.join(a.export, f"{name}.frame.json"), encoding="utf-8"))
    E0, N0 = frame["localToProjected"]
    vec = json.load(open(os.path.join(a.export, f"{name}.vectors.geojson"), encoding="utf-8"))
    feats = [f for f in vec["features"] if f["properties"].get("class") == "water"]
    polys = [shape(f["geometry"]) for f in feats]
    dem = rasterio.open(os.path.join(a.export, f"{name}.height.tif"))
    H = dem.read(1)

    def height(e, n):   # bilinear on the posts (the landscape's own interpolation between them)
        c, r = ~dem.transform * (np.asarray(e, dtype=float), np.asarray(n, dtype=float))   # pixel (col, row) of the point (posts at pixel corners)
        r0 = np.clip(np.floor(r).astype(int), 0, H.shape[0] - 2); c0 = np.clip(np.floor(c).astype(int), 0, H.shape[1] - 2)
        fr, fc = np.clip(r - r0, 0, 1), np.clip(c - c0, 0, 1)
        return (H[r0, c0] * (1 - fr) * (1 - fc) + H[r0, c0 + 1] * (1 - fr) * fc + H[r0 + 1, c0] * fr * (1 - fc) + H[r0 + 1, c0 + 1] * fr * fc)

    tiles = {}   # (tx, ty) -> (verts, tris, per-vertex (shoal, waves))
    cells = 0
    apron = frame.get("seaApron")   # ⭐ U-59 (terrain-to-unreal): the sea past the terrain's edge - HROT's band (dense) or the look's horizon (sparse)
    if apron: ix0, iy0, ix1, iy1 = apron["inner"][0] + E0, apron["inner"][1] + N0, apron["inner"][2] + E0, apron["inner"][3] + N0
    def emit(CE, CN, level, waves):   # cells given by their four corners (projected): the sheet's quads into their tiles
        nonlocal cells
        G = height(CE.ravel(), CN.ravel()).reshape(-1, 4)
        Z = G + a.lift if level is None else np.full_like(G, float(level))
        SH = np.clip((float(level) - G) / 3.0, 0, 1) if level is not None else np.zeros_like(G)   # HROT's shoal: the last 3 m of depth
        lx, ly = CE[:, 0] - E0, CN[:, 0] - N0   # the cell's first corner keys its tile
        kx, ky = np.floor(lx / a.tile).astype(int), np.floor(ly / a.tile).astype(int)
        for key in set(zip(kx.tolist(), ky.tolist())):
            m = (kx == key[0]) & (ky == key[1]); n_ = int(m.sum())
            V, T, X = tiles.setdefault(key, ([], [], []))
            ox, oy = key[0] * a.tile, key[1] * a.tile; base = len(V)
            vx = (CE[m] - E0 - ox) * 100.0; vy = -(CN[m] - N0 - oy) * 100.0; vz = Z[m] * 100.0
            V.extend(map(tuple, np.stack([vx.ravel(), vy.ravel(), vz.ravel()], 1).tolist()))
            X.extend(map(tuple, np.stack([SH[m].ravel(), np.full(n_ * 4, waves)], 1).tolist()))
            b = base + 4 * np.arange(n_)
            T.extend(map(tuple, np.concatenate([np.stack([b, b + 1, b + 2], 1), np.stack([b, b + 2, b + 3], 1)]).tolist()))
            cells += n_
    for poly, ft in zip(polys, feats):
        pr = ft["properties"]
        level = pr.get("level")   # U-40: HROT's still level (W1) - the bed is carved below it, so the sheet is FLAT at it
        waves = 1.0 if pr.get("water") in ("sea", "lake") else 0.0   # HROT: waves on the sea and lakes; a river and a pond stay flat
        cell = a.cell if level is None else min(a.cell, 2.0)   # a moving sheet needs a finer grid (a 2.7 s wave is ~11 m long)
        # ⭐ 2026-12-27 (the archipelago: three 1 m insets far apart): SEVERAL fine boxes, ';'-separated - one box around all of them was ~14 × 12 km of fine cells
        boxes = [[float(v) for v in b_.split(",")] for b_ in a.fine.split(";") if b_.strip()] if a.fine else []   # local metres
        if boxes and a.far_cell > 0:   # ⚠ live 2026-12-26 (user: "a band cut out from the water surface"): a box edge off the far lattice (17 150 on 20 m)
            #   dropped the far cell touching it and the fine grid started inside it - a 10 m strip of sea had no sheet. The box goes OUT to the far lattice
            fc = a.far_cell; boxes = [[math.floor(b_[0] / fc) * fc, math.floor(b_[1] / fc) * fc, math.ceil(b_[2] / fc) * fc, math.ceil(b_[3] / fc) * fc] for b_ in boxes]
        boxes = [(b_[0] + E0, b_[1] + N0, b_[2] + E0, b_[3] + N0) for b_ in boxes]
        passes = [(cell, None, None)] if not (boxes and a.far_cell > cell) else [(cell, "in", b_) for b_ in boxes] + [(a.far_cell, "out", None)]
        for cell_, part, box in passes:
            x0, y0, x1, y1 = poly.bounds
            if part == "in": fx0, fy0, fx1, fy1 = box; x0, y0, x1, y1 = max(x0, fx0), max(y0, fy0), min(x1, fx1), min(y1, fy1)
            if x1 <= x0 or y1 <= y0: continue
            xs = np.arange(math.floor(x0 / cell_) * cell_ - cell_, x1 + cell_, cell_); ys = np.arange(math.floor(y0 / cell_) * cell_ - cell_, y1 + cell_, cell_)
            gx, gy = np.meshgrid(xs, ys)
            if level is None: inside = shapely.contains_xy(poly, gx + cell_ / 2, gy + cell_ / 2)
            else: inside = shapely.intersects_xy(poly.buffer(cell_ * 1.5), gx + cell_ / 2, gy + cell_ / 2)   # one cell past the shore: the beach hides the edge
            if part == "in": inside &= (gx >= fx0) & (gx + cell_ <= fx1) & (gy >= fy0) & (gy + cell_ <= fy1)
            if part == "out":
                for fx0, fy0, fx1, fy1 in boxes: inside &= ~((gx + cell_ > fx0) & (gx < fx1) & (gy + cell_ > fy0) & (gy < fy1))   # each box is its fine grid's
            if apron and level is not None:   # U-59: the apron's sheet starts at the terrain's edge - a body's cells end on it (clamped), no overlap
                inside &= (gx + cell_ > ix0) & (gx < ix1) & (gy + cell_ > iy0) & (gy < iy1)
            es, ns = gx[inside], gy[inside]
            if not len(es): continue
            # ⭐ b17: vectorised - the four corners of every cell at once (was a Python loop per vertex)
            CE = np.stack([es, es + cell_, es + cell_, es], 1); CN = np.stack([ns, ns, ns + cell_, ns + cell_], 1)
            if apron and level is not None: CE = np.clip(CE, ix0, ix1); CN = np.clip(CN, iy0, iy1)
            emit(CE, CN, level, waves)
    if apron:   # four strips round the terrain, each its own lattice from the terrain's edge outwards (the last cell clamped): flat at the sea level
        ox0, oy0, ox1, oy1 = apron["outer"][0] + E0, apron["outer"][1] + N0, apron["outer"][2] + E0, apron["outer"][3] + N0
        c_ = float(apron["cell"]); before = cells
        def lattice(lo, hi, from_hi=False):
            v = (hi - np.arange(0, hi - lo, c_))[::-1] if from_hi else lo + np.arange(0, hi - lo, c_)
            return np.unique(np.r_[lo, v, hi])
        for sx0, sy0, sx1, sy1, fx, fy in ((ox0, oy0, ox1, iy0, False, True), (ox0, iy1, ox1, oy1, False, False),
                                           (ox0, iy0, ix0, iy1, True, False), (ix1, iy0, ox1, iy1, False, False)):
            if sx1 <= sx0 or sy1 <= sy0: continue
            xs, ys = lattice(sx0, sx1, fx), lattice(sy0, sy1, fy)
            gx0, gy0 = np.meshgrid(xs[:-1], ys[:-1]); gx1, gy1 = np.meshgrid(xs[1:], ys[1:])
            e0, n0, e1, n1 = gx0.ravel(), gy0.ravel(), gx1.ravel(), gy1.ravel()
            emit(np.stack([e0, e1, e1, e0], 1), np.stack([n0, n0, n1, n1], 1), apron["level"], 1.0)
        print(f"sea apron: {cells - before} cells of {c_:g} m at {apron['level']:g} m round the terrain")
    spec = {"terrain": name, "tileMetres": a.tile, "cell": a.cell, "lift": a.lift, "polygons": len(polys), "cells": cells, "tiles": []}
    for (tx, ty), (V, T, X) in sorted(tiles.items()):
        fn = f"{name}.water_{tx}_{ty}.bin"
        with open(os.path.join(a.export, fn), "wb") as f:
            f.write(struct.pack("<ii", len(V), len(T)))
            f.write(np.asarray(V, dtype="<f4").tobytes()); f.write(np.asarray(T, dtype="<i4").tobytes()); f.write(bytes(len(T)))
            f.write(np.asarray(X, dtype="<f4").tobytes())   # U-40: the per-vertex trailer -> UV1 = (shoal 0..1, waves 0 / 1) for the water material
        spec["tiles"].append({"file": fn, "tile": [tx, ty], "locationCm": [tx * a.tile * 100.0, -ty * a.tile * 100.0, 0.0], "triangles": len(T)})
    json.dump(spec, open(os.path.join(a.export, f"{name}.water-mesh.json"), "w", encoding="utf-8"), indent=1)
    print(f"{len(polys)} water polygons, {cells} cells of {a.cell} m, {len(spec['tiles'])} tiles")


if __name__ == "__main__":
    main()
