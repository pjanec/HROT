"""obj_door_cut.py - U-95 (user 2027-01-01: "every car be able to open the doors and play the animation for get in, get out"): cut a vehicle's DOORS out
of an OBJ that keeps its material GROUPS (hrot's export: "g MatN / usemtl MatN" per section, cm, +y = the car's LEFT), each door a UNION of boxes,
exactly (each triangle split on the box faces, its UVs interpolated - obj_box_cut.py's clipping). No Unreal.

    python scripts/unreal/obj_door_cut.py <in.obj> <out_dir> --name <Name> --doors '{"DoorFL": [[[x0,y0,z0],[x1,y1,z1]], ...], ...}'

Writes <out_dir>/SM_<Name>_Body.obj (what no door took) and SM_<Name>_<door>.obj, every one with the SAME groups (MatN) as the input, so a
material slot N is the input's slot N. A door with no triangles is not written. Prints each part's triangle count.
"""
import argparse, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))


def split(poly, axis, value, keep_below):
    """Sutherland-Hodgman on both sides of coordinate[axis] = value: (the side kept, the other side); a vertex is (pos, attrs) and every attribute
    (uv, normal) is interpolated - obj_box_cut.split, for any number of attributes"""
    inside = lambda p: (p[0][axis] <= value) if keep_below else (p[0][axis] >= value)
    a_out, b_out = [], []
    n = len(poly)
    for i in range(n):
        p, q = poly[i], poly[(i + 1) % n]
        pin, qin = inside(p), inside(q)
        (a_out if pin else b_out).append(p)
        if pin != qin:
            t = (value - p[0][axis]) / ((q[0][axis] - p[0][axis]) or 1e-12)
            x = (tuple(p[0][k] + (q[0][k] - p[0][k]) * t for k in range(3)), tuple(p[1][k] + (q[1][k] - p[1][k]) * t for k in range(len(p[1]))))
            a_out.append(x); b_out.append(x)
    return (a_out if len(a_out) >= 3 else None), (b_out if len(b_out) >= 3 else None)


def load(path):
    V, T, N, F = [], [], [], []   # F: (group, [(vi, ti, ni), ...])
    g = "Mat0"
    for l in open(path, encoding="utf-8", errors="replace"):
        if l.startswith("v "): V.append(tuple(map(float, l.split()[1:4])))
        elif l.startswith("vt "): T.append(tuple(map(float, l.split()[1:3])))
        elif l.startswith("vn "): N.append(tuple(map(float, l.split()[1:4])))
        elif l.startswith("usemtl "): g = l.split()[1]
        elif l.startswith("f "):
            c = [x.split("/") for x in l.split()[1:]]
            F.append((g, [(int(a[0]) - 1, int(a[1]) - 1 if len(a) > 1 and a[1] else -1, int(a[2]) - 1 if len(a) > 2 and a[2] else -1) for a in c]))
    return V, T, N, F


def clip_box(poly, lo, hi):
    """(inside, [outside pieces]) of a polygon [(pos, uv)] against one box"""
    outs, cur = [], poly
    for ax in range(3):
        for val, below in ((lo[ax], False), (hi[ax], True)):
            if cur is None: break
            keep, rest = split(cur, ax, val, below)
            if rest: outs.append(rest)
            cur = keep
    return cur, outs


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("obj"); ap.add_argument("out"); ap.add_argument("--name", required=True); ap.add_argument("--doors", required=True)
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True)
    doors = json.loads(a.doors)
    V, T, N, F = load(a.obj)
    parts = {"Body": []}; parts.update({d: [] for d in doors})
    for g, f in F:
        rest = [[(V[vi], (T[ti] if ti >= 0 else (0.0, 0.0)) + (N[ni] if ni >= 0 else (0.0, 0.0, 1.0))) for vi, ti, ni in f]]
        for d, boxes in doors.items():
            for lo, hi in boxes:
                nxt = []
                for p in rest:
                    ps = [q[0] for q in p]
                    if any(all(q[k] < lo[k] for q in ps) or all(q[k] > hi[k] for q in ps) for k in range(3)): nxt.append(p); continue
                    inside, outs = clip_box(p, lo, hi)
                    if inside: parts[d].append((g, inside))
                    nxt += outs
                rest = nxt
        for p in rest: parts["Body"].append((g, p))
    for part, polys in parts.items():
        if not polys: print(f"{part}: 0 triangles - not written"); continue
        fn = os.path.join(a.out, f"SM_{a.name}_{part}.obj")
        with open(fn, "w", encoding="ascii") as o:
            o.write("# obj_door_cut.py\n")
            vi = 0; body = []
            for g, p in polys:
                for pos, at in p:
                    nl = sum(c * c for c in at[2:5]) ** 0.5 or 1.0
                    o.write(f"v {pos[0]:.3f} {pos[1]:.3f} {pos[2]:.3f}\nvt {at[0]:.5f} {at[1]:.5f}\nvn {at[2]/nl:.4f} {at[3]/nl:.4f} {at[4]/nl:.4f}\n")
                idx = list(range(vi + 1, vi + 1 + len(p))); vi += len(p)
                body.append((g, idx))
            tris = 0
            for g in sorted({g for g, _ in body}, key=lambda s: int("".join(ch for ch in s if ch.isdigit()) or 0)):
                o.write(f"g {g}\nusemtl {g}\n")
                for gg, idx in body:
                    if gg != g: continue
                    for k in range(1, len(idx) - 1): o.write(f"f {idx[0]}/{idx[0]}/{idx[0]} {idx[k]}/{idx[k]}/{idx[k]} {idx[k+1]}/{idx[k+1]}/{idx[k+1]}\n"); tris += 1
        print(f"{part}: {tris} triangles -> {os.path.basename(fn)}")


if __name__ == "__main__":
    main()
