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
import math, os, sys, traceback
import unreal
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hrot_wave_graph import Graph, wave_sum

EAL = unreal.EditorAssetLibrary
MEL = unreal.MaterialEditingLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
MPC_PATH, MAT_PATH = "/Game/Hrot/Water/MPC_HrotWaves", "/Game/Hrot/Water/M_HrotWaterWaves"


def log(m): unreal.log_warning(f"[HROT-WAVES] {m}")


def mpc():
    if EAL.does_asset_exist(MPC_PATH): c = unreal.load_asset(MPC_PATH)
    else: c = AT.create_asset("MPC_HrotWaves", "/Game/Hrot/Water", unreal.MaterialParameterCollection, unreal.MaterialParameterCollectionFactoryNew())
    # ⚠ 2026-12-28 (user: "the moving speed boat was missing wake"): a parameter made anew gets a NEW id, and every OTHER material on this collection
    # (M_HrotWake, hrot_water_wake.py) then fails to compile ("CollectionParameter has invalid parameter None") and draws as the default material -
    # the U-63 surf rebuild did exactly that. ⇒ keep the existing parameters (their ids) and only ADD missing ones
    vecs = list(c.get_editor_property("vector_parameters"))
    have = {str(v.get_editor_property("parameter_name")) for v in vecs}
    for n in ("Train0", "Train1", "Train2", "Phase", "Ripple"):   # Ripple = (dir x, dir y, strength 0..1, -) - the wind's ripples (look only)
        if n in have: continue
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
    g = Graph(m, c)
    E, coll, mask, op = g.E, g.coll, g.mask, g.op
    wp = E(unreal.MaterialExpressionWorldPosition, -1800, 0)
    pxy = mask(wp, True, True, False, False, -1600, 0)
    uv1 = E(unreal.MaterialExpressionTextureCoordinate, -1800, 900); uv1.set_editor_property("coordinate_index", 1)
    damp = op(unreal.MaterialExpressionMultiply, mask(uv1, True, False, False, False, -1600, 900), mask(uv1, False, True, False, False, -1600, 1000), -1400, 900)
    h_sum, gx_sum = wave_sum(g, pxy)   # the ONE wave graph (hrot_wave_graph.py) - the wake's foam rides the same sum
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
    r0 = E(unreal.MaterialExpressionConstant, -450, -100); r0.set_editor_property("r", 0.05)
    r1 = E(unreal.MaterialExpressionConstant, -450, -60); r1.set_editor_property("r", 0.08)
    rough = op(unreal.MaterialExpressionAdd, r0, op(unreal.MaterialExpressionMultiply, rstr, r1, -300, -60), -150, -100)   # a windier sea scatters more light
    spec = E(unreal.MaterialExpressionConstant, -300, -40); spec.set_editor_property("r", 0.6)
    # ⭐ U-61 the SURF (user 2026-12-27: "what about the waves on the beach, tropical island project has some effect" -> "ok"; LOOK ONLY, as the ripples:
    # no height, HROT's surface stays HROT's). The pack's shore foam is Custom-HLSL bands over a distance map baked for ITS island - not reusable; ours
    # rides what the tiles already carry: UV1.x = HROT's shoal (depth / 3 m, 0 at the shore), UV1.y = 1 on a sea / lake.
    #   breakers = the crests of HROT's live wave sum (h / sum of the amplitudes, > 0.35) where the water is 0.2 .. 3 m deep (strongest shallow)
    #   swash    = a lapping edge where it is < ~0.5 m deep: two slow pulses (8 s, 13 s) pushed shoreward by the shoal, so it laps without a HROT wave
    # both broken up by the Water plugin's tiled foam (world-anchored 4 m and 1.6 m, drifting), then white foam over the water colour.
    M, A_, S_ = unreal.MaterialExpressionMultiply, unreal.MaterialExpressionAdd, unreal.MaterialExpressionSubtract
    K = g.const
    def sat(x, px, py):
        e = E(unreal.MaterialExpressionSaturate, px, py); MEL.connect_material_expressions(x, "", e, ""); return e
    shoal = mask(uv1, True, False, False, False, 200, 900)
    seaw = mask(uv1, False, True, False, False, 200, 980)
    shallow = op(S_, K(1.0, 200, 1060), shoal, 350, 1000)                                  # 1 at the shore .. 0 at 3 m
    amps = None
    for i in range(3):
        a_ = mask(coll(f"Train{i}", 200, 1150 + i * 60), False, False, False, True, 350, 1150 + i * 60)
        amps = a_ if amps is None else op(A_, amps, a_, 500, 1150 + i * 60)
    crest = sat(op(S_, op(unreal.MaterialExpressionDivide, h_sum, op(unreal.MaterialExpressionMax, amps, K(1.0, 500, 1340), 650, 1300), 800, 1250),
                   K(0.35, 800, 1340), 950, 1250), 1100, 1250)
    crest = op(M, crest, K(1.6, 1100, 1340), 1250, 1250)
    band = op(M, sat(op(M, shoal, K(15.0, 350, 1420), 500, 1420), 650, 1420), shallow, 800, 1420)   # off at the very edge (the swash's), on to 3 m
    breakers = op(M, op(M, crest, band, 1400, 1300), shallow, 1550, 1300)
    tm2 = E(unreal.MaterialExpressionTime, 200, 1560)
    lap = None
    for j, (period, shift) in enumerate(((8.0, 0.0), (13.0, 2.1))):
        ph = op(A_, op(M, tm2, K(2 * math.pi / period, 200, 1620 + j * 80), 350, 1600 + j * 80), op(M, shoal, K(9.0, 200, 1660 + j * 80), 350, 1660 + j * 80), 500, 1620 + j * 80)
        ph = op(A_, ph, K(shift, 500, 1700 + j * 80), 650, 1620 + j * 80)
        s_ = E(unreal.MaterialExpressionSine, 800, 1620 + j * 80); s_.set_editor_property("period", 2 * math.pi); MEL.connect_material_expressions(ph, "", s_, "")
        lap = s_ if lap is None else op(A_, lap, s_, 950, 1640)
    lap = sat(op(A_, op(M, lap, K(0.35, 1100, 1700), 1100, 1640), K(0.55, 1100, 1760), 1250, 1640), 1400, 1640)   # 0.0 .. 1, mostly on
    edge = sat(op(S_, K(1.0, 1100, 1840), op(M, shoal, K(6.0, 950, 1840), 1100, 1880), 1250, 1840), 1400, 1840)     # < ~0.5 m deep
    swash = op(M, lap, edge, 1550, 1700)
    foam_t = unreal.load_asset("/Water/Textures/Foam/T_WaterFlow_01_Foam_Tiled")
    ftex = None
    for j, (tile, dx, dy) in enumerate(((400.0, 0.011, 0.007), (160.0, -0.009, 0.013))):
        dv = E(unreal.MaterialExpressionConstant2Vector, 1100, 2060 + j * 120); dv.set_editor_property("r", dx); dv.set_editor_property("g", dy)
        uvf = op(A_, op(M, pxy, K(1.0 / tile, 1100, 2000 + j * 120), 1250, 2000 + j * 120), op(M, tm2, dv, 1250, 2060 + j * 120), 1400, 2000 + j * 120)
        ts2 = E(unreal.MaterialExpressionTextureSample, 1550, 2000 + j * 120); ts2.set_editor_property("texture", foam_t)
        MEL.connect_material_expressions(uvf, "", ts2, "UVs")
        r_ = mask(ts2, True, False, False, False, 1700, 2000 + j * 120)
        ftex = r_ if ftex is None else op(M, ftex, r_, 1850, 2040)
    ftex = sat(op(M, op(A_, ftex, K(0.15, 1850, 2120), 2000, 2060), K(2.2, 2000, 2140), 2150, 2060), 2300, 2060)
    foam = sat(op(M, op(M, op(A_, breakers, swash, 1700, 1500), ftex, 2300, 1500), seaw, 2450, 1500), 2600, 1500)
    white = E(unreal.MaterialExpressionConstant3Vector, 2450, 1300); white.set_editor_property("constant", unreal.LinearColor(0.78, 0.80, 0.80, 1))
    def lerp(a, b, t, px, py):
        e = E(unreal.MaterialExpressionLinearInterpolate, px, py)
        for src, pin in ((a, "A"), (b, "B"), (t, "Alpha")): MEL.connect_material_expressions(src, "", e, pin)
        return e
    MEL.connect_material_property(lerp(col, white, foam, 2750, -200), "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(lerp(rough, K(0.7, 2600, -100), foam, 2750, -100), "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.connect_material_property(lerp(spec, K(0.3, 2600, -40), foam, 2750, -40), "", unreal.MaterialProperty.MP_SPECULAR)
    MEL.recompile_material(m)
    ok = EAL.save_loaded_asset(m, False)
    log(f"{MAT_PATH} built, saved {ok}")
    return m


try:
    c = mpc(); log(f"{MPC_PATH}: {len(c.get_editor_property('vector_parameters'))} vector parameters")
    material(c)
except Exception:
    log("FAILED " + traceback.format_exc())
