#!/usr/bin/env python3
"""CE-4619 (RS-6b) — writes scenarios/demos/air/rs-transit-react: a UH-60 on a Move and a DroneRecon drone, both inside the radar SAM's coverage.

The SAM and its truck are copied from sam-site (CE-4617); the attackers are dropped. Usage: python3 scripts/gen-rs-transit-react.py
"""
import json, os, copy

ROOT = os.path.join(os.path.dirname(__file__), "..", "scenarios", "demos", "air")
src = json.load(open(os.path.join(ROOT, "sam-site", "scenario.json")))
G = "c4619b60-0000-4000-8000-0000000000"
SAM, TRUCK = "c4617b60-0000-4000-8000-000000000001", "c4617b60-0000-4000-8000-000000000002"

ents = {}
for old in (SAM, TRUCK):
    ents[old.replace("c4617b60", "c4619b60")] = src["entities"][old]
ents[G + "10"] = {
    "SimTransform": {"Position": [-600, 300, 102], "Rotation": [0, 0, 0, 1]},
    "TkbIdentity": {"TkbType": 404},
    "EntityInfo": {"Name": "UH-60", "ForceId": "Friend"},
    "Health": {"Current": 800, "Max": 800},
    "TargetMemory": {"Entries": []},
    "Behavior": {"Name": "AirPlatformMove", "Params": {"Location": [1300, 300, 0], "Speed": 40}, "Origin": "Superior"},
}
ents[G + "11"] = {
    "SimTransform": {"Position": [1000, 500, 82], "Rotation": [0, 0, 0, 1]},
    "TkbIdentity": {"TkbType": 407},
    "EntityInfo": {"Name": "Recon Drone", "ForceId": "Friend"},
    "Health": {"Current": 100, "Max": 100},
    "TargetMemory": {"Entries": []},
    "Behavior": {"Name": "DroneRecon", "Params": {"Location": [1050, 550, 0], "RadiusM": 150, "HeightAgl": 80}, "Origin": "Superior"},
}

desc = ("What: a transit and a recon drone escape a TRACKING radar (CE-4619 RS-6b, docs/designs/air-attack/DESIGN_Radar_SAM.md §8). The radar SAM of "
        "sam-site on city-battle's hill at (1404, 736) with its 'Red Truck'; a 'UH-60' flying a plain Move east along y=300 across the radar's coverage, "
        "and a 'Recon Drone' circling (1050, 550) at 80 m over the ground, 350 m from the hill. Judge: (1) the SAM's radar tracks each (each is warned "
        "TRACKED) (2) each drops to 10 m above the ground - below 17 m here, the ground is 2 m - within 30 s of being tracked, below the radar's clutter floor "
        "(3) the UH-60 still reaches its Move point (4) after the warning clears the drone climbs back to its recon height (over 60 m). Fixed seeds; "
        "whether a missile hits may vary. Check: --verify rs-transit-react")
doc = {"$meta": src["$meta"], "header": dict(src["header"], description=desc), "entities": ents}
out = os.path.join(ROOT, "rs-transit-react")
os.makedirs(out, exist_ok=True)
json.dump(doc, open(os.path.join(out, "scenario.json"), "w"), indent=2)

def tracked(who): return {"on": "field", "who": who, "path": "RadarWarning.Level", "op": "in", "value": ["Tracked", 2]}
def low(who, anchor): return {"name": f"{who} is below 15 m above the ground within 30 s of being tracked", "on": "field", "who": who,
                               "path": "SimTransform.Position.2", "op": "<", "value": 17, "after": anchor, "before": anchor + "+30"}
checks = {
    "$doc": "docs/designs/air-attack/DESIGN_Radar_SAM.md §8 RS-6b (CE-4619) — a transit and a recon drone escape a tracking radar. The ground is flat (2 m) along both paths, so 15 m above it is Z < 17. Fixed seeds; a hit or a miss may vary (not checked).",
    "runFor": 120,
    "golden": {"every": 10},
    "anchors": {"uhTracked": tracked("UH-60"), "droneTracked": tracked("Recon Drone")},
    "expect": [
        dict(name="the UH-60 is warned TRACKED", **tracked("UH-60")),
        dict(name="the recon drone is warned TRACKED", **tracked("Recon Drone")),
        low("UH-60", "uhTracked"),
        low("Recon Drone", "droneTracked"),
        {"name": "the UH-60 reaches its Move point", "on": "close", "who": "UH-60", "point": [1300, 300], "m": 150},
        {"name": "the recon drone is back at its recon height (over 60 m) after the warning clears", "on": "field", "who": "Recon Drone",
         "path": "SimTransform.Position.2", "op": ">", "value": 60, "after": "droneTracked+15"},
    ],
}
json.dump(checks, open(os.path.join(out, "checks.json"), "w"), indent=2)
print("wrote", out)
