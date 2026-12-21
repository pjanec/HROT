<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: the queue table; the blockers and decisions below it
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13 drones indoors (CE-13078…13081), §4–§7 the drone behaviours
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — the trench (CE-13015 row 3)
-->
# STATUS — behaviors, overnight `2026-12-21`

🔒 User, `2026-12-21`: *"merge lanes. enable usual hourly wake up for checking the notes and handoffs from other lanes. work autonomously
overnight, go over these items one by one, do not stop, if you get stuck or need decision, record it and go to another item. other lanes might
provide their own fixes and features which unlocks what you need."*

## The queue

| # | item | state |
|---|---|---|
| 1 | CE-13078 — a drone clears a house (`RoomOrder` flyer + `DroneClearBuilding`) | ✅ built — rails 600/600 (squad, drone, air attack; parallel checks), survey 57/57; mutants red |
| 2 | CE-13079 — `ClearBuildingPlay` sends its drone first | ✅ built (same gates) |
| 3 | CE-13080 — the indoor drone scenarios | ⚠ strike ✅ · drone-first ✅ · look: all rows but (4) (backend: flying DOWN a stair lands the drone — NOTE) · radio ✅ |
| 4 | CE-13015 row 3 — B Team Leader upright crossing the open ground (front-trench-occupy) | queued |
| 5 | CE-13034 — what an FPV picks first | ✅ built — `DroneTargets.IsDroneCell` ×3 (post / jammer), rail `CE13034_*` |
| 6 | CE-13032 — the FPV hunt | ✅ built — `DroneFpvHunt` (Transit · Search · Pursue/Dive via the ONE attack · Loiter · Bait), rails `CE13032_*` ×3 |
| 7 | CE-13030 — SkyWatch | ⏸ decision (below) |
| 8 | CE-13031 — the recon drone extended | ✅ built — `DroneRecon` Follow · Linger · Evade (known jammer) · ReturnHome at 20 %; rails `CE13031_*` ×4 |
| 9 | CE-13033 — the bomber raid | ✅ built — `DroneBomberRaid` (still targets, drops until the rack is empty, home to re-arm), rail `CE13033_*` |
| 10 | CE-13081 — the FPV-vs-rifles calibration | queued |
| 11 | CE-2597 rest — the Orbit Truck survives the UH-60's door guns | queued |
| 12 | CE-13085 — the drone strike play (DW-20…22) — added: CE-13089 needs it | ✅ built (+ CE-13084's pure plan; the dive's aim part waits for backend's CE-13082 part 2) |
| 13 | CE-13086 — the control model's reads (DW-23, DW-25) | queued |
| 14 | CE-13089 — `SwarmDefendArea` + the launcher's Defend (backend's NOTE, launch platforms built) | queued |

## Blockers and decisions for the user

### ⏸ CE-13030 (SkyWatch) — what makes a sky-watcher see a drone sooner?

§6.2 says *"his sensor faces up; he raises the AirThreat sense for his group before anyone else hears it"*. The reporting half exists: any member's
`AirThreat` edge is already re-published on his commander (`SquadSensing.AirThreat`). ⛔ What does NOT exist is anything that makes a WATCHER perceive
a drone sooner. Vision has no pitch or facing to point up. The one per-observer seam is the acquisition delay (`Acquisition.ObserverFactor`, applied
in `SensorMemoryStage.Observe`).

| | lean |
|---|---|
| ① the sensor effect | ⭐ a new unmanaged `AirWatch` mark the man's brain writes on HIMSELF; `SensorMemoryStage` multiplies the acquisition dwell of an AIRCRAFT contact by 0.25 for a marked observer. ⚠ A perception (toolkit) change, cross-lane, and a new recorded component |
| ② who watches | ⭐ the squad play names one man per fireteam (its `TeamLeader`'s wingman), rotated every 10 min; a man in a hole: one watches, the other rests |
| ③ what he does | ⭐ a sub-slot (like `SkyWatch` over `CombatPosture`): stays in his post, scans (the gesture), keeps the mark on; the AirThreat edge does the reporting |

⛔ Not built: ① is a perception-model choice with a recorded component, and the answer is what makes the behaviour mean anything. Without ① SkyWatch
is cosmetic. Reply "approved" (or change ①) and it is built next.

## Lane merges

| when (UTC) | merged | notes to behaviors |
|---|---|---|
| 21:05 | backend `b12d706ff6`, coordinator, unreal-ig | indoor flight built (CE-13076), the radio on the muscle (CE-13077), the grazing round (CE-3744) |
| 22:30 | backend `8f43d649be` → CE-3770, CE-13090 | the RadioLinkSystem tick mode (the same fix as ours, taken theirs); launch platforms built — CE-13089's Defend moved to behaviors |
