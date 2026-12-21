"""hrot_water_wake.py - U-44 (user 2026-12-21: "any chance of rendering some kind of wake behind a moving floating object in the water? ship,
soldier..."): the foam behind a boat or a swimmer.

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      (builds / refreshes /Game/Hrot/Water/M_HrotWake)

M_HrotWake  translucent foam on a unit grid laid on the water by UHrotDpsWorld::TickWakes (UV0: u = 0 at the BOW .. 1 at the wake's end, v = 0..1
            across): the two arms of a V (|v - 0.5| * 2 = u, the Kelvin wedge once the grid is scaled ~0.7 wide per length) plus the churned
            water close behind the stern (from u = SternU), fading with u, broken up by the Water plugin's foam texture (world-anchored, so the foam stays on the
            sea while the boat moves on); Strength (0..1, the MID - the hull's speed) scales it. It rides HROT's waves through the SAME wave graph
            as the water (hrot_wave_graph.wave_sum) + 8 cm. ⚠ It is look only: nothing in HROT knows of it.
"""
import os, sys, traceback
import unreal
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hrot_wave_graph import Graph, wave_sum

EAL = unreal.EditorAssetLibrary
MEL = unreal.MaterialEditingLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
MPC_PATH, MAT_PATH = "/Game/Hrot/Water/MPC_HrotWaves", "/Game/Hrot/Water/M_HrotWake"
FOAM = "/Water/Textures/Foam/T_WaterFlow_01_Foam_Tiled"


def log(m): unreal.log_warning(f"[HROT-WAKE] {m}")


def build():
    c = unreal.load_asset(MPC_PATH)
    if EAL.does_asset_exist(MAT_PATH): EAL.delete_asset(MAT_PATH)
    m = AT.create_asset("M_HrotWake", "/Game/Hrot/Water", unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    m.set_editor_property("two_sided", True)
    g = Graph(m, c)
    E, mask, op, K = g.E, g.mask, g.op, g.const
    M = unreal.MaterialExpressionMultiply; A = unreal.MaterialExpressionAdd; S = unreal.MaterialExpressionSubtract; D = unreal.MaterialExpressionDivide
    def one(cls, a, x, y):
        e = E(cls, x, y); MEL.connect_material_expressions(a, "", e, ""); return e
    wp = E(unreal.MaterialExpressionWorldPosition, -1800, 0)
    pxy = mask(wp, True, True, False, False, -1600, 0)
    h, _ = wave_sum(g, pxy)
    wpo = op(unreal.MaterialExpressionAppendVector, E(unreal.MaterialExpressionConstant2Vector, -300, 120), op(A, h, K(8.0, -450, 260), -300, 200), -150, 200)
    MEL.connect_material_property(wpo, "", unreal.MaterialProperty.MP_WORLD_POSITION_OFFSET)
    # the pattern, in the grid's UV
    uv = E(unreal.MaterialExpressionTextureCoordinate, -1800, 1400)
    u = mask(uv, True, False, False, False, -1600, 1400)
    v = mask(uv, False, True, False, False, -1600, 1480)
    vc = op(M, one(unreal.MaterialExpressionAbs, op(S, v, K(0.5, -1500, 1540), -1400, 1480), -1250, 1480), K(2.0, -1250, 1560), -1100, 1480)   # 0 centre .. 1 edge
    arm_d = one(unreal.MaterialExpressionAbs, op(S, vc, u, -950, 1450), -800, 1450)
    arms = one(unreal.MaterialExpressionSaturate, op(S, K(1.0, -800, 1380), op(M, arm_d, K(9.0, -800, 1520), -650, 1450), -500, 1420), -350, 1420)
    # ⚠ user 2026-12-21 ("it should start on the front"): the V's apex is the BOW (u = 0); the churn starts at the STERN, u = SternU (TickWakes sets it)
    stern = E(unreal.MaterialExpressionScalarParameter, -1250, 1760); stern.set_editor_property("parameter_name", "SternU"); stern.set_editor_property("default_value", 0.0)
    uc = op(S, u, stern, -1100, 1760)
    wid = op(A, op(unreal.MaterialExpressionMax, K(0.22, -950, 1620), op(M, stern, K(0.5, -1100, 1680), -950, 1680), -800, 1620),
             op(M, uc, K(0.45, -950, 1700), -800, 1700), -650, 1640)
    churn_w = one(unreal.MaterialExpressionSaturate, op(S, K(1.0, -650, 1560), op(D, vc, wid, -500, 1600), -350, 1580), -200, 1580)
    churn_l = op(M, one(unreal.MaterialExpressionSaturate, op(S, K(1.0, -650, 1760), op(M, uc, K(1.7, -650, 1820), -500, 1780), -350, 1760), -200, 1760),
                 one(unreal.MaterialExpressionSaturate, op(M, uc, K(20.0, -650, 1880), -500, 1860), -350, 1860), -200, 1820)
    shape = op(unreal.MaterialExpressionMax, op(M, arms, K(1.0, -200, 1460), -50, 1430), op(M, churn_w, churn_l, -50, 1640), 100, 1500)
    om = op(S, K(1.0, -650, 1900), u, -500, 1900)
    fade = op(M, op(M, om, one(unreal.MaterialExpressionSquareRoot, om, -500, 1860), -350, 1900),   # ⚠ live: (1 - u)^2 died within the first third seen from above
                  one(unreal.MaterialExpressionSaturate, op(M, u, K(25.0, -500, 1980), -350, 1980), -200, 1980), -50, 1920)
    # the foam's texture, anchored in the world (the sea's foam stays put as the hull moves on)
    tex = unreal.load_asset(FOAM)
    ts = E(unreal.MaterialExpressionTextureSample, -350, 2100); ts.set_editor_property("texture", tex)
    MEL.connect_material_expressions(op(M, pxy, K(1.0 / 150.0, -650, 2160), -500, 2100), "", ts, "UVs")
    foam = op(A, K(0.25, -200, 2160), op(M, mask(ts, True, False, False, False, -200, 2100), K(2.6, -200, 2240), -50, 2140), 100, 2140)   # ⚠ live: 0.35 + 1.3 R was barely seen on the dusk sea; 0.7 + 2 R read as haze - mostly the texture: patchy foam
    strength = E(unreal.MaterialExpressionScalarParameter, 100, 2300); strength.set_editor_property("parameter_name", "Strength"); strength.set_editor_property("default_value", 0.0)
    alpha = one(unreal.MaterialExpressionSaturate, op(M, op(M, op(M, shape, fade, 250, 1600), foam, 400, 1700), strength, 550, 1800), 700, 1800)
    MEL.connect_material_property(alpha, "", unreal.MaterialProperty.MP_OPACITY)
    col = E(unreal.MaterialExpressionConstant3Vector, 500, -200); col.set_editor_property("constant", unreal.LinearColor(0.95, 0.97, 1.0, 1))
    MEL.connect_material_property(col, "", unreal.MaterialProperty.MP_BASE_COLOR)
    MEL.connect_material_property(op(M, col, op(M, alpha, K(0.4, 550, -260), 700, -260), 850, -230), "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)   # foam scatters light: a little glow so it reads in shade
    MEL.connect_material_property(K(0.7, 500, -100), "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.recompile_material(m)
    log(f"{MAT_PATH} built, saved {EAL.save_loaded_asset(m, False)} (foam {tex})")


try:
    build()
except Exception:
    log("FAILED " + traceback.format_exc())
