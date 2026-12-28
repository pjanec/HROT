"""hrot_stream_assets.py - U-66 (CE-11139, gateway DD-050): the hose's water stream material (user 2026-12-28: "hrot added water spray arc ...
unreal needs to render it").

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      (no job: builds / refreshes the asset)

/Game/Hrot/Fx/M_HrotLiquidStream   AHrotLiquidStream's tube (bent /Engine/BasicShapes/Cylinder pieces): translucent, lit, two-sided, used with
                                   spline meshes; the Water plugin's foam texture runs along the tube (the flow), white where it foams, a pale
                                   blue-grey glassy water between. HrotOpacity (scalar, 1) scales it. Look only.
"""
import traceback
import unreal

EAL = unreal.EditorAssetLibrary
MEL = unreal.MaterialEditingLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
PATH = "/Game/Hrot/Fx/M_HrotLiquidStream"
FOAM = "/Water/Textures/Foam/T_WaterFlow_01_Foam_Tiled"


def log(m): unreal.log_warning(f"[HROT-STREAM] {m}")


def build():
    if EAL.does_asset_exist(PATH): EAL.delete_asset(PATH)
    folder, name = PATH.rsplit("/", 1)
    m = AT.create_asset(name, folder, unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    m.set_editor_property("two_sided", True)
    try: m.set_editor_property("translucency_lighting_mode", unreal.TranslucencyLightingMode.TLM_VOLUMETRIC_NON_DIRECTIONAL)
    except Exception as e: log(f"(lighting mode: {e})")
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    def const(v, x, y):
        c = E(unreal.MaterialExpressionConstant, x, y); c.set_editor_property("r", v); return c
    def col(rgb, x, y):
        c = E(unreal.MaterialExpressionConstant3Vector, x, y); c.set_editor_property("constant", unreal.LinearColor(*rgb, 1)); return c
    uv = E(unreal.MaterialExpressionTextureCoordinate, -1400, 0)
    uv.set_editor_property("u_tiling", 2.0); uv.set_editor_property("v_tiling", 1.0)
    pan = E(unreal.MaterialExpressionPanner, -1200, 0)
    pan.set_editor_property("speed_x", 0.0); pan.set_editor_property("speed_y", -2.5)   # along the cylinder's height = along the stream
    MEL.connect_material_expressions(uv, "", pan, "Coordinate")
    t = E(unreal.MaterialExpressionTextureSample, -950, 0)
    t.set_editor_property("texture", unreal.load_asset(FOAM))
    MEL.connect_material_expressions(pan, "", t, "UVs")
    base = E(unreal.MaterialExpressionLinearInterpolate, -600, -100)
    MEL.connect_material_expressions(col((0.50, 0.58, 0.64), -850, -250), "", base, "A")
    MEL.connect_material_expressions(col((0.95, 0.97, 1.0), -850, -150), "", base, "B")
    MEL.connect_material_expressions(t, "R", base, "Alpha")
    MEL.connect_material_property(base, "", unreal.MaterialProperty.MP_BASE_COLOR)
    op = E(unreal.MaterialExpressionLinearInterpolate, -600, 150)
    MEL.connect_material_expressions(const(0.35, -850, 150), "", op, "A")
    MEL.connect_material_expressions(const(0.9, -850, 230), "", op, "B")
    MEL.connect_material_expressions(t, "R", op, "Alpha")
    p = E(unreal.MaterialExpressionScalarParameter, -600, 320); p.set_editor_property("parameter_name", "HrotOpacity"); p.set_editor_property("default_value", 1.0)
    mul = E(unreal.MaterialExpressionMultiply, -350, 200)
    MEL.connect_material_expressions(op, "", mul, "A"); MEL.connect_material_expressions(p, "", mul, "B")
    MEL.connect_material_property(mul, "", unreal.MaterialProperty.MP_OPACITY)
    MEL.connect_material_property(const(0.25, -350, 400), "", unreal.MaterialProperty.MP_ROUGHNESS)
    MEL.connect_material_property(const(0.5, -350, 480), "", unreal.MaterialProperty.MP_SPECULAR)
    try: MEL.set_material_usage(m, unreal.MaterialUsage.MATUSAGE_SPLINE_MESH)
    except Exception as e: log(f"usage spline mesh: {e}")
    MEL.recompile_material(m)
    log(f"M_HrotLiquidStream built, saved {EAL.save_loaded_asset(m, False)}")


try:
    build()
except Exception:
    log("FAILED " + traceback.format_exc())
