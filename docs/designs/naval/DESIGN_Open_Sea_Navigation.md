<!--STATUS
state: LIVE
updated: 2026-12-23
build-state: DESIGN (scenarios first: OS-0)
current-answer: §1 the rules · §2 the diagrams · §4 tasks · §5 scenarios
stale-below: nothing
related-designs:
  - DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS the harbour under attack: nets, the gate, rings of defence (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS a dived hull on the same open-water grid, its depth along the route (DESIGN, 2026-12-24)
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

## 2. Diagrams

```mermaid
classDiagram
  class DeepWaterGrid { <<NEW, terrain>> CellM · ShallowestDepth per cell · Open(cell, draught, halfBeam) · built at terrain load }
  class SeaRoute { <<NEW, terrain>> Plan(from, to, hull) straight legs · A* on the grid where a leg is closed · Check(route) for authored ones }
  class RoutePlan { <<existing, the route ENTITY>> RouteWaypoint: Kind Pass · Ground · Moor NEW · Hold Seconds · Unload · Pickup }
  class OpenSeaHull { <<NEW, TKB-derived>> draught > NavalClasses.ShipDraughtM }
  class Moored { <<NEW component, unmanaged, recorded>> the route and its Moor waypoint · holds the pose }
  class AirRoute { <<existing>> Compile — the one smoother }
  class NavalMotionSystem { <<existing>> follows the compiled path · bow check }
  class OpenWaterDetour { <<backend S-5, shared>> the hull-box detour }
  class FramedBuilding { <<existing>> decks · ramps · Aboard · CarrySystem }
  class NavalClasses { <<existing>> Naval 1.5 m · Ship 4 m }
  SeaRoute ..> DeepWaterGrid
  SeaRoute ..> AirRoute : smooths
  NavalMotionSystem ..> SeaRoute : an open-sea hull's path
  NavalMotionSystem ..> OpenWaterDetour
  OpenSeaHull ..> NavalClasses : deeper than Ship
  Moored ..> RoutePlan : its Moor waypoint
  SeaRoute ..> RoutePlan : checks an authored one
  Moored ..> FramedBuilding : a standing frame
```
*What it shows that prose hid: the only new planning code is the grid and the sea route; the route entity, its holds, the smoother, the follower, the decks and the boarding
exist, and the detour is backend's one implementation. The one new value on an existing type is `RouteWaypointKind.Moor`.*

```mermaid
sequenceDiagram
  participant B as brain (FollowRoute / a convoy order with a Route)
  participant R as SeaRoute
  participant M as NavalMotionSystem (Muscle)
  participant F as the ship's frame
  B->>R: the route entity's legs (checked), or from here to a point (planned)
  R-->>B: legs on open cells, corners rounded (AirRoute)
  B->>M: follow it
  M->>M: sail, detour round other hulls (shared detour)
  M->>M: the leg into the Moor waypoint: the berth's axis, slow
  M->>F: at the Moor waypoint: Moored, speed 0, held exactly
  F->>F: ramp opens onto the quay - men and vehicles board (Vehicles With Decks)
  B->>M: the hold released (Pickup: the unit is aboard) - as a helicopter's
  F->>F: ramp closes when nobody is on it
  M->>M: back out to the approach point, then the route's next legs
```

```mermaid
graph TD
  TL[terrain load - TerrainWorld] --> DG[DeepWaterGrid - built once per terrain]
  RP[route entity - RoutePlan, RouteTrajectorySyncSystem] --> BR[brain: FollowRoute / MoveTo for an open-sea hull]
  BR --> SR[SeaRoute.Plan or Check]
  SR --> DG
  SR --> AR[AirRoute.Compile]
  AR --> NM[NavalMotionSystem - Muscle, every frame]
  NM --> OD[OpenWaterDetour - backend S-5]
  NM --> MO[Moored - motion skipped]
  MO --> CS[CarrySystem - riders on the standing frame]
  NB[RecastNavmeshFactory - Naval and Ship layers] -. never used by an open-sea hull .-> NM
```
*What it shows: the navmesh layers are not on an open-sea ship's path at all (the dashed edge), and who calls each piece every frame — the Muscle's naval motion.*

## 3. Claim table *(the approach rests on)*

| claim | code | design |
|---|---|---|
| the boats' layers bake ALL water | ✅ `RecastNavmeshFactory.cs:228` | ✅ Water and Boats §3a, §9g |
| a hull over 1.5 m plans on `Ship` (carrier aground) | ✅ `NavalClasses.cs:27` | ✅ CE-3820 |
| the open sea is steered for swimmers | ⛔ not built (S-5) | ✅ Swimmers R6 |
| boats share the route smoother | ✅ `AirRoute.cs:207` | ✅ Air Operations §5b |
| the route entity serves flyers and vehicles, with kinds and brain-released holds | ✅ `RoutePlan.cs`, `RouteSource.cs:9-21`, `HrotRouteSource` | ✅ Air Ops §5 B1/B7, CE-2171, CE-9012 |
| a frame standing still carries its riders | ✅ `CarrySystem` (CE-3610) | ✅ Buried Buildings §7 |
| 100 m cells are fine enough | ⛔ **assumed** — a narrow strait may need finer; measured in OS-1 | — |
| a ramp can meet a quay at a berth | ⛔ **assumed** — Vehicles With Decks boards by the ramp from the GROUND; a quay's height vs the deck's is not measured | Vehicles With Decks §7 |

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

⇒ ⭐ **Today one world CANNOT hold this.** Three things scale with the WHOLE map, not with what is on it: the 1 m height posts, the navmesh tiles and the dense spatial
grids. ⭐ None of them is needed over open sea: the sea needs only coarse depths (the deep-water grid, OS-R2) and the sparse bodies on it.

⇒ the large-sea design (next) needs, each measured on this terrain: ① **heights at two resolutions** — fine posts over a LAND DETAIL AREA (the coast + the shore band),
coarse elsewhere (the importer's resample and the runtime grid's lookup); ② **the navmesh baked only over the detail area** (land + the 300 m shore band, Swimmers' `BandM`;
OS-R9); ③ **sparse spatial grids** (the `FrameEntityGrid` pattern) or a dense grid fitted to the detail area with a sparse outside part (a user decision — engine-wide).
