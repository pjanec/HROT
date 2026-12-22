"""hrot_gltf_clips.py - U-50 (user 2026-12-22: "the Take 001 is usually a set of various animations chained together"): a rigged glTF animal whose
ONE take chains several clips is rewritten with NAMED clips cut out of it by time - each keyed from 0, the rest of the file untouched (mesh, skin,
textures) - so Unreal imports one AnimSequence per clip on the same skeleton.

    python scripts/unreal/hrot_gltf_clips.py --gltf <in.gltf> --out <out.gltf> --clip Idle=1.2:4.0 --clip Walk=0:1.2 ...
    (a clip may name the take it is cut from: Walk=0:1.2@1; default the first) ; --keep keeps the file's own animations too

The new keyframe data is appended to the file's buffer (a second .bin beside the output); textures are copied next to it.
"""
import argparse, json, os, shutil
import numpy as np


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--gltf", required=True); ap.add_argument("--out", required=True)
    ap.add_argument("--clip", action="append", default=[]); ap.add_argument("--keep", action="store_true")
    ap.add_argument("--scale", type=float, default=1.0, help="a uniform scale on a new root above the scene (the file's units -> real size; riders on a SCALED actor would shrink)")
    ap.add_argument("--center", default="", help="a joint-name regex: the new root also moves that joint (its rest pose) over the origin, horizontally")
    ap.add_argument("--merge", action="store_true", help="every skinned mesh node that shares the first one's skin is folded into it (ONE body mesh)")
    a = ap.parse_args()
    src = os.path.dirname(os.path.abspath(a.gltf)); dst = os.path.dirname(os.path.abspath(a.out)); os.makedirs(dst, exist_ok=True)
    g = json.load(open(a.gltf, encoding="utf-8"))
    buf = open(os.path.join(src, g["buffers"][0]["uri"]), "rb").read()

    def acc(i):
        x = g["accessors"][i]; bv = g["bufferViews"][x["bufferView"]]; n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[x["type"]]
        return np.frombuffer(buf, np.float32, count=x["count"] * n, offset=bv.get("byteOffset", 0) + x.get("byteOffset", 0)).reshape(-1, n)
    extra = bytearray(); new_bin = 1; g["buffers"].append({"uri": os.path.splitext(os.path.basename(a.out))[0] + "_clips.bin", "byteLength": 0})

    def add(arr, typ):
        nonlocal extra
        arr = np.ascontiguousarray(arr, np.float32)
        while len(extra) % 4: extra += b"\0"
        off = len(extra); extra += arr.tobytes()
        g["bufferViews"].append({"buffer": new_bin, "byteOffset": off, "byteLength": arr.nbytes})
        a_ = {"bufferView": len(g["bufferViews"]) - 1, "componentType": 5126, "count": int(arr.shape[0]), "type": typ}
        if typ == "SCALAR": a_["min"] = [float(arr.min())]; a_["max"] = [float(arr.max())]
        g["accessors"].append(a_); return len(g["accessors"]) - 1

    if a.merge:   # one skeletal mesh: the IG's animal kind holds one body (a mane, eyes are separate meshes in some files)
        skinned = [n for n in g["nodes"] if "mesh" in n and "skin" in n]
        if len(skinned) > 1:
            first = skinned[0]
            for n in skinned[1:]:
                if n.get("skin") != first.get("skin"): continue
                g["meshes"][first["mesh"]]["primitives"] += g["meshes"][n["mesh"]]["primitives"]; del n["mesh"]; del n["skin"]
            print(f"merged {len(skinned)} skinned meshes into one")
    if a.scale != 1.0 or a.center:
        import re
        sc = g["scenes"][g.get("scene", 0)]
        T = [0.0, 0.0, 0.0]
        if a.center:   # the joint's rest position in the scene (node matrices, no animation), glTF y-up: x and z are horizontal
            par = {ch: i for i, n in enumerate(g["nodes"]) for ch in n.get("children", [])}
            def qm(q):
                x, y, z, w = q; return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
            def M(i):
                n = g["nodes"][i]
                if "matrix" in n: m = np.array(n["matrix"]).reshape(4, 4).T
                else:
                    m = np.eye(4); m[:3, :3] = qm(n.get("rotation", [0, 0, 0, 1])) * np.array(n.get("scale", [1, 1, 1])); m[:3, 3] = n.get("translation", [0, 0, 0])
                return M(par[i]) @ m if i in par else m
            j = next(i for i, n in enumerate(g["nodes"]) if re.search(a.center, n.get("name", "")))
            p = M(j)[:3, 3] * a.scale; T = [-float(p[0]), 0.0, -float(p[2])]
            print(f"centred on {g['nodes'][j]['name']}: moved {T}")
        g["nodes"].append({"name": "hrot_scale", "scale": [a.scale] * 3, "translation": T, "children": list(sc["nodes"])}); sc["nodes"] = [len(g["nodes"]) - 1]
        print(f"scaled {a.scale}")
    takes = g.get("animations", []); out = list(takes) if a.keep else []
    for spec in a.clip:
        name, rng = spec.split("="); take = 0
        if "@" in rng: rng, take = rng.split("@"); take = int(take)
        t0, t1 = (float(v) for v in rng.split(":"))
        an = takes[take]; chans, samps = [], []
        for c in an["channels"]:
            s = an["samplers"][c["sampler"]]; T = acc(s["input"]).ravel(); V = acc(s["output"])
            if s.get("interpolation", "LINEAR") == "CUBICSPLINE": V = V.reshape(len(T), 3, -1)[:, 1, :]
            # the keys inside [t0, t1] plus the values AT t0 and t1 (interpolated), times rebased to 0
            def at(t):
                k = max(0, min(int(np.searchsorted(T, t, side="right")) - 1, len(T) - 1))
                if k == len(T) - 1 or T[k + 1] == T[k]: return V[k]
                f = (t - T[k]) / (T[k + 1] - T[k]); v = V[k] + (V[k + 1] - V[k]) * f
                return v / np.linalg.norm(v) if c["target"]["path"] == "rotation" else v
            inside = (T > t0) & (T < t1)
            tt = np.concatenate([[t0], T[inside], [t1]]) - t0
            vv = np.vstack([at(t0), V[inside], at(t1)])
            typ = {1: "SCALAR", 3: "VEC3", 4: "VEC4"}[vv.shape[1]]
            samps.append({"input": add(tt.reshape(-1, 1), "SCALAR"), "output": add(vv, typ), "interpolation": "LINEAR" if s.get("interpolation") != "STEP" else "STEP"})
            chans.append({"sampler": len(samps) - 1, "target": c["target"]})
        out.append({"name": name, "channels": chans, "samplers": samps})
        print(f"{name}: {t0:.2f} .. {t1:.2f} s of take {take} ({len(chans)} channels)")
    g["animations"] = out
    g["buffers"][new_bin]["byteLength"] = len(extra)
    open(os.path.join(dst, g["buffers"][new_bin]["uri"]), "wb").write(bytes(extra))
    if os.path.abspath(src) != os.path.abspath(dst):
        shutil.copy(os.path.join(src, g["buffers"][0]["uri"]), os.path.join(dst, g["buffers"][0]["uri"]))
        for im in g.get("images", []):
            if im.get("uri") and not im["uri"].startswith("data:"):
                os.makedirs(os.path.join(dst, os.path.dirname(im["uri"])), exist_ok=True); shutil.copy(os.path.join(src, im["uri"]), os.path.join(dst, im["uri"]))
    json.dump(g, open(a.out, "w", encoding="utf-8"))


if __name__ == "__main__":
    main()
