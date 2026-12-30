<!--STATUS
state: LIVE · updated: 2026-12-24 · current-answer: the newest entry at the top
related-designs:
  - PROTOCOL_Autonomous_Lanes.md §3 — decisions are skipped, never guessed; the coordinator answers here (DECIDED <date>: …)
-->
# DECISIONS — backend (newest at the top)

## CE-3928 — a dispatched police car never secures the scene, so a staged ambulance waits for the standoff · `2026-12-30` · ⛔ **OPEN — `ir-dispatch` stays red on it**

📐 Measured on `backend@e9787feb56` (coordinator merged), `ir-dispatch` (probe rows, then restored): the incident goes Dispatched → **Securing at 38.75 s and never Working** inside the
150 s run; the ambulance is staged at its RVP (263.6, 150.1 — 118 m off, `EmergencyRun` `AtRvp`, IR-13: correct) and is never called in; the police car reaches the blast at 63 s, but
**no police entity ever runs `SecureScene`** (no posts, nothing held, no secure). Securing ends only by the 120 s standoff (158.75 s, after the run). ⛔ Ruled out by revert-and-run:
drone's `7ef2acb2` (nearest free car) and aero's `6c971d73c4` (CE-13320, the cordon's warning) — red with each reverted.

⭐ **No commit broke it — two pieces were built the same afternoon on different branches and never met:** CE-2633 (backend, 18:07) added *"the ambulance reaches the blast point"*
for a straight-in drive; CE-13315 slice C (18:54) made the HQ stage ambulances until **Working** and send the police an `EmergencyRun`, whose stand says *"Working is another row's"* —
⛔ and **nothing in production orders `SecureScene`** (grep: only the behaviour itself). The design's sequence has it (`DESIGN_Urban_Incident_Response` §16: *"HQ->>Pol: SecureScene"*).
⚠ And even ordered, aero's `SecureScene` (CE-13319, `ir-police-cordon` 10/10 with an infantry SQUAD) is secure only when EVERY post is held — its plan there was 8 posts; a patrol car
brings 2 men ⇒ never secure.

| # | the question | ⭐ lean | what changes the lean |
|---|---|---|---|
| ① | who starts the cordon? | **the HQ**, as the design's sequence says: when the police lead's run reaches its stand (`EmergencyRun` Working), the HQ orders that police GROUP `SecureScene` at the incident's scene point — one place (`IncidentScene`, beside `Run` / `CallIn`), behaviors' file | the police group starting it itself from its run (then `EmergencyRun` owns it — a second place that knows the incident) |
| ② | how does a 2-man crew report secure? | **an initial cordon a crew can hold**: `SecureScene` takes the posts nearest the scene up to the men it has (the rest left for later units), and is secure when every post it TOOK is held — how a first patrol sets an inner perimeter; aero's behaviour | if a scene must not count as secure until every road is closed ⇒ then the HQ must send enough police, and a lone patrol leaves the incident in Securing until the standoff (today's behaviour — then `ir-dispatch` is reworded / runs past 160 s) |
| ③ | `ir-dispatch` until then | ⭐ keep the row strict (realism: the ambulance must go in once called in); ⛔ not reworded to "stays staged" | — |

⛔ Not built here: ① is behaviors' file (CE-13315), ② aero's (CE-13319) — and ② changes what "secure" means for every incident. ⭐ `ir-blast-fire` (ship's NOTE) is NOT this defect: it has no
dispatch HQ (a `FireResponse` commander alone) — waiting for ship's engine-position measurement.

## CE-2630 — a blast breaks stepped repeatability: not reproducible often enough to fix · `2026-12-29` · ⛔ **OPEN — the row is stopped on the lean below**

📐 `ir-blast-civilians`, this container, Debug, `stepped-hash.py --chunk 320`, 1 thread vs 1 thread, `HROT_PARALLEL_SIM=1`:

| run shape | equal pairs | differing pairs |
|---|---|---|
| editor drawing (Xvfb), `--probe 40` / `--probe 4` (steps 1392–1640) / none | 6 | **1** — first seen at the probe after step 1600, 18 types, eight `NavigationStatus` rows (#3 #6 #9 #12 #15 #21 #48 #60) |
| editor `--headless` (no drawing), with and without probes, and with all 4 cores busy | 23 | 0 |
| the verifier (`--verify`, 120 s) | 2 | 0 |

- ⛔ **The source is not found.** The one differing pair was hashed every 40 steps, which is too coarse to name the first field.
- ⛔ **Refuted by these runs:** that the number of paused frames alone does it (paused frames ranged 9 900–15 800 between equal runs).
- ✅ **Read, deterministic on a stepped frame:** the path solver has no wall budget (`PathfindingSolverSystem.cs:197`, `ModuleRunContext` gives 0); a background run is waited for at the next step (`ModuleHostKernel.cs` harvest phase, `WaitForRun`).
- ⚠ **Unproven suspect:** the EQS solver runs in the background and reads the LIVE terrain, TKB and road graph (`EqsModule.ForTerrainHost`), while the step that dispatched it goes on mutating the world.

| # | question | ⭐ lean | what changes the lean |
|---|---|---|---|
| ① | how to get the source? | a permanent, env-gated per-step hash trace in the kernel (per type AND entity, each advancing frame), so the next differing run names the step, type and entity without another run. 📐 Built as a throw-away here: about 100 KB a step, cheap headless | behaviors reproducing it every time on their machine ⇒ they run the trace there instead |
| ② | fix a suspect without a reproduction? | **no** — a change could not be shown to have helped | a reading that PROVES a race (a live structure written during a step and read by the solver) |

Tooling kept: `stepped-hash.py --probe-window A:B`; `HROT_SESSION_ARGS=--headless` (a stepped run takes about 1 min headless, 10–18 min drawing).

## CE-18059 (K-10) — the vehicle that yields to an animal that never leaves: its way out · `2026-12-26` · ✅ **DECIDED `2026-12-26` (coordinator): ① ② as leaned** ([NOTE](NOTE_Coordinator_To_Backend_Registry_Rails_And_CE18059.md))

📐 Reproduced 3 / 3 (`tut-45` as first committed, `b06ded2ce0`, 12 cattle in a 30 × 15 m area, two MilitaryAPCs at 6 m/s): **APC 1 still stopped and yielding at 180 s**
(`FrustrationTicks.YieldingToAnimal` 1, speed < 0.2), APC 2 queued behind it; neither reaches the far side. The yield (`CarKinematicsSystem.AnimalYieldSpeed`, CE-3457) waits as
long as an animal stands in the hull's lane, and the watchdog exempts it — so **nothing ends the wait**. ⚠ Why the cow never leaves is behaviors' half (its flee move restarts every 2.05 s,
tutorial's journal); read, not proven: it flees AWAY FROM WHAT FRIGHTENED IT (the fire), which can be toward the hull that then blocks it — two correct rules in a deadlock.

| # | the question | ⭐ lean | what changes the lean |
|---|---|---|---|
| ① | how does a yielding vehicle get out? | **it NUDGES**: after 8 s yielding to an animal that has not moved, it edges on at a walk (≤ 1 m/s) — how drivers move livestock; its approach is the fright that turns the animal away from it (the animal side reads a near vehicle as a threat) | if it should back off and drive round instead (a re-plan round the herd) |
| ② | may the nudge touch the animal? | **no harm**: under 1 m/s the hull's contact is the PUSH a moving building gives a man (no damage), never `VehicleImpactSystem`'s strike | if a nudge should also knock the animal down |
| ③ | the row | split: backend = the yield's way out (①②); behaviors = the flee that never moves (its NOTE) | — |

## CE-3763 ② — a man leaving a moving frame keeps its speed: where it goes and how it is fenced · `2026-12-26` · ✅ **DECIDED `2026-12-26` (user, R-4446): all four leans** ([NOTE](NOTE_Coordinator_To_Backend_CE3763_Part2_Approved.md)) (Vehicles_With_Decks §5o)

📐 Measured: a man is unmarked `Aboard` inside the walker's OWN step (`CarKinematicsSystem.MarkAboard` → `AboardMarking.Mark`, `CarKinematicsSystem.cs:2039`), a per-entity
PARALLEL phase; ⛔ reading the frame's `SimVelocity` there is an undeclared cross-entity read. The frame snapshot the step already uses (`FramePoses`, filled before the phase from
`SimTransform`) has a pose but no velocity. The step resolves his ground height from `pos2D` BEFORE `MarkAboard` — a drift added after it would put him at the wrong ground.

| # | the question | ⭐ lean | what changes the lean |
|---|---|---|---|
| ① | where does the frame's speed come from? | **`FramePose.Velocity`**, filled in `FramePoses.Fill` from the frame's `SimVelocity` (the cache also keyed on `SimVelocity`) — the same legal snapshot as its pose | if the phase should declare the read instead |
| ② | what carries it after he leaves? | a new unmanaged `FrameMomentum { Velocity, Until }` (`[DataPolicy(NoScenario)]`), ADDED WITH ITS VALUE through the batch's command buffer when the mark comes off a frame moving > 0.5 m/s | — |
| ③ | how is it applied? | in the person step, added to `pos2D` BEFORE his ground is resolved, fading linearly to 0 over 1 s; ⛔ never through a wall: the drift is cut where `TerrainWorld.SegmentBlocked` (waist height) stops it, and a manual man keeps `ManualMotion.KeepOnNavmesh`'s rule | if a drift off a ledge should be allowed to drop him (today the step's slot / ground rules decide) |
| ④ | above ~3 m/s he lands knocked down? | **yes**, published as a follow-up (`BatchContext.Later`) on the ordinary knock-down event | if it should be a separate item |

⚠ Blast radius: every walker leaving every moving frame (boats beaching, ferries, carriers) — the MOVING-PLATFORMS and BOAT-BOARDING groups gate it, run under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`.

## CE-3889 — a PLAYER-driven soldier in a V-trench (unreal-ig's board note, addendum; coordinator's K-7) · `2026-12-26` · ✅ **DECIDED `2026-12-26` (coordinator, [NOTE](NOTE_Coordinator_To_Backend_CE3889_Answered.md)): ① measure first — approved; ② the premise was wrong, already built (CE-3726)** · ⭐ **① MEASURED: he walks back onto the boards unaided ⇒ nothing to build** (rail `LinkTraversalTests.CE3889_*`)

📐 Verified at HEAD: the boards are unchanged since CE-13056 (12-18) and stay as ruled (user: *"No widening of the boards, no decreasing the steepness of the walls"*).
`ManualMotion.KeepOnNavmesh` (`FDP/Toolkits/Fdp.Toolkits/CarKinem/Controllers/ManualMotion.cs:63-76`) is unchanged: a manual person's step is projected onto the WALKABLE
mesh; ⚠ **a body already off it moves free (`:66`)**, and a manual step never takes a climb LINK (links are not polygons).

| # | the question | ⭐ lean | what changes the lean |
|---|---|---|---|
| ① | a possessed man put INTO the slot under the boards (a spawn, a blast push, a replica correction) — must the controls bring him back? | **measure first** — a rail: a possessed man placed in the slot, W toward the board: does he come back onto it (the ground follows him, the walls are not colliders) or is he held? Only if he is held: **off the mesh, a step is allowed when it brings him NEARER the mesh** (never "free", never refused) | if the rail shows he walks out unaided — nothing to build |
| ② | ~~can a possessed soldier CLIMB OUT of a trench (W at the wall)? Today: no — a manual step never starts a climb link~~ ⛔ **WRONG — I missed CE-3726 (`2026-12-22`): Space at a link is the one climb (`ClimbReach.TryFindUp`), `front-player-trench` passes both ways** | **yes, the AI's own crossing**: pressing into the wall where a climb link starts (within ~0.5 m, facing it) starts that link's traversal (the same `TraversalKind.Climb`, the IG already draws it) — one rule in `ManualMotion`, written into `DESIGN_Entity_Control` §6 | if the player should only leave by the trench's ramps / exits |

## CE-3839 — vehicles in water V-0: the river banks are 1 : 1 cliffs to a vehicle · `2026-12-24` · ⛔ **OPEN — V-2…V-4 HELD until answered** ([DESIGN_Vehicles_In_Water](../../designs/naval/DESIGN_Vehicles_In_Water.md) §12)

📐 Measured (V-0): with VW-2's bed in the vehicle mesh, coast's river bed IS drivable — but no bank joins it to the land: the importer cuts every bank above the
waterline at **1 : 1** (`WaterBedCarver.BankSlope`, CE-5069), ~42–45° against the wheeled grade of 20°. Every west → east crossing from y 620 to 1300 is reached only by
driving down to the estuary and back up the bed (967 m for an 80 m crossing at the ford). The beach (ground meeting the water at the level) works at every depth.

| the question | ⭐ lean | what changes the lean |
|---|---|---|
| how does a vehicle get from the bank to a ford's bed? | **the importer cuts the bank of a SHALLOW body (≤ 1.5 m, the deepest ford band) at 1 : 3** (18.4°, under the 20° grade) instead of 1 : 1 — cut, never raised (CE-5069); deep reaches keep the cut bank; an authored per-body `bankSlope` overrides. Owner: the importer (terrain, Water_And_Boats §3a). Coast re-imports (goldens near the ford move) | if a ford should be a PLACE (a graded approach only where a road or an author says), not every shallow reach — then the slope is authored per body / per stretch and coast's ford reach gets it explicitly |
| — rejected | building V-2 anyway (coast's ford unreachable, every `vf-*` F row fails) · relaxing the vehicle grade at banks (the step refuses the climb anyway) · ford links down the bank · grading the bank in the vehicle bake only (the planner and the step would disagree about the ground) | |

## CE-3837 + CE-3815 — vehicles in water (fords, brooks, amphibians): three questions · `2026-12-24` · ✅ **DECIDED `2026-12-24` by the user: all three leans** (*"yes to your leans"*): VW-6a an amphibian swims deep water without an order · VW-13 a capable vehicle uses a road ford without an order (as a brook) · VW-4 the per-type fording depths below ([DESIGN_Vehicles_In_Water](../../designs/naval/DESIGN_Vehicles_In_Water.md) §10)

| # | the question | ⭐ lean | what changes the lean |
|---|---|---|---|
| VW-6a | an AMPHIBIAN (e.g. the AAV7) in deep water — may it swim WITHOUT an order? | **yes**: swimming is what it is built for; deep water is priced ×3, so a bridge nearby still wins | if amphibious convoys should keep to bridges unless ordered — deep water then joins the ford rule (order needed) |
| VW-13 | a ROAD ford (a road built through the water, its posts kept by the importer) — crossed WITHOUT an order by a type deep enough? | **yes, as a brook**: it is the road's own crossing | if every water crossing should stay an order — the road graph then closes it unless ordered |
| VW-4 | the fording depths (unprepared): motorcycle / car / UGV 0.3 · pickup / technicals 0.7 · HMMWV 0.76 · Bradley / M109 1.07 · Jaguar, Patriot truck, M1, Leopard 2, T-72, M67 1.2 · T-62A 1.4 · bulldozer 1.0 · bridge layers 1.2; AAV7 (new) floats from 1.1 m, 3.6 m/s afloat | **as listed** (public figures, rounded down to the band tops 0.3 / 0.5 / 0.75 / 1.0 / 1.2 / 1.5) | any type you know differently; snorkels / deep-fording kits are not modelled |

## CE-3833 — the radar's Sensors effect: two calls · `2026-12-24` · ⏳ **TAKEN on the lean — say if either should change** (hit-location §20)

| the question | ⭐ lean taken | the alternative |
|---|---|---|
| does a shot-out radar stop DETECTING only, or stop RADIATING? | **radiating** — the one rule every radar consumer reads (`RadarEmissions.Radiates`) gains the condition, so the sensor, the aircraft's warning and the direction finding all lose it together (a broken radar emits nothing) | a separate "detects" flag on the sensor alone: the aircraft would still be warned by a radar that sees nothing — two truths that drift |
| the numbers (×0.5, Sensors at 48) and the hit boxes (mast, joint, cab-roof sensor — the drawn kit's) | **starter numbers**, like every HL-11 value; the boxes follow the drawn kit (parity), the spinning antenna asked of ui | a measured value: none exists |

## CE-3831 — swimmer S-6: one call · `2026-12-24` · ⏳ **TAKEN on the lean — say if it should change** (folded into DESIGN_Swimmers_On_The_Navmesh §1a)

| the question | ⭐ lean taken | the alternative |
|---|---|---|
| R7 keeps the splice "for a VEHICLE starting on a deck over water" — what of a MAN on a deck over the band's water (a beached craft's men going ashore)? | **he keeps it too** (S-1's T2 rule, DECISIONS CE-3824 ①): a deck is not "in the water"; the band's surface lies a hand's breadth under the deck and a start snapped onto it walked a man through the craft's wall (`nv-board-and-stand`); his way off is the ramp, then the bank leg. Only a man IN the water and a goal IN it lose the splice | drop it for men too: every ordered disembark from a beached craft over band water would plan from the water under the deck |

## CE-3829 — swimmer S-3 (the hull carve): seven calls · `2026-12-24` · ⏳ **TAKEN on the lean — say if any should change** (folded into DESIGN_Swimmers_On_The_Navmesh §1a, §4 ①)

| # | the question | ⭐ lean taken | the alternative |
|---|---|---|---|
| ① | how does a request "ignore its goal hull's cut" without a re-bake? | **the doorway pattern**: the pieces are marked with their own area (`NavDoorways.HullArea` 15, marked LAST) and the provider maps every hull polygon → its hull (`NavDoorways.HullPolys`); the filter closes the area to every query; a query that MAY SWIM whose goal lies ON a hull polygon (≤ 0.5 m) opens THAT hull's polygons on its per-thread working copy, priced ×100 (`HullBoardCostFactor`) — so the route still goes round and enters the hull only where the goal is (a ladder on the side, the deck over the water); 0 B per query | open the goal hull for free: a boarder from the far side would be planned straight through it |
| ② | "swapped in as ONE new snapshot through the provider's existing snapshot swap" | **a NEW `DotRecastNavmeshProvider` sharing every other layer's state, published through the node's `SwitchableNavmeshProvider.Publish`** — one reference swap; the old provider is never touched (railed byte for byte); the per-tile versions move for the touched tiles only (CE-4391), so a path crossing a re-carved tile is re-planned and every other is kept | swap the snapshot inside the same provider: the switchable's tile versions would not move, so no path through a moved cut would be re-planned |
| ③ | "walls MINUS openings" — what is a framed vessel's shell? | **the prisms of its expanded template** (the shell pieces: gunwales, stern, bulkheads; the ramp is the pose's opening, never a piece; a door is an opening in its wall), each grown by the infantry radius (0.3 m — a marked area gets no erosion, and a 0.15 m plate is thinner than a cell); an unframed vessel: its body box through `TerrainObstacles.PrismOf` (the obstacle pipeline's box → footprint) | the TKB body box for every vessel: a craft's open bow (its ramp) would be cut |
| ④ | the first cut — from which sample? | **k = 0 on the first tick, from the pose the world was loaded with** (no sample is published yet; every node loaded the same), so a scenario's hull is cut from its first step; later refreshes from the last published `NetworkTransform` sample stamped ≤ k·20 − 2 s. A node with no published sample (the editor: one node) takes the live pose at the same delayed instant. ⭐ **`2026-12-24`, after the coordinator's question:** the owner's shadow now holds the sample AS SENT (`GeoSpatialEgressTranslator` writes the wire's own decoding of the pose and the stamp it sent — the bytes the loopback echo writes anyway), so the owner cuts from the same bytes with the loopback on or off (⛔ before: with no loopback its `SimStamp` stayed 0 and it fell back to its live pose — two nodes could cut differently). No production setting guarantees the loopback (searched `Hrot/Network`: none sets it; it is the DDS default the ingress code guards against), so it is not relied on | wait for the first published samples: every hull uncut for the first 20 s |
| ⑤ | "stuck ⇒ re-plan" (> 2 s refused at a hull) | **no new code: the frustration watchdog already re-plans a move under 0.2 m/s for 2 s** (CE-11057, `NavigationExecutionSystem` → `RequestReplan`), and a moved cut re-plans every path crossing its tiles (CE-4391 tile versions, ②) | a hull-specific timer in the walker: a second watchdog for the same rule |
| ⑥ | S-2's "bank route kept near vessels" (`NearAFrame` in the solver) | **removed** — hulls are cut now; `NearAFrame` stays for the walker's head-height trace | keep it: the swimmer beside a craft keeps going ashore and back (`nv-swim-round-the-hull` R1) |
| ⑦ | `nv-swim-round-the-hull` swam ROUND the cut hull to the ramp, then 55 m on to the beach and back: his goal (the ramp's lip) is in the water, and the END splice (CE-3736, kept for S-6) sent him to the bank first | **R7 brought forward for the END as S-2 did for the start**: an end on the band's water mesh (within 2 m, the water open — a move that may swim) is planned on the mesh; the splice stays for a move that may not swim (`KeepAboard`, a mission-plan move) and outside the band; S-6 keeps the vehicle / deck cases and their rails. 📐 then PASS 4/4 (aboard by the ramp at 60.5 s) | leave it to S-6 and lengthen the run: the scenario passes only by swimming to the beach and back — the unrealistic detour this design exists to remove |

## CE-3839 — the coast ford is unreachable (banks cut 1 : 1): change the importer's bank cut? · `2026-12-24` · ✅ **DECIDED `2026-12-24` by the user: NO global bank change**
🔒 *"i am still not convinced. bigger rives arent fordable everywhere - only where they are truly shallow, which is usually where some road features are. small brooks are not deep so they should not need cutting. so where that cutting really help?"* → backend's revised lean → *"agreed, record it and continue fording. and tell terrain lane to check for brook imports."*

| | decided |
|---|---|
| river banks | ⛔ unchanged — the importer keeps its 1 : 1 cut; a big river is fordable only where it is truly shallow, which is where roads cross |
| road fords | the road's surface through the water is already kept uncarved (`WaterBedCarver` `roadLock`, "a ford: the road is kept") — V-6 makes the road graph route vehicles through them |
| brooks | carved drivable FROM THE START by terrain's stream import (V-5, the `terrain` lane — not `zones`), a brook carve, not the river carve |
| the `coast` test ford | the ONE test water body gets an authored gentler bank (or a track through it) in the test terrain's input, so the fording scenarios have a place — no real terrain changes |

## `2026-12-24` — four answers from the user · ✅ **DECIDED**
| row | answer |
|---|---|
| CE-3815 + CE-3837 | *"i do not want to break amphibian to tasks myself, do it please"* ⇒ backend designs amphibians and vehicle fording together and breaks them into tasks |
| CE-3833 | *"yes to radar sensor damage"* ⇒ a "sensors" damage effect + a radar part (ui) |
| CE-3834 | *"accept the ship carve memory"* ⇒ ~34 MB per 20 s carve refresh accepted |
| S-5 / coarse world | *"check terrain's lane coarse world design for the open sea planner (and coarse world in general)"* ⇒ read and folded (see the swimmer design) |

## D3 (terrain's question) — should a VEHICLE ever cross a ford, and through which mechanism? · `2026-12-24` · ✅ **DECIDED `2026-12-24` by the user: A, widened** — *"trucks can ford if ordered. same with tanks and other vehicles allowing fording. smaller stuff like brooks shoudl be fordable for vehicles capable of that."* ⇒ any vehicle whose type can ford (trucks, tanks, …) crosses water up to its fording depth WHEN ORDERED; a BROOK (small water) it can ford is crossed without an order; built as CE-3837 (R-3132) (asked in `NOTE_Terrain_To_Backend_Sparse_Terrain_Seams.md`)

| | |
|---|---|
| today | the vehicle layer has NO water (swimmer R3, built in CE-3824); amphibians are designed separately (Motion_Domains §5l, CE-3815: one mesh over ground + water, the water a priced area) |
| ⭐ lean | **A — yes, a vehicle fords water no deeper than its TKB fording depth, only when ORDERED to ford** (the same `MaySwim` permission, read as "may enter water"), and as an AREA on the vehicle layer, not a link: the band's `ShallowArea` / `WadeArea` up to the type's depth, priced by its wading speed. Built WITH CE-3815 (the same water source and the same area machinery), not as a separate mechanism |
| B | never — a truck takes a bridge or stays; only amphibians enter water |
| what changes the lean | if fording vehicles are not wanted in any scenario yet, B costs nothing now and A stays the design for later |

## CE-3826 — swimmer S-2: two calls · `2026-12-24` · ⏳ **TAKEN on the lean — say if either should change** (folded into DESIGN_Swimmers_On_The_Navmesh §1a)

| # | the question | ⭐ lean taken | the alternative |
|---|---|---|---|
| ① | a swimmer IN the band's water is still spliced to the nearest bank (CE-3736) before planning — R7 retires that inside the band only in S-6. The S-2 scenario's swimmer was spliced to the quay's FOOT and stopped at the wall | **bring R7 forward for a START on the band's water mesh** (within 2 m, the water open): planned on the mesh, so the search picks the landing (a beach, or the quay's shore link). The bank leg stays outside the band, for a deck, for a vehicle, and beside a vessel (until S-3 cuts hulls — 📐 nv-board-and-stand); the END splice and S-6's rails (CE-3753's jeep, `KeepAboard`) stay S-6's | leave it to S-6: then S-2's links are reachable only by a swimmer who started on land |
| ② | a man dropping in off a quay: is there a safe-drop limit to respect? | **none exists in the code** (searched: no safe-drop / fall-height constant; `WaterFallSystem` is a laid bridge's collapse) — the drop is capped by `ShoreLinks.MaxClimbM` 2.5 m, the same as the climb | add a fall-damage rule: out of S-2's scope |

## CE-3824 — swimmer S-1: four calls the build had to make · `2026-12-24` · ⏳ **TAKEN on the lean — say if any should change** (none blocks; each is folded into DESIGN_Swimmers_On_The_Navmesh §1a)

| # | the question | ⭐ lean taken | the alternative |
|---|---|---|---|
| ① | T2: a man on a DECK over the water (z above the level + 0.1 m) whose move ends ashore — splice him through the bank or not? | **not for a KEPT man** (nobody ordered the move: `KeepAboard` 1) — he stays (unreachable), never walked off the deck into the sea; **yes for a move that may leave the deck** (ordered / not aboard) — the CE-3753 deck rule, so a beached craft's ordered men still go ashore. ⛔ Supersedes CE-3812's rail line *"ashore, kept aboard: reachable"* (it crossed 18 m of 2 m deep sea — exactly the T2 defect) | never splice a man on a deck (the literal T2 text): every ordered disembark from a beached craft without a frame path would become unreachable — a regression with no design for the replacement yet (§8.2 ① "goes by his frame" has no planner for one end aboard) |
| ② | R1 "depth > 0": what is a cell inside a water polygon whose bed lies at or above the level? | **baked at the bed's OWN height (never a water surface under it) and stamped `ShallowArea` — CLOSED to a move that may not swim, open to one that may — where the body's bed is carved somewhere** (every carved bank has such a rim: 📐 without it the water never joined the bank, a one-cell gap); **cut, as before, if the body has no carved bed at all** (water drawn on flat ground: `FeatureKindsTests.Water_IsImpassable`, the O2 overlay rail, uncarved imports). ⛔ First built as plain ground open to all: 📐 `nv-board-and-stand` red (the deck's standers pulled off a beached craft; A/B'd: band off ⇒ pass, rim off ⇒ R1/R2 pass) — closed, every cell under a water polygon stays what it was for a man who may not swim | all such cells open ground: the regression above; all cut: no carved river joins its banks |
| ③ | R3 ① "an explicit SWIM / FORD order" — no such order exists | **a flag on the move**: MoveToLocation's `ford` (in the DTO's padding) puts `NavLayerSelection.WaterModifier` on the move's mask (the `ClimbModifier` precedent); the brain folds the bit into `NavigationIntent.MaySwim` | a new `Ford` behaviour (catalog, names, tree, resolver) for what is one bit of an existing move |
| ④ | `nv-archipelago` on `coast` | **the closest case**: coast's lagoon island is NOT reachable from its water (measured: no path, 13 631 expansions — its banks need S-2's shore links), so the scenario fords the river's deep reach where the lagoon channel joins it; a mission-plan walker beside him takes a scenario bridge | wait for S-2 |



## CE-3810 — a WOUNDED man's dash to cover across open deck: allowed, or must he crawl? · `2026-12-23` · ✅ **DECIDED `2026-12-23` by the user: A — CRAWL** (*"Crawl to it."*): R4 stays strict; a man under fire whose way to cover would keep him up in sight longer than a rush (3–5 s) goes prone and crawls

**The measured case** (`nv-deck-cover`, after the watchdog fix `63d752f20f`): under PKM fire from the beach, the sailor is KNOCKED DOWN by a hit (CE-2571's shock) ~5–13 s, gets up WOUNDED (1.8 m/s instead of 3), and crosses ~10 m of open weather deck CROUCHED in the gunner's sight to the cover point on the deck's far side — > 3 s upright-or-crouched in sight ⇒ the realism row R4 ("never upright in the gunner's sight for 3 s") FAILS at 17.25 s.

| option | |
|---|---|
| **A — keep R4 strict; a wounded man under fire CRAWLS (prone) to cover when the dash would exceed a rush (3–5 s)** (⭐ lean) | the infantry rush rule ("I'm up — he sees me — I'm down": 3–5 s) is exactly what R4 encodes; a wounded man is slower, so he should go prone sooner, not be excused. Cost: the under-fire mover must pick crawl over dash by the time in sight (behaviour code — `UnderFireMoveSystem`, partly behaviors') |
| B — R4 allows one dash up to ~5–6 s for a man getting up after a hit | cheaper (a row change), but it rewards the unrealistic case R-3130 forbids bending a row for |

⇒ skipped until decided; CE-3810 stays open with the watchdog half fixed.

## CE-3792 — how a man who steps off a ramp clears a vehicle's exit lane · `2026-12-22` · ✅ **DECIDED `2026-12-22` by the user: A** (*"agreed with the side step for 3792"*)

**The question:** a man leaving over a ramp is set down at its foot (`VehicleOpeningsCatalog.RampFootLocal`: the lip + 0.6 m, lanes ±0.3 × width) and stays there; a vehicle
driving off behind him stalls (📐 `nv-landing-craft-jeep` with `lcm-well` opted in). With paths aboard off the scenario passed only by accident (troopers wrongly planned on the
beach mesh crowded him aside) — CE-3792, measured by logging every path request.

| option | cost | gives |
|---|---|---|
| **A — the dismount clears the lane**: a man leaving over a ramp walks on to a point beside the lane (beyond the ramp's half-width + ~1 m, a few metres out), the way men leave a landing craft | small, backend (the dismount's foot) | ramps never leave a man in the exit lane — every ramp (LCM, C-130) |
| **B — infantry give way to an approaching vehicle** (a general behaviour) | behaviors lane, larger | also covers roads, gates, a man standing in any vehicle's way |

**Lean: A now, B as a behaviors item** — A removes the measured cause where it is made; B is the general rule and belongs to behaviors. ⇒ CE-3792 skipped until DECIDED; `lcm-well` stays opted out of paths aboard.


## CE-3756 — a BUS needs 30 seats; a carrier holds 12 · `2026-12-22` · ✅ **DECIDED `2026-12-22` by the user: B** *(A first, then revised)*

**The question:** CE-3756 ② asks for *"the bus's 30 seats at their declared places"*, and its scenario `bus-ride` seats 20 soldiers. 📐 Measured: a carrier's
seat list is `PassengerBuffer.Passengers`, an inline array of `PassengerBuffer.Capacity = 12` (`InteractionComponents.cs:20, :71, :131, :321`) — a RECORDED
component, and its wire topic's width (`SimDescriptors.cs`, `EntityPassengersTranslators.cs`); ~130 references. The last change of it was F4 (Air Ops §7a,
user `2026-10-14`: *"extend the wire capacity … No problem extending"*, 8 → 12).

| option | cost | gives |
|---|---|---|
| **A — Capacity 12 → 32** (the IDL, the three inline arrays, the seat-indexed code) | a wire + recording change every node and the IG take; +160 B per carrier (every vehicle) | the bus's 30 seats + a driver; room for a train car / a C-130 (64 — a later question) |
| **B — a bus with 12 seats, the rest stand** (`Aboard`, CE-3748 — no cap) | none | `bus-ride` becomes 11 seated + 15 standing; ⚠ a bus full of standing soldiers is less realistic |
| **C — a second, larger list for big carriers only** | a second seat mechanism | ⛔ two implementations of one concept (ruling 9) |

**Lean: A** — the F4 precedent was this exact change and the user called it no problem; the list is sent only on change, so the wire cost is a size, not a rate.
✅ **DECIDED `2026-12-22` (user): B — keep 12** — *"we do not need to raise the seat number, lets keep what we have … the bus does not need to be visually fully occupied"* ([Fighting_Aboard](../../designs/naval/DESIGN_Fighting_Aboard.md) FA-14). ⛔ The earlier A (12 → 32) is WITHDRAWN. Build CE-3756 with 12 seats (driver + 11); the rest of a squad stands (`Aboard`); `bus-ride` becomes 11 seated + standing.

⇒ CE-3756 skipped until DECIDED. 📐 Drafted meanwhile (data only, attached to no type yet): `assets/buildings/bus-saloon.building.json` (a low floor 0.35 m,
windows both sides, two doors on the kerb side) and `box-truck-cargo.building.json` (the cargo box, a rear roll-up door) — the truck needs no decision and can be
attached on its own.


## CE-3609 slice 2 — how a MOVING building's wall breach is told apart from a world building's · `2026-12-22` · ✅ **DECIDED `2026-12-22` by the user: A**

**The question:** C5 ③ (a frame's wall breached by a charge lets sight through). Slice 1 (its doors) is BUILT. A breach lives in a `BuildingDamage` record — a
recorded, saved, REPLICATED component (`BuildingDamage.cs:74`, on the wire as `EntityBuildingDamage`) holding a world `Building` index and world `Panel` indices.
📐 Measured: the world damage table collects EVERY `BuildingDamage` record by index alone (`BuildingDamageTable.Collect`, no key check) ⇒ a frame's record
(building 0, its local panel k) would be read as the WORLD's building 0, panel k. So the record has to say which frame it belongs to.

| option | cost | gives |
|---|---|---|
| **A — a `FrameId` field on `BuildingDamage` (0 = the world)** + its IDL / translators; the world table skips frame records, a per-frame table reads them | a wire change every node and the IG take (one int); the recordings' format | explicit, self-describing; nothing else changes meaning |
| **B — encode the frame in `Building`** (e.g. `−(frameId + 2)`, panels local) | no wire change | ⚠ a sentinel inside an index: every reader of `Building` must know it (the reconcile already treats `Building < 0` specially — it would DESTROY these) |
| **C — no breach on a moving building** (its walls only block) | none | ③ dropped; landing craft / ships keep unbreakable hulls (penetration by rounds already works, CE-3750) |

**Lean: A** — B hides a second meaning in an index that already has one (the reconcile's `Building < 0` would delete frame damage on every terrain edit);
C gives up the plan's ③. ⇒ CE-3609 slice 2 skipped until DECIDED; slice 1 (doors) stands on its own.

✅ **DECIDED `2026-12-22` (user): A** — *"add a field naming the moving building"*: a `FrameId` on `BuildingDamage` (0 = the world), its IDL / translators, the world table skips frame records, a per-frame table reads them. Build slice 2. ⭐ **BUILT `2026-12-22`** — the field on the component; on the WIRE the existing key `frame/<id>` carries it (no IDL change was needed).

## CE-3764 — the PART CAP for a ship (and a NAVAL body plan) · `2026-12-22` · ✅ **DECIDED `2026-12-22` by the user: A**

**The question:** C-10 — a ship's compartments exceed `PartDamage.MaxParts = 16` (`BodyPartComponents.cs:19`): a recorded, saved, REPLICATED component (it is in the
sim descriptors' IDL). 📐 Measured: zones already address 32 parts (`ResolvedZone.PartMask` is a `uint`); only the damage array and its wire hold 16.

| option | cost | gives |
|---|---|---|
| **A — keep 16; a ship groups compartments into ≤ 16 parts** (engine room, magazine, bridge, holds…) | none | every vehicle unchanged on the wire; a ship's parts are coarse |
| **B — 32 parts** | the replicated `PartDamage` doubles (16 → 32 bytes + marks), an IDL change every node and the IG must take, recordings' format | fine-grained compartments |

**Lean: A** — the LCM and the CB90 fit 16 parts comfortably; B is a wire change for a ship nobody has built. ⚠ Either way the CB90's / a ship's KIT is ui's ShapeKit
(the CE-3751 decision). ⇒ CE-3764 skipped until DECIDED.

✅ **DECIDED `2026-12-22` (user): A — keep 16 parts** — *"keep 16 parts. we do not have so big ships requiring more"*. A ship groups its compartments into ≤ 16 parts; the naval body plan is still needed.

## CE-3751 / CE-3756 — the LANDING CRAFT's (and a bus's) PART KIT: who authors it? · `2026-12-22` · ✅ **DECIDED `2026-12-22` by the user: A**

**The question:** CE-3751 (Vehicles_With_Decks §3d — damage inside reaches the vehicle's PARTS: engine, fuel, the magazine) needs a part KIT for the LCM. 📐 Measured:
a vehicle's kit is resolved by NAME only from `VehicleBody.Kits`, a table GENERATED from ui's `ShapeKits` (`VehicleBody.Tables.g.cs`: *"do not edit by hand"*,
`VehicleBodyParityTests` `HROT_GEN_VEHICLE_BODY=1`) — the same shapes that DRAW the vehicle in 3-D; a TKB type cannot declare its own parts (`BodyZonesDto` holds zones
over a named kit). ⚠ Boats have no ui 3-D family yet (CE-3781, sent to ui) — so the kit and the family are ONE piece of ui's work.

| option | cost | gives |
|---|---|---|
| **A — ui authors the boat (and bus) ShapeKits under CE-3781, backend regenerates and builds CE-3751** | waits on ui | one source for the drawn hull and the struck parts (the parity rail holds) |
| **B — backend authors the LCM ShapeKit in ui's file (cross-lane edit)** | a day, now | ⛔ backend decides how the boat LOOKS in 3-D — two lanes on one surface |
| **C — a backend-only kit table for boats** | small | ⛔ a SECOND kit source beside the generated one (ruling 9) |

**Lean: A** — the kit IS the drawn shape; ui owns it and needs it anyway for CE-3781. ⇒ CE-3751 (and its CE-3752, and CE-3756's kit half) skipped until DECIDED or
ui's kit lands; a NOTE went to ui ([NOTE_Backend_To_Ui_Boat_Kits](NOTE_Backend_To_Ui_Boat_Kits.md)). Backend continues with CE-3753 (a jeep aboard drives off).

✅ **DECIDED `2026-12-22` (user): A — ui authors the boat and bus part kits** (as part of their 3-D shapes, CE-3781); backend regenerates and builds CE-3751 / CE-3752 / CE-3756's kit half when ui's kit lands.

## CE-13026 — the THERMAL CLOAK: a kit a man puts on and off, or a cloaked soldier TYPE? · `2026-12-22` · ✅ **DECIDED `2026-12-22` by the user: B**

**The question:** DW-7 (Drone_War §9.2) says *"a `ThermalCloak` kit component (unmanaged, replicated) sets body and face to the air + a leak"*. 📐 Measured: no kit
component exists to carry a flag (search `struct *Kit*`); `ThermalState` — what `ThermalScene.Unit` reads — is stamped from the TKB on EVERY node and is
neither saved nor replicated. 26 component ids are free (`ComponentIdCatalogueTests`, `2026-12-22`).

| option | cost | gives |
|---|---|---|
| **A — a cloaked soldier TYPE** (`Gen.ThermalCloak { Leak }` stamped into `ThermalState`; e.g. "Rifleman (thermal cloak)") | small: no id, no wire — the same on every node by construction | a scenario places a cloaked man; ⛔ he cannot take it off |
| **B — the kit component** (a new unmanaged `ThermalCloak`, an id, a DDS descriptor + translator, saved) | ~6 files and a wire topic | worn and taken off by an order (a behaviour, later) |

**Lean: A now, B when a behaviour needs to take the cloak off** — the realism the design asks for (the body hidden, the barrel betraying him, the face only
with a hood) is the same; only the toggle waits. ⇒ ⛔ not built until DECIDED: A deviates from the approved DW-7 text.

✅ **DECIDED `2026-12-22` (user): B — the removable KIT** — *"removable kit"*: the `ThermalCloak` kit component as DW-7 says (unmanaged, replicated, saved, its own id + descriptor + translator), worn and taken off; ⛔ not the cloaked-soldier type.

## CE-13037 — how far beyond a trench's lip a climb ends (`ClimbLinks.ReachM`) · `2026-12-21` · ✅ **DECIDED by the user: 1.4 m beyond (2.4 m)** · ⛔ **SUPERSEDED `2026-12-22` (CE-12036)**: 0.45 m beyond (1.45 m) — the user chose a climb clip that ends CROUCHED (*"ends up in crouch which looks realistic"*) and asked *"can you implement the HROT backend change yourself"*; the roll-and-lie this room was for is gone — 🔒 *"Move it to 1.4 m"* · ⭐ as built (CE-3742): the climb OUT only — one two-way link at 2.4 m turned `lt-trench-jump-in` red (base green), so each climb point is now two ONE-WAY links: out to 2.4 m, in from 1.6 m (the lip, unchanged)

**The question:** unreal-ig asks the climb-out's far end to lie ≥ 1.2–1.5 m beyond the lip, so the roll ends with the whole body on the ground. 📐 Measured: the ground end
is 1.6 m from the trench's line (`ClimbLinks.ReachM`) = ~0.6 m beyond the 1 m cut. **Lean:** 2.4 m (1.4 m beyond the lip) — realistic (he rolls clear of the edge) and
the IG's ask; ⚠ every trench's navmesh bake changes, so the trench scenarios (`front-trench-*`, `lt-trench-*`) are re-run after. **B:** keep 1.6 m (the IG ends its roll
half on the lip).

## CE-13094 — how many troops a landing craft carries: the passenger buffer is 12 seats · `2026-12-21` · ✅ **DECIDED by the user: B**

🔒 User, verbatim (`2026-12-21`, with the IG's pictures of the speedboat and the landing craft): *"speed boat 5 soldiers · landing craft trrop stand on
the deck, no need to widen now"* ⇒ **B**: the buffer stays 12; the LCM keeps coxswain + 11 seats until W5 (CE-13097) lets troops stand on its deck as a
framed building. The speedboat's five seats (driver + 4) already match its five soldiers.

**The question:** the IG's landing craft offers 24 standing troops (the real LCM carries ~60); HROT's carrier holds **12 seats** (`PassengerBuffer.Capacity`, an inline array recorded and replicated). Built today: coxswain + 11.

| the lean rests on | code | design basis |
|---|---|---|
| the buffer is fixed at 12 | ✅ `InteractionComponents.cs:20` (`PassengerBuffer.Capacity = 12`); `WeaponSystems.MaxControlled = Capacity + 1` | ✅ UH-60: *"the passenger list is 12 wide"* (user, 2026-10-14) |
| the landing craft is a framed building (a deck men stand on) | — | ✅ NV-11: *"the landing craft is a framed building … on a naval body"* (underground §7, `Aboard` + the carry, CE-3719) |

**Lean — B:** keep 12 seats for the crew and the men who RIDE; the troops in the well are men STANDING ON A DECK (NV-11's framed building, carried by the frame — no seat limit), which W5 (CE-13097) builds. **A:** widen the buffer to 32 (every recorded carrier grows; a recording format change). **C:** keep 11 seats and stop there.

## CE-13023 — the kill chain: what the HQ's FireSupport orders a drone asset to do, and where D-5's delay lives · `2026-12-21` · ✅ **DECIDED by the user: B**

🔒 User, verbatim (`2026-12-21`): *"dont do anything which is already planned for retirement, so likely option B."* ⇒ B as leaned below; ⛔ nothing new built into the retiring `DroneTeam` / `DroneOperator` path beyond reading the neutral order. ⭐ **As built (§14.10a):** the delay is held by the HQ, not carried on a new order — no `DroneStrikeOrder` type; the post gets the existing neutral `StrikeOrder`; default 45 s (user: *"shorten the delay to under one minute max"*).

**The question:** §7 (written `2026-12-17`) has the squad-style `DroneTeam` take the order, wait the scenario delay (D-5, 3–5 min) and have its OPERATOR launch; §14 (`2026-12-20`, R-4423/R-4424) folds `DroneTeam` / `DroneOperator` into the drone HQ's `DroneStrike` play and makes a strike CREATE its group from a stock (behaviors' CE-13085, backend's CE-13088). Building §7 now builds the path §14 retires.

| the lean rests on | code — how it IS | design basis |
|---|---|---|
| assets are classified per roster member | ✅ `SupportCommandBehavior.KindOf` (`:372`) — helicopter · plane · battery · ground · engineers; no drone kind | ✅ §7 H→T is "the only new link"; DW-26 "the kill chain tasks ANY drone HQ … the same way" |
| the answer order is heli → battery | ✅ `SupportCommandBehavior.cs:~95` | ⛔ none states where drones rank |
| no existing scenario mixes the two | ✅ measured: 14 scenarios run `SupportCommand`, **0** hold a `DroneTeam` | — |
| the post has no behaviour yet | ✅ CE-13027 as built: it stands | §14.9 CE-13085 |

**Lean — B:** build the H→T link against §14: `SupportAsset.DroneHq` (a type carrying `DroneHqDto`, or a unit whose roster holds a drone), answered after the helicopter and BEFORE the battery (drones are the modern front's strike; 0 / 14 scenarios change); the order is ONE neutral `DroneStrikeOrder { Point, NotBefore }` where `NotBefore` = now + the HQ's D-5 delay (`SupportCommandParams.DroneStrikeDelaySeconds`, default 240 s — the delay is DATA on the order, so whichever executes it, today's `DroneTeam` or tomorrow's play, waits the same). Until CE-13085, `DroneTeamBehavior` reads that order as its Strike point after `NotBefore` (a few lines, folded away by CE-13085).
**A:** §7 as written (the delay inside `DroneTeamBehavior`) — cheaper now, rebuilt by CE-13085. **C:** wait for CE-13085 and build only `KindOf` + the order.
**Costs:** B ≈ 1 slice + `front-seen-then-struck`; A ≈ the same, thrown away later; C leaves MF-2a's scenario unbuildable until behaviors' play lands.

## CE-3494 — the unit intent and the held plan · `2026-11-22` · ✅ **DECIDED by the user** (R-3114…R-3117)

🔒 User, verbatim: *"switch ruling 50 from discarding to pausing the plan and resume only by the user"* · *"agreed with restarting the paused task"* ·
*"making the mission plan and the intent mutually exclusive in the editor is a great idea"* · *"If this turns out not to be practical, then let's edit the memory directly."*

| | |
|---|---|
| the model | NOW (what runs) vs NEXT (the authored intent, one value per slot); the request systems run only when time advances — intent first, then every request since the last step, in order (the independent review moved it off 'fold every request', design §9) — [DESIGN_Unit_Intent.md](../../DESIGN_Unit_Intent.md) §1 |
| the plan | an operator order HOLDS it (`Halted = 2`); only the user resumes; Resume restarts the held task (R-3115, supersedes Entity Commanding ruling 50) |
| edits | no general queue: the AI request and a breakpoint edit are queued; everything else writes directly, as today (R-3116) |
| priority | intent first, then the plan's tick; edit mode: intent task XOR plan, warned both ways (R-3117) |
| supersedes | the CE-3445 entry below: its "the step-reader window" mechanism — the fold into a component replaces it (design §7, first rejected line) |
| §8 O1–O3 | ✅ DECIDED `2026-11-23` as leaned (user: *"i agree witho your leans"*, R-3118): Brain tab first expander · Superior in edit mode, Operator live · R-4137 rows case by case (CE-3496) |

## CE-3445 — nothing takes effect on a paused frame (B) · `2026-11-22` · ✅ **DECIDED by the user**

🔒 User, verbatim: *"i cant imagine how an order could take effect on paused world where no simulation should be running. at most it could be placed to some queue
to be executed the first frame after the pause."* · *"isnt this the same flaw as fith order? does it need to? why not on the first unpaused frame, wouldnt that be one
single way for anything?"* · *"'edit mode would then keep the AI as authored data' - i hoped this is what should have been happening. intents are the way to store AI
settings at editing time … My desire is simplicity and consistency."*

| | |
|---|---|
| the rule | ONE way for anything: a behaviour change (an order from HTTP / UI / the commander seat, a brain's order, a unit's type defaults) takes effect only on a frame where time ADVANCES; one that arrives while paused waits (the paused/stepped design's step-reader window) and lands on the next step, in order |
| editing | the AI is the INTENT (`InitialBrainIntent`: task, SOP, ROE) — kept on the unit for the whole edit session (no longer Transient / consumed), shown and edited by the AI panels, and what the SAVE writes (same JSON keys, so no scenario file changes). A running behaviour exists only once time runs |
| a run | on its first advancing frame each intent starts through the ingress, as a load does today |
| supersedes | the paused/stepped design's "BehaviorIngressSystem — EVERY edit" row (Appendix A) and R-192's save-from-the-running-state (`BrainSnapshotTranslator`, Sensors_And_Doctrine §7.5) — kept as HISTORY |
| why not A | A (the rule only during a run; editing keeps applying at once) was the coordinator's lean only because it changed less — the user: B is the consistent one |
| next | the design (UML, `DESIGN_Paused_And_Stepped_Execution.md`), then the build (behaviors' infrastructure — a cross-lane edit, said), then the 1- / 4-thread pairs again |

## CE-4686 — the four findings of the LLM commander over aggregated units: lane decisions TAKEN · `2026-11-24` · 🟢 **TAKEN — reverse any by writing DECIDED here**

| # | decision | why |
|---|---|---|
| 1 | ① ⭐ **HQ-3 AMENDED (HQ-3b)**: a commander of UNITS (its roster holds commanders or stochastic units) relays its picture's fresh GROUND elements up one level — grouped (50 m), the freshest speaking with its own age, ≤ 2 groups per sender, refreshed on a 25 m move or every 15 s | the company heard no infantry at all; HQ-3's reason (an HQ's 8 slots filling with infantry) is kept by the bound and by #2. ⚠ `CE2310_…` now expects the rifles relayed — the amendment, not a regression |
| 2 | ① a FULL picture evicts an unflagged element before any IndirectFire / AirDefence one; a ground report never pushes a support element out | protects every superior alike — no class says "this is a support HQ" |
| 3 | ① the criterion "commands units" (a live roster member is a commander or a stochastic unit), not "has no SquadCognitiveState" | a platoon's leader entity may carry a cognitive state with an empty pool; what has no eyes is a commander of commanders |
| 4 | ② roles through a READ-ONLY interface on the plays' blackboards (`IPlayRoles`), read via `OccurrenceSlotCatalog` | the one way into a running behaviour already exists; each play names its own roles, the seat never learns a layout. A cross-lane, additive edit of four plays |
| 5 | ③ a subordinate's SupportByFire: `support_at` = where it stands, the objective = what it fires at; a physical platoon gets the KIND (`PlatoonSupportByFire`), a squad or a stochastic unit keeps Attack + HoldBack | measured: the kind resolves to nothing for a squad and to the HoldBack-reading generic attack for a stochastic unit |
| 6 | ③ ⭐ R-8392's hold-back half AMENDED (⛔ the first version of this row said "not changed" — the run overturned it): at Physical a platoon's hold-back attack re-resolves to `PlatoonSupportByFire` (Position carried, HoldBack dropped); a company's still waits | 📐 measured: the old rule CLEARED the order at a forced split (TaskFailed 150 m short) — the AGG lane's code, changed under the user's "all 4"; the ruling's premise ("no platoon play holds back") was false since `PlatoonSupportByFire` fulfils SupportByFire |
| 9 | ③ an order its unit REPORTED failed (picture progress TaskFailed) leaves the seat's in-force table | measured: the model's re-issue of the cleared order was answered "already in force — nothing sent" |
| 7 | ④ `BoundOrder { Position, SupportPoint, Speed }` — the place is `Position` (as Attack / Defend), not `Objective` | the stochastic generic attack (the table's Bound row for a stochastic unit) already reads `Position`; the physical Bound plays accept it and read it when `Objective` is unset |
| 8 | ④ `PlatoonBound` with no support point sets its cover AT the objective | the commanders always filled it; an unset field sent the cover to (0, 0) |

## CE-4685 — the LLM commander over AGGREGATED units: lane decisions TAKEN · `2026-11-24` · 🟢 **TAKEN — reverse any by writing DECIDED here**

| # | decision | why |
|---|---|---|
| 1 | the seat's echelon comes from the entity header's DIS type first (then the TKB type, then `AggregateUnit.Echelon`) | the routing table resolves the plays from the SAME header — the seat's words and its plays can never disagree |
| 2 | ⭐ **USER `2026-11-24`: the seat gives ORDER KINDS, never a behaviour name** (*"We need to introduce the order kinds to higher level echelons. We cannot call directly a behavior name"*): his whole unit gets `Order.<kind>`; the kinds offered are those `OrderReissue.PlayFor` resolves for his class (a company: Attack, Defend); "still running" reads `CurrentOrders` by kind | ONE table decides what a class runs (shared, never duplicated) — the seat now takes the same path as a superior's `CommandOrders.Order`. ⛔ Superseded the same day: the seat named the plays (`CompanyAttack`) |
| 3 | an aggregated row gives its men only once its slot table holds slots | 📌 at seat open the table is not filled yet — "0 men" told the model the platoon was gone |
| 4 | the split is news ONCE, a waking event worded "near the enemy" (not "in contact") | the hand-over is the 600 m band (X-5), not contact; the seat keeps the same entity, so its orders stand |
| 5 | ⭐ cross-lane (the AGG lane's `UnitRelayBehaviors`, CE-8307): a child GIVEN the relayed order but not yet running it is busy for 3 s sim | 📌 measured on `llm-company-aggregated`: the relay ended 2 frames after ordering and ending it cleared the squads' moves — every split platoon stopped where it split. A child that never starts still lets it end (never a hang) |
| 6 | the scenario sits inside BOTH of berlin's grids (collider ±750 m, perception [0..1000]) | 📌 the first two placements put units outside one or the other: Red unseen, no fight |

## CE-4684 — the LLM commander L-3c (the decision contract): lane decisions TAKEN · `2026-11-23` · 🟢 **TAKEN — reverse any by writing DECIDED here**

| # | decision | why |
|---|---|---|
| 1 | the chat-model mind answers with decisions by DEFAULT; `HROT_COMMANDER_FORMAT=tools` keeps L-3a's tool calls | the contract is what L-3b measures; the tools format stays for the side-by-side baseline |
| 2 | ⚠ the design's `Via` / `Orient` are NOT in the schema | no order on this path takes them — a field the executor ignores teaches the model nothing true |
| 3 | `support_at` is a PLACE (a play's support position), not a unit | `PlatoonBound` / `PlatoonAttack` take a support point; the order path has no "supported unit" |
| 4 | validation is all or nothing: any problem ⇒ the whole decision goes back once, then CONTINUE | a partly applied decision is a plan nobody made; the model repairs one coherent answer |
| 5 | a play AND a squad order in the same decision is a validation error | a squad order ENDS the play (§5b) — the model is told, not silently overridden |
| 6 | ⭐ a stale decision's refusal is NOT a wake | 📌 measured: as a wake it staled the next answer too — 15 refusals in a row, the clock held at 00:00:36. The newer news it was stale against re-asks the model anyway |
| 7 | the model's next decision is held to ≥ 10 s and ≤ 300 s after the last wake | a floor keeps a fallback (CONTINUE, no new deadline) from asking every frame; the ceiling = the schema's maximum |
| 8 | terrain facts: a soldier's eye 1.7 m sees a man's chest 1.0 m; a standable place is judged at its own spot, a building at the standable points around its walls; cover ≥ 4 points covered, 1–3 partial; a vehicle reaches within 15 m; foot pace 1.4 m/s | 📌 a 6 m ring (the first build) read the objective behind the Low Wall as seen from the house — the place is where a man stands |
| 9 | terrain facts go in EVERY seat's static block, not only a decision seat's | static, measured once, useful to any mind; the tools baseline's prefix grows by them too |
| 10 | enemy confidence: reports within 30 m are one enemy, a report ≤ 60 s old is fresh | the picture keeps one reporter per element — grouping is the only way to count squads |
| 11 | STRENGTH_BELOW reads the reported colour as Green 100 · Amber 75 · Red 50 · Black 25 | the commander knows colours, never percentages |
| 12 | the watcher's orders are given on the NEXT frame's action pass (injected into the seat's queue) | one order path — the action system's validation, no-op and refusal apply to them like to the model's |

## CE-4683 — the LLM commander L-3a: lane decisions TAKEN · `2026-11-23` · 🟢 **TAKEN — reverse any by writing DECIDED here**

| # | decision | why |
|---|---|---|
| 1 | ⭐ the handoff's lean as built: ONE running estimate, an answer's notes JOINED then capped at 800 chars (`…[cut]`), replacing the last | several notes in one answer are one estimate; a cap with a visible marker tells the model it was cut |
| 2 | ⭐ a note is NO LONGER echoed into the feed as `NOTE:` | 📐 it was in the briefing twice (the radio log AND the notes); the node log (INFO) and the model log keep it |
| 3 | ⭐ the runner's own failure and an outside mind's timeout are NO LONGER notes | they would REPLACE his estimate with a system message; the model log (`failure` / `raw`) and the node log say them — the same rule as CE-4681 #4 for the chat mind |
| 4 | ⭐ the in-force table is ONE dictionary on the seat (`InForce`, `GivenOrder`), replacing B-4's text-only `Given` | "shared, never duplicated": the snapshot shows it, the action system checks a repeat against it |
| 5 | "identical" = the same kind and a point within 2 m — not the same text | *"house"* / *"House"* / *"the house"* resolve to one point; text would miss them |
| 6 | a play's squad orders enter the table from `SubordinateOrders` (the play's run), *since* = when the seat first saw them | the entries carry no time; snapshot granularity is honest and said |
| 7 | a repeat of a PLAY's order is a no-op too — it does not end the play | a direct order ends the play (B-1): re-sending what the play already did would end it for nothing |
| 8 | ⚠ "in force" is the seat's record: a squad that FINISHED a Move is still "in force" for a repeat of the same Move | harmless (it is there); a different order or a play replaces it. A finished-order detector would need a per-order completion signal the squads do not report uniformly |
| 9 | the snapshot's squad line no longer repeats the task — the ORDERS IN FORCE block says it once | the budget |
| 10 | the token estimate is chars / 4 | a rule of thumb for English + JSON, said as such; no tokenizer in the process |

## CE-4681 — the LLM commander L-3 (cloud VM): lane decisions TAKEN · `2026-11-23` · 🟢 **TAKEN — reverse any by writing DECIDED here**

| # | decision | why |
|---|---|---|
| 1 | ⭐ the mind is `CommanderMind.ChatModel` — the reserved `Ollama` value RENAMED (Roslyn), not a new value | the handoff names the scenario value `"ChatModel"`; nothing referenced `Ollama`; any server speaking Ollama's chat API answers it (Ollama, the stand-ins) |
| 2 | ⭐ one conversation per WAKE: `system` = the seat's prefix + a fixed instruction (byte-stable), `user` = `Briefing.Changing()` + the time — NO history of earlier calls | §3: the briefing IS the memory (snapshot, radio log, notes); a growing chat history would blow an 8 B model's context (§6) |
| 3 | the retry keeps the first answer's GOOD calls and adds the second answer's good ones; the tool message names what was taken | ⛔ otherwise a model that resends everything doubles the orders; ⛔ never a second retry (the handoff) |
| 4 | no answer (timeout, refused connection, HTTP error, not JSON) ⇒ NO actions — not ExternalMind's *"no answer"* note | a note lands in the briefing's notes for the rest of the run: a flaky server would fill the context with noise; the model log says why |
| 5 | settings and the run's mind by ENVIRONMENT (`HROT_COMMANDER_*`), not a scenario field | an endpoint is a machine fact, not scenario content; the laptop script runs ONE scenario per model. `HROT_COMMANDER_MIND` writes the seat so the checks see the mind that ran |
| 6 | ⭐ TWO stand-in servers (a C# rail fixture, a Python process) | a NECESSARY difference (CLAUDE.md "shared, never duplicated"): the rails need one in process they control (a hang, a dead port); the run needs a process the editor reaches that can relay to an agent |
| 7 | checks per mind with NO grammar change: an anchor on `CommanderSeat.Mind` + `"if"` | the grammar already had both; a `"mind"` key would be a second way to say the same thing |
| 8 | the model log falls back to `HROT_COMMANDER_LOG_DIR` when nothing records | a verify run records nothing, so L-2's log was absent for the unrecorded Haiku run (status §L-2 ★ run 3); the proof needs every exchange |

## CE-4680 — the LLM commander L-2b: lane decisions TAKEN · `2026-11-22` · 🟢 **TAKEN — reverse any by writing DECIDED here**

| # | decision | why |
|---|---|---|
| 1 | ⭐ `llm-platoon-attack`: the L-2 row *"Red still fires 60 s after its first shot"* is REPLACED by *"Blue still fires 60 s after Red's first shot"*, and L-1's check ④ is BACK as *"every Red man down by the time limit"* (reverses CE-4679 #8's withdrawal for this branch) | 📐 measured, two probe runs: with `run_play(PlatoonAttack)` the play beats Red — every Red down, one Bravo man lost — after about a minute of Red fire, so Red's last shot falls just before +60 s. The row was there to prove "a fight, not a rout"; the fight still lasts a minute (Blue's side), and the outcome is now the check-④ branch that IS expressible |
| 2 | `ScriptedMind.UsePlays` — on in production, off for L-1's rail | the handoff's proof 1 wants the scripted mind on `run_play`; L-1's rail pins the direct-order rule, which stays a valid mind |
| 3 | B-4's task falls back to the SEAT's own last direct order when the commander holds no `SubordinateOrders` | 📌 measured: `SubordinateOrders.Record` records nothing for a commander with no running task (run 0) — the seat's own record is the only source then |
| 4 | B-5's "heard" is NOT shown; asked of behaviors | ⛔ `CommandReport` has no seen / heard bit; `Radius` means two different things (a seen group's spread, a sound's uncertainty) — guessing from it would be a ground-truth-free lie |
| 6 | ⭐ `CommanderBrief` / `PlaceNote` are UNMANAGED (`FixedString128` fields), not the handoff's managed record | 📌 measured: a managed component needs a scenario translator, and in `Hrot.EcsNode`'s serializer list (which cannot see `Hrot.CGF`) — the unmanaged form is auto-serialized like `CommanderSeat`, and `NoReplay` keeps it out of recordings. Cost: 127 UTF-8 bytes per field |
| 5 | component ids 320 / 321 (not the lane block) | backend's block 434–449 is full; 320 / 321 are on the catalogue rail's FREE list, no branch declares them (318 / 319 are the minefields') |

## CE-4679 — the LLM commander L-2: lane decisions TAKEN · `2026-11-22` · 🟢 **TAKEN — reverse any by writing DECIDED here**

| # | decision | why |
|---|---|---|
| 1 | ⭐ **the think-pause is HYBRID**: the frame waits up to 50 ms for the answer (as L-1 did); only a mind slower than that gets the clock held (`PauseTimeIntent` on the node bus, the one pause path) | the scripted mind answers in microseconds, so its orders still land on the wake's own frame and its runs still repeat bit for bit; a model gets the real clock pause the handoff asks for |
| 2 | the seat resumes the clock ONLY if it paused it AND no other `PauseTimeIntent` was seen during the hold (the bus is counted, minus the seat's own) | a user's ⏸ outlives the hold (the handoff's rule). ⚠ The other way round is NOT guarded: a user who presses ▶ during a hold runs the clock while the mind still thinks — the seat does not re-pause |
| 3 | ⚠ the pause lands on the cluster barrier, so sim time stops a few frames AFTER the wake, not on its frame | the one pause path is the master's; a frame-exact stop would need a second path (⛔ ruling 9). The scripted mind is unaffected (decision 1) |
| 4 | the hold's bound is `ExternalMind`'s own timeout (120 s) + 10 s; after it the seat says "no answer — the clock runs on with no orders" | the handoff's "bounded by wall time"; one number owns it |
| 5 | several seats holding at once each pause / resume on their own | one seat is L-2's scope; multi-seat arbitration is L-4's (named there) |
| 6 | the seats are kept WITH the world (`CommanderSeats.For(world)`, the `SquadReportLog` way), not on the pack | the HTTP surface reaches them from the brain world it already has; no host has to remember to wire it |
| 7 | the model log is `<recording>.commander-<netId>.jsonl` — one line per call (`new` radio lines, `actions`, `raw`) and per verdict (`accepted` / `refused` + reason) | "beside the recording", and the verdict line is what names each order the recording holds |
| 9 | ⭐ a STEPPED clock is held by its STEPPER, never paused / resumed by a seat (`CommanderSeats.ClockRunsFree` from the host; the verify run's `HoldsStep` reads `AnyHoldsClock`) | 📌 measured in the proof run: the verify run steps the clock, a pause does not stop explicit steps (sim time ran on while the mind waited), and the seat's `ResumeTimeIntent` would have switched the master to continuous mid-run. ⚠ A user's `/sim/step` during a hold still steps (an explicit act); only the verify stepper waits |
| 8 | ⑤ — the L-1 row *"the fight ends before the time limit: … breaks contact with Bravo (measured outcome)"* is WITHDRAWN from `llm-platoon-attack`; the scenario's `$doc` names check ④ (Red beaten OR break contact) as not expressible until the `any` combinator lands (DESIGN_Scenario_Regression §9, R-4077, unbuilt) | ⚠ the handoff says *"the checks stay as they are"* — but that row pinned the one outcome ⑤ exists to remove (Alpha shot down at once). With the fight ⑤ asks for (contact 76 s → past 420 s, a stand-off) its break-contact branch never comes, and the either/or cannot be said; §9's own rule: encode the expressible part and name the rest, never a weaker condition. Reverse: build `any` (predicate model) and restore check ④ as `any: [Red down, BreakContact]` |

## CE-4676 — the LLM commander L-1: lane decisions TAKEN (not waiting on an answer) · `2026-11-22` · 🟢 **TAKEN — reverse any by writing DECIDED here**

None of these needed the user (no design or ruling decides them, each is small and reversible). They are listed so the coordinator can overrule one.

| # | decision | why — and what would change it |
|---|---|---|
| 1 | ⭐ **think-pause in L-1 = the FRAME holds** (`CommanderActionSystem` waits up to 2 s of wall time for the mind to answer every wake), not a pause of the sim clock | the scripted mind answers in microseconds, so the run is repeatable with no clock involvement. ⚠ L-2 (a Haiku worker, tens of seconds) needs the CLOCK paused instead — a held frame would freeze the editor's UI |
| 2 | **the orders L-1 takes:** Move · Hold · Attack (by the squad's class, `CommandOrders.Order`) · SupportByFire (= Attack with `HoldBack`, R-8303) · Defend / BreakContact (the concrete `SquadDefend` / `BreakContact` through `CommandOrders.Route`, as `PlatoonDefendBehavior` sends them) | ⛔ **not** BoundingOverwatch / SuppressAndManeuver / ClearBuilding: no measured params path from a platoon to a squad for them. The handoff says "if they resolve for a squad"; they are a refusal with the list until measured |
| 3 | `target` resolves as a PLACE (like `where`) | L-1's mind has no entity ids for the enemy, only reported places. An entity target is L-2's tool |
| 4 | ⭐ **a `report` cue in the checks grammar** (`{"on":"report","by":…,"target":…,"is":"Spot"}` over the node's `SquadReportLog`, editor tier) | the scenario's done-when checks ①③ cannot be said without it (CLAUDE.md: a cue the grammar cannot say ⇒ extend the grammar) |
| 5 | the seat's code lives in **`Hrot.CGF/Commander/`**, not in behaviors' assembly | it calls the command chain and never changes it; the CGF pack registers it on every brain node (editor + CGF) |
| 6 | the seat ENFORCES its premise at open: `AssignSopEvent(InertSop, Superior)` if the SOP is not already `InertSop`, and a clear of any running task | the scenario also writes `"Sop": InertSop` — the enforcement makes a seat added at run time (L-2's `/mind`) safe too |

## CE-3473 — a ramming CAR never breaks the barrels (`cp-ram-barrier`, Checkpoint RM-5) · `2026-11-18` · ✅ **DECIDED `2026-11-18`**

**DECIDED `2026-11-18` (the user):** *"follow your lean; also realistic bullet stopping power (if barrel is full of liquid, it might be a serious/resistive obstacle for both the ramming car as well as for bullets"* ⇒ option A, and a barrel's FILL (empty / liquid / …) decides BOTH its breach strength and its protection from fire — one property, read by both.

**Question:** how should a car on a `RamTarget` (a ram order) break a weak barrier of barrels, given that (a) no `contact-breach.json` row takes a
wheeled hull and (b) a barrel is modelled as a SOLID STEEL box (strength 540, above the IFV row's 150)?

**Measured** (`2026-11-18`, while landing CE-3452 — CE-3452 is not the cause, it only stopped hiding this):
| claim | code | design |
|---|---|---|
| a wheeled hull takes no breach row | ✅ `contact-breach.json` (rows: bulldozer, tank, ifv — all tracked — and the animal row); its own comment: *"a vehicle no row takes breaks nothing (wheeled vehicles)"* | ⛔ `DESIGN_Checkpoint_And_Ramming.md` RM-5: *"a car with a `RamOrder` breaches a WEAK barrier through `ContactBreach`"* — K-2's rail uses a TANK |
| a barrel's strength is 540 | ✅ `ContactBreach.Identify`: steel-plate 1000 × short side 0.6 m × height 0.9 m (`ClutterTypes.Barrel`, "steel-plate") | ⛔ searched `docs/` — no record of a barrel's breach strength |
| the scenario's old pass was a FALSE GREEN | ✅ old golden: every barrel at Health 50 throughout; the car passed at y ≈ 292, SOUTH of barrel 1 (y 294) — round the row's end, after looping at its start (the CE-3452 bug). With CE-3452 the car drives its straight line at y 295 and is held between barrels 1 and 2 at x 363.6 | ⛔ the scenario's own Judge line: *"it goes THROUGH the barrels … never a path round"* |

**Options:**
- **A (lean)** — a `"ram": true` row in `contact-breach.json` (any hull of ≥ 1000 kg carrying an ACTIVE `RamOrder`, small barriers ≤ ~60, a ram at ≥ 4 m/s,
  no push, keeps ~0.7 of its speed), last in file order so a tracked row still wins; AND a barrel's breach strength from its real build (a drum —
  a thin shell) rather than a solid box: an obstacle type's own `breachStrength` beside its material. ⭐ Why: RM-5 is the design's stated intent; the
  barrel's BALLISTIC protection (the material, read by fire) stays as it is. Cost: a JSON row + one field per obstacle type + rails; the ram scenarios'
  goldens move.
- **B** — only the ram row, barrels re-materialled (e.g. `fence-metal-sheet` 200 → strength 108). Cost: changes a barrel's protection as COVER for every
  shot through one (the material is shared with fire) — a cross-domain side effect.
- **C** — leave both; the scenario's row is rewritten to what is built (the car is HELD at the barrels). ⛔ Against RM-5 and the scenario's own Judge.

**Meanwhile:** `cp-ram-barrier` stays honestly red (the row is not loosened); CE-3452 lands with it named as this exposed false green.

## CE-3861 — may an UNORDERED man wade a shallow road ford? · `2026-12-24` · ⏳ not asked yet; built with the lean

**Built (lean):** no — a man takes any water, a 0.6 m ford included, only when his move MAY SWIM (an explicit swim / ford order, a goal in the water, already wet:
Swimmers R3). The fine mesh answers the same (a road ford's kept posts are stamped `ShallowArea`), so outer and fine agree (R-3134).
**The alternative:** open ford / shallow road cells to an unordered man, as a capable vehicle takes a road ford (R-3133). It would change the fine mesh too
(the road-ford cells need their own area) and what `nv-unordered-no-swim` rests on.
**What would change the lean:** you saying that men on a road walk through a shallow ford without being told.

## CE-3878 — unreal-ig's models that need MACHINERY: submarines, the UUV, the torpedo, anti-ship missiles, the Pelican · `2026-12-25` · ⏳ not asked yet; nothing built (the lean)

📄 [DESIGN_Unreal_Ig_Models_To_Types](../../designs/IG/DESIGN_Unreal_Ig_Models_To_Types.md) §1 inventory, §2 plan. All the other 30 models already have TKB types and DIS (CE-3816, CE-13187).

| model | what is missing | lean |
|---|---|---|
| Type 209, the generic submarine, the Sea Trident UUV | Subsurface motion: no `LocomotionClass` for it, no depth, no dive / surface | **wait** for [DESIGN_Undersea_Warfare](../../designs/undersea/DESIGN_Undersea_Warfare.md) US-1…US-16 (your decisions), then type them with it. ⛔ Not as Surface hulls now: a TKB type is a permanent wire value with one DIS (R-1068), and a boat that cannot dive would be a wrong type for good |
| the 533 mm torpedo | as a MUNITION (unreal-ig's lean too): an underwater weapon and its run | the same wait (Undersea Warfare owns it); its munition type id then goes to unreal-ig for `MissileKindsByType` |
| Harpoon, Angel Arrow | anti-ship munitions and a launcher that fires them | **wait** for [DESIGN_Harbour_Raid_And_Ship_Defence](../../designs/naval/DESIGN_Harbour_Raid_And_Ship_Defence.md) (owns anti-ship missiles); then the munition ids go to unreal-ig |
| D77-TC Pelican | nothing technical: it is a fictional game vehicle | **no type**, unless you want it as a show piece (it would be a rotorcraft copy, data only) |

**What would change the lean:** your US decisions for the subsurface three. If you want a show piece, the Pelican.

## CE-13300 (`2026-12-29`) — the population area's params `Preset` has nothing to name

| | |
|---|---|
| premise | §19.7 gives a civilian area a `Behavior` **and a params preset** |
| measured | no behaviour params preset exists: `search_graph(".*Preset.*", Class)` = 23 (scenario run presets, seat presets, gizmo / dock / vehicle presets), grep for "params preset" finds only §19.7 itself |
| built | the `Preset` field is stored and saved; a named one is logged and ignored; the behaviour runs on its defaults. Everything else of CE-13300 is built |
| lean | keep it defaults-only until a scenario needs other params; then give the area a params JSON (a managed, authored-only companion component) rather than invent a preset catalogue |

## 2026-12-29 — CE-5524: `lc-beacon`'s priority drive never reaches SUMO — the cause is a DESIGN rule, not a bug

| | |
|---|---|
| measured | `lc-beacon.log` (editor `--verify`, `living-town` with its net): the net loads, `TrafficBodyFeedSystem` tells SUMO the bodies, but the session NEVER STEPS — no `SUMO holds … lane obstacles` line (the first step always logs it, `TrafficSession.cs:~300`), so `ApplyHandovers` (`:228`, run only inside `StepTo`) never runs ⇒ neither "took" nor "refused" |
| why | `TrafficModules.cs:192` requests a session only `if (TryServedDemand(world, …))` — a world with no `TrafficDemand` (TKB 8850) gets `_runtime.Request(null)`. `lc-beacon` has none; `cv-red-lights` / `cv-mode-1-to-2` (the scenarios that DO prove a priority drive on SUMO) each carry one |
| the design | AQ93 §12.1: *"SUMO starts only when the node holds the settings AND the terrain's net"* — a scenario with no traffic demand leaves traffic idle, by design |
| ⭐ lean | keep the rule (it keeps SUMO's cost off every scenario that does not ask for traffic). ⇒ **the scenario authors its traffic**: `lc-beacon` gains a `TrafficDemand` (a living city has traffic — and cars pulling aside is what a beacon is for). ⭐ Plus one cold diagnostic: a `Traffic`-mode intent on a net with no session logs ONCE *"no traffic session (no TrafficDemand): the drive goes on our own path"* — so the next scenario author is not left reading an 8 s hold |
| ⛔ rejected | a handover alone starting SUMO with zero cars — it changes AQ93's rule for every scenario that orders `InTraffic*` on a net, a design call for the user, not for this handoff |
| status | step 2 of the handoff (the engine fix) STOPPED here; steps 3–4 (the scenario on SUMO, a machine row, the other `lc-*`, smoke) go ahead on the lean |

## CE-13322 (`2026-12-29`) — the engine's stand: SP-4's 15 m fire margin and the monitor's reach leave no place on living-town

| | |
|---|---|
| premise | SP-3 / SP-4: `FindEngineStand` = a vehicle stand (outside the hazard, 15 m clear of every fire) + the monitor's stream landing inside the room |
| measured | a burning room's fire spots on living-town are r = 6.9 m, so the margin keeps the engine >= 21.9 m away; with the hazard test off the template answers two places, (93,150) and (112,150), 17-19 m from the fire at (106,166); with it on, none. The monitor (32 m/s, flat arc) passes through a ground-floor window only from about that close; from 45-75 m the arc hits the wall above it |
| built | the template AS SPECIFIED (margin 15 m); the scenario's engine rows are LEFT OUT (the skipped part); the flat golden proves the template answers where the margin allows |
| lean | the engine stand alone uses the pipeline's own fire keep-out (2 m, `FireZones.KeepOutM`) instead of 15 m: it is the one vehicle that goes to the fire. One property on one line (`new HazardTest { FireMarginMetres = 0f }` in `FindEngineStand`); the blast / secondary radius still applies |
| rejected | a longer monitor or a higher arc: weapon data, not a query default |
