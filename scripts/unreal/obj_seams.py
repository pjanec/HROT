"""obj_seams.py - U-87: find a vehicle's DOOR SEAMS on its converted OBJ (hrot_gltf_kit.py's output: cm, x forward, +y = the car's left as the
OBJ stores it): a seam is a column of vertices at one x on the side skin. No Unreal.

    python scripts/unreal/obj_seams.py <mesh.obj> [--side left|right] [--z 50:150] [--min 6] [--skin 15]

Prints the bounds, then every x (2 cm bins) on the side skin (within --skin cm of the widest y) holding --min vertices or more, with their
z range - a door's edge shows as a tall column (the cruiser's front-door seam: x -21, z 38..94).
"""
import argparse, collections


def used_vertices(path):
    V, U = [], set()
    for l in open(path, encoding="utf-8", errors="replace"):
        if l.startswith("v "): V.append(tuple(map(float, l.split()[1:4])))
        elif l.startswith("f "):
            for t in l.split()[1:]: U.add(int(t.split("/")[0]) - 1)
    return [V[i] for i in U]


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("obj"); ap.add_argument("--side", default="left"); ap.add_argument("--z", default="50:150")
    ap.add_argument("--min", type=int, default=6); ap.add_argument("--skin", type=float, default=15.0)
    a = ap.parse_args()
    A = used_vertices(a.obj)
    print("bounds", [(round(min(v[i] for v in A)), round(max(v[i] for v in A))) for i in range(3)])
    z0, z1 = (float(x) for x in a.z.split(":"))
    if a.side == "left":
        edge = max(v[1] for v in A); side = [v for v in A if v[1] > edge - a.skin and z0 < v[2] < z1]
    else:
        edge = min(v[1] for v in A); side = [v for v in A if v[1] < edge + a.skin and z0 < v[2] < z1]
    print(f"side skin y {edge:.0f} ({a.side}), {len(side)} vertices in z {z0:g}..{z1:g}")
    h = collections.defaultdict(list)
    for v in side: h[round(v[0] / 2) * 2].append(v[2])
    for x in sorted(h):
        if len(h[x]) >= a.min: print(f"  x {x:5d}  {len(h[x]):4d}  z {min(h[x]):.0f}..{max(h[x]):.0f}")
