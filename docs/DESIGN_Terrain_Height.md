<!--STATUS
state: LIVE
build-state: BUILDING — §9 the large height store BUILT 2026-11-10 (L-3, CE-4365) · H1, H2, H3 BUILT 2026-10-10 (§5a, §5b as-built); H4 (basic-desert's ridge and wadi as a grid) BUILT 2026-10-15 (§5d, CE-3086); H3b + H5a–H5d BUILT 2026-10-11 (§5c: bridges, road heights, the highway-rest terrain, CE-1048); H4 and H6 to come. Leans TH-A..TH-H APPROVED (R-249); the library
  question settled by the Q0 spike (DESIGN_World_Query_Seam.md §5a: Bepu for objects, the height stays a grid).
updated: 2026-10-10 (rev 5 — §5b H2 + H3 as built. Rev 4 — §5a H1 as built, with its deviations argued. Rev 3 — §7 corrected by R-250/R-251: a real interface, Bepu not Jolt. Rev 2 — all leans approved; grounding is the entity's clamping flag + motion model, no zero rule
  (R-249, §4a); §7 the library question. Rev 1 — R-248: the flat ground is a temporary simplification; this file plans its removal)
current-answer: §8 (lean, 2026-10-17) the AMBIENT GROUND outside the terrain, from a SUMO net · §1 why · §2 INVENTORY · §3 the diagrams · §4 decisions with leans · §5 slices · §6 not verified.
stale-below: nothing.
known-rot: §7's rev-1 lean (Jolt; TerrainWorld's methods as the seam; Bepu rejected) — corrected by R-250/R-251, see its banner.
known-conflict: none. (Resolved 2026-10-15: CE-3086 built basic-desert's ridge and wadi as TH-G's grid, §5d — the Utility demo · DESIGN_Ground_Patches_And_Road_Blockage.md G-2 (a house with a pad stands ON it, not on the lowest ground — TH-C narrowed, once ruled)
  design's ramp plan is superseded there.)
related-designs:
  - designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §4 OWNS the change to the ground trace: earth blocks except inside a buried volume (CE-3591)
  - designs/modern-front/DESIGN_Earthworks_V_Trench.md — the V trench, the board floor and climb links for people (supersedes the 45° banks for people and the ramp-and-shelter dugout)
  - designs/modern-front/PLAN_Modern_Front.md — the modern-front programme; probes found slope ignored by speed and off the navmesh (CE-13003…13006)
  - docs/DESIGN_Map2D_Relief_Background.md — TH-H's deferred 2-D hillshade / contour layer: a shader over the loaded height grid
  - DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS the house pad and the crater as patches of this grid's tiles (copy-on-write); G-2 overturns TH-C for a house that carries a pad (once ruled)
  - DESIGN_Terrain_Import_UTM.md — importing a 6 × 6 km UTM terrain: this design's TerrainHeightGrid gains a tiled binary store
  - DESIGN_Body_Geometry_And_Ground_Contact.md — the gear height and resting pose (pitch/roll on a slope) of a CG-referenced
    body; the motion model that grounds an aircraft (§4a, R-249) uses it.
  - DESIGN_World_Query_Seam.md — owns the engine-neutral interface (IWorldQuery) GroundHeightAt is exposed through, and the
    library choice (Bepu inside the stand-in).
  - DESIGN_Terrain_World.md — OWNS TerrainWorld, the world file, the parser, TerrainWorldMesh and the queries; this file
    adds the ground height to them (one function, one grid) and changes nothing else about the model.
  - docs/blueprints/Architect_Question_81_SimHost_Test_Terrain_World.md — T1/T2 (APPROVED, R-181): "ground (flat or
    heightfield)", "Optional heightmap as ESRI ASCII grid. Referenced from the existing terrain definition JSON".
  - DESIGN_Terrain_Zones_And_Assets.md — owns the terrain asset (§2.1e: "later its terrain DB / heightmap / navmesh");
    the grid file is one more file in the terrain folder.
  - designs/navig-2/Navigation_Design_v2_0.md §14 — owns the tiled navmesh bake; a tile's key already hashes its OWN
    triangles, so relief changes only the tiles it touches.
  - designs/eqs-2/EQS_Design_v1.3_final.md §19 — EQS terrain sight and ground placement; inherits TH-D unchanged.
  - DESIGN_Building_Interiors.md — storeys, slabs, wall panels; TH-C sets where a building stands on a slope.
  - DESIGN_Map_3D_Mode.md §3.10 — the 3-D map reaches the ground only through the mesh and level 0, so it gets relief
    for free; it asked for this file.
  - DESIGN_Utility_AI_Demo_Scenarios.md — basic-desert's ridge and wadi (TH-G).
  - designs/promote-to-3d/3D_Cognitive_Spatial_Awareness_Promotion_Design_v1_1.md — "SimTransform.Position.Z is
    authoritative"; relief is what makes that true outdoors.
  - docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md — §11.1/§11.2 (V7/V8): the SUMO net's ambient ground lattice that §8 here proposes as the height fallback outside the terrain.
  - docs/DESIGN_Terrain_World.md — §9 (lean): sparse terrain — insets + a declared OUTER ground whose source may be flat, a coarse grid or the SUMO lattice; generalises §8 here beyond SUMO.
-->

# DESIGN — terrain height (removing the flat ground)

## 1. Why

🔒 **User, `2026-10-10` (`R-248`):** *"Terrain needs height. Current flat terrain bed is unbearable. never count with
terrain being flat, this is just current simplification that should be removed soon."*

📐 Today `TerrainWorld` has one number for the ground, `GroundZ` (`TerrainWorld.cs:93`), and every terrain file sets it to
0. The approved plan already allows height (Q81 T1/T2, `R-181`) — but no design, file slot, parser, tracker row or raster
asset exists for it.

## 2. INVENTORY — measured `2026-10-10` (graph CLI `search_code`/`search_graph` + grep; two sweeps)

⚠ `check_index_coverage` is not available through the CLI, so "every reader" below is graph + grep agreeing, not a
coverage proof.

| what | count | where |
|---|---|---|
| production reads of `GroundZ` | **9 in 6 places** | `TerrainWorld.cs:224,227` (`SurfaceZ`), `:248,249,270` (`SurfacesAt`, level 0); `TerrainWorldMesh.cs:57` (ground grid — the navmesh input); `BallisticsSystem.cs:175` (area-round burst plane); `StaticObstacles.cs:110` (copy); `WorldInfoReport.cs:47` (report) |
| the one writer | 1 | `TerrainWorldParser.cs:231`, from `hrot.groundZ` (`:71`) |
| queries that never test the ground | 3 | `SegmentBlocked` (`:314-360`, *"until a heightfield exists"* `:317-319`), `QuerySight` (`:382-435`), `QueryFire` (*"the ground is not an occluder"*) ⇒ a hill blocks neither sight nor fragments |
| flat defaults in the loader | 5 | building/wall/fence `baseZ` default to `groundZ` (`TerrainWorldParser.cs:117,127,149`); ground-floor slab test (`TerrainBuildingExpander.cs:36,100`) |
| callers already on the right seam | many | kinematics (`CarKinematicsSystem.cs:374,382`), spawn (`NetworkSpawningSystem.cs:221`, `ResolveLevel`), EQS (`EqsTerrainSight.cs:64`), cover (`TerrainCoverProvider.cs:98,210`), danger areas, LOS callers via `SegmentBlocked` ⇒ **follow with no edit** |
| `Z = 0` entering from outside | ~16 sites | 2-D destinations and waypoints (`CgfNodes.cs:281,422`, `HillAttackTankNodes.cs:300,490`, `VehicleCommandSystem.cs:64,86`, `ScenarioSpawnAdapter.cs:414`, SimHost UI); `RoutePlanner.cs:189-190` snaps at Z 0 with a ±4 m search (`DotRecastNavmeshProvider.cs:43`); `INavmeshProvider.cs:10` documents *"for flat-earth queries use Z 0"*; `TrajectoryPoolManager.cs:120-128` |
| an older height seam | 1 | `ITerrainProvider` + `TerrainQueryResolutionSystem` (an IG ground-clamp pipeline), installed only at `IgApplication.cs:2176`, no production caller found — and a clamp is what `R-182` ruled out |
| Stride | flat slab | `StrideHrotGame.cs:1006` *"DELIBERATELY not a heightfield"* — out of scope (U1: Stride untouched) |
| raster files in the repo | **0** | four terrains, all `"groundZ": 0` |

## 3. The design

### 3.1 Where height enters — module view

```mermaid
graph TD
  F["terrain folder: terrain.json + world.geojson + height.asc"] --> P[TerrainWorldParser]
  P --> R["AsciiGridReader (new)"]
  R --> G["TerrainHeightGrid (new)"]
  P --> W[TerrainWorld]
  G --> W
  W -->|GroundHeightAt| SZ[SurfaceZ / SurfacesAt / ResolveLevel]
  W -->|GroundHeightAt| MESH["TerrainWorldMesh.AddGround"]
  W -->|ground crossing| TR["GroundTrace (new, shared)"]
  SZ --> K[kinematics, spawn, EQS, cover, 3-D map draping]
  MESH --> NAV[navmesh bake, per tile]
  MESH --> M3[3-D map terrain]
  TR --> LOS[SegmentBlocked / QuerySight / QueryFire]
  LOS --> PER[perception, aim, fragments, area effects]
  W -->|GroundHeightAt| BAL[BallisticsSystem ground burst]
  IN["Z = 0 inputs: 2-D destinations, route legs"] -->|grounded at entry, TH-F| SZ
```

*What the picture shows that prose hid:* height reaches every consumer through **three** seams — `GroundHeightAt`, the
ground grid in the mesh, and one shared ground trace. Everything to the right of them (kinematics, spawn, EQS, cover, the
3-D map, the navmesh tiles) needs no edit. The only outside work is the `Z = 0` inputs at the bottom.

### 3.2 Classes — existing vs new

```mermaid
classDiagram
  class TerrainWorld {
    existing, TerrainWorld.cs
    +float GroundZ  (kept: the height where no grid covers)
    +TerrainHeightGrid? Height  (new)
    +float GroundHeightAt(x, y)  (new)
    +float SurfaceZ(x, y, zHint)
    +IReadOnlyList~float~ SurfacesAt(x, y)
    +float ResolveLevel(x, y, n)
    +bool SegmentBlocked(a, b)
  }
  class TerrainHeightGrid {
    new
    +Vector2 Origin
    +float CellSize
    +int Cols
    +int Rows
    +float[] Z
    +float Sample(x, y)  bilinear
    +bool Crosses(a, b, out float t)
  }
  class AsciiGridReader {
    new
    +TerrainHeightGrid Read(path)
  }
  class TerrainWorldParser {
    existing
    +TerrainWorld Parse(...)
  }
  class TerrainWorldMesh {
    existing
    -AddGround()  corners sampled
  }
  class GroundTrace {
    new, static
    +bool FirstCrossing(grid, a, b, out t)
  }
  TerrainWorld "1" o-- "0..1" TerrainHeightGrid
  TerrainWorldParser ..> AsciiGridReader
  AsciiGridReader ..> TerrainHeightGrid
  TerrainWorldMesh ..> TerrainWorld : GroundHeightAt
  TerrainWorld ..> GroundTrace : SegmentBlocked, QuerySight, QueryFire
  GroundTrace ..> TerrainHeightGrid
```

*What it shows:* one new data class and one reader; the grid is optional (`0..1`), so a terrain without one is today's
flat world, byte for byte.

### 3.3 Load and query — sequence

```mermaid
sequenceDiagram
  participant TL as TerrainLoadService
  participant P as TerrainWorldParser
  participant R as AsciiGridReader
  participant W as TerrainWorld
  participant K as CarKinematicsSystem
  TL->>P: Parse(terrain folder)
  P->>R: Read(height.asc) if terrain.json names one
  R-->>P: TerrainHeightGrid
  P->>P: building and wall baseZ = lowest ground under the footprint (TH-C)
  P-->>TL: TerrainWorld with Height
  K->>W: SurfaceZ(x, y, zHint)
  W->>W: ground candidate = GroundHeightAt(x, y)
  W-->>K: z on the hill, the roof or the slab
```

### 3.4 Bridges — a deck and two ramps on top of the height grid *(U-TH1, `2026-10-11`)*

> 🔒 **User, `2026-10-11` (U-TH1):** *"The requirement is for bridges mainly (could be a simple rectangular ramp) so the cars/people are
> not driving on height grid only. No import of complex 3d meshes. So your lean probably suffices."*

📐 **What a bridge already gets from the existing primitives** (measured `2026-10-11`):

| needed | exists | where |
|---|---|---|
| a deck to stand and drive on | ✅ `slab`: a walkable polygon with per-vertex Z (test-town's garage deck is one) | `TerrainWorld.cs:49-60`, `TerrainWorldParser.cs:181-186` |
| approaches linking the deck to the ground | ✅ `ramp`: the same with a sloped Z | same |
| the navmesh on the deck AND under it | ✅ slabs and ramps are baked; stacked spans are kept | `TerrainWorldMesh.cs`, `DESIGN_Building_Interiors.md:57` |
| a mover keeps to its own level (deck vs the road under it) | ✅ the motion side resolves a 2-D destination at the mover's level; rail `Q0b_A2DDestination_LandsOnTheSurfaceAtTheMoversLevel` (a deck vs the ground under it) | `NavigationIntentBridgeSystemTests.cs:98`, `DESIGN_World_Query_Seam.md` §5c |
| sight and fire see the deck | ✅ a walkable blocks a line that crosses it | `TerrainWorld.cs:47` |
| piers | ✅ `building` / `wall` prisms | `TerrainWorld.cs:23-45` |
| drawn in 3-D | ✅ the walkables are in the render mesh (S4: slab kind) | `TerrainLayer3D` |

⛔ **The gaps on a height grid:**
1. A ramp's low end must meet the GROUND, but walkable Z is ABSOLUTE only (`TerrainWorldParser.cs:184`). On relief the author would have
   to know the grid's height at each end.
2. ⛔ **SUPERSEDED the same day (U-TH2):** an earlier line here said a road crossing a bridge "is routed on the ground under it".
   Measured wrong for DRIVING: the movement model takes its Z from height queries, never from the navmesh or the path —
   `CarKinematicsSystem.cs:380-382` uses `SurfaceZ(x, y, current Z)`, the HIGHEST surface at or below the current Z + 0.6 m step
   (`TerrainWorld.cs:196-235`, `StepHeight` `:86`). A car on the road climbs the ramp at its foot (within the step) and stays on the
   deck, and a car under the bridge stays on the ground (the deck is beyond the step). What IS wrong is only the planned path's
   reported Z on a road leg: `RoutePlanner.HeightAt` snaps it from the navmesh around the ground (`RoutePlanner.cs:197-202`), so a
   road leg over a deck reports ground heights. The car ignores them (it follows the path's XY), but path readers such as the danger
   check and the gizmo see a road under the bridge.
3. **The road data has no height at all** — `RoadNode.Position` is a `Vector2`, a segment is a 2-D Hermite spline (`RoadNode.cs`,
   `RoadSegment.cs`, the JSON `position` is 2-D). ⛔ Searched `docs/` for road heights (relative or absolute): none found.

> 🔒 **User, `2026-10-11` (U-TH5):** *"Approved. Test terrain for height based terrain should include the bridges and roads over and under - for example a bridge above a highway leading to driver resting place on the other side of the highway, with proper navmesh so non-road (but navmesh) navigated entities can cross the highway as well."*
>
> 🔒 **User, `2026-10-11` (U-TH4):** *"Wait roads are leading over bridges how can we defer their height?"*
>
> 🔒 **User, `2026-10-11` (U-TH3), on TH-J and TH-K:** *"Approved."*
>
> 🔒 **User, `2026-10-11` (U-TH2):** *"a thought roads node have height already (either relative to terrain height or absolute — i like
> relative ones), independently on the navmesh … i thought … that vehicle follows a road, it drives over the height queries not navmesh
> queries, and that navmesh is not used for height by the movement model. … will the navmesh be created both on the bridge ramp as well
> as the terrain under it? Both required. How to ensure the navmesh builder find the ramp to terrain connection?"*

| # | question | ⭐ lean | rests on | rejected |
|---|---|---|---|---|
| **TH-I** ✅ | the ramp's ends on relief | an optional **ground-relative height** on `slab` and `ramp` vertices — `"aboveGround": h` (one value) or per vertex — resolved against the height grid when the terrain loads; absolute Z keeps working unchanged. A ramp then reads "0 at the bank, 6 m at the deck", wherever the bank is | the parser reads absolute Z only (`:184`) · U-TH1 *"your lean probably suffices"* | importing 3-D meshes (U-TH1: no) · splitting a straight ramp at the grid's cells — a bridge approach is a straight slope by design; splitting is only needed for a sidewalk that must follow relief, which is not the requirement |
| **TH-J** ✅ | a road over a bridge | ⭐ **the road leg's reported Z follows the SAME rule the car drives by**: each sampled road point takes `SurfaceZ(x, y, previous point's Z)` starting from the entry point's surface — no navmesh. No road data change is needed for driving. ⛔ *(its deferral of road heights is SUPERSEDED by TH-L, U-TH4: chaining from the entry fails when a vehicle JOINS the road on the wrong level)* | `CarKinematicsSystem.cs:380-382` · `RoutePlanner.cs:197-202` · U-TH2 | ⛔ SUPERSEDED: per-node road heights as the fix — not needed, the car never reads them · the navmesh snap — it answers "where can I stand near the ground", not "which level is this road on" |
| **TH-K** ✅ | the navmesh on the deck AND under it, and the ramp joining the ground | ⭐ **(a) both levels:** Recast keeps every walkable span in a column, so the deck and the ground under it are baked as long as the free height between them is at least the agent height (Infantry 1.8 m, Vehicle 2.0 m, plus one 0.2 m cell) — a lower deck correctly blocks the space under it. ⭐ **(b) the join:** Recast links neighbouring spans only within the agent's step (Infantry 0.4 m; Vehicle **0.1 m**, below the 0.2 m cell height, so effectively NONE) — the ramp's foot must therefore be continuous with the ground, not merely close. ⭐ Make it continuous by construction: **the ramp's foot is buried** — extended about 1 m past the bank and sunk 0.3 m below the ground (TH-I's ground-relative heights make that one number) — so the walkable top surface is max(ground, ramp), joined along their intersection whatever the grid's triangulation. ⭐ **(c) the slope:** a vehicle ramp no steeper than the Vehicle layer's 20° (a 6 m deck needs at least about 16.5 m of ramp); the parser warns otherwise | `RecastNavmeshBaker.cs:66-87` (agent radius, slope, step, height), `:112-121` (cells 0.3 / 0.15 m, height 0.2 m) · `TerrainWorld.cs:196-235` (the same buried foot works for the movement model: ground until the ramp emerges, then the ramp) | relying on the foot meeting the ground exactly — between the ramp's two foot vertices the 2 m grid bends, a few centimetres off is already beyond the vehicle step · an off-mesh link at each ramp foot — a second mechanism for what the geometry can give |

| **TH-L** ✅ | ⛔ *the deferral of road heights is SUPERSEDED (U-TH4)* — the road carries its own level | ⭐ **each road node gets an optional ground-relative height** (`aboveGround`, default 0 — today's behaviour). A road point's height is resolved in two steps: (1) a NOMINAL height — each node's ground + its `aboveGround`, interpolated linearly along the segment in absolute metres; (2) **snapped to the real surface nearest that nominal height** (`SurfaceZ` with the nominal as the hint). A bridge's end nodes sit at the banks (`aboveGround` 0, or +h at a ramp top), so the nominal runs level with the deck and snaps to it; a road down in the valley snaps to the valley floor, the deck being far above. ⭐ **Every place a vehicle JOINS a road takes the road's resolved height**: the route planner's access and exit points (instead of the unit's level), the road leg's points (replacing TH-J's chaining from the entry), and a vehicle spawned on a road (`VehicleCommandSystem` — instead of level 0). The data: `RoadNodeJson` gains `aboveGround`, `RoadNode` a height field (a road-network schema bump with a migration, defaults 0) | measured failures: 2-D nearest access (`RoadGraphRouter.cs:30-44`) + the unit's level at the access point (`RoutePlanner.cs:143`); 2-D spawn on level 0 (`VehicleCommandSystem.cs:61`) · U-TH2 *"i like relative ones"*, U-TH4 | pure relative node heights with no snap — over a valley the deck's height above the ground changes along the span, so interpolating relative values (0 at both banks) gives 0 mid-span · absolute node heights — the user prefers relative, and absolute breaks when the grid is re-surveyed · a per-segment "on structure X" reference — needs bridge identities in the road data, the snap gives the same answer with one number |

🔴 **Measured `2026-10-11` (H5b):** on the Infantry layer the deck, the ground under it, both buried feet and the passage under the
bridge all bake (`TerrainHeightTests.H5b_…`). ⛔ The **Vehicle layer bakes nothing on ANY slope** — its 0.1 m step is below the 0.2 m
voxel, so Recast's climb is 0 cells and every span on relief is filtered as a ledge (`CE-1048`, lean: a 0.3 m vehicle step).
⚠ **Not verified:** that the buried foot bakes for vehicles (blocked by `CE-1048`), and that a deck high above
relief keeps the navmesh tile height range (`RecastNavmeshBaker.cs:328` sizes it from the highest surface + agent height).

## 4. DECISIONS

| # | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **TH-A** | the source file | ⭐ **ESRI ASCII grid** (`ncols`, `nrows`, `xllcorner`, `yllcorner`, `cellsize`, `NODATA_value`, then rows of heights), **local metres**, one file in the terrain folder, named from `terrain.json` — exactly Q81 T2 (approved) | GeoTIFF — needs an imaging library · a TIN in the GeoJSON — hand-authoring thousands of points · SRTM/DTED — geodetic, `R-181` says local metres |
| **TH-B** | the model | ⭐ `TerrainHeightGrid` (a float array, bilinear `Sample`) held by `TerrainWorld`; **`GroundHeightAt(x, y)`** = grid sample, else `GroundZ`; the 9 reads go through it | adopting the IG's `ITerrainProvider` — batched, asynchronous, unwired, and built for the clamp `R-182` ruled out · a second height service — `R-181` says one world model feeds every query |
| **TH-C** | buildings on a slope | ⭐ a building, wall or fence with no explicit `baseZ` stands on the **lowest ground under its footprint** (no gap under the downhill side; the uphill side sits in the slope, which the ground cells inside the footprint already skip) ⭐ **Amended `2026-11-16` (CE-5014 / CE-5015, user: *"the wall should follow the slope"*):** a free WALL / FENCE / HEDGE line on relief STEPS with the ground — a segment whose ground varies more than 0.25 m is cut into pieces ≤ 2 m, each on the lowest ground under IT (one panel per segment on flat ground, or with openings, or an explicit `baseZ`); and an OVERLAY (a scenario's drawn terrain, which carries no grid of its own) stands its pieces on the BASE terrain's relief (`TerrainWorldParser.Parse(…, groundOf)`) — before it, they stood at `groundZ` 0, under a hill. ⚠ A breach saved by panel rank on a sloped wall before this lands on a different piece (rank = piece now, segment before). | the ground at the centre — leaves the downhill side floating |
| **TH-D** | sight and fire over hills | ⭐ one shared, allocation-free **`GroundTrace`** (march the segment cell by cell against the grid) called by `SegmentBlocked`, `QuerySight`, `QueryFire`; ballistics bursts at `GroundHeightAt` instead of a plane | per-caller ground tests — three copies · leaving LOS flat — a hill would not hide anyone, which is the point of relief |
| **TH-E** | navmesh | ⭐ the mesher samples each ground cell's corners — the only bake change; per-layer slope limits already exist (infantry 60°, vehicle 20°); the vertical search box (±4 m) is centred on the **grounded** hint, not on 0 | a separate terrain navmesh source — the tiled bake already takes one triangle soup |
| **TH-F** | `Z = 0` inputs | ⭐ ground them **where they enter** (2-D destination, route leg, UI drag, `VehicleCommandSystem`): `ResolveLevel(x, y, 0)`; `INavmeshProvider`'s *"use Z 0"* note becomes *"pass the ground height"* | grounding inside every consumer — the same fix many times |
| **TH-G** | test terrains | ⭐ a small **sloped fixture** for rails, and `basic-desert`'s ridge and wadi as a real height grid (proposal to the backend lane's CE-3086, which plans them as ramps only because no heightfield existed) | ramps as fake hills — the workaround this file removes |
| **TH-H** | what is NOT in this design | ⭐ Stride stays flat (U1); a 2-D hillshade or contour layer and terrain streaming/tiles come later; the dormant IG clamp pipeline is retired in a follow-up, not reused | — |

## 4a. Who puts an entity on the ground — 🔒 `R-249`

🔒 **User, `2026-10-10`:** *"Whether entity should be ground clamped needs to be controlled by its 'ground clamping enabled'
realtime flag and its motion model, not by adding exception for zero coordinate. Motion model usually lifts such entity on
the ground anyway."*

| | |
|---|---|
| ⛔ | no special case for a saved `Z = 0` — a loaded entity keeps the Z it was saved with |
| ⭐ the motion model | grounds as it moves: `CarKinematicsSystem` already sets Z from `SurfaceZ` every step (`CarKinematicsSystem.cs:370-375`, W8/`R-182`) |
| ⭐ the flag | the per-entity, runtime **ground-clamping flag** decides whether an entity is held to the surface at all. 📐 One already exists: `GroundClampingConfig { Mode: Auto/ForceOn/…, BaseRequiresClamping }` — TKB default (1 = ground vehicle, 0 = aircraft), overridable at runtime over DDS (`GroundClampingOverrideTranslator`) (`GroundClampingConfig.cs:12-35`) |
| ⚠ the gap | today that flag drives only the dormant IG clamp pipeline (`TerrainQuerySubmitSystem.cs:45`), and the motion model grounds regardless of it ⇒ the motion model must read the flag (an aircraft keeps its altitude) — H1 |

⚠ `R-182` ("no ground clamp") ruled out a SEPARATE clamp step; `R-249` keeps that — the flag is read BY the motion model,
not by a second system.

## 5. SLICES

| slice | delivers | proves |
|---|---|---|
| **H1** ✅ | `TerrainHeightGrid` (+ its ASCII-grid reader), `GroundHeightAt`; the reads routed; the mesher on the grid's cells; TH-C defaults; the clamping flag in the movement model; the sloped fixture — §5a | an entity drives up a hill (kinematics, unchanged), spawns on the slope, the navmesh follows it — and every existing flat terrain is byte-identical |
| **H2** ✅ | the ground trace (`TerrainHeightGrid.Crosses`) in the three queries; rounds and fragments stop at a hill — §5b | a hill blocks sight and fragments |
| **H3** ✅ | road legs, road access points and the 2-D spawn command on the real ground; the navmesh search centred on it; 2-D move orders already resolved by Q0b — §5b | 2-D orders and route legs work on a hill |
| **H4** ✅ | basic-desert's ridge and wadi as a grid — §5d | the utility demos on real relief |
| **H3b** ✅ | a frame-rail shot of a REAL height-grid terrain (the sloped fixture) through the 3-D map | the 3-D renderer draws relief from a grid, not only from a height function |
| **H5a** ✅ | TH-I: `aboveGround` on `slab` / `ramp` (one value or per vertex), resolved against the grid at load; TH-K: the buried ramp foot (extended ~1 m, sunk 0.3 m) and the slope warning (vehicle ramp > 20°) | parser + `SurfaceZ` rails: the foot is continuous with the ground on a slope |
| **H5b** ✅ | TH-K bake proof: a bridge on the sloped fixture baked on the Infantry AND Vehicle layers — the deck, the ground under it (clearance ≥ agent height + one cell), the ramp foot joined; a path from bank to bank over the deck and one under it | the navmesh finds both levels and the join, on both layers |
| **H5c** ✅ | TH-L: road nodes' `aboveGround` (road-network schema + migration), the nominal-then-snap resolve; the route planner's access / exit points and road legs and the vehicle spawn on a road take it (TH-J's no-navmesh rule, now from the road's own level) | a unit under the bridge sent along the deck road climbs a ramp to it; a car spawned on the bridge road stands on the deck; a road over the deck reports the deck, one under it the ground |
| **H5d** ✅ | ⭐ **the test terrain `highway-rest`** (U-TH5): a height grid with gentle relief; a multi-lane **highway** at grade; an **overpass** — a deck slab about 6 m up with a buried-foot ramp each side — carrying a local road from the near side to a **drivers' rest area** (a parking surface and a building) on the far side; the navmesh over the deck, so a non-road, navmesh-navigated entity (infantry, an off-road vehicle) crosses the highway by the bridge; the highway under the deck with vehicle clearance. Live rails: a car on the highway passes under the deck; a car on the local road crosses over it into the rest area; a soldier walks from the near side to the rest area over the bridge; a 3-D frame-rail shot | over and under, road and navmesh, end to end on relief |
| **H6** | the 3-D terrain mesh in chunks with a distance level of detail — only when a grid larger than a few hundred metres lands (H4 or a real map) | a 2 km grid draws without a 170 MB single mesh |
| — | *deferred:* imported 3-D meshes (U-TH1: no) | — |

⭐ Gates: the terrain feature suites first (`TerrainWorldTests`, the Recast and SimHost terrain tests — about 35 asserts assume
ground 0 and stay green on flat terrains), then new rails on the sloped fixture.

## 5a. H1 — as built `2026-10-10`

| piece | as built |
|---|---|
| the file (TH-A) | an ESRI ASCII grid beside the world file, named by **`hrot.heightGrid`** in the world file; read through the new `TerrainAssets.ReadFile` (bare names only); a corner origin becomes the first cell's centre, the north row first, NODATA takes `groundZ` |
| the model (TH-B) | `TerrainHeightGrid` (samples, two triangles per cell split south-west → north-east, the edge holds outside); `TerrainWorld.Height` + **`GroundHeightAt(x, y)`**; `SurfaceZ` and `SurfacesAt` take the ground HERE (level 0 = the ground at (x, y)); `StaticObstacles.With` carries the grid; `TerrainWorldQuery.GroundHeightAt` answers from it |
| the mesher (TH-E) | with a grid, the ground cells ARE the grid's cells (origin and size) and every corner sits on it — so the navmesh, the future 3-D terrain and `GroundHeightAt` are one surface; without a grid, unchanged |
| buildings and walls (TH-C) | no explicit `baseZ` ⇒ the lowest ground under the footprint (corners + every sample inside) / along the wall; a template building resolves it on its rotated footprint inside the expander, and its ground storey gets no slab when it stands on that ground |
| bounds | a file with no `bounds` includes the grid's extent |
| the clamping flag (R-249, §4a) | `CarKinematicsSystem` holds an entity to the surface only when its `GroundClampingConfig` says so; no flag = clamped, as before |

**Deviations, argued:** ① the grid is named in the **world file**, not in `terrain.json` (TH-A said the latter): it REPLACES the
world file's `groundZ`, so the world file describes its whole ground and the parser — which sees only the world file and the
terrain folder — needs no second input. ② the mesher **adopts the grid's cells** instead of sampling its own 2 m cells: two
triangulations of one surface disagree between samples, and the navmesh, the drawn terrain and the movement model must agree.

**Finding:** ⚠ `GroundClampingConfig` has **no production producer** — its comment says *"seeded from the TKB blueprint"*, but no
translator adds it (graph + grep: only tests and the dormant IG pipeline). ⇒ today every entity is clamped exactly as before; an
aircraft keeps its altitude only once something gives it the flag. Filed with the TKB/air-domain work, not built here.

**Gates:** the 7 new rails (`TerrainHeightTests` ×5 on `SlopeFixture`, `CarKinematicsSystemTests.H1_…` ×2) pass; regressions on
H1: `Fdp.Toolkits.Tests` **3038/3038** (+1 skip), `Hrot.SimHost.Tests` all executed pass (count varies per run, `CE-1038`),
`Hrot.Editor.Tests` **474/474** (+2 skips).

## 5b. H2 + H3 — as built `2026-10-10`

**H2 (TH-D) — a hill blocks sight and fire.** `TerrainHeightGrid.Crosses(a, b)` walks only the cells under the segment
(Amanatides–Woo, the segment first clipped to the grid) and tests their two triangles (Möller–Trumbore) — allocation-free, no
memory beyond the grid; a hit within 5 cm of either end is that end touching the ground, and an end UNDER the ground is a
malformed query, not an occluder. It is ONE helper the three queries share:

| query | a hill in the way |
|---|---|
| `SegmentBlocked` (perception, EQS, aiming, danger areas) | blocked — the yes/no form stops at the first cell |
| `QuerySight` (diagnostic) | a `"ground"` crossing, transmittance 0 |
| `QueryFire` (rounds, fragments, blast) | a `"ground"` crossing of `GroundResistanceMmRha` (stops anything); its `TopZ` is the **crest** along the whole line, so `AreaEffect.TerrainShadow` diffracts a blast over the hill like over a wall; not a closed barrier |

⇒ every consumer moved onto `IWorldQuery` (Q1/Q2) gets hills with no edit. Without a grid nothing changes (no line between two
points above a flat ground can dip under it).

**H3 (TH-E/TH-F) — points that arrive 2-D stand on the real ground.**

| entry point | as built |
|---|---|
| 2-D move orders | ✅ already Q0b: the brain flags them, `NavigationDestination.Of` resolves them |
| road legs (`RoutePlanner`) | `RoutePlanner.World` (set by both production callers — `PathfindingSolverSystem`, `DangerAlongRouteSolve`); a road node's height = the navmesh snapped **from the ground there** (the ±4 m search box now centred on the real ground, not on 0), else the ground; the road's entry/exit points stand on the surface at the level of the end they serve |
| the 2-D spawn command (`VehicleCommandSystem`) | the vehicle is born on level 0 at (x, y), and so is its idle destination |
| `INavmeshProvider`'s contract note | *"for flat-earth queries use Z 0"* replaced by *"never pass Z = 0 meaning on the ground — pass the ground height"* |

**Left, named:** `TrajectoryPoolManager.Lift` still lifts 2-D trajectories to Z = 0 — harmless while the movement model takes Z
from the surface each step, but a reader of trajectory Z would be wrong; the SimHost UI's built-in scenarios spawn at Z = 0
(their entities are grounded by the movement model once they move, R-249; a static one is not); the route-waypoint up-axis
question (§6) is still open.

**Gates:** 10 rails on the slope and the ridge (`TerrainHeightTests` H1 ×5 + H2 ×3 + H3 ×1, `FormationCreationTests.H3_…`) pass;
regressions: `Fdp.Toolkits.Tests` **3043/3044** (+1 skip), `Hrot.SimHost.Tests` **1177/1180** (3 skips), `Hrot.Editor.Tests`
**474/476** (2 skips) — all green. ⚠ The cluster integration suite was NOT re-run for H2/H3 (its last run, 148/150 with the
pre-existing `CE-1036`/`CE-1037`, was H1's).

## 5c. H3b + H5a–H5d — as built `2026-10-11` (bridges over a height grid, road heights, highway-rest)

| built | where |
|---|---|
| **H5a** TH-I: `slab` / `ramp` take `"aboveGround": h` or `"zRef": "ground"` (`z` / per-vertex Z read above the ground), resolved against the grid at load; absolute Z unchanged. TH-K: a ground-relative ramp vertex at 0 is SUNK `RampFootSink` (0.3 m) below the ground. A ramp steeper than the vehicles' 20° loads with a warning (`TerrainWorld.Warnings`, logged) | `TerrainWorldParser.cs` (slab / ramp case, `MaxSlopeDegrees`), `TerrainWorld.Warnings` |
| **H5b** the navmesh on a bridge: deck, ground under it, both buried feet joined, passage under — on BOTH layers | rails `TerrainHeightTests.H5b_*` |
| **CE-1048** the Vehicle navmesh step 0.1 → **0.3 m** (≥ one 0.2 m voxel): the layer was EMPTY on any slope | `RecastNavmeshBaker.cs` Vehicle profile; `H1_TheNavmesh_BakesOverTheSlope…` now asserts each layer |
| **H5c** TH-L: `RoadNode.AboveGround` (JSON `aboveGround`); `RoadHeights` — the nominal (nodes' absolute heights carried along the segment, or ground + interpolated above-ground, whichever is higher) snapped by `SurfaceZ`; the route planner's access / exit points and road legs (TH-J: no navmesh snap) and a vehicle spawned on a road (`VehicleCommandSystem.OnRoadHeight`) take it | `Navigation/RoadHeights.cs`, `RoutePlanner.cs`, `RoadGraphRouter.EmitLeg` (segment-aware), `CarKinem/Road/*` |
| **H5d** `Recipes/Terrain/highway-rest`: a 400 × 300 m grid (gentle relief), an east–west 4-lane highway at grade, an overpass (deck 6 m up, two 40 m buried-foot ramps, two piers on the verges) carrying the local road from the near side to a drivers' rest area (a rest stop, a picnic wood); `*.asc` grids now ship with the build | the terrain folder; `Hrot.AI.Behaviors.csproj` content include |
| **H3b** a 3-D frame rail on the REAL grid: relief, the overpass, a car on the deck, one on the ramp, a truck on the highway under it | `Map3DFrameRail.H5d_HighwayRest_In3D…` (`map3d-9-highway-rest.png`) |

⚠ **Deviations, argued:** the ramp's foot is **sunk, not also extended** — sinking alone makes the top surface max(ground, ramp), so
the join is continuous wherever the grid bends; the visible start moves about 1–2 m inside the outline, so an author draws the foot
that far past the bank. · The road file's schema version is **not bumped**: `aboveGround` is an optional additive field and a v1 file
without it reads as before. · TH-L's nominal is the **higher of** the carried and the draped height (the design said the carried one):
carried alone dips under a hump between two nodes, draped alone drops into a valley under a bridge.
🔴 **Found on the way:** `LitShader.Shared` survived a closed window, so a second 3-D frame rail in one test run drew only the sky (a
GL program dies with its context, its stale id still reads valid; GLFW reuses the window address). Fix: `LitShader.Reset()`, called
by the rails after opening a window.
**Gates:** `TerrainHeightTests` 21/21 (H5a 3, H5b 2, H5c 3, H5d 3) · `CarKinematicsSystemTests.H5d_*` (a car climbs the ramp onto the
deck over the highway; a car on the highway passes under it on the ground) · the 3 frame rails · Toolkits full 3056/3057, SimHost
1177/1180 with the new vehicle step.

## 5d. H4 — basic-desert's ridge and wadi on the grid *(`CE-3086`, backend, `2026-10-15`; TH-G, R-249)*

![basic-desert top view: the ridge south of the track, the wadi at x = 520, the U5 sight lines and the U6 groups clear of both](img/terrain-h4-basic-desert.svg)

*What the picture shows that prose hid: the relief had to fit in the gaps the three desert demos leave. The ridge sits between the
track and the compound, west of the U5 Bradley-to-T-72 line; the wadi runs east of everything but the air strike's targets (which
stand past the map edge).*

| piece | as built | why there / why that size |
|---|---|---|
| the grid | `basic-desert.heights` (HRTH v1), 601 × 601 posts at 1 m (origin 0, 0) — ⭐ CE-11123 (R-11027): was `basic-desert.height.asc`, 61 × 61 at 10 m, named by `heightGrid` in the world file — the H1 path, no code change | written by `scripts/basic-desert-height.py`, so the relief can be re-made from its numbers rather than hand-edited |
| the ridge | crest **10 m** along y = 210 from x = 230 to 320; a cosine shoulder falls to the plain over **50 m** (footprint x 180–370, y 160–260) | south of the track so U7's squad crosses the track and open ground to reach it (Utility demo §U7); a 50 m shoulder keeps the steepest triangle at **17.9°**, under the vehicles' 20°; x ≤ 370 keeps the U5 Bradley→T-72 line clear; y ≥ 160 and x ≥ 180 keep the compound and Rock 1 on flat ground |
| the wadi | a **3 m** deep, 20 m wide flat bed along x = 520, banks 15 m wide, through the whole map | crosses the track (a road into a dip — TH-J) and stays east of every demo's entities; banks ≤ 18° |
| the plain | 0 everywhere else | ⭐ nothing that stood on basic-desert moves: the cover database checksum (`CE3134_…`) and every scenario's Z-0 entity stay valid |

⚠ **Deviation from the original plan, argued:** the Utility demo design planned the ridge as two ramps "because a heightfield (not
built)"; H1 built one, so TH-G's grid replaces the ramps — no `ramp` features, no fake hill. ⚠ `CE-3081`'s `CrestLine` danger-area
kind (*"ramp peak"*) is not built and now has a grid crest to find, not a ramp peak.

**Rails** (in the feature's suite, `TerrainHeightTests`): `H4_BasicDesert_HasItsRidgeAndWadi_AndThePlainUnderEverythingThatStoodOnItIsUnchanged`
(crest, bed, slope < 20°, ground 0 under every prism and every grounded entity of the three scenarios that stood on basic-desert when H4 raised the relief — `ua-air-strike`, `ua-fire-distribution`, `ua-weapon-choice`; ⭐ narrowed `2026-10-15`: a scenario authored after H4 may stand on the relief — R-249's "no special case" — and `ua-air-attack`'s column lead now does, on the wadi bank; ⛔ the first build swept every `scenarios/*`) ·
`H4_…_TheRidgeHidesOneSideFromTheOther_AndLeavesTheWeaponChoiceLinesOpen` · `H4_…_TheNavmesh_GoesOverTheRidge_AndThroughTheWadi`
(Infantry and Vehicle) · `H4_…_TheTrack_DipsIntoTheWadi_OnTheGround`.
**Gates:** the H4 rails 5/5 with the terrain regressions that load basic-desert — `TerrainHeightTests` all, `CE3134_TerrainsWithoutBuildings_KeepTheirCoverDatabase` (the checksum unchanged: 313 points), `BepuTerrainIndexTests`, `TerrainDefinitionTests` — **54/54**. ⚠ The live utility demos on basic-desert (U5, U6, the air strike) were not re-run: their entities stand where the ground is still 0.

## 7. Build or use a library? — the user's question, `2026-10-10` *(⚠ rev 1 below is CORRECTED by `R-250`/`R-251` — read the banner first)*

> ⭐ **CURRENT ANSWER (rev 3, `2026-10-10`) — see [`DESIGN_World_Query_Seam.md`](DESIGN_World_Query_Seam.md):**
> ① the seam is a real interface, **`IWorldQuery`** — not `TerrainWorld`'s own methods (`R-250`: all engine capabilities
> behind interfaces, production uses a mature engine); ② the library is **BepuPhysics v2, inside the stand-in** — the
> user's *"too young"* was about **Stride's Bepu integration, not the library** (`R-251`), and Jolt's current C# binding
> targets net9/net10 while HROT is net8; ③ sound around corners is Building Interiors' B-6 behind `Trace(Sound)`.
> ⛔ The lean below (Jolt; "behind TerrainWorld's queries"; "Bepu rejected") is HISTORY — do not quote it.


🔒 **User:** *"we iterated quite far into a small 3d engine … Does it still make sense to do it all by ourselves? isnt most
of that already solved by … existing highly optimized and reliable libraries? Could we benefit for introducing physics
library and its optimized raycasts and similar capabilities?"*

| claim | code — how it IS | design basis — how it was MEANT |
|---|---|---|
| the terrain's ray queries scan **every** prism per ray (an AABB reject each), no spatial index | ✅ `TerrainWorld.cs:330-360` (`SegmentBlocked`); same shape in `QueryFire` | ⛔ searched `docs/`+`.dev/`: no timing, no BVH ever considered; the recorded work is allocation only (`DESIGN_Terrain_World.md` §6a, R-220) |
| the sim's own physics is a deliberate cheap stand-in | ✅ `RaycastSolverSystem` (async, 2-D circle colliders) | ✅ `.dev/_DONE/stride-1/Stride-Integration_v0_3.md:105-107` *"SimHost's kinematics, perception, and ground queries are themselves the fakes"* |
| a swap seam for rays already exists | ✅ `IRaycastBackend` (`Physics/IRaycastBackend.cs:31`), `ILosService` (`Eqs/ILosService.cs:15`), a Stride implementation `StrideRaycastLosService` (unadopted) | ✅ `DESIGN_Stride_Port.md:160-163` |
| the user ruled against Bepu | ✅ Stride uses Bullet (`Stride.Physics`) | ✅ `STRANDED_FEATURES_AUDIT.md:12-18` *"bepu is too young and not the most proven solution; the bullet was intentional"* — written for Stride |
| a library must run headless on Linux and stay out of `Fdp.Toolkits` | ✅ SimHost/Toolkits are `net8.0`; Stride is `net8.0-windows` | ✅ `DESIGN_Terrain_World.md` W1 (DotRecast kept in its own project) · `DESIGN_Stride_Node_Modes.md:797` *"Bullet cannot be stepped headless"* (Bullet inside Stride) |

**Decision (lean):**
- ⭐ **The 3-D map stays on Raylib.** It is not an engine: the mesh, the picking maths and the GPU work already come from
  libraries (`TerrainWorldMesh`, Raylib). Ours is the glue: a small shader, shape kits, draping, the card.
- ⭐ **The simulation's spatial queries move onto a proven collision library, used for QUERIES ONLY** (rays with all hits,
  shape sweeps, overlaps, a native height-field) — no rigid-body dynamics, which the motion models own. It sits **behind
  the existing seams** (`TerrainWorld`'s queries, `IRaycastBackend`, `ILosService`) in its own project (the W1 precedent);
  `TerrainWorld` stays the one model (`R-181`) and the library holds an index built from it. Materials, transmittance,
  levels and doors stay ours, in the hit callbacks. The 3-D map's terrain pick uses the same backend — the user's U21
  wish, *"the same raycast machinery as for simulation"*.
- ⭐ **Candidate: Jolt** (via its C# binding) — proven in shipped games, native Linux and Windows builds, a height-field
  shape, batched ray and shape casts. ⚠ From the library's own documentation, **not verified here**; the C# binding is
  the young part.
- ⭐ **A spike first:** `SegmentBlocked` + `QueryFire` + `GroundHeightAt` on the library behind one seam; the existing terrain
  rails must give **identical** answers (R-216 "rails stay exact"); timed against the scan on a terrain scaled to
  thousands of prisms; run headless in the cloud. Commit only if all three pass.

**Rejected — one line each:**
- a full engine (Godot, Stride) for the map — Godot §8 (no supported .NET 8 in-process path); Stride is `net8.0-windows` and not headless.
- Bepu standalone — the user called it *"too young and not the most proven"*.
- Bullet standalone — its C# bindings are old and thinly maintained; inside Stride it cannot run headless.
- writing our own BVH — fixes the scan but not sweeps, overlaps or the height-field; a second implementation of what a library does.
- doing nothing — the per-ray scan grows with every building, and relief adds a ground trace to every ray.

## 6. NOT VERIFIED — say so before it is built on

| claim | how it is settled |
|---|---|
| ⚠ `HumanGait.MaxStepDown`'s "never step off a ledge" rule (`CarKinematicsSystem.cs:377-386`) does not fire on a steep slope | H1 rail |
| ✅ the bake over relief works on a 10 % slope and a path climbs it (`TerrainHeightTests.H1_TheNavmesh_BakesOverTheSlope_AndAPathClimbsIt`); ⚠ `filterLedgeSpans: false` over steep relief (near the 20° vehicle limit) still unmeasured | H1 / H4 |
| ✅ grid cell size vs the mesher's cells — resolved: with a grid the mesher uses the grid's cells (§5a) | H1 |
| ✅ `GroundTrace` as a grid march: 11.9 µs for a 300 m line on a 2 km grid at 2 m, no extra memory, exact vs a full triangle scan (Debug, cloud) — and a Bepu mesh is NOT the way (+477 MB for that grid) — `DESIGN_World_Query_Seam.md` §5a | measured in Q0 |
| ✅ scenarios that saved Z = 0: no special case — the clamping flag and the motion model decide (`R-249`, §4a) | ruled |


## 8. The ambient ground OUTSIDE the terrain — **heights from a SUMO net** *(✅ A1–A4 APPROVED `2026-10-17`, R-4050; generalised beyond SUMO by `DESIGN_Terrain_World.md` §9 S1, a lean)*

> 🔒 **User, `2026-10-17`:** *"A1 to A4 approved."*
>
> 🔒 **User, `2026-10-17`:** *"what would it take to use these outer areas, at least for hate queries? allowing our characters
> and vehicles to drive off-road in the outer areas, as well as the aircraft that are shot down to fall on dead artificial
> surface. I expect the road network to be larger than our terrain, so this is a cheap way how to create some kind of artificial
> terrain outside of our terrain area."*

📐 **Measured — the seam is ONE function, and it already answers everywhere:** `TerrainWorld.GroundHeightAt(x, y) =>
Height?.Sample(x, y) ?? GroundZ` (`TerrainWorld.cs:103`); outside the grid *"the edge holds"* (`TerrainHeightGrid.cs:45-49`,
a clamp), and the ground trace clips the same way (`:117`). So today the world outside the terrain is the grid's edge
extruded to infinity. **28** production files read heights through `GroundHeightAt` / `SurfaceZ` — among them air motion
(`AirMotionSystem.cs:113`), drone impact (`DroneImpactSystem.cs:81`), round impact (`BallisticsSystem.cs:191`) and bomb release
(`AimAndFireExecutor.cs:597`). The navmesh, by contrast, is baked over the world's bounds only (`TerrainWorldMesh.cs:25,67`).
The ambient lattice it would read is SumoSharp's `TerrainField` (AQ93 §11.2: 40 m cells, ≤ 512 corners per axis ⇒ ≤ ~2 MB,
lane-z measured, filled and smoothed between), moved into `Sim.Scene` by AQ93 V7.

```mermaid
graph TD
  Q["GroundHeightAt / SurfaceZ / the ground trace (28 readers)"] --> IN{"inside our terrain's footprint?"}
  IN -->|yes| G["our height grid, or GroundZ (unchanged)"]
  IN -->|no, a SUMO net is loaded| A["the ambient lattice, bilinear (NEW fallback)"]
  IN -->|no net| E["the edge holds (today's clamp)"]
  A --> B["the seam ring blends to our ground at the edge (AQ93 V8-c) - the SAME numbers the map draws"]
```

*What the picture shows that prose hid:* one fallback behind the existing query answers every height reader at once — the
falling aircraft, the round, the vehicle, the soldier — and it is the SAME surface the map draws (V8), so what you see is
what things land on; nothing changes inside our terrain.

| id | ⭐ lean | rejected — one line each |
|---|---|---|
| **A1** heights | outside the footprint, `GroundHeightAt` and the ground trace fall back to the ambient lattice (with V8-c's blended seam), built at terrain load on every node from the same net file — so every node answers the same height | a second query API for "outside": 28 readers to change · the edge clamp (today): an aircraft shot down 5 km out lands on an imaginary plane |
| **A2** movement off-road | units outside move on **straight legs over open ground**: `RoutePlanner` returns a direct leg when the start or the goal lies outside the navmesh footprint (there are no buildings or obstacles out there), Z from A1; inside, the navmesh as today | baking a navmesh over the whole net: cost grows with the net (a 350 km net) for terrain with nothing on it · our own road graph out there: R-4026 keeps it separate from SUMO |
| **A3** fidelity | outside the terrain is outside every zone ⇒ low fidelity (R-4042): coarse 40 m ground, no buildings, no cover; sensors may see nothing there | — |
| **A4** what it does NOT give | no physics surfaces, buildings, water or materials outside — just a height; R-252 still holds (the brain may not assume this coarse ground) | — |

## 9. ⭐ THE LARGE HEIGHT STORE — a 5.5 km terrain at 1 m *(L-3, `CE-4365`, backend `2026-11-10`; PLAN_Large_Terrain P-1; build-state: BUILT)*

**What changed for callers: nothing.** `TerrainHeightGrid` keeps its surface (`Sample`, `this[c, r]`, `Crosses`, `LowestUnder`, `MinZ`/`MaxZ`);
its samples now live in `TerrainHeightTiles` — 256² tiles behind a tile index — whether they came from an `.asc` (one tile) or the new binary
store (`<name>.heights`, 22 × 22 tiles at 1 m over 5.5 km).

```mermaid
classDiagram
  class TerrainHeightGrid {
    existing surface unchanged
    +Sample(x, y)
    +Crosses(a, b)
    +Tiles TerrainHeightTiles
    +ReadStore(stream) static
    +WriteStore(stream)
    +Resample(src raster, bounds, spacing) static
    +WriteAsciiGrid(writer)
    -float[] blockMax  L-5
  }
  class TerrainHeightTiles {
    NEW
    +this[c, r]  shifts and masks
    +FromRows(z, cols, rows) static
    +Read(stream) static
    +Write(stream)
    -float[] data  tile-major
    -int[] slot  the tile index
  }
  class TerrainWorldParser {
    existing
    hrot.heightGrid .asc or .heights
  }
  class TerrainAssets {
    +ReadFile  text side file
    +OpenFile  binary side file  NEW
  }
  class hrot_heights {
    NEW tool
    input set heights.f32 to .heights or .asc
  }
  TerrainHeightGrid *-- TerrainHeightTiles
  TerrainWorldParser ..> TerrainAssets
  TerrainWorldParser ..> TerrainHeightGrid : ParseAsciiGrid or ReadStore
  hrot_heights ..> TerrainHeightGrid : Resample, WriteStore
```

```mermaid
sequenceDiagram
  participant S as terrain-scale.py (or the importer, L-6)
  participant H as hrot-heights
  participant P as TerrainWorldParser (terrain load)
  participant G as TerrainHeightGrid
  S->>H: --set full-1 --spacing 1 --out scale-1.heights
  H->>G: Resample(heights.f32) then WriteStore
  Note over P: at load, once
  P->>G: ReadStore(OpenFile("scale-1.heights"))
  G->>G: block maxima (L-5)
```

**Who calls it each frame:** nobody new — sight / fire / `GroundHeightAt` call `TerrainHeightGrid` as before; the indexer is now two shifts,
a mask and one index read more (§9.2).

**INVENTORY** (graph `search_graph TerrainHeightGrid` + grep): the class is used by `TerrainWorld` (`GroundHeightAt`, `SegmentBlocked`,
`QuerySight`, `QueryFire`), `TerrainWorldParser` (the reader) and `TerrainWorldMesh` (`GroundLayout`, ground corners); tests `TerrainHeightTests`.
No caller touches the sample array ⇒ the storage swap is local.

### 9.1 The file — `<name>.heights`

`"HRTH"` · u32 version 1 · u32 cols · u32 rows · f64 origin x · f64 origin y · f64 cell size · u32 tile size (256) · u32 tiles x · u32 tiles y ·
then every tile (the south row of tiles first, west first), 256² little-endian f32, row 0 = south. A tile past the grid's east / north edge
repeats the edge post. Written by `hrot-heights` (the one resampler: bilinear; a post with no valid corner takes its row's nearest valid post).

### 9.2 Decisions — by measurement *(Release, this cloud VM, 4 cores)*

| # | options | measured | chosen |
|---|---|---|---|
| H-1 | sample format: **16-bit + per-tile offset/scale** (the lean) · float | 5 501² posts at 1 m, 20 M samples, two runs: random access 45–58 vs 41–53 ns; ALONG LINES (a sight trace's access) **13–15 vs 24 ns**; memory **63 vs 127 MB**; 16-bit max error 0.16 cm | ⭐ **float** — the lean was overturned by the next measurement: with L-5's skipping trace a 3 km sight line costs 3.8 µs, so the per-sample gain is a fraction of a µs; float keeps EVERY shipped terrain exact (`TerrainHeightTests` asserts exact posts; behaviors' replay goldens read heights) — 16-bit would change them by up to range/65 535. 127 MB per node is 3 % of the 4 GB budget |
| H-2 | tile size | 256² (the lean) — not re-measured: a tile index of 22 × 22 for 5.5 km; a partial inset fills only its tiles | 256² |
| H-3 | the whole store loaded at start · memory-mapped | **load 0.31 s** for 127 MB (`ReadStore`) vs the same heights as a 1 m `.asc`: **5.9 s, 813 MB managed** at the peak of the parse | loaded at start — far inside the 30 s budget; mapping not needed |
| H-4 | one flat `float[]` · tiles + index | `Sample` 34–38 ns flat vs 41–53 ns tiled (random); along lines 16–23 vs 24 ns | tiles + index — the sparse-inset requirement (CE-4012); the cost is invisible behind L-5 |
| H-5 | the resampler: Python (terrain-scale.py) · C# | the C# one (`TerrainHeightGrid.Resample`, tool `hrot-heights`) writes 5 501² posts in 1.3 s; its 2 m `.asc` equals the Python one's to the last printed digit (≤ 0.01 m) | ⭐ C# — ONE resampler, the importer (L-6) reuses it; the Python copy deleted |

**Rails:** `HeightStoreTests` — every post across partial tiles, the store bit for bit, a truncated / foreign file refused by name, basic-desert from
its `.heights` answers `GroundHeightAt` and the ground trace exactly as from its `.asc`, the resampler's plane + NODATA fill.

## 10. ⭐ MOVING ON SLOPES — people and vehicles feel the grade *(MF-1a, `CE-13002`…`CE-13007`, `CE-13011`; backend `2026-12-17`; D-1 / D-2 / R-4404 (R-4403); build-state: B-1 BUILDING · B-2 / B-2a DESIGN)*

🔒 User, `2026-12-16`: *"the navigation doesn't take into account the steepness of the hill … every soldier and every vehicle can go upwards an extremely steep
hill, including the sides of the trenches."* 📄 Measured: [`PROBES_Trench_Slope.md`](designs/modern-front/PROBES_Trench_Slope.md) Q2/Q3 · programme:
[`PLAN_Modern_Front.md`](designs/modern-front/PLAN_Modern_Front.md) MF-1a · feature scenarios `scenarios/demos/modern-front/front-slope-walk`,
`front-slope-vehicles`, `front-vehicle-unreachable`.

**INVENTORY** (`2026-12-17`): `search_graph name_pattern=".*(Grade|Slope|Climb|Incline|Tilt).*" label=Class` → **7**, none a movement grade (a DR rail, four IR ops,
`SlopeFixture`, a Map3D rail); `label=Method` → 3, none on the ground (`GuidedRoundSystem.ClimbOf`, `AirAttackNodes.ClimbOut`, a rail). grep
`GroundNormal|SlopeAt|GradeAt|GroundGrade|SlopeDeg|MaxSlope`: the Recast layer params (`RecastNavmeshBaker.cs:71/82/94/102`), the ramp warning
(`TerrainWorldParser.VehicleRampMaxSlopeDegrees`), `OpenGroundTest.MaxSlopeDegrees` (an EQS placement test), the Stride character's 45°
(`BulletPhysicsBodyService.cs:462`), and **`NavAgentProfile.MaxSlopeDeg` — no production writer** (Navigation v2 §8.3, superseded for layers by
CE-3112: the class comes from the TKB `VehicleClass`) ⇒ not the home for a per-type limit. ⚠ Index coverage cannot be checked through the CLI.

⭐ **The proven solution for the problem class:** a walker's speed on a grade is **Tobler's hiking function** (`v = 6·e^(−3.5·|tan θ + 0.05|)` km/h, the GIS
standard for walking time over relief), relative to the flat; a vehicle's is its **tractive limit** (a gradeability per type, speed falling as the grade
eats the drive force). Adopted for people because it is measured on walkers and falls smoothly to a scramble by ~30°; adapted with a floor (a man
never stops on walkable ground — he scrambles) and a hard 45° limit (D-1).

```mermaid
classDiagram
    direction LR
    class GroundGrade {
        <<static, new>>
        +SampleMetres = 0.5
        +Along(IWorldQuery, at, dir) float  rise per metre
        +OnGround(IWorldQuery, at, z) bool
    }
    class HumanGait {
        <<static, existing>>
        +MaxSlopeDegrees = 45  NEW
        +ScrambleSpeed = 0.3  NEW
        +SlopeSpeed(wanted, grade) float  NEW
        +SteeperThanWalkable(grade) bool  NEW
        +MaxStepDown, OnFloorTolerance
    }
    class CarKinematicsSystem {
        <<existing>>
        person target speed × slope  NEW
        FinishMove: the slope rule  NEW
    }
    class RecastNavmeshBaker {
        <<existing>>
        InfantryParams.MaxSlope = HumanGait.MaxSlopeDegrees + 1
    }
    class GroundShapes {
        <<existing>>
        SkirtOf(ditch) = 1.5 × depth  CHANGED
    }
    class IWorldQuery {
        <<interface, existing>>
        +GroundHeightAt(x, y)
    }
    CarKinematicsSystem ..> HumanGait
    CarKinematicsSystem ..> GroundGrade
    GroundGrade ..> IWorldQuery
    RecastNavmeshBaker ..> HumanGait : the one people limit
```
*What the picture shows that prose hid:* the 45° lives in ONE place (`HumanGait`) and both the gait and the navmesh read it; the grade is read from the
GROUND grid only (`GroundHeightAt`), so stairs, ramps, roofs and floors are untouched — they are authored walkable (stairs 31–45°, steps 33°).

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem (a person, per entity)
    participant G as GroundGrade
    participant W as IWorldQuery
    K->>G: OnGround(pos, z)?
    G->>W: GroundHeightAt(pos)
    alt on the ground
        K->>G: Along(pos, travel dir)
        G->>W: GroundHeightAt(pos ± 0.5 m · dir)
        K->>K: target speed = HumanGait.SlopeSpeed(target, grade)
    end
    K->>K: integrate the gait (unchanged)
    K->>K: FinishMove: z = SurfaceZ(new pos)
    alt on the ground, the grade AHEAD of the step (CE-3589) steeper than 45°, not downhill off steep ground
        K->>K: step refused (stays, speed 0) — the ledge rule's shape
    end
```
*What it shows:* the speed fall and the 45° refusal are two reads of the same grade; the refusal lives in `FinishMove`, which the autonomous AND the
manual (possessed) steps both pass through (CE-3173), so an operator meets the same limit. A man already on steeper ground may step to gentler ground.

```mermaid
graph TD
    KP["Kinematics phase (per entity, parallel)"] --> CK[CarKinematicsSystem]
    CK -->|every moving person, each tick| GG[GroundGrade.Along]
    CK -->|every step| FM[FinishMove: ledge · water · SLOPE · wall]
    MAN[ManualMotion / possession] --> FM
    BAKE[navmesh bake, at load / rebake] --> RB[RecastNavmeshBaker Infantry layer]
    RB -.->|reads| HG[HumanGait.MaxSlopeDegrees]
    GG -.->|reads| HG
    LOAD[terrain load] --> GS[GroundShapes.Apply: ditch banks ≤ 45°]
```
*What it shows:* nothing new is registered — the grade runs inside the existing per-entity kinematics step (read-only world query, no shared state),
and the bake and the earthworks meet the same limit at load.

| # | decision | lean / as built | rejected (one line each) |
|---|---|---|---|
| **SL-1** | a walker's speed on a grade | ⭐ `HumanGait.SlopeSpeed`: wanted × Tobler (relative to the flat, never above 1), floored at `min(wanted, ScrambleSpeed 0.3 m/s)`; above 35° the scramble speed (D-1) — Tobler already reaches it by ~30° at a run | a linear fall: no measured basis · a fall only uphill: a man slows down a steep descent too (Tobler is asymmetric, fastest at −2.9°) |
| **SL-2** | which grade | ⭐ the ground grid's grade ALONG his travel (central difference ±0.5 m, `GroundGrade.Along`), only while he stands on the ground (within `OnFloorTolerance`) | the step's own Δz/Δxy: centimetres per tick, all noise · the surface (`SurfaceZ`): would slow him on authored stairs |
| **SL-3** | the limit | ⭐ never onto ground steeper than **45°** (`HumanGait.MaxSlopeDegrees`): a step on the ground that RISES and whose grade exceeds it is refused — except downhill by a man already on such ground (B-1 as built). ⭐ **CE-3589** (`2026-12-19`): the refusal reads the grade AHEAD of the new point (`GroundGrade.Ahead`, a forward difference over 0.5 m); the pace keeps the centred grade (`Along`) — 📐 measured: the centred grade read the V's cut BEHIND a man stepping off a bunker's approach boards onto its dug floor (~70°: the V's side 0.11 m under his boards, within `OnFloorTolerance` 0.15, so he read "on the ground") and held him on the threshold. ⛔ Tried and dropped: "only a step that rises" — a host that does not clamp leaves z at the old height, so it switched the rule off (the 50° bank was climbed). ⛔ SUPERSEDED: "and exceeds the grade where he stands" (B-1 replaced it with the downhill exception) | 60° (the old navmesh layer): the probe's at-ditch man and the 45° berm walked at full speed ⭐ **Exempt (CE-2636, `2026-12-31`): a step ON V-trench boards** (start and end on them — `CarKinematicsSystem.OnTrenchBoards`): the boards are a floor and the heightfield under them is the V's cut (📐 every man authored in a trench was frozen), the same shape as the CE-5132 floor-frame exemption — [V-Trench §9b](designs/modern-front/DESIGN_Earthworks_V_Trench.md) |
| **SL-4** | the navmesh | ⭐ Infantry layer `MaxSlope = HumanGait.MaxSlopeDegrees + 1` — Recast keeps a triangle only when STRICTLY flatter, and `house-3f`'s upper flight is exactly 45° (3 m over 3 m) | exactly 45: drops that flight · its own 60: the path plans over ground the gait refuses |
| **SL-5** | the earthworks' banks (CE-13002) | ⭐ a ditch's skirt = `SkirtPerMetreOfCut` (1.5) × depth — the smoothstep's steepest is 1.5·d/w ⇒ ≤ 45°, the rule a raise already follows (V-16): a man scrambles a bank, a vehicle (≤ 30°) cannot. A 1 m ditch is 1.2 m wider, an at-ditch 3 m | the old 0.6·d + 0.3 (CE-4593): 63° at-ditch, above every walker's limit — G-38 says "~45°, walkable" |

### 10.1 B-2 + B-2a — vehicles: a climb grade per type, a hull that rests on the ground *(CE-13004…13007, CE-13011; D-2, R-4404; build-state: DESIGN → BUILDING)*

🔒 User, `2026-12-17` (on the navmesh layer): *"Changing wire format is no issue if it is required … the internals … are completely separated from the network data
types, and they are translated by translators"* · *"No hacks"* ⇒ the tracked mover gets a REAL layer, not a bit or an area folded into the vehicle mesh.

**INVENTORY** (`2026-12-17`, grep — the graph CLI was busy indexing for another query): `NavLayerMask` (Infantry 1, Vehicle 2, Naval 4, Air 8) — 17
production `NavLayerMask.Vehicle/Infantry` sites (bake layer list + params `RecastNavmeshBaker.cs:620-632`, the factory's default layers `RecastNavmeshFactory.cs:61`,
`NavLayerSelection.cs:92-104`, placement `PlacementSolverSystem.cs:121`, CGF `TerrainFacts.cs:92`, the navmesh gizmo, Stride's own). The tracked mover today:
`Locomotions.Of == Tracked` ⇒ Vehicle layer + `TrackedModifier` (CE-4369, woods priced). ⭐ **Existing pose math: `BodyGeometry.RestingPose`** (CE-1041,
`BodyGeometryDto.cs:111`) — a least-squares plane through the ground under a body's contacts ⇒ Z, pitch, roll, and `BodyGeometry.Rotation` — used by the
rotorcraft, fixed-wing and descent models; ⇒ B-2a **reuses it**, it does not write a second plane fit. The per-type authoring path to mirror:
`OffRoadForest` (MC-2a) `SimVehicleDef` → `NedTkbBuilder` → `VehicleParametersDto` → `VehicleKinematicsTkbTranslator` → `VehicleParams`.
The end-poly search: `DotRecastNavmeshProvider.SearchExtents` 2 × 4 × 2 m — the reason an off-mesh destination gives no path (CE-13007).

⭐ **Proven solution:** a vehicle's gradeability is a per-type rating (tracked ~30°/60 %, wheeled 4×4 ~25°, road vehicles less); on a grade the drive
force left for speed is the rated force minus m·g·sin θ, so the speed falls with sin θ toward a crawl at the rating; a hull rests on the plane its track/wheel
contacts make with the ground, with suspension smoothing the change. Adopted as below; a full tractive/power model is rejected (no per-type power data, and the
movement model is a stand-in — R-250).

```mermaid
classDiagram
    direction LR
    class NavLayerMask { <<enum, existing, unchanged>> Infantry · Vehicle · Naval · Air }
    class RecastNavmeshBaker { <<existing>> VehicleParams.MaxSlope = VehicleGrade.WheeledLayerDegrees 20 (one layer, every vehicle) }
    class NavLayerSelection { <<existing, unchanged>> every vehicle ⇒ Vehicle layer (+ TrackedModifier: woods) }
    class DotRecastNavmeshProvider { <<existing>> PlanPathCore: end not found near ⇒ the nearest mesh point within FarSearch, path incomplete NEW }
    class VehicleGrade { <<static, new>> TrackedLayerDegrees 30 · WheeledLayerDegrees 20 · ClimbOf(VehicleParams, tracked) · SpeedFactor(grade, climb) }
    class VehicleParams { <<existing>> MaxClimbDegrees NEW (0 ⇒ the locomotion default) }
    class BodyGeometry { <<existing>> RestingPose(dto,…) · HullPose(length, width, xy, yaw, ground) NEW · Rotation }
    class CarKinematicsSystem { <<existing>> hull pose → pitch along travel ⇒ speed fall + the climb limit · tilt rate-limited · rotation = yaw·pitch·roll }
    class HullTilt { <<component, new, unmanaged>> Pitch · Roll  (the smoothed pose, per hull) }
    RecastNavmeshBaker ..> VehicleGrade
    CarKinematicsSystem ..> VehicleGrade
    CarKinematicsSystem ..> BodyGeometry
    CarKinematicsSystem ..> HullTilt
    NavLayerSelection ..> NavLayerMask
```
*What the picture shows that prose hid:* ONE grade table (`VehicleGrade`) feeds the two bakes, the speed fall and the limit; ONE plane fit (`BodyGeometry`) gives both
the pose B-2a draws and the grade B-2 limits — the four corner samples are read once per step.

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem (a hull, per entity)
    participant B as BodyGeometry.HullPose
    participant W as IWorldQuery
    K->>B: HullPose(length, width, pos, yaw)
    B->>W: HullPointZ at the four corners
    B-->>K: Z, pitch, roll (the ground plane)
    K->>K: grade along travel = tan(pitch) (reversing: −)
    K->>K: target speed (AI) or top speeds (an operator, CE-13013) × VehicleGrade.SpeedFactor(grade, climb)
    K->>K: integrate (bicycle model, unchanged)
    K->>K: FinishMove: a step whose new pose pitches above climb (uphill) is held — the wall rule's shape, every step (AI, manual, formation, avoidance)
    K->>K: HullTilt eases toward the plane (rate limit) → Rotation = yaw · pitch · roll
```
*What it shows:* the limit sits in `FinishMove`, which every vehicle step passes (manual drive, formation slots, avoidance swerves and evade legs included) — CE-13006's
"no limit off the navmesh" closes where all of them meet.

```mermaid
graph TD
    LOAD[terrain load / rebake] --> BAKE[RecastNavmeshBaker]
    BAKE --> L1[Infantry layer 46°]
    BAKE --> L2[Vehicle layer 20° — every vehicle]
    REQ[every path request site] --> SEL[NavLayerSelection]
    SEL -->|Pedestrian, Quadruped| L1
    SEL -->|every vehicle| L2
    KP[Kinematics phase per entity] --> CK[CarKinematicsSystem: HullPose · grade · limit · tilt]
```
*What it shows:* nothing new is baked or selected — the per-type grade lives entirely in the kinematics step every vehicle passes; the plan stays one conservative
mesh (VG-1, the user's call on load time).

| # | decision | lean / as built | rejected (one line each) |
|---|---|---|---|
| **VG-1** | planning per type | ⭐⭐ **as decided `2026-12-17` (user: *"Adding next layers will likely double the loading time … I think we can have the same settings for all the vehicles"*): ONE vehicle layer for every vehicle, at the wheeled grade `VehicleGrade.WheeledLayerDegrees` (20°)** — no vehicle is planned up a slope it cannot climb; a tank plans conservatively; the TYPES differ in motion (VG-3 speed, VG-4 limit — a driven tank still climbs 25°, a pickup stops). Loading cost: unchanged (2 layers). ⇒ `front-vehicle-unreachable` (1) "the tank drives up the 24.7° flank" (planned, an outcome under R-3130) becomes a DRIVEN climb | ⛔ a Tracked 30° layer (designed first): +1 bake, measured ~+40 % navmesh memory and first-bake time (tile cache: Infantry 69 MB / 12 051 tiles, Vehicle 46 MB / 7 670) · slope areas on one 30° mesh: lossy under a minefield, ramps missed or DotRecast internals copied · a modifier bit: "no hacks" |
| **VG-2** | the type's grade | ⭐ `VehicleParams.MaxClimbDegrees` from the TKB (`SimVehicleDef` → DTO → translator); 0 ⇒ tracked 30°, wheeled 20°. Authored: tanks / IFVs 30, wheeled military 25, pickups / cars 20 (D-2) | `NavAgentProfile.MaxSlopeDeg`: no production writer (§10 INVENTORY) |
| **VG-3** | speed on a grade | ⭐ uphill × max(`Crawl` 0.15, 1 − sin θ / sin θmax); downhill steeper than 10° × max(0.5, 1 − ½ sin\|θ\| / sin θmax) (control) | full speed (the probe: an M1 at 29 km/h up 19°) · a power model: no data |
| **VG-4** | the limit off the navmesh | ⭐ a step whose new hull pose pitches UP more than the type's grade is held (the wall rule's shape), in `FinishMove`; ⚠ which non-planned path climbs is measured first (CE-13006 was inferred) | only the navmesh: manual / formation / avoidance never plan |
| **VG-5** | sent off the mesh (CE-13007) | ⭐ drives to the nearest point it can reach: the end poly searched again within `FarSearchExtents` (25 m) and the path reported INCOMPLETE — the partial-path rule Detour already gives a disconnected end | a refusal with a reason: a driver does not refuse, he goes as near as he can (the handoff's lean) |
| **VG-6** | the hull's pose (B-2a) | ⭐ `BodyGeometry.HullPose`: the ground at the four corners (length × width) through `RestingPose`'s plane fit (one implementation); the centre rests on the plane (a hull bridges a ditch); pitch / roll ease at ≤ `TiltRateDegPerSec` 30 °/s (the 1 m grid must not shake it), kept in an unmanaged `HullTilt`; people stay upright | heading-only rotation (today: level on any slope) · the centre's ground only: a hull dips into every ditch it crosses |
| **VG-7** | turret aim / a gunner's arc on a tilted hull | ⭐ the AI gun already solves in the hull frame (`BallisticAim.AnglesOf`, `WeaponTaskDispatcherSystem.cs:81`) — unchanged; the station arc (`SeatSwitch.Clamp`) and the possession view's hull yaw route through `BallisticAim.AnglesOf` too (one implementation) | a second hull-frame conversion beside `BallisticAim` |

#### 10.2 As built `2026-12-17` (backend) — what the build taught

| | as built | why (measured) |
|---|---|---|
| B-1 | SL-1…SL-5 as designed; the step rule's exception is **downhill for a man already on off-limit ground** | ⛔ the first build's "steeper than where he stands": a slope steepening a little per step was climbed, and a uniform one pinned him by float noise (both found by the rails) |
| VG-1 | one vehicle layer (20°) — the user's call on load time | ⛔ a Tracked 30° layer: ~+40 % navmesh memory / first bake |
| VG-2 | `VehicleGrade.ClimbOf`: authored `MaxClimbDegrees`, else by class (Tank 30 · Truck 25 · PersonalCar 20 · Bus 15); `TerrainWorldParser.VehicleRampMaxSlopeDegrees` now reads `WheeledLayerDegrees` (was a copy) | no catalog entry needed editing for D-2's numbers |
| VG-3 | ⭐ **one rule, `CarKinematicsSystem.HullGradeFactor` / `HullGrade`**: the AI path's target speed × `SpeedFactor`, and (**CE-13013**, `2026-12-17`) an OPERATOR's hull the same — his top speeds forward and reverse × `SpeedFactor(±grade)` before `ManualMotion.Vehicle` integrates his throttle (the engine does not know who drives) | rails `CE13004_…(manual: false / true)`. ⛔ WAS: "a manually driven hull keeps its throttle's speed on a grade — not built: `ManualMotion.Vehicle` has no target speed to scale" |
| VG-4 | in `FinishMove`: a step whose new pose pitches UP past the rating (and rises) is held like a wall (the recovery backs it out) | rails: a car stops at the foot of 25° sent by the AI and driven by an operator; a tank climbs it |
| VG-5 | ⭐ in **`RoutePlanner`** (the one ground planner), **vehicles only**: when no complete path exists because of the GROUND — a goal off the mesh (snapped by `INavmeshProvider.ProjectNear`, 25 m) or on a mesh island no hull reaches (a berm's crest) — the corridor toward it, ending at the reachable polygon nearest it (Detour's partial path); a goal cut off only by a closed DOOR stays unreachable (Stage 5c), and a man's order is unchanged. ⭐ **And the corridor must END between 1 m and 25 m from the goal's PLACE (x, y)**: "as near as it can" is for a goal it cannot STAND on, not a whole region cut off; a corridor that REACHES the goal's place while `PathCost` called it incomplete keeps today's answer (unreachable). 📐 `va-dozer-breach-wall` (bisected: `f7dae89a00` green, the first VG-5 red): a SUMO-refused car sent to z 0 over ground at z 10 (off the mesh by HEIGHT only — CE-3578) was snapped up to the same spot, routed round the 12 m sandbag wall's end, broke the bags, and `BridgeClosureSystem` reopened the road for SUMO; with the 1 m rule it waits at the roadblock again. `PathExists` / `PathCost` unchanged | ⛔ the first build (`f7dae89a00`) put a far end-search in `DotRecastNavmeshProvider.PlanPathCore` and claimed the partial path would carry the mover — **wrong: `RoutePlanner` asks `PathCost` first, which refuses any incomplete path** (`RoutePlanner.cs`, "direct ≥ MaxValue ⇒ null"); measured: the ditch row still red. 📐 Then the berm's crest measured as a vehicle-mesh ISLAND (walkable y 18–22, its flanks not), so "on the mesh ⇒ unreachable" refused it too. Rails: the ditch floor and the berm crest |
| VG-6 | `BodyGeometry.HullPose` shares `RestingPose`'s plane fit (`PlaneFit`, `PoseOn`); a corner **inside a solid** (`IWorldQuery.TryStandAt` false) reads the ground there, never the solid's top; a CRUSHING step neither lifts nor tilts the hull; the tilt is read back from the previous rotation (no new component in the parallel phase) and eased at 30 °/s | 📐 `CE4600`'s rail: two corners on a sandbag box lifted an IFV 0.5 m (the centre-only rule never saw the box until the centre rose into it — a wall ⇒ the crush) |
| VG-7 | `SeatSwitch.Clamp(station, hull, yaw, pitch)` clamps in the hull frame through `BallisticAim.AnglesOf`; untouched inside the arc. ⚠ the possession camera stays horizon-level on a tilted hull (a stabilised view) — the arc is right, the view does not roll | rails `TiltedHullAimTests` |
| heading readers | a sweep for the yaw-only form `2·atan2(q.Z, q.W)` found ONE production site, `TerrainBirth.cs:62` (the editor placing a NEW entity — level), so a tilted hull never reaches it; `FacingOf`, `HullYaw`, `LookState.YawOf`, `RotorcraftModel.YawOf`, `StaticObstacles.Yaw` take the forward vector or the full Euler yaw | ⚠ DIS / the Unreal IG: the bridge already converts pitch / roll (`SimTransformBridgeSystem.RotationToPitchRollDeg`, its rails); not measured end to end |

### 10.2 B-4 — infantry keeps to a trench: the trench floor is cheaper ground *(CE-13016; R-4406; backend `2026-12-17`; build-state: BUILT — see AS BUILT below)*

🔒 User, `2026-12-17` (R-4406): *"shouldn't we consider the ditches the same? How can a soldier enter the ditch during the attack? How can it get out of it later?"*
Handoff: [`HANDOFF_Coordinator_To_Backend_Modern_Front_Trench_Route.md`](blueprints/batches/HANDOFF_Coordinator_To_Backend_Modern_Front_Trench_Route.md) · feature
scenario `scenarios/demos/modern-front/front-trench-move` rows (1)–(2).

**INVENTORY** (`2026-12-17`; grep — the graph index was being rebuilt after the coordinator merge and B-3's classes were not in it yet; ⚠ coverage cannot be checked):

| what | where | role |
|---|---|---|
| a ditch / AT-ditch (an OBSTACLE ground shape, a quad) is baked as `CraterArea`: every vehicle keeps out, infantry crosses at the plain cost | `NavDoorways.Ditches` (`NavDoorways.cs:104-124`), `IsCrater` (`:144`) | ⭐ the trench floor is already its own area — only its PRICE is missing |
| THE trench rule: Ditch-mode, obstacle, 4 points, depth 0.9–1.8 m | `FightingPositions.Of` (`FightingPositions.cs:45-63`) | ⭐ the one definition, reused (not copied) |
| one filter prices every infantry polygon: woods factor, minefield factor, ⭐ the under-fire factor (CE-2468 UF-5: a polygon a known enemy SEES costs up to ×8) | `DoorAwareQueryFilter.GetCost` (`NavDoorways.cs:556-571`) | ⭐ the one place the rule goes |
| the under-fire sight is a 5 m grid, target 1 m over the cell centre's ground | `UnderFireSight.cs:18, 48-55` | ⚠ a 2 m trench inside a seen cell is priced as SEEN — the trench never wins even under fire |
| our A*: heuristic = straight distance × `HScale` | `CircleSearch.RunAStar` (`CircleSearch.cs:131-190`) | ⚠ a factor < 1 makes it over-estimate ⇒ scale it for a filter that can price below 1 |
| the scenario: Blue is ordered at t = 0, Red (150 m) has not fired yet | `front-trench-move/scenario.json` | ⇒ an "only under threat" rule plans BEFORE any record exists — it cannot pass row (2) |

**Design docs checked:** Fighting Position FP-1/FP-2 *applies* (the trench definition) · Minefields §9b UF-5 *applies* (the per-polygon cost seam and the under-fire
factor this rule exempts) · Ground Patches G-9 / D-2 *applies* (ditches as `CraterArea`) · R-4405 *applies* (no brain-side terrain read: the price lives in the
muscle's planner).

⭐ **The proven solution:** terrain-aware infantry pathfinding prices cover as cheaper ground (area costs in the navmesh query: a trench / covered route preferred over
open ground) — the standard Recast/Detour "area cost" mechanism, already used here for woods and minefields. Adopted.

**Decision:** a trench floor gets its own area, `TrenchArea` (still a crater to every vehicle); for **infantry** it costs **×0.7** of open ground, **always**, and is
**never** priced by the under-fire factor (a man on a 0.9–1.8 m deep floor is below the lip). The A* heuristic of a filter that prices a trench is scaled by 0.7
so it stays admissible. ⇒ a trench route up to 1/0.7 ≈ 1.43 × the straight line wins; a longer detour does not.

**Rejected:** *only under threat* — plans before any record (measured above), and the 5 m sight grid prices the trench as seen anyway · *a second planner / a brain
rule* — R-4405, one planner · *raising every other polygon's cost instead* — rescales the door penalty and the under-fire factor that are in metres · *a finer sight
grid* — 25× the cost of every record to fix one shape.

```mermaid
classDiagram
  class FightingPositions { <<existing>> +Of(world, into) +IsTrench(GroundShape) bool NEW (the one predicate) }
  class NavDoorways { <<existing>> +Ditches(world) marks TrenchArea when IsTrench NEW +TrenchArea = 8 NEW +IsTrench(area) NEW · IsCrater includes TrenchArea }
  class DoorAwareQueryFilter { <<existing>> GetCost: trench ×TrenchFactor (infantry), no under-fire factor on it NEW · +HeuristicScale NEW }
  class CircleSearch { <<existing>> RunAStar(…, heuristicScale) NEW parameter }
  class DotRecastNavmeshProvider { <<existing>> FindPathBounded passes filter.HeuristicScale NEW }
  NavDoorways ..> FightingPositions : IsTrench
  DotRecastNavmeshProvider ..> CircleSearch
  DotRecastNavmeshProvider ..> DoorAwareQueryFilter
```

*What the diagram shows:* the trench is defined once (`FightingPositions.IsTrench`) and read by the bake; its price lives in the one filter every ground route already
uses; the only signature change is the heuristic scale the A* is given.

| # | decision | why |
|---|---|---|
| TR-1 | ⭐⭐ `TrenchArea = 8` (free: 2–7 and 63 measured in use); `Ditches` stamps it for a shape `FightingPositions.IsTrench` accepts, `CraterArea` otherwise; `IsCrater` includes it | vehicles still keep out by the one `IsCrater` test |
| TR-2 | ⭐⭐ infantry (`_canOpenDoors`): a trench polygon costs ×`TrenchCostFactor` = 0.7, ALWAYS; the under-fire factor is NOT applied to it | the scenario plans before any threat; the floor is below the lip |
| TR-3 | ⭐ the filter exposes `HeuristicScale` = 0.7 when its mesh has trench polygons (the bake counts them), else 1; `RunAStar` multiplies its heuristic by it | admissible A*; no cost for meshes without trenches |
| TR-4 | ⚠ a minefield over a trench is stamped `MinefieldCraterArea` (the composite) — no trench discount inside a minefield | stated limitation; the mines' price wins |
| TR-5 | ⭐ the regression set: `navigation-and-terrain/*`, `convoy/*`, `front-slope-walk`, + `front-trench-move` rows (1)–(2) | the handoff's list |

⭐ **§10.2 AS BUILT (`2026-12-17`, `956f340bf5`)** — as designed (TR-1…TR-5), no deviation. Rail `FightingPositionTests.CE13016_AManKeepsToTheTrench_NotTheStraightLineThroughTheOpen`
(🔴 red-proved: factor 1 ⇒ the route passes within 3 m of the open point); `Fdp.Toolkits.Tests` filtered FightingPosition | UnderFireNav | MinefieldNav | Crater 36 / 0 / 0.
📐 `front-trench-move` on city-battle with Red removed (debug API): the route follows the bays, ≥ 7.3 m from both open points. ⚠ As authored, its row (1) is held by
the `FightFromCover` reaction pausing the move at first contact — **CE-3582 (→ behaviors)**, not the route. Regression (TR-5): navigation-and-terrain + convoy +
`front-slope-walk` **15 / 17** — the two reds are CE-13014's, the same rows (`tt-dozer-breach` the fence rifle through the cut; `ua-squad-danger-crossing-hold` the
SquadHold window), red at `02792ed11f` before MF-1.

## 11. ⭐ EVERY TERRAIN IS STORED AT 1 m — `R-11027`, `CE-11123` *(unreal-ig, `2026-12-17`; build-state: BUILT)*

> 🔒 **User, `2026-12-17`:** *"hrot should load whatever resolution the terrain is in; unify all terrains to 1 m grid"*.

**The rule.** The LOADER stays resolution-agnostic (`TerrainWorldParser` reads whatever grid the world file names; nothing resamples at load). The SHIPPED TERRAINS are all stored at 1 m, so foxholes, trenches and craters are 1 m everywhere, in HROT and in every IG (`hrot-ig-export ground` writes a 1 m core from any terrain anyway; this makes the stored grid the same surface).

| terrain | before | now | how |
|---|---|---|---|
| basic-desert | `.asc`, 61 × 61 at 10 m | `basic-desert.heights`, 601 × 601 at 1 m | regenerated from the generator's own function (`scripts/basic-desert-height.py` now writes the store) — the surface follows the cosine ridge and wadi exactly; against the old 10 m piecewise-linear one it moved by at most 0.47 m (mean 2 cm), on the ridge's curved shoulders |
| highway-rest | `.asc`, 41 × 31 at 10 m | `highway-rest.heights`, 401 × 301 at 1 m | no generator: resampled by `TerrainHeightGrid.Sample`'s own rule (`scripts/resample-height-to-1m.py`) — a 10 m cell's diagonal runs through the 1 m cells' corners, so the surface is **exactly** the old one (max difference 2e-7 m) |
| air-range | `.asc`, 21 × 21 at 100 m | `air-range.heights`, 2001 × 2001 at 1 m | regenerated from `scripts/gen-air-combat-scenarios.py`'s `ground()` at 1 m; every check the script states is computed from the same function on the 1 m posts (`grid()`), so the checks cannot drift |

**Format choice.** HRTH v1 (`.heights`, §9) for all three: a 1 m grid in ESRI ASCII is 2–3× the bytes and parses as text (air-range's 4 M numbers); the store is a memory-mapped-sized float array the loader reads at once. Sizes: basic-desert 2.3 MB, highway-rest 1.0 MB, air-range 16.8 MB raw (tiles are 256² and padded; **1.2 MB gzipped**, which is what git stores — smooth ground). `scripts/hrth.py` is the one Python writer / reader (the format's definition is §9.1). No `.asc` terrain remains in `assets/terrain`; the `.asc` reader stays for hand-made terrains (rail `HeightStoreTests`).

**Cost** (measured `2026-12-17`, Debug build, this 4-core VM; before = the committed 10 m / 100 m grids, after = the 1 m stores):

| | basic-desert | highway-rest | air-range |
|---|---|---|---|
| grid | 61² at 10 m → **601² at 1 m** | 41×31 at 10 m → **401×301 at 1 m** | 21² at 100 m → **2001² at 1 m** |
| world load (`ReadWorld`) | 61 → 71 ms | 3 → 4-6 ms | 1 → 123-136 ms |
| ground soup (`TerrainWorldMesh.Build`) | 7 248 → 716 802 tris; 21 → 298-334 ms | 2 412 → 236 426; 1 → 54-70 ms | 800 → **8 000 000** tris; 0 → 3.25 s |
| navmesh bake (cold, all tiles) | 3.48 → 3.53-3.81 s | 0.77 → 0.98-1.18 s | **17.3 → 30.0 s** (14 112 tiles) |
| 3-D map: one chunk, level 0 / coarsest | ≈1.4 k tris → 131 606 (26 ms) / 2 304 | ≈0.2 k → 12 904 (4 ms) / 264 | 18 → 133 120 (47 ms) / 2 304 |

The 3-D map streams 256 m chunks with levels out to a 16 m cell (L-1..L-4): the coarse levels cost the same as before, a NEAR chunk at level 0 is now the 1 m surface (≈130 k triangles, 26-47 ms to build). The frame rail (display) was not run: no air-range / basic-desert frame rail exists. ⚠ air-range's 8 M-triangle soup and 30 s bake are the price of "every terrain at 1 m" for a 2 × 2 km range; the original note that an 8 or 24 km grid "did not load in the regression's 30 s" was about the bake — 2 km at 1 m is now at that edge too (a scenario load has the on-disk tile cache after its first bake).

