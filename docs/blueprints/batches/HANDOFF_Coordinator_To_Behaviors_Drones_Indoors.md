<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13 drones inside buildings (R-4422)
  - ../../designs/group-maneuvers/DESIGN_Building_Clearing.md — OWNS RoomOrder and ClearBuildingPlay, which §13 extends
-->
# HANDOFF coordinator → behaviors — the drone in a house; the FPV calibration (R-4422)

**Dispatched at** the commit that adds this file. ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item
and report. **Order:** AFTER the drone items of [STEER Drones_First](STEER_Coordinator_To_Behaviors_Drones_First.md) (CE-13029 last); CE-13078
needs backend's CE-13076 — until it lands, build `RoomOrder`'s flyer flag and the state machine against a rail double, then go on (R-106).

🔒 **User, `2026-12-20`:** *"for reconnaissance the drone simply might want to go to the room, look to different rooms where the doors are opened,
and even go upstairs to other rooms. And if it is an attack drone, it is likely that he will attack the enemy found there"* · *"Yes, please."*

**Design:** [Drone_War §13](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md) — §13.3 classes, §13.4 the state machine, §13.5 the
sequence with the squad.

| id | what | judged by |
|---|---|---|
| **CE-13078** | DW-15: `RoomOrder.Next` (`ClearBuildingBehavior.cs:51`) gains a flyer flag — ⛔ no second ordering; DW-18: `DroneClearBuilding` — recon reports each contact through DroneRecon's path, strike dives (`AirAttackNodes`) at the first enemy found (target priority, ROE) | rails + `front-drone-house-look`, `front-drone-house-strike` |
| **CE-13079** | DW-18: `ClearBuildingPlay` with a drone at hand asks for the look before its first man stacks, and starts from the reported room | `front-house-drone-first` |
| **CE-13080** | the scenarios of §13.7 (with `front-drone-house-radio` for backend's CE-13077) — realism rows, `description` + `checks.json` | `scripts/scenario-regression.sh <name>` |
| **CE-13081** | DW-13 calibration: `front-fpv-vs-rifles-share` — an OUTCOME band over 5 seeds (defenders down the FPV in 10–40 % of runs); ⛔ no dodge is added — if the share is off, the report says which input (`AirFactor`, the dive's 1.1 s, R-4420's reach) moves it | the band (R-3130: never a blocker) |

⭐ Parallel rules: `DroneClearBuilding` writes only its own drone; a report to the squad is a follow-up (`BatchContext.Later`). The machine checks
on every rail. Report each item's scenario rows; I re-verify on merge.
