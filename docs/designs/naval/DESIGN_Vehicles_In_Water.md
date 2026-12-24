<!--STATUS
state: LIVE
updated: 2026-12-24 (first version — backend; CE-3837 vehicle fording + CE-3815 amphibians, one design; R-3132)
build-state: DESIGN — tasks in §9 (ids allocated when built); V-0 (a measurement) FIRST; three questions for the user in DECISIONS_Backend.md (VW-6a, VW-13, VW-4 values) — every other row is decided on its lean
current-answer: §1 (the rules VW-1…VW-13) · §3 (the three diagrams) · §4 (the design values) · §9 (the tasks and their scenarios)
stale-below: nothing
known-rot: none
known-conflict: ../motion-models/DESIGN_Motion_Domains.md §5l proposes a SEPARATE `NavLayerMask.Amphibious` layer — ⭐ SUPERSEDED by VW-11 here (an amphibian plans on the VEHICLE layer, whose water this design adds); §5l is marked so.
  · DESIGN_Swimmers_On_The_Navmesh.md R3 "the vehicle layer has no water" — ⭐ SUPERSEDED for the vehicle layer by VW-2 (the infantry rules are unchanged).
  · ../terrain/DESIGN_Sparse_Terrain_Build.md (terrain's branch) §16 plans fords on the OUTER mesh as a gated LINK family `Ford = 64`; this design offers the SAME areas instead (VW-1) — terrain decides, NOTE_Backend_To_Terrain_Ford_Rule.md
related-designs:
  - DESIGN_Swimmers_On_The_Navmesh.md — OWNS the shore band (`BandWater`, `BandM` 300 m), `MaySwim` / `WaterModifier`, the `Water` waypoint mark and the walker's entry rule; THIS design reuses all four for vehicles and adds the vehicle layer's water
  - ../motion-models/DESIGN_Motion_Domains.md — OWNS MD-F (how an amphibian MOVES: one ground model, regime by the surface below); §5l (how it PLANS) is superseded by VW-11 here
  - DESIGN_Water_And_Boats.md — OWNS the water (bodies, levels, the carved bed — §3a), `HullFloat` / `NavalMotionModel` (§9b) and the boats' layers (§9g); NV-14's "amphibious vehicles later" is THIS design
  - DESIGN_Vehicles_With_Decks.md — OWNS a vehicle driving off a deck / ramp (CE-3753) — the amphibian leaving a ship (A-4) rides it
  - DESIGN_Open_Sea_Navigation.md — terrain's: the deep-water grid; an amphibian far out is one more class of it (VW-12)
  - ../terrain/DESIGN_Sparse_Terrain_Build.md — terrain's (on `terrain`): §9 D3 (decided by R-3132), §11.1 `WaterRoute` (draught + clearance), §16 / §17 B5 ⑥ the outer bake's fords — they call VW-1's rule
  - ../../DESIGN_Terrain_World.md — terrain's (on `terrain`): §9c Z-D8 the coarse land navmesh ("rivers and lakes closed except at bridges and fords")
  - ../../DESIGN_Terrain_From_OSM.md — F-5 "streams as no water" — VW-7a asks terrain to import streams as water (brooks)
  - ../engineering/DESIGN_Bridge_Laying.md — the bridge-laying scenarios keep their "no vehicle in the river" rows (an unordered move never fords a river)
-->
# Vehicles in water — fords, brooks and amphibians on the vehicle mesh

🔒 **User, `2026-12-24` (R-3132):** *"trucks can ford if ordered. same with tanks and other vehicles allowing fording. smaller stuff like brooks shoudl be
fordable for vehicles capable of that."* · **CE-3815:** *"i do not want to break amphibian to tasks myself, do it please"* · **`2026-12-23` (§5l):**
*"one more case, amphibious vehicle. How can we handle that? What nav mesh will this use?"*

⭐ **The principle — the swimmers' design applied to vehicles:** ONE mesh per mover size; the water is AREAS on it; a filter opens and prices them by
WHAT the mover can do (its fording depth, whether it floats) and WHAT it was ordered (`MaySwim`, read as *may enter water*). No new layer, no new
planner, no new wire field.

## 1. The decision

| # | the rule | why (measured basis in §6) |
|---|---|---|
| **VW-1** | ⭐ **ONE rule, `WaterCrossing`** (new, `Fdp.Toolkits/Navigation/` — the shared assembly terrain's bakes also reference): the area of a water cell (`AreaOf(depth, brook)`), what a body is (`IsBrook`), a type's band (`BandOf`), the open test (`Opens`) and the price (`CostOf`) — read by the fine vehicle bake, terrain's coarse bake (Z-D8 / B5 ⑥), the query filter and the vehicle's step | 🔒 *"shared and unified"*: a river must be fordable at the same places on the fine and the coarse mesh — BY CONSTRUCTION, not by two copies |
| **VW-2** | **the vehicle layer gets the BED of the shore band's carved water** as a second source (`VehicleExtra`, beside `InfantryExtra`): the ground's own quads at the bed's heights in every band cell whose body is carved (`BandWater`'s cells: Water AND Rim) — ⛔ never the water SURFACE (that is the man's: he swims at it) | a fording vehicle's wheels are ON the bed; the carved bed is already the ground (Water_And_Boats §3a), so bank → bed is continuous and the bake's 20° slope / 0.3 m step cut the steep banks for free (§5l's "the banks: cut by the slope limit", kept). An amphibian plans its 2-D path on the same bed; its motion floats it (VW-10). Same cells and same depth field as the infantry band ⇒ the same places |
| **VW-3** | **areas by depth, on the vehicle layer only**: six ford bands (tops 0.3 · 0.5 · 0.75 · 1.0 · 1.2 · 1.5 m), one DEEP area (> 1.5 m), three BROOK bands (0.3 · 0.5 · 0.75) — ids 16–25 (§4 ②); stamped as volumes from the bed − 0.3 to the level + 0.5 with a new `Volume.Layers` mask (default every layer — today's behaviour), AFTER the minefields (a ford in a minefield is a ford; §8) | the infantry's three bands (0.5 / 1.2) are a man's depths and stay as built; a vehicle's fording depths cluster at 0.3–1.5 m (§4 ③) |
| **VW-4** | **the capability is TKB data on `Gen.Locomotion`** (*how it moves*): `FordingDepthM` (0 = not authored ⇒ the class default: Wheeled 0.3, Tracked 1.0, Amphibious = its float depth 1.1) and `WaterSpeedMps` (an amphibian's speed afloat; 0 ⇒ 2.0). Stamped onto the `Locomotion` component by `LocomotionTkbTranslator` **on every node** | ⛔ not `VehicleParams`: on a split cluster the path request is built on a node with no `VehicleParams` (CE-3730, `NavLayerSelection.cs:96-99`) — `Locomotion` is there. The `MaxClimbDegrees` precedent (absent-safe, class default) |
| **VW-5** | **the request carries the band in the mask**: bits 22–24 = the type's band (0 none · 1…6 the deepest ford band whose top ≤ its depth · **7 floats**), set by `NavLayerSelection.ForMover` beside the woods bits; the ORDER is the existing `WaterModifier` / `MaySwim` (S-1's MoveToLocation `ford` flag), ⭐ plus ④ *a vehicle IN the water now* (on the bed under a water polygon) — it may always plan its way out | the mask already travels everywhere a route is asked (`NavLayerSelection.cs:85-88`: request, wire, `RouteQuery`, solver, EQS) ⇒ **no wire change**; one permission bit, two readers |
| **VW-6** | **the open rule**: a FORD band opens when its top ≤ the type's depth AND the move may enter water; a BROOK band opens when its top ≤ the type's depth — **no order needed**; DEEP opens only to a floater — ⏳ **VW-6a (user): with or without an order?** lean **without** (§10) | R-3132 verbatim: ordered fords, unordered brooks for capable types |
| **VW-7** | **a BROOK** is a water body narrower than **8 m** (mean width `2·area / perimeter` of its polygon — exact, resolution-free) whose deepest wet cell is no deeper than **0.75 m** — design values from realism (§4 ①), ONE geometric test whatever the body's kind | a creek a soldier steps across and a truck drives through without a reconnaissance; deeper or wider is a river and wants an order |
| **VW-7a** | streams become water: OSM `waterway=stream` lines buffered by `width` (else 3 m), kind `stream`, bed default 1 : 3, max 0.5 m — **terrain's import** (F-5 today: *"streams as no water"*); coast gets one authored brook | 📐 today NO terrain holds a brook: `WaterRules` drops streams and ditches (`AreaRules.cs:119-141`) |
| **VW-8** | **the price** — derived from speeds, every factor ≥ 1 (the A* heuristic stays admissible, Swimmers §4 ③): ×2 up to half the type's depth, ×4 deeper, ×3 afloat (a reference cross-country 8 m/s against the ford / swim speeds of VW-9) | the per-area pricing that already prices woods per mover (`NavDoorways.cs:785`) |
| **VW-9** | **the step** — CE-4695 (`CarKinematicsSystem.cs:1634-1655`) extended to hulls: a hull's step from dry ground into water is TAKEN when its leg is marked `Water` (S-1's mark, every layer) or the body is a brook, AND the depth there ≤ its fording depth (a floater: always); speed in water ≤ **4 m/s** up to half its depth, **2 m/s** deeper; ⛔ a step DEEPER than its depth is never taken (it stops at the edge of what it can ford, as today at every bank) | the walker's rule exactly (`OnWaterLeg`), with the depth test a man does not need |
| **VW-10** | **the amphibian MOVES in `CarKinematicsSystem`** (the ground path follower), and where the water is deeper than its float depth it is AFLOAT: z / pitch / roll from `HullFloat.Place` (the boat's placement, `NavalMotion.cs:18-48`), speed ≤ `WaterSpeedMps`; shallower it drives on the bed — continuous at the float depth (surface − float depth = bed). `MotionModelTable`'s `Amphibious` row becomes null (*ground — CarKinematics moves it*, as Wheeled) | MD-F as decided (*"one model in the Ground domain composing the wheeled and boat integrators, regime by the surface below"*) — composed by calling the boat's placement, ⛔ not by running `NavalMotionModel`, whose own planner (`NavalPlanner`, Naval layer) would be a second plan for one body |
| **VW-11** | **an amphibian plans on the VEHICLE layer** with band 7 (+ the tracked modifier when tracked) — ⛔ no `Amphibious` layer | ⭐ supersedes §5l: once the vehicle layer holds the band's water, the separate layer is a second full bake of the same ground (§5l itself: *"one more full layer is not free"*) |
| **VW-12** | **out at sea** (beyond the band) an amphibian is S-5's case: the solver answers a start outside the band with the `OpenSea` entry (Swimmers §8, R6), its open-sea leg by terrain's `WaterRoute` with a class of draught = its float depth, clearance = its half-beam | one open-sea rule for swimmers, boats and amphibians (Sparse §11.1: *"`WaterRoute.Plan` takes a DRAUGHT and a clearance"*) |
| **VW-13** | **a road through water** (the importer keeps a road's posts as a ford, Water_And_Boats §3a) is judged by the SAME rule on the road graph: its edge is closed unless VW-6 opens it for this mover — ⏳ **user: is a ROAD ford open without an order?** lean **yes, as a brook** (§10) | 📐 today the road graph routes over it and CE-4695 then holds the vehicle at the bank (the rule refuses any hull step into a water polygon) |

⭐ **Who may enter water, in one line (vehicles):** a brook its depth allows, always; a ford its depth allows, when ordered or already in it; deep
water, only a floater. ⛔ EQS, placement and cover never open vehicle water (S-1's rule, unchanged).

## 2. The proven solution, and what we take of it

| proven solution for this problem class | adopt / adapt / reject — measured reason |
|---|---|
| Recast / Detour: one mesh per agent size, terrain kinds as AREAS, a query filter per agent type that includes / excludes / prices them | ⭐ ADOPT — woods, craters, minefields, trenches and the swimmers' water already work this way (`DoorAwareQueryFilter`, `NavDoorways.cs:756-799`); a ford is one more kind |
| Military mobility models (NRMM-class): a vehicle's FORDING DEPTH (unprepared) decides a water gap; wider / deeper gaps need a bridge or swimming capability | ⭐ ADOPT the parameter (VW-4) and the ordered-crossing doctrine (R-3132); ⛔ REJECT NRMM's bank / current / bottom-strength terms for v1 — no data for them in our terrains (§8) |
| Ford sites as discrete off-mesh LINKS (terrain's outer plan, `Ford = 64`) | ⛔ REJECT for the fine mesh — a river is fordable along a reach, not at a point, and a link cannot carry a depth per vehicle; ⭐ a link's own AREA can (VW-1 offers terrain both) |
| A separate amphibious mesh (§5l) | ⛔ REJECT now (VW-11) — the vehicle mesh holds the same water once fords are built |

## 2a. INVENTORY *(`2026-12-24`)*

📐 `scripts/cbm.sh search_graph` — ⚠ the index predates today's S-1…S-6 commits (`BandWater`, `ShoreLinks`, `WaterLegs` are 0 nodes) ⇒ those rows are
**grep only**; `check_index_coverage` is not available through the CLI, so no absence claim here is exhaustive.

| query | found |
|---|---|
| `search_graph name_pattern ".*(Ford\|Wading\|Amphib\|Fording).*"` | `LocomotionClass.Amphibious` (enum value, 1 in-edge), `PlacementLayer.Amphibious`, §3 diagram nodes in Motion_Domains — ⛔ no fording type, field or system |
| `search_code "FordingDepth\|fording depth"` + grep `-i fording\|FordDepth` over C# | **0** — no TKB type carries a fording depth |
| `search_graph ".*Water.*" label Class` | `TerrainWater`, `WaterFallSystem`, `WaterField` (synth), `WaterRules` (OSM) — + grep: `BandWater`, `WaterSurface`, `WaterBed`, `WaterTileTriangles`, `HullFloat` |
| `search_graph "(NavLayerSelection\|VehicleParams\|VehicleClass\|HullSurfaceZ\|TerrainWater…)"` | `NavLayerSelection` (21 in-edges; mask modifier bits 8–21 used: `NavLayerSelection.cs:28-71`), `VehicleParametersDto` (`MaxClimbDegrees` absent-safe precedent), `IWorldQuery.HullSurfaceZ` |
| grep the vehicle types (`NedTkbCatalog.cs`) | wheeled: technicals / pickup, HMMWV ×6, motorcycle, Jaguar AFV, Patriot truck + trailer, UGVs; tracked: M1, Leopard 2, T-72, T-62A, M67, Bradley, M109, bridge layers, bulldozer — ⛔ **no amphibious type** |
| grep `waterway\|stream` (import) | `WaterRules`: rivers / canals buffered, **streams and ditches dropped** (`AreaRules.cs:119-141`; DESIGN_Terrain_From_OSM F-5) |
| grep `Swim\|InTheWater\|MaySwim` | `PathRequests.InTheWaterNow` — a PERSON only (`PathRequests.cs:55-62`); `MoveToExecutor.MaySwimOf`; `CgfNodes` `Ford` flag (`:84, :328`) |
| design corpus: grep `-i "fording\|vehicle ford"` over `docs/` + `.dev/` | RULINGS R-3132, DECISIONS D3, Sparse §9 D3 / §16, the two seam NOTEs — ⛔ no earlier vehicle-ford design |

## 3. Diagrams

### 3.1 Classes — what exists, what changes, what is new

```mermaid
classDiagram
  class WaterCrossing {
    <<NEW - Fdp.Toolkits/Navigation, shared>>
    +BandTopM float[6]
    +BrookMaxWidthM 8
    +BrookMaxDepthM 0.75
    +IsBrook(world, body) bool
    +MaxDepth(world, body) float
    +AreaOf(depth, brook) int
    +BandOf(fordingDepthM, floats) int
    +Opens(area, band, mayEnter) bool
    +CostOf(area, band) float
    +SpeedCapMps(depth, fordingDepthM) float
  }
  class LocomotionDto {
    <<existing Gen.Locomotion, APPENDED>>
    Class
    +FordingDepthM
    +WaterSpeedMps
  }
  class Locomotion {
    <<existing component, APPENDED>>
    Class
    +FordingDepthM
    +WaterSpeedMps
  }
  class LocomotionTkbTranslator { <<existing>> stamps on every node }
  class BandWater { <<existing S-1>> ShoreBand · cells Water / Rim · Volumes }
  class VehicleWater { <<NEW - Recast>> Source(world) bed quads · Volumes(world) Layers=Vehicle }
  class RecastNavmeshBaker { <<existing>> InfantryExtra · +VehicleExtra }
  class NavDoorwaysVolume { <<existing Volume>> Area · +Layers }
  class NavLayerSelection { <<existing>> WaterModifier bit 21 · +FordShift 22..24 }
  class DoorAwareQueryFilter { <<existing>> WithWater · +WithFording(band) }
  class PathRequests { <<existing>> MaySwim rule 4 · +a vehicle in the water }
  class CarKinematicsSystem { <<existing>> CE-4695 step · +hull ford rule · +afloat }
  class HullFloat { <<existing NavalMotion.cs>> Place(world, sea, x, y, yaw, l, b, t) }
  class RoadGraphRouter { <<existing>> +water edges judged by WaterCrossing }
  class OuterBake { <<terrain B5 - other lane>> calls WaterCrossing }
  LocomotionTkbTranslator --> Locomotion
  LocomotionDto ..> LocomotionTkbTranslator
  VehicleWater ..> BandWater : the same cells
  VehicleWater ..> WaterCrossing : AreaOf, IsBrook
  RecastNavmeshBaker --> VehicleWater : VehicleExtra + volumes
  VehicleWater --> NavDoorwaysVolume
  NavLayerSelection ..> Locomotion : FordingDepthM
  NavLayerSelection ..> WaterCrossing : BandOf
  DoorAwareQueryFilter ..> WaterCrossing : Opens, CostOf
  CarKinematicsSystem ..> WaterCrossing : SpeedCapMps
  CarKinematicsSystem ..> Locomotion
  CarKinematicsSystem ..> HullFloat : afloat
  RoadGraphRouter ..> WaterCrossing
  OuterBake ..> WaterCrossing
```

*What the picture shows that prose hid: ONE new class carries the whole rule, and every reader — two bakes on two lanes, the filter, the step and the
road router — points at it; everything else is an APPENDED field or an existing class reused. The capability rides `Locomotion` (on every node), never
`VehicleParams`.*

### 3.2 Sequence — a truck ordered across a ford; a tank at a brook without an order

```mermaid
sequenceDiagram
  participant B as Brain (MoveToLocation ford)
  participant PR as PathRequests
  participant NLS as NavLayerSelection
  participant S as PathfindingSolverSystem
  participant F as DoorAwareQueryFilter
  participant K as CarKinematicsSystem
  B->>PR: intent.MaySwim = 1 (ford order)
  PR->>NLS: For(entity)
  NLS-->>PR: Vehicle + band 5 (FordingDepthM 1.2) + woods bits
  PR->>S: request (mask, MaySwim)
  S->>F: filter for (band 5, water open)
  F-->>S: ford bands 16..20 open, priced x2 / x4
  S->>S: path, legs marked Water (WaterLegs)
  S-->>K: trajectory with Surface marks
  loop each step
    K->>K: dry to water on a Water leg, depth 0.6 <= 1.2: taken
    K->>K: speed <= 4 m/s (0.6 <= half of 1.2)
  end
  Note over B,K: a tank with NO order at a brook: MaySwim 0, band 4, brook bands 23..25 open by band alone, step taken (brook)
  Note over B,K: a car at the same brook: band 1, the brook 0.4 m deep is band 2: closed, it plans round
```

*What the sequence shows: the order travels as the existing `MaySwim` bit and the capability as mask bits — the solver, the filter and the step each
read what they already read; the brook case differs from the ford case only inside `WaterCrossing.Opens`.*

### 3.3 Modules — who registers each piece, and who calls it each frame

```mermaid
graph TD
  LOAD[load / obstacle bake: TerrainResidency.StepLanding] -->|once per bake| RNF[RecastNavmeshFactory.BakeMeshes]
  RNF -->|InfantryExtra| INF[Infantry layer: band SURFACE, areas 9-14]
  RNF -->|NEW VehicleExtra: band BED| VEH[Vehicle layer: areas 16-25]
  TER[terrain B5 outer bake - other lane] -.->|calls the same rule| WC[WaterCrossing]
  RNF --> WC
  BR[Brain / executors - any node] -->|each move| PR[PathRequests.Build]
  PR --> NLS[NavLayerSelection.For: band bits]
  NSM[NavigationSolverModule] -->|every frame, requests| PS[PathfindingSolverSystem]
  PS -->|query| FIL[DoorAwareQueryFilter per mask - cached]
  FIL --> WC
  GKM[GroundKinematicsModule - Muscle node] -->|every frame, per entity, parallel| CK[CarKinematicsSystem]
  CK --> WC
  CK -->|afloat amphibian| HF[HullFloat.Place]
  NMM[NavalMotionModule] -.->|NEVER for an amphibian| NAV[NavalMotionModel]
  MMT[MotionModelTable: Amphibious row] -.->|today throws - becomes null| CK
  classDef new fill:#dfd,stroke:#090
  classDef dead fill:#fdd,stroke:#c00
  WC:::new
  VEH:::new
  NAV:::dead
```

*What the picture shows that prose hid: the bake runs only on a load or an obstacle bake (never per frame); per frame only the solver (on request)
and the ground module's step touch the rule. The red edge is deliberate — `NavalMotionModel` never moves an amphibian (VW-10), so no second
planner races the ground one; and today the `Amphibious` row THROWS (`IMotionModel.cs:96-99`), so no amphibian can exist until A-1.*

## 4. The design values — set from realism, not from today's scenarios

**① The brook** — 8 m wide, 0.75 m deep: a creek a section crosses on foot and a 4 × 4 drives through without engineers; past either, military
practice treats it as a gap (reconnaissance, an order). Width as `2·A / P` (a 6 m × 2 km stream reads 6.0; a 10 m river 9.95; a pond 8 × 8 m reads 4 —
a shallow pond counts, fine). The depth is the body's deepest wet cell (`MaxDepth`, memoised per surfaces + height grid, as `BandWater.Carved`).
⚠ A brook narrower than two height-grid cells is not in the mesh at all (cells are cut by centre, `TerrainWorldMesh.cs:214-228`; a grid cell is the
height grid's, 1 m on imported terrains) — it stays ground, drivable by all; V-0 measures coast's.

**② The areas** (ids 16–25; free today: 2–15 used, 63 ground — `NavDoorways.cs:19-206`)

| id | area | top (m) |
|---|---|---|
| 16–21 | `Ford1` … `Ford6` | 0.3 · 0.5 · 0.75 · 1.0 · 1.2 · 1.5 |
| 22 | `DeepWater` | > 1.5 — floaters only |
| 23–25 | `Brook1` … `Brook3` | 0.3 · 0.5 · 0.75 |

A Rim cell (bed at or above the level — the dry rim, a road ford's kept posts) is band 1 of its kind.

**③ The types we ship** (unprepared fording, public figures, rounded down to a band top by `BandOf`; ⏳ values to confirm — VW-4 in DECISIONS)

| type | FordingDepthM | band | | type | FordingDepthM | band |
|---|---|---|---|---|---|---|
| motorcycle, SUMO car, UGVs | 0.3 | 1 | | M1, Leopard 2, T-72, M67 | 1.2 | 5 |
| Toyota pickup, technicals | 0.7 | 2 | | T-62A | 1.4 | 5 |
| HMMWV (all six) | 0.76 | 3 | | Bradley, M109 | 1.07 | 4 |
| Jaguar AFV, Patriot truck | 1.2 | 5 | | bulldozer, bridge layers | 1.0 / 1.2 | 4 / 5 |
| **AAV7A1 (new, A-1)** | float 1.1, water 3.6 m/s | 7 | | Patriot trailer | towed — its truck's | — |

**④ Speeds and prices** — ford ≤ 4 m/s up to half the type's depth, ≤ 2 m/s deeper (a bow wave swamps the engine above ~8 km/h in deep fording);
afloat ≤ `WaterSpeedMps`. Prices against a reference 8 m/s: ×2, ×4, ×3 afloat.

## 5. The amphibian — the regime switch

```mermaid
stateDiagram-v2
  [*] --> OnLand
  OnLand --> Fording: step into water on its path (always open to a floater)
  Fording --> Afloat: depth > float depth (1.1 m)
  Afloat --> Fording: depth <= float depth (the bank rises)
  Fording --> OnLand: out of the water polygon
  Afloat --> Afloat: z, pitch, roll = HullFloat.Place, speed <= WaterSpeedMps
```

*What it shows: the regime is a pure function of the depth under the hull each step (MD-F's "by the surface below") — no state kept, nothing to
replicate, the same answer on every node and in replay; the two edges at the float depth meet at the same z (surface − float depth = bed).*

## 6. Claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the vehicle layer has no water today | ✅ `RecastNavmeshBaker.cs:155-160` (`InfantryExtra`, "vehicles never see it"), `RecastNavmeshFactory.cs:232-233` | ✅ Swimmers R3 |
| the band's cells and their bed are computed already (Water / Rim) | ✅ `BandWater.cs:158-200` (`CellOf`, `RimVolume`), `TerrainWater.BedAt` | ✅ Swimmers §1a R1 |
| area volumes are shared by every layer of one bake (so the vehicle's need a layer mask) | ✅ `RecastNavmeshBaker.cs:337-366, 491-506` (one volume list per tile) | ⛔ searched, none found |
| the mask's modifier bits reach the filter on every request path, bits 22–31 free | ✅ `NavLayerSelection.cs:28-88`, `NavLayerMask.cs:10-23` | ✅ CE-4624 MR-4 (the side bits "with no new parameter") |
| per-mask filters are cached, 0 B per query | ✅ `DotRecastNavmeshProvider.cs:164-178` (woods-factor cache) | ✅ R-220 |
| `Locomotion` is stamped on every node; `VehicleParams` may be absent where a request is built | ✅ `LocomotionTkbTranslator.cs:9-21`, `NavLayerSelection.cs:96-99` (CE-3730) | ✅ Motion_Domains MD-A |
| no TKB type has a fording depth; none is amphibious | ✅ grep 0; `NedTkbBuilder.cs:190-195` maps every mobility to Wheeled / Tracked / Pedestrian | ✅ Water_And_Boats NV-14 ("amphibious vehicles later") |
| the hull step refuses any step into a water polygon | ✅ `CarKinematicsSystem.cs:1634-1655` (`ordered` only for a person) | ✅ Bridge_Laying Q-3 (no water model) — retired by NV-1 for men, by VW-9 for hulls |
| the boat's placement is reusable without the boat's planner | ✅ `NavalMotion.cs:18-48` (`HullFloat.Place`, static), planner separate `:478-510` | ✅ MD-F |
| an amphibian cannot exist today | ✅ `IMotionModel.cs:96-99` throws for `Amphibious` | ✅ MD-H |
| streams are not water | ✅ `AreaRules.cs:119-141` | ✅ Terrain_From_OSM F-5 |
| the road graph routes over a road ford | ⛔ **assumed** from `RoutePlanner` planning road legs on the graph (Sparse §16 cites `RoutePlanner.cs:140-155`) — ⭐ not load-bearing for VW-1…VW-12; V-6 measures it first | ⛔ searched, none found |
| a vehicle's z in water is the bed | ✅ `CarKinematicsSystem.cs:1547-1549` (`HullSurfaceZ` for a hull) | ✅ Water_And_Boats §3a (the bed IS the ground) |
| the bed's banks are inside the vehicle bake's 20° / 0.3 m where the water is gentle | ⛔ **not measured** — river 1 : 3 ≈ 18°, sea 1 : 40, a bank post 1 : 1 (`Water_And_Boats §3a`); ⭐ V-0 measures it BEFORE V-2 (if coast's ford is not reachable, V-2 does not start) | ✅ §5l ("a steep bank is cut by the bake's slope limit") |
| the proven solution for this class is per-agent areas + a filter; we adopt it, reject NRMM's bank / current terms (no data) | §2 | §2 |

## 7. Rejected — one line each

- **Ford LINKS on the fine mesh** (terrain's `Ford = 64` shape) — a river is fordable along a reach; a link carries no per-vehicle depth.
- **The water SURFACE as the vehicle's geometry** — wheels are on the bed; the surface would make every bank a 0.3 m+ step (S-2 measured coast's beach edge at 0.4 m).
- **Reusing the infantry's ShallowArea / WadeArea / SwimArea on the vehicle layer** — two bands (0.5 / 1.2) cannot tell a pickup (0.7) from a HMMWV (0.76) from a tank (1.2).
- **A separate permission bit for vehicles** — two bits for one meaning ("may enter water"); `MaySwim` already replicates and travels.
- **Fording depth on `VehicleParams`** — absent on the node that builds a split cluster's request (CE-3730).
- **A new `Amphibious` layer** (§5l) — a second full bake of the same ground (VW-11).
- **Running `NavalMotionModel` for an amphibian afloat** — its own planner on the Naval layer: two plans for one body.
- **A brook by `kind` only** — an authored narrow shallow "river" would need an order; geometry decides.

## 8. What is NOT modelled (v1)

Deep fording kits and snorkels (a T-72's 5 m) · river current and drift (NV-14) · bank traction, mud, the bottom's strength · a stalled or flooded
engine, water inside the hull, the crew bailing out — a hull simply never steps deeper than its depth; one PUT there (spawned, a sinking deck) is held
where it is and may drive out · an amphibian's preparation time (trim vane, bilge pumps) · minefields under a ford (the water's id wins on the vehicle
layer; filed with V-2) · waves slowing a swimmer vehicle (it rides them by `HullFloat`, its speed is flat).

## 8a. Determinism, parallel, replay, wire, hot path

| | |
|---|---|
| determinism | the bake is a pure function of the terrain (the band's precedent); `IsBrook` / `MaxDepth` memoised per (surfaces, height grid); the regime switch is a pure function of the depth — the same on every node |
| parallel (§18.5–§18.8) | the step reads only the immutable terrain and its own components; no cross-entity write; filters are per-mask shared + per-thread working copies (R-220). Rails run with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`; `stepped-hash.py --threads 1,4,8` on `vf-truck-ford-ordered` and `am-river-swim` |
| replay | nothing new is recorded: the capability is TKB-derived; ⚠ `Locomotion` grows two floats — V-1 checks whether it is recorded (its `DataPolicy` is `NoScenario`) and, if so, marks it `NoReplay` (it is rebuilt from TKB) or proves an old recording still loads |
| wire | ⭐ none — the band rides the existing mask field of `PathfindingRequestEvent` / its DDS descriptor; the `Water` leg mark already rides `DdsPathResult.Surfaces` |
| hot path | the step adds one `TerrainWater.DepthAt` (allocation-free, already called for swimmers) and a table read; the filter's test is two integer compares. Rails: `GC.GetAllocatedBytesForCurrentThread()` == 0 over a steady fording frame and a warm query |

## 9. Tasks *(ids allocated when built; V-0 FIRST)*

| # | lane | what | success — rails (each red-proved by a compiling mutation) |
|---|---|---|---|
| **V-0** | backend | MEASURE (scratch, no production change): bake coast's vehicle layer with the band's BED appended; where can it enter and leave the river / the beach; tiles and bake time added; coast's grid cell; Stechovice the same | a verdict here with numbers: coast's ford (y −120…−90, 0.6 m) reachable from both banks ⇒ V-2 goes; if not, a revision before any code |
| **V-1** | backend | `Gen.Locomotion` `FordingDepthM` + `WaterSpeedMps`, the `Locomotion` fields, the translator, §4 ③'s values in `NedTkbCatalog`; the replay check | the class defaults when unauthored; a HMMWV reads 0.76 on a node with no `VehicleParams`; an old recording loads |
| **V-2** | backend | `WaterCrossing` (shared) · `VehicleWater` (bed quads + volumes, `Layers = Vehicle`) · `Volume.Layers` · `RecastNavmeshBaker.VehicleExtra` · areas after the minefields | a 2-band river: polys 16/17 where 0.3 / 0.5; a brook's polys 23+; the infantry layer's tile keys unchanged outside the band; a non-carved body stays cut |
| **V-3** | backend | `NavLayerSelection` band bits 22–24 · `DoorAwareQueryFilter.WithFording` (PassFilter + GetCost) · the provider's cache axis · `PathRequests` ④ for a vehicle in the water | an unordered truck: no path across the ford river, a path across the brook; ordered: through the ford; HMMWV ordered to the deep reach: through the shallow ford instead; EQS / placement never open vehicle water; 0 B per warm query |
| **V-4** | backend | the hull step (VW-9): Water-leg / brook pass, depth ≤ fording, speed caps, never deeper | a truck steps in on a Water leg, holds at a 1.4 m edge; its speed ≤ 2 m/s at 0.9 m; 0 B per steady frame; read-check clean |
| **V-5** | terrain | VW-7a: streams as water (`stream`, 3 m, 1 : 3, 0.5 m) + a brook on coast (5 m wide, 0.4 m, crossing the west tertiary road under a small bridge) | (terrain's rails) the brook imports, `IsBrook` true, the river false |
| **V-6** | backend | VW-13: measure the road graph at a road ford, then judge its water edges by `WaterCrossing` (per the user's answer) | an unordered car on a road ford river: routed round; a tank on a road ford: per the answer |
| **V-7** | terrain | B5 ⑥ / Z-D8 call `WaterCrossing` (NOTE_Backend_To_Terrain_Ford_Rule) | (terrain's) the outer mesh fords the same reach the fine one does |
| **A-1** | backend | the first amphibious type, **AAV7A1** (Amphibious, tracked feel, float 1.1 m, 3.6 m/s, beam 3.3 m); `MotionModelTable` row → null; `NavLayerSelection`: band 7 (+ tracked modifier) | it spawns and drives on land; its path crosses the deep reach in ONE query, entering and leaving at gentle banks |
| **A-2** | backend | the afloat regime (VW-10, §5): `HullFloat` z / pitch / roll, `WaterSpeedMps`, continuous at the float depth | it floats at the surface with sea state 0 (z = level − float depth ± 0.05); no z jump > 0.1 m at the switch; 0 B per frame |
| **A-3** | backend | at sea (VW-12) — after S-5 and terrain's B1 (`WaterRoute`) | from 1 km out, to the band entry, then on the mesh — no oscillation at the band |
| **A-4** | backend | from a ship to the beach — after A-3 and Vehicles_With_Decks' ramp (CE-3753 shape) | it drives off the ramp into the water, floats, swims, climbs the beach |

**Feature scenarios** — each written with its `expect` rows BEFORE it is built (R-4277); R = realism (strict, R-3130), F = feature. All on `coast`
(the river: 30 m, its ford 0.6 m at y −120…−90, the deep reach 3 m; the scenario bridge at y 730 of `nv-unordered-no-swim`). ⚠ = a cue to add.

| scenario | task | F | R |
|---|---|---|---|
| `vf-truck-ford-ordered` — a Patriot truck, MoveToLocation `ford`, west → east across the ford | V-4 | `near` east point within 15 m, `before` 120 | `never` `land is water` `for` 40 (it never lingers in the river) · ⚠ `never` `land is water` `deeper` 1.2 (the cue gains a depth) |
| `vf-convoy-takes-bridge` — three trucks, a mission plan (no ford order), the ford nearer than the bridge | V-3 | all `near` the objective, `before` 240 | `never` `land is water` (who `*Truck`) |
| `vf-tank-brook-car-round` — a T-72 and a Toyota pickup, both unordered, across coast's brook (V-5) | V-3, V-4, V-5 | both `near` the far point; the tank `before` a time only the straight line allows | `never` `land is water` (who the pickup) |
| `vf-hmmwv-too-deep` — a HMMWV ordered to ford, its straight line over the deep reach | V-3 | `near` the far bank | ⚠ `never` `land is water` `deeper` 0.75 |
| `am-river-swim` — an AAV7 across the deep reach | A-2 | `near` the far bank; `land is water` `for` 10 (it swam) | `never` `field` `NavigationStatus` stuck in the water 20 s (⚠ a `still` + `land` pair) · never up the rocky shore |
| `am-ship-to-beach` — two AAV7s off a ship's ramp 1 km out | A-4 | all `land is dry` `atEnd`, `near` the beach | never through a hull; never aground for 10 s |
| ⭐ regressions kept | — | `nv-unordered-no-swim`, `nv-archipelago`, the `bl-*` bridge-laying scenarios | their rows unchanged (an unordered vehicle never fords a river) |

## 10. Questions for the user *(also in DECISIONS_Backend.md, newest on top)*

| # | question | ⭐ lean | what changes the lean |
|---|---|---|---|
| **VW-6a** | an AMPHIBIAN in deep water — without an order? | **yes**: swimming is what it is built for; the price (×3) makes a near bridge win | if an amphibious convoy should keep to bridges unless ordered — then deep water joins the ford rule |
| **VW-13** | a ROAD ford (a road built through the water) — without an order? | **yes, as a brook** (open to a type deep enough): it is the road's own crossing | if every water crossing should stay an order — then the road graph closes them |
| **VW-4** | the fording depths of §4 ③ | **as listed** (public unprepared figures, rounded down) | any type you know differently |
