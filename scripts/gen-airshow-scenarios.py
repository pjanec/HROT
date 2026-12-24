#!/usr/bin/env python3
"""CE-19000 / CE-19004 (docs/designs/air-show/DESIGN_Air_Show.md) - writes the air-show scenarios scenarios/demos/air/as-*.

The terrain is `airfield` (ground 100 m along runway 1, y 1100); the crowd stands at x 3400. Figures and smoke are fields of the route's waypoints. Deterministic: run it after a change here.
"""
import json, math, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MB339, ROUTE, Y, CROWD = 419, 8802, 1100, 3400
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
    way = [wp(-1600, 500),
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
    checks = {"$doc": "docs/designs/air-show/DESIGN_Air_Show.md; CE-19000 / 19001 / 19003. Realism rows strict (R-3130).", "runFor": 260, "golden": False, "expect": [
        {"name": "F the LOOP: upside down 1 000 m above its entry, over the crowd, in white smoke",
         **field("Solo", Z, ">", 1480, also=[*OVER, also(X, ">", CROWD - 150), also(X, "<", CROWD + 150), also("DisplaySmoke.On", "==", 1), also("DisplaySmoke.Rgba", "==", rgba(WHITE))]), "before": 60},
        coloured("the aileron roll in red", RED, 5000, 5600, before=80),
        coloured("the half Cuban eight in green, high", GREEN, 5000, 8100, also(Z, ">", 1300), before=110),
        {"name": "F smoke off for the knife edge", **field("Solo", "DisplaySmoke.On", "==", 0, also=[also(X, ">", 3000), also(X, "<", 3700), also("SimVelocity.Linear.0", "<", -100)]), "before": 140},
        {"name": "F on EDGE: a wing straight up, level flight", **field("Solo", "SimVelocity.Linear.2", "<", 5, also=[also("SimVelocity.Linear.2", ">", -5), also(X, ">", 3000), also(X, "<", 3700), also("SimTransform.Rotation.1", ">", 0.6)]), "before": 140},
        coloured("the half loop with a roll out on top, in red, away to the east", RED, -700, 1600, also(Z, ">", 1450), also("SimVelocity.Linear.0", ">", 40), before=170),
        {"name": "F INVERTED level flight over the crowd", **field("Solo", Z, ">", 1880, also=[*[{**o, "value": o["value"]} for o in OVER], also(X, ">", 3000), also(X, "<", 3900)]), "before": 200},
        coloured("the split-S down to 500 m over the field, in white, heading west", WHITE, CROWD, 6000, also(Z, "<", 620), also("SimVelocity.Linear.0", "<", -100), before=235),
        coloured("the barrel roll in green", GREEN, 2000, CROWD + 400, also("SimVelocity.Linear.0", "<", -80), before=250),
        {"name": "F the smoke is off at the end", **field("Solo", "DisplaySmoke.On", "==", 0, also=[also(X, "<", 0)]), "after": 200, "before": 260},
        {"name": "R no smoke before the show", "never": field("Solo", "DisplaySmoke.On", "==", 1, also=[also(X, "<", -1100), also("SimVelocity.Linear.0", ">", 0)])},
        {"name": "R it never flies slower than it can", "never": field("Solo", "FlightState.Airborne", "==", 0)},
        *realism("Solo")]}
    write("as-solo", "What: ONE MB-339 of the display team flies a programme along a drawn route whose waypoints name the figures and the smoke: a loop over the crowd (white), an aileron roll (red), a half Cuban eight (green), a pass on edge, a half loop with a "
          "roll out on top (red), a pass upside down, a split-S down (white) and a barrel roll (green). Judge: every figure is where the route puts it and looks like itself - nose along its flight, wings turning smoothly, slower at the top than at the bottom; the smoke "
          "changes colour at the waypoints and is off between; never under 100 m, never lost.",
          {gid(scn, 1): jet("Solo", (-1600, Y, 500), gid(scn, 2)), gid(scn, 2): route("Solo programme", way)}, checks)


solo()
