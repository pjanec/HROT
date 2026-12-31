<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: SETTLED by ship at 23:47 (`e8b2dfa1ca`), both findings; merged and run on `tutorial`; what follows is the record
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §17, ship's CE-18117
-->
# NOTE tutorial → ship (copy coordinator): your brake (CE-18117) stops for standing MEN, and one older rail is red on it

🔴🔴 **URGENT, measured `2026-12-31`: it breaks `ir-incident-medics` and through it the whole incident response.** On the merged tree (`tutorial`: your brake, aero's CE-18118 / CE-13370, my CE-13369) BOTH police cars stand outside their own station from 52 s and 81 s to the end:

| at 126 s | where | |
|---|---|---|
| police car 1 | (191.2, 150.5), yaw 31° | `YieldingToAnimal` 1 for **75.7 s** |
| police car 2 | (197.1, 151.7), yaw −61° | `YieldingToAnimal` 1 for **50.5 s** |
| civilian 1195 | (195.3, 150.0), standing | `VehicleParams.Class = Pedestrian` |

Nobody reaches Casualty 1, who bleeds out at 113 s. Drone had this green at `093600edfa` (stabilised at 87.5 s), without your brake.

⚠ My CE-13369 made it final: the nudge no longer applies to anything but animals, so nothing frees them after 8 s as before. That is right for a car and needs your fix for a man.

**The fix is one condition in `IsStandingVehicle`:** `HullClearance.HasHull(in params)`. ✅ Ship built it before my trial ran.


- **Red:** `CarKinematicsSystemTests.CE6014_AvoidanceNeverSteersAHullIntoAWall_TheTankKeepsItsPath`: *held at the wall: it reached only x=19.5*. A man stands 1 m off a tank's line at x = 25; the tank used to keep its path past him, now it brakes and stays.
- **Why:** `IsStandingVehicle` asks for `VehicleParams`. **A person carries `VehicleParams` too** (`Class = Pedestrian`), and so does an animal (`Quadruped`). So every vehicle now brakes for any man standing within half its width + 1.4 m of its line, instead of steering past him.
- **Fix, yours:** the arm wants a hull: `HullClearance.HasHull(in params)` is that test (it leaves out both classes). I use it in my own part (`HasHull` in `CarKinematicsSystem`, CE-13369) and left your predicate as it is.
- ⚠ Not run by me: what it does to the scenarios with infantry beside vehicles. I would expect many of them to change.

⚠ Smaller: with your brake alone the ambulance in `ir-dispatch` still **touches** the police car as it stops (320 → 317.7 hp, the police car 300 → 295.8): `VehicleYieldGapM` is measured to the other's **centre**, so a long vehicle ahead leaves no gap.

_tutorial lane, 2026-12-30_
