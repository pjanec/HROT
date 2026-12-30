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


def roof_material(terrain, mask, A, logf=log):
    """U-30 (user 2026-12-19): a thin roof takes the look of the ground it lies on - the woods' leaf litter where the terrain's cover mask says
    forest (R), the meadow grass elsewhere - by WORLD POSITION, like the ground material. ONE material per terrain, /Game/Hrot/M_HrotRoof_<terrain>
    (replaced): the offline level (hrot_look.step_parts) and the live client (HrotDpsWorld::TickParts, by the station's terrain) both draw it.
    <mask>: the look export's views.json "mask" (northWestCm, extentCm); <A>: look.find_assets. None without the assets or the cover texture."""
    if not (A.get("forestFloor") and A.get("grass")): return None
    t = terrain.replace("-", "_")
    cover = unreal.load_asset(f"/Game/Hrot/T_HrotCover_{t}")
    if not cover: logf(f"roof material {terrain}: no T_HrotCover_{t}"); return None
    name = f"M_HrotRoof_{t}"
    if unreal.EditorAssetLibrary.does_asset_exist(f"/Game/Hrot/{name}"): unreal.EditorAssetLibrary.delete_asset(f"/Game/Hrot/{name}")
    m = ASSETS.create_asset(name, "/Game/Hrot", unreal.Material, unreal.MaterialFactoryNew())
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    def op(cls, a, b, x, y):
        e = E(cls, x, y); link(a, e, "A"); link(b, e, "B"); return e
    def c1(v, x, y):
        e = E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", v); return e
    def c2(a, b, x, y):
        e = E(unreal.MaterialExpressionConstant2Vector, x, y); e.set_editor_property("r", a); e.set_editor_property("g", b); return e
    wp = E(unreal.MaterialExpressionWorldPosition, -1600, 0)
    xy = E(unreal.MaterialExpressionComponentMask, -1400, 0)
    for p_, v in (("r", True), ("g", True), ("b", False), ("a", False)): xy.set_editor_property(p_, v)
    link(wp, xy, "")
    uv = op(unreal.MaterialExpressionDivide, op(unreal.MaterialExpressionSubtract, xy, c2(*mask["northWestCm"], -1400, 120), -1200, 0),
            c2(*mask["extentCm"], -1200, 160), -1000, 0)
    ts = E(unreal.MaterialExpressionTextureSample, -800, 0)
    ts.set_editor_property("texture", cover); ts.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR)
    link(uv, ts, "UVs")
    def layer(key, tile_cm, y):
        tuv = op(unreal.MaterialExpressionDivide, xy, c1(tile_cm, -1000, y + 60), -900, y)
        out = {}
        for i, ch in enumerate(("B", "N", "ORM")):
            tx = E(unreal.MaterialExpressionTextureSample, -700, y + i * 140)
            tx.set_editor_property("texture", unreal.load_asset(A[key][ch]))
            tx.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL if ch == "N" else
                                   (unreal.MaterialSamplerType.SAMPLERTYPE_COLOR if ch == "B" else unreal.MaterialSamplerType.SAMPLERTYPE_MASKS))
            link(tuv, tx, "UVs"); out[ch] = tx
        return out
    ff, gr = layer("forestFloor", 350.0, 400), layer("grass", 300.0, 900)
    res = {}
    for k, ch in enumerate(("B", "N", "ORM")):
        e = E(unreal.MaterialExpressionLinearInterpolate, -300, 400 + k * 160)
        link(gr[ch], e, "A"); link(ff[ch], e, "B"); link(ts, e, "Alpha", "R"); res[ch] = e
    MEL.connect_material_property(res["B"], "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(res["N"], "", unreal.MaterialProperty.MP_NORMAL)
    rough = E(unreal.MaterialExpressionComponentMask, -100, 700)
    for p_, v in (("r", False), ("g", True), ("b", False), ("a", False)): rough.set_editor_property(p_, v)
    link(res["ORM"], rough, "")
    MEL.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    m.set_editor_property("two_sided", True)
    MEL.recompile_material(m)
    logf(f"roof material {name}: leaf litter in the woods, grass in the open")
    return m


def net_materials(logf=log):
    """U-33 (user 2026-12-19: "how to render the transparent camo net?" -> "do both"): the NETS as MASKED materials (cord or hole per pixel - sorts
    with people, casts a dappled shadow, cheap; never translucent), the lattice from the mesh UVs, which the client gives in METRES along the sheet:
      M_HrotNet      the anti-drone net: dark olive cord, 5 cm cells; beyond ~20 m the mask turns into a 35 % dithered coverage (TAA blends it to a
                     see-through haze - a 3 cm cord would flicker), so a net reads as a net up close and as a veil far away
      M_HrotCamoNet  a camouflage net: the same lattice + leaf garlands (a noise threshold, ~55 % covered) in the camouflage fabric's colours, tinted
                     toward field olive (the pale pack read as a tablecloth on soil, 2026-12-19)
    Both two-sided, replaced on each run."""
    made = []
    for name, garland in (("M_HrotNet", False), ("M_HrotCamoNet", True)):
        if unreal.EditorAssetLibrary.does_asset_exist(f"/Game/Hrot/{name}"): unreal.EditorAssetLibrary.delete_asset(f"/Game/Hrot/{name}")
        m = ASSETS.create_asset(name, "/Game/Hrot", unreal.Material, unreal.MaterialFactoryNew())
        m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
        m.set_editor_property("two_sided", True)
        E = lambda cls, x, y, m=m: MEL.create_material_expression(m, cls, x, y)
        def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
        def op(cls, a, b, x, y):
            e = E(cls, x, y); link(a, e, "A"); link(b, e, "B"); return e
        def c1(v, x, y):
            e = E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", v); return e
        def one(cls, a, x, y):
            e = E(cls, x, y); link(a, e, ""); return e
        def comp(a, ch, x, y):
            e = E(unreal.MaterialExpressionComponentMask, x, y)
            for p_ in "rgba": e.set_editor_property(p_, p_ == ch)
            link(a, e, ""); return e
        tc = E(unreal.MaterialExpressionTextureCoordinate, -2000, 0)
        cells = op(unreal.MaterialExpressionMultiply, tc, c1(20.0, -2000, 120), -1850, 0)          # 20 cells / m = 5 cm
        f = one(unreal.MaterialExpressionFrac, cells, -1700, 0)
        d = op(unreal.MaterialExpressionMin, f, one(unreal.MaterialExpressionOneMinus, f, -1600, 100), -1500, 0)   # distance to the cell edge, per axis
        dmin = op(unreal.MaterialExpressionMin, comp(d, "r", -1400, 0), comp(d, "g", -1400, 80), -1300, 0)
        cord = one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, c1(0.08, -1300, 120), dmin, -1200, 0),
                                                         c1(400.0, -1200, 120), -1100, 0), -1000, 0)   # a cord 0.08 of a cell each side (~0.8 cm)
        mask = cord
        if garland:   # leaf garlands: a world-position noise above its threshold covers ~55 %
            wp = E(unreal.MaterialExpressionWorldPosition, -2000, 400)
            nz = E(unreal.MaterialExpressionNoise, -1800, 400)
            nz.set_editor_property("scale", 0.012); nz.set_editor_property("output_min", 0.0); nz.set_editor_property("output_max", 1.0); nz.set_editor_property("levels", 3)
            link(wp, nz, "Position")
            leaves = one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, nz, c1(0.45, -1700, 520), -1600, 400),
                                                               c1(12.0, -1600, 520), -1500, 400), -1400, 400)
            mask = op(unreal.MaterialExpressionMax, cord, leaves, -900, 200)
        # far away: a dithered coverage (50 % for the net, 65 % for the camouflage net) instead of the cord mask - U-71 (user 2026-12-30, front-netted-road:
        # "unreal is not rendering any netted road"): it was 35 % of a near-black cord, lost on the dark asphalt under it; now 50 % of an olive grey
        depth = E(unreal.MaterialExpressionPixelDepth, -1100, 300)
        far = one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionDivide, op(unreal.MaterialExpressionSubtract, depth, c1(2000.0, -1000, 380), -900, 300),
                                                         c1(4000.0, -900, 380), -800, 300), -700, 300)
        lp = E(unreal.MaterialExpressionLinearInterpolate, -600, 100); link(mask, lp, "A"); link(c1(0.65 if garland else 0.5, -700, 200), lp, "B"); link(far, lp, "Alpha")
        # the engine's DitherTemporalAA FUNCTION (no expression class of that name in Python): the coverage dithered per pixel, TAA blends it
        dith = E(unreal.MaterialExpressionMaterialFunctionCall, -450, 100)
        dith.set_editor_property("material_function", unreal.load_asset("/Engine/Functions/Engine_MaterialFunctions02/Utility/DitherTemporalAA"))
        link(lp, dith, "Alpha Threshold")
        MEL.connect_material_property(dith, "", unreal.MaterialProperty.MP_OPACITY_MASK)
        if garland and unreal.EditorAssetLibrary.does_asset_exist("/Game/CamouflageFabric01B/Textures/T_CamouflageFabric01B_C"):
            ct = E(unreal.MaterialExpressionTextureSample, -700, -300)
            ct.set_editor_property("texture", unreal.load_asset("/Game/CamouflageFabric01B/Textures/T_CamouflageFabric01B_C"))
            link(op(unreal.MaterialExpressionMultiply, tc, c1(0.5, -900, -240), -800, -300), ct, "UVs")
            tint = E(unreal.MaterialExpressionConstant3Vector, -700, -150); tint.set_editor_property("constant", unreal.LinearColor(0.32, 0.36, 0.22, 1.0))
            base = op(unreal.MaterialExpressionMultiply, ct, tint, -500, -250)
        else:
            base = E(unreal.MaterialExpressionConstant3Vector, -500, -250)
            base.set_editor_property("constant", unreal.LinearColor(0.10, 0.11, 0.085, 1.0) if not garland else unreal.LinearColor(0.12, 0.14, 0.08, 1.0))
        MEL.connect_material_property(base, "", unreal.MaterialProperty.MP_BASE_COLOR)
        MEL.connect_material_property(c1(0.95, -500, -100), "", unreal.MaterialProperty.MP_ROUGHNESS)
        MEL.recompile_material(m)
        made.append(name)
    logf(f"net materials: {', '.join(made)} (masked lattice, a dithered veil beyond 20 m)")
    return made


def main():
    JOB = json.load(open(os.environ["HROT_PARTS_JOB"], encoding="utf-8-sig"))
    if JOB.get("roofs") or JOB.get("nets"):   # U-30 / U-33: only materials (no level) - the per-terrain roofs [{terrain, mask}], the nets
        R["built"] = [r["terrain"] for r in (JOB.get("roofs") or []) if roof_material(r["terrain"], r["mask"], JOB.get("assets") or {})]
        if JOB.get("nets"): R["built"] += net_materials()
        R["ok"] = bool(unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True))
        return JOB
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
