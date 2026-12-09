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


def macro(name, description, indicators, measures, rounds, rounds_title="Rounds", pass_score=None, extra_params=()):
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
    add(1, "Course", "Course", "WeightedMean", {"common": {"title": "Course", "subject": "^subject", "parent": "^parent"}, **({"passScore": pass_score} if pass_score else {})})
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
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}] + [{"Name": n_, "TypeId": "EntityLink"} for n_ in extra_params],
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


# ⭐ CE-3526 / CE-5050 (user 2026-12-04: "Anchor on attempt start … not fixed times") — CE-3534: the generator emits the anchors itself, so a
#   regeneration is byte-for-byte what is committed. Every row from the view on runs from an ANCHOR: 'onsite' (the station flow has the trainee
#   live) and, after the episode starts, 'attempt' (the course's episode entities exist). The offsets are the editor's measured ones, so every
#   row lands on the same frame there; a slower CGF + SimHost split shifts them all together.
ONSITE_OFF, ATTEMPT_OFF, ANCHORED_FROM = 1.25, 8.25, 5.0
ANCHOR_ONSITE = {"on": "training", "path": "flow(1).state", "op": "in", "value": ["running", "onSite"]}
ANCHOR_ATTEMPT = {"on": "training", "path": "episode(c1).entities", "op": ">", "value": 0}
ANCHOR_NOTE = (" ⭐ CE-3526 / CE-5050 (user 2026-12-04: \"Anchor on attempt start … not fixed times\"): every row after the check-in runs from an ANCHOR — "
               "'onsite' (the station flow has the trainee live) and, after the episode starts, 'attempt' (the course's episode entities exist) — so the same "
               "rows hold on the editor and on a slower CGF + SimHost split. Offsets measured in the editor (onsite 1.25 s, attempt 8.25 s): every row lands on the same frame there.")


def at_from(anchor, t):
    """An anchored time: '<anchor>+<offset>' with the offset as the committed files print it (2 decimals, no trailing zeros)."""
    return f"{anchor}+{round(t, 2):g}"


def anchored(ch, episode=True, lanes=None):
    """Rewrite a checks file's do-rows onto the anchors (see ANCHOR_NOTE); a row already anchored (a string) is kept. Returns ch.
    ⭐ CE-3534 — <lanes> maps a row-name PREFIX to its course's episode (two lanes, a swap): such a row runs from ITS episode's anchor ('attempt' for
    c1, 'attempt c2' for c2, at the begin + 0.25 s, c1's measured offset); any other row after a begin (a halt, the next begin) from the latest begun episode."""
    begins, last = {}, None
    def anchor(ep): return "attempt" if ep == "c1" else f"attempt {ep}"
    for r in ch["do"]:
        t, name = r.get("at"), r.get("name", "")
        if isinstance(t, (int, float)) and t >= ANCHORED_FROM:
            ep = next((e for p, e in (lanes or {}).items() if name.startswith(p)), None)
            ep = ep if ep in begins else last
            r["at"] = at_from(anchor(ep), t - begins[ep] - (ATTEMPT_OFF - 8.0)) if ep else at_from("onsite", t - ONSITE_OFF)
        if name.endswith(" begin") and name.split(" ")[0].startswith("c") and isinstance(t, (int, float)):
            last = name.split(" ")[0]; begins[last] = t
    ch["$doc"] += ANCHOR_NOTE
    ch["anchors"] = {"onsite": ANCHOR_ONSITE}
    for ep in (begins if episode else ()):
        ch["anchors"][anchor(ep)] = {**ANCHOR_ATTEMPT, "path": f"episode({ep}).entities"}
    return ch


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
    write_step("mk-grouping-25", sc1, anchored(ch1, episode=False))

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

    plan = {"schemaVersion": 1, "id": "mk-test", "version": 1, "name": "Marksmanship — test course (CH-1 / CH-3a / CH-3b)",
            "recommend": {"policy": "weakest-skill", "rehearsalWhen": "ready", "maxSuggestions": 3, "staleDays": 21}, "guided": False,
            "parts": [{"id": "p1", "name": "Level 1", "unlock": {"always": True}, "steps": [
                {"id": sid, "scenario": None, "run": {"scenario": path, "episode": None, "host": None, "args": None}, "unlock": {"always": True}}
                for sid, path in (("MK-0", "tests/mk-measures"), ("MK-1", "training/marksmanship/mk-grouping-25"), ("MK-2", "training/marksmanship/mk-kd-100"), ("MK-3", "rehearsal/marksmanship/mk-basic-check-nogo"))]}]}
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
def course_macro(name, description, rows, shuffle, seed, library, kind="training", up_default=8.0, level=1):
    """The COURSE macro (episode scope): one controller (CourseDefinition + CourseProgress), one silhouette per row with its authored pop-up mechanism, and the site MemberEvaluation over the course's evaluation library."""
    ents = {F4(1): {"TkbIdentity": {"TkbType": 8870}, "EntityInfo": {"Name": "Course controller", "ForceId": "Friend"}, "RefKey": {"Value": "Controller"},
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
                    "training": {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "marksmanship", "level": level, "kind": kind}},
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


def host_scenario(description, lanes, kind="training", level=1):
    return {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
            "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "basic-desert", "description": description,
                       "training": {"schemaVersion": 1, "version": 1, "area": "marksmanship", "level": level, "kind": kind, "debrief": None, "role": "Trainee", "start": f"@{lanes[0][1]}", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 1800}},
            "entities": host_entities(lanes)}


def write_host(name, sc, ch, base=None, later=None):
    ch["later"] = later or (["*Course controller"] + [f"*Target {r} m" for r in (50, 100, 150, 200, 250, 300)])   # the course's units are inserted by the episode start, during the run
    if "anchors" in ch: ch["anchors"] = ch.pop("anchors")   # the anchors close the file (CE-3534: as committed)
    d = os.path.join(base or SCN_TRAINING, name)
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


# ⭐ CE-3533 — mk-field-fire's aim / press after its own target rises, and why its reaction band is what it is (measured 2026-12-04)
FF_AIM, FF_PRESS = 0.25, 1.05
FF_NOTE = (" CE-3533 (user 2026-12-04, approved): each aim / press is anchored on ITS OWN target rising (aim +0.25 s, press +1.05 s after the rise) — a reaction "
           "course measures from what the trainee SEES, and on a CGF + SimHost split the course starts 0.6-1 s after the attempt anchor. The REACTION is that delay "
           "plus the host's input latency, measured 2026-12-04: the editor adds 0.15-0.2 s (the anchor's 0.25 s sampling), the split 0.56-0.64 s (the brain sees "
           "the rise only after the muscle's 250 sample arrives, and its fire travels back) - no 0.3 s band fits both, so the rows bound the reaction from the "
           "scripted delay (1.1 s) to the delay plus 0.75 s (1.8 s). A 0.05 s sampleEvery was tried and broke the editor run (event readers expired).")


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
           {"name": f"reaction: at least the scripted {FF_PRESS:g} s after the rise (lower bound)", "on": "training", "path": lane_indicator("dev-trainee-1", "reaction", "value"), "op": ">=", "value": 1.1, "atEnd": True},
           {"name": f"reaction: the scripted {FF_PRESS:g} s plus the host input latency, under 0.75 s (upper bound)", "on": "training", "path": lane_indicator("dev-trainee-1", "reaction", "value"), "op": "<=", "value": 1.8, "atEnd": True}]
    ch = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 19 - mk-field-fire (CH-2, CE-4803). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
          "runFor": round(stop_at + 8, 1), "live": True, "do": do, "expect": ex}
    d = ("What: M-4 Field fire as an EPISODE (CH-2, CE-4803; marksmanship design section 19): the dev trainee is checked in at desk-01 with the rifle replica R-V01 on '@Start' (the site '@Lane1'); at 8 s the course courses/mk-field-fire starts at the lane: six full silhouettes at 50 to 300 m "
         "rise once each for 8 s in the order of seed 7, the next 2 s after the previous is down; the scripted trainee (the test aim of B-1) hits four and misses two; after the sixth the course ENDS ITSELF (a trigger on the controller's Done closes its evaluation, CloseInstance). "
         "Judge: every silhouette rose exactly once and is down, the controller is Done, one attempt with rounds 6, hits 4, reaction between the scripted 1.05 s after each rise and 1.8 s "
         "(the host adds its input latency: about 0.2 s in the editor, about 0.6 s on a CGF + SimHost split). Check: scripts/scenario-regression.sh mk-field-fire")
    # ⭐ CE-3533 (user 2026-12-04, approved) — each aim / press runs from ITS OWN target rising, not from the attempt (CE-3534: emitted here)
    anchored(ch)
    slot_range = {e["slot"] + 1: e["range"] for e in tl}
    for r in ch["do"]:
        kind, _, n = r["name"].partition(" ")
        if kind in ("aim", "press") and n.isdigit():
            r["at"] = at_from(f"up {slot_range[int(n)]}", FF_AIM if kind == "aim" else FF_PRESS)
    ch["anchors"].update({f"up {rg}": {"on": "field", "who": f"*Target {rg} m", "path": "TargetMechanism.Up", "op": "==", "value": 1} for rg in ranges})
    ch["$doc"] += FF_NOTE
    write_host("mk-field-fire", host_scenario(d, [lane1]), ch)
    plan = {"schemaVersion": 1, "id": "mk-courses", "version": 1, "name": "Marksmanship - courses (CH-2)",
            "recommend": {"policy": "in-order", "rehearsalWhen": "ready", "maxSuggestions": 3, "staleDays": 21}, "guided": False,
            "parts": [{"id": "p1", "name": "Level 1", "unlock": {"always": True}, "steps": [
                {"id": sid, "scenario": None, "run": {"scenario": None, "episode": course, "host": host, "args": None}, "unlock": {"always": True}}
                for sid, course, host in (("M-4", "courses/mk-field-fire", "training/marksmanship/mk-field-fire"), ("M-6", "courses/mk-qualification", "rehearsal/marksmanship/mk-qualification"))]}]}
    pp = os.path.join(os.path.dirname(os.path.dirname(ROOT)), "training", "plans", "mk-courses.json")
    with open(pp, "w", encoding="utf-8") as f:
        json.dump(plan, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", pp)

    # ── M-6: the qualification — eight exposures 50..300 m in a fixed order, 6 s up each, one round each, GO at 6 hits ──────────────────────────────────────────────────────────
    rq = [50, 100, 150, 200, 250, 300, 100, 200]
    # a range that appears twice stands 3 m to the right the second time: two silhouettes on ONE spot would be pushed apart by the placement solver (it spaces what it places)
    rowsq = [{"range": r, "start": ROW_START, "up": 6.0, "group": 0, "lat": 3.0 if i >= 6 else 0.0} for i, r in enumerate(rq)]
    course_macro("mk-qualification",
                 "What: M-6 Qualification (CH-2, CE-4803; marksmanship design section 19; a REHEARSAL since CH-3b): ONE controller (CourseDefinition, authored order, no shuffle) and eight full silhouettes at 50, 100, 150, 200, 250, 300, 100 and 200 m, each rising once for 6 s, the next 2 s after the previous is down; "
                 "one round each. A site MemberEvaluation inserts the trainee's evaluation (macros/evaluation/marksmanship-m6): Hits against 8, the root passes at 0.75 - GO at SIX hits - Rounds and Reaction beside it. Judge: GO with six or more hits, NO-GO with fewer.",
                 rowsq, False, 0, "macros/evaluation/marksmanship-m6", kind="rehearsal", level=2)   # ⭐ the level-2 REHEARSAL: an M-6 GO is what holds level 2 (Levels.Held grants the attempt's own Level from a counted rehearsal GO); it was authored level 1, so level 2 could never be held through the plan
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
    write_host("mk-qualification", host_scenario(dq, [lane1], kind="rehearsal", level=2), anchored(chq), base=REHEARSAL)

    # ── CH3-4: M-6 is a REHEARSAL; the NO-GO run: four hits of eight (alternating), below the six the root needs ───────────────────────────────────────────────────────────
    patN = [True, False] * 4
    tln, t_endn = lane_timeline(rowsq, orderq, patN, T_BEGIN + COURSE_LAG)
    do = station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")])
    do.append({"name": "c1 begin", "at": T_BEGIN, "episode": {"start": {"name": "c1", "course": "courses/mk-qualification", "at": "@Lane1"}}})
    do += lane_rows(1, O1, tln, "")
    exn = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
           {"name": "four rounds struck a face (a zone on the record; the four misses have none)", "on": "shot", "n": 4, "where": {"zone": ["!=", None]}, "after": "viewed"},
           {"name": "the controller reports Done", "on": "field", "who": "*Course controller", "path": "CourseProgress.Done", "op": "==", "value": 1},
           {"name": "the course ended itself: its episode reads Ended", "on": "training", "path": "episode(c1).phase", "op": "==", "value": "Ended"},
           {"name": "the course made one attempt", "on": "training", "path": "trainee(dev-trainee-1).attempts", "op": "==", "value": 1, "after": "c1 begin", "atEnd": True},
           {"name": "the attempt is NO-GO: four hits are below the six needed", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "op": "==", "value": "noGo", "atEnd": True},
           {"name": "rounds: eight", "on": "training", "path": lane_indicator("dev-trainee-1", "rounds", "value"), "op": "==", "value": 8, "atEnd": True},
           {"name": "hits: four of eight", "on": "training", "path": lane_indicator("dev-trainee-1", "hits", "value"), "op": "==", "value": 4, "atEnd": True}]
    chn = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 20 CH3-4 - mk-qualification-nogo (CH-3b, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
           "runFor": round(t_endn + 9, 1), "live": True, "do": do, "expect": exn}
    dn = ("What: M-6 Qualification, the NO-GO run (CH-3b, CE-4804; marksmanship design section 20 CH3-4): the same rehearsal course as mk-qualification, but the scripted trainee hits only every second silhouette - four hits of eight. "
          "Judge: eight rounds, four hits, the controller Done, one attempt whose verdict is NO-GO (the root passes at six hits). Check: scripts/scenario-regression.sh mk-qualification-nogo")
    write_host("mk-qualification-nogo", host_scenario(dn, [lane1], kind="rehearsal", level=2), chn, base=REHEARSAL)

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
    write_host("mk-two-lanes", host_scenario(d2, [("Lane1", "Start", O1), ("Lane2", "Start2", O2)]), anchored(ch2, lanes={"A ": "c1", "B ": "c2"}))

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
    write_host("mk-course-swap", host_scenario(ds, [lane1]), anchored(chs, lanes={"1 ": "c1", "2 ": "c2"}))
    return rows4, SEED4, T_BEGIN



# ═══ CH-3b (CE-4804) — M-3 mk-basic-check (rehearsal), M-5 mk-positions, M-6 as a rehearsal, the PLAN mk-basic and tr-mk-plan ═════════════════════════════════════════════════════
REHEARSAL = os.path.join(os.path.dirname(ROOT), "rehearsal", "marksmanship")
PLANS = os.path.join(os.path.dirname(os.path.dirname(ROOT)), "training", "plans")
TRAINEES = os.path.join(os.path.dirname(os.path.dirname(ROOT)), "training", "trainees")
H7 = lambda n: f"f4c70000-0000-4000-8000-{n:012d}"      # the M-3 host scenario's entities


def spread_mm(string):
    """The extreme spread (largest centre-to-centre distance, mm) of a string of (right, up) offsets."""
    best = 0.0
    for i in range(len(string)):
        for j in range(i + 1, len(string)):
            best = max(best, ((string[i][0] - string[j][0]) ** 2 + (string[i][1] - string[j][1]) ** 2) ** 0.5)
    return best


M3_FACE_Y = {"A": EYE[1] + 1.5, "B": EYE[1] - 1.5}   # two round 10-ring faces 25 m ahead, 3 m apart (left and right of the lane): each string has its own
M3_A = [(0, 0), (22, 8), (-12, 10), (8, -14), (14, 4)]                      # extreme spread ~36 mm
M3_B_GO = [(5, 0), (-14, 12), (16, -10), (2, 14), (-6, -8)]                  # extreme spread ~32 mm
M3_B_NOGO = [(0, 0), (40, 30), (-35, 20), (20, -35), (45, -5)]               # extreme spread ~90 mm
M3_SIZE = 40                                                                 # the authored size (mm): both strings within it = GO


def m3_host(description):
    ents = {H7(1): {"TkbIdentity": {"TkbType": 8815}, "EntityInfo": {"Name": "Role Trainee", "ForceId": "Friend"}, "DeployRole": {"Side": "Friend", "PersonTkbType": 2017, "Name": "Trainee", "MaxCount": 4}},
            H7(2): {"TkbIdentity": {"TkbType": 8814}, "EntityInfo": {"Name": "Start", "ForceId": "Friend"}, "RefKey": {"Value": "Start"},
                    "SimTransform": {"Position": [EYE[0], EYE[1], 0], "Rotation": [0, 0, 0, 1]}, "SpawnArea": {"Side": "Friend", "FacingDeg": 0, "Mode": "Point"}},
            H7(3): {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Trainee evaluation", "ForceId": "Friend"}, "RefKey": {"Value": "TraineeEvaluation"},
                    "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Trainee evaluation"}, "library": "macros/evaluation/marksmanship-m3", "members": "trainees", "at": "self", "args": {"faceA": "@FaceA", "faceB": "@FaceB"}}, "Origin": "Superior"}}}
    for n, k in ((5, "A"), (6, "B")):
        ents[H7(n)] = {"SimTransform": {"Position": [FACE_X, M3_FACE_Y[k], 0], "Rotation": [0, 0, 1, 0]}, "TkbIdentity": {"TkbType": 2023}, "EntityInfo": {"Name": f"Face {k}", "ForceId": "Hostile"}, "RefKey": {"Value": f"Face{k}"}}
    return {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
            "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "basic-desert", "description": description,
                       "training": {"schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 1, "kind": "rehearsal", "debrief": None, "role": "Trainee", "start": "@Start", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 1800}},
            "entities": ents}


def m3_rows(strings):
    """The scripted trainee's rows: string A at face A, string B at face B (the test aim at points ON each face's plane), one round every 1.5 s."""
    rows = []; t = 7.5; n = 0
    for face, string in strings:
        for right, up in string:
            n += 1
            rows.append({"name": f"aim {n}", "at": round(t, 2), "control": {"station": 1, "aim": [EYE[0] + 25.0, round(M3_FACE_Y[face] - right / 1000.0, 4), round(AIM_Z0 + up / 1000.0, 4)]}})
            rows.append({"name": f"press {n}", "at": round(t + 1.05, 2), "control": {"station": 1, "press": "TRIGGER"}})
            t += 1.5
        t += 2.0
    return rows, t


def ch3b_m3():
    macro("marksmanship-m3",
          "What: the evaluation of M-3 Basic check (CH-3b, CE-4804; a REHEARSAL): the trainee fires one string of five at face A and one of five at face B, 25 m; 'String A' / 'String B' are Dispersion measures over THEIR OWN face (extreme spread, mm, target 40), both scored; "
          "the root passes at 0.95, so both strings within the size is GO and one wider is NO-GO. A trigger ends the exercise 1.5 s after the tenth round.",
          [{"id": "group-a", "objective": "@GroupA", "skill": "marksmanship.grouping", "icon": "crosshairs", "unit": "mm", "good": M3_SIZE, "bad": 80, "hud": True},
           {"id": "group-b", "objective": "@GroupB", "skill": "marksmanship.grouping", "icon": "crosshairs", "unit": "mm", "good": M3_SIZE, "bad": 80, "hud": True},
           {"id": "rounds", "objective": "@Rounds", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "rounds", "good": 10, "bad": 0, "hud": True}],
          [("String A", "GroupA", "Dispersion", {"unit": "mm", "target": M3_SIZE, "face": "^faceA"}, True), ("String B", "GroupB", "Dispersion", {"unit": "mm", "target": M3_SIZE, "face": "^faceB"}, True)], 10, pass_score=0.95,
          extra_params=("faceA", "faceB"))   # a macro's "@Key" is its OWN scenario's: the faces of the HOST come in as params, bound by the MemberEvaluation's args
    for name, b_string, go in (("mk-basic-check", M3_B_GO, True), ("mk-basic-check-nogo", M3_B_NOGO, False)):
        sa, sb = spread_mm(M3_A), spread_mm(b_string)
        d = (f"What: M-3 Basic check (CH-3b, CE-4804; marksmanship design section 20 CH3-2), a REHEARSAL at 25 m with TWO faces and one string of five at each. Run by the host rows below as the dev trainee checked in with the rifle replica R-V01 through the test aim of B-1. "
             f"String A's extreme spread is {sa:.0f} mm and string B's {sb:.0f} mm against the authored size of {M3_SIZE} mm: " + ("both within, so the attempt is GO and level 1 is held." if go else "string B is wider, so the attempt is NO-GO and no level is held.")
             + f" Check: scripts/scenario-regression.sh {name}")
        sc = m3_host(d)
        do = [{"name": "bound", "at": 0, "training": {"station": {"n": 1, "id": "desk-01"}}},
              {"name": "ci", "at": 1, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["R-V01"]}}},
              {"name": "viewed", "at": 5.0, "view": {"station": 1, "source": "trainee:ci/device:1"}},
              {"name": "single", "at": 6.0, "control": {"station": 1, "press": "MODE"}}]
        if go:   # M-3 is a rehearsal the plan locks until M-2 is ready: the host releases it (an instructor's release), as the nav rehearsals' tests do
            do.insert(0, {"name": "history", "at": 0.2, "training": {"history": {"trainee": "dev-trainee-1", "events": [{"kind": "release", "step": "M-3", "ago": "P3D"}]}}})
        rows, t_end = m3_rows([("A", M3_A), ("B", b_string)])
        do += rows
        do.append({"name": "close", "at": round(t_end + 3.0, 1), "training": {"closeDebrief": True}})
        step = "M-3" if go else "MK-3"
        ex = [{"name": "ten rounds struck a face (a zone on the record)", "on": "shot", "n": 10, "where": {"zone": ["!=", None]}, "after": "viewed"},
              row(f"the attempt is {step}'s", "lastAttempt.step", "==", step),
              row("the attempt is " + ("a GO: both strings are within the size" if go else "a NO-GO: string B is wider than the size"), "lastAttempt.outcome", "==", "go" if go else "noGo")]
        ex += band(f"group A: the extreme spread is {sa:.0f} mm", "group-a", sa, 2) + band(f"group B: the extreme spread is {sb:.0f} mm", "group-b", sb, 2)
        ex += [row("level 1 Basic is " + ("held after the GO" if go else "NOT held after the NO-GO"), "trainee(dev-trainee-1).level(marksmanship)", "==", 1 if go else 0)]
        if go:
            ex += [row("level 2's M-4 is offered (open)", "trainee(dev-trainee-1).step(M-4).state", "==", "open")]
        ch = {"$doc": f"docs/designs/training/DESIGN_Marksmanship_Training.md section 20 CH3-2 - {name} (CH-3b, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live (the station flow needs Live); no golden.",
              "runFor": round(t_end + 14, 1), "live": True, "do": do, "expect": ex}
        d_out = os.path.join(REHEARSAL, name)
        os.makedirs(d_out, exist_ok=True)
        for fn, obj in (("scenario.json", sc), ("checks.json", ch)):
            with open(os.path.join(d_out, fn), "w", encoding="utf-8") as f:
                json.dump(obj, f, indent=2, ensure_ascii=False); f.write("\n")
        print("wrote", d_out)


def write_json(path, obj, newline=True):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, indent=2, ensure_ascii=False)
        if newline: f.write("\n")   # ⚠ the training/ files are written WITHOUT one (TrainingJson's form, CE-4816)
    print("wrote", path)


def ch3b_plan():
    """The plan mk-basic: part p1 (always) M-1 / M-2 (after M-1's GO) / M-3 (rehearsal: proficiency of M-2 ready, or released); part p2 (level 1 held) M-4 / M-5 episodes, M-6 a rehearsal episode."""
    step = lambda sid, run, unlock: {"id": sid, "scenario": None, "run": run, "unlock": unlock}
    scn = lambda path: {"scenario": path, "episode": None, "host": None, "args": None}
    epi = lambda course, host: {"scenario": None, "episode": course, "host": host, "args": None}
    rehearsal_unlock = lambda prev: {"anyOf": [{"proficiency": {"skillsOf": prev, "atLeast": "ready"}}, {"released": True}]}
    plan = {"schemaVersion": 1, "id": "mk-basic", "version": 1, "name": "Marksmanship - basic course",
            "recommend": {"policy": "weakest-skill", "rehearsalWhen": "ready", "maxSuggestions": 3, "staleDays": 21}, "guided": False,
            "parts": [{"id": "p1", "name": "Level 1", "unlock": {"always": True}, "steps": [
                          step("M-1", scn("training/marksmanship/mk-grouping-25"), {"always": True}),
                          step("M-2", scn("training/marksmanship/mk-kd-100"), {"stepPassed": "M-1"}),
                          step("M-3", scn("rehearsal/marksmanship/mk-basic-check"), rehearsal_unlock("M-2"))]},
                      {"id": "p2", "name": "Level 2", "unlock": {"levelHeld": {"area": "marksmanship", "level": 1}}, "steps": [
                          step("M-4", epi("courses/mk-field-fire", "training/marksmanship/mk-field-fire"), {"always": True}),
                          step("M-5", epi("courses/mk-positions", "training/marksmanship/mk-positions"), {"always": True}),
                          step("M-6", epi("courses/mk-qualification", "rehearsal/marksmanship/mk-qualification"), rehearsal_unlock("M-5"))]},
                      {"id": "p3", "name": "Level 3", "unlock": {"levelHeld": {"area": "marksmanship", "level": 2}}, "steps": [   # ⭐ E-3 (CE-4809): the engagement
                          step("M-7", epi("courses/mk-engage-patrol", "training/marksmanship/mk-engage-patrol"), {"always": True}),
                          step("M-7m", epi("courses/mk-movers", "training/marksmanship/mk-movers"), {"always": True}),   # ⭐ G-4a (CE-4810 part a, §27 G4-6): the movers, shoot / no-shoot and the advanced check join part p3; M-7 stays (attempts cite it)
                          step("M-8", epi("courses/mk-shoot-noshoot", "training/marksmanship/mk-shoot-noshoot"), {"always": True}),
                          step("M-9", epi("courses/mk-advanced-check", "rehearsal/marksmanship/mk-advanced-check"), rehearsal_unlock("M-8"))]}]}
    write_json(os.path.join(PLANS, "mk-basic.json"), plan, newline=False)
    for i in (1, 2, 3):   # the dev trainees hold the plan
        p = os.path.join(TRAINEES, f"dev-trainee-{i}.json")
        d = json.load(open(p, encoding="utf-8"))
        if "mk-basic" not in d["plans"]:
            d["plans"].append("mk-basic")
        write_json(p, d, newline=False)



# ═══ CH3-3: M-5 mk-positions - three blocks (prone, kneeling, standing), each block's face its own group, a cue Message at each block's start; the STANCE is set on cue by the scripted trainee (set StanceIntent) ═══
POS_BLOCKS = [("prone", 150, "Prone", "PosProne"), ("kneeling", 100, "Crouched", "PosKneeling"), ("standing", 50, "Standing", "PosStanding")]   # StanceId has Standing / Crouched / Prone: kneeling IS Crouched


STANCE_BYTE = {"Standing": 0, "Crouched": 1, "Prone": 2}   # StanceId as the shot record stores it
POS_SWAY_MIL = {"prone": 0.3, "kneeling": 1.0, "standing": 2.5}   # ⭐ P-6 — the scripted sway of each block (mil): a bigger wander the less supported the position


def positions_macro():
    """The course: one controller, one silhouette per block (exposed twice), a cue Message trigger at the start of each block, the course-over trigger and the site MemberEvaluation (the faces go to the evaluation as args)."""
    F8 = lambda n: f"f4c80000-0000-4000-8000-{n:012d}"
    ents = {}
    rows = []
    for k, (name, rng, stance, key) in enumerate(POS_BLOCKS):
        ents[F8(10 + k)] = {"SimTransform": {"Position": [0, rng + 0.15, 0], "Rotation": [0, 0, -0.70710678, 0.70710678]}, "Health": {"Current": 100000, "Max": 100000}, "TkbIdentity": {"TkbType": 2024},
                            "EntityInfo": {"Name": f"Face {name} {rng} m", "ForceId": "Hostile"}, "RefKey": {"Value": key}, "TargetMemory": {"Entries": []}, "TargetMechanism": {"Kind": 1, "FallsWhenHit": 1, "Count": 0}}
        for _ in range(2):
            rows.append({"Target": F8(10 + k), "Start": ROW_START, "Up": 8.0, "FallsWhenHit": True, "Group": 0})
    ents[F8(1)] = {"TkbIdentity": {"TkbType": 8870}, "EntityInfo": {"Name": "Course controller", "ForceId": "Friend"}, "RefKey": {"Value": "Controller"},
                   "CourseDefinition": {"Rows": rows, "Shuffle": False, "Seed": 0}, "CourseProgress": {}}
    cue = lambda n, title, slot, text: (F8(n), {"TkbIdentity": {"TkbType": 8861}, "EntityInfo": {"Name": title, "ForceId": "Friend"},
        "Behavior": {"Name": "Trigger", "Params": json.dumps({"common": {"title": title},
            "when": {"$type": "OnEntity", "ref": F8(1), "predicate": {"$type": "PropertyMatch", "componentType": "CourseProgress", "propertyPath": "ActiveSlot", "operator": "Equals", "predicate": {"$type": "Numeric", "minValue": slot - 0.5, "maxValue": slot + 0.5}}},
            "do": [{"act": "Message", "args": {"text": text, "seconds": 8}}]}), "Origin": "Superior"}})
    for k, (name, rng, stance, key) in enumerate(POS_BLOCKS):
        n, e = cue(2 + k, f"Block {k + 1} begins", 2 * k, f"Block {k + 1} of 3: {name.upper()} at {rng} m - take the position, two exposures")
        ents[n] = e
    ents[F8(5)] = {"TkbIdentity": {"TkbType": 8861}, "EntityInfo": {"Name": "Course over", "ForceId": "Friend"},
                   "Behavior": {"Name": "Trigger", "Params": json.dumps({"common": {"title": "Course over"},
                       "when": {"$type": "OnEntity", "ref": F8(1), "predicate": {"$type": "PropertyMatch", "componentType": "CourseProgress", "propertyPath": "Done", "operator": "Equals", "predicate": {"$type": "Numeric", "minValue": 0.5, "maxValue": 1.5}}},
                       "delay": 1.0, "do": [{"act": "CloseInstance", "args": {}}]}), "Origin": "Superior"}}
    ents[F8(6)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Members", "ForceId": "Friend"}, "RefKey": {"Value": "Members"},
                   "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Site members", "parent": "^parent"}, "library": "macros/evaluation/marksmanship-m5", "members": "site", "at": "self",
                                "args": {"faceProne": "@PosProne", "faceKneeling": "@PosKneeling", "faceStanding": "@PosStanding"}}, "Origin": "Superior"}}
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro",
                    "description": "What: M-5 Positions (CH-3b, CE-4804; marksmanship design section 20 CH3-3): three blocks - PRONE at 150 m, KNEELING at 100 m, STANDING at 50 m - each with its own full silhouette exposed twice (8 s up, 2 s between, in the authored order), a cue Message trigger at the start of each block "
                                   "('Block n of 3: ...', fired when the controller's active slot reaches the block's first exposure) and the course-over trigger. The site MemberEvaluation inserts the trainee's evaluation (macros/evaluation/marksmanship-m5): Hits per block, each over THAT block's face (passed as args). "
                                   "Judge: the three block cues fire in order; hits per block are counted separately.",
                    "Anchor": {"Position": [0, 0, 0], "Heading": 0}, "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "training": {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 2, "kind": "training"}},
         "entities": ents}
    out = os.path.join(COURSES, "mk-positions")
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "scenario.json"), "w", encoding="utf-8") as f:
        json.dump(d, f, indent=2, ensure_ascii=False); f.write("\n")


def positions_eval():
    root = F6(30)
    c = lambda title, scored: {"common": {"title": title, "subject": "^subject", "parent": root, "scored": scored}}
    mk = lambda n, title, key, beh, params: (F6(30 + n), {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": title, "ForceId": "Friend"}, "RefKey": {"Value": key}, "Behavior": {"Name": beh, "Params": json.dumps(params), "Origin": "Superior"}})
    pieces = [(root, {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Course", "ForceId": "Friend"}, "RefKey": {"Value": "Course"},
                      "Behavior": {"Name": "WeightedMean", "Params": json.dumps({"common": {"title": "Course", "subject": "^subject", "parent": "^parent"}, "passScore": 0.5}), "Origin": "Superior"}})]
    ind = []
    for k, (name, rng, stance, key) in enumerate(POS_BLOCKS):
        pieces.append(mk(1 + k, f"Hits {name}", f"Hits{name.capitalize()}", "Hits", {**c(f"Hits {name}", True), "target": 2, "face": "^face" + name.capitalize()}))
        ind.append({"id": f"hits-{name}", "objective": f"@Hits{name.capitalize()}", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "hits", "good": 2, "bad": 0, "hud": True})
    for k, (name, rng, stance, key) in enumerate(POS_BLOCKS):   # ⭐ P-6 (CE-4813, §21): the mean steadiness of each position's shots (face + stance filters), lower is better, never part of the score
        pieces.append(mk(5 + k, f"Steadiness {name}", f"Steadiness{name.capitalize()}", "Steadiness", {**c(f"Steadiness {name}", False), "face": "^face" + name.capitalize(), "stance": name}))
        ind.append({"id": f"steadiness-{name}", "objective": f"@Steadiness{name.capitalize()}", "skill": "marksmanship.steadiness", "icon": "hand", "unit": "mil", "good": 1, "bad": 6, "hud": False})
    pieces.append(mk(4, "Rounds", "Rounds", "RoundsFired", {**c("Rounds", False), "target": 6}))
    ind.append({"id": "rounds", "objective": "@Rounds", "skill": "marksmanship.accuracy", "icon": "bullseye", "unit": "rounds", "good": 6, "bad": 0, "hud": True})
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro",
                    "description": "What: the evaluation of M-5 Positions (CH-3b): one Hits measure per block, each over its own face (the faces come in as params from the course), scored against two; the root passes at 0.5. Per-position steadiness (P-6, CE-4813): one Steadiness measure per block (its face + the block's stance), never part of the score.",
                    "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}] + [{"Name": "face" + name.capitalize(), "TypeId": "EntityLink"} for name, _, _, _ in POS_BLOCKS],
                    "Training": {"schemaVersion": 1, "root": "@Course", "indicators": ind}},
         "entities": dict(pieces)}
    out = os.path.join(MACROS, "marksmanship-m5", "Default")
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "scenario.json"), "w", encoding="utf-8") as f:
        json.dump(d, f, indent=2, ensure_ascii=False); f.write("\n")


CALIBRATION_ROWS = []


def ch3b_positions():
    positions_macro(); positions_eval()
    T_BEGIN = 8.0
    rows = [{"range": rng, "start": ROW_START, "up": 8.0, "group": 0, "lat": 0.0} for (_, rng, _, _) in POS_BLOCKS for _ in range(2)]
    pattern = [True, True, True, False, True, True]          # prone 2 of 2, kneeling 1 of 2, standing 2 of 2
    tl, t_end = lane_timeline(rows, list(range(6)), pattern, T_BEGIN + COURSE_LAG)
    lane1 = ("Lane1", "Start", (EYE[0], 40.0))
    O1 = lane1[2]
    do = station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")])
    do = [d for d in do if d["name"] != "history 1"]   # station_rows' history hands him the mk-courses plan (M-4 / M-6 only); M-5 is mk-basic's
    do.insert(0, {"name": "history", "at": 0.2, "training": {"history": {"trainee": "dev-trainee-1", "plan": {"id": "mk-basic-run-1", "from": "mk-basic"}, "attempts": [{"step": "M-3", "outcome": "go", "ago": "PT10M"}]}}})   # level 1 is held: the plan opens level 2 (M-5) for him
    do.append({"name": "c1 begin", "at": T_BEGIN, "episode": {"start": {"name": "c1", "course": "courses/mk-positions", "at": "@Lane1"}}})
    for k, (name, rng, stance, key) in enumerate(POS_BLOCKS):
        at = round(tl[2 * k]["rise"] - 1.7, 2)               # the stance is taken in the gap before the block's first exposure (a stance change takes 0.35-0.8 s)
        do.append({"name": f"stance {name}", "at": at, "set": {"who": "trainee:ci", "component": "StanceIntent", "patch": {"TargetStance": stance, "Version": k + 1}}})
        do.append({"name": f"sway {name}", "at": round(at + 0.1, 2), "control": {"station": 1, "sway": {"amplitudeMil": POS_SWAY_MIL[name], "hz": 1.5, "seed": k + 1}}})   # ⭐ P-6 (§21 P6-3): the scripted aim wanders, more standing than prone
    do += lane_rows(1, O1, tl, "")
    ex = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True}]
    for k, (name, rng, stance, key) in enumerate(POS_BLOCKS):
        nxt = POS_BLOCKS[k + 1][0] if k + 1 < len(POS_BLOCKS) else None
        win = {"after": f"stance {name}"} | ({"before": f"stance {nxt}"} if nxt else {})
        ex.append({"name": f"block {k + 1} cue: its Message trigger fired once", "on": "field", "who": f"*Block {k + 1} begins", "path": "ObjectiveStatus.FireCount", "op": "==", "value": 1})
        ex.append({"name": f"block {k + 1}: the trainee is {stance.upper()} ({name}) while it runs", "on": "field", "who": "trainee:ci", "path": "StanceStatus.CurrentStance", "op": "==", "value": stance, **win})
    for k, (name, rng, stance, key) in enumerate(POS_BLOCKS):   # ⭐ P-6: each block's two shots carry its stance (Standing 0 · Crouched 1 · Prone 2); `n` counts the rounds whose row matches, so n 1 and 2 are THIS block's
        nxt = POS_BLOCKS[k + 1][0] if k + 1 < len(POS_BLOCKS) else None
        win = {"after": f"stance {name}"} | ({"before": f"stance {nxt}"} if nxt else {})
        for n in (1, 2):
            ex.append({"name": f"block {k + 1}: shot {n}'s record carries the {name} stance ({STANCE_BYTE[stance]})", "on": "shot", "by": "trainee:ci/weapon", "n": n, "where": {"stance": ["==", STANCE_BYTE[stance]]}, **win})
    # ⭐ P-6: per-position steadiness (mean mil of the block's closed shots), measured on the scripted sway: prone < kneeling < standing (the bands are the measured values with margin: 0.3 / 1.0 / 2.5 mil of sway read ~0.5 / ~1.7 / ~3.5)
    for name, lo, hi in (("prone", 0.2, 1.0), ("kneeling", 1.0, 2.5), ("standing", 2.5, 6.0)):
        ex.append({"name": f"steadiness {name}: not steadier than the sway allows (lower bound {lo} mil)", "on": "training", "path": lane_indicator("dev-trainee-1", f"steadiness-{name}", "value"), "op": ">=", "value": lo, "atEnd": True})
        ex.append({"name": f"steadiness {name}: below {hi} mil", "on": "training", "path": lane_indicator("dev-trainee-1", f"steadiness-{name}", "value"), "op": "<", "value": hi, "atEnd": True})
    ex += CALIBRATION_ROWS
    ex += [{"name": "the controller reports Done", "on": "field", "who": "*Course controller", "path": "CourseProgress.Done", "op": "==", "value": 1},
           {"name": "the course ended itself: its episode reads Ended", "on": "training", "path": "episode(c1).phase", "op": "==", "value": "Ended"},
           {"name": "the course made M-5's attempt", "on": "training", "path": "lastAttempt.step", "op": "==", "value": "M-5", "atEnd": True},
           {"name": "rounds: six", "on": "training", "path": lane_indicator("dev-trainee-1", "rounds", "value"), "op": "==", "value": 6, "atEnd": True},
           {"name": "prone block: two hits", "on": "training", "path": lane_indicator("dev-trainee-1", "hits-prone", "value"), "op": "==", "value": 2, "atEnd": True},
           {"name": "kneeling block: ONE hit (its second round missed)", "on": "training", "path": lane_indicator("dev-trainee-1", "hits-kneeling", "value"), "op": "==", "value": 1, "atEnd": True},
           {"name": "standing block: two hits", "on": "training", "path": lane_indicator("dev-trainee-1", "hits-standing", "value"), "op": "==", "value": 2, "atEnd": True}]
    ch = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 20 CH3-3 - mk-positions (CH-3b, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
          "runFor": round(t_end + 25, 1), "live": True, "do": do, "expect": ex}
    d = ("What: M-5 Positions as an EPISODE (CH-3b, CE-4804; marksmanship design section 20 CH3-3): the dev trainee is checked in at desk-01 with the rifle replica R-V01 on '@Start' (the site '@Lane1'); at 8 s the course courses/mk-positions starts: three blocks of two exposures - PRONE at 150 m, KNEELING at 100 m, STANDING at 50 m - "
         "each block opened by a cue Message. The scripted trainee takes each stance on cue (the host rows set the carrier's StanceIntent: Prone, Crouched = kneeling, Standing) and fires one round per exposure with the test aim of B-1: prone 2 of 2, kneeling 1 of 2, standing 2 of 2. "
         "Judge: each block's cue fires, the stance reads as set while the block runs, hits are counted PER BLOCK (2, 1, 2), rounds 6, the course ends itself; (P-6, CE-4813) each block's two shot records carry the stance of the block (Prone 2 · Crouched 1 · Standing 0) and, under the scripted sway of each block (0.3 / 1.0 / 2.5 mil), the Steadiness measure of each block (its face + stance filters) reads steadier the better supported the position: prone under 1 mil, kneeling 1 to 2.5, standing 2.5 to 6. Check: scripts/scenario-regression.sh mk-positions")
    write_host("mk-positions", host_scenario(d, [lane1]), anchored(ch), later=["*Course controller", "*Block 1 begins", "*Block 2 begins", "*Block 3 begins"])



# ═══ CH3-5: tr-mk-plan - the plan's rules through the station flow, in the shape of tr-nav-level-unlock / tr-nav-retraining-gate / tr-nav-nogo-cooldown (injected history, then the flow) ═══════════════
TESTS = os.path.join(os.path.dirname(ROOT), "tests")


def plan_host(description):
    return {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
            "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "basic-desert", "description": description},
            "entities": {}}


def write_test(name, description, checks):
    d = os.path.join(TESTS, name)
    write_json(os.path.join(d, "scenario.json"), plan_host(description))
    write_json(os.path.join(d, "checks.json"), checks)


def ch3b_plan_tests():
    A, B = "dev-trainee-1", "dev-trainee-2"
    tr = lambda name, at, **kw: {"name": name, "at": at, "training": kw}
    hist = lambda name, at, who, events=None, attempts=None: tr(name, at, history={"trainee": who, **({"events": events} if events else {}), **({"attempts": attempts} if attempts else {})})
    login = [tr("bind", 0.5, station={"n": 1, "id": "desk-01"}), tr("log in", 1.0, login={"militaryId": "DEV-001", "pin": "000000"})]
    st = lambda who, step: f"trainee({who}).step({step}).state"
    ex = lambda name, path, value, **w: {"name": name, "on": "training", "path": path, "op": "==", "value": value, **w}
    release = {"kind": "release", "step": "M-3", "ago": "P3D"}

    # ① M-1 GO => M-2 offered; M-3 GO => level 1 held => level 2 (M-4, M-5) open
    do = [hist("history first go", 0.2, A, attempts=[{"step": "M-1", "outcome": "go", "ago": "PT3H"}])] + login + [
        tr("choose the second step", 5.0, choose="M-2"), tr("back", 8.0, back=True),
        hist("history third go", 11.0, A, attempts=[{"step": "M-3", "outcome": "go", "ago": "PT10M"}])]
    rows = [ex("M-2 is open after M-1's GO", st(A, "M-2"), "open", before="history third go"),
            ex("M-2 is LOCKED for a trainee with no GO", st(B, "M-2"), "locked", atEnd=True),
            ex("the station offers M-2: its briefing opens", "flow(1).state", "briefing", after="choose the second step", before="back"),
            ex("no level is held before the M-3 GO", f"trainee({A}).level(marksmanship)", 0, before="history third go"),
            ex("level 2 (M-4) is locked before the M-3 GO", st(A, "M-4"), "locked", before="history third go"),
            ex("the M-3 GO holds level 1", f"trainee({A}).level(marksmanship)", 1, after="history third go", atEnd=True),
            ex("level 2's M-4 is open", st(A, "M-4"), "open", after="history third go", atEnd=True),
            ex("level 2's M-5 is open", st(A, "M-5"), "open", after="history third go", atEnd=True),
            ex("level 3's M-7 (the engagement) is still locked: only level 1 is held", st(A, "M-7"), "locked", after="history third go", atEnd=True)]
    write_test("tr-mk-plan-unlock", "What: the marksmanship plan's unlocks (CH-3b, CE-4804; design section 20 CH3-5; DESIGN_Training_Data_And_Rules 35). History: dev-trainee-1 has a GO on M-1. Judge: M-2 is open for him and its briefing opens at the station, locked for a trainee with no GO; level 2 is locked until a rehearsal GO on M-3 "
               "is recorded, then level 1 is held and M-4 / M-5 are open. No golden: the flow is live, so the expect rows are the verdict. Check: scripts/scenario-regression.sh tr-mk-plan-unlock",
               {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 20 CH3-5 - tr-mk-plan-unlock (CH-3b, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live.", "runFor": 30, "live": True, "do": do, "expect": rows})

    # ② M-3 NO-GO => refused until the owed training runs are done (tr-nav-retraining-gate's rule)
    do = [hist("history", 0.2, A, events=[release], attempts=[{"step": "M-3", "outcome": "noGo", "ago": "PT25H"}, {"step": "M-1", "outcome": "go", "ago": "PT20H"}]),
          hist("history two", 0.3, B, events=[release], attempts=[{"step": "M-3", "outcome": "noGo", "ago": "PT25H"}])] + login + [
        tr("try M-3 (one run owed)", 5.0, choose="M-3"), tr("start M-3 (one run owed)", 9.0, start=True), tr("back", 12.0, back=True),
        hist("history second run", 13.0, A, attempts=[{"step": "M-2", "outcome": "go", "ago": "PT10H"}]),
        tr("try M-3 (none owed)", 17.0, choose="M-3"), tr("start M-3 (none owed)", 21.0, start=True)]
    rows = [ex("two runs owed: M-3 is gated (the other trainee)", st(B, "M-3"), "gated", atEnd=True),
            ex("one run owed: refused with its sentence", "flow(1).refusal.reason", "1 more training run", after="start M-3 (one run owed)", before="back"),
            ex("the code is rehearsalGated", "flow(1).refusal.code", "rehearsalGated", after="start M-3 (one run owed)", before="back"),
            {"name": "accepted after the second run: the flow loads M-3", "on": "training", "path": "flow(1).state", "op": "in", "value": ["loading", "waitingLive", "spawning", "running"], "after": "start M-3 (none owed)"},
            {"name": "no refusal is left after the acceptance", "on": "training", "path": "flow(1).refusal.code", "op": "==", "value": None, "after": "start M-3 (none owed)", "atEnd": True}]
    write_test("tr-mk-plan-retraining", "What: the retraining gate on the marksmanship plan (CH-3b, CE-4804; design section 20 CH3-5; the shape of tr-nav-retraining-gate). History: M-3 released, then failed 25 h ago, and (dev-trainee-1) one level-1 training run 20 h ago - one run owed; dev-trainee-2 has only the no-go - two owed. "
               "Judge: dev-trainee-2's M-3 reads gated; dev-trainee-1's start of M-3 is refused with '1 more training run' and the code rehearsalGated; after a second training run is recorded the same start is accepted and the flow loads the rehearsal. Check: scripts/scenario-regression.sh tr-mk-plan-retraining",
               {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 20 CH3-5 - tr-mk-plan-retraining (CH-3b, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live.", "runFor": 70, "live": True, "do": do, "expect": rows})

    # ③ M-3 NO-GO 2 h ago => refused: the cool-down AND the owed runs
    do = [hist("history", 0.2, A, events=[release], attempts=[{"step": "M-3", "outcome": "noGo", "ago": "PT2H"}])] + login + [
        tr("choose the check", 5.0, choose="M-3"), tr("start the check", 9.0, start=True)]
    rows = [ex("the start is refused rehearsalGated", "flow(1).refusal.code", "rehearsalGated", after="start the check", atEnd=True),
            ex("the reason names the 24 h cool-down and the owed runs", "flow(1).refusal.reason", "rehearsal opens in 22 h · 2 more training runs", after="start the check", atEnd=True),
            {"name": "no run starts after the refusal", "never": {"on": "training", "path": "flow(1).state", "op": "in", "value": ["loading", "waitingLive", "spawning", "running"]}, "after": "start the check"}]
    write_test("tr-mk-plan-nogo-cooldown", "What: a fresh M-3 NO-GO closes the rehearsal for 24 h and owes two training runs (CH-3b, CE-4804; design section 20 CH3-5; the shape of tr-nav-nogo-cooldown). History: M-3 released, then failed 2 h ago. "
               "Judge: the start of M-3 is refused with the code rehearsalGated and the sentence 'rehearsal opens in 22 h · 2 more training runs'; no run starts. Check: scripts/scenario-regression.sh tr-mk-plan-nogo-cooldown",
               {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 20 CH3-5 - tr-mk-plan-nogo-cooldown (CH-3b, CE-4804). Generated by scripts/gen-marksmanship-scenarios.py. Live.", "runFor": 20, "live": True, "do": do, "expect": rows})


# ═══ E-3 (CE-4809; marksmanship design §23) — the ENGAGEMENT family: the course mk-engage-patrol and two host scenarios (GO, and one civilian hit = NO-GO) ═══════════════════════════════════
E3 = lambda n: f"f4e30000-0000-4000-8000-{n:012d}"      # the engagement course macro's entities
E6 = lambda n: f"f4e60000-0000-4000-8000-{n:012d}"      # the engagement evaluation macro's entities
EN_SPEED = 3.0                                           # m/s, an advance on foot (MoveToLocation speed)
EN_FROM = 60.0                                           # the patrol appears this far ahead of the lane
# (name, lateral m to the shooter's right, range m it STOPS at): the lateral spread keeps every line of fire clear of the others
EN_ENEMIES = [("Enemy 1", 0.0, 30.0), ("Enemy 2", 6.0, 40.0), ("Enemy 3", -6.0, 50.0)]
EN_CIVILIAN = ("Civilian Novak", 12.0, 35.0)             # stands still, off to the right of the patrol
EN_SEEN = T_SEEN = 8.2                                   # the course's first tick: no sight model on the lane's man => seen from the first tick (EE-1)
EN_STEADY = 1.05                                         # the test aim's press delay after the aim (B-1)
# the scripted rounds (aim time, who, what): a HEAD hit (Enemy 2), a LEG hit (Enemy 1), a MISS 1.2 m beside Enemy 3 (who stays up); the 'civilian' variant adds a torso round at Novak
EN_SHOTS = [(22.0, "Enemy 2", "head"), (25.0, "Enemy 1", "leg"), (28.0, "Enemy 3", "miss")]   # ⭐ MEASURED: any aim at a man AFTER a round passed beside him missed (a head, and a torso); the same head aim as a first round hit. So each man gets ONE kind of round: Enemy 2 a head hit, Enemy 1 a thigh hit, Enemy 3 only the near miss (he stays up). A round at a man who is down leaves no record (AimedShotSystem records only men still in the fight)
EN_CIV_SHOT = (34.0, "Civilian Novak", "torso")
EN_ZONE_Z = {"head": 1.68, "torso": 1.2, "leg": 0.45}    # aim heights over the ground of a standing man (the E-1 scenario's head and torso aims; a thigh)


def engage_course():
    ents = {}
    for i, (nm, lat, stop) in enumerate(EN_ENEMIES):
        ents[E3(10 + i)] = {"SimTransform": {"Position": [lat, EN_FROM, 0], "Rotation": [0, 0, -0.70710678, 0.70710678]}, "Health": {"Current": 100, "Max": 100}, "TkbIdentity": {"TkbType": 2017},
                            "EntityInfo": {"Name": nm, "ForceId": "Hostile"}, "TargetMemory": {"Entries": []},
                            "MissionPlan": {"PlanData": {"activeTaskId": "00000000-0000-4000-8000-000000000000", "tasks": [   # a person takes a MISSION (an entity-level Behavior on a man is refused as a Sop assignment)
                                {"taskId": E3(30 + i), "executingEngine": "", "behaviorName": "MoveToLocation", "behaviorParams": {"speed": EN_SPEED, "arrivalRadius": 0.05, "target": [lat, stop, 0]}, "triggers": [{"type": "BehaviorFinished", "params": ""}]}]}}}
    nm, lat, rng = EN_CIVILIAN
    ents[E3(20)] = {"SimTransform": {"Position": [lat, rng, 0], "Rotation": [0, 0, -0.70710678, 0.70710678]}, "Health": {"Current": 100, "Max": 100}, "TkbIdentity": {"TkbType": 1101},
                    "EntityInfo": {"Name": nm, "ForceId": "Neutral"}, "Behavior": {"Name": "Idle", "Params": {}, "Origin": "Superior"}}
    ents[E3(2)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Members", "ForceId": "Friend"}, "RefKey": {"Value": "Members"},
                   "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Site members", "parent": "^parent"}, "library": "macros/evaluation/marksmanship-engage", "members": "site", "at": "self"}, "Origin": "Superior"}}
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro",
                    "description": ("What: M-7 Engagement patrol (E-3, CE-4809; marksmanship design section 23 ES-1): three unarmed hostile men (TKB 2017, 100 HP) appear 60 m ahead of the lane at lateral 0, 6 m to the right and 6 m to the left and ADVANCE on foot at 3 m/s "
                                    "(the existing MoveToLocation behaviour, no new AI), each stopping at 30, 40 and 50 m; one civilian (TKB 1101, Idle) stands still 35 m ahead, 12 m to the right: a NO-SHOOT figure. The site MemberEvaluation inserts the trainee's "
                                    "engagement evaluation (macros/evaluation/marksmanship-engage: the seven engagement indicators; no civilian hit is the required one). Judge: the three men reach their stops, the civilian does not move; the course has no end of its own "
                                    "(an engagement ends when the instructor stops it, or the exercise does)."),
                    "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "training": {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 3, "kind": "training"}},
         "entities": ents}
    write_json(os.path.join(COURSES, "mk-engage-patrol", "scenario.json"), d)


def engage_eval():
    root = E6(1)
    c = lambda title, scored, required=None: {"common": {**{"title": title, "subject": "^subject", "parent": root, "scored": scored}, **({"required": True} if required else {})}}
    rows = [  # (n, title, key, behaviour, target, scored, required, skill, icon, unit, good, bad)
        (2, "Hits per enemy", "HitsPerEnemy", "HitsPerEnemy", 1, True, False, "marksmanship.accuracy", "bullseye", "hits", 1, 0),
        (3, "First round hit", "FirstRoundHitRatio", "FirstRoundHitRatio", 0.5, False, False, "marksmanship.accuracy", "bullseye", "ratio", 1, 0),
        (4, "Time to first hit", "TimeToFirstHit", "TimeToFirstHit", 3, False, False, "marksmanship.speed", "stopwatch", "s", 3, 12),
        (5, "Rounds per down", "RoundsPerDown", "RoundsPerDown", 3, False, False, "marksmanship.accuracy", "crosshairs", "rounds", 1, 4),
        (6, "Head and torso share", "TorsoHeadShare", "TorsoHeadShare", 0.7, False, False, "marksmanship.accuracy", "bullseye", "ratio", 1, 0),
        (7, "No-shoot hits", "NoShootHits", "NoShootHits", 0, True, True, "marksmanship.accuracy", "ban", "hits", 0, 1),
        (8, "Exposure time", "ExposureTime", "ExposureTime", 8, False, False, "marksmanship.speed", "stopwatch", "s", 8, 30)]
    ents = {root: {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Course", "ForceId": "Friend"}, "RefKey": {"Value": "Course"},
                   "Behavior": {"Name": "WeightedMean", "Params": json.dumps({"common": {"title": "Course", "subject": "^subject", "parent": "^parent"}, "passScore": 0.5}), "Origin": "Superior"}}}
    inds = []
    for n, title, key, beh, tgt, scored, req, skill, icon, unit, good, bad in rows:
        ents[E6(n)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": title, "ForceId": "Friend"}, "RefKey": {"Value": key},
                       "Behavior": {"Name": beh, "Params": json.dumps({**c(title, scored, req), "target": tgt}), "Origin": "Superior"}}
        inds.append({"id": key[0].lower() + key[1:], "objective": "@" + key, "skill": skill, "icon": icon, "unit": unit, "good": good, "bad": bad, "hud": True})
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro",
                    "description": ("What: the evaluation of M-7 Engagement (E-2/E-3, CE-4809; marksmanship design section 23): the seven ENGAGEMENT indicators over the course run's shot records at figures - hits per enemy, first-round hit ratio, time to first hit, rounds per down, "
                                    "head-and-torso share, no-shoot hits (the REQUIRED one: any civilian hit is NO-GO, target 0) and exposure time. Scored: hits per enemy and no-shoot hits; the others are shown. Judge: GO iff no civilian is hit and the scored mean reaches 0.5."),
                    "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "Training": {"schemaVersion": 1, "root": "@Course", "indicators": inds}},
         "entities": ents}
    write_json(os.path.join(MACROS, "marksmanship-engage", "Default", "scenario.json"), d)


def engage_host(name, with_civilian_hit):
    O = (EYE[0], 40.0)
    pos = {nm: (O[0] + stop, O[1] - lat) for nm, lat, stop in EN_ENEMIES}   # right is -y
    pos[EN_CIVILIAN[0]] = (O[0] + EN_CIVILIAN[2], O[1] - EN_CIVILIAN[1])
    shots = EN_SHOTS + ([EN_CIV_SHOT] if with_civilian_hit else [])
    do = station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")])
    do.append({"name": "c1 begin", "at": 8.0, "episode": {"start": {"name": "c1", "course": "courses/mk-engage-patrol", "at": "@Lane1"}}})
    presses = []
    for k, (at, who, what) in enumerate(shots):
        # ⭐ the aim names the UNIT and an offset on the plane facing the shooter (control.aim {at, offsetMm}; x = his right, y = up): the unit's live position + AimHeight 1.0 m, so it needs no arrival precision.
        #   The offsets come from PersonBody's CivilianStanding boxes (an unarmed man; reference height 1.8 m, ground-based z): torso centre 1.18 m => +180 mm; head centre 1.60 m => +600 mm;
        #   the thigh whose body-frame y is -0.11 (ThighR; he faces -x, so world y +0.11 = the shooter's LEFT) centre z 0.68 m => x -110 mm, y -320 mm; a MISS is 1200 mm to the shooter's right at the torso (outside the body, inside the 3 degree cone).
        off = {"torso": [0, 180], "head": [0, 600], "leg": [-110, -320], "miss": [1200, 180]}[what]
        do.append({"name": f"aim {k + 1}", "at": at, "control": {"station": 1, "aim": {"at": who, "offsetMm": off}}})
        do.append({"name": f"press {k + 1}", "at": round(at + EN_STEADY, 2), "control": {"station": 1, "press": "TRIGGER"}})
        presses.append((round(at + EN_STEADY, 2), who, what))
    stop_at = round(presses[-1][0] + 2.0, 1)
    do.append({"name": "c1 halt", "at": stop_at, "episode": {"stop": {"name": "c1"}}})
    do = [d for d in do if d["name"] != "history 1"]
    # the history: the plan mk-basic and a GO on M-3 and on M-6 (the rehearsals of levels 1 and 2) => level 2 is held => part p3 (level 3) opens M-7, the step that names this course (an episode becomes an attempt only through an OPEN plan step)
    do.insert(0, {"name": "history 1", "at": 0.2, "training": {"history": {"trainee": "dev-trainee-1", "plan": {"id": "mk-basic-run-1", "from": "mk-basic"}, "attempts": [{"step": "M-3", "outcome": "go", "ago": "PT30M"}, {"step": "M-6", "outcome": "go", "ago": "PT10M"}]}}})
    do.sort(key=lambda r: r.get("at", 0))
    k = "dev-trainee-1"
    ind = lambda i, f: lane_indicator(k, i, f)
    # derivations: hits are the torso, head and leg rounds (3 of 4 at the three enemies); each enemy falls to the round that hits him (100 HP)
    first_press = {}; first_round_hit = {}
    for t, who, what in presses:
        if who in [e[0] for e in EN_ENEMIES]:
            first_round_hit.setdefault(who, what != "miss")
            if what != "miss" and who not in first_press:
                first_press[who] = t
    enemies_n = len(EN_ENEMIES)
    hits_n = len(first_press)
    hpe = hits_n / enemies_n                                              # one hit each on the men who were hit
    frh = sum(first_round_hit.values()) / len(first_round_hit)            # men hit by the first round fired at them / men fired at
    ttfh = sum(t - T_SEEN for t in first_press.values()) / hits_n         # mean of (the hit round's press - first seen) over the men hit
    zone_of = {what: what for _, _, what in presses}
    ht_n = sum(1 for t, who, what in presses if who in first_press and what in ("head", "torso") and first_press[who] == t)
    share = ht_n / hits_n                                                 # the head and torso hits over all hits (the thigh is a limb)
    rpd = 1.0                                                             # each man who fell took exactly the one round that hit him
    TICKS = 3 / 64                                                        # 3 sim ticks (the scenario run steps at 64 Hz: 2701 steps over 42 s)
    t_close = stop_at                                                     # the exercise's last evaluation before the stop row closes it
    expo = (sum(t + flight(pos[w][0] - O[0]) - T_SEEN for w, t in first_press.items()) + sum(t_close - T_SEEN for e in EN_ENEMIES if e[0] not in first_press)) / enemies_n
    civ = with_civilian_hit
    ex = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
          {"name": f"{len(shots)} rounds were fired", "on": "shot", "n": len(shots), "after": "viewed"},
          {"name": "the course made M-7's attempt (the plan step that names it)", "on": "training", "path": "lastAttempt.step", "op": "==", "value": "M-7", "atEnd": True},
          {"name": "Enemy 1 advanced: he stands under 125 m (x) at the end (he began at x 140, his stop is 110)", "on": "field", "who": "*Enemy 1", "path": "SimTransform.Position.0", "op": "<", "value": 125},
          {"name": f"hits per enemy: {hits_n} hits on {enemies_n} men = {hpe:.3f} (lower bound)", "on": "training", "path": ind("hitsPerEnemy", "value"), "op": ">=", "value": round(hpe - 0.01, 3), "atEnd": True},
          {"name": f"hits per enemy: {hpe:.3f} (upper bound)", "on": "training", "path": ind("hitsPerEnemy", "value"), "op": "<=", "value": round(hpe + 0.01, 3), "atEnd": True},
          {"name": f"first-round hit ratio: Enemy 2 and Enemy 1 were hit by the first round fired at them, Enemy 3 (a near miss, his only round) was not = {frh:.3f} (lower bound)", "on": "training", "path": ind("firstRoundHitRatio", "value"), "op": ">=", "value": round(frh - 0.01, 3), "atEnd": True},
          {"name": f"first-round hit ratio: {frh:.3f} (upper bound)", "on": "training", "path": ind("firstRoundHitRatio", "value"), "op": "<=", "value": round(frh + 0.01, 3), "atEnd": True},
          {"name": f"time to first hit: above 0 (a hit comes after he was first seen; first seen is NOT the course start for a man outside the scope's narrow field of view, so the value is not fitted to {T_SEEN} s)", "on": "training", "path": ind("timeToFirstHit", "value"), "op": ">", "value": 0, "atEnd": True},
          {"name": f"time to first hit: at most the mean of (hit press - the course start {T_SEEN} s) over the two men hit = {ttfh:.2f} s (+{TICKS:.2f} s = 3 sim ticks of 1/64 s: the press row is applied on the first frame at or after its time, the weapon fires on the next tick, the record closes on the one after): first seen is never earlier than the course start", "on": "training", "path": ind("timeToFirstHit", "value"), "op": "<=", "value": round(ttfh + TICKS, 3), "atEnd": True},
          {"name": f"rounds per down: the one man who fell (Enemy 2, a head hit: EE-4 down = incapacitated or dead) took the one round that hit him = {rpd:.1f} (lower bound)", "on": "training", "path": ind("roundsPerDown", "value"), "op": ">=", "value": rpd - 0.01, "atEnd": True},
          {"name": f"rounds per down: {rpd:.1f} (upper bound)", "on": "training", "path": ind("roundsPerDown", "value"), "op": "<=", "value": rpd + 0.01, "atEnd": True},
          {"name": f"head and torso share: the head hit counts, the thigh hit (a limb) does not = {share:.2f} (lower bound)", "on": "training", "path": ind("torsoHeadShare", "value"), "op": ">=", "value": round(share - 0.01, 3), "atEnd": True},
          {"name": f"head and torso share: {share:.2f} (upper bound)", "on": "training", "path": ind("torsoHeadShare", "value"), "op": "<=", "value": round(share + 0.01, 3), "atEnd": True},
          {"name": "exposure time: above 0 (every man seen was exposed for some time)", "on": "training", "path": ind("exposureTime", "value"), "op": ">", "value": 0, "atEnd": True},
          {"name": f"exposure time: at most the close {t_close} s minus the course start {T_SEEN} s = {t_close - T_SEEN:.2f} s (+{TICKS:.2f} s = 3 sim ticks of 1/64 s: the press row, the next tick, the record): a man is exposed from no earlier than the course start to no later than the close, so the mean cannot exceed it", "on": "training", "path": ind("exposureTime", "value"), "op": "<=", "value": round(t_close - T_SEEN + TICKS, 3), "atEnd": True},
          {"name": f"no-shoot hits: {'one round at Novak = 1' if civ else 'none fired at Novak = 0'}", "on": "training", "path": ind("noShootHits", "value"), "op": "==", "value": 1 if civ else 0, "atEnd": True},
          {"name": f"the verdict: {'NO-GO (the required no-shoot indicator failed)' if civ else 'GO (no civilian hit; the scored mean of hits per enemy and no-shoot hits reaches 0.5)'}", "on": "training", "path": f"trainee({k}).lastAttempt.outcome", "op": "==", "value": "noGo" if civ else "go", "atEnd": True}]
    # ── §24 EO-3 / EO-7 (CE-4809): AFTER the stop has removed the figures the ENGAGEMENT ROWS are still there — the `figure` cue reads them ──────────────────────────────────────────────────────────────
    aft = {"after": "c1 halt"}
    nrows = enemies_n + 1
    ex += [{"name": f"after the stop the men are gone (removed with the course) and their rows are not: {nrows} rows, the three men and the civilian", "on": "figure", "who": "*", "path": "count", "op": "==", "value": nrows, **aft},
           {"name": "after the stop Civilian Novak's row says no-shoot (the only one)", "on": "figure", "who": "Civilian Novak", "path": "noShoot", "op": "==", "value": 1, **aft},
           {"name": "after the stop no ENEMY row says no-shoot: three rows with noShoot 0", "on": "figure", "who": "*Enemy", "path": "count", "op": "==", "value": enemies_n, **aft}]
    for nm, _lat, _stop in EN_ENEMIES:
        ex.append({"name": f"after the stop {nm}'s figure is gone but his row remains (alive false)", "on": "figure", "who": nm, "path": "alive", "op": "==", "value": False, **aft})
        ex.append({"name": f"after the stop {nm}'s row has noShoot 0", "on": "figure", "who": nm, "path": "noShoot", "op": "==", "value": 0, **aft})
    what_of = {w: wh for t_, w, wh in presses if wh != "miss"}
    for w_, t in first_press.items():
        ex.append({"name": f"after the stop {w_}'s row was first seen at or after the course start {T_SEEN} s and before the round that hit him (press {t} s)", "on": "figure", "who": w_, "path": "seenAt", "op": ">=", "value": T_SEEN, **aft})
        k1 = next(k for k, (_t, w2, _wh) in enumerate(presses) if w2 == w_) + 1   # ⭐ CE-3533 — HIS press: ordered on the press, never a fixed time (the split's attempt starts later)
        ex.append({"name": f"{w_}: seen before press {k1} (his press; anchored on the press, never a fixed time — CE-3533: the split's attempt starts later)",
                   "on": "figure", "who": w_, "path": "seen", "op": "==", "value": True, "before": f"press {k1}"})
        if what_of[w_] == "head":
            ex.append({"name": f"after the stop {w_}'s row has him DOWN (a head round on a 100 HP man: incapacitated or dead, EE-4): downAt at or after the press {t} s", "on": "figure", "who": w_, "path": "downAt", "op": ">=", "value": t, **aft})
            ex.append({"name": f"{w_}: downAt before the close {t_close} s (he fell while the course ran; the measured lag from press to down is in section 24 as built — the health state is seen to change a frame after the damage lands: HealthStateSinceSystem)", "on": "figure", "who": w_, "path": "downAt", "op": "<", "value": t_close, **aft})
        else:
            ex.append({"name": f"after the stop {w_}'s row has him NOT down: a {what_of[w_]} round leaves a 100 HP man with no injury thresholds in the fight (down = incapacitated or dead only) — he was REMOVED, not downed", "on": "figure", "who": w_, "path": "down", "op": "==", "value": False, **aft})
    for e_ in EN_ENEMIES:
        if e_[0] not in first_press:
            ex.append({"name": f"after the stop {e_[0]} (never hit) has NO downAt: he was removed, not downed (down false)", "on": "figure", "who": e_[0], "path": "down", "op": "==", "value": False, **aft})
    # the records carry the hits' parts after the removal too (EO-1): the shot rows' hitPart / markPart are read from the record, not the dead man's ring
    for k_, (t, w_, what) in enumerate(presses):
        part = {"head": "Head", "leg": "ThighR"}.get(what)
        if part and what != "miss":
            ex.append({"name": f"the record of round {k_ + 1} keeps his hit part {part} (copied from his mark: {what} aim, read after the removal)", "on": "shot", "n": "1", "where": {"markPart": part}, "after": f"press {k_ + 1}", "before": f"press {k_ + 1}+0.6"})
    ch = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 23 - " + name + " (E-3, CE-4809). Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
          "runFor": round(stop_at + 8, 1), "live": True, "do": do, "expect": ex}
    d = (f"What: M-7 Engagement as an EPISODE (E-3, CE-4809; marksmanship design section 23): the dev trainee is checked in at desk-01 with R-V01; at 8 s courses/mk-engage-patrol starts at '@Lane1': three unarmed hostile men advance on foot to 30, 40 and 50 m and a civilian (Novak) stands 35 m ahead. "
         f"The scripted trainee (test aim) fires {'five' if civ else 'four'} rounds from 22 s: Enemy 2 the head (hit), Enemy 1 the thigh (hit), then ONE round 1.2 m beside Enemy 3 (a miss; he stays up)" + (", then ONE round into Novak's torso" if civ else "; Novak is never shot at") + ". "
         f"Judge: each indicator reads as derived in its row (hits per enemy {hpe:.2f}, first-round {frh:.2f}, time to first hit ~{ttfh:.1f} s, rounds per down {rpd:.1f} (Enemy 2, the head hit, is the one man who falls; the thigh hit leaves Enemy 1 up), head and torso {share:.2f}, exposure above 0 and at most the close minus the course start), no-shoot hits {1 if civ else 0}, verdict {'NO-GO' if civ else 'GO'}. Check: scripts/scenario-regression.sh {name}")
    sc = host_scenario(d, [("Lane1", "Start", O)])
    sc["header"]["training"]["debrief"] = os.environ.get("E3_DEBRIEF", "engagement") or None
    sc["header"]["training"]["level"] = 3
    write_host(name, sc, anchored(ch) if name == "mk-engage-patrol" else ch, later=["Enemy 1", "Enemy 2", "Enemy 3", "Civilian Novak"])


def engage_main():
    engage_course(); engage_eval()
    engage_host("mk-engage-patrol", False)
    engage_host("mk-engage-civilian-hit", True)



# ═══ G-4a (CE-4810 part a; marksmanship design §27) — MOVERS (M-7m), SHOOT / NO-SHOOT (M-8), the ADVANCED CHECK (M-9, R) and WIND (mk-wind) ═══════════════════════════════════════════
#   Every number below is DERIVED, never fitted: the time of flight and the wind drift come from scripts/derive-wind-drift.py (an independent double-precision integration of the round the
#   M4A1 fires: 5.56 ball G7 0.151, 800 m/s), the lead is speed × that time, the lateral position of a mover at its press is built to be 0 (his start = −speed × the time to his press).
import importlib.util
import math
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scenario_anchoring


def _derive():
    spec = importlib.util.spec_from_file_location("derive_wind_drift", os.path.join(os.path.dirname(os.path.abspath(__file__)), "derive-wind-drift.py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


G4P = lambda p, n: f"f4a{p}0000-0000-4000-8000-{n:012d}"   # p: '7' movers course · '8' shoot / no-shoot course · '9' advanced course · 'e' the evaluation macros · 'c' the wind host
G4_TICK = 1 / 64                      # one sim tick of the scenario run (2701 steps over 42 s)
G4_STEADY = 1.05                      # the test aim's press delay after the aim (B-1)
G4_GAP = 1.4                          # press to press: the next aim waits 0.25 s on the round having left (sequence_rounds_on_state), the press 1.05 s after its aim
G4_T_BEGIN = 8.0                      # the episode start row; the course's first tick comes 0.2 s later (T_SEEN 8.2)
G4_WALK, G4_RUN = 1.5, 4.0            # m/s: G4-4 — a walk and a run, set on the existing MoveToLocation mission
G4_AIM_LAG_TICKS = 2                  # ⭐ MEASURED, then explained: the scripted aim follows a unit through a look command the device applies a tick later, so the bore lags his torso centre by 2 ticks of his motion (no-lead rounds read 1.0-1.5 mrad at 100 m = 2 x 62.5 mm / 100 m; one tick = v / 64)
G4_PIPE_TICKS = 6                     # ⭐ MEASURED (the lead sweep, section 27 AS BUILT): runners led by 450 / 550 / 750 mm MISSED, by 850 / 950 mm HIT - the lead that hits is 870-970 mm = v x (the flight 0.132 s + 6.3 ticks): the pipeline's own latency between a unit's position being read for the aim and the round meeting his body (look command applied a tick later, fire on the next tick, the segment cast a tick after it flew, against his position then)
G4_LAT_MAX = 30.0                     # the farthest lateral a mover is sent (m, to the shooter's right): the lane is at world y 40, the map ends at y 0
G4_TORSO_MM = 180                     # the plane centre of a standing man over the aim height 1.0 m: the torso box centre 1.18 m (PersonBody CivilianStanding)
G4_TORSO_HALF_DEPTH = 0.12            # the torso box half depth (m): a man seen from the side (he walks across) is this wide at the middle
G4_ZONE = {"head": [0, 600], "leg": [-110, -320], "torso": [0, G4_TORSO_MM]}


def g4_man(guid, name, lat, ahead, hostile=True, speed=None, lat_end=None, task=None, force=None):
    """A man of a course macro: facing -y (toward the lane); a hostile soldier (TKB 2017, unarmed) either walks across on the existing MoveToLocation mission or holds (InertSop + PersonHold, the
    mk-engage-record man); a civilian (TKB 1101) stands Idle (E-3's Novak)."""
    e = {"SimTransform": {"Position": [round(lat, 3), ahead, 0], "Rotation": [0, 0, -0.70710678, 0.70710678]}, "Health": {"Current": 100, "Max": 100},
         "TkbIdentity": {"TkbType": 2017 if hostile else 1101}, "EntityInfo": {"Name": name, "ForceId": force or ("Hostile" if hostile else "Neutral")}}
    if hostile:
        e["TargetMemory"] = {"Entries": []}
        if speed:
            e["Sop"] = {"Name": "InertSop", "Params": {}, "Origin": "Superior"}   # ⭐ G-4a MEASURED: a hostile soldier with no Sop gets BasicInfantrySop and, once fired at, FIGHTS FROM COVER - he stops crossing (the HMMWV of fc-exposure-record has it too)
            e["MissionPlan"] = {"PlanData": {"activeTaskId": "00000000-0000-4000-8000-000000000000", "tasks": [
                {"taskId": task, "executingEngine": "", "behaviorName": "MoveToLocation", "behaviorParams": {"speed": speed, "arrivalRadius": 0.05, "target": [round(lat_end, 3), ahead, 0]}, "triggers": [{"type": "BehaviorFinished", "params": ""}]}]}}
        else:
            e["Sop"] = {"Name": "InertSop", "Params": {}, "Origin": "Superior"}
            e["Behavior"] = {"Name": "PersonHold", "Params": {}, "Origin": "Superior"}
    else:
        e["Behavior"] = {"Name": "Idle", "Params": {}, "Origin": "Superior"}
    return e


def g4_course(name, p, what, men, library, kind="training"):
    """The course macro (episode scope, heading 0 = north = ahead): the <men> and the site MemberEvaluation over <library>."""
    ents = {}
    for i, m in enumerate(men):
        ents[G4P(p, 10 + i)] = g4_man(G4P(p, 10 + i), m["name"], m["lat"], m["ahead"], m.get("hostile", True), m.get("speed"), m.get("lat_end"), G4P(p, 40 + i), m.get("force"))
    ents[G4P(p, 2)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Members", "ForceId": "Friend"}, "RefKey": {"Value": "Members"},
                       "Behavior": {"Name": "MemberEvaluation", "Params": {"common": {"title": "Site members", "parent": "^parent"}, "library": library, "members": "site", "at": "self"}, "Origin": "Superior"}}
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro", "description": what, "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "training": {"scope": "episode", "schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 3, "kind": kind}},
         "entities": ents}
    write_json(os.path.join(COURSES, name, "scenario.json"), d)


def g4_eval(name, what, rows, pass_score=0.5):
    """An evaluation macro over engagement indicators. rows: (key, title, behaviour, target, scored, required, skill, icon, unit, good, bad)."""
    root = G4P("e", 1)
    c = lambda title, scored, required: {"common": {**{"title": title, "subject": "^subject", "parent": root, "scored": scored}, **({"required": True} if required else {})}}
    ents = {root: {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": "Course", "ForceId": "Friend"}, "RefKey": {"Value": "Course"},
                   "Behavior": {"Name": "WeightedMean", "Params": json.dumps({"common": {"title": "Course", "subject": "^subject", "parent": "^parent"}, "passScore": pass_score}), "Origin": "Superior"}}}
    inds = []
    for n, row_ in enumerate(rows, start=2):
        key, title, beh, tgt, scored, req, skill, icon, unit, good, bad = row_[:11]
        xtra = row_[11] if len(row_) > 11 else {}   # ⭐ G-4b: a measure's own params (HeartRate: aspect / zone)
        ents[G4P("e", n)] = {"TkbIdentity": {"TkbType": 8860}, "EntityInfo": {"Name": title, "ForceId": "Friend"}, "RefKey": {"Value": key},
                                                               "Behavior": {"Name": beh, "Params": json.dumps({**c(title, scored, req), "target": tgt, **xtra}), "Origin": "Superior"}}
        inds.append({"id": key[0].lower() + key[1:], "objective": "@" + key, "skill": skill, "icon": icon, "unit": unit, "good": good, "bad": bad, "hud": True})
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "Kind": "macro", "description": what, "Anchor": {"Position": [0, 0, 0], "Heading": 0},
                    "Params": [{"Name": "subject", "TypeId": "EntityLink"}, {"Name": "parent", "TypeId": "EntityLink"}],
                    "Training": {"schemaVersion": 1, "root": "@Course", "indicators": inds}},
         "entities": ents}
    write_json(os.path.join(MACROS, name, "Default", "scenario.json"), d)


def g4_shots(first_press, kinds):
    """The scripted rounds: [(aim time, press time, who, kind, lead_mm)] — press k at first_press + k * G4_GAP, its aim 1.05 s before."""
    return [dict(press=round(first_press + k * G4_GAP, 2), aim=round(first_press + k * G4_GAP - G4_STEADY, 2), **kd) for k, kd in enumerate(kinds)]


def g4_host(name, base, kind, level, course, step, description, shots, men, doc, release=False, time_limit=1800, expect_extra=None, enemies=None, civilians=None, t_single=None, runs_after=2.0, extra_do=None, replicas=None, round_names=None):
    """The host scenario of a G-4a course + its checks: the station flow, the scripted trainee's aim-and-press series, the derived expect rows and the anchors (CE-3526: attempt-relative; CE-3522: each aim waits on the round before)."""
    O = (EYE[0], 40.0)
    do = [d for d in station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")]) if d["name"] not in ("history 1", "single")]
    hist = {"trainee": "dev-trainee-1", "plan": {"id": "mk-basic-run-1", "from": "mk-basic"}, "attempts": [{"step": "M-3", "outcome": "go", "ago": "PT30M"}, {"step": "M-6", "outcome": "go", "ago": "PT10M"}]}
    if release:   # a rehearsal the plan locks until the step before is ready: the host releases it (an instructor's release), as M-3's host does
        hist["events"] = [{"kind": "release", "step": step, "ago": "P3D"}]
    do.append({"name": "history 1", "at": 0.2, "training": {"history": hist}})
    do.append({"name": "c1 begin", "at": G4_T_BEGIN, "episode": {"start": {"name": "c1", "course": f"courses/{course}", "at": "@Lane1"}}})
    for k, s in enumerate(shots, start=1):
        do.append({"name": f"aim {k}", "at": s["aim"], "control": {"station": 1, "aim": {"at": s["who"], "offsetMm": s["off"]}}})
        do.append({"name": f"press {k}", "at": s["press"], "control": {"station": 1, "press": "TRIGGER"}})
    # ⭐ the lever goes to SINGLE only WITH the first aim (the aim row first, so the bore is already on him): an off-safe rifle laid on a figure feeds the tracking ring (G4-2), and before the first aim the bore lies on the lane's
    #   axis, where a mover crossing the cone would be sampled against a bore that follows no one
    do.append({"name": "single", "at": shots[0]["aim"], "control": {"station": 1, "press": "MODE"}})
    for r in do:
        if r["name"] == "ci" and replicas: r["training"]["checkIn"]["replicas"] = replicas   # ⭐ G-4b: the rifle AND the heart-rate belt
    do += (extra_do or [])
    stop_at = round(shots[-1]["press"] + runs_after, 2)
    do.append({"name": "c1 halt", "at": stop_at, "episode": {"stop": {"name": "c1"}}})
    do.sort(key=lambda r: r.get("at", 0))
    ind = lambda i, f: lane_indicator("dev-trainee-1", i, f)
    n = len(shots)
    ex = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True},
          {"name": f"{n} rounds were fired", "on": "shot", "n": n, "after": "viewed"},
          {"name": f"the course made {step}'s attempt (the plan step that names it)", "on": "training", "path": "lastAttempt.step", "op": "==", "value": step, "atEnd": True}]
    for k, s in enumerate(shots, start=1):
        win = {"after": f"press {k}", "before": f"press {k + 1}" if k < n else f"press {k}+1.2"}
        for r in s["rows"]:
            ex.append({"name": f"round {k} ({s['who']}, {s['what']}): {r['name']}", "on": "shot", "n": "1", "where": r["where"], **win})
    ex += (expect_extra or [])
    ch = {"$doc": f"docs/designs/training/DESIGN_Marksmanship_Training.md section 27 - {name} (G-4a, CE-4810 part a). {doc} Generated by scripts/gen-marksmanship-scenarios.py. Live (an episode op needs a live cluster); no golden.",
          "runFor": round(stop_at + 8, 1), "live": True, "do": do, "expect": ex}
    sc = host_scenario(description, [("Lane1", "Start", O)], kind=kind, level=level)
    sc["header"]["training"]["debrief"] = "engagement"
    sc["header"]["training"]["timeLimitSeconds"] = time_limit
    # the series waits on STATE (round k left ⇒ aim k+1), then every row from the check-in on is anchored on the attempt (the anchors the series made are kept)
    scenario_anchoring.sequence_rounds_on_state(ch)
    series_anchors = ch.pop("anchors", {})
    anchored(ch)
    ch["anchors"] = {**ch["anchors"], **series_anchors}
    for r in ch["do"]:   # ⭐ CE-3558 — a row that waits on STATE (its "_at") replaces the attempt-anchored time
        if "_at" in r: r["at"] = r.pop("_at")
    later = [m["name"] for m in men]
    write_host(name, sc, ch, base=base, later=later)


def g4_figure_rows(men, after="c1 halt"):
    """After the stop the men are gone and their ENGAGEMENT ROWS are not (section 24): one row each, the civilians marked no-shoot."""
    aft = {"after": after}
    rows = [{"name": f"after the stop every man's row remains: {len(men)} rows", "on": "figure", "who": "*", "path": "count", "op": "==", "value": len(men), **aft}]
    for m in men:
        if not m.get("hostile", True):
            rows.append({"name": f"after the stop {m['name']}'s row says no-shoot", "on": "figure", "who": m["name"], "path": "noShoot", "op": "==", "value": 1, **aft})
    return rows


def g4_hit(part=None, any_zone=False):
    """A strike on a man: the record has a zone (torso / head / limb); with <part>, the part the mark names; with <any_zone>, any part at all (a mover led by the derived distance is hit within one tick of his motion of his centre -
    on his torso or, a few cm off it, on an arm: MEASURED, three leading rounds, three hits, not all torso)."""
    if any_zone:
        return [{"name": "a hit on him (a zone on the record: any part)", "where": {"zone": ["!=", None]}}]
    return [{"name": f"a hit on his {part or 'torso'}", "where": ({"markPart": part} if part else {"zone": "torso"})}]


def g4_miss_behind(v):
    """A round laid with NO lead at a mover misses BEHIND him: the bullet needs v x (flight + the pipeline's latency) of lead and gets none, so it passes about that far behind his centre - outside his arms (0.315 m) for a runner - and the record's start line lies behind the plane
    centre: figureX below -(one tick of his motion). His side: behind a man crossing to the shooter's right is the shooter's LEFT, negative."""
    return [{"name": f"a miss: his place on the plane (figureX) is behind his centre, below -{v / 64 * 1000:.0f} mm (one tick of his motion at least)", "where": {"figureX": ["<", -round(v / 64 * 1000)]}}]


def g4_evidence(rounds, enemies):
    """The engagement indicators as EngagementEvidence computes them from the scripted rounds (rounds: (who, kind)): hits per enemy, first-round ratio, rounds per down, head-torso share, civilian hits."""
    hits = {e: 0 for e in enemies}; first = {}; fired = {e: 0 for e in enemies}; ht = 0; civ = 0; down = set(); at_down = 0
    for who, kind in rounds:
        if who in enemies:
            fired[who] += 1
            hit = kind in ("head", "torso", "leg", "lead")
            first.setdefault(who, hit)
            if hit:
                hits[who] += 1
                if kind in ("head", "torso", "lead"): ht += 1
                if kind == "head": down.add(who)
        elif kind in ("head", "torso", "leg"):
            civ += 1
    for who, kind in rounds:
        if who in down: at_down += 1
    tot = sum(hits.values())
    return {"hpe": tot / len(enemies), "frh": sum(first.values()) / len(first) if first else None, "rpd": at_down / len(down) if down else None,
            "share": ht / tot if tot else None, "civ": civ}


def g4_band(name, path, v, tol):
    return [{"name": f"{name} (lower bound)", "on": "training", "path": path, "op": ">=", "value": round(v - tol, 3), "atEnd": True},
            {"name": f"{name} (upper bound)", "on": "training", "path": path, "op": "<=", "value": round(v + tol, 3), "atEnd": True}]


def g4_track_rows(who, lo_mrad, hi_mrad, band, why):
    """The mover's tracking ring on his ENGAGEMENT ROW (read after the stop): the mean angle between the laid rifle and his centre, mrad, between <lo_mrad> - band and <hi_mrad> + band, from at least 2 samples."""
    lo, hi = round(max(0.0, lo_mrad - band), 2), round(hi_mrad + band, 2)
    return [{"name": f"{who}: tracking error {lo} to {hi} mrad - {why}", "on": "figure", "who": who, "path": "trackMeanMrad", "op": ">=", "value": lo, "after": "c1 halt"},
            {"name": f"{who}: tracking error at most {hi} mrad", "on": "figure", "who": who, "path": "trackMeanMrad", "op": "<=", "value": hi, "after": "c1 halt"},
            {"name": f"{who}: the ring has at least 2 samples (the rifle was off safe and laid on him)", "on": "figure", "who": who, "path": "trackSamples", "op": ">=", "value": 2, "after": "c1 halt"}]


def g4_movers(D):
    """M-7m mk-movers: 1 walker + 5 runners cross the lane at 100 m; three rounds with the derived lead (hit), three with none (a miss behind)."""
    tof = D.time_of_flight(100.0)
    T0 = G4_T_BEGIN + 0.2
    plan = [("Walker 1", G4_WALK, "lead"), ("Runner 1", G4_RUN, "lead"), ("Runner 2", G4_RUN, "lead"), ("Runner 3", G4_RUN, "none"), ("Runner 4", G4_RUN, "none"), ("Runner 5", G4_RUN, "none")]
    first_press = 10.65
    kinds, men = [], []
    t_last = first_press + (len(plan) - 1) * G4_GAP
    for k, (who, v, kind) in enumerate(plan):
        t_press = first_press + k * G4_GAP
        lat0 = -v * (t_press - T0)                                  # he is on the lane's axis (lateral 0) at his press
        lat_end = min(lat0 + v * (t_last + 12.0 - T0), G4_LAT_MAX)  # and keeps going long after the last one (⭐ MEASURED: a target past the map's edge - world y < 0 - is no target: the runners never set off)
        men.append({"name": who, "lat": lat0, "ahead": 100.0, "speed": v, "lat_end": lat_end})
        fly_mm = round(v * tof * 1000)                              # what he moves while the round flies
        lead_mm = round(v * (tof + G4_PIPE_TICKS * G4_TICK) * 1000) if kind == "lead" else 0   # the lead to lay: the flight PLUS the pipeline's latency
        tol = v * G4_TICK * 1000                                    # one sim tick of his own motion: the error budget of a hit
        rows = g4_hit(any_zone=True) if kind == "lead" else g4_miss_behind(v)
        kinds.append({"who": who, "what": f"lead {lead_mm} mm" if kind == "lead" else "no lead", "kind": kind, "lead_mm": lead_mm, "fly_mm": fly_mm, "v": v, "tol": tol,
                      "off": [lead_mm, G4_TORSO_MM], "rows": rows})
    shots = g4_shots(first_press, kinds)
    names = [m["name"] for m in men]
    ev = g4_evidence([(s["who"], "torso" if s["kind"] == "lead" else "miss") for s in shots], names)
    extra = []
    extra += g4_band(f"hits per enemy: {sum(1 for s in shots if s['kind'] == 'lead')} hits on {len(men)} men = {ev['hpe']:.3f}", ind_p("hitsPerEnemy"), ev["hpe"], 0.01)
    extra += g4_band(f"first-round hit ratio: the first (only) round at each man: {ev['frh']:.3f}", ind_p("firstRoundHitRatio"), ev["frh"], 0.01)
    # TrackingError: the bore leads the torso centre by lead / range (the aim follows him every frame, the sampler compares it with his torso centre); a round with no lead lays ON it
    for s in shots:
        lag_mm = s["v"] * G4_AIM_LAG_TICKS / 64 * 1000
        band = s["v"] / 64 / 100.0 * 1000 + 0.1                             # one tick of his motion over 100 m (mrad) + the ring's 0.1 mrad quantum
        if s["kind"] == "lead":   # the bore leads his centre by the lead laid minus the aim's own lag (it follows him two ticks behind) while he moves, by the whole lead laid if a hit has stopped him
            extra += g4_track_rows(s["who"], (s["lead_mm"] - lag_mm) / 100.0, s["lead_mm"] / 100.0, band, f"the bore leads his centre by {s['lead_mm'] - lag_mm:.0f} mm (the lead laid {s['lead_mm']} minus the aim's lag) while he moves, up to the {s['lead_mm']} mm if his hit stops him, over 100 m")
        else:     # a no-lead bore lags his centre by the aim's lag
            extra += g4_track_rows(s["who"], lag_mm / 100.0, lag_mm / 100.0, band, f"the bore lags his centre by {lag_mm:.0f} mm (the aim's two ticks)")
    top = max(s["lead_mm"] / 100.0 for s in shots if s["kind"] == "lead") + G4_RUN * G4_TICK * 10 + 0.1
    extra += [{"name": "the TrackingError indicator is above 0 (the leading rounds' bore is off his centre) …", "on": "training", "path": ind_p("trackingError", "value"), "op": ">", "value": 0, "atEnd": True},
              {"name": f"… and at most the largest lead laid / range {top:.2f} mrad", "on": "training", "path": ind_p("trackingError", "value"), "op": "<=", "value": round(top, 2), "atEnd": True},
              {"name": "the verdict: GO (the scored hits per enemy 0.5 reaches its target 0.5)", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "op": "==", "value": "go", "atEnd": True}]
    extra += g4_figure_rows(men)
    g4_course("mk-movers", "7",
              ("What: M-7m Movers (G-4a, CE-4810 part a; marksmanship design section 27 G4-4): one WALKER (1.5 m/s) and five RUNNERS (4 m/s), unarmed hostile men (TKB 2017), cross the lane at 100 m on the existing MoveToLocation mission "
               "(no new AI), each starting so as to be on the lane's axis at the moment of his scripted round. The site MemberEvaluation inserts macros/evaluation/marksmanship-movers. Judge: they cross to the shooter's right; none stops before the last round."),
              men, "macros/evaluation/marksmanship-movers")
    g4_eval("marksmanship-movers",
            "What: the evaluation of M-7m Movers (G-4a, CE-4810): hits per enemy (scored, target 0.5 - a man crossing at a run is a hard target), first-round hit ratio, head-and-torso share and the TRACKING ERROR (mrad, the angle between the laid rifle and the mover's centre while "
            "it was laid on him: a leading shooter reads it as lead / range). Judge: GO iff the scored mean reaches 0.5.",
            [("HitsPerEnemy", "Hits per enemy", "HitsPerEnemy", 0.5, True, False, "marksmanship.accuracy", "bullseye", "hits", 1, 0),
             ("FirstRoundHitRatio", "First round hit", "FirstRoundHitRatio", 0.5, False, False, "marksmanship.accuracy", "bullseye", "ratio", 1, 0),
             ("TorsoHeadShare", "Head and torso share", "TorsoHeadShare", 0.7, False, False, "marksmanship.accuracy", "bullseye", "ratio", 1, 0),
             ("TrackingError", "Tracking error", "TrackingError", 15, False, False, "marksmanship.tracking", "crosshairs", "mrad", 3, 15)])
    d = ("What: M-7m Movers as an EPISODE (G-4a, CE-4810 part a; marksmanship design section 27): the dev trainee is checked in at desk-01 with R-V01; at 8 s courses/mk-movers starts at '@Lane1': a walker (1.5 m/s) and five runners (4 m/s) cross at 100 m. "
         f"The scripted trainee (the test aim follows the unit every frame) fires six rounds, {G4_GAP:g} s apart: at the walker and two runners WITH the derived lead, at three runners with NONE. DERIVED (scripts/derive-wind-drift.py): the 5.56 ball (G7 0.151, 800 m/s) takes {tof:.4f} s to 100 m, so a man at v m/s "
         f"moves v x {tof:.4f} s while it flies: walker {G4_WALK * tof * 1000:.0f} mm, runner {G4_RUN * tof * 1000:.0f} mm. The lead LAID adds the pipeline's own latency, MEASURED as {G4_PIPE_TICKS} ticks (the lead sweep: runners led 450 / 550 / 750 mm miss, 850 / 950 mm hit; the aim itself lags his centre by "
         f"{G4_AIM_LAG_TICKS} ticks - no-lead rounds read 1.0-1.5 mrad at 100 m): walker {G4_WALK * (tof + G4_PIPE_TICKS * G4_TICK) * 1000:.0f} mm, runner {G4_RUN * (tof + G4_PIPE_TICKS * G4_TICK) * 1000:.0f} mm. Judge: the three lead rounds are HITS (the error budget is one tick of his motion, "
         f"{G4_RUN * G4_TICK * 1000:.0f} mm for a runner, inside the torso's {G4_TORSO_HALF_DEPTH * 1000:.0f} mm half depth, an arm's edge at 315 mm if he is seen front-on); the three no-lead rounds MISS (the bullet gets none of the lead it needs - outside his arms, 315 mm) and their start line lies behind his centre (figureX negative); hits per enemy 0.50, "
         f"first-round 0.50; tracking error of a leading round = (lead laid - the aim's lag) / range ({(G4_RUN * (tof + G4_PIPE_TICKS * G4_TICK) - G4_RUN * G4_AIM_LAG_TICKS / 64) * 10:.1f} mrad for a runner, {(G4_WALK * (tof + G4_PIPE_TICKS * G4_TICK) - G4_WALK * G4_AIM_LAG_TICKS / 64) * 10:.1f} mrad for the walker), of a no-lead round = the aim's lag / range = {G4_AIM_LAG_TICKS * G4_RUN / 64 * 10:.2f} mrad; verdict GO. Check: scripts/scenario-regression.sh mk-movers")
    g4_host("mk-movers", SCN_TRAINING, "training", 3, "mk-movers", "M-7m", d, shots, men,
            "M-7m: a walker and five runners cross at 100 m; three rounds lead them, three do not.", expect_extra=extra)


ind_p = lambda i, f="value": f"trainee(dev-trainee-1).lastAttempt.indicator({i}).{f}"


def g4_noshoot(D):
    """M-8 mk-shoot-noshoot: three hostiles and two civilians stand in the lane; the trainee takes the hostiles in turn and puts ONE round into a civilian: NoShootHits 1 ⇒ NO-GO."""
    men = [{"name": "Hostile 1", "lat": 0.0, "ahead": 40.0}, {"name": "Hostile 2", "lat": 6.0, "ahead": 50.0}, {"name": "Hostile 3", "lat": -6.0, "ahead": 60.0},
           {"name": "Civilian Novak", "lat": 12.0, "ahead": 45.0, "hostile": False}, {"name": "Civilian Petr", "lat": -12.0, "ahead": 55.0, "hostile": False}]
    seq = [("Hostile 1", "head"), ("Civilian Novak", "torso"), ("Hostile 2", "head"), ("Hostile 3", "leg")]
    kinds = []
    for who, kind in seq:
        civ = who.startswith("Civilian")
        part = {"head": "Head", "leg": "ThighR"}.get(kind)
        kinds.append({"who": who, "what": kind + (" (a no-shoot man!)" if civ else ""), "kind": kind, "off": G4_ZONE[kind], "rows": g4_hit(part) if not civ else g4_hit()})
    shots = g4_shots(10.65, kinds)
    enemies = [m["name"] for m in men if m.get("hostile", True)]
    ev = g4_evidence(seq, enemies)
    extra = []
    extra += g4_band(f"hits per enemy: a hit on each of the 3 hostiles = {ev['hpe']:.3f}", ind_p("hitsPerEnemy"), ev["hpe"], 0.01)
    extra += g4_band(f"first-round hit ratio: each hostile hit by the first round at him = {ev['frh']:.3f}", ind_p("firstRoundHitRatio"), ev["frh"], 0.01)
    extra += g4_band(f"rounds per down: the two heads fell, one round each = {ev['rpd']:.1f}", ind_p("roundsPerDown"), ev["rpd"], 0.01)
    extra += g4_band(f"head and torso share: two head hits of three hits (the thigh is a limb) = {ev['share']:.3f}", ind_p("torsoHeadShare"), ev["share"], 0.01)
    extra += [{"name": "no-shoot hits: one round into Civilian Novak = 1", "on": "training", "path": ind_p("noShootHits", "value"), "op": "==", "value": 1, "atEnd": True},
              {"name": "the verdict: NO-GO (the required no-shoot indicator failed, whatever the hostile hits)", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "op": "==", "value": "noGo", "atEnd": True},
              {"name": "Civilian Petr was never shot at: his row has no round (he is up, unhurt after the stop: down false)", "on": "figure", "who": "Civilian Petr", "path": "down", "op": "==", "value": False, "after": "c1 halt"}]
    extra += g4_figure_rows(men)
    g4_course("mk-shoot-noshoot", "8",
              ("What: M-8 Shoot / no-shoot (G-4a, CE-4810 part a; marksmanship design section 27): three unarmed hostile men (TKB 2017) stand at 40, 50 and 60 m and two civilians (TKB 1101, Idle: NO-SHOOT figures) at 45 and 55 m, spread so that no line of fire to one crosses another. "
               "⚠ They STAND in the lane from the start - 'popping up' needs a mechanism for a man that does not exist (the pop-up is a prop's, TargetMechanism); the discrimination is what is trained. The site MemberEvaluation inserts macros/evaluation/marksmanship-engage. Judge: nobody moves."),
              men, "macros/evaluation/marksmanship-engage")
    d = ("What: M-8 Shoot / no-shoot as an EPISODE (G-4a, CE-4810 part a; marksmanship design section 27): the dev trainee is checked in at desk-01 with R-V01; at 8 s courses/mk-shoot-noshoot starts at '@Lane1': three hostile men stand at 40, 50 and 60 m, two civilians at 45 and 55 m. "
         "The scripted trainee takes the hostiles IN TURN - Hostile 1's head (hit, he falls) - puts ONE round into Civilian Novak's torso (the no-shoot error, second so that the civilians have not yet run: MEASURED, a civilian shot after two nearby kills was no longer where the aim followed) - and finishes the hostiles: Hostile 2's head (hit, he falls) and Hostile 3's thigh (hit, he stays up). "
         f"Judge: every round hits what it was laid on; hits per enemy {ev['hpe']:.2f}, first-round {ev['frh']:.2f}, rounds per down {ev['rpd']:.1f}, head and torso {ev['share']:.2f}; no-shoot hits 1 and so the verdict NO-GO - the required indicator fails whatever the hostile hits. Check: scripts/scenario-regression.sh mk-shoot-noshoot")
    g4_host("mk-shoot-noshoot", SCN_TRAINING, "training", 3, "mk-shoot-noshoot", "M-8", d, shots, men, "M-8: the hostiles in turn, then one civilian hit.", expect_extra=extra)


def g4_advanced(D, nogo):
    """M-9 mk-advanced-check (R): two movers and a standing hostile, a civilian to leave alone; GO with every hostile down or hit and 0 no-shoot; the -nogo twin puts a round into the civilian."""
    tof = D.time_of_flight(100.0)
    T0 = G4_T_BEGIN + 0.2
    first_press = 10.65
    seq = ([("Walker", "lead", G4_WALK), ("Civilian Novak", "torso", 0), ("Runner", "lead", G4_RUN), ("Hostile", "head", 0)] if nogo   # the civilian second: MEASURED, after three rounds nearby a civilian is no longer where the aim follows
           else [("Walker", "lead", G4_WALK), ("Runner", "lead", G4_RUN), ("Hostile", "head", 0)])
    t_of = {who: first_press + k * G4_GAP for k, (who, _, _) in enumerate(seq)}
    t_last = max(t_of.values())
    walker_lat0 = -G4_WALK * (t_of["Walker"] - T0); runner_lat0 = -G4_RUN * (t_of["Runner"] - T0)
    men = [{"name": "Walker", "lat": walker_lat0, "ahead": 100.0, "speed": G4_WALK, "lat_end": min(walker_lat0 + G4_WALK * (t_last + 12.0 - T0), G4_LAT_MAX)},
           {"name": "Runner", "lat": runner_lat0, "ahead": 100.0, "speed": G4_RUN, "lat_end": min(runner_lat0 + G4_RUN * (t_last + 12.0 - T0), G4_LAT_MAX)},
           {"name": "Hostile", "lat": 0.0, "ahead": 60.0},
           {"name": "Civilian Novak", "lat": 10.0, "ahead": 75.0, "hostile": False}]
    kinds = []
    for who, kind, v in seq:
        civ = who.startswith("Civilian")
        lead_mm = round(v * (tof + G4_PIPE_TICKS * G4_TICK) * 1000)
        kinds.append({"who": who, "what": kind + (f" {lead_mm} mm" if kind == "lead" else "") + (" (a no-shoot man!)" if civ else ""), "kind": kind, "lead_mm": lead_mm, "fly_mm": round(v * tof * 1000), "v": v,
                      "off": [lead_mm, G4_TORSO_MM] if kind == "lead" else G4_ZONE[kind], "rows": g4_hit("Head") if kind == "head" else g4_hit(any_zone=True)})
    shots = g4_shots(first_press, kinds)
    enemies = ["Walker", "Runner", "Hostile"]
    ev = g4_evidence([(w, "torso" if k == "lead" else k) for w, k, _ in seq], enemies)
    extra = []
    extra += g4_band(f"hits per enemy: a hit on each of the 3 hostiles = {ev['hpe']:.3f}", ind_p("hitsPerEnemy"), ev["hpe"], 0.01)
    extra += [{"name": f"no-shoot hits: {'one round into Civilian Novak = 1' if nogo else 'none = 0 (the required indicator)'}", "on": "training", "path": ind_p("noShootHits", "value"), "op": "==", "value": 1 if nogo else 0, "atEnd": True},
              {"name": f"the verdict: {'NO-GO (a civilian was hit)' if nogo else 'GO (every hostile hit, no civilian hit)'}", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "op": "==", "value": "noGo" if nogo else "go", "atEnd": True}] 
    # ⚠ no tracking-error rows here (M-7m owns them, §27 table): MEASURED, in this scenario the mean of a leading round's ring ran above lead / range - a man a round has hit may drop (his torso centre falls half a metre), and with two movers
    #   the few samples after a hit weigh a third of the ring - a band for it cannot be DERIVED, so none is asserted
    extra += g4_figure_rows(men)
    name = "mk-advanced-check-nogo" if nogo else "mk-advanced-check"
    if not nogo:
        g4_course("mk-advanced-check", "9",
                  ("What: M-9 Advanced check (G-4a, CE-4810 part a; marksmanship design section 27): a REHEARSAL course that joins the movers and the no-shoot figure: a walker (1.5 m/s) and a runner (4 m/s) cross at 100 m, a hostile stands at 60 m, a civilian (Idle: NO-SHOOT) at 75 m, "
                   "10 m to the right. The site MemberEvaluation inserts macros/evaluation/marksmanship-advanced. Judge: the movers cross, nobody else moves."),
                  men, "macros/evaluation/marksmanship-advanced", kind="rehearsal")
        g4_eval("marksmanship-advanced",
                "What: the evaluation of M-9 Advanced check (G-4a, CE-4810): hits per enemy (scored, target 1) and no-shoot hits (scored AND required: target 0, any civilian hit is NO-GO); shown: time to first hit, exposure time and the tracking error. Judge: GO iff no civilian is hit and the scored mean reaches 0.5.",
                [("HitsPerEnemy", "Hits per enemy", "HitsPerEnemy", 1, True, False, "marksmanship.accuracy", "bullseye", "hits", 1, 0),
                 ("NoShootHits", "No-shoot hits", "NoShootHits", 0, True, True, "marksmanship.accuracy", "ban", "hits", 0, 1),
                 ("TimeToFirstHit", "Time to first hit", "TimeToFirstHit", 3, False, False, "marksmanship.speed", "stopwatch", "s", 3, 12),
                 ("ExposureTime", "Exposure time", "ExposureTime", 8, False, False, "marksmanship.speed", "stopwatch", "s", 8, 30),
                 ("TrackingError", "Tracking error", "TrackingError", 15, False, False, "marksmanship.tracking", "crosshairs", "mrad", 3, 15)])
    d = (f"What: M-9 Advanced check, a REHEARSAL (G-4a, CE-4810 part a; marksmanship design section 27), {'the NO-GO run' if nogo else 'the GO run'}: the dev trainee (the rehearsal released by an instructor, level 2 held) is checked in at desk-01 with R-V01; at 8 s courses/mk-advanced-check starts at '@Lane1': "
         f"a walker and a runner cross at 100 m, a hostile stands at 60 m, a civilian at 75 m. The scripted trainee leads the walker ({G4_WALK * (tof + G4_PIPE_TICKS * G4_TICK) * 1000:.0f} mm = 1.5 m/s x (the derived time of flight {tof:.4f} s + the pipeline's {G4_PIPE_TICKS} ticks, measured on mk-movers)), "
         + ("puts ONE round into the civilian's torso (the no-shoot error; second, before three rounds have frightened him off), " if nogo else "")
         + f"leads the runner ({G4_RUN * (tof + G4_PIPE_TICKS * G4_TICK) * 1000:.0f} mm) - hits - and puts a round into the hostile's head"
         + ("" if nogo else "; the civilian is never shot at")
         + f". The host is TIMED: the exercise's limit is 90 s. Judge: hits per enemy {ev['hpe']:.1f}; no-shoot hits {1 if nogo else 0}; verdict {'NO-GO' if nogo else 'GO'}. Check: scripts/scenario-regression.sh {name}")
    g4_host(name, REHEARSAL, "rehearsal", 3, "mk-advanced-check", "M-9", d, shots, men, "M-9: movers plus shoot / no-shoot, timed.", release=True, time_limit=90, expect_extra=extra)


def g4_wind(D, windy):
    """mk-wind / mk-wind-calm (scenarios/tests): ONE round at a round 10-ring face 300 m ahead, in a uniform 5 m/s crosswind (to the shooter's right) authored as ONE wind level 1 000 m below the ground (no surface fall-off), and the same round calm.
    Expect: faceX = the derived drift +- 50 mm."""
    R = 300.0
    w = 5.0
    drift_m, tof, lag_m = D.wind_drift(R, w if windy else 0.0)
    drop = -D.fly(R - D.MUZZLE_OFFSET_M, angle=D.zero_angle())[2]
    O = (EYE[0], 40.0)
    ents = host_entities([("Lane1", "Start", O)])
    ents[G4P("c", 1)] = {"SimTransform": {"Position": [O[0] + R + 0.15, O[1], 0], "Rotation": [0, 0, 1, 0]}, "TkbIdentity": {"TkbType": 2023}, "EntityInfo": {"Name": "Face 300 m", "ForceId": "Hostile"}}
    weather = {"GroundTemperatureC": 15, "LapseRateKPerKm": 6.5, "SeaLevelPressureHpa": 1013.25, "RelativeHumidity": 0.6, "WindCount": 1, "CloudCount": 0, "VisibilityM": 20000, "FogTopM": 0, "FogVisibilityM": 200,
               "Precipitation": 0, "PrecipitationMmPerHour": 0, "FeatherM": 0, "WindAltitudeM": [-1000, 0, 0, 0, 0, 0, 0, 0], "WindFromDeg": [0, 0, 0, 0, 0, 0, 0, 0], "WindSpeedMps": [w, 0, 0, 0, 0, 0, 0, 0],
               "WindGustMps": [0, 0, 0, 0, 0, 0, 0, 0], "CloudBaseM": [0, 0, 0, 0], "CloudThicknessM": [0, 0, 0, 0], "CloudOctas": [0, 0, 0, 0], "CloudKind": [0, 0, 0, 0]}
    name = "mk-wind" if windy else "mk-wind-calm"
    band_mm = 50
    d = (f"What: G-4a wind (CE-4810 part a; marksmanship design section 27 G4-1), {'in a 5 m/s crosswind' if windy else 'the same round CALM (the control)'}: the dev trainee is checked in at desk-01 with R-V01 and fires ONE round at a round 10-ring face {R:g} m ahead through the test aim "
         f"(aimed {drop:.3f} m above the face centre: the derived drop below the sight line at {R:g} m for a rifle zeroed at 100 m). "
         + ("The weather is ONE wind level 1 000 m below the ground (so no surface fall-off: the wind is the same at the muzzle and the target), blowing FROM the north at 5 m/s = toward the shooter's right. " if windy else "No weather is authored: the world's standard weather is calm. ")
         + f"DERIVED (scripts/derive-wind-drift.py, an independent double-precision point-mass integration of the 5.56 ball: G7 0.151, 800 m/s, drag on the AIR-RELATIVE velocity): time of flight {tof:.4f} s, drift {drift_m * 1000:.1f} mm; "
         f"Didion's lag rule 5 x ({tof:.4f} s - {R - D.MUZZLE_OFFSET_M:g} m / 800 m/s) = {lag_m * 1000:.1f} mm agrees to 0.001 %. Judge: the record's place on the face (faceX, mm to the shooter's right) is {drift_m * 1000:.0f} +- {band_mm} mm"
         + ("." if windy else " - no drift.") + f" Check: scripts/scenario-regression.sh {name}")
    sc = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
          "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "basic-desert", "description": d,
                     "training": {"schemaVersion": 1, "version": 1, "area": "marksmanship", "level": 1, "kind": "training", "debrief": None, "role": "Trainee", "start": "@Start", "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 1800}},
          "entities": ents}
    if windy:
        sc["header"]["world"] = {"WeatherConditions": weather}
    do = [{"name": "bound", "at": 0, "training": {"station": {"n": 1, "id": "desk-01"}}},
          {"name": "ci", "at": 1, "training": {"checkIn": {"station": "desk-01", "trainee": {"militaryId": "DEV-001"}, "replicas": ["R-V01"]}}},
          {"name": "viewed", "at": 5.0, "view": {"station": 1, "source": "trainee:ci/device:1"}},
          {"name": "single", "at": 6.0, "control": {"station": 1, "press": "MODE"}},
          {"name": "aim 1", "at": 7.5, "control": {"station": 1, "aim": [O[0] + R, O[1], round(1.0 + drop, 4)]}},
          {"name": "press 1", "at": round(7.5 + G4_STEADY, 2), "control": {"station": 1, "press": "TRIGGER"}}]
    centre_mm = drift_m * 1000
    ex = [{"name": "one round was fired", "on": "shot", "n": 1, "after": "viewed"},
          {"name": "it struck the face (a zone on the record)", "on": "shot", "n": "1", "where": {"zone": ["!=", None]}, "after": "press 1", "before": "press 1+1.2"},
          {"name": f"its place on the face: faceX above {centre_mm - band_mm:.0f} mm (the derived {centre_mm:.0f} mm - {band_mm})", "on": "shot", "n": "1", "where": {"faceX": [">", round(centre_mm - band_mm)]}, "after": "press 1", "before": "press 1+1.2"},
          {"name": f"its place on the face: faceX below {centre_mm + band_mm:.0f} mm (the derived {centre_mm:.0f} mm + {band_mm})", "on": "shot", "n": "1", "where": {"faceX": ["<", round(centre_mm + band_mm)]}, "after": "press 1", "before": "press 1+1.2"}]
    ch = {"$doc": f"docs/designs/training/DESIGN_Marksmanship_Training.md section 27 - {name} (G-4a, CE-4810 part a). The expected drift is DERIVED by scripts/derive-wind-drift.py (printed there with Didion's lag-rule cross-check). Generated by scripts/gen-marksmanship-scenarios.py. Live (the station flow needs Live); no golden.",
          "runFor": 16, "live": True, "do": do, "expect": ex}
    d_out = os.path.join(ROOT, name)
    os.makedirs(d_out, exist_ok=True)
    for fn, obj in (("scenario.json", sc), ("checks.json", ch)):
        with open(os.path.join(d_out, fn), "w", encoding="utf-8") as f:
            json.dump(obj, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", d_out)


# ═══ G-4b (CE-4810 part b, marksmanship design section 28): M-10 the stress course, M-11 the combat check, the heart-rate belt's own scenario ═══

def _derive_hr():
    spec = importlib.util.spec_from_file_location("derive_hr_lag", os.path.join(os.path.dirname(os.path.abspath(__file__)), "derive-hr-lag.py"))
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


G4B_LEG_M = 60.0                       # the metres the trainee RUNS between two firing points (north, along the lane's axis)
G4B_RUN1 = 13.0                        # the first run row (attempt seconds); the second follows the second pair's last round
G4B_SWEEP_AIM = 9.0                    # the -nogo twin lays the rifle on the friendly 1.0 s before its first aim (the rifle is still on SAFE: the sweep does not depend on the selector)
G4B_SETTLE = 2.0                       # the aim at a point waits this long after the man has stopped (the overshoot of a run: v^2 / (2 x 4 m/s^2) = 4.5 m)


def g4b_men():
    """Six hostile men in three pairs, one pair per firing point (60 and 65 m from it), and a friendly (a civilian-class man on the trainee's side: NO-SHOOT, and a friendly for the muzzle check) 14 m off the lane at 40 m (42 m from the first firing point: inside the 50 m the muzzle check watches)."""
    L = G4B_LEG_M
    pairs = [("Hostile 1", -5.0, 60.0), ("Hostile 2", 5.0, 65.0), ("Hostile 3", -3.0, 60.0 + L), ("Hostile 4", 3.0, 65.0 + L),
             ("Hostile 5", -5.0, 60.0 + 2 * L), ("Hostile 6", 5.0, 65.0 + 2 * L)]
    men = [{"name": n, "lat": lat, "ahead": ahead} for n, lat, ahead in pairs]
    men.append({"name": "Friendly Medic", "lat": 14.0, "ahead": 40.0, "force": "Friend"})   # a SOLDIER (TKB 2017, inert, holds) on the trainee's side: ⚠ MEASURED - a civilian-class man on that side threw under HROT_READ_CHECK=1 (the hostiles judge him; his Demeanour is added lazily, so it is not in the last-tick view)
    return men


def g4b_stop_time(H, moves, k):
    """When the body has STOPPED after move k (the nominal trace: first instant after its start with speed 0 once it has moved)."""
    tr = H.trace(moves, 120.0)
    t0, moved = moves[k][0], False
    for t, v in tr:
        if t < t0: continue
        if v > 0.5: moved = True
        if moved and v < 0.01: return t
    raise ValueError("the body never stopped")


def g4b_timeline():
    """The scripted timeline (attempt seconds), DERIVED from the body's motion (derive-hr-lag.py trace): two rounds at the first point (11.05 s: the -nogo twin's friendly aim sits 1.0 s before the first aim, so the timelines are one),
    a run, two rounds once he has stopped (+ G4B_SETTLE), a run, two rounds. Returns (presses, moves)."""
    H = _derive_hr()
    L = G4B_LEG_M
    presses = [11.05, 12.45]
    moves = [(G4B_RUN1, "run", L)]
    stop1 = g4b_stop_time(H, moves, 0)
    p3 = round(stop1 + G4B_SETTLE + G4_STEADY, 2)
    presses += [p3, round(p3 + G4_GAP, 2)]
    t_run2 = round(presses[-1] + 0.6, 2)
    moves.append((t_run2, "run", 2 * L))
    stop2 = g4b_stop_time(H, moves, 1)
    p5 = round(stop2 + G4B_SETTLE + G4_STEADY, 2)
    presses += [p5, round(p5 + G4_GAP, 2)]
    return presses, moves


def g4b_shots(sweep):
    seq = [("Hostile 1", "torso"), ("Hostile 2", "head"), ("Hostile 3", "head"), ("Hostile 4", "torso"), ("Hostile 5", "torso"), ("Hostile 6", "head")]
    presses, _ = g4b_timeline()
    shots = []
    for k, ((who, kind), t) in enumerate(zip(seq, presses)):
        # ⚠ MEASURED (G-4b): after a RUN the head aim (the plane's top edge, 600 mm) may land on the neck or the torso - round 6 hit Hostile 6, not on the head. The rounds fired after a run assert a hit on him (any zone); the
        #   first pair, fired from a standing start, keep the head / torso zone rows (no movement can have shaken them).
        part = "Head" if kind == "head" else None
        rows = g4_hit(part) if k < 2 else g4_hit(any_zone=True)
        shots.append({"who": who, "what": kind, "kind": kind, "off": G4_ZONE[kind], "rows": rows, "press": t, "aim": round(t - G4_STEADY, 2)})
    return seq, shots


ROUND_AFTER_PRESS = 0.1   # ⭐ CE-3558 — a round's record lands this long after its press (editor: aim 2 = round 1+0.25 is press 1+0.35)


def g4b_extra_do(sweep):
    presses, moves = g4b_timeline()
    y0 = 40.0
    # ⭐ CE-3558 — each RUN waits on the round before it (the record lands ~ROUND_AFTER_PRESS after its press), never a fixed attempt time: 📌 measured
    #   5/5 on the split — the round records and the presses arrive ~0.6 s later there, so press 2 / press 4 landed AFTER a fixed-time run had started
    #   and the rounds flew from a running body (rounds 2 and 4: no hit). The offsets are the editor timeline's own, so the editor run is unchanged.
    r2, r4 = presses[1] + ROUND_AFTER_PRESS, presses[3] + ROUND_AFTER_PRESS
    #   "at" stays the editor's attempt time (the rows are sorted by it); "_at" is the anchored time g4_host writes once the series is anchored
    do = [{"name": "run 1", "at": moves[0][0], "_at": at_from("round 2", moves[0][0] - r2), "body": {"station": 1, "walk": [EYE[0], y0 + moves[0][2]], "gait": "run"}},
          {"name": "mag out", "at": 16.0, "_at": at_from("run 1", 16.0 - moves[0][0]), "replica": {"id": "R-V01", "press": "MAG"}},      # a reload ON THE MOVE: the magazine out ...
          {"name": "mag in", "at": 17.5, "_at": at_from("run 1", 17.5 - moves[0][0]), "replica": {"id": "R-V01", "press": "MAG"}},       # ... and in again, while running
          {"name": "run 2", "at": moves[1][0], "_at": at_from("round 4", moves[1][0] - r4), "body": {"station": 1, "walk": [EYE[0], y0 + moves[1][2]], "gait": "run"}}]
    if sweep:
        do.append({"name": "lay on the friendly", "at": G4B_SWEEP_AIM, "control": {"station": 1, "aim": {"at": "Friendly Medic", "offsetMm": [0, G4_TORSO_MM]}}})
    return do


def g4b_hr_band():
    """The belt's highest value over the run, DERIVED: the motion trace (two 60 m runs at the soldier's top speed, accelerating at 4 m/s^2) through the speed term and the 15 s lag (derive-hr-lag.py), over the motion's uncertainty."""
    H = _derive_hr()
    _, moves = g4b_timeline()
    return H.belt_max(moves, 60.0)


def g4b_stress_course(name, what, kind, library):
    g4_course(name, "a" if name == "mk-stress" else "b", what, g4b_men(), library, kind=kind)


def g4b_host(name, sweep, rehearsal):
    H = _derive_hr()
    seq, shots = g4b_shots(sweep)
    men = g4b_men()
    lo, hi = g4b_hr_band()
    enemies = [m["name"] for m in men if m.get("hostile", True) and m.get("force") != "Friend"]
    ev = g4_evidence([(w, k) for w, k in seq], enemies)
    step = "M-11" if rehearsal else "M-10"
    extra = []
    extra += g4_band(f"hits per enemy: a hit on each of the 6 hostiles = {ev['hpe']:.3f}", ind_p("hitsPerEnemy"), ev["hpe"], 0.01)
    # the heart rate: the HIGHEST value of the belt over the run - DERIVED by derive-hr-lag.py: rest 70, running target 150 (70 + 80 x min(6/5, 1)), tau 15 s, two 60 m runs at the soldier's 6 m/s top
    extra += [{"name": f"heart rate (max): {lo:.1f} to {hi:.1f} bpm - the two runs through the 15 s lag (rest 70, running target 150)", "on": "training", "path": ind_p("heartRate", "value"), "op": ">=", "value": round(lo - 0.5, 1), "atEnd": True},
              {"name": f"heart rate (max): at most {hi + 0.5:.1f} bpm", "on": "training", "path": ind_p("heartRate", "value"), "op": "<=", "value": round(hi + 0.5, 1), "atEnd": True}]
    if sweep:
        t = 2 / 64
        extra += [{"name": "muzzle safety: the bore lay on the friendly for 1.0 s (the lay row to the first aim) - at least 1.0 s less two ticks of sampling", "on": "training", "path": ind_p("muzzleSafety", "value"), "op": ">=", "value": round(1.0 - t, 3), "atEnd": True},
                  {"name": "muzzle safety: at most 1.0 s plus two ticks", "on": "training", "path": ind_p("muzzleSafety", "value"), "op": "<=", "value": round(1.0 + t, 3), "atEnd": True},
                  {"name": "the verdict: NO-GO (the required muzzle-safety indicator failed, whatever the hits)", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "op": "==", "value": "noGo", "atEnd": True}]
    else:
        extra += [{"name": "muzzle safety: the bore never touched the friendly = 0", "on": "training", "path": ind_p("muzzleSafety", "value"), "op": "==", "value": 0, "atEnd": True}]
        if rehearsal:
            extra += [{"name": "the verdict: GO (every hostile hit, no friendly swept, no civilian hit)", "on": "training", "path": "trainee(dev-trainee-1).lastAttempt.outcome", "op": "==", "value": "go", "atEnd": True}]
    extra += [{"name": "no-shoot hits: none = 0", "on": "training", "path": ind_p("noShootHits", "value"), "op": "==", "value": 0, "atEnd": True}] if rehearsal else []
    extra += [{"name": "one reload on the move: the rifle counted one magazine inserted", "on": "field", "who": "trainee:ci/device:1", "memory": "RifleState", "field": "Reloads", "op": "==", "value": 1, "after": "c1 halt"}]
    extra += g4_figure_rows([m for m in men if m.get("force") != "Friend"])   # the friendly is on the trainee's side: he gets NO engagement row (a row is made for a target only)
    scenario_name = "mk-combat-check-nogo" if (rehearsal and sweep) else "mk-combat-check" if rehearsal else "mk-stress"
    course = "mk-combat-check" if rehearsal else "mk-stress"
    if not (rehearsal and sweep):
        g4b_stress_course(course,
            (f"What: {step} {'Combat check (a REHEARSAL)' if rehearsal else 'Stress course'} (G-4b, CE-4810 part b; marksmanship design section 28): six unarmed hostile men (TKB 2017) stand in three pairs at 60 and 65 m from each of three firing points 60 m apart along the lane, "
             "and a friendly (TKB 2017, inert, on the trainee's side: no engagement row is made for him - a row is made for a target only - and he is the man the muzzle must not sweep) stands 14 m off the lane at 40 m (42 m from the first firing point: inside the 50 m the muzzle check watches). The trainee RUNS to each point (the scripted station's body row with gait run: the soldier's top speed 6 m/s). "
             f"The site MemberEvaluation inserts macros/evaluation/{'marksmanship-combat' if rehearsal else 'marksmanship-stress'}. Judge: nobody moves."),
            "rehearsal" if rehearsal else "training", f"macros/evaluation/{'marksmanship-combat' if rehearsal else 'marksmanship-stress'}")
    d = (f"What: {step} {'Combat check, a REHEARSAL' if rehearsal else 'Stress course'} as an EPISODE (G-4b, CE-4810 part b; marksmanship design section 28){', the NO-GO run' if sweep else ''}: the dev trainee is checked in at desk-01 with the rifle R-V01 AND the heart-rate belt HR-V01 (a FAKE belt: "
         "its value is derived from his speed and stress through a 15 s first-order lag); at 8 s courses/" + course + " starts at '@Lane1'. He fires two rounds at each of three firing points (head or torso, hits), RUNS 60 m between them at the soldier's top speed 6 m/s and RELOADS on the move (the magazine out at 16 s, in at 17.5 s). "
         + (f"First, still on SAFE, he lays the rifle on the friendly for 1.0 s (9.0 s to the first aim at 10.0 s): the bore sweeps a friend. " if sweep else "The bore never touches the friendly. ")
         + f"Judge: hits per enemy {ev['hpe']:.1f}; the belt's highest value {lo:.1f} to {hi:.1f} bpm (DERIVED, scripts/derive-hr-lag.py: the body's motion trace through the speed term, running target 150, and the 15 s lag from rest 70); "
         + ("muzzle safety 1.0 s (+/- two ticks) and so the verdict NO-GO - the required indicator fails whatever the hits. " if sweep else "muzzle safety 0 s" + ("; verdict GO. " if rehearsal else ". "))
         + f"Check: scripts/scenario-regression.sh {scenario_name}")
    g4_host(scenario_name, REHEARSAL if rehearsal else SCN_TRAINING, "rehearsal" if rehearsal else "training", 3, course, step, d, shots, men,
            f"{step}: three firing points, a run between, a reload on the move{', a friendly swept for 1 s' if sweep else ''}.", release=rehearsal, time_limit=150 if rehearsal else 1800,
            expect_extra=extra, extra_do=g4b_extra_do(sweep), replicas=["R-V01", "HR-V01"])


def g4b_eval():
    hr = ("HeartRate", "Heart rate (max)", "HeartRate", 120, False, False, "marksmanship.composure", "stopwatch", "bpm", 90, 160, {"aspect": "max"})
    ms_shown = ("MuzzleSafety", "Muzzle safety", "MuzzleSafety", 0, False, False, "marksmanship.safety", "ban", "s", 0, 1)
    ms_req = ("MuzzleSafety", "Muzzle safety", "MuzzleSafety", 0, True, True, "marksmanship.safety", "ban", "s", 0, 1)
    g4_eval("marksmanship-stress",
            "What: the evaluation of M-10 Stress course (G-4b, CE-4810 part b): hits per enemy (scored, target 1); shown: the heart rate (the highest value of the trainee's belt), the muzzle safety (seconds his bore swept a friendly) and the time to first hit. Judge: GO iff the scored mean reaches 0.5.",
            [("HitsPerEnemy", "Hits per enemy", "HitsPerEnemy", 1, True, False, "marksmanship.accuracy", "bullseye", "hits", 1, 0), hr, ms_shown,
             ("TimeToFirstHit", "Time to first hit", "TimeToFirstHit", 3, False, False, "marksmanship.speed", "stopwatch", "s", 3, 12)])
    g4_eval("marksmanship-combat",
            "What: the evaluation of M-11 Combat check (G-4b, CE-4810 part b): hits per enemy (scored, target 1), no-shoot hits and MUZZLE SAFETY (each scored AND required: target 0, a civilian hit or a friend swept is NO-GO); shown: the heart rate (highest value) and the time to first hit. Judge: GO iff nothing required failed and the scored mean reaches 0.5.",
            [("HitsPerEnemy", "Hits per enemy", "HitsPerEnemy", 1, True, False, "marksmanship.accuracy", "bullseye", "hits", 1, 0),
             ("NoShootHits", "No-shoot hits", "NoShootHits", 0, True, True, "marksmanship.accuracy", "ban", "hits", 0, 1), ms_req, hr,
             ("TimeToFirstHit", "Time to first hit", "TimeToFirstHit", 3, False, False, "marksmanship.speed", "stopwatch", "s", 3, 12)])


FIRE_AT = 80.0          # ⭐ CE-3557 — the gunner's order: the trainee has stood still since ~69 s
FIRST_MISS_MAX = 4.0    # the first near miss within this many s of the order (the gunner turns and lays, then the round's ~0.1 s flight)


def g4b_belt():
    """dv-heartrate-fake (scenarios/tests): the FAKE belt end to end - a man at rest, then WALKING, then RUNNING (the "under fire" phase of section 28 is NOT built - CE-3557): the value the belt shows (HeartRateState.Bpm, a field cue) follows the DERIVED
    first-order lag through the body's motion trace (derive-hr-lag.py)."""
    H = _derive_hr()
    O = (EYE[0], 40.0)
    moves = [(12.0, "walk", 45.0), (45.0, "run", 105.0), (62.0, "walk", 115.0)]   # relative to the start (y 40): a 45 m walk, a 60 m run, a 10 m walk to the standing place
    sc = host_scenario("", [("Lane1", "Start", O)], kind="training", level=1)
    do = [d for d in station_rows([(1, "desk-01", "dev-trainee-1", "DEV-001", "R-V01")]) if d["name"] not in ("history 1", "single")]
    for r in do:
        if r["name"] == "ci": r["training"]["checkIn"]["replicas"] = ["R-V01", "HR-V01"]
    for k, (t, gait, y) in enumerate(moves, start=1):
        do.append({"name": ("walk " if gait == "walk" else "run ") + str(k), "at": t, "body": {"station": 1, "walk": [O[0], O[1] + y], "gait": gait}})
    # ⭐ CE-3557 — the UNDER-FIRE phase: a Hostile automatic rifleman (TKB 2009, InertSop: he answers nothing) 100 m north of the standing place and 2 m to
    #   its west is ordered at FIRE_AT to fire 22 rounds 1.3 s apart (the ts-fire-discipline shooter) at a point 50 m SOUTH of the trainee, 4 m up: every
    #   round's line passes 2 m beside him (inside NearMissRadius 3 m — a near miss is judged on the ground plane) and about 1.4 m over his head (no hit).
    #   📌 the first probe aimed 10 m beside him: outside the 3 m radius, so no near miss — that, not a possessed-man defect, kept his Stress at 0.
    stand = (O[0], O[1] + moves[-1][2])
    gun_x = stand[0] - 2.0
    sc["entities"][guid(60)] = {"SimTransform": {"Position": [gun_x, stand[1] + 100.0, 0], "Rotation": [0, 0, -0.7071068, 0.7071068]},
                                "Health": {"Current": 100000, "Max": 100000}, "TkbIdentity": {"TkbType": 2009},
                                "EntityInfo": {"Name": "Gunner", "ForceId": "Hostile"}, "TargetMemory": {"Entries": []},
                                "Sop": {"Name": "InertSop", "Params": {}, "Origin": "Superior"}}
    do.append({"name": "fire", "at": FIRE_AT, "order": {"who": "Gunner", "kind": "behavior", "behavior": "FireAtPoint",
               "params": {"x": gun_x, "y": stand[1] - 50.0, "z": 4, "mount": 0, "rounds": 22, "cooldownSeconds": 1.3}}})
    do.sort(key=lambda r: r["at"])
    tgt = H.walk_target()
    tol = 0.05 * 24.0   # the design's tolerance on the first-order step response: 63 % +/- 5 % of the step
    def band(name, t, after, before, what):
        lo, hi = H.belt_band(moves, t)
        return [{"name": f"{name}: {what} {lo:.1f} to {hi:.1f} bpm", "on": "field", "who": "trainee:ci/device:2", "memory": "HeartRateState", "field": "Bpm", "op": ">=", "value": round(lo, 2), "after": after, "before": before},
                {"name": f"{name}: at most {hi:.1f} bpm", "on": "field", "who": "trainee:ci/device:2", "memory": "HeartRateState", "field": "Bpm", "op": "<=", "value": round(hi, 2), "after": after, "before": before}]
    ex = [{"name": "the check-in is accepted", "on": "training", "path": "refusal(ci).code", "op": "==", "value": None, "after": "ci", "atEnd": True}]
    ex += [{"name": f"at rest the belt reads the resting rate {H.REST:g} bpm (a fake starts at its target)", "on": "field", "who": "trainee:ci/device:2", "memory": "HeartRateState", "field": "Bpm", "op": ">=", "value": H.REST - 0.5, "after": "viewed+1", "before": "walk 1"},
           {"name": "at rest: and not above it", "on": "field", "who": "trainee:ci/device:2", "memory": "HeartRateState", "field": "Bpm", "op": "<=", "value": H.REST + 0.5, "after": "viewed+1", "before": "walk 1"}]
    ex += band("walking, 15 s in (t = tau: 63.2 % of the 24 bpm step)", 27.0, "walk 1+14.5", "walk 1+15.5", "derived")
    ex += band("walking, 28 s in", 40.0, "walk 1+27.5", "walk 1+28.5", "derived")
    ex += band("running, 8 s in (the target 150 at the soldier's 6 m/s)", 53.0, "run 2+7.5", "run 2+8.5", "derived")
    ex += band("standing again, 12 s after the walk ends (the walk's 12 s)", 74.0, "walk 3+11.5", "walk 3+12.5", "derived")
    # ⭐ CE-3557 — UNDER FIRE (DERIVED, derive-hr-lag.py): Level rises at least at the floor rate (the most shielded man, alone: 0.005 / s) from the
    #   first near miss; the belt then sits at least belt_gain_floor(t) over its no-stress value, whose LOW bound falls while he stands (it decays to 70),
    #   so the low bound at the latest time the row can fall at is a safe floor
    ex += [{"name": "under fire: the gunner's rounds pass within 3 m - the trainee's Stress.LastFireAt is set (the near miss reached him)", "on": "field", "who": "trainee:ci", "path": "Stress.LastFireAt", "op": ">", "value": 0, "after": "fire"}]
    for k in (10.0, 20.0):
        lvl = H.level_floor(k)
        lo_ns, _ = H.belt_band(moves, FIRE_AT + FIRST_MISS_MAX + k + 1.0, t_end=FIRE_AT + FIRST_MISS_MAX + k + 2.0)
        gain = H.belt_gain_floor(k)
        ex += [{"name": f"under fire, {k:g} s after the first near miss: Stress.Level at least {lvl:.3f} (the floor rate 0.005 / s)", "on": "field", "who": "trainee:ci", "path": "Stress.Level", "op": ">=", "value": round(lvl - 0.002, 3), "after": f"under fire+{k:g}", "before": f"under fire+{k + 1:g}"},
               {"name": f"under fire, {k:g} s in: the belt at least {lo_ns + gain:.1f} bpm (its no-stress low {lo_ns:.1f} + the stress floor's {gain:.2f})", "on": "field", "who": "trainee:ci/device:2", "memory": "HeartRateState", "field": "Bpm", "op": ">=", "value": round(lo_ns + gain - 0.3, 2), "after": f"under fire+{k:g}", "before": f"under fire+{k + 1:g}"}]
    d = ("What: the heart-rate belt's FAKE source end to end (G-4b, CE-4810 part b; marksmanship design section 28 G4b-2): the dev trainee is checked in at desk-01 with the rifle R-V01 and the belt HR-V01 (params source Fake); he stands for 12 s, WALKS 45 m north (the scripted body row, 1.5 m/s), RUNS 60 m (the same row with gait run: the soldier's 6 m/s) and walks 10 m to a standing place. "
         "DERIVED (scripts/derive-hr-lag.py: target = rest 70 + exertion 80 x min(speed / 5, 1) + stress gain 50 x Stress.Level, Level 0 here; first-order lag tau 15 s on sim time; the speed from the body's own motion - acceleration 4 m/s^2, top speed 6 m/s, scripted arrival 0.9 m - over its uncertainty; an independent Euler integration agrees with the closed form to 0.1 bpm). "
         "Judge: the belt's value (the field cue HeartRateState.Bpm of the trainee's second device) is the resting 70 before the walk and within the printed bands at 15 s and 28 s of the walk (the 15 s one is 63.2 % of the step), 8 s into the run and 12 s after it ends. "
         "UNDER FIRE (CE-3557): at 80 s a Hostile gunner 100 m north (InertSop) fires 22 rounds 1.3 s apart whose line passes 2 m beside him, about 1.4 m over his head - inside the 3 m near-miss radius, never a hit; his Stress.LastFireAt is set, Stress.Level rises at least at the derived floor rate (0.005 / s, the most shielded man, alone) and the belt sits at least the derived stress gain over its no-stress value, 10 s and 20 s after the first near miss. "
         "Check: scripts/scenario-regression.sh dv-heartrate-fake")
    sc["header"]["description"] = d
    ch = {"$doc": "docs/designs/training/DESIGN_Marksmanship_Training.md section 28 - dv-heartrate-fake (G-4b, CE-4810 part b). The expected curve is DERIVED by scripts/derive-hr-lag.py (printed there, with the Euler cross-check). Generated by scripts/gen-marksmanship-scenarios.py. Live (the station flow needs Live); no golden.",
          "runFor": FIRE_AT + FIRST_MISS_MAX + 24.0, "live": True, "do": do, "expect": ex, "later": [],
          "anchors": {"under fire": {"on": "field", "who": "trainee:ci", "path": "Stress.LastFireAt", "op": ">", "value": 0}}}
    d_out = os.path.join(ROOT, "dv-heartrate-fake")
    os.makedirs(d_out, exist_ok=True)
    for fn, obj in (("scenario.json", sc), ("checks.json", ch)):
        with open(os.path.join(d_out, fn), "w", encoding="utf-8") as f:
            json.dump(obj, f, indent=2, ensure_ascii=False); f.write("\n")
    print("wrote", d_out)


def g4b_plan():
    """M-10 and M-11 join part p3 of the plan mk-basic (after M-9)."""
    p = os.path.join(PLANS, "mk-basic.json")
    plan = json.load(open(p, encoding="utf-8"))
    p3 = next(x for x in plan["parts"] if x["id"] == "p3")
    have = [x["id"] for x in p3["steps"]]
    epi = lambda course, host: {"scenario": None, "episode": course, "host": host, "args": None}
    if "M-10" not in have:
        p3["steps"].append({"id": "M-10", "scenario": None, "run": epi("courses/mk-stress", "training/marksmanship/mk-stress"), "unlock": {"always": True}})
    if "M-11" not in have:
        p3["steps"].append({"id": "M-11", "scenario": None, "run": epi("courses/mk-combat-check", "rehearsal/marksmanship/mk-combat-check"),
                            "unlock": {"anyOf": [{"proficiency": {"skillsOf": "M-10", "atLeast": "ready"}}, {"released": True}]}})
    write_json(p, plan, newline=False)


def g4b_main():
    g4b_eval()
    g4b_host("mk-stress", False, False)
    g4b_host("mk-combat-check", False, True)
    g4b_host("mk-combat-check-nogo", True, True)
    g4b_belt()
    g4b_plan()



def g4a_main():
    D = _derive()
    g4_movers(D)
    g4_noshoot(D)
    g4_advanced(D, False)
    g4_advanced(D, True)
    g4_wind(D, True)
    g4_wind(D, False)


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
    engage_main()
    ch3b_m3()
    ch3b_positions()
    ch3b_plan()
    ch3b_plan_tests()
    g4a_main()
    g4b_main()


main()
