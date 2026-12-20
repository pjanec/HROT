# U-21 (docs/designs/IG/DRAFT_Unreal_Image_Generator.md "U-21 Reshaped ground and dug soil"): adds HROT's ground change to the EXISTING
# ground materials (/Game/Hrot/M_HrotGround*), without re-running the whole look build: the vertices move by the client's runtime texture
# (R = change of height in m), the surface goes to fresh soil by its G, and no grass grows there. hrot_look.py builds the same into a new
# material (ground_change()). Idempotent: a material that already has the parameter HrotGroundChange is left alone.
#   UnrealEditor HrotUnreal.uproject -ExecutePythonScript=<this> [-unattended]     env HROT_GC_MATERIALS = comma names (default: every M_HrotGround*)
import os, sys, glob, traceback
import unreal
sys.path.insert(0, os.path.dirname(os.path.abspath(sys.argv[0])) if sys.argv and sys.argv[0] else "")
try: import hrot_ground_normal, hrot_ground_wall_soil
except ImportError: sys.path.insert(0, os.path.join(os.environ.get("HROT_REPO", "D:/Work/HROT"), "scripts", "unreal")); import hrot_ground_normal, hrot_ground_wall_soil

MEL = unreal.MaterialEditingLibrary
LOG = []


def log(msg):
    LOG.append(msg); unreal.log_warning("[HROT-GC] " + msg)   # a warning: the commandlet prints no Display lines


def soil_texture():
    content = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_content_dir())
    hits = sorted(glob.glob(os.path.join(content, "**", "Surfaces", "Soil_*", "**", "T_*_B.uasset"), recursive=True))
    if not hits: return None
    rel = os.path.relpath(hits[0], content).replace("\\", "/")[:-len(".uasset")]
    return unreal.load_asset("/Game/" + rel)


def expressions(m):
    for getter in (lambda: MEL.get_material_expressions(m),   # UE 5.8 (MaterialEditingLibrary.h:141)
                   lambda: m.get_editor_property("expression_collection").get_editor_property("expressions"),
                   lambda: m.get_editor_property("expressions")):
        try:
            e = getter()
            if e is not None: return list(e)
        except Exception:
            pass
    return []


def grass_rule(m, E, link, op, c1, dug):
    """the landscape grass: each weight x (1 - soil) x HrotGcGrass (a marker parameter, default 1)"""
    grass = [e for e in expressions(m) if isinstance(e, unreal.MaterialExpressionLandscapeGrassOutput)]
    if not grass:
        log(f"{m.get_name()}: no grass output (this ground has no landscape grass)"); return
    go = grass[0]
    ins = MEL.get_inputs_for_material_expression(m, go)
    names = [gi.get_editor_property("name") for gi in go.get_editor_property("grass_types")]
    on = E(unreal.MaterialExpressionScalarParameter, -1900, 3800)
    on.set_editor_property("parameter_name", "HrotGcGrass"); on.set_editor_property("default_value", 1.0)
    inv = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, c1(1.0, -1900, 3600), dug, -1750, 3600), on, -1700, 3700)
    n = 0
    for i, src in enumerate(ins):
        if src is None or i >= len(names): continue
        out = ""
        try:
            ok, out = MEL.get_input_node_output_name_for_material_expression(go, src)
            out = out if ok else ""
        except Exception: pass
        mul = E(unreal.MaterialExpressionMultiply, -1600, 3600 + i * 100)
        MEL.connect_material_expressions(src, out, mul, "A"); link(inv, mul, "B")
        link(mul, go, str(names[i])); n += 1
    log(f"{m.get_name()}: grass weight x (1 - soil) on {n} input(s)")


def repair_area(m):
    """the first run masked "ba" off the area parameter's RGB output (does not compile): the divide's B now from AppendVector(B, A)"""
    ex = expressions(m)
    area = [e for e in ex if isinstance(e, unreal.MaterialExpressionVectorParameter) and str(e.get_editor_property("parameter_name")) == "HrotGcArea"]
    if not area: return False
    bad = [e for e in ex if isinstance(e, unreal.MaterialExpressionComponentMask) and e.get_editor_property("b") and e.get_editor_property("a")
           and not e.get_editor_property("r") and area[0] in list(MEL.get_inputs_for_material_expression(m, e))]
    if not bad: return False
    n = 0
    for d in [e for e in ex if isinstance(e, unreal.MaterialExpressionDivide)]:
        ins = list(MEL.get_inputs_for_material_expression(m, d))
        if len(ins) > 1 and ins[1] in bad:
            ext = MEL.create_material_expression(m, unreal.MaterialExpressionAppendVector, -2850, 3350)
            MEL.connect_material_expressions(area[0], "B", ext, "A"); MEL.connect_material_expressions(area[0], "A", ext, "B")
            MEL.connect_material_expressions(ext, "", d, "B"); n += 1
    for b in bad: MEL.delete_material_expression(m, b)
    log(f"{m.get_name()}: area extent repaired ({n} divide(s))")
    return n > 0


def patch(m, soil_tex):
    repaired = repair_area(m)
    has_change = "HrotGroundChange" in [str(n) for n in MEL.get_texture_parameter_names(m)]
    has_grass = "HrotGcGrass" in [str(n) for n in MEL.get_scalar_parameter_names(m)]
    if has_change and has_grass:
        if repaired: MEL.recompile_material(m); log(f"{m.get_name()}: saved {unreal.EditorAssetLibrary.save_loaded_asset(m, False)}")
        else: log(f"{m.get_name()}: already has the ground change and the grass rule")
        return repaired
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    def op(cls, a, b, x, y):
        e = E(cls, x, y); link(a, e, "A"); link(b, e, "B"); return e
    def mask(src, pins, x, y):
        k = E(unreal.MaterialExpressionComponentMask, x, y)
        for p_ in ("r", "g", "b", "a"): k.set_editor_property(p_, p_ in pins)
        link(src, k, ""); return k
    def c3(rgb, x, y):
        e = E(unreal.MaterialExpressionConstant3Vector, x, y); e.set_editor_property("constant", unreal.LinearColor(*rgb, 1.0)); return e
    def c1(v, x, y):
        e = E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", v); return e

    if has_change:   # an earlier run: only the grass rule is missing - read the soil from the existing parameter node
        tp = [e for e in expressions(m) if isinstance(e, unreal.MaterialExpressionTextureSampleParameter2D) and str(e.get_editor_property("parameter_name")) == "HrotGroundChange"]
        if not tp: raise RuntimeError("parameter HrotGroundChange listed but its node not found")
        dug = E(unreal.MaterialExpressionSaturate, -2050, 3700); link(mask(tp[0], "g", -2200, 3700), dug, "")
        grass_rule(m, E, link, op, c1, dug)
        MEL.recompile_material(m); saved = unreal.EditorAssetLibrary.save_loaded_asset(m, False)
        log(f"{m.get_name()}: grass rule added, saved {saved}"); return True
    wp = E(unreal.MaterialExpressionWorldPosition, -3000, 3000)
    try: wp.set_editor_property("world_position_shader_offset", unreal.WorldPositionIncludedOffsets.WPT_EXCLUDE_ALL_SHADER_OFFSETS)
    except Exception: log("(could not exclude shader offsets on the world position)")
    xy = mask(wp, "rg", -2850, 3000)
    area = E(unreal.MaterialExpressionVectorParameter, -3000, 3150)
    area.set_editor_property("parameter_name", "HrotGcArea"); area.set_editor_property("default_value", unreal.LinearColor(0.0, 0.0, 1.0, 1.0))
    ext = E(unreal.MaterialExpressionAppendVector, -2850, 3250)   # (a VectorParameter's default output is RGB: its B, A from their own pins)
    MEL.connect_material_expressions(area, "B", ext, "A"); MEL.connect_material_expressions(area, "A", ext, "B")
    uv = op(unreal.MaterialExpressionDivide, op(unreal.MaterialExpressionSubtract, xy, mask(area, "rg", -2850, 3150), -2700, 3050), ext, -2550, 3050)
    t = E(unreal.MaterialExpressionTextureSampleParameter2D, -2400, 3050)
    t.set_editor_property("parameter_name", "HrotGroundChange")
    t.set_editor_property("texture", unreal.load_asset("/Engine/EngineResources/Black"))
    t.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
    t.set_editor_property("sampler_source", unreal.SamplerSourceMode.SSM_CLAMP_WORLD_GROUP_SETTINGS)
    link(uv, t, "UVs")
    r = mask(t, "r", -2200, 3000); g = mask(t, "g", -2200, 3100)
    MEL.connect_material_property(op(unreal.MaterialExpressionMultiply, r, c3((0.0, 0.0, 100.0), -2200, 3200), -2050, 3050), "",
                                  unreal.MaterialProperty.MP_WORLD_POSITION_OFFSET)
    dug = E(unreal.MaterialExpressionSaturate, -2050, 3150); link(g, dug, "")

    # the colour: fresh earth = the Megascans soil (world-aligned, 3.5 m), darkened and browned - else a plain brown
    old_bc = MEL.get_material_property_input_node(m, unreal.MaterialProperty.MP_BASE_COLOR)
    if old_bc is None: raise RuntimeError("no base colour input")
    if soil_tex is not None:
        s = E(unreal.MaterialExpressionTextureSample, -1900, 3300)
        s.set_editor_property("texture", soil_tex); s.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
        s.set_editor_property("sampler_source", unreal.SamplerSourceMode.SSM_WRAP_WORLD_GROUP_SETTINGS)
        link(op(unreal.MaterialExpressionDivide, xy, c1(350.0, -2050, 3400), -1950, 3350), s, "UVs")
        earth = op(unreal.MaterialExpressionMultiply, s, c3((0.62, 0.50, 0.40), -1900, 3450), -1750, 3350)
    else:
        earth = c3((0.20, 0.13, 0.07), -1750, 3350)
    out_pin = ""
    try: out_pin = MEL.get_material_property_input_node_output_name(m, unreal.MaterialProperty.MP_BASE_COLOR) or ""
    except Exception: pass
    lp = E(unreal.MaterialExpressionLinearInterpolate, -1600, 3200)
    MEL.connect_material_expressions(old_bc, out_pin, lp, "A"); link(earth, lp, "B"); link(dug, lp, "Alpha")
    MEL.connect_material_property(lp, "", unreal.MaterialProperty.MP_BASE_COLOR)

    grass_rule(m, E, link, op, c1, dug)
    MEL.recompile_material(m)
    saved = unreal.EditorAssetLibrary.save_loaded_asset(m, False)
    log(f"{m.get_name()}: ground change added (WPO, soil {'Megascans' if soil_tex else 'brown'}), saved {saved}")
    return True


def main():
    ok = True
    try:
        want = [s.strip() for s in os.environ.get("HROT_GC_MATERIALS", "").split(",") if s.strip()]
        names = unreal.EditorAssetLibrary.list_assets("/Game/Hrot", recursive=False, include_folder=False)
        mats = [p for p in names if os.path.basename(p).split(".")[0].startswith("M_HrotGround")]
        if want: mats = [p for p in mats if os.path.basename(p).split(".")[0] in want]
        soil = soil_texture()
        log(f"{len(mats)} ground material(s); soil texture {soil.get_path_name() if soil else 'NONE'}")
        for p in mats:
            m = unreal.load_asset(p)
            try:
                patch(m, soil)
                if hrot_ground_normal.add_slope(m, log):   # U-28b: the dug walls' slope
                    MEL.recompile_material(m); log(f"{m.get_name()}: slope saved {unreal.EditorAssetLibrary.save_loaded_asset(m, False)}")
                if hrot_ground_wall_soil.add_wall_soil(m, log):   # U-38: the dug walls as soil
                    MEL.recompile_material(m); log(f"{m.get_name()}: wall soil saved {unreal.EditorAssetLibrary.save_loaded_asset(m, False)}")
                if hrot_ground_wall_soil.add_wall_look(m, log):   # U-38: the walls' own soil texture, no stretched detail
                    MEL.recompile_material(m); log(f"{m.get_name()}: wall look saved {unreal.EditorAssetLibrary.save_loaded_asset(m, False)}")
                if hrot_ground_wall_soil.add_wall_rough(m, log):   # U-38: matt soil, no shiny streaks
                    MEL.recompile_material(m); log(f"{m.get_name()}: wall roughness saved {unreal.EditorAssetLibrary.save_loaded_asset(m, False)}")
            except Exception: ok = False; log(f"{p}: FAILED " + traceback.format_exc().replace(chr(10), " | ")[-500:])
    except Exception:
        ok = False; log("FAILED " + traceback.format_exc().replace(chr(10), " | ")[-600:])
    log("finish: " + ("ok" if ok else "with failures"))


main()
