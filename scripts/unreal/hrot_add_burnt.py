"""hrot_add_burnt.py - U-31 / U-31b: lay a terrain's BURNT wood (terrain-to-unreal's <name>.burnt-tall / -trunk / -stump.bin, .burntlogs.bin) into
its EXISTING look level, with the generated burnt trees (hrot_burnt_trees.py -> hrot_burnt_assets.py, /Game/Hrot/BurntTrees) when they exist.

    UnrealEditor.exe <project> -ExecutePythonScript=<this> -unattended -nosplash
        HROT_BURNT_JOB = { "level": "/Game/Maps/front_line_look", "export": <terrain-to-unreal export folder>, "terrain": "front-line", "out": <json> }

Earlier Burnt* actors of the level are removed; nothing else is touched; the level is saved. hrot_look.py's step_burnt runs burnt_into when a
look level is built from scratch. LOOK ONLY - HROT's sight reads the wood's density; no collision (ScatterInstances).
"""
import glob, json, os, traceback
import unreal

R = {"log": []}
LABELS = ("BurntTall_", "BurntTrunk_", "BurntStump_", "BurntLogs_", "BurntFallen_")


def log(m):
    unreal.log_warning(f"[HROT-BURNT] {m}"); R["log"].append(m)


def generated(content_dir):
    """The generated meshes (/Game/Hrot/BurntTrees/SM_HrotBurnt_<Kind>_NN), by kind; empty when hrot_burnt_assets.py has not run."""
    out = {"Tall": [], "Trunk": [], "Stump": [], "Log": [], "Fallen": []}
    for p in sorted(glob.glob(os.path.join(content_dir, "Hrot", "BurntTrees", "SM_HrotBurnt_*.uasset"))):
        n = os.path.basename(p)[:-len(".uasset")]
        k = n.split("_")[2]
        if k in out: out[k].append(f"/Game/Hrot/BurntTrees/{n}.{n}")
    return out


def burnt_into(job, assets, logf=log):
    """job: burntTall / burntTrunk / burntStump / burntLogs / burntFallen (record files); assets: burntTrees / burntLogs / burntFallen (the
    generated meshes, look.py). Earlier Burnt* actors are removed first. Returns (standing, lying)."""
    import sys
    sys.path.insert(0, os.path.dirname(burnt_into.__code__.co_filename))   # no __file__ under -ExecutePythonScript
    import hrot_scatter
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    old = [a for a in eas.get_all_level_actors() if a.get_actor_label().startswith(LABELS)]
    for a in old: eas.destroy_actor(a)
    bt = assets.get("burntTrees") or []
    kinds = (("burntTall", [p for p in bt if "Stump" not in p and "Trunk" not in p]), ("burntTrunk", [p for p in bt if "Trunk" in p]),
             ("burntStump", [p for p in bt if "Stump" in p]))
    n = m = 0
    for key, meshes in kinds:   # each record's field 5 = its HEIGHT (m): every mesh scaled to it by its own bounds
        if job.get(key) and meshes: n += hrot_scatter.scatter_to_height(job[key], meshes, key[0].upper() + key[1:], 800000.0) or 0
    if job.get("burntLogs") and assets.get("burntLogs"):
        m = hrot_scatter.scatter_split(job["burntLogs"], assets["burntLogs"], "BurntLogs", 300000.0, {})
    if job.get("burntFallen") and assets.get("burntFallen"):   # U-31b: fallen trees, branches and all, each at its own mesh's size
        m += hrot_scatter.scatter_split(job["burntFallen"], assets["burntFallen"], "BurntFallen", 300000.0, {})
    if n or m or old:
        logf(f"burnt woods: {n} standing dead trees / trunks / stumps over {sum(len(x) for _, x in kinds)} meshes, {m} lying logs and fallen trees "
             f"over {len(assets.get('burntLogs') or []) + len(assets.get('burntFallen') or [])} meshes (removed {len(old)} earlier Burnt* actors)")
    return n, m


def main():
    JOB = json.load(open(os.environ["HROT_BURNT_JOB"], encoding="utf-8-sig"))
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    if not les.load_level(JOB["level"]): raise RuntimeError("load_level failed: " + JOB["level"])
    content = unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_content_dir())
    g = generated(content)
    if not g["Tall"]: raise RuntimeError("no generated burnt trees under /Game/Hrot/BurntTrees - run hrot_burnt_assets.py first")
    name = JOB["terrain"]; ex = JOB["export"]
    job = {}
    for key, fn_ in (("burntTall", "burnt-tall"), ("burntTrunk", "burnt-trunk"), ("burntStump", "burnt-stump"), ("burntLogs", "burntlogs"), ("burntFallen", "burnt-fallen")):
        p = os.path.join(ex, f"{name}.{fn_}.bin")
        if os.path.exists(p): job[key] = p.replace("\\", "/")
    burnt_into(job, {"burntTrees": g["Tall"] + g["Trunk"] + g["Stump"], "burntLogs": g["Log"], "burntFallen": g["Fallen"]})
    les.save_current_level()
    ok = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
    log("saved" if ok else "some packages FAILED to save")
    return JOB


if os.environ.get("HROT_BURNT_JOB"):   # run as the editor script (hrot_look.py imports burnt_into without it)
    job = None
    try:
        job = main()
    except Exception:
        R["log"].append(traceback.format_exc())
    out = (job or json.load(open(os.environ["HROT_BURNT_JOB"], encoding="utf-8-sig")))["out"]
    json.dump(R, open(out, "w", encoding="utf-8"), indent=1)
    unreal.SystemLibrary.quit_editor()
