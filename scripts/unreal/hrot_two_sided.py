# U-99 (user, live 2027-01-01: the paramedic's "cap is turning depending on what side i am looking from, his hands are going behind his back in weird
# angles (rendering order)" · the buffalo: "all 4 legs are rendered after the body so legs on the other side of the body are seen"): both models'
# faces are wound inside out (their materials are OPAQUE and one-sided - measured) so the FAR side was drawn. Their material instances get the
# Two Sided override: both sides drawn, depth-sorted, each shaded by its own facing. Run in the editor commandlet; clear read-only first.
import unreal
MESHES = ["/Game/Hrot/People/Doctor/SK_Doctor", "/Game/Hrot/Animals/NC/Buffalo/buffalo/SkeletalMeshes/buffalo"]
for path in MESHES:
    m = unreal.load_asset(path)
    if not m: unreal.log_warning(f"two-sided: {path} missing"); continue
    for sm in m.materials:
        mi = sm.material_interface
        if not isinstance(mi, unreal.MaterialInstanceConstant): continue
        o = mi.get_editor_property("base_property_overrides")
        o.set_editor_property("override_two_sided", True); o.set_editor_property("two_sided", True)
        mi.set_editor_property("base_property_overrides", o)
        unreal.MaterialEditingLibrary.update_material_instance(mi)
        ok = unreal.EditorAssetLibrary.save_loaded_asset(mi, False)
        unreal.log_warning(f"two-sided: {mi.get_path_name()} saved {ok}")
