"""hrot_c130_gltf.py - U-49 (user 2026-12-22: "I found probably much more realistic model of C130 ... We will use this one", "The model is freely
usable"): the user's low-poly C-130 (a Blockbench glTF, its gear and gear doors separate nodes with a retract animation) turned into the IG's kit parts
- plain numpy, writes OBJ (z-up, cm, Unreal's y = -HROT's y) + the textures (PNG) + c130.json into --out:

    SM_HrotC130b_Body       the airframe, its tail's underside cut away where the ramp and the upper cargo door are
    SM_HrotC130b_Ramp       the first 3.2 m of the underside's slope (three strips, 3.1 m wide), hinged at its front edge
    SM_HrotC130b_CargoDoor  the rest of the slope up to the tail cone, hinged at its rear (top) edge - it swings up into the tail
    SM_HrotC130b_Gear       the gear and its doors in the gear-DOWN pose (the animation's first frame): hidden in flight (CE-13145)

At 2x the file's units (29.7 m long). HROT's frame: x forward (the nose), y left, z up from the GROUND under the wheels; the origin under the proposed
centre of gravity (the wing's quarter chord, x 0 of the model) - NOTE_UnrealIg_To_Backend_C130_New_Model.md. Faces keep the glTF's materials (Mat<i>),
UVs flipped to OBJ's (v up); flat normals (a low-poly model).

    python scripts/unreal/hrot_c130_gltf.py --gltf <model.gltf> --out <dir>
"""
import argparse, base64, json, os
import numpy as np

K = 2.0                                  # the file's units -> metres
RAMP_FROM, RAMP_TO, DOOR_TO = -5.64, -8.84, -13.75   # x of the underside's slope: the hinge, the ramp's lip / the door's front edge, the door's top


def load(path):
    g = json.load(open(path, encoding="utf-8"))
    buf = base64.b64decode(g["buffers"][0]["uri"].split(",", 1)[1])

    def acc(i):
        a = g["accessors"][i]; bv = g["bufferViews"][a["bufferView"]]
        n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
        dt = {5126: np.float32, 5123: np.uint16, 5125: np.uint32}[a["componentType"]]
        return np.frombuffer(buf, dt, count=a["count"] * n, offset=bv.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, n).astype(float)
    return g, acc


def qm(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def world(g, acc, t=0.0):
    """every node's world matrix at animation time t (the gear's animation: t 0 = down)"""
    L = {i: [np.array(n.get("translation", [0, 0, 0]), float), np.array(n.get("rotation", [0, 0, 0, 1]), float), np.array(n.get("scale", [1, 1, 1]), float)]
         for i, n in enumerate(g["nodes"])}
    for an in g.get("animations", []):
        for c in an["channels"]:
            s = an["samplers"][c["sampler"]]; T = acc(s["input"]).ravel(); V = acc(s["output"])
            k = max(0, min(int(np.searchsorted(T, t, side="right")) - 1, len(T) - 1))
            v = V[k] if k == len(T) - 1 else V[k] + (V[k + 1] - V[k]) * ((t - T[k]) / (T[k + 1] - T[k]))
            L[c["target"]["node"]][0 if c["target"]["path"] == "translation" else 1] = v
    par = {ch: i for i, n in enumerate(g["nodes"]) for ch in n.get("children", [])}

    def M(i):
        m = np.eye(4); m[:3, :3] = qm(L[i][1]) * L[i][2]; m[:3, 3] = L[i][0]
        return M(par[i]) @ m if i in par else m
    return M


def triangles(g, acc, M):
    """[(node, material, xyz (3x3, HROT m), uv (3x2))] - glTF y-up with the nose at -z -> HROT x = -z, y = -x, z = y"""
    out = []
    for i, n in enumerate(g["nodes"]):
        if "mesh" not in n: continue
        W = M(i)
        for p in g["meshes"][n["mesh"]]["primitives"]:
            P = acc(p["attributes"]["POSITION"]); U = acc(p["attributes"]["TEXCOORD_0"]) if "TEXCOORD_0" in p["attributes"] else np.zeros((len(P), 2))
            Q = (W @ np.c_[P, np.ones(len(P))].T).T[:, :3] * K
            H = np.c_[-Q[:, 2], -Q[:, 0], Q[:, 1]]
            I = acc(p["indices"]).ravel().astype(int) if "indices" in p else np.arange(len(P))
            for k in range(0, len(I), 3):
                out.append((i, p.get("material", 0), H[I[k:k + 3]], U[I[k:k + 3]]))
    return out


def clip(poly, uv, c, keep_below):
    """Sutherland-Hodgman against the plane x = c; keeps x <= c (keep_below) or x >= c, UVs interpolated"""
    P, U = [], []
    n = len(poly)
    for k in range(n):
        a, b, ua, ub = poly[k], poly[(k + 1) % n], uv[k], uv[(k + 1) % n]
        ina, inb = (a[0] <= c) == keep_below, (b[0] <= c) == keep_below
        if ina: P.append(a); U.append(ua)
        if ina != inb:
            t = (c - a[0]) / (b[0] - a[0]); P.append(a + (b - a) * t); U.append(ua + (ub - ua) * t)
    return P, U


def band(poly, uv, lo, hi):
    P, U = clip(list(poly), list(uv), hi, True)
    if len(P) >= 3: P, U = clip(P, U, lo, False)
    return P, U


class Obj:
    def __init__(self): self.v, self.vt, self.vn, self.f = [], [], [], {}

    def poly(self, mat, P, U):
        if len(P) < 3: return
        P = [np.asarray(p, float) for p in P]
        nrm = np.cross(P[1] - P[0], P[2] - P[0]); L = np.linalg.norm(nrm)
        if L < 1e-12: return
        nrm /= L
        b = len(self.v); self.v += P; self.vt += [(u[0], 1.0 - u[1]) for u in U]; self.vn.append(nrm); ni = len(self.vn)
        for k in range(1, len(P) - 1):
            self.f.setdefault(mat, []).append(((b, b + k, b + k + 1), ni))

    def write(self, fn):
        with open(fn, "w", encoding="ascii") as o:
            o.write("# hrot_c130_gltf.py\n")
            for x, y, z in self.v: o.write(f"v {x * 100:.3f} {y * 100:.3f} {z * 100:.3f}\n")   # ⚠ Unreal's OBJ import flips y itself (measured 2026-12-23: writing -y mirrored the model)
            for u, w in self.vt: o.write(f"vt {u:.5f} {w:.5f}\n")
            for x, y, z in self.vn: o.write(f"vn {x:.4f} {y:.4f} {z:.4f}\n")
            for mat in sorted(self.f):
                o.write(f"g Mat{mat}\nusemtl Mat{mat}\n")
                for (a, b, c), n in self.f[mat]:   # the y mirror flips the handedness: c, b keeps the faces outward
                    o.write(f"f {a + 1}/{a + 1}/{n} {b + 1}/{b + 1}/{n} {c + 1}/{c + 1}/{n}\n")

    def count(self): return sum(len(v) for v in self.f.values())


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--gltf", required=True); ap.add_argument("--out", required=True)
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True)
    g, acc = load(a.gltf)
    M = world(g, acc, 0.0)
    tris = triangles(g, acc, M)
    ground = min(t[2][:, 2].min() for t in tris)
    body_node = next(i for i, n in enumerate(g["nodes"]) if n.get("mesh") == 0)
    parts = {k: Obj() for k in ("Body", "Ramp", "CargoDoor", "Gear")}
    cut = 0
    for node, mat, P, U in tris:
        P = P.copy(); P[:, 2] -= ground
        if node != body_node:   # the gear and its doors (low, under the fuselage); the antennas and beacons on the roof stay with the body
            parts["Gear" if P[:, 2].max() < 2.2 else "Body"].poly(mat, list(P), list(U)); continue
        nz = np.cross(P[1] - P[0], P[2] - P[0])
        under = (P[:, 0].min() >= DOOR_TO - 0.02 and P[:, 0].max() <= RAMP_FROM + 0.02 and np.abs(P[:, 1]).max() <= 1.57 and nz[2] < 0
                 and P[:, 2].max() <= 3.2)   # the tail's underside: the three sloped strips (y within +-1.56), facing down
        if not under: parts["Body"].poly(mat, list(P), list(U)); continue
        cut += 1
        for name, lo, hi in (("Ramp", RAMP_TO, RAMP_FROM), ("CargoDoor", DOOR_TO, RAMP_TO)):
            Q, V = band(P, U, lo, hi)
            parts[name].poly(mat, Q, V)
    res = {"ground": ground, "underside_triangles_cut": cut, "items": []}
    for name, o in parts.items():
        fn = f"SM_HrotC130b_{name}.obj"; o.write(os.path.join(a.out, fn))
        res["items"].append({"name": f"SM_HrotC130b_{name}", "file": fn, "tris": o.count(), "materials": sorted(o.f)})
        print(f"{name}: {o.count()} triangles, materials {sorted(o.f)}")
    for i, m in enumerate(g["materials"]):   # the textures: Mat<i>.png
        t = m.get("pbrMetallicRoughness", {}).get("baseColorTexture")
        if not t: continue
        uri = g["images"][g["textures"][t["index"]]["source"]]["uri"]
        open(os.path.join(a.out, f"Mat{i}.png"), "wb").write(base64.b64decode(uri.split(",", 1)[1]))
    res["hinges"] = {"ramp": {"x": RAMP_FROM, "z": None}, "door": {"x": DOOR_TO}}
    json.dump(res, open(os.path.join(a.out, "c130.json"), "w"), indent=1)
    print(f"ground {ground:.3f}, underside triangles cut {cut}")


if __name__ == "__main__":
    main()
