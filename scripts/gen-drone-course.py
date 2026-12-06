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
# ⚠ a field cue reads the DUMPED json: an EMPTY EntityLink dumps as the number 0 (EntityLinkJsonConverter.Write), a link as {NetworkId, Ref}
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
                        "on its first tick: his carried Drone station controls this drone and holds its route in slot 1 — ControlEntity, Running until visible) and the evaluation: "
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
                   "do": [{"act": "ControlEntity", "args": {"deviceType": STATION_TYPE, "entity": "@Drone"}},
                          # ⭐ CE-2513 (drone §9.7 DT3-1) — and its ROUTE in slot 1: the OSD's ROUTE chip and waypoint marker read it
                          {"act": "ControlEntity", "args": {"deviceType": STATION_TYPE, "entity": "@Route", "slot": 1}}]}, "Origin": "Superior"}},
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
        "training": {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "drone", "level": 1, "kind": "training"},   # ⭐ CE-2514: a plan step may name this course (run.episode) — the step catalogue reads its area from here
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
            {"name": "his station names a drone", "on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": 0, "after": "course"},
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

# ── ⭐ CE-2521 (§9.2c items ⑤ + ⑥b) — the kit MOVES with its site, and an episode stop removes it and its link ───────────────────────────────────
EAST = [0, 0, 0, 1]   # an identity rotation faces EAST (compass 90°): the whole kit turns 90° clockwise — north leg → east, east leg → south

write("dt-course-kit-moved", host(4, "dt-course-kit-moved",
      "The drone course at a SECOND site, turned 90° (CE-2521, " + DOC + " item ⑤): the same host as dt-course-kit, but '@Lane1' stands at (-200, 100) "
      "facing EAST. The course places the kit at the site's anchor and heading (at: site), so the drone on its pad faces east and the route runs 200 m east, then "
      "140 m south - the waypoints moved and turned with the kit (CE-2517). The trainee flies the SAME stick inputs (forward, then right: the sticks fly the "
      "drone's own frame).",
      "the same verdicts as dt-course-kit: the link within 6 s, route adherence scored and under 10 m, the landing scored. Fail: the route stayed where it was "
      "authored (a huge deviation), or the kit did not turn.",
      (-200, 100), EAST), flight_checks())


def stop_checks():
    return {
        "$doc": DOC + " item ⑥b — runs LIVE; a live run records no golden.",
        "runFor": 40, "live": True, "sampleEvery": 0.05,
        "later": ["Drone", "Link his station"],
        "do": [
            {"name": "bound", "at": 0.5, "training": {"station": {"n": 1, "id": "desk-01"}}},
            {"name": "ci", "at": 1, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["DS-V01"]}}},
            {"name": "course", "at": 5, "episode": {"start": {"name": "c1", "course": "training/drone/basic-route-course", "at": "@Lane1"}}},
            {"name": "halt", "at": 15, "episode": {"stop": {"name": "c1"}}},
            {"name": "again", "at": 22, "episode": {"start": {"name": "c2", "course": "training/drone/basic-route-course", "at": "@Lane1"}}},
        ],
        "expect": [
            {"name": "the first kit links his station", "on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": 0,
             "after": "course", "before": "halt"},
            {"name": "the stop removes the kit", "on": "training", "path": "episode(c1).entities", "op": "==", "value": 0, "after": "halt", "before": "again"},
            {"name": "... and his station's link is cleared (no pairing outlives its drone, D-147a)", "on": "field", "who": STATION,
             "path": "ControlledEntities.Entity0", "op": "==", "value": 0, "after": "halt", "before": "again"},
            {"name": "a new episode links the NEW drone", "on": "field", "who": "*Link his station", "path": "ObjectiveStatus.State", "op": "==", "value": "Achieved",
             "after": "again", "before": "again+6"},
            {"name": "... and his station names it", "on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": 0, "after": "again"},
        ],
    }


write("dt-course-kit-stop", host(5, "dt-course-kit-stop",
      "The drone course STOPPED and started again (CE-2521, " + DOC + " item ⑥b, DC-9): DEV-001 checks in with his ground station; the course starts at 5 s "
      "and its kit links his station to its drone; at 15 s the episode stops - the kit (drone, pad, route, rule, measures) is destroyed with the episode, and "
      "the station's pairing to the destroyed drone is cleared by its owner; at 22 s a second episode inserts a NEW kit, whose link rule links the new drone.",
      "(1) the first kit links his station; (2) the stop removes the kit and clears the link (never a pairing naming a destroyed drone - a save would write a GUID "
      "that names nothing); (3) the second episode's rule links the new drone within 6 s. Fail: the link survives the stop, or the second kit is not linked.",
      (40, 40), NORTH), stop_checks())

# ── ⭐ CE-2513 (DT-3, drone §9.7) — the OSD's ROUTE chip and next-waypoint marker; the indicator bars over the station ───────────────────────────────
def osd_route_checks():
    ch = flight_checks(extra_do=[{"name": "drift", "at": "north+5", "control": {"station": 1, "axis": {"2": 0.6}, "for": 4}}],   # a side drift on the north leg
                       extra_expect=[
        {"name": "on the north leg the OSD says ON ROUTE", "on": "hud", "source": "station:1", "text": ["==", "ON ROUTE"], "after": "north", "before": "drift"},
        {"name": "... and marks the next waypoint, WP 2 (the end of the north leg)", "on": "hud", "source": "station:1", "text": ["==", "WP 2"], "after": "north", "before": "drift"},
        {"name": "the side drift takes it beyond the 10 m corridor: OFF ROUTE n m", "on": "hud", "source": "station:1", "text": ["contains", "OFF ROUTE"], "after": "drift+2", "before": "east"},
        {"name": "the chip never says OFF ROUTE before the drift", "never": {"on": "hud", "source": "station:1", "text": ["contains", "OFF ROUTE"]}, "after": "north", "before": "drift"},
    ])
    ch["expect"] = [e for e in ch["expect"] if not e["name"].startswith("... and he kept to the route")]   # he leaves it on purpose
    return ch


write("dt-osd-route", host(6, "dt-osd-route",
      "The drone station's OSD on the course (CE-2513, " + DOC + " §9.7 DT-3, mockup D1): DEV-001 flies the basic route; on the north leg the OSD's ROUTE chip "
      "says ON ROUTE and the next waypoint (WP 2) is marked in the picture; 5 s into the leg he drifts sideways for 4 s, beyond the 10 m corridor.",
      "(1) ON ROUTE and WP 2 on the north leg, never OFF ROUTE before the drift; (2) OFF ROUTE n m after it. Fail: no chip (the station has no route — the kit's "
      "link rule's slot 1), OFF ROUTE on the route, or no OFF ROUTE after the drift.",
      (40, 40), NORTH), osd_route_checks())


def osd_bars_checks():
    return flight_checks(extra_expect=[
        # ⚠ the bars hold the host's own evaluation's HUD row too (tr-flow-eval: measured 4 rows = the kit's 3 + 1) — so each kit row is asserted BY NAME
        {"name": "while he flies, the HUD shows at least the kit's three HUD indicators as bar rows", "on": "hud", "source": "station:1",
         "element": "hud.own-evaluation", "count": [">=", 3], "after": "north", "before": "land"},
        *[{"name": f"... the {t} row", "on": "hud", "source": "station:1", "element": "hud.own-evaluation", "text": ["contains", t], "after": "north", "before": "land"}
          for t in ("Route adherence", "Battery margin", "Link losses")],
        {"name": "... the route row reads in metres", "on": "hud", "source": "station:1", "element": "hud.own-evaluation", "text": ["contains", " m"], "after": "north", "before": "land"},
    ])


write("dt-osd-bars", host(7, "dt-osd-bars",
      "The indicator bars over the drone station's view (CE-2513, " + DOC + " §9.7; §9.1: the player HUD draws over a device view): DEV-001 flies the basic "
      "route through his ground station; the kit's indicators marked for the HUD (route adherence, battery margin, link losses) show as bar rows.",
      "(1) the kit's three HUD indicators (route adherence, battery margin, link losses) show as bar rows while he flies (beside the host evaluation's own row); (2) the route row is in metres. Fail: no rows over the station's view, or a kit row missing.",
      (40, 40), NORTH), osd_bars_checks())

# ── ⭐ CE-2515 (drone §9.6) — the flight HISTORY: a long flight, a link loss in the middle ───────────────────────────────────────────────────────
def flight_log_checks():
    ch = flight_checks(run_for=250)
    legs = [("south", "east+11", {"3": -0.5}, 14), ("west", "south+15", {"2": -0.5}, 10), ("north 2", "west+11", {"3": 0.5}, 14), ("east 2", "north 2+15", {"2": 0.5}, 10),
            ("south 2", "east 2+11", {"3": -0.5}, 14), ("west 2", "south 2+15", {"2": -0.5}, 10)]
    do = [r for r in ch["do"] if r["name"] != "land"]
    do.append({"name": "linkloss", "at": "north+5", "malfunction": {"who": "Drone", "op": "start", "kind": "drone.link-loss", "for": 3}})   # shorter than the failsafe's 5 s hover: the sticks resume
    for name, at, axis, secs in legs:
        do.append({"name": name, "at": at, "control": {"station": 1, "axis": axis, "for": secs}})
    do.append(press("land", "west 2+11", "LAND"))
    ch["do"] = do
    drop = ("route adherence is scored", "... and he kept to the route", "landing is scored")   # a flown loop is not the course's route; only the HISTORY is judged here
    ex = [e for e in ch["expect"] if not e["name"].startswith(drop)]
    after = "land+12"
    def fl(name, path, op, value, **kw): return {"name": name, "on": "flight", "who": "Drone", "path": path, "op": op, "value": value, "after": after, **kw}
    ex += [
        fl("the flight is kept as SEALED SEGMENT records: at least two (the 64th point seals the first, the touchdown seals the last) — derived: ~1.4 km flown at one point per 20 m + the events", "segments", ">=", 2),
        fl("their indices are contiguous 0 … n - 1", "contiguous", "==", True),
        fl("the first point carries the take-off bit", "firstPointTakeOff", "==", True),
        fl("the history holds at least 64 + a partial segment of points", "points", ">", 64),
        fl("an event point carries the link-lost bit", "linkLostAt", ">=", 0),
        fl("... within one frame (17 ms) of the malfunction row's start: not later", "linkLostLagMs", "<=", 17),
        fl("... and not earlier (the pilot's tick and the row's stamp are one frame apart at most)", "linkLostLagMs", ">=", -17),
        fl("the link-back is a point too", "linkBackAt", ">=", 0),
        fl("the touchdown is a point (and sealed the last segment)", "touchdownAt", ">", 0),
    ]
    ch["expect"] = ex
    return ch


write("dt-flight-log", host(8, "dt-flight-log",
      "The drone's FLIGHT HISTORY (CE-2515, " + DOC + " §9.6): DEV-001 flies the course kit's drone out and back over two loops (north, east, south, west, twice, ~1.4 km); 5 s into the first north leg its radio fails for 3 s (a link-loss malfunction: "
      "the failsafe hovers, the sticks resume when it is back); he lands. The drone writes a point at every event, every 2 s or 20 m; the 64th point and the touchdown seal its current segment into a record.",
      "(1) at least two sealed FlightSegment records for the drone, contiguous indices 0 … n - 1; (2) the first point carries the take-off bit; (3) an event point carries the link-lost bit within one frame (17 ms) of the loss, and the link-back and the touchdown are points too. "
      "Fail: one record (the 64th point never sealed), a gap in the indices, the link loss between two points.",
      (40, 40), NORTH), flight_log_checks())

# ── ⭐ CE-2514 (DT-4, drone §9.8) — the attempt records HOW it was flown ─────────────────────────────────────────────────────────────────────────────
def controls_keyboard_checks():
    ch = flight_checks(run_for=70)
    drop = ("route adherence is scored", "... and he kept to the route", "landing is scored", "the link rule fired once")   # the stop below destroys the kit: its measures are judged by the attempt, not at the end
    ch["expect"] = [e for e in ch["expect"] if not e["name"].startswith(drop)]
    ch["do"] = [{"name": "stop", "at": "land+10", "episode": {"stop": {"name": "c1"}}}] + [{"name": "history 1", "at": 0.2, "training": {"history": {"trainee": "dev-trainee-1", "plan": {"id": "dt-courses-run-1", "from": "dt-courses"}}}}] + ch["do"]
    ch["expect"] += [
        {"name": "the course made D-1's attempt (the plan step that names it)", "on": "training", "path": "lastAttempt.step", "op": "==", "value": "D-1", "atEnd": True},
        {"name": "DT4-6: the keyboard station is NOT offered an ATTI qualification (D-ATTI-Q needs sticks: locked)", "on": "training", "path": "trainee(dev-trainee-1).step(D-ATTI-Q).state", "op": "==", "value": "locked", "atEnd": True},
        {"name": "the scripted station flies with KEYS (its axes are driven as keys): the attempt records Input keyboard", "on": "training", "path": "lastAttempt.input", "op": "==", "value": "keyboard", "atEnd": True},
    ]
    return ch


write("dt-controls-keyboard", host(9, "dt-controls-keyboard",
      "The drone's controls (CE-2514, " + DOC + " §9.8 DT4-5): DEV-001 flies the course kit's drone north 200 m and east 140 m with the sticks driven as KEYS (the scripted station is the keyboard: no pad ever moves its device), then lands; 10 s later the episode is stopped (the attempt is drafted and recorded as the course ended). "
      "The course's attempt carries the step D-1 of plan dt-courses and the input it was flown with.",
      "(1) the course made the attempt of plan step D-1; (2) its Input is 'keyboard' (a pad-flown attempt reads 'gamepad'). Fail: Input empty (the station-input fact never reached the flow) or 'gamepad'.",
      (40, 40), NORTH), controls_keyboard_checks())

# ── ⭐ CE-2515 B (drone §9.9) — "Repeat — same": the SAME random faults at the SAME delays after take-off, from the run's recorded draw ─────────────────────────────────────
import copy
FAULT_KINDS = [("drone.link-loss", 3), ("drone.gps-loss", 5), ("drone.fast-drain", 5), ("drone.motor-failure", 4), ("drone.wind-gust", 6)]
faults_kit = copy.deepcopy(kit)
faults_kit["header"]["description"] = ("What: the drone course KIT WITH FAULTS (CE-2515 B, " + DOC + " §9.9): the basic-route kit plus five fault triggers on its drone — a Pick group 'faults' of 2 over link loss, GPS loss, fast drain, motor failure "
                                       "and wind gust, each starting its kind once the drone is above 2 m, after a delay drawn between 5 and 20 s. Which two, and when, is the run's DRAW (variant + salt): a repeated episode repeats it.")
for i, (kind, secs) in enumerate(FAULT_KINDS):
    faults_kit["entities"][g(K, 60 + i)] = {
        "TkbIdentity": {"TkbType": TRIGGER}, "EntityInfo": {"Name": f"Fault {i + 1}", "ForceId": "Friend"},
        "Behavior": {"Name": "Trigger", "Params": {
            "common": {"title": f"Fault {i + 1}: {kind}", "subject": "^subject"},
            "when": {"$type": "OnEntity", "ref": "@Drone", "predicate": {"$type": "PropertyMatch", "componentType": "SimTransform", "propertyPath": "Position.Z", "operator": "Equals",
                                                                          "predicate": {"$type": "Numeric", "minValue": 2}}},
            "delay": {"$between": [5, 20]}, "maxFires": 1,
            "do": [{"act": "Malfunction", "args": {"target": "@Drone", "kind": kind, "duration": secs}}]}, "Origin": "Superior"},
        "Pick": {"group": "faults", "count": 2}}
dump(os.path.join(REPO, "macros", "training", "drone", "basic-route-faults", "Default", "scenario.json"), faults_kit)
faults_course = copy.deepcopy(course)
faults_course["header"]["description"] = "What: the drone course with FAULTS (CE-2515 B): basic-route-course over the kit macros/training/drone/basic-route-faults. " + faults_course["header"]["description"]
for e in faults_course["entities"].values():
    prm = e.get("Behavior", {}).get("Params", {})
    if prm.get("library") == "macros/training/drone/basic-route": prm["library"] = "macros/training/drone/basic-route-faults"
dump(os.path.join(REPO, "macros", "training", "drone", "basic-route-faults-course", "scenario.json"), faults_course)

# the host the flow loads for step D-2 (a role, a spawn point, the site, the host evaluation: as the other drone hosts) and the plan that names the step
repeat_host = host(10, "dt-repeat-same-host", "the host of plan step D-2 (CE-2515 B): the drone course with faults runs at its site '@Lane1'.", "n/a - a host the training flow loads; judged by dt-repeat-same.", (40, 40), NORTH)
dump(os.path.join(SCEN, "dt-repeat-same-host", "scenario.json"), repeat_host)
plan = json.load(open(os.path.join(REPO, "training", "plans", "dt-courses.json"), encoding="utf-8"))
steps = plan["parts"][0]["steps"]
if not any(st["id"] == "D-ATTI-Q" for st in steps):   # ⭐ CE-2514 DT4-6 — an ATTI qualification that needs sticks: dt-controls-keyboard expects the keyboard station is NOT offered it
    steps.append({"id": "D-ATTI-Q", "scenario": None, "run": {"scenario": None, "episode": "training/drone/dr-route-q-course", "host": "training/drone/dr-route-q-host", "args": None}, "unlock": {"always": True}, "needsSticks": True})
if not any(st["id"] == "D-2" for st in steps):
    steps.append({"id": "D-2", "scenario": None, "run": {"scenario": None, "episode": "training/drone/basic-route-faults-course", "host": "training/drone/dt-repeat-same-host", "args": None}, "unlock": {"always": True}})
with open(os.path.join(REPO, "training", "plans", "dt-courses.json"), "w", encoding="utf-8", newline="\n") as f: f.write(json.dumps(plan, indent=2, ensure_ascii=False))   # no trailing newline: the seed's canonical form
FLOW = "trainee:flow(1)/device:1"   # the station the SELF flow made for him from the ticked replica


def repeat_same_checks():
    def fly(tag, start):
        # fixed offsets from the Start press: the host load / the lane reset / the kit's link differ in length, so every row is a generous distance from the one before; both flights are the same rows
        return [{"name": f"viewed {tag}", "at": f"{start}+14", "view": {"station": 1, "source": FLOW}},
                press(f"powered {tag}", f"viewed {tag}+1", "POWER"), press(f"armed {tag}", f"powered {tag}+2", "ARM"), press(f"takeoff {tag}", f"armed {tag}+2", "TAKEOFF")]
    return {
        "$doc": DOC + " §9.9 (CE-2515 B) - the self-training screens run the drone course WITH FAULTS twice; the second is a Repeat - same. Windowed, live (a wall-paced run); no golden.",
        "windowed": True, "runFor": 190.0,
        "do": [
            {"name": "history 1", "at": 0.2, "training": {"history": {"trainee": "dev-trainee-1", "plan": {"id": "dt-courses-run-1", "from": "dt-courses"}}}},
            {"name": "bind", "at": 0.5, "training": {"station": {"n": 1, "id": "desk-01"}}},
            {"name": "type the id", "at": 1.0, "ui": {"imgui": "##mt_training_station/##ts_id", "type": "DEV-001"}},
            {"name": "tick his station", "at": 1.3, "ui": {"imgui": "##mt_training_station/##ts_rack_DS-V01"}},
            {"name": "log in", "at": 1.6, "ui": {"imgui": "##mt_training_station/##ts_pin", "type": "000000", "enter": True}},
            {"name": "choose D-2", "at": 7.0, "training": {"choose": "D-2"}},
            {"name": "start", "at": 14.0, "training": {"start": True}},
            *fly("1", "start"),
            {"name": "end the first", "at": "takeoff 1+34", "training": {"giveUp": True}},
            {"name": "repeat same", "at": "end the first+8", "training": {"repeatSame": True}},
            {"name": "choose D-2 again", "at": "repeat same+4", "training": {"choose": "D-2"}},
            {"name": "start again", "at": "choose D-2 again+4", "training": {"start": True}},
            *fly("2", "start again"),
            {"name": "end the second", "at": "takeoff 2+34", "training": {"giveUp": True}},
            {"name": "close the second", "at": "end the second+8", "training": {"closeDebrief": True}},
        ],
        "expect": [
            {"name": "the first course runs on the site", "on": "training", "path": "flow(1).state", "op": "==", "value": "onSite", "after": "start", "before": "end the first"},
            {"name": "the first attempt ends in a debrief", "on": "training", "path": "flow(1).state", "op": "==", "value": "debriefing", "after": "end the first+3", "before": "repeat same"},
            {"name": "Repeat - same closes the debrief: back at the step list", "on": "training", "path": "flow(1).state", "op": "==", "value": "choosing", "after": "repeat same+2", "before": "choose D-2 again"},
            {"name": "choosing D-2 again briefs it", "on": "training", "path": "flow(1).state", "op": "==", "value": "briefing", "after": "choose D-2 again+2", "before": "start again"},
            {"name": "the second course is on the site", "on": "training", "path": "flow(1).state", "op": "==", "value": "onSite", "after": "start again+3", "before": "end the second"},
            {"name": "two episodes were started in all", "on": "training", "path": "flow(1).episodes", "op": "==", "value": 2, "atEnd": True},
            {"name": "the first episode's drone had faults start (the draw picked two of five)", "on": "training", "path": "flow(1).episode(1).faults", "op": "contains", "value": "@", "atEnd": True},
            {"name": "the second episode's drone had faults start", "on": "training", "path": "flow(1).episode(2).faults", "op": "contains", "value": "@", "atEnd": True},
            {"name": "the SAME malfunction kinds started at the SAME delays after take-off (+-0.25 s: the sim step is dynamic, measured up to 0.09 and once above 0.15 on the split) in both episodes", "on": "training", "path": "flow(1).episode(1).faultsSameAs(2)", "op": "==", "value": True, "atEnd": True},
            {"name": "both attempts are recorded", "on": "training", "path": "trainee(dev-trainee-1).attempts", "op": "==", "value": 2, "after": "close the second+3", "atEnd": True},
            {"name": "the first record holds the draw it ran", "on": "training", "path": "trainee(dev-trainee-1).attempt(1).drawSeed", "op": "!=", "value": None, "atEnd": True},
            {"name": "the second record holds a draw too", "on": "training", "path": "trainee(dev-trainee-1).attempt(2).drawSeed", "op": "!=", "value": None, "atEnd": True},
        ],
    }


dump(os.path.join(SCEN, "dt-repeat-same", "scenario.json"), {
    "$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
    "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "test-town",
               "description": "What: the drone course WITH FAULTS (plan step D-2) through the self-training screens, twice: the first draws two of five drone faults at delays between 5 and 20 s after take-off; the debrief's Repeat - same starts the SECOND with the first's recorded draw "
                              "(CE-2515 B, " + DOC + " section 9.9). Judge: the same malfunction KINDS start on the drone in both episodes, each at the same delay after take-off within 0.25 s (the sim step is dynamic); both attempts are recorded with a draw. Fail: other kinds, other delays, or no faults at all. "
                              "Check: scripts/scenario-regression.sh dt-repeat-same"},
    "entities": {}})
dump(os.path.join(SCEN, "dt-repeat-same", "checks.json"), repeat_same_checks())

# ── ⭐ CE-2515 C / CE-2514 DT4-6 (drone §9.10) — the drone area's PLAN dr-basic: six steps, each its own course macro (a step is found by its course) over a kit with 0 / 1 / 2 drawn faults ─────────────────
# the fault kit is slice B's: basic-route-faults (Pick 2 of 5); the one-fault kit is the SAME triggers with count 1 (no second generator)
fault1_kit = copy.deepcopy(faults_kit)
for ent in fault1_kit["entities"].values():
    if isinstance(ent, dict) and "Pick" in ent: ent["Pick"]["count"] = 1
fault1_kit["header"]["description"] = fault1_kit["header"]["description"].replace("a Pick group 'faults' of 2", "a Pick group 'faults' of 1")
dump(os.path.join(REPO, "macros", "training", "drone", "basic-route-fault1", "Default", "scenario.json"), fault1_kit)
KITS = {"none": "macros/training/drone/basic-route", "one": "macros/training/drone/basic-route-fault1", "two": "macros/training/drone/basic-route-faults"}
# (step id, course/host stem, kit, level, kind, needsSticks, unlock)
ALL_KINDS = [k for k, _ in FAULT_KINDS]
DR_STEPS = [
    ("DR-BASIC-T", "dr-basic-t", "none", 1, "training", False, {"always": True}),
    ("DR-BASIC-Q", "dr-basic-q", "none", 1, "rehearsal", False, {"stepPassed": "DR-BASIC-T"}),
    ("DR-ROUTE-T", "dr-route-t", "none", 1, "training", False, {"stepPassed": "DR-BASIC-T"}),
    ("DR-ROUTE-Q", "dr-route-q", "none", 2, "rehearsal", True, {"stepPassed": "DR-ROUTE-T"}),
    ("DR-EMERG-T", "dr-emerg-t", "one", 1, "training", False, {"stepPassed": "DR-ROUTE-T"}),
    ("DR-EMERG-Q", "dr-emerg-q", "two", 2, "rehearsal", True, {"allOf": [{"stepPassed": "DR-EMERG-T"}, {"metMalfunctions": ALL_KINDS}]}),
]
plan_steps = []
for step_id, stem, kit_key, level, kind, sticks, unlock in DR_STEPS:
    crs = copy.deepcopy(course)
    crs["header"]["training"] = {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "drone", "level": level, "kind": kind}
    crs["header"]["description"] = f"What: the drone course of plan step {step_id} (CE-2515 C): basic-route-course over the kit {KITS[kit_key]}. " + course["header"]["description"]
    for e in crs["entities"].values():
        prm = e.get("Behavior", {}).get("Params", {})
        if prm.get("library") == "macros/training/drone/basic-route": prm["library"] = KITS[kit_key]
    dump(os.path.join(REPO, "macros", "training", "drone", stem + "-course", "scenario.json"), crs)
    hst = host(11 + len(plan_steps), stem + "-host", f"the host of plan step {step_id} (CE-2515 C).", "n/a - a host the training flow loads; judged by tr-drone-*.", (40, 40), NORTH)
    hst["header"]["training"]["kind"] = kind; hst["header"]["training"]["level"] = level
    dump(os.path.join(SCEN, stem + "-host", "scenario.json"), hst)
    st = {"id": step_id, "scenario": None, "run": {"scenario": None, "episode": "training/drone/" + stem + "-course", "host": "training/drone/" + stem + "-host", "args": None}, "unlock": unlock}
    if sticks: st["needsSticks"] = True
    plan_steps.append(st)
dr_plan = {"schemaVersion": 1, "id": "dr-basic", "version": 1, "name": "Drone operator - basic (CE-2515 C)",
           "recommend": {"policy": "in-order", "rehearsalWhen": "ready", "maxSuggestions": 3, "staleDays": 21}, "guided": False,
           "parts": [{"id": "p1", "name": "Level 1 and 2", "unlock": {"always": True}, "steps": plan_steps}]}
with open(os.path.join(REPO, "training", "plans", "dr-basic.json"), "w", encoding="utf-8", newline="\n") as f: f.write(json.dumps(dr_plan, indent=2, ensure_ascii=False))


def tr_drone_checks(step_id, fly, expect, extra_do=()):
    """The self-training screens on a dr-basic fixture plan: log in, choose the step, start (rows as dt-repeat-same)."""
    do = [{"name": "history 1", "at": 0.2, "training": {"history": {"trainee": "dev-trainee-1", "plan": {"id": "dr-basic-run-1", "from": "dr-basic"}, "attempts": list(extra_do)}}},
          {"name": "bind", "at": 0.5, "training": {"station": {"n": 1, "id": "desk-01"}}},
          {"name": "type the id", "at": 1.0, "ui": {"imgui": "##mt_training_station/##ts_id", "type": "DEV-001"}},
          {"name": "tick his station", "at": 1.3, "ui": {"imgui": "##mt_training_station/##ts_rack_DS-V01"}},
          {"name": "log in", "at": 1.6, "ui": {"imgui": "##mt_training_station/##ts_pin", "type": "000000", "enter": True}},
          {"name": "choose", "at": 7.0, "training": {"choose": step_id}}]
    if fly:
        do += [{"name": "start", "at": 14.0, "training": {"start": True}},
               {"name": "viewed", "at": "start+14", "view": {"station": 1, "source": FLOW}},
               press("powered", "viewed+1", "POWER"), press("armed", "powered+2", "ARM"), press("takeoff", "armed+2", "TAKEOFF"),
               {"name": "north", "at": "takeoff+4", "control": {"station": 1, "axis": {"3": 0.5}, "for": 14}},
               {"name": "end", "at": "takeoff+34", "training": {"giveUp": True}},
               {"name": "close", "at": "end+8", "training": {"closeDebrief": True}}]
    return {"$doc": DOC + " §9.10 (CE-2515 C) - self-training screens, windowed, live; no golden.", "windowed": True, "runFor": 90.0 if fly else 30.0, "do": do, "expect": expect}


def tr_drone_scenario(name, what, judge, checks):
    dump(os.path.join(SCEN, name, "scenario.json"), {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "test-town", "description": f"What: {what} Judge: {judge} Check: scripts/scenario-regression.sh {name}"}, "entities": {}})
    dump(os.path.join(SCEN, name, "checks.json"), checks)


def met(step, ago="PT10M", kinds=None):
    a = {"step": step, "outcome": "go", "ago": ago}
    if kinds: a["malfunctions"] = kinds
    return a


def step_state(step, value, **kw): return {"name": f"{step} reads {value}", "on": "training", "path": f"trainee(dev-trainee-1).step({step}).state", "op": "==", "value": value, **kw}


# T steps: run the course by keyboard, expect the attempt recorded against the step
for stem_step, name, extra in (("DR-BASIC-T", "tr-drone-basic-t", ()), ("DR-ROUTE-T", "tr-drone-route-t", (met("DR-BASIC-T"),)), ("DR-EMERG-T", "tr-drone-emergency-t", (met("DR-BASIC-T"), met("DR-ROUTE-T")))):
    exp = [{"name": "the step is open to him (its unlock holds)", "on": "training", "path": "flow(1).state", "op": "==", "value": "onSite", "after": "start", "before": "end"},
           {"name": f"the attempt is recorded for {stem_step}", "on": "training", "path": "lastAttempt.step", "op": "==", "value": stem_step, "atEnd": True},
           {"name": "flown with the keyboard (the scripted station has no pad)", "on": "training", "path": "lastAttempt.input", "op": "==", "value": "keyboard", "atEnd": True},
           {"name": "a keyboard run of a step that needs no sticks COUNTS", "on": "training", "path": "lastAttempt.uncounted", "op": "==", "value": "", "atEnd": True}]
    if stem_step == "DR-EMERG-T":
        exp += [{"name": "the drone met ONE drawn fault (Pick 1 of 5): its kind is on the attempt", "on": "training", "path": "lastAttempt.malfunctions", "op": "contains", "value": "drone.", "atEnd": True}]
    tr_drone_scenario(name, f"plan step {stem_step} of dr-basic (CE-2515 C) through the self-training screens, flown by keys.", "the attempt is recorded with the step, Input keyboard, counted" + ("; the faults the drone met are on it" if stem_step == "DR-EMERG-T" else "") + ".",
                      tr_drone_checks(stem_step, True, exp, extra))

# Q steps: the unlock and the pad lock (no flight: a qualification of a stick step cannot be flown without a pad)
tr_drone_scenario("tr-drone-basic-q", "plan step DR-BASIC-Q of dr-basic (CE-2515 C): a qualification locked until DR-BASIC-T is passed.", "locked before; open once DR-BASIC-T is passed (a keyboard run counts for a step that needs no sticks).",
                  tr_drone_checks("DR-BASIC-Q", False, [step_state("DR-BASIC-Q", "locked", **{"atEnd": True}), {"name": "starting it is refused: stepLocked (the briefing shows the gate; Start refuses with its code)", "on": "training", "path": "flow(1).refusal.code", "op": "==", "value": "stepLocked", "after": "try to start", "atEnd": True}], ()))
_bq = json.load(open(os.path.join(SCEN, "tr-drone-basic-q", "checks.json")))
_bq["do"].append({"name": "try to start", "at": 14.0, "training": {"start": True}})
dump(os.path.join(SCEN, "tr-drone-basic-q", "checks.json"), _bq)
tr_drone_scenario("tr-drone-route-q", "plan step DR-ROUTE-Q of dr-basic (CE-2515 C / DT4-6): an ATTI qualification that needs stick input.", "its T step passed, the step is STILL locked on this keyboard station: choosing it is refused with 'needs stick input'.",
                  tr_drone_checks("DR-ROUTE-Q", False, [step_state("DR-ROUTE-Q", "locked", atEnd=True),
                                                         {"name": "choosing it is refused: needs stick input", "on": "training", "path": "flow(1).refusal.reason", "op": "==", "value": "needs stick input", "after": "choose", "atEnd": True}],
                                  (met("DR-BASIC-T"), met("DR-ROUTE-T"))))
tr_drone_scenario("tr-drone-emergency-q", "plan step DR-EMERG-Q of dr-basic (CE-2515 C / DC-4): needs every fault met in a counted attempt, and sticks.", "locked while a fault kind is missing (the unlock names it); with all five met in counted attempts the unlock holds and only the pad lock refuses 'needs stick input'.",
                  tr_drone_checks("DR-EMERG-Q", False, [step_state("DR-EMERG-Q", "locked", atEnd=True),
                                                         {"name": "choosing it is refused: needs stick input (every fault was met, the pad is missing)", "on": "training", "path": "flow(1).refusal.reason", "op": "==", "value": "needs stick input", "after": "choose", "atEnd": True}],
                                  (met("DR-BASIC-T"), met("DR-ROUTE-T"), met("DR-EMERG-T", kinds=ALL_KINDS))))

print("wrote the drone course kit, course, dt-course-kit, dt-course-kit-moved, dt-course-kit-stop, dt-osd-route, dt-osd-bars and dt-flight-log")
