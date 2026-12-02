#!/usr/bin/env python3
"""gen-marksmanship-scenarios.py - scenarios/tests/mk-measures (CH-1, CE-4800; docs/designs/training/DESIGN_Marksmanship_Training.md §18 Proof).

The dev trainee is checked in at desk-01 with the rifle replica R-V01 (the rifle device in his kit, an M4A1 in his hands, training §22) and shoots two strings of five rounds
at a round 10-ring face (TKB 2023) 25 m in front of him, through the B-1 test aim (the scripted station aims at points ON the face's plane). The offsets (mm right, mm up) are chosen
so the group's EXTREME SPREAD is 57 mm and its mean point 30 mm right, 0 up. The exercise ends on its time trigger; the attempt's indicators (macros/evaluation/marksmanship) are then
read through the training cue: trainee(dev-trainee-1).lastAttempt.indicator(group|bias-x|bias-y|score).value.

    python3 scripts/gen-marksmanship-scenarios.py
"""
import json
import os

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "scenarios", "tests")


def guid(n):
    return f"f4c20000-0000-4000-8000-{n:012d}"


# the offsets of the two strings: (mm to the shooter's right, mm up) from the face's centre
STRING_1 = [(2, 0), (30, 10), (30, -10), (18, 5), (42, -5)]
STRING_2 = [(59, 0), (30, 8), (30, -8), (30, 0), (29, 0)]
EYE = (80.0, 100.0)                 # the Start: facing +x
FACE_X = 105.15                       # 25.15 m ahead, turned to face him (the shot-record scenario's geometry)
AIM_X, AIM_Y0, AIM_Z0 = 105.0, 100.0, 0.9841   # the plane of the face; y: right is -y; z: the centre height + the 25 m zero


def aim(right_mm, up_mm):
    return [AIM_X, round(AIM_Y0 - right_mm / 1000.0, 4), round(AIM_Z0 + up_mm / 1000.0, 4)]


def entities():
    return {
        guid(1): {"TkbIdentity": {"TkbType": 8815}, "EntityInfo": {"Name": "Role Trainee", "ForceId": "Friend"},
                  "DeployRole": {"Side": "Friend", "PersonTkbType": 2017, "Name": "Trainee", "MaxCount": 4}},
        guid(2): {"TkbIdentity": {"TkbType": 8814}, "EntityInfo": {"Name": "Start", "ForceId": "Friend"}, "RefKey": {"Value": "Start"},
                  "SimTransform": {"Position": [EYE[0], EYE[1], 0], "Rotation": [0, 0, 0, 1]}, "SpawnArea": {"Side": "Friend", "FacingDeg": 0, "Mode": "Point"}},
        guid(3): {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Trainee evaluation", "ForceId": "Friend"}, "RefKey": {"Value": "TraineeEvaluation"},
                  "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Trainee evaluation"}, "library": "macros/evaluation/marksmanship", "members": "trainees", "at": "self"}, "Origin": "Superior"}},
        guid(4): {"TkbIdentity": {"TkbType": 8861}, "EntityInfo": {"Name": "The end", "ForceId": "Friend"},
                  "Behavior": {"Name": "Trigger", "Params": {"common": {"title": "The end"}, "when": {"$type": "ScenarioTime", "fromSeconds": 34}, "do": [{"act": "EndExercise", "args": {"reason": "time"}}]}, "Origin": "Superior"}},
        guid(5): {"SimTransform": {"Position": [FACE_X, EYE[1], 0], "Rotation": [0, 0, 1, 0]}, "TkbIdentity": {"TkbType": 2023}, "EntityInfo": {"Name": "Face round", "ForceId": "Hostile"}},
    }


def scenario():
    return {
        "$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
        "header": {
            "subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "basic-desert",
            "description": "What: the marksmanship MEASURES (CH-1, CE-4800; marksmanship design section 18). The dev trainee is checked in at desk-01 with the rifle replica R-V01 and shoots two strings of five rounds at a round 10-ring face "
                           "(TKB 2023) 25 m in front of him through the test aim of B-1 (the scripted station aims at points on the face's plane); the offsets are chosen so the group's extreme spread is 57 mm and its mean point 30 mm "
                           "right, 0 up. The attempt's indicators come from the macro macros/evaluation/marksmanship: score (TargetScore), group (Dispersion), bias-x / bias-y (MissBias). "
                           "Judge: group 57 mm (+-2), bias-x +30 mm (+-2), bias-y 0 mm (+-2), score = the rings the ten rounds earned; the same under cs-CZ (no decimal comma anywhere). "
                           "Fail: a group that reads a different number, a bias on the wrong axis or sign, a score that is not the rings. Check: scripts/scenario-regression.sh mk-measures",
            "training": {"schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 1, "kind": "training", "debrief": None, "role": "Trainee", "start": "@Start", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 60},
        },
        "entities": entities(),
    }


def checks():
    do = [
        {"name": "bound", "at": 0, "training": {"station": {"n": 1, "id": "desk-01"}}},
        {"name": "ci", "at": 1, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["R-V01"]}}},
        {"name": "viewed", "at": 5.0, "view": {"station": 1, "source": "trainee:ci/device:1"}},
        {"name": "single", "at": 6.0, "control": {"station": 1, "press": "MODE"}},
    ]
    t = 7.5
    n = 0
    for string in (STRING_1, STRING_2):
        for right, up in string:
            n += 1
            do.append({"name": f"aim {n}", "at": round(t, 2), "control": {"station": 1, "aim": aim(right, up)}})
            do.append({"name": f"press {n}", "at": round(t + 1.05, 2), "control": {"station": 1, "press": "TRIGGER"}})
            t += 1.5
        t += 2.0   # a breath between the strings
    do.append({"name": "close", "at": 37.0, "training": {"closeDebrief": True}})   # the debrief closes: the attempt is saved
    ind = lambda i, f: f"trainee(dev-trainee-1).lastAttempt.indicator({i}).{f}"
    row = lambda name, path, op, value: {"name": name, "on": "training", "path": path, "op": op, "value": value, "atEnd": True}
    expect = [
        {"name": "ten rounds, each with a record", "on": "shot", "n": 10, "where": {"zone": ["!=", None]}, "after": "viewed"},
        row("the attempt ends", "lastAttempt.step", "==", "MK-1"),
        row("group: the extreme spread is 57 mm (lower bound)", ind("group", "value"), ">=", 55),
        row("group: the extreme spread is 57 mm (upper bound)", ind("group", "value"), "<=", 59),
        row("bias-x: the mean point is 30 mm right (lower bound)", ind("bias-x", "value"), ">=", 28),
        row("bias-x: the mean point is 30 mm right (upper bound)", ind("bias-x", "value"), "<=", 32),
        row("bias-y: the mean point is level with the centre (lower bound)", ind("bias-y", "value"), ">=", -2),
        row("bias-y: the mean point is level with the centre (upper bound)", ind("bias-y", "value"), "<=", 2),
        row("score: the rings the ten rounds earned", ind("score", "value"), "==", 99),
        row("score: it is a measure, active (not skipped)", ind("score", "state"), "==", "active"),
    ]
    return {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 18 - mk-measures (CH-1, CE-4800). Generated by scripts/gen-marksmanship-scenarios.py. Live (the station flow needs Live); no golden.",
            "runFor": 48, "live": True, "do": do, "expect": expect}


def main():
    d = os.path.join(ROOT, "mk-measures")
    os.makedirs(d, exist_ok=True)
    for name, obj in (("scenario.json", scenario()), ("checks.json", checks())):
        with open(os.path.join(d, name), "w", encoding="utf-8") as f:
            json.dump(obj, f, indent=2, ensure_ascii=False)
            f.write("\n")
    print("wrote", d)


main()
