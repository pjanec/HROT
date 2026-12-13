"""hrot_rebuild_building_tiles.py - re-import a terrain's building / wall tile meshes from its export (Data/<terrain>/*.bin) IN PLACE: the same
assets, their own materials kept, the level's actors untouched. Made for the 2026-12-13 fix (BuildMesh let Unreal generate lightmap UVs into
UV channel 1, over the house ids - no house but "1" could be damaged).

    HROT_REBUILD_TERRAINS = "cqb-village-green,bt-range"     (editor, -ExecutePythonScript; quits when done)

A tile with NO asset yet (a re-export that added free-standing wall lines: SM_<terrain>_walls_x_y) is built new, with the materials of the
terrain's existing tiles, and its actor ("Walls_x_y", as hrot_look.step_buildings names it) is placed in the level the client opens
(/Game/Maps/<terrain>_look); that level is then saved.
"""
import json, os
import unreal

DATA = os.path.join(unreal.Paths.project_dir(), "Data")
log = lambda m: unreal.log_warning(f"[HROT-REBUILD] {m}")
done = 0
added = 0
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
for terrain in [t.strip() for t in os.environ.get("HROT_REBUILD_TERRAINS", "").split(",") if t.strip()]:
    spec_path = os.path.join(DATA, terrain, f"{terrain}.buildings-mesh.json")
    if not os.path.exists(spec_path): log(f"{terrain}: no {spec_path}"); continue
    tiles = json.load(open(spec_path, encoding="utf-8"))["tiles"]
    n_ = terrain.replace('-', '_')
    path_of = lambda t: f"/Game/Hrot/Buildings/SM_{n_}_{'walls_' if t.get('walls') else ''}{t['tile'][0]}_{t['tile'][1]}"
    fresh = [t for t in tiles if not unreal.EditorAssetLibrary.does_asset_exist(path_of(t))]
    level = f"/Game/Maps/{n_}_look"
    if fresh and not les.load_level(level): log(f"{terrain}: {len(fresh)} new tiles but no level {level} - they are skipped"); fresh = []
    shared = None   # the terrain's materials, from any existing tile (the slots are the same in every tile)
    for t in tiles:
        if unreal.EditorAssetLibrary.does_asset_exist(path_of(t)):
            shared = [m.get_editor_property("material_interface") for m in unreal.load_asset(path_of(t)).get_editor_property("static_materials")]; break
    for t in tiles:
        path = path_of(t); name = path.rsplit("/", 1)[1]
        old = unreal.load_asset(path) if unreal.EditorAssetLibrary.does_asset_exist(path) else None
        if not old and t not in fresh: log(f"{name}: no asset - skipped"); continue
        mats = [m.get_editor_property("material_interface") for m in old.get_editor_property("static_materials")] if old else shared
        if not mats: log(f"{name}: no materials to copy - skipped"); continue
        label = f"{'Walls' if t.get('walls') else 'Buildings'}_{t['tile'][0]}_{t['tile'][1]}" if not old else "HrotRebuildTemp"
        a = unreal.HrotTerrainLibrary.build_mesh(os.path.join(DATA, terrain, t["file"]).replace("\\", "/"), path, mats,
                                                 unreal.Vector(*t["locationCm"]), label)
        if a and old: a.destroy_actor()   # build_mesh places an actor: the level already has its own
        unreal.EditorAssetLibrary.save_asset(path, only_if_is_dirty=False)
        done += 1; added += 0 if old else 1; log(f"{name}: {'rebuilt' if old else 'ADDED to ' + level} from {t['file']}")
    if fresh:
        les.save_current_level(); log(f"{terrain}: level {level} saved")
log(f"finish: {done} tiles rebuilt, {added} of them new")
unreal.SystemLibrary.quit_editor()
