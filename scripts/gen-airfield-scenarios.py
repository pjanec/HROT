#!/usr/bin/env python3
"""CE-13131 (docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §15 S1-S5, S8) - writes the airfield MOTION scenarios and the HQ sortie scenarios/demos/air/af-*.

The terrain is `airfield` (hrot-terrain-synth --preset airfield, AirfieldSynth.cs): its ground only - each scenario draws both runways as terrain
features. Coordinates here are terrain-local (the synth's input frame + (4000, 2000)); runway 1 lies due east along y 1100, so its rows are plain x / y.
Run it after a change of a number here or in AirfieldSynth.cs; it is deterministic.
"""
import json, math, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
W1, E1 = (2400, 1100), (4400, 1100)          # runway 1's thresholds
W2, E2 = (5200, 2900), (6800, 3100)          # runway 2's thresholds (on the slope)
WIDTH, GROUND = 45, 100
SPOT_Y = 1100 - WIDTH / 2 - 45               # the parking row, south of the strip
SPOTS_W = [W1[0] + 12.5 + 25 * k for k in range(6)]
GEAR = 1.75                                   # the A-10's reference point above its wheels
RUNWAY_KIND = 17                              # TerrainFeatureKinds.Runway
AIM = 300                                     # the aim point past the threshold, m
VR = 69                                       # 1.15 x stall 60


def gid(scn, k):
    return f"af{scn:06x}-0000-4000-8000-{k:012x}"


def yaw(deg):
    r = math.radians(deg) / 2
    return [0, 0, round(math.sin(r), 6), round(math.cos(r), 6)]


def runway(name, a, b):
    return {"TkbIdentity": {"TkbType": 8818}, "EntityInfo": {"Name": name, "ForceId": "Neutral"},
            "TerrainFeature": {"Kind": RUNWAY_KIND, "Template": "", "HeadingDeg": 0, "Pad": WIDTH, "Seed": 0},
            "SimTransform": {"Position": [a[0], a[1], 0], "Rotation": [0, 0, 0, 1]},
            "EditablePolyline": {"Points": [{"X": 0, "Y": 0}, {"X": b[0] - a[0], "Y": b[1] - a[1]}], "Version": 0}}


def a10(pos, heading, speed=0):
    e = {"SimTransform": {"Position": [pos[0], pos[1], pos[2]], "Rotation": yaw(heading)}, "TkbIdentity": {"TkbType": 405},
         "EntityInfo": {"Name": "A-10", "ForceId": "Friend"}, "Health": {"Current": 1500, "Max": 1500}}
    if speed:
        r = math.radians(heading)
        e["SimVelocity"] = {"Linear": [round(speed * math.cos(r), 2), round(speed * math.sin(r), 2), 0]}
    return e


def truck(pos, heading):
    return {"SimTransform": {"Position": [pos[0], pos[1], GROUND], "Rotation": yaw(heading)}, "TkbIdentity": {"TkbType": 106},
            "EntityInfo": {"Name": "Truck", "ForceId": "Friend"}}


def route(points):
    return {"SimTransform": {"Position": [points[0]["X"], points[0]["Y"], 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": 8802},
            "EntityInfo": {"Name": "Landing route", "ForceId": "Friend"}, "RoutePlan": {"Waypoints": points, "IsLoop": False}}


def field(who, path, op, value, **kw):
    return {"on": "field", "who": who, "path": path, "op": op, "value": value, **kw}


def also(path, op, value):
    return {"path": path, "op": op, "value": value}


def write(name, description, entities, checks, world=None):
    d = os.path.join(ROOT, "scenarios", "demos", "air", name)
    os.makedirs(d, exist_ok=True)
    header = {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "airfield", "description": description}
    if world:
        header["world"] = world
    for fn, doc in (("scenario.json", {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1}, "header": header, "entities": entities}), ("checks.json", checks)):
        with open(os.path.join(d, fn), "w", newline="\n") as f:
            json.dump(doc, f, indent=2); f.write("\n")


def wind(from_deg, mps):
    z8, z4 = [0] * 8, [0] * 4
    return {"WeatherConditions": {
        "GroundTemperatureC": 15, "LapseRateKPerKm": 6.5, "SeaLevelPressureHpa": 1013.25, "RelativeHumidity": 0.6, "WindCount": 1, "CloudCount": 0,
        "VisibilityM": 20000, "FogTopM": 0, "FogVisibilityM": 200, "Precipitation": 0, "PrecipitationMmPerHour": 0, "FeatherM": 0,
        "WindAltitudeM": [-1000] + z8[1:], "WindFromDeg": [from_deg] + z8[1:], "WindSpeedMps": [mps] + z8[1:], "WindGustMps": z8,
        "CloudBaseM": z4, "CloudThicknessM": z4, "CloudOctas": z4, "CloudKind": z4}}


# -- the rows every scenario shares (R = realism, strict) ----------------------------------------------------------------------------------------

DOWN = also("FlightState.Airborne", "==", 0)
TAXI = 12.0                                   # m/s: above it, on the ground, a plane is on the strip


def realism():
    fast = {"who": "A-10", "path": "SimVelocity.Linear.0"}
    rows = [{"name": "R the A-10 is never lost", "never": field("A-10", "Health.Current", "<=", 0)}]
    for side, op, y in (("north", ">", 1100 + WIDTH / 2), ("south", "<", 1100 - WIDTH / 2)):
        for way, vop, v in (("eastbound", ">", TAXI), ("westbound", "<", -TAXI)):
            rows.append({"name": f"R never fast on the ground {side} of the strip ({way})",
                         "never": {"on": "field", **fast, "op": vop, "value": v, "also": [DOWN, also("SimTransform.Position.1", op, y)]}})
    for end, op, x in (("east", ">", E1[0]), ("west", "<", W1[0] - 5)):
        rows.append({"name": f"R never on the ground past the {end} threshold", "never": field("A-10", "FlightState.Airborne", "==", 0, also=[also("SimTransform.Position.0", op, x)])})
    return rows


def lift_off(before):
    return [{"name": "F LIFT-OFF before the far threshold", **field("A-10", "RunwayLog.LiftOffs", ">=", 1, also=[also("RunwayLog.LiftOffPoint.0", "<", E1[0]), also("RunwayLog.LiftOffPoint.0", ">", W1[0])]), "before": before},
            {"name": "R the lift-off speed is at least Vr", "never": field("A-10", "RunwayLog.LiftOffs", ">=", 1, also=[also("RunwayLog.LiftOffSpeed", "<", VR)])}]


def touchdown(eastbound, before, **kw):
    third = (E1[0] - W1[0]) / 3
    lo, hi = (W1[0], W1[0] + third) if eastbound else (E1[0] - third, E1[0])
    return {"name": f"F TOUCHDOWN inside the first third ({'west' if eastbound else 'east'} end)",
            **field("A-10", "RunwayLog.Touchdowns", ">=", 1, also=[also("RunwayLog.TouchdownPoint.0", ">=", lo), also("RunwayLog.TouchdownPoint.0", "<=", round(hi, 1))]), "before": before, **kw}


def parked(x, before):
    return [{"name": "F parked on its spot", **field("A-10", "FlightState.Airborne", "==", 0, also=[
        also("SimTransform.Position.0", ">", x - 5), also("SimTransform.Position.0", "<", x + 5), also("SimTransform.Position.1", ">", SPOT_Y - 5), also("SimTransform.Position.1", "<", SPOT_Y + 5)],
        **{"for": 5}), "before": before}]


def base(scn, extra):
    return {gid(scn, 0xa1): runway("Runway 1", W1, E1), gid(scn, 0xa2): runway("Runway 2", W2, E2), **extra}


def lander(scn):
    """An A-10 8 km west of runway 1, on a route whose last waypoint is GROUND on a parking spot (R-1: a drawn route's Ground waypoint lands)."""
    spot = SPOTS_W[3]
    return spot, {
        gid(scn, 1): {**a10((W1[0] - 8000, 1100, GROUND + 400), 0, 150),
                      "Behavior": {"Name": "FollowRoute", "Params": {"routeEntityId": gid(scn, 2), "Speed": 150}, "Origin": "Superior"}},
        gid(scn, 2): route([{"X": W1[0] - 5000, "Y": 1100, "Z": 0, "TargetSpeed": 150, "HeightAgl": 400},
                            {"X": spot, "Y": SPOT_Y, "Z": 0, "TargetSpeed": 80, "HeightAgl": 0, "Kind": "Ground"}])}


def glide_rows():
    """R on final never more than 30 m below the 3 degree path, in 250 m bands: each band's floor is the path at its NEAR end (up to 13 m lenient)."""
    rows, x = [], W1[0] - 3500
    while x < W1[0]:
        floor = GROUND + math.tan(math.radians(3)) * (W1[0] + AIM - (x + 250)) - 30
        rows.append({"name": f"R never 30 m below the glide path {W1[0] - x:.0f}-{W1[0] - x - 250:.0f} m out",
                     "never": field("A-10", "SimTransform.Position.2", "<", round(max(floor, GROUND), 1), also=[
                         also("SimTransform.Position.0", ">=", x), also("SimTransform.Position.0", "<", x + 250), also("SimVelocity.Linear.0", ">", 0),
                         also("SimTransform.Position.1", ">", 1050), also("SimTransform.Position.1", "<", 1150)]), "before": "down"})
        x += 250
    return rows


DOWN_ANCHOR = {"down": field("A-10", "RunwayLog.Touchdowns", ">=", 1)}


def s1():
    s = 1
    write("af-takeoff",
          "What: an A-10 parked on the west pad of runway 1 is ordered to a point 6 km east (CE-13136, S1). It taxis to the threshold, lines up, rolls, rotates and climbs straight out before it turns to its order. "
          "Judge: it lifts off before the far threshold at 69 m/s or more; it is never faster than a taxi off the strip; its heading stays within 5 degrees of the runway's until 150 m up; it reaches the point.",
          base(s, {gid(s, 1): a10((SPOTS_W[1], SPOT_Y, GROUND + GEAR), 90)}),
          {"$doc": "DESIGN_Airfields_And_Runways §15 S1", "runFor": 240, "golden": {"every": 10},
           "do": [{"name": "go", "at": 2, "order": {"who": "A-10", "kind": "move", "x": SPOTS_W[1] + 6000, "y": 1100, "speed": 150}}],
           "anchors": {"rolling": field("A-10", "SimVelocity.Linear.0", ">", 30), "up150": field("A-10", "SimTransform.Position.2", ">", GROUND + 155)},
           "expect": lift_off(150) + [
               {"name": "F it climbs through 150 m", **field("A-10", "SimTransform.Position.2", ">", GROUND + 155), "after": "rolling", "before": 180},
               {"name": "R the heading holds the runway's until 150 m", "never": {"on": "heading", "who": "A-10", "since": "rolling", "op": ">", "value": 5}, "after": "rolling", "before": "up150"},
               {"name": "F it reaches the ordered point", "on": "near", "who": "A-10", "point": [SPOTS_W[1] + 6000, 1100], "within": 1500, "before": 240}] + realism()})


def s2():
    s = 2
    spot, ents = lander(s)
    write("af-landing",
          "What: an A-10 8 km west of runway 1 flies a route whose last waypoint is on the ground, a parking spot of the west pad (CE-13137, S2). It joins final, glides at 3 degrees, touches down, brakes, taxis back and parks. "
          "Judge: it touches down in the first third; on final it is never more than 30 m below the path; it stops before the far threshold; it parks within 5 m of its spot.",
          base(s, ents),
          {"$doc": "DESIGN_Airfields_And_Runways §15 S2", "runFor": 400, "golden": {"every": 10}, "anchors": DOWN_ANCHOR,
           "expect": [touchdown(True, 200)] + parked(spot, 400) + glide_rows() + realism()})


def s3():
    s = 3
    spot, ents = lander(s)
    ents[gid(s, 3)] = truck((3300, 1180), -90)
    write("af-go-around",
          "What: the landing of af-landing, but as the A-10 comes down through 200 m a truck drives onto the strip and stays until the A-10 has broken off, then drives on across (CE-13137, S3). "
          "Judge: the A-10 goes around; it lands on a later approach, once the truck is gone; it is never on the ground while the truck is on the strip.",
          base(s, ents),
          {"$doc": "DESIGN_Airfields_And_Runways §15 S3", "runFor": 700, "golden": {"every": 10},
           "anchors": {"low200": field("A-10", "SimTransform.Position.2", "<", GROUND + 200),
                       "around": field("A-10", "RunwayLog.GoArounds", ">=", 1),
                       "truckOn": {"on": "near", "who": "Truck", "point": [3300, 1100], "within": 22},
                       "truckOff": {"on": "near", "who": "Truck", "point": [3300, 1000], "within": 10}},
           "do": [{"name": "truck in", "at": "low200+0", "order": {"who": "Truck", "kind": "behavior", "behavior": "MoveToLocation", "params": {"target": [3300, 1100, GROUND], "arrivalRadius": 3}}},
                  {"name": "truck out", "at": "around+15", "order": {"who": "Truck", "kind": "behavior", "behavior": "MoveToLocation", "params": {"target": [3300, 1000, GROUND], "arrivalRadius": 3}}}],
           "expect": [{"name": "F the truck is on the strip", "on": "near", "who": "Truck", "point": [3300, 1100], "within": 22, "before": "around"},
                      {"name": "F GO-AROUND", **field("A-10", "RunwayLog.GoArounds", ">=", 1), "after": "truckOn", "before": 250},
                      touchdown(True, 600, after="truckOff"),
                      {"name": "R never on the ground with the truck on the strip", "never": field("A-10", "FlightState.Airborne", "==", 0), "after": "truckOn", "before": "truckOff"}]
           + parked(spot, 700) + realism()})


def s4(k, name, from_deg, eastbound):
    s = 4 + k
    spot, ents = lander(s)
    end = "west" if eastbound else "east"
    write(name,
          f"What: the landing of af-landing with an 8 m/s wind from the {'east' if eastbound else 'west'} (CE-13137, S4; its twin has the wind the other way). A plane lands INTO the wind. "
          f"Judge: it touches down in the first third from the {end} threshold, heading {'east' if eastbound else 'west'}, and parks.",
          base(s, ents),
          {"$doc": "DESIGN_Airfields_And_Runways §15 S4", "runFor": 500, "golden": {"every": 10},
           "expect": [touchdown(eastbound, 350)] + parked(spot, 500) + realism()}, wind(from_deg, 8))


def s5():
    s = 6
    write("af-ground",
          "What: an A-10 parked at the far end of the west pad is ordered off; as it taxis, a truck drives across its taxi line (CE-13135, S5). "
          "Judge: the plane never runs into the truck (centres never closer than 9 m, neither is hurt) and still lifts off.",
          base(s, {gid(s, 1): a10((SPOTS_W[5], SPOT_Y, GROUND + GEAR), 90), gid(s, 3): truck((2470, 995), 90)}),
          {"$doc": "DESIGN_Airfields_And_Runways §15 S5", "runFor": 240, "golden": {"every": 10},
           "anchors": {"taxi": field("A-10", "NavigationStatus.Phase", "==", "Taxiing")},
           "do": [{"name": "go", "at": 2, "order": {"who": "A-10", "kind": "move", "x": 8400, "y": 1100, "speed": 150}},
                  {"name": "truck crosses", "at": "taxi+1", "order": {"who": "Truck", "kind": "behavior", "behavior": "MoveToLocation", "params": {"target": [2470, 1200, GROUND], "arrivalRadius": 3}}}],
           "expect": [{"name": "F the truck crosses the taxi line and the strip", "on": "near", "who": "Truck", "point": [2470, 1200], "within": 8, "before": 120},
                      {"name": "R never within 9 m of the truck", "never": {"on": "close", "who": "A-10", "from": "Truck", "m": 9}},
                      {"name": "R the truck is never hurt", "never": field("Truck", "Health.Current", "<=", 0)}] + lift_off(200) + realism()})


def s8():
    # ── S8: the HQ's sortie (CE-13143) ── the units are uc-request-chain-dry's (a platoon, its squads, a mortar and its spotter), moved onto the airfield terrain; the mortar twice
    s = 8
    with open(os.path.join(ROOT, "scenarios", "demos", "weapons-and-fires", "uc-request-chain-dry", "scenario.json")) as f:
        dry = json.load(f)["entities"]
    ox, oy = 5400, 1000                          # the platoon (8, 8) -> (5408, 1008): 1 km past the strip's east end
    mortar = {"750", "751", "752", "753", "754", "757", "760"}
    ents = {gid(s, 1): a10((SPOTS_W[0], SPOT_Y, GROUND + GEAR), 90)}

    def move(text, second):                      # a second mortar group gets ids of its own
        return text.replace("d0c70000-0000-4000-8000-0000000097", "af000008-0000-4000-8000-0000000098" if second else "af000008-0000-4000-8000-0000000097")

    for key, unit in dry.items():
        if key[-3:] == "701":                    # its Apache: this HQ owns only the jet
            continue
        for second in ([False, True] if key[-3:] in mortar else [False]):
            u = json.loads(move(json.dumps(unit), second))
            x, y, _ = u["SimTransform"]["Position"]
            if second and y > 200:               # the second mortar: 1.2 km south-east of the first
                x, y = x + 300, y - 1150
            if key[-3:] == "700":                # the HQ stands by the airfield
                x, y = 2900 - ox, 700 - oy
            if key[-3:] == "710":
                u["Behavior"]["Params"]["Position"] = [ox + 8, oy + 8, GROUND]
            if key[-3:] == "760":
                if second:                       # it calls its mortar two minutes in, from well away from where the first one's rounds land
                    x, y = -200, 300
                    u["SimTransform"]["Rotation"] = yaw(-55)
                    call, tid = u.pop("Behavior"), "af000008-0000-4000-8000-0000000086a"
                    u["MissionPlan"] = {"PlanData": {"activeTaskId": "00000000-0000-0000-0000-000000000000", "tasks": [
                        {"taskId": tid + "1", "executingEngine": "", "behaviorName": "HoldStance", "behaviorParams": {"stance": "Prone"}, "triggers": [{"type": "TimerElapsed", "params": "120"}]},
                        {"taskId": tid + "2", "executingEngine": "", "behaviorName": call["Name"], "behaviorParams": call["Params"], "triggers": [{"type": "BehaviorFinished", "params": ""}]}]}}
            u["SimTransform"]["Position"] = [round(x + ox, 2), round(y + oy, 2), GROUND]
            if second:
                u["EntityInfo"]["Name"] = "Second " + u["EntityInfo"]["Name"]
            ents[move(key, second)] = u
    hq = move("d0c70000-0000-4000-8000-000000009700", False)
    ents[gid(s, 1)]["UnitSubordinate"] = {"CommanderGuid": hq, "Designation": "Wingman"}
    ents[gid(s, 1)]["HomeRunway"] = {"RunwayA": [*W1, GROUND], "RunwayB": [*E1, GROUND]}

    TURN = 600                                   # FlightParams.Turnaround's default, s
    write("af-hq-sortie",
          "What: a headquarters with ONE strike plane, an A-10 parked at its home runway (CE-13143, S8). A mortar shells the HQ's platoon: the platoon asks for fire support and the HQ sends the A-10. Two minutes later a second mortar "
          "opens fire and the platoon asks again. Judge: the first request launches the A-10; it bombs the first mortar, comes home and parks; the second request is answered only after it has been parked for its turnaround "
          "(10 minutes: refuelled and rearmed) - never by turning a plane round that is landing, taxiing or empty.",
          base(s, ents),
          {"$doc": "DESIGN_Airfields_And_Runways §15 S8; written FIRST (R-4277) - red until CE-13141, CE-13142 and CE-13143", "runFor": 1500, "golden": False,
           "anchors": {"lifted": field("A-10", "RunwayLog.LiftOffs", ">=", 1), "home": field("A-10", "RunwayLog.Touchdowns", ">=", 1),
                       "secondShell": {"on": "shot", "by": "*Second Mortar"}},
           "expect": [{"name": "F the first request launches it", **field("A-10", "RunwayLog.LiftOffs", ">=", 1), "before": 150},
                      {"name": "F it bombs the first mortar", "on": "blast", "by": "A-10", "where": {"burst.0": [">", 5980], "burst.1": [">", 1595]}, "after": "lifted", "before": 500},
                      {"name": "F it comes home: a touchdown on its own runway", **field("A-10", "RunwayLog.Touchdowns", ">=", 1, also=[also("RunwayLog.TouchdownPoint.0", ">=", W1[0]), also("RunwayLog.TouchdownPoint.0", "<=", E1[0])]), "after": "lifted"},
                      {"name": "F the second mortar does open fire", "on": "shot", "by": "*Second Mortar", "after": 110, "before": 240},
                      {"name": "R it is not sent again before its turnaround is over", "never": field("A-10", "RunwayLog.LiftOffs", ">=", 2), "before": f"home+{TURN}"},
                      {"name": "F the second request is answered after the turnaround", **field("A-10", "RunwayLog.LiftOffs", ">=", 2), "after": f"home+{TURN}"}] + realism()})


def uh60(name, pos):
    return {"SimTransform": {"Position": [pos[0], pos[1], pos[2]], "Rotation": yaw(0)}, "TkbIdentity": {"TkbType": 400}, "EntityInfo": {"Name": name, "ForceId": "Friend"},
            "HomeRunway": {"RunwayA": [*W1, GROUND], "RunwayB": [*E1, GROUND]}, "Behavior": {"Name": "ReturnToBase", "Params": {}, "Origin": "Superior"}}


def heli_park():
    """CE-13150 (AF-12): two helicopters sent home to a runway whose first spot an A-10 stands on."""
    s = 10
    down = lambda who, x: {**field(who, "FlightState.Airborne", "==", 0, also=[also("SimTransform.Position.0", ">", x - 3), also("SimTransform.Position.0", "<", x + 3),
                           also("SimTransform.Position.1", ">", SPOT_Y - 3), also("SimTransform.Position.1", "<", SPOT_Y + 3)]), "for": 5}
    onstrip = lambda who: field(who, "FlightState.Airborne", "==", 0, also=[also("SimTransform.Position.1", ">", 1100 - WIDTH / 2 - 8), also("SimTransform.Position.1", "<", 1100 + WIDTH / 2 + 8)])
    expect = [{"name": "F Dustoff 1 lands on the first free spot", **down("Dustoff 1", SPOTS_W[1]), "before": 200},
              {"name": "F Dustoff 2 lands on the next one", **down("Dustoff 2", SPOTS_W[2]), "before": 200},
              {"name": "R the parked A-10 is not touched", "never": field("A-10", "Health.Current", "<", 1500)}]
    for who in ("Dustoff 1", "Dustoff 2"):
        expect += [{"name": f"R {who} never stands on the strip", "never": onstrip(who)}, {"name": f"R {who} is never lost", "never": field(who, "Health.Current", "<=", 0)}]
    write("af-heli-park",
          "What: two UH-60s 2 km from runway 1 go home to it at the same moment; an A-10 is parked on the first spot of the pad (CE-13150). They take no part in the runway's queue. "
          "Judge: each comes down on a free parking spot, not the same one; neither ever stands on the strip or touches the A-10.",
          base(s, {gid(s, 1): a10((SPOTS_W[0], SPOT_Y, GROUND + GEAR), 0), gid(s, 2): uh60("Dustoff 1", (W1[0] - 2000, 1000, GROUND + 100)), gid(s, 3): uh60("Dustoff 2", (W1[0] - 2000, 900, GROUND + 100))}),
          {"$doc": "DESIGN_Airfields_And_Runways §20 (CE-13150)", "runFor": 240, "golden": False, "expect": expect})


if __name__ == "__main__":
    heli_park()
    s1(); s2(); s3()
    s4(0, "af-wind-east", 90, True)
    s4(1, "af-wind-west", 270, False)
    s5()
    s8()
    print("wrote af-takeoff, af-landing, af-go-around, af-wind-east, af-wind-west, af-ground, af-hq-sortie, af-heli-park")
