"""hrot_add_furniture.py - U-24: lay a terrain's furniture (scripts/terrain_furniture.py) into its EXISTING look level - Unreal only.

    UnrealEditor.exe <project> -ExecutePythonScript=<this> -unattended -nosplash
        HROT_FURNITURE_JOB = { "level": "/Game/Maps/demo_city_green_look", "export": <terrain-to-unreal export folder>,
                               "terrain": "demo-city-green", "out": <json> }

Earlier Furniture_* actors of the level are removed; each furniture kind becomes one instanced actor Furniture_<kind> (no collision: HROT owns
line of sight and movement, the furniture is a picture like the grass). Then the level is saved. hrot_look.py's step_furniture lays the same
when a look level is built from scratch (furniture_into).
"""
import json, os, traceback
import unreal

R = {"log": []}


def log(m):
    unreal.log_warning(f"[HROT-FURNITURE] {m}"); R["log"].append(m)


def furniture_into(export, terrain, logf=log, cull_cm=6000.0):
    """The furniture of <export>/<terrain>.furniture.json into the CURRENT level (earlier Furniture_* actors removed). Returns the count."""
    fn = os.path.join(export, f"{terrain}.furniture.json")
    if not os.path.exists(fn): logf("no furniture.json - no furniture"); return 0
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    old = [a for a in eas.get_all_level_actors() if a.get_actor_label().startswith("Furniture_")]
    for a in old: eas.destroy_actor(a)
    spec = json.load(open(fn, encoding="utf-8"))
    n = 0
    for f in spec["files"]:
        mesh = unreal.load_asset(f["mesh"])
        if not mesh: logf(f"{f['kind']}: mesh {f['mesh']} NOT FOUND"); continue
        a = unreal.HrotTerrainLibrary.scatter_instances(os.path.join(export, f["file"]).replace("\\", "/"), mesh, None, f"Furniture_{f['kind']}",
                                                        cull_cm, unreal.Vector(1, 1, 1), 0.0)
        if a: n += f["count"]
        logf(f"{f['kind']}: {'placed' if a else 'FAILED'} - {f['count']} pieces")
    logf(f"furniture: {n} pieces in {spec['stats'].get('houses')} houses (removed {len(old)} earlier Furniture_* actors)")
    return n


def main():
    JOB = json.load(open(os.environ["HROT_FURNITURE_JOB"], encoding="utf-8-sig"))
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    if not les.load_level(JOB["level"]): raise RuntimeError("load_level failed: " + JOB["level"])
    furniture_into(JOB["export"], JOB["terrain"])
    les.save_current_level()
    ok = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
    log("saved" if ok else "some packages FAILED to save")
    return JOB


if os.environ.get("HROT_FURNITURE_JOB"):   # run as the editor script (hrot_look.py imports furniture_into without it)
    job = None
    try:
        job = main()
    except Exception:
        R["log"].append(traceback.format_exc())
    out = (job or json.load(open(os.environ["HROT_FURNITURE_JOB"], encoding="utf-8-sig")))["out"]
    json.dump(R, open(out, "w", encoding="utf-8"), indent=1)
    unreal.SystemLibrary.quit_editor()
