#!/usr/bin/env python3
"""look.py — CE-4651 (UL-10): build a LOOK level in Unreal from one exported terrain and render its views to PNG.

    python scripts/terrain-to-unreal.py <terrain> <export>/<name> --look      # the inputs (ground, cover mask, trees, views)
    python scripts/unreal/look.py <export>/<name> --project D:/Work/HrotUnreal/HrotUnreal.uproject --shots <folder>
           [--tree-mesh /Game/... --tree-material /Game/...] [--settle 20] [--keep-open]

Needs the HrotTerrain plugin in the project (tools/unreal/HrotTerrain). The shots land in --shots (never in git); the level is saved as
/Game/Maps/<name>_look.
"""
import argparse, json, os, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))


def free_gb():
    """Free physical memory in GB (Windows), or None."""
    try:
        import ctypes
        class MS(ctypes.Structure):
            _fields_ = [("dwLength", ctypes.c_ulong), ("dwMemoryLoad", ctypes.c_ulong), ("ullTotalPhys", ctypes.c_ulonglong),
                        ("ullAvailPhys", ctypes.c_ulonglong), ("ullTotalPageFile", ctypes.c_ulonglong), ("ullAvailPageFile", ctypes.c_ulonglong),
                        ("ullTotalVirtual", ctypes.c_ulonglong), ("ullAvailVirtual", ctypes.c_ulonglong), ("ullAvailExtendedVirtual", ctypes.c_ulonglong)]
        m = MS(); m.dwLength = ctypes.sizeof(MS)
        ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
        return m.ullAvailPhys / 2**30
    except Exception:
        return None


def find_assets(project):
    """The real assets the project holds (Fab / Megascans / the beech pack), found by NAME — no folder is hard-wired. Returns /Game paths."""
    import glob
    content = os.path.join(os.path.dirname(os.path.abspath(project)), "Content")
    def game(path):
        rel = os.path.relpath(path, content).replace("\\", "/")[:-len(".uasset")]
        return "/Game/" + rel + "." + os.path.basename(rel)
    def one(pattern):
        hits = sorted(glob.glob(os.path.join(content, "**", pattern), recursive=True))
        return game(hits[0]) if hits else None
    def surface(name):   # Megascans surface: its folder name starts with the human name; textures T_<id>_<res>_B / _N / _ORM
        hits = sorted(glob.glob(os.path.join(content, "**", "Surfaces", name + "_*", "**", "T_*_B.uasset"), recursive=True))
        if not hits: return None
        b = hits[0]; base = b[:-len("_B.uasset")]
        return {"B": game(b), "N": game(base + "_N.uasset"), "ORM": game(base + "_ORM.uasset"),
                "MI": game(glob.glob(os.path.join(os.path.dirname(os.path.dirname(b)), "Materials", "MI_*.uasset"))[0])}
    found = {"grass": surface("Grass"), "wildGrass": surface("Wild_Grass"), "forestFloor": surface("Forest_Floor"),
             "rock": surface("Rock_Cliff"), "soil": surface("Soil"), "gravel": surface("Gravel"),
             "plaster": surface("Plaster_Wall"), "roofTiles": surface("Red_Roof_Tiles"), "oldPlaster": surface("Old_Plaster_Wall"),
             "brick": surface("Red_Brick_Wall"), "roofDark": surface("Roof_Tiles"), "wood": surface("Wooden_Planks"), "dirt": surface("Dirt_Ground")}
    def plant(name):   # Megascans plant: its folder starts with the human name; meshes SM_<id>_Var*
        hits = sorted(glob.glob(os.path.join(content, "**", "Plants", name + "_*", "**", "SM_*.uasset"), recursive=True))
        return [game(h) for h in hits]
    found["grassMeshes"] = plant("Rough_Meadow_Grass") + plant("Wild_Grass") + plant("Tall_Grass")[:2]
    found["fernMeshes"] = plant("Fern")
    found["tallGrassMeshes"] = plant("Tall_Grass") + plant("Rough_Meadow_Grass") + plant("Wild_Grass")   # look "tall-grass" meadows (scaled to knee height, PLANT_SCALE)
    # the beech pack ships each tree twice (PivotPainter / SimpleWind wind setups): one set only, and the realistic forest sizes —
    # Forest_01 / 02 are 45-48 m giants (measured: their bounds), Forest_03 … 08 are 8-33 m
    found["trees"] = [game(p) for p in sorted(glob.glob(os.path.join(content, "**", "SimpleWind", "SM_EuropeanBeech_Forest_0[3-8].uasset"), recursive=True))]
    # lone trees (park / street, HROT "tree" points): the free-standing field beech and three forest shapes; shrubs (HROT "scrub": hedges,
    # shrub beds): the young beeches - a beech hedge is the common Central European hedge. Each scaled to HROT's height (hrot_look).
    found["loneTrees"] = [game(p) for p in sorted(glob.glob(os.path.join(content, "**", "SimpleWind", "SM_EuropeanBeech_Field_01.uasset"), recursive=True))
                          + sorted(glob.glob(os.path.join(content, "**", "SimpleWind", "SM_EuropeanBeech_Forest_0[3-5].uasset"), recursive=True))]
    found["shrubs"] = [game(p) for p in sorted(glob.glob(os.path.join(content, "**", "SimpleWind", "SM_EuropeanBeech_Sapling_0[1-4].uasset"), recursive=True))]
    # U-31 a BURNT wood (user 2026-12-18): the Megascans burnt forest floor, burnt standing trees / trunks / stumps, lying logs (burnt + the Nordic log)
    def model(name):   # a Megascans 3D asset: its folder starts with the human name; the medium tier's static mesh
        return [game(h) for h in sorted(glob.glob(os.path.join(content, "**", "3D", name + "_*", "**", "StaticMeshes", "*.uasset"), recursive=True))]
    found["burntFloor"] = surface("Burnt_Forest_Floor")
    found["camoFabric"] = one("MI_CamouflageFabric01B.uasset")   # U-30: the thin roof (HROT "branches": branches or a camouflage net, VT-6)
    # U-31b (user 2026-12-22 "not forced to use one model we have" -> "we can get rid of the original pre-modelled ones as yours look actually
    # better"): ONLY the generated burnt trees (hrot_burnt_trees.py -> hrot_burnt_assets.py, /Game/Hrot/BurntTrees: SM_HrotBurnt_Tall / Trunk /
    # Stump / Log / Fallen_NN) - none generated, no burnt trees (the floor is still drawn)
    gen = lambda kind: [game(p) for p in sorted(glob.glob(os.path.join(content, "Hrot", "BurntTrees", f"SM_HrotBurnt_{kind}_*.uasset")))]
    found["burntTrees"] = gen("Tall") + gen("Trunk") + gen("Stump")
    found["burntLogs"] = gen("Log")
    found["burntFallen"] = gen("Fallen")
    return found


def find_tropical(project):
    """U-60: the tropical plant set (look option "flora": "tropical") - the "Tropical Island Environment" pack (/Game/E11_TropicalIsland) and the
    Megascans tropical plants, found by NAME. Keys as find_assets': trees (the woods, round-robin), loneTrees / shrubs (scaled to HROT's height), fernMeshes."""
    import glob
    content = os.path.join(os.path.dirname(os.path.abspath(project)), "Content")
    def game(path):
        rel = os.path.relpath(path, content).replace("\\", "/")[:-len(".uasset")]
        return "/Game/" + rel + "." + os.path.basename(rel)
    def g(*patterns):
        return [game(p) for pat in patterns for p in sorted(glob.glob(os.path.join(content, pat), recursive=True))]
    E = "E11_TropicalIsland"
    # measured 2026-12-27 (bounds, LOD0 triangles): the pack's palms 11-19 m (1.0-1.6 k tris), its jacaranda 17 m (2.8 k), its "island trees" only 2.6-5 m
    # (bushes); the Megascans palms are 1.5-2 m young plants (shrubs); pachira 20-28 k tris (left out: an undergrowth plant that heavy); Fab
    # "Tropical Plant" is mis-scaled (193 m) - left out
    palm = lambda n: g(f"{E}/E11_Palms/Meshes/SM_nature_palm_kit_tree_{n}_palm.uasset")
    # the woods: 2 of 5 the jacaranda (its 24 m crown closes the canopy - all-palm woods read as a plantation over bare ground, Ko Phawt 2026-12-27)
    # ⚠ the pack's "New" jacaranda never drew in the woods (Ko Phawt 2026-12-28: woods all palm; its lowest point 2.4 m above its origin) - the
    # ORIGINAL one (E11_TreeRestore: base at 0, Nanite, 15.5 k tris)
    jac = g(f"{E}/E11_TreeRestore/Meshes/E11_Original_jacaranda_tree.uasset")
    return {"trees": jac + palm("coconut") + jac + palm("royal") + g(f"{E}/E11_Nature/Meshes/E11_IslandTree_01.uasset"),
            "loneTrees": palm("coconut") + palm("royal") + palm("date") + palm("washington"),
            "shrubs": g("Fab/Megascans/Plants/Cat_Palm_*/**/SM_*.uasset", "Fab/Megascans/Plants/Alexandra_Palm_*/**/SM_*.uasset",
                        "Fab/Megascans/Plants/Tropical_Palm_*/**/SM_*.uasset", f"{E}/E11_Nature/Meshes/E11_IslandTree_03.uasset",
                        f"{E}/E11_NewTrees/Meshes/E11_New_tree_small_02.uasset"),
            "fernMeshes": g(f"{E}/E11_Nature/Meshes/E11_Fern_*.uasset", "Fab/Megascans/Plants/Leather_Fern_*/**/SM_*.uasset",
                            "Fab/Megascans/Plants/Zamia_Palm_*/**/SM_*.uasset")}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("export"); ap.add_argument("--project", required=True); ap.add_argument("--shots", required=True)
    ap.add_argument("--engine", default=r"C:\UE_5.8\UE_5.8"); ap.add_argument("--settle", type=float, default=20)
    ap.add_argument("--tree-mesh"); ap.add_argument("--tree-material"); ap.add_argument("--keep-open", action="store_true")
    ap.add_argument("--wall-material"); ap.add_argument("--roof-material"); ap.add_argument("--no-buildings", action="store_true")
    ap.add_argument("--placeholders", action="store_true", help="ignore the project's real assets (pass 1/2 look)")
    ap.add_argument("--min-free-gb", type=float, default=3.0, help="stop the editor when free memory falls below this")
    ap.add_argument("--width", type=int, default=1920); ap.add_argument("--height", type=int, default=1080)
    ap.add_argument("--sea-bed-level", type=float, default=None, help="b17: the level (m) of a sea drawn as a water SHEET: the ground under it is a wet bed, wet only below that height, no grass there (sparse-sea-mini: 0)")
    ap.add_argument("--water-args", default="", help="b17: passed to hrot_water_mesh.py (a 20 km sea: '--fine=x0,y0,x1,y1 --far-cell 20')")
    ap.add_argument("--terrain", help="HROT's imported terrain folder (its world.geojson): its OSM bridge decks are built (hrot_bridge_mesh.py) and laid")
    a = ap.parse_args()
    folder = os.path.abspath(a.export); name = os.path.basename(folder)
    frame = json.load(open(os.path.join(folder, f"{name}.frame.json"), encoding="utf-8"))
    # ⚠ 2026-12-22 (user, Štěchovice: "cars crossing the river fly above the road", "the river water surface is flat"): the U-29 rebuild (2026-12-19) lost
    # the river's water sheets AND the bridges - their tile files are made by their own scripts and nothing ran them, so the level was built without
    # them and no error said so. ⇒ the look build MAKES both itself, every time, from the export it builds (and --terrain for the bridge decks)
    vec = os.path.join(folder, f"{name}.vectors.geojson")
    if os.path.exists(vec) and '"water"' in open(vec, encoding="utf-8").read():
        r = subprocess.run([sys.executable, os.path.join(HERE, "hrot_water_mesh.py"), folder] + (a.water_args.split() if a.water_args else []), capture_output=True, text=True, encoding="utf-8", errors="replace")
        print("water tiles: " + (r.stdout.strip().splitlines() or ["(none)"])[-1] + (f" - exit {r.returncode}: {r.stderr[-300:]}" if r.returncode else ""))
    if a.terrain:
        r = subprocess.run([sys.executable, os.path.join(HERE, "hrot_bridge_mesh.py"), os.path.abspath(a.terrain), folder], capture_output=True, text=True, encoding="utf-8", errors="replace")
        print("bridges: " + (r.stdout.strip().splitlines() or ["(none)"])[-1] + (f" - exit {r.returncode}: {r.stderr[-300:]}" if r.returncode else ""))
    views = json.load(open(os.path.join(folder, f"{name}.views.json"), encoding="utf-8"))
    os.makedirs(a.shots, exist_ok=True)
    fwd = lambda p: os.path.abspath(p).replace("\\", "/")
    level = "/Game/Maps/" + name.replace("-", "_") + "_look"
    umap = os.path.join(os.path.dirname(os.path.abspath(a.project)), "Content", "Maps", level.rsplit("/", 1)[1] + ".umap")
    if os.path.exists(umap): os.remove(umap)
    u_ = dict(frame["unreal"], r16=fwd(os.path.join(folder, frame["unreal"]["r16"])))
    if u_.get("band"): u_["band"] = dict(u_["band"], r16=fwd(os.path.join(folder, u_["band"]["r16"])))   # U-29: HROT's band, the second landscape
    if u_.get("parts"): u_["parts"] = [dict(q, r16=fwd(os.path.join(folder, q["r16"]))) for q in u_["parts"]]   # U-29 v2: every other part of a sparse terrain
    job = {"terrain": name, "unreal": u_,
           "cover": fwd(os.path.join(folder, f"{name}.cover.png")), "trees": fwd(os.path.join(folder, f"{name}.trees.bin")),
           "mask": views["mask"], "views": views["views"], "level": level, "shots": fwd(a.shots),
           "out": fwd(os.path.join(folder, "look-result.json")), "settleSeconds": a.settle, "width": a.width, "height": a.height,
           "treeMesh": a.tree_mesh, "treeMaterial": a.tree_material, "wallMaterial": a.wall_material, "roofMaterial": a.roof_material,
           "exportDir": fwd(folder), "roads": fwd(os.path.join(folder, f"{name}.roads.png")),
           "grass": fwd(os.path.join(folder, f"{name}.grass.bin")), "ferns": fwd(os.path.join(folder, f"{name}.ferns.bin")),
           "loneTrees": fwd(os.path.join(folder, f"{name}.lonetrees.bin")), "shrubs": fwd(os.path.join(folder, f"{name}.shrubs.bin")),
           "tallGrass": fwd(os.path.join(folder, f"{name}.tallgrass.bin"))}
    if a.sea_bed_level is not None: job["seaBedLevelCm"] = a.sea_bed_level * 100.0   # b17: the ground under a water sheet is a wet bed, wet only below it
    if not a.placeholders:
        job["assets"] = find_assets(a.project)
        print("assets:", json.dumps({k: (v if not isinstance(v, dict) else v["B"]) for k, v in job["assets"].items()}, indent=1))
    # a terrain's look options (<name>.look-options.json beside its export): {"roadMeshes": false} keeps HROT's road-scene meshes OUT of the level
    # (Stechovice, the user 2026-11-23: "the brown asphalt carpet on the top is useless ... wrong height and variously broken"; a rebuild on
    # 2026-11-25 put it back because the removal lived only in a later edit of the level)
    opts_path = os.path.join(folder, f"{name}.look-options.json")
    opts = json.load(open(opts_path, encoding="utf-8")) if os.path.exists(opts_path) else {}
    # {"flora": "tropical"} (U-60, the archipelago; user 2026-12-27 "pls use the tropical island, import from there"): the woods, lone trees, shrubs and
    # the forest floor's ferns drawn with the tropical set (find_tropical) instead of the European beech pack - a set missing from the project keeps the beech
    if opts.get("flora") == "tropical" and job.get("assets"):
        trop = find_tropical(a.project)
        for k, v in trop.items():
            if v: job["assets"][k] = v
        print("flora: tropical -", {k: len(v) for k, v in trop.items()})
    # {"views": [...]}: extra camera views in HROT metres (a filming terrain's parks / streets), the same shape as views.json's -
    # "eye" + yaw/pitch, or "target" + yaw/pitch/distance (the camera behind the target, at least minAboveGround over the target's z)
    import math
    for vw in opts.get("views") or []:
        vw = dict(vw)
        if "eye" not in vw:
            tx, ty, tz = vw["target"]; d = vw["distance"]; yr, pr = math.radians(vw["yaw"]), math.radians(vw["pitch"])
            vw["eye"] = [tx - d * math.cos(pr) * math.sin(yr), ty - d * math.cos(pr) * math.cos(yr),
                         max(tz - d * math.sin(pr), tz + vw.get("minAboveGround", 2.0))]
        ex, ey, ez = vw["eye"]
        vw["unreal"] = {"locationCm": [ex * 100, -ey * 100, ez * 100], "pitch": vw["pitch"], "yaw": vw["yaw"] - 90.0}
        job["views"] = [w for w in job["views"] if w["name"] != vw["name"]] + [vw]
    rm = os.path.join(folder, "roads", f"{name}.roads-mesh.json")   # hrot-ig-export roads: HROT's own TrafficRoadScene (UL-14)
    # {"steepSurface": "forestFloor" | "soil"}: steep ground drawn as earth, not rock - a steppe terrain whose only steep slopes are dug (trench walls, ditch
    # banks; user 2026-12-18: "no one would dug trenches into a hard rock"); default "rock" (a real cliff: Stechovice's valley)
    job["steepSurface"] = opts.get("steepSurface", "rock")
    job["roof"] = opts.get("roof", "branches")   # U-30: a dugout's thin roof - "branches" (the leaf-litter surface) or "camo" (the camouflage fabric)
    for key, fn_ in (("burntTall", f"{name}.burnt-tall.bin"), ("burntTrunk", f"{name}.burnt-trunk.bin"), ("burntStump", f"{name}.burnt-stump.bin"), ("burntLogs", f"{name}.burntlogs.bin"),
                    ("burntFallen", f"{name}.burnt-fallen.bin")):   # U-31 (terrain-to-unreal writes them for a burnt wood)
        if os.path.exists(os.path.join(folder, fn_)): job[key] = fwd(os.path.join(folder, fn_))
    if os.path.exists(rm) and opts.get("roadMeshes", True):
        job["roadMeshes"] = json.load(open(rm, encoding="utf-8")); job["roadMeshDir"] = fwd(os.path.join(folder, "roads"))
    bm = os.path.join(folder, f"{name}.buildings-mesh.json")
    if os.path.exists(bm) and not a.no_buildings:
        job["buildingMeshes"] = json.load(open(bm, encoding="utf-8"))
    job_path = os.path.join(folder, "look-job.json"); json.dump(job, open(job_path, "w"), indent=1)
    if os.path.exists(job["out"]): os.remove(job["out"])
    env = dict(os.environ, HROT_LOOK_JOB=job_path)
    if a.keep_open: env["HROT_LOOK_KEEP_OPEN"] = "1"
    exe = os.path.join(a.engine, "Engine", "Binaries", "Win64", "UnrealEditor.exe")
    t = time.time()
    proc = subprocess.Popen([exe, a.project, f"-ExecutePythonScript={os.path.join(HERE, 'hrot_look.py')}", "-unattended", "-nosplash",
                             "-NoSound", f"-abslog={os.path.join(folder, 'look-editor.log')}"], env=env)
    # ⭐ a memory watchdog: pass 3's first attempt took the whole machine down (the session's memory-pressure stop). Below the floor
    # the editor (and its shader compilers) are stopped and the run reports it, instead of the machine running dry.
    lowest = None
    while proc.poll() is None:
        free = free_gb()
        lowest = free if lowest is None else min(lowest, free)
        if free is not None and free < a.min_free_gb:
            print(f"⛔ free memory {free:.1f} GB < {a.min_free_gb} GB — stopping the editor")
            subprocess.run(["taskkill", "/F", "/T", "/PID", str(proc.pid)], capture_output=True)
            subprocess.run(["taskkill", "/F", "/IM", "ShaderCompileWorker.exe"], capture_output=True)
            break
        time.sleep(5)
    rc = proc.wait()
    print(f"editor exit {rc} after {time.time() - t:.0f} s; lowest free memory {lowest if lowest is None else round(lowest, 1)} GB")
    if os.path.exists(job["out"]):
        r = json.load(open(job["out"], encoding="utf-8"))
        print(json.dumps({k: r.get(k) for k in ("ok", "why", "seconds", "log", "shots")}, indent=1))
    else:
        print("no result — see look-editor.log")
    # ⚠ 2026-12-22 (user, Štěchovice: a shot building collapsed in HROT kept standing in Unreal; a hole drawn as a wall-size dark patch): the client reads
    # the building index from <project>/Data/<terrain> (HrotBuildingDamage::LoadIndex) - the U-29 rebuild built the levels from exports elsewhere and
    # left Data's OLD index (Štěchovice: 403 of 4844 buildings at the same tile / index; four terrains had none) ⇒ HROT's damage hit the wrong buildings.
    # The index of the export the level is built from is copied there, always
    idx = os.path.join(folder, f"{name}.buildings-index.json")
    data = os.path.join(os.path.dirname(os.path.abspath(a.project)), "Data", name)
    if os.path.exists(idx) and os.path.abspath(folder) != os.path.abspath(data):
        import shutil
        os.makedirs(data, exist_ok=True); shutil.copyfile(idx, os.path.join(data, f"{name}.buildings-index.json"))
        print(f"building index -> {data}")
    rd = os.path.join(folder, f"{name}.roads.json")   # U-71: the road net for the client's street lamps (HrotDpsNight.cpp)
    if os.path.exists(rd) and os.path.abspath(folder) != os.path.abspath(data):
        import shutil
        os.makedirs(data, exist_ok=True); shutil.copyfile(rd, os.path.join(data, f"{name}.roads.json"))
        print(f"road net -> {data}")
    # the water (hrot_water_mesh.py tiles) is laid by its own pass into the finished level - run it whenever the terrain has water tiles, so a
    # rebuild never drops the river (2026-11-25: the Stechovice rebuild lost the Vltava, added by hand on 2026-11-23)
    wm = os.path.join(folder, f"{name}.water-mesh.json")
    if os.path.exists(wm):
        wjob = os.path.join(folder, "water-job.json")
        json.dump({"level": level, "export": fwd(folder), "terrain": name, "out": fwd(os.path.join(folder, "water-result.json"))}, open(wjob, "w"), indent=1)
        w = subprocess.run([exe, a.project, f"-ExecutePythonScript={os.path.join(HERE, 'hrot_add_water.py')}", "-unattended", "-nosplash", "-NoSound",
                            f"-abslog={os.path.join(folder, 'water-editor.log')}"], env=dict(os.environ, HROT_WATER_JOB=wjob))
        print(f"water pass exit {w.returncode}: " + (open(os.path.join(folder, "water-result.json"), encoding="utf-8").read()[:300] if os.path.exists(os.path.join(folder, "water-result.json")) else "no result"))


if __name__ == "__main__":
    main()
