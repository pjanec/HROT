"""gltf_split_species.py - U-103 (user 2027-01-02: "the fish130 - please break into individual animated models"): one SKINNED glTF per species out of
a multi-species scene (the "Fish (130)" pack: 130 species side by side, RIGID parts moved by node animation, one locomotion take for all).

Per species: its subtree of nodes becomes a skeleton (every node a joint), every part's vertices are baked to their rest place and bound 100 % to
their own node - so Unreal imports ONE skeletal mesh + ONE animation (measured 2027-01-02: imported as it is, the rigid parts came in as one
skeletal mesh PER PART, and every mesh of the pack as a static mesh). A new root brings the species' rest bounds' centre to the origin.

    python scripts/unreal/gltf_split_species.py --gltf <scene.gltf> --out <dir> [--prefix Fish_] [--only <regex>]

Writes <dir>/<Species>/<Species>.gltf + .bin, and <dir>/species.json (name, parts, channels, rest size in the file's units).
"""
import argparse, json, os, re, struct, sys
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hrot_gltf_kit import load, qm   # the accessor reader and the quaternion matrix


class Bin:
    """a growing buffer: bufferViews + accessors appended to a glTF document"""
    def __init__(self, doc): self.doc, self.data = doc, bytearray()

    def add(self, arr, comp, typ, target=None, minmax=False):
        arr = np.ascontiguousarray(arr)
        while len(self.data) % 4: self.data += b"\0"
        off = len(self.data); raw = arr.tobytes(); self.data += raw
        bv = {"buffer": 0, "byteOffset": off, "byteLength": len(raw)}
        if target: bv["target"] = target
        self.doc["bufferViews"].append(bv)
        n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}[typ]
        a = {"bufferView": len(self.doc["bufferViews"]) - 1, "componentType": comp, "count": int(arr.size // n), "type": typ}
        if minmax: a["min"] = arr.reshape(-1, n).min(0).tolist(); a["max"] = arr.reshape(-1, n).max(0).tolist()
        self.doc["accessors"].append(a)
        return len(self.doc["accessors"]) - 1


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--gltf", required=True); ap.add_argument("--out", required=True)
    ap.add_argument("--prefix", default="Fish_"); ap.add_argument("--only", default="")
    a = ap.parse_args()
    g, acc, base = load(a.gltf)
    os.makedirs(a.out, exist_ok=True)
    nodes = g["nodes"]
    par = {c: i for i, n in enumerate(nodes) for c in n.get("children", [])}

    def local(i):
        n = nodes[i]
        if "matrix" in n: return np.array(n["matrix"]).reshape(4, 4).T
        m = np.eye(4); m[:3, :3] = qm(n.get("rotation", [0, 0, 0, 1])) * np.array(n.get("scale", [1, 1, 1])); m[:3, 3] = n.get("translation", [0, 0, 0])
        return m

    def world(i):
        return world(par[i]) @ local(i) if i in par else local(i)

    pat = re.compile(re.escape(a.prefix) + r"\d{3}_.*")
    # the species' TOP nodes only (their parts - "…_Body_1", "…_Tail_0" - match the pattern too)
    species = [i for i, n in enumerate(nodes) if pat.fullmatch(n.get("name", "")) and not (i in par and pat.fullmatch(nodes[par[i]].get("name", "")))]
    anim = g["animations"][0] if g.get("animations") else None
    out = []
    for sp in species:
        name = re.sub(r"_\d+$", "", nodes[sp]["name"])          # Fish_001_Clownfish_Ocellaris_2 -> Fish_001_Clownfish_Ocellaris
        if a.only and not re.search(a.only, name): continue
        sub, st = [], [sp]
        while st:
            i = st.pop(); sub.append(i); st += nodes[i].get("children", [])
        sub.sort()
        # the rest bounds (absolute) -> the new root takes the centre off
        lo, hi = np.full(3, 1e18), np.full(3, -1e18)
        for i in sub:
            if "mesh" not in nodes[i]: continue
            W = world(i)
            for pr in g["meshes"][nodes[i]["mesh"]]["primitives"]:
                P = acc(pr["attributes"]["POSITION"]); P = (W @ np.c_[P, np.ones(len(P))].T).T[:, :3]
                lo = np.minimum(lo, P.min(0)); hi = np.maximum(hi, P.max(0))
        centre = (lo + hi) / 2
        R = np.eye(4); R[:3, 3] = -centre
        P0 = world(par[sp]) if sp in par else np.eye(4)
        # node 0: the scene root (the species' parent placement, centred); node 1: the skinned mesh; 2..: the joints (the species' subtree)
        remap = {old: k + 2 for k, old in enumerate(sub)}
        doc = {"asset": {"version": "2.0", "generator": "gltf_split_species.py"}, "materials": g.get("materials", []),
               "bufferViews": [], "accessors": [], "meshes": [], "skins": [], "buffers": [{"byteLength": 0, "uri": name + ".bin"}]}
        for k in ("textures", "images", "samplers"):
            if k in g: doc[k] = g[k]
        B = Bin(doc)
        root = {"name": name + "_Root", "matrix": (R @ P0).T.reshape(-1).tolist(), "children": [remap[sp]]}
        new_nodes = [{"name": name + "_Scene", "children": [1, 0]}]   # placeholder, rebuilt below
        joint_nodes = []
        for i in sub:
            n = {k: v for k, v in nodes[i].items() if k not in ("mesh", "children")}
            if nodes[i].get("children"): n["children"] = [remap[c] for c in nodes[i]["children"]]
            joint_nodes.append(n)
        joints = [remap[i] for i in sub]
        jindex = {i: k for k, i in enumerate(sub)}
        # the mesh: every part's primitives, baked to the rest pose in the NEW frame (R · world), bound to its own node
        prims = []
        for i in sub:
            if "mesh" not in nodes[i]: continue
            W = R @ world(i); N3 = np.linalg.inv(W[:3, :3]).T
            for pr in g["meshes"][nodes[i]["mesh"]]["primitives"]:
                at = pr["attributes"]; A = {}
                P = acc(at["POSITION"]); P = (W @ np.c_[P, np.ones(len(P))].T).T[:, :3].astype(np.float32)
                A["POSITION"] = B.add(P, 5126, "VEC3", 34962, True)
                if "NORMAL" in at:
                    Nn = acc(at["NORMAL"]) @ N3.T; Nn /= np.maximum(np.linalg.norm(Nn, axis=1, keepdims=True), 1e-9)
                    A["NORMAL"] = B.add(Nn.astype(np.float32), 5126, "VEC3", 34962)
                for k in ("TEXCOORD_0", "COLOR_0"):
                    if k in at:
                        v = acc(at[k]).astype(np.float32)
                        A[k] = B.add(v, 5126, "VEC2" if v.shape[1] == 2 else ("VEC3" if v.shape[1] == 3 else "VEC4"), 34962)
                nv = len(P)
                A["JOINTS_0"] = B.add(np.tile(np.array([jindex[i], 0, 0, 0], np.uint16), (nv, 1)), 5123, "VEC4", 34962)
                A["WEIGHTS_0"] = B.add(np.tile(np.array([1, 0, 0, 0], np.float32), (nv, 1)), 5126, "VEC4", 34962)
                p = {"attributes": A, "mode": pr.get("mode", 4)}
                if "material" in pr: p["material"] = pr["material"]
                if "indices" in pr: p["indices"] = B.add(acc(pr["indices"]).ravel().astype(np.uint32), 5125, "SCALAR", 34963)
                prims.append(p)
        doc["meshes"] = [{"name": name, "primitives": prims}]
        ibm = np.stack([np.linalg.inv(R @ world(i)).T.reshape(-1) for i in sub]).astype(np.float32)   # column-major mat4s
        doc["skins"] = [{"joints": joints, "inverseBindMatrices": B.add(ibm, 5126, "MAT4"), "skeleton": 0}]
        # the scene: node 0 = the root joint chain's parent (the centring), node 1 = the skinned mesh
        new_nodes = [root, {"name": name, "mesh": 0, "skin": 0}] + joint_nodes
        doc["nodes"] = new_nodes
        doc["scenes"] = [{"name": name, "nodes": [0, 1]}]; doc["scene"] = 0
        chans = []
        if anim:
            samplers, smap = [], {}
            for c in anim["channels"]:
                t = c["target"].get("node")
                if t not in remap: continue
                s = c["sampler"]
                if s not in smap:
                    src = anim["samplers"][s]
                    smap[s] = len(samplers)
                    samplers.append({"input": B.add(acc(src["input"]).ravel().astype(np.float32), 5126, "SCALAR", None, True),
                                     "output": B.add(acc(src["output"]).astype(np.float32), 5126,
                                                     {1: "SCALAR", 3: "VEC3", 4: "VEC4"}[acc(src["output"]).shape[1]]),
                                     "interpolation": src.get("interpolation", "LINEAR")})
                chans.append({"sampler": smap[s], "target": {"node": remap[t], "path": c["target"]["path"]}})
            if chans: doc["animations"] = [{"name": "Swim", "channels": chans, "samplers": samplers}]
        doc["buffers"][0]["byteLength"] = len(B.data)
        d = os.path.join(a.out, name); os.makedirs(d, exist_ok=True)
        open(os.path.join(d, name + ".bin"), "wb").write(bytes(B.data))
        json.dump(doc, open(os.path.join(d, name + ".gltf"), "w", encoding="utf-8"))
        out.append({"name": name, "parts": sum(1 for i in sub if "mesh" in nodes[i]), "channels": len(chans), "size": [round(float(x), 3) for x in (hi - lo)]})
    json.dump(out, open(os.path.join(a.out, "species.json"), "w"), indent=1)
    print(f"{len(out)} species written to {a.out}")


if __name__ == "__main__":
    main()
