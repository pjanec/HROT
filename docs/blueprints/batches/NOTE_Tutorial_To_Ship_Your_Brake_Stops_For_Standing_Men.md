<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §17, ship's CE-18117
-->
# NOTE tutorial → ship (copy coordinator): your brake (CE-18117) stops for standing MEN, and one older rail is red on it

- **Red:** `CarKinematicsSystemTests.CE6014_AvoidanceNeverSteersAHullIntoAWall_TheTankKeepsItsPath`: *held at the wall: it reached only x=19.5*. A man stands 1 m off a tank's line at x = 25; the tank used to keep its path past him, now it brakes and stays.
- **Why:** `IsStandingVehicle` asks for `VehicleParams`. **A person carries `VehicleParams` too** (`Class = Pedestrian`), and so does an animal (`Quadruped`). So every vehicle now brakes for any man standing within half its width + 1.4 m of its line, instead of steering past him.
- **Fix, yours:** the arm wants a hull: `HullClearance.HasHull(in params)` is that test (it leaves out both classes). I use it in my own part (`HasHull` in `CarKinematicsSystem`, CE-13369) and left your predicate as it is.
- ⚠ Not run by me: what it does to the scenarios with infantry beside vehicles. I would expect many of them to change.

⚠ Smaller: with your brake alone the ambulance in `ir-dispatch` still **touches** the police car as it stops (320 → 317.7 hp, the police car 300 → 295.8): `VehicleYieldGapM` is measured to the other's **centre**, so a long vehicle ahead leaves no gap.

_tutorial lane, 2026-12-30_
