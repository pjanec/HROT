#!/usr/bin/env python3
"""PLAN_Build_OSM_Coarse_Insets step 9 — the OSM import wizard WALKED like a person (DESIGN_Terrain_From_OSM §15): the real editor in a plain Xvfb
(the tutorials' recipe: NOTE_Coordinator_To_Ui_Walk_Recipe_And_Scope), driven ONLY through POST /ui/input (clicks, drags, keys, text in window pixels),
read back through GET /ui/osm-wizard (the wizard as last drawn) and screen captures. The map data comes from the small test area's .osm (HROT_OSM_FILE —
Overpass is unreachable from the cloud VM); the DEM and netconvert are live. Content goes to a scratch staging root (FDP_STAGING_ROOT), never the repo.

  scripts/walk-osm-coarse-insets.py WORKDIR [--keep]
    WORKDIR  scratch folder (the .osm is downloaded there once; shots/ and staging/ go there)
    --keep   leave the editor running at the end

Exit 0 = every step's expected state was read back; else 1 with the step named. Frames in WORKDIR/shots (never committed — CLAUDE.md "no screenshots in git")."""
import json, os, subprocess, sys, time, urllib.request, urllib.parse

PORT, DISPLAY = 8131, ":97"
AREA = (49.846, 14.400, 49.874, 14.416)                        # PLAN §4 — S, W, N, E
INSETS = {"stechovice": (49.8497, 14.4034, 49.8523, 14.4076), "hradistko": (49.8676, 14.4070, 49.8702, 14.4112)}
NEAR = (49.8536, 14.4034, 49.8556, 14.4060)                    # ~150 m north of stechovice: too close (needs 200 m) ⇒ red, then Merge
DENSE = (49.8495, 14.4030, 49.8525, 14.4080)                   # one box alone ⇒ a dense 1 m terrain (today's path)
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RUNNER = os.environ.get("HROT_WALK_RUNNER") or os.path.join(ROOT, "Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll")   # a build elsewhere (a smoke run may hold the default bin)
NOPROXY = urllib.request.build_opener(urllib.request.ProxyHandler({}))


class WalkFailed(Exception): pass


PROCS = []   # what start() launched, stopped by stop()


def api(method, path, body=None, timeout=30):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(f"http://localhost:{PORT}{path}", data=data, method=method, headers={"Content-Type": "application/json"})
    with NOPROXY.open(req, timeout=timeout) as r:
        txt = r.read().decode()
    return json.loads(txt) if txt else {}


def ui(body): return api("POST", "/ui/input", body)
def wiz(): return api("GET", "/ui/osm-wizard")["data"]
def screen(lat, lon): return api("GET", f"/ui/osm-wizard/screen?lat={lat}&lon={lon}")["data"]


def click(x, y): ui({"click": {"x": round(x), "y": round(y), "button": 0}}); time.sleep(0.6)
def text(t): ui({"text": t}); time.sleep(0.6)
def key(k): ui({"key": k}); time.sleep(0.6)
def drag(a, b, steps=12): ui({"drag": {"from": {"x": round(a[0]), "y": round(a[1])}, "to": {"x": round(b[0]), "y": round(b[1])}, "steps": steps}}); time.sleep(1.2)


def rect(w, key_):
    r = w.get("rects", {}).get(key_)
    if r is None: raise WalkFailed(f"the wizard drew no '{key_}' (drawn: {sorted(w.get('rects', {}))[:40]})")
    return r


def click_rect(key_): r = rect(wiz(), key_); click(r["cx"], r["cy"])


def wait(pred, what, seconds=60):
    t = time.time()
    while time.time() - t < seconds:
        w = wiz()
        if pred(w): return w
        time.sleep(1)
    raise WalkFailed(f"timed out waiting for {what}: {json.dumps(wiz())[:600]}")


SHOT = [0]
def shot(workdir, name):
    SHOT[0] += 1
    time.sleep(1.0)   # software GL is slow
    path = os.path.join(workdir, "shots", f"{SHOT[0]:02d}-{name}.png")
    subprocess.run(["import", "-window", "root", path], env=dict(os.environ, DISPLAY=DISPLAY), check=True)
    print("  frame", path, flush=True)
    return path


def corners(box):
    """The SW and NE corners of a box on the map as last drawn; refuses when either is off the canvas."""
    s, w_, n, e = box
    a, b = screen(s, w_), screen(n, e)
    if not (a["insideCanvas"] and b["insideCanvas"]): raise WalkFailed(f"the box {box} is not on the map canvas: {a} {b}")
    return (a["x"], a["y"]), (b["x"], b["y"])


def fit(box, workdir):
    """Like a person: pan (a right-button drag) until the box is centred, then zoom (the wheel over the canvas centre) until it fills a fair part of the map."""
    for _ in range(16):
        c = wiz()["canvas"]
        cx, cy = c["x"] + c["w"] / 2, c["y"] + c["h"] / 2
        a, b = screen(box[0], box[1]), screen(box[2], box[3])
        mx, my = (a["x"] + b["x"]) / 2, (a["y"] + b["y"]) / 2
        vx, vy = cx - mx, cy - my
        if abs(vx) > 0.1 * c["w"] or abs(vy) > 0.1 * c["h"]:
            vx = max(-(c["w"] / 2 - 30), min(c["w"] / 2 - 30, vx)); vy = max(-(c["h"] / 2 - 30), min(c["h"] / 2 - 30, vy))
            ui({"drag": {"from": {"x": round(cx - vx / 2), "y": round(cy - vy / 2)}, "to": {"x": round(cx + vx / 2), "y": round(cy + vy / 2)}, "button": 1, "steps": 10}})
            time.sleep(1.2); continue
        big = max(abs(b["x"] - a["x"]) / c["w"], abs(b["y"] - a["y"]) / c["h"])   # the larger side, as a share of the canvas
        inside = a["insideCanvas"] and b["insideCanvas"]
        if inside and 0.3 < big < 0.9: return
        ui({"move": {"x": round(cx), "y": round(cy)}}); time.sleep(0.3)
        ui({"wheel": -1 if (not inside or big >= 0.9) else 1}); time.sleep(0.8)
    raise WalkFailed(f"could not fit {box} on the map")


def union(p, q): return (min(p[0], q[0]), min(p[1], q[1]), max(p[2], q[2]), max(p[3], q[3]))


def gbox(b): return (b["south"], b["west"], b["north"], b["east"])


def reshape(target, workdir, current):
    """Like a person: drag the current box's NW corner handle onto the target's NW corner, then its SE handle onto the target's SE corner (a drag that starts
    INSIDE a box moves it; on a handle it resizes; outside, it draws a new one — OsmMapView.HandleInput)."""
    fit(union(current, target), workdir)
    s_, w_, n, e = current
    a, b = screen(n, w_), screen(target[2], target[1])
    drag((a["x"], a["y"]), (b["x"], b["y"]))
    cur = current_box(); fit(union(cur, target), workdir)
    a, b = screen(cur[0], cur[3]), screen(target[0], target[3])
    drag((a["x"], a["y"]), (b["x"], b["y"]))


def current_box():
    m = wiz()
    if m.get("tool") == "Inset" and m.get("selectedInset") is not None and m.get("insets"): return gbox(m["insets"][m["selectedInset"]]["box"])
    return gbox(m["box"])


def near(p, q, tol=0.0004):   # ~30-45 m: a person's mouse on a ~7 km map
    return all(abs(x - y) <= tol for x, y in zip(p, q))


def rename(i, name):
    """Like a person: click the row's name, select all (Ctrl+A), type, Enter."""
    click_rect(f"row.name:{i}")
    ui({"keyDown": "Ctrl"}); time.sleep(0.2); ui({"key": "A"}); time.sleep(0.4); ui({"keyUp": "Ctrl"}); time.sleep(0.3)
    text(name); key("Enter")


def start(workdir):
    os.makedirs(os.path.join(workdir, "shots"), exist_ok=True)
    osm = os.path.join(workdir, "area.osm")
    if not os.path.exists(osm):
        s, w_, n, e = AREA
        url = f"https://api.openstreetmap.org/api/0.6/map?bbox={w_},{s},{e},{n}"
        urllib.request.urlretrieve(url, osm)   # the OSM main API (reachable; Overpass is not)
    PROCS.append(subprocess.Popen(["Xvfb", DISPLAY, "-screen", "0", "2200x1240x24"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL))
    time.sleep(1.5)
    env = dict(os.environ, DISPLAY=DISPLAY, LIBGL_ALWAYS_SOFTWARE="1", GALLIUM_DRIVER="llvmpipe", HROT_DEBUG_API_PORT=str(PORT),
               HROT_OSM_FILE=osm, FDP_STAGING_ROOT=os.path.join(workdir, "staging"))
    log = open(os.path.join(workdir, "editor.log"), "w")
    PROCS.append(subprocess.Popen(["dotnet", RUNNER, "--mode", "editor"], env=env, stdout=log, stderr=subprocess.STDOUT, cwd=os.path.dirname(RUNNER)))
    if not log_says(workdir, "bootstrap complete", 300): raise WalkFailed("the editor's cluster did not boot in 5 min (see editor.log)")
    time.sleep(5)   # the Start surface draws a few frames after the bootstrap


def log_says(workdir, needle, seconds):
    """The editor's own log line for a state the debug API does not expose (bootstrap, a terrain committed). Polled; the log is ours."""
    t = time.time()
    while time.time() - t < seconds:
        try:
            with open(os.path.join(workdir, "editor.log"), encoding="utf-8", errors="replace") as f:
                if needle in f.read(): return True
        except FileNotFoundError: pass
        time.sleep(2)
    return False


def stop():
    """Only the processes THIS walk started (⛔ never a pattern kill: a scenario-regression run's editors match it too)."""
    for p in reversed(PROCS):
        p.terminate()
        try: p.wait(15)
        except subprocess.TimeoutExpired: p.kill()


def open_wizard_from_a_blank_scenario(workdir, terrain):
    """The wizard is not offered on the Start surface (allowedInIdle: false, R-4151), so a person first makes a blank scenario: File ▸ New ▸ New Scenario… ▸
    Blank, on a terrain ▸ <terrain> ▸ OK ▸ Create — then File ▸ New ▸ Terrain from OpenStreetMap…. Window pixels measured on the 2200 × 1200 editor window
    (`import -window root` y − 20); each step is checked by what it opens."""
    click(42, 16); click(30, 65); click(626, 65)          # File ▸ New ▸ New Scenario…
    click(78, 123); click(172, 143); click(79, 686)       # expand "Blank, on a terrain", the terrain, OK
    time.sleep(1.5); click(590, 566)                      # Create (the proposed name)
    if not log_says(workdir, f"Terrain '{terrain}' committed", 180): raise WalkFailed(f"the blank scenario on '{terrain}' did not load (see editor.log)")
    time.sleep(5); shot(workdir, "scenario")
    click(42, 16); click(30, 65); click(738, 83)          # File ▸ New ▸ Terrain from OpenStreetMap…
    wait(lambda m: m.get("open") and m.get("step") == "Area", "the wizard on its Area step", 20)
    shot(workdir, "wizard")


def walk_two_insets(workdir):
    click_rect("search"); text("Stechovice"); key("Enter")
    wait(lambda m: m["searchResults"] >= 1, "search results", 30); shot(workdir, "search")
    click_rect("result:0")
    m = wait(lambda m: m.get("box") is not None, "the place's box", 20)
    if not any(f["severity"] == "Recommendation" for f in m["findings"]): raise WalkFailed(f"the place's box ({m['box']}) is over 6 x 6 km and must be an amber recommendation: {m['findings']}")
    shot(workdir, "place-amber")
    reshape(AREA, workdir, current_box())
    if not near(current_box(), AREA): raise WalkFailed(f"the area is {current_box()}, wanted {AREA}")
    click_rect("tool:inset")
    fit(AREA, workdir)
    for i, (name, b) in enumerate(INSETS.items()):
        a, c = screen(b[2], b[1]), screen(b[0], b[3]); drag((a["x"], a["y"]), (c["x"], c["y"]))
        m = wiz()
        if len(m["insets"]) != i + 1 or not near(gbox(m["insets"][i]["box"]), b, 0.0003): raise WalkFailed(f"inset {name}: {m['insets']}")
        rename(i, name)
    m = wiz()
    if [x["name"] for x in m["insets"]] != list(INSETS) or m["findings"] or m["outerCellM"] != 20: raise WalkFailed(f"two named insets, no finding, 20 m: {m}")
    shot(workdir, "two-insets")
    a, c = screen(NEAR[2], NEAR[1]), screen(NEAR[0], NEAR[3]); drag((a["x"], a["y"]), (c["x"], c["y"]))
    m = wiz()
    if not (any(f["severity"] == "Hard" and "needs 200 m" in f["text"] for f in m["findings"]) and "merge" in m["rects"] and m["primaryRefusal"]): raise WalkFailed(f"too close must be red with Merge and Next refused: {m}")
    shot(workdir, "too-close")
    click_rect("merge")
    m = wiz()
    if len(m["insets"]) != 2 or m["findings"] or m["primaryRefusal"]: raise WalkFailed(f"after Merge: {m}")
    shot(workdir, "merged")
    click_rect("btn:primary"); wait(lambda m: m["step"] == "Options", "Options", 10)
    click_rect("field:name"); text("osm-two-insets"); key("Enter")
    wait(lambda m: m["name"] == "osm-two-insets" and not m["primaryRefusal"], "the name", 10)
    click_rect("btn:primary"); wait(lambda m: m["step"] == "Preview" and m["previewState"] == "Done" and m["verdict"] == "Ok", "the preview", 300)
    shot(workdir, "preview")
    click_rect("btn:primary")
    m = wait(lambda m: m["importState"] in ("Done", "Failed"), "the import", 1800)
    shot(workdir, "imported")
    if m["importState"] != "Done": raise WalkFailed(f"the import failed: {m['failure']}")
    return m


def check_layout_set(workdir, name):
    """What the two-inset import wrote: a schemaVersion-2 set with a 20 m outer and the two named 1 m insets, and a terrain with their grids and a road net."""
    shared = os.path.join(workdir, "staging", "shared")
    m = json.load(open(os.path.join(shared, "terrain-input", name, "manifest.json")))
    lay = m.get("layout") or {}
    if m.get("schemaVersion") != 2 or lay.get("outer", {}).get("cellM") != 20 or [i["name"] for i in lay.get("insets", [])] != list(INSETS) \
       or any(i["cellM"] != 1 for i in lay["insets"]):
        raise WalkFailed(f"{name}: not a 20 m outer + two 1 m insets set: {json.dumps(lay)[:400]}")
    t = os.path.join(shared, "assets", "terrain", name)
    need = [f"{name}.outer.heights", f"{name}.net.xml"] + [f"{name}.{i}.heights" for i in INSETS]
    if missing := [f for f in need if not os.path.exists(os.path.join(t, f))]: raise WalkFailed(f"{name}: the terrain lacks {missing}")
    print(f"  {name}: layout set + terrain OK ({sum(os.path.getsize(os.path.join(t, f)) for f in os.listdir(t) if os.path.isfile(os.path.join(t, f))) // 1024} KB of files)")


def walk_dense(workdir):
    """One box, no inset: the wizard must make today's dense 1 m terrain (user, 2026-12-28: "the high resolution inset is the only terrain")."""
    click_rect("btn:cancel")                              # Close the finished wizard
    click(42, 16); click(30, 65); click(738, 83)          # File ▸ New ▸ Terrain from OpenStreetMap…
    wait(lambda m: m.get("open") and m.get("step") == "Area", "the wizard reopened", 20)
    m = wiz()
    if m["insets"] or m.get("box") is not None: raise WalkFailed(f"a reopened wizard starts empty: {m.get('box')} {m['insets']}")
    fit(DENSE, workdir)
    a, c = screen(DENSE[2], DENSE[1]), screen(DENSE[0], DENSE[3]); drag((a["x"], a["y"]), (c["x"], c["y"]))
    m = wiz()
    if not near(current_box(), DENSE) or m["insets"] or m["findings"] or m["estimate"]["coarseKm2"] != 0: raise WalkFailed(f"one dense box: {m}")
    shot(workdir, "dense-box")
    click_rect("btn:primary"); wait(lambda m: m["step"] == "Options", "Options", 10)
    click_rect("field:name"); text("osm-one-box"); key("Enter")
    wait(lambda m: m["name"] == "osm-one-box" and not m["primaryRefusal"], "the name", 10)
    click_rect("btn:primary"); wait(lambda m: m["step"] == "Preview" and m["previewState"] == "Done" and m["verdict"] == "Ok", "the preview", 300)
    shot(workdir, "dense-preview")
    click_rect("btn:primary")
    m = wait(lambda m: m["importState"] in ("Done", "Failed"), "the import", 1800)
    shot(workdir, "dense-imported")
    if m["importState"] != "Done": raise WalkFailed(f"the dense import failed: {m['failure']}")
    shared = os.path.join(workdir, "staging", "shared")
    man = json.load(open(os.path.join(shared, "terrain-input", "osm-one-box", "manifest.json")))
    if man.get("layout"): raise WalkFailed(f"a one-box import must stay dense (no layout): {json.dumps(man['layout'])[:300]}")
    t = os.path.join(shared, "assets", "terrain", "osm-one-box")
    print("  osm-one-box: dense set (no layout); terrain files:", sorted(os.listdir(t)))


if __name__ == "__main__":
    if len(sys.argv) < 2: print(__doc__); sys.exit(2)
    W = os.path.abspath(sys.argv[1])
    try:
        terrains = os.path.join(W, "staging", "shared", "assets", "terrain")   # a small terrain for the host scenario (the wizard needs an open scenario)
        if not os.path.isdir(os.path.join(terrains, "sparse-land-mini")):
            import shutil; shutil.copytree(os.path.join(ROOT, "assets", "terrain", "sparse-land-mini"), os.path.join(terrains, "sparse-land-mini"))
        start(W)
        open_wizard_from_a_blank_scenario(W, "sparse-land-mini")
        m = walk_two_insets(W)
        print("imported:", m["terrainFolder"], m["inputSetFolder"])
        check_layout_set(W, "osm-two-insets")
        walk_dense(W)
        print("WALK PASSED")
    except WalkFailed as e:
        print("WALK FAILED:", e); sys.exit(1)
    finally:
        if "--keep" not in sys.argv: stop()
