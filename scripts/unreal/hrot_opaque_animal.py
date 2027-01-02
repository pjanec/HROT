# U-104 F (live 2027-01-02: "buffalo rendering still wrong (unsorted legs)"): an imported animal whose materials came in TRANSLUCENT (a glTF alphaMode
# BLEND) draws its far legs over its near ones - translucency has no per-pixel depth sort. Every material instance under HROT_ANIMAL_DIR is made
# MASKED (an override on the instance: depth-written, the cut-out kept) and two-sided stays as it was; the before / after blend modes are logged.
#   HROT_ANIMAL_DIR=/Game/Hrot/Animals/NC/Buffalo UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi -unattended
import os, stat
import unreal

D = os.environ.get("HROT_ANIMAL_DIR", "/Game/Hrot/Animals/NC/Buffalo")
EAL = unreal.EditorAssetLibrary
n = 0
for a in unreal.AssetRegistryHelpers.get_asset_registry().get_assets_by_path(D, recursive=True):
    o = a.get_asset()
    if not isinstance(o, (unreal.MaterialInstanceConstant, unreal.Material)): continue
    f = os.path.join(unreal.Paths.project_content_dir(), str(a.package_name)[len("/Game/"):] + ".uasset")
    if os.path.exists(f): os.chmod(f, stat.S_IWRITE | stat.S_IREAD)   # committed assets are read-only here
    if isinstance(o, unreal.Material):
        was = o.get_editor_property("blend_mode")
        if was == unreal.BlendMode.BLEND_TRANSLUCENT:
            o.set_editor_property("blend_mode", unreal.BlendMode.BLEND_OPAQUE); unreal.MaterialEditingLibrary.recompile_material(o)
            EAL.save_asset(str(a.package_name), only_if_is_dirty=False); n += 1
        unreal.log_warning(f"[HROT-OPAQUE] material {a.asset_name}: {was}")
        continue
    base = o.get_base_material()
    was = base.get_editor_property("blend_mode") if base else None
    ov = o.get_editor_property("base_property_overrides")
    cur = ov.get_editor_property("blend_mode") if ov.get_editor_property("override_blend_mode") else was
    unreal.log_warning(f"[HROT-OPAQUE] instance {a.asset_name}: parent {base.get_name() if base else '-'} blend {was}, drawn {cur}")
    # ⚠ measured 2027-01-02 (the buffalo): the editor reads the parent "opaque" while the body RENDERS translucent (GetBlendMode 2 on the component -
    # the glTF import's BLEND material) - so the override is forced whatever the editor reads: MASKED writes depth (the legs sort) and keeps the
    # fur's cut-out edges
    if True:
        ov.set_editor_property("override_blend_mode", True); ov.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
        o.set_editor_property("base_property_overrides", ov)
        unreal.MaterialEditingLibrary.update_material_instance(o)
        EAL.save_asset(str(a.package_name), only_if_is_dirty=False); n += 1
unreal.log_warning(f"[HROT-OPAQUE] {n} made opaque under {D}")
