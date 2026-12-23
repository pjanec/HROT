#!/usr/bin/env python3
"""CE-13160 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.6 as corrected by §11.8) - writes scenarios/demos/air/ab-c130-heavy-drop-raid.

A C-130 with two HMMWVs in its hold and nine paratroopers aboard drops them on the open ground south of the airfield's runway 1; the squad de-rigs the vehicles, drives to a house 900 m on and clears it.
Frame of the C-130: x forward, origin its centre of gravity (2.7 m up when parked), the cargo floor 1.65 m below it, the ramp's hinge at x -5.6. Deterministic.
"""
import importlib.util, os

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("canopy", os.path.join(HERE, "gen-canopy-scenarios.py"))
c = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(c)
af, field, also, GROUND = c.af, c.field, c.also, c.GROUND
S = 0x20
gid = lambda k: f"ab{S:06x}-0000-4000-8000-{k:012x}"
DZ, HOUSE, STOP = (2400, 700), (3300, 700), (3150, 700)
AGL, SPEED, FLOOR = 400, 67, -1.65
START = (-1500, 700)
Z = GROUND + AGL
C130, PLATOON, ALPHA = gid(1), gid(2), gid(3)
HUM = [gid(0x11), gid(0x12)]
MEN = [gid(0x20 + i) for i in range(9)]
RED = [gid(0x40), gid(0x41)]
PHASE = "Descent.Phase"


def task(n, name, params, trigger="BehaviorFinished", arg=""):
    return {"taskId": gid(0xf00 + n), "executingEngine": "", "behaviorName": name, "behaviorParams": params, "triggers": [{"type": trigger, "params": arg}]}


def aboard(at):
    return {"SimTransform": {"Position": [START[0] + at[0], START[1] + at[1], Z + at[2]], "Rotation": [0, 0, 0, 1]}}


ents = {
    C130: {**aboard((0, 0, 0)), "TkbIdentity": {"TkbType": 402}, "EntityInfo": {"Name": "Hercules", "ForceId": "Friend"}, "SimVelocity": {"Linear": [SPEED, 0, 0]}, "Health": {"Current": 900, "Max": 900},
           "Behavior": {"Name": "AirDrop", "Params": {"DropZone": [*DZ, GROUND], "RunInDeg": 90, "Height": AGL, "Speed": SPEED, "GapSeconds": 1, "MenAfterSeconds": 8, "Manifest": [*HUM, ALPHA]}, "Origin": "Superior"},
           "PassengerBuffer": {"Count": 9, "Passengers": MEN, "Seats": list(range(9))}},
    PLATOON: {**aboard((0, 0, 0)), "TkbIdentity": {"TkbType": 305}, "EntityInfo": {"Name": "Raid Platoon", "ForceId": "Friend"},
              "MissionPlan": {"PlanData": {"activeTaskId": c.NONE, "tasks": [
                  task(1, "AirborneJump", {}),
                  task(2, "AssembleAfterDrop", {"vehicles": HUM, "timeoutSeconds": 600}),
                  task(3, "SquadEmbark", {"vehicles": HUM, "timeoutSeconds": 180}),
                  task(4, "PlatoonConvoy", {"Route": gid(0x60), "Speed": 12}),
                  task(5, "SquadDismount", {}),
                  task(6, "ClearBuilding", {"Building": [*HOUSE, GROUND], "Speed": 2})]}}},
    ALPHA: {**aboard((0, 0, 0)), "TkbIdentity": {"TkbType": 302}, "EntityInfo": {"Name": "Alpha", "ForceId": "Friend"}, "Sop": {"Name": "BasicSquadSop", "Params": {}, "Origin": "Superior"},
            "UnitSubordinate": {"CommanderGuid": PLATOON, "Designation": "Wingman"}},
    gid(0x50): {"SimTransform": {"Position": [*HOUSE, 0], "Rotation": [0, 0, 0, 1]}, "TkbIdentity": {"TkbType": 8818}, "EntityInfo": {"Name": "The house", "ForceId": "Neutral"},
                "TerrainFeature": {"Kind": 1, "Template": "cqb-house", "HeadingDeg": 0, "Pad": 0, "Seed": 131600}},
}
for i, h in enumerate(HUM):                     # the first out stands aft; 4.6 m each, 0.2 m apart, from the ramp's hinge
    ents[h] = {**aboard((-3.2 + 4.8 * i, 0, FLOOR)), "TkbIdentity": {"TkbType": 111}, "EntityInfo": {"Name": f"HMMWV {i + 1}", "ForceId": "Friend"}, "Health": {"Current": 300, "Max": 300}, "CargoRig": {"DeRigSeconds": 30}}
for i, m in enumerate(MEN):
    ents[m] = {**aboard((0, 0, 0)), "Health": {"Current": 100, "Max": 100}, "TkbIdentity": {"TkbType": 204}, "EntityInfo": {"Name": f"Alpha {i + 1}", "ForceId": "Friend"}, "TargetMemory": {"Entries": []},
               "UnitSubordinate": {"CommanderGuid": ALPHA, "Designation": "SquadLeader" if i == 0 else "Wingman"}, "IsEmbarkedTag": {"Vehicle": C130, "Seat": i}}
for i, r in enumerate(RED):
    ents[r] = {"SimTransform": {"Position": [HOUSE[0] - 2 + 4 * i, HOUSE[1], GROUND], "Rotation": af.yaw(180)}, "Health": {"Current": 100, "Max": 100}, "TkbIdentity": {"TkbType": 2003},
               "EntityInfo": {"Name": f"Defender {i + 1}", "ForceId": "Hostile"}}

# behaviors' edit (CE-13165): PlatoonConvoy follows a route
ents[gid(0x60)] = af.route([{"X": x, "Y": DZ[1], "Z": GROUND, "TargetSpeed": 12} for x in (DZ[0], 2800, STOP[0])])
ents[gid(0x60)]["SimTransform"]["Position"][2] = GROUND
ents[gid(0x60)]["EntityInfo"]["Name"] = "Drive to the house"


def leaves(who):
    return field(who, "Descent.PhaseSince", ">=", 0)


def in_box(who, at, m, name, before, phase="Landed", quantifier=None):
    row = {"name": name, **field(who, PHASE, "==", phase, also=[also("SimTransform.Position.0", ">", at[0] - m), also("SimTransform.Position.0", "<", at[0] + m),
                                                                also("SimTransform.Position.1", ">", at[1] - m), also("SimTransform.Position.1", "<", at[1] + m)]), "before": before}
    if quantifier:
        row["quantifier"] = quantifier
    return row


DROP = also("NavigationStatus.Phase", "==", "Dropping")
expect = [
    {"name": "F1 the C-130 flies its run-in (phase Dropping)", **field("Hercules", "NavigationStatus.Phase", "==", "Dropping"), "before": 90},
    {"name": "F1 never more than 30 m off 400 m on the run-in (high)", "never": field("Hercules", c.Z, ">", Z + 30, also=[DROP])},
    {"name": "F1 never more than 30 m off 400 m on the run-in (low)", "never": field("Hercules", c.Z, "<", Z - 30, also=[DROP])},
    {"name": "R the C-130 never flies below its stall", "never": field("Hercules", "SimVelocity.Linear.0", "<", 50, also=[DROP])},
    {"name": "F2 HMMWV 1 leaves", **leaves("HMMWV 1"), "before": 120},
    {"name": "F2 HMMWV 2 leaves after it", **leaves("HMMWV 2"), "after": "F2 HMMWV 1 leaves"},
    {"name": "R HMMWV 2 is never out within a second of HMMWV 1", "never": leaves("HMMWV 2"), "before": "F2 HMMWV 1 leaves+0.9"},
    {"name": "F2 the first man leaves after both", **leaves("*Alpha "), "after": "F2 HMMWV 2 leaves after it"},
    {"name": "R no man is out within 8 s of the last vehicle", "never": leaves("*Alpha "), "before": "F2 HMMWV 2 leaves after it+7.9"},
    {"name": "F2 all nine are out", **{**leaves("*Alpha "), "quantifier": "all"}, "before": 180},
]
for h in ("HMMWV 1", "HMMWV 2"):
    expect += [
        in_box(h, DZ, 250, f"F3 {h} lands in the drop zone", 240),
        {"name": f"R {h} is never damaged by the landing", "never": field(h, "Health.Current", "<", 300, also=[also(PHASE, "==", "Landed")])},
        {"name": f"R1 {h} never falls faster than 15 m/s under its canopies", "never": field(h, "SimVelocity.Linear.2", "<", -15, also=[also(PHASE, "==", "Canopy")])},
        {"name": f"R3 {h} never moves while it is rigged", "never": field(h, "CargoRig.DeRigged01", "<", 1, also=[also(c.Z, "<", GROUND + 1.5), also("SimVelocity.Linear.0", ">", 0.5)])},
        {"name": f"F5 {h} is de-rigged", **field(h, "CargoRig.DeRigged01", ">=", 1), "before": 500},
        {"name": f"F7 {h} stops at the dismount point", "on": "near", "who": h, "point": list(STOP), "within": 30, "for": 5, "before": 800},
    ]
expect += [
    # one row a man: "Landed" lasts only his landing time, and the first is on his feet before the last (13 s later) is down
    *(in_box(f"Alpha {i}", DZ, 300, f"F4 Alpha {i} lands within 300 m of the drop-zone point", 300) for i in range(1, 10)),
    {"name": "F6 all nine are aboard the HMMWVs", "on": "embark", "who": "*Alpha ", "is": True, "quantifier": "all", "after": "F5 HMMWV 2 is de-rigged", "before": 650},
    {"name": "F8 all nine have dismounted at the dismount point", "on": "embark", "who": "*Alpha ", "is": False, "quantifier": "all", "after": "F7 HMMWV 2 stops at the dismount point", "before": 860},
    {"name": "F9 they enter the house", "on": "near", "who": "*Alpha ", "point": list(HOUSE), "within": 8, "after": "F8 all nine have dismounted at the dismount point"},
    {"name": "R nobody of Alpha is lost before the house", "never": field("*Alpha ", "Health.Current", "<=", 0), "before": "F8 all nine have dismounted at the dismount point"},
]
af.write("ab-c130-heavy-drop-raid",
         "What: the full cycle (CE-13160). A C-130 with two HMMWVs in its hold and nine paratroopers aboard flies a run-in at 400 m. The vehicles leave over the ramp under cargo parachutes, the men by the two side doors 8 s later. "
         "They land, gather at the vehicles, take 30 s to free them (a demo setting), mount, drive 750 m, dismount and clear a house held by two men. "
         "Judge: the order and the exits; both vehicles land intact; nothing moves while it is rigged or before everyone is aboard; the squad reaches the house. Whether it takes the house is not judged.",
         ents,
         {"$doc": "docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.6 as corrected by §11.8; written FIRST (R-4277). Red until CE-13161..13165. AirDrop's and the plan's parameters are this scenario's proposal: the lane that builds a behaviour may change them. "
                  "Not judged yet: that vehicles leave only over the ramp and men only by the doors (needs the recorded exit, §11.8 B7); O1, the house taken, is an outcome (R-3130).",
          "runFor": 1000, "golden": False, "expect": expect}, c.wind(90, 4))
print("wrote ab-c130-heavy-drop-raid")
