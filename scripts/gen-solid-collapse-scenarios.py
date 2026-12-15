#!/usr/bin/env python3
"""gen-solid-collapse-scenarios.py - writes the CE-11116 feature scenarios (docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md section 6 P-7) on the solid-yard terrain:
  sc-garage-shelled      a howitzer shell on a garage, on a shed and on a 100 m2 solid house: two heaps, the house stands
  sc-tank-through-garage a ramming tank drives through a garage; a ramming car and an IFV are held by their sheds
  sc-dozer-sheds         a bulldozer pushes through a row of five sheds
checks.json is written beside each scenario.json by hand (the expectations are the judgement); this script writes the scenarios only. Run from the repo root."""
import json
import os

BASE = os.path.join("scenarios", "demos", "buildings-and-doors")


def guid(n, k):
    return "c1116%03d-0000-4000-8000-%012d" % (n, k)


def vehicle(n, k, name, tkb, x, y, force="Friend", health=3000, sop="BasicVehicleSop", extra=None):
    e = {"SimTransform": {"Position": [x, y, 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": tkb}, "EntityInfo": {"Name": name, "ForceId": force},
         "Health": {"Current": health, "Max": health}, "TargetMemory": {"Entries": []}, "Sop": {"Name": sop, "Params": {}, "Origin": "Superior"}}
    if extra: e.update(extra)
    return guid(n, k), e


def man(n, k, name, x, y, force="Hostile"):
    return guid(n, k), {"SimTransform": {"Position": [x, y, 0], "Rotation": [0, 0, 0, 1]}, "Health": {"Current": 100, "Max": 100}, "TkbIdentity": {"TkbType": 2002},
                        "EntityInfo": {"Name": name, "ForceId": force}, "TargetMemory": {"Entries": []},
                        "Behavior": {"Name": "HoldStance", "Params": {"stance": "Standing"}, "Origin": "Superior"}, "Sop": {"Name": "InertSop", "Params": {}, "Origin": "Superior"}}


def write(name, description, entities):
    d = {"$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
         "header": {"subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "solid-yard", "description": description},
         "entities": dict(entities)}
    out = os.path.join(BASE, name)
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "scenario.json"), "w") as f:
        json.dump(d, f, indent=1)
        f.write("\n")
    print("wrote", out)


def plan(points, rounds=3):
    """A mission plan: fire `rounds` at each (x, y, z) in turn (FireAtPoint, mount 0 = the main gun's loaded round), each task starting when the last one finished."""
    tasks = []
    for i, (x, y, z) in enumerate(points):
        tasks.append({"TaskId": "c1116001-0000-4000-9000-%012d" % (i + 1), "ExecutingEngine": "", "BehaviorName": "FireAtPoint",
                      "BehaviorParams": {"x": x, "y": y, "z": z, "mount": 0, "rounds": rounds, "cooldownSeconds": 1.0}, "Triggers": [{"Type": "BehaviorFinished", "Params": ""}]})
    return {"PlanData": {"ActiveTaskId": tasks[0]["TaskId"], "Tasks": tasks}}


# 1. a tank shells a garage, a shed and a solid house: it is ordered to fire at each building's west wall
write("sc-garage-shelled",
      "What: CE-11116 (R-11025) feature scenario on solid-yard - solid buildings collapse under a tank's shell. 'Shell Gun' (M109 155 mm self-propelled howitzer, 20, 60) is ordered to fire three rounds at the west wall of Garage 1 "
      "(6 x 3.5 = 21 m2, pitched roof), then Shed 1 (4 x 3 = 12 m2), then Solid House 1 (10 x 10 = 100 m2). Its 155 mm HE round carries 6.6 kg of explosive: enough to flatten a solid of up to ~94 m2, not the 100 m2 house (0.07 kg per m2 = 7 kg). "
      "Judge: the gun fires; Garage 1 (with its roof cap) and Shed 1 are COLLAPSED; Solid House 1 still STANDS. See checks.json.",
      [vehicle(1, 1, "Shell Gun", 107, 20, 60, extra={"MissionPlan": plan([(100.1, 39.75, 1.2), (100.1, 69.5, 1.2), (100.1, 95, 1.4)])})])


def move_plan(x, y, speed=6):
    return {"PlanData": {"ActiveTaskId": "c1116002-0000-4000-9000-000000000001", "Tasks": [
        {"TaskId": "c1116002-0000-4000-9000-000000000001", "ExecutingEngine": "", "BehaviorName": "RamTarget",
         "BehaviorParams": {"At": [x, y, 0], "Speed": speed}, "Triggers": []}]}}


# 2. a ramming tank drives through a garage; a ramming car and an IFV are held by their sheds (each in its own lane, 20 m apart)
write("sc-tank-through-garage",
      "What: CE-11116 (R-11025, P-5) feature scenario on solid-yard - a hull that may break what it meets (a RamTarget task: its RamOrder is the player-driven rule's twin) meets a SOLID building. Three lanes, west to east, each hull starting at x 140 (inside the 50 m run-in of its goal, so it drives the straight line) and ordered to (185, lane): "
      "'Ram Tank' (M1, y 130) meets Garage T1 (6 x 3 = 18 m2) at x 160: its contact row has `solids` (up to 40 m2), so the garage COLLAPSES and the tank drives on through; "
      "'Ram Car' (pickup, y 150) meets Shed T2 (4 x 3 = 12 m2) and 'Ram IFV' (Bradley, y 170) meets Shed T3: their rows have no `solids`, so both are HELD and their sheds STAND. "
      "Judge: see checks.json.",
      [vehicle(2, 1, "Ram Tank", 100, 140, 130, extra={"MissionPlan": move_plan(185, 130)}),
       vehicle(2, 2, "Ram Car", 106, 140, 150, extra={"MissionPlan": move_plan(185, 150)}),
       vehicle(2, 3, "Ram IFV", 101, 140, 170, extra={"MissionPlan": move_plan(185, 170)})])


def legs(points, speed=4):
    tasks = []
    for i, (x, y) in enumerate(points):
        tasks.append({"TaskId": "c1116003-0000-4000-9000-%012d" % (i + 1), "ExecutingEngine": "", "BehaviorName": "RamTarget",
                      "BehaviorParams": {"At": [x, y, 0], "Speed": speed}, "Triggers": [{"Type": "BehaviorFinished", "Params": ""}]})
    return {"PlanData": {"ActiveTaskId": tasks[0]["TaskId"], "Tasks": tasks}}


# 3. a bulldozer pushes through a row of five sheds: one RamTarget leg (inside the 50 m run-in) between each pair
write("sc-dozer-sheds",
      "What: CE-11116 (R-11025, P-5) feature scenario on solid-yard - a bulldozer pushes through a ROW of five sheds (Shed D1..D5, 4 x 3 = 12 m2, every 20 m along y 100, x 250..334). 'Dozer' (D9-class, 225, 100) "
      "drives east in five straight legs of a RamTarget plan (each leg starts inside the 50 m run-in of its goal): the bulldozer contact row has `solids` (up to 40 m2), so each shed COLLAPSES under the blade "
      "and the dozer drives across the heap (the shipped solids.json: a heap of 18 %, under the hull's step). Judge: all five sheds COLLAPSED; the dozer ends past the last one.",
      [vehicle(3, 1, "Dozer", 112, 225, 100, health=1000, extra={"MissionPlan": legs([(262, 100), (282, 100), (302, 100), (322, 100), (345, 100)])})])
