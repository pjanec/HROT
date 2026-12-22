"""hrot_c130_assets.py - U-49: imports hrot_c130_gltf.py's parts and textures into /Game/Hrot/Vehicles/C130b (runs in the editor COMMANDLET).

The textures are the model's pixel art: imported with NEAREST filtering (crisp, as the model was painted); one material M_HrotTexturedFlat (a texture
parameter "Tex" -> base colour) and an instance per texture, TWO-SIDED (a look in through the open ramp meets the hull from inside, not the sky).

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      HROT_C130_JOB = { "dir": <hrot_c130_gltf.py --out>, "out" }
"""
import glob, json, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_C130_JOB"], encoding="utf-8-sig"))
DEST = "/Game/Hrot/Vehicles/C130b"
AT = unreal.AssetToolsHelpers.get_asset_tools(); MEL = unreal.MaterialEditingLibrary; EAL = unreal.EditorAssetLibrary
R = {"log": [], "items": []}


def log(m):
    unreal.log_warning(f"[HROT-C130] {m}"); R["log"].append(m)


def base_material():
    path = "/Game/Hrot/M_HrotTexturedFlat"
    if EAL.does_asset_exist(path): return unreal.load_asset(path)
    m = AT.create_asset("M_HrotTexturedFlat", "/Game/Hrot", unreal.Material, unreal.MaterialFactoryNew())
    t = MEL.create_material_expression(m, unreal.MaterialExpressionTextureSampleParameter2D, -400, 0)
    t.set_editor_property("parameter_name", "Tex")
    MEL.connect_material_property(t, "RGB", unreal.MaterialProperty.MP_BASE_COLOR)
    r = MEL.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -400, 250)
    r.set_editor_property("parameter_name", "Roughness"); r.set_editor_property("default_value", 0.75)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.recompile_material(m); EAL.save_loaded_asset(m)
    return m


def import_texture(png):
    name = "T_C130b_" + os.path.splitext(os.path.basename(png))[0]
    t = unreal.AssetImportTask(); t.set_editor_property("filename", png.replace("\\", "/")); t.set_editor_property("destination_path", DEST)
    t.set_editor_property("destination_name", name); t.set_editor_property("automated", True); t.set_editor_property("replace_existing", True)
    t.set_editor_property("save", False)
    AT.import_asset_tasks([t])
    tex = unreal.load_asset(f"{DEST}/{name}")
    tex.set_editor_property("filter", unreal.TextureFilter.TF_NEAREST)
    EAL.save_loaded_asset(tex)
    return tex


def instance(i, tex, base):
    name = f"MI_C130b_Mat{i}"; path = f"{DEST}/{name}"
    mi = unreal.load_asset(path) if EAL.does_asset_exist(path) else AT.create_asset(name, DEST, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    MEL.set_material_instance_parent(mi, base)
    MEL.set_material_instance_texture_parameter_value(mi, "Tex", tex)
    o = mi.get_editor_property("base_property_overrides"); o.set_editor_property("override_two_sided", True); o.set_editor_property("two_sided", True)
    mi.set_editor_property("base_property_overrides", o)
    MEL.update_material_instance(mi); EAL.save_loaded_asset(mi)
    return mi


def main():
    for flag in ("Interchange.FeatureFlags.Import.FBX", "Interchange.FeatureFlags.Import.OBJ"):
        unreal.SystemLibrary.execute_console_command(None, f"{flag} False")
    base = base_material()
    mats = {}
    for png in sorted(glob.glob(os.path.join(JOB["dir"], "Mat*.png"))):
        i = int(os.path.basename(png)[3:-4]); mats[i] = instance(i, import_texture(png), base)
    log(f"{len(mats)} textured materials")
    for e in json.load(open(os.path.join(JOB["dir"], "c130.json"), encoding="utf-8"))["items"]:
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
            digits = "".join(ch for ch in n.split("Mat", 1)[-1] if ch.isdigit())
            if digits and int(digits) in mats: s.set_editor_property("material_interface", mats[int(digits)])
        sm.set_editor_property("static_materials", slots)
        b = sm.get_bounds(); EAL.save_loaded_asset(sm)
        R["items"].append({"name": e["name"], "slots": names, "tris": sm.get_num_triangles(0), "origin": [b.origin.x, b.origin.y, b.origin.z],
                           "extent": [b.box_extent.x, b.box_extent.y, b.box_extent.z]})
        log(f"{e['name']}: slots {names}, {sm.get_num_triangles(0)} tris, origin {b.origin.x:.0f},{b.origin.y:.0f},{b.origin.z:.0f} extent {b.box_extent.x:.0f} x {b.box_extent.y:.0f} x {b.box_extent.z:.0f}")


try:
    main()
except Exception:
    R["err"] = traceback.format_exc(); log(R["err"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
