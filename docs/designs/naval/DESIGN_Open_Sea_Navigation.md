<!--STATUS
state: LIVE
updated: 2026-12-25
build-state: BUILT (OS-0 … OS-3, with loading over the stern ramp; OS-4 waits on S-5)
current-answer: §1 the rules · §2 the diagrams (as built) · §3 claims · §5 scenarios · §7 the berth as built
stale-below: §2's class names DeepWaterGrid / SeaRoute are gone (built as TerrainWaterGrid / WaterRoute, CE-5092); §5's "on coast" is superseded by sparse-sea-mini (§7)
related-designs:
  - DESIGN_Gangway.md — OWNS the narrow ramp at a ship's side: men from a quay onto a deck, to a place, a seat or a gun aboard (DESIGN, 2026-12-25)
  - DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS the harbour under attack: nets, the gate, rings of defence (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS a dived hull on the same open-water grid, its depth along the route (DESIGN, 2026-12-24)
  - ../../blueprints/batches/HANDOFF_Zones_To_Ship_Astern_Berthing.md — the order for §7 OS-R5a (berthing stern-first)
  - ../../DESIGN_Terrain_World.md — §9 / §9a OWNS the world model: the sea is its OUTER GROUND, land its INSETS; the deep-water grid (OS-R2) is §9a's CoarseRouteGrid for a ship
  - DESIGN_Swimmers_On_The_Navmesh.md — OWNS the shore band (300 m of water in the infantry mesh) and R6 "the open sea is STEERED" for a SWIMMER (S-5); this design applies the same principle to SHIPS and proposes ONE shared open-water steering (the hull detour)
  - DESIGN_Water_And_Boats.md — OWNS the water network and the boats' navmesh layers (§9g: Naval 1.5 m, Ship 4 m); those stay for small craft and ships near shore; this design takes the hulls deeper than the Ship class off the navmesh
  - DESIGN_Shipboard_Aviation.md — OWNS the AIR half of a deck: how an aircraft lands on a moving deck, rides it (CE-3819) and takes off again, and the framed runway a carrier is
  - DESIGN_Vehicles_With_Decks.md — OWNS a vessel's layout, its ramp and boarding by the ramp; this design only brings an open-sea ship to a berth and holds it there
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 moving buildings (frames, `Aboard`, `CarrySystem`): a moored ship is a frame standing still
  - ../air-attack/DESIGN_Air_Operations.md — §5b `AirRoute.Compile`, the ONE route smoother (aircraft and boats already share it)
-->
# Open-sea navigation — ships that never use a navmesh, and the harbour they dock in

🔒 User `2026-12-23`: *"the carrier is an open sea ship which hardly ever comes close enough to the shore so i think we can use some simplified open sea navigation which
is not based on any navmesh and never goes to shallow waters near the shore; there could be many more open sea ships on large sea surfaces so navmesh makes no sense there
(too big)"* · *"think about the harbors for open-sea ships - still no navmesh navigation for open-sea ships (although there can be navmesh for smaller ships), coarse open-sea
navigation just to get to the harbor and back to the open sea (might be predefined open sea routes in scenario). reason: to show the open-sea ship docked in the harbor, allow
people and vehicles to board the ship"* · *"there are routes as waypoint paths for vehicles, this might be reusable - no tactical graphic, functional entity for aircraft and maybe also
vehicle navigaton"*.

## INVENTORY *(`2026-12-23`)*

| query | found |
|---|---|
| `search_graph` Class `.*(GridAStar\|GridPath\|CoarseGrid\|FlightRoute\|RoutePlanner\|DepthGrid\|Bathymetry\|SeaRoute\|OpenSea\|OpenWater).*` | 1 — `RoutePlanner` (the GROUND's: navmesh + roads). ⛔ no sea route, no depth grid. ⚠ coverage not checkable from the CLI |
| `search_graph` Class `.*(Berth\|Moor\|Dock\|Harbo\|Quay\|Pier\|Anchor).*` | piers (`PierFeature`, `PierPlan`, `PierDefaults` — bridge piers, CE-5070); ⛔ no berth, no mooring |
| the boats' layers | `RecastNavmeshFactory.cs:228` bakes `Naval` (≥ 1.5 m) and `Ship` (≥ 4 m) over ALL water; `NavalClasses.LayerFor` (`NavalClasses.cs:27`) puts any hull over 1.5 m on `Ship` — the carrier (11 m draught, 43 m beam) included (CE-3820) |
| the route smoother | `AirRoute.Compile` — aircraft fly it, boats pass their layer through it (`AirRoute.cs:207`, CE-13130) |
| ⭐ the ROUTE ENTITY (user: *"reusable … functional entity for aircraft"*) | `RoutePlan` (`Hrot.Core/Components/Map/RoutePlan.cs`: `RouteWaypoint` — position, speed, `Kind` Pass / Ground, `Hold` None / Seconds / Unload / Pickup / Rope / Drop / Clearance, `HoldSeconds`) → compiled per node by `RouteTrajectorySyncSystem`; handed to ground navigation AND the air module by `HrotRouteSource` (CE-2171, Air Ops B1); the motion side reads it as `RouteSource` (`FDP/…/Navigation/RouteSource.cs`); `FollowRoute` / a convoy order's `Route` drive along one (`OrderDtos.cs:90-94`). ⛔ The tactical graphic `TacGraphic_Route` is a DRAWING, not this |
| the swimmers' open sea | backend's design R6 / S-5 (⏳ not built): a straight leg to the shore band's edge + a hull detour round every vessel's body box |

## 1. The rules

| # | rule | why |
|---|---|---|
| **OS-R1** | ⭐ an **OPEN-SEA SHIP** = a hull deeper than the `Ship` class (`NavalClasses.ShipDraughtM`, 4 m) — the carrier, capital ships. It NEVER plans on a navmesh. Small craft and ships ≤ 4 m keep the navmesh layers (rivers, harbours, beaching) | the user's rule; a navmesh over a large sea is too big, and an open-sea ship has no business in a river |
| **OS-R2** | ⭐ the **DEEP-WATER GRID**: one coarse raster per terrain, built at terrain load from the heights and the water levels — a cell (100 m, a design value to measure) keeps the shallowest depth found in it; a hull may enter a cell when depth ≥ its draught + an under-keel margin, the cells within half its beam too | it scales: 100 × 100 km = 10⁶ cells × 2 B; ⛔ a navmesh does not |
| **OS-R3** | ⭐ the **SEA ROUTE**: straight legs between the order's points; a leg that crosses a closed cell is replaced by a search (A*, 8-connected) on the same grid; the corners rounded to the hull's turning radius by `AirRoute.Compile` (the one smoother) | the shoals and islands are avoided; the shape is the one aircraft and boats already fly |
| **OS-R4** | ⭐ an **AUTHORED ROUTE** is the ROUTE ENTITY aircraft and vehicles already follow (`RoutePlan`, compiled by `RouteTrajectorySyncSystem`, read as `RouteSource`) — drawn with the same route tool — followed as drawn and CHECKED against the grid: a leg through shallow water is a scenario warning (the editor and the load), ⛔ never silently sailed aground | the user: "might be predefined open sea routes in scenario" · "this might be reusable" — one route entity for flyers, vehicles and ships |
| **OS-R5** | ⭐ a **BERTH is a route waypoint**: a new `RouteWaypointKind.Moor` (appended, = 2 — beside a flyer's `Ground`). Its HEADING is the leg INTO it (the previous waypoint is the APPROACH point on the berth's axis); its side alongside is the one facing the nearer quay. Arriving: the final leg at a slow speed (a design value), then **MOORED** — the ship holds that pose exactly. ⭐ Its hold is the flyers' `RouteHold`, unchanged: `Seconds`, `Unload` (until nobody is aboard), `Pickup` (until the unit is aboard) — released by the brain, as a helicopter's on its Ground waypoint | the ship must stand still and exactly placed for the ramp to meet the quay; ⛔ no new "berth" object — the route already says where and how long |
| **OS-R6** | ⭐ **MOORED ⇒ a standing frame**: nothing moves it (the motion step skips it, its speed is zero); its decks, interior and ramps are its frame's (Vehicles With Decks), so men and vehicles board by the ramp onto the quay exactly as they board a beached landing craft; the shore band's carving (Swimmers R5) cuts its hull from the quay's water as a stationary vessel. A ramp may open ONLY while moored | one mechanism for boarding; nothing new for decks |
| **OS-R7** | ⭐ **leaving = the route goes on**: when the hold is released the ramps close (waiting for everyone on them to be aboard or ashore), the ship backs out along the berth's axis to the approach point, then the route's next legs. A whole harbour call is ONE route: open sea → approach → `Moor` (hold `Pickup`) → approach → open sea. A new order (no route) at a berth does the same backing-out first | the reverse of OS-R5, with nothing new to author |
| **OS-R8** | ⭐ **SHIPS AMONG SHIPS**: in the step, a leg that crosses another vessel's body box turns via its nearer corner, padded, keeping that side until clear — **the SAME detour as the swimmers' R6**, written ONCE (owner: backend's S-5); the bow check stays as the last guard | one implementation per concept |
| **OS-R9** | ⏭ later, measured first: with OS-R1 in place the boats' navmesh layers need only the shore band (Swimmers' `BandM`) — a large sea terrain would stop baking the whole ocean | the scale argument, for the small craft too |

⛔ Rejected: a third navmesh layer for deep hulls (scales with the sea — the user's point) · a per-hull check on the `Ship` layer (it rejects a route, never finds one) ·
steering with no depth grid (it sails onto islands and shoals) · a navmesh inside the harbour for the open-sea ship (the final approach is a straight line on the berth's
axis; the quay is the berth's, not a planner's).

## 2. Diagrams *(as built `2026-12-25`)*

```mermaid
classDiagram
  class TerrainWaterGrid { <<existing, CE-5092>> the open-water cells }
  class WaterRoute { <<existing, CE-5092>> the deep hull's plan on open water }
  class NavalPlanner { <<existing>> Ensure · EnsureRoute NEW : a FollowRoute as drawn }
  class IRouteSource { <<existing>> TryGetRoute }
  class RoutePlan { <<existing, the route ENTITY>> Kind Pass · Ground · Moor NEW · Hold · HoldSeconds }
  class AirRoute { <<existing>> Compile · IsStop (Moor is a stop) · AirStop.LegM NEW }
  class AirPath { <<existing>> the compiled path }
  class NavalMotionSystem { <<existing>> RouteSource · AtBerth · Vessels }
  class OpenWaterSteer { <<existing, backend S-5>> Heading · Mover.Underway NEW }
  class VesselBoxes { <<existing>> one table per tick · boats and ships included }
  class NavalMotionModel { <<existing>> Follow · Berth NEW · BackOut NEW }
  class Moored { <<NEW component, unmanaged, recorded>> State · berth pose · LegM · Hold · IntentId · Stop · Last }
  class VehicleOpeningsSystem { <<existing>> asks Moored.MayOpenRamps }
  class AirHolds { <<existing, brain>> releases Unload / Pickup }
  NavalMotionSystem --> IRouteSource
  NavalMotionModel ..> OpenWaterSteer : a hull deeper than 4 m, every frame
  OpenWaterSteer ..> VesselBoxes
  IRouteSource ..> RoutePlan
  NavalPlanner ..> AirRoute : compiles
  NavalPlanner ..> AirPath : writes
  NavalPlanner ..> WaterRoute : an open-sea point move
  WaterRoute ..> TerrainWaterGrid
  NavalMotionSystem --> NavalMotionModel
  NavalMotionModel ..> Moored : adds at the berth
  NavalMotionSystem ..> Moored : holds, releases
  VehicleOpeningsSystem ..> Moored : ramps only while moored
  AirHolds ..> Moored : via NavigationStatus.Phase Loading / Unloading
```
*What it shows that prose hid: the berth adds one component and one value; the route entity, its compiler, its follower state, the holds' release and the openings arbiter are the flyers' and the vehicles', unchanged.*

```mermaid
sequenceDiagram
  participant B as brain (FollowRoute)
  participant M as NavalMotionSystem (Muscle)
  participant N as NavalMotionModel
  participant O as VehicleOpeningsSystem
  B->>M: NavigationIntent FollowRoute (RouteEntityId)
  M->>M: EnsureRoute - AirRoute.Compile, once per order / route version
  M->>N: Follow, braked to 1.5 m/s by the approach point
  N->>N: Berth - on the leg's axis, stop on the point
  N->>M: Moored (within 0.5 m and 2 degrees, else Blocked)
  Note over M,O: held exactly, speed 0 - the ramps may open
  B->>M: ReleaseHold (Unload, Pickup). Seconds is timed here, a new order also releases
  M->>M: Releasing - waits until every ramp is Closed
  M->>N: BackOut - astern on the axis, the leg's length
  M->>M: Moored removed, the follower goes on past the berth
```

```mermaid
graph TD
  PK[SimHostCoreLogicPack] -->|registers, with the routes| NMS[NavalMotionSystem - PostSimulation, every frame]
  REG[HrotSharedComponentRegistry] -->|registers| MO[Moored]
  CK[CarKinematicsSystem - PostSimulation, before the naval mover] -->|fills once per tick| VB[VesselBoxes]
  NMS --> VB
  NMS --> PL[NavalPlanner - once per order]
  NMS --> MO
  VOS[VehicleOpeningsSystem - Simulation, the boarding arbiter] --> MO
  BR[brain: FollowRoute executor + AirHolds] --> NI[NavigationIntent]
  NI --> NMS
```
*What it shows: nothing new is scheduled — the berth lives inside the naval mover's frame and the openings arbiter.*

## 3. Claim table *(the approach rests on)*

| claim | code | design |
|---|---|---|
| the boats' layers bake ALL water | ✅ `RecastNavmeshFactory.cs:228` | ✅ Water and Boats §3a, §9g |
| a hull over 1.5 m plans on `Ship` (carrier aground) | ✅ `NavalClasses.cs:27` | ✅ CE-3820 |
| the open sea is steered, for swimmers and ships, by ONE detour | ✅ `OpenWaterSteer.cs` (backend S-5, CE-3866); `NavalMotion.cs` `Follow` (CE-5088) | ✅ Swimmers R6, §8.2 · OS-R8 |
| boats share the route smoother | ✅ `AirRoute.cs:207` | ✅ Air Operations §5b |
| the route entity serves flyers and vehicles, with kinds and brain-released holds | ✅ `RoutePlan.cs`, `RouteSource.cs:9-21`, `HrotRouteSource` | ✅ Air Ops §5 B1/B7, CE-2171, CE-9012 |
| a frame standing still carries its riders | ✅ `CarrySystem` (CE-3610) | ✅ Buried Buildings §7 |
| 100 m cells are fine enough | ⚠ superseded — the open-water grid is CE-5092's (B1), sized there | — |
| a ramp can meet a quay at a berth | 🔴 **FALSE today, measured `2026-12-25`**: of the three hulls deeper than 4 m (`NedTkbCatalog`: CVN-65 11.0 m, FFG-7 4.7 m, Type 054A 5.2 m) NONE has a ramp opening; the carrier's deck is 19.54 m above the water against a 2 m quay; all three have only two crew seats (no passengers, no vehicle deck) | ⛔ no design gives an open-sea ship a ramp ⇒ CE-5112 |

## 4. Tasks *(terrain's block; the scenarios first)*

| id | task | success conditions |
|---|---|---|
| **CE-5084** OS-0 | the scenarios (§5), red for the right reason | they load; each fails only on its own rows |
| **CE-5085** OS-1 | `DeepWaterGrid` (OS-R2): built at terrain load; the cell size measured on `coast` | a cell over a 3 m shelf is closed to the carrier, open to a 2 m boat; built once per load; 0 B per frame |
| **CE-5086** OS-2 | `SeaRoute` (OS-R3, OS-R4) + the open-sea hull (OS-R1) + `NavalMotionSystem` follows it, no navmesh | a carrier ordered past an island goes round it, never over water shallower than 11 m + margin; an authored route through a shoal is a warning |
| **CE-5087** OS-3 | the berth (OS-R5…R7): `RouteWaypointKind.Moor` (appended; the wire and the route tool's kind picker), `Moored`, the holds reused, backing out | the ship stands at the Moor waypoint within 0.5 m / 2° on the leg's heading; the ramp opens only moored; a released `Pickup` backs it out to the approach point and on |
| **CE-5088** OS-4 | the ships-among-ships detour — ⭐ backend's S-5 detour, used by the naval motion (NOTE to backend) | two carriers on crossing routes never overlap |
| **CE-5089** OS-5 | ⏭ the shore-band-only boats' layers (OS-R9) — measured first | the bake time and memory on a large sea terrain |

## 5. Scenarios *(on `coast`; each with machine-checked rows — R realism strict, F outcome)*

| scenario | what | rows |
|---|---|---|
| `os-carrier-round-the-shoal` | the carrier ordered from the west to the east of the map past the cove's headland | F reaches the far point · R never over water shallower than its draught (a "near the shoal" row never true) · R no stop longer than 10 s |
| `os-carrier-docks` | a route entity ending in a `Moor` waypoint by the quay | F moored at the berth (pose within 0.5 m) · R never touches the quay (never closer than its half beam) · F the ramp opens only after it is moored |
| `os-carrier-loads` | moored; a jeep and a squad ordered aboard by the ramp | F the jeep and every man aboard (`aboard` cue) · R nobody in the water · R the ship never moves while moored |
| `os-carrier-sails` | the same route: `Moor` with hold `Pickup` (the squad) → back out → open sea | F the riders still aboard at the far point · R the ramp shut before it moves |
| `os-ships-cross` | two carriers on crossing routes | R never closer than their half beams · F both reach their points |

## 6. ⭐ MEASURED — can one world hold a large sea next to a small land? *(`2026-12-23`, CE-5090; a 4-core cloud VM, Debug)*

🔒 User `2026-12-23`: *"We will need an open sea terrain with some piece of land … with harbor to prove the coarse navigation … (it should not ignore islands, it should
avoid them) … and also whether we support both open see navigation in combination with land navigation (note the space partitioning … might be small size covering just
the land part while the rest of open-sea terrain)"*.

The measurement terrain: preset `opensea` (`Hrot.Terrain.Synth/OpenSeaSynth.cs`; `hrot-terrain-synth --preset opensea [--cell M]`) — 40 × 40 km, a 6 × 5 km coast with
hills at the north edge, a 15 m harbour basin with a quay and a 16 m dredged approach, an island (900 m) and a 3 m shoal squarely on the line south → harbour, a second
island off it. The input set at 20 m cells: 16 MB, written in under a second.

| measured | `coast` (2 × 2 km) | `opensea` (40 × 40 km) |
|---|---|---|
| the import (`hrot-terrain-import`, the navmesh prefill on) | ✅ 38 s, peak 974 MB — navmesh 37.1 s of it (9 066 tiles), 21.6 MB written | ⛔ **OUT OF MEMORY at 10.2 GB after 37 s** |
| why | — | ⭐ the importer RESAMPLES every height grid to **1 m posts over the whole bounds** (`HeightStage.cs`: `cols = MaxX − MinX + 1`, spacing `1.0`) ⇒ 40 001² posts = 1.6 × 10⁹ floats = 6.4 GB before anything else. The runtime grid (`TerrainHeightGrid`) takes a spacing; the importer hard-codes 1 m |
| the navmesh, by area (extrapolated, not run) | 9 066 tiles, 37 s | ⛔ ~400 × the area ⇒ ~3.6 M tiles, hours of bake — the boats' layers bake ALL water (`RecastNavmeshFactory.cs:228`) |
| the spatial grids (read, not run) | 5 m cells | collider 300 × 300 fitted to 40.5 km ⇒ ~135 m cells; perception 200 × 200 ⇒ ~200 m cells (`SpatialGridFit`) |

**Re-measured `2026-12-25` on the sparse importer** (`--preset opensea --sparse`, DESIGN_Sparse_Terrain_Build §20): it IMPORTS (764 s, peak 6 GB, 19.8 MB navmesh; 813 MB
without the navmesh) and does NOT load (the editor's load stall). The 1 m height posts are gone; what still scales with the whole map is the shore band's 4 m field
(CE-5118) and the held navmesh tiles (CE-5119). ⭐ CE-5118 fixed `2026-12-25`: the band is tiled; import 466 s, peak 3.7 GB; the load now passes that stage and fails later (heartbeat).

⇒ ⭐ *(`2026-12-23`)* **Today one world CANNOT hold this.** Three things scale with the WHOLE map, not with what is on it: the 1 m height posts, the navmesh tiles and the dense spatial
grids. ⭐ None of them is needed over open sea: the sea needs only coarse depths (the deep-water grid, OS-R2) and the sparse bodies on it.

⇒ the large-sea design (next) needs, each measured on this terrain: ① **heights at two resolutions** — fine posts over a LAND DETAIL AREA (the coast + the shore band),
coarse elsewhere (the importer's resample and the runtime grid's lookup); ② **the navmesh baked only over the detail area** (land + the 300 m shore band, Swimmers' `BandM`;
OS-R9); ③ **sparse spatial grids** (the `FrameEntityGrid` pattern) or a dense grid fitted to the detail area with a sparse outside part (a user decision — engine-wide).

## 7. The berth as built *(`2026-12-25`, CE-5084 / CE-5087, terrain)*

| as built | note |
|---|---|
| a `FollowRoute` on a boat is sailed AS DRAWN (`NavalPlanner.EnsureRoute`, turn radius from the hull's rate, 4…40 m) | OS-R4's warning: see the table below (CE-5115); the leg is still sailed, and goes aground (FailedBlocked) |
| the berth: braked to 1.5 m/s by the approach point, then steered on the leg's axis; `Moored` when within 0.5 m / 2°, else FailedBlocked | a last Moor reports Arrived and the ship stays moored until a new order |
| a release by a NEW order backs out first, then the new order's path is planned from the approach point | OS-R7 |
| ramps of a hull deeper than 4 m open only while `Moored` (`Moored.MayOpenRamps`); at release they are waited shut before the ship moves | a landing craft (1.45 m) is unaffected |
| a ship with a stern ramp berths STERN-FIRST | OS-R5a below (CE-5132) |
| ⚠ not built: "the side alongside faces the nearer quay" | the berth is placed by the author; the leg's heading is the only constraint |

**CE-5112 (`2026-12-25`):** Cinderella (159) now has a stern ramp and a garage that reach a 2 m quay (Vehicles_With_Decks §5m). ⛔ The `os-carrier-*`
scenarios are NOT re-pointed onto her: she must lie STERN-TO, and a Moor's heading is the leg into it, sailed FORWARD (`NavalMotion.Berth`) — the other way round
is land. Lacking: a berth leg sailed astern (the same steering with the axis reversed and the throttle negative; `BackOut` becomes going ahead).

**Terrain:** `sparse-sea-mini` — its harbour basin is 400 × 350 m, 15 m deep, with a 2 m quay. `coast`'s quay has 4.5 m at its foot: the carrier cannot float there.
The 342 m carrier cannot manoeuvre side-on in a 400 m basin, so the scenarios berth it BOW-TO the quay (Moor at (10000, 18070), approach (10000, 17750)).
Backing out to a turn needs an approach point in deep water: `os-carrier-backs-out` uses (10000, 17400); from 17750 the turn there grounds on the shelving shore.

| scenario (`scenarios/demos/naval/`) | state |
|---|---|
| `os-carrier-backs-out` *(added: the release and the back-out in the product)* | ✅ passes |
| `os-carrier-round-the-shoal` | ✅ passes |
| `os-carrier-docks` · `os-carrier-loads` · `os-carrier-sails` | ✅ re-pointed onto the Cinderella (OS-R5a) |
| `os-ships-cross` | ✅ passes (CE-5088) |

Rails: `NavalMotionTests.CE5087_*` (2), `VehicleOpeningsTests.CE5087_*`, each red-proved by a mutation.

### OS-R5a as built: a ship berths STERN-FIRST *(CE-5132, ship lane, `2026-12-25`; [HANDOFF](../../blueprints/batches/HANDOFF_Zones_To_Ship_Astern_Berthing.md))*

**INVENTORY** *(graph on `2d71e1b830`: `search_graph` name `.*(Moor|Berth|BackOut|Ramp).*`; grep `Moored|BackOut|BerthPose|LegM`)*: one mover (`NavalMotionModel.Berth` / `BackOut` / `Move`), one state (`Moored`, read by nobody but the mover and `MayOpenRamps`), one route check (`NavalRouteCheck`). Nothing else knows which end meets the quay.

```mermaid
classDiagram
  class NavalMotionModel { <<existing>> Berth, +Swing, BackOut, Move }
  class Moored { <<existing>> Yaw - the hull's heading, +Astern }
  class SternRamp { <<new, static>> Has(type) - a ramp facing aft and none facing forward }
  class NavalRouteCheck { <<existing>> TryFindShallow +astern +length }
  class VehicleOpeningsCatalog { <<existing>> Of(type) }
  NavalMotionModel --> SternRamp
  NavalRouteCheck --> SternRamp : its two callers ask
  SternRamp --> VehicleOpeningsCatalog
  NavalMotionModel --> Moored
```
*No second berthing step: the leg into the berth and the way out are the same two methods with a sign.*

```mermaid
sequenceDiagram
  participant R as the route
  participant M as Berth
  participant W as Moored
  R->>M: at the approach point, 1.5 m/s
  M->>M: stop, swing on the spot until the stern faces the quay
  M->>M: astern down the axis, steered by the stern
  M->>W: within 0.5 m and 2 degrees, moored (Astern)
  Note over W: the stern ramp may open
  W->>M: released, the ramp shut
  M->>R: AHEAD to the approach point, the route goes on
```

```mermaid
graph TD
  NMS["NavalMotionSystem - each tick, the hull's owner"] --> B["Berth / BackOut"]
  VOS["VehicleOpeningsSystem - each tick"] --> MO["Moored.MayOpenRamps"]
  B --> MO
  SP["ScenarioProblems · NavalPlanner"] --> RC["NavalRouteCheck"]
```
*Caption: no new system; every box already runs.*

| decision | why | rejected |
|---|---|---|
| **which end meets the quay is DERIVED from the type**: a ramp facing aft and none facing forward ⇒ stern-to | the ramp is the reason to berth; an author cannot get it wrong and no old route changes (no deep ship has a ramp today) | a flag on the Moor waypoint: new wire and tool data that repeats what the type says |
| **she swings ON THE SPOT at the approach point**, 0.75°/s (180° in 4 min) | a ship that size turns in harbour with bow thrusters and split screws. A turn under way at 1.5 m/s is a 150 m wide half circle that ends beside the axis | turning under way |
| the swing needs water for the whole hull: bow and stern are tested at each step, and the route check judges the circle | realism: she never swings her bow over the quay | — |
| leaving, she goes AHEAD to the approach point | the same step as backing out, with the sign | — |

**Boarding her** (the Cinderella's ramp, garage and seats: [Vehicles_With_Decks §5m](DESIGN_Vehicles_With_Decks.md), zones):

| as built | why (measured) |
|---|---|
| a man boards a hull deeper than 4 m **over its ramp**, then takes a seat (`DeckNodes.OverTheRamp`, the deck walk of CE-3738); its foot over water ⇒ refused, he holds | the small craft's boarding point, abeam of the middle, lay in the sea 95 m off the quay: a marine swam for it |
| the ramp's own length counts into the reach of whoever asks it down | the lip is 9 m off the hull; four marines at its foot asked in vain |
| the 45° ground rule is not asked on a craft's ramp or deck | the lip lies 3 cm over the quay: the rule read the quay's face ahead, and every marine stopped 0.4 m before the edge |
| a releasing ship waits for the ramp by its PROGRESS | a shut ramp stays in the state `Closing`; asked for `Closed`, she never left |

**Scenarios, all on `harbour-yard`** (500 × 1100 m, a 15 m basin, `scripts/gen-naval-yards.py`; generator `scripts/gen-fighting-aboard-scenarios.py`): `os-cinderella-berths-astern` 7 / 7 (swung about by 316 s, moored at 466 s, out again) ·
`os-carrier-docks` 7 / 7 · `os-carrier-loads` 12 / 12 (four marines and the jeep, all ordered at 65 s: the men first, the jeep after them) · `os-carrier-sails` 10 / 10. ⛔ The last three were on `sparse-sea-mini` with the carrier, which cannot load from a quay; they start stern-to, 40 m off.

Men and vehicle ordered together: the vehicle waits for the men ([Vehicles_With_Decks §5n](DESIGN_Vehicles_With_Decks.md)). ⚠ Open: a man still goes from the deck to his seat in one step (~7 m).

Rails: `NavalMotionTests.CE5132_*`, `EmbarkNodesTests.CE5132_*`, `FrameReaderTests.CE5112_*` (the harbour cases), `VehicleOpeningsTests.CE5123_ARamp_*`; each red-proved.

### OS-R4 as built: the shallow-leg warning *(`2026-12-25`, CE-5115)*

```mermaid
graph TD
  NRC[NavalRouteCheck.TryFindShallow - one check, a hull against the drawn legs]
  SP[ScenarioProblems kind ShallowRoute] --> NRC
  PW[ProblemsWindow - on its timer, passes HrotRouteSource] --> SP
  NP[NavalPlanner.EnsureRoute - once per order and route version] -->|log Warn| NRC
  SP -->|route from| UI[UnitIntent - the scenario's order, not yet applied]
  SP -->|route from| NI[NavigationIntent - running]
```
*What it shows: the warning is on the two existing paths a problem already takes (the Problems list, the log) and both ask the same function.*

| judged | not judged |
|---|---|
| the straight centre line of each sailed leg, sampled every 10 m, depth < draught + 0.3 m (`NavalClasses.UnderKeelM`) | the beam along a straight leg |
| ⭐ `CE-5116`: each corner's turn at the hard-turn circle (`NavalMotionModel.HardTurnRadiusM`, shared with the mover), centre line ± half beam: a fillet, or an arc from the corner (a sharp turn, short legs, a hull backed out of a berth; both ways at a right-about) | the turn from the hull's own starting heading onto the first leg |
| after a Moor, the leg from the APPROACH point | a leg into or out of a `Ground` waypoint (a beaching) |

⭐ **The carrier grounding with a near-shore approach point (17750) IS caught since `CE-5116`** (the right-about after backing out; rail `CE5116_*`, red-proved). ⛔ SUPERSEDED: "not caught".

### OS-R8 as built: ships among ships *(`2026-12-25`, CE-5088)*

| as built | why |
|---|---|
| a hull deeper than 4 m, following a path, asks `OpenWaterSteer.Heading` toward the path point 6 hull lengths ahead; the side is `OpenWaterDetour.SideOfMotion` (moved there from the kinematics system) — no per-ship state | the swimmers' own pattern |
| pad = beam, corner set out half a length; the bow check stays last | design values |
| `Mover.Underway` (new): the pad is kept when a hull covers the aim point, and a hull is swept over the time to MEET (closing speed counted) | 📐 without it two ships ordered through each other closed to 13 m: each found itself inside the other's swept box and slowed to 3 m/s head-on |
| not while berthing, and not for small craft | the quay; a small craft's layer is narrow |
| `VesselBoxes.Fill` now includes boats and ships (CE-5117): `IsVehicle` is the ground's rule, so no vessel of the Naval domain was ever in the table | swimmers and amphibians now see them too |

Rail `NavalMotionTests.CE5088_*` (red-proved: vessels left out of the table). `os-ships-cross` 1 and 4 threads: state equal (`stepped-hash --verify`).
⚠ CE-5114 after backend's embark intercept (`os-carrier-loads`): one marine still ends up in the water and is swimming at the end; none boards.

