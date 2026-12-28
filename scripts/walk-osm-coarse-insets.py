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
RUNNER = os.path.join(ROOT, "Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll")
NOPROXY = urllib.request.build_opener(urllib.request.ProxyHandler({}))


class WalkFailed(Exception): pass


def api(method, path, body=None, timeout=30):
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(f"http://localhost:{PORT}{path}", data=data, method=method, headers={"Content-Type": "application/json"})
    with NOPROXY.open(req, timeout=timeout) as r:
        txt = r.read().decode()
    return json.loads(txt) if txt else {}


def ui(body): return api("POST", "/ui/input", body)
def wiz(): return api("GET", "/ui/osm-wizard")
def screen(lat, lon): return api("GET", f"/ui/osm-wizard/screen?lat={lat}&lon={lon}")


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
    """Zoom (the mouse wheel over the canvas, like a person) until the box's corners are on the canvas and it is not tiny."""
    for _ in range(12):
        c = wiz()["canvas"]
        a, b = screen(box[0], box[1]), screen(box[2], box[3])
        span = abs(b["x"] - a["x"])
        if a["insideCanvas"] and b["insideCanvas"] and span > 0.25 * c["w"]: return
        mid = ((a["x"] + b["x"]) / 2, (a["y"] + b["y"]) / 2)
        inside = c["x"] < mid[0] < c["x"] + c["w"] and c["y"] < mid[1] < c["y"] + c["h"]
        at = mid if inside else (c["x"] + c["w"] / 2, c["y"] + c["h"] / 2)
        ui({"move": {"x": round(at[0]), "y": round(at[1])}}); time.sleep(0.3)
        ui({"wheel": -1 if not (a["insideCanvas"] and b["insideCanvas"]) else 1}); time.sleep(0.8)
    raise WalkFailed(f"could not fit {box} on the map")


def start(workdir):
    os.makedirs(os.path.join(workdir, "shots"), exist_ok=True)
    osm = os.path.join(workdir, "area.osm")
    if not os.path.exists(osm):
        s, w_, n, e = AREA
        url = f"https://api.openstreetmap.org/api/0.6/map?bbox={w_},{s},{e},{n}"
        urllib.request.urlretrieve(url, osm)   # the OSM main API (reachable; Overpass is not)
    subprocess.Popen(["Xvfb", DISPLAY, "-screen", "0", "2200x1240x24"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    time.sleep(1.5)
    env = dict(os.environ, DISPLAY=DISPLAY, LIBGL_ALWAYS_SOFTWARE="1", GALLIUM_DRIVER="llvmpipe", HROT_DEBUG_API_PORT=str(PORT),
               HROT_OSM_FILE=osm, FDP_STAGING_ROOT=os.path.join(workdir, "staging"))
    log = open(os.path.join(workdir, "editor.log"), "w")
    subprocess.Popen(["dotnet", RUNNER, "--mode", "editor"], env=env, stdout=log, stderr=subprocess.STDOUT, cwd=os.path.dirname(RUNNER))
    t = time.time()
    while time.time() - t < 240:
        try: api("GET", "/status", timeout=3); return
        except Exception: time.sleep(3)
    raise WalkFailed("the editor did not answer /status in 4 min (see editor.log)")


def stop():
    subprocess.run(["pkill", "-f", f"HROT_DEBUG_API_PORT={PORT}"], check=False)
    subprocess.run(["pkill", "-f", "Hrot.ClusterRunner.dll --mode editor"], check=False)
    subprocess.run(["pkill", "-f", f"Xvfb {DISPLAY}"], check=False)


if __name__ == "__main__":
    print(__doc__)
