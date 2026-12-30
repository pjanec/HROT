"""hrot_night_assets.py - CE-4651 (U-71, CE-13336; R-5085 night is Unreal's picture): the lit windows.

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi        (clear the read-only flag on M_HrotGlass.uasset first)

/Game/Hrot/Fx/MPC_HrotNight   scalar LitShare 0..1 - the share of the panes lit; the client sets it by the sun HROT sends (UHrotDpsWorld::LitShare)
/Game/Hrot/M_HrotGlass        + a warm EMISSIVE on the panes a per-window hash puts under LitShare (the hash of the pane's 1.8 x 1.8 x 2.8 m cell of
                              world space - one value per window, stable, every client the same), and the lit pane more opaque (a lit room reads as a
                              yellow window, not as glass). By day LitShare is 0: the glass is exactly as before (hrot_glass.py).
"""
import unreal

AT = unreal.AssetToolsHelpers.get_asset_tools()
EAL = unreal.EditorAssetLibrary
MEL = unreal.MaterialEditingLibrary
MPC_PATH = "/Game/Hrot/Fx/MPC_HrotNight"


def log(m):
    unreal.log_warning(f"[HROT-NIGHT] {m}")


mpc = unreal.load_asset(MPC_PATH) if EAL.does_asset_exist(MPC_PATH) else AT.create_asset("MPC_HrotNight", "/Game/Hrot/Fx", unreal.MaterialParameterCollection, unreal.MaterialParameterCollectionFactoryNew())
sp = unreal.CollectionScalarParameter()
sp.set_editor_property("parameter_name", "LitShare"); sp.set_editor_property("default_value", 0.0)
mpc.set_editor_property("scalar_parameters", [sp])
log(f"MPC saved {EAL.save_loaded_asset(mpc, False)}")

m = unreal.load_asset("/Game/Hrot/M_HrotGlass")
E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
# the hash: frac(sin(dot(floor(worldpos / cell), k)) * 43758.5453)
wp = E(unreal.MaterialExpressionWorldPosition, -1600, 600)
cell = E(unreal.MaterialExpressionConstant3Vector, -1600, 700); cell.set_editor_property("constant", unreal.LinearColor(180.0, 180.0, 280.0, 0))
div = E(unreal.MaterialExpressionDivide, -1400, 620); MEL.connect_material_expressions(wp, "", div, "A"); MEL.connect_material_expressions(cell, "", div, "B")
flo = E(unreal.MaterialExpressionFloor, -1250, 620); MEL.connect_material_expressions(div, "", flo, "")
k = E(unreal.MaterialExpressionConstant3Vector, -1250, 720); k.set_editor_property("constant", unreal.LinearColor(12.9898, 78.233, 37.719, 0))
dot = E(unreal.MaterialExpressionDotProduct, -1100, 640); MEL.connect_material_expressions(flo, "", dot, "A"); MEL.connect_material_expressions(k, "", dot, "B")
sn = E(unreal.MaterialExpressionSine, -950, 640); sn.set_editor_property("period", 6.283185); MEL.connect_material_expressions(dot, "", sn, "")
big = E(unreal.MaterialExpressionMultiply, -800, 640); big.set_editor_property("const_b", 43758.5453); MEL.connect_material_expressions(sn, "", big, "A")
fr = E(unreal.MaterialExpressionFrac, -650, 640); MEL.connect_material_expressions(big, "", fr, "")
share = E(unreal.MaterialExpressionCollectionParameter, -650, 760); share.set_editor_property("collection", mpc); share.set_editor_property("parameter_name", "LitShare")
sub = E(unreal.MaterialExpressionSubtract, -500, 680); MEL.connect_material_expressions(share, "", sub, "A"); MEL.connect_material_expressions(fr, "", sub, "B")
sharp = E(unreal.MaterialExpressionMultiply, -380, 680); sharp.set_editor_property("const_b", 400.0); MEL.connect_material_expressions(sub, "", sharp, "A")
lit = E(unreal.MaterialExpressionSaturate, -260, 680); MEL.connect_material_expressions(sharp, "", lit, "")
warm = E(unreal.MaterialExpressionConstant3Vector, -260, 800); warm.set_editor_property("constant", unreal.LinearColor(3.2, 2.2, 1.1, 0))
em = E(unreal.MaterialExpressionMultiply, -120, 720); MEL.connect_material_expressions(lit, "", em, "A"); MEL.connect_material_expressions(warm, "", em, "B")
MEL.connect_material_property(em, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
op_old = MEL.get_material_property_input_node(m, unreal.MaterialProperty.MP_OPACITY)
lerp = E(unreal.MaterialExpressionLinearInterpolate, -120, 860)
if op_old is not None: MEL.connect_material_expressions(op_old, "", lerp, "A")
else: lerp.set_editor_property("const_a", 0.2)
lerp.set_editor_property("const_b", 0.85); MEL.connect_material_expressions(lit, "", lerp, "Alpha")
MEL.connect_material_property(lerp, "", unreal.MaterialProperty.MP_OPACITY)
MEL.recompile_material(m)
log(f"M_HrotGlass: lit windows by MPC_HrotNight.LitShare; saved {EAL.save_loaded_asset(m, False)}")
