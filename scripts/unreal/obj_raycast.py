"""obj_raycast.py - U-87: measure a vehicle's seats on its converted OBJ meshes (hrot_gltf_kit.py's output: cm, x forward, +y = the car's LEFT
as the OBJ stores it - Unreal's import flips y, so the IG's y is the negative), with no Unreal.

    python scripts/unreal/obj_raycast.py <mesh.obj> [<more.obj> ...] --rays '[["name", [x, y, z], [dx, dy, dz]], ...]'
    python scripts/unreal/obj_raycast.py <mesh.obj> --down "x0:x1:step" --y 40 --from 120      # a downward profile along x
    python scripts/unreal/obj_raycast.py <mesh.obj> --back "z0:z1:step" --y 40 --x 40 [--dir -1] # a horizontal profile along z

Prints, per ray, every surface it crosses (the hit points' coordinate along the ray's axis): the cushion is the first hit going down from
inside the cabin, the floor the next, the backrest the first going back. Used for the cruiser (hips 60 cm, floor 36, backrest ~28 deg).
"""
import argparse, json, sys


def load(paths):
    V, T = [], []
    for p in paths:
        base = len(V)
        for l in open(p, encoding="utf-8", errors="replace"):
            if l.startswith("v "): V.append(tuple(map(float, l.split()[1:4])))
            elif l.startswith("f "):
                ids = [base + int(t.split("/")[0]) - 1 for t in l.split()[1:]]
                for k in range(1, len(ids) - 1): T.append((ids[0], ids[k], ids[k + 1]))
    return V, T


def ray(V, T, o, d):
    hits = []
    for a, b, c in T:
        A, B, C = V[a], V[b], V[c]
        e1 = [B[i] - A[i] for i in range(3)]; e2 = [C[i] - A[i] for i in range(3)]
        p = [d[1] * e2[2] - d[2] * e2[1], d[2] * e2[0] - d[0] * e2[2], d[0] * e2[1] - d[1] * e2[0]]
        det = sum(e1[i] * p[i] for i in range(3))
        if abs(det) < 1e-9: continue
        s = [o[i] - A[i] for i in range(3)]; u = sum(s[i] * p[i] for i in range(3)) / det
        if u < 0 or u > 1: continue
        q = [s[1] * e1[2] - s[2] * e1[1], s[2] * e1[0] - s[0] * e1[2], s[0] * e1[1] - s[1] * e1[0]]
        v = sum(d[i] * q[i] for i in range(3)) / det
        if v < 0 or u + v > 1: continue
        t = sum(e2[i] * q[i] for i in range(3)) / det
        if t > 0: hits.append(t)
    return sorted(hits)


def span(s):
    a, b, st = (float(x) for x in s.split(":")); out = []; v = a
    while (st > 0 and v <= b) or (st < 0 and v >= b): out.append(v); v += st
    return out


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("obj", nargs="+")
    ap.add_argument("--rays"); ap.add_argument("--down"); ap.add_argument("--back")
    ap.add_argument("--y", type=float, default=40.0); ap.add_argument("--x", type=float, default=40.0)
    ap.add_argument("--from", dest="frm", type=float, default=120.0); ap.add_argument("--dir", type=float, default=-1.0)
    a = ap.parse_args()
    V, T = load(a.obj)
    if a.rays:
        for name, o, d in json.loads(a.rays): print(name, [round(t, 1) for t in ray(V, T, o, d)])
    if a.down:
        print(f"down at y {a.y:g} from z {a.frm:g}: the surfaces' z")
        for x in span(a.down): print(f"  x {x:6.0f}", [round(a.frm - t) for t in ray(V, T, (x, a.y, a.frm), (0, 0, -1))])
    if a.back:
        print(f"along x ({'back' if a.dir < 0 else 'forward'}) at y {a.y:g} from x {a.x:g}: the surfaces' x")
        for z in span(a.back): print(f"  z {z:6.0f}", [round(a.x + a.dir * t) for t in ray(V, T, (a.x, a.y, z), (a.dir, 0, 0))][:5])
    sys.stdout.flush()
