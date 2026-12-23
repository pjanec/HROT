<!--STATUS
state: LIVE
updated: 2026-12-23 (§4: BandM = 300 m, the carving cost, the swim price vs the heuristic)
build-state: DESIGN
current-answer: §6 the independent review (blockers B1–B4, M1–M2 open) — read it before §1–§5
stale-below: nothing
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

## 1. The decision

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

## 3. Diagrams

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

## 5. Tasks *(ids allocated when built)*

| # | what | proof |
|---|---|---|
| S-1 | `SwimBand` + `SwimAreaSource`: the swimmable water (deeper than `Swim.WadeDepthM`) within `BandM` of the shore, baked into the infantry mesh as `SwimArea`; the filter prices it | rail: a path from the water to land picks the shorter TOTAL, not the nearest bank; CE-3800's case: a swimmer beside a beached LCM reaches its ramp foot without touching land |
| S-2 | ⚠ includes the TILE SWAP (measured `2026-12-23`: today's rebuild re-assembles the WHOLE map, 4.3 s / 1 GB — only swapping the touched tiles into the live mesh makes a 20 s carve cheap, ≈ 5 ms per tile) — `HullCarver` (with the touched-tile swap, §4 ①): a framed vehicle in the band standing or under `CarveSpeedMps` rebakes the tiles under its hull box, refreshed every `CarveRefreshS`; a fast one is never carved | rail: a swimmer's path round a carved LCM; the rebake allocation-free in the steady state |
| S-3 | `HullDetour` in the walker's step for a swimmer outside the band | rail: a man overboard 30 m off a ship's beam, sent to its stern ladder, goes round the bow or stern, never through |
| S-4 | retire the splice inside the band (kept outside it until S-3 covers every case) — ⚠ KEEP the overboard rule working: `KeepAboard` (CE-3812/3813) and `NavigationIntent.OrderedOffDeck` (CE-3814) sit beside the splice in `PathfindingSolverSystem`; with swim water ON the infantry mesh an unordered move from a deck must still find no way into the water | `nv-board-from-deep-water` faster (no beach detour), `nv-wade-ashore`, `nv-speedboat-to-beach`, `nv-boat-sinks` unchanged |
| S-5 | scenario `nv-swim-round-the-hull` (CE-3800's own): a man in the water beside a full LCM, turned to its ramp | F: aboard by the ramp; R: never on land on the way, never through the hull |

## 6. Independent review `2026-12-23` — ⛔ NOT BUILDABLE until B1–B4 and M1–M2 are resolved

A fresh reviewer (not shown the author's reasoning) checked every claim against the code. ✅ Verified true: the A* heuristic stays admissible at ×3
(`CircleSearch.cs:122`, `NavDoorways.cs:606`), the splice's place, the layer parameters, boats plan once. ⭐ The core idea holds. The lead re-checked B2 and B4
in the code (`TerrainWater.cs:40-45`, `RecastNavmeshBaker.cs:76`; `CarKinematicsSystem.cs:1627-1641`).

| # | finding | evidence | fix (⭐ = needs the user's decision) |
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

