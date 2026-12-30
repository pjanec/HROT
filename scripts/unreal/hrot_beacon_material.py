# U-68 (user 2026-12-29: "the police car and ambulance have beacon on the roof - i will need it to be flashing when HROT says so") - the beacon LENS
# material: /Game/Hrot/Fx/M_HrotBeacon (under /Game/Hrot/Fx, which the client always cooks).
#   UnrealEditor-Cmd <project> -run=pythonscript -script=scripts/unreal/hrot_beacon_material.py -nullrhi -unattended
# Parameters (AHrotVehicle sets them on a dynamic instance per lens part): Colour (the lens colour, linear), Glow (0 = off: coloured plastic,
# 1 = lit). Base colour = Colour x 0.35; emissive = Colour x Glow x EmissiveScale - bright enough to read in daylight, the point light beside it
# lights the surroundings at night.
import unreal

AT = unreal.AssetToolsHelpers.get_asset_tools()
MEL = unreal.MaterialEditingLibrary
EAL = unreal.EditorAssetLibrary
PATH, NAME = "/Game/Hrot/Fx", "M_HrotBeacon"
EMISSIVE_SCALE = 15.0

full = f"{PATH}/{NAME}"
if EAL.does_asset_exist(full): EAL.delete_asset(full)
m = AT.create_asset(NAME, PATH, unreal.Material, unreal.MaterialFactoryNew())
col = MEL.create_material_expression(m, unreal.MaterialExpressionVectorParameter, -800, 0)
col.set_editor_property("parameter_name", "Colour"); col.set_editor_property("default_value", unreal.LinearColor(0, 0.2, 1, 1))
glow = MEL.create_material_expression(m, unreal.MaterialExpressionScalarParameter, -800, 250)
glow.set_editor_property("parameter_name", "Glow"); glow.set_editor_property("default_value", 0.0)
dim = MEL.create_material_expression(m, unreal.MaterialExpressionMultiply, -500, -100)
dim.set_editor_property("const_b", 0.35); MEL.connect_material_expressions(col, "", dim, "A")
k = MEL.create_material_expression(m, unreal.MaterialExpressionMultiply, -500, 250)
k.set_editor_property("const_b", EMISSIVE_SCALE); MEL.connect_material_expressions(glow, "", k, "A")
em = MEL.create_material_expression(m, unreal.MaterialExpressionMultiply, -250, 150)
MEL.connect_material_expressions(col, "", em, "A"); MEL.connect_material_expressions(k, "", em, "B")
rough = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -250, 350); rough.set_editor_property("r", 0.25)
MEL.connect_material_property(dim, "", unreal.MaterialProperty.MP_BASE_COLOR)
MEL.connect_material_property(em, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
MEL.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
MEL.recompile_material(m)
EAL.save_asset(full)
unreal.log_warning(f"[HROT-BEACON] saved {full}")
