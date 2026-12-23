<!--STATUS
state: LIVE
updated: 2026-12-23 (revision 2 — the review's B1–B4 / M1–M9 resolved; user: "accept the leans, revise the design")
build-state: DESIGN (the second review §7: three blockers; two decisions wait on the user)
current-answer: §7 the SECOND review (read first) — then §1 rev 2, §3, §5; §6 the first review
stale-below: § HISTORY at the end (revision 1 — superseded by the review)
known-rot: none
known-conflict: DESIGN_Water_And_Boats.md §9d (CE-3736 "the splice") — this design REPLACES the splice for the near-shore band; until built, §9d is the as-built
related-designs:
  - ../motion-models/DESIGN_Motion_Domains.md — §5l applies THIS principle to amphibious vehicles (one mesh over ground + water, the water a priced area)
  - DESIGN_Water_And_Boats.md — OWNS the water (one network, CE-13127), the swim rule (Swim, CE-13095), the splice (§9d, CE-3736), boats' layers (§9g)
  - DESIGN_Vehicles_With_Decks.md — OWNS a vehicle's layout, its ramp, boarding by the ramp (CE-3738, CE-3801)
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 frames and their own navmeshes (pathsAboard)
-->
# Swimmers on the navmesh — the shore band in the infantry mesh, open sea by steering

🔒 **User, `2026-12-23`:** *"For swimmers, I would use the nav mesh, and I would carve the ships that are standing or moving slowly … for fast moving
boats, like speedboats, we will not carve anything at all"* · *"it doesn't work well for open sea … If the people go to the water in the open sea, this is
usually because they fell down from a ship or the ship sank. And then they basically behave like a small ship"* · *"yes, write the design"*.

## 1. The decision *(revision 2 — after the independent review, §6; 🔒 user `2026-12-23`: "accept the leans, revise the design")*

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

## 3. Diagrams *(revision 2)*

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

## 4. Measurements and the design values *(`2026-12-23`; `coast` 2 × 2 km, 24 m tiles, 4-core cloud VM, Debug build; a scratch test, not committed)*

### ① The cost of the planned carving (a 60 × 10 m and a 17 × 5 m hull)
| hull | tiles rebaked | ⭐ planned cost — bake only those tiles and swap them |
|---|---|---|
| 60 × 10 m | ≈ 6 | **≈ 30 ms** *(estimate: 6 × ≈ 5 ms, the average infantry tile bake, thread time)* |
| 17 × 5 m (LCM) | ≈ 4 | **≈ 20 ms** *(estimate, same basis)* |

- ⚠ The swap of only the touched tiles is **not built, so not measured**. S-2 must build it: today's rebuild path (`RecastNavmeshFactory.BuildWithKeys` with a dirty
  region) costs the whole map whatever the box — measured **4.3 s / 1.07 GB** per run with the water layers, **1.6 s / 26 MB** for the infantry layer alone (median of 10, warm).
- ⇒ `CarveRefreshS` = 20 s is affordable for the planned carve; it is not for today's path reused as it is.

### ② The shore band — **a design value: `BandM` = 300 m**
- **Why** (realism, user `2026-12-23`: the design says what we want, not what today's scenarios do): a soldier without his pack can swim a few hundred metres; farther out is the
  open-sea / man-overboard case (S-3); a channel up to 600 m wide is crossed in one search.
- **Cost on `coast`:** 0.664 km² of water; the band touches 1 308 tiles, **1 106 of them new** to the infantry layer (today 4 476 ⇒ +25 % tiles to bake and hold).

### ③ The planned ×3 swim price and the A* heuristic (`CircleSearch.RunAStar`, `DoorAwareQueryFilter`)
- The heuristic is `straight distance × 0.999 × HeuristicScale`; it never over-estimates while every metre costs **at least** `HeuristicScale`.
- **×3 keeps it admissible**, start in the water and goal on land or the reverse: land costs ≥ 1 and water 3. No scaling is needed. The trench rule does not transfer
  because it is not needed: a trench is priced 0.7, below 1, so only there is the heuristic scaled down.
- ⚠ The estimate is looser over water, so a long crossing expands more nodes against the cap of 20 000 (`MaxSearchIterations`). **Not measured** (no swim area exists yet) —
  S-1's rail reads the expansion count on a 600 m crossing.

## 5. Tasks *(revision 2; ids allocated when built — S-0 FIRST)*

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

## 7. Second independent review `2026-12-23` (revision 2) — ⛔ buildable after fixes; B3 is NOT resolved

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

## ⛔ HISTORY — revision 1 (superseded by the review; do not quote)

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

