# CE-11089 - the shooting-range target's PAPER material: /Game/Hrot/Fx/Targets/M_HrotTargetFace (under /Game/Hrot/Fx, which the client always cooks).
#   UnrealEditor-Cmd <project> -ExecutePythonScript=scripts/unreal/hrot_target_face_material.py -unattended -nullrhi      (HROT_MATERIAL_OUT = a result json, optional)
# Opaque, lit, two-sided (the paper is seen from behind too); BaseColor = the texture parameter "Face" - a render target UHrotDpsTargets paints from
# HROT's zones and holes; matte (roughness 0.9, not metallic). Being opaque it writes depth, so the thermal picture and the occlusion treat it as a surface.
import json, os, stat, traceback
import unreal

AT = unreal.AssetToolsHelpers.get_asset_tools()
MEL = unreal.MaterialEditingLibrary
EAL = unreal.EditorAssetLibrary
DIR, NAME = "/Game/Hrot/Fx/Targets", "M_HrotTargetFace"
PATH = f"{DIR}/{NAME}"
R = {"log": []}


def log(m):
    unreal.log_warning(f"[HROT-TARGETFACE] {m}"); R["log"].append(str(m))


def make():
    if EAL.does_asset_exist(PATH):
        f = os.path.join(unreal.Paths.project_content_dir(), "Hrot/Fx/Targets", NAME + ".uasset")
        if os.path.exists(f): os.chmod(f, stat.S_IWRITE | stat.S_IREAD)
        EAL.delete_asset(PATH)
    m = AT.create_asset(NAME, DIR, unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("two_sided", True)
    tex = MEL.create_material_expression(m, unreal.MaterialExpressionTextureSampleParameter2D, -500, 0)
    tex.set_editor_property("parameter_name", "Face")
    tex.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
    rough = MEL.create_material_expression(m, unreal.MaterialExpressionConstant, -300, 200)
    rough.set_editor_property("r", 0.9)
    R["base"] = MEL.connect_material_property(tex, "RGB", unreal.MaterialProperty.MP_BASE_COLOR)
    R["rough"] = MEL.connect_material_property(rough, "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.recompile_material(m)
    EAL.save_asset(PATH)
    log(f"{PATH} written: base {R['base']} roughness {R['rough']}")


try:
    make()
except Exception:
    log(traceback.format_exc())
if os.environ.get("HROT_MATERIAL_OUT"):
    json.dump(R, open(os.environ["HROT_MATERIAL_OUT"], "w", encoding="utf-8"), indent=1)
