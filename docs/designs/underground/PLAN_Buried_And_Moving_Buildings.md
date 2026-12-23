<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: §1 (stages) · §2 (tasks with success conditions) · §3 (feature scenarios and their expect rows)
related-designs:
  - DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the design every task here builds (§ numbers below are its sections)
  - ../../DESIGN_Scenario_Regression.md — OWNS the checks grammar (§3) the scenario rows here are written in
-->
# Plan — buried buildings, tunnels and moving buildings

**Design:** [DESIGN_Buried_Buildings_And_Moving_Rooms](DESIGN_Buried_Buildings_And_Moving_Rooms.md). **Rows:** CE-3591 (stages A–B), CE-3592
(stages C–E); the tasks are CE-3593 … CE-3627. **Lane:** backend, except D4 and E4 (behaviour steps: the behaviours lane, or backend
with their review).

**Every task is DONE only when:**
- its rails are green and each new rail has been red-proved by a compiling mutation;
- the touched test classes are green;
- 0 B is allocated per steady query or frame on the hot path (R-2084);
- for anything per-entity in stages C–E, the read checks pass (`HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`) and `stepped-hash.py --threads 1,4,8` gives the same result at every thread count;
- the design is updated to the as-built.

**A stage is DONE when its feature scenarios pass `scripts/scenario-regression.sh`** (R-4277). Realism rows are strict; outcome rows are
not (R-3130).

## 1. Stages

```mermaid
graph LR
    A[A - the ground rule: InEarth and its readers] --> B[B - tunnels, the side dugout, underground buildings]
    A --> C[C - moving buildings: frames, riders, the one carry]
    C --> D[D - lifts and trains]
    B --> D
    C --> E[E - ships, transport aircraft, nesting]
    D --> E
```

*What the picture shows: B and C both need only A and can run in parallel; lifts (D) need a shaft (B) and frames (C); ships and aircraft
(E) need the paths and doors D builds.*

| stage | delivers | proved by |
|---|---|---|
| **A** | the earth is solid except inside a buried space, for every reader | rails; `ug-earth-rules` |
| **B** | tunnels, the side dugout, underground buildings with side and top entrances | `ug-dugout-enter`, `ug-dugout-hidden`, `ug-dugout-doorway-fire`, `ug-fpv-into-dugout`, `ug-tunnel-under-river`, `ug-underground-post` |
| **C** | a building on a moving entity; men aboard walk, stand on tilted floors, are carried | rails; `mb-platform-ride` (on a track built in C as a test mover) |
| **D** | lifts (shaft, doors, links, ride step) and a tunnel train | `mb-lift-ride`, `mb-lift-safety`, `mb-train` |
| **E** | a transport aircraft and a ship as moving buildings; vehicles aboard; nested frames | `mb-aircraft-walk`, `mb-jeep-aircraft`, `mb-ship-deck` |

## 2. Tasks and their success conditions

### Stage A — the ground rule *(design §4)*

| id | task | success conditions (rails, red-proved) |
|---|---|---|
| **CE-3593** A1 | `BuriedVolume`, `Placement.Buried` (no pad), `TerrainWorld.InEarth(point)`; both ground traces (`TerrainHeightGrid.Crosses`, `CraterTable.GroundCrosses`) use it; minimum earth (1 m, the 2 m mouth exception) refused at placement | ① sight from the ground 10 m away into a buried room: blocked. ② from the trench straight through a doorway: clear. ③ 1.5 m beside the doorway: blocked. ④ from directly above: blocked. ⑤ a world with no volume answers exactly as before (a sample of 1 000 random segments, the same answers). ⑥ 0 B per query. ⑦ a volume with 0.5 m of earth over it is refused, and the message names the shortfall |
| **CE-3594** A2 | ballistics (`BallisticsSystem.cs:304, :345`) and drone impact (`DroneImpactSystem.cs:110`) use `InEarth` | ① a round fired from the trench into a tunnel mouth reaches a target 3 m inside. ② a round fired inside a tunnel stops at its earth ceiling. ③ an FPV drone flies through a 1 m doorway and bursts inside. ④ a round into the earth beside the doorway stops at the surface |
| **CE-3595** A3 | standing and walking: `SurfaceZCore` (ground passing through a room is no floor), `GroundGrade.OnGround` (not "on the ground" inside a volume), the river step (`CarKinematicsSystem.cs:1075`) | ① a man walks from the trench boards through a doorway, down the step, to the room floor (the CE-3589 shape: not held on the threshold). ② a man in a tunnel under a river footprint walks through. ③ a man on the ground above a room stays on the surface (his floor is the ground, not the room) |
| **CE-3596** A4 | craters: the height test (`GroundDamage.cs:205-221`); a crater deeper than the earth over a volume breaks into it (the volume's top opens there) | ① a shell over a tunnel leaves a crater (it did not). ② a shell over a house still leaves none. ③ a crater 1.5 m deep over 1 m of earth: sight from the crater's rim into the room is clear and the hole is drawn |
| **CE-3597** A5 | `BuildingLayoutCache.BuildingAt` with a height; its 9 callers pass theirs | ① a man in the field above a buried building is in no building. ② a man in the buried room is in it. ③ sound from the field is not routed through the buried building's openings (the `SoundPaths` rail) |
| **CE-3598** A6 | spawn points, cover points and the under-fire eye at buried floors (`SpawnPoints.cs:72, :114`, `TerrainCoverProvider.cs:135`, `UnderFireSight.cs:48, :54`) | ① a unit spawned at level −1 inside a buried room stands on its floor. ② cover points are generated inside a tunnel. ③ the under-fire grid for a man in a tunnel sees from his eye height in the tunnel |
| **CE-3599** A7 | the ground cut: extend `GroundBins`' cut (`TerrainWorldMesh.cs:420-470`) with volumes, CLIPPING a cell rather than dropping it — for the navmesh soup and the drawn ground | ① a path from the trench into the room exists and passes the doorway. ② no path enters the room any other way. ③ the ground heights outside the volume are the same before and after placing it (sampled). ④ the cut area equals the volume's footprint where the ground lies in its band (± 1 %) |
| **CE-3600** A8 | the gateway's `buried` part (`ScenarioTerrain.PartsOf`) + a note to unreal-ig (landscape holes) | ① the parts of a scenario with a buried building include one `buried` part per volume with its footprint, floor and ceiling. ② the note is pushed |

### Stage B — tunnels and underground buildings *(design §3, §6)*

| id | task | success conditions |
|---|---|---|
| **CE-3601** B1 | the tunnel feature: a corridor template generated along a line (infantry 1.2 × 2.0 m, vehicle 4.0 × 3.5 m), open ends where they meet air, a ceiling slab only where its top is above the ground | ① a tunnel's corridor has walls on both sides, a floor and open ends. ② an end against a trench face is open, and one ending under the ground is closed. ③ the vehicle preset passes the vehicle navmesh layer |
| **CE-3602** B2 | the side dugout rebuilt (design §6): a room, a passage, the step at the mouth, `log-earth` walls; editor pick unchanged ("Side dugout"); the v1 carve removed | ① the exact heights of design §6.1 (doorway lintel −0.1, doorway floor −2.2, room floor −3.1; every ceiling 2.1 m over the higher of its floor and the step before it). ⛔ SUPERSEDED: mouth −1.9, room floor −3.0 (CE-3700, CE-3704). ② the ground over and around it is untouched (sampled). ③ the room is a room to the room survey with a doorway |
| **CE-3603** B3 | an underground building template: two storeys below the ground, inner walls with doors and windows between rooms, a stair hut on the surface as the top entrance, plus a zigzag-shaft variant | ① both storeys and the hut are rooms. ② a path from the hut's door down both storeys. ③ the ground meets the hut's walls with no sunken ring |
| **CE-3604** B4 | feature scenarios of stage B (§3) | all six pass |

### Stage C — moving buildings *(design §7.0–§7.5, §7.7, §7.9–§7.11)*

| id | task | success conditions |
|---|---|---|
| **CE-3605** C1 | `FramedBuilding` (template id), `FramePieces` (expanded once at the origin, local spatial index, room layout per template), `FramePoses` (per view, double-buffered, stamped by tick); a test-only straight-line mover | ① a template expanded in a frame has the same pieces as at the origin in the world. ② a background snapshot reads the poses of its own tick, not the live ones. ③ 0 B per steady frame with 10 frames moving |
| **CE-3606** C2 | the readers take frames: `SurfaceZCore` / `SurfacesAt` / `DeckHeight` / `SegmentBlocked` / the barrier traces / ballistics; tilted floors (design §7.2a) | ① a floor on a frame rolled 10° gives the tilted deck's height under any (x, y). ② the frame's walls block sight and fire; its openings do not. ③ a vehicle's hull finds a frame's deck. ④ a world with no frame answers as before |
| **CE-3607** C3 | `Aboard` (frame `EntityRef`, `Local`, `LocalYaw`): set and removed by the rider's own step; every step of a man aboard traced against walls | ① stepping onto a frame's floor adds `Aboard` with its value (never added and then written). ② stepping off removes it. ③ a man walking at a cabin wall never passes it, even pushed by avoidance |
| **CE-3608** C4 | the ONE `CarrySystem` at the end of PostSimulation: the seat carry moved out of `EmbarkedStateSystem` (its tagging stays), plus `Aboard`, by frame depth; upright standing, prone men following the tilt | ① every existing seat rail stays green, unchanged (the seat carry moved, not rewritten). ② a man aboard a frame moving at 70 m/s stays within 1 cm of his local spot. ③ a man in a jeep in a frame is placed after the jeep. ④ a prone man's pitch and roll equal the frame's |
| **CE-3609** C5 *(①② BUILT `2026-12-22`, §7.5a; ③ slice 2)* | a frame's doors and walls in the existing door and damage tables, keyed (frame, index) | ① a cabin door opens and closes by `DoorCommandSystem`. ② a closed cabin door blocks sight, and an open one does not. ③ a frame's wall breached by a charge lets sight through |
| **CE-3610** C6 | depenetration after the carry; a destroyed frame (`Aboard` riders fall, seated ones as today); items, bodies, placed charges and grenades marked `Aboard` where they come to rest | ① a frame drifting into a standing man leaves him outside its wall. ② destroying a frame drops its standing riders to the surface below. ③ a rifle dropped on a moving deck stays on the deck |
| **CE-3611** C7 | replication and save: the owner carries; a receiver draws a rider at frame replica × `Local`; `Aboard` saved with its frame link | ① split cluster: rider and frame owned on different nodes; the rider is inside the cabin on both nodes through a 60 s run. ② save and load with men aboard puts them back aboard |
| **CE-3627** C9 ✅ `2026-12-23` (design §7.12 as built) | cover and window positions in moving buildings (design §7.12): the cover generator run once per template; `CoverPoint.Frame`; offered to men aboard as normal cover, to others only while the frame stands and as a last resort; buried: points in earth and windows facing earth dropped | ① a man aboard a moving deck under fire is given a cover point behind its superstructure. ② a man on the quay beside a parked transport with a wall 15 m away takes the wall; with no other cover in 30 m he takes cover BEHIND the transport, never inside it; only with the outside blocked does he go in. ③ a moving frame's points are never offered to a man not aboard. ④ no window firing position in a buried building faces earth |
| **CE-3612** C8 | the grammar: a `frame` option on `near` / `field` (a point in the frame's coordinates) and an `aboard` cue | ① a check row `near` in the frame passes when a man reaches a deck point while the frame moves. ② the `aboard` cue reads true or false correctly |

### Stage D — lifts and trains *(design §7.4–§7.6, §7.10)*

| id | task | success conditions |
|---|---|---|
| **CE-3613** D1 | `TrackMotionSystem`: vertical and path tracks, stops, calls, speed; the track moves its own entity | ① a car called to a stop arrives at its floor height to within 1 cm. ② two calls are served in order. ③ 0 B per steady frame |
| **CE-3614** D2 | doors that close only when their doorway is clear; the lift interlock (it leaves only with both doors shut); the swept-path check | ① a man standing in a doorway keeps the door from closing. ② the car does not leave while a landing door is open. ③ the car stops for a thing in its path |
| **CE-3615** D3 | lift links in the bake between every pair of stops, flag `Lift`, opened for men and for vehicles that fit | ① a path from the ground floor to the second floor uses the `Lift` link. ② a filter without `Lift` finds the stairs instead |
| **CE-3616** D4 | the ride step on `OffMeshTraversalStartedEvent` for a `Lift` link: call, wait, walk in, wait, walk out *(behaviours lane, or backend + their review)* | ① an AI man ordered to the second floor arrives by the lift |
| **CE-3617** D5 | the tunnel train: coupled cars on one path track at fixed spacing; walking between coupled cars (re-marked `Aboard`) | ① a man walks from car 1 to car 2 while moving and is aboard car 2. ② the cars keep their spacing within 5 cm |
| **CE-3618** D6 | stage D's feature scenarios | all three pass |

### Stage E — ships, transport aircraft, nesting *(design §7.4, §7.8, §7.9)*

| id | task | success conditions |
|---|---|---|
| **CE-3619** E1 | measure: does CGF compose the motion systems; list every world-space consumer the walk feeds (trajectory pool, formation, steering, `LookFollowSystem`, `VehicleImpactSystem`, `PathTraceSystem`) and how each takes a frame | a measured table in the design (§7.4, §7.11), each row with file:line; no code |
| **CE-3620** E2 | the navmesh per template, baked once in the frame; a rider's path query routed to it; paths stored in frame coordinates | ① a path from the cargo deck to the upper deck of a moving template. ② a man follows it while the frame turns 90° and never leaves the deck |
| **CE-3621** E3 | the transport aircraft: a two-storey template (cargo deck, stairs, upper deck, ramp door) on an `Air` body; the hull shell marked drawn-by-entity | ① the template's rooms and the ramp door exist. ② the shell pieces are solid and are not drawn by the terrain mesh |
| **CE-3622** E4 | boarding a moving frame: walk to its door point, step aboard, continue on its mesh (a behaviour step) | ① an AI squad ordered into a parked transport boards up the ramp. ✅ **BUILT `2026-12-22` (backend)** — scenario `mb-c130-board` PASS: four riflemen 25 m behind a parked C-130 are ordered to places in its hold (`MoveToLocation` + `on`, CE-16000), walk up the lowered ramp and stand there by 17 s; nobody passes a wall or goes under the floor. The one product fix: the **C-130 had no carrier**, so it had no `PassengerBuffer`, the openings' arbiter never saw it and **its ramp could never be lowered** — it now declares 12 passenger seats. ⚠ Still open: ① an order to walk aboard does NOT ask the ramp down (in the scenario the loadmaster getting out lowers it, and it comes up by itself ~10 s later); ② with the ramp UP the same order walks the men UNDER the hold floor (the straight leg in is traced against walls only; measured: all four under the fuselage from 13 s). |
| **CE-3623** E5 | vehicles aboard and nesting: a jeep drives into a frame and is carried; its seated crew rides in it; depth limit 4 refused at boarding | ① a jeep in a flying transport and its crew stay in place → aero's `CE-13162`. ② a fifth nesting level is refused with a message — ✅ BUILT `2026-12-22` (design §7.9) |
| **CE-3624** E6 | the ship: a multi-deck template on a path track (until a naval model exists); its hull drawn by the entity | ① men on the deck walk down to a cabin while it sails  ✅ BUILT `2026-12-22`, re-scoped to terrain's ship navigation (design §7.4d; scenario `nv-ship-decks`) |
| **CE-3625** E7 | a note to unreal-ig: a framed building drawn under its entity's actor, the hull shell, the camera inside | the note is pushed |
| **CE-3626** E8 | stage E's feature scenarios | all three pass |

## 3. Feature scenarios *(scenarios/demos/underground/…; each one's `description` says What and Judge; `checks.json` carries the rows)*

Row kinds: **F** = the feature row (it does what it is for). **R** = a realism row (strict, R-3130). **O** = an outcome/timing row (does not
block a behaviour change). ⚠ = a cue the grammar gets in CE-3612.

| scenario | what happens | expect rows |
|---|---|---|
| **ug-earth-rules** (A) | a Red rifleman on open ground 15 m from a buried room with a Blue man in it; a second Blue man in a trench | F: `never exposed` — the man in the room, `by` Red (through the earth) · F: `exposed` — the man in the trench, `by` Red, within 10 s (the rule did not blind everything) |
| **ug-dugout-enter** (B) — ⭐ AS BUILT: served by **`modern-front/front-side-dugout`** (the same runner, the same order, its realism row stricter: never above 1.2 m, the trench's own height); ⛔ no duplicate scenario | a Blue runner on the trench boards is ordered into the side dugout's room | F: `near` the room floor point (z −3.0) before 60 s · R: `never` `field SimTransform.Position.2 > ground + 0.2` after 2 s (never climbs out over the top) |
| **ug-dugout-hidden** (B) | two Blue men inside the dugout; a Red team walks the field above it and past its side | R: `never exposed` — the Blue men in the room, `by` Red · F: `perceives` — Red's squad, `matched == 0` for the hidden men at the end |
| **ug-dugout-doorway-fire** (B) | a Red rifleman in the trench facing the doorway; a Blue man standing in the room's line through it | F: `exposed` — Blue, `by` Red, within 10 s (sight through the opening) · F: `shot` by Red `hit` Blue before 30 s (the round flies into the mouth) |
| **ug-fpv-into-dugout** (B) | an FPV drone ordered to the dugout's doorway; a Blue man in the room | F: `health` — the Blue man below full before 60 s (it burst inside) |
| **ug-tunnel-under-river** (B) | a Blue squad walks an infantry tunnel under a river to the far bank | F: `near` the far exit before 120 s · R: `never` a Blue man's z above the river bed while under its footprint (nobody wades) |
| **ug-underground-post** (B) | a Blue squad enters a two-storey underground post from its surface stair hut, goes down both storeys; a Red observer on a hill | F: `near` the lower storey's far room before 120 s · R: `never exposed` — the squad, `by` Red, once inside (after they pass the hut door) |
| **mb-platform-ride** (C) | three men on an open platform carried 20 m sideways and 6 m up by the test mover; they walk to its far edge during the ride | F: `near` the far edge in the frame ⚠ before 30 s · R: `never` a man below the platform's deck by more than 0.3 m (nobody falls through) · R: never `aboard` false while it moves ⚠ |
| **mb-lift-ride** (D) | an AI man on the ground floor of a three-storey building with a lift shaft is ordered to the top floor; the stairs are blocked | F: `near` the top floor point before 90 s · R: `never` his z below the ground floor − 0.3 (never fell into the shaft) |
| **mb-lift-safety** (D) | a man stands in the landing doorway when the lift is called away | R: `never` the car moving while he is in the doorway ⚠ (an `aboard` / door-state cue) · R: never his z dropping by more than 0.5 m within 1 s |
| **mb-train** (D) | a two-car train in a tunnel carries a Blue squad between two stations; one man walks from car 1 to car 2 on the way | F: `near` station B's platform before 120 s (all) · F: the walking man `aboard` car 2 ⚠ at the end · R: never a man outside the cars between stations ⚠ |
| **mb-aircraft-walk** (E) | a transport flies at 70 m/s and banks; a man aboard walks from the cargo deck up the stairs to the upper deck | F: `near` the upper-deck point in the frame ⚠ before 60 s · R: never outside the aircraft's box ⚠ · R: the man upright (`grade` `tilt` < 5° while standing) |
| **mb-jeep-aircraft** (E) | a jeep with a crew of two drives up the ramp of a parked transport; it takes off and flies 60 s | F: the jeep `aboard` the transport ⚠ when it takes off · R: the crew `embark`ed in the jeep throughout · R: the jeep never more than 0.2 m from its spot in the frame ⚠ |
| **mb-ship-deck** (E) | a ship sails along a coast; a Blue squad on deck goes below to a cabin; a Red observer on shore | F: `exposed` — the squad on deck, `by` Red, within 20 s · R: `never exposed` — the squad, `by` Red, after they reach the cabin |
| **mb-cover-last-resort** (C) | Red fires on a Blue man on a quay; a parked transport beside him and a stone wall 15 m away; later the wall is removed (a second variant) and the transport starts to taxi | R: `cover` — the Blue man at the WALL within 15 s in variant 1 · F: behind the transport (outside its box), never inside it, within 15 s in variant 2 · R: `never` at the transport's cover after it moves faster than 0.3 m/s (+ 3 s) |

⚠ Thresholds and times above are the plan's; each scenario's first run sets them against what the soldiers actually do. A changed
number is reported in the commit, never silently tuned.
