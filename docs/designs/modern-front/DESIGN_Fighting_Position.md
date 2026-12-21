<!--STATUS
state: LIVE
build-state: BUILT (backend MF-1 B-3, 2026-12-17) — §5 as built
updated: 2026-12-17
current-answer: §3 the diagrams · §4 the decisions · §5 as built
stale-below: nothing
related-designs:
  - DESIGN_Earthworks_V_Trench.md — the V trench, the board floor and climb links for people (supersedes the 45° banks for people and the ramp-and-shelter dugout)
  - PLAN_Modern_Front.md — OWNS the programme (MF-1b) and D-4 (R-4403): "the trench is a FightingPosition"
  - ../group-maneuvers/DESIGN_Defend_And_Attack_Position.md — OWNS DA-8 / DA-J, the FightingPosition's place in the defence (phase 2); this file is its build
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — OWNS the earthworks (G-26…G-28 ditch / foxhole, G-36 / V-29 / V-30 their cover points); a fighting position is DERIVED from them
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md §4c-2 — the DUGOUT (CE-13020): its front hole is a fighting position, its 2 m shelter is not (MaxDepth, DG-2)
  - ../../DESIGN_Terrain_Height.md — §10 SL-5: the earthworks' banks ≤ 45° (a man scrambles out)
  - ../../blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Modern_Front_MF1.md — H-2 / H-3 read what this publishes
  - ../../blueprints/batches/STEER_Coordinator_To_Backend_MF1_B3_Brain_Reads_No_Terrain.md — R-4405: the hole reaches the brain through the muscle
  - docs/designs/modern-front/DESIGN_Front_Line_Terrain.md — the terrain front-line: its trenches are fighting positions by construction (its scenario row 2)
-->
# DESIGN — the fighting position (MF-1 B-3, D-4, DA-8 phase 2)

🔒 User, `2026-12-17` (R-4405): *"in cluster mode, where behavior is not running on the same process as the sim host, which knows the terrain, the brain doesn't
know. The brain needs to ask using EQS query or something. Brain doesn't have access to the holes."* · D-4 (R-4403): *a FightingPosition object placed with the
earthworks: it lowers its occupant and tells the brain "I am in a hole"*.

## 1. What is already there (measured, PROBES_Trench_Slope Q4)

| | |
|---|---|
| the hole | a foxhole / ditch is a `GroundShape` (mode Ditch) carved into the height grid — the man stands on its floor (z 1.03 in a 1 m foxhole) ⇒ **he is already lowered** |
| the lip | the fire query's ground trace stops rounds at the lip — 64 % stopped vs 25 % in the open (`TerrainWorld.cs:1284`) ⇒ **already protects** |
| cover points | `TerrainCoverProvider.AddGroundCover` (CE-4593): a foxhole's four ALL-ROUND points at its centre, a ditch's points along both banks — served to EQS by `CoverPointsGenerator` |
| the gap | ⛔ nothing tells the BRAIN he is in a hole, where its lip faces, how deep it is; ⛔ nothing lets a brain find a FREE hole |

## 2. INVENTORY (`2026-12-17`)

`search_graph name_pattern=".*(Fighting|Foxhole|Earthwork|Trench|Occupant|Dugout).*" label=Class` → **0**. `.*Cover(Point|Provider|Generator).*` → `CoverPoint`
(+ `CoverKind` {Cover, WindowFiring}), `CoverPointsGenerator` (filters by `Kind` — the window-firing templates use it), `TerrainCoverProvider`, `ManualCoverProvider`,
`CoverPointsGizmo`. Replication precedent for a small per-man state: `EntityHostileActTranslators` (CE-4628, the `dtGesture` shape: `SimDescriptors`, an
`AllDescriptors` id, egress on change + ingress). ⚠ Index coverage cannot be checked through the CLI.

## 3. The design

```mermaid
classDiagram
    direction LR
    class GroundShape { <<existing>> Ditch mode: foxhole / ditch / at-ditch }
    class TerrainCoverProvider { <<existing>> AddGroundCover · AddFightingPositions NEW }
    class CoverKind { <<enum, existing>> Cover · WindowFiring · FightingPosition NEW }
    class CoverPointsGenerator { <<existing>> Kind = FightingPosition · FreeOnly NEW }
    class FightingPositionOccupant { <<component NEW, unmanaged, replicated>> At · LipFacing · Depth · Kind }
    class FightingPositionOccupancySystem { <<system NEW, SimHost, serial>> a man ON a fighting point, below its lip ⇒ the component; else none }
    class EntityFightingPositionTranslators { <<NEW, NED>> dtFightingPosition egress (muscle owner) · ingress (CGF) }
    GroundShape <.. TerrainCoverProvider : derives the points
    TerrainCoverProvider --> CoverKind
    CoverPointsGenerator ..> TerrainCoverProvider
    FightingPositionOccupancySystem ..> TerrainCoverProvider : the SAME points
    FightingPositionOccupancySystem --> FightingPositionOccupant : writes (muscle)
    EntityFightingPositionTranslators ..> FightingPositionOccupant
```
*What the picture shows that prose hid:* there is no second "hole" model — the earthwork is the position, its points are cover points of a new kind, and the ONE
cover database serves both the occupancy test (muscle) and the brain's search (EQS, solved on SimHost).

```mermaid
sequenceDiagram
    participant SH as SimHost (muscle)
    participant W as wire (dtFightingPosition)
    participant CGF as CGF (brain)
    SH->>SH: FightingPositionOccupancySystem: his feet within 0.8 m of a FightingPosition point, his z below its lip by ≥ 0.5 m
    SH->>SH: Add / Set FightingPositionOccupant {At, LipFacing, Depth, Kind} (or Remove)
    SH->>W: egress on change (owner: the muscle)
    W->>CGF: ingress ⇒ the same component on the brain's replica
    CGF->>CGF: H-2 / H-3 read it — never the terrain (R-4405)
    CGF->>SH: EQS ask: CoverPointsGenerator Kind=FightingPosition, FreeOnly, radius R
    SH-->>CGF: the nearest free holes (the SimHost solver answers — the CE-3249 path)
```
*What it shows:* both things a brain needs cross the process boundary on paths that already exist (component replication, the EQS solver); the brain reads no geometry.

```mermaid
graph TD
    LOAD[terrain load / ground-shape change] --> TCP[TerrainCoverProvider: + FightingPosition points]
    SHK[SimHost kernel, post-movement serial phase] --> OCC[FightingPositionOccupancySystem]
    OCC --> COMP[FightingPositionOccupant on the man]
    COMP --> EGR[NED egress, SimHost]
    EGR --> ING[NED ingress, CGF] --> BRAIN[H-2 / H-3 brains]
    BRAIN -->|EQS sensor| SOLVER[SimHost EQS solver] --> TCP
```
*What it shows:* who runs each piece each frame — the occupancy system is SimHost's (where the terrain is); CGF only ingests.

## 4. Decisions — leans (backend's call within D-4; the user rules what crosses lanes)

| # | decision | lean | rejected (one line each) |
|---|---|---|---|
| **FP-1** | what IS the fighting position | ⭐ the earthwork itself (a Ditch-mode ground shape: foxhole, ditch, at-ditch) — "one pick places both" by construction; no new world entity | a separate entity placed beside the earthwork: two things to keep in step, and the editor pick must place both (the handoff's own concern) |
| **FP-2** | its occupant points | ⭐ `CoverKind.FightingPosition` points from `TerrainCoverProvider`: a foxhole's centre (its lip facing its heading's front and back — a pair); a ditch / trench a bay every `Spacing` m on its floor, a pair facing each bank | a separate occupant list: a second spatial index of the same holes |
| **FP-3** | the brain's readable state | ⭐ `FightingPositionOccupant` (unmanaged, recorded, replicated, muscle-owned): `At` (the point), `LipFacing` (unit, horizontal), `Depth` (m, lip − floor), `Kind` (foxhole / trench) — present only while he is IN it | a flag on an existing component: hides what H-2 needs (the lip's direction) · the brain reading the terrain: R-4405 |
| **FP-4** | "in it" | ⭐ feet within 0.8 m (horizontal) of a fighting point AND his z below the ground at the lip by ≥ half the depth; tested in a SERIAL post-movement system (it adds / removes a component — never in the parallel phase, CLAUDE.md) | a per-entity parallel write: adding components mid-phase is forbidden |
| **FP-5** | finding a free hole (EQS) | ⭐ the existing `CoverPointsGenerator` with `Kind = FightingPosition` and `FreeOnly` (no live man within 0.8 m of the point) — a template `FindFightingPosition` beside `FindWindowFiringPosition` | a new query path: "extend the existing EQS generators; no second query path" (the steer) |
| **FP-6** | the editor pick | ⭐ nothing to add: placing a Foxhole / Ditch already places the earthwork (FP-1) | a UI step to place a position object: unneeded once FP-1 holds |
| **FP-7** | proof across processes | ⭐ an `EqsDistributedTests`-style rail (the CE-3249 precedent): a CGF brain's ask answered by the SimHost solver; and the occupant component arriving on the CGF replica through NED | the single-process editor only: the brain could read the terrain there by accident (the steer) |

## 5. As built `2026-12-17` (backend)

| | as built | where / rail |
|---|---|---|
| FP-1 / FP-2 | ⭐ `FightingPositions.Of` (`Fdp.Toolkits/Terrain/FightingPositions.cs`) — THE derivation; Ditch-mode shapes 0.9–1.8 m deep; a foxhole's pair, a trench bay every 2.5 m (a pair facing each bank) | `FightingPositionTests` |
| FP-3 | ⭐ `FightingPositionOccupant` — component id **195** (the backend block 434–449 was full; 195 measured production-free on ten lanes, only a test struct sits on it); muscle-group (`HrotOwnershipGroups`), registered in `HrotSharedComponentRegistry`; `dtFightingPosition` **270** (backend's ordinals from 264), egress on change + one Kind-0 "over" sample when he leaves (the `dtDescent` shape), ingress removes on Kind 0 | `FightingPositionReplicationTests`, the descriptor-map and role-group rails |
| FP-4 | ⭐ `FightingPositionOccupancySystem` — serial, `GroundKinematicsModule` post-simulation after `CarKinematicsSystem`; writes only bodies this node owns; off in a replay; 0 B per steady frame (positions rebuilt only when the terrain instance changes) | `FightingPositionTests.AManOnTheFloorIsInIt…` |
| FP-5 | ⭐ `CoverKind.FightingPosition` points (`TerrainCoverProvider.AddFightingPositions`); `CoverPointsGenerator.FreeOnly` (a per-thread scratch of the occupants' points, the query-per-call shape `VehicleCover` already uses); template `FindFightingPosition` (`0x9E1FAE0E`) | `FightingPositionTests.TheCoverDatabase…`; ⚠ `CE4593_ADitchGivesCover…` now counts the foxhole's four COVER points by kind (the two new points sit there too) |
| FP-7 | ⭐ across processes: `EqsDistributedTests.CE13010_AHoleReachesTheBrainThroughTheMuscle…` (SimHost + CGF over DDS) — the solver answers the brain; the occupant arrives on the replica | passed `2026-12-17` |
| H-2 (behaviors) | ⭐ the brain READS FP-3: `PeekAndFireNodes.TakeTheHole` — a man with the occupant mark fights from `At` as a stance peek, its stances from `Depth` and his eye heights (the 1.0 m foxhole: prone below the lip, crouched to fire; deeper: crouched below, standing to fire), never relocated out (`DESIGN_Peek_And_Fire.md` §10.9 G1 — CE-13010); `ShelterFromAirNodes` crouches and holds in it under a drone (CE-13009) | `PeekAndFireNodesTests.CE13010_…`, `ShelterFromAirNodesTests.CE13009_…`; `front-foxhole-vs-rifle` row (3) |
| CE-3586 (behaviors) | ⭐ a man IN the hole who knows of an enemy (seen or heard) fights from it with no task, and his fight never ends "quiet" while he knows one — the lip stops every round (`CoverFightConditions.InAHoleKnowingAnEnemy`; `DESIGN_Peek_And_Fire.md` §10.9 G1 — CE-3586) | `BasicInfantrySopTests.CE3586_…`; `front-foxhole-vs-rifle` 3/3 |
