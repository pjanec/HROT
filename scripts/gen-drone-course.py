#!/usr/bin/env python3
"""⭐ CE-2520 / CE-2521 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.2c) — the DRONE COURSE: a course macro, the per-trainee KIT macro
(drone, landing pad, route, the link rule, the measures, the indicators) and its feature scenarios. Mode B: the course brings everything; the host
scenario only has a site, a spawn point and a role; the trainee checks in WITH his ground station (a replica, here the virtual DS-V01).

    python3 scripts/gen-drone-course.py
"""
import json
import os

REPO = os.path.join(os.path.dirname(__file__), "..")
DOC = "docs/designs/training/DESIGN_Drone_Operator_Training.md §9.2c"

OBJECTIVE, TRIGGER, ROUTE, AREA, ROLE, SPAWN = 8860, 8861, 8802, 8803, 8815, 8814
RECON, STATION_TYPE, SOLDIER = 407, "Drone station", 2002
STATION = "trainee:ci/device:1"   # his ground station: made with him at check-in from the replica DS-V01 (ReplicaOf)
NORTH = [0, 0, 0.707107, 0.707107]   # facing +y


def g(block, n):
    return f"d5c0{block:04x}-0000-4000-8000-{n:012d}"


def dump(path, obj):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, indent=2, ensure_ascii=False)
        f.write("\n")


# ── the KIT (one per trainee, inserted by the course's MemberEvaluation at the SITE) ──────────────────────────────────────────────────────────────
K = 1
DRONE, PAD, ROUTE_E, LINK = g(K, 2), g(K, 3), g(K, 4), g(K, 5)
FLIGHT, REACT, LOSSES, LANDING, BATTERY, ADHERENCE = g(K, 10), g(K, 11), g(K, 12), g(K, 13), g(K, 14), g(K, 15)
# the route, in the kit's frame (anchor 0,0 facing north): from the pad 200 m north, then 140 m east — flown at its hover height
WAYPOINTS = [(0, 0), (0, 200), (140, 200)]   # measured: 14 s of 0.5 pitch carries it ~200 m (~14 m/s)


def measure(guid, key, title, behavior, params, parent=FLIGHT):
    return {guid: {"TkbIdentity": {"TkbType": OBJECTIVE}, "EntityInfo": {"Name": title, "ForceId": "Friend"}, "RefKey": {"Value": key},
                   "Behavior": {"Name": behavior, "Params": {"common": {"title": title, "subject": "^subject", "parent": parent}, **params}, "Origin": "Superior"}}}


kit = {
    "$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
    "header": {
        "subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro",
        "description": ("What: the drone course KIT (CE-2520, " + DOC + "): ONE per trainee, inserted by the course at its site. It brings his drone (on the "
                        "pad), the landing pad (a 4 m square), the ROUTE (a map route: from the pad 200 m north, then 140 m east), the LINK RULE (fires once "
                        "on its first tick: his carried Drone station controls this drone — ControlEntity, Running until visible) and the evaluation: "
                        "'Flight' (WeightedMean) over malfunction reaction, landing accuracy (the pad), battery margin and route adherence; link losses "
                        "shown. Every measure's subject is the MAN (^subject) and names THIS drone. Nothing comes from the host scenario."),
        "Anchor": {"Position": [0, 0, 0], "Heading": 0},
        "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
        "Training": {
            "schemaVersion": 1, "root": "@Flight",
            "indicators": [
                {"id": "route", "objective": "@RouteAdherence", "skill": "drone.fly", "icon": "route", "unit": "m", "good": 0, "bad": 20, "hud": True},
                {"id": "batt", "objective": "@BatteryMargin", "skill": "drone.manage", "icon": "battery", "unit": "ratio", "good": 0.3, "bad": 0, "hud": True},
                {"id": "link", "objective": "@LinkLosses", "skill": "drone.fly", "icon": "signal", "unit": "", "good": 0, "bad": 3, "hud": True},
                {"id": "land", "objective": "@Landing", "skill": "drone.fly", "icon": "plane-arrival", "unit": "m", "good": 0, "bad": 10, "hud": False},
                {"id": "react", "objective": "@Reaction", "skill": "drone.emergencies", "icon": "stopwatch", "unit": "ratio", "good": 1, "bad": 0, "hud": False},
            ],
        },
    },
    "entities": {
        DRONE: {"SimTransform": {"Position": [0, 0, 0.08], "Rotation": NORTH}, "Health": {"Current": 10, "Max": 10}, "TkbIdentity": {"TkbType": RECON},
                "EntityInfo": {"Name": "Drone", "ForceId": "Friend"}, "RefKey": {"Value": "Drone"}, "Behavior": {"Name": "RemotePilot", "Params": {}, "Origin": "Superior"}},
        PAD: {"SimTransform": {"Position": [0, 0, 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": AREA}, "EntityInfo": {"Name": "Landing pad", "ForceId": "Friend"},
              "RefKey": {"Value": "Pad"}, "EditablePolyline": {"Points": [{"X": -2, "Y": -2}, {"X": -2, "Y": 2}, {"X": 2, "Y": 2}, {"X": 2, "Y": -2}], "Version": 0},
              "MapDisplayComponent": {"LayerMask": 8},
              "MapOverlayStyle": {"FillColor": [80, 200, 120, 80], "BorderColor": [80, 200, 120, 255], "LineThickness": 2, "IsClosed": True}},
        ROUTE_E: {"SimTransform": {"Position": [0, 0, 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": ROUTE}, "EntityInfo": {"Name": "Drone route", "ForceId": "Friend"},
                  "RefKey": {"Value": "Route"}, "RoutePlan": {"Waypoints": [{"X": x, "Y": y, "Z": 0, "TargetSpeed": 0, "HeightAgl": 10} for x, y in WAYPOINTS], "IsLoop": False}},
        LINK: {"TkbIdentity": {"TkbType": TRIGGER}, "EntityInfo": {"Name": "Link his station", "ForceId": "Friend"},
               "Behavior": {"Name": "Trigger", "Params": {
                   "common": {"title": "Link his station to his drone", "subject": "^subject"},
                   "when": {"$type": "ScenarioTime", "fromSeconds": 0}, "fireIfTrueWhenArmed": True, "maxFires": 1,
                   "do": [{"act": "ControlEntity", "args": {"deviceType": STATION_TYPE, "entity": "@Drone"}}]}, "Origin": "Superior"}},
        **measure(FLIGHT, "Flight", "Flight", "WeightedMean", {}, parent="^parent"),
        **measure(REACT, "Reaction", "Malfunction reaction", "MalfunctionReaction", {}),
        **{LOSSES: {**measure(LOSSES, "LinkLosses", "Link losses", "LinkLosses", {"drone": DRONE})[LOSSES]}},
        **measure(LANDING, "Landing", "Landing accuracy", "LandingAccuracy", {"pad": PAD, "drone": DRONE, "target": 3}),
        **measure(BATTERY, "BatteryMargin", "Battery margin", "Sample", {"input": "BatteryLeft", "aggregate": "Min", "target": 0.2}),
        **measure(ADHERENCE, "RouteAdherence", "Route adherence", "RouteAdherence", {"route": ROUTE_E, "drone": DRONE, "corridor": 10, "target": 5}),
    },
}
kit["entities"][LOSSES]["Behavior"]["Params"]["common"]["scored"] = False
dump(os.path.join(REPO, "macros", "training", "drone", "basic-route", "Default", "scenario.json"), kit)

# ── the COURSE (StartEpisode places it at a site) ────────────────────────────────────────────────────────────────────────────────────────────────
course = {
    "$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
    "header": {
        "subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro",
        "description": ("What: the drone BASIC-ROUTE course (CE-2520, " + DOC + "): ONE 'Members' MemberEvaluation (members: site, at: site, onDeath: fail) "
                        "over macros/training/drone/basic-route - every trainee at the SITE the course was started at gets his own kit, at the course's "
                        "anchor and heading (every attempt flies the same route). One trainee per site."),
        "Anchor": {"Position": [0, 0, 0], "Heading": 0},
        "Params": [{"Name": "parent", "TypeId": "EntityLink"}],
    },
    "entities": {
        g(2, 1): {"TkbIdentity": {"TkbType": OBJECTIVE}, "EntityInfo": {"Name": "Members", "ForceId": "Friend"}, "RefKey": {"Value": "Members"},
                  "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Drone course", "parent": "^parent"},
                                                                     "library": "macros/training/drone/basic-route", "members": "site", "at": "site", "onDeath": "fail"},
                               "Origin": "Superior"}},
    },
}
dump(os.path.join(REPO, "macros", "training", "drone", "basic-route-course", "scenario.json"), course)


# ── the feature scenarios (live: check-in + an episode need an OperatingLive cluster) ───────────────────────────────────────────────────────────
def host(block, name, what, judge, site_xy, site_heading_quat=(0, 0, 0, 1)):
    sx, sy = site_xy
    return {
        "$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
        "header": {
            "subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "berlin",
            "description": f"What: {what} Judge: {judge} Check: scripts/scenario-regression.sh {name}",
            "training": {"schemaVersion": 1, "version": 1, "area": "drone", "level": 1, "kind": "training", "debrief": None, "role": "Trainee",
                         "start": "@Start", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 300},
        },
        "entities": {
            g(block, 1): {"TkbIdentity": {"TkbType": ROLE}, "EntityInfo": {"Name": "Role Trainee", "ForceId": "Friend"},
                          "DeployRole": {"Side": "Friend", "PersonTkbType": SOLDIER, "Name": "Trainee", "MaxCount": 1}},
            g(block, 2): {"TkbIdentity": {"TkbType": SPAWN}, "EntityInfo": {"Name": "Start", "ForceId": "Friend"}, "RefKey": {"Value": "Start"},
                          "SimTransform": {"Position": [sx - 8, sy - 8, 0], "Rotation": [0, 0, 0, 1]},
                          "SpawnArea": {"Side": "Friend", "FacingDeg": 0, "Mode": "Point", "Site": "@Lane1"}},
            g(block, 3): {"TkbIdentity": {"TkbType": AREA}, "EntityInfo": {"Name": "Lane1", "ForceId": "Friend"}, "RefKey": {"Value": "Lane1"},
                          "SimTransform": {"Position": [sx, sy, 0], "Rotation": list(site_heading_quat)}},
            # the host's own evaluation (every site host has one, as the marksmanship hosts: the catalogue resolves training.evaluation to it); the COURSE scores the flight
            g(block, 4): {"TkbIdentity": {"TkbType": OBJECTIVE}, "EntityInfo": {"Name": "Trainee evaluation", "ForceId": "Friend"}, "RefKey": {"Value": "TraineeEvaluation"},
                          "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Trainee evaluation"}, "library": "macros/test/tr-flow-eval", "members": "trainees", "at": "self"}, "Origin": "Superior"}},
        },
    }


def status(name, who, path, op, value, **kw):
    return {"name": name, "on": "field", "who": who, "path": f"ObjectiveStatus.{path}", "op": op, "value": value, **kw}


def press(name, at, button):
    return {"name": name, "at": at, "control": {"station": 1, "press": button}}


ANCHORS = {
    "is linked to his drone": {"on": "field", "who": "*Link his station", "path": "ObjectiveStatus.State", "op": "==", "value": "Achieved"},   # ControlEntity succeeds only once the link is VISIBLE
    "is operated": {"on": "field", "who": STATION, "path": "PossessedBy.Mode", "op": "==", "value": "Operated"},
    "is linked": {"on": "field", "who": STATION, "memory": "DroneStationState", "field": "Mode", "op": "==", "value": "Linked"},
    "is armed": {"on": "field", "who": STATION, "memory": "DroneStationState", "field": "Mode", "op": "==", "value": "Armed"},
    "is hovering": {"on": "field", "who": STATION, "memory": "DroneStationState", "field": "Mode", "op": "==", "value": "Hover"},
}


def flight_checks(extra_expect=None, extra_do=None, run_for=150):
    return {
        "$doc": DOC + " — runs LIVE (a check-in and an episode need an OperatingLive cluster); a live run records no golden.",
        "runFor": run_for, "live": True, "sampleEvery": 0.05,
        "later": ["Drone", "Link his station", "Route adherence", "Landing accuracy"],   # the check-in and the course make them during the run
        "do": [
            {"name": "bound", "at": 0.5, "training": {"station": {"n": 1, "id": "desk-01"}}},
            {"name": "ci", "at": 1, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["DS-V01"]}}},
            {"name": "course", "at": 5, "episode": {"start": {"name": "c1", "course": "training/drone/basic-route-course", "at": "@Lane1"}}},
            {"name": "viewed", "at": "is linked to his drone+0.5", "view": {"station": 1, "source": STATION}},
            press("powered", "viewed+0.5", "POWER"),
            press("armed", "is linked+0.25", "ARM"),
            press("takeoff", "is armed+0.25", "TAKEOFF"),
            # the route: north 200 m (right stick forward), then east 140 m (right stick right), then land — the course's own geometry
            {"name": "north", "at": "is hovering+1", "control": {"station": 1, "axis": {"3": 0.5}, "for": 14}},
            {"name": "east", "at": "north+15", "control": {"station": 1, "axis": {"2": 0.5}, "for": 10}},
            press("land", "east+11", "LAND"),
            *(extra_do or []),
        ],
        "expect": [
            {"name": "the check-in is open (diagnostic)", "on": "training", "path": "checkIn(ci).state", "op": "!=", "value": "Refused", "after": "ci", "atEnd": True},
            {"name": "he is on the site (the episode path)", "on": "training", "path": "flow(1).state", "op": "==", "value": "onSite", "after": "ci"},
            {"name": "his station is made with him from DS-V01", "on": "field", "who": STATION, "path": "ReplicaOf.ReplicaId", "op": "==", "value": "DS-V01", "after": "ci"},
            {"name": "DEV-001 is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
            {"name": "the course inserts his kit: the link is up within 6 s (the link rule's ControlEntity saw it; measured 0.9 s editor, 3 s on a split)", "on": "field",
             "who": "*Link his station", "path": "ObjectiveStatus.State", "op": "==", "value": "Achieved", "after": "course", "before": "course+6"},
            {"name": "his station names a drone", "on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": None, "after": "course"},
            {"name": "the link rule fired once", "on": "field", "who": "*Link his station", "path": "ObjectiveStatus.FireCount", "op": "==", "value": 1, "atEnd": True},
            {"name": "the link rule never failed", "never": {"on": "field", "who": "*Link his station", "path": "ObjectiveStatus.State", "op": "==", "value": "Failed"}},
            status("route adherence is scored (he flew)", "*Route adherence", "Score", ">", 0, atEnd=True),
            status("... and he kept to the route: mean < 10 m", "*Route adherence", "Value", "<", 10, atEnd=True),
            {"name": "it lands", "on": "field", "who": "Drone", "path": "FlightState.Airborne", "op": "==", "value": 0, "after": "land+3"},
            status("landing is scored", "*Landing accuracy", "Value", ">", 0, atEnd=True),
            *(extra_expect or []),
        ],
        "anchors": ANCHORS,
    }


SCEN = os.path.join(REPO, "scenarios", "training", "drone")


def write(name, scen, checks):
    dump(os.path.join(SCEN, name, "scenario.json"), scen)
    dump(os.path.join(SCEN, name, "checks.json"), checks)


write("dt-course-kit", host(3, "dt-course-kit",
      "The drone course, mode B (CE-2520, " + DOC + "): the host has only a site '@Lane1', a spawn point and the role 'Trainee' who checks in with his ground station (the virtual replica DS-V01). DEV-001 checks in at desk-01; at 5 s the course training/drone/basic-route-course starts at '@Lane1' and inserts HIS kit "
      "there: a drone on a landing pad, a route 200 m north then 140 m east, the link rule and the measures. The link rule makes his carried station control "
      "the kit's drone; he powers, arms and takes off, flies north then east along the route, and lands.",
      "(1) the check-in is accepted; (2) his station controls a drone within 6 s of the course start (the link rule, nothing from the host); (3) the rule "
      "succeeded; (4) route adherence is scored and under 10 m; (5) the drone lands and landing accuracy is scored. Fail: no link, the rule fails, the "
      "route is not scored.",
      (40, 40), NORTH), flight_checks())

print("wrote the drone course kit, course and dt-course-kit")
