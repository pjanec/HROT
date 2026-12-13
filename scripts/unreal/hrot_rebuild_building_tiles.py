"""hrot_rebuild_building_tiles.py - re-import a terrain's building / wall tile meshes from its export (Data/<terrain>/*.bin) IN PLACE: the same
assets, their own materials kept, the level's actors untouched. Made for the 2026-12-13 fix (BuildMesh let Unreal generate lightmap UVs into
UV channel 1, over the house ids - no house but "1" could be damaged).

    HROT_REBUILD_TERRAINS = "cqb-village-green,bt-range"     (editor, -ExecutePythonScript; quits when done)
"""
import json, os
import unreal

DATA = os.path.join(unreal.Paths.project_dir(), "Data")
log = lambda m: unreal.log_warning(f"[HROT-REBUILD] {m}")
done = 0
for terrain in [t.strip() for t in os.environ.get("HROT_REBUILD_TERRAINS", "").split(",") if t.strip()]:
    spec_path = os.path.join(DATA, terrain, f"{terrain}.buildings-mesh.json")
    if not os.path.exists(spec_path): log(f"{terrain}: no {spec_path}"); continue
    for t in json.load(open(spec_path, encoding="utf-8"))["tiles"]:
        name = f"SM_{terrain.replace('-', '_')}_{'walls_' if t.get('walls') else ''}{t['tile'][0]}_{t['tile'][1]}"
        path = f"/Game/Hrot/Buildings/{name}"
        old = unreal.load_asset(path)
        if not old: log(f"{name}: no asset - skipped"); continue
        mats = [m.get_editor_property("material_interface") for m in old.get_editor_property("static_materials")]
        a = unreal.HrotTerrainLibrary.build_mesh(os.path.join(DATA, terrain, t["file"]).replace("\\", "/"), path, mats,
                                                 unreal.Vector(*t["locationCm"]), "HrotRebuildTemp")
        if a: a.destroy_actor()   # build_mesh places an actor: the level already has its own
        unreal.EditorAssetLibrary.save_asset(path, only_if_is_dirty=False)
        done += 1; log(f"{name}: rebuilt from {t['file']}")
log(f"finish: {done} tiles rebuilt")
unreal.SystemLibrary.quit_editor()
