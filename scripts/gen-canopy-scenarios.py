#!/usr/bin/env python3
"""CE-13153 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §10.7) - writes the parachute scenarios scenarios/demos/air/ab-*.

The terrain is `airfield` (flat at 100 m south of runway 1, x 300..5000, y 300..1000). A jumper rides a UH-60 at his release height, is told to jump
(Disembark, exit 2) and then to follow his route: the route's last waypoint is on the ground - his landing point (AB-1). Deterministic.
"""
import importlib.util, math, os

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("airfield", os.path.join(HERE, "gen-airfield-scenarios.py"))
af = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(af)
field, also, wind = af.field, af.also, af.wind
GROUND = 100
Z = "SimTransform.Position.2"
PHASE = "Descent.Phase"
NONE = "00000000-0000-0000-0000-000000000000"


def gid(scn, k):
    return f"ab{scn:06x}-0000-4000-8000-{k:012x}"


def helo(scn, at, agl, men, heading=0, speed=35):
    """The UH-60 he jumps from, flying straight on."""
    r = math.radians(heading)
    on = [{"X": round(at[0] + math.cos(r) * d, 1), "Y": round(at[1] + math.sin(r) * d, 1), "Z": 0, "TargetSpeed": speed, "HeightAgl": agl} for d in (300, 2500)]
    return {
        gid(scn, 1): {"SimTransform": {"Position": [*at, GROUND + agl], "Rotation": af.yaw(heading)}, "TkbIdentity": {"TkbType": 404}, "EntityInfo": {"Name": "UH-60 (doors off)", "ForceId": "Friend"},
                      "SimVelocity": {"Linear": [round(math.cos(r) * speed, 2), round(math.sin(r) * speed, 2), 0]}, "Health": {"Current": 800, "Max": 800},
                      "Behavior": {"Name": "FollowRoute", "Params": {"routeEntityId": gid(scn, 2), "Speed": speed}, "Origin": "Superior"},
                      "PassengerBuffer": {"Count": len(men), "Passengers": men, "Seats": list(range(len(men)))}},
        gid(scn, 2): {**af.route(on), "EntityInfo": {"Name": "Flight route", "ForceId": "Friend"}}}


def canopy_route(points):
    """Pass waypoints, then the landing point (Ground)."""
    w = [{"X": x, "Y": y, "Z": 0, "TargetSpeed": 0, "HeightAgl": 0} for x, y in points]
    w[-1]["Kind"] = "Ground"
    return {**af.route(w), "EntityInfo": {"Name": "Canopy route", "ForceId": "Friend"}}


def man(scn, name, k, seat, at, agl, plan=None, commander=None, leader=False):
    e = {"SimTransform": {"Position": [*at, GROUND + agl], "Rotation": [0, 0, 0, 1]}, "Health": {"Current": 100, "Max": 100}, "TkbIdentity": {"TkbType": 205},
         "EntityInfo": {"Name": name, "ForceId": "Friend"}, "IsEmbarkedTag": {"Vehicle": gid(scn, 1), "Seat": seat}}
    if commander:
        e["UnitSubordinate"] = {"CommanderGuid": commander, "Designation": "SquadLeader" if leader else "Wingman"}
    if plan:
        e["Sop"] = {"Name": "InertSop", "Params": {}, "Origin": "Superior"}
        e["MissionPlan"] = plan
    return e


def jump_then_route(scn, land, wait=3):
    t = lambda n, name, params, trig, arg="": {"taskId": gid(scn, 0xf00 + n), "executingEngine": "", "behaviorName": name, "behaviorParams": params, "triggers": [{"type": trig, "params": arg}]}
    return {"PlanData": {"activeTaskId": NONE, "tasks": [
        t(1, "HoldStance", {"stance": "Stand"}, "TimerElapsed", str(wait)),
        t(2, "Disembark", {"exit": 2, "anchorIndex": 0, "landing": [*land, GROUND]}, "BehaviorFinished"),
        t(3, "FollowRoute", {"routeEntityId": gid(scn, 3), "Speed": 0}, "BehaviorFinished")]}}


def windsock(scn, at):
    """A parked truck far upwind: the `bearing` cue needs a unit to point at."""
    return {gid(scn, 9): {**af.truck(at, 0), "EntityInfo": {"Name": "Upwind marker", "ForceId": "Neutral"}}}


def solo(scn, at, agl, route, wait=3):
    man_id = gid(scn, 0x10)
    return {**helo(scn, at, agl, [man_id]), gid(scn, 3): canopy_route(route), man_id: man(scn, "Jumper", 0x10, 0, at, agl, jump_then_route(scn, route[-1], wait))}


def passes(who, points, within=100):
    """Near every Pass waypoint, each after the one before."""
    rows = []
    for i, p in enumerate(points[:-1], 1):
        row = {"name": f"F {who} passes waypoint {i}", "on": "near", "who": who, "point": list(p), "within": within}
        if i > 1:
            row["after"] = f"F {who} passes waypoint {i - 1}"
        rows.append(row)
    return rows


def lands(who, at, within, before, name=None):
    return {"name": name or f"F {who} lands within {within} m of his point", **field(who, PHASE, "==", "Landed", also=[
        also("SimTransform.Position.0", ">", at[0] - within), also("SimTransform.Position.0", "<", at[0] + within),
        also("SimTransform.Position.1", ">", at[1] - within), also("SimTransform.Position.1", "<", at[1] + within)]), "before": before}


def soft(who):
    return {"name": f"R {who} never sinks faster than 8 m/s in the last 50 m", "never": field(who, "SimVelocity.Linear.2", "<", -8, also=[also(Z, "<", GROUND + 50), also(Z, ">", GROUND + 1)])}


def alive(who):
    return {"name": f"R {who} is never lost", "never": field(who, "Health.Current", "<=", 0)}


def in_zone(who, at, m=300):
    out = []
    for axis, side, op, v in ((0, "east", ">", at[0] + m), (0, "west", "<", at[0] - m), (1, "north", ">", at[1] + m), (1, "south", "<", at[1] - m)):
        out.append({"name": f"R {who} never lands {side} of the drop zone", "never": field(who, PHASE, "==", "Landed", also=[also(f"SimTransform.Position.{axis}", op, v)])})
    return out


def write(name, text, ents, checks, w=None):
    af.write(name, text, ents, checks, w)


INTO_WIND = {"name": "F on final he faces the wind (within 30 deg)", "never": {"on": "bearing", "who": "Jumper", "of": "Upwind marker", "min": 30, "max": 180}, "after": "final", "before": "down"}
DOC = "docs/designs/airborne/DESIGN_Airborne_Insertion.md §10.7 "


def s1():
    s, at, agl = 1, (300, 700), 2000
    r = [(800, 700), (2270, 400), (3740, 700), (4300, 700)]
    write("ab-canopy-route",
          "What: a special-forces jumper leaves a UH-60 at 2 000 m with a route: three waypoints 1.5 km apart, then a landing point; the wind is 3 m/s from the west (S1, CE-13154). He opens at once, glides from waypoint to waypoint, "
          "flies a landing pattern and lands into the wind. Judge: he passes each waypoint in order, lands within 20 m of his point, facing the wind from 40 m down.",
          {**solo(s, at, agl, r), **windsock(s, (-3000, 700))},
          {"$doc": DOC + "S1", "runFor": 520, "golden": False,
           "anchors": {"final": field("Jumper", Z, "<", GROUND + 40), "down": field("Jumper", PHASE, "==", "Landed")},
           "expect": passes("Jumper", r) + [lands("Jumper", r[-1], 20, 520),
                     INTO_WIND,
                     soft("Jumper"), alive("Jumper")] + in_zone("Jumper", r[-1])}, wind(270, 3))


def s2():
    s, at, agl = 2, (4300, 700), 1500
    r = [(3500, 700), (4900, 700), (4900, 300), (2600, 700)]
    write("ab-route-headwind",
          "What: the same jump from 1 500 m with a 12 m/s wind from the east, stronger than his canopy is fast (S2, CE-13154). His second leg goes back into that wind: it cannot be flown. "
          "Judge: he cuts the route (NavigationStatus phase RouteCut) before the second waypoint, goes straight for the landing point and lands within 50 m of it.",
          {**solo(s, at, agl, r), **windsock(s, (7900, 700))},
          {"$doc": DOC + "S2", "runFor": 420, "golden": False,
           "expect": [{"name": "F the route is cut", **field("Jumper", "NavigationStatus.Phase", "==", "RouteCut"), "before": 200},
                      {"name": "F he never flies the leg into the wind", "never": {"on": "near", "who": "Jumper", "point": list(r[1]), "within": 100}, "after": "F the route is cut"},
                      lands("Jumper", r[-1], 50, 420), soft("Jumper"), alive("Jumper")] + in_zone("Jumper", r[-1])}, wind(90, 12))


def s3():
    s, at, agl = 3, (2000, 700), 800
    r = [(2400, 700)]
    high = [also(Z, ">", GROUND + 300)]
    write("ab-too-high",
          "What: a jumper is released 800 m up, only 400 m from his landing point: far too high for it (S3, CE-13155). Judge: he spirals (at least one full turn) above 300 m, then flies his pattern and lands within 20 m of the point, facing the wind.",
          {**solo(s, at, agl, r), **windsock(s, (-3000, 700))},
          {"$doc": DOC + "S3; the spiral passed before CE-13155 - the last row is what the pattern adds", "runFor": 300, "golden": False,
           "anchors": {"canopy": field("Jumper", PHASE, "==", "Canopy"), "final": field("Jumper", Z, "<", GROUND + 40), "down": field("Jumper", PHASE, "==", "Landed")},
           "expect": [{"name": "F half round, still above 300 m", "on": "heading", "who": "Jumper", "since": "canopy", "op": ">", "value": 160, "after": "canopy"},
                      {"name": "F and round again to where he started", "on": "heading", "who": "Jumper", "since": "canopy", "op": "<", "value": 20, "after": "F half round, still above 300 m"},
                      {"name": "F he is still above 300 m after that turn", **field("Jumper", Z, ">", GROUND + 300), "after": "F and round again to where he started"},
                      lands("Jumper", r[-1], 20, 300), INTO_WIND, soft("Jumper"), alive("Jumper")]}, wind(270, 3))


TEAM = ["Operator 1", "Operator 2", "Operator 3", "Operator 4"]


def team(scn, at, agl, route):
    squad = gid(scn, 0xc0)
    men = [gid(scn, 0x10 + i) for i in range(4)]
    ents = {**helo(scn, at, agl, men), gid(scn, 3): canopy_route(route),
            squad: {"SimTransform": {"Position": [*at, GROUND + agl], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": 302}, "EntityInfo": {"Name": "SF team", "ForceId": "Friend"},
                    "Behavior": {"Name": "CanopyTeamFlight", "Params": {"routeEntityId": gid(scn, 3)}, "Origin": "Superior"}}}
    for i, m in enumerate(men):
        ents[m] = man(scn, TEAM[i], 0x10 + i, i, at, agl, commander=squad, leader=i == 0)
    return ents


def team_rows(route, within, before):
    rows = []
    for i, a in enumerate(TEAM):
        rows += passes(a, route)
        rows.append({"name": f"F {a} lands within 60 m of the landing point", **{k: v for k, v in lands(a, route[-1], 60, before).items() if k != "name"}})
        rows += [soft(a), alive(a)]
        for b in TEAM[i + 1:]:
            rows.append({"name": f"R {a} and {b} are never closer than 15 m in the air", "never": {"on": "close", "who": a, "from": b, "m": 15}, "after": "apart", "before": "firstDown"})
    rows.append({"name": "F the team is assembled", "on": "bunched", "who": "*Operator", "m": 20, "after": f"F {TEAM[3]} lands within 60 m of the landing point", "before": before + 90})
    return rows


def s4():
    s, at, agl = 4, (300, 700), 3000
    r = [(900, 700), (2400, 400), (3900, 700), (4500, 700)]
    write("ab-haho-team",
          "What: a four-man team leaves a UH-60 at 3 000 m, opens high and glides 4.5 km in a stack behind its leader, one route for all (S4, CE-13157: CanopyTeamFlight sends the stick out and gives each man his place). "
          "Judge: every man passes every waypoint, nobody comes within 15 m of another in the air, all land at the landing point, 15 m apart, and assemble.",
          team(s, at, agl, r),
          {"$doc": DOC + "S4 - red until CE-13157 (behaviors)", "runFor": 900, "golden": False,
           "anchors": {"apart": {"on": "far", "who": TEAM[3], "from": TEAM[2], "m": 20}, "firstDown": field("*Operator", PHASE, "==", "Landed")},
           "expect": team_rows(r, 60, 800)}, wind(270, 3))


def s5():
    s, at, agl = 5, (1500, 700), 4000
    r = [(2000, 700), (2500, 700)]
    write("ab-halo-team",
          "What: a four-man team leaves a UH-60 at 4 000 m and falls free toward the first waypoint, tracking apart; each opens at about 1 100 m and lands at his own spot (S5, CE-13156). "
          "Judge: every canopy is open at or above 900 m, nobody comes within 15 m of another, all four land and assemble.",
          team(s, at, agl, r),
          {"$doc": DOC + "S5 - red until CE-13157 (behaviors)", "runFor": 520, "golden": False,
           "anchors": {"apart": {"on": "far", "who": TEAM[3], "from": TEAM[2], "m": 20}, "firstDown": field("*Operator", PHASE, "==", "Landed")},
           "expect": [{"name": f"F {a}'s canopy is open at 900 m or above", **field(a, PHASE, "==", "Canopy", also=[also(Z, ">=", GROUND + 900)])} for a in TEAM] + team_rows(r, 60, 430)}, wind(270, 3))


def s7():
    s, at, agl = 7, (1200, 700), 700
    r = [(1500, 700), (2300, 700), (2700, 700)]
    ents = solo(s, at, agl, r)
    ents[gid(s, 0x20)] = {"SimTransform": {"Position": [2300, 1000, GROUND], "Rotation": af.yaw(-90)}, "Health": {"Current": 100, "Max": 100}, "TkbIdentity": {"TkbType": 2003},
                          "EntityInfo": {"Name": "Enemy rifleman", "ForceId": "Hostile"}}
    write("ab-route-shot-at",
          "What: a jumper glides past an enemy rifleman 300 m from his second waypoint (S7). Judge: hit or not, he comes down as a man under a canopy does: wounded he keeps steering, killed he drifts down - he never stops in the air and is never moved at once.",
          ents,
          {"$doc": DOC + "S7", "runFor": 300, "golden": False,
           "anchors": {"canopy": field("Jumper", PHASE, "==", "Canopy")},
           "expect": [{"name": "F he reaches the ground", **field("Jumper", Z, "<", GROUND + 1.5), "after": "canopy"},
                      {"name": "R under the canopy he never stops in the air", "never": field("Jumper", "SimVelocity.Linear.2", ">", -0.5, also=[also(Z, ">", GROUND + 10), also(PHASE, "==", "Canopy")]), "after": "canopy"},
                      {"name": "R he never drops like a stone", "never": field("Jumper", "SimVelocity.Linear.2", "<", -15), "after": "canopy"}]}, wind(270, 3))


def s6():
    s, at, agl, speed, dz = 6, (-1500, 700), 400, 67, (2400, 700)
    men = [gid(s, 0x10 + i) for i in range(10)]
    squad, plane, names = gid(s, 0xc0), gid(s, 1), [f"Paratrooper {i + 1:02d}" for i in range(10)]
    ents = {plane: {"SimTransform": {"Position": [*at, GROUND + agl], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": 402}, "EntityInfo": {"Name": "Hercules", "ForceId": "Friend"},
                    "SimVelocity": {"Linear": [speed, 0, 0]}, "Health": {"Current": 900, "Max": 900},
                    "Behavior": {"Name": "AirDrop", "Params": {"DropZone": [*dz, GROUND], "RunInDeg": 90, "Height": agl, "Speed": speed, "GapSeconds": 1, "Manifest": [squad]}, "Origin": "Superior"},
                    "PassengerBuffer": {"Count": 10, "Passengers": men, "Seats": list(range(10))}},
            squad: {"SimTransform": {"Position": [*at, GROUND + agl], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": 302}, "EntityInfo": {"Name": "Stick", "ForceId": "Friend"}}}
    for i, m in enumerate(men):
        e = man(s, names[i], 0x10 + i, i, at, agl, commander=squad, leader=i == 0)
        e["TkbIdentity"] = {"TkbType": 204}
        ents[m] = e
    drop = also("NavigationStatus.Phase", "==", "Dropping")
    out = lambda who: field(who, "Descent.PhaseSince", ">=", 0)
    rows = [{"name": "F the C-130 flies its drop run", **field("Hercules", "NavigationStatus.Phase", "==", "Dropping"), "before": 90},
            {"name": "R never below 300 m on it", "never": field("Hercules", Z, "<", GROUND + 300, also=[drop])},
            {"name": "R never below its stall on it", "never": field("Hercules", "SimVelocity.Linear.0", "<", 50, also=[drop])}]
    for i, n in enumerate(names):
        rows.append({"name": f"F {n} jumps", **out(n), **({"after": f"F {names[i - 1]} jumps"} if i else {})})
        if i:
            rows.append({"name": f"R {n} is not out within 0.9 s of the man before", "never": out(n), "before": f"F {names[i - 1]} jumps+0.9"})
        rows.append(soft(n))
    rows += [{"name": "F all ten land along the run, within 80 m of its line", **field("*Paratrooper", PHASE, "==", "Landed", also=[
                 also("SimTransform.Position.0", ">", dz[0] - 420), also("SimTransform.Position.0", "<", dz[0] + 420), also("SimTransform.Position.1", ">", dz[1] - 80), also("SimTransform.Position.1", "<", dz[1] + 80)]),
              "quantifier": "all", "before": 260},
             {"name": "F the C-130 flies on", **field("Hercules", "SimTransform.Position.0", ">", dz[0] + 1200), "after": f"F {names[-1]} jumps"},
             {"name": "R nobody is lost", "never": field("*Paratrooper", "Health.Current", "<=", 0)}]
    write("ab-c130-static-line",
          "What: a C-130 at 400 m and 67 m/s drops a stick of ten paratroopers on a line over the drop zone, one a second, by its two side doors in turn (S6, CE-13163). "
          "Judge: it never drops below 300 m or its stall on the run; the men leave in order, at least 0.9 s apart; all ten land in a row along the run; the aircraft flies on.",
          ents, {"$doc": DOC + "S6; ⚠ the paratrooper jumps a ram-air canopy since CE-12043, so the row is free fall, not a static line. Which door each man uses is not judged (needs the recorded exit, §11.8 B7).",
                 "runFor": 300, "golden": False, "expect": rows}, wind(90, 4))


if __name__ == "__main__":
    s1(); s2(); s3(); s4(); s5(); s6(); s7()
    print("wrote ab-canopy-route, ab-route-headwind, ab-too-high, ab-haho-team, ab-halo-team, ab-c130-static-line, ab-route-shot-at")
