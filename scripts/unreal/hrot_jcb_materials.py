"""hrot_jcb_materials.py — U-22: the bulldozer kit's materials (HROT TKB 112, a D9-class dozer; drawn with the JCB backhoe loader the user
supplied, cgtrader "JCB 3D model", imported from OBJ to /Game/Hrot/Vehicles/JCB/). Its .mtl is all grey: each OBJ material is mapped to a look,
measured by painting every material a debug colour (wire_086086086 = body, cab, arms, hubs; 17 = tyres and rams; 21___f = the front bucket;
0g / 04 = the backhoe bucket; 01 = the exhaust).

    UnrealEditor-Cmd <project> -ExecutePythonScript=<this> -nullrhi      HROT_JCB_MESHES = <folder, default /Game/Hrot/Vehicles/JCB>

The paint is a child of the City truck's paintable body (MI_HrotPaint_City_vehicle04_Truck: flakes, grime) in JCB yellow, weathered with the same
parameters AHrotVehicle::SetPaint uses for an abandoned car (Wear 0.5: a working machine, dusty, not wrecked).
"""
import os, unreal
EAL, MEL = unreal.EditorAssetLibrary, unreal.MaterialEditingLibrary
FOLDER = os.environ.get("HROT_JCB_MESHES", "/Game/Hrot/Vehicles/JCB")
tools = unreal.AssetToolsHelpers.get_asset_tools()


def mi(name, parent):
    p = f"{FOLDER}/Materials/{name}"
    m = unreal.load_asset(p) if EAL.does_asset_exist(p) else tools.create_asset(name, f"{FOLDER}/Materials", unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    m.set_editor_property("parent", unreal.load_asset(parent)); return m


paint = mi("MI_JcbPaint", "/Game/Hrot/Vehicles/Paint/MI_HrotPaint_City_vehicle04_Truck")
W = 0.5
for k, v in {"Dust Amt PI": 0.1 + 0.9 * W, "Min Roughness": 0.04 + 0.46 * W, "Max Roughness": 0.08 + 0.72 * W, "ClearcoatIntensity": 1 - 0.95 * W,
             "Primer Threshold PI": 0.8 - 0.5 * W, "Metal Threshold PI": 0.95 - 0.55 * W}.items():
    MEL.set_material_instance_scalar_parameter_value(paint, k, v)
MEL.set_material_instance_vector_parameter_value(paint, "BaseColor", unreal.LinearColor(0.80, 0.42, 0.0, 1))   # JCB yellow (sRGB ~ #E8AE00)
MEL.set_material_instance_vector_parameter_value(paint, "Metal Color PI", unreal.LinearColor(0.20, 0.09, 0.04, 1))
MEL.set_material_instance_vector_parameter_value(paint, "Dust Color PI", unreal.LinearColor(0.34, 0.29, 0.22, 1))
plain = "/Engine/BasicShapes/BasicShapeMaterial"
looks = {"paint": paint}
for name, col in (("rubber", (0.015, 0.015, 0.015)), ("steel", (0.10, 0.10, 0.09)), ("metal", (0.45, 0.45, 0.44)), ("glass", (0.02, 0.03, 0.04))):
    m = mi("MI_Jcb" + name.capitalize(), plain)
    MEL.set_material_instance_vector_parameter_value(m, "Color", unreal.LinearColor(*col, 1)); looks[name] = m
for m in looks.values(): EAL.save_loaded_asset(m, False)
BY_SLOT = {"17___Default": "rubber", "05___Default": "rubber", "09___Default": "rubber", "0g": "steel", "04___Default": "steel",
           "01___Default": "metal", "13___Default": "glass"}   # every other slot: the paint
n = 0
for p in EAL.list_assets(FOLDER, recursive=False):
    sm = unreal.load_asset(p)
    if not isinstance(sm, unreal.StaticMesh): continue
    sms = list(sm.get_editor_property("static_materials"))
    for k, s in enumerate(sms):
        s.set_editor_property("material_interface", looks[BY_SLOT.get(str(s.get_editor_property("material_slot_name")), "paint")]); sms[k] = s
    sm.set_editor_property("static_materials", sms); EAL.save_loaded_asset(sm, False); n += 1
for p in EAL.list_assets(FOLDER + "/Debug", recursive=False): EAL.delete_asset(p)
for p in EAL.list_assets(FOLDER, recursive=False):   # the OBJ's own grey materials: unused now
    if isinstance(unreal.load_asset(p), unreal.MaterialInterface): EAL.delete_asset(p)
unreal.log_warning(f"[HROT-JCB] {n} meshes given the JCB look")
