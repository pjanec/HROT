"""hrot_shotfx_assets.py — runs in the Unreal editor COMMANDLET (CE-4651, U-16): the effect materials (shots, scorch, burnt wreck).

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      [HROT_SHOTFX_FLIPBOOK="cols,rows"]

/Game/Hrot/Fx/M_HrotFlash   additive, unlit: Lyra's muzzle-flash flipbook (T_MuzzleFlash_Directional_01_MSK, 4 × 2 frames along U × V),
                            the frame chosen by the instance's AGE (per-instance custom data 0, 0..1), the mask by its CARD (data 1:
                            0 = the front card, blue; 1 = a side card, green), faded out over the flash's life
/Game/Hrot/Fx/M_HrotTracer  additive, unlit: a hot core fading to the edges, along a short streak (data 0 = intensity)
/Game/Hrot/Fx/M_HrotTrailSmoke  translucent, lit: a missile trail's puff (data 0 = opacity, 1 = brightness)
/Game/Hrot/Fx/M_HrotBloodMark   a deferred decal: a hit mark on a body (CE-11089), its colour the "Color" parameter
/Game/Hrot/Fx/M_HrotHole    masked, lit, on the engine Plane: a hole a round made in a vehicle (CE-11113) - a dark ragged centre in a chipped ring
/Game/Hrot/Fx/M_HrotCrater   a deferred decal, permanent: a crater's bowl (U-21), lit by a normal from HROT's crater profile
Instanced (one draw call per material for every shot of the world): the renderer writes the custom data, no per-shot material state.
"""
import os
import unreal

MEL = unreal.MaterialEditingLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
EAL = unreal.EditorAssetLibrary
COLS, ROWS = (int(v) for v in os.environ.get("HROT_SHOTFX_FLIPBOOK", "4,2").split(","))


def fresh(name):
    p = "/Game/Hrot/Fx/" + name
    if EAL.does_asset_exist(p): EAL.delete_asset(p)
    m = AT.create_asset(name, "/Game/Hrot/Fx", unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_UNLIT)
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_ADDITIVE)
    m.set_editor_property("two_sided", True)
    m.set_editor_property("used_with_instanced_static_meshes", True)
    return m


def builder(m):
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def c1(v, x, y):
        e = E(unreal.MaterialExpressionConstant, x, y); e.set_editor_property("r", v); return e
    def c3(rgb, x, y):
        e = E(unreal.MaterialExpressionConstant3Vector, x, y); e.set_editor_property("constant", unreal.LinearColor(*rgb, 1.0)); return e
    def link(a, b, pin, out=""): MEL.connect_material_expressions(a, out, b, pin)
    def op(cls, a, b, x, y, out_a="", out_b=""):
        # ⚠ measured: Power's inputs are "Base" / "Exp" (A / B left its base unconnected — the material fell back to the default)
        pa, pb = ("Base", "Exp") if cls is unreal.MaterialExpressionPower else ("A", "B")
        e = E(cls, x, y); link(a, e, pa, out_a); link(b, e, pb, out_b); return e
    def one(cls, a, x, y, out=""):
        e = E(cls, x, y); link(a, e, "", out); return e
    def data(i, x, y):
        e = E(unreal.MaterialExpressionPerInstanceCustomData, x, y); e.set_editor_property("data_index", i); return e
    return E, c1, c3, link, op, one, data


def flash():
    m = fresh("M_HrotFlash")
    E, c1, c3, link, op, one, data = builder(m)
    age, card = data(0, -1800, 0), data(1, -1800, 300)
    n = COLS * ROWS
    # frame = min(floor(age * n), n − 1); col = frame mod COLS; row = floor(frame / COLS); uv = (texcoord + (col, row)) / (COLS, ROWS)
    frame = op(unreal.MaterialExpressionMin, one(unreal.MaterialExpressionFloor, op(unreal.MaterialExpressionMultiply, age, c1(n, -1800, 100), -1600, 0), -1450, 0),
               c1(n - 1, -1450, 100), -1300, 0)
    col = op(unreal.MaterialExpressionFmod, frame, c1(COLS, -1300, 100), -1150, 0)
    row = one(unreal.MaterialExpressionFloor, op(unreal.MaterialExpressionDivide, frame, c1(COLS, -1150, 200), -1000, 200), -850, 200)
    cr = op(unreal.MaterialExpressionAppendVector, col, row, -700, 100)
    size = E(unreal.MaterialExpressionConstant2Vector, -550, 150)
    size.set_editor_property("r", float(COLS)); size.set_editor_property("g", float(ROWS))
    uv = op(unreal.MaterialExpressionDivide, op(unreal.MaterialExpressionAdd, E(unreal.MaterialExpressionTextureCoordinate, -850, -100), cr, -550, 0),
            size, -400, 0)
    t = E(unreal.MaterialExpressionTextureSample, -250, 0)
    t.set_editor_property("texture", unreal.load_asset("/Game/Effects/Textures/MuzzleFlash/T_MuzzleFlash_Directional_01_MSK"))
    link(uv, t, "UVs")
    mask = E(unreal.MaterialExpressionLinearInterpolate, 0, 0)
    # measured (the sheet rendered by channel): B = the round flash seen from the front, R / G = the flame tongues from the side,
    # A = solid white — so the front card reads B, a side card G
    link(t, mask, "A", "B"); link(t, mask, "B", "G"); link(card, mask, "Alpha")
    fade = op(unreal.MaterialExpressionPower, op(unreal.MaterialExpressionSubtract, c1(1.0, 0, 250), age, 150, 250), c1(1.5, 150, 350), 300, 250)
    glow = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionMultiply, mask, fade, 300, 0), c1(60.0, 300, 150), 450, 0)
    em = op(unreal.MaterialExpressionMultiply, glow, c3((1.0, 0.55, 0.22), 450, 150), 600, 0)
    MEL.connect_material_property(em, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return m


def tracer():
    m = fresh("M_HrotTracer")
    E, c1, c3, link, op, one, data = builder(m)
    tc = E(unreal.MaterialExpressionTextureCoordinate, -1000, 0)
    u = one(unreal.MaterialExpressionComponentMask, tc, -850, -100); u.set_editor_property("r", True); u.set_editor_property("g", False)
    v = one(unreal.MaterialExpressionComponentMask, tc, -850, 100); v.set_editor_property("r", False); v.set_editor_property("g", True)
    # across: 1 at the centre line, 0 at the edges — sharpened; along: soft ends
    across = op(unreal.MaterialExpressionPower,
                op(unreal.MaterialExpressionSubtract, c1(1.0, -700, 200),
                   one(unreal.MaterialExpressionAbs, op(unreal.MaterialExpressionSubtract, op(unreal.MaterialExpressionMultiply, v, c1(2.0, -700, 300), -550, 150), c1(1.0, -550, 300), -400, 150), -250, 150),
                   -100, 150),
                c1(3.0, -100, 300), 50, 150)
    along = op(unreal.MaterialExpressionPower, one(unreal.MaterialExpressionSine, op(unreal.MaterialExpressionMultiply, u, c1(3.14159, -700, -200), -550, -100), -400, -100),
               c1(0.5, -400, 0), -250, -100)
    glow = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionMultiply, across, along, 200, 0), data(0, 200, 150), 350, 0)
    # U-25 (user: "HROT renders nice yellow tracer effect"): saturated yellow-orange - (40, 28, 14) bloomed to near WHITE in daylight
    em = op(unreal.MaterialExpressionMultiply, glow, c3((60.0, 32.0, 3.0), 350, 150), 500, 0)
    MEL.connect_material_property(em, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    return m


def scorch():
    """/Game/Hrot/Fx/M_HrotScorch — a deferred decal: soot, darkest at the centre, a soft ragged edge (the blast's mark on the ground).
    ⚠ Lyra's M_ExplosionDecal is made for Niagara's decal renderer (colour from particles): as a plain decal it painted a flat tan box."""
    m = fresh("M_HrotScorch")
    m.set_editor_property("material_domain", unreal.MaterialDomain.MD_DEFERRED_DECAL)
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    E, c1, c3, link, op, one, data = builder(m)
    tc = E(unreal.MaterialExpressionTextureCoordinate, -1000, 0)
    centred = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, tc, c1(0.5, -900, 100), -800, 0), c1(2.0, -800, 100), -650, 0)
    r = one(unreal.MaterialExpressionLength, centred, -500, 0)
    noise = E(unreal.MaterialExpressionNoise, -650, 250)
    ragged = op(unreal.MaterialExpressionAdd, r, op(unreal.MaterialExpressionMultiply, noise, c1(0.25, -500, 350), -350, 250), -200, 100)
    soot = op(unreal.MaterialExpressionPower, one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionSubtract, c1(1.0, -200, 250), ragged, -50, 150), 100, 150),
              c1(1.5, 100, 300), 250, 150)
    MEL.connect_material_property(op(unreal.MaterialExpressionMultiply, soot, c1(0.9, 250, 300), 400, 150), "", unreal.MaterialProperty.MP_OPACITY)
    MEL.connect_material_property(c3((0.015, 0.013, 0.011), 400, 0), "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(c1(0.95, 400, 400), "", unreal.MaterialProperty.MP_ROUGHNESS)
    return m


def burnt():
    """/Game/Hrot/Fx/M_HrotBurnt — a burnt-out vehicle: every part of a DESTROYED vehicle takes it (AHrotVehicle). Opaque, lit: soot black
    with ash-grey and rust-brown patches (world-space noise, so parts agree at their seams), rough."""
    m = fresh("M_HrotBurnt")
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_OPAQUE)
    m.set_editor_property("two_sided", False)
    E, c1, c3, link, op, one, data = builder(m)
    noise = E(unreal.MaterialExpressionNoise, -600, 0); noise.set_editor_property("scale", 0.02)   # ~50 cm patches (world position)
    # ⚠ measured (the vehicle lab): rust 0.09/0.045/0.02 over ~half the surface read rust-ORANGE in sunlight — darker, and mostly soot
    t = one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionAdd, op(unreal.MaterialExpressionMultiply, noise, c1(1.2, -450, 120), -300, 0),
                                                 c1(0.15, -300, 150), -150, 50), 0, 50)
    soot, rust = c3((0.007, 0.0065, 0.006), -150, 250), c3((0.035, 0.02, 0.012), -150, 350)
    lerp = E(unreal.MaterialExpressionLinearInterpolate, 150, 150)
    link(soot, lerp, "A"); link(rust, lerp, "B"); link(t, lerp, "Alpha")
    MEL.connect_material_property(lerp, "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(c1(0.92, 150, 400), "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.connect_material_property(c1(0.3, 150, 500), "", unreal.MaterialProperty.MP_METALLIC)
    return m


def trail():
    """/Game/Hrot/Fx/M_HrotTrailSmoke — a missile's trail puff (UHrotShotRenderer::AddPuff, U-17g): translucent, LIT (the sun shades the
    trail), a soft round blob on each of the puff's 3 crossed cards with a noisy edge; opacity = per-instance data 0, brightness = data 1."""
    m = fresh("M_HrotTrailSmoke")
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    E, c1, c3, link, op, one, data = builder(m)
    tc = E(unreal.MaterialExpressionTextureCoordinate, -1000, 0)
    centred = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, tc, c1(0.5, -900, 100), -800, 0), c1(2.0, -800, 100), -650, 0)
    r = one(unreal.MaterialExpressionLength, centred, -500, 0)
    noise = E(unreal.MaterialExpressionNoise, -650, 250); noise.set_editor_property("scale", 0.01)   # ~1 m lumps (world position)
    ragged = op(unreal.MaterialExpressionAdd, r, op(unreal.MaterialExpressionMultiply, noise, c1(0.3, -500, 350), -350, 250), -200, 100)
    blob = op(unreal.MaterialExpressionPower, one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionSubtract, c1(1.0, -200, 250), ragged, -50, 150), 100, 150),
              c1(1.8, 100, 300), 250, 150)
    alpha = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionMultiply, blob, data(0, 250, 400), 400, 200), c1(0.8, 400, 350), 550, 200)
    MEL.connect_material_property(alpha, "", unreal.MaterialProperty.MP_OPACITY)
    grey = op(unreal.MaterialExpressionMultiply, c3((0.9, 0.9, 0.88), 400, 0), data(1, 400, 80), 550, 0)
    MEL.connect_material_property(grey, "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(c1(1.0, 550, 500), "", unreal.MaterialProperty.MP_ROUGHNESS)
    return m


def bloodmark():
    """/Game/Hrot/Fx/M_HrotBloodMark — a deferred decal (CE-11089, HROT's HitMarks on a body): a round spot with a ragged edge, its colour the
    "Color" parameter (fresh red / older dark / a burn's char — the client's HrotMark::LookOf). Projected along the hit onto whatever the figure
    wears there, so the spot lands on the vest or the sleeve, not inside them."""
    m = fresh("M_HrotBloodMark")
    m.set_editor_property("material_domain", unreal.MaterialDomain.MD_DEFERRED_DECAL)
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    E, c1, c3, link, op, one, data = builder(m)
    tc = E(unreal.MaterialExpressionTextureCoordinate, -1000, 0)
    centred = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, tc, c1(0.5, -900, 100), -800, 0), c1(2.0, -800, 100), -650, 0)
    r = one(unreal.MaterialExpressionLength, centred, -500, 0)
    noise = E(unreal.MaterialExpressionNoise, -650, 250)
    ragged = op(unreal.MaterialExpressionAdd, r, op(unreal.MaterialExpressionMultiply, noise, c1(0.18, -500, 350), -350, 250), -200, 100)
    edge = op(unreal.MaterialExpressionSubtract, c1(1.0, -200, 250), ragged, -50, 150)
    spot = one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionMultiply, edge, c1(4.0, -50, 300), 100, 150), 250, 150)
    MEL.connect_material_property(op(unreal.MaterialExpressionMultiply, spot, c1(0.95, 250, 300), 400, 150), "", unreal.MaterialProperty.MP_OPACITY)
    colour = E(unreal.MaterialExpressionVectorParameter, 250, -100)
    colour.set_editor_property("parameter_name", "Color")
    colour.set_editor_property("default_value", unreal.LinearColor(0.42, 0.015, 0.015, 1.0))
    MEL.connect_material_property(colour, "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(c1(0.35, 400, 400), "", unreal.MaterialProperty.MP_ROUGHNESS)
    return m


def hole():
    """/Game/Hrot/Fx/M_HrotHole — a hole in a vehicle (CE-11113, HROT's HitMarks placed on the vehicle; vehicles receive no decals, U-21, so the
    hole is a small Plane laid on the surface): a ragged dark centre ("HoleFrac" of the radius; 0 = a scorch with no hole) in a chipped ring of
    "Color" (bare metal, crazed glass, soot), fading to darker at its ragged outer edge. The noise is in WORLD space, so no two holes are alike."""
    m = fresh("M_HrotHole")
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    m.set_editor_property("two_sided", False)
    m.set_editor_property("used_with_instanced_static_meshes", False)
    E, c1, c3, link, op, one, data = builder(m)
    def param(name, v, x, y):
        e = E(unreal.MaterialExpressionScalarParameter, x, y); e.set_editor_property("parameter_name", name); e.set_editor_property("default_value", v); return e
    def noise(scale, x, y):
        e = E(unreal.MaterialExpressionNoise, x, y)
        for k, v in (("scale", scale), ("levels", 3), ("output_min", 0.0), ("output_max", 1.0)): e.set_editor_property(k, v)
        return e
    tc = E(unreal.MaterialExpressionTextureCoordinate, -1400, 0)
    centred = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, tc, c1(0.5, -1300, 100), -1200, 0), c1(2.0, -1200, 100), -1050, 0)
    r = one(unreal.MaterialExpressionLength, centred, -900, 0)                       # 0 at the centre, 1 at the plane's edge
    n1, n2 = noise(1.4, -1050, 250), noise(3.0, -1050, 450)                          # the ring's ragged edge, the hole's
    ragged = op(unreal.MaterialExpressionAdd, r, op(unreal.MaterialExpressionMultiply, n1, c1(0.35, -900, 300), -750, 250), -600, 100)
    MEL.connect_material_property(one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionMultiply,
        op(unreal.MaterialExpressionSubtract, c1(1.0, -450, 250), ragged, -450, 150), c1(6.0, -300, 250), -300, 150), -150, 150), "", unreal.MaterialProperty.MP_OPACITY_MASK)
    frac = param("HoleFrac", 0.37, -900, 600)
    hr = op(unreal.MaterialExpressionAdd, r, op(unreal.MaterialExpressionMultiply, n2, c1(0.18, -750, 550), -600, 500), -450, 450)
    inhole = one(unreal.MaterialExpressionSaturate, op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionSubtract, frac, hr, -300, 500), c1(12.0, -300, 600), -150, 500), 0, 500)
    colour = E(unreal.MaterialExpressionVectorParameter, -600, -300)
    colour.set_editor_property("parameter_name", "Color"); colour.set_editor_property("default_value", unreal.LinearColor(0.32, 0.31, 0.29, 1.0))
    rim = E(unreal.MaterialExpressionLinearInterpolate, -300, -250)   # bright next to the hole, darker (chipped paint, grime) toward the edge
    link(colour, rim, "A"); link(op(unreal.MaterialExpressionMultiply, colour, c1(0.3, -600, -150), -450, -150), rim, "B"); link(r, rim, "Alpha")
    base = E(unreal.MaterialExpressionLinearInterpolate, 150, -200)
    link(rim, base, "A"); link(c3((0.004, 0.004, 0.004), 0, -100), base, "B"); link(inhole, base, "Alpha")
    MEL.connect_material_property(base, "", unreal.MaterialProperty.MP_BASE_COLOR)
    metal = op(unreal.MaterialExpressionMultiply, param("Metallic", 0.8, -150, 700), op(unreal.MaterialExpressionSubtract, c1(1.0, 0, 800), inhole, 150, 750), 300, 700)
    MEL.connect_material_property(metal, "", unreal.MaterialProperty.MP_METALLIC)
    rough = E(unreal.MaterialExpressionLinearInterpolate, 300, 900)
    link(c1(0.45, 150, 900), rough, "A"); link(c1(1.0, 150, 1000), rough, "B"); link(inhole, rough, "Alpha")
    MEL.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    return m


def mask_z(E, link, e, x, y):
    k = E(unreal.MaterialExpressionComponentMask, x, y)
    for c, v in (("r", False), ("g", False), ("b", True), ("a", False)): k.set_editor_property(c, v)
    link(e, k, ""); return k


def crater():
    """/Game/Hrot/Fx/M_HrotCrater — a deferred decal, permanent: HROT's crater bowl (U-21) drawn at any landscape resolution.
    The decal spans 1.4 x Radius (RimOuterFactor) each side; s = distance / Radius. HROT's profile (GroundDamage.cs Crater.TryOffset), in Radius
    units: bowl h = -d + (d + k) s^2 (s < 1), rim h = k (1 - (s - 1) / 0.4) (s < 1.4) => slope 2 (d + k) s / -k / 0.4 -> the normal (x NormalBoost).
    Colour: dug soil (Megascans Soil B, the ground change's own), darker toward the centre, a ragged edge. Parameters per decal: DepthRatio (d),
    RimRatio (k), Tiles (soil repeats across the decal)."""
    m = fresh("M_HrotCrater")
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    m.set_editor_property("material_domain", unreal.MaterialDomain.MD_DEFERRED_DECAL)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    E, c1, c3, link, op, one, data = builder(m)
    def par(name, v, x, y):
        e = E(unreal.MaterialExpressionScalarParameter, x, y); e.set_editor_property("parameter_name", name); e.set_editor_property("default_value", v); return e
    M, A, S = unreal.MaterialExpressionMultiply, unreal.MaterialExpressionAdd, unreal.MaterialExpressionSubtract
    tc = E(unreal.MaterialExpressionTextureCoordinate, -2000, 0)
    p = op(M, op(S, tc, c1(0.5, -1900, 100), -1800, 0), c1(2.0, -1800, 100), -1650, 0)            # -1..1 across the decal
    ln = one(unreal.MaterialExpressionLength, p, -1500, 0)
    s = op(M, ln, c1(1.4, -1500, 100), -1350, 0)                                                    # distance / Radius
    d, k = par("DepthRatio", 0.3, -1500, 300), par("RimRatio", 0.08, -1500, 400)
    inside = one(unreal.MaterialExpressionSaturate, op(M, op(S, c1(1.0, -1350, 200), s, -1200, 200), c1(40.0, -1200, 300), -1050, 200), -900, 200)
    within = one(unreal.MaterialExpressionSaturate, op(M, op(S, c1(1.4, -1350, 450), s, -1200, 450), c1(40.0, -1200, 550), -1050, 450), -900, 450)
    rim = op(M, op(S, c1(1.0, -900, 350), inside, -750, 350), within, -600, 400)
    bowl_slope = op(M, op(M, op(A, d, k, -1200, 650), c1(2.0, -1200, 750), -1050, 650), s, -900, 650)
    rim_slope = op(M, k, c1(-2.5, -1200, 850), -1050, 850)
    slope = op(A, op(M, inside, bowl_slope, -750, 650), op(M, rim, rim_slope, -750, 850), -600, 700)
    dirn = op(unreal.MaterialExpressionDivide, p, op(unreal.MaterialExpressionMax, ln, c1(0.001, -1500, 950), -1350, 900), -1200, 900)
    xy = op(M, dirn, op(M, slope, par("NormalBoost", -1.5, -750, 1000), -600, 1000), -450, 900)   # downhill: -slope (sign measured by eye)
    n3 = E(unreal.MaterialExpressionAppendVector, -300, 900); link(xy, n3, "A"); link(c1(1.0, -450, 1050), n3, "B")
    MEL.connect_material_property(one(unreal.MaterialExpressionNormalize, n3, -150, 900), "", unreal.MaterialProperty.MP_NORMAL)
    tex = unreal.load_asset("/Game/Fab/Megascans/Surfaces/Soil_pjut20/Medium/pjut20_tier_2/Textures/T_pjut20_2K_B.T_pjut20_2K_B")
    soil = E(unreal.MaterialExpressionTextureSample, -900, -400)
    if tex: soil.set_editor_property("texture", tex)
    link(op(M, tc, par("Tiles", 4.0, -1200, -300), -1050, -350), soil, "UVs")
    shade = E(unreal.MaterialExpressionLinearInterpolate, -600, -250)                               # darker (wet, burnt) toward the centre
    link(c1(0.35, -750, -200), shade, "A"); link(c1(1.0, -750, -150), shade, "B"); link(one(unreal.MaterialExpressionSaturate, s, -750, -100), shade, "Alpha")
    col = op(M, op(M, soil, c3((0.62, 0.50, 0.40), -750, -350), -600, -400), shade, -450, -350)
    MEL.connect_material_property(col, "", unreal.MaterialProperty.MP_BASE_COLOR)
    noise = E(unreal.MaterialExpressionNoise, -900, 1200)
    edge = one(unreal.MaterialExpressionSaturate, op(M, op(S, op(S, c1(1.4, -750, 1150), s, -600, 1150), op(M, noise, c1(0.12, -750, 1300), -600, 1250), -450, 1200),
                                                  c1(5.0, -450, 1300), -300, 1200), -150, 1200)
    wp = E(unreal.MaterialExpressionWorldPosition, -900, 1450)                                        # nothing above TopZ (world cm): fade over 20 cm
    below = one(unreal.MaterialExpressionSaturate, op(M, op(S, par("TopZ", 1.0e7, -750, 1500), mask_z(E, link, wp, -750, 1450), -600, 1450), c1(0.05, -600, 1550), -450, 1450), -300, 1450)
    MEL.connect_material_property(op(M, edge, below, 0, 1250), "", unreal.MaterialProperty.MP_OPACITY)
    MEL.connect_material_property(c1(0.95, -150, 1350), "", unreal.MaterialProperty.MP_ROUGHNESS)
    return m


def invisible():
    """/Game/Hrot/Fx/M_HrotInvisible — draws nothing (masked, opacity mask 0): hides one material slot of a mesh — the RPG-7's loaded
    rocket once it is fired (the launcher stays)."""
    m = fresh("M_HrotInvisible")
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    E, c1, c3, link, op, one, data = builder(m)
    MEL.connect_material_property(c1(0.0, -200, 0), "", unreal.MaterialProperty.MP_OPACITY_MASK)
    return m


ONLY = [n for n in os.environ.get("HROT_SHOTFX_ONLY", "").split(",") if n]   # e.g. "burnt": build only these
for mk in (flash, tracer, scorch, burnt, trail, invisible, bloodmark, crater, hole):
    if ONLY and mk.__name__ not in ONLY: continue
    m = mk()
    MEL.recompile_material(m)
    stats = MEL.get_statistics(m) if hasattr(MEL, "get_statistics") else None
    if stats is not None: unreal.log_warning(f"[HROT-SHOTFX] {m.get_name()}: {stats.num_pixel_shader_instructions} pixel instructions")
    EAL.save_loaded_asset(m, False)
    unreal.log_warning(f"[HROT-SHOTFX] built {m.get_path_name()} (flipbook {COLS}x{ROWS})")
