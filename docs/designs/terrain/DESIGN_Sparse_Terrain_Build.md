<!--STATUS
state: LIVE
updated: 2026-12-24
build-state: DESIGN (review pass 0 — the first draft; independent reviews follow, §9)
current-answer: §1 the stages · §2 the model (UML) · §3 the sequences · §4 the module map · §5 the tracked items · §6 the test terrains · §7 the scenarios · §8 open questions
stale-below: nothing
related-designs:
  - ../../DESIGN_Terrain_World.md — §9 / §9a–§9d OWN the decisions (R-4051, R-5073…R-5075) and the measurements; THIS file is their build plan
  - ../naval/DESIGN_Open_Sea_Navigation.md — open-sea ships, berths as route waypoints (CE-5084…CE-5089) — stage B9 here
  - ../naval/DESIGN_Swimmers_On_The_Navmesh.md — backend's: the shore band, OpenWaterSteer, VesselBoxes; its S-5 open-sea legs ask stage B1's coarse route (NOTE_Terrain_To_Backend_One_Coarse_Route)
  - ../../DESIGN_Terrain_Import_UTM.md — the per-tile fine bake and the tiled height store an inset relies on (CE-4366)
  - ../../DESIGN_Terrain_Zones_And_Assets.md — §11 fidelity zones (R-4042): an inset = full detail, outside = coarse (R-5074 Z-D2)
-->
# Sparse terrain — the BUILD design: one world, high-resolution insets, a coarse outer ground

🔒 User `2026-12-24`: *"I would like you to continue designing it autonomously overnight, using independent reviews to find gaps and flaws … the goal is to prepare a buildable
design broken to stages and tracked items and a set of feature testing scenarios with success conditions; using lightweight terrains (likely freshly created …) - not the heavy
showcase ones"*. The decisions it builds: R-4051 (§9 S1–S7), R-5073 (§9a S8–S12), R-5074 (§9b Z-D1…Z-D6), R-5075 (§9c Z-D7, Z-D8). The measurements: §9d.

## 1. The stages *(each ships with its scenarios green and every shipped terrain unchanged — a terrain with no `insets` is ONE inset over its bounds, R-4051 S2)*

| stage | what | depends on | why here |
|---|---|---|---|
| **B0** | the LIGHTWEIGHT test terrains (`sparse-land-mini`, `sparse-sea-mini`, §6) + their generators + a measurement rail per terrain | — | every later stage is proven on them, never on a showcase terrain |
| **B1** | the coarse OPEN-WATER route (§9a S10 for water): `CoarseWaterGrid` + `CoarseRoute` over TODAY's single terrain | B0 | backend's swimmer S-5 and open-sea ships need it; it touches no world model |
| **B2** | the OUTER GROUND (CE-4011): `terrain.json` `outer` block, a coarse height grid, `GroundHeightOf` composes; the blend ring | B0 | the ground every later stage stands on |
| **B3** | INSETS (CE-4012): `insets[]`, a fine grid per inset, the extent = their union + the outer; render chunks and the fine navmesh per inset | B2 | the detail areas |
| **B4** | the IMPORT (§9a S8): fine posts per inset, coarse posts outside, the coarse grid DERIVED from the fine near an inset (§9d G6) | B3 | so a large terrain imports at all (§9d: 40 km ⇒ out of memory today) |
| **B5** | the COARSE LAND NAVMESH (Z-D8): the baker's per-mesh settings (cell, tile, climb — §9d G1, G3), crossing links (G2), coarse areas (G12) | B4 | the coarse world's own movement |
| **B6** | TWO-LEVEL PLANNING + the hand-over (S12, §9d G10) + the reachability test by domain (Z-D3) + coarse EQS point patterns (G4) | B5 | units cross between coarse and fine |
| **B7** | WATER at scale: the boats' layers only inside insets (S11), the sea's water from the outer level (Z-D6) | B4, B1 | the sea stops being baked |
| **B8** | SPARSE SPATIAL GRIDS (S9) + the occupied-cell range walk (Z-D4) — measured on the stress rig first (§9d G7) | B3 | bodies in the coarse world exist for rounds and sensors |
| **B9** | FAR SIGHT: earth curvature in the far LOS / radar trace (Z-D5) | — | independent; small |
| **B10** | OPEN-SEA SHIPS (Open-Sea Navigation CE-5084…CE-5089) on B1 + B7 | B1, B7 | the first big user |

## 2. The model *(UML — what exists is marked, the new is marked)*

```mermaid
classDiagram
  direction LR
  class TerrainDefinition { <<existing, grows B2 B3>> +World +Origin +Outer NEW +Insets NEW }
  class OuterGroundDef { <<NEW B2>> +HeightFile coarse +CellM +WaterLevel +BlendRingM }
  class InsetDef { <<NEW B3>> +Name +Rect +HeightFile fine +Navmesh bool }
  class TerrainWorld { <<existing, ONE singleton>> +Insets NEW +Outer NEW +GroundHeightOf composes B2 +Rect = union B3 }
  class TerrainInset { <<NEW B3>> +Rect +Height TerrainHeightGrid +BareHeight +Craters }
  class OuterGround { <<NEW B2, replaces BeyondGround's role>> +Height coarse TerrainHeightGrid +WaterLevel +HeightAt(x,y) }
  class BeyondGround { <<existing CE-4122>> kept: the SUMO field and the hills beyond the OUTER's edge }
  class TerrainHeightGrid { <<existing>> +CellSize any +Sample }
  class CoarseWaterGrid { <<NEW B1>> +CellM +ShallowestDepth[] +Open(cell, draught, halfBeam) }
  class CoarseRoute { <<NEW B1>> +Plan(from,to,class) +Check(route,class) }
  class NavmeshBakeSettings { <<NEW B5>> +CellM +TileM +Climb +Fine area cell }
  class RecastNavmeshBaker { <<existing, B5: settings instead of consts>> }
  class INavmeshProvider { <<existing, ONE singleton>> layers: fine per inset + COARSE NEW }
  class RoutePlanner { <<existing, B6: + coarse leg>> }
  class ReachableTest { <<existing NavmeshReachableTest, B6: by domain>> }
  class SpatialHashGrid { <<existing, B8: sparse behind the same API>> }
  TerrainDefinition --> OuterGroundDef : 0..1
  TerrainDefinition --> InsetDef : 0..n
  TerrainWorld --> TerrainInset : 1..n
  TerrainWorld --> OuterGround : 0..1
  TerrainInset --> TerrainHeightGrid : fine
  OuterGround --> TerrainHeightGrid : coarse
  OuterGround ..> BeyondGround : past its own edge
  CoarseWaterGrid ..> OuterGround : depths
  CoarseRoute ..> CoarseWaterGrid
  RecastNavmeshBaker ..> NavmeshBakeSettings
  INavmeshProvider ..> RecastNavmeshBaker
  RoutePlanner ..> INavmeshProvider
  RoutePlanner ..> CoarseRoute : open water
  ReachableTest ..> INavmeshProvider
  ReachableTest ..> CoarseRoute : outside insets, water
```
*What it shows that prose hid: the singletons stay singletons; an inset is a VALUE inside `TerrainWorld` (no second world, no second provider); `BeyondGround` is kept but moves
OUT past the outer ground's edge; the only genuinely new planners are `CoarseWaterGrid` + `CoarseRoute` (water) and a coarse navmesh LAYER (land) inside the existing provider.*

### 2.1 The one ground function *(B2, B3 — today `TerrainWorld.cs:179-189`)*

| point | today | after |
|---|---|---|
| inside the rectangle | the one grid | ⭐ the INSET whose rect holds it (the first, in file order — insets never overlap: a load check) |
| inside an inset's BLEND RING (`BlendRingM`, ≈ 100 m inside its edge) | — | ⭐ `lerp(fine, coarse, t)`, t = 0 at the ring's inner edge → 1 at the inset's edge (§9d G6: coarse and fine disagree up to 31 m at cliffs) |
| outside every inset, inside the outer | — | the OUTER coarse grid |
| outside the outer | the edge + hills (`BeyondGround`) | unchanged — `BeyondGround` past the OUTER's edge |

⭐ The craters (CE-4591: `BareHeight` + the view's craters) are per INSET (a crater in the coarse world is not drawn into a coarse post — ⏳ §8 Q3).

## 3. The sequences

```mermaid
sequenceDiagram
  participant B as brain (a move to a point inside an inset, from far out)
  participant P as RoutePlanner (B6)
  participant C as coarse navmesh layer (B5)
  participant F as the inset's fine navmesh
  participant M as the mover (Muscle)
  B->>P: plan from A (coarse land) to G (inside inset V)
  P->>P: G inside V's rect, A outside every inset
  P->>C: A to the ENTRY point E on V's blend ring (nearest to the line A-G, reachable)
  C-->>P: the coarse legs (bridges and fords by their links, B5)
  P->>F: E to G
  F-->>P: the fine legs
  P-->>B: ONE trajectory: coarse legs + fine legs, E joined
  M->>M: follows it, inside the ring the ground blends, so no height jump at E
```
*What it shows: the hand-over is a POINT ON THE RING chosen once at plan time, not a live switch; the mover follows one trajectory; the blend ring is why both meshes agree
there (§9d M-2).*

```mermaid
sequenceDiagram
  participant E as EQS query (e.g. TakeCover) for a unit out on coarse land
  participant G as point pattern generator (donut / grid)
  participant W as TerrainWorld (composed ground)
  participant R as ReachableTest (B6, by domain)
  E->>G: candidates round the unit
  G->>W: TryStandAt each (the composed ground)
  E->>R: reachable from the unit?
  R->>R: the point and the unit are outside every inset: the COARSE layer's path (land) or the coarse water grid (sea)
  R-->>E: keep / reject, with NO navmesh at all: FAIL LOUDLY (R-5074 Z-D3, not today's silent pass)
```

## 4. The module map *(who registers what, who calls it each frame)*

```mermaid
graph TD
  LD[TerrainLoadStep - load phase] --> TR[TerrainResidency.Prepare / Commit]
  TR --> TW[TerrainWorld singleton - insets + outer]
  TR --> NP[INavmeshProvider singleton - fine layers per inset + coarse layers]
  TR --> CW[CoarseWaterGrid singleton NEW B1 - built at load]
  NB[EngineBackedNavigationModule] --> NP
  PS[PathfindingSolverSystem - every frame, serial] --> RP[RoutePlanner]
  RP --> NP
  RP --> CR[CoarseRoute NEW B1]
  CR --> CW
  EQ[EQS module - per query] --> RT[ReachableTest by domain B6]
  RT --> NP
  RT --> CR
  SH[SpatialHashSystem - every frame] --> SG[SpatialHashGrid - sparse B8]
  LG[LocalGridBuilderSystem - every frame] --> PG[perception grid - sparse B8]
```
*What it shows: everything new is reached through an EXISTING per-frame caller (`PathfindingSolverSystem`, the EQS module, the two grid systems) and an existing load
step — no new per-frame system, so no host can lack it (the "one place a thing is composed" rule).* ⏳ To verify in review: `PathfindingSolverSystem` is the per-frame caller of
`RoutePlanner` on every host that moves units (§8 Q1).

## 5. Tracked items *(terrain's block; each id's success conditions are its rails + its scenarios, §7)*

| id | stage | item | success conditions (rails) |
|---|---|---|---|
| **CE-5091** | B0 | `sparse-land-mini` + `sparse-sea-mini` generators (synth presets, §6), committed input sets (small) | each imports with today's importer as ONE inset (its fine part) and generates its future `insets` form; a rail measures each |
| **CE-5092** | B1 | `CoarseWaterGrid` (OS-R2) + `CoarseRoute` (water classes: swimmer, small craft, ship, deep ship) over today's terrain | a carrier route goes round an island and a shoal; a swimmer's never over land; 0 B per query (reused buffers); bake at load < 100 ms on `sparse-sea-mini` |
| **CE-5093** | B2 | `OuterGroundDef` + `OuterGround` + `GroundHeightOf` composes + the blend ring | heights inside the ring are continuous (no step > 0.5 m over 1 m) on `sparse-land-mini`; a terrain with no `outer` answers as today (every shipped terrain's ground hash unchanged) |
| **CE-5094** | B3 | `InsetDef` + `TerrainInset`; the extent = the union; render chunks per inset; the fine navmesh bakes tiles only inside insets | two insets 4 km apart bake no tile between them; every shipped terrain bakes the same tiles (its tile keys unchanged) |
| **CE-5095** | B4 | the import: fine posts per inset, coarse posts outside, the coarse grid derived from the fine near an inset | `sparse-land-mini` imports under 2 GB peak; the coarse posts inside and near an inset equal the fine ones downsampled |
| **CE-5096** | B5 | `NavmeshBakeSettings`; the coarse land layer at 10 m cells, climb `cs·tan(maxSlope)`, crossing links (bridges, fords, passes) from the road graph and water features, coarse areas (woods priced, water closed) | §9d M-1 as rails: paths complete, the bridge AND the ford crossed, the river never; cliffs stay closed |
| **CE-5097** | B6 | two-level planning in `RoutePlanner`, the ring entry point, one trajectory; `ReachableTest` by domain; coarse EQS point patterns | a move from coarse land into an inset arrives, no height jump at the entry; a reachability query on coarse land answers by the coarse layer; with no navmesh it fails loudly |
| **CE-5098** | B7 | the boats' layers only inside insets; the sea's water from the outer level (`TerrainWater` answers outside its polygons) | `sparse-sea-mini` bakes no water tile outside its inset; depth at sea = level − the coarse height |
| **CE-5099** | B8 | `SpatialHashGrid` + the perception grid sparse at today's cell; the occupied-cell range walk | measured on the stress rig first (≤ +25 % per neighbour query, §9d M-3); a body 6 km out is hit and seen; a 30 km query < 0.2 ms over an empty sea |
| **CE-5100** | B9 | curvature in the far LOS / radar trace | a 2 m boat is not seen by a 2 m eye at 15 km and is at 8 km; nothing changes under 2 km (every LOS rail unchanged) |

## 6. The lightweight test terrains *(B0 — generated, small, committed; never the showcase ones)*

| terrain | layout | proves |
|---|---|---|
| **`sparse-land-mini`** | an 8 × 8 km coarse land (20 m posts: rolling hills, a ridge with ONE pass, a river with ONE bridge on a road and ONE ford, a woods band) + ONE 1 × 1 km fine inset (1 m posts, a village crossroads, a hill) east of the river | B2–B6, B8: the outer ground, the inset, the seam, the coarse navmesh, two-level planning, coarse EQS |
| **`sparse-sea-mini`** | a 20 × 20 km sea (50 m posts) + ONE 1.5 × 1 km coastal inset (1 m posts: a harbour basin 15 m deep, a quay, a beach) + an island and a 3 m shoal on the line from the south | B1, B7, B9, B10: open-water routes, water at scale, far sight, open-sea ships |
| `opensea` (CE-5090, built) | 40 × 40 km — the SCALE measurement only | that the import and the bake fit at scale (re-run after B4) |

⭐ Budget: each mini terrain's committed input under ~10 MB, its import under a minute — so every scenario run stays light.

## 7. The feature scenarios *(written FIRST per stage — each with machine-checked rows; R realism strict, F outcome)*

| scenario | terrain | stage | what | rows |
|---|---|---|---|---|
| `sp-ground-seam` | land-mini | B2 | a man walks from the inset out across its ring onto coarse land and back | R his height never steps > 0.5 m between two ticks · F he reaches both points |
| `sp-convoy-over-the-bridge` | land-mini | B5, B6 | three trucks ordered from the far west to the inset's crossroads | F the lead reaches the crossroads · R nobody ever in the river (`never` water) · R they cross at the bridge (`near` it) · R no stop > 10 s at the ring |
| `sp-squad-ford` | land-mini | B5 | a squad ordered across the river where only the ford is near | F all across · R every man crosses within 30 m of the ford |
| `sp-ridge-pass` | land-mini | B5 | a jeep ordered across the ridge | R it crosses only at the pass · F it arrives |
| `sp-cover-out-there` | land-mini | B6 | a squad on coarse land under fire, `TakeCover` | F every man ends in the woods or behind the ridge line (no LOS from the shooter) · R nobody in the river |
| `sp-hit-far-out` | land-mini | B8 | an artillery battery in the inset fires at a truck 5 km out on coarse land | F the truck is hit (Health < Max) · F an observer in the inset reports it |
| `sp-boat-round-the-island` | sea-mini | B1 | a patrol boat ordered from the south to the harbour | F arrives at the basin · R never closer than 50 m to the island's shore · R never over the shoal |
| `sp-sea-no-bake` | sea-mini | B7 | load only | F the boats' layers hold no tile outside the inset (a load report row) |
| `sp-hull-down` | sea-mini | B9 | a sentry on the quay; boats at 8 km and 15 km | F the 8 km boat is seen · R the 15 km one never is |
| Open-Sea `os-*` (CE-5084) | sea-mini | B10 | as in Open-Sea Navigation §5, moved onto `sparse-sea-mini` | as there |

## 8. Open questions *(for the reviews)*

| # | question |
|---|---|
| Q1 | is `PathfindingSolverSystem` the ONE per-frame caller of `RoutePlanner` on every host that moves units (CGF, SimHost, editor)? |
| Q2 | the editor and the 2-D / 3-D map: what draws the outer ground (a coarse render mesh?) and the inset edges? (ui lane's) |
| Q3 | craters and terrain damage (CE-4591) out in the coarse world: drawn? recorded? |
| Q4 | the cluster load: does every node load every inset + the outer (memory per node × insets)? the zone 2PC streaming stays later (§9 S6) |
| Q5 | replay and keyframes: is anything new recorded (the coarse layer is derived — never)? |
| Q6 | SUMO: the net beyond an inset — on the outer ground or only in insets? |

## 9. Review log *(each independent review: what it found, what changed)*

| pass | reviewer scope | findings | folded |
|---|---|---|---|
| 0 | — (the first draft) | — | — |
