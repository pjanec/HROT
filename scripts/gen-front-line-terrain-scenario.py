#!/usr/bin/env python3
"""Write the feature scenario of the modern-front terrain `front-line`: scenarios/demos/modern-front/front-line-terrain (CE-13019, R-4402 / R-4407).

📄 docs/designs/modern-front/DESIGN_Front_Line_Terrain.md §5 (the rows and why). Positions come from the committed input set
(assets/terrain-input/front-line: ground/ground.geojson, woods, heights) so the scenario follows the earthworks if they are re-authored.
Entity records are copied from the existing modern-front scenarios (front-trench-occupy's squad and rifleman, front-vehicle-unreachable's tank),
so the components match theirs.

    python scripts/gen-front-line-terrain-scenario.py            # the feature scenario (480 s: the runner walks all of trench 2)
    python scripts/gen-front-line-terrain-scenario.py --short    # front-line-terrain-short, the SMOKE canary (DESIGN_Scenario_Regression §23):
                                                                 #   the same rows, the runner walks the first ~30 % of trench 2 (~160 s)
"""
import copy
import json
import math
import os
import sys
import uuid

import numpy as np
from shapely.geometry import LineString, Point, Polygon

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
INPUT = os.path.join(ROOT, "assets", "terrain-input", "front-line")
SHORT = "--short" in sys.argv[1:]
NAME = "front-line-terrain-short" if SHORT else "front-line-terrain"
OUT = os.path.join(ROOT, "scenarios", "demos", "modern-front", NAME)
NS = uuid.UUID("f1301900-0000-4000-8000-000000000000")


def load(p):
    return json.load(open(p, encoding="utf-8"))


m = load(os.path.join(INPUT, "manifest.json"))
SW = (m["bounds"][0], m["bounds"][1])
hj = load(os.path.join(INPUT, "heights", "heights.json"))
H = np.fromfile(os.path.join(INPUT, "heights", "heights.f32"), "<f4").reshape(hj["rows"], hj["cols"])[::-1]   # south first


def ground(x, y):
    """The natural ground at input (x, y): bilinear over the stored posts."""
    c = (x - hj["originX"]) / hj["cellSize"]
    r = (y - hj["originY"]) / hj["cellSize"]
    c0, r0 = int(math.floor(c)), int(math.floor(r))
    fc, fr = c - c0, r - r0
    z = lambda rr, cc: float(H[min(max(rr, 0), H.shape[0] - 1), min(max(cc, 0), H.shape[1] - 1)])
    return (z(r0, c0) * (1 - fc) + z(r0, c0 + 1) * fc) * (1 - fr) + (z(r0 + 1, c0) * (1 - fc) + z(r0 + 1, c0 + 1) * fc) * fr


def local(x, y):
    """Input metres -> terrain-local (the importer's origin is the input set's south-west corner)."""
    return [round(x - SW[0], 1), round(y - SW[1], 1)]


def pos(x, y, dz=0.0):
    return local(x, y) + [round(ground(x, y) + dz, 2)]


feats = load(os.path.join(INPUT, "ground", "ground.geojson"))["features"]
by = lambda label: next(f for f in feats if f["properties"]["label"] == label)
trench1 = by("trench 1")["geometry"]["coordinates"]
trench2 = by("trench 2")["geometry"]["coordinates"]
at = LineString(by("anti-tank ditch")["geometry"]["coordinates"])

occupy = load(os.path.join(ROOT, "scenarios", "demos", "modern-front", "front-trench-occupy", "scenario.json"))
unreach = load(os.path.join(ROOT, "scenarios", "demos", "modern-front", "front-vehicle-unreachable", "scenario.json"))
OE = occupy["Entities"]
name_of = lambda e: e.get("EntityInfo", {}).get("Name")
squad_tpl = [(k, e) for k, e in OE.items() if (name_of(e) or "").startswith("Infantry Squad 1")]
rifleman = next(e for e in OE.values() if name_of(e) == "Infantry Squad 1 A Rifleman")
tank = next(e for e in unreach["entities"].values() if name_of(e) == "Tank Into Ditch")
entities = {}


def eid(name):
    return str(uuid.uuid5(NS, name))


def put(name, e, at_pos, force=None):
    e = copy.deepcopy(e)
    e["EntityInfo"]["Name"] = name
    if force:
        e["EntityInfo"]["ForceId"] = force
    e["SimTransform"]["Position"] = at_pos
    entities[eid(name)] = e
    return e


def plan(*tasks):
    return {"PlanData": {"activeTaskId": "00000000-0000-0000-0000-000000000000",
                         "tasks": [dict(taskId=str(uuid.uuid5(NS, json.dumps(t, sort_keys=True))), executingEngine="", **t) for t in tasks]}}


def lone(name, force, x, y, dz=0.0, tasks=None, inert=False):
    e = put(name, rifleman, pos(x, y, dz), force)
    e.pop("UnitSubordinate", None)
    e["MissionPlan"] = plan(*(tasks or []))
    if inert:
        e["Sop"] = {"Name": "InertSop", "Params": {}, "Origin": "Superior"}
    return e


# ① the squad, ordered to defend trench 1 near x = -700 (its members 20 m behind the line, as in front-trench-occupy)
t1 = LineString(trench1)
anchor = min(trench1, key=lambda p: abs(p[0] + 700))
sx, sy = anchor
squad_key = next(k for k, e in squad_tpl if name_of(e) == "Infantry Squad 1")
old_x, old_y = OE[squad_key]["SimTransform"]["Position"][:2]
for k, e in squad_tpl:
    ox, oy = e["SimTransform"]["Position"][:2]
    x, y = sx + (ox - old_x), sy - 20 + (oy - old_y)
    n = put(name_of(e), e, pos(x, y))
    if "UnitSubordinate" in n:
        n["UnitSubordinate"]["CommanderGuid"] = eid("Infantry Squad 1")
squad = entities[eid("Infantry Squad 1")]
for t in squad["MissionPlan"]["PlanData"]["tasks"]:
    if t["behaviorName"] == "Order.Defend":
        t["behaviorParams"]["Position"] = local(sx, sy) + [0]

# ② a man placed IN trench 1 west of the squad, ON A BAY: the V trench's fighting positions sit on the boards at the middle of each ~2.5 m
#    stretch of a segment (FightingPositions.AddV: n = ceil(len / 2.5), bay k at (k + 0.5) len / n), and a man is in one within 0.8 m
#    (OccupantRadius) — a zig-zag CORNER is up to ~1.25 m from the nearest bay, so he stands on the first bay of the segment nearest x = -1200
seg = min(range(len(trench1) - 1), key=lambda i: abs((trench1[i][0] + trench1[i + 1][0]) / 2 + 1200))
(ax, ay), (bx, by_) = trench1[seg], trench1[seg + 1]
slen = math.hypot(bx - ax, by_ - ay); nb = max(1, math.ceil(slen / 2.5 - 1e-3))
ix, iy = ax + (bx - ax) * 0.5 / nb, ay + (by_ - ay) * 0.5 / nb
lone("Blue Trench", "Friend", ix, iy, dz=-1.5, tasks=[{"behaviorName": "HoldStance", "behaviorParams": {"stance": "Standing"}, "triggers": []}], inert=True)

# ③ a runner ordered from one end of trench 2 to the other, walking speed — on the boards (1.5 m under the natural ground) at both ends
r0, r1 = trench2[1], trench2[-2]
if SHORT:   # the first vertex past 30 % of trench 2's length — a corner on the boards, as both ends of the full walk are
    walked = 0.0
    for i in range(1, len(trench2) - 1):
        walked += math.hypot(trench2[i + 1][0] - trench2[i][0], trench2[i + 1][1] - trench2[i][1])
        if walked >= 0.30 * LineString(trench2).length:
            r1 = trench2[i + 1]; break
lone("Blue Runner", "Friend", r0[0], r0[1], dz=-1.5,
     tasks=[{"behaviorName": "Order.Move", "behaviorParams": {"Location": pos(r1[0], r1[1], -1.5), "Speed": 2, "ArrivalRadius": 0, "RoadUse": "Unspecified", "Lights": "Unset"}, "triggers": []}])
t2 = LineString(trench2)
open_pts = []
for f in ((0.06, 0.12, 0.18, 0.24) if SHORT else (0.2, 0.4, 0.6, 0.8)):   # the posts stay inside the stretch he walks
    p, q = t2.interpolate(f * t2.length - 1), t2.interpolate(f * t2.length + 1)
    dx, dy = q.x - p.x, q.y - p.y
    L = math.hypot(dx, dy)
    open_pts.append((p.x + dy / L * 15, p.y - dx / L * 15))   # 15 m behind (south of) the trench: open field between its bays

# ④ a tank across the anti-tank ditch, 100 m north to 100 m south of it, away from the road gap
cx = -900.0
cy = at.interpolate(at.project(Point(cx, 0))).y
put("Tank Across Ditch", tank, pos(cx, cy + 100))
entities[eid("Tank Across Ditch")]["MissionPlan"] = plan(
    {"behaviorName": "HoldStance", "behaviorParams": {"stance": "Standing"}, "triggers": [{"type": "TimerElapsed", "params": "2"}]},
    {"behaviorName": "MoveToLocation", "behaviorParams": {"arrivalRadius": 1, "target": local(cx, cy - 100) + [0], "speed": 8}, "triggers": [{"type": "BehaviorFinished", "params": ""}]},
    {"behaviorName": "HoldStance", "behaviorParams": {"stance": "Standing"}, "triggers": [{"type": "BehaviorFinished", "params": ""}]})
def crossing(x):   # where the north-south line x crosses the ditch (the tank's straight path at dx = 0)
    hit = at.intersection(LineString([(x, cy - 400), (x, cy + 400)]))
    assert hit.geom_type == "Point", f"the ditch crosses x={x} {hit.geom_type}"
    return hit
ditch_floor = [crossing(cx + dx) for dx in (-20, 0, 20)]

# ⑤ the tree line: a N-S windbreak near x = -1050; a crouched man inside it and one in the open field, both ~300 m from a Red watcher to the west
woods = [Polygon(f["geometry"]["coordinates"][0]) for f in load(os.path.join(INPUT, "vegetation", "woods.geojson"))["features"]]
wb = min(woods, key=lambda q: q.distance(Point(-1050, -500)))
row = LineString([(-1400, -500), (-800, -500)]).intersection(wb)
tx, ty = row.centroid.x, -500.0
crouch = [{"behaviorName": "HoldStance", "behaviorParams": {"stance": "Crouched"}, "triggers": []}]
rx, ry = tx - 300, ty
# the man in the open: 300 m from Red as well, the first bearing (from south-east, turning west) whose point is ≥ 60 m from every wood
ox, oy = next((rx + 300 * math.sin(math.radians(b)), ry + 300 * math.cos(math.radians(b))) for b in range(150, 360, 5)
              if min(w.distance(Point(rx + 300 * math.sin(math.radians(b)), ry + 300 * math.cos(math.radians(b)))) for w in woods) >= 60)
lone("Blue Treeline", "Friend", tx, ty, tasks=crouch, inert=True)
lone("Blue Open", "Friend", ox, oy, tasks=crouch, inert=True)
lone("Red Watcher", "Hostile", rx, ry, tasks=[{"behaviorName": "HoldStance", "behaviorParams": {"stance": "Standing"}, "triggers": []}], inert=True)

header = copy.deepcopy(occupy["Header"])
header["TerrainName"] = "front-line"
L1 = local(sx, sy)
header["Description"] = (
    "What: the modern-front terrain front-line (CE-13019, R-4407) - 4 x 4 km of real farmland south of Robotyne (OSM + Copernicus GLO-30, 1 m) with its "
    "authored earthworks (input set ground/ground.geojson: trench 1 along the ridge windbreak, the mapped strongpoint, an anti-tank ditch 450 m in front, "
    f"trench 2 behind). Infantry Squad 1 (9 men) is ordered to DEFEND trench 1 at {L1}; Blue Trench stands in a bay of trench 1; Blue Runner is ordered "
    + ("along the first 30 % of trench 2 (the SMOKE canary of TRENCH-FIGHTING; the full walk is front-line-terrain)" if SHORT else "along trench 2 end to end")
    + "; Tank Across Ditch is sent from 100 m north of the anti-tank ditch to 100 m south of it; Blue Treeline crouches in a N-S "
    "windbreak and Blue Open in the field, both ~300 m from Red Watcher. "
    "Judge: (1) the terrain loads and the squad spawns (9 men alive at 5 s); (2) the man in the trench is in a fighting position (FP-1, depth > 0.5 m); "
    "(3) the runner keeps to trench 2 (never in the open 15 m behind it) and gets along it; (4) the tank never drives through the ditch floor and moves; "
    "(5) the tree line hides the crouched man (never seen) while the man in the open is seen. Load time is reported, not judged (VG-1). "
    f"Check: scripts/scenario-regression.sh {NAME}")
scenario = {"$meta": occupy["$meta"], "Entities": entities, "Header": header}

doc = ("docs/DESIGN_Scenario_Regression.md §3 - the modern-front programme (CE-13000). docs/designs/modern-front/DESIGN_Front_Line_Terrain.md §5. "
       "R-4402: written BEFORE the terrain landed. R-3130: (2)-(5) are realism rows (strict); nothing here judges an outcome. CE-13019. "
       "Generated by scripts/gen-front-line-terrain-scenario.py" + (" --short (the smoke canary, §23)." if SHORT else "."))
if SHORT:   # walking 2 m/s along ~0.3 of the zig-zag; "far" is straight-line, so 70 % of the ends' distance (the full walk: 600 of ~650)
    path = 0.0; i = 1
    while trench2[i] != r1:
        path += math.hypot(trench2[i + 1][0] - trench2[i][0], trench2[i + 1][1] - trench2[i][1]); i += 1
    FAR_M = int(0.7 * math.hypot(r1[0] - r0[0], r1[1] - r0[1]))
    RUN_FOR = int(path / 2 + 40)
    FAR_NAME = f"(3) the runner gets along trench 2: more than {FAR_M} m from his start (walking ~{path:.0f} m of zig-zag, the first 30 %)"
else:
    FAR_M, RUN_FOR = 600, 480
    FAR_NAME = "(3) the runner gets along trench 2: more than 600 m from his start (walking, ~930 m of zig-zag)"
near = lambda who, p, within: {"on": "near", "who": who, "point": local(*p), "within": within}   # ⭐ CE-3712 — 2-D (a z would now be judged: R-3150, zero is a real height)
checks = {
    "$doc": doc, "runFor": RUN_FOR, "golden": False,
    "expect": [
        {"name": "(1) the terrain loads and Infantry Squad 1 spawns on it: 9 men alive by 5 s", "on": "field", "who": "*Squad 1 ",
         "path": "Health.Current", "op": ">", "value": 0, "quantifier": "atLeast:9", "before": 5},
        {"name": "(2) the man placed in trench 1 is in a fighting position - the trench is carved and recognised (FP-1)", "on": "field", "who": "Blue Trench",
         "path": "FightingPositionOccupant.Depth", "op": ">", "value": 0.5, "before": 10},
        {"name": FAR_NAME, "on": "far", "who": "Blue Runner", "point": local(*r0), "m": FAR_M, "before": RUN_FOR - 10},
    ] + [
        {"name": f"(3) the runner keeps to trench 2 (CE-13016): never in the open 15 m behind it at {local(*p)}", "never": near("Blue Runner", p, 4)}
        for p in open_pts
    ] + [
        {"name": "(4) the tank moves: more than 20 m from its start", "on": "far", "who": "Tank Across Ditch", "point": local(cx, cy + 100), "m": 20, "before": 60},
    ] + [
        {"name": f"(4) the tank never drives through the anti-tank ditch: never on its floor at {local(p.x, p.y)}", "never": near("Tank Across Ditch", (p.x, p.y), 2)}
        for p in ditch_floor
    ] + [
        {"name": "(5) the tree line hides: Blue Treeline, crouched in the windbreak, is never seen by Red Watcher ~300 m across the field",
         "never": {"on": "exposed", "who": "Blue Treeline", "by": "Red Watcher", "for": 2}},
        {"name": "(5) the man crouched in the open IS seen by Red Watcher (the same distance)", "on": "exposed", "who": "Blue Open", "by": "Red Watcher", "for": 2, "before": 30},
    ],
}
os.makedirs(OUT, exist_ok=True)
for fn, obj in (("scenario.json", scenario), ("checks.json", checks)):
    with open(os.path.join(OUT, fn), "w", encoding="utf-8", newline="\n") as f:
        json.dump(obj, f, indent=1)
        f.write("\n")
print(f"{len(entities)} entities; squad at {L1}; trench man {local(ix, iy)}; runner {local(*r0)} -> {local(*r1)}; tank x {local(cx, cy)}; "
      f"treeline {local(tx, ty)} open {local(ox, oy)} red {local(rx, ry)}")
