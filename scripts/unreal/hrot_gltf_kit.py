"""hrot_gltf_kit.py - U-50 (user 2026-12-22: "are they usable instead of our existing usually much more ugly models?" ... "please keep importing what you
can"): a downloaded glTF vehicle (Sketchfab, CC-BY) turned into the IG's vehicle-kit PARTS - OBJ per part in HROT's frame (x forward, y left, z up,
metres -> cm, written as it is: Unreal's OBJ import flips y itself), the ground at z 0, the origin under the hull's middle - plus its base-colour textures and a json of the pivots.

    python scripts/unreal/hrot_gltf_kit.py --gltf <scene.gltf> --out <dir> --name T72 --length 9.53 --forward +z --spec '<json>'

--forward   which glTF axis the nose points along (+z, -z, +x, -x); glTF is y-up
--yaw       then turn it about the vertical (degrees, + = nose left) - for a model turned in its own file
--up        which glTF axis is UP (default +y; b16 2026-12-25: the minigun's file lies on its side, up = -x) - turned onto +y before --forward
--scale     model units -> metres directly, instead of --length (a weapon whose footprint is not its real length: a mortar's tube leans)
spec "measureBelow": f - length and middle measured on what lies below f of the height (a helicopter's fuselage, not its blades)
--length    the real overall length (m) - the model is scaled to it
--spec      {"parts": {"Hull": ".*", "Turret": "Turret.*"},        node-name regexes (or "#14" = node index 14), first match wins (a node matching none goes to the first part)
             "cuts": [{"from": "Turret", "to": "Gun", "box": [[x0, y0, z0], [x1, y1, z1]]}],   triangles whose centroid lies in the box (OUTPUT frame, m) move ("clip": true = split exactly on the box, U-68); "outside": [cx, cy, r] = and farther than r from that vertical axis
             "hull": "Hull"}                                       the part whose footprint centres the origin ("*" = the whole model)
            a part named "_..." is LEFT OUT (not written, not measured: the M120's ammunition boxes); a cut may give "seg": [[x0,y0,z0],[x1,y1,z1]], "r": r
            instead of / as well as "box": triangles whose centroid lies within r of that segment (a slanted barrel's cradle, b16)
Prints and writes each part's bounds; the turret ring and the gun's trunnion are read off them by the caller (the kit job).
"""
import argparse, json, os, re, shutil
import numpy as np


def qm(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def load(path):
    g = json.load(open(path, encoding="utf-8")); base = os.path.dirname(path)
    buf = open(os.path.join(base, g["buffers"][0]["uri"]), "rb").read()

    def acc(i):
        x = g["accessors"][i]; bv = g["bufferViews"][x["bufferView"]]; n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}[x["type"]]
        dt = {5126: np.float32, 5123: np.uint16, 5125: np.uint32, 5121: np.uint8, 5122: np.int16, 5120: np.int8}[x["componentType"]]
        stride = bv.get("byteStride", 0); off = bv.get("byteOffset", 0) + x.get("byteOffset", 0); item = np.dtype(dt).itemsize * n
        if stride and stride != item:
            arr = np.stack([np.frombuffer(buf, dt, count=n, offset=off + k * stride) for k in range(x["count"])])
        else:
            arr = np.frombuffer(buf, dt, count=x["count"] * n, offset=off).reshape(-1, n)
        arr = arr.astype(float)
        if x.get("normalized") and dt in (np.uint16, np.uint8): arr /= np.iinfo(dt).max
        return arr
    return g, acc, base


def main():
    ap = argparse.ArgumentParser()
    for k in ("gltf", "out", "name", "forward", "spec"): ap.add_argument("--" + k, required=True)
    ap.add_argument("--length", type=float, default=0.0)
    ap.add_argument("--scale", type=float, default=0.0)   # b16: model units -> metres, instead of --length
    ap.add_argument("--up", default="+y")                 # b16: the glTF axis that is up (the minigun: -x)
    ap.add_argument("--yaw", type=float, default=0.0)   # a model turned about the vertical in its own file (the MH-6: 45 deg) - degrees, + turns the nose left
    a = ap.parse_args(); os.makedirs(a.out, exist_ok=True); spec = json.loads(a.spec)
    g, acc, base = load(a.gltf)
    par = {ch: i for i, n in enumerate(g["nodes"]) for ch in n.get("children", [])}

    def M(i):
        n = g["nodes"][i]
        if "matrix" in n: m = np.array(n["matrix"]).reshape(4, 4).T
        else:
            m = np.eye(4); m[:3, :3] = qm(n.get("rotation", [0, 0, 0, 1])) * np.array(n.get("scale", [1, 1, 1])); m[:3, 3] = n.get("translation", [0, 0, 0])
        return M(par[i]) @ m if i in par else m
    # glTF (x, y up, z) -> HROT (x fwd, y left, z up) by the nose axis
    fwd = {"+z": lambda P: np.c_[P[:, 2], P[:, 0], P[:, 1]], "-z": lambda P: np.c_[-P[:, 2], -P[:, 0], P[:, 1]],
           "+x": lambda P: np.c_[P[:, 0], -P[:, 2], P[:, 1]], "-x": lambda P: np.c_[-P[:, 0], P[:, 2], P[:, 1]]}[a.forward]
    UPM = {"+y": np.eye(3), "-x": np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1]]), "+x": np.array([[0, -1, 0], [1, 0, 0], [0, 0, 1]]),
           "+z": np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]]), "-z": np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]])}[a.up]   # rows: the new x, y, z
    fwd0 = fwd; fwd = lambda P: fwd0(P @ UPM.T)
    yr = np.radians(a.yaw); YAW = np.array([[np.cos(yr), -np.sin(yr), 0], [np.sin(yr), np.cos(yr), 0], [0, 0, 1]])
    names = list(spec["parts"]); tris = {p: [] for p in names}
    for i, n in enumerate(g["nodes"]):
        if "mesh" not in n: continue
        # a regex matches the node's name OR "#<node index>" (the LCT ferry: every node is "Material2" - its bow ramp is node #14)
        part = next((p for p in names if re.fullmatch(spec["parts"][p], n.get("name", "")) or re.fullmatch(spec["parts"][p], f"#{i}")), names[0])
        W = M(i)
        sk = g["skins"][n["skin"]] if "skin" in n else None   # a SKINNED mesh (the Pelican): its vertices follow its joints (bind pose), the node's own transform is ignored (glTF spec)
        if sk: JM = [M(j) @ ib for j, ib in zip(sk["joints"], acc(sk["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1))]
        for pr in g["meshes"][n["mesh"]]["primitives"]:
            if pr.get("mode", 4) != 4: continue
            P = acc(pr["attributes"]["POSITION"]); U = acc(pr["attributes"]["TEXCOORD_0"]) if "TEXCOORD_0" in pr["attributes"] else np.zeros((len(P), 2))
            if sk and "JOINTS_0" in pr["attributes"]:
                J = acc(pr["attributes"]["JOINTS_0"]).astype(int); Wt = acc(pr["attributes"]["WEIGHTS_0"]); Ph = np.c_[P, np.ones(len(P))]; Q = np.zeros((len(P), 3))
                for c_ in range(J.shape[1]):
                    T = np.stack(JM)[J[:, c_]]; Q += Wt[:, c_:c_ + 1] * np.einsum("nij,nj->ni", T, Ph)[:, :3]
                H = fwd(Q) @ YAW.T
            else:
                H = fwd((W @ np.c_[P, np.ones(len(P))].T).T[:, :3]) @ YAW.T
            I = (acc(pr["indices"]).ravel().astype(int) if "indices" in pr else np.arange(len(P))).reshape(-1, 3)
            if not sk and np.linalg.det(W[:3, :3]) < 0: I = I[:, ::-1]   # b16: a MIRRORED node (negative scale) turns its faces inside out - wind them back (the pickup)
            tris[part].append([pr.get("material", 0), H, U, I])
    allp = np.vstack([H[np.unique(I)] for p_, L in tris.items() if not p_.startswith("_") for _, H, _, I in L if len(I)])   # only vertices a triangle uses: a stray unreferenced one (the Sea Trident's 10 m spike) must not set the size
    hull = allp if spec.get("hull") == "*" else np.vstack([H[np.unique(I)] for _, H, _, I in tris[spec.get("hull", names[0])] if len(I)])   # "*": the whole vehicle
    if "measureBelow" in spec:   # a helicopter: its length (and middle) from the FUSELAGE - what lies below this fraction of the height, not the blades
        z0 = allp[:, 2].min(); hull = hull[hull[:, 2] < z0 + spec["measureBelow"] * (allp[:, 2].max() - z0)]
    L = hull if "measureBelow" in spec else allp
    k = a.scale if a.scale > 0 else a.length / (L[:, 0].max() - L[:, 0].min())
    c = np.array([(hull[:, 0].min() + hull[:, 0].max()) / 2, (hull[:, 1].min() + hull[:, 1].max()) / 2, allp[:, 2].min()])
    for L in tris.values():
        for t in L: t[1] = (t[1] - c) * k
    for cut in spec.get("cuts", []):   # move triangles by centroid
        lo, hi = (np.array(cut["box"][0]), np.array(cut["box"][1])) if "box" in cut else (np.full(3, -1e9), np.full(3, 1e9)); moved = 0
        sg = (np.array(cut["seg"][0]), np.array(cut["seg"][1]), float(cut["r"])) if "seg" in cut else None   # b16: within r of a segment
        ox = cut.get("outside")   # [cx, cy, r]: and farther than r from that vertical axis - a rotor's blades, not the spine under them (the Comanche)
        def sel(C):
            m = np.all((C >= lo) & (C <= hi), 1)
            if sg:
                d_ = sg[1] - sg[0]; t_ = np.clip((C - sg[0]) @ d_ / (d_ @ d_), 0, 1)
                m &= np.linalg.norm(C - (sg[0] + t_[:, None] * d_), axis=1) <= sg[2]
            return m & (np.hypot(C[:, 0] - ox[0], C[:, 1] - ox[1]) > ox[2]) if ox else m
        if cut.get("clip") and "box" in cut and not sg and not ox:   # U-68: an EXACT box cut - triangles crossing a box face are SPLIT on it (Sutherland-
            # Hodgman per face), so the cut's outline is the box, not a saw-tooth of whole triangles (the ambulance's rear doors)
            new_from = []
            for mat, H, U, I in tris[cut["from"]]:
                Hs, Us = list(H), list(U); ins, outs = [], []
                def add(v, uv): Hs.append(v); Us.append(uv); return len(Hs) - 1
                for tri in I:
                    P0 = [(H[j], U[j], j) for j in tri]
                    if np.all([(lo <= H[j]).all() and (H[j] <= hi).all() for j in tri]): ins.append(tri); continue
                    if any(all(H[j][ax] < lo[ax] for j in tri) or all(H[j][ax] > hi[ax] for j in tri) for ax in range(3)): outs.append(tri); continue
                    poly = P0
                    for ax in range(3):
                        for bound, keep_le in ((lo[ax], False), (hi[ax], True)):
                            inside, outside = [], []
                            for k_ in range(len(poly)):
                                A_, B_ = poly[k_], poly[(k_ + 1) % len(poly)]
                                da = (A_[0][ax] - bound) * (-1 if keep_le else 1); db = (B_[0][ax] - bound) * (-1 if keep_le else 1)   # >= 0: kept side
                                (inside if da >= 0 else outside).append(A_)
                                if (da >= 0) != (db >= 0):
                                    t_ = da / (da - db); v = A_[0] + t_ * (B_[0] - A_[0]); uv = A_[1] + t_ * (B_[1] - A_[1])
                                    q = (v, uv, add(v, uv)); inside.append(q); outside.append(q)
                            for k_ in range(1, len(outside) - 1): outs.append([outside[0][2], outside[k_][2], outside[k_ + 1][2]])
                            poly = inside
                            if len(poly) < 3: break
                        if len(poly) < 3: break
                    for k_ in range(1, len(poly) - 1): ins.append([poly[0][2], poly[k_][2], poly[k_ + 1][2]])
                Hn, Un = np.array(Hs), np.array(Us)
                if ins: tris.setdefault(cut["to"], []).append([mat, Hn, Un, np.array(ins, int).reshape(-1, 3)]); moved += len(ins)
                new_from.append([mat, Hn, Un, np.array(outs, int).reshape(-1, 3)])
            tris[cut["from"]] = new_from
            print(f"cut {cut['from']} -> {cut['to']}: {moved} triangles (clipped)")
            continue
        for mat, H, U, I in tris[cut["from"]]:
            inb = sel(H[I].mean(1))
            if inb.any():
                tris.setdefault(cut["to"], []).append([mat, H, U, I[inb]]); moved += int(inb.sum())
        for t in tris[cut["from"]]:
            t[3] = t[3][~sel(t[1][t[3]].mean(1))]
        print(f"cut {cut['from']} -> {cut['to']}: {moved} triangles")
    out = {"name": a.name, "scale": k, "parts": {}, "materials": {}}
    for part, L in tris.items():
        if not L or part.startswith("_"): continue   # b16: a left-out part
        fn = f"SM_{a.name}_{part}.obj"; vb = 0; groups = {}
        P_all = []
        with open(os.path.join(a.out, fn), "w", encoding="ascii") as o:
            o.write("# hrot_gltf_kit.py\n")
            for mat, H, U, I in L:
                for x, y, z in H: o.write(f"v {x * 100:.3f} {y * 100:.3f} {z * 100:.3f}\n")   # ⚠ measured 2026-12-23: Unreal's OBJ import flips y itself (Unreal y = -OBJ y): writing -y MIRRORED every model
                for u, w in U: o.write(f"vt {u:.5f} {1 - w:.5f}\n")
                groups.setdefault(mat, []).append((vb, I)); vb += len(H)
                if len(I): P_all.append(H[np.unique(I)])
            for mat, lst in groups.items():
                o.write(f"g Mat{mat}\nusemtl Mat{mat}\n")
                for b, I in lst:
                    for t in I: o.write(f"f {b + t[0] + 1}/{b + t[0] + 1} {b + t[1] + 1}/{b + t[1] + 1} {b + t[2] + 1}/{b + t[2] + 1}\n")   # HROT's frame is right-handed like OBJ: the glTF winding as it is
        P = np.vstack(P_all); n_tris = int(sum(len(I) for _, _, _, I in L))
        out["parts"][part] = {"file": fn, "tris": n_tris, "min": P.min(0).round(3).tolist(), "max": P.max(0).round(3).tolist(), "materials": sorted(groups)}
        print(f"{part}: {n_tris} triangles, x {P[:, 0].min():.2f}..{P[:, 0].max():.2f} y {P[:, 1].min():.2f}..{P[:, 1].max():.2f} z {P[:, 2].min():.2f}..{P[:, 2].max():.2f}")
    for mi, m in enumerate(g.get("materials", [])):
        t = m.get("pbrMetallicRoughness", {}).get("baseColorTexture"); f = m.get("pbrMetallicRoughness", {}).get("baseColorFactor")
        sg = m.get("extensions", {}).get("KHR_materials_pbrSpecularGlossiness", {})   # the older spec-gloss model (the cutter): its diffuse IS the base colour
        t = t or sg.get("diffuseTexture"); f = f or sg.get("diffuseFactor")
        look = {"twoSided": bool(m.get("doubleSided")), "alpha": m.get("alphaMode", "OPAQUE")}   # the glTF's own: a one-plane wall is TWO-sided
        if look["alpha"] == "BLEND" and (f or [1, 1, 1, 1])[3] < 0.5:   # see-through GLASS (the MH-6's canopy: 10 % opaque) - ⛔ the cut-out material drew it SOLID
            out["materials"][mi] = {"color": [0.03, 0.045, 0.05, 1], **look, "alpha": "OPAQUE", "glass": True}; continue   # a dark tinted pane, like the other kits' glass
        if t and g["images"][g["textures"][t["index"]]["source"]].get("uri"):
            uri = g["images"][g["textures"][t["index"]]["source"]]["uri"]; ext = os.path.splitext(uri)[1] or ".png"
            dst = f"{a.name}_Mat{mi}{ext}"; shutil.copy(os.path.join(base, uri), os.path.join(a.out, dst)); out["materials"][mi] = {"tex": dst, **look}
        else:
            out["materials"][mi] = {"color": f or [0.5, 0.5, 0.5, 1], **look}
    json.dump(out, open(os.path.join(a.out, a.name + ".json"), "w"), indent=1)
    print(f"scale {k:.4f}")


if __name__ == "__main__":
    main()
