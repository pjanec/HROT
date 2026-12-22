"""hrot_burnt_assets.py - U-31b: imports the generated burnt trees (hrot_burnt_trees.py: one OBJ per variant + burnt-trees.json) as
/Game/Hrot/BurntTrees/SM_HrotBurnt_<Kind>_<NN>, with two materials of ours:

    M_HrotCharBark   slot "Bark": a plant-library bark (Black Poplar: deep vertical furrows) charred - its colour pressed to soot black with the
                     ridges a little ashen, its normal map kept, rough
    M_HrotCharWood   slot "Wood": the broken / splintered inner wood - brown wood scorched dark, by the same bark texture's light and dark

and three LODs each (100 / 40 / 15 % of the triangles). No collision, no Nanite (the twigs are thin): look only.

    UnrealEditor.exe <project> -ExecutePythonScript=<this> -unattended -nosplash
        HROT_BURNT_ASSETS_JOB = { "dir": <hrot_burnt_trees.py --out>, "out": <json> }
Committed assets are read-only (LFS lockable): run attrib -R on /Game/Hrot/BurntTrees before a re-import, then check the log for LogSavePackage.
"""
import json, os, traceback
import unreal

R = {"log": [], "meshes": []}
MEL = unreal.MaterialEditingLibrary
ASSETS = unreal.AssetToolsHelpers.get_asset_tools()
DEST = "/Game/Hrot/BurntTrees"
BARK_C = "/Game/Megaplant_Library/Tree_Black_Poplar/Textures/T_Black_Poplar_01_Bark_C"
BARK_N = "/Game/Megaplant_Library/Tree_Black_Poplar/Textures/T_Black_Poplar_01_Bark_NAH"


def log(m):
    unreal.log_warning(f"[HROT-BURNT-ASSETS] {m}"); R["log"].append(m)


def sampler(tex, kind):
    """The sampler type for `tex`: kind "color" | "masks" | "linear", the VIRTUAL variant when the texture streams virtually (measured
    2026-12-22: the plant library's bark textures do - a plain sampler fails the material's compile and every tree drew the default checker)."""
    v = bool(tex.get_editor_property("virtual_texture_streaming"))
    T = unreal.MaterialSamplerType
    return {("color", False): T.SAMPLERTYPE_COLOR, ("color", True): T.SAMPLERTYPE_VIRTUAL_COLOR,
            ("masks", False): T.SAMPLERTYPE_MASKS, ("masks", True): T.SAMPLERTYPE_VIRTUAL_MASKS,
            ("linear", False): T.SAMPLERTYPE_LINEAR_COLOR, ("linear", True): T.SAMPLERTYPE_VIRTUAL_LINEAR_COLOR}[(kind, v)]


def material(name, dark, light, rough):
    """Base colour = lerp(dark, light, the bark texture's luminance); normal = the bark NAH's RG (Z derived); roughness constant."""
    path = f"{DEST}/{name}"
    if unreal.EditorAssetLibrary.does_asset_exist(path): unreal.EditorAssetLibrary.delete_asset(path)
    m = ASSETS.create_asset(name, DEST, unreal.Material, unreal.MaterialFactoryNew())
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    tc = unreal.load_asset(BARK_C)
    c = E(unreal.MaterialExpressionTextureSample, -900, 0); c.set_editor_property("texture", tc)
    c.set_editor_property("sampler_type", sampler(tc, "color" if tc.get_editor_property("srgb") else "linear"))
    tn = unreal.load_asset(BARK_N)
    cs = tn.get_editor_property("compression_settings"); srgb = tn.get_editor_property("srgb")
    log(f"{BARK_N}: compression {cs}, sRGB {srgb}, virtual {tn.get_editor_property('virtual_texture_streaming')}")
    n = E(unreal.MaterialExpressionTextureSample, -900, 300); n.set_editor_property("texture", tn)
    if cs == unreal.TextureCompressionSettings.TC_NORMALMAP:
        n.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_VIRTUAL_NORMAL if tn.get_editor_property("virtual_texture_streaming")
                              else unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
        MEL.connect_material_property(n, "RGB", unreal.MaterialProperty.MP_NORMAL)
    else:
        n.set_editor_property("sampler_type", sampler(tn, "masks" if cs == unreal.TextureCompressionSettings.TC_MASKS else "linear"))
        rg = E(unreal.MaterialExpressionAppendVector, -700, 300); link(n, rg, "A", "R"); link(n, rg, "B", "G")
        sc = E(unreal.MaterialExpressionConstantBiasScale, -550, 300); sc.set_editor_property("bias", -0.5); sc.set_editor_property("scale", 2.0)
        link(rg, sc, "")
        dz = E(unreal.MaterialExpressionDeriveNormalZ, -400, 300); link(sc, dz, "InXY")
        MEL.connect_material_property(dz, "", unreal.MaterialProperty.MP_NORMAL)
    lum = E(unreal.MaterialExpressionDotProduct, -700, 0); link(c, lum, "A", "RGB")
    w = E(unreal.MaterialExpressionConstant3Vector, -900, 150); w.set_editor_property("constant", unreal.LinearColor(0.3, 0.59, 0.11, 1)); link(w, lum, "B")
    # the bark texture is dark itself (measured 2026-12-22: lerp(lum ^ 0.7) left every tree soot-black) - its luminance stretched x3 first
    st = E(unreal.MaterialExpressionMultiply, -620, 60); link(lum, st, "A"); k3 = E(unreal.MaterialExpressionConstant, -760, 60)
    k3.set_editor_property("r", 3.0); link(k3, st, "B")
    sat = E(unreal.MaterialExpressionSaturate, -600, 0); link(st, sat, "")
    pw = E(unreal.MaterialExpressionPower, -550, 0); link(sat, pw, "Base")
    e = E(unreal.MaterialExpressionConstant, -700, 120); e.set_editor_property("r", 0.7); link(e, pw, "Exponent")
    a = E(unreal.MaterialExpressionConstant3Vector, -550, -150); a.set_editor_property("constant", unreal.LinearColor(*dark, 1))
    b = E(unreal.MaterialExpressionConstant3Vector, -550, -60); b.set_editor_property("constant", unreal.LinearColor(*light, 1))
    lp = E(unreal.MaterialExpressionLinearInterpolate, -350, 0); link(a, lp, "A"); link(b, lp, "B"); link(pw, lp, "Alpha")
    MEL.connect_material_property(lp, "", unreal.MaterialProperty.MP_BASE_COLOR)
    r = E(unreal.MaterialExpressionConstant, -350, 150); r.set_editor_property("r", rough)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    m.set_editor_property("used_with_instanced_static_meshes", True)   # scattered as HISM instances
    MEL.recompile_material(m)
    unreal.EditorAssetLibrary.save_loaded_asset(m)
    return m


def main():
    JOB = json.load(open(os.environ["HROT_BURNT_ASSETS_JOB"], encoding="utf-8-sig"))
    spec = json.load(open(os.path.join(JOB["dir"], "burnt-trees.json"), encoding="utf-8"))
    bark = material("M_HrotCharBark", (0.022, 0.021, 0.02), (0.2, 0.19, 0.18), 0.93)   # soot to ash grey (the user's reference pictures: dark grey, the furrows readable)
    wood = material("M_HrotCharWood", (0.03, 0.022, 0.016), (0.36, 0.25, 0.16), 0.85)
    keep = {e["name"] for e in spec["meshes"]}   # a variant no longer generated (a smaller count) is deleted, so no stale mesh is scattered
    for p in unreal.EditorAssetLibrary.list_assets(DEST, False, False):
        nm = p.split("/")[-1].split(".")[0]
        if nm.startswith("SM_HrotBurnt_") and nm not in keep:
            unreal.EditorAssetLibrary.delete_asset(p); log(f"deleted {nm} (no longer generated)")
    for flag in ("Interchange.FeatureFlags.Import.FBX", "Interchange.FeatureFlags.Import.OBJ"):
        unreal.SystemLibrary.execute_console_command(None, f"{flag} False")
    tasks = []
    for e in spec["meshes"]:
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
        tasks.append(t)
    ASSETS.import_asset_tasks(tasks)
    sms = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    lod = unreal.EditorScriptingMeshReductionOptions()
    lod.set_editor_property("auto_compute_lod_screen_size", False)
    steps = []
    for pct, screen in ((1.0, 1.0), (0.4, 0.25), (0.15, 0.08)):
        s = unreal.EditorScriptingMeshReductionSettings(); s.set_editor_property("percent_triangles", pct); s.set_editor_property("screen_size", screen)
        steps.append(s)
    lod.set_editor_property("reduction_settings", steps)
    for e in spec["meshes"]:
        path = f"{DEST}/{e['name']}"
        mesh = unreal.load_asset(path)
        if not isinstance(mesh, unreal.StaticMesh): log(f"{path}: NOT IMPORTED"); continue
        slots = list(mesh.get_editor_property("static_materials"))
        names = [str(s.get_editor_property("material_slot_name")) for s in slots]
        for i, nm in enumerate(names):
            mesh.set_material(i, wood if "Wood" in nm else bark)
        got = sms.set_lods_with_notification(mesh, lod, True)
        if got < 3: log(f"{path}: set_lods returned {got}")
        b = mesh.get_bounds().box_extent
        R["meshes"].append({"name": e["name"], "slots": names, "lods": sms.get_lod_count(mesh), "triangles": mesh.get_num_triangles(0),
                            "sizeCm": [round(2 * b.x), round(2 * b.y), round(2 * b.z)]})
        unreal.EditorAssetLibrary.save_loaded_asset(mesh)
    log(f"{len(R['meshes'])} of {len(spec['meshes'])} burnt meshes imported into {DEST}")
    return JOB


job = None
try:
    job = main()
except Exception:
    R["log"].append(traceback.format_exc())
out = (job or json.load(open(os.environ["HROT_BURNT_ASSETS_JOB"], encoding="utf-8-sig")))["out"]
json.dump(R, open(out, "w", encoding="utf-8"), indent=1)
unreal.SystemLibrary.quit_editor()
