<!--STATUS
state: LIVE
updated: 2026-12-25 (§8.5 ⑫ CE-3875: an embark onto a vessel in the water that has no seat for him is refused, no swim) · 2026-12-23 (revision 3 — the second review resolved; user: "yes, write revision 3, accepted both your leans")
build-state: PER TASK (§5) — S-0 ✅ DONE (2026-12-23, verdict §4 ①: COPY-ON-WRITE at the mesh level; the tile cache rejected); S-1 ✅ BUILT (2026-12-24, CE-3824 — §1a); S-2 ✅ BUILT (2026-12-24, CE-3826 — §1a); S-3 ✅ BUILT (2026-12-24, CE-3829 — §1a, §4 ①); S-6 ✅ BUILT (2026-12-24, CE-3831 — §1a); S-5 (open sea) READY (§8, third review §9 resolved)
current-answer: §1 (REVISION 3) + §1a (S-1 / S-2 / S-3 / S-6 as built), §3, §5 — §6 / §7 the two reviews and how each finding is resolved
stale-below: § HISTORY at the end (revisions 1 and 2 — superseded by the reviews)
known-rot: R3 / §1a "vehicles never see it" (the vehicle layer has no water) — SUPERSEDED for the vehicle layer by DESIGN_Vehicles_In_Water.md VW-2 (2026-12-24, R-3132); the infantry rules are unchanged
known-conflict: DESIGN_Water_And_Boats.md §9d (CE-3736 "the splice") — this design REPLACES the splice for the near-shore band; until built, §9d is the as-built
related-designs:
  - ../motion-models/DESIGN_Motion_Domains.md — §5n: LAND vehicles that stand are walked round at the walker, not cut from the mesh (CE-16047)
  - DESIGN_Gangway.md — OWNS the narrow ramp at a ship's side: men from a quay onto a deck, to a place, a seat or a gun aboard (DESIGN, 2026-12-25)
  - DESIGN_Vehicles_In_Water.md — OWNS the VEHICLE layer's water (fords, brooks, amphibians — CE-3837, CE-3815): the band's BED on the vehicle mesh, `MaySwim` read as "may enter water", the `Water` mark and the entry rule reused for hulls
  - ../terrain/DESIGN_Sparse_Terrain_Build.md — terrain's sparse terrain: §11.1 `WaterRoute` plans S-5's open-sea leg, §11.2 the domain provider answers the boats' and swimmers' queries at sea; `WaterGrid.Open` is `OpenWaterSteer`'s open-water predicate
  - DESIGN_Open_Sea_Navigation.md — terrain's: open-sea SHIPS (deeper than the Ship class) off the navmesh, a deep-water grid, berths as route waypoints; its OS-R8 calls THIS design's open-water detour (§8.2 ④, owner backend) — one steering for swimmers and ships
  - ../motion-models/DESIGN_Motion_Domains.md — §5l applies THIS principle to amphibious vehicles (one mesh over ground + water, the water a priced area)
  - DESIGN_Water_And_Boats.md — OWNS the water (one network, CE-13127), the swim rule (Swim, CE-13095), the splice (§9d, CE-3736), boats' layers (§9g)
  - DESIGN_Vehicles_With_Decks.md — OWNS a vehicle's layout, its ramp, boarding by the ramp (CE-3738, CE-3801)
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 frames and their own navmeshes (pathsAboard)
-->
# Swimmers on the navmesh — the shore band in the infantry mesh, open sea by steering

🔒 **User, `2026-12-23`:** *"For swimmers, I would use the nav mesh, and I would carve the ships that are standing or moving slowly … for fast moving
boats, like speedboats, we will not carve anything at all"* · *"it doesn't work well for open sea … If the people go to the water in the open sea, this is
usually because they fell down from a ship or the ship sank. And then they basically behave like a small ship"* · *"yes, write the design"*.

## 1. The decision *(revision 3 — after TWO independent reviews, §6 / §7; 🔒 user `2026-12-23`: "yes, write revision 3, accepted both your leans about the swimmers and ship carving")*

| ⭐ the rule | resolves |
|---|---|
| **R1 — ONE infantry mesh holds the water of the shore band** (`BandM` 300 m from polygon edges that border LAND — never the map edge). Source = `WaterTileTriangles(world, 0)` (the water surface the boats' layers already use, `RecastNavmeshFactory.cs:225-232`) CLIPPED to the band, wherever the depth is > 0 (a bed above the level is ground, `TerrainWater.cs:106`), fed as a SECOND geometry to the INFANTRY bake only. Areas by depth, stamped by TRIANGLE CLIPPING (the minefield precedent, `NavDoorways.cs:187-235` — not convex volumes): `ShallowArea` ≤ 0.5 m · `WadeArea` 0.5–1.2 m · `SwimArea` > 1.2 m; a minefield under water is a COMPOSITE id (the `MinefieldWoodsArea` precedent, `NavDoorways.cs:165`). ⭐ Shared with amphibians (Motion_Domains §5l A-1) — the same source | B1, M6, M8, N12, N13 |
| **R1a — the prices are the gait's speeds**: walk 1.5 m/s ⇒ shallow ×1, wade 1.0 ⇒ ×1.5, swim 0.7 ⇒ ×2.1 (`HumanGait.cs:76`, `Swim.cs`) — derived, not a deterrent; whether a man MAY enter water is R3's job, not the price's | N11 |
| **R2 — a steep bank is a LINK, both ways**: where a band edge borders land more than the infantry step (0.4 m) above the water level, a `ShoreLink` pair is baked — climb OUT (the `OverSide` climb, CE-3735) and drop IN — every `ShoreLinkSpacingM` (5 m) along the steep edge, in `JumpAndClimbLinks` (`RecastNavmeshFactory.cs:61`), carrying their OWN flag `NavPolyFlags.Shore` (not `Climb`, which is closed to men without `ClimbModifier`, `ClimbLinks.cs:11`) | B2 |
| **R3 — water is CLOSED unless the move MAY SWIM**: a new intent bit **`NavigationIntent.MaySwim`** (beside `OrderedOffDeck`, the same padding / DDS append path), set by the brain ONLY when ① the order is an explicit SWIM / FORD order, ② the move is an embark onto a vessel in the water, ③ the goal is IN the water, or ④ the man is in the water now (set by the request builder from his position) — ⛔ never derived from the order's origin (a mission-plan platoon takes the bridge). The filter's water include is its OWN field, `WithWater()`, which also opens `NavPolyFlags.Shore`, and COMPOSES with `WithClimb` / `WithJump` / `WithLinks` (the link flags become a set, not one overwritten value, `NavDoorways.cs:556-569`). ⛔ EQS (`NavmeshReachableTest.cs:43`), placement (`PlacementSolverSystem.cs:135`), cover and `KeepAboard` (CE-3812) never open water | B3, M4, m2, N1, N6, N9 |
| **R4 — the path marks the water**: a waypoint where the path enters any water area carries `NavWaypoint.SurfaceType.Water` (exists, `NavigationComponents.cs:197-209`; ⛔ not a new `TraversalKind` — `OffMeshLinkDetectionSystem.cs:102-106` reads any non-Walk kind as a link); the walker's entry rule (CE-4695, `CarKinematicsSystem.cs:1627-1641`) passes a step whose leg is marked Water — shallow, wade or swim | B4 |
| **R5 — a slow vessel is CUT from the band's mesh on its OWN sim-time loop**: `HullCarveSystem` samples, at sim ticks k·`CarveRefreshS` (20 s), the pose of every vessel FROM ITS LAST PUBLISHED `NetworkTransform` SAMPLE WITH `SimStamp` ≤ k·20 s − `CarveDelayS` (2 s) — the owner reads its own published sample, so every node holds the same bytes (⛔ not `ReplicatedMotion.Project`, which depends on when each node heard the sample — §9 T4) — quantised, of every vessel in the band under `CarveSpeedMps` (1.0 m/s) — identical on every node — and cuts its hull's WALLS (a framed vessel: its template's shell pieces MINUS its openings — ramp, doors; an unframed one: its TKB body box), swept AFT and ABEAM only by its velocity × the refresh, ⛔ never ahead of the bow, and ⛔ never the hull a request is ordered to board (that request's filter ignores its own goal's cut — a per-request exclusion, not a re-bake). It REUSES the obstacle pipeline's COLLECTION code but ⛔ not its world bake (that bake is whole-world, every 2 s for a mover, wall-clock live — `StaticObstacleBake.cs:84, :106, :256-259`). HOW the mesh takes the cut — ⭐ S-0 measured (§4 ①): **copy-on-write at the MESH level** — a new `DtNavMesh` whose unchanged tiles REUSE the previous snapshot's tile data (each tile's polygon array copied, since `DtPoly.firstLink` is per-mesh state; vertices and detail shared) and whose touched tiles are re-baked; ⛔ not Detour's tile cache. A man whose step is refused at a hull for > 2 s re-plans (the stuck ⇒ re-plan rule) | M1, M2, M3, N2, N4 |
| **R6 — the open sea is STEERED**: the solver answers a start OUTSIDE the band (his snap within the search extents fails, with an inner margin of 10 m so he is never re-answered at the edge) with a two-point `OpenSea` path to the band's entry point (the band-edge point nearest his line to the goal); there the normal re-plan asks again. In the step, an `OpenSea` leg that crosses a vessel's body box (EVERY vessel — TKB size × pose, not only framed ones, `FramedBuildings.cs:304-313` holds frames only) turns via the box's nearer corner, padded by his radius, keeping that side until clear — ⛔ except the vessel he is ordered to board (the ladder / ramp is ON it); poses from the tick-start table | M7, N3, N7, N8 |
| **R7 — the CE-3736 splice is retired INSIDE the band only**; it stays for a VEHICLE starting on a deck over water (CE-3753) and outside the band until R6 is built | M5 |
| **R8 — a wide channel** (> 600 m): an unordered request finds no path (R3); one that MAY swim is answered by R6 | archipelago |

⭐ **Who may swim, in one line**: an order to swim or ford, a boarding in the water, a goal in the water, or a man already in it — nothing else, whoever gave the order.

### 1a. S-1 / S-2 / S-3 / S-6 as built *(CE-3824, CE-3826, CE-3829, CE-3831, `2026-12-24`)* — where the build went further than §1 said, or differently

| rule | as built | ⛔ §1 said (superseded where it differs) |
|---|---|---|
| R1 the source | `BandWater` (`Fdp.Toolkits.Navigation.Recast/BandWater.cs`): the band = exact distance (separable transform, 4 m cells) from every LAND cell inside the world's bounds — ⛔ the map's outside is no cell, so never a shore; the water quads fill EXACTLY the ground mesh's own cut cells (`TerrainWorldMesh.GroundCells`), at the body's still level; fed through `RecastNavmeshBaker.InfantryExtra` (appended to the infantry layer's triangles only — a tile it does not reach keeps its key; vehicles never see it) | *"`WaterTileTriangles(world, 0)` clipped to the band"* — the same surface and level rule, ⛔ not its 2 m grid (a different grid from the ground's left gaps at the bank) |
| R1 a bed above the level | ⭐ GROUND in shape where the body's bed IS carved somewhere (the dry rim at every carved bank, an islet): the ground's own quad at the bed's heights — ⛔ never a water surface under it — stamped `ShallowArea` (`BandWater.RimVolume`): CLOSED to a move that may not swim (every cell under a water polygon stays what it was for him), open to one that may — it is what joins the bank to the water (📐 without it every carved river had a one-cell gap). A body with NO carved bed (water drawn on flat ground — test worlds, uncarved imports) stays cut, as before. ⛔ First built as plain ground open to all — 📐 `nv-board-and-stand` red (the deck's standers pulled off a beached craft) | *"wherever the depth is > 0"* (silent on the rim) — 📄 DECISIONS_Backend CE-3824 ② |
| R1 the band's cost at load | ⭐ CE-3835: `BandWater.Volumes` prefilters the terrain solids per ROW and reports load progress per row — 📐 city-battle 6.5 s → 1.27 s (it had no progress report, so the editor was ejected on the 5 s heartbeat) | — |
| ⭐ R1 the band, `CE-5118` (`2026-12-25`, terrain, cross-lane) | `ShoreBand` (`Terrain/WaterCells.cs`) is a TILED narrow band (64² cells): a tile no water touches is all in, a tile wholly inside one water polygon holds no land, only mixed tiles test cells; the exact transform runs per tile over a 2-tile apron, only near land; one bit per cell. ⛔ SUPERSEDED: one dense distance field over the whole water box. `ShoreDistance` is gone (no reader): the band answers `Contains` only. 📄 DESIGN_Sparse_Terrain_Build §20 |
| R1 the areas | `NavDoorways.ShallowArea` 9 · `WadeArea` 10 · `SwimArea` 11, composites `MinefieldShallow/Wade/SwimArea` 12–14 (`MinefieldOver`); stamped as rectangles of the ground's own cells (row runs grown over repeating rows — the cells ARE the geometry), level ± 0.5 m; minefields clip against them | — |
| R3 who may swim | `NavigationIntent.MaySwim` (padding byte) + `PathfindingRequestEvent.MaySwim` (appended) + both DDS descriptors (appended). ① / ② ride `NavLayerSelection.WaterModifier` (bit 21) on the MOVE's mask (the `ClimbModifier` precedent): an explicit ford is MoveToLocation's new `ford` param (DTO padding), an embark onto a vessel in the water `Embarkation.BoardingWaterMask` (EmbarkNodes, DeckNodes); the brain folds it into `MaySwim` and strips it from the intent's mask (one source). ③ `MoveToExecutor.MaySwimOf`; ④ `PathRequests` (`Swim.InTheWater`, a person, not `Aboard`). The solver puts the bit back on its query mask; the provider's position queries (`IsWalkable`, `ProjectToNavmesh`, `ProjectNear`, sampling) open the water only for a mask carrying it | ⛔ no new SWIM behaviour — the order is a flag on the move (📄 DECISIONS_Backend CE-3824 ③) |
| R3 the filter | `DoorAwareQueryFilter.WithWater()`; `NavPolyFlags.Shore` (32, reserved for S-2) is a link family it opens; `WithJump` / `WithClimb` / `WithLinks` now ADD to the set; the provider's per-link filters grew a water slot (64) | — |
| R4 the mark | `TrajectoryWaypoint.Surface` (the leg's `SurfaceType`) through `RegisterTrajectoryWithKey(…, surfaces)` / `RegisterTrajectory(…, surfaces)`, the registry's copies and `DdsPathResult.Surfaces`; the solver marks a leg Water when either end or any 1 m sample of it is under water (`WaterLegs`); the walker's entry rule passes a step on a marked leg (`OnWaterLeg`) | ⚠ measured: Recast's contour simplification (1.3 m) lets a land polygon reach ~0.9 m over a river's rim, so a path round a river's end can graze ≈ 0.08 m of its edge — marked Water there, never wading or swimming water |
| a man ABOARD | ⭐ the band's water and rim lie a hand's breadth under a beached craft's deck, so: a request starting on a DECK over the water never plans with the water open (`OnDeckOverWater` — he leaves by the bank leg, as before the band), the walker's bent-step mesh guard skips a man `Aboard` (the world mesh is not his floor; CE-3607 traces his walls), `MoveAboardExecutor` clears `MaySwim` (a place on a vehicle is frame-local, never "in the water"), and `MaySwimOf` ③ does not count a goal on a craft's floor; the band ignores dynamic obstacle prisms (`TerrainObstacles.LabelPrefix`: S-3's carve is its own loop, never the obstacle bake) | 📐 all found by `nv-board-and-stand` |
| **S-2** R2 the links | `ShoreLinks` (`Fdp.Toolkits.Navigation.Recast/ShoreLinks.cs`): along every water polygon edge that borders LAND (water on one side only, inside the world), every 5 m, where the STEP at the edge (the land 0.1 m outside it) stands > `SteepStepM` 0.5 m (the 0.4 m step + a voxel: 📐 coast's 1 : 25 beach is 0.4 m at its edge and walked — a link landing 0.5 m up its slope led a boarder of `nv-board-and-stand` through the craft's wall) and the landing ≤ `MaxClimbM` 2.5 m above the level: a one-way pair OUT (water → land) and IN (land → water), each end one ground cell + 0.6 m off the edge, flag `NavPolyFlags.Shore`, user ids from 4 000 000, in `JumpAndClimbLinks` (infantry only, with the band) — so each is in its start tile's key. Crossed as `TraversalKind.OverSide` both ways (`LinkKindOf`; now a man's crossing, `IsMansCrossing`): up = the boat-side climb's hand-made rise (3 s), down = the slide in, falling faster at the end (1.5 s). ⚠ No safe-drop limit exists in the code: the drop in is capped only by the same 2.5 m | ⛔ a cliff higher than 2.5 m gets none (a ladder's job); ⛔ an islet INSIDE a polygon (the carved bed's rim) has no edge, so no link — 📐 coast's lagoon island: a scan for such edges cost +10 s per bake and still found no landing (its flank rises ~4 m within 5 m of the waterline) ⇒ dropped; coast 1 044 links (60 on the quay), the bake time unchanged within noise; CE-3827 (author it as a hole in the lagoon) |
| **S-2** a swimmer on the band | ⭐ a request whose start lies on the band's water mesh (within 2 m, the water open) is planned ON the mesh — the bank leg (CE-3736) stays for a start outside the band, a deck, a vehicle, ⛔ ~~and a move whose line comes near a vessel (`NearAFrame`)~~ — SUPERSEDED by S-3 (CE-3829): hulls are cut, so the exception is removed (📐 it was `nv-board-and-stand` R3: planned across the band's water under a beached craft, a boarder walked through its wall). ⭐ R7's retirement inside the band, brought forward for a START (S-6 keeps the END splice and its rails) — 📐 without it `nv-quay-climb`'s swimmer was spliced to the quay's foot and stopped at its wall | R7 (S-6) — 📄 DECISIONS_Backend CE-3826 |
| **S-3** R5 the loop | `HullCarveSystem` (`Hrot.Core/Services`, a serial `BeforeSync` global system registered by the entity-creation pack beside the obstacle bake — every host by construction; `EveryFrame`, its refresh paced by sim time): each tick it settles every vessel's (`MotionDomain.Naval`) last published `NetworkTransform` sample stamped ≤ k·20 − 2 s (`Settle`; velocity: the owner's `LastVelocity`, a receiver's `NetworkVelocity`), and at k·20 s cuts the slow ones (< 1 m/s) quantised to 0.25 m / 1° (`PiecesOf`, a pure function of the sample). ⭐ k = 0 is the FIRST ADVANCING frame, from the pose the world was loaded with (📐 `nv-swim-round-the-hull`: waiting for the first sample left every hull uncut for 20 s, and the swimmer was planned through the stern). A node with no published sample (the editor) takes the live pose at the delayed instant | ⭐ the owner's shadow holds its last sample AS SENT (`GeoSpatialEgressTranslator`: the wire's decoding of the pose + the stamp) — the same bytes as every receiver, loopback on or off (railed: `GeoSpatialEgressTranslatorTests.AQ107D_APoseOnTheDdsWire_RoundTripsEcsToWorldPosToEcs`) |
| **S-3** R5 the pieces | a framed vessel: every PRISM of its expanded template (`FramePieces.Local.Prisms` — gunwales, stern, bulkheads; the ramp is the pose's opening, never a piece), an unframed one its body box (`TerrainObstacles.PrismOf`, the obstacle pipeline's box → footprint); each posed, swept by its drift over 20 s AFT and ABEAM only (the forward part clamped to 0), convex (`HullCut`, `Fdp.Toolkits/Navigation/INavmeshCarver.cs`); in the carve each is GROWN by 1 m (`NavmeshCut.PadM` — a swimmer lies flat, and the walker rounds a corner inside the path: 📐 at the infantry radius 0.3 m every step at the stern's corner was refused by the frame's wall trace) and marked LAST as `NavDoorways.HullArea` 15; pieces of a hull with no corner on the band's water are dropped | *"its template's shell pieces MINUS its openings"* — the template has no piece in its openings, so nothing is subtracted |
| **S-3** R5 the mesh | `INavmeshCarver` (`RecastNavmeshFactory.Carve` → `NavmeshCut`): the touched tiles (every piece's box, old and new, + the baker's reach) re-baked through the ONE baker (`RecastNavmeshBaker.OnlyWhere`: no mesh assembled, the factory's own inputs for that world — `InfantryInputsFor`, one builder for the full bake and the carve), every untouched tile within one tile of a change `AddTile`d from `NavmeshCut.CopyOf` (fresh header, polygons, vertices and off-mesh connections; detail mesh + BV tree shared), and every tile farther away too (⛔ CE-3830: SHARING a far tile was tried and rejected — `ConnectIntLinks` resets each `firstLink` to −1 before rebuilding it, a torn read for the previous snapshot's queries) — into a NEW `DtNavMesh`; a NEW `DotRecastNavmeshProvider` sharing every other layer's state, its folded tile keys changed for the touched tiles only; published on the frame thread by `StepLanding` through `SwitchableNavmeshProvider.Publish` (one reference swap) — so the per-tile versions move for the touched tiles and a path crossing them is re-planned (CE-4391). A new base navmesh (a load, an obstacle bake) is carved again. ⛔ Not the factory's whole bake | *"swapped in as ONE new snapshot through the provider's existing snapshot swap"* — a new provider through the switchable's swap instead: the provider's own swap would move no tile version (📄 DECISIONS_Backend CE-3829 ②) |
| **S-3** R5 the goal hull | the provider maps hull polygons → hulls (`NavDoorways.HullPolys`, the `DoorPolys` shape); the filter closes `HullArea` to every query; a query that MAY SWIM whose goal lies ON a hull polygon (≤ 0.5 m) boards THAT hull on its per-thread working copy (`DoorAwareQueryFilter.BoardHull`): open, priced ×100 (`HullBoardCostFactor`) — the route still goes round and enters the hull only where the goal is; 0 B per query | *"that request's filter ignores its own goal's cut"* — not free: a boarder from the far side would cross the hull (📄 DECISIONS_Backend CE-3829 ①) |
| **S-3** an END on the band | ⭐ R7 brought forward for the END too (the start was S-2's): an end on the band's water mesh (within 2 m, the water open) is planned on the mesh — 📐 `nv-swim-round-the-hull` swam round the cut hull to the ramp and then 55 m on to the beach and back, his goal (the ramp's lip) spliced to the bank. The splice stays for a move that may not swim and outside the band; S-6 keeps the vehicle / deck cases and their rails | R7 (S-6) — 📄 DECISIONS_Backend CE-3829 ⑦ |
| **S-3** stuck ⇒ re-plan | no new code: the frustration watchdog re-plans a move under 0.2 m/s for 2 s (CE-11057, `NavigationExecutionSystem.RequestReplan`), and a moved cut re-plans every path crossing its tiles (CE-4391) | — |
| **S-6** R7 the splice inside the band | ⭐ RETIRED: `PathfindingSolverSystem` asks WHERE the band is (`InBand`: the band's water in the infantry mesh within 2 m, probed with the water open) — a man IN the band's water and a goal in it are planned on the mesh, never through the bank; a move that may not swim finds no way into it (a kept man, a mission plan). The bank leg (CE-3736) stays for anything standing on a DECK over the water (CE-3753's jeep in the well; a man whose move may leave the deck — S-1's T2 rule) and for water OUTSIDE the band until S-5. The S-2 start half and the S-3 end half (`onBand`, `endOnBand`) are folded into it — no dormant splice branch remains inside the band | *"kept for a VEHICLE starting on a deck"* — a MAN on a deck keeps it too (📄 DECISIONS_Backend CE-3831) |
| T2 | `PathfindingSolverSystem.StartsOverWater`: a person is IN the water at ≤ level + `Swim.DeckClearanceM` and on no frame's floor; ⭐ a man on a DECK over the water whose move may leave it (`KeepAboard` 0 — ordered, or not aboard) keeps the bank leg (the CE-3753 deck rule extended to men: a beached craft's ordered men still go ashore); a KEPT man on a deck: never — ⛔ CE-3812's rail *"ashore, kept aboard: reachable"* is superseded (it walked him off the deck through 18 m of deep water, the T2 defect) | — |

| the proven solution for this problem class | adopt / adapt / reject |
|---|---|
| ONE navmesh per agent size; terrain kinds as AREAS; a query filter that includes / excludes / prices them (Recast / Detour) | ⭐ ADOPT — R1, R3 (woods, trenches, minefields already work this way) |
| moving obstacles as Detour TILE-CACHE obstacles | ⛔ REJECT (S-0, §4 ①) — one cell size per cache (our infantry mesh mixes 0.15 / 0.3 m), it rebuilds tiles inside the mesh it holds (R-218 would need a full copy anyway), obstacles are solid boxes / cylinders only (no walls-minus-openings), and its layers come from a separate pipeline (our areas, links and doorways rebuilt there) |
| reactive avoidance (RVO) round large obstacles | ⛔ REJECT — point neighbours (`RVOAvoidance.cs:42`) |
| a permission derived from WHO ordered | ⛔ REJECT (review 2, N1) — permission comes from WHAT was ordered |

| the lean rests on | code | design |
|---|---|---|
| `OrderedOffDeck` is every Superior / Operator move | ✅ `MoveToExecutor.cs:89-92`, `NavigationComponents.cs:348-354` | ✅ Water_And_Boats §5: swim only when ordered TO SWIM |
| the water surface is already a bake source | ✅ `RecastNavmeshFactory.cs:225-232` | ✅ §9g |
| non-convex areas need triangle clipping | ✅ `NavDoorways.cs:187-235` (minefields) | ✅ CE-4624 |
| `SurfaceType.Water` exists on a waypoint | ✅ `NavigationComponents.cs:197-209` | ⛔ none |
| the obstacle bake is whole-world, wall-clock live | ✅ `StaticObstacleBake.cs:84, :106, :256-259`, `TerrainResidency.cs:719-734` | ✅ R-244 |
| copy-on-write is cheap enough for a 20 s refresh | ✅ S-0 (§4 ①): bake of the touched tiles 8–26 ms thread, assembly 4–5 ms; ⚠ today's path re-makes EVERY unchanged tile from cache bytes (1.1–1.3 s) — S-3 reuses the previous mesh's tile data instead | ✅ R-218 (copy-on-write, one immutable snapshot) |

## 1b. ⭐⭐ `CE-6614` (R-4438) — **THE GROUND IS NOW CUT AT THE WATER'S EDGE, so §1 R1's "no gap" no longer follows from the centre rule** *(drone, `2026-12-24`, as built at `848e94b2f9`)*

⛔ **§1 R1 / §4 ② rest on a sentence that has MOVED.** `BandWater`'s contract — *"it fills EXACTLY the ground cells the water cut out of the ground mesh, so bank and water meet with no gap"* — was true while water dropped **whole** ground cells by their centre. ⭐ **It no longer does**: `TerrainWorldMesh.AddGroundCell` now CLIPS a cell at the water polygon (CE-3599's clip, water as a volume of unbounded height), keeping a crossed cell's dry part.

| at a cell a shoreline crosses | the band (unchanged: whole cell, by its CENTRE — `BandWater.cs:172-173`) | the ground (after the cut) | |
|---|---|---|---|
| wet centre | fills the whole cell | keeps its dry part | ⚠ **OVERLAP** |
| dry centre | fills nothing | removes its wet part | 🔴 **GAP** — no ground and no band water |

📐 Measured on `test-town`'s pond (3365 m², its real 2 m cell): **127 crossed cells, ≈ 55 m² gap, ≈ 55 m² overlap**; at a 10 m cell, 278 / 216 m². ⭐ Every shipped height grid is **1.00 m**, so today's figures are at the small end — ⚠ but a gap is a HOLE in the infantry layer, at the bank.

⇒ ⛔ **Not fixed here — it is backend's file** (R-4436): 📄 [NOTE_Drone_To_Backend_Bank_Cut_Band_Mismatch.md](../../blueprints/batches/NOTE_Drone_To_Backend_Bank_Cut_Band_Mismatch.md) carries the measurement and drone's lean (the band takes a cell when ANY of it is wet, and its water triangles are clipped by the same CE-3599 clip, so the contract holds by construction). ⚠ Open and unmeasured: the depth classes are merged RECTANGLES of cells, which clipping the geometry does not fix.


## 2. INVENTORY *(`2026-12-23`)*

📐 `scripts/cbm.sh search_graph` (re-indexed `2026-12-23`): `PathfindingSolverSystem` 39 nodes · `DoorAwareQueryFilter` 11 · `HullClearance` 13 — ⛔ but `^Swim$` **0** and
`NavalMotionSystem` **0**: the graph does NOT index `Terrain/Swim.cs` / `Motion/NavalMotion.cs` (the same gap Water_And_Boats §9g's inventory records for the
water classes) ⇒ those rows are **grep only**; `check_index_coverage` is not available through the CLI, so no absence claim here is exhaustive.

| query | found |
|---|---|
| grep `Swim\|swim` (production, Fdp.Toolkits + Behaviors) | `Terrain/Swim.cs` (THE swim rule: `DeepM` 1.2, `SpeedMps` 0.7, `WadeDepthM` 0.5) · `Terrain/WaterSurface.cs` · `PathfindingSolverSystem.cs` (the splice, `:262-276`, `BankSearchM` 150) · `CarKinematicsSystem.cs` (applies the swim in the step) · `Embarkation.cs` (over the side) · `NavLayerSelection.cs` · `LinkTraversal.cs` (OverSide) · `FleeExecutor.cs`, `PathRequests.cs`, `NavigationComponents.cs` |
| grep `Water` in `RecastNavmeshFactory.cs` | the infantry layer is baked from the ground mesh with the water CUT (`TerrainWorldMesh`; Water_And_Boats §3a); `Naval` / `Ship` from `WaterTileTriangles(world, draught)` (`:225-232`) |
| the layers, `RecastNavmeshBaker.cs:60-112` | infantry r 0.3 h 1.8 · vehicle r 1.8 · naval r 2.5 · ship r 6.0 — a mesh is one mover size |
| area costs, `NavDoorways.cs:505-560` (`DoorAwareQueryFilter`) | ✅ per-area cost already: woods ×1.5 / ×4 / closed, trenches (+ the heuristic scale), minefields by side — ⭐ `SwimArea` is one more |
| dynamic change, `NavTileCache.cs:30-50` | a store of baked TILE BYTES + the touched-tile rebuild (craters, breaches) — ⛔ no Detour runtime obstacles anywhere |
| vessel avoidance, `NavalMotion.cs` | ⛔ none — a boat plans once on its layer (`:397`, `:511`) and follows |

| ➕ revision 2 (from the review) | `StaticObstacleBake.cs:322-342, :488-496` (the obstacle pipeline, parked vehicles as kit boxes) · `TerrainResidency.cs:683-716` (the bake, `StepLanding`) · `NavDoorways.cs:556-569` (`WithJump`, `WithClimb`, `WithLinks`) · `RecastNavmeshFactory.cs:61, :207, :211` (`JumpAndClimbLinks`; infantry + vehicles baked in one call) · `NavmeshReachableTest.cs:43` (EQS) · `PlacementSolverSystem.cs:135` · `CarKinematicsSystem.cs:1627-1641` (CE-4695) · `TerrainWorldMesh.cs:367-385, :460` (the water cut) · `TerrainWater.cs:40-45` (the level) · DotRecast 2026.1.3: `Detour`, `Detour.Crowd`, `Recast`, `Core` referenced; `Detour.TileCache` NOT |

## 3. Diagrams *(revision 3)*

```mermaid
classDiagram
    class NavigationIntent {
      existing - replicated
      OrderedOffDeck CE-3814
      MaySwim NEW
    }
    class MoveToExecutor {
      existing - the brain writes the intent
      MaySwimOf NEW
    }
    class WaterTileTriangles {
      existing - the water surface
    }
    class BandWater {
      NEW - the band clip, depth gt 0, infantry bake only
      Shallow Wade Swim areas by triangle clipping
    }
    class ShoreLinks {
      NEW - steep edges, out and in
      NavPolyFlags.Shore
    }
    class DoorAwareQueryFilter {
      existing
      WithWater NEW - own include field
      link flags a SET NEW
    }
    class PathfindingSolverSystem {
      existing
      water waypoints SurfaceType.Water
      OpenSea answer NEW
    }
    class CarKinematicsSystem {
      existing - walker step
      entry rule passes Water legs
      OpenSea hull detour NEW
      stuck then replan NEW
    }
    class HullCarveSystem {
      BUILT CE-3829 - own sim-time loop, quantised poses
      Settle - PiecesOf - TerrainObstacles.PrismOf
    }
    class INavmeshCarver {
      BUILT - the seam keeping DotRecast out of Hrot.Core
      Carve - Published
    }
    class RecastNavmeshFactory {
      existing - implements INavmeshCarver
      InfantryInputsFor - one builder for bake and carve
    }
    class NavmeshCut {
      BUILT - copy-on-write at the mesh level
      OnlyWhere re-bake - CopyOf the rest
    }
    class SwitchableNavmeshProvider {
      existing - Publish - per-tile versions
    }
    class DoorAwareQueryFilter_Hull {
      BUILT - HullArea 15 closed
      BoardHull - the goal hull x100
    }
    MoveToExecutor --> NavigationIntent : writes MaySwim
    BandWater --> WaterTileTriangles : reuses
    PathfindingSolverSystem --> DoorAwareQueryFilter : default or WithWater
    PathfindingSolverSystem ..> NavigationIntent : reads MaySwim
    HullCarveSystem --> INavmeshCarver : HullCut pieces, off the frame thread
    RecastNavmeshFactory ..|> INavmeshCarver
    RecastNavmeshFactory --> NavmeshCut
    HullCarveSystem --> SwitchableNavmeshProvider : Publish the carved provider, StepLanding
    NavmeshCut --> DoorAwareQueryFilter_Hull : hull polygons to hulls
    CarKinematicsSystem ..> PathfindingSolverSystem : follows its legs
```
*What the picture shows that prose hid: the permission is written ONCE, by the brain, on the replicated intent — every node that plans reads the same bit;
the bake reuses the boats' water source; the carve is its own loop beside the obstacle pipeline, never inside its world bake.*

```mermaid
sequenceDiagram
    participant B as Brain (MoveToExecutor)
    participant P as PathfindingSolverSystem
    participant F as DoorAwareQueryFilter
    participant W as Walker step
    B->>P: mission-plan move across a river, MaySwim 0
    P->>F: default (water closed)
    F-->>P: the bridge
    B->>P: ford order, MaySwim 1
    P->>F: WithWater (Shore links open)
    F-->>P: bank, drop-in link, Wade, Swim, climb-out link, bank
    P-->>W: legs, Water marked
    W->>W: entry rule passes the Water leg
    B->>P: board the LCM in the water, MaySwim 1, goal = its ramp foot
    P->>F: WithWater, ignore the goal hull's cut
    F-->>P: round the hull to the ramp
```
*Three moves, one planner: WHAT was ordered opens the water; a boarding never meets its own hull's cut.*

```mermaid
graph TD
    LOAD[terrain load - RecastNavmeshFactory] -->|infantry: ground + BandWater + ShoreLinks| PROV[INavmeshProvider snapshot]
    HC[HullCarveSystem - BeforeSync, serial, every node via the entity-creation pack, k x 20 s SIM] -->|quantised vessel pieces| CUT[NavmeshCut via INavmeshCarver]
    CUT -->|a new provider, published through the switchable R-218| PROV
    OB[StaticObstacleBakeSystem - unchanged: sight / cover / drawing] -.->|collection code shared, not its bake| HC
    PS[PathfindingSolverSystem - per request, the path node] --> PROV
    MT[MoveToExecutor - Brain] -->|NavigationIntent.MaySwim, replicated| PS
    CK[CarKinematicsSystem - Muscle, every frame] -->|OpenSea detour: poses from the tick-start table| CK
    classDef dead fill:#fdd,stroke:#c00
    SPL[CE-3736 splice]:::dead -.->|vehicles on decks + outside the band only| PS
```
*Who runs what, where: the brain writes the permission; the carve is a serial pre-pass on its own sim clock, identical on every node; the obstacle bake keeps
serving sight and cover untouched; the walker's detour reads only tick-start data.*

## 4. Measurements and the design values *(`2026-12-23`; `coast` 2 × 2 km, 24 m tiles, 4-core cloud VM, Debug build; a scratch test, not committed)*

### ① S-0 — how the mesh takes a cut: **COPY-ON-WRITE AT THE MESH LEVEL** *(✅ measured `2026-12-23`, `coast` 2 × 2 km, 4 521 infantry tiles, 4-core cloud VM, Debug; a scratch test, not committed)*

**The tile cache — ⛔ rejected, from its own API** (`DotRecast.Detour.TileCache` 2026.1.3, inspected by reflection; not baked through, because it cannot hold this mesh):

| measured | ⇒ |
|---|---|
| `DtTileCacheParams` holds ONE `cs` / `ch` | our infantry mesh mixes 0.15 m (fine) and 0.3 m tiles — one cache cannot hold it |
| `new DtTileCache(params, storage, DtNavMesh, …)`; `Update()` / `BuildNavMeshTile` rebuild tiles inside THAT mesh; nothing returns a new mesh | it changes the mesh in place: meeting R-218 needs a full copy of the mesh anyway |
| obstacles: `DtObstacleCylinder`, `DtObstacleBox`, `DtObstacleOrientedBox` (yaw only) | a solid box — R5's walls MINUS openings (an open ramp) cannot be said |
| layers from `DtTileCacheLayerBuilder.Build(IRcInputGeomProvider, RcConfig, …)` | a second bake pipeline: our clipped areas (woods, trenches, minefields, water), jump / climb links and doorways would be re-done there |

**Copy-on-write — ✅ the existing O-7 A path** (`RecastNavmeshFactory.BuildWithKeys` with the previous keys + a dirty rectangle), a hull added with `TerrainObstacles.With`, moved 2 m per refresh:

| hull | tiles re-baked | bake thread time | assembly (`AddTile` × 4 521) | wall per refresh | allocated |
|---|---|---|---|---|---|
| 60 × 10 m | 3–4 | 8–26 ms | **4–5 ms** | 3.6–3.9 s | ~1 040 MB |
| 17 × 5 m | 1–2 | — | 4 ms | 3.7 s | ~1 040 MB |

| where the 3.7 s goes (measured by splitting it) | |
|---|---|
| the boats' two layers (`Naval`, `Ship`) — re-baked on EVERY bake with no dirty reuse, even when the factory's `Layers` is `Infantry` (`BakeMeshes`: the water loop has no `Layers` check) | ~2.4 s, ~1 GB ⇒ filed **CE-3823** |
| the infantry layer: the parallel pass re-makes every UNCHANGED tile from the cache's bytes (4 517 reused) | 1.1–1.3 s wall, 22 MB |
| the whole-world area steps (doorways, woods, craters, ditches, minefields, fine areas) | 0 ms (cached) |
| a fresh world instance vs the same one | no difference (3.7 s both) — not the per-world index |
| ✅ **CE-3823 fixed `2026-12-24`** — the boats' layers baked only when the factory asks (`Layers`; the default asks for all four, as every production host needs), and reused like the infantry's (`Previous` + `Dirty`) | 📐 measured on `coast` (Debug, 4-core VM, memory tile cache, a 60 × 10 m hull added per refresh, dirty = its box): **an infantry-only factory 0.62–0.89 s / ~50 MB** (⛔ was 3.7 s / ~1 GB); **infantry + boats 0.85–1.2 s / ~79 MB**, the water layers 2 750 / 2 758 (Naval) and 2 421 / 2 429 (Ship) tiles reused, 70 + 210 ms; all four 2.3–2.6 s / ~750 MB — ⚠ the rest was blamed on the VEHICLE layer's dirty rebuild (infantry + vehicle alone: 2.1 s / ~720 MB) ⇒ filed **CE-3828** — ✅ `2026-12-24`: not the vehicle layer — every EMPTY tile (the open sea; the band's tiles for the vehicle layer) had no key and was gathered again on every rebuild; now all four layers rebuild in 0.07–0.3 s / ~100 MB |

| also measured | |
|---|---|
| R-218 | the first snapshot still answers as before after the cut (the old spot walkable on it, cut on the new one) |
| two nodes | a second factory, fresh cache, a full bake of the same final world: **0 / 9 708 tile keys differ** (identical tiles). ⚠ The path comparison was vacuous (the probe pair was off the mesh on both) — the keys are the evidence |
| can two meshes SHARE a tile's data? | ⛔ not as is: `DtPoly.firstLink` is a writable field inside `DtMeshData.polys`, and `AddTile` writes it ⇒ each unchanged tile's POLYGON array is copied; `verts`, `neis`, the detail mesh and the BV tree are read-only and shared |

⚠ **Third review (§9, T1), decompiled `DotRecast.Detour` 2026.1.3:** `AddTile` ALSO writes `data.verts` — `BaseOffMeshLinks` snaps an off-mesh link's start vertex into the tile's own `verts`, and `ConnectExtOffMeshLinks(target, tile)` writes the end vertex into an UNTOUCHED neighbour's `verts`; and `DtPoly` is a class whose `verts` / `neis` are read-only arrays built in its constructor. ⇒ the reuse copies, per untouched tile: every `DtPoly` (a new object), the `verts` array, and the `offMeshCons`; it SHARES only the detail mesh (`detailMeshes`, `detailVerts`, `detailTris`) and the BV tree.

⇒ ⭐ **`NavmeshCut` = copy-on-write at the mesh level** (S-3): a new `DtNavMesh`; every untouched tile `AddTile`d from a COPY of the previous snapshot's `DtMeshData` (new `DtPoly` objects, copied `verts` and `offMeshCons`, shared detail mesh and BV tree); the touched tiles (the hull's box, old and new) re-baked; the boats' layers carried over untouched. Expected per refresh = the touched tiles' bake (measured 8–26 ms thread) + assembly (measured 4–5 ms) + the per-tile copies (⚠ NOT measured — S-3's first rail measures time AND allocation per refresh on `coast`; a copy of objects and float arrays, not a parse of bytes). `CarveRefreshS` = 20 s stands on that; ⛔ not on today's 3.7 s path.

✅ **S-3 BUILT `2026-12-24` (CE-3829) — measured** *(coast, Debug, 4-core cloud VM, a scratch test, not committed; a 60 × 10 m box hull in the band at (300, 640), moved 2 m per refresh, eight refreshes)*:

| per refresh | measured | the §4 ① target |
|---|---|---|
| wall time | **35–116 ms, median ~39 ms** (the one 116 ms: an 81 ms assembly — a GC during it; a first run, the pieces grown 0.3 m: 36–124 ms, median ~46) | < 100 ms ✅ (7 of 8, both runs) |
| allocation | **30–35 MB** (bounded: the copies of the untouched tiles — 5 631 of them — `DtPoly` objects, vertices, off-mesh connections) | bounded ✅ — ⚠ large: **CE-3830** |
| tiles re-baked / copied | 6–8 / 5 631–5 633 | — |
| of which: the touched tiles' bake · the assembly (copies + `AddTile`) | 22–35 ms · 10–18 ms (81 once) | 8–26 ms thread · 4–5 ms (+ the copies, not measured then) |
| in the editor, `nv-swim-round-the-hull` (the LCM's 6 shell pieces, a loaded machine) | 91–100 ms (2 re-baked, 5 637 copied) | — |
| after **CE-3830** (the carve bake files only the area volumes near its tiles; ⛔ tile SHARING tried and REJECTED: `AddTile`'s `ConnectIntLinks` writes every polygon's `firstLink = −1` and rebuilds it link by link, so a shared tile is torn for a query still reading the previous snapshot — a race against R-218 whatever the final values) | **34 MB** — Recast's bake of the 8 touched tiles ~20 MB, the assembly ~14 MB (the copies ~4.4 MB, DotRecast's per-tile link arrays in `AddTile` ~9.6 MB): bounded; the rest is DotRecast's (**CE-3834**); time unchanged (35–37 ms, one 171 ms GC outlier) | — |
| on a query thread | **0 B** per path, a boarding one included (`NavalLayerTests.CE3829_ACarvedMesh_PlansWithNoAllocation`) | 0 B ✅ |
| the old snapshot | byte-identical after two carves, and no writable object shared (`CE3829_TheOldSnapshot_IsUnchangedByACarve`) | R-218 ✅ |

### ② The shore band — **a design value: `BandM` = 300 m**
- **Why** (realism, user `2026-12-23`: the design says what we want, not what today's scenarios do): a soldier without his pack can swim a few hundred metres; farther out is the
  open-sea / man-overboard case (S-3); a channel up to 600 m wide is crossed in one search.
- **Cost on `coast`:** 0.664 km² of water; the band touches 1 308 tiles, **1 106 of them new** to the infantry layer (today 4 476 ⇒ +25 % tiles to bake and hold).
  ✅ **Measured as built (S-1, `2026-12-24`, Debug, 4-core VM, no tile cache):** infantry tiles 4 521 → **5 663** (+1 142); a cold infantry bake 12.3 s → **17.9 s**; 2 370 area
  volumes (built once per surfaces + height grid + solids, then cached). ⚠ A terrain's committed seed tiles miss for every band tile (their keys changed) — they bake at the first
  load until the terrain's navtiles are re-prefilled (CE-3825).

### ③ The planned ×3 swim price and the A* heuristic (`CircleSearch.RunAStar`, `DoorAwareQueryFilter`)
- The heuristic is `straight distance × 0.999 × HeuristicScale`; it never over-estimates while every metre costs **at least** `HeuristicScale`.
- **×3 keeps it admissible**, start in the water and goal on land or the reverse: land costs ≥ 1 and water 3. No scaling is needed. The trench rule does not transfer
  because it is not needed: a trench is priced 0.7, below 1, so only there is the heuristic scaled down.
- ⚠ The estimate is looser over water, so a long crossing expands more nodes against the cap of 20 000 (`MaxSearchIterations`). ✅ **Measured (S-1, `2026-12-24`): a 600 m
  channel (3 m deep, all band) is crossed in ONE search with 970 expansions** — 5 % of the cap (`NavalLayerTests.CE3824_The600mCrossing_IsOneSearch_UnderTheExpansionCap` writes the
  number out) ⇒ no scaling, no cap change. ⛔ *"Not measured"* superseded. The as-built prices are the gait's (×1 / ×1.5 / ×2.1, R1a), not ×3.

## 5. Tasks *(revision 3; per-task build state; ids allocated when built)*

| # | state | what | proof |
|---|---|---|---|
| **S-0** | ✅ DONE `2026-12-23` (CE-3822) — verdict §4 ① | SPIKE: reference `DotRecast.Detour.TileCache`; bake `coast`'s infantry layer through it (mixed fine 0.15 / coarse 0.3 m cells; seed / prefill tiles); add / move / remove a 60 m box; measure update time + allocation; does a published snapshot stay immutable behind a wrapper (R-218) and identical on two nodes? AND measure copy-on-write into a new `DtNavMesh` (the whole-mesh assembly). ⇒ choose `NavmeshCut` | a verdict in §4 with numbers; no production change |
| **S-1** | ✅ **BUILT `2026-12-24` (CE-3824)** — as built in §1a; rails in `NavalLayerTests`, `PathfindingSolverSystemTests`, `EngineBackedPathRegistryTests`, `CarKinematicsSystemTests`, NED `NavigationIntentWireTests` + `PathfindingTranslatorsTests`; scenarios `nv-unordered-no-swim`, `nv-archipelago` | R1 + R1a + R3 + **R4 together** (shipping water without the entry pass regresses ordered moves — review 2, N5): `BandWater`, the three areas by triangle clipping, `MaySwim` (brain + DDS append), `WithWater` as its own field, link flags as a set, the `Water` waypoint mark and the entry pass — ⭐ incl. the PLUMBING (§9 T5): `TrajectoryWaypoint` carries only `Traversal` and the registry hard-codes `SurfaceType.Generic` (`EngineBackedPathRegistry.cs:142, :204`) ⇒ a `Surface` byte through `RegisterTrajectoryWithKey` → `TrajectoryWaypoint` → the walker; and a PERSON counts as in the water only when `start.Z ≤ level + DeckClearanceM` and he is not `Aboard` (§9 T2) | rails: a mission-plan move takes the bridge, a ford order swims; EQS / placement / cover never in water; the vehicle layer has no water; a goal in water opens it (an SOP embark to a boat in the band still works); a bed above the level is ground; the 600 m crossing's expansions vs the 20 000 cap |
| **S-2** | ✅ **BUILT `2026-12-24` (CE-3826)** — §1a; rails `NavalLayerTests.CE3826_*`, `PathfindingSolverSystemTests.CE3826_*`, `CarKinematicsSystemTests.CE3826_*`; scenario `nv-quay-climb`; coast 1 044 links (60 on the quay) | R2: `ShoreLinks` both ways, `NavPolyFlags.Shore` | rails: a swimmer reaches a 1.5 m quay by the climb-out; an ordered man drops in off it; a SOP man uses neither; link count on `coast` reported |
| **S-3** | ✅ **BUILT `2026-12-24` (CE-3829)** — as built in §1a, measured in §4 ①; rails `NavalLayerTests.CE3829_*`, `HullCarveSystemTests`, `PathfindingSolverSystemTests.CE3829_*`; scenario `nv-swim-round-the-hull` | R5: `HullCarveSystem` + `NavmeshCut` = copy-on-write at the mesh level (§4 ①: reuse the previous snapshot's tile data with copied polygon arrays; boats' layers carried over); its first rail measures one refresh on `coast` (target: under 100 ms, 0 B on query threads); walls minus openings, swept aft / abeam, the goal hull ignored per request; stuck ⇒ re-plan | rails: round a carved LCM to its ramp; the carve follows a slow ship; `stepped-hash.py --threads 1,4,8` equal; sight / cover unchanged |
| **S-5** | ✅ READY — §8, after the third review (§9) | R6 → §8: `OpenSea`, the inner margin, the hull detour with hysteresis, the goal-vessel exception | rails: a man overboard 30 m off a ship's beam re-boards by its ladder; a man 1 km out reaches the shore without oscillating at the band |
| **S-6** | ✅ **BUILT `2026-12-24` (CE-3831)** — §1a; rails `PathfindingSolverSystemTests.CE3831_*` + `CE3736_*` (outside the band, the jeep on a deck) | R7: the splice retired inside the band, the vehicle branch kept | rails: CE-3753's jeep in the well drives off; `KeepAboard` still refuses a path into the water |

**Scenarios — each with `expect` rows before it is built (R-4277), realism strict (R-3130):**

| scenario | F (outcome) | R (realism — strict) |
|---|---|---|
| `nv-swim-round-the-hull` (CE-3800) | aboard by the ramp | never on land on the way; never through the hull |
| `nv-archipelago` | a FORD order crosses two channels via the middle island | a mission-plan move never enters the water (takes the bridge) |
| `nv-man-overboard` | from open sea to the shore / back aboard by the ladder | never through a hull; no back-and-forth at the band (position never reverses > 5 m in 10 s) |
| `nv-quay-climb` | up a 1.5 m quay by the climb | never through the quay wall |
| `nv-unordered-no-swim` | a squad's mission-plan move reaches the far bank by the bridge | nobody in the water |
| ⭐ regressions kept | `nv-board-speedboat`, `nv-board-and-stand`, `nv-board-from-deep-water`, `nv-wade-ashore`, `nv-boat-sinks` | unchanged rows |


## 8. S-5 — the open sea, designed *(`2026-12-23`; user: "if something is not designed yet, we should do it now")*

⭐ **The principle (user, §0):** a man out in open sea *"basically behaves like a small ship"* — no navmesh out there, he is STEERED: a straight swim
toward where he is going, round any hull in the way.

### 8.1 Measured seams *(file:line read `2026-12-23`)*

| seam | measured | used for |
|---|---|---|
| the bank splice (CE-3736) | `PathfindingSolverSystem.cs:260-305`: a start / end in the water is moved to the nearest bank (`ProjectNear(…, BankSearchM)`) and a straight water leg prepended / appended, `Traversal` Walk | ⭐ S-5 is the SAME shape for a start / end OUTSIDE the band: the leg runs to the band's entry point instead of a bank |
| a moving goal | `EmbarkNodes.cs:71-75, :128-145`: re-issues the walk when the boarding point moved > `RewalkMetres` (2 m), `Walks++` each time, `MaxWalks` 3 | ⚠ a chase fails on a moving ship (T9) ⇒ §8.2 ⑦ intercept |
| the boarding point on a vessel | `Embarkation.BoardingPoint` → `DismountPoint` (ramp foot from `VehicleOpeningsCatalog.RampFootLocal`, `Embarkation.cs:413, :543`) | the goal of a re-boarding swim |
| a vessel's box, live | `VehicleCover.Collect` (`VehicleCover.cs:39`): a `TerrainPrism` (class) + footprint array + label string per box | §8.2 ⑧: share the dimensions rule (`BoxOf`), fill a struct buffer |
| the intent | `NavigationIntent` has `FinalDestination`, `OrderedOffDeck`; ⛔ no target entity | the goal-vessel exception keys on the destination (§8.2 ⑤) |
| the water mark | `NavWaypoint.Surface = SurfaceType.Water` (`NavWaypoint.cs:13`); ⛔ not a new `TraversalKind` (`OffMeshLinkDetectionSystem.cs:102-106`) | R4 already |

### 8.2 The rules *(revised after the third review, §9)*

| # | rule |
|---|---|
| ① **in the water, outside the band** | a request's START is in the water only for a man whose `start.Z ≤ level + DeckClearanceM` and who is not `Aboard` (a man on a deck goes by his frame — T2); it is OUTSIDE the band when it does not project onto the infantry mesh within `BandSnapM` (2 m — ⛔ not `BankSearchM`'s 150 m, which snaps a man far out onto the band's edge, T6). The END likewise |
| ② **the entry point** | marched, not guessed (T7): along the line from him to the goal, `ProjectNear(p, BandSnapM)` every `MarchStepM` (10 m); the first hit ⇒ the ENTRY POINT = `InnerMarginM` (10 m) further along on the mesh — kept only if the band plan from it REACHES the goal; otherwise the march continues past that band (a headland, an island not joined to the goal). The leg itself is checked for land (`TerrainWater.Contains` every `MarchStepM`); land in it ⇒ the leg bends round by that land's band plan. ⛔ §1 R6's "the nearest band-edge point" is superseded by this |
| ③ **both ends outside, or a band that cannot reach the goal** | one marched leg start → goal; and ⭐ a man who MAY swim whose band plan fails (an island's band, a channel wider than the band) is answered with OpenSea legs between the two bands' exit and entry points (T6 — R8 made real) |
| ④ **marking** | every open-sea waypoint carries `Surface = Water` through the trajectory pool (the S-1 plumbing, T5); ⛔ no new traversal kind |
| ⑤ **the hull detour — ONE open-water steering, `OpenWaterSteer`** (shared with terrain's open-sea ships, their OS-R8 / CE-5088; ⛔ never a second copy) | `OpenWaterSteer.Heading(in Mover m, next, boxes, ref OpenWaterDetour d)` — `Mover` = position, velocity, its own half-length and half-width, `Pad` (swimmer 1 m; a ship: its own, scaled by speed), `TurnRadius` (swimmer 0; a ship from its kinematics), `LookAhead` (swimmer: the leg; a ship: its stopping distance), `Self` (its own entity, never avoided). ① overlapping padded boxes are MERGED into one cluster (T10); ② every box is SWEPT along its velocity over the time the mover needs to reach it (a crude velocity obstacle — T10, and the ship's crossing traffic); ③ the leg to the chosen corner is tested too, not only the leg to the waypoint; ④ the corner is offset by `TurnRadius`; ⑤ the side is chosen ONCE (the corner nearer the line) and kept in `OpenWaterDetour` (the caller's own entity) until the leg clears the cluster |
| ⑥ **the vessel he is boarding** | ⛔ NEVER skipped (T3 — skipping it let a man on the far side swim through the hull). The crossing test is CLIPPED AT THE GOAL: the detour ends as soon as the goal is on his side of the box (the boarding point lies outside the hull: `DismountPoint` 1.5 m abeam, a ramp foot beyond the hinge — `Embarkation.cs:524-543`, `VehicleOpeningsCatalog.cs:89-98`) |
| ⑦ **a moving goal — an INTERCEPT, not a chase** (T9) | the Embark node aims at the intercept point of the boarding point's velocity and his swim speed; `Walks` is reset while the gap is CLOSING; a vessel faster than he swims (0.7 m/s) is not chased — the embark FAILS at once with a reason ("the boat is faster than a swimmer"); `RewalkMetres` (2 m) applies to the intercept point |
| ⑧ **the boxes — one owner, a struct buffer** (T8) | `VesselBoxes`: ONE per-tick table of ORIENTED BOXES (struct: centre, half-extents, yaw, velocity, entity), built ONCE per tick in the Simulation phase's serial pre-pass from the tick-start view, read by the walker AND by `NavalMotionSystem`; the dimensions come from the `VehicleCover` rule shared as `BoxOf` (length, width, yaw), not its `TerrainPrism`s. A vessel without `VehicleParams` or a collider height uses its TKB body size. 0 B in a steady tick |
| ⑩ **one open-sea planner** *(terrain, `NOTE_Terrain_To_Backend_Sparse_Terrain_Seams.md` ①)* | ⭐ the open-sea leg is planned by terrain's `WaterRoute.Plan(start, bandEntry, Swimmer)` (their B1) — the band plan takes the rest. ⛔ No second open-sea planner: ② ③'s marched leg IS that call once B1 exists; S-5 is scheduled after B1 (if B1 is not built when S-5 comes up, S-5 is recorded as waiting on it, never built with a planner of its own) |
| ⑪ **open water for the detour** *(terrain ②)* | `OpenWaterSteer` tests a candidate corner and its leg against an `IsOpen(point, class)` predicate — terrain's `WaterGrid.Open` once B1 lands, `TerrainWater.Contains` + depth until then — so a ship rounding a moored group is never steered onto a shoal |
| ⑨ **no new limits** | no fatigue, current or waves (none exist for swimming today); a long swim is slow (0.7 m/s) |

### 8.3 Diagrams

```mermaid
classDiagram
    class PathfindingSolverSystem {
      existing
      bank splice CE-3736
      OpenSea legs NEW - outside the band
    }
    class OpenSea {
      NEW - static, no state
      EntryPoint(start, goal, band)
      Legs(start, goal)
    }
    class VehicleCover {
      existing - the vehicle box rule
      BoxOf NEW - shared dimensions
    }
    class VesselBoxes {
      NEW - one per tick, struct OBBs
      built in the Simulation pre-pass
    }
    class OpenWaterDetour {
      NEW - unmanaged, recorded, own entity
      Vessel : EntityRef
      Side : sbyte
    }
    class OpenWaterSteer {
      NEW - static, the ONE open-water detour
      Heading(in Mover, next, boxes, ref detour)
    }
    class NavalMotionSystem {
      terrain CE-5088 - open-sea ships
    }
    class CarKinematicsSystem {
      existing - walker step
      calls OpenWaterSteer on swum legs NEW
    }
    class EmbarkNodes {
      existing - re-walk on a moved point
    }
    PathfindingSolverSystem --> OpenSea
    VesselBoxes --> VehicleCover : the one rule
    CarKinematicsSystem --> OpenWaterSteer
    NavalMotionSystem --> OpenWaterSteer : terrain OS-R8
    OpenWaterSteer --> VesselBoxes : reads, tick-start
    OpenWaterSteer --> OpenWaterDetour : the caller's own
    EmbarkNodes ..> PathfindingSolverSystem : re-issues the move
```
*What the picture shows that prose hid: the open sea adds no planner of its own — a static helper beside the existing bank splice; the detour is ONE static
function that swimmers and terrain's open-sea ships both call, its only state a small component on the mover itself; the boxes come from the rule vehicle
cover already uses.*

```mermaid
sequenceDiagram
    participant E as Embark node (brain)
    participant P as PathfindingSolverSystem
    participant W as Walker step (the swimmer, own entity)
    participant V as VesselBoxes (tick-start)
    Note over E: man overboard 1 km off the coast, ship under way
    E->>P: move to the ship's ladder (boarding point), MaySwim 1
    P->>P: start and goal outside the band, one straight leg
    P-->>W: one Water leg
    loop every tick
      W->>V: does my line to the waypoint cross a box?
      V-->>W: a moored barge (crossed), the ship (clipped at the goal)
      W->>W: detour round the barge, side kept until clear
    end
    E->>E: the intercept point moved more than RewalkMetres
    E->>P: re-issue to the new intercept point
    P-->>W: a new leg to the intercept
    W-->>E: at the ladder - board (CE-3801 climb)
```
*What the picture shows: the moving ship is met at an intercept point (the re-walk aims there); the walker detours round every hull, and the test for
the ship he boards ends once its ladder is on his side.*

```mermaid
graph TD
    MT[MoveToExecutor / Embark node - Brain] -->|NavigationIntent: FinalDestination, MaySwim| PS[PathfindingSolverSystem - per request]
    PS -->|band plan + OpenSea legs| TP[TrajectoryPool]
    PRE[Simulation phase serial pre-pass - every tick] -->|builds once| VB[VesselBoxes - struct OBBs, one owner]
    CK[CarKinematicsSystem - Muscle, every tick, per entity] --> TP
    CK --> VB
    CK -->|OpenWaterSteer, own entity| SD[OpenWaterDetour]
    NM[NavalMotionSystem - terrain CE-5088, open-sea ships] -->|OpenWaterSteer, own entity| SD
    NM --> VB
```
*Who runs what each tick: the pre-pass fills the boxes once; each swimmer reads them and writes only his own detour state (the parallel rule).*

### 8.4 Proof

| | |
|---|---|
| rails | ① a start 1 km out gets a marched leg to an entry point 10 m inside a band that REACHES the goal, then the band plan; an island's band that does not reach it is passed. ② both outside ⇒ one leg, bent round land. ③ a man on a DECK over open sea is never sent overboard. ④ a leg crossing a moored group detours round the merged cluster and never flips side while blocked; the leg to the corner is clear. ⑤ a man on the far side of the ship he boards swims round it, never through. ⑥ a boat faster than 0.7 m/s fails the embark with a reason; a slower one is met at the intercept. ⑦ a 300 m ship passing a moored ship keeps its pad and turning offset. ⑤ 0 B per steady tick with 20 swimmers and 5 vessels. ⑥ `stepped-hash.py --threads 1,4,8` equal |
| scenario `nv-man-overboard` (§5) | F: back aboard by the ladder of a ship under way, and a second man from 1 km out reaches the shore · R: never through a hull · R: no back-and-forth at the band (his position never reverses more than 5 m within 10 s) |

### 8.5 As built *(CE-3866, `2026-12-25`)* — where the build went further than §8.2 said, or differently

| rule | as built | ⛔ §8.2 said (superseded where it differs) |
|---|---|---|
| ① ② ③ the legs | `PathfindingSolverSystem.SolveOpenSea` / `TrySolveBetweenBands`: only for a PERSON whose move MAY SWIM and is not on a deck; `MarchToBand` (10 m steps, 10 m inner margin, a band that does not reach the goal is passed); the water legs by `WaterRoute.Plan` on `TerrainWaterGrid` (draught 0), else straight; marked Water by `WaterLegs` | *"the leg bends round by that land's band plan"* — `WaterRoute` routes round land itself (⑩) |
| ⑤ the detour | `OpenWaterSteer.Heading<TWater>(in Mover, next, VesselBoxes, ref OpenWaterDetour, in TWater)` (`Navigation/OpenWaterSteer.cs`); a reached corner is 0.25 m, set out 0.5 m + turn radius | — |
| ⑤ the walker's state | ⭐ no component: the swimmer's side is read from his own velocity each step (already turned off the line ⇒ that side), so nothing new is recorded or replicated. A ship keeps its own `OpenWaterDetour` | *"kept in `OpenWaterDetour` (the caller's own entity)"* for the swimmer |
| ⑥ the boarded hull | a goal inside the padded box is tested against the hull grown by his own half-width (bare if the goal is inside that too) | *"CLIPPED AT THE GOAL"* |
| ⑥ a goal ABOARD | `Mover.Goal`: a vessel whose bare hull holds the move's goal is not steered round (rail `CE3866_AGoalAboard_*`) | — |
| ⑦ the intercept | `Embarkation.TryInterceptAim` / `TryIntercept`; `EmbarkNodes` fails at once on a faster vessel and does not count a walk that closes the gap | — |
| ⑧ the boxes | `VesselBoxes.Fill` from `CarKinematicsSystem`'s serial pre-pass (`CarKinematicsSystem.Vessels`): every vehicle whose centre lies over water; dimensions by `VehicleCover.DimensionsOf` | *"read by … `NavalMotionSystem`"* — ⏳ terrain OS-R8 wires the ship side ⚠ CORRECTED `2026-12-25` (CE-5117, terrain): the filter was `IsVehicle` (ground only), so no boat or ship was in the table; Naval-domain bodies are now included |
| ⑪ open water | a swimmer: `TerrainWater.Contains`; a ship passes its own `IOpenWater` | — |
| ⑫ **a vessel that cannot take him** *(CE-3875, fixing CE-5114, `2026-12-25`)* | ⭐ R3 ② opens the water for an embark onto a vessel in the water ONLY when the boarding can end aboard: `EmbarkNodes.Embark`, before the first walk, REFUSES (Failure + a warning, no walk) a vessel in the water (`BoardingWaterMask` ≠ 0) with no seat for his role (`Embarkation.FreeSeat` < 0) and no deck for him (`DeckNodes.Applies`, tested first) — he holds where he stands. 📌 `os-carrier-loads`: a marine on the quay swam to the abeam point of the crew-seats-only CVN-65, the executor refused (no seat), and he was left in the sea. On land nothing changes (walked to; the executor refuses there). Rail `EmbarkNodesTests.CE3875_*` | R3 ② *"an embark onto a vessel in the water"* — read as ANY such vessel. ⚠ Still open, with CE-5112: a vessel WITH a seat but a deck too high to climb from the water (no ramp / ladder / gangway) still opens the swim — the boarding opening of an open-sea ship is CE-5112's decision |

⭐ **CE-3871** — a man on the BED beside a craft is traced LOW too (`CarKinematicsSystem.LowProbeM` 0.4 m): the hull below its deck is under the knee line, and `nv-board-and-stand` had a boarder walk into the bow through it once the bed rose 2 cm.

Rails: `OpenWaterSteerTests` (6, red-proved: no cluster, hull skipped, `IsOpen` ignored, no sweep), `PathfindingSolverSystemTests.CE3866_*` (2, red-proved: no open-sea branch, no march, no between-bands). Scenario `nv-man-overboard`.

## 9. Third independent review `2026-12-23` (§8 S-5 + §4 ① the carve) — ✅ resolved in place

| # | finding (✅ confirmed in code / ⚠ plausible) | resolved by |
|---|---|---|
| T1 | ✅ `AddTile` writes `verts` too (`BaseOffMeshLinks`; `ConnectExtOffMeshLinks` into an UNTOUCHED neighbour); `DtPoly` is a class with read-only arrays | §4 ① — copy polys (new objects), `verts`, `offMeshCons`; share detail mesh + BV tree; S-3 measures the copy |
| T2 | ✅ a person's in-water test is 2-D only (`PathfindingSolverSystem.cs:272`) ⇒ a man on a deck over open sea would be walked overboard | §8.2 ① + S-1 (`start.Z ≤ level + DeckClearanceM`, not `Aboard`) |
| T3 | ✅ the goal-vessel skip never fires (boarding points lie OUTSIDE the padded box) and, when it does, lets a man swim through the hull | §8.2 ⑥ — never skip; clip the test at the goal |
| T4 | ✅ carve poses differ per node (`ReplicatedMotion.Project` depends on arrival time) | §1 R5 — the last PUBLISHED sample with `SimStamp` ≤ k·20 s − 2 s |
| T5 | ✅ `Surface = Water` has no plumbing (`TrajectoryWaypoint` has no surface; the registry hard-codes `Generic`) | S-1 row — a surface byte through the pool |
| T6 | ✅ `BankSearchM` 150 m snaps a man far out onto the band; R8's MaySwim island case returns Unreachable | §8.2 ① `BandSnapM` 2 m; ③ OpenSea legs between bands |
| T7 | ⚠ the entry point underspecified (no band-edge model; islands, inlets, land in the leg) | §8.2 ② — marched, connectivity-checked, land-checked |
| T8 | ✅ `VehicleCover` builds a class + array + string per box | §8.2 ⑧ — struct OBBs, shared `BoxOf`, one owner per tick |
| T9 | ✅ a chase fails on a moving ship (`RewalkMetres` 2 m, `MaxWalks` 3; 0.7 m/s) | §8.2 ⑦ — intercept; give up on a faster boat with a reason |
| T10 | ⚠ one corner + one vessel leads into a moored group; a box moving his way never clears | §8.2 ⑤ — merged clusters, swept boxes, the corner leg tested |
| T-ships | ✅ a ship's half-beam ignores its half-length; corners closer than its turn radius overshoot (`NavalMotion.cs:132`); `NavalMotionSystem` is serial PostSimulation (`:401-404`) | §8.2 ⑤ `Mover` parameters (half-length, pad by speed, turn radius, look-ahead); ⑧ one owner of the boxes |
| ✓ | no existing box-detour steering (`HullClearance` traces, does not steer) — `OpenWaterSteer` duplicates nothing; the walker step is a per-entity phase with tick-start reads, so `OpenWaterDetour` fits | — |

## 6. Independent review `2026-12-23` — ✅ resolved by revision 2 (user: "accept the leans, revise the design"): B1→R1 · B2→R2 · B3→R3 · B4→R4 · M1/M2/M3→R5 + S-0 · M4→R3 · M5→R7 · M6/M8→R1 · M7→R6 · M9→§5 scenarios · m1→S-1 rail · m2→R3 · m3→§1 claim table, §2, §3

A fresh reviewer (not shown the author's reasoning) checked every claim against the code. ✅ Verified true: the A* heuristic stays admissible at ×3
(`CircleSearch.cs:122`, `NavDoorways.cs:606`), the splice's place, the layer parameters, boats plan once. ⭐ The core idea holds. The lead re-checked B2 and B4
in the code (`TerrainWater.cs:40-45`, `RecastNavmeshBaker.cs:76`; `CarKinematicsSystem.cs:1627-1641`).

| # | finding | evidence | fix (⭐ = needs the user's decision) — ✅ RESOLVED in revision 2 by |
|---|---|---|---|
| **B1** | the SHALLOWS are a gap: the ground mesh cuts every water polygon whatever its depth; S-1 bakes only water deeper than 0.5 m ⇒ no mesh between land and the swim area on a gentle beach | `TerrainWorldMesh.cs:460, :367-385` | bake ALL water inside the band, in three priced bands: ≤ 0.5 m ×1, wading 0.5–1.2 m ×2, swimming ×3 |
| **B2** | the BANK STEP: a water level is its lowest bank − 0.15 m, the infantry climb is 0.4 m ⇒ the swim area joins land only where the bank is within ~0.55 m — rivers on a slope, quays: disconnected | `TerrainWater.cs:40-45`, `RecastNavmeshBaker.cs:76`; Water_And_Boats §5 (a steep bank gets a climb / ladder) | ⭐ shore CLIMB links through `JumpAndClimbLinks` (CE-13037) where the bank is steep, or landings only at low banks — lean: climb links (realism: a man hauls himself up a quay) |
| **B3** | swimming open to EVERY infantry query: a land-to-land path may swim a river when ×3 beats the detour; EQS cover candidates and placements in the water | `NavmeshReachableTest.cs:43`, `PlacementSolverSystem.cs:135`; Water_And_Boats §5 + CE-4695: no swimming unless ordered | ⭐ `SwimArea` CLOSED in the default filter, OPENED by a `WithSwim()` variant (the `WithLinks` / `WithClimb` pattern, `NavDoorways.cs`) for a man already in the water, an ordered move, `OrderedOffDeck` — lean: yes |
| **B4** | the walker REFUSES the first step into water unless the move ENDS in water ⇒ an island-hopping or river-crossing path stops at the first shore | `CarKinematicsSystem.cs:1627-1641` (CE-4695) | a path entering a swim area carries a Swim traversal waypoint; the entry rule passes such a leg. A task + rail |
| **M1** | `HullCarver` DUPLICATES the existing obstacle bake (`StaticObstacleBakeSystem` / `TerrainResidency.BakeObstacles`: parked vehicles as kit boxes, dirty-region rebake, deterministic landing) | `StaticObstacleBake.cs:322-342, :493`, `TerrainResidency.cs:683-716` | the carve becomes a NAVMESH-ONLY input to that pipeline (it also feeds sight / cover — a hull carve must not); sim-time clock, deterministic landing (stepped-hash 1/4/8) |
| **M2** | the tile SWAP breaks R-218 (one data object never in two meshes); copy-on-write needs a new `DtNavMesh`; ≈30 ms excludes it; Detour's own answer (`DtTileCache` box obstacles) never considered — a missing "proven solution" row | `DotRecastNavmeshProvider.cs:398-417` | ⭐ measure the copy-on-write AND evaluate `DtTileCache` obstacles before READY-TO-BUILD — lean: evaluate the tile cache first (the proven solution) |
| M3 | a moving hull's carve is up to 20 s stale; `CarveSpeedMps` has no value; the frame trace stops him without a replan ⇒ he wedges | `CarKinematicsSystem.cs:1676` | carve the box swept by velocity × `CarveRefreshS`; a value for `CarveSpeedMps`; a stuck ⇒ replan rule |
| M4 | an unordered man on a deck can still be planned into the water (the off-frame end goes to the world mesh, his start snaps to swim water) | `PathfindingSolverSystem.cs:258, :420-425` | `KeepAboard` uses the filter WITHOUT `SwimArea` (B3's switch) + a rail |
| M5 | retiring the splice breaks CE-3753 (a VEHICLE starting on a deck in the well) | `PathfindingSolverSystem.cs:266-273` | S-4 keeps the vehicle branch + a rail |
| M6 | nothing keeps water triangles out of the VEHICLE layer (baked from one source with infantry); new tile keys make the importer's seed tiles miss ⇒ the 1,106 tiles bake at load | `RecastNavmeshFactory.cs:211` | infantry-only water input; cost the load bake |
| M7 | the sea → band handoff has no owner: who computes the entry point, what triggers the replan at the band, the solver's answer for a start outside the band, `HullDetour` hysteresis, `HullDetour` reading poses prepared before the parallel phase | — | into the diagrams + tasks |
| M8 | "the shore" undefined: a sea clipped at the map edge would grow a band along the border | — | shore = polygon edges that border LAND only |
| M9 | missing scenarios: the archipelago, a man overboard reaching shore, a steep bank, "an unordered man does not swim"; S-4's "faster" is a timing row, not realism (R-3130) | — | add them as realism rows |
| m1–m3 | the 20,000-expansion cap may end a 600 m crossing in open water (unmeasured) · the gap rule names "a superior's order" with no field (only `OrderedOffDeck`) · no claim table, an INVENTORY that missed CE-4695 / the obstacle bake / EQS / placement / `WithLinks`, `CarKinematicsSystem` not in the class diagram, the module diagram without registrar / phase / nodes, a Debug-build estimate | | fold in the next revision |

## 7. Second independent review `2026-12-23` (revision 2) — ✅ resolved by REVISION 3 (user: "yes, write revision 3, accepted both your leans"): B1→R1 · B2→R2 · B3/m2/N1/N6→R3 (`MaySwim`) · B4→R4 · M1/M2/M3/N2/N4→R5 (own sim-time loop) · M6/N12/N13→R1 · M7/N3/N7/N8→R6 · M9→§5 scenarios with rows · N5→S-1 · N9→R3 · N10→§5 per-task state · N11→R1a · N14→linked · m3→§2 / §3

A fresh reviewer re-checked revision 2. The lead re-checked the decisive claim in the code: `OrderedOffDeck` is 1 for EVERY Superior / Operator-origin
behaviour (`MoveToExecutor.cs:89-92`) — every mission-plan move — and its own doc says only "may leave its deck" (`NavigationComponents.cs:348-354`).

| first-review finding | verdict on rev 2 | why |
|---|---|---|
| B1 shallows | PARTLY | depth areas cannot be stamped as convex volumes (`RecastNavmeshBaker.cs:464-468`; minefields needed triangle clipping, `NavDoorways.cs:187-235`); "one area per span" vs a beach minefield (`:158`) |
| B2 bank step | PARTLY | only the climb OUT is specified, not the way IN off a steep bank; link spacing / flag unstated; the `Climb` flag is closed to men without `ClimbModifier` (`ClimbLinks.cs:11`) |
| **B3 who may swim** | **NOT** | `OrderedOffDeck` ≠ "ordered to swim": mission-plan platoons would swim rivers (Water_And_Boats §5 :268 says ordered TO SWIM) |
| B4 entry step | PARTLY | a new `TraversalKind` collides with `OffMeshLinkDetectionSystem.cs:102-106`; `NavWaypoint.SurfaceType.Water` exists (`NavigationComponents.cs:209`); shallow entry needs the pass too |
| M1 / M2 / M3 | PARTLY | the obstacle pipeline collects static obstacles, makes ONE world for nav + sight + cover + drawing (`TerrainResidency.cs:719-734`); `DtTileCache` mutates in place (against R-218) ⇒ copy-on-write likely, and its whole-mesh assembly is not in §4①'s 30 ms; the stuck ⇒ re-plan rule was dropped |
| M4, M5, M8, m1 | RESOLVED (M4 inherits B3's wrong flag) | |
| M6, M7, M9, m3 | PARTLY | per-layer geometry uncosted, seed tiles miss for all touched tiles; band-edge oscillation; scenarios without `expect` rows, no beach-boarding regression; module diagram without registrars / phases |
| m2 | NOT | the same wrong flag |

| new | severity | finding | fix (⭐ = the user decides) |
|---|---|---|---|
| N1 | **blocker** | the swim permission rides the wrong signal (B3) | ⭐ a new intent bit **`MaySwim`**, set ONLY by an explicit swim / ford order, an embark onto a vessel in water, or a goal in the water — never derived from the order's origin; `nv-unordered-no-swim` also covers a MISSION-PLAN move (takes the bridge) |
| N2 | **blocker** | the SWEPT carve eats an LCM's bow-ramp approach (the swath runs ahead of the bow); a kit box carves the ramp's foot | carve the hull's WALLS (the frame's pieces) minus its openings, never the hull being boarded (the goal's frame), sweep aft and abeam only |
| N3 | **blocker** | the open-sea hull detour never lets a man reach the hull he is ordered to board (the ladder is ON it) | the goal's hull is excluded from the detour and the carve; a rail: re-boarding via the ladder |
| N4 | major | a moving hull changes the obstacle signature every frame ⇒ the pipeline re-bakes the WHOLE world every 2 s (`StaticObstacleBake.cs:106, :256-259`), on the wall clock in live mode (R-244); "derived from replicated poses" is not deterministic | ⭐ the navmesh carve gets its OWN sim-time loop (quantised poses at k·20 s), sharing the obstacle COLLECTION code — not the pipeline's world bake |
| N5 | major | S-1 alone regresses ordered moves (the walker refuses the entry until S-4) | S-4 merged into S-1 |
| N6 | major | an SOP-origin embark to a boat in the band becomes unreachable (today the splice serves any goal in water, `PathfindingSolverSystem.cs:275`) | a goal in water sets `MaySwim` (N1); CE-3801's `nv-board-speedboat` in the regression set |
| N7 | major | R6 oscillates at the band's eroded edge | "inside" = a snap within the search extents, plus an inner margin |
| N8 | major | R6's hull set undefined — `FramePoses` holds only framed vehicles (`FramedBuildings.cs:304-313`) | name the source: every vessel's body box (TKB size + pose), not only frames |
| N9 | major | `_linkFlags` is one value each `With*` overwrites (`NavDoorways.cs:556-569`) — a climber who may swim needs water + Climb + Ladder | water as its own include field; shore links their own flag, opened by `WithWater` |
| N10 | major | "READY" overstated: S-3 / S-5 hang on `NavmeshCut` | per-task state: S-0, S-2, S-4 ready after N1 / N5; S-3, S-5 DESIGN until S-0 reports (S-0 also covers mixed fine/coarse tiles and seed tiles) |
| N11–N14 | minor | the prices are not "the gait's speeds" (walk 1.5 / wade 1.0 / swim 0.7 ⇒ ×1 / ×1.5 / ×2.1) — say ×3 is a deliberate deterrent or derive it · `BandWaterSource` should BE `WaterTileTriangles(world, 0)` clipped to the band (shared with amphibians, Motion_Domains §5l) · a flat surface below a raised bed unmeasured · Buried_And_Moving does not link back | fold in revision 3 |

## ⛔ HISTORY — revisions 1 and 2 (superseded by the reviews; do not quote)

### rev 2 — §1 *(revision 2 — after the independent review, §6; 🔒 user `2026-12-23`: "accept the leans, revise the design")*

| ⭐ the rule | resolves |
|---|---|
| **R1 — ONE infantry mesh holds the water of the shore band** (`BandM` 300 m from any polygon edge that borders LAND — never the map's edge): ALL of it, from the waterline out, baked as a flat surface at the polygon's water level, in THREE priced areas by depth — `ShallowArea` ≤ 0.5 m ×1.2 · `WadeArea` 0.5–1.2 m ×2 · `SwimArea` > 1.2 m ×3 (the gait's speeds, `Swim.cs`). ⭐ Fed to the INFANTRY layer's bake ONLY (vehicles never see it) | B1, M6, M8 |
| **R2 — a steep bank is a CLIMB**: where a band edge borders land more than the infantry step (0.4 m) above the water level, a shore climb link is baked (`ShoreClimbLinks`, beside `JumpLinks` / `ClimbLinks` in `JumpAndClimbLinks`, `RecastNavmeshFactory.cs:61`) — a man hauls himself up a quay; the motion is the existing `OverSide` climb (CE-3735) | B2 |
| **R3 — water is CLOSED by default**: the three water areas cost nothing to a filter that does not open them — they are EXCLUDED. A `WithWater()` filter variant (the `WithJump` / `WithClimb` / `WithLinks` pattern, `NavDoorways.cs:556-569`) opens them, for a request that MAY swim: ① the man is in the water now, ② his move is ORDERED (`NavigationIntent.OrderedOffDeck`, CE-3814 — one flag: "a superior / operator ordered this move"; it already gates leaving a deck), ③ an ordered swim. ⛔ EQS (`NavmeshReachableTest.cs:43`), placement (`PlacementSolverSystem.cs:135`), cover and `KeepAboard` (CE-3812) use the default ⇒ never a point in the water, never a path off a deck into it | B3, M4, m2 |
| **R4 — the path says where it enters the water**: the solver emits a waypoint where a path crosses from land into a water area, carrying a `Wade` / `Swim` traversal; the walker's entry rule (CE-4695, `CarKinematicsSystem.cs:1627-1641`) passes a step whose leg carries one — a river crossing or an island hop walks on | B4 |
| **R5 — a slow vehicle is CUT from the band's mesh** by the ONE obstacle pipeline (`StaticObstacleBakeSystem` / `TerrainResidency.BakeObstacles`, `StaticObstacleBake.cs:488-496` — parked vehicles already bake as their kit's boxes) as a NAVMESH-ONLY input (never sight / cover): a vehicle with a hull in the band under `CarveSpeedMps` **1.0 m/s** is carved as its hull box SWEPT by its velocity over `CarveRefreshS` (20 s, SIM time); landed deterministically (`StepLanding`), the same on every node (each derives it from the replicated poses). ⭐ HOW the mesh takes the cut is S-0's spike: **Detour's tile cache with box obstacles first** (the proven solution, `DotRecast.Detour.TileCache`, not referenced today), else copy-on-write tile rebuild into a NEW `DtNavMesh` (R-218: one data object never in two meshes) | M1, M2, M3 |
| **R6 — the open sea is STEERED, with one owner**: the solver answers a start OUTSIDE the band with a two-point path to the band's ENTRY POINT (the band-edge point nearest his straight line to the goal), marked `OpenSea`; arriving there, the normal re-plan asks again — now inside the band, one search. In the step, an `OpenSea` leg that crosses a hull box turns via the box's nearer corner, padded by his radius, keeping that side until clear (hysteresis); poses read from the tick-start frame table (parallel-safe) | M7 |
| **R7 — the CE-3736 splice is retired INSIDE the band only**; it stays for a VEHICLE starting on a deck over water (CE-3753) and as the answer outside the band until R6 is built | M5 |
| **R8 — a wide channel** (> 2 × `BandM` = 600 m) leaves open sea between two bands: an unordered request finds no path (R3); an ordered one is answered by R6 | archipelago |

⭐ **From the open sea to land**: steer to the entry point (R6), then ONE search over the band's water and the land picks the landing (R1) — no two meshes are joined. ⭐ **An archipelago**: close islands' water is all band ⇒ one search swims to the middle island, walks across it, swims on — if the move may swim (R3). ⭐ **Boats**: nothing changes (their own layers).

| the proven solution for this problem class | adopt / adapt / reject |
|---|---|
| ONE navmesh per agent size, terrain kinds as priced AREAS with a query filter that includes / excludes them (Recast / Detour's own model) | ⭐ ADOPT — R1, R3: the code already does it for woods, trenches, minefields |
| moving obstacles as Detour TILE-CACHE box obstacles, rebuilding only the touched compressed layers | ⭐ EVALUATE FIRST (S-0) — not referenced today; must meet R-218 (snapshots) and determinism |
| reactive avoidance (RVO) round large obstacles | ⛔ REJECT — point neighbours (`RVOAvoidance.cs:42`): a long hull wedges a man |

| the lean rests on | code | design |
|---|---|---|
| priced, excludable areas in one mesh | ✅ `NavDoorways.cs:505-569` | ✅ CE-4369, CE-13016 |
| the ground mesh cuts every water polygon | ✅ `TerrainWorldMesh.cs:367-385, :460` (review) | ✅ Water_And_Boats §3a |
| the bank step: level = lowest bank − 0.15 m; climb 0.4 m | ✅ `TerrainWater.cs:40-45`, `RecastNavmeshBaker.cs:76` | ✅ Water_And_Boats §5 (steep bank ⇒ a climb) |
| the walker refuses a step into water unless the move ends there | ✅ `CarKinematicsSystem.cs:1627-1641` | ✅ CE-4695 |
| climb links are baked into the mesh | ✅ `RecastNavmeshFactory.cs:61, :207` | ✅ CE-13037 |
| parked vehicles already go through the obstacle bake | ✅ `StaticObstacleBake.cs:488-496` | ✅ CE-11119 |
| the tile cache meets R-218 and determinism | ⛔ not measured — S-0 | ⛔ none |

### rev 2 — §3 *(revision 2)*

```mermaid
classDiagram
    class RecastNavmeshFactory {
      existing
      Build(world)
    }
    class ShoreBand {
      NEW
      edges bordering LAND only
      BandM 300
    }
    class BandWaterSource {
      NEW - Infantry bake only
      Shallow Wade Swim areas
    }
    class ShoreClimbLinks {
      NEW - steep bank edges
    }
    class JumpAndClimbLinks {
      existing list
    }
    class DoorAwareQueryFilter {
      existing
      WithWater() NEW
    }
    class PathfindingSolverSystem {
      existing
      Wade Swim waypoints NEW
      OpenSea answer NEW
      splice kept outside band
    }
    class CarKinematicsSystem {
      existing - walker step
      entry rule passes Wade Swim legs
      OpenSea hull detour NEW
    }
    class StaticObstacleBakeSystem {
      existing - the ONE obstacle pipeline
      navmesh-only hull input NEW
    }
    class NavmeshCut {
      S-0 decides
      TileCache obstacles or copy-on-write
    }
    RecastNavmeshFactory --> BandWaterSource : infantry only
    BandWaterSource --> ShoreBand
    ShoreClimbLinks --> ShoreBand
    JumpAndClimbLinks --> ShoreClimbLinks : adds
    PathfindingSolverSystem --> DoorAwareQueryFilter : default or WithWater
    StaticObstacleBakeSystem --> NavmeshCut : slow hulls
    NavmeshCut --> RecastNavmeshFactory : touched tiles
    CarKinematicsSystem ..> PathfindingSolverSystem : follows its legs
```
*What the picture shows that prose hid: every new piece hangs off an EXISTING owner — the bake gains an infantry-only source and a climb-link kind, the
filter gains one variant, the obstacle pipeline gains a navmesh-only input; the only open box is `NavmeshCut`, and S-0 fills it.*

```mermaid
sequenceDiagram
    participant O as Order (brain)
    participant P as PathfindingSolverSystem
    participant F as DoorAwareQueryFilter
    participant W as Walker step (CarKinematicsSystem)
    O->>P: move, OrderedOffDeck = 1, start on land, goal across a river
    P->>F: WithWater (ordered)
    F-->>P: path: land, Wade, Swim, Wade, land (a Climb link at a quay)
    P-->>W: legs with Wade / Swim traversals
    W->>W: entry rule passes the Wade leg, Swim applies by depth
    O->>P: SOP move, OrderedOffDeck = 0, same goal
    P->>F: default filter (water excluded)
    F-->>P: the bridge, or unreachable
    O->>P: man overboard in open sea, goal on land
    P-->>W: OpenSea two-point path to the band entry point
    W->>W: steer, hull detour with hysteresis
    W->>P: arrived at the band, re-plan
    P->>F: WithWater (in the water)
    F-->>P: one path, the search picks the landing
```
*Three requests, one planner: the ORDER decides whether water is open; the open sea is a heading, then the same search.*

```mermaid
graph TD
    LOAD[terrain load] -->|bake + cached tiles| RF[RecastNavmeshFactory: Infantry + band water + shore climbs]
    OB[StaticObstacleBakeSystem - its own phase, debounced, StepLanding] -->|slow hulls, every 20 s SIM| CUT[NavmeshCut - S-0]
    CUT -->|new snapshot, R-218| PROV[the node's INavmeshProvider]
    PS[PathfindingSolverSystem - per request, on the node that solves paths] --> PROV
    CK[CarKinematicsSystem - every frame, Muscle] -->|OpenSea legs: poses from the tick-start frame table| CK
    classDef dead fill:#fdd,stroke:#c00
    SPL[CE-3736 splice]:::dead -.->|inside the band: never; kept for vehicles on decks + outside the band| PS
```
*Who runs it and where: the bake at load; the carve inside the obstacle pipeline that already lands deterministically on every node; the solver per request;
the hull detour inside the walker's step, reading only data prepared before the parallel phase.*

### rev 2 — §5 *(revision 2; ids allocated when built — S-0 FIRST)*

| # | what | proof |
|---|---|---|
| **S-0** | ⭐ SPIKE: reference `DotRecast.Detour.TileCache`; bake the `coast` infantry layer through it; add / move / remove a 60 m box obstacle; measure the update time, allocation, and whether a published snapshot stays immutable (R-218) and identical across two nodes. ⇒ choose `NavmeshCut`: tile cache, or copy-on-write into a new `DtNavMesh` (measure that too) | a written verdict in §4 with numbers; no production change |
| S-1 | `ShoreBand` + `BandWaterSource` (R1): band water into the INFANTRY bake only, three areas; `WithWater()` (R3) and who asks for it (in the water / `OrderedOffDeck`) | rails: an ordered path from the water to land picks the shorter TOTAL; a SOP land path never swims a river (the bridge); EQS and placement never pick water; the vehicle layer has no water; the 600 m crossing's expansions vs the 20 000 cap |
| S-2 | `ShoreClimbLinks` (R2) | rail: a swimmer reaches a 1.5 m quay by a climb; a low beach needs none |
| S-3 | `NavmeshCut` as S-0 chose (R5), fed by the obstacle pipeline, navmesh-only, swept box, sim-time refresh | rails: a path round a carved LCM; the carve moves with a slow ship; sight / cover unchanged; `stepped-hash.py --threads 1,4,8` equal |
| S-4 | the `Wade` / `Swim` waypoints + the entry rule (R4) | rail: an ordered man walks off the bank into a river without stopping |
| S-5 | `OpenSea` (R6): the entry point, the two-point answer, the re-plan, the hull detour with hysteresis | rail: a man overboard 30 m off a ship's beam reaches its stern by going round; a man 1 km out reaches the shore |
| S-6 | retire the splice inside the band (R7), keep the vehicle branch | rails: CE-3753's jeep in the well still drives off; `KeepAboard` still refuses a path into the water |

**Scenarios** (realism rows strict, R-3130): `nv-swim-round-the-hull` (CE-3800: to the ramp, never on land on the way, never through the hull) · `nv-archipelago`
(an ordered man crosses two channels over the middle island; a SOP move does not swim) · `nv-man-overboard` (open sea to the shore) · `nv-quay-climb`
(a steep bank by the climb, never through the wall) · `nv-unordered-no-swim` (a squad's SOP move takes the bridge). ⛔ No timing row stands in for realism.


### revision 1

### rev 1 — §1

| where the man swims | how he finds his way |
|---|---|
| ⭐ **the shore band** — rivers, ponds, small lakes, the sea within `BandM` = 300 m of the shore | ⭐ the INFANTRY navmesh holds the swimmable water as its own AREA (`SwimArea`), priced ×3 (a swimmer's 0.7 m/s against a walk's ~2 m/s): ONE query crosses water and land and picks the best landing itself |
| a slow vehicle in that water (standing, beached, or under `CarveSpeedMps`) | ⭐ CARVED out of the infantry mesh: its hull box rebakes the tiles under it — every `CarveRefreshS` (20 s) while it moves slowly, once when it stops |
| a fast boat (above `CarveSpeedMps`) | ⛔ not carved — gone before a swimmer would meet it |
| ⭐ **open sea** (water outside the band) | ⛔ no mesh. He steers straight at his goal like a small craft; where that line crosses a vehicle's hull box, he steers via the box's nearer corners, padded by his radius (`HullDetour`) — recomputed as it moves |

⭐ **From the open sea to a place on land** (user, `2026-12-23`: *"first he will get to the closest point on the shore, and from there another planner … will take over"*):
TWO stages, but the seam is the BAND's edge, not the shore — ① open sea: no mesh, he STEERS to the band's ENTRY POINT (the band's edge point nearest his
straight line to the goal, so he never swims sideways to a beach that leads away), with `HullDetour` on the way; ② inside the band: ONE infantry query from
where he is to the goal — the mesh holds the swim water AND the ground, so the SEARCH picks the landing (40 m more swim vs 200 m less walk). ⛔ No two meshes
are joined anywhere; the only seam is sea → band, and it needs a heading, not a plan. ⚠ The entry point is a straight-line guess: fine while the band is much
wider than a swimmer covers before he re-plans (§4 ②).

⭐ **An archipelago** (user, `2026-12-23`): between close islands EVERY patch of water lies within some shore's band ⇒ all of it is swim area in the
infantry mesh ⇒ ONE search swims him to the middle island, WALKS him across it (walk ⅓ the price of swim) and swims him on — or round a small rock where that
is cheaper. Boats need nothing new: their layer is all water deep enough, islands are holes in it, a channel narrower than twice the clearance is closed
(`nav-around-island` passes). ⚠ A channel WIDER than 2 × `BandM` leaves a gap of open sea in the middle: start and goal on the two sides find NO path on the
mesh ⇒ ⏳ the rule (a failed search across water swims straight over the gap to the goal's band, then searches again — or refuses an unordered swim that long)
✅ **DECIDED `2026-12-23` (lead, with `BandM` = 300 m):** only a channel over 600 m leaves a gap; there an UNORDERED swim is refused (no path — open sea is the man-overboard case, user), and an ORDERED one (`NavigationIntent.OrderedOffDeck` / a superior's order) swims straight over the gap to the goal's band, then searches again.

Rejected — one line each:
- **the boats' `Naval` layer for swimmers** — baked only ≥ 1.5 m deep with 2.5 m clearance: it misses the shallows where men wade and land.
- **reactive RVO round a hull** — RVO sees a neighbour as a POINT (`RVOAvoidance.cs:42`): a man slides along or wedges against a long hull.
- **the whole sea in the infantry mesh** — open sea becomes walkable area: bake and memory for a case (a man overboard) that needs no plan.
- **two meshes joined at the nearest bank (today's splice, CE-3736)** — nearest is not shortest, and its straight leg is blind to hulls (CE-3800).

### rev 1 — §3

```mermaid
classDiagram
    class RecastNavmeshFactory {
      Build(world) INavmeshProvider
      existing
    }
    class WaterTileTriangles {
      existing - the water surface, deeper than a draught
    }
    class SwimBand {
      NEW
      Contains(x, y) bool
      BandM
    }
    class SwimAreaSource {
      NEW - swimmable water in the band, as an infantry AREA
    }
    class DoorAwareQueryFilter {
      existing
      SwimCost NEW
    }
    class HullCarver {
      NEW - slow hulls as tile rebakes
      CarveSpeedMps
      CarveRefreshS
    }
    class HullDetour {
      NEW - open sea - steer round a hull box
    }
    class PathfindingSolverSystem {
      existing - the splice RETIRED in the band
    }
    RecastNavmeshFactory --> SwimAreaSource : bakes
    SwimAreaSource --> WaterTileTriangles : reuses the surface
    SwimAreaSource --> SwimBand : clipped to
    DoorAwareQueryFilter ..> SwimAreaSource : prices its area
    HullCarver --> RecastNavmeshFactory : touched-tile rebake
    PathfindingSolverSystem --> DoorAwareQueryFilter : one query
    CarKinematicsSystem --> HullDetour : open sea step
```
*What the picture shows that prose hid: nothing new plans — the swim water enters the ONE existing infantry query as an area beside woods and trenches,
and the hull carving reuses the touched-tile rebuild; the only new runtime code outside the bake is `HullDetour`, for open sea only.*

```mermaid
sequenceDiagram
    participant B as Boarding / an order
    participant P as PathfindingSolverSystem
    participant F as DoorAwareQueryFilter
    participant W as the walker step
    participant H as HullDetour
    B->>P: path, start in the water (band), goal on land or at a ramp foot
    P->>F: ONE A* on the infantry mesh (SwimArea x3)
    F-->>P: water legs round carved hulls, the best landing
    P-->>W: the path (no splice)
    Note over W: Swim applies by depth, as today
    B->>W: open sea, a goal beside a ship (no path)
    W->>H: straight line crosses a hull box?
    H-->>W: the nearer corner, padded by his radius
```
*The water-to-land question is answered by the search itself: there is no seam where two meshes meet, so no landing point is chosen by hand.*

```mermaid
graph TD
    TL[terrain load] -->|bake once, cached tiles| RF[RecastNavmeshFactory]
    RF --> INF[infantry mesh + SwimArea in the band]
    RF --> NAV[Naval / Ship layers - unchanged]
    HC[HullCarver - serial, every CarveRefreshS] -->|touched-tile rebake| INF
    PS[PathfindingSolverSystem - per request] --> INF
    CK[CarKinematicsSystem - every frame, open sea only] --> HD[HullDetour]
    classDef dead fill:#fdd,stroke:#c00
    SPL[the CE-3736 splice]:::dead -.->|kept only OUTSIDE the band, then retired| PS
```
*Who runs it and when: the bake at load, the carver on its own timer in a serial pass (never mid-tick from a worker thread), the detour inside the walker's
step. The splice is drawn dead: inside the band nothing calls it.*

### rev 1 — §5 *(ids allocated when built)*

| # | what | proof |
|---|---|---|
| S-1 | `SwimBand` + `SwimAreaSource`: the swimmable water (deeper than `Swim.WadeDepthM`) within `BandM` of the shore, baked into the infantry mesh as `SwimArea`; the filter prices it | rail: a path from the water to land picks the shorter TOTAL, not the nearest bank; CE-3800's case: a swimmer beside a beached LCM reaches its ramp foot without touching land |
| S-2 | ⚠ includes the TILE SWAP (measured `2026-12-23`: today's rebuild re-assembles the WHOLE map, 4.3 s / 1 GB — only swapping the touched tiles into the live mesh makes a 20 s carve cheap, ≈ 5 ms per tile) — `HullCarver` (with the touched-tile swap, §4 ①): a framed vehicle in the band standing or under `CarveSpeedMps` rebakes the tiles under its hull box, refreshed every `CarveRefreshS`; a fast one is never carved | rail: a swimmer's path round a carved LCM; the rebake allocation-free in the steady state |
| S-3 | `HullDetour` in the walker's step for a swimmer outside the band | rail: a man overboard 30 m off a ship's beam, sent to its stern ladder, goes round the bow or stern, never through |
| S-4 | retire the splice inside the band (kept outside it until S-3 covers every case) — ⚠ KEEP the overboard rule working: `KeepAboard` (CE-3812/3813) and `NavigationIntent.OrderedOffDeck` (CE-3814) sit beside the splice in `PathfindingSolverSystem`; with swim water ON the infantry mesh an unordered move from a deck must still find no way into the water | `nv-board-from-deep-water` faster (no beach detour), `nv-wade-ashore`, `nv-speedboat-to-beach`, `nv-boat-sinks` unchanged |
| S-5 | scenario `nv-swim-round-the-hull` (CE-3800's own): a man in the water beside a full LCM, turned to its ramp | F: aboard by the ramp; R: never on land on the way, never through the hull |

