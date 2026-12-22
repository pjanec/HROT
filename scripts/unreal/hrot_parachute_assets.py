"""hrot_parachute_assets.py - U-49 (CE-11134): imports hrot_parachutes.py's OBJs into /Game/Hrot/Airborne and paints them (runs in the editor
COMMANDLET). Materials are instances of the flat paint M_HrotPaint (hrot_paint.py): the canopy fabric and its lines TWO-SIDED (one face each:
seen from under and over), the seat dark grey metal, the rope olive.

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      HROT_PARACHUTE_JOB = { "dir": <hrot_parachutes.py --out>, "out" }
"""
import json, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_PARACHUTE_JOB"], encoding="utf-8-sig"))
DEST = "/Game/Hrot/Airborne"
BASE = "/Game/Hrot/Paint/M_HrotPaint"
AT = unreal.AssetToolsHelpers.get_asset_tools(); MEL = unreal.MaterialEditingLibrary; EAL = unreal.EditorAssetLibrary
R = {"log": [], "items": []}
# slot -> (colour, roughness, metallic, two-sided): an olive military canopy (seen against the sky it reads dark), black lines
PAINT = {"Fabric": ((0.16, 0.18, 0.11), 0.9, 0.0, True), "Lines": ((0.03, 0.03, 0.03), 0.8, 0.0, True),
         "Seat": ((0.06, 0.065, 0.07), 0.55, 0.6, False), "Rope": ((0.12, 0.11, 0.07), 0.95, 0.0, False)}


def log(m):
    unreal.log_warning(f"[HROT-PARA] {m}"); R["log"].append(m)


def paint(slot):
    name = f"MI_HrotAirborne_{slot}"; path = f"{DEST}/{name}"
    mi = unreal.load_asset(path) if EAL.does_asset_exist(path) else AT.create_asset(name, DEST, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    col, rough, metal, two = PAINT[slot]
    MEL.set_material_instance_parent(mi, unreal.load_asset(BASE))
    MEL.set_material_instance_vector_parameter_value(mi, "Color", unreal.LinearColor(*col, 1.0))
    MEL.set_material_instance_scalar_parameter_value(mi, "Roughness", rough)
    MEL.set_material_instance_scalar_parameter_value(mi, "Metallic", metal)
    o = mi.get_editor_property("base_property_overrides")
    o.set_editor_property("override_two_sided", two); o.set_editor_property("two_sided", two)
    mi.set_editor_property("base_property_overrides", o)
    MEL.update_material_instance(mi); EAL.save_loaded_asset(mi)
    return mi


def main():
    for flag in ("Interchange.FeatureFlags.Import.FBX", "Interchange.FeatureFlags.Import.OBJ"):   # the legacy importer (FbxImportUI applies)
        unreal.SystemLibrary.execute_console_command(None, f"{flag} False")
    mats = {s: paint(s) for s in PAINT}
    items = json.load(open(os.path.join(JOB["dir"], "parachutes.json"), encoding="utf-8"))["items"]
    for e in items:
        ui = unreal.FbxImportUI()
        ui.set_editor_property("import_mesh", True); ui.set_editor_property("import_as_skeletal", False)
        ui.set_editor_property("import_materials", False); ui.set_editor_property("import_textures", False)
        ui.set_editor_property("mesh_type_to_import", unreal.FBXImportType.FBXIT_STATIC_MESH)
        d = ui.get_editor_property("static_mesh_import_data")
        d.set_editor_property("combine_meshes", True); d.set_editor_property("generate_lightmap_u_vs", False)
        d.set_editor_property("normal_import_method", unreal.FBXNormalImportMethod.FBXNIM_IMPORT_NORMALS)
        d.set_editor_property("auto_generate_collision", False)
        t = unreal.AssetImportTask()
        t.set_editor_property("filename", os.path.join(JOB["dir"], e["file"]).replace("\\", "/")); t.set_editor_property("destination_path", DEST)
        t.set_editor_property("destination_name", e["name"]); t.set_editor_property("options", ui)
        t.set_editor_property("automated", True); t.set_editor_property("replace_existing", True); t.set_editor_property("save", False)
        AT.import_asset_tasks([t])
        sm = unreal.load_asset(f"{DEST}/{e['name']}")
        if not sm: log(f"{e['name']}: NOT imported"); continue
        slots = list(sm.get_editor_property("static_materials")); names = []
        for s in slots:
            n = str(s.get_editor_property("material_slot_name")); names.append(n)
            for k in PAINT:
                if k in n: s.set_editor_property("material_interface", mats[k])
        sm.set_editor_property("static_materials", slots)
        b = sm.get_bounds()
        EAL.save_loaded_asset(sm)
        R["items"].append({"name": e["name"], "slots": names, "tris": sm.get_num_triangles(0), "extent": [b.box_extent.x, b.box_extent.y, b.box_extent.z]})
        log(f"{e['name']}: slots {names}, {sm.get_num_triangles(0)} tris, extent {b.box_extent.x:.0f} x {b.box_extent.y:.0f} x {b.box_extent.z:.0f}")


try:
    main()
except Exception:
    R["err"] = traceback.format_exc(); log(R["err"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
