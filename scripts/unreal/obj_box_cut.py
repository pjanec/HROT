"""obj_box_cut.py - U-87l: cut parts out of an OBJ mesh by axis-aligned boxes, EXACTLY (each triangle split on the box's planes, its texture
coordinates interpolated) - for a mesh with no glTF source (a purchased pack's, exported from the editor: the VAB, whose rear doors exist only in
its texture). No Unreal.

    python scripts/unreal/obj_box_cut.py <in.obj> <out_dir> --name <Name> --parts '{"RearDoorL": [[x0, y0, z0], [x1, y1, z1]], ...}'

Writes <out_dir>/SM_<Name>_Body.obj (what no box took) and SM_<Name>_<part>.obj per part (cm, the input's frame: the hrot_gltf_kit.py OBJ convention,
+y = the vehicle's LEFT - Unreal's OBJ import flips y itself), and <Name>.json in the converter's format (parts, one material slot 0) for
hrot_kit_assets.py. A polygon fan-triangulates (the pieces are convex).
"""
import argparse, json, os


def load(path):
    V, T, F = [], [], []
    for l in open(path, encoding="utf-8", errors="replace"):
        if l.startswith("v "): V.append(tuple(map(float, l.split()[1:4])))
        elif l.startswith("vt "): T.append(tuple(map(float, l.split()[1:3])))
        elif l.startswith("f "):
            c = [x.split("/") for x in l.split()[1:]]
            F.append([(int(a[0]) - 1, int(a[1]) - 1 if len(a) > 1 and a[1] else -1) for a in c])
    return V, T, F


def split(poly, axis, value, keep_below):
    """Sutherland-Hodgman on both sides of the plane coordinate[axis] = value: (the side kept, the other side)"""
    inside = lambda p: (p[0][axis] <= value) if keep_below else (p[0][axis] >= value)
    a_out, b_out = [], []
    n = len(poly)
    for i in range(n):
        p, q = poly[i], poly[(i + 1) % n]
        pin, qin = inside(p), inside(q)
        (a_out if pin else b_out).append(p)
        if pin != qin:
            t = (value - p[0][axis]) / ((q[0][axis] - p[0][axis]) or 1e-12)
            x = (tuple(p[0][k] + (q[0][k] - p[0][k]) * t for k in range(3)), tuple(p[1][k] + (q[1][k] - p[1][k]) * t for k in range(2)))
            a_out.append(x); b_out.append(x)
    return (a_out if len(a_out) >= 3 else None), (b_out if len(b_out) >= 3 else None)


def cut(poly, box):
    """(the part of poly inside box or None, [the pieces outside])"""
    outside = []
    (x0, y0, z0), (x1, y1, z1) = box
    for axis, value, below in ((0, x0, False), (0, x1, True), (1, y0, False), (1, y1, True), (2, z0, False), (2, z1, True)):
        keep, other = split(poly, axis, value, below)
        if other: outside.append(other)
        if not keep: return None, outside
        poly = keep
    return poly, outside


def write(path, polys):
    with open(path, "w") as f:
        k = 0
        for poly in polys:
            for p, uv in poly: f.write(f"v {p[0]:.4f} {p[1]:.4f} {p[2]:.4f}\nvt {uv[0]:.6f} {uv[1]:.6f}\n")
            for i in range(1, len(poly) - 1):
                f.write(f"f {k+1}/{k+1} {k+i+1}/{k+i+1} {k+i+2}/{k+i+2}\n")
            k += len(poly)
    return sum(len(p) - 2 for p in polys)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("obj"); ap.add_argument("out"); ap.add_argument("--name", required=True); ap.add_argument("--parts", required=True)
    a = ap.parse_args()
    V, T, F = load(a.obj)
    parts = json.loads(a.parts)
    out = {n: [] for n in parts}; body = []
    for f in F:
        polys = [[(V[vi], T[ti] if ti >= 0 else (0.0, 0.0)) for vi, ti in f]]
        for n, box in parts.items():
            rest = []
            for poly in polys:
                inside, outside = cut(poly, box)
                if inside: out[n].append(inside)
                rest += outside
            polys = rest
        body += polys
    os.makedirs(a.out, exist_ok=True)
    meta = {"name": a.name, "parts": {}, "materials": {"0": {"color": [0.2, 0.25, 0.15]}}}
    for n, polys in [("Body", body)] + list(out.items()):
        fn = f"SM_{a.name}_{n}.obj"; tris = write(os.path.join(a.out, fn), polys)
        pts = [p for poly in polys for p, _ in poly]
        meta["parts"][n] = {"file": fn, "tris": tris, "materials": [0],
                            "min": [round(min(p[k] for p in pts) / 100, 3) for k in range(3)] if pts else None,
                            "max": [round(max(p[k] for p in pts) / 100, 3) for k in range(3)] if pts else None}
        print(n, tris, "triangles", meta["parts"][n]["min"], meta["parts"][n]["max"])
    json.dump(meta, open(os.path.join(a.out, f"{a.name}.json"), "w"), indent=1)
