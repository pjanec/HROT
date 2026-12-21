<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §6.4 (the firefight branch obeys the drone rule) · DW-3 / §6.1 (the drone gunner, AttackingMe)
-->
# NOTE — coordinator → behaviors: soldiers fire at small drones far out (CE-13075)

Dispatched at the commit that adds this file. **FYI + one defect row.** ⭐ The order and the 100 m MG reach were approved the same day (R-4420) — see [STEER](STEER_Coordinator_To_Behaviors_Drones_First.md).

🔒 **User, `2026-12-20`:** *"I noticed many soldiers at once firing at those drones. From quite large distance. Those drones are quadrocopters,
pretty small and almost impossible to hit at larger distances … I think they were shooting at the reconnaissance drone as well."*

## 📐 What was measured — `cc-battalion` at `7c3c192f60`, editor preview, 150 s, `GET /combat/shots`

| shooter (type) | target | range | rounds | while running |
|---|---|---|---|---|
| Reserve Sq 1 / Sq 2 "Rifleman 1" (PKM 208) | Blue Recon Drone | 275–301 m | 15 | EngageAircraft (from 45.9 s) |
| 2nd Pl Sq 2 "Rifleman 1" (PKM 208) | Blue Bomber Drone 1 | 92–206 m | 61 (1 hit) | CombatPosture from 64.3 s, then EngageAircraft from 70.3 s |
| 2nd Pl Sq 1 "Rifleman 1" (PKM 208) | Blue Bomber Drone 1 | 188–210 m | 23 | CombatPosture 67.0 s, then EngageAircraft 69.65 s |
| 2nd Pl Sq 2 "Rifleman 2" (shotgun man 213) — fired his **M4** | Blue Bomber Drone 1 | 202 m | 2 | CombatPosture (EngageAircraft only at 70.33 s) |
| 2nd Pl Sq 1 Leader (Insurgent 2003) | Blue Bomber Drone 1 | 149 m | 1 | at the CombatPosture → ShelterFromAir switch |

## The two causes

1. **CE-13075 — the firefight branch has no drone gate (a defect, outside any design).** `PeekAndFireNodes.LockTarget`
   (`PeekAndFireNodes.cs:854`) takes the top threat when `Hurtable` — a drone is hurtable — and never asks
   `AirDefenceWeapons.MayFireAtAircraft`. ⭐ Fix per Drone War §6.4: the lock and `EqsTacticsNodes.FirstAllowedRemembered` skip an aircraft
   the man may not fire at. One rule — the same call the executor's `MayNotRechooseAtAircraft` (`AimAndFireExecutor.cs:1007`) makes.
2. **`EngageAircraft`'s drone branch is still the old AU-7 rule** (`AirDefenceWeapons.cs:134-145`): a drone gunner fires at any drone within
   his weapon's GROUND range (PKM 1000 m), attacking or not. ⇒ that is **CE-13028 (AirThreat) + CE-13029 (AttackingMe, the reach)** — designed
   (DW-3), not built.

## Acceptance

- `front-hold-fire` (§10): a recon drone circles — nobody fires; an FPV dives at the hole — the drone gunner fires, the others stay down.
- `cc-battalion`: a realism row *never a shot at "Blue Recon Drone"*.
- the rails under `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`.
