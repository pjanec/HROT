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
        row("the attempt ends", "lastAttempt.step", "==", "MK-0"),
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


# ═══ CH-3a (CE-4804) — M-1 mk-grouping-25 and M-2 mk-kd-100: real plan steps (training/marksmanship), the same station flow, check-in and test aim ═══════════════════════════════════════
STEPS = os.path.join(os.path.dirname(ROOT), "training", "marksmanship")
MACROS = os.path.join(os.path.dirname(os.path.dirname(ROOT)), "macros", "evaluation")

M1_SHOTS = [[(r - 50, u + 10) for r, u in string] for string in (STRING_1, STRING_2, [(30, 3), (30, -3), (26, 0), (34, 0), (30, 0)])]   # 15 rounds: spread 57 mm, mean point 20 mm LEFT and 10 mm UP
# M-2: ten rounds at known rings (the bullet's edge is inside a ring when the centre is: every offset is >= 10 mm from a ring boundary — rings are 50 mm wide)
M2_SHOTS = [(0, 0), (20, 20), (-30, 10), (70, 0), (0, -80), (-60, 60), (120, 0), (-100, -90), (0, -170), (180, 0)]   # 10 10 10 9 9 9 8 8 7 7 = 87


def macro(name, description, indicators, measures, rounds, rounds_title="Rounds"):
    """A per-step evaluation macro: a WeightedMean root, the measures, a Rounds measure and the trigger that ends the exercise once the rounds are fired (+1.5 s for the last to land)."""
    g = lambda n: f"f4c30000-0000-4000-8000-{n:012d}"
    root = g(1)
    ents = {}
    def add(n, title, key, beh, params, tkb=8860):
        e = {"TkbIdentity": {"TkbType": tkb}, "EntityInfo": {"Name": title, "ForceId": "Friend"}}
        if key: e["RefKey"] = {"Value": key}
        e["Behavior"] = {"Name": beh, "Params": json.dumps(params), "Origin": "Superior"}
        ents[g(n)] = e
    c = lambda title, scored=None: {"common": {**{"title": title, "subject": "^subject", "parent": root}, **({"scored": scored} if scored is not None else {})}}
    add(1, "Course", "Course", "WeightedMean", {"common": {"title": "Course", "subject": "^subject", "parent": "^parent"}})
    n = 2
    for title, key, beh, extra, scored in measures:
        add(n, title, key, beh, {**c(title, scored), **extra}); n += 1
    rid = g(n)
    add(n, rounds_title, "Rounds", "RoundsFired", {**c(rounds_title, False), "target": rounds}); n += 1
    ents[g(n)] = {"TkbIdentity": {"TkbType": 8861}, "EntityInfo": {"Name": "All rounds fired", "ForceId": "Friend"},
                  "Behavior": {"Name": "Trigger", "Params": json.dumps({"common": {"title": "All rounds fired", "subject": "^subject"},
                      "when": {"$type": "OnEntity", "ref": rid, "predicate": {"$type": "PropertyMatch", "componentType": "ObjectiveStatus", "propertyPath": "Score", "operator": "Equals", "predicate": {"$type": "Numeric", "minValue": 0.99, "maxValue": 1}}},
                      "delay": 1.5, "do": [{"act": "EndExercise", "args": {"reason": "all rounds fired"}}]}), "Origin": "Superior"}}
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro", "description": description, "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "Training": {"schemaVersion": 1, "root": "@Course", "indicators": indicators}},
         "entities": ents}
    out = os.path.join(MACROS, name, "Default")
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "scenario.json"), "w", encoding="utf-8") as f:
        json.dump(d, f, indent=2, ensure_ascii=False); f.write("\n")


def step_scenario(name, description, library, range_m):
    """The plan step's scenario AND the regression host: the trainee is checked in with the rifle replica, a round 10-ring face (2023) stands <range_m> in front of him."""
    ents = entities()
    ents[guid(3)]["Behavior"]["Params"]["library"] = library
    ents[guid(5)]["SimTransform"]["Position"] = [EYE[0] + range_m + 0.15, EYE[1], 0]
    del ents[guid(4)]   # no time trigger: the step ends when its macro's rounds are fired
    sc = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
          "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "basic-desert", "description": description,
                     "training": {"schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 1, "kind": "training", "debrief": None, "role": "Trainee", "start": "@Start", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 1800}},
          "entities": ents}
    return sc


def shoot_rows(shots, range_m, z0=AIM_Z0, first=7.5, per=1.5):
    """The do-rows of a string of rounds by the test aim: aim, then the trigger 1.05 s later. `shots` is a list of strings (or one flat list)."""
    strings = shots if shots and isinstance(shots[0], list) else [shots]
    t = first; n = 0; rows = []
    ax = EYE[0] + range_m
    for string in strings:
        for right, up in string:
            n += 1
            rows.append({"name": f"aim {n}", "at": round(t, 2), "control": {"station": 1, "aim": [ax, round(AIM_Y0 - right / 1000.0, 4), round(z0 + up / 1000.0, 4)]}})
            rows.append({"name": f"press {n}", "at": round(t + 1.05, 2), "control": {"station": 1, "press": "TRIGGER"}})
            t += per
        t += 2.0
    return rows, t


def host_checks(doc, shots, range_m, aim_z0, expect_rows, close_after, run_for):
    do = [
        {"name": "bound", "at": 0, "training": {"station": {"n": 1, "id": "desk-01"}}},
        {"name": "ci", "at": 1, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["R-V01"]}}},
        {"name": "viewed", "at": 5.0, "view": {"station": 1, "source": "trainee:ci/device:1"}},
        {"name": "single", "at": 6.0, "control": {"station": 1, "press": "MODE"}},
    ]
    rows, t_end = shoot_rows(shots, range_m, aim_z0)
    do += rows
    do.append({"name": "close", "at": round(t_end + close_after, 1), "training": {"closeDebrief": True}})
    return {"$doc": doc, "runFor": run_for, "live": True, "do": do, "expect": expect_rows}


def ind(i, f):
    return f"trainee(dev-trainee-1).lastAttempt.indicator({i}).{f}"


def row(name, path, op, value):
    return {"name": name, "on": "training", "path": path, "op": op, "value": value, "atEnd": True}


def band(name, i, centre, tol):
    return [row(f"{name} (lower bound)", ind(i, "value"), ">=", centre - tol), row(f"{name} (upper bound)", ind(i, "value"), "<=", centre + tol)]


def write_step(name, sc, ch):
    d = os.path.join(STEPS, name)
    os.makedirs(d, exist_ok=True)
    for fn, obj in (("scenario.json", sc), ("checks.json", ch)):
        with open(os.path.join(d, fn), "w", encoding="utf-8") as f:
            json.dump(obj, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", d)


def marksmanship_steps():
    # M-1 — the group over ALL FIFTEEN rounds (the macro reads no 'last'): the debrief shows each string's own group
    macro("marksmanship-m1",
          "What: the evaluation of M-1 Grouping 25 m (CH-3a, CE-4804): over the trainee's rounds 'Group' (Dispersion, mm, the extreme spread of ALL fifteen), 'Bias right' / 'Bias up' (MissBias, signed mm) and 'Rounds' (RoundsFired, target 15). Nothing is scored toward a verdict "
          "(the step is practice: the indicators are the result); a trigger ends the exercise 1.5 s after the fifteenth round was fired.",
          [{"id": "group", "objective": "@Group", "skill": "marksmanship.grouping", "icon": "crosshairs", "unit": "mm", "good": 50, "bad": 150, "hud": True},
           {"id": "bias-x", "objective": "@BiasX", "skill": "marksmanship.accuracy", "icon": "left-right", "unit": "mm", "good": 0, "bad": 100, "hud": False},
           {"id": "bias-y", "objective": "@BiasY", "skill": "marksmanship.accuracy", "icon": "up-down", "unit": "mm", "good": 0, "bad": 100, "hud": False},
           {"id": "rounds", "objective": "@Rounds", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "rounds", "good": 15, "bad": 0, "hud": True}],
          [("Group", "Group", "Dispersion", {"unit": "mm", "target": 50}, False), ("Bias right", "BiasX", "MissBias", {"axis": "right", "target": 25}, False), ("Bias up", "BiasY", "MissBias", {"axis": "up", "target": 25}, False)], 15)
    macro("marksmanship-m2",
          "What: the evaluation of M-2 Known distance 100 m (CH-3a, CE-4804): 'Points' (TargetScore: the zone scores of ten rounds, target 90), 'Group' (Dispersion, mm) and 'Rounds' (RoundsFired, target 10); 'Points' is scored; a trigger ends the exercise 1.5 s after the tenth round was fired.",
          [{"id": "score", "objective": "@Score", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "points", "good": 90, "bad": 0, "hud": True},
           {"id": "group", "objective": "@Group", "skill": "marksmanship.grouping", "icon": "crosshairs", "unit": "mm", "good": 300, "bad": 600, "hud": True},
           {"id": "rounds", "objective": "@Rounds", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "rounds", "good": 10, "bad": 0, "hud": True}],
          [("Points", "Score", "TargetScore", {"target": 90}, True), ("Group", "Group", "Dispersion", {"unit": "mm", "target": 300}, False)], 10)

    d1 = ("What: M-1 Grouping 25 m (marksmanship design 2.3, CH-3a / CE-4804): three strings of five rounds at a round 10-ring face 25 m in front of the trainee, no time limit (the step ends when the fifteenth round has been fired). "
          "Run by the host rows below as the dev trainee checked in with the rifle replica R-V01, through the test aim of B-1: the group over all fifteen rounds is 57 mm, the mean point 20 mm left and 10 mm up. "
          "Judge: group 57 mm (+-2), bias-x -20 mm (+-2), bias-y +10 mm (+-2), rounds 15, the attempt is MK-1's. Check: scripts/scenario-regression.sh mk-grouping-25")
    sc1 = step_scenario("mk-grouping-25", d1, "macros/evaluation/marksmanship-m1", 25.0)
    ex1 = [{"name": "fifteen rounds, each with a record", "on": "shot", "n": 15, "where": {"zone": ["!=", None]}, "after": "viewed"},
           row("the attempt is MK-1's", "lastAttempt.step", "==", "MK-1"),
           row("rounds: fifteen", ind("rounds", "value"), "==", 15)] + band("group: the extreme spread is 57 mm", "group", 57, 2) + band("bias-x: the mean point is 20 mm left", "bias-x", -20, 2) + band("bias-y: the mean point is 10 mm up", "bias-y", 10, 2)
    ch1 = host_checks("docs/designs/training/DESIGN_Marksmanship_Training.md section 2.3 M-1 - mk-grouping-25 (CH-3a, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live (the station flow needs Live); no golden.",
                      M1_SHOTS, 25.0, AIM_Z0, ex1, 3.0, 62)
    write_step("mk-grouping-25", sc1, ch1)

    d2 = ("What: M-2 Known distance 100 m (marksmanship design 2.3, CH-3a / CE-4804): ten rounds at a round 10-ring face 100 m in front of the trainee (zeroed at 100 m), through the test aim of B-1 at offsets whose rings are known: "
          "10 10 10 9 9 9 8 8 7 7 = 87 points (every offset is 10 mm or more from a ring boundary, so the bullet's edge rule changes nothing). Judge: score 87, group (extreme spread of the ten) 294 mm (+-3), rounds 10, the attempt is MK-2's. Check: scripts/scenario-regression.sh mk-kd-100")
    sc2 = step_scenario("mk-kd-100", d2, "macros/evaluation/marksmanship-m2", 100.0)
    ex2 = [{"name": "ten rounds, each with a record", "on": "shot", "n": 10, "where": {"zone": ["!=", None]}, "after": "viewed"},
           row("the attempt is MK-2's", "lastAttempt.step", "==", "MK-2"),
           row("rounds: ten", ind("rounds", "value"), "==", 10),
           row("score: the rings the ten rounds earned", ind("score", "value"), "==", 87)] + band("group: the extreme spread is 294 mm", "group", 294, 3)
    ch2 = host_checks("docs/designs/training/DESIGN_Marksmanship_Training.md section 2.3 M-2 - mk-kd-100 (CH-3a, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live (the station flow needs Live); no golden.",
                      M2_SHOTS, 100.0, 0.9975, ex2, 3.0, 40)   # MEASURED (bias-y over ten rounds aimed at the centre): at 100 m a round strikes 2.5 mm above the aim point (at 25 m 15.9 mm, hence AIM_Z0)
    write_step("mk-kd-100", sc2, ch2)

    plan = {"schemaVersion": 1, "id": "mk-test", "version": 1, "name": "Marksmanship — test course (CH-1 / CH-3a)",
            "recommend": {"policy": "weakest-skill", "rehearsalWhen": "ready", "maxSuggestions": 3, "staleDays": 21}, "guided": False,
            "parts": [{"id": "p1", "name": "Level 1", "unlock": {"always": True}, "steps": [
                {"id": sid, "scenario": None, "run": {"scenario": path, "episode": None, "host": None, "args": None}, "unlock": {"always": True}}
                for sid, path in (("MK-0", "tests/mk-measures"), ("MK-1", "training/marksmanship/mk-grouping-25"), ("MK-2", "training/marksmanship/mk-kd-100"))]}]}
    pp = os.path.join(os.path.dirname(ROOT), "..", "training", "plans", "mk-test.json")
    pp = os.path.normpath(os.path.join(os.path.dirname(os.path.dirname(ROOT)), "training", "plans", "mk-test.json"))
    with open(pp, "w", encoding="utf-8") as f:
        json.dump(plan, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", pp)


def main():
    d = os.path.join(ROOT, "mk-measures")
    os.makedirs(d, exist_ok=True)
    for name, obj in (("scenario.json", scenario()), ("checks.json", checks())):
        with open(os.path.join(d, name), "w", encoding="utf-8") as f:
            json.dump(obj, f, indent=2, ensure_ascii=False)
            f.write("\n")
    print("wrote", d)
    marksmanship_steps()


main()
