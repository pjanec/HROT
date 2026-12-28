"""hrot_material_usage.py - U-60 (2026-12-28): a bought pack's materials made usable on INSTANCED meshes (the look scatters every tree, shrub and plant
as instanced static meshes). Runs in the editor COMMANDLET:

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      HROT_MATERIAL_USAGE_JOB = { "folders": ["/Game/E11_TropicalIsland", ...], "out" }

📌 Measured on Ko Phawt: the "Tropical Island Environment" pack's jacaranda materials lacked the usage flag (MapCheck: "missing the usage flag
InstancedStaticMeshes ... may not render correctly") and the woods drew as palms only. Every Material under the folders gets the flag and is saved
(material instances inherit it from their parent).
"""
import json, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_MATERIAL_USAGE_JOB"], encoding="utf-8"))
R = {"set": [], "had": 0, "failed": []}
EAL = unreal.EditorAssetLibrary
try:
    reg = unreal.AssetRegistryHelpers.get_asset_registry()
    for folder in JOB["folders"]:
        for ad in reg.get_assets_by_path(folder, recursive=True):
            if str(ad.asset_class_path.asset_name) != "Material": continue
            path = str(ad.package_name); m = unreal.load_asset(path)
            if m.get_editor_property("used_with_instanced_static_meshes"): R["had"] += 1; continue
            m.set_editor_property("used_with_instanced_static_meshes", True)
            unreal.MaterialEditingLibrary.recompile_material(m)
            (R["set"] if EAL.save_loaded_asset(m, False) else R["failed"]).append(path)
except Exception:
    R["err"] = traceback.format_exc()
json.dump(R, open(JOB["out"], "w"), indent=1)
unreal.log_warning(f"[HROT-MATUSE] set {len(R['set'])}, already {R['had']}, failed {len(R['failed'])}")
