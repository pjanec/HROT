"""gun_obj_fix.py - U-97 (user 2027-01-01: "It would be nice to have different weapon type which looks as what it should be"): the last turn of a
hand weapon converted by hrot_gltf_kit.py (OBJ, cm, x forward, z up) - some downloads lie on their side, point backwards, tilt their barrel or carry
a loose spare magazine. Drops triangles by a box (cm, the INPUT frame), rolls about the barrel, turns about the vertical, pitches the barrel level,
then re-centres: x centred on the length, y on the width, z from 0.

    python scripts/unreal/gun_obj_fix.py <in.obj> <out.obj> [--drop x0,y0,z0,x1,y1,z1]... [--roll deg] [--yaw deg] [--pitch deg]
"""
import argparse, math
import numpy as np


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src"); ap.add_argument("dst")
    ap.add_argument("--drop", action="append", default=[])
    ap.add_argument("--dropout", action="append", default=[])   # a box in the OUTPUT frame (cm, after the turns and the re-centring)
    ap.add_argument("--roll", type=float, default=0.0)    # about x (+ turns +y toward +z)
    ap.add_argument("--yaw", type=float, default=0.0)     # about z (180: the muzzle was at -x)
    ap.add_argument("--pitch", type=float, default=0.0)   # about y (+ lowers the muzzle)
    a = ap.parse_args()
    head, V, T, F = [], [], [], []   # F: (line prefix, [(v, vt)]) keeping usemtl / g lines in order
    for l in open(a.src, encoding="utf-8"):
        if l.startswith("v "): V.append([float(x) for x in l.split()[1:4]])
        elif l.startswith("vt "): T.append(l)
        elif l.startswith("f "): F.append([tuple(int(i) for i in t.split("/")[:2]) for t in l.split()[1:]])
        else: F.append(l)
    V = np.array(V)
    boxes = [np.array([float(x) for x in d.split(",")]).reshape(2, 3) for d in a.drop]
    keep, dropped = [], 0
    for f in F:
        if isinstance(f, str): keep.append(f); continue
        c = V[[i - 1 for i, _ in f]].mean(0)
        if any(np.all((c >= b[0]) & (c <= b[1])) for b in boxes): dropped += 1; continue
        keep.append(f)
    r, y, p = (math.radians(v) for v in (a.roll, a.yaw, a.pitch))
    Rx = np.array([[1, 0, 0], [0, math.cos(r), -math.sin(r)], [0, math.sin(r), math.cos(r)]])
    Rz = np.array([[math.cos(y), -math.sin(y), 0], [math.sin(y), math.cos(y), 0], [0, 0, 1]])
    Ry = np.array([[math.cos(p), 0, math.sin(p)], [0, 1, 0], [-math.sin(p), 0, math.cos(p)]])
    W = V @ (Ry @ Rz @ Rx).T
    used = sorted({i - 1 for f in keep if not isinstance(f, str) for i, _ in f})
    U = W[used]
    W -= np.array([(U[:, 0].min() + U[:, 0].max()) / 2, (U[:, 1].min() + U[:, 1].max()) / 2, U[:, 2].min()])
    if a.dropout:   # then re-centred again on what is left
        outs = [np.array([float(x) for x in d.split(",")]).reshape(2, 3) for d in a.dropout]; k2 = []
        for f in keep:
            if not isinstance(f, str) and any(np.all((W[[i - 1 for i, _ in f]].mean(0) >= b[0]) & (W[[i - 1 for i, _ in f]].mean(0) <= b[1])) for b in outs): dropped += 1; continue
            k2.append(f)
        keep = k2; used = sorted({i - 1 for f in keep if not isinstance(f, str) for i, _ in f}); U = W[used]
        W -= np.array([(U[:, 0].min() + U[:, 0].max()) / 2, (U[:, 1].min() + U[:, 1].max()) / 2, U[:, 2].min()])
    with open(a.dst, "w", encoding="utf-8") as o:
        o.write("# gun_obj_fix.py\n")
        for v in W: o.write(f"v {v[0]:.3f} {v[1]:.3f} {v[2]:.3f}\n")
        for t in T: o.write(t)
        for f in keep: o.write(f if isinstance(f, str) else "f " + " ".join(f"{i}/{t}" for i, t in f) + "\n")
    U = W[used]
    print(f"{a.dst}: dropped {dropped} triangles; x {U[:,0].min():.1f}..{U[:,0].max():.1f} y {U[:,1].min():.1f}..{U[:,1].max():.1f} z {U[:,2].min():.1f}..{U[:,2].max():.1f} cm")


if __name__ == "__main__":
    main()
