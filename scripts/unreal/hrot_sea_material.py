# U-103 - the sea-life material: the "Fish (130)" pack is coloured by VERTEX colour (COLOR_0, no textures; its materials say unlit), which the
# Interchange material ignores (measured 2027-01-02: every species rendered white). M_HrotSeaLife = lit, base colour = vertex colour; M_HrotSeaLifeGlow
# = the same plus the vertex colour as emission (the pack's Mat_Emissive: lures, glowing spots). Both are then set on every species' slots by name.
#   UnrealEditor-Cmd <project> -run=pythonscript -script=scripts/unreal/hrot_sea_material.py -nullrhi -unattended
import os, stat
import unreal

AT = unreal.AssetToolsHelpers.get_asset_tools(); MEL = unreal.MaterialEditingLibrary; EAL = unreal.EditorAssetLibrary
DIR = "/Game/Hrot/Animals/Sea"


def writable(path):
    f = os.path.join(unreal.Paths.project_content_dir(), path[len("/Game/"):] + ".uasset")
    if os.path.exists(f): os.chmod(f, stat.S_IWRITE | stat.S_IREAD)


def make(name, glow):
    path = DIR + "/" + name
    if EAL.does_asset_exist(path): writable(path); EAL.delete_asset(path)
    m = AT.create_asset(name, DIR, unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("used_with_skeletal_mesh", True)
    col = MEL.create_material_expression(m, unreal.MaterialExpressionVertexColor, -600, 0)
    MEL.connect_material_property(col, "", unreal.MaterialProperty.MP_BASE_COLOR)
    r = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -600, 200); r.set_editor_property("r", 0.45)
    MEL.connect_material_property(r, "", unreal.MaterialProperty.MP_ROUGHNESS)
    if glow:
        k = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -600, 350); k.set_editor_property("r", 4.0)
        e = MEL.create_material_expression(m, unreal.MaterialExpressionMultiply, -300, 300)
        MEL.connect_material_expressions(col, "", e, "A"); MEL.connect_material_expressions(k, "", e, "B")
        MEL.connect_material_property(e, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    MEL.recompile_material(m); EAL.save_asset(path)
    return m


plain, glow = make("M_HrotSeaLife", False), make("M_HrotSeaLifeGlow", True)
n = 0
for a in unreal.AssetRegistryHelpers.get_asset_registry().get_assets_by_path(DIR, recursive=True):
    if str(a.asset_class_path.asset_name) != "SkeletalMesh": continue
    path = str(a.package_name); writable(path)
    sk = a.get_asset(); mats = sk.get_editor_property("materials")
    for i, sm in enumerate(mats):
        slot = str(sm.get_editor_property("material_slot_name"))
        sm.set_editor_property("material_interface", glow if "Emissive" in slot else plain); mats[i] = sm
    sk.set_editor_property("materials", mats)
    if EAL.save_asset(path, only_if_is_dirty=False): n += 1
unreal.log_warning(f"[HROT-SEA] materials set on {n} species")
