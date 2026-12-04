# CE-11084 - the THERMAL picture's post-process material: /Game/Hrot/Fx/Thermal/M_HrotThermal (under /Game/Hrot/Fx, which the client always cooks).
#   UnrealEditor-Cmd <project> -ExecutePythonScript=scripts/unreal/hrot_thermal_material.py -unattended -nullrhi      (HROT_THERMAL_OUT = a result json, optional)
# One pixel shader over the finished frame (after tonemapping, so OUR grey is what shows): per pixel HROT's temperature (the DPS client guide
# "Thermal", HROT's model run by UHrotDpsThermal on the CPU and handed in as parameters) - then white-hot with our gain (R-146):
#   the sky (depth beyond 50 km)                  -> SkyC
#   custom stencil >= Enc.z (32)                  -> a UNIT at Enc.x + (s - Enc.z) * Enc.y deg C
#   custom stencil 1..14  (1 + class id)          -> that class; 0 (untagged, the landscape) -> the class Sky.w ("open")
#   a class pixel: T = flat + gain * (max(0, N . sun) - sinEl), what a camera reads = eps * T + (1 - eps) * skyC   (HROT's per-pixel sun term)
# Parameters (UHrotDpsThermal::Update): Flat0..3 / Gain0..3 / Eps0..3 (the 14 classes, 4 per vector), Sun (Unreal direction xyz, w = sin elevation),
# Sky (x skyC, y the gain's cold end, z its hot end, w the landscape's class), Enc (x TempBase, y TempStep, z the first unit stencil),
# Hb0..63: 16 hot-end boxes (HROT: an engine's hot end is a slab over the hull's front / rear third) - per box the centre (camera-relative cm) + its
# deg C in w (w <= -1000 ends the list), then its three axes divided by their half extents; the first axis's w = the hull's stencil: only those
# pixels take the box (a wheel at the running gear's deg C or the gun inside the slab keeps its own - gateway T-090). A tag is used only where custom depth = scene depth.
import json, os, stat, traceback
import unreal

AT = unreal.AssetToolsHelpers.get_asset_tools()
MEL = unreal.MaterialEditingLibrary
EAL = unreal.EditorAssetLibrary
DIR, NAME = "/Game/Hrot/Fx/Thermal", "M_HrotThermal"
PATH = f"{DIR}/{NAME}"
R = {"log": []}


def log(m):
    unreal.log_warning(f"[HROT-THERMAL] {m}"); R["log"].append(str(m))


def prop(o, name, value):
    try:
        o.set_editor_property(name, value); return True
    except Exception as e:
        log(f"{name}: {e}"); return False


def enum(cls, *names):
    for n in names:
        if hasattr(cls, n): return getattr(cls, n)
    raise RuntimeError(f"{cls}: none of {names}")


CODE = r"""
float flat[14] = { Flat0.x, Flat0.y, Flat0.z, Flat0.w, Flat1.x, Flat1.y, Flat1.z, Flat1.w, Flat2.x, Flat2.y, Flat2.z, Flat2.w, Flat3.x, Flat3.y };
float gain[14] = { Gain0.x, Gain0.y, Gain0.z, Gain0.w, Gain1.x, Gain1.y, Gain1.z, Gain1.w, Gain2.x, Gain2.y, Gain2.z, Gain2.w, Gain3.x, Gain3.y };
float eps[14]  = { Eps0.x,  Eps0.y,  Eps0.z,  Eps0.w,  Eps1.x,  Eps1.y,  Eps1.z,  Eps1.w,  Eps2.x,  Eps2.y,  Eps2.z,  Eps2.w,  Eps3.x,  Eps3.y };
float4 hb[64] = { Hb0, Hb1, Hb2, Hb3, Hb4, Hb5, Hb6, Hb7, Hb8, Hb9, Hb10, Hb11, Hb12, Hb13, Hb14, Hb15, Hb16, Hb17, Hb18, Hb19, Hb20, Hb21, Hb22, Hb23, Hb24, Hb25, Hb26, Hb27, Hb28, Hb29, Hb30, Hb31, Hb32, Hb33, Hb34, Hb35, Hb36, Hb37, Hb38, Hb39, Hb40, Hb41, Hb42, Hb43, Hb44, Hb45, Hb46, Hb47, Hb48, Hb49, Hb50, Hb51, Hb52, Hb53, Hb54, Hb55, Hb56, Hb57, Hb58, Hb59, Hb60, Hb61, Hb62, Hb63 };
float s = round(Stencil);
// a tag counts only where its own surface is what the camera sees (custom depth is drawn regardless of what stands in front)
if (CustomDepth > Depth * 1.002 + 5.0) s = 0.0;
float T;
if (Depth > 5000000.0) { T = Sky.x; }
else if (s >= Enc.z)
{
    T = Enc.x + (s - Enc.z) * Enc.y;
    // HROT's hot end: an engine's front / rear third of the hull (oriented boxes, camera-relative cm: centre + T, then the 3 axes / half extent)
    for (int b = 0; b < 16; b++)
    {
        float4 C = hb[4 * b];
        if (C.w <= -1000.0) break;
        float3 d = P - C.xyz;
        if (abs(s - hb[4 * b + 1].w) < 0.5 && abs(dot(d, hb[4 * b + 1].xyz)) <= 1.0 && abs(dot(d, hb[4 * b + 2].xyz)) <= 1.0 && abs(dot(d, hb[4 * b + 3].xyz)) <= 1.0) { T = C.w; break; }
    }
}
else
{
    int c = s >= 1.0 ? (int)s - 1 : (int)Sky.w;
    c = clamp(c, 0, 13);
    float t = flat[c] + gain[c] * (max(0.0, dot(normalize(N), Sun.xyz)) - Sun.w);
    T = eps[c] * t + (1.0 - eps[c]) * Sky.x;
}
float g = saturate((T - Sky.y) / max(0.001, Sky.z - Sky.y));
return float3(g, g, g);
"""

VECTORS = [f"Flat{k}" for k in range(4)] + [f"Gain{k}" for k in range(4)] + [f"Eps{k}" for k in range(4)] + ["Sun", "Sky", "Enc"] + [f"Hb{i}" for i in range(64)]


def make():
    if EAL.does_asset_exist(PATH):
        f = os.path.join(unreal.Paths.project_content_dir(), "Hrot/Fx/Thermal", NAME + ".uasset")
        if os.path.exists(f): os.chmod(f, stat.S_IWRITE | stat.S_IREAD)
        EAL.delete_asset(PATH)
    m = AT.create_asset(NAME, DIR, unreal.Material, unreal.MaterialFactoryNew())
    prop(m, "material_domain", unreal.MaterialDomain.MD_POST_PROCESS)
    prop(m, "blendable_location", enum(unreal.BlendableLocation, "BL_SCENE_COLOR_AFTER_TONEMAPPING", "BL_AFTER_TONEMAPPING"))
    E = lambda cls, x, y: MEL.create_material_expression(m, cls, x, y)

    def tex(ident, y):
        t = E(unreal.MaterialExpressionSceneTexture, -1200, y)
        prop(t, "scene_texture_id", enum(unreal.SceneTextureId, *ident))
        return t
    normal = tex(("PPI_WORLD_NORMAL",), -400)
    depth = tex(("PPI_SCENE_DEPTH",), -250)
    stencil = tex(("PPI_CUSTOM_STENCIL",), -100)
    cdepth = tex(("PPI_CUSTOM_DEPTH",), 50)
    cmask = E(unreal.MaterialExpressionComponentMask, -1000, 50); prop(cmask, "r", True); prop(cmask, "g", False); prop(cmask, "b", False); prop(cmask, "a", False)
    R["customDepth"] = MEL.connect_material_expressions(cdepth, "Color", cmask, "")
    wpos = E(unreal.MaterialExpressionWorldPosition, -1200, 200)
    prop(wpos, "world_position_shader_offset", enum(unreal.WorldPositionIncludedOffsets, "WPT_CAMERA_RELATIVE", "WPT_CAMERA_RELATIVE_WORLD_POSITION"))
    nmask = E(unreal.MaterialExpressionComponentMask, -1000, -400); prop(nmask, "r", True); prop(nmask, "g", True); prop(nmask, "b", True); prop(nmask, "a", False)
    dmask = E(unreal.MaterialExpressionComponentMask, -1000, -250); prop(dmask, "r", True); prop(dmask, "g", False); prop(dmask, "b", False); prop(dmask, "a", False)
    smask = E(unreal.MaterialExpressionComponentMask, -1000, -100); prop(smask, "r", True); prop(smask, "g", False); prop(smask, "b", False); prop(smask, "a", False)
    R["normal"] = MEL.connect_material_expressions(normal, "Color", nmask, "")
    R["depth"] = MEL.connect_material_expressions(depth, "Color", dmask, "")
    R["stencil"] = MEL.connect_material_expressions(stencil, "Color", smask, "")

    c = E(unreal.MaterialExpressionCustom, -500, 0)
    prop(c, "code", CODE)
    prop(c, "output_type", enum(unreal.CustomMaterialOutputType, "CMOT_FLOAT3"))
    prop(c, "description", "HrotThermal")
    names = ["N", "Depth", "Stencil", "CustomDepth", "P"] + VECTORS
    ins = []
    for n in names:
        ci = unreal.CustomInput(); ci.set_editor_property("input_name", n); ins.append(ci)
    prop(c, "inputs", ins)
    ok = [MEL.connect_material_expressions(nmask, "", c, "N"), MEL.connect_material_expressions(dmask, "", c, "Depth"), MEL.connect_material_expressions(smask, "", c, "Stencil"),
          MEL.connect_material_expressions(cmask, "", c, "CustomDepth"), MEL.connect_material_expressions(wpos, "", c, "P")]
    for i, n in enumerate(VECTORS):
        p = E(unreal.MaterialExpressionVectorParameter, -900, 300 + 60 * i)
        prop(p, "parameter_name", n)
        if n.startswith("Hb") and int(n[2:]) % 4 == 0: prop(p, "default_value", unreal.LinearColor(0.0, 0.0, 0.0, -2000.0))   # no box
        ok.append(MEL.connect_material_expressions(p, "RGBA", c, n))   # RGBA: all four (the default output is RGB)
    R["inputsConnected"] = ok
    R["emissive"] = MEL.connect_material_property(c, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)
    MEL.recompile_material(m)
    EAL.save_asset(PATH)
    log(f"{PATH} written: inputs {sum(1 for x in ok if x)} of {len(ok)}, normal {R['normal']} depth {R['depth']} stencil {R['stencil']} emissive {R['emissive']}")


try:
    make()
except Exception:
    log(traceback.format_exc())
if os.environ.get("HROT_THERMAL_OUT"):
    json.dump(R, open(os.environ["HROT_THERMAL_OUT"], "w", encoding="utf-8"), indent=1)
