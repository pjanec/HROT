# U-101 C (user, live lc-showcase-city-life: "the turning animations are not using any of provided standing-turning clips i provided"): every person
# kit gets Unarmed.Stand.TurnL / TurnR - the user's "Left Turn 90" / "Right Turn 90" (RTG_Turn_Left_90 / RTG_Turn_Right_90), the copy in the SAME
# folder as the kit's own idle (each body's retarget). A kit whose folder has no copy is left as it is (the fallback: its idle).
# Run in the editor commandlet; clear read-only first.
import unreal
reg = unreal.AssetRegistryHelpers.get_asset_registry()
done = 0
for a in reg.get_assets_by_path("/Game/Hrot/People", recursive=False):
    if str(a.asset_class_path.asset_name) != "HrotPersonKit": continue
    k = a.get_asset()
    clips = k.get_editor_property("clips")
    idle = clips.get("Unarmed.Stand.Idle")
    if not idle: continue
    folder = idle.get_path_name().rsplit("/", 1)[0]
    added = []
    for role, name in (("Unarmed.Stand.TurnL", "RTG_Turn_Left_90_mixamo_com"), ("Unarmed.Stand.TurnR", "RTG_Turn_Right_90_mixamo_com")):
        clip = unreal.load_asset(f"{folder}/{name}")
        if clip and clip.get_skeleton() == idle.get_skeleton():
            clips[role] = clip; added.append(role)
    if added:
        k.set_editor_property("clips", clips)
        ok = unreal.EditorAssetLibrary.save_loaded_asset(k, False)
        done += 1
        unreal.log_warning(f"turns: {a.asset_name} {added} from {folder} saved {ok}")
    else:
        unreal.log_warning(f"turns: {a.asset_name} - no copy in {folder}")
unreal.log_warning(f"turns: {done} kits")
