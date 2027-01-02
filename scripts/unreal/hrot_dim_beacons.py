# U-104 (live 2027-01-02: "the beacons on the police and ambulance are too strong too" - after the helicopters' "position/ac lights and beacons are
# too strong"): every vehicle kit's point lights of the flashing kinds (Beacon, AntiCollision) brought to at most MAX_CD candela and MAX_R cm - the
# lens still glows (M_HrotBeacon), the light it throws is a small pool. The head / tail / brake lights are left alone. Logs every change.
#   UnrealEditor-Cmd <project> -run=pythonscript -script=scripts/unreal/hrot_dim_beacons.py -nullrhi -unattended   (clear read-only first)
import unreal

MAX_CD, MAX_R = 120.0, 300.0
KINDS = ("Beacon", "AntiCollision")
n = 0
for a in unreal.AssetRegistryHelpers.get_asset_registry().get_assets_by_path("/Game/Hrot/Vehicles", recursive=True):
    if str(a.asset_class_path.asset_name) != "HrotVehicleKit": continue
    kit = a.get_asset(); lights = list(kit.get_editor_property("lights")); changed = False
    for i, L in enumerate(lights):
        k = str(L.get_editor_property("light_kind"))
        if k not in KINDS: continue
        cd, r = L.get_editor_property("intensity"), L.get_editor_property("radius")
        if cd > MAX_CD or r > MAX_R:
            L.set_editor_property("intensity", min(cd, MAX_CD)); L.set_editor_property("radius", min(r, MAX_R)); lights[i] = L; changed = True
            unreal.log_warning(f"[HROT-DIM] {a.asset_name} {k}: {cd:.0f} cd / {r:.0f} cm -> {min(cd, MAX_CD):.0f} / {min(r, MAX_R):.0f}")
    if changed:
        kit.set_editor_property("lights", lights)
        unreal.EditorAssetLibrary.save_loaded_asset(kit, False); n += 1
unreal.log_warning(f"[HROT-DIM] {n} kits dimmed")
