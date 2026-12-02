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



# ═══ CH-2 (CE-4803) — LANES and COURSES as macros run as EPISODES (marksmanship design §19): M-4 mk-field-fire, M-6 mk-qualification, two lanes, a course swap ═══════════════════════════
COURSES = os.path.join(os.path.dirname(os.path.dirname(ROOT)), "macros", "courses")
SCN_TRAINING = os.path.join(os.path.dirname(ROOT), "training", "marksmanship")
F4 = lambda n: f"f4c40000-0000-4000-8000-{n:012d}"      # course macro entities
F5 = lambda n: f"f4c50000-0000-4000-8000-{n:012d}"      # host scenario entities
F6 = lambda n: f"f4c60000-0000-4000-8000-{n:012d}"      # evaluation macro entities
TARGET_Z = 1.10                                          # the full silhouette: centre chest (face centre 0.85 + 0.25), the 10 zone; at 0.95 a lateral error of the test aim cost a hit at 100 m in the swap run
LIFT = {50: -0.01, 100: 0.0, 150: 0.08, 200: 0.2, 250: 0.35, 300: 0.55}   # the bullet's drop against the 100 m zero, added to the aim height (calibrated by the shot rows)
MISS_Y = 1.2                                             # a miss aims this far to the side of the silhouette (inside the 3 degree cone from 50 m on, outside the 0.5 m body)
ROW_START = 2.0                                          # seconds after a target is down before the next rises
FIRST_START = ROW_START                                  # the first silhouette rises ROW_START after the course began (every row carries the same Start)
COURSE_LAG = 0.2                                         # the course's first tick comes this long after the episode start row (calibrated)
AIM_LAG, PRESS_LAG = 0.3, 1.35                           # the trainee aims this long after the target rises and presses 1.05 s later (the steadiness of the test aim)


def xorshift_order(rows, seed, shuffle):
    """The CourseSystem's order, ported: each group's rows are permuted among ITS slots by Fisher-Yates over the xorshift32 of Seed(seed, group)."""
    M = 0xFFFFFFFF
    order = list(range(len(rows)))
    if not shuffle:
        return order
    for g in range(1, 256):
        slots = [i for i, r in enumerate(rows) if r["group"] == g]
        if len(slots) < 2:
            continue
        sg = (seed ^ ((g * 0x9E3779B9) & M)) & M
        sg ^= sg >> 16; sg = (sg * 0x7FEB352D) & M; sg ^= sg >> 15; sg = (sg * 0x846CA68B) & M; sg ^= sg >> 16
        rng = sg or 0x6D2B79F5
        for k in range(len(slots) - 1, 0, -1):
            rng ^= (rng << 13) & M; rng ^= rng >> 17; rng ^= (rng << 5) & M
            j = rng % (k + 1)
            a, b = slots[k], slots[j]
            order[a], order[b] = order[b], order[a]
    return order


# ⚠ A macro is authored heading 0 = NORTH (+y); a lane entity with the identity rotation is heading 90 (EAST), so the placement turns the macro by 90 degrees clockwise: "ahead" in the macro is +y, the silhouette faces -y (math yaw -90) and both come out along +x / facing -x in the world.
def course_macro(name, description, rows, shuffle, seed, library, kind="training", up_default=8.0):
    """The COURSE macro (episode scope): one controller (CourseDefinition + CourseProgress), one silhouette per row with its authored pop-up mechanism, and the site MemberEvaluation over the course's evaluation library."""
    ents = {F4(1): {"TkbIdentity": {"TkbType": 8803}, "EntityInfo": {"Name": "Course controller", "ForceId": "Friend"}, "RefKey": {"Value": "Controller"},
                    "CourseDefinition": {"Rows": [{"Target": F4(10 + i), "Start": r["start"], "Up": r["up"], "FallsWhenHit": True, "Group": r["group"]} for i, r in enumerate(rows)], "Shuffle": shuffle, "Seed": seed},
                    "CourseProgress": {}}}
    for i, r in enumerate(rows):
        ents[F4(10 + i)] = {"SimTransform": {"Position": [r.get("lat", 0.0), r["range"] + 0.15, 0], "Rotation": [0, 0, -0.70710678, 0.70710678]}, "Health": {"Current": 100000, "Max": 100000}, "TkbIdentity": {"TkbType": 2024},
                            "EntityInfo": {"Name": f"Target {r['range']} m {i + 1}", "ForceId": "Hostile"}, "TargetMemory": {"Entries": []},
                            "TargetMechanism": {"Kind": 1, "FallsWhenHit": 1, "Count": 0}}
    # ⭐ CH2-3: the course ENDS ITSELF - a trigger on the controller's Done closes the evaluation instance this macro made (the CloseInstance verb; §42's "end me")
    ents[F4(3)] = {"TkbIdentity": {"TkbType": 8861}, "EntityInfo": {"Name": "Course over", "ForceId": "Friend"},
                   "Behavior": {"Name": "Trigger", "Params": json.dumps({"common": {"title": "Course over"},
                                "when": {"$type": "OnEntity", "ref": F4(1), "predicate": {"$type": "PropertyMatch", "componentType": "CourseProgress", "propertyPath": "Done", "operator": "Equals", "predicate": {"$type": "Numeric", "minValue": 0.5, "maxValue": 1.5}}},
                                "delay": 1.0, "do": [{"act": "CloseInstance", "args": {}}]}), "Origin": "Superior"}}
    ents[F4(2)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Members", "ForceId": "Friend"}, "RefKey": {"Value": "Members"},
                   "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Site members", "parent": "^parent"}, "library": library, "members": "site", "at": "self"}, "Origin": "Superior"}}
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro", "description": description, "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "training": {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 1, "kind": kind}},
         "entities": ents}
    out = os.path.join(COURSES, name)
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "scenario.json"), "w", encoding="utf-8") as f:
        json.dump(d, f, indent=2, ensure_ascii=False); f.write("\n")


def eval_macro(name, description, hits_target, rounds_target, pass_score, hits_scored):
    """The per-trainee evaluation of a course: Hits (records-based), Rounds, Reaction; the root's pass score decides GO."""
    root = F6(1)
    c = lambda title, scored: {"common": {"title": title, "subject": "^subject", "parent": root, "scored": scored}}
    mk = lambda n, title, key, beh, params: (F6(n), {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": title, "ForceId": "Friend"}, "RefKey": {"Value": key}, "Behavior": {"Name": beh, "Params": json.dumps(params), "Origin": "Superior"}})
    ents = dict([
        (root, {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Course", "ForceId": "Friend"}, "RefKey": {"Value": "Course"},
                "Behavior": {"Name": "WeightedMean", "Params": json.dumps({"common": {"title": "Course", "subject": "^subject", "parent": "^parent"}, "passScore": pass_score}), "Origin": "Superior"}}),
        mk(2, "Hits", "Hits", "Hits", {**c("Hits", hits_scored), "target": hits_target}),
        mk(3, "Rounds", "Rounds", "RoundsFired", {**c("Rounds", False), "target": rounds_target}),
        mk(4, "Reaction", "Reaction", "ReactionTime", {**c("Reaction", False), "target": 2}),
    ])
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro", "description": description, "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "Training": {"schemaVersion": 1, "root": "@Course", "indicators": [
                        {"id": "hits", "objective": "@Hits", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "hits", "good": hits_target, "bad": 0, "hud": True},
                        {"id": "rounds", "objective": "@Rounds", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "rounds", "good": rounds_target, "bad": 0, "hud": True},
                        {"id": "reaction", "objective": "@Reaction", "skill": "marksmanship.speed", "icon": "stopwatch", "unit": "s", "good": 2, "bad": 5, "hud": True}]}},
         "entities": ents}
    out = os.path.join(MACROS, name, "Default")
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "scenario.json"), "w", encoding="utf-8") as f:
        json.dump(d, f, indent=2, ensure_ascii=False); f.write("\n")


def flight(range_m):
    return range_m / 850.0 + 0.1


def lane_timeline(rows, order, pattern, t_begin, extra_gap_shot=False):
    """The lane's story: for each exposure in course order the rise, the trainee's aim and press, and the fall (a hit falls at once, a miss when its hold runs out). pattern[i] is True for a HIT on the i-th exposure."""
    t = t_begin + FIRST_START
    out = []
    for k, ri in enumerate(order[:len(pattern)]):
        r = rows[ri]
        rise = t
        aim_t, press_t = rise + AIM_LAG, rise + PRESS_LAG
        fall = press_t + flight(r["range"]) if pattern[k] else rise + r["up"]
        out.append({"slot": k, "row": ri, "range": r["range"], "lat": r.get("lat", 0.0), "rise": rise, "aim": aim_t, "press": press_t, "fall": fall, "hit": pattern[k], "up": r["up"]})
        t = fall + ROW_START
    return out, t


def lane_rows(station, origin, tl, name_prefix):
    """The scripted trainee's do-rows for one lane (station n, the lane's eye at <origin>)."""
    rows = []
    for e in tl:
        x = origin[0] + e["range"]
        z = round(TARGET_Z + LIFT[e["range"]], 4)
        y = round(origin[1] - e["lat"], 4) if e["hit"] else round(origin[1] - e["lat"] - MISS_Y, 4)   # right is -y; a miss aims a body-width and more to the right of the silhouette
        rows.append({"name": f"{name_prefix}aim {e['slot'] + 1}", "at": round(e["aim"], 2), "control": {"station": station, "aim": [x, y, z]}})
        rows.append({"name": f"{name_prefix}press {e['slot'] + 1}", "at": round(e["press"], 2), "control": {"station": station, "press": "TRIGGER"}})
    return rows


def host_entities(lanes):
    """The host scenario: one Role, per lane a Start (its man's spawn point, belonging to the lane's SITE), the Lane entity (the course's anchor), the trainee evaluation of the scenario path (unused) and the time end."""
    ents = {F5(1): {"TkbIdentity": {"TkbType": 8815}, "EntityInfo": {"Name": "Role Trainee", "ForceId": "Friend"}, "DeployRole": {"Side": "Friend", "PersonTkbType": 2017, "Name": "Trainee", "MaxCount": 4}},
            F5(3): {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Trainee evaluation", "ForceId": "Friend"}, "RefKey": {"Value": "TraineeEvaluation"},
                    "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Trainee evaluation"}, "library": "macros/test/tr-flow-eval", "members": "trainees", "at": "self"}, "Origin": "Superior"}},
            F5(4): {"TkbIdentity": {"TkbType": 8861}, "EntityInfo": {"Name": "The end", "ForceId": "Friend"},
                    "Behavior": {"Name": "Trigger", "Params": {"common": {"title": "The end"}, "when": {"$type": "ScenarioTime", "fromSeconds": 900}, "do": [{"act": "EndExercise", "args": {"reason": "time"}}]}, "Origin": "Superior"}}}
    for i, (lane, start, origin) in enumerate(lanes):
        ents[F5(10 + 2 * i)] = {"TkbIdentity": {"TkbType": 8814}, "EntityInfo": {"Name": start, "ForceId": "Friend"}, "RefKey": {"Value": start},
                                "SimTransform": {"Position": [origin[0], origin[1], 0], "Rotation": [0, 0, 0, 1]}, "SpawnArea": {"Side": "Friend", "FacingDeg": 0, "Mode": "Point", "Site": f"@{lane}"}}
        ents[F5(11 + 2 * i)] = {"TkbIdentity": {"TkbType": 8803}, "EntityInfo": {"Name": lane, "ForceId": "Friend"}, "RefKey": {"Value": lane},
                                "SimTransform": {"Position": [origin[0], origin[1], 0], "Rotation": [0, 0, 0, 1]}}
    return ents


def host_scenario(description, lanes):
    return {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
            "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "basic-desert", "description": description,
                       "training": {"schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 1, "kind": "training", "debrief": None, "role": "Trainee", "start": f"@{lanes[0][1]}", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 1800}},
            "entities": host_entities(lanes)}


def write_host(name, sc, ch):
    ch["later"] = ["*Course controller"] + [f"*Target {r} m" for r in (50, 100, 150, 200, 250, 300)]   # the course's units are inserted by the episode start, during the run
    d = os.path.join(SCN_TRAINING, name)
    os.makedirs(d, exist_ok=True)
    for fn, obj in (("scenario.json", sc), ("checks.json", ch)):
        with open(os.path.join(d, fn), "w", encoding="utf-8") as f:
            json.dump(obj, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", d)


def station_rows(trainees):
    """history + station + check-in + view + single-fire rows for each (station n, desk, key, militaryId, replica)."""
    do = []
    for n, desk, key, mil, rep in trainees:
        do.append({"name": f"history {n}", "at": 0.2, "training": {"history": {"trainee": key, "plan": {"id": f"mk-courses-run-{n}", "from": "mk-courses"}}}})
    for n, desk, key, mil, rep in trainees:
        do.append({"name": f"bound {n}", "at": 0.5, "training": {"station": {"n": n, "id": desk}}})
    for n, desk, key, mil, rep in trainees:
        do.append({"name": "ci" if n == 1 else f"ci {n}", "at": 1 + 0.5 * (n - 1), "training": {"checkIn": {"station": desk, "trainee": {"militaryId": mil}, "replicas": [rep]}}})
    for n, desk, key, mil, rep in trainees:
        v_at = 5.0 if n == 1 else 10.0   # a later check-in's man (and his rifle replica) stands a few seconds later
        do.append({"name": "viewed" if n == 1 else f"viewed {n}", "at": v_at, "view": {"station": n, "source": "trainee:ci/device:1" if n == 1 else f"trainee:ci {n}/device:1"}})
        do.append({"name": "single" if n == 1 else f"single {n}", "at": v_at + 1.0, "control": {"station": n, "press": "MODE"}})
    return do


def lane_indicator(key, i, f):
    return f"trainee({key}).lastAttempt.indicator({i}).{f}"


def courses_main():
    T_BEGIN = 8.0
    O1, O2 = (EYE[0], 40.0), (EYE[0], 70.0)   # the lanes run along y = 40 and y = 70: basic-desert's Compound Wall stands at x 380-440, y 100-160 and Rock 1 at y 145-175, so a 300 m lane at y = 100 would end inside the wall (the placement solver refuses it)
    # ── M-4: six full silhouettes at 50..300 m, 8 s up, in the order the seed gives ─────────────────────────────────────────────────────────────────────────
    ranges = [50, 100, 150, 200, 250, 300]
    rows4 = [{"range": r, "start": FIRST_START if i == 0 else ROW_START, "up": 8.0, "group": 1} for i, r in enumerate(ranges)]
    # Start is the time AFTER the previous target is down (the first: after the course began); the shuffle permutes the rows, so every row carries the same Start
    rows4 = [{**r, "start": ROW_START} for r in rows4]
    SEED4 = 7
    course_macro("mk-field-fire",
                 "What: M-4 Field fire (CH-2, CE-4803; marksmanship design section 19): ONE controller (CourseDefinition, seed 7, shuffled) and six full silhouettes (TKB 2024) at 50, 100, 150, 200, 250 and 300 m ahead of the lane, each rising once for 8 s "
                 "in the order the seed gives, the next 2 s after the previous is down (hit or time up). A site MemberEvaluation inserts the trainee's evaluation (macros/evaluation/marksmanship-m4: hits, rounds, reaction). "
                 "Judge: every target rises exactly once (Exposure 1), the controller reports Done after the sixth, the trainee's rounds and hits are those of the test aim. The per-range hit ratio stays with the debrief.",
                 [{**r, "start": ROW_START} for r in rows4], True, SEED4, "macros/evaluation/marksmanship-m4", kind="training")
    eval_macro("marksmanship-m4", "What: the evaluation of M-4 Field fire (CH-2): Hits (the records on a face), Rounds fired (target 6) and the mean Reaction; scored on the hits (target 6), practice (no verdict is the point: the indicators are).", 6, 6, 0.01, True)

    order4 = xorshift_order(rows4, SEED4, True)
    lane1 = ("Lane1", "Start", O1)
    pattern = [True, True, False, True, False, True]
    tl, t_end = lane_timeline(rows4, order4, pattern, T_BEGIN + COURSE_LAG)
    stop_at = round(t_end + 1.0, 1)
    do = station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")])
    do.append({"name": "c1 begin", "at": T_BEGIN, "episode": {"start": {"name": "c1", "course": "courses/mk-field-fire", "at": "@Lane1"}}})
    do += lane_rows(1, O1, tl, "")
    ex = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
          {"name": "four rounds struck a face (a zone on the record; the two misses have none)", "on": "shot", "n": 4, "where": {"zone": ["!=", None]}, "after": "viewed"},
          {"name": "the controller reports Done", "on": "field", "who": "*Course controller", "path": "CourseProgress.Done", "op": "==", "value": 1}]
    for r in ranges:
        ex.append({"name": f"the {r} m silhouette rose once and is down again", "on": "field", "who": f"*Target {r} m", "path": "TargetMechanism.Exposure", "op": "==", "value": 1, "also": [{"path": "TargetMechanism.Up", "op": "==", "value": 0}]})
        ex.append({"name": f"the {r} m silhouette never rose twice", "never": {"on": "field", "who": f"*Target {r} m", "path": "TargetMechanism.Exposure", "op": ">", "value": 1}})
    ex += [{"name": "the course ended itself: its episode reads Ended", "on": "training", "path": "episode(c1).phase", "op": "==", "value": "Ended"},
           {"name": "the course made one attempt", "on": "training", "path": "trainee(dev-trainee-1).attempts", "op": "==", "value": 1, "after": "c1 begin", "atEnd": True},
           {"name": "rounds: six", "on": "training", "path": lane_indicator("dev-trainee-1", "rounds", "value"), "op": "==", "value": 6, "atEnd": True},
           {"name": "hits: four of six", "on": "training", "path": lane_indicator("dev-trainee-1", "hits", "value"), "op": "==", "value": 4, "atEnd": True},
           {"name": "reaction: about 1.35 s (lower bound)", "on": "training", "path": lane_indicator("dev-trainee-1", "reaction", "value"), "op": ">=", "value": 1.2, "atEnd": True},
           {"name": "reaction: about 1.35 s (upper bound)", "on": "training", "path": lane_indicator("dev-trainee-1", "reaction", "value"), "op": "<=", "value": 1.5, "atEnd": True}]
    ch = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 19 - mk-field-fire (CH-2, CE-4803). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
          "runFor": round(stop_at + 8, 1), "live": True, "do": do, "expect": ex}
    d = ("What: M-4 Field fire as an EPISODE (CH-2, CE-4803; marksmanship design section 19): the dev trainee is checked in at desk-01 with the rifle replica R-V01 on '@Start' (the site '@Lane1'); at 8 s the course courses/mk-field-fire starts at the lane: six full silhouettes at 50 to 300 m "
         "rise once each for 8 s in the order of seed 7, the next 2 s after the previous is down; the scripted trainee (the test aim of B-1) hits four and misses two; after the sixth the course ENDS ITSELF (a trigger on the controller's Done closes its evaluation, CloseInstance). "
         "Judge: every silhouette rose exactly once and is down, the controller is Done, one attempt with rounds 6, hits 4, reaction about 1.35 s. Check: scripts/scenario-regression.sh mk-field-fire")
    write_host("mk-field-fire", host_scenario(d, [lane1]), ch)
    plan = {"schemaVersion": 1, "id": "mk-courses", "version": 1, "name": "Marksmanship - courses (CH-2)",
            "recommend": {"policy": "in-order", "rehearsalWhen": "ready", "maxSuggestions": 3, "staleDays": 21}, "guided": False,
            "parts": [{"id": "p1", "name": "Level 1", "unlock": {"always": True}, "steps": [
                {"id": sid, "scenario": None, "run": {"scenario": None, "episode": course, "host": host, "args": None}, "unlock": {"always": True}}
                for sid, course, host in (("M-4", "courses/mk-field-fire", "training/marksmanship/mk-field-fire"), ("M-6", "courses/mk-qualification", "training/marksmanship/mk-qualification"))]}]}
    pp = os.path.join(os.path.dirname(os.path.dirname(ROOT)), "training", "plans", "mk-courses.json")
    with open(pp, "w", encoding="utf-8") as f:
        json.dump(plan, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", pp)

    # ── M-6: the qualification — eight exposures 50..300 m in a fixed order, 6 s up each, one round each, GO at 6 hits ──────────────────────────────────────────────────────────
    rq = [50, 100, 150, 200, 250, 300, 100, 200]
    # a range that appears twice stands 3 m to the right the second time: two silhouettes on ONE spot would be pushed apart by the placement solver (it spaces what it places)
    rowsq = [{"range": r, "start": ROW_START, "up": 6.0, "group": 0, "lat": 3.0 if i >= 6 else 0.0} for i, r in enumerate(rq)]
    course_macro("mk-qualification",
                 "What: M-6 Qualification (CH-2, CE-4803; marksmanship design section 19): ONE controller (CourseDefinition, authored order, no shuffle) and eight full silhouettes at 50, 100, 150, 200, 250, 300, 100 and 200 m, each rising once for 6 s, the next 2 s after the previous is down; "
                 "one round each. A site MemberEvaluation inserts the trainee's evaluation (macros/evaluation/marksmanship-m6): Hits against 8, the root passes at 0.75 - GO at SIX hits - Rounds and Reaction beside it. Judge: GO with six or more hits, NO-GO with fewer.",
                 rowsq, False, 0, "macros/evaluation/marksmanship-m6", kind="training")
    eval_macro("marksmanship-m6", "What: the evaluation of M-6 Qualification (CH-2): Hits (target 8, scored), Rounds fired (target 8) and the mean Reaction; the root passes at 0.75, i.e. six hits of eight is GO.", 8, 8, 0.75, True)
    orderq = list(range(len(rowsq)))
    patA = [True] * 7 + [False]                        # seven hits, the last exposure missed (it stays up: another lane's round may land on it)
    tlq, t_endq = lane_timeline(rowsq, orderq, patA, T_BEGIN + COURSE_LAG)
    stop_q = round(t_endq + 1.0, 1)
    do = station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")])
    do.append({"name": "c1 begin", "at": T_BEGIN, "episode": {"start": {"name": "c1", "course": "courses/mk-qualification", "at": "@Lane1"}}})
    do += lane_rows(1, O1, tlq, "")
    ex = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
          {"name": "seven rounds struck a face (a zone on the record; the miss has none)", "on": "shot", "n": 7, "where": {"zone": ["!=", None]}, "after": "viewed"},
          {"name": "the controller reports Done", "on": "field", "who": "*Course controller", "path": "CourseProgress.Done", "op": "==", "value": 1},
          {"name": "the course ended itself: its episode reads Ended", "on": "training", "path": "episode(c1).phase", "op": "==", "value": "Ended"},
          {"name": "the course made one attempt", "on": "training", "path": "trainee(dev-trainee-1).attempts", "op": "==", "value": 1, "after": "c1 begin", "atEnd": True},
          {"name": "the attempt is GO", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "op": "==", "value": "go", "atEnd": True},
          {"name": "rounds: eight", "on": "training", "path": lane_indicator("dev-trainee-1", "rounds", "value"), "op": "==", "value": 8, "atEnd": True},
          {"name": "hits: seven of eight", "on": "training", "path": lane_indicator("dev-trainee-1", "hits", "value"), "op": "==", "value": 7, "atEnd": True}]
    chq = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 19 - mk-qualification (CH-2, CE-4803). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
           "runFor": round(stop_q + 8, 1), "live": True, "do": do, "expect": ex}
    dq = ("What: M-6 Qualification as an EPISODE (CH-2, CE-4803; marksmanship design section 19), rehearsed on one lane: the dev trainee is checked in at desk-01 with the rifle replica R-V01 on '@Start' (the site '@Lane1'); at 8 s the course courses/mk-qualification starts: eight full silhouettes at "
          "50 to 300 m rise once each for 6 s, the next 2 s after the previous is down; the scripted trainee (the test aim of B-1) fires one round at each and hits seven. After the eighth the course ENDS ITSELF (CloseInstance on Done). "
          "Judge: eight rounds, seven hits, the controller Done, one attempt whose verdict is GO (the root passes at six hits of eight). Check: scripts/scenario-regression.sh mk-qualification")
    write_host("mk-qualification", host_scenario(dq, [lane1]), chq)

    # ── two lanes: the same course at two sites, two episodes, two trainees ─────────────────────────────────────────────────────────────────────────────────────────────────────
    TB = 14.0   # the second trainee's man is standing by 12 s
    patB = [True, False, True, False, True, True, False, True]     # five hits: NO-GO
    tl1, e1 = lane_timeline(rowsq, orderq, patA, TB + COURSE_LAG)
    T2 = TB + 0.5
    tl2, e2 = lane_timeline(rowsq, orderq, patB, T2 + COURSE_LAG)
    last = tl1[-1]                                                   # A's last exposure: missed, so it stays up for its whole hold
    gap = None
    for k, e in enumerate(tl2):
        aim_t = e["fall"] + 0.05
        press_t = aim_t + 1.05
        dist = ((rowsq[last["row"]]["range"]) ** 2 + 30.0 ** 2) ** 0.5   # (the 3 m lateral is lost in the 30 m)
        if aim_t >= last["rise"] + PRESS_LAG + 0.6 and press_t + flight(dist) <= last["rise"] + last["up"] - 0.3 and (k + 1 >= len(tl2) or press_t + 0.2 <= tl2[k + 1]["aim"]):
            gap = (aim_t, press_t); break
    assert gap, "no gap in B's story lands inside A's last exposure"
    z_ex = round(TARGET_Z + LIFT[rowsq[last["row"]]["range"]], 4)
    extra = [{"name": "B aims at A's face", "at": round(gap[0], 2), "control": {"station": 2, "aim": [O1[0] + rowsq[last["row"]]["range"], round(O1[1] - rowsq[last["row"]]["lat"], 4), z_ex]}},
             {"name": "B fires at A's face", "at": round(gap[1], 2), "control": {"station": 2, "press": "TRIGGER"}}]
    stop2 = round(max(e1, e2) + 1.0, 1)
    do = station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01"), (2, "desk-02", "dev-trainee-2", "DEV-002", "R-V03")])
    do.append({"name": "c1 begin", "at": TB, "episode": {"start": {"name": "c1", "course": "courses/mk-qualification", "at": "@Lane1"}}})
    do.append({"name": "c2 begin", "at": T2, "episode": {"start": {"name": "c2", "course": "courses/mk-qualification", "at": "@Lane2"}}})
    do += lane_rows(1, O1, tl1, "A ") + lane_rows(2, O2, tl2, "B ") + extra
    do.sort(key=lambda r: r.get("at", 0))
    A, B = "dev-trainee-1", "dev-trainee-2"
    ex = [{"name": "both check-ins are accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
          {"name": "c1 ended itself: its episode reads Ended", "on": "training", "path": "episode(c1).phase", "op": "==", "value": "Ended"},
          {"name": "c2 ended itself: its episode reads Ended", "on": "training", "path": "episode(c2).phase", "op": "==", "value": "Ended"},
          {"name": "A: the course made his attempt", "on": "training", "path": f"trainee({A}).attempts", "op": "==", "value": 1, "after": "c2 begin", "atEnd": True},
          {"name": "B: the course made his attempt", "on": "training", "path": f"trainee({B}).attempts", "op": "==", "value": 1, "after": "c2 begin", "atEnd": True},
          {"name": "A: eight rounds - only his own", "on": "training", "path": lane_indicator(A, "rounds", "value"), "op": "==", "value": 8, "atEnd": True},
          {"name": "A: seven hits", "on": "training", "path": lane_indicator(A, "hits", "value"), "op": "==", "value": 7, "atEnd": True},
          {"name": "A: GO", "on": "training", "path": f"trainee({A}).lastAttempt.outcome", "op": "==", "value": "go", "atEnd": True},
          {"name": "B: eight rounds - the round at A's face scored nothing", "on": "training", "path": lane_indicator(B, "rounds", "value"), "op": "==", "value": 8, "atEnd": True},
          {"name": "B: five hits", "on": "training", "path": lane_indicator(B, "hits", "value"), "op": "==", "value": 5, "atEnd": True},
          {"name": "B: NO-GO", "on": "training", "path": f"trainee({B}).lastAttempt.outcome", "op": "==", "value": "noGo", "atEnd": True}]
    ch2 = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 19 - mk-two-lanes (CH-2, CE-4803). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
           "runFor": round(stop2 + 9, 1), "live": True, "do": do, "expect": ex}
    d2 = ("What: TWO LANES (CH-2, CE-4803; marksmanship design section 19 CH2-4): the same course (courses/mk-qualification) runs as two episodes on two sites - c1 at '@Lane1' for DEV-001 (desk-01, R-V01), c2 at '@Lane2' for DEV-002 (desk-02, R-V02), 30 m apart. "
          "A hits seven of eight (GO); B hits five of eight (NO-GO); each course ends itself (CloseInstance on Done). While A's last silhouette is still up, B fires one extra round at it from his own lane. "
          "Judge: each attempt counts ONLY its own rounds (A 8, B 8 - the round at A's face scores nothing in either episode), the hits differ (7 and 5), A is GO and B is NO-GO. Check: scripts/scenario-regression.sh mk-two-lanes")
    write_host("mk-two-lanes", host_scenario(d2, [("Lane1", "Start", O1), ("Lane2", "Start2", O2)]), ch2)

    # ── a course swap: one lane, course 1 stopped half-way, course 2 started ─────────────────────────────────────────────────────────────────────────────────────────────────
    pat_swap1 = [True, True, False]
    tls1, _ = lane_timeline(rows4, order4, pat_swap1, T_BEGIN + COURSE_LAG)
    stop1 = round(tls1[-1]["fall"] + 1.0, 1)                         # the third silhouette is down; the fourth would rise 2 s after
    T2s = round(stop1 + 9.0, 1)
    tls2, e2s = lane_timeline(rowsq, orderq, patA, T2s + COURSE_LAG)
    stop2s = round(e2s + 1.0, 1)
    do = station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")])
    do.append({"name": "c1 begin", "at": T_BEGIN, "episode": {"start": {"name": "c1", "course": "courses/mk-field-fire", "at": "@Lane1"}}})
    do += lane_rows(1, O1, tls1, "1 ")
    do.append({"name": "c1 halt", "at": stop1, "episode": {"stop": {"name": "c1"}}})
    do.append({"name": "c2 begin", "at": T2s, "episode": {"start": {"name": "c2", "course": "courses/mk-qualification", "at": "@Lane1"}}})
    do += lane_rows(1, O1, tls2, "2 ")
    do.sort(key=lambda r: r.get("at", 0))
    k = "dev-trainee-1"
    ex = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
          {"name": "course 1 made ONE attempt before course 2 began", "on": "training", "path": f"trainee({k}).attempts", "op": "==", "value": 1, "after": "c1 halt", "before": "c2 begin"},
          {"name": "course 1: three rounds - only its own", "on": "training", "path": lane_indicator(k, "rounds", "value"), "op": "==", "value": 3, "after": "c1 halt", "before": "c2 begin"},
          {"name": "course 1: two hits", "on": "training", "path": lane_indicator(k, "hits", "value"), "op": "==", "value": 2, "after": "c1 halt", "before": "c2 begin"},
          {"name": "course 2 ended itself: its episode reads Ended", "on": "training", "path": "episode(c2).phase", "op": "==", "value": "Ended"},
          {"name": "course 2 made the second attempt", "on": "training", "path": f"trainee({k}).attempts", "op": "==", "value": 2, "after": "c2 begin", "atEnd": True},
          {"name": "course 2: eight rounds - not eleven", "on": "training", "path": lane_indicator(k, "rounds", "value"), "op": "==", "value": 8, "atEnd": True},
          {"name": "course 2: seven hits - not nine", "on": "training", "path": lane_indicator(k, "hits", "value"), "op": "==", "value": 7, "atEnd": True},
          {"name": "course 2: GO", "on": "training", "path": f"trainee({k}).lastAttempt.outcome", "op": "==", "value": "go", "atEnd": True}]
    chs = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 19 - mk-course-swap (CH-2, CE-4803). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
           "runFor": round(stop2s + 9, 1), "live": True, "do": do, "expect": ex}
    ds = ("What: a COURSE SWAP (CH-2, CE-4803; marksmanship design section 19 CH2-4; data-and-rules section 42): one trainee on one lane. Course 1 (courses/mk-field-fire) starts at 8 s, he fires three rounds (two hits) and it is stopped (the two-step stop: closing, then ended, its targets removed); "
          "9 s later course 2 (courses/mk-qualification) starts on the SAME lane and he fires eight rounds (seven hits) and course 2 ends itself (CloseInstance on Done). Judge: course 1's attempt counts three rounds and two hits, course 2's eight and seven - neither carries the other's shots; two attempts, the second GO. Check: scripts/scenario-regression.sh mk-course-swap")
    write_host("mk-course-swap", host_scenario(ds, [lane1]), chs)
    return rows4, SEED4, T_BEGIN


def main():
    d = os.path.join(ROOT, "mk-measures")
    os.makedirs(d, exist_ok=True)
    for name, obj in (("scenario.json", scenario()), ("checks.json", checks())):
        with open(os.path.join(d, name), "w", encoding="utf-8") as f:
            json.dump(obj, f, indent=2, ensure_ascii=False)
            f.write("\n")
    print("wrote", d)
    marksmanship_steps()
    courses_main()


main()
