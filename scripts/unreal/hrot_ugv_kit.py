#!/usr/bin/env python3
"""hrot_ugv_kit.py - CE-13073: the job for HROT's COMBAT ROBOTS' body kit (/Game/Hrot/Vehicles/DA_Ugv_Rover), run by hrot_vehicle_kit.py.

    python scripts/unreal/hrot_ugv_kit.py <job.json> <out.json>
    HROT_KIT_JOB=<job.json> UnrealEditor-Cmd <project> -run=pythonscript -script=scripts/unreal/hrot_vehicle_kit.py -nullrhi

HROT (NOTE_Backend_To_Ui_UnrealIg_Robots_Built, CE-13067): the gun robot (TKB 129, DIS 1.1.0.50.200) and the kamikaze robot (TKB 130, 1.1.0.50.201)
share one body, 1.5 x 1.0 x 0.8 m. The gun robot's MG is its OWN entity (TKB 627) drawn on the roof by the client (GunOnCarrier); the kamikaze's charge
is not drawn. ⇒ the kit is the body only: the Fab "Military Robotic Rover" (a six-wheeled robot, 2.60 x 1.85 x 2.01 m with its mast; long axis +-Y,
the sensor mast at the -Y end) - turned so the mast end leads (+X) and scaled to HROT's length.
Every number lives here (the IG design's U-47 cites this file).
"""
import json, sys

MESH = "/Game/Fab/Military_Robotic_Rover/military_robotic_rover_blend/StaticMeshes/military_robotic_rover_blend"
MODEL_LENGTH_CM = 260.26          # measured: bounds y -130.1 .. 130.1 (inspect, 2026-12-22)
HROT_LENGTH_CM = 150.0            # NedTkbCatalog: the robot's body 1.5 m long
SCALE = round(HROT_LENGTH_CM / MODEL_LENGTH_CM, 4)   # 0.5764: 1.07 m wide, 1.16 m to the mast top
YAW = 90.0                        # the mast end (-Y) onto +X (the nose)
# the gun's PEDESTAL (live ig-ugv 2026-12-22: the MG floated ~0.35 m over the deck): HROT seats the MG's station 0.8 m up and its pintle pivot 0.3 m above
# that (NedTkbCatalog Ugv: Z 0.8 + WeaponPivotZ 0.3 = 1.1 m), the drawn deck is ~0.6 m (the rover's body top ~105 cm x the scale) - a turret column
# from the deck to just under the gun, at the station's x / y (the hull centre). Drawing only: the gun stays where HROT puts it
DECK_CM, GUN_BASE_CM, PEDESTAL_RADIUS_CM = 55.0, 100.0, 14.0


def job(out):
    return {"kit": "/Game/Hrot/Vehicles/DA_Ugv_Rover",
            "meshes": [{"mesh": MESH, "ground": True, "rot": [0, YAW, 0], "scale": SCALE},
                       {"mesh": "/Engine/BasicShapes/Cylinder", "loc": [0, 0, (DECK_CM + GUN_BASE_CM) / 2],   # the engine cylinder: 100 cm tall, 100 across, centred
                        "scale3": [PEDESTAL_RADIUS_CM / 50, PEDESTAL_RADIUS_CM / 50, (GUN_BASE_CM - DECK_CM) / 100],
                        "materials": ["/Game/Fab/Military_Robotic_Rover/military_robotic_rover_blend/Materials/MilitaryRoboticRoverThreadsAxels"]}],
            "engineDeck": [-30, 0, 60], "flashSize": 2, "damageFxScale": 0.3, "out": out}


if __name__ == "__main__":
    json.dump(job(sys.argv[2]), open(sys.argv[1], "w", encoding="utf-8"), indent=1)
    print(f"scale {SCALE}, yaw {YAW} -> {sys.argv[1]}")
