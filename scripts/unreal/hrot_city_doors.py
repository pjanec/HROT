"""hrot_city_doors.py - U-95 (user 2027-01-01: "every car be able to open the doors and play the animation for get in, get out"): a City Sample car's
kit gets HINGED DOORS. City Sample skeletons carry only wheel bones and the doors are part of the body and the glass meshes, so the doors are CUT
from both (obj_door_cut.py, the same boxes) and imported here; each cut piece keeps its source mesh's materials slot by slot (MatN = slot N).
Commandlet:

    HROT_CITY_DOORS_JOB = {"kit": "/Game/Hrot/Vehicles/DA_City_vehicle02_Car", "dest": "/Game/Hrot/Vehicles/CityDoors/C02",
        "meshes": [{"source": "<the kit part's mesh path>", "dir": <the cut OBJs' folder>, "name": "C02"}, ...],   # the body, the glass
        "doors": {"DoorFL": {"opening": 0, "openAngle": 65, "hinge": [x, y, z]}, ...},   # hinge in the KIT's (Unreal) frame: y = -OBJ y
        "out": <json>}
    UnrealEditor-Cmd <project> -run=pythonscript -script=scripts/unreal/hrot_city_doors.py -nullrhi -unattended

The kit is changed IN PLACE (the IG draws traffic with it): the source body / glass parts become the cut bodies, and each door adds one part per
mesh (its body piece and its glass piece) on the same opening and hinge.
"""
import json, os, traceback
import unreal

JOBS = json.load(open(os.environ["HROT_CITY_DOORS_JOB"], encoding="utf-8-sig"))
JOBS = JOBS if isinstance(JOBS, list) else [JOBS]   # one car, or several in one editor run
EAL = unreal.EditorAssetLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
R = {"log": []}


def log(m):
    unreal.log_warning(f"[HROT-CITYDOORS] {m}"); R["log"].append(m)


def import_obj(path, dest, name):
    ui = unreal.FbxImportUI()
    ui.set_editor_property("import_mesh", True); ui.set_editor_property("import_as_skeletal", False)
    ui.set_editor_property("import_materials", False); ui.set_editor_property("import_textures", False)
    ui.set_editor_property("mesh_type_to_import", unreal.FBXImportType.FBXIT_STATIC_MESH)
    d = ui.get_editor_property("static_mesh_import_data")
    d.set_editor_property("combine_meshes", True); d.set_editor_property("generate_lightmap_u_vs", False)
    d.set_editor_property("auto_generate_collision", False)
    d.set_editor_property("normal_import_method", unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS)   # the source's smooth normals (no facets)
    t = unreal.AssetImportTask()
    t.set_editor_property("filename", path.replace("\\", "/")); t.set_editor_property("destination_path", dest)
    t.set_editor_property("destination_name", name); t.set_editor_property("options", ui)
    t.set_editor_property("automated", True); t.set_editor_property("replace_existing", True); t.set_editor_property("save", False)
    AT.import_asset_tasks([t])
    return unreal.load_asset(f"{dest}/{name}")


def give_materials(sm, source, path):
    """slot MatN <- the source mesh's slot N (the legacy importer names the FIRST group "defaultMat": it is the file's first usemtl)"""
    first = next((l.split()[1] for l in open(path, encoding="utf-8", errors="replace") if l.startswith("usemtl ")), "")
    src = [s.get_editor_property("material_interface") for s in source.get_editor_property("static_materials")]
    slots = list(sm.get_editor_property("static_materials"))
    for s in slots:
        n = str(s.get_editor_property("material_slot_name"))
        if n == "defaultMat" and first: n = first
        digits = "".join(ch for ch in n.split("Mat", 1)[-1] if ch.isdigit())
        if digits and int(digits) < len(src): s.set_editor_property("material_interface", src[int(digits)])
    sm.set_editor_property("static_materials", slots)
    EAL.save_loaded_asset(sm, False)


def one(JOB):
    kit = unreal.load_asset(JOB["kit"])
    dest = JOB["dest"]
    replace, door_parts = {}, []
    for m in JOB["meshes"]:
        source = unreal.load_asset(m["source"])
        for piece in ["Body"] + list(JOB["doors"]):
            path = os.path.join(m["dir"], f"SM_{m['name']}_{piece}.obj")
            if not os.path.exists(path): continue
            sm = import_obj(path, dest, f"SM_{m['name']}_{piece}")
            if not sm: log(f"{path}: NOT imported"); continue
            give_materials(sm, source, path)
            if piece == "Body": replace[source.get_path_name()] = sm
            else:
                d = JOB["doors"][piece]
                p = unreal.HrotVehiclePart(); p.set_editor_property("mesh", sm)
                p.set_editor_property("opening", int(d["opening"])); p.set_editor_property("open_angle", float(d["openAngle"]))
                p.set_editor_property("hinge_pivot", unreal.Vector(*d["hinge"])); p.set_editor_property("hinge_axis", unreal.Vector(0, 0, 1))
                door_parts.append(p)
            log(f"{sm.get_name()}: {sm.get_num_triangles(0)} triangles")
    parts = []
    for p in kit.get_editor_property("parts"):
        m = p.get_editor_property("mesh")
        if m and m.get_path_name() in replace: p.set_editor_property("mesh", replace[m.get_path_name()])
        if m and "CityDoors" in m.get_path_name() and any(k in m.get_name() for k in JOB["doors"]): continue   # a rerun: the old door parts go
        parts.append(p)
    kit.set_editor_property("parts", parts + door_parts)
    EAL.save_loaded_asset(kit, False)
    log(f"{kit.get_name()}: {len(parts)} parts + {len(door_parts)} door pieces")


for flag in ("Interchange.FeatureFlags.Import.FBX", "Interchange.FeatureFlags.Import.OBJ"):
    unreal.SystemLibrary.execute_console_command(None, f"{flag} False")
R["ok"] = True
for JOB in JOBS:
    try: one(JOB)
    except Exception: R["ok"] = False; log(f"{JOB.get('kit')}: " + traceback.format_exc())
json.dump(R, open(JOBS[0]["out"], "w", encoding="utf-8"), indent=1)
