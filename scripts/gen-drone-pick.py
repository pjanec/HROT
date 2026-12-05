#!/usr/bin/env python3
"""⭐ CE-2522 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §24, PK-1) — MODE A of the drone training: the drone is already IN the host scenario and the
check-in says which one his ground station commands. Three feature scenarios (the host has a role, a spawn point (no site — mode A needs no episode) and the drone(s)):

    dt-pick-one    ONE drone, the check-in names none        => the station is paired to it (the deploy's "only drone"), he powers, arms and takes off: it flies
    dt-pick-named  TWO drones, the check-in names the second => his station commands THAT one: it flies, the first never leaves the ground
    dt-pick-none   TWO drones, the check-in names none        => accepted, the station names none, the flow's line says unpaired

    python3 scripts/gen-drone-pick.py
"""
import json
import os

REPO = os.path.join(os.path.dirname(__file__), "..")
DOC = "docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §24 (CE-2522, PK-1)"
OBJECTIVE, SPAWN, ROLE, RECON, SOLDIER = 8860, 8814, 8815, 407, 2002
# ⚠ a field cue reads the DUMPED json: an EMPTY EntityLink dumps as the number 0 (EntityLinkJsonConverter.Write): linked = != 0, unpaired = == 0
STATION = "trainee:ci/device:1"   # his ground station: made with him at check-in from the replica DS-V01 (ReplicaOf)
NORTH = [0, 0, 0.707107, 0.707107]


def g(block, n):
    return f"d5c1{block:04x}-0000-4000-8000-{n:012d}"


def dump(path, obj):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, indent=2, ensure_ascii=False)
        f.write("\n")


def host(block, what, judge, drones):
    ents = {
        g(block, 1): {"TkbIdentity": {"TkbType": ROLE}, "EntityInfo": {"Name": "Role Trainee", "ForceId": "Friend"},
                      "DeployRole": {"Side": "Friend", "PersonTkbType": SOLDIER, "Name": "Trainee", "MaxCount": 1}},
        g(block, 2): {"TkbIdentity": {"TkbType": SPAWN}, "EntityInfo": {"Name": "Start", "ForceId": "Friend"}, "RefKey": {"Value": "Start"},
                      "SimTransform": {"Position": [40, 40, 0], "Rotation": [0, 0, 0, 1]}, "SpawnArea": {"Side": "Friend", "FacingDeg": 0, "Mode": "Point"}},
        g(block, 3): {"TkbIdentity": {"TkbType": OBJECTIVE}, "EntityInfo": {"Name": "Trainee evaluation", "ForceId": "Friend"}, "RefKey": {"Value": "TraineeEvaluation"},
                      "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Trainee evaluation"}, "library": "macros/test/tr-flow-eval", "members": "trainees", "at": "self"}, "Origin": "Superior"}},
    }
    for i, (name, xy) in enumerate(drones):
        ents[g(block, 10 + i)] = {"SimTransform": {"Position": [xy[0], xy[1], 0.08], "Rotation": NORTH}, "Health": {"Current": 10, "Max": 10}, "TkbIdentity": {"TkbType": RECON},
                                  "EntityInfo": {"Name": name, "ForceId": "Friend"}, "RefKey": {"Value": name.replace(" ", "")}, "Behavior": {"Name": "RemotePilot", "Params": {}, "Origin": "Superior"}}
    name = {3: "dt-pick-one", 4: "dt-pick-named", 5: "dt-pick-none"}[block]
    return {
        "$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
        "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "berlin",
                   "description": f"What: {what} Judge: {judge} Check: scripts/scenario-regression.sh {name}",
                   "training": {"schemaVersion": 1, "version": 1, "area": "drone", "level": 1, "kind": "training", "debrief": None, "role": "Trainee",
                                "start": "@Start", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 300}},
        "entities": ents,
    }


ANCHORS = {
    "has station": {"on": "field", "who": STATION, "path": "ReplicaOf.ReplicaId", "op": "==", "value": "DS-V01"},
    "is paired": {"on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": 0},
    "is linked": {"on": "field", "who": STATION, "memory": "DroneStationState", "field": "Mode", "op": "==", "value": "Linked"},
    "is armed": {"on": "field", "who": STATION, "memory": "DroneStationState", "field": "Mode", "op": "==", "value": "Armed"},
}


def press(name, at, button):
    return {"name": name, "at": at, "control": {"station": 1, "press": button}}


def checks(controls, extra_do, expect):
    ci = {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["DS-V01"]}
    if controls: ci["controls"] = controls
    return {"$doc": DOC + " — runs LIVE (a check-in spawns its man only on an OperatingLive world); a live run records no golden. Rows after the check-in run from ANCHORS, so the same rows hold on a slower split.",
            "runFor": 60, "live": True, "sampleEvery": 0.05, "anchors": ANCHORS,
            "do": [{"name": "bound", "at": 0.5, "training": {"station": {"n": 1, "id": "desk-01"}}},
                   {"name": "ci", "at": 1, "training": {"checkIn": ci}}, *extra_do],
            "expect": [
                {"name": "DEV-001 is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
                {"name": "his station is made with him from DS-V01", "on": "field", "who": STATION, "path": "ReplicaOf.ReplicaId", "op": "==", "value": "DS-V01", "after": "ci"},
                *expect]}


FLY = [{"name": "viewed", "at": "is paired+0.5", "view": {"station": 1, "source": STATION}},
       press("powered", "viewed+0.5", "POWER"),
       press("armed", "is linked+0.25", "ARM"),
       press("takeoff", "is armed+0.25", "TAKEOFF")]

SCEN = os.path.join(REPO, "scenarios", "training", "drone")


def write(name, scen, chk):
    dump(os.path.join(SCEN, name, "scenario.json"), scen)
    dump(os.path.join(SCEN, name, "checks.json"), chk)


write("dt-pick-one", host(3,
      "mode A with ONE drone (CE-2522, " + DOC + "): the host scenario holds one drone, 'Drone 1'. DEV-001 checks in at desk-01 with his ground station (the virtual DS-V01) and names NO drone - there is nothing to pick. The deploy pairs his station with the scenario's only drone; he powers, arms and takes off.",
      "(1) the check-in is accepted; (2) his station names a drone within 3 s of being made; (3) the flow's pairing line reads 'paired: Drone 1'; (4) he takes off: Drone 1 is above 2 m after the take-off. Fail: the station is unpaired, or the drone never flies.",
      [("Drone 1", (60, 40))]),
      checks(None, FLY, [
          {"name": "his station names a drone within 3 s (the deploy paired the only one)", "on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": 0, "after": "has station", "before": "has station+3"},
          {"name": "the flow says so: paired: Drone 1", "on": "training", "path": "flow(1).pairing", "op": "contains", "value": "paired: Drone 1", "after": "is paired"},
          {"name": "he took off: Drone 1 is above 2 m four seconds after the take-off press", "on": "field", "who": "Drone 1", "path": "SimTransform.Position.2", "op": ">", "value": 2, "after": "takeoff+4"}]))

write("dt-pick-named", host(4,
      "mode A with TWO drones (CE-2522, " + DOC + "): the host holds 'Drone 1' and 'Drone 2'. DEV-001 checks in with DS-V01 and the check-in NAMES the second (the verifier resolves the name to its live network id, as the station UI picks from the live list). His station commands THAT drone: he powers, arms and takes off - Drone 2 flies, Drone 1 never leaves the ground.",
      "(1) accepted; (2) his station names a drone within 3 s of being made; (3) the pairing line reads 'paired: Drone 2'; (4) Drone 2 is above 2 m after the take-off and Drone 1 NEVER rises above 1 m. Fail: the first drone flies (the pick was ignored).",
      [("Drone 1", (60, 40)), ("Drone 2", (60, 60))]),
      checks({"DS-V01": "Drone 2"}, FLY, [
          {"name": "his station names a drone within 3 s", "on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": 0, "after": "has station", "before": "has station+3"},
          {"name": "the flow says so: paired: Drone 2", "on": "training", "path": "flow(1).pairing", "op": "contains", "value": "paired: Drone 2", "after": "is paired"},
          {"name": "Drone 2 flies: above 2 m four seconds after the take-off press", "on": "field", "who": "Drone 2", "path": "SimTransform.Position.2", "op": ">", "value": 2, "after": "takeoff+4"},
          {"name": "Drone 1 NEVER leaves the ground (never above 1 m) once his station is paired — an untouched drone's Airborne flag reads 1, so the height is the honest measure", "after": "is paired",
           "never": {"on": "field", "who": "Drone 1", "path": "SimTransform.Position.2", "op": ">", "value": 1}}]))

write("dt-pick-none", host(5,
      "mode A with TWO drones and no pick (CE-2522, " + DOC + "): the host holds two drones; DEV-001 checks in with DS-V01 and names none. Two drones and no field: the check-in is accepted and the station is simply UNPAIRED (the instructor pairs it in the device form); the flow says so.",
      "(1) accepted; (2) his station is made and never names a drone (it carries no ControlledEntities); (3) the flow's pairing line starts 'unpaired'. Fail: the station is paired to a drone nobody chose, or the check-in is refused.",
      [("Drone 1", (60, 40)), ("Drone 2", (60, 60))]),
      checks(None, [], [
          # ⚠ an unpaired station carries NO ControlledEntities at all (the component appears with the first pairing write), so "Entity0 == 0" is unreadable here: the never-row and the flow's line (read back through OperatedDrones) judge it
          {"name": "it never names one", "after": "has station", "never": {"on": "field", "who": STATION, "path": "ControlledEntities.Entity0", "op": "!=", "value": 0}},
          {"name": "the flow says so: unpaired", "on": "training", "path": "flow(1).pairing", "op": "contains", "value": "unpaired", "after": "has station+3"}]))
print("wrote dt-pick-one, dt-pick-named, dt-pick-none")
