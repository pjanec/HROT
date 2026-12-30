<!--STATUS
state: LIVE
build-state: READY-TO-BUILD after §9 — the critical review's decisions are RULED (R-4232…R-4235, 2026-11-14) and §9.5 re-cuts the slices with every fix; ⭐ where §9 and an earlier row disagree, §9 wins. Was: READY-TO-BUILD P-1…P-4 — ✅ APPROVED 2026-11-14 (R-4228 G-1…G-3, R-4229 G-7…G-10, R-4230 G-12, R-4231 road corridors G-21…G-25); P-5 the ground-shaping tool and P-6 ditches ✅ approved in principle, their mockup UX/ground-shaping-and-ditches.svg (2026-11-14); §4d binds the later terrain-editor design
updated: 2026-11-14
current-answer: ⭐ §9 the critical review (read FIRST — it overrides the rows it names) · the whole file — §1 the request, §2 INVENTORY, §3 the diagrams, §4 decisions, §4a the ground-shaping tool (P-5), §4b road corridors at import (P-1), §4c ditches (P-6), §4c-1 crater cover and foxholes, §4c-2 the dugout (CE-13020), §4d ready for the terrain editor, §5 slices, §6 acceptance
stale-below: §4c-2 (the dugout's ramp / 2 m shelter / 0.7 m log-earth roof — SUPERSEDED 2026-12-18 by DESIGN_Earthworks_V_Trench §8) and the `ditch` / `foxhole` preset rows of §4c (now V shapes with a board floor; `at-ditch` and the `mf-*` ditches are as written)
known-rot: §4c-2 only (marked inline)
known-conflict: DESIGN_Terrain_Height.md TH-C ("a building stands on the LOWEST ground under its footprint") — overturned for a building that carries a pad, once G-2 is ruled
related-designs:
  - designs/urban-incident/DESIGN_Urban_Incident_Response.md — an incident cordon that closes SUMO's net only (not this design's both-nets blockage), so ambulances are not re-planned round their own scene
  - designs/modern-front/DESIGN_Earthworks_V_Trench.md — the V trench, the board floor and climb links for people (supersedes the 45° banks for people and the ramp-and-shelter dugout)
  - designs/vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the FPV's flight and its impact (`DroneImpactSystem`); §4c-3's net adds one catch question to its terrain arm
  - designs/modern-front/DESIGN_Drone_War_Behaviours.md — §9.1 DW-8 reads a sight line's transmittance ("leaves"); §4c-3's net is one such surface
  - designs/modern-front/PLAN_Modern_Front.md — §11.1 the dugout's geometry the user approved (its generator EARTHWORKS_Layout.py); §4c-2 holds the as-built numbers
  - designs/modern-front/DESIGN_Fighting_Position.md — a fighting position is DERIVED from a Ditch-mode ground shape here (foxhole, ditch): its occupant points beside G-36 / V-29 / V-30's cover points
  - designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — OWNS `OverheadCoverTest` (V3 / V8), which judges §4c-2's dugout roof
  - designs/modern-front/PLAN_Modern_Front.md — the modern-front programme; earthworks on a coarse grid and the at-ditch's banks (CE-13001, CE-13002)
  - designs/structure-damage/DESIGN_Solid_Building_Collapse.md — OWNS collapsing SOLID buildings (garages, sheds: R-4193's solid prisms) by an HE burst or a heavy vehicle's ram, into the house's rubble mound, recorded in its own per-cell `SolidDamage` (a `CellRecordSystem` sibling of `TreeDamage`, CE-11116)
  - DESIGN_Terrain_OSM_Bridges.md — PROPOSES that the net re-elevation (G-25) takes the DECK's height on bridged edges (a per-edge override), not the levelled ground under them
  - designs/engineering/DESIGN_Bridge_Laying.md — the laid bridge's road segment: an ADD through the same road-edit step (and its cut when it falls)
  - DESIGN_Terrain_Base_Edits.md — OWNS removing a baked-in building: its footprint is levelled by this design's `Level` shape once the building leaves the base (no longer an island)
  - DESIGN_Terrain_Editor_UX.md — CE-4594, the user-friendly way to reach and repeat the features §4d makes ready (toolbar row, sticky tools, snapping, the scatter's line, the Terrain Details tab); bound by §4d
  - DESIGN_Vehicle_Breaching.md — builds on P-0, R-4232 and P-2 here: a crushed roadblock re-opens its road; a breach is read at query time
  - PLAN_Dynamic_Terrain.md — OWNS the programme's task list (P-0…P-6 here, B-1…B-6 there), its order and its gates
  - UX/ground-shaping-and-ditches.svg — the mockup of P-5 and P-6 (the Earthworks picks, the Ground area, the Ditch, the Foxhole)
  - DESIGN_Terrain_Height.md — OWNS the height grid (TH-A/TH-B), its tiles (§9, CE-4365) and TH-C; this design adds the pad and the patched tiles
  - DESIGN_Terrain_Authoring.md — OWNS TA-4 (flatten under houses is required), L-5 (the house's pad field), S-5, and §18 the compiled overlay every node loads; P-2 here is its S-5
  - DESIGN_Terrain_Import_UTM.md — OWNS the importer (§11) every pipeline goes through, and §8 runtime destruction (breaches, collapses) whose path the crater rides
  - designs/navig-2/Navigation_Design_v2_0.md — OWNS R-218 (geometry changes are copy-on-write navmesh rebuilds) and §14 P3 (re-plan on changed tiles)
  - DESIGN_Peek_And_Fire.md — §9 P-7a OWNS the obstacle bake (a scenario entity that IS terrain, baked on every node) the patches and blockers extend
  - DESIGN_Terrain_From_OSM.md — OWNS the OSM pipeline that writes the input set (heights, roads with NetElevation, buildings)
  - blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS the SUMO traffic node; §15 the external bodies SUMO's cars brake for (SumoSharp H12)
  - DESIGN_Terrain_World.md — §11 the woods navmesh area priced per mover, the precedent G-9 follows
  - DESIGN_Visual_Effects.md — CH-1 the crater decal sized by explosive mass (kept; the crater record adds the ground)
  - docs/designs/modern-front/DESIGN_Front_Line_Terrain.md — the first terrain whose OWN earthworks come from its import input (the input set `ground` layer, CE-12020) and are carved on load (§9.18)
-->

# DESIGN — ground patches (house pads, craters) and road blockage

## 1. The request

🔒 User, `2026-11-14`: *"when we place a building into a slope, it is halfway hidden in the slope. What would it take to flatten the terrain surface
below the building?"* · *"what about the crater left behind a bomb explosion? This is a runtime change to the height matrix"* · *"How will the
craters work during replay? If we seek …"* · *"Sumo Sharp allows placing some obstacles on the road network so that sumo cars are forced to avoid
this place"* · *"how would vehicles detect the obstacle?"* · *"write the design now"*. Tracker: [CE-4403](blueprints/Blueprint_Issues_Tracker.md)
(pads), [CE-4590](blueprints/Blueprint_Issues_Tracker.md) (road blockage), [CE-4591](blueprints/Blueprint_Issues_Tracker.md) (craters); feeds
CE-4402 (low doors on a slope).

## 2. INVENTORY *(2026-11-14, `coordinator`)*

| query | total | found |
|---|---|---|
| `scripts/cbm.sh search_graph '{"name_pattern":".*(Height(Field\|Map\|Grid)\|Elevation\|TerrainWorld\|TerrainEdit\|TerrainPatch\|TerrainOverlay\|Ground(Height\|Grid)).*","label":"Class"}'` | 13 | `TerrainHeightGrid` (+ `TerrainHeightTiles`, 256² posts a tile, read-only), `TerrainWorld` (`Height { init; }`), `TerrainWorldMesh`, `TerrainWorldParser`, `TerrainWorldQuery`, `TerrainWorldLosStrategy`, `CachedGroundHeight`, `BepuHeightGridProbe` (a SPIKE, not production) — ⛔ no patch / pad / crater class |
| `… '{"name_pattern":".*(Closure\|Block(ed\|age)\|LaneClos\|Obstacle\|Incident\|Avoid\|Reroute\|EdgeCost).*","file_pattern":"*Sumo*"}'` | 12 | SumoSharp `ObstacleStore`, `ObstacleHandle`, `ExternalObstacle`, `ExternalBodyFeed` (+ `LaneObstacle`), `RerouteDriver`, `RerouteEdgeWeights` |
| `… '{"name_pattern":".*(RoadNetworkEdit\|RoadBlock\|Wreck\|Passab\|Traversab\|AgentType\|NavAgent\|VehicleNav\|AreaCost\|Crossable).*"}'` | 3 | `NavAgentProfile`, `WreckSpawnSystem`, (Stride's intent system) — ⛔ no road-blockage class |
| grep the import order | — | `TerrainImporter`: `HeightStage.Run` (`:71`) → buildings `BuildingTemplateGenerator.Generate` (`:92`) → vegetation; every pipeline (OSM, random `RandomTerrainPipeline.WriteGroundInputSet` → importer) passes through it; `NetElevation` lives in `Hrot.Terrain.InputSet` (shared); the OSM pipeline elevates its net BEFORE standing the buildings (`OsmTerrainPipeline.cs:102-123`) |
| grep where a building stands | — | TH-C: no explicit `baseZ` ⇒ `grid.LowestUnder(footprint)` (`TerrainWorldParser.cs:93-94, 175`) |
| grep the runtime terrain change | — | `StaticObstacleBakeSystem` (`StaticObstacleBake.cs:36-42, 186-195`): records hashed each frame, 0.5 s quiet, `Task.Run` bake (world + cover `TerrainResidency.cs:600` + touched navmesh tiles), `CommitObstacles` (`:618-634`) swaps references in a serial system; `BuildingDamage` (breaches, collapses) rides it, replicated (`dtBuildingDamage`), saved, seek-safe (UTM §8.3–§8.6, rails `Recorded_ALiveRepositorySeeked…`, `ASeekIntoALiveWorld_…`) |
| grep the overlay merge | — | `TerrainWorldMerge` keeps the BASE's `Height` (`:14, :99`) — heights are never patched |
| grep the house pad | — | `TerrainBlock.Pad`, `FeatureKinds.House(…, pad, …)` — carried, unused (Terrain Authoring L-5) |
| grep vehicle passability | — | navmesh areas priced per mover: woods = area 3, `DoorAwareQueryFilter` infantry ×1.5 · tracked ×4 · wheeled closed (`NavDoorways.cs:35`); a wreck already closes a gate to the `Vehicle` layer (`WreckBlocksStreetScenarioTests` ④⑤); moving vehicles re-plan on a changed tile (P3-b `TileSequenceAtPlan`) |
| grep the road graph | — | `PathfindingSolverSystem`: `NavRoadGraph` = Dijkstra over road segments, blind to obstacles, never stale (`:215-247`); only `BridgeClosureSystem` cuts segments (`RoadNetworkEdit.Without` + `RequestReplan`) and closes SUMO edges (`TrafficSession.SetClosedEdges` → `Engine.CloseEdge`) |
| grep what SUMO hears | — | `TrafficBodies.cs:83`: only bodies with a locomotion — a vehicle ⇒ lane obstacles on every lane its footprint overlaps (H12), a person ⇒ a crowd disc; ⛔ a `StaticObstacle` is skipped. SumoSharp also has `Engine.AddObstacle(lane, …, latPos, width)` |
| grep the crater today | — | a decal only (`EffectTkbCatalog` `DecalLarge`, 4.5 m, CH-1) |
| grep the 3-D ground | — | `TerrainChunks3D`: chunks rebuilt by DIRTY rectangles (`:102-144`, `DirtyMarginMetres`), objects marked `Stale` |
⚠ Graph coverage not checkable through the CLI.

| the proven solution | adopted / adapted / rejected — why (measured here) |
|---|---|
| a building PAD by cut-and-fill with a blended skirt (city builders, GIS site grading) | ✅ adopted — the 1 m grid makes a per-house pad exact; the skirt keeps doors reachable and slopes under the navmesh's limit |
| deformable terrain as copy-on-write chunks swapped atomically | ✅ adopted — R-218 already rules it; the 256² height tiles make it a 1–4 tile copy |
| per-agent area costs on one navmesh (Recast areas + query filters) | ✅ adopted — the woods already do it (CE-4369) |
| a per-frame obstacle scan in the movement code | ⛔ rejected — a second obstacle representation; planners would still route into it |

## 3. The design

### 3.1 Classes

```mermaid
classDiagram
  direction LR
  class GroundPatch {
    <<NEW record struct, FDP Terrain>>
    Shape : Area / Line / Disc
    Mode : Level / Raise / Lower / Corridor / Crater
    Class : Terrain / Obstacle
    polygon or polyline + width or centre + radius
    Z or dZ or depth · Skirt · Priority
  }
  class GroundPatches {
    <<NEW static, ONE function>>
    Apply(tiles, patches) TerrainHeightTiles
    PadOf(grid, footprint) float
    Touched(patches) tile set
  }
  class TerrainHeightTiles {
    <<existing, EXTENDED>>
    + WithTiles(replaced) - copy-on-write, shares the rest
  }
  class TerrainImporter {
    <<existing>>
    HeightStage applies pads before the store is written
  }
  class TerrainWorldMerge {
    <<existing, EXTENDED>>
    + the overlay's pads patch the base Height
  }
  class GroundDamage {
    <<NEW unmanaged component, recorded, replicated>>
    Craters[Capacity] centre, radius, depth, kind
  }
  class CraterRule {
    <<NEW static, data craters.json>>
    TryDecide(warhead kg, point, surface)
  }
  class AreaEffectSystem {
    <<existing, Muscle>>
    + decides a crater, beside BreachWalls
  }
  class StaticObstacleBakeSystem {
    <<existing>>
    + GroundDamage in the input hash
  }
  class TerrainResidency {
    <<existing>>
    BakeObstacles: + patches, + crater nav areas
  }
  class RoadBlockage {
    <<NEW, generalises BridgeClosureSystem>>
    blockers from replicated state
    full road: cut segment + CloseEdge
    part: SUMO lane obstacle
  }
  class DoorAwareQueryFilter {
    <<existing, EXTENDED>>
    + crater areas priced per mover
  }
  class TrafficSession {
    <<existing>>
    SetClosedEdges · ExternalBodies
  }
  GroundPatches --> GroundPatch
  GroundPatches ..> TerrainHeightTiles : WithTiles
  TerrainImporter ..> GroundPatches : pads at import
  TerrainWorldMerge ..> GroundPatches : pads at load
  AreaEffectSystem ..> CraterRule
  AreaEffectSystem --> GroundDamage : writes
  StaticObstacleBakeSystem ..> GroundDamage : reads
  StaticObstacleBakeSystem --> TerrainResidency
  TerrainResidency ..> GroundPatches : craters at runtime
  RoadBlockage ..> GroundDamage : reads
  RoadBlockage ..> TrafficSession
  DoorAwareQueryFilter ..> TerrainResidency : crater areas baked
```
*What it shows that prose hid: ONE patch function serves three moments (import, load, runtime) and ONE road step serves every blocker (bridge,
roadblock, wreck, crater); the only new state is one recorded component (`GroundDamage`) — everything else is a derivation of existing state.*

### 3.2 A bomb on a road, during a live run

```mermaid
sequenceDiagram
  participant AE as AreaEffectSystem (Muscle)
  participant GD as GroundDamage (recorded, replicated)
  participant BK as StaticObstacleBakeSystem (each query node)
  participant T as bake task (background)
  participant RZ as TerrainResidency.CommitObstacles
  participant RB as RoadBlockage (SUMO node + vehicles)
  participant V as vehicles / SUMO cars
  AE->>GD: CraterRule - a crater (centre, radius, depth) - merged into the entity
  GD-->>BK: replicated to every node
  BK->>BK: input hash changed - 0.5 s quiet
  BK->>T: Task.Run - patch 1-4 height tiles - rebuild world, cover, touched nav tiles (crater areas)
  T-->>RZ: the bake
  RZ->>RZ: swap references (serial system) - dirty rectangles out
  RZ-->>V: navmesh tiles re-versioned - routes crossing them re-plan (P3-b)
  BK->>BK: re-ground static entities inside the dirty rectangles
  RB->>RB: the crater covers every lane of a segment?
  RB->>V: yes - our road graph without it + RequestReplan + CloseEdge
  RB->>V: no - a SUMO lane obstacle (the H12 feed, a body at rest)
```
*What it shows: the ground, the navmesh and the roads all follow ONE record, each node deriving its own view; nothing scans records per frame,
and nothing new crosses the wire but the record.*

### 3.3 Seek in a replay

```mermaid
sequenceDiagram
  participant PB as PlaybackSystem.ApplyFrame
  participant W as the world
  participant BK as StaticObstacleBakeSystem
  PB->>W: keyframe restored - exactly the GroundDamage records of that moment
  W-->>BK: the input hash differs from the baked one
  BK->>BK: rebake (a scrub coalesces to the last keyframe)
  Note over BK: craters later than the moment are simply absent - no "when to create" logic
```
*What it shows: replay needs nothing new — the breach path already proves it (UTM §8.6 #8, #9).*

### 3.4 Who runs what, each frame

```mermaid
graph TD
  IMP[TerrainImporter - once, offline] --> HS[HeightStage - pads applied]
  SAVE[scenario save - OverlayCompiler] --> OVL[overlay pads]
  LOAD[TerrainResidency load - every node] --> MERGE[TerrainWorldMerge - overlay pads patch the base]
  MUS[Muscle tick] --> AE[AreaEffectSystem - CraterRule]
  TICK[every query node tick - serial] --> BK[StaticObstacleBakeSystem]
  BK --> TASK[background bake - GroundPatches]
  TICK2[node tick - serial] --> RB[RoadBlockage]
  RB --> SUMO[TrafficSession - SUMO node only]
  DISP[display-only node]:::nobake -.draws from the record, no bake.-> GDR[GroundDamage]
  classDef nobake stroke:#c80,color:#c80,stroke-dasharray: 5 5
```
*What it shows: pads cost nothing at run time (import and load only); craters cost one background bake per burst of blasts; the dashed edge — a
display-only node never bakes (the B-12 gate), it draws the crater from the record.*

## 4. Decisions — ✅ APPROVED `2026-11-14` (user: *"Approved"* — R-4228, R-4229, R-4230)

| # | lean | why | rejected |
|---|---|---|---|
| **G-1** | ONE `GroundPatches.Apply` over the height TILES for every moment: import, overlay load, runtime | ruling 9; a pad and a crater are the same operation with two shapes | three flatteners (importer, merge, bake) |
| **G-2** ⭐ | **a house carrying a pad stands ON its pad**; TH-C stays for walls, fences and houses without a pad | the user's complaint; TH-C chose the lowest ground only because nothing levelled the ground | today's lowest ground WITHOUT levelling (buries the uphill side) |
| G-3 | ⭐ **the pad's height = the house's EXISTING base: the LOWEST ground under its footprint (TH-C's height) — the ground is CUT down to it, never filled**; the skirt = 4 m smoothstep from the pad up to the natural ground; the cut capped at 3 m (a steeper site stays partly cut into the slope; a retaining wall is a later item); overlapping skirts blend by weight into one terrace; patches in canonical (key) order. 🔒 User, `2026-11-14`: *"why would I define the height of the house or the pad? Couldn't we take it automatically from the lowest part?"* | nothing moves: every building, door, interior floor and saved scenario keeps the height it has today — only the uphill ground is dug away; no field to author | ⛔ the MEAN under the footprint (the first lean — it moves every house on a slope up or down, re-heights saved content) · an authored height (nobody should set it) · the highest (deep cuts everywhere) |
| G-4 | **at import**: `TerrainImporter` reads the buildings FIRST, `HeightStage` applies their pads before the store is written, the buildings stand at their pad, and `NetElevation` (shared, `Hrot.Terrain.InputSet`) re-elevates the road net over the flattened store | every pipeline passes the importer — one place; roads must follow the pads | flattening in the OSM pipeline (misses the random and scale terrains) |
| G-5 | **scenario-placed houses** (Terrain Authoring S-5): the house IS an entity — `TerrainFeature {Kind House, Template, HeadingDeg, Pad}` + its `SimTransform`; the pad is NOT an entity: it is that house's footprint at its base height. At SAVE the `OverlayCompiler` expands it (`FeatureExpander.House`: `baseZ` = the lowest base ground under the footprint, unchanged) into the overlay: the building AND a pad part (footprint, `baseZ`, skirt); `TerrainWorldMerge` patches the base's tiles; the editor's live bake shows it while editing. ⭐ **Always automatic, no per-house knob**; the `Pad` field stays unused for a house. ⭐ **ONE pad rule:** the block fit's *Level houses on pads* (`TerrainBlock.LevelPads`, today writing the ground at the house's CENTRE, `FeatureExpander.cs:150`) uses the same base height | §18: compile at save, load everywhere; 📐 measured `2026-11-14`: two pad rules exist today (block: centre height; single house: none) | an authored pad / `PadMode` (withdrawn the same day — the user: nobody should set it) · patching at every node's load from the feature |
| G-6 | `TerrainHeightTiles.WithTiles(replaced)`: a new store sharing every untouched tile with its base (copy-on-write, R-218) | a crater copies ~1 MB of a 121 MB grid | copying the whole grid per bake |
| G-7 | **a crater is a RECORD**: `GroundDamage` (unmanaged, capacity 16, recorded, replicated, saved like `BuildingDamage`), decided by the MUSCLE in `AreaEffectSystem` from the warhead's explosive mass by `CraterRule` + `craters.json` (data: radius, depth, rim by kg, none below a threshold, none on water or a building floor; ✏ CE-5019 `2026-11-18`, lane ruling R-5064: ⭐ **none for a burst that BREACHES a wall within `wallContactM` (0.5 m) of its face** — a contact charge spends itself on the wall; 📐 before, bd-destruction's 8 kg charge left a 1.6 × 0.7 m pit at the gap the breachers never climbed out of; `AreaEffectSystem._spentOnWall`, rail `CraterTests.CE5019_*`) | the breach path, proven: replicated, saved, seek-safe | heights over the wire · a crater per node from the detonation event (a missed event diverges) |
| G-8 | **seek**: nothing new — the restored records rebake (§3.3); the ground lags a seek by one bake, the decal does not | measured on breaches | a "crater timeline" |
| **G-9** ⭐ | **passability by navmesh AREA, priced per mover** (the woods precedent): two areas, `CraterSmall` / `CraterLarge` (the threshold in `craters.json`, lean 3 m radius); infantry ×1.0 (a crater is cover — the EQS may value it later), **tracked: small ×3, large closed; wheeled: both closed** | one mechanism every planner already uses | a per-frame record scan in the movement code |
| G-10 | **road blockage — one step** (`RoadBlockage`, generalising `BridgeClosureSystem`): every static blocker (a collapsed bridge, a `StaticObstacle` — roadblock, wreck — and a crater) is mapped to the road it lies on: **every lane of a segment covered ⇒ the segment is cut from OUR road graph (`RoadNetworkEdit.Without` + `RequestReplan`) and `CloseEdge`d in SUMO; part of it ⇒ a SUMO lane obstacle** fed as a body at rest through the existing H12 feed (`ExternalBodyFeed` already maps a footprint to lane obstacles); removed ⇒ re-opened | one closure path (the bridge's) for every blocker; the H12 feed needs no new SUMO call | a crater-only SUMO path · `Engine.AddObstacle` directly (a second feed beside H12) |
| G-11 | **re-grounding**: after a commit, entities at rest inside the bake's dirty rectangles take the new ground height (a moving one re-samples by itself) | a soldier must not float over a crater or stand inside a new pad | — |
| **G-12** ⭐ | **the order**: P-1 pads at import (CE-4403) → P-2 road blockage (CE-4590, fixes today's roadblocks) → P-3 scenario pads (S-5) → P-4 craters (CE-4591) | P-1 fixes the buried towns now; P-2 fixes a live defect; P-4 reuses P-1's function and P-2's step | craters first |

⚠ Said: (a) the lag — a blast-to-navmesh delay of 0.5 s + one bake (≈ 4.3 s warm on scale-1, CE-4418); a vehicle already at the crater may enter
it; accepted, measured in P-4's demo; an emergency stop only if the demo shows it matters. (b) The commit's cost and the UI copy's hand-over in the
threaded editor are UNMEASURED — P-4 times the swap under a barrage and traces it. (c) The road graph's segment ↔ SUMO edge mapping is the
bridge's (T-7b); a crater mid-segment closes the whole segment.

## 4a. The ground-shaping tool — authored terrain, not damage *(P-5; user `2026-11-14`)*

🔒 User, `2026-11-14`: *"Doesn't this capability lead to something like a terrain height editor? … flatten or rise some part of the terrain during the
scenario editing phase"* · *"the terrain editing tool is not a crater. Usually it can be used for rising whole hills … which doesn't mean that that
creates an obstacle for the roads … the sumo navmesh would need to follow the heights, instead of placing a blocker"* · *"Yes, write it to the design"*.

📐 Measured `2026-11-14`: our navmesh is rebaked from the current world (follows) · our road graph stores heights RELATIVE to the ground
(`RoadNode.AboveGround`, `RoadHeights.Nominal` + `SurfaceZ`, TH-L — follows by itself) · ⛔ SUMO's net carries ABSOLUTE z written once at import
(`NetElevation`, AQ93 E2b / R-4025) and SUMO's own sim, the road scene and SumoSharp's `TerrainField` read the file — ⛔ it does NOT follow · SUMO's
car-following has no slope term (only z matters) · *Save terrain as* COPIES the base folder, heights and net included (`TerrainBake.SaveAs` →
`CopyTree`) — ⛔ a saved terrain would lose every pad and shape.

| | **crater** (runtime damage, P-4) | **ground shape** (authored terrain, P-5) |
|---|---|---|
| record | `GroundDamage` — recorded, replicated | a scenario `TerrainFeature` kind **Ground** + its polygon (`EditablePolyline`) — compiled into the overlay at save |
| our navmesh | crater AREAS priced per mover (G-9) | the new heights only — the slope limit decides |
| our road graph | a fully covered segment cut (G-10) | nothing — it follows the ground |
| SUMO | `CloseEdge` / a lane obstacle (G-10) | the net's z RE-ELEVATED over the shaped heights |

| # | lean (✅ approved in principle) | why | rejected |
|---|---|---|---|
| **G-14** | **a Ground feature** (`TerrainFeature.Kind = Ground`, the fields overloaded by kind as every kind does): a polygon + a mode — **Level to Z · Raise by dZ · Lower by dZ · Crater** (`Template` = the mode, `Pad` = Z / dZ) — + a skirt width; drawn like a wood or water (the existing area tools, U-7); edited in Details; live-baked in the editor like a house (§18e B) | the same entity / compile / live path as every terrain feature | a separate height-brush tool with its own storage |
| **G-15** | **never a blocker**: a Ground feature feeds neither the road-blockage step nor a navmesh area | authored terrain changes the ground; it does not damage the road | — |
| **G-16** | **SUMO follows by RE-ELEVATING the net** with the ONE `NetElevation` over the shaped heights: the compile writes an elevated net copy into the overlay when a shape touches a road (the SUMO node loads it instead of the base's); *Save terrain as* re-elevates the new terrain's net | SUMO's sim reads z from the file — a host drape would not reach its pedestrians and poses | the flat-net drape (`TrafficDrape`, a fallback for flat nets only) |
| **G-17** | **a crater never re-elevates SUMO** — it closes or narrows the road instead (G-10) | the two must stay apart: damage blocks, authoring reshapes | — |
| **G-18** | **the order of patches: ground shapes → house pads on the shaped ground → runtime craters**; a shape blends AROUND every building footprint + skirt (it never pushes the ground into a house — an imported house has a fixed `baseZ`); trees follow (their chunks rebuild from the current ground) | no buried house; one deterministic stack | re-basing imported houses (their interiors and keys move) |
| **G-19** | **steepness is shown, not enforced**: the tool reports the steepest road grade a shape creates and warns over ~15 % | SUMO ignores slope; our off-road vehicles meet the navmesh slope limit | refusing a shape |
| **G-20** | ⭐ ***Save terrain as* WRITES the patched height store and re-elevates the net** (pads, shapes) instead of copying the base's — part of P-3 | without it a saved terrain loses every pad (measured: `CopyTree`) | — |

⚠ Open: the elevated net copy's size for the city battle's net (measured in P-5; written only when a shape touches a road). ⭐ **The UI's mockup:
[UX/ground-shaping-and-ditches.svg](UX/ground-shaping-and-ditches.svg)** (`2026-11-14`, R-4143) — panels A–C and F. It adds three things the
design did not draw: a 7th Add Entity group **Earthworks** (Level / Raise / Lower / Crater / Ditch / Anti-tank ditch / Foxhole, each tile naming
its tool and its class, G-31); a **tint of the height CHANGE** on the 2-D map while drawing (the 2-D map draws no heights today — new); and an
*Effect* read-out in Details (grade, area, what is kept out, newest-wins, the SUMO line). Crater in Details saves a crater RECORD (V-14).

## 4b. Road corridors at import — the road levelled across, the third shape *(P-1; ✅ R-4231, user `2026-11-14`: "Corridor patch at import, yes, All leans accepted")*

🔒 User, `2026-11-14`: *"the sumo road network is going along a hill on the steep part, and we want the road surface to be horizontal … the road basically
needs to flatten the terrain under it … automatically during terrain import phase, both for osm import and random terrain import … It is the same
flattening like for the houses, just along a line. And it is not happening during scenario editing."*

📐 Measured: every pipeline passes `TerrainImporter`, which writes the store (`HeightStage`, `:71`) and then COPIES the net unchanged (D1, `:79-85`); the
net's z was written earlier by the OSM pipeline / the synth writer over the UNLEVELLED ground (`NetElevation`), which KEEPS a z a point already has;
the net gives every lane a width (demo-city: 4.0 m roads, 2.0 m walks, 6.4 m) and every junction an outline; the road ribbon is drawn at its
centreline z, level across — today it cuts into the uphill side and floats over the downhill side; our road graph is ground-relative (follows).

| # | ✅ ruled | why |
|---|---|---|
| **G-21** | the importer reads the net BEFORE writing the store; per EDGE a `GroundPatch {Line, Corridor}`: the centreline profile = the ground along it, SMOOTHED over ~30 m (the 30 m DEM's ripple out, the real grade kept); LEVEL ACROSS the edge's full width (all its lanes + a 1 m shoulder); a 3 m skirt (cut uphill, fill downhill); a junction levelled flat at its z | the same patch along a line; one place for OSM and random |
| ⭐ **G-21a** *(CE-4694 ②, as built `2026-11-25`)* | ⛔ "per EDGE" left a CLIFF down every two-way road on a cross-slope: SUMO writes a two-way road as TWO edges (one per direction), each became its own corridor levelled to its own profile, and "the nearest road wins" stepped between them along the centreline — 📐 0.6 m on Stechovice's west-bank secondary road (a vehicle climbs 0.2 m: the vehicle navmesh was cut along the road, and a bridge ramp landing on it was unreachable). ⭐ Opposite edges between the same two junctions are PAIRED into ONE corridor along their midline (half-width = both carriageways + the shoulder) when the carriageways are adjacent (mean gap ≤ their half-widths + 1 m); a divided road keeps two (its median is never levelled). Importer revision 4 (every imported terrain re-imports once). Rail `ImporterTests.CE4694_*` | one profile per ROAD, not per direction |
| ⭐ **G-21b** *(CE-5523, R-5086, `2026-12-29`; ⛔ SUPERSEDES G-21's "a junction levelled flat at its z")* | ⛔ a FLAT junction on a hill swallowed the road's rise: each plate takes the centre's height over its whole outline, the edge's profile is pinned to the two centres' heights, so the rise between two junctions is squeezed into the road left between their plates — 📐 Štěchovice's old-town south main road rises 5.4 m between centres 28 m apart (≈ 11°) but the two plates (≈ 8 m and 5 m deep) left 16 m, ≈ 21° at its steepest ⇒ no vehicle navmesh for 6 m (the climb limit is 20°). ⭐ A junction is a TILTED PLANE: the least-squares plane of the natural posts under its outline, through the natural height at its centre, its tilt capped at **8°** (`RoadCorridors.MaxJunctionTiltDeg`); each edge's profile is pinned to its junctions' PLANES at the edge's own end points (not to the centres). A junction on level ground is unchanged. Importer Revision 17. ⭐ As built (`a1f7d1010f`): `RoadCorridors.JunctionPlate` / `FitTilt` (Fdp.Toolkits), the plates fitted in `Corridors.Apply` before `Level`; proved by rails `CE5523_*` and the scenario `osm-old-town-drive`. ⚠ Left as is: a plate's edge where NO road leaves still meets the natural ground with a step (smaller on a slope than the flat plate's) | the proven practice: a junction follows the grade of the roads through it, gently | raise the 20° climb (lets vehicles up real steps) · a profile ignoring the plate (a step at its edge, V-22) · smaller outlines (SUMO's are where cars turn) |
| **G-22** | bridges and tunnels are skipped (the valley under a bridge stays) | — |
| **G-23** | the corridor cut / fill is capped at ~6 m — beyond it the road keeps the natural cross-slope (no canyon) | real roads cut deep; a cap stops a pathological carve |
| **G-24** | **road corridors are LOCKED** for every later patch: a house's skirt, a scenario shape, a ditch never alter a corridor cell (a shape that RAISES a hill across a road re-levels the touched corridors with the same function at compile, before re-elevating the net — G-16) | the road stays level whatever is added around it |
| **G-25** | after the store is written, the importer **re-elevates the net** from it (`NetElevation`, forced to overwrite the old z) and writes that net instead of a copy; the vehicles' road graph is read from it as today | SUMO, the drawn road and our road graph agree; nothing at run time |

## 4c. Ditches — a lowered line the author draws; cover and an obstacle *(P-6; user `2026-11-14`)*

🔒 User, `2026-11-14`: *"What about a ditch. It can be also some kind of terrain flattening feature drawn or made along a line that is edited by the
author of the scenario and can serve as a cover point for soldiers."*

📐 Measured: sight and fire are blocked by the ground (`TerrainWorld.cs:552`, TH-D: the trace over the height grid) ⇒ a man prone in a ditch IS hidden
by the ground itself; ⛔ the automatic cover points come only from building / wall prisms (`TerrainCoverProvider`) ⇒ nobody would SEEK a ditch.

| # | lean | why | rejected |
|---|---|---|---|
| **G-26** | **a Ditch feature**: `TerrainFeature.Kind = Ditch` + its `EditablePolyline` (an open line, the existing line tool like a wall, U-7), width, depth, bank slope; a `GroundPatch {Line, Lower}` — the corridor shape lowered; compiled into the overlay, live-baked | the same family and tools as walls and woods | a ditch as a prism (it is ground, not a wall) |
| **G-27** | **a ditch gives COVER POINTS**: `TerrainCoverProvider` gains a second source — ground-cover from Obstacle-class patches: along a ditch's banks a point every `Spacing`, facing out, stance by depth (≥ 1.5 m stand · ≥ 0.9 crouch · ≥ 0.45 prone — the wall rule); a crater's rim the same | the EQS finds it like any wall; the sight blocking is already real (TH-D) | a ditch-only cover search |
| **G-28** | **a ditch is an OBSTACLE-class patch**: a navmesh area priced per mover by width × depth (the crater rule, `craters.json` beside a ditch table): infantry passes (a small cost); an anti-tank ditch (≥ ~3 m wide, ≥ ~1.5 m deep) closes tracked and wheeled; a shallow one closes wheeled only | it is what a ditch is for | a terrain-class patch (no area — vehicles would drive through an anti-tank ditch) |
| **G-29** | a ditch NEVER cuts a road corridor (G-24) — it stops at the corridor; a roadside ditch runs beside it | no hidden road closure; a culvert is a later item | — |

⭐ **Mockup: [UX/ground-shaping-and-ditches.svg](UX/ground-shaping-and-ditches.svg)** panels D (the Ditch, its Details: presets, width, depth,
bank slope, the cover / vehicle read-outs) and E (the Foxhole: a click + heading, four all-round points per V-29, the coarse-grid warning).

## 4c-1. Crater cover after the gases clear, and foxholes *(user `2026-11-14`)*

🔒 User, `2026-11-14`: *"soldiers can use the crater as a cover as well after some time when the gases from the explosion have already
ventilated. Also, please think about foxholes … Foxhole is basically just a very short ditch in this case, and maybe not so deep."*

📐 Measured: an HE blast leaves NO timed hazard (`AreaEffectSystem.cs:100-125` requests a cloud only for `Irritant` and venting smoke rounds) ·
cover points are built once with the bake and immutable (`TerrainCoverProvider`) · infantry walks ≤ 60° and steps 0.4 m, vehicles ≤ 20° and 0.3 m
(`RecastNavmeshBaker.cs:68-89`) · the height grid is 1 m on imported terrains, coarser on older `.asc` ones.

| # | lean | why | rejected |
|---|---|---|---|
| **G-35** | **a crater becomes cover after its gases clear**: each crater entry carries `BornAt` (sim time, recorded ⇒ replay agrees); its rim cover points carry `AvailableAt = BornAt + coverAfterSeconds` (by size, `craters.json`, e.g. 60 s) and the cover query skips a point before it — the ground still hides a man already in it (TH-D) | data, not a new hazard system; the immutable provider stays immutable | a gas cloud per HE blast (a second hazard system for one delay) |
| **G-36** | **a foxhole is a Ditch preset**: *Foxhole* ≈ 2 m long × 1.5 m wide × 1.0 m deep, placed by a CLICK with a heading (the point tool) — a short Line·Lower patch; ONE cover point facing its heading, stance by depth (≈ 1 m ⇒ crouch); defending squads take their posts from cover points ⇒ they use foxholes with no new behaviour; a line of fighting positions is the terrain-editor design's (CE-4594) | the same feature, the same patch; the posts already come from cover | a separate foxhole kind |
| **G-37** | **the honest limit**: at 1 m posts a foxhole is a ≈ 3 × 3 m dip with sloped sides — coarse, but it blocks sight and gives cover; on a grid coarser than ~1.5 m the tool warns it will not form; a finer local inset is the separate sparse-inset idea (CE-4012), not here | the user accepted the coarseness | carving below the grid's resolution |
| **G-38** | **passability by slope, no special case**: a dip / foxhole's walls (~45°) are walkable for infantry (≤ 60°) and closed to vehicles (≤ 20°) by the bake itself; only a ditch or crater big enough to matter gets a priced obstacle area (G-28, G-9) | the navmesh already says it | an obstacle area for every small hole |
| **G-39** *(user `2026-12-13`: "for trenches the ground stays green but it should become soil-colored (brown or something) where dug" · "option A please")* | **DUG SOIL — one rule, every renderer**: `GroundPatches.SoilOf` gives, per height sample, how bare the ground is (0 = untouched … 255 = dug soil): a Ditch's / Foxhole's footprint and its spoil, a `Lower` ground area's cut, and a crater's bowl and rim; HROT's 3-D map blends the ground to soil by it (beside the steep-bank earth rule), and the gateway sends the same values with its height patches (DD-036 P-9). Built as CE-11111 | a slope-only rule leaves a dug floor green; a per-renderer guess would make HROT's map and the IG disagree (R-157) | a soil colour chosen by each client |

### G-39 AS BUILT *(CE-11111, `2026-12-13`, unreal-ig)*

`GroundPatches.SoilOf(world, x, y)` → `GroundSoil` (`FDP/Toolkits/Fdp.Toolkits/Terrain/GroundSoil.cs`), memoised per world, null mask (0 B) when nothing is dug. **The rule**: a `Ditch` / foxhole and a `Lower` shape are 255 inside their polygon and, over their skirt (the banks and spoil), `GroundShapes.Weight` — the SAME smooth weight the height uses, so the soil is exactly as far as the ground was dug; `Level`, `Raise` and berms are 0; a crater (`CraterTable`, the runtime `GroundDamage` ones too) is 255 inside its radius and fades linearly to 0 at its outer radius (the rim); overlapping diggings take the largest. **HROT's map**: `TerrainWorldMesh.GroundBins.GroundMaterialAt` tags every ground cell (plain and chunked) `soil-1`…`soil-4` (a quarter … all the way, from soil ≥ 32), `TerrainLayer3D.ColourOf` lerps `GroundColor` → `SoilColor` and the earth pattern shows from `soil-3`. ⚠ There was no "steep-bank earth rule" in the ground colouring to sit beside (measured: the 3-D layer colours a ground triangle by its material tag only) — the soil blend is the first slope-free ground tint. **The IG**: `HeightPatch.Soil` per sample (gateway DD-036 P-9); a crater is always soil by the client guide. Granularity: a ground cell is one tag (1–2 m cells), so the blend steps in four tints — the gateway sends the per-sample values, a client may blend finer.

## 4c-2. The dugout — a covered hole for people *(CE-13020, MF-1c; backend, `2026-12-17`)*

<!-- build-state of this section: ⛔ SUPERSEDED 2026-12-18 by designs/modern-front/DESIGN_Earthworks_V_Trench.md (CE-13036) — the ramp, the 2 m shelter and the 0.7 m log-earth roof are GONE; a dugout is now a V foxhole with a thin branch roof. Read this section as HISTORY; the `log-earth` material and `blastResistanceMmRhaPerM` (CE-3583) it introduced stay (R-4409). -->

> ⛔ **SUPERSEDED (backend, `2026-12-18`, CE-13036).** Everything below in §4c-2 describing the dugout's ramp, its 2.2 m shelter and its 0.7 m log-earth roof is overtaken by [`DESIGN_Earthworks_V_Trench.md`](designs/modern-front/DESIGN_Earthworks_V_Trench.md) §8 (AS BUILT). Do not quote it as current.

🔒 Handoff C-1 (coordinator, `2026-12-17`): *"ONE earthwork pick `dugout`: a foxhole carved as today + a log-and-earth roof slab over it (a solid prism
the sight / fire queries already know) + an entry on one side; its hole stays a fighting position (FP-1). Reuse: the terrain's slab / prism kinds,
`OverheadCoverTest`; ⛔ no second cover system."* · Research (`RESEARCH_Modern_Battlefield.md` §Fortifications): *"2025-style covered 2–3-person pits,
a log-and-earth platoon dugout"*.

### INVENTORY *(queries run `2026-12-17`)*

| query | result |
|---|---|
| `search_graph name_pattern ".*OverheadCover.*"` | **1 class** `OverheadCoverTest` (`Spatial/Eqs/OverheadCoverTest.cs`) + 3 rails (`TerrainEqsTests.V3_*`); ⇒ the roof is judged by it, no second test |
| grep `"foxhole"` over `FDP` `Hrot` (non-test) | **10 sites**: `FeatureKinds.Ditch` (the compile), `DitchPresets.Of`, `GroundShapes.ModeOf`, `InputSetChecks.GroundModes`, `TerrainPicks` (the Earthworks pick), `TerrainBirth` (its name), `TerrainFeatureGizmo` (the point tool), `GroundFeatureDetailsView` ×3 (presets, read-outs) |
| terrain part kinds (`TerrainWorldParser`) | `prism` = a SOLID polygon from `baseZ` (default the LOWEST ground under it) to `baseZ + height` — in sight, fire, the navmesh soup; `slab` = a WALKABLE surface |
| `QueryFireCore` (`TerrainWorld.cs:1269`) | the ground + **prisms** + door / pane leaves; ⛔ **no walkables** ⇒ a `slab` roof would hide a man from sight and stop no fragment ⇒ the roof is a **prism** |
| `InsideFootprint(x, y)` callers | `TerrainWorldQuery.TryStandAt:84`, `EqsTerrainSight.InsideSolid:67`, `GroundDamage:205`, `VehicleFootprint:88` (band form when it has a height) — ⛔ **a prism's footprint is solid at EVERY height** ⇒ nothing could stand under a raised roof |
| the band form `InsideFootprint(x, y, zLo, zHi)` | exists (CE-4366); used by `TerrainCoverProvider:318`, `ProneClearance:97` |
| blast (`AreaEffectSystem.cs:212-245`) | fragments: the trace's resistance (a 0.7 m `timber` roof = 84 mm RHA ⇒ none through); blast: a CLOSED barrier multiplies `exp(−R/100)` (`IsClosedBarrier`: slab / ramp / door / a building's panel), an OPEN one shadows by diffraction, **floor 0.3** (`ShadowFloor`) |
| `FightingPositions.Of` | a !Obstacle Ditch quad 0.9–1.8 m deep ⇒ a foxhole: two positions at its centre; deeper ⇒ none (`MaxDepth`: he cannot fire over the lip) |
| infantry navmesh | `AgentHeight 1.8`, slope ≤ 46°, step 0.4 (`RecastNavmeshBaker.cs:68-75`) |
| materials | `timber` 120 mm/m, `earth-berm` 60, `sandbags` 100 (`Terrain/Data/materials.json`) — no new material |

### The parts — one pick, three terrain parts

```mermaid
classDiagram
    class TerrainFeature {
      <<existing, unmanaged>>
      Kind = Ground
      Template = "dugout"
      HeadingDeg
      Pad : depth override (0 = preset)
    }
    class FeatureKinds {
      <<existing>>
      Ditch(label, mode, …) JsonObject
      +Dugout(key, at, heading) JsonObject[3]  «new»
    }
    class DitchPresets {
      <<existing>>
      Of(mode)
      FoxholeLength
      +Dugout dims «new consts»
    }
    class GroundShape {
      <<existing>>
      Mode Ditch · Obstacle false · Value depth · Polygon quad
    }
    class TerrainPrism {
      <<existing>>
      Kind Wall · BaseZ · TopZ · Material timber
    }
    class FightingPositions {
      <<existing, unchanged>>
      Of(world) : the open hole's 2 positions
    }
    class OverheadCoverTest {
      <<existing, unchanged>>
    }
    class TerrainWorldQuery {
      <<existing>>
      TryStandAt(x, y, zHint) «band form: DG-3»
    }
    TerrainFeature --> FeatureKinds : compiled at save / live overlay
    FeatureKinds --> GroundShape : ① fighting hole (foxhole, 1.0 m)
    FeatureKinds --> GroundShape : ② shelter (2.0 m)
    FeatureKinds --> TerrainPrism : ③ roof over ②
    GroundShape --> FightingPositions : ① only (② is past MaxDepth)
    TerrainPrism --> OverheadCoverTest : blocks the vertical line
```
*What the picture shows that prose hid:* nothing new is stored — the pick is ONE existing `TerrainFeature`, and every effect comes from three parts
that existing readers already understand. The one changed READER is `TryStandAt` (DG-3).

```mermaid
sequenceDiagram
    participant FPV as FPV / bomb (burst on the roof)
    participant AE as AreaEffectSystem
    participant TW as TerrainWorld.QueryFire
    participant Man as the man on the shelter floor (−2.0 m)
    FPV->>AE: DetonationNotification (burst at the roof top, +0.7 m)
    loop each body point
        AE->>TW: Trace(burst → point, Fire)
        TW-->>AE: roof prism (timber, 0.7 m ⇒ 84 mm) [+ ground]
        AE->>AE: fragments: transmission(84 mm) ⇒ 0
    end
    AE->>AE: blast: barrier × shadow(roof TopZ − his feet, ~0 m behind) — DG-4 decides which
    AE-->>Man: damage = frag 0 + blast × (0.3 shadow | exp(−R/100) closed)
```
*What it shows:* fragments are already stopped; the open question is only the BLAST factor — the reason DG-4 is measured, not assumed.

```mermaid
graph TD
    Pick["Earthworks pick 'Dugout' (TerrainPicks, ui lane catalogue)"] --> Feat["TerrainFeature.Ground template=dugout"]
    Feat -->|save: OverlayCompiler / editor live overlay| FK["FeatureKinds.Dugout → 3 GeoJSON parts"]
    FK --> Parser["TerrainWorldParser (every node, at load)"]
    Parser --> Merge["TerrainWorldMerge: GroundShapes carve ①②"]
    Parser --> Prisms["Prisms: roof ③"]
    Merge --> Nav["navmesh bake (Recast: floor under the roof, 2.1 m clear ≥ 1.8)"]
    Prisms --> Nav
    Prisms --> Sight["sight / OverheadCoverTest"]
    Prisms --> Fire["QueryFire → AreaEffectSystem (each frame, on bursts)"]
    Merge --> FP["FightingPositions.Of (① only)"]
    Prisms --> Stand["TryStandAt — band form (DG-3)"]
```
*What it shows:* every consumer is reached through the parse every node already does — no host can lack the roof; no new system, no new component.

### Decisions

| # | lean | why | rejected |
|---|---|---|---|
| **DG-1** | **one pick `dugout` = a `TerrainFeature.Ground` with template `dugout`** (a click + a heading, the foxhole's point tool), compiled into THREE parts: ① the **fighting hole** at the front — the foxhole part as built (2 × 1.5 × 1.0 m); ② the **shelter** behind it along the heading — a foxhole-mode quad 2.5 m long × 2.0 m wide × **2.0 m** deep; ③ the **roof** over ② — a `prism`, `timber`, **0.7 m** thick (logs + earth), footprint ② + 0.4 m on the back and the sides (resting on the ground), `baseZ` = the parser's default (the lowest natural ground under it) | three parts every reader knows; the front hole is the "entry on one side" AND the fighting position (FP-1) | a new `GroundShapeMode` or a dugout component (a second cover system) |
| **DG-2** | **the shelter is NOT a fighting position**: 2.0 m > `MaxDepth` 1.8 ⇒ `FightingPositions.Of` skips it by its existing rule; the fighting hole ① keeps its two positions | a man under a roof cannot fire over a lip; no code change in FP | a dugout flag in `FightingPositions` |
| **DG-3** | **standing under a RAISED solid**: `TryStandAt` (and `EqsTerrainSight.TryPlace`, which has a Z) reject a point only when a solid's height band meets the man's — `InsideFootprint(x, y, z, z + 1.8)` at the surface found — so a building (its base on the ground) is still solid at every standing height, a roof 2 m over the floor is not | the band form exists (CE-4366) and is index-backed; the one rule change that makes a covered space usable | ⛔ the XY-only callers that have no Z (`InsideSolid` on a bare XY, `GroundDamage`'s burst-on-a-solid) stay as they are — a burst ON the roof is a burst on a solid (no crater), correct |
| **DG-4** | **the roof's blast factor is MEASURED by the scenario first** (row ②): fragments are stopped by the 84 mm already; the blast reaches him through the open-obstacle shadow (floor 0.3). ⭐ Lean if row ② is red: the dugout roof is a **CLOSED barrier** (the burst and the man are on opposite sides — he is enclosed), marked by the prism's label prefix `dugout-roof` → `IsClosedBarrier`; its transmission `exp(−R/100)` with R = the roof's resistance — so the roof's THICKNESS sets it (0.7 m timber ⇒ 0.43; the preset thickens to **1.2 m** (log + earth layers, R ≈ 144 ⇒ 0.24) only if 0.43 still wounds) | a roof is the textbook closed barrier; one data-driven factor, no special case per warhead | ⛔ a fixed "dugout blocks all blast" (a heavy bomb on a field dugout does kill — the scale follows R) |
| **DG-5** | **the vehicles**: ① and ② are !Obstacle holes — closed to vehicles by their walls' slope (G-38), as the foxhole; the roof prism is a solid in the soup | nothing new | — |
| **DG-6** | **the editor**: a *Dugout* tile in Earthworks (the foxhole's point tool) and its name in `TerrainBirth`, its preset in `DitchPresets` / `InputSetChecks.GroundModes`; the Details view's preset list is the ui lane's (a NOTE) | the pick reaches the author by the existing path | — |

**Limitations (said):** TR-like coarseness — at 1 m posts the two holes merge into one sloped pit (G-37's limit; terrains are stored at 1 m since R-11027);
the roof does not collapse or burn (a later item, beside `SolidDamage`); the XY-only EQS placement (`InsideSolid` without a Z) still treats the roof's
footprint as solid, so an EQS generator that places by XY alone never proposes the shelter floor — the scenario places the man; the brain's own use of
the dugout (seek it under a drone threat) is behaviors' (`OverheadCoverTest` already scores it).

### Done when *(feature scenario first — R-4402)*

`front-dugout-vs-bomber` (city-battle): a man on the shelter floor of a dugout and a man in an open foxhole, each under a drone's burst (an FPV dive /
a bomber's drop at him). ① the dugout man is under overhead cover (a `field` row on the probe of `OverheadCoverTest` at his point, or an equivalent the
grammar has) · ② `never` the dugout man's health < 100 · ③ control: the open-foxhole man is hit (his health < 100). Rails: the compile of a dugout
(three parts, the roof over the shelter), `TryStandAt` under the roof true / inside a building false, `FightingPositions.Of` = the front hole's two
only, `OverheadCoverTest` covered at the shelter, the blast through the roof (DG-4) — each red-proved.

**AS BUILT `2026-12-18` (backend, CE-13020 reshape - obligation 5; 📄 [PLAN_Modern_Front §11.1](designs/modern-front/PLAN_Modern_Front.md), the shape the user approved, `EARTHWORKS_Layout.py` its reference).** Frame: u along the heading toward the enemy, v across; ⭐ the click is the FIGHTING HOLE's centre (u 4.5), the shelter is BEHIND it (−u).

| piece | as built |
|---|---|
| ① fighting hole | floor u 3.5…5.5 × v ±0.75, 1.0 deep (the foxhole's), skirt 1.5 m all round |
| ② shelter | floor u 0…2.5 × v ±1, **2.0 deep** (✅ the 2.2 m workaround is gone), skirts: back 1 m, sides 1 m (steep, ≈63° on a 1 m grid), **front 3 m** (the ramp up to ①, ≤ 45°) |
| ground | the DEEPER of ① and ② (a union `Group`); each `d · smoothstep(1 − n)`, `n = max over sides (excess ÷ that side's skirt)` — **rectangular contours**, `GroundShapes.SideWeight` (⛔ not the max of per-edge Euclidean weights). **The only new terrain code: `GroundShape.SideSkirts` + `Group`**, a part's `skirts {back, front, side}` + `heading` + `group` props (the parser classifies each edge by its outward normal against the heading); ordinary foxholes, ditches and areas keep the uniform skirt, untouched |
| ③ roof | prism u −2…2.5 × v ±3 (1 m past the rim at the back and the sides), **0.7 m** (✅ back from 1.6 m), `baseZ` written explicitly = the lowest natural ground under it, material **`log-earth`** |
| the roof's blast | ⭐ **CE-3583 closed**: `materials.json` gained the optional `blastResistanceMmRhaPerM` (absent = the fragment resistance: every other material and every building is bit-identical, a rail checks it); `AreaEffect.BlastResistanceOf(crossing)` reads it for the crossing's material (the crossing already carried its material name — nothing added to it); `log-earth`: fragments 120 mm/m (like timber), **blast 800 mm/m**. Measured with the real FPV warhead (6016), burst on the roof, man on the shelter floor: fragments 0 · barrier 0.0037 · **blast damage 0.55** (of 150; a man has 25); 616 in the open |
| DG-3 + EQS | `TryStandAt` as in the first AS BUILT (band from 0.05 m below his surface to +1.8 m); `EqsTerrainSight.InsideSolid(world, p, z)` (the Z form; `TerrainCoverProvider` uses it). A shelter-type query (a grid, then `OverheadCoverTest`) offers the shelter floor (rail); ⚠ `FindShelter`'s own grid is 5 m (a vehicle's): a SOLDIER's shelter query (behaviors' `MoveToCover`) needs a 1 m grid |
| measured on a 1 m grid | four alignments of the click: walls ≤ 63.5° (worst reaches ≥ 60°), the way in ≤ 45°, ≥ 6 full-depth floor posts, 1.0 m in the hole; headroom 2.0 m under the roof |

⚠ Row (2) of `front-dugout-vs-bomber` is back to **never wounded**. Row (4) (the user's): the drone overhead sees the man crouched in the open foxhole (2.5 s) and not the man under the roof - judged from 17.5 s, the last 0.75 s of the dive: from farther out and low it CAN see down the open ramp into the shelter's mouth (as the drawing's green line says).

**⛔ SUPERSEDED `2026-12-18` — the FIRST AS BUILT (5d2abe5922): its 2.2 m shelter, 1.6 m roof and the walls it describes are replaced by the AS BUILT above (PLAN §11.1's shape, a 0.7 m log-earth roof). Kept for the measured ladder.** Built as DG-1…DG-6 draw it; every deviation below was MEASURED. The numbers the design left open:

| DG | as built | prior state (superseded) |
|---|---|---|
| DG-1 | `FeatureKinds.Dugout` (called before `GroundShapes.ModeOf`): ① the foxhole hole, ② the shelter beginning where ① ends along the heading, ③ the roof prism. **Shelter depth 2.2 m** (`DitchPresets.DugoutShelterDepth`) | 2.0 m: on 1 m posts the floor measured -1.81 at its centre (the front hole's 1.5 × depth skirt), leaving 1.8 m of headroom to a roof at 0 - a standing man touched it. 2.2 m gives -1.9 … -2.2 on the usable half (the shelter's front metre is a slope, not floor). Draw order: ① newer than ② - the other way round the shelter's skirt deepened the fighting hole to -1.74 |
| DG-1 roof | **`baseZ` written explicitly** from the base world's lowest ground under the roof; **thickness 1.6 m** (`DugoutRoofHeight`), label `dugout-roof/<key>` | `baseZ` "the parser's default" is **0** in an overlay (it has no ground): on city-battle (ground 2.0 m) the roof came out at 0..0.7, buried in the hill, and the man placed in the shelter was lifted onto it. 0.7 m: see DG-4 |
| DG-2 | unchanged - `FightingPositions.Of` gives the front hole's two positions only (rail) | - |
| DG-3 | `TerrainWorldQuery.TryStandAt`: the band form from 0.05 m BELOW his surface (`StandingTolerance`) to `surface + 1.8` (`TerrainWorld.StandingClearance`) - a solid whose top IS his surface is one he would stand ON (a building, a block, a wall, a roof: rejected as before, even for a hint on its top), a roof 2 m over his floor is not. ⚠ The design's plain `[z, z+1.8]` let a man 'stand' on a 10 m block and `BodyGeometryDto` put a hull on a sandbag wall (`CE4600_AnIfv_Crushes…` red). `EqsTerrainSight.TryPlace` needed no edit: it calls `TryStandAt`. **One more change the design did not foresee: `TerrainWorld.SurfaceZCore`** keeps the ground a candidate under a free-standing solid raised a man's height over it | a man spawned in the shelter was lifted to the not-yet-carved ground (2.0) and then onto the roof's top for good, because a prism whose base was within reach took the ground away |
| DG-4 | **the roof IS a closed barrier** (`IsClosedBarrier(kind, building, label)`, label prefix `dugout-roof`), **1.6 m thick**. Measured with the real FPV warhead (6016), burst on the roof, man on the shelter floor, `Hrot.Core.Tests` `NedTkbBuilderCombatTests.CE13020_AnFpvBurst…`: **0.7 m open (floor shadow 0.3) → blast 45; 0.7 m closed (exp(-84/100) = 0.43) → 65 (⚠ WORSE than the shadow floor); 1.2 m closed (0.237) → 35.5; 1.6 m closed (0.147) → 21**. Fragments are 0 at every step (exposure 0). A man has **25** health. In the open the same burst does 616 | the lean "0.7 m closed, 1.2 m if still red": 1.2 m still kills (35.5 > 25) |
| DG-6 | Earthworks pick + name + point-tool gizmo (three one-line edits in ui's files: `TerrainPicks.cs`, `TerrainBirth.cs`, `TerrainFeatureGizmo.cs`), `InputSetChecks.GroundModes`; the Details view is the ui lane's - [NOTE](blueprints/batches/NOTE_Backend_To_Ui_Dugout_Details_Presets.md) | - |

⚠ **The scenario's row (2) reads "SURVIVES", not "never wounded"**: the blast is never zero (exp(-R/100) > 0), so the man under 1.6 m of timber is left with 4 of 25 health; "never below 100" assumed a 100-point man. Row (1) "under overhead cover" has no scenario cue (`OverheadCoverTest` is a rail: `TerrainEqsTests.CE13020_*`); the scenario judges his place on the shelter floor instead. ⚠ The 1 m posts make the shelter's front metre a slope (G-37's limit) - the usable floor is the back ~1.5 m.

## 4c-3. The netted road — a mesh tunnel an FPV bursts on *(CE-13021, MF-1c; backend, `2026-12-18`)*

🔒 Handoff C-2 ([HANDOFF](blueprints/batches/HANDOFF_Coordinator_To_Backend_Modern_Front_Cover_And_Jamming.md)): a LINE feature `netting` over a road
stretch (posts + mesh). An FPV whose dive crosses the mesh bursts AT the mesh, and the vehicle under it is spared or lightly hit. A recon drone sees less
through it. Research ([RESEARCH_Modern_Battlefield](RESEARCH_Modern_Battlefield.md) §"Fortifications"): repeated strikes tear holes, and a torn stretch
stops catching. Feature scenario `front-netted-road`, rows ①–③ of the handoff.

**INVENTORY** *(`2026-12-18`; `scripts/cbm.sh search_graph` name_pattern `.*(Netting|Foliage|Concealment|SeeThrough|Transmission|Density).*` → 55, none a
net; `.*(Net|Mesh|Netting|Screen|Camo).*` Class under Terrain/Combat/Drone → 0; grep `netting` over `FDP Hrot` → 0 in code)*

| what exists | where | what the net does with it |
|---|---|---|
| a material's `SightTransmittance`, multiplied along a sight line | `TerrainMaterial` (`TerrainMaterials.cs:14`), `TerrainWorld.QuerySight` | ⭐ the net's "sight reduced": a material, no new sight code |
| a see-through solid line part (chain-link: sight 0.85, 5 mm/m) | `materials.json` `fence-chainlink`; `FeatureExpander.Line` (`FeatureKinds.cs:175`) | ⭐ the curtains and the canopy are prisms of one new material |
| the drone meets terrain where `SightBlocked` first turns true (bisection) | `DroneImpactSystem` terrain arm (`:110-118`), `FirstBlocked` (`:201`) | ⛔ a 0.6-transmittance net never blocks sight (`SightThreshold` 0.5, `TerrainWorld.cs:1085`) ⇒ the drone flies through: the ONE new question |
| a prism with sight > 0 that does not block movement is a VOLUME EFFECT (a cloud): not drawn | `TerrainWorldMesh.IsVolumeEffect` (`:489`), used by the draw (`:155`) and `TerrainPlan2D` (`:229`) | ⚠ a net must be drawn ⇒ a catcher is never a volume effect |
| the raised-solid rules (a band, not a column) | CE-13020: `TryStandAt` band, `SurfaceZCore` ground under a raised prism | ⭐ a vehicle and a man under a 4.5 m canopy stand on the road |
| a blast through a non-barrier = the diffraction shadow, floor 0.3 | `AreaEffect` (`IsClosedBarrier` false for a net) | ⭐ the burst at the mesh reaches the vehicle unshielded: what spares it is the STAND-OFF |
| live per-piece terrain damage, keyed, recorded, every node | `DoorStates.Trees` (`FelledTrees`), `.Solids` (`CollapsedSolids`) | ⭐ the torn bay's home, if the tear is built (NR-5) |

```mermaid
classDiagram
  direction LR
  class TerrainMaterial { <<EXISTING, grows>> + CatchesFlyers (materials.json "catchesFlyers") }
  class FeatureExpander { <<EXISTING, grows>> Netting(points, width, height): per bay a canopy prism + two curtains }
  class TerrainWorldMesh { <<EXISTING, grows>> IsVolumeEffect: never a catcher }
  class IWorldQuery { <<EXISTING, grows>> FlyerCaught(p0, p1, out t) — default false }
  class TerrainWorldQuery { <<EXISTING, grows>> FlyerCaught: the first fire crossing of a catcher, not torn }
  class DroneImpactSystem { <<EXISTING, grows>> terrain arm: min(blocked, ground, caught) }
  class AreaEffect { <<EXISTING>> the burst at the mesh: blast + fragments as anywhere }
  class TornNets { <<NEW, NR-5 — only if cheap>> the bays a burst tore, on DoorStates }
  FeatureExpander ..> TerrainMaterial : anti-drone-net
  TerrainWorldQuery ..|> IWorldQuery
  TerrainWorldQuery ..> TerrainMaterial : CatchesFlyers
  TerrainWorldQuery ..> TornNets : skip torn
  DroneImpactSystem ..> IWorldQuery : FlyerCaught
  DroneImpactSystem ..> AreaEffect : DetonationNotification at the mesh
```
*What the picture shows that prose hid:* the net is DATA (a material + a feature that lays prisms) plus ONE question on the world query; no new
sight code, no new blast law, no brain read (R-4405 — the drone's muscle asks, as it already asks `SightBlocked`).

```mermaid
sequenceDiagram
  participant D as DroneImpactSystem (muscle, per flyer)
  participant W as TerrainWorldQuery
  participant A as AreaEffectSystem
  D->>W: SightBlocked(p0, p1)? (walls, roofs) — no
  D->>W: FlyerCaught(p0, p1, out t)? — the canopy at t = 0.4
  D->>D: terrainT = min(ground, blocked, caught) — the mesh comes first
  D->>A: DetonationNotification at p0 + (p1 − p0)·t, Target none
  A->>A: blast + fragments from the mesh height — the pickup 3 m below takes the stand-off share
  Note over W: NR-5 — the strike tears that bay, so the next drone through it is not caught
```

| id | decision (lean) | why | rejected — one line each |
|---|---|---|---|
| **NR-1** | ONE new material `anti-drone-net`: sight 0.6, 1 mm/m, 0 dB, `blocksMovement` false, **`catchesFlyers` true**; a catcher is never a volume effect (drawn) | the net's whole behaviour is per-material, like every other surface; sight 0.6 is "reduced" (above the 0.5 block threshold, so a man under it is seen — later and less, the DW-8 leaves input) | a new prism kind (a second classifier beside the material) · a sight-blocking net (a recon drone would see nothing under 2 000 km of real netting) |
| **NR-2** | the feature: a line `netting` (Fence family, template = width) laid as **bays of 10 m**: a canopy prism (0.1 m thick, at `NetHeight` 4.5 m over the lowest ground of the bay, `baseZ` explicit as the dugout roof) + a curtain each side from the ground to the canopy | a bay is the unit that tears (NR-5) and the unit the research counts; explicit `baseZ` is the CE-13020 lesson (the parser default buried the roof) | one prism for the whole line (cannot tear locally) · a roof without curtains (a diving drone enters from the side) |
| **NR-3** | `IWorldQuery.FlyerCaught(p0, p1, out t)` (default false), answered by the FIRE crossings (they carry the material and `T`) of a catcher not torn; `DroneImpactSystem` takes it into the terrain arm's minimum | one question, asked only by the flyer arm; the fire trace already walks prisms with their material | catching inside `SightBlocked` (would make the net opaque to every eye) · a per-net entity collider (the net is terrain, every node has it) |
| **NR-4** | the burst at the mesh uses the existing blast and fragment laws, unchanged; ② is met by STAND-OFF (net height). If ② fails, the canopy goes higher, the law stays | a net is not armour; real nets work by making the warhead go off away from the target | a net blast factor (invents protection the mesh does not give) |
| **NR-5** | **the tear**: a burst at a bay tears it — the bay's key into a `TornNets` table on `DoorStates`, beside `Trees` / `Solids`, recorded on the world-damage entity the same way; a torn bay neither catches nor reduces sight; drawn torn. ⚠ **build only if the `FelledTrees` path takes it with no new replication**; else design-only and a tracker row | the research says nets tear; a bay key costs one set lookup per catch query | every strike leaves the net whole (a drone swarm could never break through) · a strike counter per bay (no source for N) |

**Scenario `front-netted-road`** (city-battle; scenario first, red before the build — R-4402): a pickup driving under 100 m of netting and an FPV diving
on it; a second pickup on open road and a second FPV. ① the FPV over the net bursts within 3 m of the net's height (`blast` where) · ② the pickup under
the net keeps ≥ 70 % health · ③ control: the open-road pickup is hit. ⭐ The sight reduction is railed (QuerySight through a bay = 0.6), and its effect
on WHEN a man is recognised is B-4's (DW-8 "leaves = the trace's transmittance", [DESIGN_Drone_War_Behaviours §9.1](designs/modern-front/DESIGN_Drone_War_Behaviours.md)).


**AS BUILT `2026-12-18` (backend, CE-13021 - obligation 5).** Built as NR-1…NR-5 draw it; every number below was MEASURED.

| NR | as built |
|---|---|
| NR-1 | `anti-drone-net` in `materials.json` (sight 0.6, 1 mm/m, 0 dB, `blocksMovement` false, **`catchesFlyers` true**); `TerrainMaterial.CatchesFlyers` is a defaulted last parameter (false for every other material; a rail checks twelve); `TerrainWorldMesh.IsVolumeEffect` excludes catchers, so the net is drawn |
| NR-2 | `FeatureExpander.Netting` (`FeatureKinds.cs`): a `Fence` feature with template `netting` (7 m wide) or `netting:<w>`; **bays of 10 m**: a 0.1 m canopy prism at `NetHeight` 4.5 m over the LOWEST ground of the bay + a curtain each side from that ground to the canopy's top, `baseZ` explicit; labels `<key>/<bay>/canopy`, `/curtain-l`, `/curtain-r`. `Pad` overrides the height. ⚠ The Fence pick gets a sibling **Netting** tile (cross-lane, one line each in ui's `TerrainPicks.cs` and `TerrainBirth.cs`) |
| NR-3 | `IWorldQuery.FlyerCaught(p0, p1, out t)` (default interface method, false); `TerrainWorldQuery` answers from the FIRE crossings (`QueryFire` on the thread's reused list - no allocation; `TerrainWorld.HasFlyerCatchers` makes a world with no net free); `DroneImpactSystem`'s terrain arm takes `min(blocked, ground, caught)`; the burst lands at the mesh, `Target` null |
| NR-4 | **no change to the blast or fragment law, no net height change.** Measured on `front-netted-road`: the burst lands at z 6.5…7.0 (the canopy's top is 6.6), the pickup's roof is ~4.2 ⇒ **~2.4 m of stand-off**; the pickup under the net finishes at **260…280 of 300 health** (87-93 %, it took 20-40) against ≥ 70 % required; the open-road pickup is hit. The pickup drove the whole 100 m under the net and on to x > 650 (target 700): **the vehicle navmesh passes under the canopy** (measured, scenario) |
| NR-5 | ⭐ **BUILT, with no new replication or wire type.** Measured: `TreeFellEvent` → `TreeDamageSystem` → `TreeDamage` (dtTreeDamage) → `FelledTrees` on `DoorStates.Trees` keys a record by a prism's centre in centimetres and validates nothing about trees; `QuerySight`, `QueryFire` and the trace already skip `Felled(prism)`. So `FelledTrees.Felled` also accepts a catcher prism; `NetBays` (built once per world) groups a net's prisms by bay; `AreaEffectSystem.TearNets` - a burst with explosive within 6.5 m (horizontal) / 4 m (height) of a bay's canopy centre - publishes a `TreeFellEvent` per prism of the bay. A torn bay catches nothing and reduces no sight on every node; a second drone through it is not caught (rail). ⚠ `CollapsedSolids` was NOT used: its bake swaps a collapsed prism for a rubble mound |

⚠ Cross-lane (review, `2026-12-18`): a torn bay travels as `dtTreeDamage` keyed by the prism centre, so an external image generator that draws felled trunks from that topic receives net-bay keys with no trunk there. Our own views drop the bay through the bake (`StaticObstacles.cs:264`). If the unreal-ig gateway ever draws a fallen log by key alone, it must skip a key whose prism is a catcher.

⚠ Limits: a tear is permanent for the run (no repair); the tear radius is the bay's size, not the warhead's; the net's Details row (width) is the ui lane's - [NOTE](blueprints/batches/NOTE_Backend_To_Ui_Netting_Form.md).


## 4d. Ready for the terrain editor — what this design fixes NOW so later tools fit *(user `2026-11-14`)*

🔒 User, `2026-11-14`: *"we might need some tool to define where the forest area is … create walls along a defined line … plant trees and various
obstacles … These deserve a new design with a lot of thinking what would be the user-friendly way … it can have consequences to how we handle the
flattening … so we can make ready for these terrain editing features once they come"*.

📐 Measured: the FEATURES already exist — Terrain Authoring T-2 / U-7 (CE-4429, done): wood / scrub (area), tree (click), wall / fence / hedge (line),
water (area), bridge (line), clutter (click), area scatter; each a `TerrainFeature` (+ `EditablePolyline`), expanded by the ONE `OverlayExpansion`
in the compile and the live overlay. ⇒ the later design is about the USER-FRIENDLY way (CE-4594), not new machinery. What it must find ready:

| # | ⭐ fixed now (binds P-1…P-6 and the later editor) | why |
|---|---|---|
| **G-30** | **one family**: every authored ground change (Ground area, Ditch line, later berm = Line + Raise) is a `TerrainFeature` kind beside wood / wall / tree — the same pick catalogue, the same point / line / area tools, the same compile and live bake | the editor design then adds tools, never a second storage |
| **G-31** | **ONE `GroundPatch` with three shapes** (Area · Line · Disc) and **two classes**: TERRAIN (level, raise, lower, road corridor, berm — heights only) · OBSTACLE (crater, ditch — heights + a navmesh area per mover + cover points; a crater also the road-blockage step) | a new ground feature picks a shape and a class; nothing else is added |
| **G-32** | **the stack, in priority order**: road corridors (import, locked) → house pads (import) → ground shapes → ditches → scenario house pads → craters (runtime); a later patch never alters a locked cell | deterministic on every node; the road stays level |
| **G-33** | ⭐ **the compile EXPANDS every other feature against the PATCHED ground**: ground patches first, then walls / fences / hedges (their base along the patched line, `GroundAlong`), trees and clutter (the patched ground), houses (pad on the patched ground) | a wall drawn over a new hill must stand on the hill, not inside it — the one ordering rule the later editor relies on |
| **G-34** | woods and scatter areas follow the shaped ground automatically (their chunks rebuild from the current ground, §18e U-6) | — |

## 5. Slices

| slice | row | builds | lane |
|---|---|---|---|
| **P-1** | CE-4403 | G-1…G-4 + **the road corridors G-21…G-25** — `GroundPatch` / `GroundPatches`, the importer's order, `NetElevation` after; a demo terrain re-imported (`scale-rig-scale-1-1000`'s hills) | backend |
| **P-2** | CE-4590 | G-10 — `RoadBlockage` (the bridge folded in), static blockers into the H12 feed, our road graph cut + re-plan | backend (traffic) |
| **P-3** | CE-4403 (S-5) | G-5, G-6, G-20 (*Save terrain as* writes the patched store + re-elevates the net) — the overlay's pads, `TerrainWorldMerge` patching, `WithTiles` | backend |
| **P-6** | CE-4593 | G-26…G-29 + G-36…G-38 (the Foxhole preset) — the Ditch feature, its cover points (`TerrainCoverProvider` ground-cover source, craters too), its navmesh area; the line tool + Details (mockup first) | backend + ui |
| **P-5** | CE-4592 | G-14…G-19 — the Ground feature, its live bake, the overlay's elevated net copy; the UI pick + Details + grade warning (mockup first) | backend + ui |
| **P-4** | CE-4591 | G-6…G-9, G-11, G-35 (crater cover after `coverAfterSeconds`) — `GroundDamage`, `CraterRule` + `craters.json`, the bake + nav areas + filter prices, re-grounding, the wire, save; a barrage demo | backend (+ ui: the 3-D ground chunks of a dirty rectangle rebuild, `TerrainChunks3D`) |

## 6. Acceptance

1. **P-1**: on the hilly scale terrain no house's uphill wall is below the ground at its door; every door's sill is within 0.3 m of the ground
   outside it (CE-4402's case passes); a pad over the 3 m cap keeps TH-C; the road net's z equals the store's under every road point.
2. **P-2**: `RoadblockBlastScenarioTests` / `WreckBlocksStreetScenarioTests` gain: a SUMO car stops or swerves at a partial blocker, re-routes
   round a full one; a road-graph vehicle re-plans round it; clearing it (CE-6003) re-opens both.
3. **P-3**: a scenario house on a slope stands on its pad on every node (the overlay hash equal), and in the editor while authoring: placing it
   brings the building AND its levelled ground in ONE live bake (Terrain Authoring §18e B; ≈ 5 s warm on scale-1, faster on a small terrain);
   moving it restores the old slope (the world is always base + the current patches); the 3-D view rebuilds only the touched chunks off the
   frame (`TerrainChunks3D.Adopt`, U-6 — its 8 m margin covers the 4 m skirt; the pad part's dirty rectangle = footprint + skirt); the 2-D map
   draws no heights, nothing to rebuild. ⚠ Not yet measured: what a single placed house shows during the wait (a block shows its outline,
   U-3) — P-3 measures it and, if the house is invisible meanwhile, keeps its ghost drawn until the bake commits. 🔒 User, `2026-11-14`:
   *"when I am placing the house, I will see it buried into the hill. But after a while … will I see the terrain flattened?"*
0. **P-0** *(added `2026-11-14`)*: the height store's tiles are separate arrays — patching one tile copies that tile only, and a steady read
   allocates 0 B (a rail, R-2084); the bake publishes its dirty rectangles on EVERY host (editor, cluster node, display node — a rail each), and
   only the navmesh tiles and 3-D chunks inside them rebuild; under a barrage (a breach or crater every 0.5 s for 30 s) the bake still commits
   within the latency cap (a rail).
4. **P-4** *(⚠ corrected `2026-11-14` to R-4232 / R-4233 — it said "a tracked one through a small one")*: a bomb on open ground makes a crater
   whose ground height, sight, fire and cover answers come from the `CraterIndex` in the SAME tick on every terrain-holding node (a standalone
   brain included); EVERY vehicle routes round it, infantry crosses; the navmesh and the 3-D mesh follow within one bake; seek before / after the
   blast shows / removes it; a scenario saved after the blast reloads it; the rim is cover only after `coverAfterSeconds`; `HROT_PARALLEL_SIM=1` +
   `HROT_READ_CHECK=1` + `stepped-hash.py --threads 1,4,8` equal; the swap's time measured under a barrage.
5. **P-5** *(added `2026-11-14`)*: a Ground area raising a hill 5 m across a road: the road's corridor re-levels (G-24), our road-graph vehicles
   drive it with no blocker, and after save + reload SUMO's net z equals the store's under every road point (V-25); the grade read-out warns over
   15 %; a house inside the area keeps its pad (an island, V-28); two overlapping shapes — the newest wins; the editor shows it in ONE live bake;
   the frame matches [the mockup](UX/ground-shaping-and-ditches.svg) (R-4146).
6. **P-6** *(added `2026-11-14`)*: an anti-tank ditch closes every vehicle route across it and infantry crosses; a man prone in a 1 m ditch is
   hidden by the ground from a shooter on the level at 100 m (TH-D); the cover query finds the ditch's floor points, a pair facing each bank
   (V-30); a ditch drawn across a road stops at the corridor (G-29); a Foxhole gives its all-round points and a defending squad takes its posts
   in foxholes with no new behaviour (V-29); on a 2 m grid the tool warns that a foxhole will not form (G-37); the frames match the mockup.

## 7. Design docs checked

Terrain Height TH-C — applies, overturned for pads (G-2) · Terrain Authoring TA-4 / L-5 / S-5 / §18 — applies, P-1 / P-3 · Terrain Import UTM §8
(breaches) / §11 (importer) — applies, P-4's path and P-1's place · Navigation v2 R-218 / §14 P3 — applies, copy-on-write + re-plan · Peek and
Fire §9 P-7a — applies, the bake · Terrain World §11 (woods area) — applies, G-9's precedent · AQ93 §15 (SUMO bodies) — applies, G-10's feed ·
Visual Effects CH-1 — applies, the decal stays · Structure Damage S4 (a cratered runway is unusable) — does not apply yet: no runway consumer in v1.

## 9. ⛔ The critical review — `2026-11-14` *(three independent reviewers + the coordinator; the surprising claims re-verified by the coordinator)*

🔒 User, `2026-11-14`: *"take a fresh view on the whole design from different perspectives and try to find gaps and flaws"*. Perspectives: distributed
correctness (determinism, replication, replay, threads) · the terrain pipeline and every height consumer · the author, the AI, the viewer, performance.
✔ = re-verified by the coordinator in code; ✓ = verified by a reviewer; ? = reasoned, not verified.

### 9.1 The runtime crater path (P-4) — the deepest problems

| # | finding | evidence | consequence | lean |
|---|---|---|---|---|
| V-1 ✔ | **a barrage STARVES the bake**: every signature change resets the 0.5 s quiet timer | `StaticObstacleBake.cs:166-167` | impacts < 0.5 s apart postpone every crater until the shelling stops; gaps of 0.5–5 s run back-to-back 4–5 s bakes on every query node | a maximum latency (bake after ≤ N s however busy) |
| V-2 ✓ | **the crater's effect lands at a WALL-CLOCK tick**: R-244 allows the debounce only because it "decides nothing the simulation computes"; a crater changes sight (TH-D), the navmesh, cover and re-grounding | `StaticObstacleBake.cs` `Execute` / `Finish`; R-243, R-244 | the 1 / 4 / 8-thread stepped hash cannot be equal (P-4's own acceptance) | ⭐ **D-1 below**: the simulation's TRUTH is analytic over the record; the bake is only a cache |
| V-3 ✔ | **only the editor publishes dirty rectangles** | `StaticObstacleBake.cs:250-254`, set in `EditorNodeBootstrapper.cs:386` | on the player and every non-editor host each crater rebuilds the WHOLE 3-D terrain (a pop) | publish on every host |
| V-4 ✓ | craters are not in `DirtyRegions` (prisms, building damage, overlay parts only) | `TerrainResidency.cs` `DirtyRegions` | the incremental navmesh reuses the crater's tiles unchanged | add `GroundDamage` to it |
| V-5 ✔ | **copy-on-write tiles are not possible as stored**: ONE contiguous `float[]` + a slot map | `TerrainHeightTiles.cs:20-21` | "copy ~1 MB" is really ~121 MB per bake per node; also the grid's block maxima (the sight skip) and MinZ / MaxZ (the woods' nav volumes, part of every woods tile's cache key) must be recomputed | per-tile arrays (or base + an overflow array) on the hot indexer, a 0 B rail; recompute the touched blocks only |
| V-6 ✓ | **display nodes, the Replay Browser and a player never get crater heights** (the B-12 gate: only a node with a navmesh factory bakes damage) | `TerrainResidency.cs:562` | replicated soldiers (Muscle z) draw sunk below flat ground; "draws the crater from the record" has no mechanism | split the gate: heights on every terrain-holding node, nav and cover on the Muscle / editor |
| V-7 ✓ | `GroundDamage` has no KEY, OWNER, MERGE, ORDER, SAVE SECTION or past-16 rule | `BuildingDamage` precedent: one entity per (building, node), content-sorted union | two Muscles' overlapping craters combine order-dependently; a barrage needs hundreds | one entity per (deciding node, grid cell), content-sorted, a commutative combine (`min` of the profiles), a save section + scenario merge rule |
| V-8 ✓ | re-grounding (G-11) writes entities the node may not own (loaded obstacles are owned by the loader, R-4196), moving an obstacle re-triggers its own bake, and fights replay | `SignatureOfWorld` hashes position | one crater ⇒ two bakes; replay writes | re-ground only OWNED non-obstacle entities, in a sim system, never in replay; bake obstacle prisms on the patched ground instead |
| V-9 ✓ | a crater loaded from a save is not lifecycle-gated (R-243) | UTM §8.6 ⚠(b) | a saved scenario starts ~4 s crater-less, by machine speed | Constructing until the terrain module acks |
| V-10 ? | the crater profile's float maths could differ by an ulp across OS / processes | — | nodes disagree on heights | + − × ÷ √ only; a cross-platform golden rail |
| V-11 ✓ | the crater DECAL is fixed 4.5 m and lives 300 s (the 81 mm mortar too) | `EffectTkbCatalog.cs:130, :169` | a bare dip after 5 min; the decal at the old height floats / z-fights | size it from the record, keep it while the crater exists, on the patched ground |
| V-12 ? | a vehicle at rest re-grounded INTO a closed crater area is stranded (its start polygon filtered out) | `DoorAwareQueryFilter` | a stuck vehicle, failing path requests | an immobilised-or-recover rule |
| V-13 ✓ | the cover query has no clock (`ICoverProvider.GetCoverPointsInRadius`), `CoverPoint` is 28 B with 2 spare | EQS | G-35's delay cannot be applied | an interface change, named in P-4 |
| V-14 ✓ | an AUTHORED crater (G-14 mode) contradicts G-15 / G-31 | §4a vs §4d | a pre-shelled field is decoration | an authored crater = a saved `GroundDamage` record (obstacle class) |

### 9.2 Roads and SUMO (P-1, P-2)

| # | finding | evidence | consequence | lean |
|---|---|---|---|---|
| V-15 ✔ | **no bridge / tunnel data**: netconvert runs without `--osm.all-attributes` / layer; `NetRoadNetwork.Read` filters only internal edges; the only "bridge" in the city-battle net is OUR placed bridge (`bridge-<guid>`) | `NetconvertRoadBuilder.cs:33-42`; `city-battle-ground.net.xml` | G-22 cannot skip a real bridge: a corridor fills the valley under it, carves a tunnel's line, two corridors fight at an overpass | keep `bridge` / `tunnel` / `layer` (netconvert option or the input set) + a precedence rule for crossing corridors |
| V-16 ✓ | **corridor banks become WALLS**: a smoothstep's steepest slope is 1.5 × depth ÷ width; 6 m over 3 m ≈ 72° (infantry 60°, vehicles 20°) | `RecastNavmeshBaker.cs:68-87` | roads split the navmesh; uphill doors unreachable (CE-4402 again) | the skirt WIDTH from the depth (≤ ~45°) |
| V-17 ✓ | **corridor vs house at import is undefined**: a house's `baseZ` is set on the UNLEVELLED ground (`BuildingRules.Finish`); a corridor's fill buries a roadside house, its cut leaves it floating; houses may sit on a corridor (placement avoids only a block's own lanes) | `BuildingRules.cs:525-528`, `FeatureExpander.cs:144-146` | buried / floating houses beside roads | ⭐ **D-3 below** |
| V-18 ✔ | **the road graph has no SUMO edge id, one direction, one lane** | `NetRoadNetwork.cs:28-60` | "every lane of a segment covered" and "close the SUMO edge" cannot be evaluated for imported roads | the importer writes edge ids + both directions' lanes into `roads.json` |
| V-19 ✓ | **closure is one-way**: `BridgeClosureSystem` is monotonic, resets on every `TerrainWorld` swap ✔ (`:65`), returns early in replay, removes segments with nothing to add back | `BridgeClosureSystem.cs:15, 60, 65, 90-100` | a barrage flaps SUMO closures and storms re-plans; a cleared roadblock never re-opens our road graph; after a seek closures are stale | rebuild the published road network from the base whenever the blocker SET changes; key by blocker content, not world identity |
| V-20 ✓ | **road-graph routes ignore a partly covered road** (`TileSequenceAtPlan = 0`), and `RoadHeights.Nominal` takes the HIGHER of the node line and the ground — it keeps the road over a crater like a valley under a bridge | `PathfindingSolverSystem.cs:241-246`, `RoadHeights.cs:27-34` | a truck drives into a crater; §4a's "the road graph follows by itself" is false for LOWERED ground | a closing crater on a road cuts the segment for that mover class; `RoadHeights` takes the patched surface where a ground patch lies |
| V-21 ✓ | `NetElevation` keeps existing z (junctions too) and assumes the grid's origin; the importer places the net by an anchor | `NetElevation.cs:50, 94-103`; `TerrainImporter.cs:76` | re-elevation silently does nothing, or offsets | a force option + the anchor |
| V-22 ? | a 30 m-smoothed profile meets a flat junction with a step | — | a lip at every junction | pin the profiles' ends to the junction's z |
| V-23 ✓ | the overlay's single net slot already holds the bridge net | `OverlayCompiler.cs:122-150` | G-16's elevated copy must build on it | build on the bridge net |
| V-24 ✓ | SUMO re-routes round ANY obstacle on a car's route ahead | `Engine.cs:4948-4975` | a "partial" blocker diverts routed traffic anyway | accept (only un-routed / local cars swerve); a crater body needs a synthetic id that never collides |
| V-25 ✓ | live editing: the SUMO net cache is loaded once with the terrain | `SumoNetTerrainLoader.cs:17-57` | while editing, cars and the road ribbon stay at the old z until save + reload | accept and SAY it, or reload the net cache on a live bake that touched a road |

### 9.3 Migration, authoring, AI

| # | finding | evidence | consequence | lean |
|---|---|---|---|---|
| V-26 ✓ | **re-importing a terrain changes its content hash**: an overlay refuses a base whose hash differs | `TerrainResidency.cs:240-245` (C-5) | every scenario saved on that terrain stops loading until re-saved; recordings need the old terrain kept; corridors also move road / ground z | ⭐ **D-4 below** |
| V-27 ✓ | `TerrainFeature` has 4 value fields; adding fields broke old recordings once (`Seed`) | `TerrainBlock.cs:35-58` | Ground / Ditch / Foxhole cannot carry width, depth, skirt, mode, heading | a sibling unmanaged `GroundFeature` component |
| V-28 ✓ | **overlap order is invisible to the author** ("canonical key order"); Level / Lower over a road undefined; raising a hill under a town leaves each house in a pit and each road as a trench | G-3, G-18, G-24 | unpredictable results, no warning | draw order (newest wins) + the live preview shows house / road islands + Level / Lower re-level the corridors like Raise |
| V-29 ✓ | **soldiers would not use foxholes as G-36 claims**: `SquadDefend` asks for cover posts only with an engagement area; `CoverTowardTest` drops a one-direction foxhole for a threat from elsewhere; posts are planned ONCE (a crater's later cover is never picked up) | `SquadDefendBehavior.cs:505-554` | foxholes and craters ignored by most defences | all-round foxhole points; a cover stage for the all-round defence; re-plan when the cover set changes |
| V-30 ✓ | a ditch's cover points by "the wall rule" stand 0.75 m OUTSIDE the outline, facing the hole | `TerrainCoverProvider.cs:77-115` | the man is on the lip, uncovered | points on the floor, a pair facing each bank, stance from floor-to-lip |
| V-31 ✓ | **tracked and wheeled share ONE vehicle navmesh** baked at 20° / 0.3 m / 1.8 m; area ids are fixed classes | `RecastNavmeshBaker.cs:77-87`, `NavDoorways.cs:145-211` | G-9's "tracked through a small crater" is unachievable (a > 20° crater wall is already a hole for both); "priced by width × depth" is a few quantised ids at most | ⭐ **D-2 below** |
| V-32 ✓ | the bake rebuilds the WHOLE cover provider and Bepu index each time | `TerrainResidency.cs:596-600` | a barrage costs every query node seconds of a core per bake | dirty-rectangle cover / index (and D-1 removes most bakes) |

### 9.4 The decisions the review raises — ✅ RULED `2026-11-14` (R-4232…R-4235)

| # | decision | ⭐ lean | why | rejected |
|---|---|---|---|---|
| **D-1** ✅ R-4232 | **where the simulation's truth about a crater lives** | ⭐ **ANALYTIC over the record** — 🔒 user: *"D1, yes … the grid would need to be created also for a standalone brain"*. ⭐ The index (measured `2026-11-14`): NOT the collider hash (`SpatialHashSystem` / `SpatialGridData` — colliders only, rebuilt every frame, read by rounds, near misses, avoidance: a crater there would be HIT and AVOIDED as a body) but a **`CraterIndex`** world singleton — cell → craters, rebuilt only when the `GroundDamage` set changes, keyed by the same cell as the record entities (V-7); built by ONE system in the shared infrastructure every terrain-holding node composes ⇒ the editor and the multiplayer server (one world for brain and muscle) share it by construction, a standalone brain builds its own from the replicated records: `GroundHeightAt`, the sight / fire ground trace and the cover answer add the craters of the replicated `GroundDamage` records (a cell grid of discs, a pure deterministic function) — immediate, the same at any thread count, on every node incl. the Brain and display nodes (heights for drawing); the BAKE becomes a cache for the navmesh and the 3-D mesh only | removes V-2 (wall-clock truth), most of V-1 / V-32 (no bake needed for sim truth), V-6 (every node computes it), V-9; the proven pattern (dynamic decals / deformation as data over a static base) | the bake as truth (non-deterministic timing; a barrage starves it) |
| **D-2** ✅ R-4233 | **tracked vs wheeled over craters** | ⭐ **all vehicles avoid crater and ditch areas** (🔒 user: *"no vehicle goes through the craters … it's generally avoided if it's possible"*) (one Vehicle layer as baked); infantry crosses; a TRACKED layer is a later item if the user wants it (it doubles the vehicle bake) | the measured layer cannot express it; quantised areas are enough for "vehicles no, infantry yes" | a tracked layer now (cost before need) |
| **D-3** ✅ R-4234 | **a road corridor next to / under a house at import** | ⭐ **TOLERANT — corridors YIELD to buildings** (🔒 user: *"houses are located very close to the roads, which shouldn't create data import errors, because this is a real world situation … the import needs to be tolerant"*): the road is level across its OWN width; between its edge and a façade the ground is a straight RAMP from the road edge's z to the house's `baseZ` (a pavement, never a wall or a step); the house keeps its `baseZ` (R-4228); a footprint OVERLAPPING the road's width (old towns, OSM drift) leaves the road its natural cross-slope there and is COUNTED in the import report as information — ⛔ never an error | houses never buried / floating; roads still level across their own width | re-basing houses after the corridors (interiors move) |
| **D-4** ✅ R-4235 | **migration of re-imported terrains** | ⭐ **a re-import is a NEW terrain version**: the old one is kept by hash (recordings replay on it, as kept grounds already are); a batch step re-compiles every scenario on that terrain (open + save = re-compile the overlay) and reports the ones it could not | C-5's hash check stays a guard, never a surprise | silently re-basing old overlays |

⚠ Coverage: the reviewers' absence claims rest on grep (the graph CLI has no coverage check); the coordinator re-verified V-1, V-3, V-5, V-15, V-18, V-19's reset.

### 9.5 The slices, re-cut with every fix *(binding — a slice is done only when its V-rows are)*

| slice | rows | the fixes it carries |
|---|---|---|
| **P-0** (new, first) | — | **the height store's tiles as separate arrays** (or base + an overflow array) with a 0 B steady-read rail; `TerrainHeightGrid` recomputes only the touched blocks' maxima and MinZ / MaxZ (V-5) · the bake's dirty rectangles published on EVERY host (V-3) |
| **P-1** pads + road corridors at import | CE-4403 | G-1…G-4, G-21…G-25 + V-15 (bridge / tunnel / layer kept from OSM; a precedence rule for crossing corridors) · V-16 (the skirt width from the depth, ≤ ~45°) · **D-3** (tolerant: the ramp to the façade, overlaps reported as information) · V-18 (the importer writes SUMO edge ids + both directions into `roads.json`) · V-21 (`NetElevation` force + the anchor) · V-22 (profile ends pinned to junctions) · **D-4** (a re-import is a new version; the batch re-compile) |
| **P-2** road blockage | CE-4590 | G-10 + V-19 (the published road network REBUILT from the base whenever the blocker set changes — re-opens, survives a seek, keyed by content not world identity; the bridge folded in) · V-20 (a closing blocker cuts the segment for its mover class) · V-24 (synthetic ids for record-borne bodies) |
| **P-3** scenario pads + *Save terrain as* | CE-4403 (S-5) | G-5, G-6, G-20 + V-23 (the elevated net built on the bridge net) · V-25 (said: the SUMO net follows a live shape only after save + reload) |
| **P-4** craters | CE-4591 | G-7…G-9, G-11, G-35 + **D-1** (`CraterIndex`; ground height, sight, fire and cover answer analytically from it on every node; the bake only for the navmesh and the mesh) · **D-2** (every vehicle avoids crater areas) · V-1 (a maximum bake latency) · V-4 (`GroundDamage` in `DirtyRegions`) · V-6 (every terrain-holding node draws craters from the index) · V-7 (one entity per deciding node × cell, content-sorted, `min` combine, a save section, a scenario-merge rule) · V-8 (re-ground only owned non-obstacle entities, never in replay) · V-9 (Constructing until acked) · V-10 (+ − × ÷ √ only; a cross-platform golden) · V-11 (the decal sized and kept by the record) · V-12 (a vehicle caught in a new crater: immobilised) · V-13 (the cover query takes the clock) · V-14 (an authored crater = a saved `GroundDamage`) · V-20 (`RoadHeights` takes the patched surface) · V-32 (cover / index by dirty rectangle) |
| **P-5** ground shapes | CE-4592 | G-14…G-19 + V-27 (a sibling unmanaged `GroundFeature` component) · V-28 (draw order — newest wins; the live preview shows house / road islands; Level / Lower re-level corridors like Raise) |
| **P-6** ditches + foxholes | CE-4593 | G-26…G-29, G-36…G-38 + V-29 (all-round foxhole points; a cover stage in the all-round defence; re-plan when the cover set changes) · V-30 (cover points on the ditch FLOOR, a pair facing each bank) |


### 9.6 As built — P-0 *(`terrain` lane, `2026-11-14`, CE-4596)*

```mermaid
classDiagram
  direction LR
  class TerrainHeightTiles {
    <<existing, CHANGED>>
    float[][] tiles - one array per 256 x 256 tile
    this[c, r] 0 B
    + Patched(c0, r0, c1, r1, patch) copies touched tiles, shares the rest
    + SharesTile(other, tx, ty)
  }
  class TerrainHeightGrid {
    <<existing, EXTENDED>>
    tile min / max per tile - MinZ, MaxZ fold over them
    block maxima - the sight skip
    + Patched(c0, r0, c1, r1, patch) recomputes touched tiles and blocks only
    + BlockMaximum(bx, by) · BlockCount
  }
  class StaticObstacleBakeSystem {
    <<existing, EXTENDED>>
    + MaxLatencySeconds = 2 - a change never waits longer
    + publishes LiveTerrainBakeInfo on EVERY host
  }
  class LiveTerrainBakeInfo {
    <<existing>>
    Bakes · Dirty rectangles · Blocks (editor only)
  }
  class LiveTerrainChanges {
    <<existing, ui>>
    the 3-D map's ChangedAreas - one map pack for every host
  }
  TerrainHeightGrid *-- TerrainHeightTiles
  StaticObstacleBakeSystem --> LiveTerrainBakeInfo : after each commit
  LiveTerrainChanges ..> LiveTerrainBakeInfo : reads
```
*What it shows that prose hid: the dirty rectangles were already computed on every host (`TerrainResidency.DirtyRegions`), and the 3-D map that
reads them is the ONE map pack every host builds (`MapInteractionPack`) — only the publication was editor-gated. So V-3 is one gate removed, not a
new path. The height store's patch is the primitive P-1, P-3, P-4 and P-5 call; nothing patches heights at runtime yet.*

| claim | code — as built | design |
|---|---|---|
| a patch copies only the touched tiles | `TerrainHeightTiles.Patched` clones the tile index and the touched tiles; `SharesTile` proves the rest are the same arrays | V-5 |
| the sight skip and MinZ / MaxZ follow a patch | `TerrainHeightGrid.Patched` — per-tile min / max recomputed for touched tiles, folded; block maxima for touched blocks (a boundary post belongs to the block before it too) | V-5 |
| a steady read allocates nothing | `this[c, r]` = `_tiles[t][i]`; rail `HeightStoreTests.CE4596_ReadingAPatchedGrid_AllocatesNothing` | R-2084 |
| dirty rectangles on every host | `StaticObstacleBakeSystem.Finish` publishes `LiveTerrainBakeInfo` with no `LiveOverlay` gate; the map pack wires `LiveTerrainChanges` on every host | V-3 |
| a barrage cannot starve the bake | `MaxLatencySeconds` (2 s) from the frame a change is first seen | V-1 |
| a crater's own dirty rectangle and heights | ⛔ not here — P-4 (`GroundDamage` in `DirtyRegions`, V-4) and P-1 / P-3 (pads) call `Patched` | §9.5 |

⭐ **Lane decision (for the user's review):** [R-5003](blueprints/RULINGS.md) the latency cap is 2 s (four quiet periods; a scale-1 bake is ~4–5 s,
so under a barrage a node bakes about back-to-back — the design's "bake after ≤ N s however busy" with N chosen here).

Rails: `HeightStoreTests.CE4596_*` (a patch shares every untouched tile; a patched grid has a fresh grid's blocks and range, the lowered peak
included; 0 B reads), `StaticObstacleBakeTests.CE4596_*` (a barrage still bakes within the cap; a host with no live overlay publishes the dirty
rectangles). ⚠ The rails stand for the cluster and display hosts by construction (one system, no host gate left); there is no per-host rail.

### 9.7 As built — P-1, part 1: house pads at import *(`terrain` lane, `2026-11-14`, CE-4403)*

```mermaid
sequenceDiagram
  participant I as TerrainImporter
  participant H as HeightStage
  participant B as BuildingTemplateGenerator
  participant P as Pads (importer)
  participant G as GroundPatches (toolkit, the ONE rule)
  I->>H: Resample - the 1 m posts, NOT written yet
  I->>B: Generate - the buildings, each ring and its base
  I->>P: Apply(posts, buildings)
  P->>G: PadOf(ring, base, ground) per house
  P->>G: ApplyTo(posts, pads) - in place, each pad against the NATURAL ground, min over pads
  I->>H: Write - the store, pads in it
```
*What it shows that prose hid: the store is written AFTER the buildings now — the only reordering — and the importer holds no levelling code of its
own: it calls the toolkit rule P-3 and P-4 will call through the copy-on-write grid (`GroundPatches.Apply` → `TerrainHeightGrid.Patched`).*

| claim | code — as built | design |
|---|---|---|
| one rule for every moment | `GroundPatches.Target` (per post), `ApplyTo` (in place, import), `Apply` (copy-on-write, runtime) | G-1 |
| a pad = the house's own base; cut, never fill; cut ≤ 3 m | `PadOf`, `Target` | G-2, G-3, R-4228 |
| the bank a cut adds is ≤ 45° | skirt = max(4 m, 1.5 × the cut) | V-16 |
| patches combine order-free | each measured against the NATURAL ground, minimum over them (📌 a rail caught the sequential form differing by 0.11 m with the order) | G-3 "canonical order" |
| the importer writes the store after the buildings | `HeightStage.Resample` / `Write`, `Pads.Apply`; report `pads: N house pads, posts cut, skirts widened` | G-4 |
| road corridors, net re-elevation, bridges / tunnels, D-3, D-4 | ⛔ not yet — part 2 | G-21…G-25, V-15, V-18, V-21, V-22 |

⭐ **Lane decision (for the user's review):** [R-5009](blueprints/RULINGS.md) overlapping skirts combine by the MINIMUM over the pads, each against the natural
ground (G-3 said "blend by weight into one terrace") — order-free and the same on every node; a deeper neighbour's cut wins where they overlap.
⚠ **CE-4402 (the low door on scale-1)** needs the scale terrains RE-IMPORTED (D-4: a new terrain version); not done here — the committed terrains are
unchanged until then.

Rails: `ImporterTests.CE4403_*` (a house on a 0.2 slope stands on its pad, ground ≤ 0.3 m at its uphill door, the slope past the skirt, untouched far
away, the house keeps its base; a 0.5 slope gets a wider skirt and a 3 m cap) — red-proved; `HeightStoreTests.CE4403_TheGroundPatchRule_*` (in place ≡
copy-on-write, either order, never above the ground).

### 9.8 As built — P-1, part 2: road corridors at import *(`terrain` lane, `2026-11-14`, CE-4403)*

```mermaid
sequenceDiagram
  participant I as TerrainImporter
  participant C as Corridors (importer)
  participant R as RoadCorridors (toolkit)
  participant P as Pads
  participant E as NetElevation (shared)
  I->>C: Apply(posts, net, buildings)
  C->>C: Read - normal edges (lanes, widths), junction outlines and centres
  C->>R: Level(posts, corridors, junctions, house footprints)
  R-->>C: the LOCK mask - the posts a road levelled
  I->>P: Apply(posts, buildings, lock) - pads never touch a locked post
  I->>I: Write the store
  I->>E: Apply(copied net, the levelled store, force)
```
*What it shows that prose hid: the roads go FIRST and hand a lock to the pads (G-24), and the net is re-elevated from the very store that ships — so
SUMO, the drawn road and the ground agree by construction (G-25). `NetElevation` gained one switch (`force`); every other caller keeps its behaviour.*

| claim | code — as built | design |
|---|---|---|
| per edge: smoothed profile, level across width + shoulder, 3 m skirt | `RoadCorridors.Level`: profile = a 30 m moving average of the ground along the reference line (the mean of the outer lanes), half-width = lanes / 2 + 1 m, skirt max(3 m, 1.5 × depth) | G-21, V-16 |
| ends pinned to the junctions | the profile's ends pulled to each junction's ground over 15 m | V-22 |
| junctions flat | each outline at its centre's ground | G-21 |
| cut / fill capped at 6 m | a post deeper than 6 m keeps the natural ground (counted) | G-23 |
| overlapping corridors | the NEAREST road decides a post; a junction over every corridor | — |
| houses tolerated | a post inside a house footprint is never levelled — the road keeps its cross-slope there, a report line (information) | D-3, R-4234 |
| corridors locked | `GroundPatches.ApplyTo(…, locked)` | G-24 |
| the net re-elevated from the store | `NetElevation.Apply(…, force: true)`, net − anchor = local | G-25, V-21 |
| bridges / tunnels skipped | ⭐ built (V-15): netconvert keeps the OSM `bridge` / `tunnel` / `layer` tags as edge params (`--osm.all-attributes true --osm.extra-attributes bridge,tunnel,layer` — names checked against SUMO's netconvert reference); `Corridors.Read` marks such an edge (and any `layer` ≠ 0) off the ground and `Apply` gives it no corridor, reported as information; the 6 m cap stays the guard for a net without the tags (with no bridge / tunnel data the 6 m cap is the bridge guard). Rail `ImporterTests.CE4403_ABridgeOverAValley_LevelsNothingUnderIt` | G-22, V-15 |
| D-3's straight ramp to a façade | ⚠ approximated: the road's skirt and the pad's skirt meet; no explicit ramp | D-3 |
| road graph edge ids, both directions | ⛔ not here — P-2's (V-18) | V-18 |
| a re-import is a new terrain version | ⚠ D-4's HOW is a question: nothing resolves a terrain by hash today — [Architect Question 112](blueprints/Architect_Question_112_Terrain_Versions_On_Reimport.md) recommends `versions/<hash>/` inside the terrain + `ResolveDefinition(name, expectedHash)`, awaiting the user | D-4 |

⭐ **Lane decisions (for the user's review):** [R-5010](blueprints/RULINGS.md) with no bridge / tunnel data the 6 m cap is the bridge guard (amended: the tags are now kept, V-15); [R-5011](blueprints/RULINGS.md) where corridors overlap the nearest road decides, a junction over all;
[R-5012](blueprints/RULINGS.md) D-3's ramp is the two skirts meeting (no ramp primitive); D-4 (versioned re-import) and V-18 (edge ids) are left to their
own steps.

Rails: `ImporterTests.CE4403_ARoadAcrossASlope_IsLevelAcrossItsWidth_AndTheNetSitsOnTheStore` (level across, the slope past the skirt, every net point on
the store — §6 item 1's last clause), `CE4403_HousesByTheRoad_AreTolerated_AndThePadsNeverAlterTheRoad` (D-3 reported, never an error; the lock) —
both red-proved (no corridors ⇒ both red).

### 9.9 As built — P-2: road blockage *(`terrain` lane, `2026-11-14`, CE-4590)*

```mermaid
graph TD
  OBS[StaticObstacle - roadblock, wreck] --> BCS[BridgeClosureSystem - THE road-blockage step, every node]
  BRG[a fallen bridge - collapse table + overlay row] --> BCS
  CRT[a crater - P-4]:::later -.-> BCS
  BCS -->|Without base, blocked now| HOLD[RoadNetworkHolder + ZoneEnvironmentData]
  BCS -->|RequestReplan| VEH[vehicles whose way crosses a new cut]
  BCS -->|closed edges, in SUMO's own lanes| RT[TrafficRuntime - CloseEdge / OpenEdge]
  OBS --> FEED[TrafficBodyFeedSystem - bodies at rest]
  FEED -->|lane obstacles| RT
  classDef later stroke:#888,color:#888,stroke-dasharray: 5 5
```
*What it shows that prose hid: ONE step owns every closure and it is a FUNCTION of the blocker set (the published net is always the base without what is
blocked now), so re-opening and seeking need no code of their own; partial coverage needs no step at all — SUMO's existing lane-obstacle feed takes the
obstacle as a body.*

| claim | code — as built | design |
|---|---|---|
| one step for every blocker | `BridgeClosureSystem` (name kept: the bridge was its first blocker — a Roslyn rename later is cosmetic) takes fallen bridges AND every active `StaticObstacle` | G-10 |
| rebuilt from the base; re-opens | the system keeps its own copy of the base (the holder frees retired graphs); `RoadNetworkHolder.Version` tells its own publish from a new base; publishes `Without(base, blocked)` only when the set changes | V-19 |
| a road is cut only when fully covered | `RoadBlockage.ClosedSegments`: a station where every point across the lanes' width lies in a blocker | G-10, V-20 |
| SUMO closed in its own lanes | `RoadBlockage.ClosedEdges` over `TrafficNetCache.Model` — every lane covered at the SAME fraction; no road-graph ↔ SUMO id map needed | V-18 (need removed) |
| partial cover ⇒ lane obstacle | `TrafficBodyFeedSystem.AddObstacles`: each obstacle a chain of squares at rest (any heading), NEGATIVE synthetic ids | G-10, V-24 |
| a replay | the net follows the replayed blockers; no vehicle is re-planned | — |
| per mover class (a closing blocker for one class only) | ⛔ not here — our road graph has one class; craters (P-4) bring the class question | V-20 |
| a crater as a blocker; `RoadHeights` over lowered ground | ⛔ P-4 | V-20 |

⭐ **Lane decisions (for the user's review):** [R-5013](blueprints/RULINGS.md) each net is judged in its own geometry (V-18's edge ids are not written);
[R-5014](blueprints/RULINGS.md) obstacles go to SUMO as chains of squares at rest with negative ids; a road is cut only where a blocker spans its full width.

Rails: `BridgeClosureTests.CE4590_*` (a barrier cuts a road and its removal re-opens it, red-proved; a half-road car leaves it open; SUMO edges close only
with every lane covered at one station; obstacles fed as bodies at rest) + the four T-7b rails unchanged, the 0 B steady frame included.

### 9.10 As built — P-3: scenario house pads, *Save terrain as* *(`terrain` lane, `2026-11-14`, CE-4597)*

```mermaid
graph TD
  FE[FeatureExpander - a placed house, a block's houses with Level pads] -->|"pad" = its baseZ| OV[the compiled overlay]
  OV --> PARSE[TerrainWorldParser - TerrainBuilding.Pad]
  PARSE --> MERGE[TerrainWorldMerge.PadHeights - GroundPatches.Apply over the base grid]
  MERGE --> NODE[every node's merged world - the same ground]
  MERGE --> LIVE[the editor's live bake - the same merge]
  MERGE --> SAVE[TerrainBake.SaveAs - writes the padded store + re-elevates the net via the caller's hook]
```
*What it shows that prose hid: the pad is not a new overlay part — it is a FLAG on the house the overlay already carries, and the merge every host already
runs applies it; so every node, the live editor and *Save terrain as* get the same ground by construction.*

| claim | code — as built | design |
|---|---|---|
| a placed house always stands on a pad; ONE pad rule | `FeatureExpander.House` writes `"pad"` = its `baseZ` always; a block's houses when *Level houses on pads* is on (was the ground at the house's CENTRE) | G-5 |
| the pad is applied where the overlay merges, every node the same | `TerrainBuilding.Pad` (parser) → `TerrainWorldMerge.PadHeights` → `GroundPatches.Apply` (copy-on-write) | G-5, G-6 |
| a bridge, an imported house | carry no `"pad"` — untouched (an imported house's pad is in the store, P-1) | — |
| *Save terrain as* keeps every pad | ④c: the merged (padded) grid is WRITTEN over the copied store (`.heights` or `.asc`); the net re-elevated through `reElevateNet` (the editor / random generator pass `NetElevation.Apply(…, force)`) — on the bridge net when there is one (it was copied just before) | G-20, V-23 |
| live editing and SUMO | the live bake merges the same way (pads appear while editing); SUMO's net follows only after save + reload | V-25 (said) |
| a road corridor next to a placed house | ⚠ the runtime pad does not know the import's corridor lock (G-24): a pad's skirt may lower a road's edge; a road under a placed house is the author's | G-24 |

⭐ **Lane decision (for the user's review):** [R-5018](blueprints/RULINGS.md) the pad is a FLAG on the house (its feature's `"pad"`), applied at merge — not a separate
pad part in the overlay (G-5 said "a pad part"); the FDP save takes the net re-elevation as a caller's hook (FDP cannot see `Hrot.Terrain.InputSet`).

Rails: `TerrainWorldMergeTests.CE4597_*` (a pad house cut into the base, a no-pad house untouched, the base unchanged), `TerrainBakeTests.CE4597_*` (the saved
store keeps the pad, the net hook called on the saved net) — red-proved (no ④c ⇒ red).

### 9.11 As built — P-4, parts 1 + 2: the crater record, the cratered ground, the bake, the navmesh and the roads *(`terrain` lane, `2026-11-14`, CE-4591)*

```mermaid
classDiagram
  direction LR
  class AreaEffectSystem {
    <<existing, Muscle, EXTENDED>>
    + MakeCrater beside BreachWalls
  }
  class CraterRule {
    <<NEW static>>
    TryDecide(table, world, burst, kg, now) Crater
  }
  class CraterRuleTable {
    <<NEW, craters.json>>
    minKg · radius / depth / rim per cbrt kg
    maxBurstHeightPerRadius · largeRadiusM
    coverAfterSeconds small / large
  }
  class CraterEvent {
    <<NEW local event 5103>>
  }
  class GroundDamageSystem {
    <<NEW, the BuildingDamageSystem shape>>
    one entity per cell x deciding node
    pending list · capacity 16 · owner only · no replay
  }
  class GroundDamage {
    <<NEW unmanaged component 490, recorded>>
    CellX, CellY, Count
    X Y Radius Depth Rim BornAt Kind [16]
  }
  class Crater {
    <<NEW record struct>>
    TryOffset(x, y) - bowl, rim, + - x / sqrt only
  }
  class CraterTable {
    <<NEW, the view's table>>
    Of(view) - content-sorted, cached per thread
    Offset(x, y) - min over the craters
    GroundCrosses(world, a, b) - the cratered ground trace
  }
  class DoorStates {
    <<existing, EXTENDED>>
    + Craters
  }
  class TerrainWorld {
    <<existing, EXTENDED>>
    + GroundCrosses(a, b, doors)
    + GroundHeightAt(x, y, doors)
    HasLiveState = true
  }
  class TerrainWorldQuery {
    <<existing, EXTENDED>>
    GroundHeightAt / SurfaceZ / HullSurfaceZ / ResolveLevel cratered
  }
  AreaEffectSystem ..> CraterRule
  CraterRule ..> CraterRuleTable
  AreaEffectSystem --> CraterEvent : publishes
  GroundDamageSystem ..> CraterEvent : reads
  GroundDamageSystem --> GroundDamage : writes (owner)
  CraterTable ..> GroundDamage : unions every entity
  DoorStates --> CraterTable
  TerrainWorld ..> DoorStates : sight, fire, ground
  TerrainWorldQuery --> DoorStates
  GroundDamage --> Crater
```
*What it shows that prose hid: the design's "`CraterIndex` world singleton" is a TABLE ON THE VIEW (`DoorStates.Craters`), beside the breaches — the seam every
sight / fire / ground caller already passes; nothing new is threaded through the ~30 callers, and a background snapshot sees ITS tick's craters.*

```mermaid
sequenceDiagram
  participant AE as AreaEffectSystem (deciding node)
  participant GS as GroundDamageSystem
  participant GD as GroundDamage entity
  participant DS as DoorStates.Of(view)
  participant Q as sight / fire / mover
  AE->>AE: CraterRule.TryDecide - kg, burst height, floor, water
  AE->>GS: CraterEvent (next frame)
  GS->>GD: write into this node's entity for the cell, else a creation request born holding it
  Q->>DS: the view's table (rebuilt only when a GroundDamage changed)
  DS-->>Q: Craters - GroundHeightAt / SurfaceZ / GroundCrosses answer from it, the same tick
```
*What it shows: no bake sits between the record and the simulation's answer (D-1) — the bake (part 2) only caches it for the navmesh and the 3-D mesh.*

```mermaid
graph TD
  REC[GroundDamage records - replicated] --> DS[DoorStates.Of - the view's CraterTable]
  DS --> Q[sight / fire / ground answers - the same tick - every node]
  TICK[every node's tick - serial] --> BK[StaticObstacleBakeSystem - CraterTable.Hash in the signature]
  BK --> TASK[background bake - TerrainObstacles.With - CraterTable.Bake into Height]
  TASK --> NAV[RecastNavmeshFactory - NavDoorways.Craters - CraterArea 4]
  TASK --> MESH[3-D chunks under CraterDirt's rectangles]
  NAV --> FIL[DoorAwareQueryFilter - no vehicle in a crater]
  TICK2[node tick - serial] --> RB[BridgeClosureSystem - RoadBlockage.AddCraters]
  RB --> NET[our road graph without the segment + SUMO CloseEdge]
  DISP[display node - no navmesh factory] -.heights only.-> TASK
```
*What it shows that prose hid: the craters reach the simulation by ONE edge (the view's table) and everything else — navmesh, mesh, roads — by derivations
that may lag; a display node runs the bake for the HEIGHTS (V-6) and nothing reads a navmesh there.*

| claim | code — as built | design |
|---|---|---|
| a crater is decided once, by the deciding node, from the warhead's charge | `AreaEffectSystem.MakeCrater` → `CraterRule.TryDecide` (`craters.json`: cube-root sizes, none below 0.5 kg, none for an air burst higher than half the radius, none on a building's floor or on water); the record is what crosses the wire (V-10: only the decider takes a cube root) | G-7 |
| one entity per (cell, deciding node), content-sorted union | `GroundDamageSystem` (the `BuildingDamageSystem` shape: pending list, capacity 16 ⇒ a second entity, owner-only, never in a replay); `CraterTable.Of` sorts by content and drops exact duplicates | V-7 |
| the combine is commutative | the ground offset at a point is the MINIMUM of the offsets of the craters whose disc holds it — two records in either order give the same bits | V-7 |
| the truth is analytic, the same tick, on every node | `TerrainWorldQuery.GroundHeightAt / SurfaceZ / HullSurfaceZ / ResolveLevel` and the terrain's ground trace (`TerrainWorld.GroundCrosses` — sight, `QuerySight`, `QueryFire`) read `DoorStates.Craters`; with no crater near the line the grid's own walk answers, unchanged | D-1 |
| the profile is the same on every node | `Crater.TryOffset`: a parabolic bowl from −depth to +rim at the radius, a linear rim to 0 at 1.4 × the radius; + − × ÷ √ only | V-10 |
| 0 B a steady frame | `CraterTable.Of` hands back the same table while no `GroundDamage` was written or added (the `BuildingDamageTable` stamp) | R-2084, R-220 |
| ⭐ part 2 — the bake CACHES the craters, on every node | `StaticObstacleBakeSystem` adds the view's `CraterTable.Hash` to its input signature on EVERY node (a display node too — V-6); `TerrainResidency.BakeObstacles(…, craters)` → `TerrainObstacles.With(…, craters)`: the derived world's `Height` = `CraterTable.Bake(bare)` (copy-on-write tiles, every post = bare post + offset — order-free), `BareHeight` = the ground without them, `HeightCraters` = which | D-1, V-6, G-6 |
| ⭐ never counted twice | the simulation's answers read `BareHeight` (`SimHeight`, `BareGroundHeightAt`) + the VIEW's craters; a reader with no view (the mesh, the navmesh, `CachedGroundHeight`, the woods) reads the cached `Height` — so the truth is immediate and a crater the view no longer holds (a seek back) is gone the same tick, while the cache lags one bake | D-1, G-8 |
| ⭐ the dirty rectangle is the crater's disc | `TerrainResidency.CraterDirt`: every crater added since the last committed bake, and every one gone, adds its changed disc's box — only those navmesh tiles and 3-D chunks rebuild | V-4 |
| ⭐ every vehicle keeps out, infantry crosses | `NavDoorways.Craters` — a 12-gon volume round each baked crater's changed disc, area `CraterArea` (4), marked after the woods; `DoorAwareQueryFilter.PassFilter` refuses it to a mover that cannot open doors (every vehicle layer); infantry's cost is plain. The volumes are part of each tile's cache key (as the woods') | D-2 R-4233, G-9 |
| ⭐ a crater across a road cuts it | `BridgeClosureSystem` re-judges when the view's crater table changes; `RoadBlockage.AddCraters` adds each BOWL (radius, a 16-gon) to the blockers — a bowl spanning every lane closes the segment in our graph and the SUMO edge; a record gone re-opens it | G-10 |
| ⭐ the record crosses the wire | `dtGroundDamage` (184, no group — the decider keeps it): `EntityGroundDamageEgressTranslator` / `…IngressTranslator` (the breach pair's shape; a crater's centre is terrain-local, nothing to resolve), `EntityGroundDamage { EntityId, CellX, CellY, List<DdsCrater> }` — Reliable, TransientLocal, KeepLast(1): a late joiner gets every crater; the replica's view answers the cratered ground at once | G-7, D-1 |
| ⭐ part 3 — saved with the scenario | `TerrainObjects["#ground"] = { "craters": [[x, y, radius, depth, rim, bornAt, kind], …] }` — the craters of the entities this host OWNS (each slice once), content-sorted; `ScenarioMergeCore` unions two slices' entries (`MergeCraters`); `ScenarioLoadStep` reads them at prepare (a malformed row refuses the load) and `TerrainObjectRequests.ForCraters` makes one entity per cell at commit, owned by the loader (the breaches' R-4196 rule), none on a re-commit | G-7, V-7 |
| ⭐ part 3 — the rim is cover after the gases clear | `CraterCover.Points`: points round the inside of the bowl (0.85 × the radius, every 2.5 m), facing out, stance by the rim's height above them (the wall rule), from `BornAt + coverAfterSeconds`; the EQS `CoverPointsGenerator` reads them LIVE from the view's craters with the sim clock, beside the standing vehicles' sides — ⛔ not baked into the provider, so V-13 needs no interface change and the provider stays immutable | G-35, V-13 |
| ⭐ re-grounding | `CraterRegroundSystem` (in `DamageAssessmentModule`, after `GroundDamageSystem`): when the view's crater table gains a crater, every entity this node OWNS that stood on the ground (≤ 0.5 m) inside its disc takes the cratered ground; ⛔ never a replica, a static obstacle, a damage record, an entity off the ground, or in a replay. A crater set the view only LOST (a seek) moves nobody | G-11, V-8 |
| ⭐ a road over a crater | `RoadHeights.At`: where the view's craters lower the ground, the road point is the cratered ground (not the node line carried over it, which is for a bridge) | V-20 |
| ⭐ the crater's mark (V-11) | `TerrainWorldMesh.AddCraterScorch`: a dark disc over the bowl + a ragged lighter ring of streaks past the rim, draped 2 cm over the cratered grid, in the chunk of its centre — drawn on every node from the baked world's `HeightCraters`, kept while the record exists, gone with it (a seek back); the fixed 300 s effect decal is unchanged beside it | V-11 |
| ⭐ V-12 built | R-5029: a vehicle in the new bowl is stranded — `CraterRegroundSystem.Strand` strips the owned vehicle's `CanMove` (the mobility-kill bit, CE-2197: it fights where it stands); a vehicle on the rim and a man keep moving. Rail `CraterTests.ACraterUnderAnOwnedVehicle_StrandsIt_NotOneOnTheRim_NorAMan` | V-12 |
| ⚠ said, not built | a crater over PART of a road is no SUMO lane obstacle (V-24 wants a synthetic body id); SUMO cars keep the lane, our vehicles keep out by the navmesh | V-24 |

⭐ **Lane decisions (for the user's review):** [R-5019](blueprints/RULINGS.md) the `craters.json` starting values; [R-5020](blueprints/RULINGS.md) the "index" is
the VIEW's table on `DoorStates` (R-219: a world singleton is shared by every background snapshot), and `HasLiveState` is now true for every world (a
crater can land anywhere); [R-5021](blueprints/RULINGS.md) a crater on a crater does not deepen it (the minimum — the commutative combine V-7 asks for).

Rails: `CraterTests` — the rule, the profile and the commutative table, the same-tick ground height, a man in the crater hidden by its rim (sight and fire),
0 B steady, the burst → record chain and the capacity rule; `CraterBakeTests` — the bake caches the crater (read once, not twice), a vehicle routes round it
and infantry crosses, a display node bakes it, its disc is the dirty rectangle, a seek back restores the ground; `BridgeClosureTests.CE4591_*` — a crater across a
road cuts it, a small one beside it does not, a seek back re-opens it; `EntityGroundDamageTranslatorTests` — the ordinal pinned, the sample round-trips byte for
byte and the replica's view is cratered. Not yet (part 3): the save section, cover after
`coverAfterSeconds` (G-35 / V-13), the decal (V-11), re-grounding (V-8 / V-12), `RoadHeights` (V-20), the stepped hash.

### 9.12 As built — P-5, part 1: ground shapes (the data path) *(`terrain` lane, `2026-11-14`, CE-4592)*

```mermaid
graph TD
  ENT[a scenario TerrainFeature, Kind Ground 13 - Template mode, Pad value, Seed draw order - its EditablePolyline] --> EXP[FeatureExpander.OfKind - ONE expansion, save and live]
  EXP --> PART[overlay part kind ground - mode, value, order]
  PART --> PARSE[TerrainWorldParser - TerrainWorld.GroundShapes]
  PARSE --> MERGE[TerrainWorldMerge - GroundShapes.Apply over the base grid, then the pads G-18]
  MERGE --> NODE[every node's merged world, the editor's live bake, Save terrain as]
```
*What it shows that prose hid: a ground shape is one more feature KIND on the path every terrain feature already takes — no new entity, no new storage —
and the merge orders it before the pads, so a house placed on a shaped hill gets its pad on the shaped ground.*

| claim | code — as built | design |
|---|---|---|
| a Ground feature, fields by kind | `TerrainFeature.Ground` (13): `Template` = `level` / `raise` / `lower`, `Pad` = Z / dZ, `Seed` = the DRAW ORDER; the skirt is derived (≥ 4 m, 1.5 × the largest change — G-3's walkable rule) | G-14 (R-5026: the sibling `GroundFeature` of V-27 waits for P-6's widths / depths) |
| ⭐ a FLAT terrain is shaped too *(CE-1963 / CE-1964, user `2026-11-17`)* | a terrain with NO height grid (only `GroundZ`: bt-range, the test ranges) gets a flat grid over its bounds when an overlay brings shapes (`TerrainWorldMerge.FlatGrid`: 1 m cells, ≤ 2049 posts a side); the draw panel's effect and tint use the same grid (`GroundEffect.Of`). ⛔ Was `GroundShapes.Apply(null, …) ⇒ null`: every ditch / raise / lower / level vanished there silently, the tool showed no tint and no hint (R-248: never count on the ground being flat). Every rail used a ZERO grid (`FlatBase`), which is why none saw it | rails `TerrainWorldMergeTests.CE1963_*`, `GroundEffectTests.CE1964_*`; scenario `tt-ground-shaping` |
| one rule, newest wins | `GroundShapes.Apply`: shapes in draw order, each blends its target over its skirt (smoothstep); the newest overrides where it reaches fully | V-28 |
| houses are islands | every building footprint of base and overlay + 1 m keeps the natural ground (a shape never pushes the ground into a house) | G-18, V-28 |
| the order of patches | `Merge`: shapes → pads on the shaped ground; craters at runtime over the result | G-18, G-32 |
| never a blocker | a shape feeds neither the road blockage nor a navmesh area — the navmesh follows the heights by its slope limit | G-15 |
| ⭐ SUMO follows (G-16, built) | `OverlayCompiler.Compile(…, reElevateNet)`: when a part changes the ground (a `ground` part, or a house with a `pad`), the base net (or the bridge net already in the slot, V-23) is copied into the overlay and handed to the caller's re-elevator with the MERGED ground (`TerrainWorldMerge` of base + this overlay, sampled in the net's anchor frame); the header names it (`sumoNet`), so the SUMO node loads it instead of the base's. The editor passes the ONE `NetElevation.Apply(force: true)` (`StorageProcessManager`), *Save terrain as* passes its own through (`TerrainBake.SaveAs`). ⭐ The toolkit takes the elevator as a delegate — it cannot reference `Hrot.Terrain` (one implementation, held by the host). Rail `OverlayCompilerTests.CE4592_AShapeOnATerrainWithANet_PutsAReElevatedNetInTheOverlay` (the hook sees the slope + 5 m; a wall-only scenario writes no copy) | G-16, V-23 |
| ⭐ G-24 built | §9.15 — the touched road corridors re-levelled at the merge | G-24 |
| ⚠ not yet | the UI (Details, the height tint — mockup) | part 2b |

⭐ **Lane decision (for the user's review):** [R-5026](blueprints/RULINGS.md). Rails: `TerrainWorldMergeTests.CE4592_*` (raise / level / blend, the newest wins, a house is an island, an unknown mode fails) —
red-proved (no `GroundShapes.Apply` in the merge ⇒ both red).

### 9.13 As built — P-5, part 2a: the Earthworks picks *(`terrain` lane, `2026-11-14`, CE-4592; cross-lane into the ui lane's picker — said)*

| claim | code — as built | design / mockup |
|---|---|---|
| the 7th group | `TerrainPickCatalog.Earthworks` last in `Groups`; Level / Raise / Lower are AREA tools (the existing drawing tool) placing a `TerrainFeature` of kind Ground; the mountain glyph (`terrain/source`) | mockup panel A |
| the rest listed, greyed with the item that brings them | Crater (V-14, a saved crater record), Ditch, Anti-tank ditch, Foxhole (P-6) | mockup panel A |
| born | `TerrainBirth.GroundShape`: a raise 2 m, a lower 1 m, a level at the clicked ground (the placed transform's Z); the draw order = the authoring moment in seconds since 2026 (the newest wins) | G-14, V-28 |
| ⭐ the grade read-out (the function) | `GroundShapes.SteepestRoadGrade(world, roads, shape)`: the steepest rise ÷ run along every road segment within the shape's reach, on the merged ground; `GradeWarning` = 15 % — rail `TerrainWorldMergeTests.CE4592_TheGradeReadOut…` | G-19 |
| ⚠ not yet (part 2b) | the Details *Effect* panel that SHOWS it (grade, area, kept out, the SUMO line), the 2-D tint of the height change while drawing, and the frame-vs-mockup fidelity rails | mockup panels B, C, F |

### 9.14 As built — P-6, part 1: ditches and foxholes *(`terrain` lane, `2026-11-14`, CE-4593)*

| claim | code — as built | design |
|---|---|---|
| one path with the shapes | a ditch / anti-tank ditch / foxhole is a `TerrainFeature.Ground` with mode `ditch` / `at-ditch` / `foxhole` (the template), its depth in `Pad` (0 = the preset's); compiled as a `ground` LINE part with its width; the parser widens the line into one quad per segment (`DitchPresets.Strip`) | G-26, G-36 |
| presets | ditch 2 m × 1 m · anti-tank ditch 4 m × 2 m · foxhole 2 m long × 1.5 m wide × 1 m deep along its heading (a click — the point tool) | G-26, G-36 (R-5027) |
| steep banks | `GroundShapeMode.Ditch`: the natural ground − depth with a skirt of 0.6 × depth + 0.3 m (≈ infantry's 60°) — vs a Lower's gentle 1.5 × | G-38 |
| an obstacle, priced per mover | a ditch (not a foxhole) is `Obstacle`; `NavDoorways.Ditches` marks its quad (+ banks) `CraterArea` — every vehicle keeps out, infantry crosses (D-2: one vehicle layer) | G-28, D-2 |
| the merged and baked worlds keep the shapes | `TerrainWorldMerge` concatenates base + overlay shapes; `TerrainObstacles.With` carries them | — |
| the picks | Earthworks: Ditch, Anti-tank ditch (line tools), Foxhole (a point tool with a heading) — live | mockup panel A |
| ⭐ part 2 — cover | `TerrainCoverProvider.AddGroundCover`: along BOTH banks of a ditch a point every 2.5 m, 0.4 m in from the bank, facing it (a pair, V-30); a foxhole's four ALL-ROUND points at its centre (V-29); the stance by depth (the wall rule) — built with the bake like every terrain cover point | G-27, G-36, V-29, V-30 |
| ⚠ V-29's behaviour half — handed over | R-5031: the squad's re-plan into ground cover is handed to the behaviors lane — it is their D-2m L2 slice; the frame: `batches/HANDOFF_Terrain_To_Behaviors_V29_Cover_Replan.md`. (G-29 §9.15, G-37 and Details §9.16 are built.) | V-29 |

⭐ **Lane decision (for the user's review):** [R-5027](blueprints/RULINGS.md). Rail: `TerrainWorldMergeTests.CE4593_*` (the floor, the steep bank, the anti-tank depth, the foxhole along its heading, the two
obstacle areas) and `…CE4593_ADitchGivesCover…` (both banks facing out, the foxhole all-round) — red-proved (a Lower's skirt ⇒ red; no `AddGroundCover` ⇒ red).

### 9.15 As built — G-24 / G-29: a ground change re-levels the road it touches; a ditch stops at a road *(`terrain` lane, `2026-11-14`, CE-4592 / CE-4593)*

```mermaid
sequenceDiagram
  participant C as OverlayCompiler (save) / LiveOverlay (editor)
  participant W as OverlayExpansion.WorldDocument
  participant R as TerrainRoads (the road graph)
  participant P as TerrainWorldParser
  participant M as TerrainWorldMerge
  C->>W: features + the terrain's roads
  W->>R: Corridors - each segment's line, lanes/2 + shoulder, bridges skipped
  W-->>C: the document + a corridor part per road a ground change reaches (12 m)
  C->>P: parse - TerrainWorld.RoadCorridors
  C->>M: Merge(base, overlay)
  M->>M: GroundShapes.OffCorridors - ditch strips cut to 1 m slices, the ones on a road dropped
  M->>M: GroundShapes.Apply, then the pads
  M->>M: RoadCorridors.Relevel - the import's profile on the changed ground, level across, skirt back
```
*What it shows that prose hid: the corridors ride in the overlay's own document, written by the ONE function both the save and the live overlay call — so the
saved and the edited ground agree by construction; and the re-level runs LAST, so no later patch (a shape, a pad) can tilt a road (G-24's lock).*

| claim | code — as built | design |
|---|---|---|
| the corridors | `TerrainRoads.Corridors`: every road-graph segment's sampled line, half-width = lanes × width / 2 + `RoadCorridors.Shoulder`; a segment with a node above the ground is skipped | G-21, G-22 |
| only the touched roads | `WorldDocument(…, roads)` adds a `corridor` part for a road whose box (+ half-width + skirt) meets a ground / ditch / padded-house part grown by `CorridorReach` 12 m | G-24 |
| the re-level | `RoadCorridors.Relevel`: per corridor, the ends at the ground there now (two edges at a junction agree), the import's `Profile` on the changed ground, level across, `Skirt` blend; islands and > `MaxDepth` kept | G-21, G-23, G-24 |
| a ditch stops at a road | `GroundShapes.OffCorridors`: a ditch / foxhole strip reaching a corridor (half-width + its banks + its half width) is cut into 1 m slices and the reaching slices dropped — its height and its vehicle area both stop | G-29 |
| one place | the merge on every node; the compile writes, the live overlay writes the same | ruling 9 |

Rails `TerrainWorldMergeTests.CE4592_AHillOverARoad_ReLevelsTheRoadAcrossItsWidth`, `CE4593_ADitchAcrossARoad_StopsAtTheRoad`. ⭐ Lane decision [R-5028](blueprints/RULINGS.md) (R-5028: the road under a ground change is re-levelled from the road graph).


### 9.16 As built — P-5 part 2b / P-6 Details: the draw panel's rows, the Ground tab, the ONE effect read-out *(`terrain` lane, `2026-11-14`, CE-4592 / CE-4593; cross-lane into the ui lane's panels — said)*

```mermaid
classDiagram
  class GroundEffect {
    +Of(base, roads, assets, mode, value, points)$ GroundEffect
    +KeyOf(mode, value, points)$ ulong
    +RoadGrade float
    +Area float
    +Change float
    +HousesKept int
    +RoadsKept int
    +CellMin Vector2[]
    +CellDelta float[]
  }
  class TerrainDrawOptions {
    +IsGround bool
    +IsDitch bool
    +GroundValue float?
    +SetMode(mode)
    +EffectOf(points, ctx) GroundEffect
    +Born(comps)
  }
  class TerrainDrawPanel {
    +Draw()
    +Hints(fx)$ (Line1, Warn, Line2)
  }
  class ITerrainDrawSource {
    <<interface>>
    +Context TerrainGhostContext
  }
  class GroundFeatureDetailsView {
    +Draw(ctx, idScope)
    +Effect rows
  }
  class GroundFeatureOps {
    +SetMode(world, e, mode, value)$
    +SetValue(world, e, value)$
  }
  class TerrainGhostContextCache {
    +Get() TerrainGhostContext
  }
  class TerrainWorldMerge
  class OverlayExpansion
  TerrainDrawPanel --> ITerrainDrawSource : reads
  ITerrainDrawSource --> TerrainDrawOptions
  TerrainDrawOptions --> GroundEffect : cached by KeyOf
  GroundFeatureDetailsView --> GroundEffect : cached by KeyOf
  GroundFeatureDetailsView --> GroundFeatureOps : one edit step each
  GroundEffect ..> OverlayExpansion : WorldDocument with roads
  GroundEffect ..> TerrainWorldMerge : the merge every node runs
  ITerrainDrawSource ..> TerrainGhostContextCache : the editor's ONE cache
  GroundFeatureDetailsView ..> TerrainGhostContextCache
```
*What it shows that prose hid: the draw panel's hint and the Details Effect section are two READERS of one measurement, and that measurement is the save's own
merge (the ONE `WorldDocument` + `TerrainWorldMerge`) — so a read-out cannot say something the ground will not do. The editor holds ONE terrain context for the ghost,
the panel and the tab (it was a cache per caller).*

| claim | code — as built | design / mockup |
|---|---|---|
| ⛔ a defect fixed | `TerrainDrawOptions.Born` gave every drawn feature the line height and a random seed — a drawn Raise rose by 0 m with a random draw order (part 2a railed only `BornWith`). Now a ground shape keeps its value and the birth's draw order | G-14, V-28 |
| the draw panel | Ground: *Ground — click to add a point*, Mode Level · Raise · Lower, *Raise by* (typed or the default), the skirt, *1.2 ha · Enter ends*, then the two hint lines; Ditch: Preset Ditch · Anti-tank ditch, *Depth*, *64 m · Enter ends* | mockup B (draw panel), D |
| the hints | grade amber over 15 % (G-19 — shown, never refused), what is kept out; a ditch *stops at the road — G-29* | mockup B / D hint lines |
| the Ground tab | Mode Level to Z · Raise by dZ · Lower by dZ · Crater (greyed, V-14); the value; Skirt; Effect: grade · area + change · kept out · draw order (*drawn over Raise 1 — the newest wins*) · the SUMO line | mockup C |
| the ditch | Preset Ditch · Anti-tank ditch · Foxhole (a line cannot become a click); Depth; Width, Bank slope; Effect: cover by stance, vehicles closed, infantry passes, the road stop, length | mockup D |
| no per-frame allocation | the effect, the read-outs, the texts and the points are rebuilt on a key (mode, value, points, polyline version) — a user action | R-2084 |
| the 2-D tint | `GroundTintDraw`: each effect cell two filled triangles under the shape while it is drawn — amber up, blue down, more opaque with the change; islands untinted by construction (they change nothing); the area gizmo's new `Underlay` hook (`PointSequenceGizmo`, `AreaAuthoringRequest.Underlay`) — every other tool passes none. 0 B per steady frame | mockup B ("the tint: the change") |
| ⚠ deviations from the mockup, said — and folded into it (`scripts/gen-ground-shaping-mockup.py`) | the Skirt / Width / Bank slope are READ-OUTS (derived, R-5026 — no fields until the sibling component V-27); no Seed row (a shape's seed is its draw order); the hint lines stand in the draw panel under its rows, not on the map; the dashed skirt and the white island outlines are not drawn (the tint shows both: no change ⇒ no tint); a ditch's tab is titled *Ground* (a Details descriptor's title is fixed) | mockup B, C, D |
| ⭐ the coarse-grid warning | `GroundEffect.WillNotForm` / `CoarseGridWarning`: a ditch or foxhole on a grid coarser than 1.5 m — the draw panel's first hint line (amber) and the first Effect row in Details: *the grid is 2 m: it will not form here (G-37)*; said, never refused | G-37, mockup E |

Rails `GroundEffectTests` (the birth — red-proved on the old `Born`; the effect), `TerrainDrawPanelFrameRail.DrawingAGroundArea_…` and `GroundFeatureDetailsViewTests` (real frames, Xvfb).


### 9.17 As built — the VISUAL pass: every change seen in a real frame, two defects found *(`terrain` lane, `2026-11-14`, CE-4604; 🔒 user: "Check the ui result visually (terrain flattening, wall breaches, craters, ditches, foxholes…)")*

⭐ One scene with every change — a raised mound, a levelled pad on a slope, a ditch and an anti-tank ditch, a foxhole, two craters, a breached wall — built the way the save and every
node build it (a base grid MERGED with compiled feature parts; craters baked as every node bakes them; the breach a received record), rendered through the REAL 3-D terrain layer
and the production 2-D map. Each view must change ≥ 1 % of the frame against the untouched base, and the crater must show soot.

| found by LOOKING (no rail had rendered it) | fix |
|---|---|
| ⛔ **a crater's soot drew as GRASS** — V-11's scorch is tagged kind Ground, and the 3-D layer's colour and pattern for Ground looked only at `forest` / `apron` (V-11's rail checked the tags, never a frame) | `TerrainLayer3D.ColourOf` / `CodeFor`: Ground `scorch` / `scorch-light` take their own colours and the earth pattern (cross-lane, FDP presentation) |
| ⚠ the ground's 1 m facets showed through the rim ring | the soot lifted 6 cm (was 2 cm) and the light ring laid in three steps outward, so it follows the rim's crest (a straight chord from inside the crest passed under it); ⚠ a few flecks of grass remain at the far crest — cosmetic, accepted |
| ⛔ **the 2-D map drew neither ditches nor craters** — mockups D and F draw both | `TerrainPlan2D`: a ditch / foxhole strip as a dug band (banks, a dark floor) in the static plan; `EmitCraters` + `TerrainLayer2D.ApplyCraters`: each crater a disc of thrown earth, the bowl, a dark centre — rebuilt when the crater table changes, never per frame, the plan not rebuilt |

| what the frames show (eye check, `HROT_RAIL_SHOTS`) | |
|---|---|
| mound | a plateau with blended slopes |
| level pad | a flat cut into the slope, banked |
| ditches | two trenches; the anti-tank ditch's 53° end bank draws as exposed earth/rock (the shader's slope rule) |
| foxhole | a coarse square dip (G-37's honest limit at 1 m posts) |
| craters | a dark scorched bowl with thrown-earth streaks |
| breach | the wall opened, charred edges, the room behind |

Rails `TheDynamicTerrainLooksTests.EveryDynamicTerrainChange_ReachesTheFrame` (3-D), `TheBuildingDamagePlanTests.TheProductionMap_DrawsADitchAsADugBand_AndACraterAsAnEarthDisc` (2-D) — both real frames under Xvfb.


### 9.18 As built — a BASE terrain's own `ground` features are carved when it loads *(`unreal-ig`, `2026-12-17`, CE-11122, R-11028)*

> 🔒 **User, `2026-12-17`:** *"hrot should also allow carving built-in ground features on load"*. ⭐ **Found by CE-11121** (`hrot-ig-export ground`): a base world file's `ground` features (ditch / foxhole / raise / lower / level) were PARSED into `world.GroundShapes` but never CARVED — `GroundShapes.Apply` had one caller, `TerrainWorldMerge.Merge`, which applies only a scenario OVERLAY's shapes. No committed terrain had one; a trench authored into a terrain would have been missing in sight, cover and a man's height (and in every IG).

| piece | as built |
|---|---|
| where | **one place**: `TerrainFolderWorld.ReadWorld` (the folder → world step `TerrainResidency.Prepare`, the editor, the importer and `hrot-ig-export` all pass) calls `TerrainWorldParser.Parse(..., carveOwnGround: true)`; the parser's private `CarveOwnGround` runs the merge's own rule once for the base. Every other `Parse` caller (an overlay's, a live overlay's, tests) keeps `carveOwnGround: false` — an overlay's shapes are carved by the merge |
| the rule | `GroundShapes.OffCorridors` (a ditch stops at a road) → `GroundShapes.Apply(grid ?? TerrainWorldMerge.FlatGrid(bounds, GroundZ, shapes), shapes, the world's building footprints as islands)` → `RoadCorridors.Relevel` — exactly the merge's three steps for the overlay (`TerrainWorldMerge.cs:255`); a flat terrain gets the 1 m carve grid (`FlatGrid`, ≤ 2049 posts a side) |
| measured | **`PadHeights` is NOT applied to the base**: it cuts the OVERLAY's house pads into the base ground at merge; a base house's own pad (the importer's `Pad` buildings) is already part of the stored grid. **`RoadCorridors.Relevel` and `OffCorridors` ARE applied** (the base's own corridors), only when the base has shapes — a terrain with no shapes loads the very grid it always did (rail) |
| the overlay on top | `Merge` applies `overlay.GroundShapes` only and concatenates `@base.GroundShapes` for the navmesh / soil readers (`GroundSoil`, `NavDoorways`, `TerrainCoverProvider` read `world.GroundShapes`): base shapes carved first (at load), overlay shapes after (at merge), **each once** — the merge never re-applies the base's |
| not done | a base shape's `Order` is relative to the base's own shapes only (the overlay's always come after); the merge's `IslandsOf` still lists base + overlay buildings for the overlay's shapes |
| rails | `GroundCarveOnLoadTests` (a base foxhole loads carved: centre = ground − depth; no shapes ⇒ no grid, as before; base foxhole + overlay ditch each carved once; the base's ground unchanged by a merged overlay away from it), `IgExportToolTests.Ground_OfATerrainWithItsOwnFoxhole_ExportsTheCarvedGround` (`hrot-ig-export ground` exports the carved core). 🔴 Mutations: the base not carved (3 rails red), carved twice (3 red) |

### 9.19 As built — the shape carve is BUCKET-CULLED and reports progress *(`unreal-ig`, `2026-12-17`, CE-12021; cross-lane edit of the terrain code, for CE-13019)*

| | |
|---|---|
| found by | the terrain `front-line` (81 earthworks spread over 4 × 4 km at 1 m): its feature scenario never started — the node was ejected (heartbeat) 6 s into the load, every run; with the earthworks removed it loaded (longest silence 1.1 s) and ran. `GroundShapes.Apply` patched ONE box (the union of every shape ≈ the whole 16 M-post grid) and tested EVERY shape and EVERY house at every post, with no progress report — ~2.5 min of silent carve (the same carve made `hrot-ig-export all front-line` take 2 min 51 s) |
| the change | shapes (box + skirt) and houses (box + `IslandMargin`) are put into 64 m buckets (`GroundShapes.BucketSize`); a post tests only its bucket's, in draw order; a post no shape reaches returns at once; the carve reports `LoadProgress.ReportDetail("ground shapes", …)` every 65 536 posts. ⭐ The same answer by construction — outside its box + skirt a shape's `Weight` is 0, outside its box + margin a house is no island |
| rail | `GroundCarveOnLoadTests.CE12021_TheBucketCull_GivesTheBruteForceCarve_AtEveryPost` — 40 ditch strips + 12 raises / lowers + 15 houses on sloped ground, every one of 90 601 posts equal to the brute-force rule (red-proved: a shape bucketed without its skirt) |

## 10. One closed-road set — closure SOURCES composed with the blockages *(backend, `2026-12-29`; CE-13298; build-state: BUILT `2026-12-29` — R-4453, PLAN_Living_City §6.5 D-22; Urban Incident §18 IR-38)*

⭐ `TrafficRuntime.SetClosedEdges` REPLACES the set (`TrafficRuntime.cs:91`) ⇒ it may have ONE writer, `BridgeClosureSystem` (`:273`). A cordon, a scene, a
scripted closure therefore never call it: they are SOURCES the one writer asks each recompute.

```mermaid
classDiagram
  class IRoadClosureSource { <<Hrot.Traffic>> +int Version · +AddClosedEdges(repo, net?, into) }
  class BridgeClosureSystem { <<existing, the ONE writer>> fallen bridges ∪ blockers ∪ walls ∪ every source }
  class TrafficRuntime { +SetClosedEdges(string[]) replaces · +ClosedEdges }
  class TrafficRoadPoint { +Near(model, placement, local, ..., closed?) skips a lane of a closed edge }
  class TrafficHandover { passes runtime.ClosedEdges to Near }
  class TestClosureSource { <<rails>> a fixed edge list }
  BridgeClosureSystem o-- IRoadClosureSource : sources (constructor)
  BridgeClosureSystem --> TrafficRuntime : one SetClosedEdges
  TrafficHandover ..> TrafficRoadPoint
  TrafficHandover ..> TrafficRuntime : reads ClosedEdges
  TrafficShadowFollowSystem ..> TrafficRuntime : reads ClosedEdges
  TrafficShadowFollowSystem ..> TrafficRoadPoint : Near / OffNet (arrival)
  TestClosureSource ..|> IRoadClosureSource
```
*What the picture shows: every closure reaches SUMO through the one writer's union, so a cordon can never overwrite a fallen bridge (or the reverse), and the
destination snap reads the same set the traffic drives by.*

| | rule |
|---|---|
| a source | adds edge ids to the writer's list; it never removes another's; the union is sorted and pushed only when it changed (today's compare) |
| when | sources are asked on every recompute the writer already does; a source whose answer changed raises its own version, the writer compares it (no per-frame allocation in the steady state) |
| the snap | `TrafficRoadPoint.Near` gains an optional closed set; a lane whose edge is closed is not a destination — the next nearest open lane is chosen |
| proof | a source closes edges and a fallen bridge's edges stay closed (union, never overwrite); the snap skips a closed edge for the nearest open one |

Rejected: a second `SetClosedEdges` caller per closure kind — the set replaces, so the last writer would erase the others; a closed flag inside SUMO's lanes —
SUMO's closure is per edge already (`TrafficSession.SetClosedEdges`), the snap is ours.

```mermaid
graph TD
  Pack["TrafficPack.PopulateSystems<br/>every node with the pack"] -->|Simulation| Writer["BridgeClosureSystem<br/>sources: none yet (empty list)"]
  Pack -->|Simulation| Follow["TrafficShadowFollowSystem"]
  Pack -->|Input, SUMO node only| Hand["TrafficHandoverSystem"]
  Writer -->|each frame: Version per source| Src["IRoadClosureSource"]
  Writer -->|on change| Rt["TrafficRuntime (SUMO node only)"]
  Hand -->|ClosedEdges| Rt
  Follow -.->|no runtime: open net| Rt
  style Follow stroke:#c00
```
*What it shows: the sources and the closed set exist only where SUMO runs; the dashed edge is dead on a node that moves a body but runs no SUMO.*

**As built** *(`2026-12-29`)*
- `IRoadClosureSource.Version`: the writer compares it each frame (allocation-free) and only where the node runs SUMO. No production source exists yet — `TrafficPack` passes an empty list; a cordon adds itself there.
- A destination nearer a CLOSED lane than any open one is moved to the open lane even inside SUMO's snap radius (SUMO would otherwise take the closed lane).
- The arrival judgement (`TrafficShadowFollowSystem`) skips the same edges, else a shadow stopping at the open-road point would read as "lost".
- ⚠ A node that moves a body but runs no SUMO does not know the closed set and judges arrival over the open net.

