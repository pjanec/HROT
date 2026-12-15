"""hrot_ground_cut.py - U-21 (2026-12-15): HROT's craters CUT out of every look level's ground (MF_HrotGroundCut -> the opacity mask; the client
puts a bowl mesh of HROT's profile under each cut). hrot_look.py wires it into a NEW ground material; this patches the EXISTING ones in place
(/Game/Hrot/M_HrotGround_*): masked, the function's Keep on the opacity mask. Idempotent (an already-masked material is left alone).

    UnrealEditor-Cmd.exe <project> -run=pythonscript -script=<this>     (build MF_HrotGroundCut first: hrot_shotfx_assets.py, HROT_SHOTFX_ONLY=ground_cut)
"""
import unreal

MEL, EAL = unreal.MaterialEditingLibrary, unreal.EditorAssetLibrary


def cut(m):
    """make ground material m cut the craters; returns True when changed"""
    if m.get_editor_property("blend_mode") == unreal.BlendMode.BLEND_MASKED: return False
    fn = unreal.load_asset("/Game/Hrot/Fx/MF_HrotGroundCut")
    if not fn: raise RuntimeError("MF_HrotGroundCut is not built")
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    call = MEL.create_material_expression(m, unreal.MaterialExpressionMaterialFunctionCall, -600, 3400)
    call.set_material_function(fn)
    MEL.connect_material_property(call, "Keep", unreal.MaterialProperty.MP_OPACITY_MASK)
    MEL.recompile_material(m)
    return True


if __name__ == "__main__":
    for path in EAL.list_assets("/Game/Hrot", recursive=False):
        name = path.split("/")[-1].split(".")[0]
        if not name.startswith("M_HrotGround_"): continue
        m = unreal.load_asset(path)
        if not isinstance(m, unreal.Material): continue
        changed = cut(m)
        if changed:
            EAL.save_loaded_asset(m, False)
        unreal.log_warning(f"[HROT-GROUNDCUT] {name}: {'cut wired' if changed else 'already masked'}")
