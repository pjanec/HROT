#!/usr/bin/env python3
"""CE-19000 / CE-19004 (docs/designs/air-show/DESIGN_Air_Show.md) - writes the air-show scenarios scenarios/demos/air/as-*.

The terrain is `airfield` (ground 100 m along runway 1, y 1100); the crowd stands at x 3400. Figures and smoke are fields of the route's waypoints. Deterministic: run it after a change here.
"""
import json, math, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MB339, ROUTE, Y, CROWD = 419, 8802, 1100, 3400
PULL = round(0.7071 * 165 * 165 / (5 * 9.81))   # a heart's tip is this far past its waypoint (DisplayFigures.HeartPullM)
WHITE, RED, GREEN = "#FFFFFF", "#D0202A", "#009246"


def gid(scn, k):
    return f"a5{scn:06x}-0000-4000-8000-{k:012x}"


def rgba(c):
    return int(c[1:] + "FF", 16)


def wp(x, z, y=Y, speed=165, figure=None, size=0, angle=0, smoke=None, color=None):
    w = {"X": x, "Y": y, "Z": z, "TargetSpeed": speed}
    if figure: w["Figure"] = figure
    if size: w["FigureSizeM"] = size
    if angle: w["FigureAngleDeg"] = angle
    if smoke is not None: w["Smoke"] = "On" if smoke else "Off"
    if color: w["SmokeColor"] = color
    return w


def route(name, points, loop=False):
    return {"SimTransform": {"Position": [points[0]["X"], points[0]["Y"], 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": ROUTE},
            "EntityInfo": {"Name": name, "ForceId": "Neutral"}, "RoutePlan": {"Waypoints": points, "IsLoop": loop}}


def jet(name, pos, follows, slot=None, own=WHITE):
    e = {"SimTransform": {"Position": list(pos), "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": MB339}, "EntityInfo": {"Name": name, "ForceId": "Neutral"},
         "SimVelocity": {"Linear": [165, 0, 0]}, "Health": {"Current": 250, "Max": 250}, "DisplaySmoke": {"On": 0, "Rgba": 0, "OwnRgba": rgba(own), "Since": 0},
         "Behavior": {"Name": "FollowRoute", "Params": {"routeEntityId": follows, "Speed": 165}, "Origin": "Superior"}}
    if slot: e["DisplaySlot"] = {"BackM": slot[0], "LeftM": slot[1], "UpM": slot[2]}
    return e


def also(path, op, value):
    return {"path": path, "op": op, "value": value}


def field(who, path, op, value, **kw):
    return {"on": "field", "who": who, "path": path, "op": op, "value": value, **kw}


X, Z = "SimTransform.Position.0", "SimTransform.Position.2"
# upside down flying east or west: turned half a circle about its own left (y) or, heading west, about its nose line (x)
OVER = [also("SimTransform.Rotation.2", ">", -0.12), also("SimTransform.Rotation.2", "<", 0.12), also("SimTransform.Rotation.3", ">", -0.12), also("SimTransform.Rotation.3", "<", 0.12)]

# flying west with the wings upright: half way between level and upside down
ON_EDGE = [also("SimTransform.Rotation.0", ">", -0.12), also("SimTransform.Rotation.0", "<", 0.12), also("SimTransform.Rotation.3", ">", -0.12), also("SimTransform.Rotation.3", "<", 0.12),
           also("SimTransform.Rotation.2", ">", -0.8), also("SimTransform.Rotation.2", "<", 0.8)]


def realism(who):
    return [{"name": f"R {who} is never lost", "never": field(who, "Health.Current", "<=", 0)},
            {"name": f"R {who} is never lower than 100 m over the field", "never": field(who, Z, "<", 200)}]


def write(name, description, entities, checks):
    d = os.path.join(ROOT, "scenarios", "demos", "air", name)
    os.makedirs(d, exist_ok=True)
    header = {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "airfield", "description": description}
    for fn, doc in (("scenario.json", {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1}, "header": header, "entities": entities}), ("checks.json", checks)):
        with open(os.path.join(d, fn), "w", newline="\n") as f:
            json.dump(doc, f, indent=2); f.write("\n")


def solo():
    scn = 0x501
    way = [wp(-1600, 500),   # 3 km ahead of where it starts: on a cluster its orders take seconds to reach it, and a first waypoint already passed costs a full circle
           wp(CROWD, 500, figure="Loop", size=1000, smoke=True, color=WHITE),
           wp(5000, 500, figure="AileronRoll", smoke=True, color=RED),
           wp(7500, 500, figure="HalfCuban", size=1000, smoke=True, color=GREEN),
           wp(5000, 500, smoke=False),
           wp(CROWD + 300, 500, figure="KnifeEdge", size=600),
           wp(0, 500, figure="Immelmann", size=1000, smoke=True, color=RED),
           wp(1500, 1650, speed=115, smoke=False),
           wp(3000, 1900, speed=115, figure="Inverted", size=600),
           wp(5600, 1900, speed=115, figure="SplitS", size=1300, smoke=True, color=WHITE),
           wp(CROWD + 400, 600, figure="BarrelRoll", smoke=True, color=GREEN),
           wp(0, 500, smoke=False),
           wp(-2000, 500)]
    def coloured(what, c, lo, hi, *more, before):
        return {"name": f"F {what}", **field("Solo", "DisplaySmoke.Rgba", "==", rgba(c), also=[also("DisplaySmoke.On", "==", 1), also(X, ">", lo), also(X, "<", hi), *more]), "before": before}
    checks = {"$doc": "docs/designs/air-show/DESIGN_Air_Show.md; CE-19000 / 19001 / 19003. Realism rows strict (R-3130).", "runFor": 330, "golden": False, "expect": [
        {"name": "F the LOOP: upside down 1 000 m above its entry, over the crowd, in white smoke",
         **field("Solo", Z, ">", 1480, also=[*OVER, also(X, ">", CROWD - 150), also(X, "<", CROWD + 150), also("DisplaySmoke.On", "==", 1), also("DisplaySmoke.Rgba", "==", rgba(WHITE))]), "before": 105},
        coloured("the aileron roll in red", RED, 5000, 5600, before=125),
        coloured("the half Cuban eight in green, high", GREEN, 5000, 8100, also(Z, ">", 1300), before=155),
        {"name": "F smoke off for the knife edge", **field("Solo", "DisplaySmoke.On", "==", 0, also=[also(X, ">", 3000), also(X, "<", 3700), also("SimVelocity.Linear.0", "<", -100)]), "before": 185},
        {"name": "F on EDGE: a wing straight up, level flight", **field("Solo", "SimVelocity.Linear.2", "<", 5, also=[also("SimVelocity.Linear.2", ">", -5), also(X, ">", 3000), also(X, "<", 3700), also("SimVelocity.Linear.0", "<", -100), *ON_EDGE]), "before": 185},
        coloured("the half loop with a roll out on top, in red, away to the east", RED, -700, 1600, also(Z, ">", 1450), also("SimVelocity.Linear.0", ">", 40), before=215),
        {"name": "F INVERTED level flight over the crowd", **field("Solo", Z, ">", 1880, also=[*[{**o, "value": o["value"]} for o in OVER], also(X, ">", 3000), also(X, "<", 3900)]), "before": 245},
        coloured("the split-S down to 500 m over the field, in white, heading west", WHITE, CROWD, 6000, also(Z, "<", 620), also("SimVelocity.Linear.0", "<", -100), before=280),
        coloured("the barrel roll in green", GREEN, 2000, CROWD + 400, also("SimVelocity.Linear.0", "<", -80), before=295),
        {"name": "F the smoke is off at the end", **field("Solo", "DisplaySmoke.On", "==", 0, also=[also(X, "<", 0), also("SimVelocity.Linear.0", "<", -80)]), "after": "F the barrel roll in green", "before": 330},
        {"name": "R no smoke before the show", "never": field("Solo", "DisplaySmoke.On", "==", 1, also=[also(X, "<", -1100), also("SimVelocity.Linear.0", ">", 0)])},
        {"name": "R it never flies slower than it can", "never": field("Solo", "FlightState.Airborne", "==", 0)},
        *realism("Solo")]}
    write("as-solo", "What: ONE MB-339 of the display team flies a programme along a drawn route whose waypoints name the figures and the smoke: a loop over the crowd (white), an aileron roll (red), a half Cuban eight (green), a pass on edge, a half loop with a "
          "roll out on top (red), a pass upside down, a split-S down (white) and a barrel roll (green). Judge: every figure is where the route puts it and looks like itself - nose along its flight, wings turning smoothly, slower at the top than at the bottom; the smoke "
          "changes colour at the waypoints and is off between; never under 100 m, never lost.",
          {gid(scn, 1): jet("Solo", (-4600, Y, 500), gid(scn, 2)), gid(scn, 2): route("Solo programme", way)}, checks)


def flight(scn, name, items):
    """The display flight: its mission plan is the programme, item after item. An item = (routes, formation, spacing)."""
    tasks = [{"taskId": gid(scn, 0xf01 + k), "executingEngine": "", "behaviorName": "AirDisplay",
              "behaviorParams": {"Routes": routes, "Formation": formation, "Spacing": spacing}, "triggers": [{"type": "BehaviorFinished", "params": ""}]}
             for k, (routes, formation, spacing) in enumerate(items)]
    return {"SimTransform": {"Position": [CROWD, Y - 100, 100], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": 307}, "EntityInfo": {"Name": name, "ForceId": "Neutral"},
            "MissionPlan": {"PlanData": {"activeTaskId": "00000000-0000-0000-0000-000000000000", "tasks": tasks}}}


def member(scn, k, name, pos, own):
    e = jet(name, pos, None, own=own)
    del e["Behavior"]
    e["UnitSubordinate"] = {"CommanderGuid": gid(scn, 1), "Designation": "Wingman"}
    return gid(scn, 0x10 + k), e


def close(m, a="*jet", b="*jet", **kw):
    return {"on": "close", "who": a, "from": b, "m": m, **kw}


def team_rows(n, together):
    """R the aircraft never come within 9 m of each other (their spans are 10.9 m, wings overlapped only fore and aft); in formation nobody strays."""
    rows = [{"name": "R no two aircraft closer than 9 m", "never": close(9)}]
    for k in range(1, n + 1): rows += realism(f"Pan {k} jet")
    return rows


def trio():
    """as-trio: arrival and loop in a V, then a barrel roll one behind the other, then a half Cuban side by side and the last pass."""
    scn = 0x502
    a = [wp(-1000, 500), wp(1800, 500, smoke=True), wp(CROWD, 500, figure="Loop", size=1000), wp(6000, 500, smoke=False), wp(7000, 500)]
    b = [wp(6000, 600), wp(4600, 600, smoke=True), wp(CROWD + 700, 600, figure="BarrelRoll"), wp(1000, 600, smoke=False), wp(0, 600)]
    c = [wp(0, 450), wp(2000, 450, smoke=True), wp(5200, 450, figure="HalfCuban", size=1000), wp(500, 450, smoke=False), wp(-500, 450)]
    ents = {gid(scn, 1): flight(scn, "Pan flight", [([gid(scn, 0x21)], "Vic", 16), ([gid(scn, 0x22)], "Trail", 25), ([gid(scn, 0x23)], "Abreast", 18)])}
    for k, (own, dx, dy) in enumerate(((WHITE, 0, 0), (GREEN, -16, 16), (RED, -16, -16))):
        g, e = member(scn, k, f"Pan {k + 1} jet", (-5000 + dx, Y + dy, 500), own); ents[g] = e
    for k, way in enumerate((a, b, c)): ents[gid(scn, 0x21 + k)] = route(("Loop in a V", "Barrel roll in trail", "Half Cuban abreast")[k], way)
    lit = lambda k, c: {"name": f"F aircraft {k} smokes in its own colour on the run-in", **field(f"Pan {k} jet", "DisplaySmoke.Rgba", "==", rgba(c), also=[also("DisplaySmoke.On", "==", 1), also(X, ">", 1800), also(X, "<", 3400)]), "before": 80}
    top = lambda k: {"name": f"F aircraft {k} over the top of the loop, upside down, in formation", **field(f"Pan {k} jet", Z, ">", 1440, also=OVER), "before": 100}
    checks = {"$doc": "docs/designs/air-show/DESIGN_Air_Show.md; CE-19004 (S-6 of unreal-ig's note). Realism rows strict (R-3130).", "runFor": 480, "golden": False, "expect": [
        lit(1, WHITE), lit(2, GREEN), lit(3, RED), top(1), top(2), top(3),
        {"name": "F the V holds over the top of the loop: 22.6 m from the leader", **close(24, "Pan 2 jet", "Pan 1 jet"), "after": "F aircraft 1 over the top of the loop, upside down, in formation", "before": 110},
        {"name": "F smoke off after the loop", **field("Pan 1 jet", "DisplaySmoke.On", "==", 0, also=[also(X, ">", 6000)]), "before": 130},
        {"name": "F item 2: the barrel roll, heading west, smoke on", **field("Pan 3 jet", "DisplaySmoke.On", "==", 1, also=[also("SimVelocity.Linear.0", "<", -80), also(X, "<", CROWD + 700), also(X, ">", 2000), also("SimTransform.Position.2", ">", 600)]), "after": "F smoke off after the loop", "before": 260},
        {"name": "F item 3: the half Cuban, side by side", **field("Pan 2 jet", Z, ">", 1400, also=[also(X, ">", 4000)]), "after": "F item 2: the barrel roll, heading west, smoke on", "before": 470},
        *team_rows(3, 60)]}
    write("as-trio", "What: THREE MB-339s fly a small display under one commander (its mission plan is the programme): in from the west in a V and a loop over the crowd, back in a line one behind the other through a barrel roll, then side by side through a half Cuban eight. "
          "Smoke white, green and red, each aircraft its own, switched where the route says. Judge: they loop and roll as one, wings parallel, distances constant; between items they fly round to the next start like aircraft, no jumps, no collisions; the smoke starts and stops for all three at the same place.",
          ents, checks)


def show():
    """as-full-show: five aircraft; loop in a V, crossing on edge, heart, barrel roll in a diamond, burst."""
    scn = 0x503
    ents = {}
    def r(k, name, way): ents[gid(scn, k)] = route(name, way); return gid(scn, k)
    loop = r(0x21, "Loop in a V", [wp(-1000, 500), wp(1800, 500, smoke=True), wp(CROWD, 500, figure="Loop", size=1000), wp(6000, 500, smoke=False), wp(7000, 500)])
    # a pair crosses in front of the crowd on edge, belly to belly; the other three pass high above in the meantime
    def cross(k, name, side, color):   # from x = CROWD - side*4400 to CROWD, both the same length
        d = -10 * side
        return r(k, name, [wp(CROWD - side * 4400, 450, Y + d), wp(CROWD - side * 1500, 450, Y + d, smoke=True, color=color), wp(CROWD - side * 460, 450, Y + d, figure="KnifeEdge", size=690, angle=side),
                           wp(CROWD + side * 1800, 450, Y + d, smoke=False), wp(CROWD + side * 2600, 450, Y + d)])
    def high(k, off): return r(k, f"High pass {off}", [wp(CROWD - 4400, 1200, Y + 500 + 20 * off), wp(CROWD + 2600, 1200, Y + 500 + 20 * off, smoke=False)])
    x1, x2 = cross(0x31, "Crossing east", 1, GREEN), cross(0x32, "Crossing west", -1, RED)
    crossing = [x1, x2] + [high(0x33 + k, k) for k in range(3)]
    def heart(k, side):
        d = -10 * side
        return r(k, f"Heart {'east' if side > 0 else 'west'}", [wp(CROWD - side * 4400, 400, Y + d), wp(CROWD - side * PULL, 400, Y + d, figure="HalfHeart", size=1000, smoke=True, color=RED), wp(CROWD + side * 3500, 700, Y + d)])
    hearts = [heart(0x41, 1), heart(0x42, -1)] + [r(0x43 + k, f"High pass back {k}", [wp(CROWD + 4400, 2100, Y + 600 + 20 * k), wp(CROWD - 3500, 2100, Y + 600 + 20 * k, smoke=False)]) for k in range(3)]
    roll = r(0x51, "Barrel roll in a diamond", [wp(-1000, 500), wp(1200, 500, smoke=True), wp(CROWD - 700, 500, figure="BarrelRoll"), wp(6000, 500, smoke=False), wp(7000, 500)])
    burst = []
    for k, a in enumerate(BURST):
        c, s = -math.cos(math.radians(a)), -math.sin(math.radians(a))
        burst.append(r(0x61 + k, f"Burst {a}", [wp(CROWD + 4400, 450), wp(CROWD + 1500, 450, smoke=True), wp(CROWD, 450, figure="Burst", size=1000, angle=a),
                                              wp(round(CROWD - c * 2500, 1), 1500, round(Y - s * 2500, 1), smoke=False), wp(round(CROWD - c * 3300, 1), 1500, round(Y - s * 3300, 1))]))
    ents[gid(scn, 1)] = flight(scn, "Pan flight", [([loop], "Vic", 16), (crossing, "Alone", 0), (hearts, "Alone", 0), ([roll], "Diamond", 16), (burst, "Vic", 16)])
    owns = (WHITE, GREEN, RED, GREEN, RED)
    for k, (bx, ly) in enumerate(((0, 0), (16, 16), (16, -16), (32, 32), (32, -32))):
        g, e = member(scn, k, f"Pan {k + 1} jet", (-5000 - bx, Y + ly, 500), owns[k]); ents[g] = e
    F = "SimVelocity.Linear."
    checks = {"$doc": "docs/designs/air-show/DESIGN_Air_Show.md section 4; CE-19005. Realism rows strict (R-3130).", "runFor": 900, "golden": False, "expect": [
        *[{"name": f"F 1 the loop: aircraft {k} over the top, upside down", **field(f"Pan {k} jet", Z, ">", 1420, also=OVER), "before": 110} for k in range(1, 6)],
        {"name": "F 2 the crossing: two aircraft pass within 45 m, on edge, in front of the crowd", **close(45, "Pan 1 jet", "Pan 2 jet", sustained=None), "after": "F 2a east on edge", "before": 330},
        {"name": "F 2a east on edge", **field("Pan 1 jet", "DisplaySmoke.Rgba", "==", rgba(GREEN), also=[also("DisplaySmoke.On", "==", 1), also(X, ">", CROWD - 300), also(X, "<", CROWD + 300), also(F + "0", ">", 100)]), "after": 110, "before": 330},
        {"name": "F 2b west on edge", **field("Pan 2 jet", "DisplaySmoke.Rgba", "==", rgba(RED), also=[also("DisplaySmoke.On", "==", 1), also(X, ">", CROWD - 300), also(X, "<", CROWD + 300), also(F + "0", "<", -100)]), "after": 110, "before": 330},
        *[{"name": f"F 3 the heart: aircraft {k} round its lobe in red", **field(f"Pan {k} jet", Z, ">", 1300, also=[also("DisplaySmoke.On", "==", 1), also("DisplaySmoke.Rgba", "==", rgba(RED)), also(X, *(lim))]), "after": "F 2a east on edge", "before": 500}
          for k, lim in ((1, (">", CROWD + 100)), (2, ("<", CROWD - 100)))],
        {"name": "F 3 straight down into the notch, over the heart's tip", **field("Pan 1 jet", F + "2", "<", -90, also=[also(X, ">", CROWD - 40), also(X, "<", CROWD + 40), also("DisplaySmoke.On", "==", 1)]), "after": "F 3 the heart: aircraft 1 round its lobe in red", "before": 500},
        {"name": "F 4 the barrel roll in a diamond, smoke on", **field("Pan 5 jet", "DisplaySmoke.On", "==", 1, also=[also(Z, ">", 560), also(X, ">", CROWD - 700), also(X, "<", CROWD + 1500)]), "after": "F 3 straight down into the notch, over the heart's tip", "before": 680},
        *[{"name": f"F 5 the burst: aircraft {k} leaves {a} degrees round, high", **field(f"Pan {k} jet", Z, ">", 1400, also=[also("DisplaySmoke.On", "==", 1), also(ax, op, v), also(ax2, op2, v2)]), "after": "F 4 the barrel roll in a diamond, smoke on", "before": 890}
          for k, a, (ax, op, v), (ax2, op2, v2) in BURST_ROWS],
        *team_rows(5, 0)]}
    for row in checks["expect"]: row.pop("sustained", None)
    write("as-full-show", "What: FIVE MB-339s fly a whole display under one commander whose mission plan is the programme: a loop in a V; two aircraft crossing on edge in front of the crowd, green against red, while the others pass high above; a heart drawn by two; a barrel roll in a diamond; "
          "and the bomb burst - straight up together, then away in five directions. Judge: figures look like their names from the crowd (x 3400, y 1100, south of the line); the pair crosses in front of the crowd, not beside it; the two halves of the heart meet at the tip and at the notch; "
          "the burst opens evenly; between items everybody flies round to the next start in time, without jumps or near misses.", ents, checks)


# the burst starts heading west: aircraft at 0 degrees comes back east, the others turn round the vertical from there
BURST = (0, 216, 144, 288, 72)   # each to its own side, the outer ones the most: nobody crosses anybody
BURST_ROWS = []
for _k, _a in enumerate(BURST):
    _c, _s = math.cos(math.radians(_a)), math.sin(math.radians(_a))
    BURST_ROWS.append((_k + 1, _a, (X, ">" if _c > 0 else "<", CROWD + (120 if _c > 0 else -120)), ("SimTransform.Position.1", ">" if _s > 0.1 else "<", Y + (120 if _s > 0.1 else -120 if _s < -0.1 else 100))))

solo()
trio()
show()
