<!--STATUS
state: LIVE
updated: 2026-12-25
build-state: READY-TO-BUILD (all decisions made 2026-12-24: R-5076, R-5077; D3 open with backend, blocks B5 ⑥ only · pass 5: the whole design made consistent — review 4's 19 contradictions, diagram gaps, buildability holes and grammar errors folded, §10; decisions still open for the user: §9 → §18)
current-answer: ⭐ §19 the SPIKES on branch `zones` — all eight done, §19.9 the summary · §17 build plan · §18 the decisions still the user's · §1 stages · §2 model (UML) · §2.1 composed ground + reader inventory · §3 sequences · §4 module map · §5 tracked items · §6 test terrains · §7 scenarios · §8 rails · §9 decisions · §10 review log · §11 navigation core · §12 import schema · §13 drawing + export · §14 load · §15 trace, bulge, grids · §16 outer bake
stale-below: nothing — pass 0 is superseded IN PLACE (git history holds it)
related-designs:
  - ../../DESIGN_Terrain_From_OSM.md — §15 OWNS producing this format from OSM: the wizard's coarse area + 1 m insets, the live checks (the same InputSetChecks constants) and the estimate (R-5082…R-5084)
  - DESIGN_Archipelago_Showcase.md — OWNS the 20 km archipelago showcase built on this model (its parts, depth bands, the sand surface kind)
  - ../../DESIGN_Terrain_World.md — §9 / §9a–§9d OWN the decisions (R-4051, R-5073…R-5075) and the measurements; THIS file is their build plan
  - ../naval/DESIGN_Open_Sea_Navigation.md — open-sea ships; its CE-5085 / CE-5086 / CE-5089 are FOLDED into this file's CE-5092 / CE-5098 (one concept, one item)
  - ../naval/DESIGN_Swimmers_On_The_Navmesh.md — backend's: the shore band, OpenWaterSteer, VesselBoxes, MaySwim; its S-5 open-sea legs ask B1's water route
  - ../../DESIGN_Terrain_Import_UTM.md — the per-tile fine bake (CE-4366) an inset relies on
  - ../../DESIGN_Terrain_Zones_And_Assets.md — §11 fidelity zones (R-4042): an inset = full detail, outside = coarse (R-5074 Z-D2)
  - ../../DESIGN_Terrain_Import_UTM.md §14 — OWNS the stamped navmesh LOAD design (CE-5120) for the 40 km load measured in §20 here
  - ../../DESIGN_Cluster_Load_Phase.md — §4.1a load only where read: the water grid and the outer navmesh build where the navmesh is built
-->
# Sparse terrain — the BUILD design: one world, high-resolution insets, a coarse outer ground

🔒 User `2026-12-24`: *"continue designing it autonomously overnight, using independent reviews to find gaps and flaws … prepare a buildable design broken to stages and tracked
items and a set of feature testing scenarios with success conditions; using lightweight terrains … not the heavy showcase ones"*. Builds R-4051, R-5073, R-5074, R-5075;
measured in Terrain World §9d. ⭐ Words: **inset** = a fine area; **outer** = the coarse ground around them (⛔ not "coarse" — `CoarseCellSize` already names the 0.3 m cell);
**outer navmesh** = the coarse land mesh (Z-D8); **water route** = the no-navmesh open-water planner (S10, water only).

## INVENTORY *(the graph queries the passes ran — coverage cannot be checked through the CLI, so absence claims are best-effort)*

| query (`scripts/cbm.sh search_graph`) | total | what it settled |
|---|---|---|
| `name_pattern ".*(Inset|OuterGround|CoarseRoute|CoarseWater|NavmeshBakeSettings).*"` Class | 3, all unrelated | none of the new types exists — every one is NEW |
| `name_pattern ".*(SpatialHash|SpatialGrid|PerceptionGrid|LocalGrid|VisionBroadphase).*"` Class | 18 | the grid family B8 touches |
| `name_pattern ".*(Los|LineOfSight|Sight|Radar|Occlusion).*"` | (review 1b) | every sight path funnels into `TerrainWorld.GroundCrosses` — B9's ONE place |
| `name_pattern ".*Navmesh.*"` Interface | 9 | the provider seams the domain provider must answer (`INavmeshProvider`, `INavmeshTileKeys`, `INavmeshTileVersions`, `INavmeshDebugGeometry`, `IIncrementalNavmeshFactory` …) |
| `name_pattern ".*(Inset|OuterGround|TerrainResidency|TerrainLoadStep|InputSet|HeightStage|Corridor|WaterBedCarver|NavmeshPrefill|GroundExport|TerrainWorldMesh|ReliefLayer).*"` Class | 41 | the import + drawing surface of §12–§13 |

## 1. The stages *(every stage: its scenarios green, every shipped terrain unchanged — a terrain with no `insets` is ONE inset over its bounds)*

| stage | what | depends on |
|---|---|---|
| **B0** | the LIGHT test terrains (§6) + generators + one measurement rail each | — |
| **B1** | the WATER ROUTE: `WaterGrid` + `WaterRoute` (swimmer, small craft, ship, deep ship) on TODAY's single terrain, reached by the boats' planner (`NavalPlanner.Ensure`) and the swimmers' S-5 | B0 (`sparse-sea-tiny`) |
| **B2** | the OUTER GROUND: sources flat / coarse grid / SUMO lattice (S1); an attach-once value on `TerrainWorld`; the composed GROUND **and the composed SIGHT TRACE**; it READS a ring already baked into the outer store (§12 — the ring is import work, B4; B0 ② writes the fixture with it baked); ⭐ the parser reads `hrot.outer` (§12) — its fixture is TODAY's inset import + a B0-written outer store + a committed `hrot` block (no B4 needed) | B0 |
| **B3** | INSETS: values inside `TerrainWorld`; an `Insets` enumeration for every dense consumer (§2.1 inventory); the fine bake over a tile LIST; per-node memory | B2 |
| **B4** | the IMPORT: the input-set schema for an outer + insets; fine posts per inset, coarse outside, the outer derived from the fine near an inset; carving only inside insets | B3 |
| **B5** | the OUTER NAVMESH: a separate bake (its own `NavmeshBakeSettings` in the tile hash + a per-domain `TileVersion` table — no key bit, §11.2 / §16), climb scaled to the cell, always-open crossing links (bridges, passes), fords gated, coarse areas | B4 |
| **B6** | ONE DOMAIN NAVMESH PROVIDER: routes every query by where its points lie (inset fine / outer); two-level planning stitched at ring PORTALS; the reachability test fails loudly; coarse cover candidates | B5 |
| **B7** | WATER AT SCALE: the boats' layers inside insets only; the outer SEA as a body; the water hand-over (inset layer ↔ water route) | B1, B4 |
| **B8a** | the vision broadphase walks OCCUPIED cells only (its own 50 m dictionary — §9d G8's 7.7 ms) | — |
| **B8b** | ⭐ D9 (R-5076): the GROWN DENSE collider + perception grids (§15.3) — allocated once at a capped maximum, the used part sized to the terrain, cells 5 m up to ~10 km | B3 |
| **B9** | far sight: the earth bulge inside the ONE sight trace (`GroundCrosses`), cutoff 825 m, the sea surface as the horizon (§15.2) | B2 (the trace) + ⭐ B7 (`SeaMask` / `SeaLevel` — the sea is the horizon) · its SCENARIOS also need B7 (boats on the outer sea), B3 (the perception extent) and B3 (the perception extent = the outer's bounds; the stretched dense grid holds every body, §15.3) |
| **B10** | OPEN-SEA SHIPS on B1 (OS-R1: never a navmesh) | B1, B4, B7 (its scenarios run on sea-mini) |

## 2. The model

```mermaid
classDiagram
  direction LR
  class TerrainWorld { <<existing ONE singleton>> +Insets attach-once NEW +Outer attach-once NEW +InsetAt(p) NEW +GroundHeightOf composes +GroundCrosses composes +Height Obsolete-error B3 }
  class OuterGround { <<NEW B2>> +Source flat or grid or SumoLattice +Height coarse grid +SeaLevel +SeaMask NEW B7 +HeightAt +Crosses }
  class TerrainInset { <<NEW B3>> +Name +Rect = its store's extent +Cell +Height fine +BareHeight +HeightCraters cache }
  class BeyondGround { <<existing CE-4122>> past the OUTER's edge }
  class TerrainHeightGrid { <<existing>> +CellSize any +Sample +Crosses }
  class WaterGrid { <<NEW B1>> +CellM +Shallowest[] +Open(cell, class) · NoReplay NodeLocal }
  class WaterRoute { <<NEW B1>> +Plan(from,to,class) -> AirPath +Check(route,class) }
  class NavalPlanner { <<existing>> Ensure -> WaterRoute outside layers B1 B7 }
  class OuterBake { <<NEW B5>> RecastNavmeshBaker with NavmeshBakeSettings, own tile keys }
  class DomainNavmeshProvider { <<NEW B6>> INavmeshProvider: fine per inset + outer, routes by point, stitches at portals }
  class SwitchableNavmeshProvider { <<existing>> straight-line fallback }
  class RoutePlanner { <<existing>> unchanged API, legs through the provider }
  class SpatialHashGrid { <<existing B8b>> allocated once at a capped maximum, used width + height in shared Geometry, touched-cell clear }
  TerrainWorld --> TerrainInset : 1..n
  TerrainWorld --> OuterGround : 0..1
  TerrainInset --> TerrainHeightGrid
  OuterGround --> TerrainHeightGrid
  OuterGround ..> BeyondGround : past its edge
  TerrainWorld --> WaterGrid : 0..1 attach-once, only where a factory is attached B1
  WaterRoute ..> WaterGrid
  NavalPlanner ..> WaterRoute
  DomainNavmeshProvider ..> OuterBake
  SwitchableNavmeshProvider --> DomainNavmeshProvider : wraps
  RoutePlanner ..> SwitchableNavmeshProvider
  class DomainNavmeshFactory { <<NEW B5>> IIncrementalNavmeshFactory, owns fine + outer inner factories, routes dirty rects, combined serial }
  class NavmeshBakeSettings { <<NEW B5>> every recipe constant, in the tile hash }
  class OuterTileTriangles { <<NEW B5>> ITileTriangles, outer posts, inset-interior + water + steep cuts }
  class CrossingLinks { <<NEW B5>> beside JumpLinks, one link per cut run of a road edge, NavPolyFlags.Cross = Walk }
  class WaterRouteScratch { <<NEW B1>> caller-owned search buffers, sized to its grid }
  class OuterCoverGenerator { <<BUILT B6 CE-5097>> outer lattice kept where the composed sight hides it: relief or woods }
  class PostGrid { <<NEW B4>> z, cols, rows, origin, cell for every import ground stage }
  DomainNavmeshFactory --> NavmeshBakeSettings : 2
  DomainNavmeshFactory ..> OuterTileTriangles
  DomainNavmeshFactory ..> CrossingLinks
  DomainNavmeshProvider ..> WaterRoute : water domain
  WaterRoute ..> WaterRouteScratch
  DomainNavmeshProvider ..> DomainNavmeshFactory : published by
```
*What it shows that prose hid (review pass 1): the singletons stay; `Insets`, `Outer` and `WaterGrid` are ATTACH-ONCE values on the world (the `AttachBeyond` pattern), so the four
places that copy a `TerrainWorld` cannot silently drop them; the domain choice lives in ONE provider, so the many direct navmesh callers stay unchanged; boats reach the water
route through THEIR planner, not `RoutePlanner`.*

### 2.1 The composed ground, the composed trace, and every reader *(B2, B3)*

| point | ground (`GroundHeightOf`) and sight trace (`GroundCrosses`) |
|---|---|
| inside an inset | ⭐ exactly the inset's FINE grid (its buildings, pads, corridors and beds sit on it — nothing blends inside) |
| in the BLEND RING — a band `ringM` (≈ 100 m) OUTSIDE each inset's edge | ⭐ pass 3: the ring is BAKED INTO THE OUTER STORE at import (§12: lerp of the fine source and the outer source) ⇒ at runtime the ring is just outer posts, and every outer consumer (Map3D, relief, IG band, outer navmesh, water grid) gets it by construction · the seam: in ONE outer cell outside the rect, `lerp(inset.Sample(clamp(p)), outer)` so the edge is exact; the inset edge's vertices are shared (the apron rule, `TerrainWorldMesh.cs:208-209`) · a flat or SUMO-lattice outer is turned into a grid WHEN ATTACHED and its ring baked then (§15.1 — one ring implementation) · ⭐ at runtime only that one seam cell blends, through ONE function, `GroundHeightOf`; the trace marches the same cell against it (§15.1) |
| outside every inset and ring, inside the outer | the OUTER grid (or flat, or the SUMO lattice) |
| outside the outer | `BeyondGround` (edge + hills / the SUMO field) |
| craters | ⭐ world-wide, analytic, recorded (`CraterTable.Offset`, `GroundDamage.cs:60-75`) — unchanged; only the BAKED cache (`HeightCraters`) is per grid |

⭐ The sight trace composes the same way: it walks each inset the ray crosses, the ring, then the outer grid (⛔ today `GroundCrossesCore`, `TerrainWorld.cs:1067-1081`, walks ONE grid
and `TerrainHeightGrid.Crosses` clips the ray to it — a ridge out on the outer would never block sight).

**The inventory — every reader that bypasses the composed functions or assumes one grid, and its owner:**

| reader | file:line | owner | after |
|---|---|---|---|
| the ground trace | `TerrainWorld.cs:1067-1081`, `TerrainHeightGrid.cs:222-260`, crater trace `GroundDamage.cs:368-412`, buried `TerrainWorld.cs:1106` | B2 | composed walk (above) |
| the render mesh + the navmesh soup | `TerrainWorldMesh.GroundLayout` `:210-224`, `SoupExtent`, `BuildRegion`, `TileTriangles.cs:91-112` | B3 | per INSET + the outer at its own lattice (the apron `BuildApron` `:226-240` becomes the outer's renderer) |
| the IG ground export | `GroundExport.Core` `:33-52`, `ScenarioTerrain.cs:161-167` | B3 | per inset + an outer band part (⛔ never dense posts over the union: 1.6 G at 40 km) |
| the 2-D relief | `ReliefLayer2D.cs:97,102` | B3 (ui lane's file) | per inset + an outer layer |
| baked craters / pads / corridors / overlays | `StaticObstacles.cs:303-312`, `TerrainWorldMerge.cs:24-31,142-158,258`, `TerrainBake.cs:207`, `OverlayCompiler.cs:180` | B3 | applied to the INSET holding them; ⏳ §9 D2: refused on the outer |
| editor ground tools | `GroundFeatureDetailsView.cs:274,321`, `TerrainDrawPanel.cs:456`, `GroundEffect.cs:109` | B3 (ui) | the inset under the cursor |
| the extent readers (15 files: `ReliefLayer2D`, `TerrainFramingLayer`, `SumoNetTerrainLoader`, `RoadsVerb`, `WorldInfoReport`, `OverlayExpansion`, `TerrainLoadService`, `SpatialGridFit` …) | grep `BoundsMin\|BoundsMax\|GroundRect` | B3 | the extent = the outer's bounds; a DENSE consumer takes `Insets`, never the union |
| the `TerrainWorld` copiers | `TerrainWorldMerge.cs:117,248`, `StaticObstacles.cs:303`, `TerrainWorldParser.cs:493` | B2 | attach-once values + a forwarding rail per copier (§8) |
| ⭐ pass 3 — the other ~37 `.Height` readers (`GroundPatches`, `UndergroundFeatures`, `FeatureKinds`, `NavDoorways`, `BuriedRefusal`, `BaseFeatures`, `FeatureExpander`, `LiveOverlay`, `RoadPolylineCache`, `RandomTerrainPipeline`, `TerrainResidency.ReadOverlay`, `BridgeLaying.BaseZ` …) | grep `\.Height\b` | B3 | ⭐⭐ `TerrainWorld.Height` becomes `[Obsolete(error: true)]` in B3 — the COMPILER enumerates every reader; each moves to `Insets` / `InsetAt(p)` / the composed functions. ⛔ never `Height => Insets[0]` (a silent default) |

## 3. The sequences

```mermaid
sequenceDiagram
  participant B as brain or PathfindingSolverSystem (10 Hz, NavigationSolverModule)
  participant P as RoutePlanner (unchanged API)
  participant D as DomainNavmeshProvider (B6)
  participant O as outer navmesh
  participant F as inset V fine navmesh
  B->>P: plan A (outer) to G (inside inset V)
  P->>D: PlanPath(A, G)
  D->>D: A on the outer, G in V: the ring's PORTALS (road crossings + sampled points, built at publish)
  D->>O: PathCosts from A over all portals (one search)
  D->>F: PathCosts from G over all portals (one search)
  D->>D: the portal P with the least sum
  D->>O: PlanPath A to P
  D->>F: PlanPath P to G
  D-->>P: ONE corridor (partial when no complete one, never a short success)
  P-->>B: one trajectory
  B->>P: a re-plan from inside the ring: on both meshes, planned straight on V's mesh (stateless, no portal)
```
*What it shows (pass 3): the planner and every other caller ask ONE provider; two one-to-many searches pick the portal (not 4 × 2); the fine mesh reaches into the ring, so a
portal and any point of the ring lie on both meshes, which is what makes the re-plan stateless.* The same shape serves inset → outer, inset → outer → inset, and an outer route whose
line crosses an inset (it may cut through — the cheaper of round and through wins).

```mermaid
sequenceDiagram
  participant N as NavalPlanner.Ensure (a boat order)
  participant L as the inset's boats' layer (B7)
  participant W as WaterRoute (B1)
  N->>N: start and goal: inside an inset's water layer, or out on the outer sea
  N->>L: both inside one inset: as today
  N->>W: both out at sea: water route legs
  N->>L: one in, one out: the layer to the inset's WATER PORTAL (inside the layer's erosion margin)
  N->>W: the portal to the goal at sea
  N-->>N: ONE AirPath, joined at the portal (nothing new recorded)
```

```mermaid
sequenceDiagram
  participant E as EQS TakeCover, a unit out on the outer
  participant G as OuterCoverGenerator (B6) - reverse-slope and wood-edge points
  participant W as TerrainWorld (composed ground + trace)
  participant R as ReachableTest (by the provider)
  E->>G: candidates round the unit (point pattern + wood edges)
  G->>W: TryStandAt, and ThreatExposure: the composed trace hides it?
  E->>R: reachable?
  R->>R: the domain provider answers (outer mesh), no mesh at that point: FAIL LOUDLY (HasMeshAt(point, mask), not the straight-line fallback)
```

```mermaid
sequenceDiagram
  participant C as a caller (EQS, placement, a boat's order)
  participant D as DomainNavmeshProvider
  participant W as WaterRoute (water domain)
  C->>D: ProjectNear / PathExists / PlanPath, Naval or Ship mask, a point out at sea
  D->>D: the point is outside every boats' layer: the WATER domain
  D->>W: nearest open WaterGrid cell / Plan(from, to, draught, clearance)
  W-->>D: the cell, or a route, or NO ROUTE
  D-->>C: the answer, never a silent false
```

```mermaid
sequenceDiagram
  participant X as a blast on the outer bridge
  participant B as BridgeClosureSystem
  participant F as the closed-crossing set (the filter)
  participant D as DomainNavmeshProvider
  participant M as every mover whose corridor holds the link
  X->>B: the deck falls
  B->>F: close the Cross link by its UserId (the road edge)
  F->>D: QueryVersion changes (no rebake, the mesh is never rewritten)
  B->>M: re-plan
  M->>D: PlanPath, the link is closed: the ford, a detour, or NO ROUTE
```
*What these show (pass 5): the water domain answers inside the ONE provider, so a boat mask at sea never reads a silent unreachable; a blown outer bridge changes a FILTER,
not the mesh (the door pattern, CE-2122), so nothing is rebaked and every mover holding the link re-plans.*

## 4. The module map

```mermaid
graph TD
  LS[TerrainLoadStep] --> TR[TerrainResidency.Prepare / Commit]
  TR --> TW[TerrainWorld - insets, outer attached once]
  TR -->|navmesh-gated block, replay opens too via the prefill| NB[DomainNavmeshFactory: fine bake over inset + ring tiles, OUTER bake]
  TR -->|navmesh-gated block| WG[WaterGrid attached to the world]
  NB --> SW[SwitchableNavmeshProvider wraps DomainNavmeshProvider]
  NSM[NavigationSolverModule SlowBackground 10 Hz] --> PSS[PathfindingSolverSystem]
  PSS --> RP[RoutePlanner]
  DAR[DangerAlongRouteSolve] --> RP
  UM[Aggregate UnitMovement] --> RP
  RP --> SW
  PLC[PlacementSolverSystem, CornerRounding, ManualMotion, TerrainFacts, EQS tests] --> SW
  NM[NavalMotionSystem - Muscle] --> NPL[NavalPlanner.Ensure]
  NPL --> SW
  NPL --> WR[WaterRoute]
  WR --> WG
  LS --> CL[CrossingLinks from the road graph]
  CL --> NB
  PF[NavmeshPrefill at import] --> NB
  S5[backend S-5 swimmers] --> WR
  SHS[SpatialHashSystem - main thread, every frame] --> SG[SpatialHashGrid grown dense B8b]
  LGB[LocalGridBuilderSystem] --> PG[perception grid grown dense B8b]
  VB[VisionBroadphase] --> VBD[occupied keys, sorted rows B8a]
```
*What it shows (pass 1): `RoutePlanner` has THREE callers (the 10 Hz solver, danger-along-route, aggregate units) and many direct navmesh callers exist — the domain provider is
the only place every one of them passes through; boats never ask `RoutePlanner` (`PathfindingSolverSystem.cs:269`) — their planner is the water route's caller; the water grid
and the outer bake are built only where the navmesh is built (§4.1a of the load design) — ⭐ pass 3: a replay open bakes too (H3 branches a replay into a live run; the prefill makes it a cache read), and the EDITOR builds the water grid (OS-R4's authored-route warning needs it).*

## 5. Tracked items *(terrain's block)*

| id | stage | item | success conditions (rails §8 + scenarios §7) |
|---|---|---|---|
| **CE-5091** | B0 | `sparse-land-mini` (8 km, TWO insets), `sparse-sea-mini` (20 km, one coastal inset), `sparse-sea-tiny` (4 km sea, an authored water polygon — B1 on today's importer); small committed inputs; a measurement rail each | each generates; its parts import with today's importer; the rail reports bake time, memory, tile counts |
| **CE-5092** | B1 | `WaterGrid` + `WaterRoute` (⭐ absorbs Open-Sea CE-5085 / CE-5086); `NavalPlanner.Ensure` asks it outside a layer; backend's S-5 asks it for swimmers; emits the existing `AirPath`; `NoReplay` + a caller-owned scratch object (the `RoutePlanner` pattern, §11.1) | a deep hull's route rounds an island and a shoal; a swimmer's never crosses land; built under 100 ms on `sparse-sea-tiny`; 0 B per query in steady state |
| **CE-5093** | B2 | `OuterGround` (flat / grid / SUMO lattice), attach-once; composed `GroundHeightOf` AND `GroundCrosses`; the ring outside insets; the copier forwarding rails | a ridge on the outer blocks a 2 m eye; inside an inset nothing moves; every shipped terrain's ground and sight unchanged |
| **CE-5094** | B3 | `TerrainInset` values + `Insets` enumeration; the §2.1 inventory converted (mesh, export, relief via ui, merge/bake/overlay); the fine bake over a tile LIST | two insets 4 km apart: tiles VISITED = tiles of (inset ⊕ ring) — the fine mesh must reach into the ring, where the portals are (§11.2); the fine soup over the ring samples the composed ground at 1 m; per-node memory reported; every shipped terrain bakes the same tiles; `Height` is `[Obsolete(error)]` and the build is green |
| **CE-5095** | B4 | the input-set + imported-terrain schema of §12; one `PostGrid(z, cols, rows, origin, cell)` threaded through every ground stage (today `Corridors` / `Pads` / `WaterBedCarver` assume origin 0, cell 1 and CLAMP outside points to the edge); the ring baked into the outer store; decks on the outer kept | `sparse-land-mini` imports whole under 2 GB peak; a building straddling an inset edge, a road and a river crossing it (bed continuous within 0.5 m); overlapping rings refused; a synthetic 40 km sparse set under 2 GB |
| **CE-5096** | B5 | the OUTER bake: `NavmeshBakeSettings` (cell 10 m, tile, climb `cs·tan(maxSlope)`), its settings in the tile hash + a per-domain `TileVersion` table (no key bit), an always-open CROSSING link kind on every layer (bridges, passes — from the road graph and the water features), fords ⏳ BLOCKED on backend's swim modifier (D3, `MaySwim` has 0 hits in C#), coarse areas (woods priced, water closed); ⭐ a blown outer deck closes its crossing link (`BridgeClosureSystem` today drops road segments and SUMO edges only) · one `DomainNavmeshFactory : IIncrementalNavmeshFactory` owning both inner factories (§11.2) | §9d M-1 as rails: the bridge crossed cross-country, the river never; the 12 m cliff stays closed; a 30 km route untruncated |
| **CE-5097** | B6 | `DomainNavmeshProvider` (every `INavmeshProvider` call by domain), ring portals (stateless, two-search choice — §11.2), per-domain tile versions, the (domain, layer) under-fire slot, `ReachableTest` fails loudly without a baked mesh, `OuterCoverGenerator` | the §7 B6 scenarios; every direct caller (§4) answered by the right mesh |
| **CE-5098** | B7 | boats' layers inside insets only (⭐ absorbs CE-5089); the outer SEA as a `TerrainSurface` body + `SeaMask` (below the level AND connected to the outer edge — a flood fill at load); `.Any` = polygons or the outer sea; `WaterTileTriangles` bounds = insets ∩ wet; the cache key includes the outer; the water portal (CE-5102) | every `TerrainWater` reader listed in review 2 #3 as a rail; an inland hollow below sea level stays dry |
| **CE-5099** | B8b | ⭐ D9 (R-5076) — the GROWN DENSE `SpatialHashGrid` + perception grid (§15.3): ⓪ the stress-world measurement picks the cap · ① the max allocation + used width / height in shared `Geometry` · ② the touched-cell clear + the occupied walk for wide queries · ③ the dense-index readers read the used size | ⓪ 5 m / 20 m / 133 m compared on the CE-2408 stress world · cells 5 m on `sparse-land-mini` (8 km) · steady frame 0 B · `Clear` cost ∝ bodies, not cells · a 30 km `QueryNeighbors` / `QuerySegment` < 0.2 ms · result ORDER identical to today on every shipped terrain (no golden moves) · the parallel checks green |
| **CE-5100** | B9 | the bulge inside `GroundCrosses` (R_eff 8 500 km, one constant); a closed-form line-vs-plane test for no-grid and off-grid; the block-max skip subtracts the cell's maximum bulge | the §7 B9 scenarios; goldens that move are listed in the commit |
| **CE-5101** ✅ BUILT on `zones` `2026-12-24` | B8a | `VisionBroadphase.Select` over a row-major sorted list of occupied keys (§15.3) — as built: the box walk stays for a box with fewer cells than are occupied; rails `CE5101_*` in `VisionBroadphaseTests` (red-proved: no sort ⇒ order rail red; box walk always ⇒ 14.4 ms, speed rail red) | a 30 km observer query < 0.2 ms over an empty sea (7.7 ms today, §9d M-3); the candidate order is IDENTICAL to today's (no golden moves) |
| **CE-5102** | B7 | the WATER PORTAL: one `AirPath` joining an inset's boats' layer and the water route | `sp-boat-leaves-the-inset` |
| **CE-5103** | B3 | the editor and IG side: relief per inset + an outer layer, Map3D chunks for the outer at its cell, the IG export per inset + an outer band | a NOTE to ui / unreal-ig; the editor opens `sparse-land-mini` and draws both insets and the outer |

## 6. The light test terrains *(B0; generators `Hrot.Terrain.Synth/SparseLandMiniSynth.cs`, `SparseSeaMiniSynth.cs`, built `2026-12-24`)*

| terrain | layout | measured `2026-12-24` |
|---|---|---|
| **`sparse-land-mini`** | 8 × 8 km outer (20 m): hills, a 30° ridge with ONE pass, a river with ONE road bridge and ONE ford (0.6 m), a woods band; inset `village` 1 × 1 km (1 m) east of the ridge; inset `farm` 0.5 × 0.5 km ACROSS the river (⛔ SUPERSEDED `--part farm`: one set with a layout, §20 B4 ①) · ⭐ pass 4: a 12 m cliff (y −3500), a 16 m narrow pass with a road (y 2600), an outer hamlet of 10 houses, 8 village houses + one straddling the village's west edge (`Buildings()`); every part writes the river · measured: the farm part imports in **8.8 s, 259 MB, 882 navmesh tiles**, its 3 river reaches read (6 bed posts carved — the generator already sets the bed) | inset part: imports in **8.6 s, 411 MB peak**, 3 528 navmesh tiles · ⭐ the whole 8 km through TODAY's importer (1 m posts over the bounds): **480 s, 4.0 GB peak, 223 112 navmesh tiles, 329 MB written** — the baseline sparse terrain must beat · ⭐ **the same import WITHOUT the navmesh: 8.6 s, 2.5 GB** ⇒ ⭐⭐ **98 % of today's cost is the dense FINE BAKE over the whole bounds, not the 1 m posts** — B3's tile-list bake is the item that pays, B4's coarse posts the one that bounds memory · the bridge: the synth's road network now writes `bridge=yes` + `layer=1` on the crossing edge (`RoadEdge.Bridge`, `SumoWriter`, rail `Plain_BridgeSegment_CarriesTheBridgeParams`) ⇒ the importer decks it (1 bridge, 1 pier) |
| **`sparse-sea-mini`** | 20 × 20 km sea (50 m), a 3 km coast with a 65 m BLUFF at (1200, 8150) (sentry B, `sp-hull-down`); inset `harbour` 1.5 × 1 km (1 m: basin 15 m, quay, beach); an island and a 3 m shoal on the line from the south | ⭐ ONE set with a layout, committed (`assets/terrain-input/sparse-sea-mini/`, 8.8 MB; ⛔ `--part` and `insets.json` are gone) |
| **`sparse-sea-tiny`** | 4 × 4 km, ONE authored sea polygon, a coast at the north, an island (r 250 m) + a 3 m shoal on the line from the south (`SparseSeaTinySynth`) | generated, 16 MB (2 m posts); for B1 before B2–B4 exist |
| ⭐ **`bigland`** (CE-5500, terrain `2026-12-25`; HANDOFF_Zones_To_Terrain_Big_Land_Preset) | 40 × 40 km outer (20 m): rolling hills, ONE river (x ≈ −3000) with ONE road bridge at y 0, two woods; three TOWN insets 2 × 2 km (1 m), each a 250 m street grid (7 × 7) with 416 houses and an OPEN SQUARE at its centre — **squares (input frame): `westford` (−6000, 0) · `midtown` (0, 0) · `eastvale` (5000, 3500)** (6.0 and 6.1 km apart); a secondary road west edge → westford → the bridge → midtown → eastvale → east edge, each town's main street on it. `BigLandSynth` (`--preset bigland`; always sparse) reuses `SparseLandMiniSynth.RiverReach` / `House` and `SparseSeaMiniSynth.WriteHeights` (land-mini's own byte-identical copy of the heights writer retired, its output byte-identical) | generated (72 MB, 1.6 s, deterministic — the same bytes every run), not committed. 📐 Import (`BigLandTests`, `HROT_BIGLAND_MEASURE=1`, 4 cores, SUMO 1.20.0 installed): **190 s** (navmesh 183.8 s, everything else 6 s), **peak working set 1 078 MB**, **44 394 navmesh tiles** (17.2 MB in 92 packs), output 91 MB; the SUMO net with **264 road corridors, 158 junctions levelled, 1 bridge laid on the outer** (1 pier) — not gated (R-5079). (Without `netconvert`: 202 s, 889 MB, no net, no bridge.) |
| `opensea` (CE-5090) | 40 km — the SCALE re-check after B4; `--preset opensea --sparse`: 20 m outer, three 2 × 2 km insets at 1 m (generated, 71 MB, not committed) | ⚠ measured `2026-12-25` (§20): imports, peak 6 GB; does not load |

⭐ Roads need SUMO's `netconvert`: `scripts/install-sumo.sh` (installed on this VM `2026-12-24`); a bridge reaches the importer as a road edge flagged `bridge` in the net.

📌 **As built (`CE-5133`, terrain `2026-12-29`) — a missing netconvert is LOUD at the IMPORTER, the one place every source passes.** A set with road PLAIN files
(`roads/roads.nod.xml` / `.edg.xml`) and no `roads.net.xml` gets one sentence, `Netconvert.NoRoadNetWarning` (also in the generator's warning): the import report,
a `warnings` row in the written `terrain.json` (`TerrainDefinition.Warnings`, empty when absent) and a log `Warn`. ⛔ Never a throw (a machine without SUMO imports
these sets). An OSM import cannot leave plain files without a net (`NetconvertRoadBuilder` writes the net itself and the pipeline removes `roads/` on failure — it
warns itself); `ArchipelagoSynth` builds through that builder too and keeps its own line. The scenario suite's VOID reason is still open.

## 7. The feature scenarios *(written first per stage; every row in the existing grammar, DESIGN_Scenario_Regression §3 — rows the grammar cannot say are rails, §8)*

⭐ Pass 3 (review 2b): each row names a cue that EXISTS, and each stage's scenario FAILS today. ⚠ `land` is 2-D (`BridgeLaying.InWater`, `BridgeLaying.cs:179`): a truck on a deck reads `water` ⇒ every `never land is water` row near a bridge carries `while far <bridge> 40 m`. ⚠ A soldier sees 150 m (`UrbanCombatTkbCatalog.cs:57`) ⇒ a far-sight row uses a long-range sensor and a POSITIVE control. ⭐ Pass 5: *`while far` X 40 m* below is shorthand for `"while": {"on": "far", "who": <the SAME single unit>, "point": [x, y], "m": 40}`, written ONE ROW PER UNIT (`far` holds when SOME unit of `who` is far, so a convoy row would break while one truck is on the deck); the same goes for `still … while near` over a squad. ⛔ There is no `any: [cue, cue]` combinator (`any` is a quantifier) — an "or" is an anchor + `unless` / `if` (`ScenarioChecks.cs`).

| scenario | terrain | stage | what | rows (R realism, F outcome) |
|---|---|---|---|---|
| `sp-ridge-blocks-sight` | B0 ② fixture (today's village import + the outer store + the `hrot` block) | B2 | an observer with a ≥ 2 km sensor (the launcher-sight pattern) and two targets 1.5 km off: one behind the ridge, one in the open | R the hidden one never perceived · F the open one perceived (the control — fails today only for the hidden one if the trace is wrong) |
| `sp-walk-out-of-the-village` | land-mini | B3, B5 (+B6 ①) | a man from inset `village` across its ring to a point 500 m out, then back | F `near [x,y,z]` with `dz 1.5` at the 500 m point, z a LITERAL in `checks.json`, computed from `SparseLandMiniSynth.Height` when the scenario is written (today `BeyondGround`'s edge-hold z is wrong ⇒ fails) · R never `still` 10 s `while near` the ring crossing point 60 m |
| `sp-convoy-over-the-bridge` | land-mini | B5, B6 | three trucks, a ROAD move from the far west to the village crossroads | F the lead reaches the crossroads · R `near` the bridge on the way · R never `land is water` `while far` bridge 40 m |
| `sp-cross-country-bridge` | land-mini | B5 | a tracked vehicle, `RoadUse` avoid, west bank → east bank | F arrives · R `near` the bridge (the crossing LINK) · R never `land is water` `while far` bridge 40 m |
| `sp-squad-ford-order` ⏳ (blocked on backend, D3) | land-mini | B5 | a squad given a FORD order at the ford (Swimmers R3 `MaySwim`) | F all across · R never `land is water` `while far` the ford 40 m |
| `sp-ridge-pass` | land-mini | B5 | a jeep across the ridge | F arrives · R `near` the pass |
| `sp-village-to-farm` | land-mini | B6 | a squad from inset `village` to inset `farm` (outer between, the river and the bridge on the way) | F arrives · R never `still` 10 s `while near` either ring crossing |
| `sp-replan-bridge-blown` | land-mini | B5, B6 | a convoy on the road; the OUTER bridge is destroyed when it is 1 km short | an anchor `noroute` (`field <order status> == NoRoute`, ⏳ the field named in B5 — backend NOTE) · F `near` the far bank `\"unless\": \"noroute\"` · F `noroute` `\"if\"` the blow happened · R per truck: never `land is water` `while {\"on\":\"far\",\"who\":<that truck>,\"point\":[bridge],\"m\":40}` |
| `sp-spawn-out-there` | land-mini | B6 | a platoon spawned and given a formation move on the outer | F every man placed: never `field SimTransform.Position.0 == 0` `also .1 == 0`, quantifier `all` · F the formation reaches its point |
| `sp-aggregate-out-there` | land-mini | B6 | an aggregate unit routed across the outer | F arrives |
| `sp-convoy-through-the-hamlet` | land-mini | B5, B6 | three trucks, a ROAD move from the village crossroads to the hamlet's south end, through its street | F the lead arrives · R `near` the hamlet centre on the way · R per truck never `still` 20 s `while near` the hamlet centre 100 m |
| `sp-truck-to-the-hamlet-square` | land-mini | B5, B6 | a truck, `RoadUse` neutral, to a point on the hamlet's street from 1 km off-road | F arrives `near` the point 10 m (the egress leg lands on the open street) |
| `sp-cover-out-there` ✅ | land-mini | B6 | ⚠ AS BUILT: ONE man just over the ridge's crest on the outer, a rifleman 70 m down the flank fires until his rifle is emptied at 4 s (an immortal man hit every second stays knocked down, CE-2571), `TakeCover` at 5 s | F the shooter fires · F back over the crest (x < 5500) by 40 s (22.75 s) · R never `exposed` by the shooter for 5 s, `after: 30` (`exposed` = the AI's own `SightNow.Sees`; ⛔ not `perceives`, which reads remembered belief). ⚠ Why one man close in: a soldier sees 150 m; a 30° climb is slow (Tobler, CE-13003), so the cover is DOWNHILL |
| `sp-hit-far-out` | land-mini | B3 | a battery in `village` fires at a truck 3 km out | F the truck hit (`field Health.Current <`) |
| `sp-deep-hull-round-the-island` | sea-tiny | B1 | a deep-draught ship south → north | F arrives · R never `near` the shoal's centre within its radius · R never `near` the island's centre within its radius |
| `sp-swimmer-far-out` | ⭐ sea-tiny | B1 + backend S-1…S-3 | a man overboard at (0, −900), ordered to the beach — the island lies on his line | F reaches the beach · R never `land is dry` `"before": "ashore"` (an anchor `near` the beach), so reaching the beach does not break it |
| `sp-boat-leaves-the-inset` | sea-mini | B7 (+B4) | a patrol boat from the harbour basin to a point 6 km out and back | F both points · R never `still` 20 s `while near` the water portal (0, 7600) 60 m |
| `sp-carrier-off-the-inset` | sea-mini | B7, B10 | a carrier holds 2 km off the inset; two landing craft run to the beach | F both craft beached · R the carrier `never` inside: `field SimTransform.Position.0 > x0` with `also` for the other three edges · ✅ **BUILT, passes `2026-12-25`** (`scenarios/demos/sparse/sp-carrier-off-the-inset`; both craft beach at ~500 s; rows added: each craft never still 20 s off its beach, never Failed) |
| `sp-hull-down` | sea-mini | B9 (+B7, B3, B4) | sentry A on the quay (eye 5 m, horizon for a 2 m target ≈ 15 km at R_eff 8 500 km), sentry B on a 65 m BLUFF at ≈ (1200, 8150) (B0 adds it); 2 m boats at (−4000, 1320) [8 km] and (−9000, −7340) [18 km] — that line clears the island by 4 km | F A perceives the 8 km boat · R A never the 18 km boat · F B perceives the 18 km boat (the control that isolates curvature — ⛔ no acuity model exists) |
| `sp-radar-horizon` | sea-mini | B9 (+B3, B4, B7) | a coastal radar, ⭐ antenna 5 m (§15.2: a 50 m flier is hidden at 40 km only below 6.9 m); aircraft at ⭐ 15 m (its horizon 16 km + the antenna's 9 km < 40 km — review 3b: at 50 m it would be VISIBLE) and 2 000 m altitude, 40 km out | R the low one never perceived · F the high one perceived · ⏳ check `perceives` reads `RadarPerception` contacts before writing it |
| `sp-river-ring` | land-mini | B6 | ⭐ inset `farm` moves to x [−1500, −1000] so the river crosses its edges and both ring sides (B0): a man from the farm to the far bank | F arrives by the bridge · R never `land is water` `while far` bridge 40 m (portal coverage when the ring is water) |
| `sp-two-insets-stand` | land-mini | B3 (+B4) | men spawned in `village`, in `farm` and out on the outer | F each stands at `near [x, y, z]` `dz 0.5`, z a literal from `SparseLandMiniSynth.Height` |
| Open-Sea `os-*` | sea-mini | B10 (+B4, B7) | as in Open-Sea §5, on `sparse-sea-mini` | as there |
| ⭐ `sp-big-sea-loads-and-sails` ✅ (CE-5120) | `opensea --sparse` (40 km sea, insets `harbour` / `inland` / `island`; generated by the suite when missing) | scale | 🔒 user `2026-12-25`: *"I need minimalistic scenario, nothing that runs a ship over 30 kilometers. I just need to know that it can be loaded and that the coarse navigation on the OpenSea is working. And then the navigation around the land is working."* — a patrol boat on the `island` inset's shore: ① out to a point ≈ 3 km off in open sea (the water portal, then the coarse water route), ② to a point on the island's FAR shore inside the inset (round the island, then the inset's boats' layer) — ordered, NOT sailed | F the load row (R-5079: ≤ 30 s, ≤ 4 GB — ⏳ the row is new grammar) · F the order to the FAR-shore point is planned within 5 s: `field NavigationStatus.Phase == Following` + `RouteHandle != 0` (the boat planner refuses a partial path, `NavalMotion.cs:1035-1038`, so a plan means a whole one) · F never `Result == FailedNoRoute` · ⭐ 🔒 user, next message: *"I do not want to wait for a vehicle to travel the big distance. I just need to check that the navigation is working, that the pathfinding works."* ⇒ the run ENDS ≈ 10 s after the order; nobody sails it. A rail asserts the path itself: its corners leave the inset by a portal, cross the open-water grid and re-enter the inset round the island |
| ⭐ `sp-big-land-town-to-town` ✅ (CE-5120 + a 40 km LAND preset) | a 40 km sparse LAND set (20 m outer, 2–3 town insets at 1 m with buildings and roads, ≈ 6 km apart; ⏳ the preset is new, the synth reuses land-mini's town and road writers) | scale | 🔒 user, same message: *"a large terrain which is not a sea but a large low res land with few high res insets (cities) and that the navigation from the city to another city across the low-res terrain is working as well, meaning that we can use the coarse navigation mesh"* — one jeep, `RoadUse` avoid, ordered from town A's square to town B's square; it is NOT driven there | F the load row · F the order is planned within 5 s (`Phase == Following`, `RouteHandle != 0`) · F never `FailedNoRoute` · the run ENDS ≈ 10 s after the order (user, as above) · ⚠ MEASURED (backend `2026-12-25`, [NOTE_Backend_To_Zones_Partial_Ground_Plan](../../blueprints/batches/NOTE_Backend_To_Zones_Partial_Ground_Plan.md)): a VEHICLE's plan CAN be partial and read `Following` + `RouteHandle != 0` — only when it ends 1–25 m from the goal (`RoutePlanner.cs:166-190`, CE-13007), or via the forced-road route; no field marks it ⇒ judge arrival, or ask backend for a `whole` bit · a rail asserts the path: on the coarse outer mesh between the two rings, ending at town B's square |

### 7a. The `route` cue — the PATH checked without travel *(user `2026-12-25`, CE-5130)*

> 🔒 User, verbatim: *"direct test running on terrain that takes quite a while to load, even if it is sparsely mini, will slow down the build if it runs on each build. So I would rather to put the check into the scenario, extend the grammar and run it as part of scenario checks."*

⇒ ⛔ no per-build planner rail on a sparse terrain. ⭐ The path's SHAPE is judged by a new STATE cue in the scenario grammar (DESIGN_Scenario_Regression §3), read from the
path the unit's mover actually holds after its order (ONE source per domain: the ground route the muscle follows, the naval / air `AirPath`; ⛔ never a second plan made
for the check):

| `{"on": "route", "who": "<unit>", …}` | holds when |
|---|---|
| `"planned": true` | the unit holds a route for its CURRENT order (a whole one: a partial plan is not planned) |
| `"length": [op, metres]` | the route's length compares (e.g. `["<=", 1.5 × the straight line]`) |
| `"ends": [x, y], "within": m` | its last point is within m of the point |
| `"passes": [x, y], "within": m` | some point of it (corners and the legs between) comes within m of the point — e.g. a portal, the island's far side |
| `"avoids": [x, y], "within": m` | no point of it comes within m — e.g. the island's centre |
| `"outer": [op, fraction]` | ⏳ the share of its length on the coarse OUTER mesh (outside every inset ⊕ ring) — the land scale scenario's "it uses the coarse mesh" |

**As built (`2026-12-25`, CE-5130):** ground — `NavState.TrajectoryId` under `CustomTrajectory`, with `NavigationStatus.IntentId` the order's; the points from the host's own
`TrajectoryPoolManager` (`IVerifyWorld.TryGetPath`; ⚠ `PathTrace`, thinned to 32 points, where the host has no pool); boats and aircraft — `AirPath`. `planned`'s
distances: 5 m ground, 250 m `AirPath` (or the arrival radius when larger). Read in the SIMULATION world (`IVerifyWorld.SimWorld`): ⚠ a boat's `AirPath` is not in the presentation copy (measured: both boat rows failed there). `outer` ⏳ not built. Rails `ScenarioChecksTests.CE5130_*` (red-proved). Rows in
`sp-boat-leaves-the-inset`, `sp-cross-country-bridge`, `sp-walk-out-of-the-village` (there is no `sp-village-to-farm`).

Rows use it as any state cue (`expect … after "ordered"`). The two scale scenarios (§7) end ≈ 10 s after the order. ⭐ The small sparse scenarios get the same rows
(`sp-boat-leaves-the-inset`, `sp-village-to-farm` …), so the shape is checked on fast terrains too — in the scenario suite, not the build.

## 8. Rails that are not scenarios *(the grammar cannot say them, or they guard construction)*

| rail | stage |
|---|---|
| height continuity across the ring: no step > 0.5 m between samples 1 m apart (`sp-walk-out-of-the-village`'s path) | B2 |
| a forwarding rail per `TerrainWorld` copier (merge, removal, obstacle derive, parser) — `Insets` / `Outer` / `WaterGrid` survive | B2 |
| every SHIPPED terrain: ground hash, sight results, navmesh tile keys unchanged | B2, B3, B5 |
| the fine bake visits only the tiles of each inset ⊕ ring (two insets 4 km apart) | B3 |
| the 12 m cliff at y −3500 stays closed on the outer navmesh for infantry; a 30 km outer route untruncated (`S_Truncated` / `S_Capped` = 0) | B5 |
| no mesh at the point ⇒ `ReachableTest` fails loudly (`HasMeshAt(point, mask)`) | B6 |
| `sparse-sea-mini`: no boats' layer tile outside the inset; an inland hollow below sea level is dry | B7 |
| every `TerrainWater` reader (review 2 #3: `WaterSurface`, `TileTriangles`, `NavalMotion` bow check, `CarrySystem`, `EffectRules`, `BallisticsSystem` splashes, the `.Any` guards) answers on the outer sea | B7 |
| `SpatialHashGrid` copies (system field, singleton, SoD snapshot, perception copies) read the same used width / height / cell after a rebase — nothing is ever reallocated | B8b |
| `NativeMemoryIsNeverRecordedTests` covers `WaterGrid` | B1 |
| ⭐ pass 3: under-fire route cost applies on BOTH meshes (the `UnderFireSight` slot is (domain, layer) — today an equal slot REPLACES, `UnderFireSight.cs:155`) | B6 |
| a joined corridor reports truncation as PARTIAL, never a short success (`S_Truncated` counted); cross-domain `PlanPath` ≤ 4 path searches | B6 |
| a blown outer bridge bumps `QueryVersion` (its `Cross` link closed by the filter, §16) and every mover whose corridor holds the link re-plans | B5 |
| the 12 m cliff at y −3500 stays closed (the `steepest` cut); a 15 m stream on 20 m posts never leaks; the outer mesh is absent under an inset's interior | B4, B5 |
| the defaults of `NavmeshBakeSettings` reproduce today's tile keys exactly | B5 |
| every ring has ≥ 1 portal, else a load WARNING naming the inset; the portal list is the same on every node (sorted, rebuilt per publish) | B6 |
| one open rule per `NavalClasses` class in both domains: a small craft over a 3 m shoal is open or closed the SAME inside an inset and at sea | B1, B7 |
| the water route's A* never cuts a corner between two closed cells; its string-pull is a supercover walk; the C# timing rail holds 1.56 ms per 17 km route, 0 B (§11.1) | B1 |
| Map3D on `sparse-land-mini` (Xvfb frame rail): 3 chunk sets, no sky pixel along a row crossing an inset edge | B3 (CE-5103) |

## 9. Decisions for the user *(raised by review pass 1 — each with a lean; nothing built on them until answered)*

| # | decision | ⭐ lean | rejected — one line |
|---|---|---|---|
| **D1** | where the domain choice lives (review 1 #5) | ONE `DomainNavmeshProvider` behind the existing `INavmeshProvider` — every direct caller unchanged | list and change every caller (≥ 12 sites, each a chance to pick the wrong mesh) |
| **D2** | scenario trenches, pads, baked craters OUTSIDE insets (review 1 #2) | ✅ **APPROVED `2026-12-24` (R-5077)** — ⛔ refused outside insets (a load warning), as buildings are (G9); craters stay analytic everywhere | carving them into coarse posts (a 20 m cell cannot hold a trench) |
| **D3** | vehicle fords (review 1 #11 — backend's Swimmers R3: the vehicle layer has no water) | infantry fords by a FORD order (`MaySwim`), as backend designed; vehicle fords put to the backend lane as a question, not built here | a vehicle ford link always open (contradicts R3) |
| **D4** | where `outer` / `insets` are declared (review 1 #13) | ✅ **APPROVED `2026-12-24` (R-5077)** — the world file's `hrot` block, where `heightGrid` lives today (`TerrainWorldParser.cs:91-104`) — §9's "terrain.json" corrected to the code | `terrain.json` (two files to keep in step) |
| **D5** | the blend ring's side (review 1 #4) | ✅ **APPROVED `2026-12-24` (R-5077)** — OUTSIDE the inset, over derived posts — the inset's ground is exactly its fine data | inside (moves ground under buildings by up to 31 m) |
| **D6** | B8 split (review 2 #9) | B8a (the broadphase walk, cheap, now) separate from B8b (the grown dense grids, after the measurement picks the cap) | one item (the cheap fix waits for the hard one) |
| **D7** | deep hulls (> 4 m draught) inside an inset (review 2a #12: the inset Ship layer is baked at 4 m) | ✅ **APPROVED `2026-12-24` (R-5077)** — ⭐ a deep hull stays on the water route and stops at a BERTH ON THE INSET'S EDGE or a deep-water quay modelled as a water-portal cell; no third boats' layer | a deep layer per coastal inset (another bake per inset for a handful of ships) |
| **D8** | outer bridges and decks (review 2b #7) | ✅ **APPROVED `2026-12-24` (R-5077)** — ⭐ kept: a deck is a STRUCTURE, not a carve — D2's refusal does not cover it; its ends sample the composed ground; blowing it closes the crossing link | refused outside insets (every river on the outer would be uncrossable by road) |
| **D9** | B8b — how the spatial grids cover a big world | ✅ **DECIDED `2026-12-24` (R-5076): the GROWN DENSE grid** — allocated once at a capped maximum, the used part sized to the terrain (cells max(5 m, extent / side)), a touched-cell clear, the occupied walk for wide queries | the sparse hash grid (25 % slower per query, a second threading scheme, golden churn — kept on file only if 20 m cells measure too coarse at 40 km) · the fixed 300 × 300 count stretched (133 m cells at 40 km) |

## 10. Review log

| pass | reviewer scope | findings | folded |
|---|---|---|---|
| 0 | — | the first draft | — |
| 1a | B0–B6 (world model, import, navmesh, planning, EQS) | 17: 1 blocker (the sight trace bypassed the composed ground), 13 major, 3 minor | all — §2.1 inventory + trace, attach-once values, ring outside, `DomainNavmeshProvider`, separate outer bake + key namespace, tile-list bake, portals + hysteresis, the solver's real callers, coarse cover generator, ford gating, crossing link kind, the input-set schema, cliff + caps rails, a second inset, scenarios re-worded to the grammar |
| 1b | B1, B7–B10, Q2–Q6 (water, grids, curvature, cluster, replay, editor) | 19: 4 blockers (B1 on the wrong terrain; boats never reach the route; sea-from-level breaks the water readers; a sparse grid vs by-value copies), 12 major, 3 minor | all — `sparse-sea-tiny`, `NavalPlanner.Ensure` + the water portal (CE-5102), the outer sea as a body + `SeaMask`, the fixed-capacity shared table, occupied-list queries + DDA, thread rules, B8a / B8b split, the bulge in `GroundCrosses` (R_eff 8 500 km), craters stay world-wide, the editor + IG item (CE-5103), load only where read, S1's three sources, the scenarios the grammar can say |
| 2 | the drafting pass | the water route measured on sea-mini; the domain provider per method; the 8 km import baseline (480 s / 4 GB; 8.6 s without the fine bake) | §6, §11 |
| 2a | §11, §3, B1 / B6 / B7 (the navigation core) | 23: 3 blockers (the fine mesh did not reach the ring ⇒ no portals · under-fire cost slots collide across meshes · `ProjectNear` missing), 13 major, 7 minor | all — §11 rewritten: fine mesh over inset ⊕ ring, per-domain tile versions, `DomainNavmeshFactory`, stateless (no hysteresis / joint mark), 2-search portal choice + last-pair cache, partial results, the real 256-polygon cap, XY portal test, the water domain, one open rule per class (D7), `WaterGrid` closed in insets, the S-5 sentence, the room predicate, caller-owned scratch, supercover, the editor's grid |
| 2b | B3, B4, D1–D6, §6–§8 (import, drawing, cluster, scenarios) | 12 findings + 3 proposals: 2 blockers (`land` is 2-D so bridge rows fail on the deck · two sight rows pass today for the wrong reason) | all — §7 rewritten (`while far` the bridge, long-range sensor + positive controls, `exposed`, `any`, `near … dz`, the carrier's field rows, `sp-river-ring`), stage deps, `Height` `[Obsolete(error)]`, `PostGrid`, outer decks (D8), the replay claim corrected, §12 import schema, §13 drawing + export, §14 load |
| 3a | B2 trace, B9 bulge, B8a / B8b (proposals) | 18: 2 blockers (per-grid `Crosses` misses a hill entered at a grid edge · over the sea the bulge must test the WATER surface, not the seabed), 11 major, 5 minor | all — §15: `CrossesRange` + joint rule, the fast path, `SimHeight` obsolete too, beyond untraced, one outer code path, the carved ring edge; the 825 m cutoff, the clipped-T mapping, the sea horizon (B9 needs B7), the radar antenna; B8a sorted-row walk with no golden change; B8b deferred (D9), its layout if built |
| 3b | B5 outer bake, buildability, B0 terrains | 22: 4 blockers (the climb formula opens a 10 m cliff · an unknown link flag becomes a JUMP · `sp-hull-down` boats inside the island + no cliff · `sp-radar-horizon`'s low flier would be visible), 14 major, 4 minor | all — §16 outer bake (settings in the hash, radius 0, steep / water-overlap / inset cuts, `CrossingLinks` + `Cross` = Walk, links on every layer, fords gated + blocked on backend, areas, live closure by filter), §17 build plan (sub-items, order, notes), scenario geometry fixed, `sp-two-insets-stand`, B10 deps; ⏳ B0 generator additions |
| 4 | whole-design consistency + buildability | 19 contradictions, the diagram gaps, 9 buildability holes, 6 grammar errors (no `any` combinator · `far` holds for SOME unit · `land is dry` breaks at arrival · a vector compare · literal z · wrong stages) — verified `ScenarioChecks.cs`, `NavalClasses.cs:13-20` | all — STATUS, the ring is one implementation, carved ring edge in §12, `TileVersion` table not a key bit, `DomainNavmeshFactory` in B5 only, CE-5099 deferred, B8b no longer a dependency, the replay label, `HasMeshAt`, fords blocked, the 12 m cliff, the open rule by draught + horizontal clearance, B1's sea-polygon rule, file homes, the room predicate retired by B6, B0/B3/B4/B6/B7 sub-items made specific, §2/§4 diagrams completed (deferred edges dashed), §18 the decisions still the user's |
| 5 | the user's D9 question | the fixed 300 × 300 count was a SAFETY rule (rebase, never resize — copies share the memory), not a performance one ⇒ allocate the maximum once and rebase inside it | D9 decided (R-5076): §15.3 B8b rewritten to the grown dense grid; CE-5099, §1, §2, §4, §8, §17, §18 follow |
| 6 | the user's question on roads in coarse towns | ⛔ the built-up area closed to wheels would have closed the STREETS inside it ⇒ access / egress legs to a coarse town's road would fail | streets stamped open after the built-up area (§16); two scenarios; the hamlet gets a street (B0) |

## 11. The navigation core *(pass 2 measured, pass 3 REVISED after review 2a — 23 findings)*

### 11.1 The water route (B1)

**Measured on `sparse-sea-mini`'s real 50 m heights** (a Python prototype: the algorithm and its numbers, not its speed):

| class | route south → harbour approach | expanded |
|---|---|---|
| deep ship (11 m draught, 43 m beam) — ⚠ the C# run expanded 6 364 cells where Python expanded 13 644 for the same route: the C# search forbids diagonal corner-cutting and uses float costs | **17.08 km** (straight 16.50), round the island and the shoal | 13 644 of 160 801 cells |
| small craft (1.5 m) | 17.04 km, round the 3 m shoal too | 13 057 |
| swimmer | 17.00 km | 12 245 |

| the spec | value |
|---|---|
| ⭐ the OPEN rule — the same as the boats' layers, used by BOTH domains | open ⇔ the cell's shallowest depth ≥ the HULL's own draught; then ERODE ⌈clearance / cell⌉ cells, where clearance is the class's HORIZONTAL bank distance (`NavalClasses.SmallCraftClearanceM` 2.5 m, `ShipClearanceM` 6 m — `NavalClasses.cs:13-20`) · `WaterRoute.Plan` takes a DRAUGHT and a clearance, not a layer. There are two classes today (1.5 m, 4 m); the swimmer (draught 0.3 m, clearance 0.5 m) and the deep ship (D7) are added as constants in `NavalClasses`, the one home. ⛔ Pass 2's "draught + 2 m" is dropped |
| home | `FDP/Toolkits/Fdp.Toolkits/Navigation/` (beside `NavalClasses`, `CornerRounding`, `JumpLinks`): `WaterGrid.cs`, `WaterRoute.cs`, `WaterRouteScratch.cs` |
| cell | 50 m (a design value; ≥ the widest half beam) |
| storage | `short` shallowest depth in decimetres per cell, ANDed with the `SeaMask` (B7): 320 KB at 20 km, 1.3 MB at 40 km |
| ⭐ inside an inset | ⭐ B1 (today's single terrain): a cell is open ⇔ it lies inside a `TerrainWater` SEA polygon (no `SeaMask` yet) · from B7: every cell inside an inset that CARRIES a boats' layer is CLOSED except its water-portal cells (a 50 m cell cannot hold a breakwater or a quay). ⚠ The "a terrain with no insets is ONE inset" rule does NOT close the water route on `sparse-sea-tiny`: that inset carries no portal set until B7 |
| search | A*, 8-connected, octile heuristic, no diagonal between two closed orthogonal neighbours, ties broken by cell index (deterministic everywhere). ⭐ **Measured in C# `2026-12-24`** (a scratch benchmark on sea-mini's 401 × 401 grid, deep-ship class, generation-stamped arrays + `PriorityQueue`): **1.56 ms per 17 km route, 6 364 cells expanded, 0 B allocated per route** in the steady state — at 40 km (4 × the cells) expect ~6 ms per worst-case route, planned once per order. ⭐ Buffers in a SCRATCH object the CALLER owns (the `RoutePlanner` pattern), checked against the grid it was sized for: about 7.7 MB at 40 km, re-sized on a terrain change. ⛔ not `[ThreadStatic]` (every thread that ever asked would hold 7.7 MB) |
| shape | cell path → string-pulled by a SUPERCOVER walk over open cells (⛔ not Bresenham, which clips corners) → `AirRoute.Compile` with a ROOM predicate the caller supplies (the `WaterGrid` open test). Today `CornerRounding.HasRoom` (private, `CornerRounding.cs:167`) asks the navmesh, which is absent at sea, and compares the snap against `OnMeshTolerance`, so a snap to a 50 m cell centre fails ⇒ the predicate is an open-cell test, not a snap. ⭐ B6 RETIRES the predicate: the domain provider's water domain answers `ProjectToNavmesh` itself (one implementation) |
| start or goal off the grid | snap to the nearest open cell within 3 cells, else NO ROUTE (the order fails with the reason) |
| the swimmers (backend S-5) | ⭐ one sentence in BOTH designs: S-5 calls `WaterRoute.Plan(start, bandEntry, Swimmer)` for the leg to its band's entry point; the band plan (backend S-1…S-3) takes the rest. ⛔ no second open-sea planner |
| ships' detours (backend `OpenWaterSteer`, §8.2 ⑤) | a candidate corner and its leg are tested against `WaterGrid.Open` for the mover's class: a NOTE to backend |
| the editor | builds the grid too (OS-R4's authored-route warning) |

### 11.2 `DomainNavmeshProvider` (B6, D1) — the rule per method

⭐ **The fine mesh reaches into the ring.** It is baked over the tiles of (inset ⊕ ring), and over the ring it is baked on the composed ground (pass-3 fix: a portal must lie on both meshes). A point's DOMAIN is:
- an inset, when it is inside the inset's rect;
- ring, when it is in the ring (both meshes exist there);
- outer, otherwise;
- for Naval and Ship masks outside the boats' layers: the WATER domain.

| method | rule |
|---|---|
| `IsWalkable`, `ProjectToNavmesh`, ⭐ `ProjectNear` (radius KEPT — `RoutePlanner.cs:169`, `PathfindingSolverSystem.cs:273-275`, `NavalMotion.cs:517-524` rely on its wide search) | the point's domain; in a ring: fine, then outer · water domain: the nearest open `WaterGrid` cell |
| `SampleNavmeshPoints` | inset: as today · outer: a lattice (spacing min(radius / 3, 25 m)), strided evenly over the disc (⛔ not raster order: the span truncates to the southern rows), Z from `GroundHeightOf` · the two are unioned when the radius crosses a ring |
| `PathExists`, `PathCost`, `PathCosts` | one domain ⇒ that mesh · across ⇒ the portal rule below; COMPLETE-only · water domain ⇒ `WaterRoute` |
| `PlanPath` | as above; ⭐ when no complete route exists, PARTIAL = the outer leg to the best portal + the fine leg's partial (VG-5 `RoutePlanner.cs:161-184` and the naval leg chaining `NavalMotion.cs:549-559` rely on partials) |
| `TileVersion`, ⭐ `QueryVersion` | ⭐ `INavmeshTileVersions` gets a per-domain table (`TileVersion(domain, x, z)`); `CrossesChangedTile` samples each path segment on ITS domain's grid (`NavigationExecutionSystem.cs:161-181` assumes one `TileMetres`) · `QueryVersion` changes when EITHER mesh changes · ⛔ no "namespace bit" (tileX fills the key's high word) |
| `DebugMesh` | the outer's polygons concatenated into the same layer's mesh |
| `HasBakedMesh` | ⭐ per domain: `HasMeshAt(point, mask)`. Today it is true as soon as ANY mesh is published (`SwitchableNavmeshProvider.cs:31`) |

**Portals** — built at every publish, in a sorted stable order (the bake is parallel). Two kinds:
- (a) each road edge crossing the ring, at the ring's middle;
- (b) samples every 100 m along the ring's middle that snap onto both meshes within ONE outer cell in XY, with Z from `GroundHeightOf`. ⛔ Not a 1 m height test: the outer mesh is off by 2.5 m at p95, §9d G5.

A ring with no portal gives a load WARNING.

**Choosing one — ⭐ two searches, not eight** (review 2a #7):
1. One `PathCosts` (Dijkstra one-to-many) from A over ALL portals, on A's mesh.
2. One from G over all portals, on G's mesh.
3. Pick the portal with the least sum.
4. Then two `PlanPath` legs.

A per-scratch LAST-PAIR cache makes `RoutePlanner`'s `PathCost`-then-`PlanPath` cost once.

⭐ **Stateless** — no hysteresis field, no joint mark. A start or goal inside a ring is on both meshes, so a re-plan from the ring plans straight on the other domain's mesh. No portal is chosen, so nothing can oscillate. ⛔ That drops a new `TraversalKind`: `OffMeshLinkDetectionSystem.cs:106` breaks on any non-man crossing, and backend ruled out new kinds (Swimmers §8.1).

An outer route whose line crosses an inset: the outer mesh alone, AND the entry × exit portal pair through it (one more `PathCosts` each way); the cheaper wins.

**Caps** — ⭐ corrected. The binding limit is `MaxPath = 256` POLYGONS (`DotRecastNavmeshProvider.cs:205`), and a 30 km outer route crosses ~3 000. So the OUTER provider is built with its own `MaxPath` (4 096) and its own waypoint cap. `PlanPathTimed`'s silent `Math.Min` truncation (`:765`) is reported as PARTIAL, never as a short success. `RoutePlanner`'s 128 slots become the caller's buffer length, checked.

**The neighbours the wrapper touches:**
- ⭐ `UnderFireSight.RegisterCostBuilder`'s slot becomes (domain, layer). Today the outer provider's registration would REPLACE the fine mesh's (`DotRecastNavmeshProvider.cs:320`, `UnderFireSight.cs:155`).
- ⭐ One `DomainNavmeshFactory : IIncrementalNavmeshFactory` owns the fine and the outer inner factories. It routes each dirty rect to the domain(s) it touches and carries a combined serial. Today one factory keeps one `_previousKeys` / `BakeSerial` (`RecastNavmeshFactory.cs:165,202,243`), so the two bakes would overwrite each other. A dirty rect outside the insets does not rebake the outer (craters stay analytic there, D2).

## 12. The import schema *(B4, proposed by review 2b, adopted)*

**The input set — one set; the features are world-wide.** `manifest.json` gains:

`"layout": {"outer": {"bounds": […], "cellM": 20, "heights": "outer/heights"}, "ringM": 100, "insets": [{"name": "village", "bounds": […], "cellM": 1, "heights": "insets/village/heights"}]}`

- This retires the synth's side file `insets.json` (one producer per fact).
- `InputSetLayout` gains `OuterHeights` and `InsetHeights(name)`; `heights/` is required only when there is no layout.
- Buildings, roads, water, woods, trees, walls, ground and bridges stay single.

New `InputSetChecks`:
- every inset lies inside the outer;
- each inset's heights cover its bounds ⊕ `ringM`;
- no two rings overlap (nearby insets are MERGED by the author);
- ⭐ every heights file is ≤ 64 M posts. That makes the `opensea` failure impossible by construction: `HeightStage.Resample` reads the WHOLE source into one `float[]`.

**The imported terrain:**
- Top-level stores `<n>.outer.heights` and `<n>.<inset>.heights`, each header carrying its own origin and cell. They sit at the top level because `TerrainResidency.LatestWriteTime` scans only the top folder.
- The world file's `hrot` block (D4): `{schemaVersion: 2, bounds: [outer], ringM: 100, outer: {heightGrid, seaLevel?}, insets: [{name, heightGrid}]}`.
- ⛔ No `rect`: an inset's rect IS its store's extent.
- The bumped `CurrentSchemaVersion` makes old builds refuse a sparse terrain loudly.

| per inset (each on its own `PostGrid`) | once, world-wide |
|---|---|
| resample → corridors → pads → entrance steps → water bed → store | the net (copied) · the road graph · buildings whose footprint + pad skirt (≥ 4 m) lies inside an inset (the rest are counted in `ImportReport` and become a built-up AREA, G9) · woods and trees (one clustering, polygons whole) · water polygons (whole) · decks (D8) · the net's re-elevation and deck heights through a COMPOSED sampler built from the written stores by B2's `TerrainWorld` code (the runtime's own function) |

**Nothing is split at an inset edge.**
- A corridor carves only the posts inside the rect.
- The bed carve uses the WHOLE polygon (distance to its shore), so the depth is continuous across the edge.
- Outer posts inside a water body are clamped to ≤ `level − depth`, except road posts (a ford). Otherwise a 30 m river on 20 m posts reads as dry ground that is "in water".

**The outer's posts:**
- under an inset: point samples of the CARVED fine grid;
- in the ring: `lerp(carved fine grid at T = 0 → outer source at T = 1, t)` (carved at the edge, so a road corridor or river bed crossing it leaves no step — §15.1);
- beyond: the outer source, by box-mean when the source is finer than cellM / 2 (⛔ `TerrainHeightGrid.Resample` is bilinear).

**A coastal inset:** the importer traces the inset's sea as a world-file POLYGON (fine posts below the level, connected to the edge's sea). That keeps the inset's polygon readers exact; a 50 m `SeaMask` would mark a quay as sea.

**The navmesh prefill:** unchanged code. `NavmeshPrefill.Bake` calls the same factory a load does, and that factory is the `DomainNavmeshFactory` (§11.2), so `navtiles/` holds both domains by construction.

## 13. Drawing and export *(B3, CE-5103 — the lanes that own each file)*

| consumer | today | after | lane |
|---|---|---|---|
| Map3D ✅ built `2026-12-25` (§13.1, §20) | `TerrainChunkLayout` / `TerrainChunks3D` = ONE dense grid (`TerrainChunks3D.cs:71-80`) | `ITerrainChunkedGeometry` exposes a LIST of chunk sets: one per inset at its cell, one for the outer at its cell (20 m ⇒ `CellsPerChunk` 13). Outer chunks skip cells under rect ⊕ collar. Each inset's collar is the apron collar (`ApronLatticeOf(…, c: outer cell)`), and `BuildOutside` moves beyond the outer | `TerrainWorldMesh(.Chunks)`, `TerrainWorldQuery`: terrain · `TerrainChunks3D`, `TerrainLayer3D`: ui |
| 2-D relief | `ReliefSource.From(terrain.Height)`, one texture | a list (rect, source): the outer first, each inset over it, contours traced per source. The ring is in the outer store, so contours do not jump | ui |
| IG export (✅ as built below) | `GroundExport` dense over the bounds | one core per inset, plus `outer.heights` at its cell with posts inside any collar skipped (generalise `IsSkipped`), and the band beyond the outer · `ground.json` schemaVersion 2: `parts: [{name, kind: inset/outer/band, file, origin, cell, cols, rows, over, collar}]` — ⭐ FROZEN `2026-12-24` with unreal-ig's two fields (NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer, branch `unreal-ig-zones`): `over` = the part it is drawn over, `collar` = `[minX, minY, maxX, maxY]` on the `over` part's lattice (`ApronLatticeOf`'s rule: the rect + 20 m, out to that lattice) — the skipped-post ranges become optional; the input set guarantees an inset's corner on its own lattice and the outer's cell a whole multiple of the inset's (`InputSetChecks`) | `GroundExport`: terrain · the `ground.json` reader: unreal-ig (a NOTE) |
| editor ground tools | `ctx.Base.Height` | `GroundEffect.CoarseGridWarning(InsetAt(p)?.Cell ?? outer.Cell)` (exists, G-37): D2's refusal shows AT THE CURSOR while drawing | ui |

### 13.1 Map3D — the CHUNK SETS *(CE-5103, ui; the classes and one frame; as built in §20 "CE-5103 Map3D")*

**INVENTORY** (`scripts/cbm.sh`, `2026-12-25`; coverage not checkable through the CLI): `search_graph name_pattern=".*Chunk.*" label=Class` → 27, the terrain ones
`TerrainWorldMesh.Chunks`, `TerrainChunks3D`, `ChunkPickGrids`, `TerrainChunkLayout` (+ test classes); `label=Interface` `.*(Chunk|Inset|OuterGround|Apron).*` → 1 terrain
interface, `ITerrainChunkedGeometry`; `.*(ChunkSet|SetChunks|InsetChunk|OuterChunk).*` → 0. ⇒ nothing to reuse but these four; the set is a new INDEX on them, not a new class family.

```mermaid
classDiagram
  class ITerrainChunkedGeometry {
    <<existing · World/ITerrainRenderGeometry.cs>>
    +Chunks TerrainChunkLayout
    +BuildChunk(cx, cy, level, part, damage)
    +BuildOutside()
    +Damage object
    +ChunksTouchedBy(before, after, into)
    +ChunkSetCount int = 1  «new, default»
    +ChunkSet(i) ITerrainChunkedGeometry = this  «new, default»
  }
  class TerrainWorldQuery {
    <<existing · Terrain/TerrainWorldQuery.cs>>
    set 0 = itself
  }
  class SetView {
    <<new, nested in TerrainWorldQuery>>
    one set of a sparse world
  }
  class ChunkSets {
    <<new, nested in TerrainWorldMesh.Chunks.cs>>
    +Sets Chunks[]
    +OwnerOf(point) int
  }
  class Chunks {
    <<existing, now per set>>
    +Layout TerrainChunkLayout
    +Ground layout
    +Skipped(c, r) bool  «outer only»
    +Prisms, Walkables, Water lists
  }
  class TerrainChunks3D {
    <<existing · Vis3D/TerrainChunks3D.cs, one per set>>
  }
  class TerrainChunkSets3D {
    <<new · Vis3D/TerrainChunks3D.cs>>
    +Sets TerrainChunks3D[]
    +Budget ChunkBuildBudget
  }
  class ChunkBuildBudget {
    <<new>>
    in flight · upload bytes · fine bytes
  }
  class TerrainLayer3D { <<existing>> }
  class TerrainPicker { <<existing · Vis3D/Picking.cs>> }
  class ChunkPickGrids { <<existing, one per set>> }
  ITerrainChunkedGeometry <|.. TerrainWorldQuery
  ITerrainChunkedGeometry <|.. SetView
  TerrainWorldQuery "1" *-- "0..n" SetView
  ChunkSets "1" *-- "1..n" Chunks
  TerrainLayer3D --> TerrainChunkSets3D
  TerrainChunkSets3D "1" *-- "1..n" TerrainChunks3D
  TerrainChunkSets3D --> ChunkBuildBudget
  TerrainChunks3D --> ChunkBuildBudget
  TerrainPicker "1" *-- "1..n" ChunkPickGrids
```
*What the picture shows that prose hid:* the interface grows by two DEFAULT members only, so every implementation and test double keeps compiling and a one-grid
terrain has exactly one set, the query itself (`ChunkSet(0) == this`) — bit-identical by construction. The per-set objects (`SetView`, `Chunks`, `TerrainChunks3D`,
`ChunkPickGrids`) are the EXISTING single-set types, multiplied; only the composite and the shared budget are new.

```mermaid
sequenceDiagram
  participant F as frame (Map3D)
  participant L as TerrainLayer3D
  participant S as TerrainChunkSets3D
  participant B as ChunkBuildBudget
  participant C as TerrainChunks3D (set i)
  participant W as worker
  F->>L: Draw3D
  L->>S: For(geometry) — same identity: SetDamage per set
  L->>S: Pump
  S->>B: BeginFrame (upload bytes = 0)
  loop every set i, starting at frame mod sets
    S->>C: PumpCore — land builds while B has upload bytes
    C->>B: Start only while B.InFlight below the cap
    C-->>W: BuildChunk(set i) / BuildOutside(set i)
  end
  S->>C: Draw per set — cull, LOD, draw finest built
  S->>F: TerrainDrawStats (sums)
```
*What the picture shows that prose hid:* the cap on builds and on uploads is ONE budget across the sets, so three sets do not triple the worker load or the
frame's upload — and no set starves, because the walk starts at a rotating set.

| piece | rule |
|---|---|
| the sets | insets `0..n-1` (layout = `GroundLayouts[i]`, its own cell, `CellsPerChunk = round(256 / cell)`, its levels), then the OUTER (layout = the outer grid's cells; 20 m ⇒ 13, one level) |
| the outer's skip | outer cells under each inset's COLLAR rectangle: `ApronLatticeOf(inset layout − outer origin, 0, outer cell)` — the layout + 20 m out to the outer's lattice |
| the collar | inset `i`'s `BuildOutside`: the apron's zip (one code path with `BuildApron`) from its fine edge to that lattice rectangle — no coarse grid; ⇒ no crack, no overlap. Drawn as plain ground (§20: not tagged `apron`) |
| beyond | the OUTER's `BuildOutside`: the apron round the outer grid (the SUMO field as before) |
| skirts | an inset hangs its skirt on its OUTER edges too (its coarse levels meet the fine collar); the outer hangs none along skipped cells |
| objects | ONE owner set per box centre: the first inset whose layout holds it, else the outer — prisms, walkables, water, trees, craters, damage pieces; `ChunksTouchedBy` / `ChunksOfBuilding` per set |
| water ⭐ CE-6646 | a water polygon belongs to ONE set (its centre's), but is filed in EVERY chunk of that set its box meets; each chunk draws the polygon's triangles clipped to its own rectangle (`AppendWaterClipped`; a border chunk's outward side is infinite). The OUTER sea (no polygon, CE-5098) is drawn by the outer set per 8 × 8-cell block (`AppendOuterSea`). ⛔ Was: filed whole under the chunk of its box centre ⇒ a sea polygon kilometres wide was drawn only while that ONE chunk was in view (📐 `sparse-sea-mini`: two 10 × 20 km halves, their chunks 8 km south of the harbour — the harbour showed its seabed) |
| picking | one `ChunkPickGrids` per set; a pick walks them all and keeps the nearest |
| 0 B | the set walk is index loops over arrays sized when the terrain changes |

⛔ **SUPERSEDED `2026-12-25` — zones' first build of the drawing half** (`2eaf040fc`, merged on `zones` at `8c4350ddd8`). CE-5103's Map3D half was built twice in parallel;
at `ui`'s merge of `zones` (`1e9606bb1`, [NOTE zones → ui](../../blueprints/batches/NOTE_Zones_To_Ui_Two_CE5103_Drawings.md)) ui's build (§13.1 above) was kept for every
drawing file and zones' was dropped (ruling 9: one implementation). From zones' build the OUTER-SEA drawing per block was ported into ui's (`AppendOuterSea`); its 64
builds in flight during a sparse terrain's first coarse build were measured against ui's shared budget on `bigland` (§20 "CE-5103 Map3D"). Its rail
`TheTerrainChunksTests.CE5103_ASparseTerrain…` was dropped, its one assertion ui's lacked (straight down from 3 500 m across an inset's edge) ported into
`SparseTerrainMap3DFrameRail`. Its as-built table, for the record:

> **As built — the DRAWING half (`2026-12-25`, CE-5103, zones; cross-lane: `Vis3D` is ui's):**
>
> | consumer | built | ⚠ deviation from the table above |
> |---|---|---|
> | Map3D | `ITerrainChunkedGeometry.ChunkSets` (null = one set): a sparse terrain is the OUTER set, then one per inset on `GroundLayouts` (inset ⊕ ring). `TerrainLayer3D` draws one `TerrainChunks3D` per set; the picker one index per set. A one-grid terrain has exactly today's one set | outer chunks are 64 cells (1.28 km), not 13 (20 m × 13 would be ~24 000 chunks on 40 km); its levels go to 160 m cells. A coarse block the collar cuts is drawn at full cells and skirted; the collar skirts its outer line |
> | collar / apron | an inset set's "outside" is its collar (`BuildSetOutside`, the apron's `Zip` to the outer lattice); the apron goes round the OUTER, lattice 8 outer cells | — |
> | outer sea (CE-5098, no polygon) | flat water at its level per 8 × 8 outer-cell block it reaches (the soup already cuts the ground under it) | not designed |
> | whole drawn mesh | `BuildDrawn` on a sparse terrain = outer only, one WARN (nothing in the map asks) | — |
> | load | while a sparse terrain's coarse picture builds, up to 64 builds are in flight (`SparseCoarseInFlight`): 📐 40 km land, the load's "3-D map built" 74 s → 10 s (the builds themselves ~0.6 s of CPU) | not designed |
> | 2-D relief | already built by ui (`ReliefParts`: the outer, then each inset) before this task | — |
> | not built | IG export v2 · editor ground tools · the whole-soup `GroundExport` for a sparse terrain | — |
>
> Rail `TheTerrainChunksTests.CE5103_ASparseTerrain_IsThreeChunkSets_WithNoGapAcrossAnInsetsEdge` (Xvfb; red-proved: no collar ⇒ sky along the edge).
> 📐 Cluster tier (`--mode all`, 4 cores): `sp-two-insets-stand` passes; `sp-big-land-town-to-town` loads in 22.5 s with the 3-D map and no crash; its peak is 4.4 GB for ALL nodes of the one process (R-5079's 4 GB is per node).

**As built — the IG EXPORT (`2026-12-25`, CE-5094 / CE-5103, zones).** `GroundExport.Parts` (Fdp.Toolkits) + `PartsManifest`; the verb writes them when the terrain has insets; a terrain without keeps v1 byte for byte.

```mermaid
classDiagram
    class GroundExport { <<existing>> Core() · Band() v1 · Parts(world, bandCell, extent) · PartsManifest(world, parts, commit) }
    class SparsePart { <<new>> Name · Kind · File · Origin · Cell · Cols · Rows · Over · Collar · Write(stream) }
    class TerrainHeightGrid { <<existing>> WriteStore(stream) }
    GroundExport --> SparsePart : inset(s), outer, band
    SparsePart --> TerrainHeightGrid : inset.Height, outer.Grid (the compiled posts, no resampling)
```

| rule | as built |
|---|---|
| parts | one per inset (its rect's posts), `outer` (the outer store's posts, none skipped — the reader sinks them), `band`; `over` + `collar` on inset and outer |
| frame | the compiled terrain's (south-west corner): the grids' own origins |
| band cell | default = the outer's cell (20 m land-mini, 50 m sea-mini); `--band-cell` must divide the outer's |
| lattice check | refused unless: each inset's origin on its own lattice · the outer's cell a multiple of every inset's · the outer's origin on its lattice · the band's cell divides the outer's |
| ⚠ the seam | between an inset's edge and the outer cell beyond it HROT's ground is its blend; the parts meet there on the outer's posts only, so a drawn collar can differ from HROT's ground between posts |

Rails: `SparseGroundExportTests` (`sparse-land-mini`, `sparse-sea-mini`; judged from the written files; red-proved with an inset origin one cell off).

## 14. Load and the cluster *(B3)*

**📐 Measured `2026-12-25` (zones, CE-5103 proof; 4 cores, `--mode all`):**

| load | `opensea-sparse` | `bigland` |
|---|---|---|
| warm bake stamp (CE-5120) | navmesh 2.7 s · load 16.6 s | navmesh 1.8 s · load 20.3 s |
| stale stamp = the FIRST load after `Fdp.Core` / `Fdp.Toolkits` / the Recast toolkit changed (their MVIDs are in the key) | ⛔ 458 s in the editor tier (all 43 936 tiles gathered from the tile cache, 0 baked) · ⛔ cluster tier fails: the load request has a fixed 30 s cap (`DebugApiHost.ScenarioReadyTimeoutSeconds`) | 62.8 s |
| peak memory, the whole cluster in one process | 4.45 GB | 4.5 GB |

The gather that finishes writes a new stamp (machine cache), so the next load is warm. ⚠ A cluster run killed at the cap writes none.


- Insets and the outer load WHOLE in `TerrainLoadStep` through `TerrainResidency.Prepare`, on every ECS node: the world is universal (load design §4.1a).
  - 40 km: an outer at 20 m ≈ 16 MB; each 2 × 2 km inset at 1 m ≈ 16 MB. ⛔ Today's dense grid is 6.4 GB.
  - The navmesh and the water grid load only where a factory is attached. ⭐ The naval planner (`NavalPlanner.Ensure`, `NavalMotion.cs:483`) runs wherever `NavalMotionSystem` runs. ⏳ B1 ② states, with a rail, that every host running `NavalMotionSystem` attaches a navmesh factory (measured, not assumed). Where `WaterGrid == null`, a boat order out at sea answers NO ROUTE with the reason, never a straight line.
- The zone 2PC (`AnnouncingZoneTileLoader`) stays the stub. Its "terrain is resident" postcondition is true because every inset is resident.
- Fidelity zones (S5) are a lookup (`InsetAt`), not `TerrainZone` entities. Nothing new is recorded or replicated.
- A late joiner runs the same chain.
- A replay opens the recorded content hash, which covers every store (`TerrainContentHash.OfTerrain` is recursive), and bakes like a live open (§4 caption).

## 15. The sight trace, the bulge and the grids *(pass 4, review 3a — proposals adopted; verified `TerrainHeightGrid.cs:220`, `LocalGridBuilderSystem.cs:173`)*

### 15.1 The composed `GroundCrosses` (B2)

⛔ **"Walk each inset, then the outer" with today's `Crosses` is a trap.**
- `Crosses` treats an end under the ground as malformed and answers NO crossing (`TerrainHeightGrid.cs:220`).
- `Sample` clamps outside the grid (`:157-158`).
- ⇒ A ray that enters a hill exactly at a grid boundary would be missed.

| piece | rule |
|---|---|
| ⭐ fast path | `Outer == null` ⇒ today's code untouched (`TerrainWorld.cs:1068-1081`) — the only way shipped terrains stay BIT-exact |
| the split | Liang–Barsky-clip the ray's XY shadow to each inset rect (≤ `MaxInsets` = 16; rects and rings are disjoint by the §12 check); intervals in a `stackalloc` span, sorted, ties by inset index (deterministic); the gaps go to the outer; past the outer: ⭐ UNTRACED (`BeyondGround` is scenery — said, not implied) |
| one new walk | `TerrainHeightGrid.CrossesRange(a, d, tA, tB, K, wholeCrest, ref t, ref crest)`: the existing Amanatides–Woo loop seeded from [tA, tB] ∩ the grid, triangle tests on the FULL ray (numbers match whole-ray tests), no end check inside it |
| ends and piece boundaries | both true ends checked once against `GroundHeightAt(p, doors)`; at every interior piece boundary T, a line under the composed ground there IS a crossing at T (the crater trace's own rule, `GroundDamage.cs:404`) |
| the seam band | marched against `GroundHeightOf` at 1 m (≤ 30 samples) ⇒ the trace and `InEarth` agree by construction · ⭐ the ring's T = 0 posts come from the CARVED fine grid (§12 corrected: an uncarved ring post at the edge left a step the depth of a road corridor or river bed) |
| doors / views | per inset `doors != null ? inset.BareHeight ?? inset.Height : inset.Height`; the outer has one grid and no crater cache (D2) |
| craters, buried | their plain pieces call the composed walk instead of `world.SimHeight.Crosses` (`GroundDamage.cs:412`, `TerrainWorld.cs:1139`) ⇒ ⭐ `SimHeight` and `BareGroundHeightAt` join `Height` in B3's `[Obsolete(error)]` list |
| ⭐ one outer code path | flat and SUMO-lattice outer sources become a `TerrainHeightGrid` WHEN ATTACHED ⇒ one trace path, and the "runtime ring" of §2.1 is baked at attach (no second ring implementation) |
| cost | a 30 km ray over a 20 m outer ≈ 1 500 cell steps with the block-max skip — a few µs; 0 B |

Rails: `Outer == null` gives 10⁵ random rays bit-identical on every shipped terrain · the composed trace vs a 0.25 m brute-force march over `GroundHeightAt` · a ray entering a hill exactly at an inset edge crosses · a crater on the outer with a ridge behind still blocks · 0 B over 1 000 calls · a 30 km timing rail.

### 15.2 The bulge (B9)

The drop is K = L_xy² / (2 R_eff), with R_eff = 8.5e6 m. Each corner the walk tests is raised by K·T(1−T), where T is the point's projection on the segment (the error within a cell is cell² / 8R, 6 µm at 20 m).

| piece | rule |
|---|---|
| ⭐ cutoff | the bulge applies only when L² / 8R ≥ 1 cm, i.e. **L ≥ 825 m**; shorter queries run the old code exactly (ladder links, prone clearance, EQS cover, area-effect shadows and per-tick ballistic steps stay bit-identical) |
| the block-max skip | compare `lineLow − margin` with `blockMax + K·max T(1−T)` over the cell's T range, widened by the cell diagonal / L. ⚠ The walk's `tIn` / `tMax` are in the CLIPPED parameter: map them to the segment's T first (`:244-262`) · only the yes/no form skips |
| no grid / off grid | closed form over a plane h0: f(T) = zA + T·Δz − h0 − K·T(1−T) is convex; first crossing = the smaller root of K·T² + (Δz − K)·T + (zA − h0) = 0; crest at T* = (K − Δz) / 2K · ~20 flops |
| ⭐⭐ the SEA is the horizon | ⛔ over water the ground is the SEABED (−15 m basin, the outer's depths): an 18 km bulge of 4.8 m never lifts it, and `sp-hull-down` would fail ⇒ per post `max(z, SeaLevel)` where `SeaMask` is set (masked, not global, for the polder case); beyond the outer the sea plane when the outer has a sea, else the edge plane ⇒ ⭐ **B9 depends on B7 for its TRACE**, not only its scenarios |
| "subtract the bulge from the target" | ⛔ not equivalent: lowering the target by K lowers the line by K·T, not K·T(1−T) ⇒ it over-occludes by up to 19 m near an 18 km target, and pushes the target end under the ground (the malformed-end rule then says NO crossing) |
| sees ⇒ can shoot | sight (`SegmentBlocked`, `QuerySight` `:1184`, `:1380`, the `ILosStrategy` path, `RadioLink`), fire (`FireCrossings` `:1559`) and `UnderFireSight.cs:58` all pass through `GroundCrosses` with the same bulge and cutoff. Rail: `SegmentBlocked` == (a `FireCrossings` ground crossing) on long lines |
| goldens | `UnderFireSight`'s cells beyond 825 m move — listed in the commit |

⭐ `sp-radar-horizon` pinned: a 50 m flier's horizon is √(2R·50) = 29.2 km, so it is hidden at 40 km only when the antenna is ≤ 6.9 m ⇒ **antenna 5 m**.

### 15.3 The grids (B8a, B8b)

**B8a — `VisionBroadphase` (build now).**
- At `Rebuild`, also fill a reused `long[]` of the occupied keys, sorted ROW-MAJOR: `((long)y << 32) | (uint)(x ^ int.MinValue)`. The existing `Key` puts x high, `:219`.
- `Select` does one binary search per row, then scans the row.
- A 30 km query costs ~20 µs instead of 7.7 ms, and ⭐ the candidate order equals today's box walk, so no golden moves (CE-5101's "goldens listed" is dropped).

**B8b — the GROWN DENSE `SpatialHashGrid` (D9, decided `2026-12-24`, R-5076).** 🔒 User: *"rewrite D9 to the grown dense grid"* — after asking *"why keeping fixed 300x300 cell count and not doing both (increase cell size AND increase cell count based on terrain size?)"*.

⭐ **Why the count was fixed** (`DESIGN_Terrain_World.md` §4.4; `SpatialHashGrid.Rebase`, `SpatialHashGrid.cs:100-111`):
- the arrays are allocated at composition, before any terrain is known;
- the copies handed out then (the system field, the singleton, the SoD snapshot, the perception copies) share that memory;
- ⇒ a terrain may only REBASE, never resize.

That is a safety rule, not a performance one, and the grown grid keeps it: it allocates the MAXIMUM once and rebases inside it.

| piece | rule |
|---|---|
| allocation | ONCE at composition: `GridHead` for a capped side, e.g. 2048 × 2048 = 4 M cells = 16 MB per grid (the collider and the perception grid: 32 MB per node) — the cap is ⓪'s measured choice |
| fit | `SpatialGridFit` picks the cell = max(5 m, extent / side); the USED width and height move into the shared `Geometry` block beside origin and cell (today they are per-copy fields) ⇒ every copy reads the live size |
| clear | a TOUCHED-cell list in shared native memory: `Clear` resets only the heads written since the last clear ⇒ cost ∝ bodies (today every head, every frame: `SpatialHashGrid.cs:117`) |
| wide queries | `QueryNeighbors` / `QuerySegment` walk the occupied (touched) list when the box holds more cells than it — a 2 km hearing radius at 20 m is 40 000 cells |
| readers by cell index | `VisionBroadphase.cs:138,168`, `SpatialGridGizmo.cs:78`, `HeadlessCarKinemApp` read the used size from `Geometry` |
| unchanged | direct indexing (the 1.21 µs path, §9d M-3), the raster result ORDER (no golden moves), the struct API, no rehash and no second table — nothing is ever reallocated, so the by-value copies stay safe by construction |

| terrain | the fixed count (today) | grown, capped at 2048² |
|---|---|---|
| small showcase maps ≤ 1.5 km | 5 m | 5 m (unchanged) |
| `sparse-land-mini` 8 km | ≈ 28 m | ≈ 5 m |
| `opensea` 40 km | 133 m | ≈ 20 m |

⓪ **The measurement that picks the cap:** the CE-2408 stress world at 5 m, 20 m and 133 m cells:
- `QuerySegment` µs and candidates per round;
- `LocalGridBuilder` ms per tick;
- `SpatialHashSystem` ms per frame;
- the touched-cell clear and the wide-query switch.

⭐ The sparse hash grid (pass 4's layout) is kept ON FILE only, for the case where 20 m cells measure too coarse at 40 km.

## 16. The outer bake *(B5, pass 4 — review 3b's proposal adopted; verified `DotRecastNavmeshProvider.cs:467-476`, `RecastNavmeshBaker.cs:445-448`; ⚠ DotRecast's `RcConfig` unit conversion is unverified: DotRecast's source is not on this VM)*

**The settings** — one `NavmeshBakeSettings` record per mesh. It carries EVERY recipe constant: cells, tile, agent radius, slope, climb, region areas, edge length, which layers get links, the link radius. The whole record goes into the tile HASH, so a cache hit can never serve a tile baked with other settings. ⭐ The defaults reproduce today's keys exactly (a rail). Today `MinRegionM2 = 2·2·0.3²`, the link radius 0.4 m and `CheckTileMetres` are pinned to the fine cells (`:548`, `:672`, `:737`).

| | outer Infantry | outer Vehicle |
|---|---|---|
| cell / ch | 10 m / 0.2 m (M-1) | same |
| tile | 1 200 m (120 cells; 50 fine tiles; a multiple of 0.3 and 0.15) | same |
| ⭐ agent radius | **0** — Recast erodes ⌈r / cs⌉ cells, so even 0.3 m eats 10 m of every bank (half of M-1's lost bridge) | 0 |
| slope / climb | 46° / cs·tan = 10.4 m, plus the STEEP mask (below) | 20° / 3.6 m, plus a vehicle-closed 20–46° area |
| links | on, radius 15 m (≈ 1.5 cs) | on, 15 m |
| `MaxPath` | 4 096 (§11.2) | same |
| edge length | **100 m** (counted in whole cells: 12 m = one cell, 7× the polygons — B5 ③ measurement) | same |

**The soup** — `OuterTileTriangles : ITileTriangles`, a sibling of `TerrainTileTriangles` (`TileTriangles.cs:93`), built by `TerrainWorldMesh.BuildOuterRegion`:
- the outer posts at their own cell (the ring already baked in);
- ⭐ cells CUT under each inset's INTERIOR, keeping the ring. The route then cannot run "outer alone" over the village's buildings, and the portals still lie on both meshes;
- ⭐ cells cut where ANY water polygon OVERLAPS them. Today a cell is cut only when its CENTRE is in water (`TerrainWorldMesh.cs:15,367`), so a 15 m stream on 20 m posts would leak;
- ⭐ cells cut where B4's per-cell `steepest` byte (the maximum source slope) exceeds the infantry limit. ⛔ Otherwise the climb formula opens a 10 m cliff, and box-meaned posts hide it entirely;
- outer decks (D8) laid as slabs (the fine soup's code, `:17,100`).

**Crossings** — ⭐ classify nothing. `CrossingLinks.For(world, roads)` joins the `Jump / Climb / Ladder / LiftLinks.For` family:
- Walk each road-graph edge in ≤ 10 m samples. A run of samples in CUT cells (water, steep, a narrow notch) becomes ONE bidirectional link, from the last open sample before the run to the first after it.
- Y comes from `GroundHeightOf` or the deck end. `UserId` = the stable edge index.
- ⇒ Bridges, narrow passes, causeways and tunnels are one rule, with no bridge-to-deck matching.
- ⭐ A new `NavPolyFlags.Cross = 32` maps to `TraversalKind.Walk`. ⛔ Today an unknown flag becomes a JUMP (`DotRecastNavmeshProvider.cs:475`), and `OffMeshLinkDetectionSystem.cs:104` breaks for a non-man.
- `Cross` stays OUT of `PassFilter`'s gated set (`NavDoorways.cs:623`) and out of `NavLayerSelection.LinkFlagsOf`, so every filter opens it and no mask can lose the bridges.
- ⭐ Links on EVERY layer of the outer mesh: today links go to infantry only (`RecastNavmeshBaker.cs:448`).
- The crossing list is built by the load step and handed in, as `JumpLinkList` is (`BakeMeshes` has no road graph).
- **Fords:** a GATED family `Ford = 64`, opened by backend's swim modifier when it exists (D3). `MaySwim` has 0 hits in C# today ⇒ the ford item and `sp-squad-ford-order` are BLOCKED on backend.

**Areas** — through the existing `AddConvexVolume` path (`RecastNavmeshBaker.cs:468`; order: woods → craters → mines → doors):
- woods: `NavDoorways.Woods` with the OUTER's height range (it reads `world.Height?.MinZ`, `:41`);
- built-up (G9): a new area 9, priced for infantry, closed to wheeled vehicles OFF the streets;
- ⭐ **streets** (user `2026-12-24`: *"the cities need to stay passable for vehicles as there are roads … the navigation can prefer roads instead of disallowing vehicles in urban"*): every road-graph edge's corridor (its lane width, ≥ one cell) is stamped as an OPEN street area AFTER the built-up and woods volumes (Recast keeps the last volume), on every layer, at normal cost. ⇒ A town on the outer is closed to wheels between the houses but open along its streets. ⭐ Road moves need nothing new: `RoutePlanner` already plans road legs on the world-wide road GRAPH (`RoutePlanner.cs:140-155`; `RoadUse.Prefer`, a vehicle's default, counts road metres half), with only the access / egress legs on the navmesh, and those legs now land on an open street;
- water: the cut;
- steep 20–46°: closed to vehicles.
- G12 is answered by construction: a volume marks spans by cell centre (±½ cell). Rail: a 500 m wood band is priced on 10 m cells.

**A narrow road on the outer** — outer posts under a road corridor take the road's LEVELLED height (§12: a post assignment, not a carve, so D2 is untouched). Otherwise a 16 m cut reads as the ridge's 30° flank, and `VehicleGrade` stops the truck the plan sent across.

**A blown bridge** — its link is judged live by the FILTER by `UserId`, through a closed-crossing set (the door pattern: the mesh is never rewritten after the bake, CE-2122). ⇒ No outer rebake; `QueryVersion` changes when the set changes; `BridgeClosureSystem` re-plans every mover whose corridor holds the link. ⇒ §8's rail reads "bumps `QueryVersion`".

**M-1's lost 6 m bridge** is fixed by radius 0 together with the `Cross` link: the deck no longer has to survive rasterisation (✅ Z1). ⭐ **Z1 (§19.1):** a `Cross` link is driven along its ROAD's geometry (`UserId` = the edge), never as the straight chord between its ends (the notch's link is 730 m) · every outer waypoint takes z from `GroundHeightOf` (the mesh is up to 7.8 m off at a cliff edge). **Cost** (measured, Z1): 0.8 s per layer for 64 km² ⇒ ≈ 20 s per layer at 40 km, cold; warm = cache reads. The first B5 rail RE-RUNS M-1 at radius 0.

## 17. The build plan *(pass 4 buildability audit — every sub-item is one batch with one gate)*

| stage | sub-items (each a batch) | gate |
|---|---|---|
| **B0** (CE-5091) | ① ✅ built `f483df3d`: the farm inset across the river, the 12 m cliff, the 16 m narrow pass + road, the hamlet + village buildings, sea-mini's 65 m bluff · ⏳ `manifest.layout` in place of `insets.json` (with B4 ①) ② the FIXTURES: the village part imported today + `sparse-land-mini.outer.heights` written by the generator at 20 m with the ring baked by §12's rule (a `TerrainHeightGrid.WriteStore` store: its header carries origin + cell), + a committed `hrot` block naming both; the TWO-inset fixture adds the farm part's store the same way | each generates; the inset parts import today; the fixtures load in a rail |
| **B1** (CE-5092) | ① ✅ BUILT on `zones` `2026-12-24`: `WaterGrid` + `WaterRoute` + `WaterRouteScratch` in `FDP/Toolkits/Fdp.Toolkits/Navigation/` (pure; rails `WaterRouteTests` ×6, red-proved) · ② `NavalPlanner.Ensure` + the room predicate ③ S-5 / `OpenWaterSteer` (backend, NOTE sent `78c75383`) | ① §8 water-route rails ② `sp-deep-hull-round-the-island` ③ the backend handshake |
| **B2** (CE-5093) | ① `Outer` value + composed height + copier rails ② composed trace (§15.1) ③ the `hrot.outer` parser + store ④ the SUMO-lattice source — ⏳ deferred, nothing needs it yet | ① ring continuity + copiers ② `sp-ridge-blocks-sight` ③ the shipped-terrain hash rail |
| **B3** (CE-5094) | ① `TerrainInset` + the `[Obsolete(error)]` sweep of `Height` / `SimHeight` / `BareGroundHeightAt` ② ⭐ the TILE-LIST fine bake ③ soup and mesh per inset ④ `GroundExport` v2 (unreal-ig NOTE) ⑤ relief + Map3D (ui NOTE) | ① green build ② ⭐ **the 8 km bake 480 s → ≈ 10 s** (the highest single payoff) ③ a soup-extent rail (the soup = inset ⊕ ring cells) + the §8 Map3D frame rail ④ `ground.json` v2 parts round-trip ⑤ the §8 Map3D rail (ui) · scenario `sp-two-insets-stand` |
| **B4** (CE-5095) | ① schema + checks + generators ② `PostGrid` threading (no behaviour change) ③ the per-inset pipeline + the inset stores ④ the OUTER store: box-mean + the baked ring + water / road post rules ⑤ the `steepest` byte, as a second store `<n>.outer.steep` (one byte per outer cell, the same header) ⑥ world-wide features ⑦ the coastal sea polygon | ① checks ② shipped goldens unchanged ③ the inset store = today's import over its rect ④ derived posts under an inset = the carved fine grid sampled; ring continuity ⑤ the 12 m cliff's cells marked ⑥–⑦ the CE-5095 rows |
| **B5** (CE-5096) | ① settings (defaults = today's keys) ② outer soup + bake + `DomainNavmeshFactory` (it lives HERE: the prefill needs it) ③ `CrossingLinks` + `Cross` ④ areas ⑤ the live closure ⑥ fords — blocked on backend | ① keys unchanged ② M-1 at radius 0 ③ `sp-cross-country-bridge` ④ woods / built-up / STREET rails (a street through the hamlet is open to the vehicle layer; the blocks between the houses are not) ⑤ `sp-replan-bridge-blown` · ⭐ B6 ① ships INSIDE B5, so its scenarios can route |
| **B6** (CE-5097) | ① point routing, `HasMeshAt`, per-domain versions — ⭐ BUILT INSIDE B5 (with `DomainNavmeshFactory`) ② portals + partials ③ the (domain, layer) under-fire slot ④ `OuterCoverGenerator : IEqsGenerator` (`EqsQueryTemplate.cs:27`, beside `CoverPointsGenerator`) picked by domain in `FindCoverPosts*` (behaviors NOTE) ⑤ outer point sampling  ⭐ ④ **BUILT `2026-12-24` (behaviors)** — see *B6 ④ as built* below | the §7 B6 rows, each · ⭐ one rail PER direct caller of §4's PLC box (`PlacementSolverSystem`, `CornerRounding`, `ManualMotion`, `TerrainFacts`, `NavmeshReachableTest`, `PathCostScoreTest`, `NavmeshSamplesGenerator`): a query on the outer answers from the outer mesh |
| **B7** (CE-5098, CE-5102, ⭐ CE-5104 — the importer keeps islands and bathymetry inside a sea, found building B1: today it erases them) | ① sea body + `SeaMask` + every reader of §8's `TerrainWater` row; the `TerrainWater.Of` cache (`TerrainWater.cs:27`, keyed on `world.Surfaces`) keys on the outer too ② boats' layers inside insets + the water PORTALS: COMPUTED at publish — the boats' layer's boundary cells on the inset's edge that border open `WaterGrid` cells, merged into runs, one portal per run (⛔ Z8: NOT merged into runs — every qualifying ring cell is a portal, chosen by the one-to-many search, §19.8) | ① reader rails ② `sp-boat-leaves-the-inset` |
| **B8a** (CE-5101) | one batch | the 30 km query < 0.2 ms, order identical |
| **B8b** (CE-5099) | ⓪ the stress-world measurement (picks the cap) ① max allocation + shared used size ② touched-cell clear + occupied walk ③ the dense-index readers | ⓪ the cap chosen ① rebase never reallocates (rail) ② `Clear` ∝ bodies, 30 km queries < 0.2 ms ③ result order identical on shipped terrains |
| **B9** (CE-5100) | one batch (needs B2 ②, B7 ①) | `sp-hull-down`, `sp-radar-horizon` |
| **B10** | Open-Sea (needs B1, B4, B7) | `os-*` |

**Order for the earliest value:** ✅ every decision is made (§18) — step 1 may start.
1. B8a and B1 ①② in parallel with B0 ②.
2. B2 ①②.
3. B3 ① → ⭐ B3 ②.
4. B4 → B5 + B6 ① → B6 ②.
5. B7 / B9 / B10.
6. B8b after B3 (⓪ first).

**B6 ④ as built (behaviors, `2026-12-24`, CE-5097).** `OuterCoverGenerator` (`FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/OuterCoverGenerator.cs`):

| | as built | why |
|---|---|---|
| candidates | the OUTER MESH's lattice, `INavmeshProvider.SampleNavmeshPoints` (B6 ⑤'s evenly-strided lattice), 128 points read | ⭐ one lattice, never a second copy; every point is on the mesh, so the path test after it is meaningful (Z6: 98–100 % reachable) |
| kept | only where the composed sight (`EqsTerrainSight.Sight` — the composed ground trace + the woods' loss) hides the point from the threat in context slot 1, at a crouched eye (else a prone eye ⇒ stance Prone, half the score); the hidden set strided evenly into the candidate span | ⛔ never invented: open ground answers EMPTY (Z6 finding 3); `TakeCover`'s `DownInTheOpen` then drops him where he is |
| woods | ⚠ DEVIATION: no separate wood-edge source — a point in a wood is kept when the trees' own sight loss hides it (≈ 50 m in at 115 / ha) | the sight already models the trees; a second "wood" rule would be a second judge of the same thing |
| picked by domain | inside `CoverPointsGenerator` (`OnOuter`: an outer attached, the point in no inset's rectangle and beyond every ring) for a man's plain cover ⇒ every cover template (`FindCoverFromTarget`, `FindCoverPosts*`) asks it by construction; a vehicle hide, a roof, a fighting position keep the soup | ⭐ one place, no template forks |
| `CoverTowardTest` | keeps a point flagged `FlagOuterCover` (§4.2 bit 10) when it faces slot 1 | its 3 m low line cannot see a crest tens of metres off; the cover was already proven toward that slot |
| ⏳ not built | built-up areas on the outer as cover (no buildings there, the sight sees through the area); vehicles' and craters' cover on the outer (the outer path returns before them) | nothing asks yet; a NOTE when a scenario needs it |

Rails (`TerrainEqsTests`, each red-proved): `CE5097_OnTheOuter_TheCoverTemplate_AnswersTheReverseSlope_HiddenFromTheThreat` ·
`CE5097_OpenGround_AnswersNothing_AndAWood_AnswersPointsDeepInTheTrees` · `CE5097_CoverPosts_OnTheOuter_KeepTheReverseSlope_AndTheGeneratorAllocatesNothingWarm` (0 bytes warm).
Scenario: `sp-cover-out-there` (§7).

**Notes to other lanes, and when:**

| lane | what | send at |
|---|---|---|
| ui | CE-5103 relief, Map3D, ground tools | B3 ① |
| unreal-ig | `ground.json` v2 parts, frozen when B3 ④ starts | B3 ④ |
| backend | S-5 + `OpenWaterSteer` | sent with B1 |
| backend | the swim modifier for fords | B5 |
| backend | a "NoRoute" order status for `sp-replan-bridge-blown` | B5 |
| behaviors | the outer cover generator + aggregate movement | B6 ④ |
| behaviors | grid ownership | B8b |

## 18. Before building starts — ✅ ALL DECIDED *(`2026-12-24`)*

🔒 User: *"approved."* (D2, D4, D5, D7, D8 — R-5077) · D9 the grown dense grid (R-5076) · D1 and the rest settled by R-5073…R-5075 · ⏳ only **D3** (vehicle fords) is open, and it is backend's question; it blocks B5 ⑥ alone.

⇒ ⭐ **Building may start at §17 step 1.**

## ⛔ HISTORY — §18 as it stood before the approval


**Settled** by rulings — no question left:
- D1, one domain provider (R-5075 "singletons and IWorldQuery callers stay"; R-5074 Z-D3 "ONE reachability test by domain");
- the water hand-over (R-5073);
- the sea from the outer level (R-5074);
- the B8a occupied walk (R-5074);
- no vehicle class on the water route (R-5075);
- flat terrain with curvature only in far sight (R-5074 Z-D5).

| decision | blocks | ⭐ lean |
|---|---|---|
| ~~D9~~ ✅ decided `2026-12-24` (R-5076): the grown dense grid | — | — |
| **D7** deep hulls inside an inset | B1 | the deep hull stays on the water route, berthing at the inset's edge |
| **D4** where `outer` / `insets` are declared · **D5** the ring's side | B2 | the world file's `hrot` block · OUTSIDE the inset |
| **D2** trenches / pads outside insets refused · **D8** outer decks kept | B4 | both as stated |
| **D3** vehicle fords | B5 ⑥ only | backend's question (NOTE `78c75383`) |

## 19. ⭐ The spikes — premises tested BEFORE building *(branch `zones`, user `2026-12-24`)*

🔒 User: *"we need to proceed in smaller steps, starting with test spikes to check the premises … there is so much that can break and force us to change the design. i suggest creating new isolated "zones" branch that will not be merged by other lanes"* · *"yes, create zones branch and start with the coarse bake spike"*.

**How the spikes work:**
- They run on `zones`, a branch no other lane merges.
- Spike code lives in `spikes/<Zn>/` and is THROWAWAY: standalone programs, in no solution.
- Each spike writes its measurement and VERDICT here. A failed premise rewrites the design before anything production-shaped is built.

| # | spike | premise | status |
|---|---|---|---|
| **Z1** | the coarse bake (`spikes/Z1CoarseBake`) | §16: DotRecast settings, crossing links, the steep cut, street areas | ✅ **HOLDS, with 4 refinements** (§19.1) |
| **Z2** | the transition (`spikes/Z2Transition`) | portals exist on each ring; a joined fine → coarse route | ✅ **HOLDS** — the one-to-many portal choice is MANDATORY (§19.2) |
| **Z3** | the single-grid READERS (the B3 sweep, measured by the compiler) | how big is the conversion | ✅ **BOUNDED** — 70 production sites in 27 files (§19.3) |
| **Z4** | the composed ground and trace (`spikes/Z4ComposedTrace`) | random rays vs brute force, seam continuity | ✅ **HOLDS** — 0 misses (§19.4); shipped bit-identity is a B2 rail |
| **Z5** | the inset-only fine bake | ≈ 10 s for 8 km; the baker accepts several regions | ✅ **HOLDS** — 16 s vs 470 s; a region LIST, not a rewrite (§19.5) |
| **Z6** | EQS on the outer (`spikes/Z6OuterEqs`) | sampling, cover, reachable | ✅ **HOLDS, 2 refinements** — the lattice is mandatory and needs a count cap; open ground often has no relief cover (§19.6) |
| **Z7** | the spatial grid sizing (`spikes/Z7GridSizing`) | 5 / 20 / 133 m cells on a crowded inset (D9 ⓪) | ✅ **D9 CONFIRMED** — cap 2048²; the touched-cell clear is MANDATORY (§19.7) |
| **Z8** | the water route + the water portal (`spikes/Z8WaterPortal`) | a boat leaves the inset | ✅ **HOLDS, 1 refinement** — no merging of portal runs (§19.8) |

### 19.1 Z1 — the coarse bake, measured `2026-12-24` on `sparse-land-mini`

**Setup:**
- Outer posts at 20 m, box-meaned from 2 m samples.
- B4's `steepest` byte, computed from 1 m samples.
- Cells cut for water overlap, for steep ground (> 20° vehicle, > 46° infantry) and for inset interiors.
- Built-up and street convex volumes.
- `CrossingLinks` by the §16 rule.
- DotRecast settings: cell 10 m, tile 1 200 m (120 cells), agent radius 0, climb cs·tan(slope), link radius 15 m.

| premise | result |
|---|---|
| P1 DotRecast bakes 10 m cells in 1 200 m tiles, radius 0 | ✅ 64 tiles per layer, **≈ 0.8 s per layer** for 64 km²; vehicle 917 polys, infantry 792 |
| P2 crossing links carry a vehicle over the bridge and the pass | ✅ every link placed and used: bridge 1, pass 2, an 8 km route 3 |
| P3 the river is closed elsewhere | ✅ links off ⇒ no route (both layers) |
| P4 the cliff stays closed, and the route goes ROUND | ✅ a 2.0 km detour for a 400 m straight line (1 158 cells > 46°) |
| P5 built-up closed to vehicles, the street open | ✅ off-road → street: arrives · street end to end: arrives · into a block: the vehicle path stops **8 m** short (closed); infantry reaches it (priced) |
| P6 an 8 km route stays within the polygon cap | ✅ 81 polygons (the cap is 256 today) |
| infantry over the 30° ridge flank | ✅ goes straight over it (46° limit), with or without links — realistic |

**Refinements** (folded into §16):
1. ⚠ **A crossing link is a STRAIGHT line.** The 16 m notch yields ONE 730 m link: every 20 m cell along it also holds the notch walls, so all of them are cut. A straight link would cut a winding road's bends. ⇒ A `Cross` link carries its road edge (`UserId`), and the follower drives the ROAD's geometry between the link's ends (the planner expands it, as it expands road legs). ⛔ Never the straight chord.
2. ⚠ **Bake time corrected:** 0.8 s per layer for 64 km² ⇒ about **20 s per layer at 40 km**, cold. §16's "≤ 3 s" was extrapolated from M-1 and is wrong. It is still a one-time cost, cached in `navtiles/`.
3. ⚠ **The outer mesh's HEIGHT is not the ground:**
   - waypoint error up to 2.3 m in rolling hills;
   - 4.9 m on the infantry mesh around the hamlet;
   - **7.8 m at the cliff's edge** (box-meaned posts blur a 12 m step).
   ⇒ Every position on the outer takes its z from `GroundHeightOf`, never from the mesh (already stated for sampling, §11.2; now for every waypoint).
4. ⚠ **At 10 m cells a street volume must span ≥ one cell each side of its centre line (20 m).** A house nearer than ~10 m to a street is absorbed into the street's open area. A coarse town keeps its STREETS, not its alleys. That is accepted (fine fighting belongs in an inset), and §16 says so.
5. Fixture fix: the cliff was a closed PIT (stepped on three sides), so "go round" could not exist. It now tapers out over 200 m at both ends (`SparseLandMiniSynth`).

**Verdict:** the outer bake of §16 stands. The changes are: crossing links follow their road's geometry, every z comes from the ground, and the bake-time estimate is corrected.

### 19.2 Z2 — the transition, measured `2026-12-24` on `sparse-land-mini`

**Setup:**
- The coarse vehicle mesh, built as in Z1, with each inset's interior cut out.
- FINE vehicle meshes over inset ⊕ 100 m ring, at the baker's real `VehicleParams`: 1 m posts, 0.3 m cells, 24 m tiles, radius 1.8 m. Houses and the river are cut.
- Portals by §11.2's rule: road crossings, plus samples every 100 m on the ring's middle line that snap onto both meshes within one outer cell.

| premise | result |
|---|---|
| T1 portals exist | ✅ village ring **45** (1 road + 44 sampled), farm ring **24** (0 road — none crosses it); **0** candidates rejected |
| T2 outer → inset joins | ✅ from (2000, −800): 1 294 m for 1 281 m straight · from the east: 1 208 m for 1 204 m |
| T3 the cheapest COMPLETE portal when the goal is cut off | ✅ the farm's goal east of the river: all 24 portals complete on the outer leg, only the 12 east ones on the fine leg ⇒ the route goes round by the bridge (2 197 m); a goal west of the river takes a west portal (795 m) |
| T4 inset → outer → inset | ✅ village crossroads → farm: 5 738 m |
| T5 a re-plan from inside the ring is stateless | ✅ a point 40 m out lies on both meshes; the fine mesh plans it straight (599 m) |
| T6 cost | ⚠ trying every portal: 48–90 searches, **65–143 ms per cross-domain route** (≈ 1.5 ms per search) — ⛔ unaffordable at 10 Hz with many units ⇒ §11.2's two one-to-many searches (the provider's `PathCosts` single-search machinery, CE-3279) are **MANDATORY**, not an optimisation; with them a cross-domain route costs ≈ 2 searches + 2 legs |
| fine bake over inset ⊕ ring | the village's 1.44 km²: 2 500 tiles in 12.4 s (8 cores); the ring adds 44 % to a 1 km inset |

**Verdict:** the transition of §11.2 stands. ⏳ Not tested here: a vehicle DRIVING the joined trajectory (that needs the engine's follower). It belongs to B6's scenarios (`sp-walk-out-of-the-village`, `sp-village-to-farm`), which now carry it explicitly.

### 19.3 Z3 — the single-grid readers, measured by the compiler `2026-12-24`

**Method:** `[Obsolete]` on `TerrainWorld.Height`, `SimHeight` and `BareGroundHeightAt`, then a full `HROT.sln` build with warnings kept as warnings (`-p:TreatWarningsAsErrors=false`). A first try with the repo's warnings-as-errors stopped at `Fdp.Toolkits` and hid every project downstream of it. The file was restored and nothing was committed.

| | sites | files |
|---|---|---|
| ⭐ **production** (no production project suppresses CS0618) | **70** — `Height` 74 / `SimHeight` 6 / `BareGroundHeightAt` 10 across prod + tests | **27**, in 6 projects: `Fdp.Toolkits` 39 · `Fdp.Toolkits.Navigation.Recast` 15 · `Hrot.Presentation` 11 · `Hrot.Core` 2 · `Hrot.Editor.AiShared` 2 · `Hrot.Terrain.Random` 1 |
| tests | ≥ 20 (`Hrot.Terrain.Import.Tests`) — ⚠ a FLOOR: `Fdp.Toolkits.Tests`, `Fdp.Core.Tests`, `Fdp.ModuleHost.Tests`, `Hrot.SimHost(.Integration).Tests` suppress CS0618 | — |

**The heaviest files** (sites):
- `TerrainWorld.cs` 8 — its own composed functions;
- `NavDoorways.cs` 7;
- 4 sites each: `ReliefLayer2D.cs`, `GroundEffect.cs`, `TerrainWorldMerge.cs`, `StaticObstacles.cs`, `GroundPatches.cs`, `GroundDamage.cs`, `TerrainBake.cs`, `OverlayCompiler.cs`.

Every file is already named in §2.1's inventory, or in review 2b's list folded there. ⇒ The sweep found NO unknown reader.

**Verdict:** B3 ① (the `[Obsolete(error)]` sweep) is one batch of ~70 mechanical-to-moderate edits, concentrated in the terrain toolkit. The compiler enumerates every one, so nothing can be missed. ⚠ The test sites hide behind `NoWarn` 0618 in five test projects, so B3 ① builds those with the suppression lifted for `Z3SWEEP` only. ⚠ Not counted here: the 15 files reading the BOUNDS (`BoundsMin` / `BoundsMax` / `GroundRect`, §2.1). They are B3's second sweep, by the same method.

### 19.4 Z4 — the composed ground and sight trace, measured `2026-12-24`

**Setup:**
- The village inset as a 1 m `TerrainHeightGrid`.
- A 20 m outer grid with §12's rules: under the inset, point samples of the fine data; in the 100 m ring, a lerp into the box-meaned source; beyond, the box mean.
- §2.1's one seam cell (20 m) outside the inset's edge.
- The §15.1 prototype: the ray is split at the inset edge and the seam's outer edge, each piece runs on its own grid with today's `Crosses`, and the joint rule is applied at piece boundaries.
- Checked against a 0.25 m brute-force march over the composed ground: 20 000 random rays (eyes 2 m up, 50 m – 3 km) and 20 000 rays crossing the inset edge.
- Run twice: on plain hills, and WITH a 3 m embankment along the inset's west edge. The embankment is in the fine grid only, the kind of detail the outer's posts miss.

| premise | plain | with the edge embankment |
|---|---|---|
| C1 continuity, max step per 0.1 m | 0.008 m at the edge, 0.016 m elsewhere | 0.015 m at the edge (the 0.3 m step is the embankment's own face, inside the inset) |
| C2/C8 the composed trace vs brute force, rays ON the map | 15 485 / 15 514 agree · **0 misses** · 29 false blocks, all within **4.3 cm** of grazing (the grid's triangles vs the march's bilinear surface) | **0 misses** · 33 false blocks within 4.6 cm |
| C9 rays crossing the inset edge | 20 000 / 20 000 | **0 misses** · 139 false blocks within 5 cm (grazing the step) |
| C3/C5 the naive per-grid trace | identical to composed (0 rays differ) | ⚠ **differs on 11 random rays** — the trap is real once fine detail sits at the edge |
| C4 cost | composed **1.8 µs per ray** (one grid alone 0.6–0.7 µs) | — |

**Findings:**
1. ⚠ The 126 "misses" of the first run were all OFF-MAP. A ray leaving the 8 km outer hit hills that only the brute force's CLAMPED sampling had. Beyond the outer is untraced by design (§15.1), so B2's rail compares on-map rays only. The design already says so; this is the measured reason.
2. ⚠ The prototype allocates 176 B per ray, from a C# array literal in the spike. Production must be 0 B (CLAUDE.md, hot path); B2's rail asserts it.
3. ⏳ Bit-identity of shipped terrains (`Outer == null` ⇒ today's code) is a B2 rail; the spike cannot test it.

**Verdict:** §15.1 stands: the composed trace never misses, and the naive one is measurably wrong at fine edge detail. The cost is about 3× a single-grid trace, so a few µs.

### 19.5 Z5 — the inset-only fine bake

**Measured in Z2** (DotRecast with the baker's own `VehicleParams`, 8 cores):
- the village plus its ring, 1.44 km²: 2 500 tiles in **12.4 s**;
- the farm plus its ring, 0.49 km²: 892 tiles in **3.5 s**.
⇒ The whole of `sparse-land-mini`'s fine bake takes **≈ 16 s, against today's 470 s dense bake** (§6). B3 ②'s payoff holds.

**The baker's shape.** The tile grid comes from the source's bounds, anchored at the world origin, with ABSOLUTE tile keys (`RecastNavmeshBaker.cs:304-306`), and `Assemble` places tiles by absolute coordinates. ⇒ B3 ② gives the baker a LIST of regions (each inset ⊕ ring) instead of one bounds box. It bakes each region's tile window and assembles once per layer, keeping the dense per-tile arrays (`:335-356`) per region. ⛔ No sparse rewrite of the baker is needed.

### 19.6 Z6 — EQS on the outer, measured `2026-12-24`

**Setup:**
- Z1's outer infantry mesh: 10 m cells, slope 46°, water cut.
- The outer 20 m grid as the sight trace.
- 192 units at random points on the outer, each with a threat 800 m off on a random bearing (eye 2 m, target body 1 m).

| | R = 150 m | R = 300 m | R = 500 m |
|---|---|---|---|
| E1 today's sampler: one point per POLYGON | **3.0** points | 5.5 | 11.2 |
| E2 the lattice (spacing min(R/3, 25 m)), snapped, z from the ground | 113 | 441 | 1 256 |
| E3 candidates hidden from the threat / reachable | 50 / 50 | 199 / 197 | 560 / 546 |
| E3 units with NO relief cover within R | **79 / 192 (41 %)** | 62 / 192 (32 %) | 42 / 192 (22 %) |
| E4 time per unit query (lattice + sight + a path per hidden candidate) | 0.1 ms | 2.4 ms | 4.6 ms |

**Findings:**
1. ✅ **The lattice is MANDATORY.** Today's polygon-centre sampler yields 3 points round a unit on a coarse mesh, so every EQS query out there would return almost nothing. §11.2's lattice gives 113 at 150 m, nearly all reachable.
2. ⚠ **A count cap:** candidates grow with R², and 1 256 at 500 m costs 4.6 ms. ⇒ The lattice spacing is max(25 m, R·√(π / 120)), which holds a query at about 120 candidates whatever its radius.
3. ⚠ **Open ground has no cover.** 22–41 % of units find no reverse slope within reach: this is smooth relief, and 20 m posts carry no hedge, ditch or wall. That is REALISTIC, and the B6 ④ generator must not pretend otherwise. It adds wood edges and built-up edges as cover sources (as designed), and an empty answer is a valid result the behaviour handles: go prone, or fall back to the nearest wood or ridge beyond R. ⇒ A NOTE to behaviors with B6 ④ (listed in §17): "cover on the outer may be empty; widen or withdraw".
4. ✅ Reachability on the outer mesh: 98–100 % of hidden candidates are reachable, so `ReachableTest` on the outer is meaningful.

**Verdict:** B6 ④⑤ stand, with the count-capped lattice and the "empty cover is an answer" rule.

### 19.7 Z7 — the spatial grid's cell size, measured `2026-12-24` (D9 ⓪)

**Setup:**
- The real `SpatialHashGrid` on a 40 km world.
- 3 000 bodies crowded into a 1 km² inset, plus 500 scattered.
- Per frame: `Clear` and a refill.
- Queries: 2 000 bullet `QuerySegment` calls (300 m, pad 0.5 m) from the crowd, 2 000 `QueryNeighbors` at 50 m, 200 hearing `QueryNeighbors` at 2 km.

| | **today: 300² stretched** (133 m cells, 0.3 MB) | **grown: 2048² capped** (19.5 m, 16 MB) | reference: 5 m cells (a 10 km world, 15 MB) |
|---|---|---|---|
| frame: Clear + 3 500 Add | 0.14 ms | ⚠ **2.6 ms**, nearly all of it `Clear` (all 4.2 M heads) | 2.4 ms (Clear 2.5 ms) |
| bullet segment, 300 m | 3.0 µs, **175 candidates** | 2.9 µs, **23 candidates** | 6.0 µs, 7 candidates |
| neighbours, 50 m | 2.2 µs, 24 | 1.3 µs, 24 | 1.0 µs, 24 |
| hearing, 2 km | 38 µs | 59 µs | ⚠ **581 µs** |

**Findings:**
1. ✅ **D9 confirmed.** At 133 m a bullet's broadphase hands back **7.6× more candidates** (175 against 23), and every candidate costs an exact ray-against-collider test downstream. 2 000 shots a frame in a crowd is about 350 000 such tests, against 46 000. The grown grid fixes that at 16 MB per grid.
2. ⛔⛔ **The touched-cell clear is MANDATORY, not an optimisation.** Clearing 4.2 M heads costs 2.5 ms **every frame**, so the grown grid without it would trade a crowd cost for a permanent frame tax. With it, the clear is ∝ the 3 500 bodies (microseconds). It belongs in the SAME batch as the growth (B8b ①②), never after.
3. ⚠ **The wide-query switch is mandatory at fine cells.** A 2 km box at 5 m walks 640 000 cells (581 µs). At the cap's 20 m it is 59 µs, tolerable but walking 40 000 cells for 3 000 bodies. ⇒ B8b ② (walk the occupied list when the box holds more cells than there are occupied ones) is required for every terrain that keeps 5 m cells (≤ ~10 km).
4. Neighbour queries are cheap at every size (the radius test dominates); cell size barely matters for them.

**Verdict:** the cap is **2048²**: ≈ 20 m cells at 40 km, 5 m up to ~10 km, 16 MB per grid. B8b ships the growth, the touched-cell clear and the occupied walk TOGETHER.

### 19.8 Z8 — the water hand-over, measured `2026-12-24` on `sparse-sea-mini`

**Setup:**
- The harbour inset's small-craft layer over inset ⊕ ring: the water surface where depth ≥ 1.5 m, radius 2.5 m, slope 5°. Cells are 0.5 m, a spike economy against production's 0.3 m.
- §11.1's 50 m water grid: the shallowest depth per cell, ≥ draught, eroded one cell, every cell inside the inset CLOSED.
- Water portals: open grid cells in the ring whose centre snaps onto the layer.

| premise | result |
|---|---|
| W1 the boats' layer over inset ⊕ ring (1.7 × 1.2 km) | 1 764 tiles in **4.8 s** |
| W2 nothing inside the inset is open on the grid | ✅ 0 open cells inside; the basin's own cell closed |
| W3 portals exist | ✅ **90** ring cells qualify; they all touch, forming ONE band of sea round the inset's three sea sides |
| W4 basin → 6 km out | ✅ JOINED **6 539 m** (6 090 straight), 10 ms |
| W4 basin → beyond the island | ✅ JOINED **11 593 m** (11 100 straight), round the island |

**The refinement:** CE-5102's rule was "merged into runs, one portal per run". Here that collapsed all 90 cells into ONE portal at the run's centre, so every boat detours through one point (≈ +7 % on the 6 km route). ⇒ ⛔ No merging. Every qualifying ring cell is a portal, and the same one-to-many choice as on land picks among them: one search on the layer from the start, one Dijkstra on the grid from the goal. A harbour with two entrances then gets two by construction, with no run logic at all.

## 19.9 What the spikes changed — the summary

| spike | the premise | verdict | the design now says |
|---|---|---|---|
| Z1 the coarse bake | DotRecast at 10 m / 1 200 m / radius 0 | ✅ | `Cross` links follow their ROAD; every outer z from the ground; bake ≈ 20 s per layer at 40 km; streets ≥ one cell each side |
| Z2 the transition | portals and joined routes | ✅ | the one-to-many portal choice is MANDATORY (all-portal = 65–143 ms) |
| Z3 the readers | the B3 sweep's size | ✅ bounded | 70 production sites in 27 files, all in the inventory |
| Z4 the composed trace | §15.1 vs brute force | ✅ | 0 misses; the naive per-grid trace IS wrong at fine edge detail |
| Z5 the inset-only bake | 480 s → small | ✅ | 16 s for both insets; a REGION LIST in the baker, not a rewrite |
| Z6 EQS on the outer | sampling + cover | ✅ | the lattice is mandatory and count-capped (~120); "no cover" on open ground is an answer |
| Z7 the grid size | D9 | ✅ | cap 2048²; the touched-cell clear and the occupied walk ship WITH the growth |
| Z8 the water portal | a boat leaves the inset | ✅ | every qualifying ring cell is a portal (no run merging) |

⇒ **No premise failed.** Every spike either confirmed the design or tightened it. (Z9, below, measured a gap found while BUILDING B1 — CE-5104.) The design is ready for the rework on `zones`, starting with §17's step 1.

### 19.10 Z9 — the sea carve against real bathymetry (CE-5104), measured `2026-12-24`

**Found building B1 ②:** `sparse-sea-tiny` imported with its island INSIDE the sea polygon lost the island (+15 m → −30 m) and its 3 m shoal (→ −25 m). The cause is CE-13092's carver, which treats every post inside a SEA as wet (`WaterBedCarver.cs:168`) and lowers it to a bed profile by its distance to land. Z9 (`spikes/Z9SeaBathymetry`) measured what that does to the committed seas:

| input set | its sea's posts | today's carve |
|---|---|---|
| `coast` | 369 909: **98.7 % already a seabed** (0.5–25 m deep), 1.3 % at the surface, 83 above the level | lowers **4.3 %** of the seabed posts (the near-shore SHELF), by 5.6 m on average and up to 11.5 m; 95.7 % kept as the DEM has them |
| `sparse-sea-tiny` | 100 % seabed (3–40 m) | erased the island and the shoal while they sat inside the polygon |

**CE-5104's lean, now with its blast radius:** in a sea, a post above the level is an ISLAND and is never carved, and a post already deeper than level − 0.5 m is BATHYMETRY and is kept. Only posts the DEM shows at the surface get the bed profile. On `coast` that changes exactly the 4.3 %: its beach shelves become as shallow as the DEM says. ⇒ The fix's gate is the naval BEACH scenarios (`nav-beach`, `nv-wade-ashore`, `nv-landing-craft-*`, `nv-speedboat-to-beach`), which were tuned on the carved shelf. It ships as its own batch (B7), with the water design's owner told (a NOTE).

## 20. As built on `zones` *(the rework; every deviation from the sections above, folded here as it happened)*

| item | built | as designed? |
|---|---|---|
| **B8a** CE-5101 | `VisionBroadphase`: a row-major sorted list of occupied keys; the occupied walk when the box holds more cells than are occupied | ✅ §15.3. **Deviation:** the box walk stays for small boxes (cheaper there). Rails `CE5101_*` are on TODAY's stretched 300² grid: with the grid's own 50 m cells the rebuild meets keys already sorted, and a missing sort hides |
| **B8b** CE-5099 | `SpatialHashGrid` allocated once at 2048² (`MaxGridSide`; `Create(…, maxSide:)`), used width / height in the shared `Geometry`; touched-cell list ⇒ `Clear` ∝ bodies; wide queries, `VisionBroadphase.Rebuild` and the count gizmo walk it, sorted row-major ⇒ the box walk's own order; `SpatialGridFit` grows the count before the cell; `GridGeometry` carries Width / Height (also `WorldInfoReport`) | ✅ §15.3. **Deviations / additions:** ① the list is capped at min(cells, 2 × entities) and COMPACTED when full or mostly emptied (the perception grid is updated by Remove + Add and seldom cleared); a cell emptied by `Remove` holds -2 until then; ② every chain walk in the queries is now bounded; ③ `HeadlessCarKinemApp` needed nothing (its `Width` is the road network's); ④ ⚠ a terrain LARGER than the default extent now keeps 5 m cells where it had stretched ones (demo-city: 16 / 24 m), so the candidate ORDER of queries there changes with the cell size; ⑤ `SpatialHashSystem` is still never disposed: each instance now holds ~17 MB. 30 km queries over 3 500 bodies: 0.11–0.15 ms (Release) |
| **B1 ①** CE-5092 | `WaterGrid` + `WaterRoute` + `WaterRouteScratch` (`FDP/Toolkits/Fdp.Toolkits/Navigation/`) | ✅ §11.1 |
| **B1 ②** CE-5092 | `TerrainWaterGrid.Of(world)` (50 m, the water polygons' depth); `NavalPlanner.Ensure`: a deep hull (> 4 m) plans on open water only; others on their layer, falling back to open water when the layer gives nothing | **Deviations**, each measured: ① **no navmesh and not deep ⇒ no plan**, as before (two existing rails steer straight without a bake); ② the grid is built at LOAD (`TerrainResidency.Prepare`, only with water), after a first cut that built it on a boat's first order; ③ **the room predicate** (§11.1): every corner filleted with the widest arc the hull takes at speed (v / ω), halved until the fillet is on open water, down to its tight circle, then compiled UNROUNDED (Compile re-rounding the arc's samples at 40 m planted κ spikes); ④ **the bow's room**: the route's end comes back along its last leg until the bow (half a length ahead) floats; ⑤ the berth stays **half the beam**: half the LENGTH was tried and closed `coast`'s 2 km sea to the carrier (`nv-carrier-deck` red) |
| **B1, the follower** (CE-13130's code) | the pursuit's carrot reaches at least the hull's turning radius (v / ω), within the old ¾-hull cap | ⭐ **NEW, found by the scenario**: a 342 m hull at 1.2°/s weaved ±150 m off a straight leg and grounded. Small boats are unchanged (their cap binds) |
| **B1 scenario** | `sp-deep-hull-round-the-island` on `sparse-sea-tiny` (the carrier) | ✅ realism rows strict; its time window fits a carrier rounding an island at about 5 kn (926 s in the rail rig) |
| **CE-5104** | filed, not built | ⭐ **NEW, found building B1**: a sea polygon's carve erases islands and shoals; Z9 measured the fix's blast radius (§19.10). `sparse-sea-tiny` draws its sea round the island |
| **B2 ①** CE-5093 | `OuterGround` attached once; `GroundHeightAt`: the fine grid inside, ONE outer cell of seam blending the edge, the outer beyond, `BeyondGround` past it; forwarded by merge, removal and obstacle derive | ✅ §2.1 / §15.1. ⏳ the parser's `hrot.outer` and the B0 fixture store (B2 ③) are next |
| **B2 ②** CE-5093 | `GroundCrossesOuter`: the split at the rectangle, the seam band and the outer's edge; per-piece grids; the joint rule; the seam marched at 1 m; untraced past the outer; 0 B | ✅ §15.1, as Z4 prototyped. ⏳ **not yet composed**: the CRATER trace's plain pieces and the BURIED splitter still call the one grid (`GroundDamage.cs:412`; `GroundCrossesBuried` calls `GroundCrossesCore`, so it IS composed through it) ⇒ craters on the outer are B2 ②b |

**The two scale scenarios (`2026-12-25`, zones):** `scenarios/demos/sparse/sp-big-sea-loads-and-sails` (load row, a whole plan out to open sea and one round the island) and
`sp-big-land-town-to-town` (load row, a whole plan westford → midtown, `roadUse: Never`, by the one bridge). Terrains from `assets/terrain-input/<t>.synth.json` (CE-3881).
Differences from the §7 rows: route rows (§7a) instead of `Phase == Following`; no separate rail. Found on the way: ① CE-3881 read `terrainName` at the file's top level, so nothing was ever
generated; ② **`bigland` without `netconvert` writes no road net — no bridge, the jeep's move fails**; ③ the first-use import of a 40 km terrain inside a scenario run is ended by the 30 s
no-progress stall (pre-import it, or see CE-5060); ④ the outer cut mask (15 s at 4 M cells) is now saved with the bake inputs.

**CE-5120 (`2026-12-25`), the 40 km set:** the editor now loads it in 14–16 s at 1.1 GB and the preview starts (it was ejected after 425 s). As built: Terrain_Import_UTM §14.5.

**Later deviations (folded `2026-12-24`, each found by a scenario):**

| found by | the defect | the rule now |
|---|---|---|
| `nv-carrier-deck` red | a berth of HALF THE LENGTH (171 m ⇒ 4 eroded cells) closed `coast`'s 2 km sea to the carrier | the berth is **half the beam** (§11.1, as designed) |
| the no-weave rail | at half the beam, the 342 m hull grounded its BOW at its own goal | ⭐ **the bow's room**: the route's end comes back along its last leg until the bow (half a length ahead) floats |
| behaviors' `sr-gun-run` red | the open-water FALLBACK snapped an unreachable cove point up to three cells away; the Swift "arrived" outside the cove | ⭐ **an open-water route ends AT its goal (within one cell), else there is no route** — unreachable stays loud |
| aero's `nv-carrier-plane-recovers-underway` (CE-14031) | a 310 m carrier ordered 100 m outside `coast`'s 2 km grid got no route and never moved — **silently**: aero bisected three of its own changes first | ⭐ **the refusal is LOGGED** (CE-5107): one WARN per order — the goal, *outside the grid* or *no open water joins them*, the grid's extent and cell, the hull; the hull holds as before |
| `nav-ship-too-deep` red | the turning-circle carrot reached a landing craft too (36 m circle ⇒ its 16.5 m cap) and it cut the river's bends | ⭐ **the turning-circle carrot is for ships ≥ 100 m** (`NavalMotionModel.LongHullM`); small craft keep the short carrot |
| `nv-carrier-deck` red (goal rule) | the carrier's deep goal sat in a 50 m cell the erosion closes; the strict goal rule refused it | ⭐ a DEEP hull reaches a goal that floats it with a straight last leg; the strict rule stays for a small craft's fallback |
| `nv-carrier-deck` red (U-turn) | the start cell's centre lay 25 m BEHIND the carrier ⇒ a first leg that is a ~700 m-circle U-turn | ⭐ **a route starts at the hull and ends at the goal**, not at their cells' centres (joined straight when that floats the hull) |
| review of B8b | the 2048² collider grid (≈ 17 MB native) was never freed | ⭐ `SpatialHashSystem` is `IDisposable`; `GroundKinematicsModule.Dispose` frees it |
| — | the crater trace's plain pieces walked the one grid | ✅ B2 ②b: `TerrainWorld.BareCrosses`, the composed walk over the bare ground (rail: a crater on the outer does not hide the ridge behind it) |
| — | the world file could not name its outer | ✅ B2 ③: `hrot.outer.heightGrid` (a `.heights` store) parsed and attached |

**B3 ① — the insets (CE-5094), as built `2026-12-24`:**

| what | as built | ⚠ deviation from §2 / §17, and why |
|---|---|---|
| `TerrainInset` | `Name`, `Min`/`Max`, `Height` (the cache), `BareHeight`, `Whole`; `SimHeight`, `InRect`, `DistanceTo`, `With` | ⚠ **no `HeightCraters` on the inset**: the craters a bake lays in are ONE table for the whole world (`TerrainWorld.HeightCraters`, public as before) — the inset carries only grids |
| `TerrainWorld.Insets` | given at construction (`Insets = …`), or the ONE `Whole` inset built from `Height`; a `Whole` inset is RE-HOMED to its world's ground rectangle on every copy (a copier that widens the bounds widens it) | — |
| `Height` / `BareHeight` | ⚠ **`{ private get; init; }`, not `[Obsolete(error)]`** — `Obsolete` cannot target the getter alone, and `Height = …` is set at 370 sites (142 files, mostly rails): a private getter makes the COMPILER list every reader while every construction stays. `SimHeight` is gone (the inset's). Both inputs and `Insets` together throw | the sweep's purpose (the compiler enumerates every reader) is kept |
| the readers | 30 in `Fdp.Toolkits`, 12 in the navigation layer, 2 in `Hrot.Core`, 11 in `Hrot.Presentation` (ui-lane files): point reads → the composed functions (`LowestGroundUnder`, `LowestGroundAlong`, `FineCellAt`, `FinestCell`, `GroundZRange`, `InsetAt`, `InsetUnder`); per-shape reads → the inset under the shape; copiers → `Insets = world.Insets`; the merge reshapes EVERY inset; the obstacle bake bakes craters into every inset; the parser's base ground is the base WORLD (`ParseGround`) | — |
| one-grid-by-nature steps | the saved `heightGrid` rewrite (`TerrainBake`), the SUMO net re-elevation (`OverlayCompiler`): `OneGridOrFlat(step)` — ⛔ a terrain with insets THROWS (its stores are per inset, B4) | never its first inset |
| ⏳ waiting for later B3 steps | the ground MESH layout throws for a terrain with insets (B3 ③); the 2-D relief draws none for one (B3 ⑤, ui) | loud / visible, never one inset as if it were the whole |
| rails | `TerrainHeightTests.Insets_*` ×3 (each red-proved: the ground reading the first inset only; the trace walking the first inset only); the rails' one-grid read `FDP/TestShared/TerrainTestGrid.cs` (`Grid()` throws on insets) | — |

**B3 ② + the soup part of ③ — the fine bake over a tile LIST (CE-5094), as built `2026-12-24`:**

| what | as built | ⚠ deviation, and why |
|---|---|---|
| the soup's ground | `TerrainWorldMesh.GroundLayouts`: one layout for a one-grid / flat terrain (exactly `GroundLayout`), else ONE PER INSET on its grid's cells, widened by its ring (`InsetRingMetres` = the outer's seam); vertices are the composed `GroundHeightAt` | ⚠ the ring is the runtime SEAM (one outer cell), not §2.1's ≈ 100 m import ring — the wider ring is baked into the OUTER store (B4) and belongs to the coarse bake (B5) |
| the tile list | `ITileTriangles.Regions` (default null) — `TerrainTileTriangles` names each inset ⊕ ring plus every prism / walkable box; the baker visits only the tiles meeting one (row-major, the window's own order); `BakeStats.Visited` | ⚠ §19.5 proposed the baker TAKE a region list; the SOURCE names its regions instead, so every bake of a world gets it by construction (no caller to forget it) |
| rail | `TileSourceEqualityTests.CE5094_TwoInsets4kmApart_TheFineBakeVisitsOnlyTheirTiles` — two 240 m insets 4 km apart: ≤ 2 × 14² tiles visited (the window: ≈ 11 900), a mesh in each inset, none between; bake < 1 s (red-proved: the baker ignoring the regions) | ⏳ the §17 gate "the 8 km bake 480 s → ≈ 10 s" is measured on `sparse-land-mini` once B4 writes its outer store |
| unchanged | one-grid terrains: `TileSourceEqualityTests` (byte-for-byte on 5 shipped terrains) + navmesh / mesh / merge suites 275/275 | — |
| ⏳ still one-layout | ~~the 3-D chunks (`RegionIndex.Layout` throws for a terrain with insets)~~ ✅ CE-5103 below · the whole-soup `Build` / `BuildApron` / `ApronLatticeOf(world)` — still one-layout (the IG export's and the plain whole-mesh path's, not the map's) | loud |

**CE-5103 Map3D — the chunk sets, as built `2026-12-25` (ui; cross-lane FDP edits)** — the design is §13.1; what the build added or changed:

| what | as built | ⚠ deviation from §13.1, and why |
|---|---|---|
| the interface | `ITerrainChunkedGeometry.ChunkSetCount` (default 1) + `ChunkSet(i)` (default `this`) — every implementation and test double unchanged; `Chunks` / `BuildChunk` / `BuildOutside` are set 0's | — |
| the query | `TerrainWorldQuery`: set 0 is itself, sets 1… are `ChunkSetView`s made ONCE per query; one `BuildChunkIn(set, …)` / `BuildOutsideIn(set, …)` behind both | — |
| the mesh | `TerrainWorldMesh.ChunkSets` (per world, memoised) holds the `Chunks` per set and `OwnerOf(point)`; set-indexed `ChunkLayout`, `BuildChunkGround`, `BuildChunkObjects`, `BuildChunkTrees`, `ChunksOfBuilding`, `BuildChunkOutside`; public `ChunkSetCount`, `OuterChunkSet`, `InsetCollars`, `OuterChunkCellSkipped`, `ChunkSetOf`. The old one-set signatures forward to set 0 | the RegionIndex `Layout` guard (the CE-5103 throw) is gone — nothing reads a single layout of a sparse world any more |
| the collar | `BuildApron` became `ApronAround(ground, extent, C, origin, collarOnly)`: the apron = origin 0, 40 m (bit-identical: `0 + i·C`); an inset's collar = the outer's origin and cell, zip only; the outer's outside = the apron round the outer grid. A collar's material is plain ground (null), not `apron` | ⚠ §13.1 drew the collar as the apron's; its triangles were TAGGED apron too, which draws a darker band round every inset — plain ground instead |
| the 3-D map | `TerrainChunkSets3D` (one `TerrainChunks3D` per set) under one `ChunkBuildBudget` (builds in flight, upload bytes per frame, resident fine bytes); a one-set terrain is the single `TerrainChunks3D` with its own budget, exactly as before. `TerrainLayer3D.Chunks` = set 0, `ChunkSets` = all | — |
| picking | `TerrainPicker`: one `ChunkPickGrids` per set, the nearest hit of all | ⚠ the pick grids' in-flight cap (2) is per SET, not shared — picks are a ray's few chunks, not the frame's wall |
| ported from zones' build at the unification (`2026-12-25`) | the OUTER set's chunks are 64 cells (1.28 km at 20 m) with 4 levels (to 160 m), not `round(256 / cell)` (13 at 20 m — ≈ 24 000 chunks on 40 km, 6 400 on `sparse-sea-mini`'s 20 km); the shared budget runs 64 builds in flight until every set's coarse picture is built (`SparseCoarseInFlight`), then `MaxInFlight`; an inset's collar hangs a skirt down its lattice line (the outer's coarse levels beside it); an empty outside counts as built | ⚠ supersedes "outer 31 × 31 of 260 m (20 m, 1 level)" in the measured row below and §13.1's "20 m ⇒ 13, one level" |
| the outer sea (ported from zones' build at the unification, `2026-12-25`) | the OUTER set's chunks draw the outer sea (CE-5098, no polygon) as flat water per 8 × 8-cell block it reaches (`AppendOuterSea`) | ⚠ ui's first build drew no outer sea at all |
| ⭐ water per chunk — CE-6646 (`2026-12-25`) | a water polygon is filed in EVERY chunk of its owner set that its box meets, and each chunk draws its triangles clipped to the chunk's rectangle (`AppendWaterClipped`, Sutherland–Hodgman; a border chunk's outward side infinite, so water past the grid is still drawn once). 📐 Cause, measured on `sparse-sea-mini`: its sea is two 10 × 20 km polygons (centres 8 km south of the harbour), each filed whole under the ONE outer chunk of its centre ⇒ culled with that chunk, and the outer sea stops at the inset ⇒ the harbour showed its seabed (far oblique: 672 of 11 230 open-sea points not water; close: nearly all). ⭐ Older than CE-5103 — every chunked terrain filed water by centre since CE-3423 L-5 | ⚠ §6ah L-5 said "each drawn once, in its centre's chunk" — still once, now in pieces |
| an inset with no outer | its outside is empty (nothing is drawn between insets) | no terrain does this today (the importer always writes an outer) |
| measured on `sparse-land-mini` | 3 sets: village 5 × 5 chunks of 256 m (1 m, 4 levels), farm 3 × 3, outer 31 × 31 of 260 m (20 m, 1 level); 0.88 M / 0.32 M triangles at the two edge cameras; a steady frame 0 B | — |
| rails | `SparseTerrainChunkSetsTests` (Fdp.Toolkits.Tests, ×3: the sets tile the outer with no overlap, the skipped cells = the collar rule from first principles, collar vertices meet outer and inset vertices, area sums to the outer's; every object in exactly one set; one-grid = one set) · `SparseTerrainMap3DFrameRail` (Xvfb: 3 sets, no sky on 45 rows across each inset's west edge, 0 B; a pick hits the ground in each set) — red-proved: the outer skipping one lattice cell too wide | the rail's terrain is the committed input set imported once per machine (by manifest hash) under the temp folder, no navmesh prefill |
| ~~⏳ still one-layout (zones' row)~~ | ⛔ SUPERSEDED `2026-12-25` by the rows above (ui's build kept at the unification): the whole-soup navmesh `Build` (by design). ✅ The 3-D chunks and apron: built by CE-5103 (§13 as built) | — |

**B4 — the world file names its insets (CE-5095 runtime half), as built `2026-12-24`:** `hrot.insets: [{name, heightGrid}]` (binary stores; an inset's rectangle IS its
store's extent) + `hrot.outer.heightGrid`; both need `schemaVersion` 2 (`TerrainWorldParser.CurrentSchemaVersion` = 2 — a build that understands 1 refuses a sparse terrain
loudly); `insets` excludes a top-level `heightGrid`; a name used twice fails. A piece with no base stands on the inset under it (`ParseGround` over the document's own
insets + outer); the terrain's own ground shapes carve each inset (`CarveInsets`). Rail `HeightStoreTests.CE5094_AWorldFileNamesItsInsets_AndLoadsAsASparseTerrain`
(red-proved: the parser not reading `hrot.insets`). ⏳ The IMPORTER side (the layout, the per-inset pipeline, the outer store) is B4 proper; the fixtures (B0 ②) can now
be written by the generator directly.

**B0 ② fixture + the B3 ② gate, measured `2026-12-24`:** `Hrot.Terrain.Import.Tests/SparseTerrainFixtureTests` writes `sparse-land-mini` as a sparse terrain straight from
`SparseLandMiniSynth.Height` (village + farm at 1 m, the 8 km outer at 20 m, `hrot.insets` + `hrot.outer`, `ringM` 100) — generated per run, ⛔ not committed (≈ 6 MB of stores).
⭐⭐ **The production factory (`RecastNavmeshFactory.Build`) bakes its fine navmesh over 2 512 tiles in 6.5 s — against the 470–480 s dense bake of the same 8 km (§6, Z5)**;
the village and the farm are walkable, the outer between has no fine mesh (the coarse bake's, B5). The tile count is the rail's gate; the time is reported (an outcome on
a shared VM). Its ground rail: exact at every inset and outer post, within 0.5 m in the seam (the outer grid's own interpolation of the hills).
⚠ The red-proof of the bake rail is the tile-source rail's (`CE5094_TwoInsets4kmApart`, the same mechanism) — re-proving it here would bake the dense 8 km window (~480 s), out of proportion (CLAUDE.md "proof is proportionate to risk").

**B4 ① as-built `2026-12-24` (CE-5095) — the input set's LAYOUT.** `manifest.json` carries §12's `layout` (`SetLayout` / `LayoutPart` / `LayoutInset`, `Hrot.Terrain.InputSet/Model.cs`);
such a set is `schemaVersion` 2 (a dense set stays 1; a layout without 2, or 2 without a layout, is refused). `InputSetLayout` owns `OuterHeights`, `InsetHeights(name)`,
`HeightFiles(dir)` and `RequiredFor(manifest)`; `HeightsGrid` takes the heights directory. `InputSetChecks` on a layout set: inset inside the outer · each grid covers its
bounds (an inset's ⊕ `ringM`) · rings apart (touching is apart) · ≤ 64 M posts · names unique, non-empty — and, added to §12's list, a grid's cell equals the layout's
`cellM` (two producers of one fact). ⛔ The posts limit is checked on layout sets only, so no dense set changes. `SparseLandMiniSynth.Write(dir, log)` writes ONE complete
set (outer 20 m, `village` and `farm` 1 m over bounds ⊕ 100 m, features once). ⛔ SUPERSEDED (§6): its `--part inset|outer|farm` parts and `insets.json` are removed —
only the CLI called them. ⛔ SUPERSEDED: `sparse-sea-mini` wrote parts and its own `insets.json`; it is one layout set now (see the end of this document). ⏳ The IMPORTER does not import a layout set yet (B4 ③): it passes the checks
and then fails on the missing top-level `heights/`. Rails: `InputSetTests` (`ALayoutManifest_…`, `SparseLandMini_IsOneSet_…`, `ABrokenLayout_IsNamed`).

**B4 ② as-built `2026-12-24` (CE-5095) — `PostGrid`, no behaviour change.** `Hrot.Terrain.Import/PostGrid.cs`: `Z`, `Cols`, `Rows`, `OriginX`, `OriginY`,
`Cell` (terrain-local metres); `Index`, `ColumnOf` / `RowOf`, `XOf` / `YOf`, `Nearest`, `Covering(box, margin)`, `Sampler()` (⭐ a snapshot copy of the posts).
`HeightStage.Resample` returns one (origin 0, cell 1); `HeightStage.Write`, `Corridors.Apply`, `Pads.Apply` and `WaterBedCarver.Carve` take it; the carver's
chamfer distances are metres (step = cell). `EntranceSteps`, `Bridges`, `PierPlan` read a ground function and `BrookCulverts` works on polygons — none
addresses posts. ⚠ For ③: `WetThreshold`'s "≥ 20 interior posts" is still a post COUNT (coarser cells sample fewer), and `Resample` still resamples the
manifest bounds at 1 m. Proof: 9 input sets (synth, OSM fixture, the committed `front-line`, `village-street`, `coast`, `airfield`, `vltava-reach`,
`te-osm-bridge`, `Stechovice`) import byte-identical before and after. Rails: `PostGridTests`.

**B4 ③④ as-built `2026-12-24` (CE-5095) — the importer takes a LAYOUT set.**

```mermaid
graph TD
  I["TerrainImporter.Import (one per set)"] -->|no layout| D["DenseGround: 1 grid"]
  I -->|layout| S["SparseGroundOf: a grid per inset, bounds + ringM"]
  D --> G["GroundStages: per grid corridors → pads → entrance steps → bridge plan,<br/>then brook cut + one level per body, then the water bed per grid"]
  S --> G
  S --> IS["inset store = grid cropped to the bounds"]
  S --> O["outer store: carved inset under it, ring lerp, outer source; water carve, ring and road posts locked"]
  S --> C["Composed: ground-only v2 world → TerrainWorldParser → GroundHeightAt"]
  C --> R["common: deck parts, piers, net re-elevation, world file, terrain.json, navmesh prefill"]
  D --> R
```
*Caption: one stage sequence, two callers; everything after the ground is one path.*

- Terrain-local = the OUTER bounds' south-west corner (equal to the manifest's bounds in land-mini). Water levels are taken once, from the first inset (ring included)
  that covers each ring vertex, else the outer source. `ImportReport` gains `Insets`, `BuildingsOutsideInsets`, `BridgesOutsideInsets`. The dense path's output is
  byte-identical (the same 9 sets), so `TerrainImporter.Revision` is unchanged.
- A source finer than half the cell is box-meaned (`HeightStage.Resample`).
- **Decks outside every inset are laid (D8, R-5077):** planned by `Bridges.Plan` on the COMPOSED ground (the ground-only v2 world), where no inset's plan already
  covers the deck's middle; parts, piers and the net's lanes exactly as the dense path's. `BridgesOutsideInsets` = the decks laid on the outer (informational).
- **A road on the outer (§15):** `Corridors.Apply` runs on the outer `PostGrid` first (the same rule, at the coarse cell); the inset ⊕ ring posts are then taken
  from the fine grids. ⚠ Its profile reads the NEAREST outer post, so on a coarse grid it is the outer source smoothed along the road — with a box-meaned source a
  narrow cut is already averaged away, and this does not bring it back.
- ⛔ SUPERSEDED as open items: B4 ⑤ (the `steepest` byte) is built (below); B4 ⑦ (the coastal sea polygon) needs no building, see the end of this section.
- ⭐ **B4 ⑦, measured `2026-12-25` (zones): there is no "mask but no polygon" sea to fill.** The importer writes `hrot.outer.seaLevel` ONLY from the set's `sea`
  water polygons (`TerrainImporter.Ground.cs:205-207`), and writes those polygons whole (§12) — so every imported sea has its drawn body; an OSM coast is assembled
  into a polygon before it (`CE13092`). 📐 `sparse-sea-mini`, outside its inset, mask-only vs polygon-only answers on a 50 m grid (159 184 points): 30 and 41
  differ, none farther than 50 m from the coast. ⚠ What is still possible: an AUTHOR's sea polygon smaller than the low ground connected to the edge — that
  part is sea to the readers and is not drawn. No shipped terrain has it.
- ⏳ **Still open:** `WetThreshold`'s 20-post interior is a count, so a narrow river on the outer takes the median rule.
- ⚠ Each inset's corridors read heights clamped at its ring edge; the outer 30 m of a ring can differ from a dense import.

Rails: `SparseTerrainFixtureTests` (land-mini imports, its river bridge a deck with the net's lanes on it; the village store equals a dense import of the village,
30 m in from the edge; the outer's posts, a levelled road among them; net and deck).

**B5 ① as-built `2026-12-24` (CE-5096) — `NavmeshBakeSettings`** (`FDP/Toolkits/Fdp.Toolkits.Navigation.Recast/NavmeshBakeSettings.cs`): one record of every recipe
constant; `Default` = the shipped recipe. `RecastNavmeshBaker.Settings` / `RecastNavmeshFactory.Settings` (the hull carve takes the factory's); `TileMetres` is now
read-only on both (the settings'). `DotRecastNavmeshProvider.MaxPath` comes from the settings (was a constant). ⭐ The key: the default adds nothing to the tile hash,
so every cached tile keeps its key (checked on 7 shipped terrains, coast's water layers included); any other record is appended to the hash WHOLE. ⛔ So a changed
DEFAULT needs a `BakeFormat` bump. ⚠ Not settings: the polygon's 6 vertices (the tile cache's format), the `Walk` flag, the walkable area id; the factory's `Layers`,
draughts and band-water / shore-link switches and the volume and link BUILDERS (inputs: the key holds what they produce); `MaxStraight` / `MaxWaypoints` (query
buffers — B6, with the outer's waypoint cap). Rails: `TileSourceEqualityTests.CE5096_*`.

**B5 ② + B6 ① point routing as-built `2026-12-24` (CE-5096) — the outer bake and the DOMAIN provider.**

```mermaid
graph TD
  H["hosts: CGF, SimHost, Editor, ImportCli, NavmeshPrefill"] -->|new RecastNavmeshFactory| F["RecastNavmeshFactory.Build"]
  F -->|no outer| P["DotRecastNavmeshProvider (as before)"]
  F -->|world.Outer| D["DomainNavmeshProvider"]
  D --> Fi["Fine: insets ⊕ rings (+ water layers)"]
  D --> Ou["Outer: OuterTileTriangles, NavmeshBakeSettings.Outer, Infantry + Vehicle"]
  S["SwitchableNavmeshProvider"] --> D
```
*Caption: composition inside the one factory every host already constructs.* ⛔ SUPERSEDES §2's and §11.2's separate `DomainNavmeshFactory`: the factory returns the
domain provider itself, so no host can lack it.

- **Routing** (`DomainNavmeshProvider`): inset / ring / outer as §11.2, ring = `InsetRingMetres`. A path needs both ends on one mesh (same inset, or both outer /
  ring); ⏳ across meshes = NO PATH until the portals (B6 ②). Masks with no land layer (boats) go to the fine provider (water layers unchanged, B7).
- ⭐ **Every outer answer checks its HORIZONTAL snap distance** (2 m, or `ProjectNear`'s radius): Detour's nearest-polygon search accepts any polygon whose bounding
  box meets the search box — 📐 land-mini: 901 of 1 029 river-centre points read walkable with no polygon over the river. Outer points take `GroundHeightAt`.
- **Versions**: `QueryVersion` = fine + outer. Tile versions: `INavmeshTileKeys.Coarse` and `INavmeshTileVersions.CoarseTileMetres` / `CoarseTileVersion` (one
  sequence); `CrossesChangedTile` asks both grids. `HasMeshAt` is on `INavmeshProvider` (default yes).
- **The outer is baked on a full build only**; a dirty rebuild keeps it. Its under-fire cost builders take (domain, layer) slots. A hull carve cuts the fine mesh and
  carries the outer. Outer provider: `MaxPath` 4 096, the same cap on corners, a truncated corner list reports incomplete.
- **Measured on land-mini**: outer 98 layer-tiles, 4–5 s (4 cores), 5 154 infantry / 6 539 vehicle polygons (Z1 measured ~800 / 900: `EdgeMaxLength` 12 m still
  splits contour edges every cell — a tuning item).
- ⛔ **Found and fixed (a B3 gap):** `BandWater` and `ShoreLinks` read the single-layout `GroundCells`, so a sparse terrain with water in an inset threw at bake
  (the importer's prefill too). They walk `TerrainWorldMesh.FineGroundCells` (one per inset ⊕ ring) now.
- ⏳ **Open:** portals (B6 ②); crossing links (B5 ③ — the river and the bridge are closed on the outer); outer decks and the steep cut in the soup; the fine bake
  of an imported land-mini takes ~75 s (gather time: the per-cell water cut against long river polygons).
- Rails: `SparseTerrainFixtureTests.CE5096_*`, `NavalLayerTests.CE5096_*`, `BuildingNavTests.CE5096_*`.

**B5 ② review finding — the fine soup's water cut (`2026-12-24`, measured):** the worker found the imported `sparse-land-mini`'s FINE bake at ~75 s. Measured cause:
`GroundBins.CutsCell` sent every ground cell inside a water polygon's BOUNDING BOX through `AddClipped`'s polygon clip — a meandering river's box (land-mini ≈ 600 m × 8 km)
covers the whole farm inset, and the brooks' many reaches (CE-5105) multiply it; the comment beside it assumed "at most ONE water surface". Fix: a water volume cuts a
cell only where its polygon OVERLAPS the cell (`TerrainWater.Overlaps`, binned — the same test the outer soup uses); buried volumes keep their box test.

| bake (fine) | box cut | overlap cut |
|---|---|---|
| imported land-mini | 80.0 s (gather 494 s thread) | ⭐ 15.6 s (gather 38 s) |
| test-town | 1.1 s | 0.9 s — ⭐ the same navmesh (0 of 574 tiles differ); only its tile keys change (the snapshot row re-keyed) |
| coast | 176 s | 159 s — 23 of 8 967 tiles differ (14 932 vs 14 935 polygons): Recast rasterising the same surface split differently at the water's edge |

⚠ Deliberate deviation from §17's "every shipped terrain's navmesh tile keys unchanged": terrains with water re-key once (their cached tiles rebake once); the walkable
surface is the same. Coast's bake is dominated by something else (still 159 s) — not chased here.

**B5 ③ as-built `2026-12-24` (CE-5096) — crossing links.** `CrossingLinks` (`FDP/Toolkits/Fdp.Toolkits/Navigation/CrossingLinks.cs`), baked into the outer mesh by
`RecastNavmeshFactory` (`CrossingLinkBake`, default on) on both land layers, radius 15 m, user id 5 000 000 +.
- **The road graph** travels with `OuterGround` (`Roads`, set once) — `TerrainFolderWorld.ReadWorld` attaches it, so a load and the importer's prefill bake the same
  links and keys, and every world copy keeps it (⇒ no new factory hand-off). Chains run through the two-segment nodes, so an edge split at its shape points is one road.
- **A link** = a run over cut outer cells, from the last open road sample (≤ 5 m apart) to the first after it. No link for a run that leaves the outer, enters an
  inset, or meets a junction before the road is open again.
- ⚠ **`NavPolyFlags.Cross` = 64**, not 32 (the shore link took 32 after §16 was written; Ford would be 128). Open to every filter, walked (`TraversalKind.Walk`).
- **Driven along the road:** the path carries the road's points between the link's ends (deck heights, else ground), and its cost is the road's length (`PlanPath`,
  `PathCost`, `PathCosts`). ✅ The A* prices the link by its road too: the filter adds (road − chord) as it leaves the link, from a link → length map built beside the
  mesh (`NavDoorways.CrossingPolys`, the door pattern). The outer provider now puts its own corners on the ground (`HeightAt`).
- ⏳ **The narrow pass has no link** — nothing cuts it (no water): men walk it, vehicles cannot until B4 ⑤'s steep cut. ⏳ A scenario overlay's own roads are not
  read; a blown bridge's link stays open until B5 ⑤.
- ⭐ **Tuning finding:** `EdgeMaxLength` is counted in whole cells — 12 m at 10 m cells splits every edge. Measured on land-mini: 12 → 5 154 / 6 539 polygons
  (infantry / vehicle), **100 → 714 / 884** (Z1's 792 / 917) and a 3× faster bake; 1 200 → 214 / 215. ✅ `NavmeshBakeSettings.Outer.EdgeMaxLength` = 100 m now.
- Rails: `CrossingLinksTests`, `SparseTerrainFixtureTests.CE5096_TheOutersBridge_IsCrossedOnItsDeck`, `…_TheNarrowPass_WaitsForTheSteepCut`.

**B5 ④ as-built `2026-12-24` (CE-5096) — areas on the outer** (`NavDoorways.OuterAreas`, stamped in this order: woods → built-up → streets).
- **Built-up:** the importer unites the buildings no inset holds, footprints grown 25 m, and writes `builtup` features; the parser hangs them on `OuterGround.BuiltUp`
  (not a surface: nothing else reads them — the 2-D plan does not draw them yet). Area id **36** (§16's 9 is the shallows). Priced like a wood: infantry 1.5×,
  tracked 4×, wheeled closed. Dense terrains are unchanged (byte-identical, 9 sets).
- **Streets:** each straight run of the road graph, one outer cell (10 m) each side, stamped as plain ground, only where it can meet a wood or a town.
- ⚠ **A man's 1.5× hardly turns him on open ground.** Detour prices a leg between polygon-edge midpoints, and the coarse mesh's open polygons are hundreds of metres
  across: 📐 a 500 × 40 m wood with a detour 1 % longer than the crossing was still crossed (at every edge length tried, 12 … 100 m). A 4× price (tracked) does
  re-route; wheels are closed outright. A tile size smaller than 1 200 m would bound polygons, but Detour links only to adjacent tiles (the crossing links).
- ⏳ The steep 20–46° band closed to vehicles waits for B4 ⑤'s store.
- Rails: `OuterAreasTests`, `SparseTerrainFixtureTests.CE5096_TheHamlet_IsBuiltUp_ItsStreetOpenToVehicles`.

**B5 ⑤ as-built `2026-12-24` (CE-5096) — a blown crossing is closed LIVE.** The door pattern, with no new state: the closed set is DERIVED from the view's
collapsed structures (`DoorStates.Damage`), read by `DoorAwareQueryFilter.PassFilter` at query time.

| what | as built |
|---|---|
| link ↔ deck | `CrossingLinks.Chains` keeps each point's road segment; `For` gives each `Crossing` the keys of the bridge rows (`terrain.json` `bridges[]`, CE-11075) one of whose segments its run is over — no geometry |
| the rows' way to the bake | `TerrainFolderWorld.ReadWorld` → `OuterGround.AttachRoads(chains, definition.Bridges)` |
| closed | a collapsed structure whose label is one of the link's keys (`BuildingDamageTable.AnyCollapsedLabelled`, the match `BridgeClosureSystem` makes) |
| `DoorStates.Of` | the damage table is now built for a world with buildings and no panel too (a deck has none) |
| `QueryVersion` | moves with the collapse's own rebake and publish (`CommitObstacles` → `SwitchableNavmeshProvider.Publish`; the outer is reused) — ⚠ not on the collapse's own tick: a query passing the doors is closed at once, the version follows the bake |
| movers | ⚠ no new re-plan: `BridgeClosureSystem` already re-plans a vehicle whose trajectory runs over a dropped segment, and the link is driven along those segments. ⛔ Nothing replans on `QueryVersion` |

- ⚠ A query with no doors (`null`) sees the bridge standing, as it sees doors as authored.
- ⚠ A deck row lists EVERY segment of its SUMO edges: a second crossing on the same edge closes with it (the road net drops those segments already).
- ⚠ A man ON FOOT crossing the link is re-planned only as far as `BridgeClosureSystem` sees him (`NavState` with a custom trajectory).
- Rails: `CrossingLinksTests.CE5096_ACrossing_IsClosedByItsOwnBridge_Only`, `SparseTerrainFixtureTests.CE5096_ABlownOuterBridge_ClosesItsCrossingLink_AndItsTruckReplans`, `CrossingLinksTests.CE5096_AWaterCrossingWithNoDeck_IsAGatedFord`.

**Decided by the user `2026-12-24` (R-5078):** woods on the OUTER mesh keep their 1.5× infantry price even though it barely re-routes a man there (coarse polygons are
hundreds of metres across, so a detour 1 % longer still loses to the wood) — 🔒 *"leave it as is"*. The outer is for travel; fighting in woods is the fine insets'.
Tracked vehicles (4×) re-route and wheels are closed, as built.

**§16 "Fords" as-built `2026-12-24` (CE-5096).** A crossing run over WATER that no deck carries (no deck walkable under any of its samples, no bridge row) is a
**`NavPolyFlags.Ford` (128)** link; every other is `Cross`. Walked as ground; in the filter's gated set, so CLOSED to every layer, men included.

- ⏳ **D3's seam:** `DoorAwareQueryFilter.WithFords()` — nothing calls it. The fine meshes' own water capabilities (`WithWater` for a man who `MaySwim`, `WithFording(band)`
  for a vehicle, VW-6b) do NOT open it; wiring one is D3 (R-3132).
- A ford link's flag is in its tile's cache key (a tile cached with the link open is not served).
- With the ford closed, a blown bridge on `land-mini` leaves no way over: `PathExists` false, cost max. ⚠ `PlanPath` still answers a PARTIAL path to the near bank (the
  provider's contract for any unreachable goal), and `RoutePlanner` takes it — so a mover does not yet report "no route" for it.

**Fine soup speed, second water finding (`2026-12-24`, measured):** a tile gathered on `sparse-land-mini`'s river took **333 ms** against 1–2 ms dry — `AddClipped`
subtracted EVERY footprint triangle of the river polygon from every piece (no per-triangle box test), splitting pieces along far-away triangles' edge lines. Each
footprint triangle now carries its box; one that misses the piece is skipped (it removes nothing). River tile 333 → 58 ms; **coast's fine bake 85 → 44 s** (44 of
8 967 tiles rasterise differently — the same surface, fewer splits); test-town's navmesh identical (0 of 574), its key snapshot re-keyed again.
⏳ Not fixed: a WARM load still gathers every tile to key it — land-mini's 2 518 fine tiles cost ~40 s of thread time (16 ms per tile in the parallel load against
1–2 ms alone: contention, plausibly allocation / GC in the gather) — the next sparse speed item. A whole-cell-under-water shortcut was tried and dropped (no gain,
and it changed one sliver).
⭐ **Warm load, step 1 (`2026-12-25`, terrain, measured with `WarmNavmeshLoadTests` on the COMMITTED `sparse-land-mini`, `HROT_WARM_PROBE=1`):** a warm load
allocated **3.66 GB** (≈ 1.45 MB per tile; ~30 gen-0 + 2–4 gen-2 collections). The baker's per-tile buffers (gather, clip, the infantry layer's joined copy, the doorway
volumes, the key's bytes) are now one set per worker thread (`RecastNavmeshBaker.TileScratch`, a `ThreadLocal` per bake) and `TerrainTileTriangles.Gather`'s
region lists are `[ThreadStatic]`; the Recast input arrays are made only for a tile that really bakes ⇒ **1.7 GB**, ~17 gen-0 / 1–2 gen-2. Keys are byte-identical
(the same stream hashed; Fdp.Toolkits Navigation.Recast + TerrainBake 192 / 192). ⏳ **The rest (1.66 GB) is inside `TerrainWorldMesh.BuildRegion`** — the gather alone
over the same tiles allocates it (5.1 M triangles ≈ 330 B each): the volume / water clip (`AddClipped`, `SubtractBand`, `ClipBy`'s lists and lambdas) and `Pieces`'
`SortedSet` — step 2. ⚠ Wall times were measured with the scenario suite on the same 4 cores and are not comparable (warm 7–10 s before and after).
⭐ **Warm load, step 2 (`2026-12-25`):** the clip RENTS every list from the thread's `ClipPool` and hands them all back at the end of `AddClipped` (nothing it makes
outlives the call); its half-planes are structs (`RightOf` / `LeftOf` / `Under` / `Over`, each the very expression its lambda was — no closure per edge); `Pieces`
sorts and de-duplicates the thread's one list (was a `SortedSet` + a list); `BuildRegion` walks its layouts by index (a `foreach` over the interface boxed an
enumerator per tile). 📐 **The gather alone 1 663 MB → 1 MB; a whole warm load 3.66 GB → ~150 MB, gen-0 collections ~30 → 1–2** — what is left is the cache's
tiles being read back (`DtMeshDataReader`, the load's real product). Keys unchanged (Fdp.Toolkits Navigation.Recast + TerrainBake + mesh 229 / 229, incl.
`TileSourceEqualityTests`). Rail `TileGatherAllocationTests` — a second gather of every `test-town` tile (water clipped) allocates 0 B (red-proved: the pool handing
out a new list ⇒ 8.4 MB). 📐 **Wall time, quiet machine, 4 cores** (the probe on `51d80656b6` before vs `b62697404f` after): warm **5.0–5.3 s → 3.5–4.3 s**; gather thread time ~40 s → ~15–18 s; allocation 3 664 MB → 100–128 MB; gen-0 28–29 → 1. Cold unchanged (11.7 vs 13.2 s, within noise).

**B6 ② as-built `2026-12-24` (CE-5097) — ring portals.** `DomainNavmeshProvider.Portals.cs` (the same class; no other type, no second factory).

```mermaid
graph TD
  Q["PathExists / PathCost / PlanPath / PathCosts"] --> J{"ends on one mesh, line clear of insets?"}
  J -->|yes| M["that mesh (as B6 ①)"]
  J -->|no| S["choose portals: PathCosts one-to-many"]
  S --> L["2 or 3 legs: PlanPathCore on fine / outer, joined"]
  L --> C["per-thread LAST route (PathCost then PlanPath = one plan)"]
```
*Caption: joining is a layer over the two meshes' own queries; nothing is stored on a mover.*

| what | as built | ⚠ deviation from §11.2, and why |
|---|---|---|
| portals | built in the provider's constructor (every publish, carve included): road chains × the ring's middle rectangle + every 100 m along it; fine `ProjectNear` ≤ one outer cell, then outer; sorted by (x, y); per inset and land layer; a ring with none ⇒ `PortalWarnings` + log | a portal keeps BOTH snapped points (≤ 10 m apart): the coarse polygon's point is not the fine one's |
| one portal | 2 one-to-many searches + 2 legs = 4 searches | — |
| inset → inset · through an inset | costs from both ends, then the middle mesh searched from the likeliest exit (fixes the entry) and from that entry (fixes the exit): 4 one-to-many + 3 legs (through: plus the direct outer plan) | ⚠ §8's "≤ 4 path searches" holds for one portal only; the choice of a PAIR is near-best, not exhaustive |
| PARTIAL | legs to the portal nearest by cost + straight line, then the last mesh's partial | — |
| `PathCost` | the joined route's own length | — |
| `PathCosts` | targets behind one ring: one search from the start over its portals, then one per distinct likeliest portal (≤ 8) over all targets; inset → inset one by one | ⚠ costs run up to ~8 % above `PathCost` (the search tree over huge coarse polygons); an outer target whose line crosses an inset keeps the ROUND cost |
| caps | a route ≤ 8 192 waypoints; a short caller span gets the route's head; `RoutePlanner.MaxNavWaypoints` 128 → 1 024 (a field, no stack buffer) | — |

- ✅ SUPERSEDED the same day by "B4 ⑤" below: a truck crosses the ridge along its roads.
- ⚠ Two ends in ONE inset whose fine mesh is split (the bridge outside the inset) are not joined through the outer.
- Rail: `SparseTerrainFixtureTests.CE5097_RoutesBetweenAnInsetAndTheOuter_GoThroughThePortals` (0 B warm).

**B4 ⑤ + the §16 steep rules, as-built `2026-12-24` (CE-5095, CE-5096).**

```mermaid
graph TD
  Src["carved fine grids (insets ⊕ rings) + the outer's SOURCE heights"] --> M["SteepStage (importer)"]
  M -->|"only if a cell is over 20°"| F["&lt;n&gt;.outer.steep · hrot.outer.steep"]
  F --> P["TerrainWorldParser → OuterGround.Steep (TerrainSteepGrid)"]
  P --> C["OuterCellCut: over 46° cut"]
  P --> A["OuterAreas: 20–46° = SteepArea (37), before the streets"]
  P --> X["CrossingLinks.For: cut OR over 20° ⇒ the road gets a link"]
  A --> Q["DoorAwareQueryFilter: SteepArea closed to vehicles"]
```
*Caption: one store, three readers; the thresholds are `TerrainSteepGrid`'s two constants, which the outer bake recipe uses too.*

| what | as built | ⚠ deviation, and why |
|---|---|---|
| the store | one byte per OUTER cell (whole degrees, saturating 90), header `HRTP`; a sample quad counts for every cell it covers, the steeper of its two triangles | written ONLY when a cell is over 20° (a flat or sea terrain's files are unchanged); importer revision 12 |
| the source | the carved fine grid where an inset ⊕ ring has one, else the outer input's own samples at THEIR resolution | ⚠ `InputSetChecks` demanded the outer heights' cell = the layout's `cellM`; it now allows FINER (§12's own box-mean rule needs it) |
| vehicles | the band area AND a crossing link wherever a road is over a 20°+ cell | ⭐ measured: the area alone leaves the pass road closed — the 20 m posts are over 20° there, and stamping an area never brings a dropped span back |
| the cliff | 📐 `sparse-land-mini`'s outer SOURCE is 20 m: the 12 m cliff reads 31° (vehicles closed, men walk it). From a 10 m source it reads over 46° and is cut | the committed set is unchanged; the cliff rail imports a 10 m-source set (`SparseLandMiniSynth.Write(…, outerSourceCellM: 10)`) |

- ⚠ A byte is the MAXIMUM over the cell: on real 1 m data a single ditch or kerb closes its 20 m ring cell to vehicles (over 46°, to everyone). Watch the first real
  import; a percentile is the fallback.
- ⚠ A road over steep ground gets no link when its run meets a junction before open ground (the crossing rule's existing limit).
- ✅ Land-mini: a truck goes (6300,4000) → (5800,4000) through the pass along the road; the narrow pass has its link; village → farm works for trucks.
- Rails: `OuterAreasTests.CE5095_SteepCells_CloseTheOuter_AndTheRoadKeepsThemOpen`, `SparseTerrainFixtureTests.CE5095_TheRidge_IsCrossedByTrucksOnlyByItsRoads`,
  `…CE5095_TheCliff_IsMarkedAndCut_WhenTheSourceSeesIt`.

**B6 ② fix `2026-12-24` (CE-5097) — a man coming in from the outer was held at the ring's outer edge** (`sp-walk-out-of-the-village`: FailedBlocked at x 6480).
- 📐 Measured in an in-process editor: the fine mesh stops an agent radius (0.3 m) inside the ring's outer edge, and its 2 m search box still reaches the points
  there; `ProjectToNavmesh` was fine-first, so it answered a snap 0.25–0.3 m off and never asked the outer. The walker's on-mesh guard
  (`ManualMotion.KeepOnNavmesh`, tolerance 0.05 m; armed whenever avoidance changes his step — a lone man's own speed clamp is enough) then held him, and a
  move with no replan fails after ~2 s.
- ✅ As built: `DomainNavmeshProvider.ProjectToNavmesh` / `ProjectNear` in a ring take the NEARER of the two snaps. ⛔ Supersedes "in a ring: fine, then outer" (§11.2).
- Rail: `SparseTerrainFixtureTests.CE5097_AManWalksFromTheOuterIntoTheVillage` (the whole navigation pipeline; the man needs a collider, or the guard never arms).

**CE-5104 as-built `2026-12-24` — a sea keeps its islands and bathymetry** (Z9, §19.10). Importer revision 13.

| what | as built |
|---|---|
| `WaterBedCarver` | in a sea only a post between level − 0.5 m and the level takes the profile; above ⇒ land, deeper ⇒ kept; an island is land to every body's distances |
| `SeaIslands` (NEW, importer) | ⭐ needed beyond the carve: water is its POLYGON to every runtime reader (the ground under it is cut away), so the islands' outlines (≥ 4 posts) are subtracted from the sea and it is cut into simple rings (north–south cuts through each hole) |
| 📐 `coast` | 62 355 posts differ by over 0.5 m (the beach shelf is now the DEM's), up to 15.9 m; some 650 000 more by under 5 cm; 25 islands cut out, 49 → 59 water bodies. The other eight shipped sets import byte-identically |
| 📐 `sparse-sea-tiny` | ONE sea over the map with the island inside (⛔ the four-rectangle workaround is gone): 60 780 posts up by over 0.5 m (the shoal keeps 3 m) |

- ⚠ A DEM whose sea SURFACE stands above the authored level reads as land. Watch a real coast's first import.
- ⚠ The naval beach scenarios were tuned on `coast`'s carved shelf: they are this change's gate.
- Rails: `WaterBedImportTests.CE5104_ASea_KeepsItsIslandAndBathymetry_AndShelvesOnlyTheSurface`, `…CE5104_TheSparseSeaTiny_KeepsItsIslandAndShoal`.

**`sparse-sea-mini` as one set, as built `2026-12-24`** (CE-5091, CE-5098). `SparseSeaMiniSynth.Layout()`: the `harbour` inset (1 m) in a 20 km outer (50 m), ring 100 m;
one sea over the whole map less the coast, the island and shoal inside it (CE-5104). Rail: `SparseTerrainFixtureTests.CE5098_TheSparseSeaMini_IsOneSet_AndImports`.

| 📐 measured (4 cores) | |
|---|---|
| the set | 8.8 MB (inset heights 8.2 MB, outer 0.6 MB) |
| import without the navmesh | 1 s; 7.2 MB written; the loader parses it in 0.1 s |
| navmesh, land layers + outer (`NavalDraughtM` = `ShipDraughtM` = 0) | 22 s (5 678 fine tiles; outer 18 tiles) |
| ⚠ navmesh as a load or the prefill bakes it (with the boats' layers) | **not finished in 30 min** (stopped): over 150 000 tile files, 1.2 GB — the `Naval` / `Ship` layers cover all 400 km² of sea |

⇒ ⛔ **Do not load `sparse-sea-mini` in a scenario until B7 ② (boats' layers inside insets only) is built.** It is the measured case for that step.

---

**CE-5098 (B7 ①/②) as built `2026-12-24`** — the outer sea as water; the boats' layers on the insets only. Water PORTALS (CE-5102) are NOT built.

| piece | as built |
|---|---|
| carried | the importer writes `hrot.outer.seaLevel` = the lowest level of the set's `sea` bodies (sparse sets only; importer revision 14); the parser puts it on `OuterGround.SeaLevel` |
| the mask | `TerrainWater.Sea.cs`: a flood over the outer posts below the level from the outer's edge, once; a cell is sea when a corner is flooded; a point is sea when its cell is, the outer ground there is below the level, and it is outside every inset (§12: an inset's water is its polygons) |
| readers | `At` returns polygons first, else one `sea` body — so `Contains` / `DepthAt` / `LevelAt` / `Any` / `Overlaps` and everything on them (surface and waves, naval bow check, `TerrainWaterGrid`, splashes, effects) see it unchanged. `TerrainWater.Of` caches per (outer, surfaces) |
| fine ground | ⚠ deviation from "no change in the soup": the sea has no polygon, so the soup clips ground below the sea level in an inset's ring. A cell wholly inside one water polygon is now dropped without clipping (`Drowns`; fine gather 75 → 35 thread-s on `sparse-sea-mini`) |
| boats' layers | `WaterTileTriangles.Regions` = the insets ⊕ ring that hold water; bounds and cells are clipped to them. Dense terrains: unchanged |
| not drawn | ⏳ a mask-only outer sea has no drawn water surface (`sparse-sea-mini` still carries its polygon) |

| `sparse-sea-mini`, 4 cores, measured | time |
|---|---|
| navmesh, cold (no cache) | 41 s: fine 16 s · Naval 7 s · Ship 9.5 s · outer 0.5 s · rest inputs/links |
| import WITH navmesh prefill (was: not finished in 30 min) | 62 s |
| load of that prefilled terrain | 13.6 s (4 583 of 5 548 tiles from the cache) |
| water grid / world read | 2.7 s / 0.06 s |

⇒ ⚠ the "loads in a few seconds" goal is **not met**: 14 s prefilled, 41 s cold.

---

**CE-5102 (B7 ②) as built `2026-12-24`** — the water portal (§17, §19.8). One `AirPath`, nothing new recorded.

| piece | as built |
|---|---|
| portals | `Motion/NavalPortals.cs`: every open water-grid cell outside an inset, within its ring, whose centre projects onto the boats' layer (≤ 2 m). Built on first ask per (navmesh, its version, hull), ⚠ not at publish |
| the ring | the boats' layer reaches `TerrainWaterGrid.BoatsRingM` = the inset's ring and at least one 50 m cell (a 20 m ring holds no cell centre) |
| closed cells | the open-water leg of a joined path plans with every cell whose centre is inside an inset closed |
| the choice | `NavalPlanner.ChoosePortal`: one `PathCosts` over all portals + one `WaterRoute.Distances` (a one-to-many Dijkstra); 0 B warm |
| the cases | one end strictly inside an inset and the other past its ring ⇒ joined, either way. Both ends past every ring ⇒ the water route, the navmesh not asked. Anything else ⇒ as before (layer, else water route) |
| ⚠ not joined | from one inset to another, and a deep hull (no layer): the plain water route |
| found by the rail | the sea mask excluded an inset INCLUSIVELY, so samples on its edge were dry and closed the ring's grid cells ⇒ the edge is sea now |

**`sp-boat-leaves-the-inset`** (`sparse-sea-mini`, input coordinates; terrain-local = + 10000): the boat at **(0, 8100)** in the harbour basin, ordered to **(0, 2000)**; its path (6.1 km) leaves the inset at y 7600 through the portal at about **(−25, 7575)**; ordered back, the same way in.

---

**CE-5100 (B9) as built** — far sight (§15.2).

| piece | as built |
|---|---|
| home | `TerrainWorld.FarSight.cs`; both public `GroundCrosses` forms branch to it for a ground length ≥ 825 m, so sight, fire (`QueryFire`), `UnderFireSight` and the LOS strategy share it by construction |
| ⚠ the bulge | deviation: the LINE is sagged, not each corner raised — the ray is cut into chords of ≤ 500 m (≤ 4 mm off the curve) and each chord runs the existing flat trace (insets, seam, outer, craters, buried). No second walk; the block-max skip is unchanged |
| joints | a chord end under traced ground is a crossing there (bisected) |
| the sea | asked beside the trace every 25 m where the sagged line is low enough: a `sea` body (outer mask or polygon) blocks below its level, unless an end of the line is itself under it |
| no ground traced | a flat terrain, off the grid, past the outer: a plane at the edge's height (the outer's sea level past an outer with a sea). ⚠ So on a FLAT terrain long lines are now blocked by the horizon |
| dead code removed | `TerrainWater.Drowns` (the mesh uses the shoreline-edge rule after the acro merge) |

---

**The load stall, `2026-12-25`** (found on `sparse-sea-tiny`, `sp-deep-hull-round-the-island`): the bake's tile loop already reported, but its INPUT stages (band water, vehicle water, links…) only advanced the count, and the director's stall clock compares the step's TEXT ⇒ 15 s of silence (over 30 s on a loaded machine). Now each stage and each water row calls `LoadProgress.ReportDetail` — worst silence 1.9 s. ⚠ The bake itself is NOT capped: a terrain with no outer still bakes the boats' layers over all its water (`sparse-sea-tiny`: 25 700 tiles per class, 82 + 147 s).

---

**B9's cost on non-sparse terrains, measured `2026-12-25`** (stepped headless editor, one thread, B9 off vs on at the same head, 2 runs each): `city-battle` (1.1 M sight traces, mostly short) — no difference; `gb-duel` on `coast` — `terrain.SegmentBlocked` 14 → 96 µs, the sight test 0.5 → 2.7 ms, because every chord under the HILLS' height stepped the sea polygon (286 vertices) every 25 m. Fixed: the sea is stepped only when a chord dips below the highest sea level, the plane only when it can leave the traced ground ⇒ 14.3 µs, 0.48 ms (within noise of B9 off). One trace, B9 off → on: flat 1 / 5 / 20 km 0.8 → 1.9, 2.5 → 6.9, 9 → 24 µs; outer sea 0.9 → 2.9, 1.6 → 10, 4.3 → 36 µs.

---

## The memory limits, SPLIT *(user, `2026-12-25`, R-5079)*

> 🔒 User, verbatim: *"import memory limit is not much of an issue; one time import cost (memory, time) is fine. the load is what matters (import on load falls into the import category limits) Target machines are 32GB or more. So for sure we need to split the limit."*

| limit | applies to | value |
|---|---|---|
| **import** | every import, an import on first use included | not gated: one-time memory and time are accepted |
| **load** | a node's load of an imported terrain | ✅ **approved** (user `2026-12-25`: *"yes, approved"*): ≤ 4 GB per node, ≤ 30 s for the 40 km set (32 GB machines, several nodes on one) |

⛔ SUPERSEDED: §17 B4's "imports under 2 GB peak" and "a synthetic 40 km sparse set under 2 GB" were a designer's target, not a ruling. The load limit replaces them (CE-5120).

## B4's §17 gate measured: importer peak memory *(`2026-12-25`, CE-5095, zones; 4 cores, 15 GB)*

Peak = maximum resident set of the importer process, a full import from the input set (`hrot-terrain-import`, navmesh prefill on).

| set | peak | wall | navmesh | gate (< 2 GB) |
|---|---|---|---|---|
| `sparse-land-mini` (8 km, 2 insets) | 441 MB | 13 s | 11.6 s, 5 036 tiles | ✅ |
| `sparse-sea-mini` (20 km sea, 1 inset) | 1 422 MB | 32 s | 30.5 s, 5 548 tiles | ✅ |
| `opensea --sparse` (40 km, 3 insets) | 🔴 **5 800–6 000 MB** (three runs) | 764–793 s | 757–786 s, 43 936 tiles, 19.8 MB | ❌ |
| the same, `--no-navmesh` | 813 MB | 7 s | — | every ground stage is within the gate |

**Where `opensea`'s time and memory go** (`dotnet-stack`, `dotnet-gcdump`, RSS sampled every 30 s):

```mermaid
graph TD
  G["ground stages: 7 s, 813 MB"] --> SB["ShoreBand (serial, ~510 s): a 4 m distance field over the WHOLE map, 10 000 × 10 000 cells:<br/>800 MB double[] while built, 400 MB float[] kept; a polygon test per cell"]
  SB --> BK["tile bake (parallel, ~250 s): RSS 2.5 → 6 GB; every layer's tiles held until the provider is assembled"]
```
*Caption: the importer's own stages are not the problem; the two large costs are inside the navmesh prefill, which the same code pays at load.*

- ⚠ **The "every tile held" reading is NOT what the heap shows** (`2026-12-25`, the mid-bake dump: 853 MB, capped at 10 M objects): baked tiles are ~10 MB (23 120 `DtMeshData`); the bulk is 117 484 `Int32[]` of ~6.8 KB (804 MB), 2.37 M `List<Vector3>` (~130 MB with arrays) and 1.57 M `List<int>` (50 MB) — the INPUT side. Their owner is not found yet (CE-5119).
- With a 1.9 GB GC hard limit the bake dies with `OutOfMemoryException` at 51 %: the live data is over the gate, so no GC setting passes it.
- ⚠ `ShoreBand` is `FDP/…/Terrain/WaterCells.cs` (backend's water code), not the importer's ⇒ not fixed here (CE-5118). The bake's held tiles are CE-5119.
- 🔴 **The editor does not load it:** headless, the load is aborted after 30 s without progress at `Terrain: navmesh inputs 1/11` (peak 1.3 GB at the abort). The importer's stack at that stage is `ShoreBand` (inference for the load).
- ⛔ SUPERSEDED (tracker): "`SparseSeaMiniSynth` still writes the old two-part set" — it writes the layout set since `bc6fda83` (§20 above). Regenerated `2026-12-25`: identical to the committed input; a re-import gives byte-identical stores, net, roads and world file. The seven sea scenarios pass (7/7).

### CE-5118 as built: the shore band is tiled *(`2026-12-25`, zones; cross-lane, backend's water code)*

```mermaid
graph TD
  S[each 256 m tile of the water box + 300 m] -->|no water on its cell centres| A[all in: no storage]
  S -->|centres wholly inside one water polygon| W[no land: not tested cell by cell]
  S -->|else: mixed| M[each 4 m cell tested: its land cells]
  A --> N{land within 2 tiles?}
  W --> N
  M --> N
  N -->|no| O[all out: no storage]
  N -->|yes| T[exact distance transform over the 5 x 5 tile window: one bit per cell]
```
*Caption: every reader asks only "within 300 m of a shore", so nothing farther is ever computed or kept.*

| measured, 4 cores | before | after |
|---|---|---|
| band build, `opensea --sparse` (40 km) | ~510 s; 800 MB while built, 400 MB kept | 11 s; 1.6 MB allocated, 0.3 MB kept |
| import, `opensea --sparse` | 764–793 s, peak 6 GB | 466 s, peak 3 703 MB, output byte-identical |
| import, `sparse-sea-mini` | 32 s, peak 1 422 MB | 23 s, peak 560 MB, output byte-identical |
| editor load, `opensea --sparse` | aborted as stalled at `navmesh inputs 1/11` | 🔴 past it: the terrain loads in ~6 min (peak 3.95 GB), then the node is ejected on a heartbeat timeout and the preview does not start |

Rail `NavalLayerTests.CE5118_TheTiledBand_IsTheDenseBand_CellForCell`: the old dense transform kept in the test as the oracle, every cell of the field, on an islet sea
and the committed terrains with water (red-proved: the apron one tile short).

### CE-5119: what the bake's heap held, and the fix *(`2026-12-25`, zones; `dotnet-dump`, `gcroot`)*

⛔ SUPERSEDED: "the prefill holds every baked tile" (above). The live arrays were rooted at
`RecastNavmeshBaker` → `TerrainTileTriangles` → `TerrainWorld` → `RegionIndex` → **`GroundBins`** → `List<int>[]`: the water triangles of a sea were filed in EVERY 32 m
bin of the map (1.57 M lists a world, four worlds); `TerrainWater`'s own bins had the same shape.

| fix | |
|---|---|
| `GroundBins`: a bin's water-triangle list is made on its FIRST ask (only a clipped cell asks) | same lists, same order ⇒ same soup |
| `TerrainWater`: a bin holding one body shares that body's one array | no list or array per bin |

| `opensea --sparse`, 4 cores, 15 GB | before CE-5118 | after CE-5118 | after CE-5119 |
|---|---|---|---|
| import wall | 764–793 s | 466 s | 369 s |
| import peak RSS | 6 GB | 3.7 GB | 4.3 GB (GC headroom; the runs vary) |
| live heap mid-bake | — | 700 MB | 306 MB |
| the same under `DOTNET_GCHeapHardLimit` 1.9 GB | OOM at 51 % | — | completes, peak 1 995 MB, 521 s |
| editor load peak | — | 3.95 GB | 2.8 GB (still fails, CE-5120) |

- The navmesh output is byte-identical on `opensea --sparse` and `sparse-sea-mini`.
- ⚠ **§17's "< 2 GB" is met only when the GC is told to keep the heap under it.** Without a limit the process takes what the machine offers (garbage from the tile
  bakes). Not set in the importer: a hard limit turns a bigger input into an out-of-memory failure — a user decision.

### CE-5120: why the 40 km set does not load *(`2026-12-25`, zones; read from the logs, no new run)*

425 s in the navmesh build (163 s gathering and hashing already-cached tiles, ~262 s preparing inputs), then the open-water grid runs without reporting progress and the
node is ejected after 5 s. ⛔ No navmesh streaming is needed (19.8 MB). The design is **DESIGN_Terrain_Import_UTM §14** (stamped load + saved inputs); the load limit
is R-5079 (imports not gated; ⛔ no GC hard limit). ⛔ SUPERSEDED above: "§17's < 2 GB is met only when the GC is told …" no longer gates anything.

