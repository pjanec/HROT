#!/usr/bin/env python3
"""ui_walk.py - the tutorial walker: drives the REAL editor as a person does (docs/DESIGN_Simulated_User_Input.md), never by authoring routes.

  python3 scripts/ui_walk.py launch            # the editor under Xvfb, on $HROT_DEBUG_API_PORT (default 8121)
  python3 -i scripts/ui_walk.py                # then: w = Walk(); w.menu_at(...)

Every coordinate comes from a published panel, never from a pixel written here. Every step raises WalkError naming what WAS offered, so a
miss in this harness is not read as a defect of the editor (RESUME_Tutorial_Lane.md section 4).
"""
import json, os, subprocess, sys, time, urllib.error, urllib.parse, urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RUNNER = "Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll"


class WalkError(Exception):
    pass


class Walk:
    def __init__(self, port=None):
        self.base = f"http://localhost:{port or os.environ.get('HROT_DEBUG_API_PORT', 8121)}"

    # -- transport --------------------------------------------------------------------------------------------------
    def call(self, method, path, body=None, ok=True):
        data = None if method == "GET" else json.dumps(body or {}).encode()
        req = urllib.request.Request(self.base + path, data=data, method=method, headers={"Content-Type": "application/json"})
        try:
            with urllib.request.urlopen(req, timeout=180) as r:
                answer = json.loads(r.read() or b"{}")
        except urllib.error.HTTPError as e:
            text = e.read().decode(errors="replace")
            if ok:
                raise WalkError(f"{method} {path} -> {e.code}: {text[:600]}") from None
            return {"ok": False, "status": e.code, "error": text}
        return answer.get("data", answer) if isinstance(answer, dict) else answer

    def get(self, path, ok=True):
        return self.call("GET", path, ok=ok)

    def post(self, path, body=None, ok=True):
        return self.call("POST", path, body, ok)

    def until(self, what, probe, seconds=20, every=0.4):
        end, last = time.time() + seconds, None
        while time.time() < end:
            last = probe()
            if last:
                return last
            time.sleep(every)
        raise WalkError(f"waited {seconds} s for {what}; last answer {last!r}")

    # -- hands ------------------------------------------------------------------------------------------------------
    def click(self, x, y, button=0):
        self.post("/ui/input", {"click": {"x": x, "y": y, "button": button}})
        time.sleep(0.6)

    def key(self, name):
        self.post("/ui/input", {"key": name})
        time.sleep(0.4)

    def centre(self, r):
        x2 = r["x2"] if "x2" in r else r["x"] + r["w"]
        y2 = r["y2"] if "y2" in r else r["y"] + r["h"]
        if x2 <= r["x"] or y2 <= r["y"]:
            raise WalkError(f"no rectangle published for {r}")
        return (r["x"] + x2) / 2, (r["y"] + y2) / 2

    def press(self, r, button=0):
        self.click(*self.centre(r), button)

    def type_number(self, text):
        """Into the focused field: select all first - a number field INSERTS."""
        self.post("/ui/input", {"events": [{"keyDown": "Ctrl"}, {"key": "A"}, {"keyUp": "Ctrl"}, {"text": str(text)}, {"key": "Enter"}]})
        time.sleep(0.8)

    # -- the map ----------------------------------------------------------------------------------------------------
    def pose(self, x, y, distance=300):
        """The 2-D view inherits the 3-D pose. Asserts the point is in rect2D = [minX, minY, maxX, maxY]."""
        aim = {"mapView": {"lookAt": [x, y], "distance": distance}}
        r = None
        for _ in range(3):
            self.post("/ui/input", {"mapView": "3d"})
            # a pose sent while the map is still switching is accepted and then lost: wait for 3-D, pose, and see the camera's distance take it
            self.until("the 3-D map", lambda: self.get("/view").get("mode") == "3D", 40)
            def took():
                self.post("/ui/input", aim, ok=False)
                time.sleep(0.5)
                c = self.get("/view").get("camera") or {}
                if not c.get("eye") or not c.get("distance"):
                    return False
                at = [c["eye"][i] + c["forward"][i] * c["distance"] for i in (0, 1)]   # what it looks at: the zoom alone can match an older pose
                near = max(5, 0.01 * distance)   # /view rounds the direction to 0.01: at 8 km that is metres
                return abs(c["distance"] - distance) < 0.1 * distance and abs(at[0] - x) < near and abs(at[1] - y) < near
            self.until("the camera to take the pose", took, 25)
            self.post("/ui/input", {"mapView": "2d"})
            time.sleep(0.5)
            for _ in range(12):   # rect2D is absent until the 2-D map is back
                r = (self.get("/view").get("camera") or {}).get("rect2D")
                if r:
                    break
                time.sleep(0.4)
            # in view AND at the asked zoom: a scenario load re-frames the map after the pose, and a unit is then a pixel wide
            if r and r[0] <= x <= r[2] and r[1] <= y <= r[3] and r[2] - r[0] <= 3 * distance:
                return r
        raise WalkError(f"the camera never covered ({x}, {y}); rect2D = {r}")

    def map_click(self, x, y, button="left"):
        self.post("/ui/input", {"mapClick": {"at": [x, y], "button": button}})
        time.sleep(1)

    def menu_items(self):
        m = self.get("/ui/map/menu", ok=False)
        return m.get("items", []) if m.get("open") else []

    def choose(self, label):
        items = self.until(f"the map menu to hold {label!r}", lambda: [i for i in self.menu_items()] or None, 8)
        names = [i["label"] for i in items]
        if label not in names:
            raise WalkError(f"the map menu has no {label!r}; it offers {names}")
        self.post("/ui/map/menu/choose", {"item": label})
        time.sleep(0.8)

    def menu_at(self, x, y, *labels):
        """Right-click the ground; an EMPTY menu means the click landed nowhere.

        ⭐ The first right-click after a `pose` is sometimes swallowed (measured 2026-12-29, T91's walk:
        the same call fails then succeeds unchanged). ⚠ That is THIS HARNESS racing the camera, not an
        editor defect, so the click is retried up to three times before the error is raised — and the
        error still names what the menu DID offer."""
        for attempt in range(3):
            self.map_click(x, y, "right")
            time.sleep(0.6)
            if self.menu_items():
                break
            time.sleep(1.0)
        for label in labels:
            self.choose(label)

    def menu_on(self, unit, *labels):
        self.post("/ui/map/menu", {"unit": unit})
        time.sleep(0.8)
        for label in labels:
            self.choose(label)

    # -- the ORBAT and the Details -------------------------------------------------------------------------------------
    def panel(self, name):
        d = self.get(f"/panels/{name}")
        return d.get("model") or d.get("viewModel") or d

    def orbat_front(self):
        """The Waypoint Editor FLOATS over the ORBAT (and stays open between runs): close it with its x, found from its own controls."""
        d = self.get("/panels/editor_waypoint_editor", ok=False)
        controls = (d.get("model") or {}).get("controls")
        if controls:
            self.click(controls[0]["x2"] + 1, controls[0]["y"] - 50)
            self.frames(8)
        self.panel("editor_shared_orbat")

    def orbat(self, text):
        """Click a row of the ORBAT - the way to anything that has no body on the map (a carried device, a unit)."""
        rows = self.panel("editor_shared_orbat")["rows"]
        hit = [r for r in rows if r["text"] == text]
        if not hit:
            raise WalkError(f"the ORBAT has no row {text!r}: {[r['text'] for r in rows]}")
        self.press(hit[0])
        time.sleep(0.5)

    def tab(self, title):
        t = [t for t in self.panel("scenario_details")["tabs"] if t["title"] == title]
        if not t:
            raise WalkError(f"the Details offer no tab {title!r}: {[t['title'] for t in self.panel('scenario_details')['tabs']]}")
        self.press(t[0])
        time.sleep(0.5)

    def field(self, label):
        fs = self.panel("scenario_details")["fields"]
        f = [f for f in fs if f["label"] == label]
        if not f:
            raise WalkError(f"the form has no field {label!r}: {[f['label'] for f in fs]}")
        return f[0]

    def set_number(self, label, value):
        """A form's number field: click it, select all, type, Enter."""
        self.press(self.field(label))
        self.type_number(value)

    def set_task_number(self, label, value):
        """A number of the open TASK: a drag number, so Ctrl+click types into it. The published rectangle is the box, or (a number with a unit) the UNIT at the row's end."""
        f = self.field("task: " + label)
        self.post("/ui/input", {"events": [{"keyDown": "Ctrl"}, {"click": {"x": f["x"] - 120 if f["x2"] - f["x"] < 60 and f["x"] > self.slots("list.body")[0]["centreX"] else f["x"] + 5, "y": (f["y"] + f["y2"]) / 2, "button": 0}}, {"keyUp": "Ctrl"}]})
        self.frames(8)
        self.type_number(value)
        self.frames(8)

    def task_row(self, index):
        """Folds every task, then unfolds the plan's index-th (0 = first): folded rows stand 24 px apart under the first."""
        fold = lambda: any(f["label"].startswith("task:") for f in self.panel("scenario_details")["fields"])
        if fold():
            self.press(self.slots("list.body")[0])
            self.frames(8)
        last = self.slots("list.body")[0]
        tasks = len(self.component(self.get("/selection")["primary"], "MissionPlan")["PlanData"]["tasks"])
        self.click((last["x"] + last["x2"]) / 2, last["centreY"] - 24 * (tasks - 1 - index))
        self.until("the task to unfold", fold, 10)

    def then_minutes(self, minutes):
        """The open task's 'after N min': a drag number beside the 'then' combo - Ctrl+click types into it. An open popup would eat the click."""
        f = self.field("then: after")
        self.post("/ui/input", {"events": [{"keyDown": "Ctrl"}, {"click": {"x": f["x2"] + 45, "y": (f["y"] + f["y2"]) / 2, "button": 0}}, {"keyUp": "Ctrl"}]})
        self.frames(8)
        self.type_number(minutes)

    def pick_field(self, label, x, y):
        """An entity field: its chip > Pick on the map > the unit."""
        self.press(self.field(label))
        slot = lambda: [s for s in self.get("/ui/probe")["slots"] if s["name"] == "entityField.pickOnMap" and s["ageFrames"] < 5]
        s = self.until("the field's 'Pick on the map'", slot, 6)[0]
        self.click(s["centreX"], s["centreY"])
        self.map_click(x, y)

    def pick_task_unit(self, label, x, y):
        """An entity field of the open TASK: its chip stands left of the published rectangle. By name - 'the chip on screen' is the LAST one."""
        f = self.field("task: " + label)
        self.click(f["x"] - 40, (f["y"] + f["y2"]) / 2)
        s = self.until("the field's 'Pick on the map'", lambda: self.slots("entityField.pickOnMap"), 6)[0]
        self.click(s["centreX"], s["centreY"])
        self.map_click(x, y)
        self.frames(8)

    def save(self):
        self.post("/ui/input", {"events": [{"keyDown": "Ctrl"}, {"key": "S"}, {"keyUp": "Ctrl"}]})
        time.sleep(2)

    def add_task(self, search, name):
        """Orders > + Add task > the task > Add. The plan is STAGED until apply_orders()."""
        self.tab("Orders")
        b = [s for s in self.get("/ui/probe")["slots"] if s["name"] == "list.add" and s["ageFrames"] < 5]
        if not b:
            raise WalkError("no '+ Add task' on screen")
        self.click(b[0]["centreX"], b[0]["centreY"])
        self.pick(search, name, "Add")

    def slots(self, name):
        """The kit's inner clickables of this kind that are on screen NOW."""
        return [s for s in self.get("/ui/probe")["slots"] if s["name"] == name and s["ageFrames"] < 5]

    def frames(self, n=6):
        """Wait n drawn frames - on a heavy terrain a fixed sleep is not a frame."""
        start = self.get("/ui/input")["frame"]
        self.until(f"{n} frames", lambda: self.get("/ui/input")["frame"] >= start + n, 20, 0.1)

    def pick_location(self, x, y):
        """The open task's 'Pick Map', then the point. A press that did not arm makes the map click DESELECT the unit: that is checked."""
        unit = self.get("/selection")["primary"]
        if self.slots("row.pickMap"):   # once pressed the button is the text "[Picking...]" - no button there means the pick IS armed
            self.press(self.slots("row.pickMap")[0])
        self.frames(10)
        self.map_click(x, y)
        self.frames()
        if self.get("/selection")["primary"] != unit:
            raise WalkError("the pick was not armed: the map click deselected the unit")

    def pick_location_of(self, label, x, y):
        """As pick_location, for a task with SEVERAL places (Defend: Position, Fall back to, Threat): the probe keeps only the last 'Pick Map', so its column is taken at the named row's height."""
        unit = self.get("/selection")["primary"]
        f = self.field("task: " + label)
        s = self.until("a 'Pick Map' on the form", lambda: self.slots("row.pickMap"), 6)[0]
        self.click(s["centreX"], (f["y"] + f["y2"]) / 2 - 24)   # the button stands one row above the coordinates' 'show on map'
        self.frames(10)
        self.map_click(x, y)
        self.frames()
        if self.get("/selection")["primary"] != unit:
            raise WalkError("the pick was not armed: the map click deselected the unit")

    def then_choice(self, index):
        """The open task's 'then' combo: its index-th choice (when done, after, under fire, strength below, a phase begins, a unit finishes a task ...)."""
        f = [f for f in self.panel("scenario_details")["fields"] if f["label"].startswith("then:")][-1]
        self.press(f)
        self.frames(6)
        self.click(f["x"] + 40, f["y2"] + 4 + (index + 0.5) * 17)
        self.frames(10)

    def open_task(self):
        """Unfold the plan's (last) task. The list remembers its open rows from unit to unit, so a blind click may CLOSE it."""
        row = self.slots("list.body")
        if not row:
            raise WalkError("the plan shows no task")
        is_open = lambda: any(f["label"].startswith(("task:", "then:")) for f in self.panel("scenario_details")["fields"])
        if not is_open():
            self.press(row[0])
            self.until("the task to unfold", is_open, 10)

    # ⭐⭐ CE-18104 — ROUTE WAYPOINTS. The waypoint editor is REAL and complete, but two things
    # defeat a naive click, and both are measured (2026-12-27):
    #   ① the gizmo must be ARMED first — right-click ON A WAYPOINT and choose "Edit Route".
    #     ⛔ Not "Edit overlay": that is the EditablePolyline arm (ditches, areas). A route carries
    #     RoutePlan and gets GlobalActionIds.EditRoute instead (EditorSubsystem.cs:2866).
    #     ⚠ The menu is only offered ON the line — a right-click 40 m away gives the bare map menu.
    #   ② the panel publishes ONLY on a frame where its window is drawn, so read it through
    #     POST /panels/editor_waypoint_editor/focus — otherwise GET 404s "published no model",
    #     which looks exactly like "nothing is selected".
    def arm_route_edit(self, x, y):
        """Right-click the route AT A WAYPOINT and arm the waypoint gizmo. (x, y) is a world point
        ON the route — its own waypoint coordinates are the reliable choice.
        ⭐ Idempotent: arming STICKS across scripts, and an armed route answers the right-click with
        "Insert waypoint after / Delete waypoint / Finish / Cancel" instead — that is success, not a miss."""
        try:
            self.menu_at(x, y, "Edit Route")
        except WalkError as e:
            if "Finish" not in str(e):
                raise
            self.key("Escape")      # already armed from an earlier run
        time.sleep(2.0)

    def waypoint_panel(self, tries=5):
        """The waypoint editor's model, forcing a draw first. None if it still will not publish."""
        self.post("/panels/editor_waypoint_editor/focus", {}, ok=False)
        time.sleep(1.0)
        for _ in range(tries):
            try:
                return self.panel("editor_waypoint_editor")
            except WalkError:
                time.sleep(0.6)
        return None

    def select_waypoint(self, x, y, index=None):
        """Click the waypoint at world (x, y) with the route tool ARMED; returns the panel model.

        ⛔⛔ READ-ONLY, and that is a PRODUCT limit, not an oversight here (CE-18106): the model's
        `controls` rects (##speed ##kind ##height ##hold) are in the panel's LOCAL pixel space, and
        the panel publishes no window origin — so clicking them lands on the map and DESELECTS.
        ⇒ Hold / HeightAgl cannot be set from a walk yet; read them here, author them in the file.
        Raises if nothing got selected, naming what the panel said - never a silent miss."""
        self.map_click(x, y)
        time.sleep(1.5)
        p = self.waypoint_panel()
        if p is None:
            raise WalkError("the waypoint editor published no model even after a focus - "
                            "is the Route tool armed? (arm_route_edit on a waypoint first)")
        if not p.get("hasSelection"):
            raise WalkError(f"clicking ({x}, {y}) selected no waypoint; the panel reports "
                            f"selectedVertexIndex={p.get('selectedVertexIndex')}. "
                            "The click must land ON a waypoint, and the tool must be armed.")
        if index is not None and p.get("selectedVertexIndex") != index:
            raise WalkError(f"expected waypoint {index}, got {p.get('selectedVertexIndex')} "
                            f"at ({p.get('positionX')}, {p.get('positionY')})")
        return p

    def apply_orders(self):
        self.press(self.field("button: Apply"))

    # -- the picker -------------------------------------------------------------------------------------------------
    def picker(self):
        p = self.get("/panels/asset_picker", ok=False)
        p = p.get("model", p.get("viewModel", p))
        return p if p.get("isOpen") else None

    def pick(self, search, name, action):
        """Search, click the row whose name IS `name`, verify the choice, press the footer button `action`."""
        p = self.until("a picker to open", self.picker)
        box = p["windowName"] + "/##picker_search"
        self.post("/ui/imgui/type", {"path": box, "text": search, "replace": True})
        p = self.until(f"the search box to hold {search!r}", lambda: (q := self.picker()) and q["searchText"] == search and q, 8)
        hits = []
        for _ in range(20):   # the list follows the search a frame or more later: on a heavy terrain that is seconds
            time.sleep(0.5)
            p = self.picker()
            hits = [e for e in p["listed"] if e["name"] == name]
            if hits:
                break
        if not hits:
            raise WalkError(f"the picker does not list {name!r}; it lists {[e['name'] for e in p['listed']][:40]}")
        if hits[0]["x2"] <= hits[0]["x"]:   # the Tree layout publishes its rows, not its entries' tiles
            hits = [r for r in p["rows"] if not r["isFolder"] and r["label"] == name]
            if not hits:
                raise WalkError(f"{name!r} is listed but no tree row shows it: {[r['label'] for r in p['rows']]}")
        self.press(hits[0])
        p = self.picker()
        if p["chosenName"] != name:
            raise WalkError(f"clicked {name!r} but the picker chose {p['chosenName']!r}")
        self.footer(action)

    def footer(self, action):
        p = self.picker()
        b = [b for b in p["buttons"] if b["label"] == action and b["enabled"]]
        if not b:
            raise WalkError(f"no enabled button {action!r}: {[(b['label'], b['enabled']) for b in p['buttons']]}")
        self.press(b[0])

    def entities(self):
        e = self.get("/entities")
        return e if isinstance(e, list) else e.get("entities", [])

    def add_many(self, points, side, search, name, tkb):
        """One pick, several clicks: the placement tool stays armed until Escape. Returns the new units in the order placed."""
        out = []
        self.menu_at(*points[0], "Add Entity", side + "...")
        self.pick(search, name, "Place on map")
        for x, y in points:
            before = {e["networkId"] for e in self.entities()}
            self.map_click(x, y)
            new = self.until(f"{name} at ({x}, {y})", lambda: [e for e in self.entities() if e["networkId"] and e["networkId"] not in before and e["name"]], 15)
            if self.tkb_type(new[0]["networkId"]) != tkb:
                raise WalkError(f"placed {name!r} but got {new}")
            out.append(new[0]["networkId"])
        self.key("Escape")
        return out

    def component(self, unit, name):
        d = self.get(f"/entities/{unit}")
        return (d.get("components") or d.get("Components") or {}).get(name)

    def tkb_type(self, unit):
        t = self.component(unit, "TkbIdentity")
        return t and (t.get("TkbType") or t.get("tkbType"))

    def add_entity(self, x, y, side, search, name, tkb, parked=False, facing=None):
        """facing: a point to drag toward - the unit is born looking at it (a plain click faces north).
        parked: Shift is held at the click - an aircraft is otherwise placed in the AIR at its cruise height.
        Right-click ground, Add Entity, <side>, the type, Place on map, click. Returns the new unit; checks its TKB type."""
        before = {e["networkId"] for e in self.entities()}
        self.menu_at(x, y, "Add Entity", side + "...")
        self.pick(search, name, "Place on map")
        if parked:
            self.post("/ui/input", {"keyDown": "Shift"})
            time.sleep(0.2)
        if facing:
            self.post("/ui/input", {"mapDrag": {"from": [x, y], "to": list(facing)}})
            time.sleep(1.2)
        else:
            self.map_click(x, y)
        if parked:
            self.post("/ui/input", {"keyUp": "Shift"})
        new = self.until(f"{name} to appear", lambda: [e for e in self.entities() if e["networkId"] not in before], 20)
        self.key("Escape")
        got = [e for e in new if e["networkId"] and self.tkb_type(e["networkId"]) == tkb]
        if not got:
            raise WalkError(f"placed {name!r} but no new entity has TKB type {tkb}: {new}")
        return got[0]


def launch(port):
    env = dict(os.environ, HROT_DEBUG_API_PORT=str(port), HROT_HIDDEN_WINDOW=os.environ.get("HROT_HIDDEN_WINDOW", "1"))   # "0": visible on the virtual screen, for a picture of it
    # measured 2027-01-01 (T119): on some cloud VMs Mesa's software renderer dies with "Illegal instruction" when a terrain's first picture is drawn; this switch keeps it alive (~10 fps).
    # GALLIUM_DRIVER=softpipe also survives, at 1 fps: no good for a walk.
    env.setdefault("GALLIVM_PERF", "no_aos_sampling")
    log = open(os.environ.get("HROT_WALK_LOG", "/tmp/hrot-walk.log"), "w")
    p = subprocess.Popen(["xvfb-run", "-a", "--server-args=-screen 0 2200x1200x24", "dotnet", RUNNER, "--mode", "editor", "--no-wait"],
                         cwd=ROOT, env=env, stdout=log, stderr=log, start_new_session=True)
    print(p.pid)


if __name__ == "__main__" and sys.argv[1:] == ["launch"]:
    launch(os.environ.get("HROT_DEBUG_API_PORT", 8121))
