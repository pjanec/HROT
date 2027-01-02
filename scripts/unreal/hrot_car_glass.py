"""hrot_car_glass.py - U-104 U (user 2027-01-02: "the police cruiser has dark windows. I would like the front shield and the side windows be
transparent, so we can see inside who is sitting there. The rear window can stay as it is" · "and the same for the taxi").

The cruiser's glass is its Mat4 - measured 2027-01-02 on the export: on the DOORS only the windows (z 92..137 cm); on the BODY also the lamps (z 61..81)
and the rear window. So:
  1. (python, outside Unreal)  --split <body.obj> <out.obj>: the body's Mat4 faces above 88 cm are split into a new group "Glass" - the windscreen
     (front, x > 0) and the rear side windows (facing sideways) - the rear window (behind, facing back) and the lamps stay Mat4
  2. (the commandlet, HROT_CAR_GLASS_JOB = {"kits": [{"kit", "obj", "mesh"}]}) the split body imported as <mesh> (the importer's settings of
     hrot_kit_assets.py), its slots given the old body's materials by name and Glass -> M_HrotVehicleGlass; the kit's body part swapped; every
     door part's Mat4 slot -> the glass.
"""
import json, math, os, sys


def split(src, dst):
    V, out, cur, moved = [], [], None, 0
    lines = open(src, encoding="utf-8", errors="replace").read().splitlines()
    for l in lines:
        if l.startswith("v "): V.append(tuple(map(float, l.split()[1:4])))
    glass = []
    for l in lines:
        if l.startswith("usemtl"): cur = l.split()[1]; out.append(l); continue
        if l.startswith("f ") and cur == "Mat4":
            f = [int(t.split("/")[0]) - 1 for t in l.split()[1:]]
            c = [sum(V[i][k] for i in f) / len(f) for k in range(3)]
            a, b, d = V[f[0]], V[f[1]], V[f[2]]
            u = [b[k] - a[k] for k in range(3)]; v = [d[k] - a[k] for k in range(3)]
            n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]; ln = math.sqrt(sum(x * x for x in n)) or 1
            side = abs(n[1] / ln) > 0.6
            if c[2] >= 88 and (c[0] > 0 or side): glass.append(l); moved += 1; continue
        out.append(l)
    out.append("usemtl Glass"); out += glass
    open(dst, "w", encoding="utf-8").write("\n".join(out) + "\n")
    print(f"{moved} glass faces split from {src} -> {dst}")


if __name__ == "__main__" and len(sys.argv) > 1 and sys.argv[1] == "--split":
    split(sys.argv[2], sys.argv[3]); sys.exit(0)

import unreal   # the commandlet half
JOB = json.load(open(os.environ["HROT_CAR_GLASS_JOB"], encoding="utf-8-sig"))
AT = unreal.AssetToolsHelpers.get_asset_tools(); EAL = unreal.EditorAssetLibrary
GLASS = unreal.load_asset("/Game/Hrot/M_HrotVehicleGlass")


def log(m): unreal.log_warning(f"[HROT-GLASS] {m}")


for k in JOB["kits"]:
    kit = unreal.load_asset(k["kit"])
    parts = list(kit.get_editor_property("parts"))
    body_i = next(i for i, p in enumerate(parts) if p.get_editor_property("mesh") and p.get_editor_property("mesh").get_name().endswith(("_Body", "_BodyGlass")))
    old = unreal.load_asset(k["old"]) if k.get("old") else parts[body_i].get_editor_property("mesh")   # the ORIGINAL body (a rerun finds the glazed one in the kit)
    by_name = {}
    over = list(parts[body_i].get_editor_property("materials")) if not k.get("old") else []
    for j, s in enumerate(old.static_materials):
        by_name[str(s.material_slot_name)] = over[j] if j < len(over) and over[j] else s.material_interface
    first = next((l.split()[1] for l in open(k["obj"], encoding="utf-8", errors="replace") if l.startswith("usemtl ")), "")
    if "defaultMat" in by_name and first: by_name.setdefault(first + "Mat", by_name["defaultMat"]); by_name.setdefault(first, by_name["defaultMat"])
    dest, name = k["mesh"].rsplit("/", 1)
    ui = unreal.FbxImportUI()
    ui.set_editor_property("import_mesh", True); ui.set_editor_property("import_as_skeletal", False)
    ui.set_editor_property("import_materials", False); ui.set_editor_property("import_textures", False)
    ui.set_editor_property("mesh_type_to_import", unreal.FBXImportType.FBXIT_STATIC_MESH)
    d = ui.get_editor_property("static_mesh_import_data")
    d.set_editor_property("combine_meshes", True); d.set_editor_property("generate_lightmap_u_vs", False)
    d.set_editor_property("normal_import_method", unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS); d.set_editor_property("auto_generate_collision", False)
    t = unreal.AssetImportTask()
    t.set_editor_property("filename", k["obj"].replace("\\", "/")); t.set_editor_property("destination_path", dest); t.set_editor_property("destination_name", name)
    t.set_editor_property("options", ui); t.set_editor_property("automated", True); t.set_editor_property("replace_existing", True); t.set_editor_property("save", False)
    AT.import_asset_tasks([t])
    sm = unreal.load_asset(k["mesh"])
    if not sm: log(f"{name}: NOT imported"); continue
    slots = list(sm.get_editor_property("static_materials")); names = []
    for s in slots:
        n = str(s.get_editor_property("material_slot_name")); names.append(n)
        key = first + "Mat" if n == "defaultMat" and first else n
        # the new import names its slots "Mat0" where the old body's were "Mat0Mat" (measured) - both spellings
        m = GLASS if key.startswith("Glass") else by_name.get(key) or by_name.get(key + "Mat") or (by_name.get(key[:-3]) if key.endswith("Mat") else None)
        if not m: log(f"{name}: slot {n} has no material of the old body")
        if m: s.set_editor_property("material_interface", m)
    sm.set_editor_property("static_materials", slots)
    EAL.save_loaded_asset(sm)
    ob, nb = old.get_bounds(), sm.get_bounds()
    log(f"{name}: slots {[(str(x.material_slot_name), x.material_interface.get_name() if x.material_interface else '-') for x in sm.static_materials]}; bounds origin {nb.origin} vs the old body's {ob.origin}")
    parts[body_i].set_editor_property("mesh", sm); parts[body_i].set_editor_property("materials", [])
    for p in parts:   # the doors' windows
        m = p.get_editor_property("mesh")
        if not m or "_Door" not in m.get_name(): continue
        mats = list(p.get_editor_property("materials")) or [s.material_interface for s in m.static_materials]
        for j, s in enumerate(m.static_materials):
            if str(s.material_slot_name) == "Mat4Mat": mats[j] = GLASS
        p.set_editor_property("materials", mats)
    kit.set_editor_property("parts", parts)
    log(f"{kit.get_name()}: body -> {name}, the doors' Mat4 -> glass, saved {EAL.save_loaded_asset(kit, False)}")
