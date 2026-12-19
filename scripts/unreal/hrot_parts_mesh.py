#!/usr/bin/env python3
"""hrot_parts_mesh.py - CE-13041 (U-30): a terrain's DERIVED parts (trench boards, a dugout's thin roof, an anti-drone net, a feature's deck)
as mesh tiles for the Unreal look level.

    python scripts/unreal/hrot_parts_mesh.py <parts.json> <export folder> [--tile 512]

<parts.json> is `hrot-ig-export parts` (or `all`): ScenarioTerrain.PartsOf of the loaded terrain - the SAME list a live image generator receives
on DPS_TerrainPart (CE-11128), so the offline level and the live view draw the same parts. Every height is HROT's; nothing is derived here.

What is drawn (NOTE_UiIntegration_To_UnrealIg_Trench_Boards_Roofs_And_Nets.md - "tell a prism by its Material, never by its Kind"):
  Slab / Ramp   its corners are its TOP (absolute Z; a ground-relative one is skipped - none comes from a feature today); drawn with a
                thickness under it: boards 0.05 m (a plank walkway), anything else 0.3 m
  Building      only one with a MATERIAL (a feature's prism: branches, anti-drone-net, log-earth ...): the footprint from baseZ up height
                (a house has no material here - houses come from the panels, never twice)
Slots (by material): 0 boards (the trench floor), 1 branches (the thin roof) INSIDE a wood, 2 anti-drone-net, 3 anything else,
4 branches in the OPEN (user 2026-12-19: a roof takes the look of the ground around it - leaf litter in a wood, the meadow in a field; needs
--world <the terrain's world.geojson> to know where the woods are, else every roof is slot 1).

Writes <name>.parts_<tx>_<ty>.bin per tile (the HrotTerrain.BuildMesh format: int32 vertices, int32 triangles, float32 xyz Unreal cm relative to
the tile's origin, int32 a b c, uint8 slot per triangle) + <name>.parts-mesh.json, beside the export (never in git).
The mapping is the client's: Unreal (x, -y, z) * 100 of HROT's local metres.
"""
import argparse, json, os, struct
import numpy as np

SLOTS = {"boards": 0, "branches": 1, "anti-drone-net": 2}
THICK = {"boards": 0.05}
DEFAULT_THICK = 0.3


def ccw(pts):
    a2 = sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts)))
    return pts if a2 >= 0 else pts[::-1]


def prism(top, bottom):
    """Triangles of a convex prism: top ring, bottom ring (same order, counter-clockwise from above) - a fan top / bottom + the sides."""
    T = []
    n = len(top)
    for i in range(1, n - 1):
        T.append((top[0], top[i], top[i + 1]))
        T.append((bottom[0], bottom[i + 1], bottom[i]))
    for i in range(n):
        j = (i + 1) % n
        T += [(bottom[i], bottom[j], top[j]), (bottom[i], top[j], top[i])]
    return T


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("parts"); ap.add_argument("export"); ap.add_argument("--tile", type=float, default=512.0)
    ap.add_argument("--world", help="the terrain's world.geojson: a roof outside every forest surface is drawn as open ground (slot 4)")
    a = ap.parse_args()
    in_wood = lambda x, y: True
    if a.world:
        from shapely.geometry import Polygon, Point
        from shapely.strtree import STRtree
        w = json.load(open(a.world, encoding="utf-8-sig"))
        woods = [Polygon(f["geometry"]["coordinates"][0], f["geometry"]["coordinates"][1:]) for f in w["features"]
                 if (f.get("properties") or {}).get("surface") == "forest" and (f.get("geometry") or {}).get("type") == "Polygon"]
        tree = STRtree(woods)
        in_wood = lambda x, y: any(woods[i].contains(Point(x, y)) for i in tree.query(Point(x, y)))
    doc = json.load(open(a.parts, encoding="utf-8"))
    name = doc["terrain"]
    tiles = {}   # (tx, ty) -> list of (slot, top ring, bottom ring)
    counts, skipped = {}, {}
    for p in doc["parts"]:
        kind, mat = p["kind"], p.get("material") or ""
        ring = [tuple(q) for q in p["points"]]
        if len(ring) > 1 and ring[0] == ring[-1]: ring = ring[:-1]
        if kind in ("Slab", "Ramp") and len(ring) >= 3 and not p.get("groundRelative"):
            top = ccw(ring)
            t = THICK.get(mat, DEFAULT_THICK)
            bottom = [(x, y, z - t) for x, y, z in top]
        elif kind == "Building" and mat and len(ring) >= 3:
            z0, h = p["baseZ"], max(p["height"], 0.02)
            foot = ccw([(x, y) for x, y, _ in ring])
            top = [(x, y, z0 + h) for x, y in foot]; bottom = [(x, y, z0) for x, y in foot]
        else:
            skipped[kind] = skipped.get(kind, 0) + 1
            continue
        cx = sum(q[0] for q in top) / len(top); cy = sum(q[1] for q in top) / len(top)
        key = (int(np.floor(cx / a.tile)), int(np.floor(cy / a.tile)))
        slot = SLOTS.get(mat, 3)
        if slot == 1 and not in_wood(cx, cy): slot = 4
        tiles.setdefault(key, []).append((slot, top, bottom))
        if slot == 4: mat = "branches-open"
        label = mat or kind
        counts[label] = counts.get(label, 0) + 1

    spec = {"terrain": name, "tile": a.tile, "tiles": [], "parts": counts}
    for (tx, ty), items in sorted(tiles.items()):
        ox, oy = tx * a.tile, ty * a.tile
        oz = min(z for _, _, bottom in items for _, _, z in bottom)
        V, T, M = [], [], []
        def vtx(x, y, z):
            V.append(((x - ox) * 100.0, -(y - oy) * 100.0, (z - oz) * 100.0)); return len(V) - 1
        for slot, top, bottom in items:
            ti = [vtx(*q) for q in top]; bi = [vtx(*q) for q in bottom]
            tri = prism(ti, bi)
            T += tri; M += [slot] * len(tri)
        fn = f"{name}.parts_{tx}_{ty}.bin"
        with open(os.path.join(a.export, fn), "wb") as f:
            f.write(struct.pack("<ii", len(V), len(T)))
            f.write(np.asarray(V, dtype="<f4").tobytes()); f.write(np.asarray(T, dtype="<i4").tobytes()); f.write(np.asarray(M, dtype="u1").tobytes())
        spec["tiles"].append({"tile": [tx, ty], "file": fn, "locationCm": [ox * 100.0, -oy * 100.0, oz * 100.0], "parts": len(items), "triangles": len(T)})
    out = os.path.join(a.export, f"{name}.parts-mesh.json")
    json.dump(spec, open(out, "w", encoding="utf-8"), indent=1)
    print(f"{name}: {sum(counts.values())} parts drawn ({', '.join(f'{k} {v}' for k, v in sorted(counts.items()))}) in {len(spec['tiles'])} tiles"
          + (f"; not drawn here: {', '.join(f'{k} {v}' for k, v in sorted(skipped.items()))}" if skipped else "") + f" -> {out}")


if __name__ == "__main__":
    main()
