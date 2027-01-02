# U-103 (user 2027-01-02: "the fish130 - please break into individual animated models"): imports gltf_split_species.py's per-species glTFs, each into
# /Game/Hrot/Animals/Sea/<Species>/ (one skeletal mesh, its skeleton, its "<Species>_Anim" swim, its materials); writes <dir>/imported.json with each
# mesh's length along its swimming axis (cm, the pack is NOT to real size: the IG scales each creature to its kind).
# HROT_SEA_DIR=<the split dir>  UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi -unattended
import json, os, unreal
D = os.environ["HROT_SEA_DIR"]
sp = json.load(open(os.path.join(D, "species.json")))
tasks = []
for s in sp:
    t = unreal.AssetImportTask(); t.set_editor_property("filename", os.path.join(D, s["name"], s["name"] + ".gltf").replace("\\", "/"))
    t.set_editor_property("destination_path", "/Game/Hrot/Animals/Sea/" + s["name"])
    t.set_editor_property("automated", True); t.set_editor_property("save", True); t.set_editor_property("replace_existing", True)
    tasks.append(t)
unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks(tasks)
out = []
for s in sp:
    m = unreal.load_asset(f"/Game/Hrot/Animals/Sea/{s['name']}/{s['name']}")
    an = unreal.load_asset(f"/Game/Hrot/Animals/Sea/{s['name']}/{s['name']}_Anim")
    e = {"name": s["name"], "mesh": bool(m), "anim": bool(an)}
    if m:
        b = m.get_bounds(); e["extent"] = [round(b.box_extent.x, 1), round(b.box_extent.y, 1), round(b.box_extent.z, 1)]
    out.append(e)
json.dump(out, open(os.path.join(D, "imported.json"), "w"), indent=1)
unreal.log_warning(f"sea species: {sum(1 for e in out if e['mesh'] and e['anim'])} of {len(out)} imported with a swim")
