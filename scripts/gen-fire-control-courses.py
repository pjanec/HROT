#!/usr/bin/env python3
"""gen-fire-control-courses.py - FC-S3 part A (CE-4826; docs/designs/training/DESIGN_Fire_Control_Training.md section 5 / 12): the `firecontrol` COURSES.

Writes (all generated; edit here, never by hand):
  macros/evaluation/firecontrol-{basic,movers,engagement}/Default   the three evaluation libraries (each with the header Training block a trainee library needs)
  macros/courses/fc-c1-procedure ... fc-c9-qualification            the nine course macros (episode scope, area firecontrol)
  training/plans/fc-courses.json                                    the plan: three parts (Level 1 / 2 / 3), FC-C1 ... FC-C9
  scenarios/training/firecontrol/fc-cabin, scenarios/rehearsal/firecontrol/fc-cabin-check{,-l2,-l3}   the cabin HOSTS (one per kind / time limit)
  scenarios/tests/fc-course-smoke-l1|l2|l3                           a smoke per LEVEL: the course runs on cabin-fc (entities exist, each target has its figure row)

It IMPORTS gen-fire-control-scenarios.py (V-3: cabin_host, the marksmanship host helpers) - no second copy of them. "Ahead" is +y, lateral + is the shooter's right.

    python3 scripts/gen-fire-control-courses.py
"""
import copy
import importlib.util
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(HERE)


def _load(file, name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, file))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


FC = _load("gen-fire-control-scenarios.py", "gen_fc")   # its main() is guarded by __main__: importing writes nothing

TRUCK, WALL, FACE = 111, 107, 2023
ROT_PARKED = [0, 0, -0.70710678, 0.70710678]     # as lane_vehicle_course's parked vehicles
ROT_FACE = [0, 0, -0.70710678, 0.70710678]       # a face's default normal is +x (marksmanship turns it 180 degrees for a +x lane); turned -90 degrees about z it faces -y: back at a shooter looking +y
# ⭐ the courses reach 600 m ahead and basic-desert is 600 x 600 m. Measured (CE-4826): a course's "ahead" runs along the lane's FACING (the Start faces +x), so FC-C2's third truck at 600 m "has no walkable ground
#   within 30 m" and the whole expansion fails — on basic-desert (Start x 80) AND at y -200 on indirect-fire-range. The lane lives on indirect-fire-range (x 200..1000, y -300..600, open ground; its only obstacles are the
#   block at x 280-300, y 150-450 and the courtyard at (900, 150)) with the Start at (210, 0) facing +x: 790 m of lane, +-60 m of width
TERRAIN, LANE = "indirect-fire-range", (210.0, 0.0)
BASIC, MOVERS, ENGAGEMENT = "macros/evaluation/firecontrol-basic", "macros/evaluation/firecontrol-movers", "macros/evaluation/firecontrol-engagement"


def write_json(path, obj):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", os.path.relpath(path, REPO))


# ═══ the evaluation libraries ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
# measure -> (entity title, behaviour, indicator id, skill, icon, unit, good, bad)
M = {
    "procedure": ("Procedure order", "ProcedureOrder", "procedureOrder", "firecontrol.procedure", "list-ol", "ratio", 1, 0),
    "hits": ("Hits per enemy", "HitsPerEnemy", "hitsPerEnemy", "firecontrol.accuracy", "bullseye", "hits", 1, 0),
    "first": ("First round hit", "FirstRoundHitRatio", "firstRoundHitRatio", "firecontrol.accuracy", "bullseye", "ratio", 1, 0),
    "time": ("Time to first hit", "TimeToFirstHit", "timeToFirstHit", "firecontrol.speed", "stopwatch", "s", 5, 20),
    "tracking": ("Tracking error", "TrackingError", "trackingError", "firecontrol.tracking", "crosshairs", "mrad", 3, 15),
    "burst": ("Burst discipline", "BurstDiscipline", "burstDiscipline", "firecontrol.accuracy", "layer-group", "rounds", 5, 15),
    "exposure": ("Exposure used", "ExposureUsed", "exposureUsed", "firecontrol.exposure", "stopwatch", "ratio", 0, 1),
    "noshoot": ("No-fire hits", "NoShootHits", "noShootHits", "firecontrol.accuracy", "ban", "hits", 0, 1),
}
TARGET = {"procedure": 1, "hits": 1, "first": 0.5, "time": 5, "tracking": 15, "burst": 5, "exposure": 0.5, "noshoot": 0}
SCORED = {"hits"}                      # the scored mean (the others are shown); no-fire hits is scored AND required at level 3
LIBRARIES = {
    "firecontrol-basic": (1, ["procedure", "hits", "first", "time"], False),
    "firecontrol-movers": (2, ["procedure", "hits", "first", "time", "tracking", "burst"], False),
    "firecontrol-engagement": (3, ["procedure", "hits", "first", "time", "tracking", "burst", "exposure", "noshoot"], True),
}
EV = lambda block, n: f"fc5c{block:04x}-0000-4000-8000-{n:012d}"


def eval_library(name, level, keys, noshoot):
    root = EV(0xE0 + level, 1)
    ents = {root: {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Course", "ForceId": "Friend"}, "RefKey": {"Value": "Course"},
                   "Behavior": {"Name": "WeightedMean", "Params": json.dumps({"common": {"title": "Course", "subject": "^subject", "parent": "^parent"}, "passScore": 0.5}), "Origin": "Superior"}}}
    inds = []
    for i, k in enumerate(keys):
        title, beh, ind, skill, icon, unit, good, bad = M[k]
        common = {"title": title, "subject": "^subject", "parent": root, "scored": k in SCORED or k == "noshoot"}
        if k == "noshoot": common["required"] = True
        ents[EV(0xE0 + level, 2 + i)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": title, "ForceId": "Friend"}, "RefKey": {"Value": beh},
                                         "Behavior": {"Name": beh, "Params": json.dumps({"common": common, "target": TARGET[k]}), "Origin": "Superior"}}
        inds.append({"id": ind, "objective": f"@{beh}", "skill": skill, "icon": icon, "unit": unit, "good": good, "bad": bad, "hud": True})
    names = ", ".join(M[k][0] for k in keys)
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro",
                    "description": f"What: the evaluation of the fire-control level-{level} courses (FC-S3, CE-4826; fire-control design section 6): {names}. Scored: hits per enemy" + (" and no-fire hits (REQUIRED: any no-fire hit is NO-GO, target 0)" if noshoot else "") +
                                   "; the others are shown. Judge: GO iff the scored mean reaches 0.5" + (" and no no-fire vehicle is hit." if noshoot else "."),
                    "Anchor": {"Position": [0, 0, 0], "Heading": 0}, "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "Training": {"schemaVersion": 1, "root": "@Course", "indicators": inds}},
         "entities": ents}
    write_json(os.path.join(REPO, "macros", "evaluation", name, "Default", "scenario.json"), d)


# ═══ the courses ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
CID = lambda c, n: f"fc5c{0x100 + c:04x}-0000-4000-8000-{n:012d}"


def parked(c, n, name, lat, ahead, side="Hostile"):
    return {"SimTransform": {"Position": [lat, ahead, 0], "Rotation": ROT_PARKED}, "Health": {"Current": 350, "Max": 350}, "TkbIdentity": {"TkbType": TRUCK}, "EntityInfo": {"Name": name, "ForceId": side}}


def mover(c, n, name, route, speed):
    """A hostile HMMWV (no crew, InertSop) driving the `route` = [(lat, ahead), ...] at `speed` m/s on MoveToLocation: the first point is where it stands, each next one a leg."""
    tasks = [{"taskId": CID(c, 60 + n * 4 + i), "executingEngine": "", "behaviorName": "MoveToLocation", "behaviorParams": {"speed": speed, "arrivalRadius": 1.0, "target": [lat, ahead, 0]},
              "triggers": [{"type": "BehaviorFinished", "params": ""}]} for i, (lat, ahead) in enumerate(route[1:])]
    return {"SimTransform": {"Position": [route[0][0], route[0][1], 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": TRUCK}, "EntityInfo": {"Name": name, "ForceId": "Hostile"},
            "Health": {"Current": 350, "Max": 350}, "TargetMemory": {"Entries": []},
            "MissionPlan": {"PlanData": {"activeTaskId": "00000000-0000-4000-8000-000000000000", "tasks": tasks}}, "Sop": {"Name": "InertSop", "Params": {}, "Origin": "Superior"}}


def wall(c, n, name, lat, ahead):
    return {"SimTransform": {"Position": [lat, ahead, 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": WALL}, "EntityInfo": {"Name": name, "ForceId": "Friend"}, "Health": {"Current": 1000, "Max": 1000}}


def face(c, n, name, lat, ahead):
    return {"SimTransform": {"Position": [lat, ahead, 0], "Rotation": ROT_FACE}, "TkbIdentity": {"TkbType": FACE}, "EntityInfo": {"Name": name, "ForceId": "Hostile"}}


# the shared pieces (named once, composed by the courses)
def crossing(c, n, name="Truck 1"):          # C4's first: 300 m ahead, -60 -> +60 m at 5 m/s
    return mover(c, n, name, [(-60.0, 300.0), (60.0, 300.0)], 5.0)


def two_leg(c, n, name="Truck 2"):           # C4's second: 4 m/s, a leg out 300 -> 350 m, then level at 350 m
    return mover(c, n, name, [(-40.0, 300.0), (0.0, 350.0), (40.0, 350.0)], 4.0)


def fleeting(c, n0, name="Truck 1"):         # C7: fc-exposure-record's crossing scaled x2 (truck 200 m ahead, -50 -> +60 m at 3 m/s; walls at 120 and 100 m)
    return [(name, mover(c, n0, name, [(-50.0, 200.0), (60.0, 200.0)], 3.0)), ("Wall 1", wall(c, n0 + 1, "Wall 1", 0.0, 120.0)), ("Wall 2", wall(c, n0 + 2, "Wall 2", 30.0, 100.0))]


def windows(c, n0):                          # C5: two window faces on a (notional) building 150 m ahead
    return [("Window 1", face(c, n0, "Window 1", -3.0, 150.0)), ("Window 2", face(c, n0 + 1, "Window 2", 3.0, 150.0))]


COURSES = []   # (id, step id, title, level, kind, library, what, judge, entities [(name, entity)], limit s or None)


def course(cid, step, title, level, kind, lib, what, judge, ents, limit=None):
    COURSES.append((cid, step, title, level, kind, lib, what, judge, ents, limit))


def define_courses():
    c = lambda i: i
    course("fc-c1-procedure", "FC-C1", "Procedure", 1, "training", BASIC,
           "FC-C1 Procedure: one parked hostile truck 200 m ahead. The trainee works the console's procedure (POWER, the self-test, ARM) and fires at it.",
           "ProcedureOrder 1 for a clean sequence; the truck's hits and first-round hit are measured.",
           [("Truck 1", parked(1, 1, "Truck 1", 0.0, 200.0))])
    st = [("Truck 1", parked(2, 1, "Truck 1", -15.0, 200.0)), ("Truck 2", parked(2, 2, "Truck 2", 0.0, 400.0)), ("Truck 3", parked(2, 3, "Truck 3", 15.0, 600.0))]
    course("fc-c2-static", "FC-C2", "Static", 1, "training", BASIC,
           "FC-C2 Static: three parked hostile trucks at 200, 400 and 600 m, 15 m left, centre and 15 m right. The trainee engages each from the console.",
           "Hits per enemy, the first-round hit ratio and the time to the first hit over the three trucks.", st)
    course("fc-c3-static-check", "FC-C3", "Static check", 1, "rehearsal", BASIC,
           "FC-C3 Static check (a REHEARSAL): the three parked trucks of FC-C2 with a time limit of 90 s (the rehearsal host's limit).",
           "As FC-C2; GO iff the scored mean reaches 0.5 inside the limit.", [(n, copy.deepcopy(e)) for n, e in st], 90)
    course("fc-c4-movers", "FC-C4", "Movers", 2, "training", MOVERS,
           "FC-C4 Movers: a hostile truck crossing 300 m ahead from 60 m left to 60 m right at 5 m/s, and a second on a two-leg route at 4 m/s (300 m out to 350 m, then level).",
           "The basic four plus the tracking error (target 15 mrad) and the burst discipline (target 5 rounds).",
           [("Truck 1", crossing(4, 1)), ("Truck 2", two_leg(4, 2))])
    course("fc-c5-windows", "FC-C5", "Windows", 2, "training", MOVERS,
           "FC-C5 Windows: two scoring faces (the window panels of a range building, FC-13) 150 m ahead, 3 m left and right of the axis.",
           "Hits and time to first hit on the faces (the face records; faces have no engagement row).", windows(5, 1))
    course("fc-c6-movers-check", "FC-C6", "Movers check", 2, "rehearsal", MOVERS,
           "FC-C6 Movers check (a REHEARSAL): FC-C4's two movers and FC-C5's two window faces, a time limit of 120 s.",
           "As FC-C4; GO iff the scored mean reaches 0.5 inside the limit.",
           [("Truck 1", crossing(6, 1)), ("Truck 2", two_leg(6, 2))] + windows(6, 3), 120)
    course("fc-c7-fleeting", "FC-C7", "Fleeting", 3, "training", ENGAGEMENT,
           "FC-C7 Fleeting: a hostile truck crossing 200 m ahead (50 m left to 60 m right, 3 m/s) behind two tall inert walls at 120 and 100 m: it shows in short windows (fc-exposure-record's geometry, scaled by two).",
           "The movers six plus the exposure used and no-fire hits (0).", fleeting(7, 1))
    course("fc-c8-mixed", "FC-C8", "Mixed", 3, "training", ENGAGEMENT,
           "FC-C8 Mixed: a crossing mover (FC-C4's first), a fleeting truck behind two walls (FC-C7's) and one parked NO-FIRE (Neutral) truck 250 m ahead, 20 m right.",
           "Every indicator; hitting the no-fire truck is NO-GO.",
           [("Truck 1", crossing(8, 1))] + [(n, e) for n, e in fleeting(8, 10, "Truck 2")] + [("Truck 3", parked(8, 20, "Truck 3", 20.0, 250.0, "Neutral"))])
    course("fc-c9-qualification", "FC-C9", "Qualification", 3, "rehearsal", ENGAGEMENT,
           "FC-C9 Qualification (a REHEARSAL): FC-C8's three trucks and one window face 150 m ahead, a time limit of 180 s.",
           "Every indicator; GO iff the scored mean reaches 0.5, no no-fire truck is hit and the time holds.",
           [("Truck 1", crossing(9, 1))] + [(n, e) for n, e in fleeting(9, 10, "Truck 2")] + [("Truck 3", parked(9, 20, "Truck 3", 20.0, 250.0, "Neutral")), ("Window 1", face(9, 30, "Window 1", 0.0, 150.0))], 180)


def write_course(i, cid, step, title, level, kind, lib, what, judge, ents):
    cn = i + 1
    ent = {}
    for k, (name, e) in enumerate(ents):
        ent[CID(cn, 10 + k)] = e
    ent[CID(cn, 2)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Members", "ForceId": "Friend"}, "RefKey": {"Value": "Members"},
                       "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Site members", "parent": "^parent"}, "library": lib, "members": "site", "at": "self"}, "Origin": "Superior"}}
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro", "description": f"What: {what} The site MemberEvaluation inserts {lib}. Judge: {judge}",
                    "Anchor": {"Position": [0, 0, 0], "Heading": 0}, "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "training": {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "firecontrol", "level": level, "kind": kind}},
         "entities": ent}
    write_json(os.path.join(REPO, "macros", "courses", cid, "scenario.json"), d)


# ═══ the hosts, the plan, the smokes ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════
def host(kind, name, level, limit, what, judge):
    """A cabin host (the fc cabin's spawn point '@Start' carries the lane's site '@Lane1', as V-3's): the marksmanship host entities with the fire-control training block."""
    mk = FC._mk()
    O = LANE
    sc = mk["host_scenario"](f"What: {what} Judge: {judge}", [("Lane1", "Start", O)], kind=kind, level=level)
    sc["header"]["terrainName"] = TERRAIN
    t = sc["header"]["training"]
    t["area"] = "firecontrol"
    t["debrief"] = "firecontrol"                 # FireControlDebriefController.KindName
    t["timeLimitSeconds"] = limit
    for e in sc["entities"].values():
        if e.get("RefKey", {}).get("Value") == "TraineeEvaluation": e["Behavior"]["Params"]["library"] = BASIC
    write_json(os.path.join(REPO, "scenarios", kind, "firecontrol", name, "scenario.json"), sc)


HOSTS = {   # course id -> host path (the plan's run.host)
    "training": "training/firecontrol/fc-cabin",
    ("rehearsal", 90): "rehearsal/firecontrol/fc-cabin-check",
    ("rehearsal", 120): "rehearsal/firecontrol/fc-cabin-check-l2",
    ("rehearsal", 180): "rehearsal/firecontrol/fc-cabin-check-l3",
}


def write_hosts():
    host("training", "fc-cabin", 1, 1800, "the fire-control cabin host (FC-S3, CE-4826): the Driver and the Gunner trainee check in at cabin-fc and a course of the firecontrol area starts at '@Lane1' (the spawn point '@Start' is the lane's site); the Gunner works the RWS console.",
         "the courses' own evaluation judges; the host only seats the crew and ends at 30 minutes.")
    host("rehearsal", "fc-cabin-check", 1, 90, "the fire-control cabin host for the level-1 REHEARSAL (FC-C3): as fc-cabin with a time limit of 90 s.", "the course's evaluation judges inside the limit.")
    host("rehearsal", "fc-cabin-check-l2", 2, 120, "the fire-control cabin host for the level-2 REHEARSAL (FC-C6): as fc-cabin with a time limit of 120 s.", "the course's evaluation judges inside the limit.")
    host("rehearsal", "fc-cabin-check-l3", 3, 180, "the fire-control cabin host for the level-3 REHEARSAL (FC-C9): as fc-cabin with a time limit of 180 s.", "the course's evaluation judges inside the limit.")


def write_plan():
    parts = []
    for lvl in (1, 2, 3):
        steps = []
        for (cid, step, title, level, kind, lib, what, judge, ents, limit) in COURSES:
            if level != lvl: continue
            hostp = HOSTS["training"] if kind == "training" else HOSTS[("rehearsal", limit)]
            steps.append({"id": step, "scenario": None, "run": {"scenario": None, "episode": f"courses/{cid}", "host": hostp, "args": None}, "unlock": {"always": True}})
        parts.append({"id": f"p{lvl}", "name": f"Level {lvl}", "unlock": {"always": True}, "steps": steps})
    plan = {"schemaVersion": 1, "id": "fc-courses", "version": 1, "name": "Fire control - courses (FC-S3)",
            "recommend": {"policy": "in-order", "rehearsalWhen": "ready", "maxSuggestions": 3, "staleDays": 21}, "guided": False, "parts": parts}
    pth = os.path.join(REPO, "training", "plans", "fc-courses.json")   # TrainingJson writes no trailing newline (Seed_RepoTreeIsValid compares bytes)
    with open(pth, "w", encoding="utf-8", newline="") as f:
        f.write(json.dumps(plan, indent=2, ensure_ascii=False))
    print("wrote", os.path.relpath(pth, REPO))


def smoke(level, course_id, names):
    """fc-course-smoke-lN: check in at cabin-fc, start `course_id` at @Lane1: its entities exist and each target's figure row exists (no firing)."""
    name = f"fc-course-smoke-l{level}"
    do = [{"name": "c1 begin", "at": 7.0, "episode": {"start": {"name": "c1", "course": f"courses/{course_id}", "at": "@Lane1"}}},
          {"name": "c1 halt", "at": "attempt+8", "episode": {"stop": {"name": "c1"}}}]
    ex = [{"name": f"the course's episode entities exist ({course_id} was inserted at @Lane1)", "on": "training", "path": "episode(c1).entities", "op": ">", "value": 0, "after": "attempt"}]
    for n in names:
        ex.append({"name": f"{n} has its engagement row (a figure row is made the first tick the lane's trainee meets the figure)", "on": "figure", "who": n, "path": "windows", "op": ">=", "value": 0, "after": "attempt+3"})
    FC.cabin_host(name, f"FC-S3 part A smoke, level {level} (CE-4826): the Driver and the Gunner check in at cabin-fc; the course {course_id} starts at '@Lane1' and nobody fires.",
                  f"(1) the episode's entities exist; (2) every target ({', '.join(names)}) has an engagement figure row. Fail: no entities (the start was refused), or a target without a row.",
                  do, ex, list(names), course=True, run_for=30.0, terrain=TERRAIN, origin=LANE)
    cp = os.path.join(FC.ROOT, name, "checks.json")   # the shared helper writes V-3's $doc: say what generated THIS one
    ch = json.load(open(cp, encoding="utf-8"))
    ch["$doc"] = ch["$doc"].replace("(CE-4824 on the fire-control cabin, CE-4827). Generated by scripts/gen-fire-control-scenarios.py", "(FC-S3 part A, CE-4826). Generated by scripts/gen-fire-control-courses.py")
    with open(cp, "w", encoding="utf-8") as f:
        json.dump(ch, f, indent=2, ensure_ascii=False); f.write("\n")



# ── ⭐ part B (CE-4826): the §8 FEATURE scenarios — each runs a REAL course on cabin-fc with the console scripted (design §8, §12) ──────────────

def console_up():
    """The console's procedure, onsite-relative: POWER, MODE twice (SINGLE -> BURST -> AUTO: the trigger is a held level only in AUTO, V-3), ARM after the self-test."""
    return [FC.cpress("power", 2.0, "POWER"), FC.cpress("mode burst", 4.5, "MODE"), FC.cpress("mode auto", 4.8, "MODE"), FC.cpress("armed", 6.0, "ARM")]


CONVERGE_S = 2.5   # the gun follows a look onto the line within 2 degrees in ~1.8 s (dv-rws-look-lay, measured) — the burst waits for it


def burst(k, who, at, seconds=1.5, off=None):
    """Lay the console on `who` at attempt+`at` and hold FIRE `seconds` once the gun has converged (CONVERGE_S later, AUTO)."""
    aim = {"at": who} if off is None else {"at": who, "offsetMm": off}
    return [{"name": f"laid {k}", "at": f"attempt+{at:g}", "control": {"station": 3, "aim": aim}},
            {"name": f"burst {k}", "at": f"attempt+{at + CONVERGE_S:g}", "control": {"station": 3, "hold": "FIRE", "for": seconds}}]


def feature(name, course_id, do, ex, later, what, judge, halt_at, run_for):
    """A feature scenario: cabin-fc check-in, the console up, the course at @Lane1, `do` (attempt-anchored), the halt at attempt+`halt_at`."""
    rows = console_up() + [{"name": "c1 begin", "at": 7.0, "episode": {"start": {"name": "c1", "course": f"courses/{course_id}", "at": "@Lane1"}}}] + do
    rows.append({"name": "c1 halt", "at": f"attempt+{halt_at:g}", "episode": {"stop": {"name": "c1"}}})
    FC.cabin_host(name, what, judge, rows, ex, list(later), course=True, run_for=run_for, terrain=TERRAIN, origin=LANE)
    cp = os.path.join(FC.ROOT, name, "checks.json")
    ch = json.load(open(cp, encoding="utf-8"))
    ch["$doc"] = ch["$doc"].replace("(CE-4824 on the fire-control cabin, CE-4827). Generated by scripts/gen-fire-control-scenarios.py", "(FC-S3 part B, §8, CE-4826). Generated by scripts/gen-fire-control-courses.py")
    with open(cp, "w", encoding="utf-8") as f:
        json.dump(ch, f, indent=2, ensure_ascii=False); f.write("\n")


def fc_static():
    """fc-static (§8): FC-C2's three parked trucks at 200 / 400 / 600 m; a burst laid on each — every truck is hit, HitsPerEnemy reaches its target."""
    do, ex = [], []
    for k in (1, 2, 3):
        do += burst(k, f"Truck {k}", 3.0 + 6.0 * (k - 1))
        # ⚠ no "at": the RWS fires along the console's laid line, not AT a unit (RemoteOperated, D-149) — its shots name no target
        ex.append({"name": f"Truck {k} ({[200, 400, 600][k - 1]} m) is HIT by its burst (a round that hit it)", "on": "shot", "n": "1", "hit": f"Truck {k}",
                   "after": f"burst {k}", "before": f"burst {k}+3"})
    ex.append({"name": "the gun FIRES on burst 1 (a shot is recorded)", "on": "shot", "n": "1", "after": "burst 1", "before": "burst 1+3"})
    ex.append({"name": "the gun is ON TARGET before burst 1 (the muscle reports the laid line)", "on": "field", "who": FC.CONSOLE, "memory": FC.RWSC, "field": "OnTarget", "op": "==", "value": 1, "after": "laid 1+2", "before": "burst 1+1"})
    ex.append({"name": "Hits per enemy reaches its target (1: every truck hit)", "on": "field", "who": "Hits per enemy", "path": "ObjectiveStatus.Value", "op": ">=", "value": 1.0, "after": "burst 3+3"})
    feature("fc-static", "fc-c2-static", do, ex, ["Truck 1", "Truck 2", "Truck 3", "Hits per enemy"],
            "§8 fc-static (CE-4826): FC-C2 on cabin-fc — three parked HMMWVs at 200 / 400 / 600 m; the Gunner trainee lays the RWS console on each in turn and fires a 1 s AUTO burst.",
            "(1) each truck is hit by its burst; (2) Hits per enemy reaches 1. Fail: a truck not hit (the lay or the range), or the indicator not set.",
            halt_at=24.0, run_for=56.0)


FEATURES = {"fc-static": lambda: fc_static()}


def main():
    only = set(sys.argv[1:])
    if only:   # ⭐ part B: regenerate only the named feature scenarios
        for n in only: FEATURES[n]()
        return
    for name, (level, keys, ns) in LIBRARIES.items():
        eval_library(name, level, keys, ns)
    define_courses()
    for i, row in enumerate(COURSES):
        write_course(i, *row[:9])
    write_hosts()
    write_plan()
    smoke(1, "fc-c2-static", ["Truck 1", "Truck 2", "Truck 3"])
    smoke(2, "fc-c4-movers", ["Truck 1", "Truck 2"])
    smoke(3, "fc-c8-mixed", ["Truck 1", "Truck 2", "Truck 3"])
    for fn in FEATURES.values(): fn()


if __name__ == "__main__":
    main()
