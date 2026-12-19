"""hrot_add_parts.py - CE-13041 (U-30): lay a terrain's DERIVED parts (scripts/unreal/hrot_parts_mesh.py: trench boards, thin roofs, nets) into its
EXISTING look level - the same tiles hrot_look.py's step_parts lays when a look level is built from scratch (parts_into).

    UnrealEditor.exe <project> -ExecutePythonScript=<this> -unattended -nosplash
        HROT_PARTS_JOB = { "level": "/Game/Maps/front_line_look", "export": <terrain-to-unreal export folder>, "terrain": "front-line", "out": <json> }

Earlier Parts_* actors of the level are removed; each tile becomes /Game/Hrot/Parts/SM_<terrain>_Parts_<tx>_<ty> at its origin (label Parts_<tx>_<ty>).
Slots (hrot_parts_mesh.SLOTS): 0 boards (the trench floor: dug soil, never a light board), 1 branches (a thin roof of cut branches), 2 anti-drone net, 3 anything else - two-sided,
flat placeholders until a material set is chosen. Then the level and the new assets are saved. Nothing else in the level is touched.
"""
import json, os, traceback
import unreal

R = {"log": []}
MEL = unreal.MaterialEditingLibrary
ASSETS = unreal.AssetToolsHelpers.get_asset_tools()


def log(m):
    unreal.log_warning(f"[HROT-PARTS] {m}"); R["log"].append(m)


def flat(name, rgb, rough, specular=None):
    path = f"/Game/Hrot/{name}"
    if unreal.EditorAssetLibrary.does_asset_exist(path): return unreal.load_asset(path)
    m = ASSETS.create_asset(name, "/Game/Hrot", unreal.Material, unreal.MaterialFactoryNew())
    c = MEL.create_material_expression(m, unreal.MaterialExpressionConstant3Vector, -400, 0); c.set_editor_property("constant", unreal.LinearColor(*rgb, 1.0))
    MEL.connect_material_property(c, "", unreal.MaterialProperty.MP_BASE_COLOR)
    r = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -400, 150); r.set_editor_property("r", rough)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    if specular is not None:
        sp = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -400, 300); sp.set_editor_property("r", specular)
        MEL.connect_material_property(sp, "", unreal.MaterialProperty.MP_SPECULAR)
    m.set_editor_property("two_sided", True)
    MEL.recompile_material(m)
    return m


def parts_into(export, terrain, logf=log, floor=None, roof=None, roof_open=None):
    """The part tiles of <export>/<terrain>.parts-mesh.json into the CURRENT level (earlier Parts_* actors removed). Returns the count.
    <floor>: the material of the trench floor (the "boards" slot); default a DARK, MATTE, dirty soil (roughness 1, no specular) - the Megascans
    soil surface caught the sun like wet rock (user 2026-12-18: "trenches floor is much more likely a dirty dark matt soil") (user 2026-12-18: "the board could take the color of the
    soil under it" - the boards are a flat floor over the V, never a bright surface a soldier stands out on)."""
    fn = os.path.join(export, f"{terrain}.parts-mesh.json")
    if not os.path.exists(fn): logf("no parts-mesh.json - no derived parts"); return 0
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    old = [a for a in eas.get_all_level_actors() if a.get_actor_label().startswith("Parts_")]
    for a in old: eas.destroy_actor(a)
    t = terrain.replace("-", "_")
    mats = [floor or flat("M_HrotTrenchFloorMatte", (0.075, 0.055, 0.035), 1.0, specular=0.0), roof or flat("M_HrotBranches", (0.16, 0.17, 0.08), 0.95),
            flat("M_HrotAntiDroneNet", (0.10, 0.11, 0.09), 0.9), flat("M_HrotPartOther", (0.42, 0.41, 0.39), 0.9),
            roof_open or flat("M_HrotBranchesOpen", (0.20, 0.26, 0.10), 0.95)]   # slot 4: a roof in the open takes the meadow's look
    spec = json.load(open(fn, encoding="utf-8"))
    n = 0
    for tl in spec["tiles"]:
        tx, ty = tl["tile"]
        tag = f"{tx}_{ty}".replace("-", "m")
        a = unreal.HrotTerrainLibrary.build_mesh(os.path.join(export, tl["file"]).replace("\\", "/"), f"/Game/Hrot/Parts/SM_{t}_Parts_{tag}",
                                                 mats, unreal.Vector(*tl["locationCm"]), f"Parts_{tag}")
        if a: n += tl["parts"]
        else: logf(f"tile {tx},{ty}: FAILED")
    logf(f"derived parts: {n} placed in {len(spec['tiles'])} tiles ({', '.join(f'{k} {v}' for k, v in sorted(spec['parts'].items()))}; "
         f"removed {len(old)} earlier Parts_* actors)")
    return n


def main():
    JOB = json.load(open(os.environ["HROT_PARTS_JOB"], encoding="utf-8-sig"))
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    if not les.load_level(JOB["level"]): raise RuntimeError("load_level failed: " + JOB["level"])
    R["placed"] = parts_into(JOB["export"], JOB["terrain"])
    les.save_current_level()
    ok = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
    log("saved" if ok else "some packages FAILED to save")
    R["ok"] = bool(ok)
    return JOB


if os.environ.get("HROT_PARTS_JOB"):   # run as the editor script (hrot_look.py imports parts_into without it)
    job = None
    try:
        job = main()
    except Exception:
        R["log"].append(traceback.format_exc()); R["ok"] = False
    out = (job or json.load(open(os.environ["HROT_PARTS_JOB"], encoding="utf-8-sig")))["out"]
    json.dump(R, open(out, "w", encoding="utf-8"), indent=1)
    unreal.SystemLibrary.quit_editor()
