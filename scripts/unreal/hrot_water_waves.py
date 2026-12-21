"""hrot_water_waves.py - U-40 (CE-12029): the water material that moves like HROT's sea (WaterSurface.WaveAt, "hrot-waves/1", DPS guide "The sea").

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      (no job: builds / refreshes the two assets)

/Game/Hrot/Water/MPC_HrotWaves   Train0..2 = (dir x, dir y, k per cm, amplitude cm) in Unreal world axes, Phase = (phase0, phase1, phase2) - written
                                 every frame by UHrotDpsWorld::TickWaves from HrotWaves::GpuTrains (HROT's formula, the phase folded in double)
/Game/Hrot/Water/M_HrotWaterWaves  the water: World Position Offset z = sum_i Amp_i sin(K_i (Dir_i . P) + Phase_i) x UV1.x (HROT's shoal: the last
                                 3 m of depth) x UV1.y (1 on a sea / lake; a river and a pond stay flat - HROT's rule) - the per-vertex trailer of
                                 hrot_water_mesh.py tiles; the normal from the same sum's slope (world space). Standard nodes only (a Custom HLSL node
                                 and UE5's large-world position do not mix). A tile with no trailer (UV1 = 0) stays flat.
Ported formula proved on the CPU against HROT's own numbers (Hrot.Dps.Waves, wave-vectors-v1.json); this graph is the same sum.
"""
import math, traceback
import unreal

EAL = unreal.EditorAssetLibrary
MEL = unreal.MaterialEditingLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
MPC_PATH, MAT_PATH = "/Game/Hrot/Water/MPC_HrotWaves", "/Game/Hrot/Water/M_HrotWaterWaves"


def log(m): unreal.log_warning(f"[HROT-WAVES] {m}")


def mpc():
    if EAL.does_asset_exist(MPC_PATH): c = unreal.load_asset(MPC_PATH)
    else: c = AT.create_asset("MPC_HrotWaves", "/Game/Hrot/Water", unreal.MaterialParameterCollection, unreal.MaterialParameterCollectionFactoryNew())
    vecs = []
    for n in ("Train0", "Train1", "Train2", "Phase", "Ripple"):   # Ripple = (dir x, dir y, strength 0..1, -) - the wind's ripples (look only)
        v = unreal.CollectionVectorParameter(); v.set_editor_property("parameter_name", n); v.set_editor_property("default_value", unreal.LinearColor(0, 0, 0, 0))
        vecs.append(v)
    c.set_editor_property("vector_parameters", vecs)
    EAL.save_loaded_asset(c, False)
    return c


def material(c):
    if EAL.does_asset_exist(MAT_PATH): EAL.delete_asset(MAT_PATH)
    m = AT.create_asset("M_HrotWaterWaves", "/Game/Hrot/Water", unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("two_sided", True)
    m.set_editor_property("tangent_space_normal", False)   # the normal below is in world space
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def coll(name, x, y):
        e = E(unreal.MaterialExpressionCollectionParameter, x, y)
        e.set_editor_property("collection", c); e.set_editor_property("parameter_name", name); return e
    def mask(src, r, g, b, a, x, y, out=""):
        e = E(unreal.MaterialExpressionComponentMask, x, y)
        for k, v in (("r", r), ("g", g), ("b", b), ("a", a)): e.set_editor_property(k, v)
        MEL.connect_material_expressions(src, out, e, ""); return e
    def op(cls, a, b, x, y, ao="", bo=""):
        e = E(cls, x, y); MEL.connect_material_expressions(a, ao, e, "A"); MEL.connect_material_expressions(b, bo, e, "B"); return e
    wp = E(unreal.MaterialExpressionWorldPosition, -1800, 0)
    pxy = mask(wp, True, True, False, False, -1600, 0)
    phase = coll("Phase", -1800, 600)
    uv1 = E(unreal.MaterialExpressionTextureCoordinate, -1800, 900); uv1.set_editor_property("coordinate_index", 1)
    damp = op(unreal.MaterialExpressionMultiply, mask(uv1, True, False, False, False, -1600, 900), mask(uv1, False, True, False, False, -1600, 1000), -1400, 900)
    h_sum = None; gx_sum = None; gy_sum = None
    for i in range(3):
        y0 = i * 260
        t = coll(f"Train{i}", -1800, 200 + y0)
        d = mask(t, True, True, False, False, -1600, 200 + y0)
        k = mask(t, False, False, True, False, -1600, 260 + y0)
        amp = mask(t, False, False, False, True, -1600, 320 + y0)
        dot = op(unreal.MaterialExpressionDotProduct, pxy, d, -1400, 200 + y0)
        arg = op(unreal.MaterialExpressionAdd, op(unreal.MaterialExpressionMultiply, dot, k, -1250, 200 + y0),
                 mask(phase, i == 0, i == 1, i == 2, False, -1400, 330 + y0), -1100, 200 + y0)
        s = E(unreal.MaterialExpressionSine, -950, 200 + y0); s.set_editor_property("period", 2 * math.pi); MEL.connect_material_expressions(arg, "", s, "")
        co = E(unreal.MaterialExpressionCosine, -950, 280 + y0); co.set_editor_property("period", 2 * math.pi); MEL.connect_material_expressions(arg, "", co, "")
        h = op(unreal.MaterialExpressionMultiply, s, amp, -800, 200 + y0)
        g = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionMultiply, co, amp, -800, 280 + y0),
               op(unreal.MaterialExpressionMultiply, d, k, -800, 340 + y0), -650, 280 + y0)   # d(h)/d(xy) = A cos(arg) K dir
        h_sum = h if h_sum is None else op(unreal.MaterialExpressionAdd, h_sum, h, -500, 200 + y0)
        gx_sum = g if gx_sum is None else op(unreal.MaterialExpressionAdd, gx_sum, g, -500, 280 + y0)
    hz = op(unreal.MaterialExpressionMultiply, h_sum, damp, -300, 200)
    zero = E(unreal.MaterialExpressionConstant2Vector, -300, 120)
    wpo = op(unreal.MaterialExpressionAppendVector, zero, hz, -150, 200)
    MEL.connect_material_property(wpo, "", unreal.MaterialProperty.MP_WORLD_POSITION_OFFSET)
    # the world normal: (-dh/dx, -dh/dy, 1) scaled by the same damping
    gd = op(unreal.MaterialExpressionMultiply, gx_sum, damp, -300, 320)
    m1 = E(unreal.MaterialExpressionConstant, -450, 400); m1.set_editor_property("r", -1.0)
    neg = op(unreal.MaterialExpressionMultiply, gd, m1, -150, 320)
    one = E(unreal.MaterialExpressionConstant, -300, 420); one.set_editor_property("r", 1.0)
    # ⚠ live 2026-12-21 (user: "now the water is perfectly still like a mirror which is almost never happening for larger water surfaces"): the WIND's
    # ripples - LOOK ONLY, far below HROT's wave scale (no height, no WPO: HROT's surface stays exactly HROT's): two tiles of the engine's water normal
    # (3.5 m and 9 m) panning down the wind, scaled by Ripple.z (TickWaves: a calm floor + HROT's wind), added to the waves' slope
    rip = coll("Ripple", -1800, 1200)
    rdir = mask(rip, True, True, False, False, -1600, 1200)
    rstr = mask(rip, False, False, True, False, -1600, 1280)
    tex = unreal.load_asset("/Engine/Functions/Engine_MaterialFunctions02/ExampleContent/Textures/water_n")
    tm = E(unreal.MaterialExpressionTime, -1800, 1360)
    rsum = None
    for j, (tile, speed, flip) in enumerate(((350.0, 0.035, 1.0), (900.0, 0.014, -1.0))):
        y = 1400 + j * 200
        sc = E(unreal.MaterialExpressionConstant, -1600, y); sc.set_editor_property("r", 1.0 / tile)
        base = op(unreal.MaterialExpressionMultiply, pxy, sc, -1450, y)
        sp = E(unreal.MaterialExpressionConstant, -1600, y + 60); sp.set_editor_property("r", speed * flip)
        pan = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionMultiply, rdir, tm, -1450, y + 60), sp, -1300, y + 60)
        uv = op(unreal.MaterialExpressionAdd, base, pan, -1150, y)
        ts = E(unreal.MaterialExpressionTextureSample, -1000, y); ts.set_editor_property("texture", tex)
        ts.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
        MEL.connect_material_expressions(uv, "", ts, "UVs")
        rg = mask(ts, True, True, False, False, -800, y)
        rsum = rg if rsum is None else op(unreal.MaterialExpressionAdd, rsum, rg, -650, y)
    k = E(unreal.MaterialExpressionConstant, -650, 1700); k.set_editor_property("r", 0.35)
    rxy = op(unreal.MaterialExpressionMultiply, op(unreal.MaterialExpressionMultiply, rsum, rstr, -500, 1400), k, -350, 1400)
    neg = op(unreal.MaterialExpressionAdd, neg, rxy, -100, 420)
    nrm = E(unreal.MaterialExpressionNormalize, 100, 320)
    MEL.connect_material_expressions(op(unreal.MaterialExpressionAppendVector, neg, one, -20, 320), "", nrm, "")
    MEL.connect_material_property(nrm, "", unreal.MaterialProperty.MP_NORMAL)
    col = E(unreal.MaterialExpressionConstant3Vector, -300, -200); col.set_editor_property("constant", unreal.LinearColor(0.012, 0.035, 0.045, 1))
    MEL.connect_material_property(col, "", unreal.MaterialProperty.MP_BASE_COLOR)
    r0 = E(unreal.MaterialExpressionConstant, -450, -100); r0.set_editor_property("r", 0.05)
    r1 = E(unreal.MaterialExpressionConstant, -450, -60); r1.set_editor_property("r", 0.08)
    rough = op(unreal.MaterialExpressionAdd, r0, op(unreal.MaterialExpressionMultiply, rstr, r1, -300, -60), -150, -100)   # a windier sea scatters more light
    MEL.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    spec = E(unreal.MaterialExpressionConstant, -300, -40); spec.set_editor_property("r", 0.6)
    MEL.connect_material_property(spec, "", unreal.MaterialProperty.MP_SPECULAR)
    MEL.recompile_material(m)
    ok = EAL.save_loaded_asset(m, False)
    log(f"{MAT_PATH} built, saved {ok}")
    return m


try:
    c = mpc(); log(f"{MPC_PATH}: {len(c.get_editor_property('vector_parameters'))} vector parameters")
    material(c)
except Exception:
    log("FAILED " + traceback.format_exc())
