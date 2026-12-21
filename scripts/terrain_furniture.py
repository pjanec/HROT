#!/usr/bin/env python3
"""terrain_furniture.py - U-24: furniture along the inside walls of a terrain's houses, for the Unreal look level ONLY (HROT knows
nothing of it: no collision, no line-of-sight effect - a picture, like the grass).

    python scripts/terrain_furniture.py <export dir> [--buildings <dir of *.building.json>]... [--seed N]

Reads the export's <terrain>.buildings-index.json (HROT's own panels: every wall, inner ones too, with its doors and windows, per storey)
and <terrain>.buildings.geojson (each house's template, origin, rotation) and the templates (stairs, the upper floors' stairwell holes).
Writes <terrain>.furniture.json + one <terrain>.furniture.<kind>.bin per furniture kind (records as trees.bin: UE x, y, z cm, yaw, scale,
scale) - scripts/unreal/hrot_add_furniture.py lays them into a level (hrot_look.py's step_furniture does it on a full build).

Rules (2026-12-14, user: "can you put there some furniture? around the walls, just in unreal"):
  - backs to a wall, on its inner side, on every storey with a ceiling above it (not on the roof);
  - never in a door's swing / walkway (1.2 m deep, both sides), never on or beside a stair (0.8 m clear at both ends) or over a stairwell;
  - a piece taller than a window's sill stays out from under the window; none crosses another wall or another piece;
  - the pieces follow the house's kind (house / office / shop / store); roughly every second stretch of wall is left free.
"""
import argparse, glob, json, math, os, random, sys
import numpy as np
from shapely.geometry import Polygon, LineString, box
from shapely.ops import unary_union
from shapely import affinity

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)

# ── the catalogue: what each Fab mesh is, measured in Unreal (2026-12-14, bounds in cm) ──────────────────────────────────────────
# mesh: asset path · min/max: its bounds · front: the LOCAL axis its front faces, as a UE yaw in degrees (0 = +X, 90 = +Y, -90 = -Y)
# size: the target LENGTH of its longest horizontal side in metres (uniform scale) · kinds: the houses it goes into, with a weight
# · low: True when it is lower than a window sill (it may stand under a window)
CATALOGUE = json.load(open(os.path.join(HERE, "terrain_furniture.json"), encoding="utf-8"))


def kind_of(template):
    t = (template or "").lower()
    if "office" in t: return "office"
    if "shop" in t or "market" in t: return "shop"
    if "barn" in t or "shed" in t or "garage" in t: return "store"
    return "house"


def item_dims(it):
    """(along the wall, depth, height) in metres and the uniform scale, from the bounds and the front axis."""
    mn, mx = it["min"], it["max"]
    ex, ey, ez = (mx[0] - mn[0]) / 100.0, (mx[1] - mn[1]) / 100.0, (mx[2] - mn[2]) / 100.0
    s = it["height"] / ez if "height" in it else it["size"] / max(ex, ey)
    front_along_y = abs(math.sin(math.radians(it["front"]))) > 0.5
    w, d = (ex, ey) if front_along_y else (ey, ex)
    return w * s, d * s, ez * s, s


def load_templates(dirs):
    out = {}
    for d in dirs:
        for p in glob.glob(os.path.join(d, "*.building.json")):
            n = os.path.basename(p)[:-len(".building.json")]
            if n not in out: out[n] = json.load(open(p, encoding="utf-8-sig"))
    return out


def place(export, terrain, templates, seed=1):
    if not os.path.exists(os.path.join(export, f"{terrain}.buildings.geojson")):   # a terrain with no buildings (coast): no furniture
        return {}
    ix = json.load(open(os.path.join(export, f"{terrain}.buildings-index.json"), encoding="utf-8"))
    geo = json.load(open(os.path.join(export, f"{terrain}.buildings.geojson"), encoding="utf-8"))
    placement = {f["properties"].get("name"): f["properties"] for f in geo["features"]}
    items = {k: dict(v, key=k, dims=item_dims(v)) for k, v in CATALOGUE["items"].items()}
    recs = {k: [] for k in items}
    stats = {"houses": 0, "storeys": 0, "pieces": 0, "skipped_no_template": 0}
    for key, b in ix["buildings"].items():
        if b.get("wallTile") or not b.get("walls"): continue
        name = key.split("/", 1)[-1]
        pr = placement.get(name) or {}
        t = templates.get(pr.get("template"))
        if not t or t.get("solid") or pr.get("origin") is None:
            stats["skipped_no_template"] += 1; continue
        rng = random.Random(f"{seed}/{key}")
        kind = kind_of(pr.get("template"))
        ang = math.radians(float(pr.get("rotation", 0))); ca, sa = math.cos(ang), math.sin(ang); ox, oy = pr["origin"]
        W = lambda q: (ox + q[0] * ca - q[1] * sa, oy + q[0] * sa + q[1] * ca)
        fp = Polygon(b["footprint"])
        walls = [dict(a=np.array(w[0:2], float), b=np.array(w[2:4], float), t=float(w[4]), base=float(w[5]), top=float(w[6]), ops=w[7])
                 for w in b["walls"]]
        on_fp = lambda w: fp.exterior.distance(LineString([w["a"], w["b"]]).interpolate(0.5, normalized=True)) < 0.05
        tall = [w for w in walls if w["top"] - w["base"] >= 2.2]
        if not tall: continue
        main_top = max(w["top"] for w in tall if on_fp(w)) if any(on_fp(w) for w in tall) else max(w["top"] for w in tall)
        zs = [float(b["base"])]
        for st in t["storeys"]: zs.append(zs[-1] + float(st["height"]))
        levels = sorted({round(w["base"], 2) for w in tall if w["base"] + 2.2 <= main_top + 1e-6})
        stats["houses"] += 1
        for L in levels:
            k = int(np.argmin([abs(z - L) for z in zs]))
            if abs(zs[k] - L) > 0.1 or k >= len(t["storeys"]): continue
            st = t["storeys"][k]
            floor = fp if k == 0 or not st.get("floor") else unary_union([Polygon([W(q) for q in r]) for r in st["floor"]]).intersection(fp)
            here = [w for w in walls if abs(w["base"] - L) < 0.05]
            blocked = []
            for w in here:   # the wall itself, then each door's walkway and each window's reach
                ln = LineString([w["a"], w["b"]]); blocked.append(ln.buffer(w["t"] / 2 + 0.02, cap_style=2))
            def stair_rect(sd, extend):
                a, c = np.array(W(sd["from"])), np.array(W(sd["to"])); e = c - a; Lh = np.linalg.norm(e)
                if Lh < 1e-6: return None
                e /= Lh; a = a - e * extend; c = c + e * extend
                return LineString([a, c]).buffer(float(sd.get("width", 1.0)) / 2 + 0.25, cap_style=2)
            for sd in (st.get("stairs") or []):
                r = stair_rect(sd, 0.8); r and blocked.append(r)
            if k > 0:
                for sd in (t["storeys"][k - 1].get("stairs") or []):   # the flight arriving from below: its hole and its top landing
                    r = stair_rect(sd, 0.8); r and blocked.append(r)
            doors, windows = [], []
            for w in here:
                e = w["b"] - w["a"]; Lw = np.linalg.norm(e); e = e / Lw; n = np.array([-e[1], e[0]])
                for at, wd, sill, head, glazed in w["ops"]:
                    p0, p1 = w["a"] + e * (at - 0.3), w["a"] + e * (at + wd + 0.3)
                    if sill - L < 0.1:   # a door: its walkway on both sides
                        doors.append(Polygon([p0 - n * 1.2, p1 - n * 1.2, p1 + n * 1.2, p0 + n * 1.2]))
                    else:
                        q0, q1 = w["a"] + e * (at - 0.1), w["a"] + e * (at + wd + 0.1)
                        windows.append((sill - L, Polygon([q0 - n * 0.7, q1 - n * 0.7, q1 + n * 0.7, q0 + n * 0.7])))
            blocked_all = unary_union(blocked + doors)
            inner = floor.buffer(-0.02)
            pal = [(it, it["kinds"].get(kind, 0) * (it.get("storey", {}).get("upper" if k > 0 else "ground", 1.0))) for it in items.values()]
            pal = [(it, wt) for it, wt in pal if wt > 0]
            if not pal: continue
            stats["storeys"] += 1
            placed = []
            for w in here:
                e = w["b"] - w["a"]; Lw = float(np.linalg.norm(e)); e = e / Lw
                for side in (1, -1):
                    n = np.array([-e[1], e[0]]) * side
                    s = 0.15 + rng.uniform(0, 0.6)
                    while s < Lw - 0.4:
                        if rng.random() < 0.45:   # leave this stretch free
                            s += rng.uniform(0.8, 2.0); continue
                        it = rng.choices([p for p, _ in pal], [wt for _, wt in pal])[0]
                        wd_, dp, ht, sc = it["dims"]
                        if s + wd_ > Lw - 0.1: s += 0.3; continue
                        c = w["a"] + e * (s + wd_ / 2) + n * (w["t"] / 2 + dp / 2 + 0.04)
                        poly = affinity.rotate(box(-wd_ / 2, -dp / 2, wd_ / 2, dp / 2), math.degrees(math.atan2(n[1], n[0])) - 90, origin=(0, 0))
                        poly = affinity.translate(poly, c[0], c[1])
                        ok = inner.contains(poly) and not poly.intersects(blocked_all) and not any(poly.intersects(q) for q in placed)
                        if ok and ht > 0.0:
                            ok = not any(ht > sill - 0.05 and poly.intersects(wz) for sill, wz in windows)
                        if not ok: s += 0.3; continue
                        placed.append(poly.buffer(0.05))
                        # UE: x, -y; the actor yaw turns the mesh's front onto n; the bounds centre is moved onto c
                        yaw_n = math.degrees(math.atan2(-n[1], n[0]))
                        yaw = yaw_n - it["front"]
                        mn, mx = it["min"], it["max"]
                        cx, cy = (mn[0] + mx[0]) / 2 * sc, (mn[1] + mx[1]) / 2 * sc
                        r_ = math.radians(yaw)
                        ux, uy = c[0] * 100 - (cx * math.cos(r_) - cy * math.sin(r_)), -c[1] * 100 - (cx * math.sin(r_) + cy * math.cos(r_))
                        recs[it["key"]].append((ux, uy, L * 100 - mn[2] * sc + 0.5, yaw, sc, sc))
                        stats["pieces"] += 1
                        s += wd_ + rng.uniform(0.1, 0.6)
    files = []
    for k, rs in recs.items():
        if not rs: continue
        fn = f"{terrain}.furniture.{k}.bin"
        np.array(rs, dtype="<f4").tofile(os.path.join(export, fn))
        files.append({"kind": k, "mesh": items[k]["mesh"], "file": fn, "count": len(rs)})
    json.dump({"format": 1, "terrain": terrain, "files": files, "stats": stats}, open(os.path.join(export, f"{terrain}.furniture.json"), "w"), indent=1)
    return {**stats, "byKind": {f["kind"]: f["count"] for f in files}}


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("export"); ap.add_argument("--terrain", default=None)
    ap.add_argument("--buildings", action="append", default=[], help="a folder of *.building.json (the terrain's own first)")
    ap.add_argument("--seed", type=int, default=1)
    a = ap.parse_args()
    terrain = a.terrain or os.path.basename(os.path.normpath(a.export))
    dirs = a.buildings + [os.path.join(REPO, "assets", "terrain", terrain, "buildings"), os.path.join(REPO, "assets", "buildings")]
    print(json.dumps(place(a.export, terrain, load_templates(dirs), a.seed), indent=1))


if __name__ == "__main__":
    main()
