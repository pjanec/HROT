# U-28b (docs/designs/IG/DRAFT_Unreal_Image_Generator.md "U-28"): the SLOPE of HROT's reshaped ground, so a foxhole's walls are lit as walls.
# The ground change moves the landscape's vertices (WPO) but the surface kept the flat ground's normal: a dug hole read as a flat brown patch
# with a hard black shadow on it (measured 2026-12-17, front-foxhole-vs-rifle). Here: the height change is sampled one texel east / west /
# north / south, its gradient turned into a world normal, taken to tangent space and blended (whiteout) with the material's own normal.
# ONE implementation for both callers: hrot_look.py (a new level) and hrot_ground_change_material.py (an existing level's material).
import unreal

MEL = unreal.MaterialEditingLibrary
TEXEL = "HrotGcTexelCm"   # the landscape vertex spacing in cm (the client sets it; one texel per vertex)


def _exprs(m):
    try: return list(MEL.get_material_expressions(m)) if hasattr(MEL, "get_material_expressions") else list(m.get_editor_property("expressions"))
    except Exception: return []


def has_slope(m):
    return TEXEL in [str(n) for n in MEL.get_scalar_parameter_names(m)]


def add_slope(m, log=print):
    """wires the slope of the HrotGroundChange height into the material's Normal; False when already there or no ground change"""
    if has_slope(m): return False
    ex = _exprs(m)
    tp = [e for e in ex if isinstance(e, unreal.MaterialExpressionTextureSampleParameter2D) and str(e.get_editor_property("parameter_name")) == "HrotGroundChange"]
    if not tp: log(f"{m.get_name()}: no ground change - no slope"); return False
    ins = list(MEL.get_inputs_for_material_expression(m, tp[0]))
    uv = ins[0] if ins else None   # (xy - area.rg) / area.ba
    if not isinstance(uv, unreal.MaterialExpressionDivide): raise RuntimeError("the ground change's UVs are not the area divide")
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
    def c2(a, b, x, y):
        e = E(unreal.MaterialExpressionConstant2Vector, x, y); e.set_editor_property("r", a); e.set_editor_property("g", b); return e

    X, Y = -2600, 4200
    uin = list(MEL.get_inputs_for_material_expression(m, uv))   # [xy - area.rg, extent]
    if len(uin) < 2: raise RuntimeError("the area divide has no extent input")
    texel = E(unreal.MaterialExpressionScalarParameter, X - 400, Y)
    texel.set_editor_property("parameter_name", TEXEL); texel.set_editor_property("default_value", 100.0)
    duv = op(unreal.MaterialExpressionDivide, texel, uin[1], X - 250, Y)   # one texel in UV (x, y)

    def height_at(du, x, y):   # R (m) at uv + du
        s = E(unreal.MaterialExpressionTextureSampleParameter2D, x, y)
        s.set_editor_property("parameter_name", "HrotGroundChange")
        s.set_editor_property("texture", unreal.load_asset("/Engine/EngineResources/Black"))
        s.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
        s.set_editor_property("sampler_source", unreal.SamplerSourceMode.SSM_CLAMP_WORLD_GROUP_SETTINGS)
        link(op(unreal.MaterialExpressionAdd, uv, du, x - 150, y), s, "UVs")
        return mask(s, "r", x + 150, y)
    ex_ = op(unreal.MaterialExpressionMultiply, duv, c2(1, 0, X - 250, Y + 100), X - 100, Y + 100)
    ey_ = op(unreal.MaterialExpressionMultiply, duv, c2(0, 1, X - 250, Y + 200), X - 100, Y + 200)
    neg = lambda v, x, y: op(unreal.MaterialExpressionMultiply, v, c1(-1.0, x - 100, y + 40), x, y)
    e_, w_ = height_at(ex_, X + 100, Y), height_at(neg(ex_, X, Y + 300), X + 100, Y + 300)
    n_, s_ = height_at(ey_, X + 100, Y + 500), height_at(neg(ey_, X, Y + 700), X + 100, Y + 700)
    # gradient in cm per cm: (R+ - R-) m x 100 / (2 texel cm) = (R+ - R-) x 50 / texel
    k = op(unreal.MaterialExpressionDivide, c1(-50.0, X + 300, Y + 900), texel, X + 400, Y + 900)
    gx = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, e_, w_, X + 400, Y + 100), k, X + 550, Y + 100)
    gy = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, n_, s_, X + 400, Y + 600), k, X + 550, Y + 600)
    nw = op(unreal.MaterialExpressionAppendVector, op(unreal.MaterialExpressionAppendVector, gx, gy, X + 700, Y + 300), c1(1.0, X + 700, Y + 450), X + 850, Y + 300)
    nwn = E(unreal.MaterialExpressionNormalize, X + 1000, Y + 300); link(nw, nwn, "VectorInput")
    tr = E(unreal.MaterialExpressionTransform, X + 1150, Y + 300)
    tr.set_editor_property("transform_source_type", unreal.MaterialVectorCoordTransformSource.TRANSFORMSOURCE_WORLD)
    tr.set_editor_property("transform_type", unreal.MaterialVectorCoordTransform.TRANSFORM_TANGENT)
    link(nwn, tr, "")
    old = MEL.get_material_property_input_node(m, unreal.MaterialProperty.MP_NORMAL)
    if old is None:
        out = tr
    else:   # whiteout blend: normalize(slope.xy + detail.xy, slope.z x detail.z)
        pin = ""
        try: pin = MEL.get_material_property_input_node_output_name(m, unreal.MaterialProperty.MP_NORMAL) or ""
        except Exception: pass
        dm = E(unreal.MaterialExpressionComponentMask, X + 1300, Y + 600)
        for p_ in ("r", "g", "b", "a"): dm.set_editor_property(p_, p_ in "rgb")
        MEL.connect_material_expressions(old, pin, dm, "")
        xy = op(unreal.MaterialExpressionAdd, mask(tr, "rg", X + 1300, Y + 300), mask(dm, "rg", X + 1450, Y + 600), X + 1600, Y + 300)
        z = op(unreal.MaterialExpressionMultiply, mask(tr, "b", X + 1300, Y + 450), mask(dm, "b", X + 1450, Y + 700), X + 1600, Y + 450)
        out = E(unreal.MaterialExpressionNormalize, X + 1900, Y + 350)
        link(op(unreal.MaterialExpressionAppendVector, xy, z, X + 1750, Y + 350), out, "VectorInput")
    MEL.connect_material_property(out, "", unreal.MaterialProperty.MP_NORMAL)
    log(f"{m.get_name()}: ground change slope wired into the normal ({'blended with its own' if old else 'none before'})")
    return True
