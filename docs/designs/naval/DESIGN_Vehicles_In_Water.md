<!--STATUS
state: LIVE
updated: 2026-12-24 (V-0 MEASURED — CE-3839: the plan does NOT work as written on coast; §12) · 2026-12-24 (revision 2 — the independent review's 13 findings resolved in place, §11) · 2026-12-24 (first version — backend; CE-3837 vehicle fording + CE-3815 amphibians, one design; R-3132)
build-state: (V-0 resolved §13, `2026-12-24`) ⛔ HELD AT V-0 (CE-3839, §12) — coast's river banks are cut 1 : 1 by the importer (`WaterBedCarver.BankSlope`), so NO bank joins the land to the bed on the vehicle layer except the beach / estuary; V-2 does not start until the bank question (DECISIONS_Backend CE-3839) is answered. Before: READY-TO-BUILD — all 13 review findings resolved (§11); tasks in §9 (ids allocated when built), V-0 (a measurement) FIRST and it gates V-2; three questions for the user in DECISIONS_Backend.md (VW-6a, VW-13, VW-4 values) — the design proceeds on the leans
current-answer: ⭐ §12 (V-0's verdict — read FIRST) · §1 (the rules VW-1…VW-14) · §3 (the diagrams) · §4 (the design values) · §9 (the tasks and their scenarios) · §11 (the review, resolved)
stale-below: nothing
known-rot: none
known-conflict: ../motion-models/DESIGN_Motion_Domains.md §5l proposes a SEPARATE `NavLayerMask.Amphibious` layer — ⭐ SUPERSEDED by VW-11 here; §5l is marked so.
  · DESIGN_Swimmers_On_The_Navmesh.md R3 "the vehicle layer has no water" — ⭐ SUPERSEDED for the vehicle layer by VW-2 (the infantry rules are unchanged).
  · ../terrain/DESIGN_Sparse_Terrain_Build.md (terrain's branch) §16 plans fords on the OUTER mesh as a gated LINK family `Ford = 64`; this design offers the SAME areas instead (VW-1) — terrain decides, NOTE_Backend_To_Terrain_Ford_Rule.md
related-designs:
  - DESIGN_Swimmers_On_The_Navmesh.md — OWNS the shore band (`BandWater`, `BandM` 300 m), `MaySwim` / `WaterModifier`, the `Water` waypoint mark, the walker's entry rule and S-5 (open sea); THIS design reuses all of them for vehicles and adds the vehicle layer's water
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
| **VW-1** | ⭐ **ONE rule, `WaterCrossing`** (new, `Fdp.Toolkits/Navigation/` — the shared assembly terrain's bakes also reference): the area of a water cell (`AreaOf(depth, brook)`), whether a POINT is vehicle water (`IsWaterCell` — the bake's own cell test, VW-14), a type's band (`BandOf`), the open test (`Opens`) and the price (`CostOf`) — read by the fine vehicle bake, terrain's coarse bake (Z-D8 / B5 ⑥), the query filter, the solver, the road router and the vehicle's step | 🔒 *"shared and unified"*: a river must be fordable at the same places on the fine and the coarse mesh, and the planner and the step must agree on what is water — BY CONSTRUCTION, not by copies |
| **VW-2** | **the vehicle layer gets the BED of the shore band's carved water** as a second source (`VehicleExtra`, beside `InfantryExtra`): the ground's own quads at the bed's heights in every band cell whose body is carved (`BandWater`'s cells: Water AND Rim) — ⛔ never the water SURFACE (that is the man's: he swims at it). ⚠ A body with NO carved bed (water drawn on flat ground — test worlds, uncarved imports) stays CUT on the vehicle layer too: impassable even to an amphibian (as it is to a swimmer) | a fording vehicle's wheels are ON the bed; the carved bed is already the ground (Water_And_Boats §3a), so bank → bed is continuous and the bake's 20° / 0.3 m cut the steep banks for free. Same cells and same depth field as the infantry band ⇒ the same places |
| **VW-3** | **areas by depth, on the vehicle layer only**: six ford bands (tops 0.3 · 0.5 · 0.75 · 1.0 · 1.2 · 1.5 m), one DEEP area (> 1.5 m), three BROOK bands — ids 16–25, and their **minefield composites 26–35** (§4 ②). ⭐ **`Volume.Layers`** (new; **0 = every layer**, today's behaviour): `BandWater.Volumes` / `RimVolume` are tagged **Infantry**; the vehicle's own volumes (`VehicleWater.Volumes`, ONE per cell over that cell's bed: bed − 0.3 … max(bed, level) + 0.5, so a rim higher than level + 0.5 is still covered) are tagged **Vehicle**. The baker files volumes per layer: a tile's per-layer volume list, its per-layer geometry provider (⛔ no longer one provider shared by both layers when infantry has no extra triangles, `RecastNavmeshBaker.cs:541-546`) and its per-layer hash. ⭐ Stamped **BEFORE the minefields**, which clip against them into composites (the `MinefieldOver` precedent, `NavDoorways.cs:229`) | the infantry's three bands (0.5 / 1.2) are a man's depths and stay as built; a vehicle's fording depths cluster at 0.3–1.5 m (§4 ③); a mined ford must stay in `MinefieldPolyMap` (keyed on `IsMinefield(area)`, `NavDoorways.cs:183, :434`) |
| **VW-4** | **the capability is TKB data on `Gen.Locomotion`** (*how it moves*): `FordingDepthM` (0 = not authored ⇒ the class default: Wheeled 0.3, Tracked 1.0, Amphibious = its float depth 1.1), `WaterSpeedMps` (an amphibian afloat; 0 ⇒ 2.0) and **`Tracks`** (a byte: the running gear is tracks — true for Tracked, authored for an amphibian; VW-11a). Stamped onto the `Locomotion` component by `LocomotionTkbTranslator` **on every node** | ⛔ not `VehicleParams`: on a split cluster the path request is built on a node with no `VehicleParams` (CE-3730) — `Locomotion` is there. The `MaxClimbDegrees` precedent (absent-safe, class default) |
| **VW-5** | **the request carries the band in the mask**: bits 22–24 = the type's band (0 none · 1…6 · **7 floats**), set in **`NavLayerSelection.For`** from `Locomotion` — beside the ladder and side bits, **⛔ not inside `ForMover`'s `VehicleParams` branch** (absent on the split node). The ORDER is the existing `WaterModifier` / `MaySwim` (S-1's MoveToLocation `ford` flag), plus ④ *a vehicle IN the water now* (`PathRequests.InTheWaterNow` grows a vehicle arm: `WaterCrossing.IsWaterCell` under it, on the bed). ⭐ `MaySwimOf` rule ③ (*goal in water ⇒ may swim*) becomes **people and floaters only** — a truck's mis-placed goal never opens a ford | the mask already travels everywhere a route is asked (`NavLayerSelection.cs:85-88`) ⇒ **no wire change**; one permission bit, two readers |
| **VW-5a** | ⭐ **the SOLVER lets the order through for vehicles**: `planMask` adds `WaterModifier` when `req.MaySwim` AND (`IsPerson(mask)` OR the mask carries band bits) (`PathfindingSolverSystem.cs:266`); `InBand` asks the layer the mask names (a vehicle: its band's water open — `WithFording(7)` probe) instead of returning false for a non-person (`:384`); the END splice (`:288`) stays person-only (a vehicle never drives to a bank to "swim in") | 📐 today a vehicle's `MaySwim` is dropped at `:266` — the ford order would never reach the filter |
| **VW-6** | **the open rule**: a FORD band opens when its top ≤ the type's depth AND the move may enter water; a BROOK band opens when its top ≤ the type's depth — **no order needed**; DEEP opens only to a floater — ⏳ **VW-6a (user): with or without an order?** lean **without** (§10) | R-3132 verbatim |
| **VW-6b** | ⭐ **closed by default**: `NavDoorways.IsVehicleWater(16…35)`; the BASE `PassFilter` closes it unless the filter was made `WithFording(band)` (then `WaterCrossing.Opens`); `WaterCostFactor` stays the infantry's (9–14), the vehicle price is `WaterCrossing.CostOf` inside the fording filter. ⇒ EQS (`NavmeshReachableTest`), placement, cover, `CornerRounding` and the default filter never enter vehicle water | 📐 `IsWater` covers 9–14 only (`NavDoorways.cs:209`) — without this, areas 16–25 would be OPEN to every default query |
| **VW-6c** | ⭐ **the provider's filter cache is keyed on the COMPOSED mask**: (link families × water × band × tracked × woods factor) → one shared filter + one per-thread working copy, built lock-free on first ask (`Interlocked.CompareExchange`, the woods-factor shape) | 📐 `FilterFor` (`DotRecastNavmeshProvider.cs:138-157`) returns the link/water filter whenever links ≠ 0, built from the plain wheeled `Filter` — it would drop the woods factor and the tracked modifier the moment a vehicle's band or order is added |
| **VW-7** | ⭐ **AS BUILT `2026-12-24` (CE-3844, coordinator): a BROOK is a body of kind `stream` (terrain's stream import, CE-5105 — `WaterCrossing.StreamKind` until `WaterBed.Stream` lands here) no deeper than 0.75 m; the geometric test below is the FALLBACK for a body with NO kind (old terrains), its width measured over the reach group's UNION outline (a shared edge is inside the river: ten 10 × 20 m reaches read 10 m, not 6.7).** Before: **a BROOK** is a water body narrower than **8 m** and no deeper than **0.75 m** — design values from realism (§4 ①), ONE geometric test whatever the kind. ⭐ **Computed ONCE AT LOAD** into an immutable per-body table (`WaterBodies`, built with the terrain's water, beside `TerrainWater.Of`): the width is `2·ΣA / ΣP` over the body's **REACH GROUP** (the bodies of one kind whose polygons touch within 1 m — a river split into reaches is measured whole), the depth the group's deepest wet cell. ⛔ Never memoised lazily in the step or mid-query | a creek crossed without a reconnaissance; deeper or wider is a river and wants an order. "No lazy index mid-tick" (CLAUDE.md parallel rules, D-26) |
| **VW-7a** | streams become water: OSM `waterway=stream` lines buffered by `width` (else 3 m), kind `stream`, bed default 1 : 3, max 0.5 m — **terrain's import** (F-5 today: *"streams as no water"*); coast gets one authored brook | 📐 today NO terrain holds a brook (`AreaRules.cs:119-141`) |
| **VW-8** | **the price** — derived from speeds, every factor ≥ 1 (the heuristic stays admissible, Swimmers §4 ③): ×2 up to half the type's depth, ×4 deeper, ×3 afloat (a reference 8 m/s against VW-9's speeds) | the per-area pricing that already prices woods per mover |
| **VW-9** | **the step** — CE-4695 (`CarKinematicsSystem.cs:1634-1655`) extended to hulls, in TWO tests: ① **ENTRY** (dry → water, as today): taken when its leg is marked `Water` or the cell is brook water, AND depth there ≤ its fording depth (a floater: always); ② ⭐ **EVERY step inside the water**: `depth(next) ≤ max(fordingDepth, depth(here))` (a floater: no limit) — a vehicle placed too deep may go shallower, never deeper. Speed in water ≤ **4 m/s** up to half its depth, **2 m/s** deeper. ⭐ "Water" here is `WaterCrossing.IsWaterCell` (VW-14), never the bare polygon | 📐 today's rule tests only the entry step (`water.Contains(pos2D) && !water.Contains(from)`, `:1645`); inside the polygon nothing stops a deeper step |
| **VW-10** | **the amphibian MOVES in `CarKinematicsSystem`** (the ground path follower); where the water is deeper than its float depth it is AFLOAT: `HullFloat.Place` gives the WATERLINE z, pitch, roll (`NavalMotion.cs:18-30`) ⇒ the body's z = waterline − float depth; speed ≤ `WaterSpeedMps`; shallower it drives on the bed — continuous at the float depth (level − float depth = bed). `MotionModelTable`'s `Amphibious` row becomes null (*ground*) for consistency | MD-F as decided, composed by calling the boat's placement — ⛔ not by running `NavalMotionModel` (its own planner, the Naval layer: two plans for one body). ⚠ The row is only read by `NavalMotionSystem:434` / `AirMotionSystem:66` after a domain filter, so an `Amphibious` type is ALREADY moved by CarKinematics today (no throw) — the real A-1 cost is VW-11a |
| **VW-11** | **an amphibian plans on the VEHICLE layer** with band 7, plus the tracked modifier when `Locomotion.Tracks` — ⛔ no `Amphibious` layer | ⭐ supersedes §5l: once the vehicle layer holds the band's water, the separate layer is a second full bake of the same ground |
| **VW-11a** | ⭐ **"tracked feel" is a FACT, not a class**: one helper `Locomotions.HasTracks(view, e)` (= class Tracked, or `Locomotion.Tracks`) replaces the `== LocomotionClass.Tracked` tests where they mean *running gear*; the `Wheeled or Tracked` lists that mean *a ground vehicle* gain `Amphibious` (some already have it). The sites, measured (§9 A-1) | 📐 ~12 sites test the class (`PossessionStation.cs:1783`, `FollowCameraDriver.cs:204`, `SoundSources.cs:626`, `SoundEmissionSystem.cs:195`, `CarKinematicsSystem.cs:326` woods cap, `NavLayerSelection.cs:140`, `FrameContacts.cs:186`, `ContactBreach.cs:223`, `StochasticUnitFill.cs:137`, `DirectorDrafts.cs:40`, `PlayableBirth.cs:26`); `TerrainMobility` has no amphibious value (`SimVehicleDef.cs:3`, `NedTkbBuilder.cs:190-195`) |
| **VW-12** | **out at sea** (beyond the band) an amphibian is S-5's case: the solver answers a start outside the band (the vehicle-aware `InBand`, VW-5a) with the `OpenSea` entry; its open-sea leg by terrain's `WaterRoute` with ⭐ a new **`NavalClasses.Amphibian`** entry (draught = 1.1 m, clearance = 1.7 m — the AAV7's float depth and half-beam), passed as S-5 passes `Swimmer` | one open-sea rule for swimmers, boats and amphibians; `WaterRoute.Plan` takes a class constant today (Swimmers §8.2 ⑩) |
| **VW-13** | **a road through water** (the importer keeps a road's posts as a ford) is judged by the SAME rule on the road graph: an edge whose samples meet `IsWaterCell` is closed unless VW-6 opens it for this mover — ⏳ **user: a ROAD ford without an order?** lean **yes, as a brook** (§10). ⭐ **V-6 is a PREREQUISITE of V-4** | 📐 `WaterLegs` marks road-graph legs too (`PathfindingSolverSystem.cs:323`) and `RoadGraphRouter` knows no water ⇒ V-4 alone would let an unordered truck drive into a road ford |
| **VW-14** | ⭐ **ONE water predicate for the planner and the step**: `WaterCrossing.IsWaterCell(world, p)` = the GROUND CELL under `p` has its centre in a carved water body inside the band — exactly the cell the bake cut and refilled. A brook narrower than ~2 grid cells has no such cell: it is plain ground to the mesh AND to the step (drivable by all) — ⛔ never "ground to the planner, water to the step" | 📐 the step tests the polygon (`CarKinematicsSystem.cs:1645`) while the mesh cuts by cell centre (`TerrainWorldMesh.cs:214-228`) — a car routed over a narrow brook would be held at its edge for ever |

⭐ **Who may enter water, in one line (vehicles):** a brook its depth allows, always; a ford its depth allows, when ordered or already in it; deep
water, only a floater. ⛔ EQS, placement, cover and the default filter never open vehicle water (VW-6b).

## 2. The proven solution, and what we take of it

| proven solution for this problem class | adopt / adapt / reject — measured reason |
|---|---|
| Recast / Detour: one mesh per agent size, terrain kinds as AREAS, a query filter per agent type that includes / excludes / prices them | ⭐ ADOPT — woods, craters, minefields, trenches and the swimmers' water already work this way (`DoorAwareQueryFilter`, `NavDoorways.cs:756-799`); a ford is one more kind |
| Military mobility models (NRMM-class): a vehicle's FORDING DEPTH (unprepared) decides a water gap; wider / deeper gaps need a bridge or swimming capability | ⭐ ADOPT the parameter (VW-4) and the ordered-crossing doctrine (R-3132); ⛔ REJECT NRMM's bank / current / bottom-strength terms for v1 — no data for them in our terrains (§8) |
| Ford sites as discrete off-mesh LINKS (terrain's outer plan, `Ford = 64`) | ⛔ REJECT for the fine mesh — a river is fordable along a reach, not at a point; ⭐ a link's own AREA can carry the same rule (VW-1 offers terrain both) |
| A separate amphibious mesh (§5l) | ⛔ REJECT now (VW-11) — the vehicle mesh holds the same water once fords are built |

## 2a. INVENTORY *(`2026-12-24`)*

📐 `scripts/cbm.sh search_graph` — ⚠ the index predates today's S-1…S-6 commits (`BandWater`, `ShoreLinks`, `WaterLegs` are 0 nodes) ⇒ those rows are
**grep only**; `check_index_coverage` is not available through the CLI, so no absence claim here is exhaustive.

| query | found |
|---|---|
| `search_graph name_pattern ".*(Ford\|Wading\|Amphib\|Fording).*"` | `LocomotionClass.Amphibious` (enum value), `PlacementLayer.Amphibious`, §3 diagram nodes in Motion_Domains — ⛔ no fording type, field or system |
| `search_code "FordingDepth\|fording depth"` + grep `-i fording\|FordDepth` over C# | **0** — no TKB type carries a fording depth |
| `search_graph ".*Water.*" label Class` | `TerrainWater`, `WaterFallSystem`, `WaterField` (synth), `WaterRules` (OSM) — + grep: `BandWater`, `WaterSurface`, `WaterBed`, `WaterTileTriangles`, `HullFloat` |
| `search_graph "(NavLayerSelection\|VehicleParams\|VehicleClass\|HullSurfaceZ\|TerrainWater…)"` | `NavLayerSelection` (mask modifier bits 8–21 used), `VehicleParametersDto` (`MaxClimbDegrees` absent-safe precedent), `IWorldQuery.HullSurfaceZ` |
| grep `LocomotionClass.Tracked` (production) | the ~12 sites of VW-11a |
| grep the vehicle types (`NedTkbCatalog.cs`) | wheeled: technicals / pickup, HMMWV ×6, motorcycle, Jaguar AFV, Patriot truck + trailer, UGVs; tracked: M1, Leopard 2, T-72, T-62A, M67, Bradley, M109, bridge layers, bulldozer — ⛔ **no amphibious type** |
| grep `waterway\|stream` (import) | `WaterRules`: rivers / canals buffered, **streams and ditches dropped** |
| grep `MaySwim\|IsPerson\|InBand` in `PathfindingSolverSystem.cs` | `:266` the water bit for persons only · `:284-289` the bank splices · `:384` `InBand` person-only |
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
    +IsWaterCell(world, p) bool
    +AreaOf(depth, brook) int
    +BandOf(fordingDepthM, floats) int
    +Opens(area, band, mayEnter) bool
    +CostOf(area, band) float
    +SpeedCapMps(depth, fordingDepthM) float
  }
  class WaterBodies {
    <<NEW - immutable, built at load>>
    reach groups
    +IsBrook(body) bool
    +MaxDepth(body) float
  }
  class LocomotionDto {
    <<existing Gen.Locomotion, APPENDED>>
    Class
    +FordingDepthM
    +WaterSpeedMps
    +Tracks
  }
  class Locomotion {
    <<existing component, APPENDED>>
    Class
    +FordingDepthM
    +WaterSpeedMps
    +Tracks
  }
  class Locomotions { <<existing>> Of · +HasTracks }
  class LocomotionTkbTranslator { <<existing>> stamps on every node }
  class BandWater { <<existing S-1>> cells Water / Rim · Volumes now Layers=Infantry }
  class VehicleWater { <<NEW - Recast>> Source bed quads · Volumes per cell Layers=Vehicle }
  class RecastNavmeshBaker { <<existing>> InfantryExtra · +VehicleExtra · per-layer volumes, provider, hash }
  class NavDoorwaysVolume { <<existing Volume>> Area · +Layers 0 = all }
  class NavLayerSelection { <<existing>> WaterModifier 21 · +band bits 22..24 set in For }
  class DoorAwareQueryFilter { <<existing>> WithWater · +WithFording(band) · base closes 16..35 }
  class DotRecastNavmeshProvider { <<existing>> +FilterFor keyed on the composed mask }
  class PathfindingSolverSystem { <<existing>> +planMask for band masks · +InBand by layer }
  class PathRequests { <<existing>> MaySwim rule 4 · +a vehicle in the water }
  class CarKinematicsSystem { <<existing>> CE-4695 entry · +per-step depth · +afloat }
  class HullFloat { <<existing NavalMotion.cs>> Place - waterline z }
  class RoadGraphRouter { <<existing>> +water edges judged by WaterCrossing }
  class OuterBake { <<terrain B5 - other lane>> calls WaterCrossing }
  LocomotionTkbTranslator --> Locomotion
  LocomotionDto ..> LocomotionTkbTranslator
  WaterCrossing ..> WaterBodies : IsBrook
  VehicleWater ..> BandWater : the same cells
  VehicleWater ..> WaterCrossing : AreaOf
  RecastNavmeshBaker --> VehicleWater : VehicleExtra + volumes
  VehicleWater --> NavDoorwaysVolume
  BandWater --> NavDoorwaysVolume
  NavLayerSelection ..> Locomotion : FordingDepthM, Tracks
  NavLayerSelection ..> WaterCrossing : BandOf
  DotRecastNavmeshProvider --> DoorAwareQueryFilter : one per composed key
  DoorAwareQueryFilter ..> WaterCrossing : Opens, CostOf
  PathfindingSolverSystem ..> DotRecastNavmeshProvider
  PathRequests ..> WaterCrossing : IsWaterCell
  CarKinematicsSystem ..> WaterCrossing : IsWaterCell, SpeedCapMps
  CarKinematicsSystem ..> Locomotion
  CarKinematicsSystem ..> HullFloat : afloat
  Locomotions ..> Locomotion
  RoadGraphRouter ..> WaterCrossing
  OuterBake ..> WaterCrossing
```

*What the picture shows that prose hid: ONE rule class and ONE load-time table carry the whole decision, and every reader — two bakes on two lanes,
the filter, the solver, the request builder, the step and the road router — points at them; the cell predicate is shared by the bake and the step,
so the planner and the mover cannot disagree about what is water. Everything else is an APPENDED field or an existing class amended.*

### 3.2 Sequence — a truck ordered across a ford; a tank at a brook without an order

```mermaid
sequenceDiagram
  participant B as Brain (MoveToLocation ford)
  participant PR as PathRequests
  participant NLS as NavLayerSelection.For
  participant S as PathfindingSolverSystem
  participant P as DotRecastNavmeshProvider
  participant F as DoorAwareQueryFilter
  participant K as CarKinematicsSystem
  B->>PR: intent.MaySwim = 1 (ford order)
  PR->>NLS: For(entity)
  NLS-->>PR: Vehicle + band 5 (Locomotion 1.2 m) + woods bits
  PR->>S: request (mask, MaySwim)
  S->>S: planMask += WaterModifier (band bits present)
  S->>P: FilterFor(doors, planMask)
  P-->>S: filter for key (water, band 5, woods)
  S->>F: query
  F-->>S: ford bands 16..20 open, priced x2 / x4
  S->>S: path, legs marked Water (WaterLegs)
  S-->>K: trajectory with Surface marks
  loop each step
    K->>K: entry: Water leg, depth 0.6 <= 1.2 - taken
    K->>K: inside: depth(next) <= max(1.2, depth(here))
    K->>K: speed <= 4 m/s
  end
  Note over B,K: a tank with NO order at a brook: MaySwim 0, band 4, brook bands open by band alone, the step passes (brook cell)
  Note over B,K: a car at the same brook: band 1, a 0.4 m brook is band 2: closed, it plans round
```

*What the sequence shows: the order travels as the existing `MaySwim` bit and the capability as mask bits; the solver must pass the bit for a
vehicle (VW-5a) and the provider must keep the band, the woods factor and the order in ONE filter (VW-6c) — the two places the first version missed.*

### 3.3 Modules — who registers each piece, and who calls it each frame

```mermaid
graph TD
  LOAD[load / obstacle bake: TerrainResidency.StepLanding] -->|once per load| WB[WaterBodies: brook flags, reach groups]
  LOAD -->|once per bake| RNF[RecastNavmeshFactory.BakeMeshes]
  RNF -->|InfantryExtra + volumes Layers=Infantry| INF[Infantry layer: band SURFACE, areas 9-14]
  RNF -->|NEW VehicleExtra + volumes Layers=Vehicle| VEH[Vehicle layer: areas 16-35]
  TER[terrain B5 outer bake - other lane] -.->|calls the same rule| WC[WaterCrossing]
  RNF --> WC
  WC --> WB
  BR[Brain / executors - any node] -->|each move| PR[PathRequests.Build]
  PR --> NLS[NavLayerSelection.For: band bits from Locomotion]
  NSM[NavigationSolverModule] -->|every frame, requests| PS[PathfindingSolverSystem]
  PS -->|query| FIL[DoorAwareQueryFilter per composed key - cached]
  PS -->|road legs| RGR[RoadGraphRouter: water edges]
  RGR --> WC
  FIL --> WC
  GKM[GroundKinematicsModule - Muscle node] -->|every frame, per entity, parallel| CK[CarKinematicsSystem]
  CK --> WC
  CK -->|afloat amphibian| HF[HullFloat.Place]
  NMM[NavalMotionModule] -.->|NEVER for an amphibian - domain filter| NAV[NavalMotionModel]
  classDef new fill:#dfd,stroke:#090
  classDef dead fill:#fdd,stroke:#c00
  WC:::new
  WB:::new
  VEH:::new
  NAV:::dead
```

*What the picture shows that prose hid: everything that COMPUTES (brook flags, areas) runs at load or bake, never per frame — the per-frame readers
(the solver on request, the parallel step) only read immutable tables, which is what the parallel rules require. The red edge is deliberate:
`NavalMotionModel` never moves an amphibian (its domain is Ground), so no second planner races the ground one.*

## 4. The design values — set from realism, not from today's scenarios

**① The brook** — 8 m wide, 0.75 m deep: a creek a section crosses on foot and a 4 × 4 drives through without engineers; past either, military
practice treats it as a gap (reconnaissance, an order). Width as `2·ΣA / ΣP` over the reach group (a 6 m × 2 km stream reads 6.0; a 10 m river
9.95 whether drawn as one polygon or ten reaches; a pond 8 × 8 m reads 4 — a shallow pond counts, fine). ⚠ A brook narrower than two height-grid
cells has no cut cell: by VW-14 it is ground to the mesh and to the step alike (drivable by all); V-0 measures coast's grid.

**② The areas** (free today: 2–15 used, 63 ground — `NavDoorways.cs:19-206`; the area field is 6 bits, ≤ 63)

| id | area | top (m) | | id | minefield composite |
|---|---|---|---|---|---|
| 16–21 | `Ford1` … `Ford6` | 0.3 · 0.7 · 0.76 · 1.0 · 1.2 · 1.4 *(CE-3865; was 0.3 · 0.5 · 0.75 · 1.0 · 1.2 · 1.5)* | | 26–31 | `MinefieldFord1…6` |
| 22 | `DeepWater` | > 1.4 — floaters only | | 32 | `MinefieldDeepWater` |
| 23–25 | `Brook1` … `Brook3` | 0.3 · 0.7 · 0.76 *(a brook is ≤ 0.75)* | | 33–35 | `MinefieldBrook1…3` |

A Rim cell (bed at or above the level — the dry rim, a road ford's kept posts) is band 1 of its kind. `IsMinefield` and `IsVehicleWater` both
answer for 26–35 (a mined ford is priced as a minefield AND opened as a ford).

⭐ **CE-3865 — the band tops are the fleet's own depths**, so a type crosses any water no deeper than its figure (only 1.07 m is rounded down, to 1.0). ⛔ With the old
tops (0.5, 0.75) a 0.7 m pickup was refused 0.6 m water.

**③ The types we ship** (unprepared fording, public figures, rounded down to a band top by `BandOf`; ⏳ values to confirm — VW-4 in DECISIONS)

| type | FordingDepthM | band | | type | FordingDepthM | band |
|---|---|---|---|---|---|---|
| motorcycle, SUMO car, UGVs | 0.3 | 1 | | M1, Leopard 2, T-72, M67 | 1.2 | 5 |
| Toyota pickup, technicals | 0.7 | 2 | | T-62A | 1.4 | 6 |
| HMMWV (all six) | 0.76 | 3 | | Bradley, M109 | 1.07 | 4 |
| Jaguar AFV, Patriot truck | 1.2 | 5 | | bulldozer, bridge layers | 1.0 / 1.2 | 4 / 5 |
| **AAV7A1 (new, A-1)** | float 1.1, water 3.6 m/s, `Tracks` | 7 | | Patriot trailer | towed — its truck's | — |

**④ Speeds and prices** — ford ≤ 4 m/s up to half the type's depth, ≤ 2 m/s deeper (a bow wave swamps the engine above ~8 km/h in deep fording);
afloat ≤ `WaterSpeedMps`. Prices against a reference 8 m/s: ×2, ×4, ×3 afloat.

## 5. The amphibian — the regime switch

```mermaid
stateDiagram-v2
  [*] --> OnLand
  OnLand --> Fording: step into a water cell on its path
  Fording --> Afloat: depth > float depth (1.1 m)
  Afloat --> Fording: depth <= float depth (the bank rises)
  Fording --> OnLand: out of the water cells
  Afloat --> Afloat: z = waterline - float depth, pitch, roll by HullFloat, speed <= WaterSpeedMps
```

*What it shows: the regime is a pure function of the depth under the hull each step (MD-F's "by the surface below") — no state kept, nothing to
replicate, the same answer on every node and in replay; the two edges at the float depth meet at the same z (level − float depth = bed).*

## 6. Claim table

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the vehicle layer has no water today | ✅ `RecastNavmeshBaker.cs:155-160`, `RecastNavmeshFactory.cs:232-233` | ✅ Swimmers R3 |
| the band's cells and their bed are computed already (Water / Rim) | ✅ `BandWater.cs:158-200` | ✅ Swimmers §1a R1 |
| area volumes are shared by every layer of one bake; one geometry provider serves both layers when infantry has no extra triangles | ✅ `RecastNavmeshBaker.cs:337-366, 491-506, 541-546`; `BandWater.cs:105, :193` (no layer) | ⛔ searched, none found |
| a mined ford must keep a minefield id to be priced | ✅ `NavDoorways.cs:183` (`IsMinefield`), `:434` (`MinefieldPolyMap`), `:229` (`MinefieldOver`) | ✅ DESIGN_Minefields MR-3 (composites) |
| vehicle water must be closed by default | ✅ `NavDoorways.cs:209` (`IsWater` 9–14), PassFilter `:756-768` | ✅ Swimmers R3 (EQS / placement / cover never open water) |
| the filter cache has one axis | ✅ `DotRecastNavmeshProvider.cs:138-157` | ✅ R-220 (0 B per query) |
| the mask's bits reach the filter on every request path, bits 22–31 free | ✅ `NavLayerSelection.cs:28-88`, `NavLayerMask.cs:10-23` | ✅ CE-4624 MR-4 |
| `Locomotion` is stamped on every node; `VehicleParams` may be absent where a request is built; the woods bits sit in the `VehicleParams` branch | ✅ `LocomotionTkbTranslator.cs:9-21`, `NavLayerSelection.cs:96-99, :126-141` | ✅ Motion_Domains MD-A |
| the solver drops a vehicle's `MaySwim`; `InBand` is person-only | ✅ `PathfindingSolverSystem.cs:266, :288, :384` | ✅ Swimmers §1a S-6 (persons) |
| rule ③ opens water for any mover with a goal in water | ✅ `MoveToExecutor.cs:104-112` | ✅ Swimmers R3 ③ (written for men) |
| the hull step tests the polygon at ENTRY only | ✅ `CarKinematicsSystem.cs:1634-1655` | ✅ Bridge_Laying Q-3 — retired by NV-1 for men, by VW-9 for hulls |
| the mesh cuts water by cell centre | ✅ `TerrainWorldMesh.cs:214-228`, `BandWater.cs:166-179` | ✅ Water_And_Boats §3a |
| road-graph legs are marked Water too; the road router knows no water | ✅ `PathfindingSolverSystem.cs:323` (every trajectory); `RoadGraphRouter` grep `Water` 0 | ⛔ searched, none found |
| no TKB type has a fording depth; none is amphibious; ~12 sites test the tracked class | ✅ grep 0; `NedTkbBuilder.cs:190-195`; VW-11a's list | ✅ Water_And_Boats NV-14 |
| an `Amphibious` type would already be moved by CarKinematics | ✅ `MotionModelTable.Model` read only by `NavalMotion.cs:434`, `AirMotionSystem.cs:66` after a domain filter | ✅ MD-F (ground domain) |
| `HullFloat.Place` returns the waterline | ✅ `NavalMotion.cs:20-30` | ✅ NV-5 |
| a vehicle's z in water is the bed | ✅ `CarKinematicsSystem.cs:1547-1549` | ✅ Water_And_Boats §3a |
| S-5 passes a class constant to `WaterRoute` | ✅ Swimmers §8.2 ⑩ (`WaterRoute.Plan(start, bandEntry, Swimmer)`) | ✅ Sparse §11.1 (a class = draught + clearance) |
| the bed's banks are inside the vehicle bake's 20° / 0.3 m where the water is gentle | ⛔⛔ **MEASURED FALSE (V-0, §12)**: the importer cuts every bank above the level at 1 : 1 (`WaterBedCarver.cs:37` `BankSlope = 1f`); coast's ford: 1.20 → 1.08 → 0.11 → −0.60 m over 3 one-metre cells (~42°) | ✅ §5l ("a steep bank is cut by the slope limit") · Water_And_Boats §3a / CE-5069 (the 1 : 1 cut, chosen so no WALL is left at the waterline — never a vehicle's ramp) |
| the proven solution is per-agent areas + a filter; NRMM's bank / current terms rejected (no data) | §2 | §2 |

## 7. Rejected — one line each

- **Ford LINKS on the fine mesh** — a river is fordable along a reach; a link carries no per-vehicle depth.
- **The water SURFACE as the vehicle's geometry** — wheels are on the bed; the surface would make every bank a step (S-2 measured coast's beach edge at 0.4 m > the vehicle's 0.3 m).
- **Reusing the infantry's areas 9–14 on the vehicle layer** — two bands (0.5 / 1.2) cannot tell a pickup (0.7) from a HMMWV (0.76) from a tank (1.2).
- **A separate permission bit for vehicles** — two bits for one meaning; `MaySwim` already replicates and travels.
- **Fording depth on `VehicleParams`** — absent on the node that builds a split cluster's request (CE-3730).
- **Water stamped AFTER the minefields** (version 1) — a mined ford drops out of `MinefieldPolyMap` (review #6).
- **The polygon as the step's water test** — disagrees with the mesh for a narrow brook (review #7).
- **A new `Amphibious` layer** (§5l) — a second full bake of the same ground.
- **Running `NavalMotionModel` for an amphibian afloat** — its own planner: two plans for one body.
- **A brook by `kind` only, or per polygon** — an authored narrow shallow "river" would need an order; a river's short reaches would read narrow.
- **`LocomotionClass.Amphibious` read as "tracked"** — some amphibians are wheeled (BTR); running gear is its own fact.

## 8. What is NOT modelled (v1)

Deep fording kits and snorkels (a T-72's 5 m) · river current and drift (NV-14) · bank traction, mud, the bottom's strength · a stalled or flooded
engine, water inside the hull, the crew bailing out — a hull never steps deeper than its depth (VW-9 ②); one PUT there is held from going deeper and
may drive out · an amphibian's preparation time (trim vane, bilge pumps) · waves slowing an amphibian (it rides them by `HullFloat`, its speed is
flat) · water drawn on flat, uncarved ground — cut, impassable to every vehicle, an amphibian included (VW-2).

## 8a. Determinism, parallel, replay, wire, hot path

| | |
|---|---|
| determinism | the bake is a pure function of the terrain; `WaterBodies` is built once at load from the terrain only; the regime switch is a pure function of the depth — the same on every node |
| parallel (§18.5–§18.8) | the step reads only the immutable terrain, `WaterBodies` and its own components; nothing is built lazily mid-tick (VW-7); filters are per-composed-key shared + per-thread working copies (VW-6c). Rails run with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`; `stepped-hash.py --threads 1,4,8` on `vf-truck-ford-ordered` and `am-river-swim` |
| replay | nothing new is recorded: the capability is TKB-derived; ⚠ `Locomotion` grows fields — V-1 checks whether it is recorded (`DataPolicy NoScenario`) and, if so, marks it `NoReplay` (rebuilt from TKB) or proves an old recording still loads |
| wire | ⭐ none — the band rides the existing mask field of `PathfindingRequestEvent` / its DDS descriptor; the `Water` leg mark already rides `DdsPathResult.Surfaces` |
| hot path | the step adds one cell lookup + `TerrainWater.DepthAt` for `here` and `next` (allocation-free) and a table read; the filter's test is two integer compares. Rails: `GC.GetAllocatedBytesForCurrentThread()` == 0 over a steady fording frame and a warm query |

## 9. Tasks *(ids allocated when built; order: V-0 → V-1 → V-2 → V-3 → V-6 → V-4; A-1 after V-3)*

| # | lane | what | success — rails (each red-proved by a compiling mutation) |
|---|---|---|---|
| **V-0** | backend | MEASURE (scratch, no production change): bake coast's vehicle layer with the band's BED appended: where can it enter and leave the river / the beach; tiles and bake time added — ⭐ incl. the ~1 130 band tiles empty for vehicles today and their cache path (CE-3828's dirty rebuild); coast's grid cell; how vessel obstacles (the obstacle bake's kit boxes) sit over the bed; Stechovice the same | a verdict here with numbers: coast's ford (y −120…−90, 0.6 m) reachable from both banks ⇒ V-2 goes; if not, a revision before any code |
| **V-1** ✅ CE-3841 | backend | `Gen.Locomotion` `FordingDepthM` + `WaterSpeedMps` + `Tracks`, the `Locomotion` fields, the translator, §4 ③'s values in `NedTkbCatalog`; the replay check | the class defaults when unauthored; a HMMWV reads 0.76 on a node with no `VehicleParams`; an old recording loads |
| **V-2** ✅ CE-3844 (§9c) | backend | `WaterCrossing` + `WaterBodies` (load-time, reach groups) · `VehicleWater` (bed quads + per-cell volumes) · `Volume.Layers` (0 = all; `BandWater`'s tagged Infantry) · per-layer volumes, geometry provider and hash in the baker · `VehicleExtra` · areas 16–25 BEFORE the minefields + composites 26–35 | a 2-band river: polys 16/17 at 0.3 / 0.5; a brook's polys 23+; a mined ford is 26+ and in `MinefieldPolyMap`; the infantry layer's polys and tile keys unchanged; a rim above level + 0.5 is band 1 on the vehicle layer, never `ShallowArea`; a 10-reach river reads as one 10 m body; an uncarved body stays cut |
| **V-3** ⚠ PART BUILT CE-3842 (§9b) | backend | `NavLayerSelection.For` band bits from `Locomotion` · `IsVehicleWater` closed in the base `PassFilter`, `WithFording` (Opens + CostOf) · `FilterFor` on the composed key · solver `planMask` + `InBand` by layer · `PathRequests` ④ for a vehicle · `MaySwimOf` ③ people and floaters | unordered truck: no path across the ford river, a path across a brook; ordered: through the ford; the band bits present on a node with no `VehicleParams`; a tracked + woods + band + order mask keeps all four in its filter; EQS / placement / cover / the default filter never open 16–35; a truck's goal in water does not open a ford; 0 B per warm query |
| **V-6** ✅ CE-3845 (§9d) | backend | VW-13: measure the road graph at a road ford; judge its water edges by `WaterCrossing` (per the user's answer) — ⭐ BEFORE V-4 | an unordered car on a road-ford river: routed round; a tank: per the answer |
| **V-4** | backend | the hull step (VW-9 ① entry, ② every step, VW-14 the cell predicate), speed caps | a truck steps in on a Water leg, never past a 1.4 m cell; a truck placed at 1.6 m drives shallower, never deeper; speed ≤ 2 m/s at 0.9 m; a car crosses a brook too narrow for a cell; 0 B per steady frame; read-check clean |
| **V-5** ✅ BUILT CE-5105 `2026-12-24` (as built: §3c.1 / §3c.2 / §3c.3 there — 7 m reaches, wet to ~7 %, CE-5106; banks 1 : 5 so vehicles cross, CE-5108) — [DESIGN_Water_And_Boats §3c](DESIGN_Water_And_Boats.md) (brooks as ~20 m reaches, one still level each; banks 1 : 3; a brook never crosses an on-ground road) | terrain | VW-7a: streams as water (`stream`, 3 m, 1 : 3, 0.5 m) + a brook on coast (5 m wide, 0.4 m, crossing the west tertiary road under a small bridge) | (terrain's rails) the brook imports, `IsBrook` true, the river false |
| **V-7** | terrain | B5 ⑥ / Z-D8 call `WaterCrossing` (NOTE_Backend_To_Terrain_Ford_Rule) | (terrain's) the outer mesh fords the same reach the fine one does |
| **A-1** | backend | the first amphibious type, **AAV7A1** (`Amphibious`, `Tracks`, float 1.1 m, 3.6 m/s, beam 3.3 m); `TerrainMobility` gains `Amphibious` (`SimVehicleDef.cs:3`, mapped in `NedTkbBuilder.cs:190-195`); `MotionModelTable` row → null; `Locomotions.HasTracks`; VW-11a's sites: `PossessionStation.cs:1783`, `FollowCameraDriver.cs:204`, `SoundSources.cs:626`, `SoundEmissionSystem.cs:195`, `CarKinematicsSystem.cs:326`, `NavLayerSelection.cs:140`, `FrameContacts.cs:186`, `ContactBreach.cs:223`, `StochasticUnitFill.cs:137`, `DirectorDrafts.cs:40`, `PlayableBirth.cs:26` (each: running gear ⇒ `HasTracks`, ground vehicle ⇒ + Amphibious) | it spawns, is possessable with the tracked scheme, sounds and breaches as tracked; its path crosses the deep reach in ONE query, entering and leaving at gentle banks |
| **A-2** | backend | the afloat regime (VW-10, §5) | with sea state 0 its z = level − 1.1 ± 0.05; no z jump > 0.1 m at the switch; 0 B per frame |
| **A-3** | backend | at sea (VW-12): `NavalClasses.Amphibian`, the vehicle-aware `InBand` → `OpenSea` — after S-5 and terrain's B1 | from 1 km out, to the band entry, then on the mesh — no oscillation at the band |
| **A-4** | backend | from a ship to the beach — after A-3 and Vehicles_With_Decks' ramp | it drives off the ramp into the water, floats, swims, climbs the beach |

### 9a. As built — V-1 (`CE-3841`, `2026-12-24`)

| piece | as built | vs the design |
|---|---|---|
| `LocomotionDto` | `FordingDepthM`, `WaterSpeedMps`, `Tracks` (byte) — 0 ⇒ not authored | as designed |
| `Locomotion` | `Class`, `Tracks`, `FordingDepthM`, `WaterSpeedMps` — **the class defaults applied by the translator** (`LocomotionTkbTranslator.Of`), so a reader reads one number | ⭐ field order chosen so the struct packs to 12 bytes (`Tracks` beside `Class`) |
| the defaults | `Locomotions.FordingDepthOf` (wheeled 0.3 · tracked 1.0 · amphibious 1.1 · anything else 0), `WaterSpeedOf` (amphibious 2.0), `TracksOf` (Tracked, or authored) | as designed |
| the ONE reader | `Locomotions.FordingDepthM(view, e)`: the stamped figure, else the class default via `Locomotions.Of` (a harness hull with only `VehicleParams`) — needs no `VehicleParams` | as designed (VW-4 / CE-3730) |
| §4 ③'s values | **one table, one line per type**: `Hrot.Core/MapDefinitions/Tkb/VehicleFordingDepths.cs`, written into `Gen.Locomotion` by `NedTkbBuilder.WithPhysics` ⇒ the user's VW-4 answer is a data edit. Not listed ⇒ the class default (the TRM radar truck, the radar SAM vehicle, the drone team post) | ⭐ added: the mine clearer (an M1150 on an M1 hull) at 1.2; the two HMMWV variants (drone jammer, drone launcher) at 0.76. No SUMO car type exists in the catalogue (traffic cars are not TKB vehicles) |
| the replay check (§8a) | `Locomotion` IS recorded (no `NoReplay`). An older recording still LOADS: its 1-byte Locomotion chunks are reported by `SchemaValidator` and skipped (CE-4628); a replayed body then reads its class from its `VehicleParams` preset and its depth from the class default | ⭐ "prove an old recording still loads" taken (the rail `CE3841_ARecordingMadeBeforeTheWaterFields_StillLoads_ItsLocomotionSkipped`); `NoReplay` rejected — the replayed world would lose the class the motion modules route by |

### 9b. As built — V-3, the parts that need no fordable bank (`CE-3842`, `2026-12-24`; coordinator: build them while CE-3839 waits)

| piece | as built | vs the design |
|---|---|---|
| `WaterCrossing` (`Fdp.Toolkits/Navigation/`) | the RULE half only: the area ids (16–21 fords, 22 deep, 23–25 brooks, +10 the minefield composites), `BandOf` (rounds down; 7 floats), `TopOf`, `Opens`, `CostOf` (×2 / ×4 / ×3 afloat), `IsVehicleWater`, `IsMinefield` | ⏳ `IsWaterCell`, `AreaOf`, `SpeedCapMps` and `WaterBodies` wait on V-2 / V-4 (held, §12) |
| ⏳ the open questions as switches | `WaterCrossing.FloaterWithoutOrder` (VW-6a, lean yes) | ⭐ extended: a floater that may enter deep water unordered may enter ANY water unordered (else it would swim a deep reach freely and need an order for a shallow ford of the same river) |
| mask band bits (VW-5) | bits 22–24 (`NavLayerSelection.BandShift/BandMask/BandBits/BandOf`), set in `For` from `Locomotions.FordingDepthM` and the Amphibious class — every vehicle mask carries one | ⭐ an EXPLICIT mask is kept as it is (the ladder rule's precedent) |
| VW-6b | `NavDoorways.IsVehicleWater`; the base `PassFilter` closes 16–35 unless the filter was made `WithFording(band)` (then `WaterCrossing.Opens`, the filter's water include as the order); `GetCost` × `CostOf`; `IsMinefield` answers 26–35 | ⭐ position queries (`ProjectNear`, `ProjectToNavmesh`, `IsWalkable`, cover sampling) read the base filter unless the mask MAY SWIM — a band alone never opens a placement |
| VW-6c | `DotRecastNavmeshProvider.FilterFor`: any mask with links, the order or a band takes ONE filter per composed key (links × water × band × tracked × woods factor, 8 192 slots made on the first composed ask — both arrays in ONE object published by one CompareExchange: 📐 two separately published arrays raced, `RecastNavmeshFactoryTests.P1` (queries racing a rebake) caught an NRE), working copy published before the shared filter; the old woods / tracked / plain paths unchanged | `BoardingFilter` (persons boarding a hull) keeps its per-links slots |
| VW-5a | `planMask` adds the order for a mask with band bits; `InBand` asks the vehicle layer with every vehicle-water area open (`BandProbeMask`); the END splice stays person-only; ⭐ `CornerRounding` is handed the mask WITHOUT the order (it never opens vehicle water) | ⚠ an unordered vehicle facing a closed ford still "drives as near as it can" (CE-13007 VG-5's partial corridor) — it stops at the bank, as designed elsewhere |
| ⏳ not built | `PathRequests` ④ (a vehicle IN the water now), `MaySwimOf` ③ (people and floaters) — both need `IsWaterCell` (V-2) | |

### 9c. As built — V-2 (`CE-3844`, `2026-12-24`; on an authored test world — coast's ford waits for terrain's per-body bank, CE-5105)

| piece | as built | vs the design |
|---|---|---|
| the ONE cell rule (VW-14) | ⭐ **`Fdp.Toolkit.Terrain.WaterCells`** (`Fdp.Toolkits`): `CellOf` (Water / Rim / None), `CellAt`, `IsWaterCell`, `Carved`, `SolidsIn`, `UnderSolid`, and `ShoreBand` — MOVED from `BandWater` / `TileTriangles` unchanged, so the bakes (Recast) and the step (V-4, `Fdp.Toolkits`) read one rule | ⭐ `IsWaterCell` lives in `WaterCells`, not `WaterCrossing` (the cell rule needs the band; the band moved with it). `BandWater.BandM` / `FieldCellM` forward to `ShoreBand` |
| `VehicleWater` (Recast) | `Source` — the ground's quads at the bed's heights in every band cell `CellOf` calls Water or Rim; `Volumes` — runs of one area per row grown into rectangles, each spanning its cells' bed − 0.3 … max(bed, level) + 0.5, `Layers = Vehicle`; `AreaOfCell` — `WaterCrossing.AreaOf(depth or 0 for a rim, IsBrook)` | as designed; rectangles (the band's precedent) rather than one volume per cell |
| `Volume.Layers` | `NavLayerMask` (0 = every layer); `BandWater`'s rectangles and rim volumes tagged `Infantry`; `Marks(layer)` | as designed |
| the baker | `VehicleExtra` (appended to the vehicle layer's triangles); a tile's volumes filed PER LAYER when any is tagged (else one list — the key it always had); a geometry provider shared only by layers with the same triangles and the same volumes; each layer hashed over its own list ⇒ ⭐ **every infantry tile key unchanged** (railed); the vehicle layer's band tiles re-bake once | as designed |
| the factory | `VehicleWater` flag (default on, off = before CE-3844); the vehicle water's volumes stamped after the band's, BEFORE the minefields; `NavDoorways.Minefields` clips both (`MinefieldOver` 16…25 → 26…35, the composite on its water's layer) | as designed |
| `WaterBodies` | built once per surface list at the bake (`VehicleWater.Build` asks first); stream kind ⇒ brook when ≤ 0.75 m; no kind ⇒ union-find reach groups (touching within 1 m), width over the union outline, depth = the group's deepest cell | VW-7 as amended above |
| rails | `VehicleWaterBakeTests` (5): the bed by depth (16 / 17 / brook 24), the infantry's band areas kept; a rim (0.8 m above the level) Ford1, an uncarved pond cut; every infantry key unchanged; a mined ford 27 in the minefield map; brooks (stream, the ten-reach group, the 5 m body) — five red-proofs | |

### 9d. As built — V-6 (`CE-3845`, `2026-12-24`)

| piece | as built | vs the design |
|---|---|---|
| the measurement | an import with a road (y ±1.6) across a river (level 9.6, 1 m deep) on ground at 10: the road's posts are KEPT (`roadLock`) — level across the river at its own height (0.4 m over the water), the river beside it carved; the cells under the road are the water's RIM by `WaterCells`, and the vehicle layer holds them as `Ford1` — a drivable surface (`ImporterTests.CE3845_*`, red-proved: `roadLock` ignored ⇒ a 0.73 m step mid-river) | ⚠ the vehicle NAVMESH prices those cells as a ford (band 1, the order needed off-road); the ROAD GRAPH is what opens a road ford without an order (VW-13) — a road route through it is the road graph's, as designed |
| `RoadWater` (`Fdp.Toolkits/Navigation`) | per segment the deepest water its line crosses, sampled every 2 m by `WaterCells.CellAt`, measured over the ROAD's own line (`RoadHeights.Nominal`) — a road carried > 0.5 m over the level (a bridge, an embankment) is dry; per thread, built once per (graph, terrain) — the `RoadGraphIndex` precedent | ⭐ the road's line, not the bed: without it a bridge read as a ford (railed) |
| the router | `Route(…, water, band, mayEnter)`: a wet segment is ∞ unless `WaterCrossing.OpensRoadFord` (the band's top ≥ the depth; ⏳ `RoadFordWithoutOrder` = VW-13's lean, yes); the entry / exit segments walked in PART are blocked only where that tail meets the water (`RoadWater.Meets`) | as designed |
| the planner | a VEHICLE's road leg only (a person's road legs: no water rule); `RoutePlanner.Terrain` set by the solver each tick | as designed |
| rails | `RoadFordTests` (6): band 1 round, band 2 through unordered, band 0 round, a floater through; a bridge dry — two red-proofs | |

**Feature scenarios** — each written with its `expect` rows BEFORE it is built (R-4277); R = realism (strict, R-3130), F = feature. All on `coast`
(the river: 30 m, its ford 0.6 m at y −120…−90, the deep reach 3 m; the scenario bridge at y 730 of `nv-unordered-no-swim`). ⚠ = a cue to add.

| scenario | task | F | R |
|---|---|---|---|
| `vf-truck-ford-ordered` — a Patriot truck, MoveToLocation `ford`, west → east across the ford | V-4 | `near` east point within 15 m, `before` 120 | `never` `land is water` `for` 40 · ⚠ `never` `land is water` `deeper` 1.2 (the cue gains a depth) |
| `vf-convoy-takes-bridge` — three trucks, a mission plan (no ford order), the ford nearer than the bridge | V-3 | all `near` the objective, `before` 240 | `never` `land is water` (who `*Truck`) |
| `vf-tank-brook-car-round` — a T-72 and a Toyota pickup, both unordered, across coast's brook (V-5) | V-3, V-4, V-5 | both `near` the far point; the tank `before` a time only the straight line allows | `never` `land is water` (who the pickup) |
| `vf-hmmwv-too-deep` — a HMMWV ordered to ford, its straight line over the deep reach | V-3 | `near` the far bank | ⚠ `never` `land is water` `deeper` 0.75 |
| `vf-road-ford` — an unordered pickup and tank on a road through the ford (per VW-13's answer) | V-6 | per the answer | the pickup `never` `land is water` |
| `am-river-swim` — an AAV7 across the deep reach | A-2 | `near` the far bank; `land is water` `for` 10 (it swam) | never stopped in the water 20 s (⚠ a `still` + `land` pair) · never up the rocky shore |
| `am-ship-to-beach` — two AAV7s off a ship's ramp 1 km out | A-4 | all `land is dry` `atEnd`, `near` the beach | never through a hull; never aground for 10 s |
| ⭐ regressions kept | — | `nv-unordered-no-swim`, `nv-archipelago`, the `bl-*` bridge-laying scenarios | their rows unchanged (an unordered vehicle never fords a river) |

## 10. Questions for the user *(also in DECISIONS_Backend.md, newest on top)*

| # | question | ⭐ lean | what changes the lean |
|---|---|---|---|
| **VW-6a** | an AMPHIBIAN in deep water — without an order? | **yes**: swimming is what it is built for; the price (×3) makes a near bridge win | if an amphibious convoy should keep to bridges unless ordered — then deep water joins the ford rule |
| **VW-13** | a ROAD ford — without an order? | **yes, as a brook** (open to a type deep enough): it is the road's own crossing | if every water crossing should stay an order — then the road graph closes them |
| **VW-4** | the fording depths of §4 ③ | **as listed** (public unprepared figures, rounded down) | any type you know differently |

## 11. Independent review `2026-12-24` — ✅ resolved in place (revision 2)

| # | finding | resolved in |
|---|---|---|
| 1 | the solver adds the water bit for persons only; `InBand` and the end splice person-only ⇒ a vehicle's ford order never reaches the filter | VW-5a; V-3 rails; §3.2; claim table |
| 2 | `IsWater` / `WaterCostFactor` cover 9–14 only ⇒ 16–25 open to EQS, placement, cover, `CornerRounding`, the default filter | VW-6b (`IsVehicleWater`, closed in the base `PassFilter`); V-3 rail |
| 3 | `FilterFor` caches one axis, drops woods factor + tracked modifier | VW-6c (composed key, lock-free); §3.1; V-3 rail |
| 4 | band bits only inside `ForMover`'s `VehicleParams` branch | VW-5 (set in `For` from `Locomotion`); V-3 rail |
| 5 | `BandWater` volumes carry no layer; spans overlap; one shared geometry provider; high rims keep `ShallowArea` | VW-3 (`Volume.Layers` 0 = all, infantry tag, per-cell vehicle volumes over bed … max(bed, level) + 0.5, per-layer provider + hash); V-2 rails |
| 6 | water after minefields loses mined fords | VW-3 (before the minefields, composites 26–35); §4 ②; V-2 rail; §7 |
| 7 | the step tests the polygon, the mesh the cell ⇒ a car stalls at a narrow brook | VW-14 (one cell predicate); VW-9; V-4 rail; §4 ① |
| 8 | road legs marked Water, router knows no water; rule ③ opens fords on a mis-placed goal | VW-13 (V-6 before V-4); VW-5 (③ people and floaters); §9 order; V-3 rail |
| 9 | "an amphibian cannot exist today" wrong; ~12 tracked-class sites; no tracked source for an amphibian; no `TerrainMobility` value | VW-10 (corrected), VW-4 (`Tracks`), VW-11 / VW-11a (`HasTracks`, the sites); A-1 lists them; claim table |
| 10 | CE-4695 tests entry only | VW-9 ② (`depth(next) ≤ max(fording, depth(here))`); V-4 rail; §8 |
| 11 | lazy memo mid-tick; reaches read narrow | VW-7 (`WaterBodies` at load, reach groups); §3.3; §8a |
| 12 | S-5 calls `WaterRoute` with a class constant; band test not vehicle-aware | VW-12 (`NavalClasses.Amphibian`), VW-5a (`InBand` by layer); A-3 |
| 13 | `HullFloat` returns the waterline; uncarved water stays cut; V-0 should measure the empty band tiles and vessel obstacles over the bed | VW-10 (z = waterline − float depth), §5; VW-2 + §8 (uncarved: impassable); V-0 |

⭐ **One point taken further than the finding asked:** #8's fix for rule ③ is *people AND floaters*, not people only — an amphibian's goal in the
water (a point mid-river, a ship's ramp) is a real order to enter it, and under VW-6a's "no" answer it would otherwise have no way to say so.

## 12. V-0 — the measurement, `2026-12-24` (CE-3839) — ⛔ **the plan does not work as written on coast; V-2 is HELD**

📐 A scratch probe (not committed): coast (`assets/terrain/coast`, the 1 m height grid, 2000 × 2000 cells) baked on the vehicle layer twice through
`RecastNavmeshBaker` — the terrain as today, and the terrain + VW-2's bed quads (every band cell whose centre is in a carved water body: Water and Rim) —
then Detour paths between points 40 m either side of the river's centre line every 20 m (y 620…1300), the beach, and a box obstacle over the bed.

| question | measured | verdict |
|---|---|---|
| the bed is in the vehicle mesh | ✅ polygons at the ford (y 895: mesh −0.40, bed −0.60) and the deep reach (−2.80 / −3.00) — one 0.2 m voxel above the bed | VW-2 bakes as designed |
| ⭐⭐ the ford reachable from BOTH banks | ⛔⛔ **NO.** Every crossing from y 620 to 1300 is "reached" only by driving SOUTH to the estuary (y ≈ 600) and back up the bed: path length 98 m at y 620 → 967 m at y 900 → 1 685 m at y 1300 (direct: 80 m); max \|dy\| = y − 600 every time | ⛔ **no bank joins the land to the bed** anywhere along the river |
| why | the bank profile across the river (1 m steps): y 895 (the ford) **1.20 · 1.08 · 0.11 · −0.60**; y 1100 (deep) 1.20 · 0.27 · −0.61 · then 1 : 3; y 700 (near the sea, land 0.5) 0.50 · −0.33 · −0.47 · then 1 : 3 — `WaterBedCarver` cuts the bank above the waterline at **1 : 1** (`BankSlope`, CE-5069: "no step at the waterline") and the bed below it at the body's slope (1 : 3) | a 45° bank is 2× the wheeled grade (20°, `VehicleGrade.WheeledLayerDegrees`) — the slope filter cuts it, exactly as §5l predicted for a STEEP bank; ⚠ the design assumed coast's ford banks were gentle |
| the beach | ✅ reached at 0.5 / 1.0 / 1.5 / 2.5 m depth from 60 m inland at x 200 / 300 / 400 (1 : 25 land, 1 : 40 sea bed — the ground meets the water at the level) | a gentle shore works: the mechanism is sound where the terrain allows it |
| tiles and time | base vehicle bake 11.0 s wall, 4 533 tiles; + bed 13.8 s wall (+25 %), 5 663 tiles (the **1 130** band tiles empty today now filled; thread-ms gather 15.6 → 25.8 s, bake 33.5 → 55.5 s); empty-layer keys 2 523 → 1 393 | affordable |
| the cache path (CE-3828's dirty rebuild) | a hull-size dirty rectangle on land: **62 ms**, 5 651 tiles reused, 12 gathered, 0 baked | unchanged — the per-layer empty keys keep working |
| coast's grid cell | **1 m** ⇒ a brook ≥ ~2 m wide has cut cells (VW-14) | ✅ |
| a vessel box over the bed (the obstacle bake's prisms) | 10 × 4 m box, keel at −0.3 m over the 0.6 m ford: **no** polygon under it (0.3 m clearance); keel at −1.2 / −0.5 / 0.0 over the 3 m reach: **a polygon under it** (bed −2.8: 1.6–2.8 m clearance — a Recast overhang, the box's sides rasterise but not its volume) | ⚠ harmless for V-2…V-4 (every ford band ≤ 1.5 m leaves < 2 m clearance, so a hull over a ford is a wall); ⛔ **a finding for A-1…A-3**: an amphibian could plan UNDER a moored hull in deep water — the amphibian tasks must close it (a hull's footprint as a vehicle-layer volume, or the hull carve extended to the vehicle layer) |
| Štěchovice | ⛔ not measured — the terrain is not in this checkout (`assets/terrain` has no `stechovice`) | ⚠ CE-5069 measured its DEM banks at up to 4.7 m: the same 1 : 1 cut, so the same verdict is expected |

**⭐ The lean (for the user / terrain — DECISIONS_Backend CE-3839):** a FORD needs a gentle bank, and real fords have one (a graded approach; a 1.2 m
cut bank is not fordable by a truck without engineers either). ⇒ **the importer cuts the bank of a SHALLOW body at the vehicle grade**: in
`WaterBedCarver`, a body no deeper than the deepest ford band (1.5 m, `WaterCrossing`'s top) cuts its bank posts at **1 : 3** (18.4°, under the 20°
wheeled grade) instead of 1 : 1 — cut, never raised (CE-5069's rule) — so coast's ford reach (0.6 m) and every brook get drivable banks while the
deep reaches keep their cut bank (a river you swim, not ford). An authored per-body `bankSlope` overrides it (the `slope` precedent). Owner: the
importer (terrain lane, Water_And_Boats §3a / CE-5069); a re-import of coast moves its goldens near the ford.
*Rejected:* building V-2 anyway (coast's ford stays unreachable: every `vf-*` scenario's F row fails) · relaxing the vehicle slope at banks (the
grade is the hull's physics; the step's `VehicleMaxClimbSlope` would refuse the climb anyway) · ford LINKS over the bank (§7 — and a link down a 45°
bank drives where no truck can) · grading the bank in the vehicle bake only (the planner and the step would disagree about the ground — VW-14's
"one predicate" generalised).

⚠ **A second premise moved the same day — CE-6614 (R-4438, drone):** the ground mesh is now cut EXACTLY at the water polygon (`TerrainWorldMesh`, the
CE-3599 clip), no longer by whole cells' centres. ⇒ VW-14's sentence *"the cell the bake cut and refilled"* and VW-2's *"the band's cells"* no longer
describe one edge: drone measured a half-cell gap / overlap at every shoreline cell ([NOTE_Drone_To_Backend_Bank_Cut_Band_Mismatch](../../blueprints/batches/NOTE_Drone_To_Backend_Bank_Cut_Band_Mismatch.md)).
When V-2 resumes, `VehicleWater` and `WaterCrossing.IsWaterCell` take whatever edge the band adopts in answer to that NOTE (lean there: any-wet cells, the
water's triangles clipped by the same clip) — ⛔ never a third edge of their own; backend sends drone a NOTE then (coordinator, `2026-12-24`).

## 13. V-0 resolved — no global bank change *(user, `2026-12-24`, CE-3839)*

> 🔒 *"i am still not convinced. bigger rives arent fordable everywhere - only where they are truly shallow, which is usually where some road features are. small brooks are not deep so they should not need cutting. so where that cutting really help?"* · *"agreed, record it and continue fording. and tell terrain lane to check for brook imports."*

⛔ **SUPERSEDES §12's lean** (cut every shallow body's bank 1 : 3). Where a vehicle fords, and how it gets in:

| water | how a vehicle gets in | task |
|---|---|---|
| a big river | only where it is truly shallow — in real data, where a ROAD crosses: the road's posts are kept uncarved (`WaterBedCarver.cs` `roadLock`) and its corridor levelled at import | **V-6** routes the road graph through them (and measures that the kept road surface is drivable at the ford's depth) |
| a brook | carved as a shallow channel with drivable banks BY THE STREAM IMPORT (terrain lane, V-5) — never by changing the river carve | V-5 (terrain); `NOTE_Backend_To_Terrain_Brook_Import.md` |
| off-road on a big river | ⛔ not fordable unless the terrain data says it is shallow there with a gentle bank (realistic) | — |
| the `coast` TEST ford (synthetic, no road) | its water body gets an authored gentler bank (a per-body bank slope in the test input) so V-2 … V-4 and the vf-* scenarios have a place to test | **V-0b** (new): the per-body authored bank slope in the importer (`WaterBedCarver.BankSlope` → the body's own value, the constant the default; a cross-lane edit to terrain's importer, said in the commit + a note) and `CoastSynth`'s ford body set to 1 : 3 |

⇒ V-2 … V-4 proceed on that basis; `vf-truck-ford-ordered` runs at the coast ford (V-0b), `vf-convoy-takes-bridge` unchanged, `vf-hmmwv-too-deep` at the deep reach, `vf-tank-brook-car-round` waits on V-5's brooks.

### 13a. V-0b as built (`CE-3846`, `2026-12-24`)

`CoastSynth`'s ford body authors `Bank = 1/3` through terrain's per-body seam (CE-5105, `AreaFeature.Bank` → `WaterBed.BankOf` default) — ⚠ a cross-lane edit to terrain's synth (and its committed
input set `assets/terrain-input/coast/water/water.geojson` + the manifest's hash); no second seam. 📐 Re-measured (V-0 probe on the production bake, `VehicleWater` on): the ford's bank now falls
1.20 · 1.16 · 0.83 · 0.49 · 0.16 · −0.17 · −0.48 · −0.60 m per metre (1 : 3); the vehicle layer crosses it at y 885 / 895 / 905 in **81.0 / 81.4 / 82.2 m** for a direct 80 m (before: 940–970 m
via the estuary); the deep reaches keep their cut bank (y 700: 252 m, y 1100: 427 m — round by the ford or the estuary). Rail `CoastTerrainTests.CE3846_*` (red-proved). `WaterCrossing.StreamKind`
is now `WaterBed.Stream` (terrain's constant). ⚠ The coast vehicle bake took 179 s here (CE-3840, drone's ground cut — the slowdown stands).

### 13b. V-4 as built (`CE-3847`, `2026-12-24`) — the vehicle's step in water

| rule (VW-9 / VW-14) | as built in `CarKinematicsSystem.FinishMove` |
|---|---|
| ⭐ which ground is water | `WaterCells.CellAt` — the bake's own cell rule (band water + a carved bed's rim), ⛔ never the polygon. A carved body with NO cell under the step (a brook narrower than a cell) is plain ground, as the mesh has it; uncarved water keeps CE-4695's polygon rule |
| ① entry (dry cell → water cell) | only on a leg marked `Surface` Water (the planner opened a ford: VW-6 order or a road ford) or into a brook (`WaterBodies.IsBrook`), and only where the depth ≤ its fording depth; a floater (Amphibious) always |
| ② every step inside | never into a cell deeper than max(its fording depth, the depth where it is) — so a vehicle put too deep drives shallower, never deeper; a floater: no limit |
| ③ speed in water | ≤ `WaterCrossing.ShallowWaterSpeedMps` 4 m/s up to half its fording depth, ≤ `DeepWaterSpeedMps` 2 m/s deeper (both the step and `state.Speed`); a floater: unchanged (its float speed is V-5) |
| ⭐ hot path / parallel | `CellAt` reads `world.Prisms` in place (obstacles skipped there) — 📐 0 B over 30 steady fording frames; `ShoreBand` / `WaterBodies` are built when the system picks the terrain up (serial), never lazily in the parallel step. ⚠ 📌 found on the way: a `ConditionalWeakTable.GetValue(key, _ => … captured …)` in a method allocates its closure on EVERY call, hit or miss — the miss paths now live in their own methods |

Rails `VehicleFordingStepTests` (4, red-proved ×5). ⏳ Not in V-4: PathRequests ④ (a vehicle IN water asks a water-aware plan) and MaySwimOf ③ — the rest of V-3.

### 13c. The rest of V-3 as built (`CE-3848`, `2026-12-24`) — the vehicle's permission, and what "in the water" means

| rule | as built |
|---|---|
| ③ a goal IN the water | `MoveToExecutor.MaySwimOf(world, entity, p)`: opens the water for a person and a floater (`Amphibious`) only — a vehicle's goal in the river is NOT an order (VW-5). A body with no class keeps the old rule |
| ④ in the water now | `PathRequests.InTheWaterNow` grows a vehicle arm: `Locomotions.IsVehicle`, on the bed (≤ 0.5 m over the ground) and **`WaterCells.IsWetAt`** under it ⇒ `MaySwim` 1 |
| ⭐ ONE wet rule | `WaterCells.IsWetAt(world, p, z)` — a WATER cell (⛔ never a rim: the dry top of a carved bank) whose surface is over the body. The step (§13b) and ④ share it. 📌 found by `vf-convoy-takes-bridge`: ④ read any cell of the bake, so a truck on a rim cell at a bridge's foot "was in the water", planned a ford and drove in |
| ⭐ the water MARK | `PathfindingSolverSystem.WaterLegs` marks a leg Water only where it runs no higher than the level + `WaterLegClearanceM` (0.5 m) — ⛔ SUPERSEDED: the 2-D mark (any point in the polygon). 📌 the bridge's deck leg was marked, and a truck drifting off the bridge's foot took it as a ford order. A swimmer's surface path is still marked |
| ⭐ the polygon rule (CE-4695) for vehicles | a vehicle passes it only on a Water-marked leg (as a person on a ford); the cell-less exception (§13b) is for BROOKS only — ⛔ SUPERSEDED "any carved body": a river's dry rim keeps the rule |

Rails `PathfindingSolverSystemTests.CE3848_*` (2, red-proved ×5).

| scenario (§10) | verdict |
|---|---|
| `vf-truck-ford-ordered` (`scenarios/demos/vehicles-in-water/`) | ✅ across the ford in ~17 s (the estuary is ~950 m) |
| `vf-hmmwv-too-deep` | ✅ round by the ford in ~113 s, never into the deep reach |
| `vf-convoy-takes-bridge` | ⚠ R1 (realism: no truck fords unordered) ✅ · F1 (outcome) ❌ — ⚠ **pre-existing, `CE-3850`**: the same red at the pre-V-4 base (`7634a88398`, clean worktree); traced: a truck at 6 m/s overshoots the 90° corner at the bridge's end by ~30 m and stalls on dry ground, never on the deck |

⏳ The `land is water … deeper` cue (§10 ⚠) is not in the grammar yet — the rows use `land is water for` and position fields. ⏳ `vf-tank-brook-car-round` (coast's brook, CE-5105) and `vf-road-ford` not built.

### 13d. Brooks, road fords and the outer mesh (`CE-3851` … `CE-3855`, `2026-12-24`)

| item | as built / measured |
|---|---|
| ⭐ load time (CE-3851) | coast per layer, pre-cut → now: Infantry 11.8 → 53.7 s · Vehicle 11.8 → 68.2 s (80.8 s with V-2's bed) · both 21.8 → 119.7 s. The growth is drone's water cut (gather ×24…×86; the sea's ear-clip slivers overlap ×40); V-2's share +12.6 s (+25 % tiles: the bed). Lean sent to drone; ⏳ target ≤ ~15 s per layer once their cut classifies before clipping |
| a water cell's depth (CE-3852) | `VehicleWater.AreaOfCell` reads the cell's DEEPEST corner — a narrow body at an angle to the cells no longer reads as shallow gaps |
| `vf-tank-brook-car-round` (CE-3852) | ⚠ red on its timing rows at terrain's 1 : 3 stream banks: the banks rasterise at 19.8–21° (over the layer's 20°) and erode the 5 m brook; at 1 : 5 every row passes. ⏳ CE-3854 — terrain's / the user's decision (lean: 1 : 5 + CE-5106's shorter reaches). The motorcycle (0.3 m) may legitimately cross: each reach shoals to < 0.3 m at its upstream end |
| `vf-road-ford` | coast has no road ford (its only road over water is the brook's culvert) ⇒ the authored cases are the rails `RoadFordTests.CE3845_*` (fine) and `CrossingLinksTests.CE3853_*` (outer) |
| ⭐ outer Ford links (CE-3853, R-3134) | a Ford link's area = `WaterCrossing.AreaOf(RoadWater.DeepestAlong(path))`; `PassFilter` opens a Ford poly only by `OpensRoadFordArea` (VW-13: band, no order); the composed filter of a banded vehicle adds `WithFords`. The outer gate equals the fine road ford at every depth (rail) |
| ⭐ a PERSON at an outer Ford link (CE-3861; zones' D3 handoff) | the Ford link opens to a person's filter whose move MAY SWIM, at every depth band — the fine mesh's own answer at that place (Swimmers R3: no water without `MaySwim`, shallow included); `DoorAwareQueryFilter.OpenLinkFlags` + the Ford gate in `PassFilter`; a vehicle with no water band stays refused. Rail `CrossingLinksTests.CE3861_*` (outer = fine at 0.6 m and 1.6 m) |
| ⭐ the water mark of a ford road (CE-3864, found by `sp-outer-ford`) | `WaterLegs` marks a leg that runs ON the ground (both ends on it, no deck) into a water polygon whatever its height: an imported ford road is kept above the level (land-mini: 60.4 … 61.6 m over a level of 60), and its entering leg was unmarked ⇒ the walker refused the step onto it (a HMMWV and an ordered man stuck at the polygon's edge) |
| coast's brook at 1 : 5 (terrain CE-5108, `d5eb38378d`; coast re-imported) | `vf-tank-brook-car-round`: tank over in 8.5 s, pickup 11 s (F1–F4, R1, R2 pass). the motorcycle stood in the brook (CE-3867, fixed below) |
| ⭐ a shallow forder keeps its path in water (CE-3867) | fording ≤ 0.5 m, on a leg marked Water: the path's own step at 1 m/s (ahead, else back along it); any refused water step tries it too. The solver does not round a band-1 mover's corners on a path through water (`PathfindingSolverSystem`). ⛔ Before, the corner cut left a cell-wide corridor and the step rule held the vehicle in the water for good |
| ⭐ A-3, at sea (CE-3870) | `PathfindingSolverSystem.GoesToSea`: a floater (band `Floats`) out of the band takes S-5's legs, water legs on `NavalClasses.AmphibianDraughtM` / `ClearanceM`; `CarKinematicsSystem`'s afloat step calls `OpenWaterSteer` (pad 1.5 m, corner set out 2 m) — which also covers the finding of §12 (an amphibian planned under a moored hull is steered round it) |

### 13e. CE-3850 as built — a truck's turn onto a bridge (`2026-12-24`)

| half | as built | where |
|---|---|---|
| (a) the path | ① a run of interior Walk vertices each ≤ 3 m from the last (≤ 8 m in all) is ONE corner where the leg in meets the leg out (📐 Detour put the bridge foot's corner as steps of 1.2 and 1.7 m, so C5 clamped every arc flat); ② a leg whose other end is not rounded lends an arc 90 % of its length (C5's half is for two arcs sharing a leg); ③ a turn ≥ 60° onto a straight ≥ 2 R long whose C3 tail (R·tan(θ/2)) would run > 12 m along it is laid on the APPROACH side, ending ON the straight's axis at its start, heading along it — the turn starts earlier (the deck's end is a hard constraint); only where every arc sample has room, else C3 as before. A short tail (Bradley 3.8 m, R 10 m) keeps C3's outward shift and its clearance | `CornerRounding.Round` / `Collapse` / `TryEarlyTurn` |
| (b) the speed | the turns AHEAD: the path read every 1 m over the hull's stopping distance (+ 8 m), each 4 m window's heading change → r, v_turn = √(MaxLatAccel · r) (≥ 2 m/s), braking at MaxDecel: v ≤ √(v_turn² + 2·d·s). There was no look-ahead curvature limit — only the steer the hull already had (`BicycleModel.MaxCorneringSpeed`), the same relation read now | `CarKinematicsSystem.TurnAheadSpeed` (custom trajectories, vehicles) |

| the water mark | `WaterLegClearanceM` 0.5 → **1.0 m** (CE-3848's "below the level + 0.5"): a ford's bed leg's navmesh chord rode 0.6 m over the level, so the merged corner left it unmarked and the ordered truck stopped at the bank (vf-truck-ford-ordered). ⛔ Tried "or within 1.5 m of the bed": a deck's end over the shallow bank read wet and a truck crowded off it was let into the river | `PathfindingSolverSystem.WaterLegs` |

📐 The Patriot truck's radius is 21.6 m (wheelbase 9.12 m, steer 0.4 rad). Rails `PathfindingSolverBackendSelectionTests.CE3850_*`, `VehicleFordingStepTests.CE3850_*` (red-proved ×3). `vf-convoy-takes-bridge` ✅ (all three across in 148 s).

### 13f. A-1 as built (`CE-3856`, `2026-12-24`) — the AAV7A1

| piece | as built |
|---|---|
| the type | `TkbEntityTypes.Amphibian_AAV7A1` = **143**; `TerrainMobility.Amphibious` → `LocomotionClass.Amphibious` + `Tracks`, `WaterSpeedMps` 3.6, the class's float depth 1.1; `VehicleClass.Tank` kinematics; DIS 1.1.225.2.4.1 (the AFV body family); the Bradley's model and icon stand in (⏳ its own); unarmed (⏳ its crewed Mk19 / M2 station). ⚠ **12 seats, not 21** — the passenger list and its wire topic carry at most 12 (a spawn refused 21) |
| VW-10 | `MotionModelTable.Model(Amphibious)` = null — CarKinematics moves it |
| VW-11a | `Locomotions.HasTracks(view, e)` — class Tracked or `Locomotion.Tracks`; the sites that meant running gear call it (`NavLayerSelection` tracked mask, `CarKinematicsSystem` woods cap, `SoundEmissionSystem`, `FrameContacts`, `ContactBreach`, `StochasticUnitFill`, `SoundSources.MovingDefault`); the drive and follow-camera schemes take `Amphibious`; `DirectorDrafts` / `PlayableBirth` already did |

Rails `NedTkbBuilderCombatTests.CE3856_*`, `AmphibianTests` (a 2.5 m reach crossed in ONE query by band 7, a tank cannot — ordered or not; tracks a fact).

### 13g. A-2 as built (`CE-3857`, `2026-12-24`) — afloat

`CarKinematicsSystem`: an `Amphibious` hull in a water body, where the water line (`HullFloat.Place` over its length and beam — the waves too) less its float depth lies above the bed,
rides there at no more than its water speed (`Locomotions.WaterSpeedOf`); shallower it drives the bed. Continuous at the float depth by construction. Allocation-free (`AfloatZ`).
Rails `VehicleFordingStepTests.CE3857_*` (z −1.1 ± 0.05 on a 2.5 m reach, ≤ 3.6 m/s, no z jump > 0.1 m, out on the far bank; 0 B) — red-proved ×3.
✅ **`am-river-swim` passes (CE-3858)** — ⛔ SUPERSEDED "red": two causes — the type had no brain (no Gen.Behavior; the ingress now REFUSES an order to a brainless body,
loudly), and an amphibian put in on the bed read its first rise to the float line as a wall (an afloat step is now exempt from the rise test). ⏳ ⛔ Not yet: the hull's pitch and roll afloat (the ground pose
still reads the bed under its corners); an idle amphibian is not placed afloat until it moves.

### 13h. A-4 as built (`CE-3874`, `2026-12-25`) — ship to beach

| item | as built | ⛔ design said |
|---|---|---|
| the ship | ⭐ two landing craft (LCM), one AAV7 each in its well — one AAV7 fits the 12.1 × 4.6 m well; no larger well-deck ship exists. ≈ 430 m off coast's beach (the map's sea ends ≈ 650 m out) | *"two AAV7s off a ship's ramp 1 km out"* |
| the ramp | lowered by a seated man's dismount (the one thing that lowers it); he swims ashore or stays in the water; order the amphibians while it is down | — |
| the plan | `PathfindingSolverSystem.TryDeckExit`: an amphibian on a frame's floor over the water goes out straight past the BOW (frame max x + 5 m), then S-5's legs. ⚠ bow only, and the ramp's state is not asked (the solver's snapshot carries none) — a raised ramp holds the hull at the step | — |
| the step | afloat only where the surface under the hull lies below its float position (on a deck or ramp it drives the deck); the hull's barrier trace stays level out over water (it dived from the ramp's lip to the bed and crossed the lip) | — |

Rails `FrameReaderTests.CE3874_*`, `PathfindingSolverSystemTests.CE3874_*` (red-proved). Scenario `am-ship-to-beach`.

