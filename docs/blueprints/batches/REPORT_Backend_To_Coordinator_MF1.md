<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Modern_Front_MF1.md — the batch this reports (started at 02792ed11f)
  - ../../DESIGN_Terrain_Height.md — §10 / §10.1 / §10.2: B-1, B-2, B-2a designed and as built
  - ../../designs/modern-front/DESIGN_Fighting_Position.md — B-3 designed and as built (§5)
-->
# REPORT backend → coordinator — MF-1 (B-1, B-2 + B-2a, B-3): done

Scope frozen at `02792ed11f` (re-dispatch with B-2a); the STEER for B-3 (R-4405) followed. Commits `4b127ec4e6` … `2eca196e2a`.

## What was built — one line each (the designs carry the detail)

| item | built | design |
|---|---|---|
| **B-1** (CE-13003, CE-13002) | Tobler's speed on the ground grade, a 0.3 m/s scramble, never onto ground > 45° (AI and operator; a man on steep ground may step DOWN off it); the navmesh people limit reads the same 45° (+1, Recast is strict; `house-3f`'s flight is 45°); ditch banks 1.5 × depth (≤ 45°), one bank rule for ground, navmesh and road splits | Terrain Height §10 SL-1…SL-5 |
| **B-2** (CE-13004…13007) | `VehicleGrade`: a per-type climb (TKB `MaxClimbDegrees`, else Tank 30 / Truck 25 / car 20 / bus 15), speed falling with sin θ to a crawl, the same limit off the navmesh (`FinishMove`: AI, manual, formation, avoidance); ⭐ **ONE vehicle layer at 20° — the user's call on load time** (VG-1); a vehicle sent where the ground keeps it out drives as near as it can (VG-5, vehicles only, the corridor ending 1–25 m from the goal's place) | §10.1 VG-1…VG-5, §10.2 |
| **B-2a** (CE-13011) | the hull rests on its four corners' plane (`BodyGeometry.HullPose` — `RestingPose`'s plane fit, one implementation; a corner inside a solid reads the ground), tilt eased at 30°/s; a gunner's arc clamps in the hull frame (`SeatSwitch.Clamp` through `BallisticAim.AnglesOf`) | §10.1 VG-6 / VG-7 |
| **B-3** (CE-13010; STEER R-4405) | the earthwork IS the fighting position (`FightingPositions.Of`); `FightingPositionOccupant` on the man (id 195, muscle-written, `dtFightingPosition` 270); EQS `FindFightingPosition` (free holes, the SimHost solver); proven across processes | DESIGN_Fighting_Position §5; NOTE to behaviors (H-2 / H-3 unblocked) |

## Gates (rule 8 — one row each; `--no-build` after building the TEST project)

| gate | result | note |
|---|---|---|
| `Fdp.Toolkits.Tests` — kinematics, merge, woods, body geometry, Recast, minefield nav, terrain height, craters, rotorcraft, bridge | **611 / 611** | after B-2 |
| `Fdp.Toolkits.Tests` — every EQS / cover / merge class with B-3 | **189 / 189** | |
| `Fdp.Toolkits.Tests` — navigation (`~Navigation`) | 495 / 496 | the 1 = `PathfindingSolverSystemTests.CE11076_ARunOverItsBudget…`, the known timing flake (fails in full runs, passes alone — measured 2026-12-16) |
| the kinematics rails under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | **211 / 211** | |
| `stepped-hash.py --threads 1,4,8 --verify front-slope-walk` | **STATE EQUAL** | ⚠ the script defaults to a Release build (none on a cloud VM) — use `--verify` |
| `Hrot.Common.Tests` `TiltedHullAimTests` | 2 / 2 | |
| `Hrot.SimHost.Tests` — fighting-position replication, the descriptor map, descent replication | 20 / 20 | |
| `Hrot.Network.NED.Tests` — role-group ownership | 10 / 10 | |
| `ClusterRunner.Integration.Tests` `EqsDistributedTests.CE13010_…` (SimHost + CGF over DDS) | **PASS** | |
| same suite, `FindCoverFromTarget_OverTheTerrain…` | FAIL | ⚠ **pre-existing**: fails identically at `02792ed11f` (no cover points reach the brain) — not filed by me; yours to route |
| every new rail red-proved by a compiling mutation | M1…M15 | each red, then restored + `touch` |

## Scenarios

| scenario | result |
|---|---|
| `front-slope-walk` | **6 / 6** (was 4/6) — the hill top at 178 s (Naismith's rule gives ~290 s for a walk) |
| `front-slope-vehicles` | **13 / 13** — + grade rows (4)–(6) with the new `grade` cue (DESIGN_Scenario_Regression §3); the tilt row judged from 1 s (hulls spawn level and settle < 0.5 s) |
| `front-vehicle-unreachable` | **5 / 5** — ⚠ row (1) reworded under R-3130: with one 20° layer the tank climbs the 24.7° flank as near as its plan allows (measured within 30 m by 39 s, z > 20), never silent |
| navigation-and-terrain · convoy · tutorials (21) | 19 pass; **2 red, both pre-existing at `02792ed11f`**: `tt-dozer-breach` ("Fence Rifle gets through the cut…") and `ua-squad-danger-crossing-hold` (SquadHold timing) |
| `va-dozer-breach-wall` | red with the first VG-5, bisected (`f7dae89a00` green) → **PASS** with the fixed rule (`2eca196e2a`) |
| `front-foxhole-vs-rifle` row (3) | waits for behaviors' H-2 (shared row) |

## Deliberate rail moves (each said in its commit)

`CE4593_ADitch_IsASteepBankedStrip…` (the old 0.9 m bank — D-1's change; + a ≤ 45° assertion) · `CE4593_ADitchGivesCover…` (counts COVER points by kind) ·
`RecastNavmeshBakerTests` (infantry slope 46°, was 60°).

## Ids allocated

`CE-3578` (VG-5 found it: `va-dozer-breach-wall`'s car is held by an authored z 0 under z 10 ground, not by the wall — for traffic / the scenario's author) ·
component id **195** · descriptor **270** · no ruling ids.

## For you

- ⚠ **CE-3578**: the scenario's car only waits because its destination is authored 10 m under the ground; grounding it (R-249) would let the planner route it round
  the 12 m wall. Whether a road-traffic car may leave the road at a roadblock is a traffic decision.
- ⚠ A MANUALLY driven hull keeps its throttle's speed on a grade (only the limit applies) — `ManualMotion.Vehicle` has no target speed to scale; not filed (ask if wanted).
- ⚠ The possession camera stays horizon-level on a tilted hull (a stabilised view); the gunner's ARC is right.
