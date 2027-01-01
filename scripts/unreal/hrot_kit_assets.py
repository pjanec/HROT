"""hrot_kit_assets.py - U-50: imports hrot_gltf_kit.py's parts (OBJ) and base-colour textures into /Game/Hrot/Vehicles/<name> (editor COMMANDLET).
One material M_HrotTexturedFlat (texture "Tex" -> base colour) with an instance per glTF material (or a flat M_HrotPaint colour); linear filtering.

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      HROT_KIT_ASSETS_JOB = { "dir", "name", "out" [, "twoSided", "nanite"] }
"""
import glob, json, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_KIT_ASSETS_JOB"], encoding="utf-8-sig"))
DEST = JOB.get("dest") or "/Game/Hrot/Vehicles/" + JOB["name"]   # "dest": a CC-BY-NC model goes under Vehicles/NC/<name> (credited; the IG is an internal demonstrator)
META = json.load(open(os.path.join(JOB["dir"], JOB["name"] + ".json"), encoding="utf-8"))
PAINT = None
AT = unreal.AssetToolsHelpers.get_asset_tools(); MEL = unreal.MaterialEditingLibrary; EAL = unreal.EditorAssetLibrary
R = {"log": [], "items": []}


def log(m):
    unreal.log_warning(f"[HROT-KITA] {m}"); R["log"].append(m)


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
    name = "T_" + os.path.splitext(os.path.basename(png))[0].replace(".", "_").replace("-", "_")
    t = unreal.AssetImportTask(); t.set_editor_property("filename", png.replace("\\", "/")); t.set_editor_property("destination_path", DEST)
    t.set_editor_property("destination_name", name); t.set_editor_property("automated", True); t.set_editor_property("replace_existing", True)
    t.set_editor_property("save", False)
    AT.import_asset_tasks([t])
    tex = unreal.load_asset(f"{DEST}/{name}")
    EAL.save_loaded_asset(tex)
    return tex


def masked_material():
    """M_HrotTexturedMasked: the texture's alpha cuts (a net, a canopy frame) - glTF alphaMode MASK / BLEND"""
    path = "/Game/Hrot/M_HrotTexturedMasked"
    if EAL.does_asset_exist(path): return unreal.load_asset(path)
    m = AT.create_asset("M_HrotTexturedMasked", "/Game/Hrot", unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    t = MEL.create_material_expression(m, unreal.MaterialExpressionTextureSampleParameter2D, -400, 0); t.set_editor_property("parameter_name", "Tex")
    MEL.connect_material_property(t, "RGB", unreal.MaterialProperty.MP_BASE_COLOR); MEL.connect_material_property(t, "A", unreal.MaterialProperty.MP_OPACITY_MASK)
    r = MEL.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -400, 250); r.set_editor_property("parameter_name", "Roughness"); r.set_editor_property("default_value", 0.75)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.recompile_material(m); EAL.save_loaded_asset(m); return m


def glass_material():
    """M_HrotVehicleGlass (U-87e, user 2026-12-31: "could we make the frontshield glass and door glass transparent? and able to receive the bullet
    hole on glass"): a TRANSLUCENT tinted pane - Color, Opacity, Roughness. Its instances are named MI_<kit>_Glass<n>, so the hit marks
    (HrotMark::SurfaceOf: a material name with "glass") draw the cracked glass hole on it"""
    path = "/Game/Hrot/M_HrotVehicleGlass"
    if EAL.does_asset_exist(path): return unreal.load_asset(path)
    m = AT.create_asset("M_HrotVehicleGlass", "/Game/Hrot", unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    m.set_editor_property("translucency_lighting_mode", unreal.TranslucencyLightingMode.TLM_SURFACE_PER_PIXEL_LIGHTING)
    m.set_editor_property("two_sided", True)
    c = MEL.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -400, 0); c.set_editor_property("parameter_name", "Color")
    c.set_editor_property("default_value", unreal.LinearColor(0.03, 0.045, 0.05, 1))
    MEL.connect_material_property(c, "", unreal.MaterialProperty.MP_BASE_COLOR)
    o = MEL.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -400, 200); o.set_editor_property("parameter_name", "Opacity"); o.set_editor_property("default_value", 0.3)
    MEL.connect_material_property(o, "", unreal.MaterialProperty.MP_OPACITY)
    r = MEL.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -400, 350); r.set_editor_property("parameter_name", "Roughness"); r.set_editor_property("default_value", 0.05)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    sp = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -400, 500); sp.set_editor_property("r", 0.9)
    MEL.connect_material_property(sp, "", unreal.MaterialProperty.MP_SPECULAR)
    MEL.recompile_material(m); EAL.save_loaded_asset(m); return m


def instance(i, tex, base, look=None):
    if (look or {}).get("glass"):   # U-87e: see-through glass (hrot_gltf_kit.py flags a BLEND pane under 50 % opaque)
        name = f"MI_{JOB['name']}_Glass{i}"; path = f"{DEST}/{name}"
        mi = unreal.load_asset(path) if EAL.does_asset_exist(path) else AT.create_asset(name, DEST, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
        MEL.set_material_instance_parent(mi, glass_material())
        c = (look or {}).get("color") or [0.03, 0.045, 0.05]
        MEL.set_material_instance_vector_parameter_value(mi, "Color", unreal.LinearColor(c[0], c[1], c[2], 1))
        MEL.set_material_instance_scalar_parameter_value(mi, "Opacity", float(JOB.get("glassOpacity", 0.3)))
        MEL.update_material_instance(mi); EAL.save_loaded_asset(mi)
        return mi
    name = f"MI_{JOB['name']}_Mat{i}"; path = f"{DEST}/{name}"
    mi = unreal.load_asset(path) if EAL.does_asset_exist(path) else AT.create_asset(name, DEST, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    if isinstance(tex, list):   # a flat colour (no texture in the glTF)
        MEL.set_material_instance_parent(mi, unreal.load_asset("/Game/Hrot/Paint/M_HrotPaint"))
        MEL.set_material_instance_vector_parameter_value(mi, "Color", unreal.LinearColor(tex[0], tex[1], tex[2], 1))
    else:
        masked = (look or {}).get("alpha") in ("MASK", "BLEND")
        MEL.set_material_instance_parent(mi, masked_material() if masked else base)
        MEL.set_material_instance_texture_parameter_value(mi, "Tex", tex)
    two = bool((look or {}).get("twoSided", JOB.get("twoSided", False)))   # the glTF's doubleSided wins (measured: the truck's box walls vanished one-sided)
    o = mi.get_editor_property("base_property_overrides"); o.set_editor_property("override_two_sided", two); o.set_editor_property("two_sided", two)
    mi.set_editor_property("base_property_overrides", o)
    MEL.update_material_instance(mi); EAL.save_loaded_asset(mi)
    return mi


def main():
    for flag in ("Interchange.FeatureFlags.Import.FBX", "Interchange.FeatureFlags.Import.OBJ"):
        unreal.SystemLibrary.execute_console_command(None, f"{flag} False")
    base = base_material()
    mats = {}
    for i, m in META["materials"].items():
        i = int(i)
        mats[i] = instance(i, import_texture(os.path.join(JOB["dir"], m["tex"])) if "tex" in m else m["color"], base, m)
    log(f"{len(mats)} textured materials")
    for part, p in META["parts"].items():
        e = {"name": f"SM_{JOB['name']}_{part}", "file": p["file"]}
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
        # ⚠ measured 2027-01-01 (the taxi's body): the legacy importer names the OBJ's FIRST group "defaultMat" - its material is the first the file names
        first = next((l.split()[1] for l in open(os.path.join(JOB["dir"], e["file"]), encoding="utf-8", errors="replace") if l.startswith("usemtl ")), "")
        for s in slots:
            n = str(s.get_editor_property("material_slot_name")); names.append(n)
            if n == "defaultMat" and first: n = first
            digits = "".join(ch for ch in n.split("Mat", 1)[-1] if ch.isdigit())
            if digits and int(digits) in mats: s.set_editor_property("material_interface", mats[int(digits)])
        sm.set_editor_property("static_materials", slots)
        if JOB.get("nanite"):   # 2026-12-27: a dense model (the tractor's 5.1 M triangles, a 1 M-triangle tanker) is drawn as Nanite
            ns = sm.get_editor_property("nanite_settings"); ns.set_editor_property("enabled", True); sm.set_editor_property("nanite_settings", ns)
            log(f"{e['name']}: Nanite on")
        b = sm.get_bounds(); EAL.save_loaded_asset(sm)
        R["items"].append({"name": e["name"], "slots": names, "tris": sm.get_num_triangles(0), "origin": [b.origin.x, b.origin.y, b.origin.z],
                           "extent": [b.box_extent.x, b.box_extent.y, b.box_extent.z]})
        log(f"{e['name']}: slots {names}, {sm.get_num_triangles(0)} tris, origin {b.origin.x:.0f},{b.origin.y:.0f},{b.origin.z:.0f} extent {b.box_extent.x:.0f} x {b.box_extent.y:.0f} x {b.box_extent.z:.0f}")


try:
    main()
except Exception:
    R["err"] = traceback.format_exc(); log(R["err"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
