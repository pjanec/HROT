#!/usr/bin/env python3
"""The fighting-aboard scenarios (CE-13146, docs/designs/naval/DESIGN_Fighting_Aboard.md §8 as revised by §10): a moving bus and a gunboat.

    python3 scripts/gen-fighting-aboard-scenarios.py            # all
    python3 scripts/gen-fighting-aboard-scenarios.py gb-duel    # one
"""
import json, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from scenario_builder import Scn, rot, ROOT
from scenario_json_readable import readable

SWIFT, RHIB, SPEEDBOAT, BUS = 124, 131, 127, 1052
MAN, RED, PKM = 200, 2003, 208   # Blue infantry (men who can swim), an insurgent rifleman, a PKM gunner
DOC = "docs/DESIGN_Scenario_Regression.md section 3 - fighting aboard (docs/designs/naval/DESIGN_Fighting_Aboard.md §8/§10, CE-13146). R-3130: (R) realism rows strict, (F) feature rows, (O) outcome bands."
RANGE, OX, OY = "indirect-fire-range", 600, 150   # flat and empty: the bus scenarios are written round (0, 0) and moved here
SCENARIOS = {}


def scenario(f):
    SCENARIOS[f.__name__.replace("_", "-")] = f
    return f


class S(Scn):
    """A scenario and its checks; places on a vehicle are written in the vehicle's own frame (x forward, y left)."""
    def __init__(self, sid, prefix, terrain, folder):
        super().__init__(sid, prefix)
        self.sid, self.terrain, self.folder, self.do, self.expect, self.anchors = sid, terrain, folder, [], [], {}

    def vehicle(self, name, force, tkb, at, heading, health=None, **extra):
        g = self.guid()
        e = {"SimTransform": {"Position": list(at), "Rotation": rot(heading)}, "TkbIdentity": {"TkbType": tkb}, "EntityInfo": {"Name": name, "ForceId": force}}
        if health: e["Health"] = {"Current": health, "Max": health}
        e.update(extra)
        self.ents[g] = e
        self.last = (g, at, heading)
        return g

    def aboard(self, vehicle, name, force, local, tkb=MAN, facing=0, health=100, **extra):
        """A man standing at `local` (x forward, y left, z up) on the vehicle, facing `facing` degrees clockwise from its bow."""
        v = self.ents[vehicle]["SimTransform"]
        q = v["Rotation"]; yaw = 2 * math.atan2(q[2], q[3]); c, s = math.cos(yaw), math.sin(yaw)
        p = v["Position"]
        at = [round(p[0] + c * local[0] - s * local[1], 3), round(p[1] + s * local[0] + c * local[1], 3), round(p[2] + local[2], 3)]
        g = self.guid()
        e = {"SimTransform": {"Position": at, "Rotation": rot(90 - math.degrees(yaw) + facing)}, "TkbIdentity": {"TkbType": tkb},
             "EntityInfo": {"Name": name, "ForceId": force}, "Health": {"Current": health, "Max": health}}
        e.update(extra)
        self.ents[g] = e
        return g

    def seat(self, vehicle, men):
        """men: {seat index: guid} — the passengers of `vehicle` at the start."""
        seats = sorted(men)
        self.ents[vehicle]["PassengerBuffer"] = {"Count": len(seats), "Passengers": [men[i] for i in seats], "Seats": seats}
        for i in seats: self.ents[men[i]]["IsEmbarkedTag"] = {"Vehicle": vehicle, "Seat": i}

    def order(self, name, at, who, behavior, **params):
        self.do.append({"name": name, "at": at, "order": {"who": who, "kind": "behavior", "behavior": behavior, "params": params}})

    def row(self, name, cue, never=False, **window):
        self.expect.append({"name": name, **({"never": cue} if never else cue), **window})

    def shift(self, dx, dy):
        """Moves everything written in world metres (bodies, orders, points, position rows) by (dx, dy); places in a vehicle's frame stay."""
        for e in self.ents.values(): p = e["SimTransform"]["Position"]; p[0] = round(p[0] + dx, 3); p[1] = round(p[1] + dy, 3)
        for d in self.do:
            if "order" not in d: continue   # a component set at a time: nothing in metres
            o = d["order"]["params"]
            if isinstance(o.get("target"), list) and "on" not in o: o["target"][0] += dx; o["target"][1] += dy
            if "x" in o: o["x"] = round(o["x"] + dx, 3); o["y"] = round(o["y"] + dy, 3)

        def cue(c):
            if "point" in c and "in" not in c and "of" not in c: c["point"][0] += dx; c["point"][1] += dy
            if c.get("path") in ("SimTransform.Position.0", "SimTransform.Position.1"): c["value"] += dx if c["path"].endswith("0") else dy
            for k in ("never", "while", "cue"):
                if isinstance(c.get(k), dict): cue(c[k])
        for c in list(self.anchors.values()) + self.expect: cue(c)

    def save(self, description, run_for):
        if self.terrain == RANGE: self.shift(OX, OY)
        d = os.path.join(ROOT, "scenarios", "demos", self.folder, self.sid)
        os.makedirs(d, exist_ok=True)
        doc = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
               "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": self.terrain, "description": description},
               "entities": self.ents}
        open(os.path.join(d, "scenario.json"), "w").write(readable(json.dumps(doc, indent=2)) + "\n")
        checks = {"$doc": DOC, "runFor": run_for, "golden": False}
        if self.anchors: checks["anchors"] = self.anchors
        checks.update({"do": self.do, "expect": self.expect})
        open(os.path.join(d, "checks.json"), "w").write(json.dumps(checks, indent=1, ensure_ascii=False) + "\n")
        print("wrote", self.sid, len(self.ents), "entities,", len(self.expect), "rows")


M2 = 600
AFT_DECK, FORE_DECK, DECK_Z = -4.6, 6.0, 1.0   # the swift-deck template's places (assets/buildings/swift-deck.building.json)


def swift(s, name, side, at, heading, health=700, armed=True):
    """A Swift with its crew and guns named: coxswain, tub gunner (seat 1, gun 3), aft gunner (seat 2, gun 4)."""
    v = s.vehicle(name, side, SWIFT, at, heading, health=health, SeatPresetsFilled={"Filled": 1})   # its crew is named here, not the type's own
    crew = name.split()[0]   # "Blue Coxswain": "*Swift" names the boats alone
    men = {0: s.aboard(v, crew + " Coxswain", side, [4.6, 0, 1.5]), 1: s.aboard(v, crew + " Tub Gunner", side, [2.7, 0, 3.8]),
           2: s.aboard(v, crew + " Aft Gunner", side, [-4.4, 0, 1.9], facing=180),
           3: s.aboard(v, crew + " Tub Gun", side, [3.3, 0, 3.6], tkb=M2), 4: s.aboard(v, crew + " Aft Gun", side, [-4.9, 0, 1.8], tkb=M2, facing=180)}
    for g in (men[3], men[4]): s.ents[g].pop("Health")
    if not armed:
        for i in (1, 2, 3, 4): del s.ents[men.pop(i)]
    s.seat(v, men)
    return v


def riders(s, boat, side, places, prefix, tkb=MAN, health=100, facing=0):
    return [s.aboard(boat, f"{prefix} {i + 1}", side, [x, y, DECK_Z + 0.05], tkb=tkb, health=health, facing=facing) for i, (x, y) in enumerate(places)]


def at_end(cue): return {**cue, "atEnd": True}


def never_in_the_sea(s, who):
    s.row(f"(R) nobody of {who} is ever in the water", {"on": "field", "who": who, "path": "StanceStatus.Swimming", "op": "==", "value": 1}, never=True)


@scenario
def gb_deck_walk(sid):
    s = S(sid, "fb131461", "coast", "naval")
    b = swift(s, "Blue Swift", "Friend", [600, 250, 0], 0)
    riders(s, b, "Friend", [(6.0, 0.5), (6.0, -0.5), (5.9, 0.0)], "Rider")
    s.order("north at 8 m/s", 1, "Blue Swift", "MoveToLocation", target=[600, 480, 0], speed=8, arrivalRadius=15)
    s.order("the turn to the east", 14, "Blue Swift", "MoveToLocation", target=[900, 420, 0], speed=8, arrivalRadius=15)
    for i, y in enumerate((0.8, -0.8, 0.0)):
        s.order(f"rider {i + 1} to the aft deck", 14, f"Rider {i + 1}", "MoveToLocation", on="unit:Blue Swift", target=[AFT_DECK + 0.6 * (i == 2), y, DECK_Z], speed=1.4, arrivalRadius=0.4)
    s.row("(F1) all three stand on the aft deck, walked while the boat turned", {"on": "near", "in": "Blue Swift", "who": "*Rider", "quantifier": "all", "point": [AFT_DECK, 0, DECK_Z], "within": 1.6, "dz": 0.5}, before=40)
    s.row("(F2) the boat turned 80 degrees or more while they walked", {"on": "heading", "who": "Blue Swift", "since": "the turn to the east", "op": ">=", "value": 80}, before=40)
    s.row("(F3) all three are aboard, standing, at the end", at_end({"on": "aboard", "who": "*Rider", "of": "Blue Swift", "how": "standing", "quantifier": "all"}))
    never_in_the_sea(s, "*Rider")
    s.row("(R2) nobody walks through the pilot house (its walls are crossed by no one)", {"on": "throughwall", "who": "*Rider", "of": "Blue Swift"}, never=True)
    s.save("What: On coast's sea a Swift boat runs north at 8 m/s with three riders standing on its foredeck. At 14 s it turns 90 degrees to the east and the three are ordered to the aft deck: they walk along the side decks past the pilot house while the deck turns under them. Judge: (F1) all three stand on the aft deck within 26 s; (F2) the boat really turned meanwhile; (F3) they are aboard at the end. (R) nobody is ever in the water; (R2) nobody passes a wall of the pilot house. Fail: a man left standing on the foredeck, walking off the side, or through the pilot house. CE-13147 (the swift-deck template) and the path on a moving deck (CE-3768).", 45)


@scenario
def gb_two_guns_two_targets(sid):
    s = S(sid, "fb131481", "coast", "naval")
    swift(s, "Blue Swift", "Friend", [900, 350, 0], 90)
    s.vehicle("Red Boat Ahead", "Hostile", SPEEDBOAT, [1300, 480, 0], 180, health=100000)
    s.vehicle("Red Boat Astern", "Hostile", SPEEDBOAT, [500, 300, 0], 0, health=100000)
    s.order("the Swift east", 1, "Blue Swift", "MoveToLocation", target=[1050, 350, 0], speed=4, arrivalRadius=10)
    s.row("(F1) the tub gun fires at the boat ahead", {"on": "shot", "by": "Blue Tub Gun", "target": "Red Boat Ahead"}, before=30)
    s.row("(F2) the aft gun fires at the boat astern", {"on": "shot", "by": "Blue Aft Gun", "target": "Red Boat Astern"}, before=30)
    s.row("(F3) both guns fight at the same time: the aft gun still fires after the tub gun's twentieth round", {"on": "shot", "by": "Blue Aft Gun", "target": "Red Boat Astern"}, after="the tub's twentieth", before=60)
    s.anchors["the tub's twentieth"] = {"on": "shot", "by": "Blue Tub Gun", "target": "Red Boat Ahead", "n": 20}
    s.row("(R1) the aft gun never fires at the boat off the bow, outside its arc (the first 20 s)", {"on": "shot", "by": "Blue Aft Gun", "target": "Red Boat Ahead"}, never=True, before=20)
    s.row("(R2) no round of the boat's guns strikes the boat itself", {"on": "shot", "by": "*Blue", "hit": "*Blue"}, never=True)
    s.save("What: A Swift boat heads east at 4 m/s between two enemy speedboats: one 420 m ahead to port, one 400 m astern to starboard. The twin mount in the tub bears 150 degrees either side of the bow, the aft gun everywhere but 30 degrees either side of it - so each gunner has one boat in his arc and picks his own. Judge: (F1) the tub gun fires at the boat ahead; (F2) the aft gun at the one astern; (F3) both at the same time. (R1) the aft gun never fires over the bow; (R2) no round strikes the Swift. Fail: both guns on one target, one gun silent, or a gun firing outside its arc. CE-13148, FA-7.", 60)


@scenario
def gb_deck_rifles(sid):
    s = S(sid, "fb131482", "coast", "naval")
    b = swift(s, "Blue Swift", "Friend", [500, 300, 0], 90, health=100000)
    riders(s, b, "Friend", [(-3.6, 1.2), (-4.6, 0.4), (-5.6, 1.2), (6.0, 0.7)], "Rider", health=100000, facing=-90)
    r = s.vehicle("Red Boat", "Hostile", RHIB, [560, 560, 0], 90, health=100000)
    for who in ("Blue Swift", "Red Boat"):
        s.order(f"{who} east at 8 m/s", 1, who, "MoveToLocation", target=[1300, 300 if who == "Blue Swift" else 560, 0], speed=8, arrivalRadius=15)
    for i in range(1, 5):
        s.row(f"(F{i}) rider {i} fires at the enemy boat from the moving deck", {"on": "shot", "by": f"Rider {i}"}, before=60, **{"while": {"on": "field", "who": "Blue Swift", "path": "SimVelocity.Linear.0", "op": ">", "value": 5}})
    s.row("(R1) no rider's round strikes his own boat or a man of it", {"on": "shot", "by": "*Rider", "hit": "Blue Swift"}, never=True)
    s.row("(R2) under fire nobody stands upright on the open deck for 10 s", {"on": "field", "who": "*Rider", "path": "StanceStatus.CurrentStance", "op": "==", "value": "Standing", "for": 10, "fighting": True}, never=True, after="under fire")
    s.anchors["under fire"] = {"on": "shot", "by": "*Red Boat"}
    never_in_the_sea(s, "*Rider")
    s.save("What: A Swift runs east at 8 m/s with four riflemen standing on its deck; an enemy assault RHIB runs beside it 260 m to port and its bow gun fires. Judge: (F1-F4) each rider fires his own rifle while the deck moves faster than 5 m/s. (R1) nobody shoots his own boat - the pilot house is between some of them and the enemy at times; (R2) once under fire nobody stands upright in the open for 10 s - he crouches or lies behind the gunwale; (R) nobody ends in the sea. Fail: a rider who never fires, fires into the pilot house, or stands upright under fire. CE-13148, FA-15 (a man on a moving deck aims as a man standing still - its rail).", 75)


def duel(sid, prefix, red_type, description, extra):
    s = S(sid, prefix, "coast", "naval")
    b = swift(s, "Blue Swift", "Friend", [350, 300, 0], 90)
    riders(s, b, "Friend", [(-3.6, 1.2), (-5.0, -1.0)], "Blue Rider")
    if red_type == SWIFT:
        r = swift(s, "Red Swift", "Hostile", [1250, 420, 0], 270)
        riders(s, r, "Hostile", [(-3.6, 1.2), (-5.0, -1.0)], "Red Rider", tkb=RED)
        s.ents[r]["Health"]["Current"] = 340   # hit before: so the run shows a boat breaking off
    else: r = s.vehicle("Red Rhib", "Hostile", RHIB, [1400, 100, 0], 270, health=100000)   # it must last while the Swift works round it
    red = s.ents[r]["EntityInfo"]["Name"]
    s.order("Blue attacks", 1, "Blue Swift", "BoatDuel", target="unit:" + red)
    if red_type == SWIFT: s.order("Red attacks", 1, red, "BoatDuel", target="unit:Blue Swift")
    else: s.order("the RHIB runs west on its errand", 1, red, "MoveToLocation", target=[150, 100, 0], speed=7, arrivalRadius=15)   # flat out (25 m/s) nobody stays on its quarter
    s.anchors["the fight"] = {"on": "shot", "by": "*Gun"}
    boats = (("Blue Swift", red), (red, "Blue Swift")) if red_type == SWIFT else (("Blue Swift", red),)
    alive = lambda who: {"on": "field", "who": who, "path": "Health.Current", "op": ">", "value": 280}
    for me, him in boats:
        s.anchors[f"{me} badly hurt"] = {"on": "field", "who": me, "path": "Health.Current", "op": "<", "value": 280}
        s.anchors[f"{me}'s engine is out"] = {"on": "field", "who": me, "path": "ActorCapabilityState.Capabilities", "op": "==", "value": "CanShoot, CanInteract"}   # shot out: it can only lie there
        s.row(f"(F0) {me}'s forward guns are in the fight: the fifth round within 60 s", {"on": "shot", "by": me.split()[0] + " Tub Gun", "n": 5}, before=60)
        s.row(f"(R1) {me} is never stopped 10 s while it fights the duel, fit to move", {"on": "still", "who": me, "m": 5, "for": 10}, never=True, after="the fight", before=f"{me} badly hurt" if me.startswith("Red") else f"{me}'s engine is out", **{"while": {"on": "task", "who": me, "is": "BoatDuel"}})
        s.row(f"(R3) {me} never comes within 150 m of a boat still fighting", {"on": "close", "who": me, "from": him, "m": 150}, never=True, **{"while": alive(him)})
    extra(s, red)
    s.save(description, 240)


@scenario
def gb_duel(sid):
    def rows(s, red):
        for me, him in (("Blue Swift", red), (red, "Blue Swift")):
            s.row(f"(F1) {me} keeps the enemy where both guns bear (30-150 degrees off its bow) for half the time inside 900 m",
                  at_end({"on": "share", "cue": {"on": "bearing", "who": me, "of": him, "min": 30, "max": 150}, "while": {"on": "close", "who": me, "from": him, "m": 900}, "op": ">=", "value": 0.5}), before=f"{me} badly hurt")
            s.row(f"(F2) {me} below 40 % health turns away from the enemy", {"on": "bearing", "who": me, "of": him, "min": 100, "max": 180, "for": 5}, after=f"{me} badly hurt", **{"if": f"{me} badly hurt"})
        s.row("(O) one of the two is badly hurt within 240 s", {"on": "field", "who": "*Swift", "path": "Health.Current", "op": "<", "value": 280})
    duel(sid, "fb131491", SWIFT, "What: Two Swift boats, one Blue and one Red, meet at sea 900 m apart, each with two riders on deck, the Red one already damaged (340 of 700), both ordered to fight the other (BoatDuel). Judge: (F0) both boats' forward guns are in the fight within 60 s; each closes to where its heavy guns are effective and fights beam-on, so that both its guns bear, for at least half the time (F1); a boat below 40 % health turns away (F2). (R1) no boat fit to move lies stopped for 10 s in the fight - a stopped boat is a dead one; (R3) none comes within 150 m of an enemy still fighting. (O) who wins, and when, is an outcome: only that somebody is badly hurt. Fail: two boats running bow to bow, stopping to shoot, or a wreck charging on. CE-13149, FA-9 / FA-16.", rows)


@scenario
def gb_duel_vs_rhib(sid):
    def rows(s, red):
        s.row("(F1) the Swift stays abaft the RHIB's beam (its bow gun cannot bear) for half the time inside 900 m",
              at_end({"on": "share", "cue": {"on": "bearing", "who": red, "of": "Blue Swift", "min": 90, "max": 180}, "while": {"on": "close", "who": "Blue Swift", "from": red, "m": 900}, "op": ">=", "value": 0.5}))
    duel(sid, "fb131492", RHIB, "What: An assault RHIB runs west along the coast at 7 m/s, its only gun in the bow (120 degrees either side), which fires on anyone near. A Swift boat is ordered to fight it (BoatDuel). The RHIB's hull is made to last. Judge: (F0) the Swift's tub guns are firing within 60 s; (F1) the Swift works round to the RHIB's quarter, abaft its beam, and stays there for at least half of the time it is within 900 m. (R1) the Swift is never stopped 10 s while fit to move; (R3) it never comes within 150 m of a RHIB still fighting. Fail: the Swift trading fire down the RHIB's bow. CE-13149.", rows)


@scenario
def gb_man_overboard(sid):
    s = S(sid, "fb131493", "coast", "naval")
    b = swift(s, "Blue Swift", "Friend", [500, 600, 0], 90, health=100000, armed=False)
    r1 = riders(s, b, "Friend", [(1.5, 1.7)], "Rider", health=100, facing=-90)[0]
    s.ents[r1]["Sop"] = {"Name": "InertSop", "Params": {}, "Origin": "Superior"}   # a lookout who keeps standing at the rail
    quiet = {"Name": "InertSop", "Params": {}, "Origin": "Superior"}   # neither fights: the scenario is about the man who is hit
    s.aboard(b, "Rider 2", "Friend", [-4.6, 0, DECK_Z + 0.05], health=100000, Sop=quiet)
    s.man("Red Gunner", "Hostile", [530, 722, 1.0], 180, tkb=PKM, health=100000, sop=quiet)
    s.order("the Swift east along the shore", 1, "Blue Swift", "MoveToLocation", target=[800, 600, 0], speed=4, arrivalRadius=15)
    s.order("the gunner fires at the man on the side deck", 3, "Red Gunner", "FireAtTarget", targetNetworkId="unit:Rider 1", maxRounds=0, cooldownSeconds=0.2)
    s.row("(F1) the man on the side deck is hit", {"on": "field", "who": "Rider 1", "path": "Health.Current", "op": "<", "value": 100}, before=60)
    s.anchors["hit"] = {"on": "field", "who": "Rider 1", "path": "Health.Current", "op": "<", "value": 100}
    s.row("(F2) he goes over the side and is in the water", {"on": "field", "who": "Rider 1", "path": "StanceStatus.Swimming", "op": "==", "value": 1}, after="hit", before=70)
    s.row("(F3) he is no longer aboard at the end - the boat went on without him", at_end({"on": "far", "who": "Rider 1", "from": "Blue Swift", "m": 15}))
    s.row("(R1) he never lies under the surface", {"on": "field", "who": "Rider 1", "path": "SimTransform.Position.2", "op": "<", "value": -1.5}, never=True)
    s.row("(R2) the man on the aft deck, away from the edge, stays aboard", at_end({"on": "aboard", "who": "Rider 2", "of": "Blue Swift", "how": "standing"}))
    s.save("What: A Swift runs along the shore at 4 m/s, one rider on its narrow side deck, another in the middle of the aft deck. A machine gunner ashore 120 m off shoots the man on the side deck. Judge: (F1) he is hit; (F2) the hit knocks him over the low gunwale into the sea, where he floats; (F3) the boat leaves him behind. (R1) he never sinks under the surface; (R2) the man in the middle of the aft deck stays aboard. Fail: a man shot at the rail who drops dead on the side deck as if on a lawn, or one who rides on through the water. FA-11.", 80)


FERRY, JEEP = 158, 102   # the LCT car ferry (CE-5121), a HMMWV


def ferry_drive_on(sid, prefix, description, extra, run_for):
    s = S(sid, prefix, "beach-yard", "naval")
    s.vehicle("Blue Car ferry", "Friend", FERRY, [200, 411, 0], 0)   # beached bow-north, as nv-ferry-jeep-drives-off
    s.vehicle("Blue Jeep", "Friend", JEEP, [212, 487, 2.96], 90, health=300)   # 40 m up the beach, off the ramp's line and side on to it
    s.order("the jeep onto the car deck", 2, "Blue Jeep", "MoveToLocation", on="unit:Blue Car ferry", target=[4, 0, 0.85], speed=4, arrivalRadius=1)
    s.row("(F1) the jeep stands on the car deck, at its place", {"on": "near", "in": "Blue Car ferry", "who": "Blue Jeep", "point": [4, 0, 0.85], "within": 2, "dz": 0.3}, before=120)
    s.row("(F2) it is aboard: carried by the ferry", {"on": "aboard", "who": "Blue Jeep", "of": "Blue Car ferry", "how": "standing"}, before=120)
    s.row("(F5) the ramp came down for it and is up again behind it", at_end({"on": "field", "who": "Blue Car ferry", "path": "VehicleOpenings.Slots.0.State", "op": "==", "value": "Closing"}))
    s.row("(R1) it is never under the water", {"on": "field", "who": "Blue Jeep", "path": "SimTransform.Position.2", "op": "<", "value": -0.5}, never=True)
    s.row("(R2) it never passes the ferry's side", {"on": "throughwall", "who": "Blue Jeep", "of": "Blue Car ferry"}, never=True)
    extra(s)
    s.save(description, run_for)


@scenario
def nv_ferry_jeep_drives_on(sid):
    ferry_drive_on(sid, "c5123001", "What: An LCT car ferry (type 158) lies beached bow-north on the beach-yard's sand, its bow ramp up. A HMMWV stands about 40 m up the beach, side on and off the ramp's line, and is ordered to a place on the ferry's open car deck. It drives round into line with the ramp, stops clear of it, the ramp comes down, and it drives up onto the deck. Judge: (F1) it stands at its place on the car deck within 120 s and (F2) is aboard. (R1) it is never under the water; (R2) it never goes through the ferry's side. Fail: the HMMWV held at the ramp's foot, in the sea, or under the ramp as it falls. CE-5123.", lambda s: None, 130)


@scenario
def nv_ferry_jeep_round_trip(sid):
    def sail(s):
        s.order("the ferry backs off the beach and sails", 125, "Blue Car ferry", "MoveToLocation", target=[200, 83, 0], speed=6, arrivalRadius=15)
        s.row("(F3) the ferry has sailed 250 m or more", at_end({"on": "far", "who": "Blue Car ferry", "point": [200, 411], "m": 250}))
        s.row("(F4) the jeep is still at its place on the deck at the end", at_end({"on": "near", "in": "Blue Car ferry", "who": "Blue Jeep", "point": [4, 0, 0.85], "within": 2, "dz": 0.3}))
        s.row("(R3) it does not roll about on the deck: it is at its place all the time the ferry sails", at_end({"on": "share", "cue": {"on": "near", "in": "Blue Car ferry", "who": "Blue Jeep", "point": [4, 0, 0.85], "within": 2, "dz": 0.3}, "while": {"on": "far", "who": "Blue Car ferry", "point": [200, 411], "m": 5}, "op": ">=", "value": 0.99}))
    ferry_drive_on(sid, "c5123002", "What: As nv-ferry-jeep-drives-on; then at 125 s the loaded car ferry backs off the beach and sails 300 m out. Judge: (F1, F2) the HMMWV drives aboard; (F3) the ferry sails; (F4, R3) the HMMWV rides at its place on the deck all the way. (R1, R2) never under water, never through the ship's side. Fail: a HMMWV left behind on the water, or sliding on the deck. CE-5123.", sail, 330)


CRUISE = 159   # the Cinderella: 191 x 29 m, draught 6.6, a stern ramp (its lip 99.8 m aft of her centre) into a garage at z 2.13
BERTH = [250, 902.5]   # harbour-yard: her stern 2 m off the quay (y 1000), the lip on it


def harbour(sid, prefix, hold=None, out=None, swings=False):
    """The Cinderella ordered along a route with a berth at harbour-yard's quay; the rows every berth has. Unless she `swings` (from off the quay, bow to it: 8 minutes), she lies stern-to, 40 m off."""
    s = S(sid, prefix, "harbour-yard", "naval")
    approach = [250, 700] if swings else [250, 862]
    s.moored_by = 480 if swings else 60
    s.vehicle("Cinderella", "Friend", CRUISE, [250, 560, 0] if swings else [250, 861, 0], 0 if swings else 180)
    s.route = s.guid()
    moor = {"X": BERTH[0], "Y": BERTH[1], "Z": 0, "TargetSpeed": 1.5, "Kind": "Moor", **(hold or {})}
    points = [{"X": approach[0], "Y": approach[1], "Z": 0, "TargetSpeed": 6}, moor] + ([{"X": out[0], "Y": out[1], "Z": 0, "TargetSpeed": 6}] if out else [])
    s.ents[s.route] = {"SimTransform": {"Position": approach + [0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": 8802}, "EntityInfo": {"Name": "Berth route", "ForceId": "Friend"},
                       "RoutePlan": {"Waypoints": points, "IsLoop": False}}
    s.order("start", 1, "Cinderella", "FollowRoute", routeEntityId=s.route, speed=6)
    s.anchors["moors"] = {"on": "field", "who": "Cinderella", "path": "Moored.State", "op": "==", "value": "Moored"}
    s.row("(F1) she is moored within 0.5 m of the berth", {"on": "near", "who": "Cinderella", "point": BERTH, "within": 0.5}, before=s.moored_by)
    s.row("(F2) moored", s.anchors["moors"], before=s.moored_by)
    if swings: s.row("(F3) stern to the quay: turned right about, within 2 degrees", {"on": "heading", "who": "Cinderella", "since": "start", "op": ">=", "value": 178}, before=s.moored_by)
    s.row("(R1) her stern never meets the quay", {"on": "field", "who": "Cinderella", "path": "SimTransform.Position.1", "op": ">", "value": BERTH[1] + 0.6}, never=True)
    s.row("(R2) she is never aground or blocked", {"on": "field", "who": "Cinderella", "path": "NavigationStatus.Result", "op": "in", "value": ["FailedBlocked", "FailedUnreachable"]}, never=True)
    return s


def marines(s, n):
    """n marines on the quay by the ramp, ordered to embark once she is moored; the ramp opens for them, and not before."""
    men = []
    for i in range(n):
        g = s.guid(); men.append(g)
        s.ents[g] = {"SimTransform": {"Position": [252 + 2 * i, 1012, 2], "Rotation": rot(180)}, "TkbIdentity": {"TkbType": MAN}, "EntityInfo": {"Name": f"Blue Marine {i + 1}", "ForceId": "Friend"},
                     "Health": {"Current": 100, "Max": 100}}
        s.order(f"marine {i + 1} embarks", s.moored_by + 5, f"Blue Marine {i + 1}", "Embark", vehicle="unit:Cinderella", speed=2)
    ramp = {"on": "field", "who": "Cinderella", "path": "VehicleOpenings.Slots.0.State", "op": "in", "value": ["Opening", "Open"]}
    s.row("(F4) her stern ramp opens once she is moored", ramp, after=s.moored_by)
    s.row("(R3) no ramp open before that", ramp, never=True, before=s.moored_by - 10)
    s.row("(R4) nobody is ever in the water", {"on": "field", "who": "*Blue Marine", "path": "StanceStatus.Swimming", "op": "==", "value": 1}, never=True)
    return men


ALL_ABOARD = {"on": "aboard", "who": "*Blue Marine", "of": "Cinderella", "how": "seated", "quantifier": "all"}


@scenario
def os_cinderella_berths_astern(sid):
    s = harbour(sid, "c5132001", {"Hold": "Seconds", "HoldSeconds": 30}, [250, 450], swings=True)
    s.row("(F4) she leaves ahead and reaches the last waypoint", at_end({"on": "near", "who": "Cinderella", "point": [250, 450], "within": 60}))
    s.row("(R3) moored, she holds her heading until she has left the berth", {"on": "heading", "who": "Cinderella", "since": "moors", "op": ">", "value": 2}, never=True, before=600)
    s.save("What: The Cinderella (type 159, 191 m, her ramp at the stern) lies off a quay, bow toward it, and sails a route with a berth. At the approach point 200 m off the berth she stops, swings on the spot until her stern faces the quay, goes astern and moors; after 30 s she leaves ahead. Judge: (F1-F3) moored within 0.5 m and 2 degrees, stern to the quay; (F4) she sails out again. (R1) her stern never touches the quay; (R2) never aground while swinging; (R3) she goes straight out. Fail: she lies bow to the quay, or swings over it. CE-5132.", 780)


@scenario
def os_carrier_docks(sid):
    s = harbour(sid, "c5084002")
    marines(s, 1)
    s.save("What: The Cinderella, lying stern-to 40 m off the quay, goes astern into her berth and stays; at 65 s a marine waiting there is ordered aboard, and her stern ramp comes down onto the quay for him. Judge: (F1, F2) moored within 0.5 m; (F4) the ramp opens once she is moored, (R3) never before. (R1, R2) she never meets the quay and never goes aground; (R4) nobody in the water. CE-5084, CE-5132.", 110)


@scenario
def os_carrier_loads(sid):
    s = harbour(sid, "c5084003")
    marines(s, 4)
    s.vehicle("Blue Jeep", "Friend", 111, [270, 1050, 2], 270)
    s.order("the jeep into the garage", s.moored_by + 5, "Blue Jeep", "MoveToLocation", on="unit:Cinderella", target=[-50, 0, 2.13], speed=4, arrivalRadius=1.5)
    s.row("(F5) all four marines are aboard, in their seats", ALL_ABOARD, before=250)
    s.row("(F6) the jeep stands in the garage, at its place", {"on": "near", "in": "Cinderella", "who": "Blue Jeep", "point": [-50, 0, 2.13], "within": 2.5, "dz": 0.3}, before=250)
    s.row("(R5) the jeep never goes through her side", {"on": "throughwall", "who": "Blue Jeep", "of": "Cinderella"}, never=True)
    s.row("(R6) the jeep is never in the water", {"on": "field", "who": "Blue Jeep", "path": "SimTransform.Position.2", "op": "<", "value": 1.5}, never=True)
    s.row("(R7) she never moves while moored", {"on": "far", "who": "Cinderella", "point": BERTH, "m": 0.6}, never=True, after=s.moored_by)
    s.save("What: The Cinderella berths stern-first at the quay, where four marines and a jeep wait. At 65 s, all at once, the marines are ordered to embark and the jeep to a place in her garage: the men wait at the ramp's foot, the jeep stands off behind them, and when the stern ramp is down the men go aboard first, then the jeep (CE-16032). Judge: (F5) all four marines aboard, in their seats, and (F6) the jeep parked in the garage before 250 s. (R4) nobody in the water; (R5, R6) the jeep never goes through her side or off the quay's edge; (R7) she lies still. Fail: anyone in the sea, or the jeep stuck on the quay. CE-5084, CE-5112, CE-5123.", 260)


@scenario
def os_carrier_sails(sid):
    s = harbour(sid, "c5084004", {"Hold": "Pickup"}, [250, 450])
    men = marines(s, 4)
    squad = s.squad("Landing Squad", "Friend", [255, 1014, 2], 0)   # a Pickup waits for a UNIT: every man of it seated aboard
    for i, g in enumerate(men): s.ents[g]["UnitSubordinate"] = {"CommanderGuid": squad, "Designation": "SquadLeader" if i == 0 else "Wingman"}
    s.ents[s.route]["RoutePlan"]["Waypoints"][1]["HoldUnit"] = squad
    s.row("(F5) the marines are aboard, in their seats, at the end", at_end(ALL_ABOARD))
    s.row("(F6) she reaches the last waypoint", at_end({"on": "near", "who": "Cinderella", "point": [250, 450], "within": 60}))
    s.row("(R5) no ramp open away from the berth", {"on": "share", "cue": {"on": "field", "who": "Cinderella", "path": "VehicleOpenings.Slots.0.State", "op": "in", "value": ["Opening", "Open"]},
                                                      "while": {"on": "far", "who": "Cinderella", "point": BERTH, "m": 1}, "op": "<=", "value": 0, "atEnd": True})
    s.save("What: The Cinderella berths stern-first at the quay with a Pickup hold for a squad of four marines. They embark over the stern ramp; with them aboard she shuts it, goes ahead to the approach point and sails on (OS-R7). Judge: (F5) they are still aboard at the end; (F6) she reaches the last waypoint. (R3, R5) the ramp is open only at the berth; (R4) nobody in the water. Fail: she leaves someone on the quay, or sails with the ramp down. CE-5084, CE-5132.", 340)


# ── the bus ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

FLOOR = 0.35


def bus(s, at, heading, seated=0, standing=(), who="Passenger", man=2004, health=100, driver=True, bus_health=None):
    v = s.vehicle("Blue Bus", "Friend", BUS, at, heading, health=bus_health)
    men = {}
    if driver: men[0] = s.aboard(v, "Bus Driver", "Friend", [5.2, 0.7, 0.9], tkb=man, health=100000)
    for i in range(1, seated + 1): men[i] = s.aboard(v, f"{who} {i}", "Friend", [4.5 - 0.8 * i, 0.8 if i % 2 else -0.8, 0.9], tkb=man, health=health)
    for k, (x, y) in enumerate(standing): s.aboard(v, f"{who} {seated + k + 1}", "Friend", [x, y, FLOOR + 0.05], tkb=man, health=health)
    s.seat(v, men)
    return v


@scenario
def bus_ride(sid):
    s = S(sid, "fb375601", RANGE, "vehicles")
    bus(s, [-250, -40, 0], 90, seated=11, standing=[(2.6, 0), (0.6, 0.2), (-1.0, -0.2), (-2.8, 0)])
    s.order("the bus east", 2, "Blue Bus", "MoveToLocation", target=[250, -40, 0], speed=12, arrivalRadius=8)
    s.row("(F1) the bus arrives", {"on": "near", "who": "Blue Bus", "point": [250, -40], "within": 15}, before=85)
    s.row("(F2) eleven ride seated to the end", at_end({"on": "aboard", "who": "*Passenger", "of": "Blue Bus", "how": "seated", "quantifier": "atLeast:11"}))
    s.row("(F3) four ride standing to the end", at_end({"on": "aboard", "who": "*Passenger", "of": "Blue Bus", "how": "standing", "quantifier": "atLeast:4"}))
    s.row("(F4) the seated men sit apart, at their own seats: the first and the last seat are 5 m or more apart", {"on": "far", "who": "Passenger 1", "from": "Passenger 11", "m": 5}, before=5)
    s.row("(R1) nobody passes a wall of the bus", {"on": "throughwall", "who": "*Passenger", "of": "Blue Bus"}, never=True)
    s.row("(R2) nobody is ever farther than 7 m from the bus' centre", {"on": "far", "who": "*Passenger", "from": "Blue Bus", "m": 7}, never=True)
    s.save("What: A city bus with a driver, eleven seated soldiers and four standing in the aisle drives 500 m east. Judge: (F1) it arrives; (F2) eleven are still seated and (F3) four still standing at the end; (F4) each seated man sits at his own seat along the saloon, not stacked on one point. (R1) nobody passes a wall; (R2) nobody is left behind on the road. Fail: a standing man left in the road, a man outside the hull, everybody at one spot. CE-3756 / CE-3758.", 90)


@scenario
def bus_window_shot(sid):
    s = S(sid, "fb375401", RANGE, "vehicles")
    bus(s, [0, -40, 0], 90, seated=0, driver=False, bus_health=10000)
    s.man("Red Rifleman", "Hostile", [0, 0, 0], 180, tkb=RED, sop={"Name": "InertSop", "Params": {}, "Origin": "Superior"})
    s.row("(F1) the pane is whole before the shots", {"on": "window", "of": "Blue Bus", "point": [0.05, 1.22], "within": 1, "is": "intact"}, before=2)
    s.order("the rifleman fires at the fourth window", 3, "Red Rifleman", "FireAtPoint", x=-0.15, y=-38.78, z=1.35, mount=0, rounds=10, cooldownSeconds=0.4)
    s.row("(F2) he fires", {"on": "shot", "by": "Red Rifleman"}, before=15)
    s.row("(F3) that pane is broken", {"on": "window", "of": "Blue Bus", "point": [-0.15, 1.22], "within": 1, "is": "broken"}, before=30)
    s.row("(R1) the window at the back of the bus, never fired at, stays whole", {"on": "window", "of": "Blue Bus", "point": [4.65, 1.22], "within": 0.8, "is": "broken"}, never=True)
    s.save("What: A rifleman 40 m from a parked, empty bus fires ten rounds at one of its side windows. Judge: (F1) the pane is whole at first; (F2) he fires; (F3) that pane breaks. (R1) the bus' other windows, never fired at, stay whole. Fail: a bus window that never cracks, or every window breaking at once. CE-3754.", 35)


@scenario
def bus_stand_and_sit(sid):
    s = S(sid, "fb375901", RANGE, "vehicles")
    v = bus(s, [0, -40, 0], 90, seated=6)
    for i in range(1, 5):
        s.order(f"passenger {i} gets out", 3 + 0.5 * i, f"Passenger {i}", "Disembark")
        s.order(f"passenger {i} to the line", 35, f"Passenger {i}", "MoveToLocation", target=[-2 + 1.5 * i, -52, 0], speed=1.4, arrivalRadius=0.7)
    s.order("passenger 5 stands up", 4, "Passenger 5", "StandUp")
    s.order("passenger 5 sits down again", 14, "Passenger 5", "SitDown")
    s.row("(F1) all four are out, 10 m from the bus", {"on": "field", "who": "*Passenger", "path": "SimTransform.Position.1", "op": "<", "value": -50, "quantifier": "atLeast:4"}, before=60)
    s.row("(F2) passenger 5 stood in the aisle", {"on": "aboard", "who": "Passenger 5", "of": "Blue Bus", "how": "standing"}, after="passenger 5 stands up", before=14)
    s.row("(F3) and sat down again", {"on": "aboard", "who": "Passenger 5", "of": "Blue Bus", "how": "seated"}, after="passenger 5 sits down again", before=30)
    s.row("(R1) nobody passes a wall - they leave by the doors", {"on": "throughwall", "who": "*Passenger", "of": "Blue Bus"}, never=True)
    s.row("(R2) passenger 6, given no order, keeps his seat", {"on": "aboard", "who": "Passenger 6", "of": "Blue Bus", "how": "standing"}, never=True)
    s.save("What: A parked bus with six seated soldiers. Four are ordered out, and at 35 s to a line 12 m beside it: each stands up, walks the aisle to a door, waits for it to open and steps out. The fifth is told to stand up and then to sit down again; the sixth is told nothing. Judge: (F1) the four are out within a minute; (F2, F3) the fifth stood in the aisle and sat again. (R1) nobody passes a wall; (R2) the sixth keeps his seat. Fail: men appearing outside the hull, walking through its side, or a door that never opens. CE-3757 / CE-3759.", 65)


@scenario
def bus_under_fire(sid):
    s = S(sid, "fb376101", RANGE, "vehicles")
    bus(s, [0, -40, 0], 90, seated=8, bus_health=10000, health=400)
    s.man("Red Gunner", "Hostile", [0, 60, 0], 180, tkb=PKM, health=100000)
    s.order("the gunner rakes the windows", 4, "Red Gunner", "FireAtPoint", x=0, y=-38.8, z=1.4, mount=0, rounds=120, cooldownSeconds=0.1)
    s.anchors["under fire"] = {"on": "shot", "by": "Red Gunner"}
    s.row("(F1) nobody still able sits in his seat 6 s after the first round", {"on": "aboard", "who": "*Passenger", "of": "Blue Bus", "how": "seated", "fighting": True}, never=True, after="under fire+6")
    s.row("(F2) somebody drops to the floor of the bus", {"on": "field", "who": "*Passenger", "path": "StanceStatus.CurrentStance", "op": "==", "value": "Prone"}, after="under fire", before="under fire+8", **{"while": {"on": "aboard", "who": "*Passenger", "of": "Blue Bus", "how": "standing"}})
    s.row("(F3) four or more get out on the side away from the fire", {"on": "field", "who": "*Passenger", "path": "SimTransform.Position.1", "op": "<", "value": -41.28, "quantifier": "atLeast:4"}, after="under fire", before=60)
    s.row("(R1) nobody passes a wall", {"on": "throughwall", "who": "*Passenger", "of": "Blue Bus"}, never=True)
    s.row("(R2) nobody runs out toward the gun", {"on": "field", "who": "*Passenger", "path": "SimTransform.Position.1", "op": ">", "value": -38}, never=True)
    s.save("What: A parked bus, eight soldiers seated in it, comes under machine-gun fire from 100 m on its left side; its doors are on the right. Judge: (F1) within 6 s nobody able to move is still sitting at a window; (F2) men drop to the floor; (F3) at least four break out through the doors, on the side away from the gun. (R1) nobody passes a wall; (R2) nobody runs out toward the gun. Fail: passengers sitting upright while the bus is shot to pieces. CE-3761.", 65)


@scenario
def bus_firefight_moving(sid):
    s = S(sid, "fb131465", RANGE, "vehicles")
    v = bus(s, [-260, -40, 0], 90, seated=0, bus_health=10000)
    for i in range(8):
        s.man(f"Trooper {i + 1}", "Friend", [-196 - 1.5 * (i % 4), -46 - 1.5 * (i // 4), 0], 0, tkb=2004, health=400)
    for i in range(5):
        s.man(f"Red {i + 1}", "Hostile", [60 + 6 * i, -5 + 2 * (i % 2), 0], 200, tkb=RED, health=400)
    s.order("the bus pulls in", 1, "Blue Bus", "MoveToLocation", target=[-200, -40, 0], speed=8, arrivalRadius=2)
    for i in range(8): s.order(f"Trooper {i + 1} boards", 14, f"Trooper {i + 1}", "Embark", vehicle="unit:Blue Bus", speed=2)
    s.order("the bus drives off", 50, "Blue Bus", "MoveToLocation", target=[260, -40, 0], speed=10, arrivalRadius=8)
    moving = {"while": {"on": "field", "who": "Blue Bus", "path": "SimVelocity.Linear.0", "op": ">", "value": 5}}
    s.row("(F1) all eight are aboard before it leaves", {"on": "aboard", "who": "*Trooper", "of": "Blue Bus", "quantifier": "atLeast:8"}, before="the bus drives off")
    s.row("(F2) a man in the bus fires while it moves", {"on": "shot", "by": "*Trooper"}, after="the bus drives off", **moving)
    s.row("(F3) Red rounds hit the bus while it moves: its hull takes damage", {"on": "field", "who": "Blue Bus", "path": "Health.Current", "op": "<", "value": 9950}, after="the bus drives off", **moving)
    s.row("(F4) a window of the bus is broken", {"on": "window", "of": "Blue Bus", "is": "broken"}, after="the bus drives off")
    s.row("(F5) a round comes through a window and hits a man inside", {"on": "shot", "by": "*Red ", "hit": "*Trooper", "through": "glass", "notThrough": "hull"}, after="the bus drives off", **moving)
    s.row("(R1) nobody passes a wall of the bus - only its doors", {"on": "throughwall", "who": "*Trooper", "of": "Blue Bus"}, never=True)
    s.row("(R2) nobody is outside the bus while it moves", {"on": "far", "who": "*Trooper", "from": "Blue Bus", "m": 8}, never=True, after="the bus drives off", **moving)
    s.row("(O) the bus gets through, or stops, within 140 s", {"on": "still", "who": "Blue Bus", "m": 2, "for": 5}, after="the bus drives off")
    s.save("What: Eight Blue soldiers wait at a stop. A city bus pulls in, they board through its doors, and it drives off at 10 m/s; after 260 m a Red fire team 35 m from the road opens fire on it. Judge: (F1) all eight are aboard before it leaves; (F2) men in the bus fire out of it while it moves; (F3) Red rounds hit the moving bus, (F4) break its windows and (F5) one comes through a window and hits a man inside. (R1) nobody passes a wall; (R2) nobody is left outside while it moves. (O) whether it gets through is an outcome. Fail: men who sit through the ambush without firing, rounds that never reach anybody, windows that never break. FA-1 / B5: CE-3754 ... CE-3761.", 150)


@scenario
def hv_squad_boards_one(sid):
    """CE-18062 - one empty HMMWV seats five: its driver's and its gunner's seats are taken by the squad; a crewed one keeps its gunner."""
    s = S(sid, "fb180621", RANGE, "vehicles")
    for name, tkb, y, men in (("Empty", 111, 0, 5), ("Crewed", 102, 60, 3)):
        v = s.vehicle(f"{name} HMMWV", "Friend", tkb, [0, y, 0], 90)
        squad = s.squad(f"{name} Section", "Friend", [-14, y - 6, 0], 0)
        for i in range(men):
            s.man(f"{name} Soldier {i + 1}", "Friend", [-14 - 1.5 * i, y - 6, 0], 90, tkb=MAN, commander=squad, designation="SquadLeader" if i == 0 else "Wingman")
        s.order(f"{name.lower()}: board", 2, f"{name} Section", "SquadEmbark", vehicle=f"unit:{name} HMMWV", timeoutSeconds=60)
        s.row(f"(F{1 + 2 * (men == 3)}) every man of the {name.lower()} one's squad is seated in it", {"on": "aboard", "who": f"*{name} Soldier", "of": f"{name} HMMWV", "how": "seated", "quantifier": "all"}, before=45)
        s.order(f"{name.lower()}: drive off", 50, f"{name} HMMWV", "MoveToLocation", target=[150, y, 0], speed=8, arrivalRadius=8)
        s.row(f"(F{2 + 2 * (men == 3)}) the {name.lower()} one drives off with all of them", at_end({"on": "aboard", "who": f"*{name} Soldier", "of": f"{name} HMMWV", "how": "seated", "quantifier": "all"}))
        s.row(f"... and is 150 m on ({name.lower()})", at_end({"on": "near", "who": f"{name} HMMWV", "point": [150, y], "within": 15}))
    s.row("(F5) a man of the squad drives the empty one", at_end({"on": "field", "who": "Empty Soldier 2", "path": "IsEmbarkedTag.Seat", "op": "==", "value": 5}))
    s.row("(F6) the next stands at its roof gun", at_end({"on": "field", "who": "Empty Soldier 3", "path": "IsEmbarkedTag.Seat", "op": "==", "value": 3}))
    s.row("(R1) nobody of the crewed one's squad takes its gun or its wheel", {"on": "field", "who": "*Crewed Soldier", "path": "IsEmbarkedTag.Seat", "op": ">=", "value": 3}, never=True)
    s.save("What: Two parked HMMWVs. A section of five boards the one that has no crew, a section of three boards the one that has its gunner; then both drive 150 m east. Judge: (F1) all five sit in the empty one within 45 s and (F2) ride off in it, (F5) one of them at the wheel and (F6) one at the roof gun; (F3, F4) the three ride in the crewed one, and (R1) none of them takes its crew's seats.", 80)


@scenario
def gb_gunner_holds_fire(sid):
    """CE-18054 (R-4447) - Hold fire set on a boat holds her gunners; a gunner's own order still wins. A boat, not a truck: an HMMWV's own brain fires its roof gun."""
    s = S(sid, "fb180541", "beach-yard", "naval")
    hold = {"Fire": "HoldFire", "Reactions": "React", "SetBy": "Superior", "ForceLevel": "Lethal"}
    for name, x in (("Held", 80), ("Own", 320)):
        s.ents[swift(s, f"{name} Swift", "Friend", [x, 250, 0], 0)]["Roe"] = dict(hold)
        g = s.man(f"{name} Target", "Hostile", [x, 500, 3], 180, tkb=RED, health=100000)
        s.ents[g]["Roe"] = dict(hold, Reactions="StayOnTask")
    next(e for e in s.ents.values() if e["EntityInfo"]["Name"] == "Own Tub Gunner")["Roe"] = dict(hold, Fire="FireAtWill")
    s.do.append({"name": "released", "at": 25, "set": {"who": "Held Swift", "component": "Roe", "patch": {"Fire": "FireAtWill"}}})
    s.row("(F1) the gunner whose own order is to fire at will fires, though his boat holds", {"on": "shot", "by": "Own Tub Gun"}, before=20)
    s.row("(R1) no gun of the boat told to hold fire fires", {"on": "shot", "by": "*Held"}, never=True, before="released")
    s.row("(R2) nor does the other gunner of the second boat, who has no order of his own", {"on": "shot", "by": "Own Aft Gun"}, never=True)
    s.row("(F2) told to fire at will, the first boat's gunner opens fire", {"on": "shot", "by": "Held Tub Gun"}, after="released", before=45)
    s.save("What: Two Swift boats lie 200 m off a beach, their gunners at their guns, an enemy standing on the sand ahead of each. Both boats are set to Hold fire; the second one's tub gunner has an order of his own to fire at will. At 25 s the first boat is set to Fire at will. Judge: (F1) that tub gunner fires - his own order wins; (R1) nobody on the first boat fires while she holds, (R2) nor does the second boat's aft gunner; (F2) the first boat's tub gunner opens fire once she is released.", 50)


if __name__ == "__main__":
    for name in (sys.argv[1:] or SCENARIOS): SCENARIOS[name](name)
