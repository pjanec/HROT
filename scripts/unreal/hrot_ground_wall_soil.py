# U-38 (docs/designs/IG/DRAFT_Unreal_Image_Generator.md "U-38"): the WALLS of HROT's dug ground (a trench, a pit) draw as soil, not as the
# grass they were cut from - user 2026-12-20: "the sides have the same material as the floor, meaning the soil, something brown. And only at the
# very top they are blending into the surface material." The ground change's R (the change of height, m, interpolated per pixel down a wall)
# decides it: ground lowered more than 10 cm is soil, fully at 40 cm; the dug soil HROT sends (G) still counts. Look only - HROT's data is
# unchanged. ONE implementation for both callers: hrot_look.py (a new level) and hrot_ground_change_material.py (an existing level's material).
import unreal

MEL = unreal.MaterialEditingLibrary
MARK = "HrotGcWallSoil"   # a marker parameter (default 1): the rule's strength, and "already added"


def _exprs(m):
    try: return list(MEL.get_material_expressions(m)) if hasattr(MEL, "get_material_expressions") else list(m.get_editor_property("expressions"))
    except Exception: return []


def add_wall_soil(m, log=print):
    """wires max(the dug soil, the dug depth's soil) into the ground change's soil Saturate; False when already there or no ground change"""
    if MARK in [str(n) for n in MEL.get_scalar_parameter_names(m)]: return False
    ex = _exprs(m)
    samples = [e for e in ex if isinstance(e, unreal.MaterialExpressionTextureSampleParameter2D) and str(e.get_editor_property("parameter_name")) == "HrotGroundChange"]
    if not samples: log(f"{m.get_name()}: no ground change - no wall soil"); return False
    def is_mask(e, pins, src):
        return isinstance(e, unreal.MaterialExpressionComponentMask) and all(bool(e.get_editor_property(p)) == (p in pins) for p in "rgba") \
            and any(i is src for i in MEL.get_inputs_for_material_expression(m, e))
    # the soil sample: the HrotGroundChange sample whose G mask feeds (directly or through one Multiply) a Saturate
    target = None
    for s in samples:
        gm = [e for e in ex if is_mask(e, "g", s)]
        for sat in [e for e in ex if isinstance(e, unreal.MaterialExpressionSaturate)]:
            ins = list(MEL.get_inputs_for_material_expression(m, sat))
            src = ins[0] if ins else None
            if src is None: continue
            if any(src is g for g in gm) or (isinstance(src, unreal.MaterialExpressionMultiply) and any(any(i is g for i in MEL.get_inputs_for_material_expression(m, src)) for g in gm)):
                target = (s, sat, src); break
        if target: break
    if not target: raise RuntimeError("no Saturate fed by the ground change's G (the dug soil)")
    s, sat, src = target
    x, y = sat.get_editor_property("material_expression_editor_x") - 600, sat.get_editor_property("material_expression_editor_y") + 300
    E = lambda cls, dx, dy: MEL.create_material_expression(m, cls, x + dx, y + dy)
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    def c1(v, dx, dy):
        e = E(unreal.MaterialExpressionConstant, dx, dy); e.set_editor_property("r", v); return e
    r = E(unreal.MaterialExpressionComponentMask, 0, 0)
    for p_ in "rgba": r.set_editor_property(p_, p_ == "r")
    link(s, r, "")
    # depth below the original ground (m) = -R; (depth - 0.1) / 0.3 → 0 at 10 cm, 1 at 40 cm (Saturate clamps)
    neg = E(unreal.MaterialExpressionMultiply, 150, 0); link(r, neg, "A"); link(c1(-1.0, 100, 60), neg, "B")
    sub = E(unreal.MaterialExpressionSubtract, 300, 0); link(neg, sub, "A"); link(c1(0.1, 250, 60), sub, "B")
    div = E(unreal.MaterialExpressionMultiply, 450, 0); link(sub, div, "A"); link(c1(1.0 / 0.3, 400, 60), div, "B")
    mark = E(unreal.MaterialExpressionScalarParameter, 450, 120)
    mark.set_editor_property("parameter_name", MARK); mark.set_editor_property("default_value", 1.0)
    wall = E(unreal.MaterialExpressionMultiply, 600, 0); link(div, wall, "A"); link(mark, wall, "B")
    mx = E(unreal.MaterialExpressionMax, 750, -100)
    out = ""
    link(src, mx, "A", out); link(wall, mx, "B")
    link(mx, sat, "")
    log(f"{m.get_name()}: wall soil added (dug deeper than 10 cm = soil, full at 40 cm)")
    return True


LOOK = "HrotGcWallLook"   # a marker parameter (default 1): the wall's own look, and "already added"


def _soil_texture():
    import os, glob
    content = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_content_dir())
    hits = sorted(glob.glob(os.path.join(content, "**", "Surfaces", "Soil_*", "**", "T_*_B.uasset"), recursive=True))
    if not hits: return None
    rel = os.path.relpath(hits[0], content).replace("\\", "/")[:-len(".uasset")]
    return unreal.load_asset("/Game/" + rel)


def add_wall_look(m, log=print):
    """U-38: on a dug WALL (the wall-soil term of add_wall_soil) the ground's own textures are stretched down its height (their UVs are plan x, y);
    there the base colour becomes a soil texture mapped ALONG the wall and UP it (the drawn world position, with the ground change's offset),
    and the ground's detail normal is flattened so only the wall's slope (hrot_ground_normal) lights it. False when already there."""
    if LOOK in [str(n) for n in MEL.get_scalar_parameter_names(m)]: return False
    ex = _exprs(m)
    mark = [e for e in ex if isinstance(e, unreal.MaterialExpressionScalarParameter) and str(e.get_editor_property("parameter_name")) == MARK]
    if not mark: log(f"{m.get_name()}: no wall soil - no wall look"); return False
    wall = [e for e in ex if isinstance(e, unreal.MaterialExpressionMultiply) and any(i is mark[0] for i in MEL.get_inputs_for_material_expression(m, e))]
    if not wall: raise RuntimeError("the wall-soil term not found")
    x, y = wall[0].get_editor_property("material_expression_editor_x"), wall[0].get_editor_property("material_expression_editor_y") + 400
    E = lambda cls, dx, dy: MEL.create_material_expression(m, cls, x + dx, y + dy)
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    def c1(v, dx, dy):
        e = E(unreal.MaterialExpressionConstant, dx, dy); e.set_editor_property("r", v); return e
    def c3(rgb, dx, dy):
        e = E(unreal.MaterialExpressionConstant3Vector, dx, dy); e.set_editor_property("constant", unreal.LinearColor(*rgb, 1.0)); return e
    def mask(src, pins, dx, dy):
        k = E(unreal.MaterialExpressionComponentMask, dx, dy)
        for p_ in "rgba": k.set_editor_property(p_, p_ in pins)
        link(src, k, ""); return k
    look = E(unreal.MaterialExpressionScalarParameter, 0, 0)
    look.set_editor_property("parameter_name", LOOK); look.set_editor_property("default_value", 1.0)
    a = E(unreal.MaterialExpressionSaturate, 150, 0)
    am = E(unreal.MaterialExpressionMultiply, 100, -60); link(wall[0], am, "A"); link(look, am, "B"); link(am, a, "")
    # the colour: Megascans soil (else a plain brown), u = x + y along the wall, v = the drawn height, 3 m a tile
    old_bc = MEL.get_material_property_input_node(m, unreal.MaterialProperty.MP_BASE_COLOR)
    if old_bc is None: raise RuntimeError("no base colour input")
    bc_pin = ""
    try: bc_pin = MEL.get_material_property_input_node_output_name(m, unreal.MaterialProperty.MP_BASE_COLOR) or ""
    except Exception: pass
    tex = _soil_texture()
    if tex is not None:
        wp = E(unreal.MaterialExpressionWorldPosition, 0, 200)   # default: WITH the shader offsets (the wall where it is drawn)
        u = E(unreal.MaterialExpressionAdd, 300, 200); link(mask(wp, "r", 150, 180), u, "A"); link(mask(wp, "g", 150, 240), u, "B")
        uv = E(unreal.MaterialExpressionAppendVector, 450, 220); link(u, uv, "A"); link(mask(wp, "b", 300, 280), uv, "B")
        uvs = E(unreal.MaterialExpressionDivide, 600, 220); link(uv, uvs, "A"); link(c1(300.0, 550, 300), uvs, "B")
        s = E(unreal.MaterialExpressionTextureSample, 750, 220)
        s.set_editor_property("texture", tex); s.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
        s.set_editor_property("sampler_source", unreal.SamplerSourceMode.SSM_WRAP_WORLD_GROUP_SETTINGS)
        link(uvs, s, "UVs")
        earth = E(unreal.MaterialExpressionMultiply, 900, 220); link(s, earth, "A", "RGB"); link(c3((0.62, 0.50, 0.40), 850, 300), earth, "B")
    else:
        earth = c3((0.20, 0.13, 0.07), 900, 220)
    lc = E(unreal.MaterialExpressionLinearInterpolate, 1050, 100)
    MEL.connect_material_expressions(old_bc, bc_pin, lc, "A"); link(earth, lc, "B"); link(a, lc, "Alpha")
    MEL.connect_material_property(lc, "", unreal.MaterialProperty.MP_BASE_COLOR)
    # the detail normal (hrot_ground_normal's whiteout input "dm": the material's own normal, rgb) -> flat on a wall
    tr = [e for e in ex if isinstance(e, unreal.MaterialExpressionTransform)]
    n = 0
    for dm in [e for e in ex if isinstance(e, unreal.MaterialExpressionComponentMask) and all(bool(e.get_editor_property(p)) == (p in "rgb") for p in "rgba")]:
        ins = list(MEL.get_inputs_for_material_expression(m, dm))
        src = ins[0] if ins else None
        if src is None or any(src is t for t in tr): continue
        # it must feed the whiteout: an "rg" mask of it goes into an Add beside an "rg" mask of the slope transform
        feeds = False
        for add in [e for e in ex if isinstance(e, unreal.MaterialExpressionAdd)]:
            ai = list(MEL.get_inputs_for_material_expression(m, add))
            if len(ai) == 2 and all(isinstance(q, unreal.MaterialExpressionComponentMask) for q in ai):
                srcs = [list(MEL.get_inputs_for_material_expression(m, q))[0] for q in ai]
                if any(q is dm for q in srcs) and any(any(q is t for t in tr) for q in srcs): feeds = True
        if not feeds: continue
        pin = ""
        try:
            ok, pin = MEL.get_input_node_output_name_for_material_expression(dm, src); pin = pin if ok else ""
        except Exception: pass
        ln = E(unreal.MaterialExpressionLinearInterpolate, 1050, 500)
        MEL.connect_material_expressions(src, pin, ln, "A"); link(c3((0.0, 0.0, 1.0), 900, 560), ln, "B"); link(a, ln, "Alpha")
        link(ln, dm, ""); n += 1
    log(f"{m.get_name()}: wall look added (soil {'Megascans' if tex else 'brown'} along the wall and up; detail normal flattened on {n} input(s))")
    return True


ROUGH = "HrotGcWallRough"   # a marker parameter (default 0.95): the wall's roughness, and "already added"


def add_wall_rough(m, log=print):
    """U-38: the ground's roughness on a dug wall is the grass map stretched down it - shiny streaks (measured live 2026-12-20, ug-dugout-hidden);
    fresh soil is matt: roughness -> HrotGcWallRough (0.95) by the same wall term. False when already there."""
    if ROUGH in [str(n) for n in MEL.get_scalar_parameter_names(m)]: return False
    ex = _exprs(m)
    look = [e for e in ex if isinstance(e, unreal.MaterialExpressionScalarParameter) and str(e.get_editor_property("parameter_name")) == LOOK]
    if not look: log(f"{m.get_name()}: no wall look - no wall roughness"); return False
    am = [e for e in ex if isinstance(e, unreal.MaterialExpressionMultiply) and any(i is look[0] for i in MEL.get_inputs_for_material_expression(m, e))]
    sat = [e for e in ex if isinstance(e, unreal.MaterialExpressionSaturate) and am and any(i is am[0] for i in MEL.get_inputs_for_material_expression(m, e))]
    if not sat: raise RuntimeError("the wall look's alpha not found")
    x, y = sat[0].get_editor_property("material_expression_editor_x"), sat[0].get_editor_property("material_expression_editor_y") + 700
    r = MEL.create_material_expression(m, unreal.MaterialExpressionScalarParameter, x, y)
    r.set_editor_property("parameter_name", ROUGH); r.set_editor_property("default_value", 0.95)
    old = MEL.get_material_property_input_node(m, unreal.MaterialProperty.MP_ROUGHNESS)
    lr = MEL.create_material_expression(m, unreal.MaterialExpressionLinearInterpolate, x + 200, y)
    if old is not None:
        pin = ""
        try: pin = MEL.get_material_property_input_node_output_name(m, unreal.MaterialProperty.MP_ROUGHNESS) or ""
        except Exception: pass
        MEL.connect_material_expressions(old, pin, lr, "A")
    else:
        c = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, x, y + 80); c.set_editor_property("r", 0.5)
        MEL.connect_material_expressions(c, "", lr, "A")
    MEL.connect_material_expressions(r, "", lr, "B"); MEL.connect_material_expressions(sat[0], "", lr, "Alpha")
    MEL.connect_material_property(lr, "", unreal.MaterialProperty.MP_ROUGHNESS)
    log(f"{m.get_name()}: wall roughness added (matt soil on a dug wall)")
    return True
