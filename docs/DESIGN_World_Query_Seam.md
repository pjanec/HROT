<!--STATUS
state: LIVE
build-state: DESIGN — leans WQ-A..WQ-H APPROVED (2026-10-10, R-253). Q0 SPIKE DONE (§5a): Bepu for objects, a plain grid for
  terrain height. The Windows performance run is the user's (§5a recipe). Nothing else built.
updated: 2026-10-10 (rev 4 — §5a the Q0 results. Rev 3 — all leans approved; §4a Bepu vs Jolt compared on the user's criteria (simplicity, pure
  C#, interop cost, Jolt's extra features). Rev 2 — R-252: the interface and the brain may not assume the stand-in terrain's simplifications;
  §3.3 what the interface must not expose, §2a the brain's own assumptions found; Trace loses its DoorStates parameter.
  Rev 1 — R-250: every engine capability the editor, map and brain use sits behind an interface)
current-answer: §1 why · §2 INVENTORY · §3 diagrams · §4 decisions · §5 slices · §6 not verified.
stale-below: nothing.
known-rot: ⛔ 2026-10-18 R-2037 — §1's "the brain itself never touches it" is FALSE as measured: behaviors and the CGF fire gate read IWorldQuery / TerrainWorld on the brain (inventory: docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §13b); and R-2037 rules that the brain must NOT — geometry is asked of the muscle (WorldSurvey, docs/blueprints/batches/NOTE_Behaviors_To_Backend_Geometry_On_The_Muscle.md). none.
known-conflict: DESIGN_Terrain_Height.md §7 rev 1 called TerrainWorld's own methods "the seam" and leaned Jolt — both
  corrected there in rev 3 by this file (a real interface; Bepu inside the stand-in).
related-designs:
  - designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS how tunnels and underground rooms are answered: the ground does not count inside a buried volume (CE-3591)
  - designs/engineering/DESIGN_Bridge_Laying.md — the laid bridges as one more dynamic table under SurfaceZ / HullSurfaceZ / SurfacesAt
  - DESIGN_Terrain_Import_UTM.md — a large imported terrain adds data behind IWorldQuery, no new query path
  - docs/blueprints/Architect_Question_106_Sound_Paths.md — ✅ R-3050: WQ-E v2 (slice Q4) as approved — the path over BuildingLayout, heard from the last opening
  - docs/blueprints/Architect_Question_95_Sound_Signatures_And_Lossless_Hearing.md — B3: a TKB `Band` per sound signature scales WQ-E's obstacle loss (bass nearly ignores terrain and walls); B: off the terrain, hearing is distance only
  - docs/DESIGN_World_Survey_Sensor.md — the brain's geometry questions answered on the muscle (R-2037); WS-6 adds the Obscurant meaning to TraceCrossing; its BuildingLayout is the room/portal graph WQ-E's sound v2 reuses
  - docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — §13b: R-2037 (the brain never reads world geometry) and the WorldSurvey sensor; the inventory of brain-side IWorldQuery callers
  - docs/DESIGN_Visual_Effects.md — §10 IM-4: TraceCrossing gains EntryNormal / ExitNormal (init, zero = unknown) so an impact mark lies on the face it struck (CE-1128)
  - docs/designs/motion-models/DESIGN_Motion_Domains.md — the motion-model interface (IMotionModel) — the motion counterpart of this seam (§4a)
  - DESIGN_Peek_And_Fire.md — §10.8 lists the behaviour-library slices (CE-3158) checked against this seam; G3's friendly-line test moves behind Trace(Fire) with WQ-F
  - DESIGN_Terrain_World.md — owns TerrainWorld, the stand-in this seam's first implementation wraps.
  - DESIGN_Terrain_Height.md — the ground height this seam exposes (GroundHeightAt); §7 there is the library choice.
  - DESIGN_Building_Interiors.md — §3a planned "one query for all, but possibly different solver implementation" and the
    sound solver B-6 (v1 straight per-wall dB, v2 room/portal); this file is that query, generalised to every purpose.
  - DESIGN_Thermal_And_Acoustic_Sensing.md — owns hearing today (distance only); WQ-E gives it walls and corners. ⭐ Its §8.2 (R-3023, 2026-10-19): HeavyWeapon / Explosion already carry past the listener's ear range — WQ-E's loudness model generalises it.
  - DESIGN_Stride_Port.md / DESIGN_Stride_Node_Modes.md — Stride's unadopted ray adapters (StrideRaycastLosService,
    StrideRaycastBackend) become implementations of this seam.
  - designs/eqs-2/EQS_Design_v1.3_final.md §19 — EQS sight and cover; ILosService becomes a policy over this seam.
  - DESIGN_Map_3D_Mode.md — the 3-D map picks and draws terrain through this seam, not through TerrainWorld.
  - DESIGN_Subsystem_Composition_Unification.md — "physics is a resource needed by various roles"; INodeCapability is
    how a host swaps whole capabilities, this file is how it swaps the world queries under them.
-->

# DESIGN — the world-query seam (one interface between the brain/editor and any 3-D engine)

## 1. Why

🔒 **User, `2026-10-10` (`R-250`):** *"What we are doing now (own terrain, 3d view) is all just to help developing the
behaviors and some 3d editing in the editor; the real production system will use some other mature 3d engine completely.
The SimHost as is now just replaces the full engine (including motion, perception, navigation...) with much simpler
alternatives to stay lightweight yet usable. All the 3d engine stuff the editor and map and brain now relies on must be
for sure abstracted behind interfaces to allow replacing later with another implementation using mature 3d engine.
Stride was just a preparation for something like that."*

🔒 **User, `2026-10-10` (`R-252`):** *"Our terrain is also just an approximation of a more advanced one coming with the final
3d engine, so brain should not assume some simplification resulting from the fact the current terrain is simple; it will
not be later."*

Also: *"we would like to simulate also sound spreading around corners and in buildings"* and *"My bepu statement was
about bepu support in stride, not the bepu library itself. it is definitely a valid contender here."* (`R-251`)

## 2. INVENTORY — measured `2026-10-10` (graph `search_graph` 23 + 21 interfaces, no further pages; `search_code` + grep for consumers)

⚠ `check_index_coverage` is not available through the CLI; counts are graph + grep agreeing, not a coverage proof.

| capability | interface today | stand-in | Stride | production binds concretely? |
|---|---|---|---|---|
| animation | ✅ `IAnimationBackend` | Fake backend | ✅ adopted | no — **the model seam** |
| navigation | ✅ `INavmeshProvider`, `IDtCrowdProvider`, `IPathRegistry`, `ISceneGeometrySource` | DotRecast | ✅ adopted | ⚠ `INavmeshFactory.Build(TerrainWorld)` takes the concrete class |
| whole host capabilities | ✅ `INodeCapability` (muscle-ground, perception, navigation, animation) | SimHost | Stride | no |
| **terrain height / surfaces** | ⛔ none in use (`ITerrainProvider` dormant, never installed) | `TerrainWorld.SurfaceZ / SurfacesAt / ResolveLevel` | — | ⛔ **yes** |
| **sight / fire traces** | ⚠ three overlapping: `ILosService` (EQS), `ILosStrategy` (perception), `IRaycastBackend` (entity rays) | `TerrainWorld.SegmentBlocked / QuerySight / QueryFire` | ⚠ `StrideRaycastLosService`, `StrideRaycastBackend` — **never installed** | ⛔ yes — every host builds `TerrainWorldLosStrategy` |
| cover | ⚠ `ICoverProvider` — one real implementation, downcast by a gizmo | `TerrainCoverProvider` | — | partly |
| **hearing** | ⛔ none | distance only (`AcousticPerception.cs:131-149`) | — | — |
| entity collision shapes | ⛔ none | `PhysicsCollider` (a 2-D circle + height), read by ~20 files | Stride's own `IPhysicsBodyService` (Stride-named) | ⛔ yes |

📐 **`TerrainWorld` is used concretely in ~38 production files** outside its module: combat (`AimPoint`, `TerrainPenetration`,
`AreaEffectSystem`, `BallisticsSystem`, `FireProcessingSystem`, …), EQS (`EqsTerrainSight`, `TerrainCoverProvider`, …),
perception (`LosStrategies`, `LocalGridBuilderSystem`), squad (`DangerAlongRouteClassifier`, `DangerAreaSensorSystem`),
kinematics (`CarKinematicsSystem`, `DoorPassageSystem`), spawn (`NetworkSpawningSystem`), navigation, load, the editor's
debug API and three gizmos. ⭐ **The brain itself (CGF, AI behaviours) never touches it** — it reaches terrain only through
EQS, navigation and the raycast batch, so the brain is already engine-neutral; the gaps are in the SimHost stand-in's
consumers and in the editor.

## 2a. Where the brain assumes the simple terrain — measured `2026-10-10` (graph `search_code` over `Hrot.AI.Behaviors`, `Hrot.CGF`; then read)

⭐ The brain uses **no terrain type at all** (`search_code` for `TerrainPrism|TerrainBuilding|TerrainWalkable|Storey|GroundZ|TerrainWorld`
over the brain projects: **0 hits**). Its assumptions are about **space**, not about terrain classes:

| assumption | where | why it breaks on a real terrain |
|---|---|---|
| move destinations are 2-D with `Z = 0` | `CgfNodes.cs:281` (MoveTo), `:422` (Wander), `HillAttackTankNodes.cs:300,490`; the blueprint helper `VectorOps.Vec2` (`:14-15`) makes `Z = 0` vectors | on a bridge, a multi-storey building or an overhang a 2-D point names **several** places; "Z = 0" picks none of them |
| slot / segment geometry in the plane | `HillAttackCommanderNodes.cs:96-100`, `HillAttackTankNodes.cs:193-202` (`Vector2` distance, overshoot along the attack direction) | horizontal distance is a fair metric for a slot, but it is chosen by accident, not as a rule |
| the comment cites "§0.2" for 2-D authoring | `CgfNodes.cs:281,422`, `HillAttackTankNodes.cs:300` | ⛔ searched `docs/` and `.dev/` for that section: **not found** — the rule it cites has no home |

⭐ Already promoted to 3-D (`promote-to-3d` design): EQS results carry Z (`EqsComponentLayoutTests.EqsCognitiveBuffer_GetSpanRW_PositionZPersists`);
the motion model grounds (`R-182`, `R-249`). ⇒ the fix is small and has a rule: **a brain destination is a 3-D point taken
from where it came from** (an EQS sample, an entity, a route waypoint, a clicked map point — all carry Z); a genuinely
2-D intent ("somewhere around here") is sent as such and the motion model resolves the surface — never `Z = 0`.

## 3. The design

### 3.1 Module view — what an engine implements

```mermaid
graph TD
  subgraph consumers
    BR[brain: EQS, perception policies, squad]
    MU[SimHost muscle: kinematics, spawn, combat]
    ED[editor + map 2-D/3-D: picking, draping, terrain view]
  end
  BR --> WQ["IWorldQuery (new): ground, levels, Trace(purpose), Pick"]
  MU --> WQ
  ED --> WQ
  ED --> TG["ITerrainRenderGeometry (new): mesh + tags"]
  BR --> NAV["INavmeshProvider (exists)"]
  MU --> ANI["IAnimationBackend (exists)"]
  WQ --> SI["stand-in: TerrainWorld + Bepu index (WQ-D)"]
  WQ --> ST["Stride: reworked StrideRaycast* adapters"]
  WQ --> PE["production engine (later)"]
  TG --> SI
  SI --> SND["sound solver: straight dB, then room/portal (WQ-E)"]
```

*What the picture shows that prose hid:* an engine implements **two** new interfaces next to the existing navigation and
animation ones — and nothing above them knows which engine runs. Bepu and the sound solver live **inside** the stand-in;
a production engine replaces the whole box, not the library.

### 3.2 Classes — ⭐ AS BUILT by Q1 (`2026-10-10`)

```mermaid
classDiagram
  class IWorldQuery {
    built Q1, World/IWorldQuery.cs
    +float GroundHeightAt(x, y)
    +float SurfaceZ(x, y, zHint)
    +IReadOnlyList~float~ SurfacesAt(x, y, out groundIndex)
    +float ResolveLevel(x, y, level)
    +bool TryStandAt(x, y, zHint, out z)
    +bool SightBlocked(from, to)
    +void Trace(from, to, TracePurpose, List~TraceCrossing~ into)
  }
  class WorldQuery {
    built Q1, static
    +IWorldQuery? Of(ISimulationView view)
  }
  class TracePurpose {
    enum
    Sight
    Fire
    Sound
  }
  class TraceCrossing {
    record struct
    +float T
    +float PathMetres
    +float Loss
    +float TopZ
    +bool ClosedBarrier
    +string Kind  descriptive
  }
  class TerrainWorldQuery {
    built Q1, the stand-in
    +TerrainWorld World
    +DoorStates? Doors
    +For(world, doors) cached per thread
  }
  class TerrainWorld {
    existing; SpatialIndex (Q0)
  }
  class TerrainLosService {
    existing, now the EQS sight POLICY
  }
  class ITerrainRenderGeometry {
    built with 3-D map S1
    Identity, Build(verts, indices, kinds)
  }
  class StrideWorldQuery {
    planned Q5
  }
  IWorldQuery <|.. TerrainWorldQuery
  ITerrainRenderGeometry <|.. TerrainWorldQuery
  IWorldQuery <|.. StrideWorldQuery
  WorldQuery ..> TerrainWorldQuery : today
  TerrainWorldQuery --> TerrainWorld
  TerrainLosService --> IWorldQuery : SightBlocked
  IWorldQuery ..> TracePurpose
  IWorldQuery ..> TraceCrossing
```

*What it shows:* callers get an `IWorldQuery` from ONE place (`WorldQuery.Of(view)`), already bound to that view's doors, so no
signature carries engine state. `TerrainLosService` (EQS) is now a policy over the seam. ⚠ **Deviations from rev 1, argued:**
① `Trace` fills a `List` and returns nothing — the lists are reused per thread (R-220), a `Span` would need a capacity the caller
cannot know; ② a fast `SightBlocked` sits next to `Trace(Sight)` — perception asks the yes/no question every frame, and the full
crossing list is a diagnostic that allocates; ③ **`TryStandAt`** replaces the "inside solid?" geometry question EQS asked
(R-252: a meaning, not a footprint test); ④ `TraceResult` is gone — callers sum what they need from the crossings; ⑤ **`Pick`**
and `ITerrainRenderGeometry` move to Q2 (their first users are the editor and the 3-D map); ⑥ there is **no registered source
yet** — `WorldQuery.Of` resolves the terrain stand-in directly; the lookup a second implementation needs is added WITH that
implementation (Q5), in that one method.

### 3.3 What the interface must NOT expose — 🔒 `R-252`

| ⛔ stand-in shape | ⭐ what the interface says instead |
|---|---|
| prisms, footprints, storeys, wall panels, walkable slabs | nothing — callers ask for heights, surfaces and traces, never for geometry types |
| one flat ground, 2.5-D extrusions | `GroundHeightAt` / `SurfacesAt` answer for any shape (overhangs, bridges, caves, tunnels) |
| a fixed list of named materials | a trace reports **per-purpose** loss (`Transmittance` for sight, `AttenuationDb` for sound, penetration for fire) |
| the caller passing door states | ⛔ removed from `Trace` — doors are the implementation's business (the stand-in reads its `DoorStates`; an engine its own doors) |
| levels merged within 0.3 m | `SurfacesAt` = the walkable surfaces stacked at (x, y), lowest first; the merge distance is the stand-in's detail |
| rooms derived from walls | inside the stand-in's sound solver only; never in the interface |

## 4. DECISIONS

| # | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **WQ-A** | the seam | ⭐ **one `IWorldQuery`** (ground, levels, `Trace(from, to, purpose)` with crossings, `Pick`) + **`ITerrainRenderGeometry`** for the editor's 3-D view; registered as a world resource like `INavmeshProvider` | `TerrainWorld`'s own methods as the seam (Terrain_Height §7 rev 1) — a concrete class is not replaceable · one interface per purpose (sight, fire, sound, height) — four things for an engine to implement where one trace serves all, as Building Interiors §3a already asked |
| **WQ-B** | the ray seams that exist | ⭐ `ILosService` and `ILosStrategy` become policies over `IWorldQuery`; `IRaycastBackend` folds into it; Stride's two unadopted adapters are reworked into `StrideWorldQuery` | keeping three engine-facing ray seams — the overlap is why none of Stride's adapters was ever installed |
| **WQ-C** | moving the ~38 consumers | ⭐ module by module (combat, EQS, perception, squad, kinematics, editor), each slice green on its feature suite; `TerrainWorld` stays the stand-in's data model (`R-181`) | a big-bang switch — 38 files across lanes at once |
| **WQ-D** | the library inside the stand-in | ⭐ **BepuPhysics v2** as the spatial index under `TerrainWorldQuery`: pure C#, no native binaries (headless Linux and the cloud just work, debuggable), net8.0, allocation-free buffer pools, a ray handler that reports **every** hit with its distance (needed for materials and dB), static meshes for terrain and height. Queries only — no dynamics. A spike first (the existing terrain rails give identical answers; faster on a large terrain) | Jolt — see §4a: its distinctive features are motion and dynamics the production engine owns (`R-250`), and it adds native binaries and an interop boundary; the .NET version is NOT an argument (the user: *"we could move HROT to c# 10"*) · our own BVH — fixes the scan, not sweeps or overlaps |
| **WQ-E** | sound around corners and in buildings | ⭐ **build Building Interiors' B-6 as designed, behind `Trace(Sound)`**: (1) a **loudness model** — keep the TKB ranges but read them as "the distance where the sound falls to the hearing threshold", so wall losses in dB subtract naturally; (2) v1 straight trace summing each crossed wall's `SoundAttenuationDb` (already in `materials.json`, read by nothing today); (3) v2 the louder of the straight path and the **shortest open path** room-to-room through openings (a corner costs a diffraction loss, a closed door its dB). The heard direction is the last opening, not the source | Steam Audio (open source, Apache-2.0, a C# binding with native libraries; occlusion, transmission, pathing around corners) — built to render audio for one listener with baked probes, heavy and native for many AI listeners in a stand-in; it stays a candidate for a production implementation of the same seam · a physics library — none of them models sound; they help only with the straight trace, equally |
| **WQ-F** | entity collision shapes | ⭐ phase 2: entities join the same index as oriented boxes (from the TKB size) so `Trace` and `Pick` hit them; `PhysicsCollider`'s ~20 readers move behind the seam later | doing it now — doubles the first slice |
| **WQ-H** | the brain's 2-D assumptions (§2a) | ⭐ a destination is a **3-D point from its source** (EQS sample, entity, waypoint, map pick); a 2-D intent is sent as 2-D and resolved by the motion model; `VectorOps.Vec2` stops inventing `Z = 0`; slot geometry states "horizontal distance" as a deliberate choice. A rail runs a brain scenario on a terrain with a bridge or a multi-storey building | leaving `Z = 0` because "the motion model lifts it" — on a stacked terrain it lifts to the wrong level |
| **WQ-G** | the 3-D map | ⭐ picks with `IWorldQuery.Pick` and draws `ITerrainRenderGeometry` — the 3-D map design's §3.10 seams become these interfaces | the map reading `TerrainWorldMesh` directly — binds the editor to the stand-in |

## 4a. Bepu vs Jolt — on the user's criteria *(user, `2026-10-10`: "the simplicity of use is also a criteria … not sure how we could utilize jolt's features like vehicle controller and character controller … pure c# is a big advantage, jolt could suffer if we called thousands p/invoke calls")*

⚠ Library facts below are from the libraries' own documentation and samples as known, **not run here** — Q0 measures.

| criterion | BepuPhysics v2 | Jolt (via its C# binding) |
|---|---|---|
| what WE need: rays reporting every hit, shape sweeps, overlaps, static meshes, moving door bodies, filtering | ✅ all | ✅ all |
| terrain height | a static **mesh** built from the grid (more memory per km²) | ✅ a native **height-field shape** (compact, fast) |
| per-hit logic (materials, dB) | in our own struct handler, inlined, in C# | in a managed callback the native side calls, or hits collected natively then copied back |
| crossing a native boundary | ⭐ none | ⚠ every query; a simple blittable call costs on the order of tens of nanoseconds (thousands per tick ≈ tens of microseconds — fine); **native → managed callbacks per hit cost more**, and a native crash kills the process with no stack trace |
| packaging, cloud, debugging | ⭐ one managed package; step into it; runs anywhere .NET runs | native libraries per platform (Linux build needed for the cloud); can't step into the engine |
| setup simplicity | ⚠ some boilerplate even for queries only (callback structs, a buffer pool) | ⚠ comparable (layer filters, a body interface) |
| Jolt's extras: wheeled and **tracked vehicle** controllers, a **character controller** (stairs, slopes), ragdolls, soft bodies, cross-platform determinism | ⛔ not in the library (Bepu ships characters and a car only as **demos**) | ✅ |

⭐ **How Jolt's extras could be used — and why the lean does not take them now.** A vehicle controller would replace our
kinematic car with suspension, wheel slip and tracks; a character controller would replace the human gait with physical
stepping. ⛔ Both are **motion models** — exactly what the production engine will supply (`R-250`) — so in the stand-in they
would build a heavier second motion stack that is thrown away later, cost tuning, and bring non-determinism the rails do
not want (`R-216` "rails stay exact"). Slope pitch and roll for a vehicle needs only four ground samples, not a physics
vehicle.

⭐ **Lean: Bepu**, because for a query-only stand-in it gives everything needed with no interop, no native packaging and full
debuggability — the user's simplicity criterion. **What would flip it:** ① Q0 shows a Bepu mesh is too heavy or slow on a
large height grid where Jolt's height field is not; ② the user wants physical motion (vehicles over rough ground,
ragdolls) **in the stand-in**. Either way the switch stays inside `TerrainWorldQuery` — nothing above the interface changes.

## 5. SLICES

| slice | delivers | proves |
|---|---|---|
| **Q0b** ✅ | WQ-H: a 2-D destination flagged, resolved by the motion side — §5c | the brain is terrain-agnostic |
| **Q0** | the Bepu spike: `Trace(Sight/Fire)` + `GroundHeightAt` over Bepu inside `TerrainWorld`; timing and memory on a scaled terrain **with a large height grid**; headless cloud run | identical answers, faster, Linux, acceptable memory — otherwise §4a's flip condition ① (Jolt's height field) |
| **Q1** ✅ | `IWorldQuery` + `TerrainWorldQuery` + `WorldQuery.Of`; combat and EQS moved; `ILosService` as a policy — §5b | the busiest consumers on the seam, feature suites green |
| **Q2** ✅ | perception (`ILosStrategy`), squad, kinematics, spawn, editor debug API moved — §5c; `Pick` / `ITerrainRenderGeometry` move to the 3-D map's S1/S2 | no production `TerrainWorld` QUESTION outside the stand-in (§5c lists what stays and why) |
| **Q3** | sound v1 — the loudness model + `Trace(Sound)` straight with per-wall dB; the hearing gizmo shows the loss | a shot behind a concrete wall is heard less far |
| ↳ ✅ **Q3 v1 BUILT `2026-10-25`** (backend, AQ104 E ②, R-2079) | `TerrainWorldQuery.Trace(Sound)`: the fire trace's pieces less the ground, each its material `soundDb`; hearing applies AQ104's approved v1 — each crossing `min(dB, 6.02) × band`, so a wall or slab HALVES a high sound's carry (the full dB would deafen every stand-in house — all walls are concrete, M7). ⛔ Still open: the loudness model's full dB, the gizmo, v2 paths | 📄 [`DESIGN_Thermal_And_Acoustic_Sensing.md`](DESIGN_Thermal_And_Acoustic_Sensing.md) §8.8 |
| **Q4** | sound v2 — rooms from walls, the room/portal path (shared with blast confinement, Building Interiors W-7v2) | sound comes round a corner and through an open door; a closed door muffles it |
| ↳ ✅ **Q4 BUILT `2026-10-25`** (backend, AQ106 A–K, R-3050) | `SoundPaths.Route` over the cached `BuildingLayout` portals (Dijkstra), the louder of path and straight line, heard from the last opening; K: outdoors round ≤ 2 buildings' hulls; a solid block is two faces on the straight line | 📄 [`AQ106`](blueprints/Architect_Question_106_Sound_Paths.md) §7 |
| **Q5** | `StrideWorldQuery`; entity boxes in the index (WQ-F) | a second implementation passes the same rails |

## 5a. Q0 — the spike, as built and measured `2026-10-10` *(cloud VM, Debug build — indicative only)*

**What was built** (commit on `ui`, `FDP/Toolkits/Fdp.Toolkits.Spatial.Bepu/`, BepuPhysics `2.5.0-beta.29`, pure managed):

| piece | what it is |
|---|---|
| `ITerrainSpatialIndex` + `TerrainWorld.SpatialIndex` | an optional hook: the three segment queries visit only the index's candidates. Null (the default) = every piece, as before. It only narrows; the per-piece maths is unchanged ⇒ identical answers **by construction** |
| `BepuTerrainIndex` | a Bepu `Tree` (a bounding-volume tree) over every piece's and walkable's 3-D box, built once; a ray through it collects candidates; one buffer pool per thread (Bepu's pool is not thread-safe) |
| `BepuHeightGridProbe` | spike-only: a height grid as a Bepu mesh vs plain arithmetic, a box scan and a grid march |
| `BepuTerrainIndexTests` | in the terrain feature suite (`Fdp.Toolkits.Tests/Terrain`) |

**Results** (`dotnet test … --filter BepuTerrainIndexTests`, 5/5 passed; the terrain feature suite 190/190 unchanged):

| question | measured | verdict |
|---|---|---|
| ① identical answers | 18 000 random segments on `test-town`, `bt-range` (doors, panels, slabs) and `basic-desert`, with and without doors, plus 1 500 on a 12 800-prism town: `SegmentBlocked`, `QuerySight` (every crossing) and `QueryFire` (every crossing) **equal in every case** | ✅ R-216 holds |
| ② faster on a large town | 12 800 prisms + 40 slabs, index built in **25 ms**: a 100 m sight line **234 → 1.2 µs** (×190), fire **362 → 1.9 µs**; a 400 m line **251 → 2.1 µs** (×120), fire **428 → 4.6 µs**; **0 bytes** allocated by warm indexed queries (R-220) | ✅ two orders of magnitude |
| ③ a height grid as a Bepu mesh (2 km at 2 m, 2 M triangles) | ground trace 300 m: **2.6 µs** — but **+477 MB** of memory and a **10 s** build. The same trace by a plain **grid march: 11.9 µs, no extra memory** (the 4 MB grid), 0 disagreements. Height at a point: arithmetic **37 ns** vs a Bepu ray down 2 µs | ⛔ **not a Bepu mesh** — memory grows with the area (a 10 km terrain would need gigabytes) |

**Decision folded in:** ⭐ **Bepu indexes the OBJECTS** (buildings, walls, door leaves, slabs; later entity boxes, WQ-F) — the
×100–190 win. ⭐ **Terrain height stays a grid**: `GroundHeightAt` by arithmetic and the ground trace by a grid march, exactly
`DESIGN_Terrain_Height.md` TH-B / TH-D. ⇒ §4a's flip condition ① (Jolt's height field) is **not needed**: the march is cheap
enough and costs no memory. Bepu's simplicity, as found: the API used is small (a tree, a leaf tester, a mesh); two traps —
**triangles are one-sided** (the winding must face the ray) and **the buffer pool is not thread-safe**.

**The Windows performance run (the user's)** — Release, on the dedicated machine:
```
dotnet test FDP/Toolkits/Fdp.Toolkits.Tests/Fdp.Toolkits.Tests.csproj -c Release --filter "FullyQualifiedName~BepuTerrainIndexTests" --logger "console;verbosity=detailed"
```
The `[Q0_…]` lines carry every number above. ⚠ Debug numbers understate both paths; the ratios are the point.

⚠ **Found `2026-10-20` (backend, `CE-3279`) — the index is BUILT and ATTACHED NOWHERE.** `BepuTerrainIndex.AttachTo` has no production
caller (only `BepuTerrainIndexTests`; no host references `Fdp.Toolkits.Spatial.Bepu`), so every live segment query still scans every
piece. And the two POINT queries — `TerrainWorld.SurfaceZ` and `TerrainWorldQuery.TryStandAt` — never consult `SpatialIndex` even when
set: they loop over every prism (and `SurfaceZ` over every walkable). 📐 On demo-city an EQS point placement costs 0.4 ms (0.7 s of a
1.8 s solver tick). ⏳ Proposed in `CE-3279`: attach in `TerrainResidency` after the parse, and narrow both point queries through
the index (a degenerate segment; identical answers by the same construction as §5a ①).

✅ **BUILT `2026-10-20` (`CE-3279` (a), user-approved).** `TerrainResidency.Indexed` attaches a `BepuTerrainIndex` to every world it
publishes — the parsed terrain in `Prepare` and each obstacle bake's derived world (`BakeObstacles`), both off the main thread.
`TerrainWorld.SurfaceZ`, `SurfacesAt` and the new `InsideFootprint` (behind `TerrainWorldQuery.TryStandAt`) visit `PointCandidates(x, y)` —
the index's candidates for a vertical segment through the point, door leaves skipped, ascending. The index frees its native pool by
finalizer (a published world is never disposed: a background snapshot may still read it). ⚠ `Hrot.Core` now references
`Fdp.Toolkits.Spatial.Bepu` directly — Terrain World §3 keeps only DotRecast out of `Hrot.Core`, and Bepu lives "inside the stand-in"
whose loader `TerrainResidency` is (the "they LOAD or BUILD the stand-in" row below); ⛔ an injected factory was rejected: a host that forgot it would silently scan every piece again.
Rail: `BepuTerrainIndexTests.CE3279_PointQueries_GiveIdenticalAnswers_ThroughTheIndex` (test-town, bt-range, demo-city; 4000 points,
every hint).

## 5b. Q1 — as built `2026-10-10`

**Moved onto `IWorldQuery`** (all SimHost-side — the stand-in engine's physics and its sensors; ⭐ the brain touches no terrain:
`search_code` over `Hrot.CGF` + `Hrot.AI.Behaviors` for the terrain class, the seam and the trace calls = 0 files):

| consumer | what it asks now |
|---|---|
| `AimPoint` (aiming at the seen part of a body) | `SightBlocked`, and `TerrainPenetration` for shoot-through |
| `TerrainPenetration` (a round through walls) | `Trace(Fire)`; the doors parameter is gone — the query is bound to the view's doors |
| `AreaEffect` + `AreaEffectSystem` exposure (fragments, blast barriers, diffraction shadow) | `Trace(Fire)`; "closed barrier" read from `TraceCrossing.ClosedBarrier` (R-252) |
| `BallisticsSystem`, `ShotLog`, `HitResolutionSystem`, `FireProcessingSystem` | `WorldQuery.Of(view)`; the ground burst asks `GroundHeightAt` at the round's end |
| EQS `TerrainLosService` (now the sight **policy**), `EqsTerrainSight.TryPlace`, `PointPatternGenerators` | `SightBlocked`, `TryStandAt` |

**Still on the stand-in, named:** `AreaEffectSystem.BreachDoors` (it walks the terrain's door list — doors become entities on the
seam later); the vehicle boxes' material table in `EqsTerrainSight.Sight` (WQ-F, Q5); `TerrainCoverProvider` (it IS the stand-in's
`ICoverProvider`, built from the terrain's geometry); the eye/aim height helpers on `TerrainWorldLosStrategy` (perception, Q2).

**Gates** (T-1: the features' own suites):

| suite | result |
|---|---|
| `Fdp.Toolkits.Tests` — terrain, combat, EQS, ballistics, area effect, hit resolution, fire processing (+ 3 new `TerrainWorldQueryTests`: identity on 4 000 lines with doors, standing/heights, no allocation) | **411 / 411** |
| `Hrot.SimHost.Tests` — combat, EQS, terrain, HillAttack, translators | **125 / 125** |
| `Hrot.ClusterRunner.Integration.Tests` — EQS (single process) | **91 / 91** |
| `Hrot.ClusterRunner.Integration.Tests` — `EqsDistributedTests` (multi-node) | 24 / 25 — ⚠ `DangerAlongRoute_AcrossHosts` fails (`Expected 1, Actual 0` danger areas). **Pre-existing**: fails identically at `949ce4bae` (before Q1) and `93cbad143` (before Q0, no code of this programme). It exercises the squad danger-area code, which Q1 does not touch. Filed as `CE-1036` |

## 5c. Q0b + Q2 — as built `2026-10-10`

**Q0b (WQ-H) — a 2-D destination says "height not given".** `NavigationConstants.FlagDestinationOnSurface` (bit 1 of the
MoveTo / intent `Flags` — a flag, not a property, because a property would add a pin to every blueprint MoveTo node: the pin
schema reflects properties and `CatalogTests` pins it at 10). **One resolver**, `NavigationDestination.Of(view, mover, intent)`,
puts such a destination on the surface at (x, y) nearest the **mover's own level** through `IWorldQuery.SurfaceZ`; the muscle
reads every destination through it (`NavigationIntentBridgeSystem` — three modes and the crowd target —, `PathRequests`,
`DangerAlongRouteSolve`). The brain's four 2-D sources set the flag (`CgfNodes` MoveTo + Wander, `HillAttackTankNodes` slot +
baseline); everything else the brain sends (EQS points, entity positions) already carries a real Z. The hill-attack slot's
horizontal distance is commented as deliberate. Rail: `NavigationIntentBridgeSystemTests.Q0b` (a deck vs the ground under it,
chosen by the mover's level; the flag clear keeps Z; no world keeps the point).

⭐ **CE-3710 (`2026-12-20`, backend) — an ORDER's move keeps the order's height.** ⛔ SUPERSEDED for `PersonMove` / `PlatformMove`: *"the brain's four
2-D sources set the flag (`CgfNodes` MoveTo …)"* — the order behaviours ran the blueprint MoveTo node and so dropped the order's z; a man in a hut
ordered into the room under it was put on the ground over it (📐 `ug-underground-post`). As built: `ClassMoveOrders` → `CgfNodes.OrderMoveParams`
(x, y, **z**) → `Action_WriteOrderMoveToChannel`; `CgfNodes.OrderDestination` — a given z ⇒ the surface at (x, y) nearest it, through
`IWorldQuery.SurfaceZ`, sent as a real 3-D point (flag clear); z = 0 ⇒ the 2-D flag, as before. One channel write (`WriteMoveTo`) serves both nodes;
the blueprint MoveTo node is unchanged. ⛔ SUPERSEDED by CE-3713 (below): *"z = 0 ⇒ the 2-D flag"* and *"z = 0 still means 'height not given' on
ORDERS"* — "not given" is now its own value. Rails `OrderMoveHeightTests`.

⭐⭐ **R-3150 (user, `2026-12-20`) — z = 0 can NOT mean "height not given", on orders or anywhere.** 🔒 *"Zero altitude cannot be the convention.
There are few places on the earth where are even below the sea level."* — the Dead Sea shore, the Caspian coast, the Dutch polders: a real point
at, or below, 0 m is ordinary. ⇒ "not given" needs its OWN encoding; the user's suggestion: *"a named constant for some very low negative number or
something like that."*

⭐⭐ **CE-3713 — as built `2026-12-20` (terrain lane).** 🔒 User: *"Wouldn't sending the no height sentinel instead of 0 be closer to what it used
to be before? I guess the order needs to resolve the missing height information on its own, as the interpretation might depend on the type of the
order."* — and, of the two shapes offered: *"shared default with opt-out"*.

```mermaid
graph TD
  P2["2-D producers: [x, y] JSON · OrderPoints.Of(Vector2) · the 2-D map pick (MenuOrders) · HTTP x/y and lat/lon · a crosshair point in the air"]
  P3["3-D producers: [x, y, z] JSON (0 is real) · a crosshair HIT on a surface (PossessionStation.AimHit → CommandWheel / Designate)"]
  W["PointLink.Local.Z = WorldPoint.HeightNotGiven (−1e7, compared exactly)"]
  S["OrderPointHeights.Settle — the shared default: the surface at (x, y) nearest the unit (WorldQuery.HeightOr)"]
  K["[KeepsHeightNotGiven] field — the order settles it itself (e.g. CgfNodes.OrderDestination: the surface nearest the mover)"]
  R["the resolver's block: a real 3-D point"]
  P2 --> W --> S --> R
  W -.opt-out.-> K --> R
  P3 --> R
  subgraph "where Settle runs — every behaviour's parse"
    F1["BehaviorParams.FromBlockResolver / …Source (183 typed resolvers)"]
    F2["BehaviorParams.OverlayFlatAt(…, world, self) (raw C# resolvers)"]
    F3["the blueprint emitter's ParseParams (an asset with a point parameter)"]
  end
```

*What the picture shows that prose hid:* "not given" is settled in ONE place that every parse passes through, so a new behaviour cannot forget it;
the per-order meaning lives on the FIELD, not in 44 resolvers.

| piece | where |
|---|---|
| the value | `WorldPoint.HeightNotGiven` / `IsHeightGiven` / `HasHeight` (`Fdp.Core`) — ⛔ never compared with `<` |
| the wire | `Links.ReadLocal` reads `[x, y]` as it; `WriteLocal` writes it back as `[x, y]` — `[x, y, 0]` stays a real 0 |
| the default | `OrderPointHeights.Settle` (`Fdp.Toolkits/World`): a cold-path reflection walk with a cached plan per DTO type (lists, arrays and nested DTOs included); no world ⇒ 0 |
| the opt-out | `[KeepsHeightNotGiven]` on the field; `CgfNodes.OrderDestination` and the two "Z 0 from a squad report" sites (`DefencePlan.Grounded`, `SuppressBehavior.AimAtReported`) read the value too |
| the safety net | `CE3713_A2DPoint_NeverReachesABehaviourAsTheSentinel…`: every registered behaviour is handed `[x, y]` for every point field; a block still holding the value fails, naming it (📐 41 before, 0 after) |

⚠ **What stays 0-means-ground, outside orders** — squad contact reports (`DefencePlan`, `Suppress`: *"a reported post is 2-D — its Z is 0"*) still
write 0; they are not order points and the two readers accept both. ⛔ Rejected: a flag beside the point (every DTO and the wire would grow; the
value cannot be confused with a real height anywhere on Earth); settling in each of the 44 resolvers (86 copies, and a new behaviour could forget).

**Q2 — moved onto `IWorldQuery`:**

| consumer | asks |
|---|---|
| perception `TerrainWorldLosStrategy` (now a POLICY: eye/aim heights, body points, colliders) | `SightBlocked`; `Explain` reports `Trace(Sight)` crossings and their product (`LosPoint.TerrainTransmittance` / `Crossed` replace the terrain's own `TraceResult`) |
| squad `DangerAreaSensorSystem.ThreatOn`, `DangerAlongRouteClassifier`, `DangerAlongRouteSolve` | `SightBlocked`, `SurfaceZ` |
| `CarKinematicsSystem` (the stand-in movement model's ground) | `SurfaceZ` |
| `NetworkSpawningSystem` (birth level, every node) | `ResolveLevel` |
| editor debug API `TerrainReport` (`/terrain/levels`, `/terrain/query`, fire) and `CombatReport.Los` | `SurfacesAt`, `Trace(Sight/Fire)`, `SightBlocked` |

**Stays on the stand-in — it IS the stand-in, or a later slice owns it:**

| file | why |
|---|---|
| `TerrainResidency`, `ScenarioLoadStep`, `TerrainObjectRequests`, `StaticObstacleBake`, `RecastNavmeshFactory` | they LOAD or BUILD the stand-in (a production engine loads its own world) |
| `SpatialHashSystem`, `LocalGridBuilderSystem`, `EqsModule`'s terrain source | they size the stand-in's grids to the terrain's bounds (W9) and refit on the terrain's identity — the seam has no bounds question yet |
| `DoorPassageSystem`, `AreaEffectSystem.BreachDoors`, `DoorLeafGizmo` | they walk the terrain's door list — doors become entities on the seam later |
| `TerrainCoverProvider`, `CoverPointsGizmo` | the stand-in's own `ICoverProvider`, built from its geometry |
| `TerrainWorldGizmo` (now `TerrainPlan2D` + `TerrainLayer2D`, CE-1227), `WorldInfoReport` | they draw / report the stand-in's terrain itself — the map's terrain drawing moves with **`ITerrainRenderGeometry`** |

**Gates (Q0b + Q2):** `Fdp.Toolkits.Tests` 1251/1251 on the touched features, later **3038/3038** in full; `Hrot.SimHost.Tests`
**1177/1177** (+3 skips); `Hrot.Editor.Tests` 86/86 on the debug API; `Hrot.ClusterRunner.Integration.Tests` EQS + perception +
danger + spawn **147/149** — both reds **pre-existing at `93cbad143`**: `DangerAlongRoute_AcrossHosts` (`CE-1036`) and
`ZoneAuthoring_ObstaclePlacement_SpawnsPhysicsCollider` (`CE-1037`). ⚠ The SimHost suite reports a varying executed count
(`CE-1038`) — the missing tests pass alone.

⚠ **Deviation — `Pick` and `ITerrainRenderGeometry` are NOT in Q2.** Their first users are the 3-D map (picking, the terrain
mesh) and the 2-D map's terrain layer; building them before a consumer exists would be speculative. ⇒ they are built with the
3-D map's slices S1/S2 (`DESIGN_Map_3D_Mode.md` §3.10, WQ-G), which is where they are exercised.
✅ **`ITerrainRenderGeometry` BUILT with the 3-D map's S1 (`2026-10-10`, `DESIGN_Map_3D_Mode.md` §6a):** triangles + a kind per
triangle (ground / wall / roof — no piece kinds, R-252), reached through `WorldQuery.RenderGeometryOf(view)`; the stand-in's
`TerrainWorldQuery` implements it from its navmesh soup. `Pick` stays with S2.

## 6. NOT VERIFIED — say so before it is built on

| claim | how it is settled |
|---|---|
| ⚠ BepuPhysics v2's net8 line is the 2.5 **beta** series — pinned `2.5.0-beta.29` (`lib/net8.0`); the last stable, 2.4.0, targets net6.0 | before production use: stay on the beta or move to a stable when one ships |
| ✅ Bepu tree ray casts and mesh ray tests work as described — measured in Q0 (one-sided triangles noted) | done |
| ✅ identical trace answers vs today's scan — 19 500 segments, every crossing equal (§5a) | done |
| ⚠ performance on the dedicated Windows machine, Release | the user's run (§5a recipe) |
| ⚠ Steam Audio's custom ray-tracer callback (would let it trace through Bepu) — only an informal developer remark found | only if Steam Audio is ever chosen |
| ⚠ room detection from walls at load (Building Interiors §3a) — not built anywhere | Q4 |
| ⚠ the ~38 / ~20 file counts are grep results | each slice re-measures its module |

## 7. ⭐ GROUND SIGHT LINES AT 3 km — the max-height level *(L-5, `CE-4367`, backend `2026-11-10`; PLAN_Large_Terrain P-2; build-state: BUILT)*

**No second query path:** sight and fire still ask `IWorldQuery` → `TerrainWorld.QuerySight` / `SegmentBlocked` → `TerrainHeightGrid.Crosses`. The
change is INSIDE the ground trace's cell walk.

```mermaid
classDiagram
  class IWorldQuery { <<existing, R-253>> QuerySight · QueryFire }
  class TerrainWorld { <<existing>> SegmentBlocked · QuerySight · QueryFire }
  class TerrainHeightGrid {
    <<existing>>
    Crosses(a, b) yes/no — skips cells under the line
    Crosses(a, b, out t, out crest) — walks every cell (the reference)
    -float[] blockMax  NEW: the highest post of each 16×16 block
  }
  IWorldQuery <|.. TerrainWorld
  TerrainWorld --> TerrainHeightGrid : the ground part of a trace
```

```mermaid
sequenceDiagram
  participant Q as a sight query (any frame, any thread)
  participant G as TerrainHeightGrid.Crosses(a, b)
  Q->>G: a → b
  loop every cell the line's shadow crosses (Amanatides–Woo, unchanged)
    G->>G: the line's lowest height over this cell (its entry / exit on the walk)
    alt above its block's highest post (+ a cm margin)
      G->>G: skip: no triangle there can reach the line
    else
      G->>G: the two triangle tests (as before) — a hit returns true
    end
  end
```

**Who calls it each frame:** the perception and fire systems through `IWorldQuery`, as before; the only new per-cell work is a float compare
against a small array (5.5 km at 1 m: 344² blocks, 0.5 MB, built once at load).

**INVENTORY** (grep `\.Crosses(` + graph `trace_path Crosses inbound`): `TerrainWorld.SegmentBlocked` (`:465`, yes/no), `QueryFire` (`:545`, needs t),
the blast's diffraction (`:651`, needs the crest) ⇒ only the yes/no form skips; the two forms that report where / the crest still walk every
cell — their answers are unchanged by construction.

| # | options | measured *(Release, this VM; 2 000 random 3 km lines on scale-1's 1 m heights, eye height 1.7 m, ¼ of them to 300 m up)* | chosen |
|---|---|---|---|
| G-1 | a mip pyramid with a block-level walk · ONE level, checked per cell inside the unchanged walk | the per-cell check keeps the walk byte-identical, so the answer is the plain march's by construction (0 mismatches of 2 000; rail over 12 000 lines) | ⭐ one level, per cell — enough: |
| G-2 | — | **before** (the old yes/no trace, first hit returns): **38.7 µs** per 3 km line · **after: 3.8 µs (10×)** · the plain full march 95–132 µs | — |
| G-3 | block size | 16 cells (the lean of a small array that stays in cache); not tuned further — the trace is no longer a measurable share of a frame | 16 |

**Rail:** `GroundSightPyramidTests.CE4367_TheSkippingTrace_AnswersAsThePlainMarch` — 4 000 random lines × 3 seeds over rough 1 m ground, both
answers exercised; red-proved with a skip that ignores the margin.
