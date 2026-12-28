"""hrot_look.py — runs INSIDE the Unreal editor (CE-4651, UL-10): builds a LOOK level from one exported terrain and renders its views.

    UnrealEditor.exe <project> -ExecutePythonScript="<this file>" -unattended -nosplash -abslog=<log>    (driven by look.py)
    HROT_LOOK_JOB = { "terrain", "unreal" (frame.json's "unreal", r16 made absolute), "cover", "trees", "views" (views.json),
                      "level", "shots" (a folder), "out" (result json), "settleSeconds", "width", "height",
                      "treeMesh", "treeMaterial" (optional asset paths; default: a placeholder cone) }

Everything is OUR data: the ground (HrotTerrain.ImportHeights, exact), the ground's colour by our forest / water / open areas
(<name>.cover.png) and by slope, the trees at our forest points (HrotTerrain.ScatterInstances), plus Unreal's own sky, sun, clouds,
fog and Lumen. ⚠ The procedural colours and the cone trees are PLACEHOLDERS until real assets (Megascans / Megaplants) are in the project.
"""
import json, os, time, traceback
import unreal

JOB = json.load(open(os.environ["HROT_LOOK_JOB"], encoding="utf-8"))
T0 = time.time()
R = {"job": {k: v for k, v in JOB.items() if k != "views"}, "log": [], "shots": []}
state = {"handle": None, "busy": False, "step": 0, "wait_until": 0.0, "pending": None}
MEL = unreal.MaterialEditingLibrary
ASSETS = unreal.AssetToolsHelpers.get_asset_tools()


def log(msg):
    unreal.log_warning(f"[HROT-LOOK] {msg}")
    R["log"].append(f"{time.time() - T0:7.1f}s {msg}")


def finish(ok, why=""):
    R["ok"], R["why"], R["seconds"] = ok, why, round(time.time() - T0, 1)
    with open(JOB["out"], "w", encoding="utf-8") as f:
        json.dump(R, f, indent=1)
    if state["handle"] is not None:
        unreal.unregister_slate_post_tick_callback(state["handle"]); state["handle"] = None
    if not os.environ.get("HROT_LOOK_KEEP_OPEN"):
        unreal.EditorPythonScripting.set_keep_python_script_alive(False)


def tname(base):
    """U-19h (2026-11-23): an asset that holds ONE terrain's data (its cover / road masks, the ground and road materials reading them) is named
    per terrain - a shared name let rebuilding one terrain's level overwrite the masks every other look level reads."""
    return f"{base}_{JOB['terrain'].replace('-', '_')}"


def eas():
    return unreal.get_editor_subsystem(unreal.EditorActorSubsystem)


def spawn(cls, loc=(0, 0, 0), rot=(0, 0, 0), label=None):
    a = eas().spawn_actor_from_class(cls, unreal.Vector(*loc), unreal.Rotator(roll=rot[2], pitch=rot[0], yaw=rot[1]))
    if label: a.set_actor_label(label)
    return a


def asset_path(folder, name):
    return f"{folder}/{name}"


def fresh_asset(folder, name, cls, factory):
    path = asset_path(folder, name)
    if unreal.EditorAssetLibrary.does_asset_exist(path):
        unreal.EditorAssetLibrary.delete_asset(path)
    return ASSETS.create_asset(name, folder, cls, factory)


# ── the steps ────────────────────────────────────────────────────────────────────────────────────────────────────────────────
def step_level():
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    if not les.new_level(JOB["level"]): raise RuntimeError("new_level failed: " + JOB["level"])


def grounds(u, terrain):
    """the landscapes and what each keeps: [(label, spec, keep rect | None, [hole rects])] (Unreal cm, x0, y0, x1, y1). One form for every
    ground: no band (one landscape, nothing clipped); U-29 v1 (the terrain keeps the collar, the band has it as its one hole); U-29 v2 (a sparse
    terrain: the finest part is <terrain>, every other part <terrain>-<part>, each keeps its collar and leaves the collars drawn over it)"""
    if u.get("parts") is not None:
        return [(terrain, u, u.get("keepCm"), u.get("holesCm") or [])] + [(terrain + "-" + q["part"], q, q.get("keepCm"), q.get("holesCm") or []) for q in u["parts"]]
    if u.get("band"):
        return [(terrain, u, u["clipCm"], []), (terrain + "-band", u["band"], None, [u.get("bandHoleCm") or u["clipCm"]])]
    return [(terrain, u, None, [])]


def step_ground():
    state["grounds"] = []
    for label, sp, keep, holes in grounds(JOB["unreal"], JOB["terrain"]):
        ls = unreal.HrotTerrainLibrary.import_heights(sp["r16"], sp["sizeX"], sp["sizeY"], sp["quadsPerSection"], sp["sectionsPerComponent"],
                                                      unreal.Vector(*sp["locationCm"]), unreal.Vector(*sp["scaleCm"]), label)
        if not ls: raise RuntimeError("HrotTerrain import failed: " + label)
        state["grounds"].append((label, ls, keep, holes))
        log(f"ground imported: {label} at {sp['scaleCm'][0] / 100:g} m" + (", keeps its collar" if keep else "") + (f", {len(holes)} hole(s)" if holes else ""))
    state["landscape"] = state["grounds"][0][1]
    state["band"] = state["grounds"][1][1] if len(state["grounds"]) > 1 else None   # 'is the ground clipped' - the look steps' test


def step_sky():
    sun = spawn(unreal.DirectionalLight, (0, 0, 100000), (-32, 215, 0), "Sun")
    lc = sun.light_component
    lc.set_editor_property("atmosphere_sun_light", True)
    lc.set_editor_property("intensity", 9.0)
    lc.set_mobility(unreal.ComponentMobility.MOVABLE)
    spawn(unreal.SkyAtmosphere, label="SkyAtmosphere")
    sky = spawn(unreal.SkyLight, (0, 0, 100000), label="SkyLight")
    sky.light_component.set_editor_property("real_time_capture", True)
    sky.light_component.set_mobility(unreal.ComponentMobility.MOVABLE)
    fog = spawn(unreal.ExponentialHeightFog, (0, 0, 20000), label="HeightFog")
    fc = fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    fc.set_editor_property("fog_density", 0.0015)   # pass 1 had 0.008: the overview washed out
    fc.set_editor_property("fog_height_falloff", 0.2)
    spawn(unreal.VolumetricCloud, label="Clouds")
    ppv = spawn(unreal.PostProcessVolume, label="PostProcess")
    ppv.set_editor_property("unbound", True)
    pps = ppv.get_editor_property("settings")   # pass 7: a little darker (the foliage and the meadow read washed out)
    pps.set_editor_property("override_auto_exposure_bias", True); pps.set_editor_property("auto_exposure_bias", -0.6)
    ppv.set_editor_property("settings", pps)
    log("sky, sun, clouds, fog")


# ⭐ U-21 (DRAFT_Unreal_Image_Generator.md "U-21"): HROT's reshaped ground and craters move THIS material's vertices - a Landscape cannot be
# re-shaped outside the editor. One runtime texture (UHrotGroundChange, set by the client): R = the change of height (m), G = the dug soil (0..1),
# one texel per landscape vertex over the area HrotGcArea (x, y, width, height in cm). Default: black = no change anywhere.
def ground_change(m, E, link, op, c1):
    wpx = E(unreal.MaterialExpressionWorldPosition, -2600, 2600)
    try: wpx.set_editor_property("world_position_shader_offset", unreal.WorldPositionIncludedOffsets.WPT_EXCLUDE_ALL_SHADER_OFFSETS)
    except Exception: pass   # (the WPO input must not read the offset it makes)
    xy = E(unreal.MaterialExpressionComponentMask, -2450, 2600)
    for p_, v in (("r", True), ("g", True), ("b", False), ("a", False)): xy.set_editor_property(p_, v)
    link(wpx, xy, "")
    area = E(unreal.MaterialExpressionVectorParameter, -2600, 2750)
    area.set_editor_property("parameter_name", "HrotGcArea"); area.set_editor_property("default_value", unreal.LinearColor(0.0, 0.0, 1.0, 1.0))
    def ch(src, pins, x, y):
        k = E(unreal.MaterialExpressionComponentMask, x, y)
        for p_ in ("r", "g", "b", "a"): k.set_editor_property(p_, p_ in pins)
        link(src, k, ""); return k
    ext = E(unreal.MaterialExpressionAppendVector, -2450, 2850)   # (a VectorParameter's default output is RGB: its B, A from their own pins)
    MEL.connect_material_expressions(area, "B", ext, "A"); MEL.connect_material_expressions(area, "A", ext, "B")
    uv = op(unreal.MaterialExpressionDivide, op(unreal.MaterialExpressionSubtract, xy, ch(area, "rg", -2450, 2750), -2300, 2650), ext, -2150, 2650)
    t = E(unreal.MaterialExpressionTextureSampleParameter2D, -2000, 2650)
    t.set_editor_property("parameter_name", "HrotGroundChange")
    t.set_editor_property("texture", unreal.load_asset("/Engine/EngineResources/Black"))
    t.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
    t.set_editor_property("sampler_source", unreal.SamplerSourceMode.SSM_CLAMP_WORLD_GROUP_SETTINGS)
    link(uv, t, "UVs")
    r = ch(t, "r", -1800, 2600); g = ch(t, "g", -1800, 2700)
    up = E(unreal.MaterialExpressionConstant3Vector, -1800, 2800); up.set_editor_property("constant", unreal.LinearColor(0.0, 0.0, 100.0, 1.0))
    MEL.connect_material_property(op(unreal.MaterialExpressionMultiply, r, up, -1650, 2650), "", unreal.MaterialProperty.MP_WORLD_POSITION_OFFSET)
    # U-28 (2026-12-17): HROT's soil is the dug FRACTION (CE-11111: the skirt's height weight) - a foxhole wall half as deep read as grass.
    # Freshly dug ground is bare: a quarter of the way dug already draws as soil (the value is HROT's; how it looks is ours)
    g4 = E(unreal.MaterialExpressionMultiply, -1700, 2750); link(g, g4, "A"); link(c1(4.0, -1750, 2800), g4, "B")
    soil = E(unreal.MaterialExpressionSaturate, -1650, 2750); link(g4, soil, "")
    state["ground_soil"] = soil
    # 2026-12-15: HROT's craters are CUT out of the ground (per pixel, any vertex spacing) - the client puts a bowl mesh of HROT's profile under
    # each cut. The same wiring hrot_ground_cut.py patches into existing levels
    cut_fn = unreal.load_asset("/Game/Hrot/Fx/MF_HrotGroundCut")
    if cut_fn:
        m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
        call = E(unreal.MaterialExpressionMaterialFunctionCall, -1650, 3000); call.set_material_function(cut_fn)
        MEL.connect_material_property(call, "Keep", unreal.MaterialProperty.MP_OPACITY_MASK)
    else:
        log("ground material: MF_HrotGroundCut not built - craters drawn by vertex offset only")
    return soil


def ground_slope(m):
    import sys
    sys.path.insert(0, os.path.dirname(ground_slope.__code__.co_filename))   # no __file__ under -ExecutePythonScript
    import hrot_ground_normal
    hrot_ground_normal.add_slope(m, log)
    import hrot_ground_wall_soil
    hrot_ground_wall_soil.add_wall_soil(m, log)   # U-38: the dug walls as soil
    hrot_ground_wall_soil.add_wall_look(m, log)
    hrot_ground_wall_soil.add_wall_rough(m, log)


MAX_HOLES = 8   # U-29 v2: a part's holes (the finer parts drawn over it); more refused


def ground_clip(m):
    """U-29: landscapes that meet on collar lines - each keeps the inside of its HrotKeep rectangle and the outside of every HrotHole<k> (5 cm
    over the hole's edge: no hairline at the seam). keep = saturate((d + bias) x 10 + 0.5) per rectangle, d = the inside distance
    min(x - x0, x1 - x, y - y0, y1 - y) cm (the keep: +d, bias 0; a hole: -d, bias 5), multiplied together and into the opacity mask (the
    crater cut's Keep when it is there) and the grass weight. Unused rectangles default to 'everything kept'"""
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    def op(cls, a, b, x, y):
        e = E(cls, x, y); link(a, e, "A"); link(b, e, "B"); return e
    def mask(src, pins, x, y):
        k = E(unreal.MaterialExpressionComponentMask, x, y)
        for p_ in ("r", "g", "b", "a"): k.set_editor_property(p_, p_ in pins)
        link(src, k, ""); return k
    def c1(v, x, y):
        e = E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", v); return e
    X, Y = -2600, 5400
    wp = E(unreal.MaterialExpressionWorldPosition, X, Y)
    try: wp.set_editor_property("world_position_shader_offset", unreal.WorldPositionIncludedOffsets.WPT_EXCLUDE_ALL_SHADER_OFFSETS)
    except Exception: pass
    px, py = mask(wp, "r", X + 150, Y), mask(wp, "g", X + 150, Y + 60)
    def rect_keep(name, default, sign, bias, y):
        r = E(unreal.MaterialExpressionVectorParameter, X, y)
        r.set_editor_property("parameter_name", name); r.set_editor_property("default_value", default)
        def far(pin, p, x):   # r.<pin> - p
            e = E(unreal.MaterialExpressionSubtract, x, y + 160); MEL.connect_material_expressions(r, pin, e, "A"); link(p, e, "B"); return e
        d = op(unreal.MaterialExpressionMin,
               op(unreal.MaterialExpressionMin, op(unreal.MaterialExpressionSubtract, px, mask(r, "r", X + 150, y), X + 300, y),
                  op(unreal.MaterialExpressionSubtract, py, mask(r, "g", X + 150, y + 60), X + 300, y + 80), X + 450, y),
               op(unreal.MaterialExpressionMin, far("B", px, X + 300), far("A", py, X + 300), X + 450, y + 160), X + 600, y)
        v = op(unreal.MaterialExpressionAdd, op(unreal.MaterialExpressionMultiply, d, c1(sign, X + 600, y + 120), X + 750, y), c1(bias, X + 750, y + 120), X + 850, y)
        k = E(unreal.MaterialExpressionSaturate, X + 1050, y)
        link(op(unreal.MaterialExpressionAdd, op(unreal.MaterialExpressionMultiply, v, c1(10.0, X + 850, y + 120), X + 950, y), c1(0.5, X + 950, y + 120), X + 1000, y), k, "")
        return k
    keep = rect_keep("HrotKeep", unreal.LinearColor(-1e9, -1e9, 1e9, 1e9), 1.0, 0.0, Y)
    for k_ in range(MAX_HOLES):   # an empty hole (x0 > x1): d is hugely negative, -d positive - kept
        hole = rect_keep(f"HrotHole{k_}", unreal.LinearColor(1e9, 1e9, -1e9, -1e9), -1.0, 5.0, Y + 300 * (k_ + 1))
        keep = op(unreal.MaterialExpressionMultiply, keep, hole, X + 1150, Y + 300 * (k_ + 1))
    # ⚠ live 2026-12-22 (user, city-battle: "a lot of grass underground"): the opacity mask hides the band's SURFACE inside the core, but the
    # engine grows landscape grass from the grass output regardless - the band (40 m, under the core) grew a meadow under the ground. The same
    # keep goes onto the grass weight
    if state.get("grass_out") is not None:
        gw = op(unreal.MaterialExpressionMultiply, state["grass_weight"], keep, X + 1300, Y + 200)
        MEL.connect_material_expressions(gw, "", state["grass_out"], "Meadow")
    old = MEL.get_material_property_input_node(m, unreal.MaterialProperty.MP_OPACITY_MASK)
    if old is not None:
        pin = ""
        try: pin = MEL.get_material_property_input_node_output_name(m, unreal.MaterialProperty.MP_OPACITY_MASK) or ""
        except Exception: pass
        mul = E(unreal.MaterialExpressionMultiply, X + 1300, Y); MEL.connect_material_expressions(old, pin, mul, "A"); link(keep, mul, "B"); keep = mul
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    MEL.connect_material_property(keep, "", unreal.MaterialProperty.MP_OPACITY_MASK)


def assign_ground(m):
    """the terrain's material on its landscape; with more than one landscape (U-29: HROT's band; v2: a sparse terrain's parts) each gets an
    instance clipped at what it keeps"""
    gs = state.get("grounds") or [(JOB["terrain"], state["landscape"], None, [])]
    if len(gs) == 1:
        gs[0][1].set_editor_property("landscape_material", m); return
    ground_clip(m); MEL.recompile_material(m)
    for label, ls, keep, holes in gs:
        if len(holes) > MAX_HOLES: raise RuntimeError(f"{label}: {len(holes)} parts drawn over it, the clip holds {MAX_HOLES}")
        part = "core" if label == JOB["terrain"] else label[len(JOB["terrain"]) + 1:]
        mi = fresh_asset("/Game/Hrot", tname("MI_HrotGround") + "_" + part, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
        mi.set_editor_property("parent", m)
        if keep: MEL.set_material_instance_vector_parameter_value(mi, "HrotKeep", unreal.LinearColor(*keep))
        for k_, h in enumerate(holes): MEL.set_material_instance_vector_parameter_value(mi, f"HrotHole{k_}", unreal.LinearColor(*h))
        MEL.update_material_instance(mi)
        ls.set_editor_property("landscape_material", mi)
    log("ground material: " + "; ".join(f"{l} keeps {'its collar' if k else 'all'}, {len(h)} hole(s)" for l, _, k, h in gs))


def step_ground_material():
    state["ground_soil"] = None   # U-21: set by ground_change() for THIS material
    task = unreal.AssetImportTask()
    task.set_editor_property("filename", JOB["cover"]); task.set_editor_property("destination_path", "/Game/Hrot")
    task.set_editor_property("destination_name", tname("T_HrotCover")); task.set_editor_property("replace_existing", True)
    task.set_editor_property("automated", True); task.set_editor_property("save", True)
    ASSETS.import_asset_tasks([task])
    tex = unreal.load_asset("/Game/Hrot/" + tname("T_HrotCover"))
    tex.set_editor_property("srgb", False)
    tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_VECTOR_DISPLACEMENTMAP)
    tex.set_editor_property("mip_gen_settings", unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
    tex.set_editor_property("address_x", unreal.TextureAddress.TA_CLAMP); tex.set_editor_property("address_y", unreal.TextureAddress.TA_CLAMP)

    roads_tex = None
    if JOB.get("roads") and os.path.exists(JOB["roads"]):
        rt = unreal.AssetImportTask()
        rt.set_editor_property("filename", JOB["roads"]); rt.set_editor_property("destination_path", "/Game/Hrot")
        rt.set_editor_property("destination_name", tname("T_HrotRoads")); rt.set_editor_property("replace_existing", True)
        rt.set_editor_property("automated", True); rt.set_editor_property("save", True)
        ASSETS.import_asset_tasks([rt])
        roads_tex = unreal.load_asset("/Game/Hrot/" + tname("T_HrotRoads"))
        roads_tex.set_editor_property("srgb", False)
        roads_tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_DEFAULT)   # RGB: R asphalt, G dirt
        roads_tex.set_editor_property("mip_gen_settings", unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
        roads_tex.set_editor_property("address_x", unreal.TextureAddress.TA_CLAMP); roads_tex.set_editor_property("address_y", unreal.TextureAddress.TA_CLAMP)
    state["roads_tex"] = roads_tex
    m = fresh_asset("/Game/Hrot", tname("M_HrotGround"), unreal.Material, unreal.MaterialFactoryNew())
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def c3(rgb, x, y):
        e = E(unreal.MaterialExpressionConstant3Vector, x, y); e.set_editor_property("constant", unreal.LinearColor(*rgb, 1.0)); return e
    def c1(v, x, y):
        e = E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", v); return e
    def c2(a, b, x, y):
        e = E(unreal.MaterialExpressionConstant2Vector, x, y); e.set_editor_property("r", a); e.set_editor_property("g", b); return e
    def link(a, b, pin, out=""):
        MEL.connect_material_expressions(a, out, b, pin)
    def op(cls, a, b, x, y, out_a="", out_b=""):
        e = E(cls, x, y); link(a, e, "A", out_a); link(b, e, "B", out_b); return e
    def lerp(a, b, alpha, x, y, out_alpha=""):
        e = E(unreal.MaterialExpressionLinearInterpolate, x, y); link(a, e, "A"); link(b, e, "B"); link(alpha, e, "Alpha", out_alpha); return e

    mask = JOB["mask"]
    wp = E(unreal.MaterialExpressionWorldPosition, -1600, 0)
    xy = E(unreal.MaterialExpressionComponentMask, -1400, 0)
    xy.set_editor_property("r", True); xy.set_editor_property("g", True); xy.set_editor_property("b", False); xy.set_editor_property("a", False)
    link(wp, xy, "")
    uv = op(unreal.MaterialExpressionDivide, op(unreal.MaterialExpressionSubtract, xy, c2(*mask["northWestCm"], -1400, 120), -1200, 0),
            c2(*mask["extentCm"], -1200, 160), -1000, 0)
    ts = E(unreal.MaterialExpressionTextureSample, -800, 0)
    ts.set_editor_property("texture", tex); ts.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR)
    link(uv, ts, "UVs")

    nrm = E(unreal.MaterialExpressionVertexNormalWS, -1000, 400)
    nz = E(unreal.MaterialExpressionComponentMask, -800, 400)
    for p, v in (("r", False), ("g", False), ("b", True), ("a", False)): nz.set_editor_property(p, v)
    link(nrm, nz, "")
    steep = E(unreal.MaterialExpressionSaturate, -400, 400)
    link(op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, c1(0.86, -800, 500), nz, -600, 400), c1(9.0, -600, 520), -500, 400), steep, "")

    noise = E(unreal.MaterialExpressionNoise, -800, -400)
    noise.set_editor_property("scale", 0.0004); noise.set_editor_property("output_min", 0.0); noise.set_editor_property("output_max", 1.0)
    noise.set_editor_property("levels", 6)
    link(wp, noise, "Position")
    if JOB.get("assets") and JOB["assets"].get("grass") and JOB["assets"].get("forestFloor") and JOB["assets"].get("rock") and JOB["assets"].get("wildGrass"):
        rs = None
        if state.get("roads_tex"):
            rs = E(unreal.MaterialExpressionTextureSample, -800, 700)
            rs.set_editor_property("texture", state["roads_tex"]); rs.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR)
            link(uv, rs, "UVs")
        dug = ground_change(m, E, link, op, c1)   # U-21
        bc, nrm_, rough_, ao_ = textured_ground(m, E, link, op, lerp, c1, c2, c3, ts, steep, wp, noise, rs, dug, uv=uv)
        landscape_grass(m, E, link, op, c1, ts, steep, rs)
        MEL.connect_material_property(bc, "", unreal.MaterialProperty.MP_BASE_COLOR)
        MEL.connect_material_property(nrm_, "", unreal.MaterialProperty.MP_NORMAL)
        MEL.connect_material_property(rough_, "", unreal.MaterialProperty.MP_ROUGHNESS)
        MEL.connect_material_property(ao_, "", unreal.MaterialProperty.MP_AMBIENT_OCCLUSION)
        ground_slope(m)   # U-28b: a dug wall lit as a wall
        MEL.recompile_material(m)
        assign_ground(m)
        log("ground material: Megascans grass / wild grass / forest floor / rock by our cover mask and slope")
        return
    grass = lerp(c3((0.075, 0.13, 0.035), -600, -500), c3((0.13, 0.16, 0.05), -600, -420), noise, -400, -450)   # pass 1: too yellow
    forest = c3((0.045, 0.07, 0.03), -400, -300)
    water = c3((0.02, 0.05, 0.06), -400, -200)
    rock = c3((0.30, 0.28, 0.25), -400, -100)
    col = lerp(grass, forest, ts, -200, -400, out_alpha="R")
    dry = E(unreal.MaterialExpressionOneMinus, -200, -150); link(steep, dry, "")
    wet = op(unreal.MaterialExpressionMultiply, ts, dry, -100, -200, out_a="G")   # U-40: a steep bank inside the water mask is rock
    col = lerp(col, water, wet, 0, -350)
    col = lerp(col, rock, steep, 200, -300)
    col = lerp(col, c3((0.20, 0.13, 0.07), 200, -200), ground_change(m, E, link, op, c1), 300, -300)   # U-21: dug soil
    MEL.connect_material_property(col, "", unreal.MaterialProperty.MP_BASE_COLOR)
    rough = lerp(c1(0.92, 0, 100), c1(0.06, 0, 160), wet, 200, 100)
    MEL.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    ground_slope(m)   # U-28b
    MEL.recompile_material(m)
    assign_ground(m)
    log("ground material: our forest / water / open mask + slope")


# ⭐ 2026-11-26 (Stechovice): the meadow grass is UNREAL'S LANDSCAPE GRASS - dense, small, generated by the engine only around the camera from the
# ground material's grass output (our open-ground weight: not forest, not water, not steep, not road). It replaced the whole-map scatter of
# Megascans clumps: ~290 000 over the map was one clump per ~30 m2 - giant at full size, invisible at knee height ("grass missing").
# Per variety: (mesh name part, instances per 10 m2 ... the engine's GrassDensity unit, scale range, end cull cm)
# ⭐ 2026-11-26 (the user live, camera 40 m+ up: "no grass"): a FAR tier of the same clumps, sparser and larger, out to 250 m - the near tier
# alone ends at 60 m, so from a commander's height there was none; near density doubled (one tuft per m2 read as bare ground with tufts)
LANDSCAPE_GRASS = [("vlkhcbxia", 120.0, (0.8, 1.3), 6000), ("skFjJ", 6.0, (0.35, 0.55), 6000), ("rbEkI", 2.0, (0.4, 0.6), 6000),
                   ("vlkhcbxia", 6.0, (1.2, 1.6), 25000)]


def landscape_grass(m, E, link, op, c1, ts, steep, roads):
    A = JOB.get("assets") or {}
    meshes = A.get("grassMeshes") or []
    if not meshes: return
    try:
        lgt = fresh_asset("/Game/Hrot", tname("LGT_HrotMeadow"), unreal.LandscapeGrassType, unreal.LandscapeGrassTypeFactory())
        # 2026-11-27: a grass type still referenced (a run stopped before its save) is not deleted, and create_asset then returns None - reuse it (every variety is set below)
        lgt = lgt or unreal.load_asset(asset_path("/Game/Hrot", tname("LGT_HrotMeadow")))
        varieties = []
        for key, density, (s0, s1), cull in LANDSCAPE_GRASS:
            for path in [p_ for p_ in meshes if key in p_]:
                v = unreal.GrassVariety()
                v.set_editor_property("grass_mesh", unreal.load_asset(path))
                share = density / max(1, sum(1 for p_ in meshes if key in p_))   # the kind's density split over its variants
                v.set_editor_property("grass_density", unreal.PerPlatformFloat(default=share))
                v.set_editor_property("start_cull_distance", unreal.PerPlatformInt(default=int(cull * 0.6 if cull <= 6000 else cull * 0.8)))
                v.set_editor_property("end_cull_distance", unreal.PerPlatformInt(default=cull))
                v.set_editor_property("scaling", unreal.GrassScaling.UNIFORM)
                v.set_editor_property("scale_x", unreal.FloatInterval(min=s0, max=s1))
                v.set_editor_property("random_rotation", True)
                v.set_editor_property("align_to_surface", True)
                for prop, val in (("use_grid", True), ("placement_jitter", 1.0), ("cast_dynamic_shadow", False)):
                    try: v.set_editor_property(prop, val)
                    except Exception: pass
                varieties.append(v)
        lgt.set_editor_property("grass_varieties", varieties)
        unreal.EditorAssetLibrary.save_loaded_asset(lgt, False)
        # where it grows: open ground = (1 - forest R)(1 - water G)(1 - steep), less the roads mask's streets / tracks
        one = c1(1.0, -900, 1900)
        def inv(x_, ch, x, y):
            mk = E(unreal.MaterialExpressionComponentMask, x - 100, y)
            for p_, b in (("r", ch == "R"), ("g", ch == "G"), ("b", False), ("a", False)): mk.set_editor_property(p_, b)
            link(x_, mk, "")
            return op(unreal.MaterialExpressionSubtract, one, mk, x, y)
        w = op(unreal.MaterialExpressionMultiply, inv(ts, "R", -800, 1900), inv(ts, "G", -800, 2000), -700, 1950)
        w = op(unreal.MaterialExpressionMultiply, w, op(unreal.MaterialExpressionSubtract, one, steep, -800, 2100), -600, 2000)
        if roads is not None:
            w = op(unreal.MaterialExpressionMultiply, w, inv(roads, "R", -800, 2200), -500, 2050)
            w = op(unreal.MaterialExpressionMultiply, w, inv(roads, "G", -800, 2300), -400, 2100)
        if JOB.get("seaBedLevelCm") is not None:   # b17: no grass below the water sheet's surface (it showed through the shallows)
            gwp = E(unreal.MaterialExpressionWorldPosition, -1000, 2400)
            gz = E(unreal.MaterialExpressionComponentMask, -900, 2400)
            for p_, v in (("r", False), ("g", False), ("b", True), ("a", False)): gz.set_editor_property(p_, v)
            link(gwp, gz, "")
            above = E(unreal.MaterialExpressionSaturate, -700, 2400)
            link(op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, gz, c1(float(JOB["seaBedLevelCm"]) + 10.0, -900, 2450), -800, 2400), c1(0.05, -800, 2450), -750, 2400), above, "")
            w = op(unreal.MaterialExpressionMultiply, w, above, -650, 2350)
        w = op(unreal.MaterialExpressionMultiply, w, op(unreal.MaterialExpressionSubtract, one, sand_mask(E, link, op, c1, ts, -1000, 2600), -800, 2600), -600, 2550)   # no grass on sand
        if state.get("ground_soil") is not None:   # U-21: no grass on HROT's dug soil
            w = op(unreal.MaterialExpressionMultiply, w, op(unreal.MaterialExpressionSubtract, one, state["ground_soil"], -450, 2200), -350, 2150)
        sat = E(unreal.MaterialExpressionSaturate, -300, 2100); link(w, sat, "")
        out = E(unreal.MaterialExpressionLandscapeGrassOutput, -100, 2100)
        gi = unreal.GrassInput()   # (the struct takes no constructor arguments in Python)
        gi.set_editor_property("name", "Meadow"); gi.set_editor_property("grass_type", lgt)
        out.set_editor_property("grass_types", [gi])
        MEL.connect_material_expressions(sat, "", out, "Meadow")
        state["grass_weight"], state["grass_out"] = sat, out   # U-29: ground_clip cuts the band's grass inside the core too
        state["landscape_grass"] = len(varieties)
        log(f"landscape grass: {len(varieties)} varieties ({lgt.get_path_name()}) on the open ground")
    except Exception:
        log("landscape grass FAILED: " + traceback.format_exc().replace(chr(10), " | ")[-600:])


def sand_mask(E, link, op, c1, ts, x, y):
    """SAND (cover B = 0.2: terrain-to-unreal's HROT surface "sand", CE-5503; the archipelago 2026-12-27): 1 at B 0.2, 0 by 0.12 / 0.28 -
    never the uncut meadow (B >= 0.5) nor plain ground (0)."""
    d = op(unreal.MaterialExpressionSubtract, ts, c1(0.2, x - 200, y + 60), x - 150, y, out_a="B")
    ab = E(unreal.MaterialExpressionAbs, x - 100, y); link(d, ab, "")
    sat = E(unreal.MaterialExpressionSaturate, x, y)
    link(op(unreal.MaterialExpressionSubtract, c1(1.0, x - 100, y + 60), op(unreal.MaterialExpressionMultiply, ab, c1(12.5, x - 100, y + 120), x - 50, y + 60), x - 25, y), sat, "")
    return sat


def textured_ground(m, E, link, op, lerp, c1, c2, c3, ts, steep, wp, noise, roads=None, dug=None, uv=None):
    """Pass 3: the real Megascans surfaces, placed by OUR cover mask (R forest, G water) and the slope; world-aligned, two scales of
    meadow mixed by a large noise so the tiling does not show. Returns (base colour, normal, roughness, AO) expressions."""
    A = JOB["assets"]
    xy = E(unreal.MaterialExpressionComponentMask, -2200, 800)
    for p_, v in (("r", True), ("g", True), ("b", False), ("a", False)): xy.set_editor_property(p_, v)
    link(wp, xy, "")
    def layer(key, tile_cm, x, y):
        uv = op(unreal.MaterialExpressionDivide, xy, c1(tile_cm, x - 200, y + 60), x - 100, y)
        out = {}
        for i, ch in enumerate(("B", "N", "ORM")):
            t = E(unreal.MaterialExpressionTextureSample, x, y + i * 140)
            t.set_editor_property("texture", unreal.load_asset(A[key][ch]))
            t.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL if ch == "N" else
                                  (unreal.MaterialSamplerType.SAMPLERTYPE_COLOR if ch == "B" else unreal.MaterialSamplerType.SAMPLERTYPE_MASKS))   # pass 3: ORM must be Masks
            t.set_editor_property("sampler_source", unreal.SamplerSourceMode.SSM_WRAP_WORLD_GROUP_SETTINGS)   # shared samplers: 16+ textures
            link(uv, t, "UVs"); out[ch] = t
        return out
    g1 = layer("grass", 300.0, -1800, -1400); g2 = layer("wildGrass", 400.0, -1800, -900)
    ff = layer("forestFloor", 350.0, -1800, -400)
    # steep ground: rock, or - a look option for a terrain whose only steep slopes are dug (look.py steepSurface) - the soil surface
    sk = JOB.get("steepSurface") or "rock"   # "rock" | "soil" | "forestFloor" (user 2026-12-18: the woods' soil is right for trench walls)
    rk = layer(sk, 350.0, -1800, 100) if sk != "rock" and A.get(sk) else layer("rock", 800.0, -1800, 100)
    soil = layer("soil", 350.0, -1800, 600) if A.get("soil") else None
    bf = layer("burntFloor", 350.0, -1800, 1100) if A.get("burntFloor") else None
    burnt_a = None
    if bf is not None:   # U-31: 1 - cover A (an RGB cover reads A = 1: burnt nowhere)
        burnt_a = E(unreal.MaterialExpressionOneMinus, -1300, 1100); link(ts, burnt_a, "", "A")
    road = layer("gravel", 250.0, -1800, 1100) if (A.get("gravel") and roads is not None) else None
    dirt = layer("dirt", 300.0, -1800, 1600) if (A.get("dirt") and roads is not None) else None
    # soil patches: a second, larger noise thresholded — bare earth breaking up the meadows (never in forest)
    n2 = E(unreal.MaterialExpressionNoise, -1400, 600)
    n2.set_editor_property("scale", 0.00012); n2.set_editor_property("output_min", 0.0); n2.set_editor_property("output_max", 1.0); n2.set_editor_property("levels", 4)
    link(wp, n2, "Position")
    soil_a = E(unreal.MaterialExpressionSaturate, -1100, 600)
    # pass 7: soil only on the highest noise (fewer, smaller patches) and at most 70 % (the meadow shows through)
    link(op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, n2, c1(0.76, -1300, 700), -1250, 600), c1(3.0, -1250, 720), -1150, 600), soil_a, "")
    soil_a = op(unreal.MaterialExpressionMultiply, soil_a, c1(0.7, -1100, 700), -1050, 600)
    sand_a = sand_mask(E, link, op, c1, ts, -1300, 1300)
    # the sand's look: the soil surface paled to a beach (no sand surface among the installed Megascans), its grain and normal kept
    sand = ({"B": op(unreal.MaterialExpressionMultiply, soil["B"], c3((2.5, 2.3, 1.8), -1350, 1450), -1250, 1450), "N": soil["N"], "ORM": soil["ORM"]}
            if soil is not None else {"B": c3((0.62, 0.55, 0.42), -1250, 1450), "N": None, "ORM": None})
    meadow_tint = c3((0.82, 1.0, 0.72), -1300, -1250)   # the Megascans grass reads dry from the air: pulled toward green
    # the uncut meadow: on where cover B > 0.25; its patch value (B - 0.5) * 2 picks a tint between lush (darker, greener) and straw
    meadow_on = E(unreal.MaterialExpressionSaturate, -1300, -1500)
    link(op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, ts, c1(0.25, -1500, -1450), -1450, -1500, out_a="B"),
            c1(8.0, -1450, -1420), -1400, -1500), meadow_on, "")
    patch_v = E(unreal.MaterialExpressionSaturate, -1300, -1600)
    link(op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, ts, c1(0.5, -1500, -1650), -1450, -1600, out_a="B"),
            c1(2.0, -1450, -1620), -1400, -1600), patch_v, "")
    meadow_patch = lerp(c3((0.48, 0.64, 0.36), -1250, -1700), c3((1.55, 1.25, 0.55), -1250, -1650), patch_v, -1200, -1650)
    def mix(a_, b_, alpha, ch, x, y, out_alpha=""):
        return lerp(a_[ch] if isinstance(a_, dict) else a_, b_[ch] if isinstance(b_, dict) else b_, alpha, x, y, out_alpha)
    res = {}
    for k, ch in enumerate(("B", "N", "ORM")):
        y = -1200 + k * 500
        v = mix(g1, g2, noise, ch, -1200, y)
        if ch == "B": v = op(unreal.MaterialExpressionMultiply, v, meadow_tint, -1150, y + 60)
        if ch == "B":   # the uncut meadow (cover B, 128..255 = its patch field): straw-dry vs dark lush blotches, seen from the air
            v = lerp(v, op(unreal.MaterialExpressionMultiply, v, meadow_patch, -1130, y + 120), meadow_on, -1120, y)
        if soil is not None: v = mix(v, soil, soil_a, ch, -1100, y)
        if sand[ch] is not None: v = mix(v, sand, sand_a, ch, -1080, y)
        v = mix(v, ff, ts, ch, -1000, y, out_alpha="R")
        if bf is not None: v = mix(v, bf, burnt_a, ch, -900, y)   # U-31: a burnt wood's floor (cover A = 255 - burnt)
        v = mix(v, rk, steep, ch, -800, y)
        if dirt is not None:   # tracks, paths: dirt (G)
            v = mix(v, dirt, roads, ch, -700, y, out_alpha="G")
        if road is not None:   # streets: dark, fine gravel = asphalt-like (R)
            rv = road[ch]
            if ch == "B": rv = op(unreal.MaterialExpressionMultiply, rv, c1(0.28, -700, y + 80), -680, y + 40)
            v = mix(v, rv, roads, ch, -650, y, out_alpha="R")
        res[ch] = v
    if dug is not None:   # U-21: HROT's dug soil (a trench, a foxhole, a crater's bowl) - fresh earth: the soil layer darkened and browned, else a brown
        for k, ch in enumerate(("B", "N", "ORM")):
            dv = soil[ch] if soil is not None else (c3((0.20, 0.13, 0.07), -560, -1250) if ch == "B" else None)
            if dv is None: continue
            if ch == "B": dv = op(unreal.MaterialExpressionMultiply, dv, c3((0.62, 0.50, 0.40), -580, -1300 + k * 40), -560, -1290 + k * 40)
            res[ch] = lerp(res[ch], dv, dug, -540, -1200 + k * 500)
    sea = JOB.get("seaBedLevelCm")   # b17 (user 2026-12-25, sparse-sea-mini: "the sea bed ... not covered with water is blueish", "the cliff looks half blue"):
    # a level drawn UNDER a water sheet - the bed is wet sand (the sheet is the water), and wet only BELOW the sheet's surface, by the pixel's height
    water = c3((0.05, 0.045, 0.035) if sea is not None else (0.02, 0.05, 0.06), -800, 900)
    # U-40 (user 2026-12-21: "some brown rock texture would help there"): a steep face inside the water mask is a bank, not water - its rock shows
    dry = E(unreal.MaterialExpressionOneMinus, -800, 1000); link(steep, dry, "")
    wet = op(unreal.MaterialExpressionMultiply, ts, dry, -650, 950, out_a="G")
    if sea is not None and uv is not None:   # ⭐ U-59 (2026-12-27, arch-peleliu: HROT's band past a sea edge is now the sea bed, CE-5505): OUTSIDE the cover
        # map (the band, a sparse terrain's outer beyond it) the bed is wet wherever it is under the sheet - the clamped edge pixel of the water mask is
        # not the sea there (the band drew as a green meadow under clear water)
        d_ = E(unreal.MaterialExpressionAbs, -900, 1250); link(op(unreal.MaterialExpressionSubtract, uv, c2(0.5, 0.5, -1000, 1300), -950, 1250), d_, "")
        dx = E(unreal.MaterialExpressionComponentMask, -850, 1250); dy = E(unreal.MaterialExpressionComponentMask, -850, 1300)
        for e_, ch in ((dx, "r"), (dy, "g")):
            for p_ in ("r", "g", "b", "a"): e_.set_editor_property(p_, p_ == ch)
            link(d_, e_, "")
        outside = E(unreal.MaterialExpressionSaturate, -700, 1250)
        link(op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, op(unreal.MaterialExpressionMax, dx, dy, -800, 1250), c1(0.5, -800, 1300), -750, 1250),
                c1(10000.0, -750, 1300), -720, 1250), outside, "")
        wet = op(unreal.MaterialExpressionMax, wet, op(unreal.MaterialExpressionMultiply, outside, dry, -650, 1250), -600, 950)
    if sea is not None:
        wz = E(unreal.MaterialExpressionComponentMask, -800, 1100)
        for p_, v in (("r", False), ("g", False), ("b", True), ("a", False)): wz.set_editor_property(p_, v)
        link(wp, wz, "")
        below = E(unreal.MaterialExpressionSaturate, -600, 1100)   # 1 under the surface, 0 from 10 cm above it
        link(op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, c1(float(sea) + 10.0, -800, 1150), wz, -700, 1100), c1(0.1, -700, 1150), -650, 1100), below, "")
        wet = op(unreal.MaterialExpressionMultiply, wet, below, -550, 1000)
    res["B"] = lerp(res["B"], water, wet, -600, -1200)
    rough = E(unreal.MaterialExpressionComponentMask, -600, -200)
    for p_, v in (("r", False), ("g", True), ("b", False), ("a", False)): rough.set_editor_property(p_, v)
    link(res["ORM"], rough, "")
    ao = E(unreal.MaterialExpressionComponentMask, -600, -100)
    for p_, v in (("r", True), ("g", False), ("b", False), ("a", False)): ao.set_editor_property(p_, v)
    link(res["ORM"], ao, "")
    rough_w = lerp(rough, c1(0.35 if sea is not None else 0.05, -600, 0), wet, -400, -200)   # b17: a wet bed, not a mirror
    return res["B"], res["N"], rough_w, ao


def tree_material():
    path = JOB.get("treeMaterial")
    if path: return unreal.load_asset(path)
    m = fresh_asset("/Game/Hrot", "M_HrotTreePlaceholder", unreal.Material, unreal.MaterialFactoryNew())
    c = MEL.create_material_expression(m, unreal.MaterialExpressionConstant3Vector, -300, 0)
    c.set_editor_property("constant", unreal.LinearColor(0.035, 0.075, 0.025, 1.0))
    MEL.connect_material_property(c, "", unreal.MaterialProperty.MP_BASE_COLOR)
    r = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -300, 120); r.set_editor_property("r", 0.85)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.recompile_material(m)
    return m


JUNGLE_LEAVES = "/Game/Hrot/Flora/M_HrotJungleLeaves"


def _sampler_for(tex):
    """the sampler type a texture needs (a wrong one fails the material's compile)"""
    c = tex.get_editor_property("compression_settings"); srgb = tex.get_editor_property("srgb"); S = unreal.MaterialSamplerType
    if c == unreal.TextureCompressionSettings.TC_NORMALMAP: return S.SAMPLERTYPE_NORMAL
    if c == unreal.TextureCompressionSettings.TC_MASKS: return S.SAMPLERTYPE_MASKS
    if c in (unreal.TextureCompressionSettings.TC_GRAYSCALE, unreal.TextureCompressionSettings.TC_ALPHA):
        return S.SAMPLERTYPE_GRAYSCALE if srgb else S.SAMPLERTYPE_LINEAR_GRAYSCALE
    return S.SAMPLERTYPE_COLOR if srgb else S.SAMPLERTYPE_LINEAR_COLOR


def jungle_leaves(tex_folder):
    """U-65 (user 2026-12-28: "the island vegetation (the trees, not the palms) is very light green almost light gray - not looking like saturated
    green tropical vegetation"): the pack's jacaranda leaves are a plain DefaultLit texture (no parameters) of a pale, grey-green feathery leaf, and
    the sky's sheen on it reads grey. ⇒ our own leaf material on the SAME textures: the leaf's lightness kept, its hue pulled to a deep tropical green
    (HrotLeafTint x HrotLeafMix), lit as foliage (light through the leaves), rougher, less specular. Built once; delete it to rebuild."""
    if unreal.EditorAssetLibrary.does_asset_exist(JUNGLE_LEAVES): return unreal.load_asset(JUNGLE_LEAVES)
    folder, name = JUNGLE_LEAVES.rsplit("/", 1)
    m = ASSETS.create_asset(name, folder, unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_TWO_SIDED_FOLIAGE)
    m.set_editor_property("two_sided", True)
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def tex(stem, x, y):
        t = unreal.load_asset(f"{tex_folder}/{stem}"); s = E(unreal.MaterialExpressionTextureSample, x, y)
        s.set_editor_property("texture", t); s.set_editor_property("sampler_type", _sampler_for(t)); return s
    def op(cls, a, b, x, y, oa="", ob="", pa="A", pb="B"):
        e = E(cls, x, y); MEL.connect_material_expressions(a, oa, e, pa); MEL.connect_material_expressions(b, ob, e, pb); return e
    def const(v, x, y):
        c = E(unreal.MaterialExpressionConstant, x, y); c.set_editor_property("r", v); return c
    diff = tex("jacaranda_tree_leaves_diff_2k", -1400, 0)
    luma = E(unreal.MaterialExpressionConstant3Vector, -1400, 260); luma.set_editor_property("constant", unreal.LinearColor(0.30, 0.59, 0.11, 1))
    lum = op(unreal.MaterialExpressionDotProduct, diff, luma, -1150, 100, "RGB")
    tint = E(unreal.MaterialExpressionVectorParameter, -1150, 300)
    tint.set_editor_property("parameter_name", "HrotLeafTint"); tint.set_editor_property("default_value", unreal.LinearColor(0.40, 0.85, 0.20, 1))
    green = op(unreal.MaterialExpressionMultiply, lum, tint, -900, 150, "", "RGB")
    mix = E(unreal.MaterialExpressionScalarParameter, -900, 350); mix.set_editor_property("parameter_name", "HrotLeafMix"); mix.set_editor_property("default_value", 0.85)
    base = E(unreal.MaterialExpressionLinearInterpolate, -650, 100)
    MEL.connect_material_expressions(diff, "RGB", base, "A"); MEL.connect_material_expressions(green, "", base, "B"); MEL.connect_material_expressions(mix, "", base, "Alpha")
    MEL.connect_material_property(base, "", unreal.MaterialProperty.MP_BASE_COLOR)
    sss = op(unreal.MaterialExpressionMultiply, base, const(0.8, -650, 300), -400, 250)   # light through the leaf: the same green, a little darker
    MEL.connect_material_property(sss, "", unreal.MaterialProperty.MP_SUBSURFACE_COLOR)
    alpha = tex("jacaranda_tree_leaves_alpha_2k", -1400, 600)
    MEL.connect_material_property(alpha, "R", unreal.MaterialProperty.MP_OPACITY_MASK)
    nrm = tex("jacaranda_tree_leaves_nor_gl_2k", -1400, 900)
    MEL.connect_material_property(nrm, "RGB", unreal.MaterialProperty.MP_NORMAL)
    rough = tex("jacaranda_tree_leaves_rough_2k", -1400, 1200)
    r2 = E(unreal.MaterialExpressionLinearInterpolate, -900, 1200)   # rougher: the sky's sheen on the leaves read grey
    MEL.connect_material_expressions(rough, "R", r2, "A"); MEL.connect_material_expressions(const(1.0, -1150, 1300), "", r2, "B")
    MEL.connect_material_expressions(const(0.4, -1150, 1400), "", r2, "Alpha")
    MEL.connect_material_property(r2, "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.connect_material_property(const(0.3, -650, 1400), "", unreal.MaterialProperty.MP_SPECULAR)
    for f in ("MATUSAGE_INSTANCED_STATIC_MESHES", "MATUSAGE_NANITE"):
        try: MEL.set_material_usage(m, getattr(unreal.MaterialUsage, f))
        except Exception as e: log(f"leaves: usage {f}: {e}")
    MEL.recompile_material(m)
    unreal.EditorAssetLibrary.save_loaded_asset(m, False)
    log("leaves: M_HrotJungleLeaves built")
    return m


def leaf_override(actor, mesh):
    """U-65: our leaf material on a jacaranda's leaf slot (the scatter sets slot 0 only, and that is the branches)"""
    if "jacaranda" not in mesh.get_name().lower(): return
    slots = [i for i, s in enumerate(mesh.get_editor_property("static_materials"))
             if s.get_editor_property("material_interface") and "leaves" in s.get_editor_property("material_interface").get_name().lower()]
    if not slots: log("leaves: no leaf slot on " + mesh.get_name()); return
    tex_folder = mesh.get_path_name().split("/Meshes/")[0] + "/Textures"
    m = jungle_leaves(tex_folder)
    for c in actor.get_components_by_class(unreal.InstancedStaticMeshComponent):
        for i in slots: c.set_material(i, m)
    log(f"leaves: {mesh.get_name()} slot(s) {slots} -> M_HrotJungleLeaves")


def step_trees():
    trees = (JOB.get("assets") or {}).get("trees") or []
    if trees and not JOB.get("treeMesh"):
        # the scatter split round-robin into one file per variant (each its own instanced mesh)
        data = open(JOB["trees"], "rb").read(); rec = 24; n = len(data) // rec; k = len(trees)
        total = 0
        for i, path in enumerate(trees):
            part = b"".join(data[j * rec:(j + 1) * rec] for j in range(i, n, k))
            fn = JOB["trees"][:-4] + f".v{i}.bin"
            open(fn, "wb").write(part)
            mesh = unreal.load_asset(path)
            a = unreal.HrotTerrainLibrary.scatter_instances(fn, mesh, None, f"Trees_{i}", 800000.0, unreal.Vector(1, 1, 1), 0.0)
            if not a: raise RuntimeError("ScatterInstances failed: " + path)
            leaf_override(a, mesh)
            total += len(part) // rec
        log(f"trees: {total} in {k} variants")
        return
    mesh = unreal.load_asset(JOB.get("treeMesh") or "/Engine/BasicShapes/Cone")
    placeholder = not JOB.get("treeMesh")
    scale = unreal.Vector(5.5, 5.5, 13.0) if placeholder else unreal.Vector(1, 1, 1)
    a = unreal.HrotTerrainLibrary.scatter_instances(JOB["trees"], mesh, tree_material(), "Trees", 800000.0, scale, 50.0 if placeholder else 0.0)
    if not a: raise RuntimeError("ScatterInstances failed")
    log("trees scattered" + (" (placeholder cones)" if placeholder else ""))


def flat_material(name, rgb, rough, two_sided=True):
    m = fresh_asset("/Game/Hrot", name, unreal.Material, unreal.MaterialFactoryNew())
    c = MEL.create_material_expression(m, unreal.MaterialExpressionConstant3Vector, -300, 0)
    c.set_editor_property("constant", unreal.LinearColor(*rgb, 1.0))
    MEL.connect_material_property(c, "", unreal.MaterialProperty.MP_BASE_COLOR)
    r = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -300, 120); r.set_editor_property("r", rough)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    m.set_editor_property("two_sided", two_sided)
    MEL.recompile_material(m)
    return m


def step_buildings():
    """UL-11: OUR building shapes (the exporter's mesh tiles) — walls and roofs as placeholders until facade / roof materials arrive."""
    spec = JOB.get("buildingMeshes")
    if not spec: return
    A = JOB.get("assets") or {}
    def two_sided_instance(name, parent_path):
        if unreal.EditorAssetLibrary.does_asset_exist(asset_path("/Game/Hrot", name)):   # U-20: SHARED by every terrain - kept (git checks them out read-only)
            return unreal.load_asset(asset_path("/Game/Hrot", name))
        mi = fresh_asset("/Game/Hrot", name, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
        mi.set_editor_property("parent", unreal.load_asset(parent_path))
        o = mi.get_editor_property("base_property_overrides")
        o.set_editor_property("override_two_sided", True); o.set_editor_property("two_sided", True)
        mi.set_editor_property("base_property_overrides", o)
        return mi
    def flat_or_kept(name, rgb, rough):
        if unreal.EditorAssetLibrary.does_asset_exist(asset_path("/Game/Hrot", name)): return unreal.load_asset(asset_path("/Game/Hrot", name))
        return flat_material(name, rgb, rough)
    def surface_or(key, fallback_rgb, name):
        return two_sided_instance("MI_Hrot_" + name, A[key]["MI"]) if A.get(key) else flat_material("M_Hrot_" + name, fallback_rgb, 0.85)
    # the slots of terrain_look.py: plaster, old plaster, brick, red roof, dark roof, glass, frame, door
    mats = [surface_or("plaster", (0.55, 0.51, 0.45), "Plaster"), surface_or("oldPlaster", (0.50, 0.47, 0.42), "OldPlaster"),
            surface_or("brick", (0.36, 0.16, 0.11), "Brick"), surface_or("roofTiles", (0.30, 0.10, 0.06), "RoofRed"),
            surface_or("roofDark", (0.16, 0.12, 0.10), "RoofDark"), flat_or_kept("M_HrotGlass", (0.34, 0.40, 0.44), 0.04),
            flat_or_kept("M_HrotFrame", (0.75, 0.74, 0.70), 0.6), surface_or("wood", (0.25, 0.15, 0.08), "Door")]
    n = 0
    for t in spec["tiles"]:
        a = unreal.HrotTerrainLibrary.build_mesh(os.path.join(JOB["exportDir"], t["file"]).replace("\\", "/"),
                                                 f"/Game/Hrot/Buildings/SM_{JOB['terrain'].replace('-', '_')}_{'walls_' if t.get('walls') else ''}{t['tile'][0]}_{t['tile'][1]}",
                                                 mats, unreal.Vector(*t["locationCm"]), f"{'Walls' if t.get('walls') else 'Buildings'}_{t['tile'][0]}_{t['tile'][1]}")
        # (a free-standing wall tile shares its tile's coordinates with the houses' tile: its own asset and actor, or it REPLACES the houses)
        if a: n += t["buildings"]
    log(f"buildings: {n} shapes in {len(spec['tiles'])} tiles")


# U-60 the tropical floor (look option "flora": "tropical"): the pack's ferns are 0.3-0.4 m (to 0.6-0.9 m), the leather fern 0.1-0.5 m, the zamia
# 0.4-0.7 m - the specific names FIRST (the first fragment found in the path wins: "Fern" alone would shrink them all to 0.7)
PLANT_SCALE = {"E11_Fern": 2.0, "Leather_Fern": 1.4, "Zamia_Palm": 1.2, "Rough_Meadow_Grass": 0.5, "Tall_Grass": 0.55, "Fern": 0.7}


# an uncut MEADOW (look "tall-grass", cqb-village-green 2026-12-11: "It shouldn't look like a golf court") stands higher than the cut
# grass round the cameras: knee to thigh high
MEADOW_SCALE = {"Rough_Meadow_Grass": 0.8, "Tall_Grass": 1.0, "Wild_Grass": 1.6}


def scatter_split(bin_path, meshes, label, cull_cm, scale=None):
    # live 2026-11-25 (Stechovice): the Megascans meadow grass is up to 1.7 m tall and the tall grass / ferns about 1 m - drawn at full size it stood
    # as high as a soldier ("the grass is giant"); scaled to knee / waist height (PLANT_SCALE). The short wild grass keeps its size.
    return _scatter().scatter_split(bin_path, meshes, label, cull_cm, PLANT_SCALE if scale is None else scale)


def _scatter():
    import sys
    sys.path.insert(0, os.path.dirname(_scatter.__code__.co_filename))   # no __file__ under -ExecutePythonScript
    import hrot_scatter
    return hrot_scatter


def road_material():
    """The road surface: our roads mask decides it per pixel — dirt where the mask's G (tracks, paths), dark fine gravel (asphalt-like)
    elsewhere — so the ONE mesh of lane ribbons (Sim.Scene builds tracks and streets alike) reads right everywhere."""
    A = JOB.get("assets") or {}
    m = fresh_asset("/Game/Hrot", tname("M_HrotRoad"), unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("two_sided", True)
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    def c1(v, x, y):
        e = E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", v); return e
    def c2(a, b, x, y):
        e = E(unreal.MaterialExpressionConstant2Vector, x, y); e.set_editor_property("r", a); e.set_editor_property("g", b); return e
    def op(cls, a, b, x, y, oa="", ob=""):
        e = E(cls, x, y); link(a, e, "A", oa); link(b, e, "B", ob); return e
    wp = E(unreal.MaterialExpressionWorldPosition, -1600, 0)
    xy = E(unreal.MaterialExpressionComponentMask, -1400, 0)
    for p_, v in (("r", True), ("g", True), ("b", False), ("a", False)): xy.set_editor_property(p_, v)
    link(wp, xy, "")
    mask = JOB["mask"]
    uvm = op(unreal.MaterialExpressionDivide, op(unreal.MaterialExpressionSubtract, xy, c2(*mask["northWestCm"], -1400, 120), -1200, 0), c2(*mask["extentCm"], -1200, 160), -1000, 0)
    rs = E(unreal.MaterialExpressionTextureSample, -800, 0)
    rs.set_editor_property("texture", state["roads_tex"]); rs.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR)
    link(uvm, rs, "UVs")
    alpha = E(unreal.MaterialExpressionSaturate, -600, 0)
    link(op(unreal.MaterialExpressionSubtract, rs, rs, -700, 0, "G", "R"), alpha, "")
    def tex(key, ch, tile_cm, x, y):
        uv = op(unreal.MaterialExpressionDivide, xy, c1(tile_cm, x - 200, y + 60), x - 100, y)
        t = E(unreal.MaterialExpressionTextureSample, x, y)
        t.set_editor_property("texture", unreal.load_asset(A[key][ch]))
        t.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL if ch == "N" else
                              (unreal.MaterialSamplerType.SAMPLERTYPE_COLOR if ch == "B" else unreal.MaterialSamplerType.SAMPLERTYPE_MASKS))
        link(uv, t, "UVs"); return t
    out = {}
    for k, ch in enumerate(("B", "N", "ORM")):
        g = tex("gravel", ch, 200.0, -400, -600 + k * 400); d = tex("dirt", ch, 300.0, -400, -400 + k * 400)
        if ch == "B": g = op(unreal.MaterialExpressionMultiply, g, c1(0.26, -300, -500), -250, -600)
        e = E(unreal.MaterialExpressionLinearInterpolate, -100, -600 + k * 400)
        link(g, e, "A"); link(d, e, "B"); link(alpha, e, "Alpha")
        out[ch] = e
    MEL.connect_material_property(out["B"], "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(out["N"], "", unreal.MaterialProperty.MP_NORMAL)
    rough = E(unreal.MaterialExpressionComponentMask, 100, 200)
    for p_, v in (("r", False), ("g", True), ("b", False), ("a", False)): rough.set_editor_property(p_, v)
    link(out["ORM"], rough, "")
    MEL.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.recompile_material(m)
    return m


def step_roads():
    """UL-14: HROT's OWN road scene (`hrot-ig-export roads` → TrafficRoadScene, SumoSharp's Sim.Scene): lane ribbons, junction fills, sidewalks,
    lane markings, crosswalks — the geometry HROT's 3-D map draws, laid on our ground."""
    spec = JOB.get("roadMeshes")
    A = JOB.get("assets") or {}
    if not spec or not state.get("roads_tex") or not (A.get("gravel") and A.get("dirt")): return
    road = road_material()
    paint = flat_material("M_HrotRoadPaint", (0.82, 0.82, 0.80), 0.55)
    walk = two_sided_instance_of(A["gravel"]["MI"], "MI_HrotSidewalk") if A.get("gravel") else road
    by_kind = {"Asphalt": road, "Junction": road, "Sidewalk": walk, "LaneMarking": paint, "Crosswalk": paint}
    n = 0
    for t in spec["tiles"]:
        mat = by_kind.get(t["kind"], road)
        a = unreal.HrotTerrainLibrary.build_mesh(os.path.join(JOB["roadMeshDir"], t["file"]).replace("\\", "/"),
                                                 f"/Game/Hrot/Roads/SM_{JOB['terrain'].replace('-', '_')}_{t['kind']}_{t['tile'][0]}_{t['tile'][1]}",
                                                 [mat], unreal.Vector(*t["locationCm"]), f"Road_{t['kind']}_{t['tile'][0]}_{t['tile'][1]}")
        if a: n += t["triangles"]
    log(f"roads: HROT's road scene, {len(spec['tiles'])} tiles, {n} triangles ({', '.join(f'{k} {v}' for k, v in spec['triangles'].items())})")


def step_bridges():
    """CE-11063: HROT's OSM bridge decks (hrot_bridge_mesh.py beside the export) - the same code hrot_add_bridges.py runs on an existing level."""
    import sys
    sys.path.insert(0, os.path.dirname(step_bridges.__code__.co_filename))   # no __file__ under -ExecutePythonScript
    import hrot_add_bridges
    hrot_add_bridges.bridges_into(JOB["exportDir"], JOB["terrain"], log)


def roof_material():
    """U-30: the terrain's ground-matching roof material - ONE implementation, hrot_add_parts.roof_material (also built alone for every terrain)."""
    import sys
    sys.path.insert(0, os.path.dirname(roof_material.__code__.co_filename))
    import hrot_add_parts
    return hrot_add_parts.roof_material(JOB["terrain"], JOB["mask"], JOB.get("assets") or {}, log)


def step_parts():
    """CE-13041 (U-30): the terrain's DERIVED parts - trench boards, thin roofs, nets (hrot_parts_mesh.py from `hrot-ig-export parts`, the list
    a live image generator receives) - the same code hrot_add_parts.py runs on an existing level."""
    import sys
    sys.path.insert(0, os.path.dirname(step_parts.__code__.co_filename))
    import hrot_add_parts
    A = JOB.get("assets") or {}
    # the floor: the woods' forest-floor surface (user 2026-12-18: "the soil used in woods is exactly right for trench walls and the board floor");
    # else hrot_add_parts' dark matte soil - never a lit surface a soldier stands out on
    floor = two_sided_instance_of(A["forestFloor"]["MI"], "MI_HrotTrenchFloor") if A.get("forestFloor") else None
    # the thin roof (HROT "branches" = branches or a camouflage net, VT-6): CUT BRANCHES - the woods' leaf-litter surface (user 2026-12-19: the
    # pale camouflage fabric stood out on the soil, "lets try 3"); the look option {"roof": "camo"} draws it in the camouflage fabric instead
    if JOB.get("roof") == "camo" and A.get("camoFabric"):
        roof = two_sided_instance_of(A["camoFabric"], "MI_HrotCamoRoof")
    else:   # the ground's own look under it, by world position (roof_material); the leaf-litter instance where that cannot be built
        roof = roof_material() or (two_sided_instance_of(A["forestFloor"]["MI"], "MI_HrotBranchRoof") if A.get("forestFloor") else None)
    # a roof in the OPEN (hrot_parts_mesh slot 4) takes the meadow's look, so a dugout in a field is not a brown sheet on the grass
    roof_open = roof   # the roof material reads the ground itself (woods vs open) - one material for both slots
    hrot_add_parts.parts_into(JOB["exportDir"], JOB["terrain"], log, floor=floor, roof=roof, roof_open=roof_open)


def step_burnt():
    """U-31 (user 2026-12-18 "burnt wood / tree line"): a burnt wood's standing dead trees, trunks and stumps at HROT's own density, and lying logs
    (terrain-to-unreal's <name>.burnt-*.bin / .burntlogs.bin) - hrot_add_burnt.burnt_into, the same code that re-lays them in an existing level."""
    import sys
    sys.path.insert(0, os.path.dirname(step_burnt.__code__.co_filename))   # no __file__ under -ExecutePythonScript
    import hrot_add_burnt
    hrot_add_burnt.burnt_into(JOB, JOB.get("assets") or {}, log)


def step_furniture():
    """U-24: furniture along the houses' inside walls (scripts/terrain_furniture.py beside the export) - Unreal only; the same code
    hrot_add_furniture.py runs on an existing level."""
    import sys
    sys.path.insert(0, os.path.dirname(step_furniture.__code__.co_filename))   # no __file__ under -ExecutePythonScript
    import hrot_add_furniture
    hrot_add_furniture.furniture_into(JOB["exportDir"], JOB["terrain"], log)


def two_sided_instance_of(parent_path, name):
    mi = fresh_asset("/Game/Hrot", name, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    mi.set_editor_property("parent", unreal.load_asset(parent_path))
    o = mi.get_editor_property("base_property_overrides")
    o.set_editor_property("override_two_sided", True); o.set_editor_property("two_sided", True)
    mi.set_editor_property("base_property_overrides", o)
    return mi


def scatter_to_height(bin_path, meshes, label, cull_cm):
    return _scatter().scatter_to_height(bin_path, meshes, label, cull_cm)


def step_lone_trees():
    A = JOB.get("assets") or {}
    msg = []
    if A.get("loneTrees") and JOB.get("loneTrees") and os.path.exists(JOB["loneTrees"]):
        msg.append(f"{scatter_to_height(JOB['loneTrees'], A['loneTrees'], 'LoneTrees', 800000.0)} lone trees")
    if A.get("shrubs") and JOB.get("shrubs") and os.path.exists(JOB["shrubs"]):
        msg.append(f"{scatter_to_height(JOB['shrubs'], A['shrubs'], 'Shrubs', 30000.0)} shrubs")
    log("park / street greenery: " + (", ".join(msg) or "none"))


def step_grass():
    A = JOB.get("assets") or {}
    msg = []
    if state.get("landscape_grass"): msg.append(f"meadow grass by the landscape ({state['landscape_grass']} varieties), no scattered clumps")
    elif A.get("grassMeshes") and JOB.get("grass") and os.path.exists(JOB["grass"]):
        msg.append(f"{scatter_split(JOB['grass'], A['grassMeshes'], 'Grass', 9000.0)} grass clumps ({len(A['grassMeshes'])} meshes)")
    if A.get("tallGrassMeshes") and JOB.get("tallGrass") and os.path.exists(JOB["tallGrass"]):
        msg.append(f"{scatter_split(JOB['tallGrass'], A['tallGrassMeshes'], 'TallGrass', 15000.0, MEADOW_SCALE)} tall-grass clumps")
    if A.get("fernMeshes") and JOB.get("ferns") and os.path.exists(JOB["ferns"]):
        msg.append(f"{scatter_split(JOB['ferns'], A['fernMeshes'], 'Ferns', 12000.0)} ferns")
    log("ground cover: " + (", ".join(msg) or "none (no plant assets)"))


def step_shots():
    state["queue"] = list(JOB["views"])
    state["first"] = True


def shoot_next():
    """One view per call: place a camera, let Lumen and streaming settle, take the shot, wait for the file."""
    if state.get("pending"):
        path, t = state["pending"]
        if os.path.exists(path) and os.path.getsize(path) > 0:
            R["shots"].append(path); log(f"shot {os.path.basename(path)}"); state["pending"] = None
        elif time.time() - t > 120:
            R["shots"].append(None); log(f"shot timed out: {path}"); state["pending"] = None
        return True
    if not state.get("queue"): return False
    if time.time() < state["wait_until"]: return True
    if not state.get("camera_for"):
        v = state["queue"][0]
        cam = spawn(unreal.CameraActor, tuple(v["unreal"]["locationCm"]), (v["unreal"]["pitch"], v["unreal"]["yaw"], 0), "View_" + v["name"])
        cam.camera_component.set_editor_property("field_of_view", 60.0)
        ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
        ues.set_level_viewport_camera_info(cam.get_actor_location(), cam.get_actor_rotation())
        state["camera_for"] = (v, cam)
        state["wait_until"] = time.time() + (JOB.get("settleSeconds", 20) * (2 if state.get("first") else 1))
        state["first"] = False
        return True
    v, cam = state.pop("camera_for")
    state["queue"].pop(0)
    path = os.path.join(JOB["shots"], f"{JOB['terrain']}-{v['name']}.png").replace("\\", "/")
    if os.path.exists(path): os.remove(path)
    unreal.AutomationLibrary.take_high_res_screenshot(JOB.get("width", 1920), JOB.get("height", 1080), path, cam)
    state["pending"] = (path, time.time())
    return True


def step_save():
    """The map AND every asset this run made (the ground material, the masks, the building meshes, the material instances) — pass 6
    saved only the map, so the level opened later in the editor fell back to older copies (the user saw no roads, no grass)."""
    unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).save_current_level()
    ok = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
    log(f"saved the map and every new asset ({'ok' if ok else 'some packages FAILED to save'})")


def step_open():
    """`"only": "ground_material"` (U-40, 2026-12-21): an EXISTING look level - its landscapes (labelled <terrain> and <terrain>-band) are found, so
    the ground material alone is rebuilt from the same recipe and re-assigned; nothing else in the level is touched"""
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    if not les.load_level(JOB["level"]): raise RuntimeError("load_level failed: " + JOB["level"])
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    by = {a.get_actor_label(): a for a in eas.get_all_level_actors() if isinstance(a, unreal.Landscape)}
    gs = grounds(JOB["unreal"], JOB["terrain"])
    missing = [g[0] for g in gs if g[0] not in by]
    if missing: raise RuntimeError(f"no landscape labelled {missing} (found {sorted(by)})")
    state["grounds"] = [(label, by[label], keep, holes) for label, _, keep, holes in gs]
    state["landscape"] = state["grounds"][0][1]
    state["band"] = state["grounds"][1][1] if len(gs) > 1 else None
    log(f"opened {JOB['level']}: landscapes " + ", ".join(g[0] for g in gs))


STEPS = [step_level, step_ground, step_sky, step_ground_material, step_trees, step_burnt, step_lone_trees, step_buildings, step_furniture, step_bridges, step_parts, step_roads, step_grass, step_shots, None, step_save]
if JOB.get("only") == "ground_material": STEPS = [step_open, step_ground_material, step_save]


def tick(dt):
    if state["busy"]: return
    try:
        state["busy"] = True
        if state["step"] < len(STEPS) and STEPS[state["step"]] is None:   # the shots run over many ticks
            if shoot_next(): return
            state["step"] += 1; return
        if state["step"] >= len(STEPS):
            finish(True); return
        s = STEPS[state["step"]]; state["step"] += 1
        s()
    except Exception:
        state["step"] = len(STEPS) + 1
        finish(False, traceback.format_exc())
    finally:
        state["busy"] = False


unreal.EditorPythonScripting.set_keep_python_script_alive(True)   # F-1
state["handle"] = unreal.register_slate_post_tick_callback(tick)
