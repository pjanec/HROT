"""hrot_sky_assets.py - U-64: the night sky's assets (user 2026-12-28: "could we have some moon and celestial bodies at night?").

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      (no job: builds / refreshes the asset)

/Game/Hrot/Sky/M_HrotStars   the star dome's material: unlit, ADDITIVE, two-sided, no fog - the engine's star field (/Engine/EngineSky/T_Sky_Stars)
                             tiled over /Engine/EngineSky/SM_SkySphere, times the scalar "HrotStars" (0 by day). UHrotSky::Apply (HrotSky.cpp)
                             spawns the dome (100 km) and sets HrotStars from the sun's elevation, the cloud cover and hrot.sky.Stars. Look only.
"""
import os, sys, traceback
import unreal

EAL = unreal.EditorAssetLibrary
MEL = unreal.MaterialEditingLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
STARS = "/Game/Hrot/Sky/M_HrotStars"
TILING = 10.0   # the dome's UVs tiled: smaller, denser stars (BP_Sky_Sphere's own look tiles the same texture)


def log(m): unreal.log_warning(f"[HROT-SKY] {m}")


def stars():
    if EAL.does_asset_exist(STARS): EAL.delete_asset(STARS)
    m = AT.create_asset("M_HrotStars", "/Game/Hrot/Sky", unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_ADDITIVE)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_UNLIT)
    m.set_editor_property("two_sided", True)
    for prop, v in (("use_translucency_vertex_fog", False), ("compute_fog_per_pixel", False), ("apply_cloud_fogging", False)):
        try: m.set_editor_property(prop, v)
        except Exception as e: log(f"(no {prop}: {e})")
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)
    uv = E(unreal.MaterialExpressionTextureCoordinate, -900, 0)
    uv.set_editor_property("u_tiling", TILING); uv.set_editor_property("v_tiling", TILING)
    t = E(unreal.MaterialExpressionTextureSample, -650, 0)
    t.set_editor_property("texture", unreal.load_asset("/Engine/EngineSky/T_Sky_Stars"))
    MEL.connect_material_expressions(uv, "", t, "UVs")
    p = E(unreal.MaterialExpressionScalarParameter, -650, 300)
    p.set_editor_property("parameter_name", "HrotStars"); p.set_editor_property("default_value", 0.0)
    # fewer, finer stars: the texture cubed keeps the bright ones (2026-12-28 stills: the plain texture read as snow)
    pw = E(unreal.MaterialExpressionPower, -450, 0); pw.set_editor_property("const_exponent", 3.0)
    MEL.connect_material_expressions(t, "RGB", pw, "Base")
    # none below the horizon: the view ray's z (the dome is 100 km out; the sea ends nearer, so it showed stars over the sea)
    wp = E(unreal.MaterialExpressionWorldPosition, -1100, 500); cam = E(unreal.MaterialExpressionCameraPositionWS, -1100, 600)
    ray = E(unreal.MaterialExpressionSubtract, -900, 550)
    MEL.connect_material_expressions(wp, "", ray, "A"); MEL.connect_material_expressions(cam, "", ray, "B")
    nrm = E(unreal.MaterialExpressionNormalize, -750, 550); MEL.connect_material_expressions(ray, "", nrm, "VectorInput")
    z = E(unreal.MaterialExpressionComponentMask, -600, 550)
    for c_, v in (("r", False), ("g", False), ("b", True), ("a", False)): z.set_editor_property(c_, v)
    MEL.connect_material_expressions(nrm, "", z, "")
    k = E(unreal.MaterialExpressionConstant, -600, 650); k.set_editor_property("r", 25.0)
    zk = E(unreal.MaterialExpressionMultiply, -450, 550); MEL.connect_material_expressions(z, "", zk, "A"); MEL.connect_material_expressions(k, "", zk, "B")
    sat = E(unreal.MaterialExpressionSaturate, -300, 550); MEL.connect_material_expressions(zk, "", sat, "")
    pm = E(unreal.MaterialExpressionMultiply, -300, 300); MEL.connect_material_expressions(p, "", pm, "A"); MEL.connect_material_expressions(sat, "", pm, "B")
    mul = E(unreal.MaterialExpressionMultiply, -150, 100)
    MEL.connect_material_expressions(pw, "", mul, "A"); MEL.connect_material_expressions(pm, "", mul, "B")
    MEL.connect_material_property(mul, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    MEL.recompile_material(m)
    ok = EAL.save_loaded_asset(m, False)
    log(f"M_HrotStars built, saved {ok}")


try:
    stars()
except Exception:
    log("FAILED " + traceback.format_exc())
