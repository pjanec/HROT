<!--STATUS
state: LIVE
updated: 2026-12-19
build-state: DESIGN
current-answer: §0 (decisions) · §3 (the model) · §4 (the ground rule) · §7 (moving rooms and their riders) · §9 (build order and proof)
stale-below: nothing yet
known-conflict: ../../blueprints/batches/NOTE_Coordinator_To_Backend_Side_Dugout_Earth_Lid.md — leans to an EARTH LID (a slab over a carve) and asked that terrain holes wait for the user; the user decided for the ground exception (§0, R-3131), so the lid is rejected (§2)
related-designs:
  - ../modern-front/DESIGN_Earthworks_V_Trench.md — §11 OWNS the side dugout v1 (CE-3590, a carve + a thin roof); this design REPLACES its shape with a buried building (§6)
  - ../modern-front/DESIGN_Trench_Fighting.md — §14.4 OWNS the bunker (a house sunk to board level, kept as is, B-7); the side dugout's role in the trench fight
  - ../../DESIGN_Building_Interiors.md — OWNS the building template (storeys, walls, openings, stairs, per-storey floor rings); a buried building is that template, placed below the ground
  - ../../DESIGN_World_Query_Seam.md — OWNS IWorldQuery; its §"one flat ground" row already promises tunnels from SurfacesAt; this design is how
  - ../../DESIGN_Terrain_Height.md — OWNS the height grid and the ground trace (H2); §4 here changes what the trace counts as earth
  - ../engineering/DESIGN_Bridge_Laying.md — §3 OWNS entity-owned walkable decks per view (DeckTable); the moving-room table (§7) is its moving sibling
  - ../../DESIGN_Entity_Interactions.md — §7 OWNS embarking (IsEmbarkedTag = a SEAT); §7.3 here says why a lift rider is NOT embarked
  - ../modern-front/DESIGN_Earthworks_V_Trench.md — §8 V-2 OWNS the climb links (CE-13037), the precedent for the lift links (§7.5)
-->
# Buried buildings, tunnels and moving rooms

**Rows:** CE-3591 (buried buildings and tunnels) · CE-3592 (moving rooms: lifts and the tunnel train). **Lane:** backend (the behaviour step in
§7.5 is the behaviours lane's, or reviewed by it).

## 0. Decisions *(the user, `2026-12-19`)*

| | 🔒 the user, verbatim |
|---|---|
| D-1 the ground stays untouched | *"Tunnels do not modify the ground above them. They are invisible from top, which is exactly what we want here."* |
| D-2 an exception, not digging | *"Can't we support tunnels without digging in the ground? The ground level is the surface level, and no one knows that under it there is something."* |
| D-3 one go, a whole underground building | *"We need to implement it for tunnels in one go."* · *"we could do a full underground level using that, even multi-level, basically a house which is underground, including ramps, including internal walls, even with windows"* |
| D-4 rising out without a sunken ring | *"best if that kind of underground building can actually rise up from the terrain just without the terrain being sunken around it"* |
| D-5 entrances | a tunnel to a trench wall or a hillside; from the top *"a small room with stairs. Or even a zigzag stairs … a shaft"* |
| D-6 moving rooms | *"It carries the passengers inside, and the passengers are not fixed inside. They can still move. They are just restricted by the walls around"* |
| D-7 the rider is told | *"think about how to tell the man, the soldier, or the vehicle that it is inside a lift cabin or on the platform"* |

## 1. INVENTORY *(queries run `2026-12-19`)*

| query | total | what it found |
|---|---|---|
| `search_code "[Tt]unnel"` + `grep -rli tunnel docs` | 0 code · 20 docs | no tunnel in the engine; OSM `tunnel` tags kept and skipped (`DESIGN_Terrain_OSM_Bridges.md` D-1); `DESIGN_World_Query_Seam.md:199` promises tunnels |
| `search_graph Class .*(Elevator\|Lift\|Platform\|Ferry\|Carrier\|Riding\|Passenger\|Deck).*` | 31 | no lift / moving floor. Seats: `PassengerBuffer`, `IsEmbarkedTag`, `OpenPassengerCabin`, `PersonCarrier`. Decks: `DeckTable`, `DeckGeometry`, `BridgeLaying.LaidDeckPlan` (static once laid). Unreal `UHrotRiding` = seats |
| `grep "public struct .*(Embark\|Aboard\|Board\|Mount\|Carried)"` | 12 | `IsEmbarkedTag` is the only "aboard" marker — 251 non-test reads |
| `grep OffMesh` | 10 files | `RecastNavmeshBaker.cs:704` takes off-mesh links; `JumpLinks` (CE-4623), `ClimbLinks` (CE-13037); `DoorAwareQueryFilter` opens a link flag per agent (`NavDoorways.cs:620`); `OffMeshLinkDetectionSystem` publishes `OffMeshTraversalStartedEvent` |
| `TerrainBuildingExpander` read | 1 | explicit `BaseZ` (`:89`), a ground-storey floor slab whenever the base is off the ground (`:129`), per-storey `floor` rings that leave holes (stairwells), stairs → ramps to `toStorey`, `Pad` separate |
| `DoorStates` read (`TerrainObjects.cs:68`) | 1 | the per-thread, per-view bundle every ground reader takes: doors, damage, craters, felled trees, decks, solids — each its own cache, a new bundle only when one changes |

⚠ `check_index_coverage` is not available through the CLI, so the absence rows above cannot claim completeness.

## 2. Claim table

| the design rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| a man on a floor under the ground stays on it | ✅ `TerrainWorld.SurfaceZCore` takes the highest surface within his step (`Consider`, `:1454`) — the ground above is out of reach | ✅ `DESIGN_World_Query_Seam.md:199` |
| floors under the ground are already levels −1, −2 | ✅ `TerrainWorld.SurfacesAt` keeps a `below` list (`:734`) | ✅ `DESIGN_Add_Entity_Picker.md` §2b–§2c |
| the ground trace ignores a point under the ground today | ✅ `TerrainHeightGrid.Crosses` returns false when an end is under (`:219`) — a man in a hollow would be seen through earth | ⛔ searched; a deliberate "malformed query" choice, no underground use foreseen |
| a building can stand at any depth, no levelling | ✅ `BaseZ` explicit; `Pad` separate (`TerrainBuildingExpander.cs:32, :89`) | ✅ `DESIGN_Building_Interiors.md` |
| a storey can leave a shaft open | ✅ per-storey `floor` rings (`:131`); `house-2f` leaves its stairwell open | ✅ `DESIGN_Building_Interiors.md` §3a |
| a lift rider must not be `IsEmbarkedTag` | ✅ `CarKinematicsSystem.cs:243` `.Without<IsEmbarkedTag>()` — an embarked man does not walk; 251 reads treat him as seated (hidden when enclosed, impacts skipped) | ✅ `DESIGN_Entity_Interactions.md` §7.2a (a seat) |
| per-view dynamic pieces have one home | ✅ `DoorStates` (doors, decks, solids …) | ✅ `DESIGN_Bridge_Laying.md` §3 |
| the navmesh can carry a lift link | ✅ `RecastNavmeshBaker.cs:704`, flags filtered per agent (`NavDoorways.cs:620`) | ✅ CE-13037 V-2 (climb links) |
| the navmesh soup's ground triangles can be dropped per place | ⚠ they are built per cell by `TerrainWorldMesh.Build` with tags (`:42`); the cut is not built yet | ⛔ none |
| vehicles ride the ground the same way as men | ⚠ `CarKinematicsSystem` moves both; vehicle hull ground (`HullSurfaceZ`) not measured for a floor under ground | ⛔ none |
| the proven solution | moving platforms: a kinematic body; whoever stands on it inherits its motion each tick ("movement base"); paths cross it by a link with a wait; landing doors interlocked. Hollows: a void volume subtracted from the terrain (Unreal landscape holes + interior meshes). **Adopted**: both fit the per-entity rule (the car writes itself, each rider writes himself) and need no rebake | — |

**Rejected — one line each**

- **Earth lid** (coordinator's lean): a slab over a carve. It sinks the ground on the 1 m grid and changes the terrain, which the user ruled out (D-1, D-2).
- **Dig and fill flush:** the same objection. The 1 m grid also smears a 1 m doorway into a ~3 m notch.
- **A separate hollow shape:** a second kind of room, while buildings already are rooms (shared-not-duplicated).
- **Reusing `IsEmbarkedTag` for riders:** it is a seat. The rider would stop walking and be hidden (§7.3).
- **A navmesh that moves with the car / a rebake per move:** too slow. A link is the standard answer and already exists here.

## 3. The model

```mermaid
classDiagram
    class BuildingTemplate {
      <<existing>>
      storeys, walls, openings, stairs, floor rings, roof
    }
    class Placement {
      <<existing>>
      BaseZ, Pad, Label, TemplateName
      +Buried : bool  NEW
    }
    class BuriedVolume {
      <<new>>
      Footprint : Vector2[]
      FloorZ : float
      CeilingZ : float
      Building : int
    }
    class TunnelFeature {
      <<new>>
      Path : Vector2[]
      Preset : infantry or vehicle
      makes a corridor template
    }
    class TerrainWorld {
      <<existing>>
      Prisms, Walkables
      +Buried : BuriedVolume[]  NEW
      SurfaceZ() SurfacesAt() SegmentBlocked()
    }
    class TerrainHeightGrid {
      <<existing>>
      Crosses(a, b)
    }
    class TerrainWorldMesh {
      <<existing>>
      Build() soup for navmesh and drawing
    }
    TunnelFeature ..> BuildingTemplate : generates
    BuildingTemplate --> Placement
    Placement "1" --> "0..*" BuriedVolume : one per storey when Buried
    TerrainWorld "1" o-- "0..*" BuriedVolume
    TerrainWorld --> TerrainHeightGrid : the ground trace
    TerrainHeightGrid ..> BuriedVolume : earth does not count inside
    TerrainWorldMesh ..> BuriedVolume : drops ground triangles inside
```

*What the picture shows that prose hid: the only new data is a list of volumes on the world. A buried building is an ordinary placement with one
flag, and a tunnel is a template generator, not a new piece kind.*

| piece | rule |
|---|---|
| **buried building** | a building placement with `Buried`: no pad, `BaseZ` below the ground. Each storey whose space reaches under the ground gives one `BuriedVolume` (footprint, floor, ceiling) |
| **tunnel** | a feature along a line. It generates a corridor template (walls both sides, floor, a ceiling slab only where its top is above the ground). Presets: infantry 1.2 × 2.0 m, vehicle 4.0 × 3.5 m. Its END is OPEN where it meets air (no end wall) |
| **entrance, side** | a tunnel whose open end reaches the trench face or the hillside. The ground inside its volume does not count, so the face has a doorway, with the earth left above it as the lintel |
| **entrance, top** | storeys above the ground: a hut over a stair, or a stack of small stair rooms (zigzag). Ordinary storeys, ordinary stairs |
| **rising out** | the storeys above the ground are ordinary. The ground meets the walls unchanged because there is no pad (D-4) |
| **joining** | a tunnel's open end against a buried building's door is a corridor into a room. The rooms and doors come from the template, so the room survey sees them (grenade in, then clear) |

## 4. The ground rule — **earth is solid everywhere except inside a buried volume**

| reader | today | with the rule |
|---|---|---|
| sight / fire / blast — `TerrainHeightGrid.Crosses` via `TerrainWorld.GroundCrosses` | a line dipping under the ground is blocked; an END under the ground ⇒ "malformed", never blocked | the line is blocked where it is under the ground **and outside every volume**. An end inside a volume is legal. An end under the ground outside every volume stays malformed |
| standing — `SurfaceZCore` | ground + floors within the step | unchanged for floors. The ground is no candidate where the point is inside a volume and the ground there lies between its floor and ceiling (the ground passing through a room is not a floor) |
| levels — `SurfacesAt` | ground = level 0, floors below = −n | unchanged |
| navmesh soup — `TerrainWorldMesh.Build` | every ground cell's two triangles | a triangle whose centre lies inside a volume's footprint AND between its floor and ceiling is dropped (it is no floor and no obstruction) |
| the drawn ground (editor) | the same soup | the same cut, so the ground shows a hole where it passes through a room or a doorway |
| the wire (gateway) | parts | `BuriedVolume` sent as a part, so the IG punches its landscape where the ground lies inside it and draws the building as today |

⭐ **Cost — the hot path.** The rule is checked only where the trace already found the line under the ground: a short list of volumes, an
AABB test, then a footprint test. A world with no buried building skips it (an empty array). Nothing allocates (R-2084).

```mermaid
sequenceDiagram
    participant S as Sensor / fire
    participant W as TerrainWorld.SegmentBlocked
    participant G as TerrainHeightGrid.Crosses
    participant B as BuriedVolume list
    S->>W: from (outside, on the ground) to (man in a buried room)
    W->>G: Crosses(from, to)
    G->>G: walk cells, line under ground at cell k
    G->>B: inside any volume at this point?
    B-->>G: no (it is in the earth beside the room)
    G-->>W: crosses = true
    W-->>S: blocked
    Note over S,B: through the doorway the under-ground stretch lies INSIDE the tunnel volume, so B answers yes and the walk goes on
```

*What the picture shows: the volume check sits inside the existing walk, at the moment the walk already knows the line is under the ground. No new pass.*

## 5. Who calls it each frame

```mermaid
graph TD
    FE[FeatureExpander.OfKind] -->|tunnel, side-dugout| TT[TunnelFeature: corridor template]
    TT --> TBE[TerrainBuildingExpander.Expand]
    TBE -->|Buried placement| BV[TerrainWorld.Buried]
    BV --> SB[SegmentBlocked / GroundCrosses]
    BV --> SZ[SurfaceZCore]
    BV --> TWM[TerrainWorldMesh.Build]
    TWM --> NAV[RecastNavmeshBaker - baked at load]
    TWM --> DRAW[editor ground mesh]
    SB --> PER[perception, fire, blasts - every tick]
    SZ --> CK[CarKinematicsSystem - GroundKinematicsModule, every tick]
    FE --> GW[ScenarioTerrain.PartsOf - gateway parts]
```

*Every reader is reached through the world the terrain is built into once. No per-frame system is added for buried buildings; they are static.*

## 6. The side dugout as the first use

The CE-3590 v1 shape (a carve to board level, a thin roof) is **replaced**. The new side dugout is:
- a one-room buried building: floor at the board level − the step, about 2 m headroom, earth walls (`log-earth`), no roof (the ground is the cover);
- a 1 m infantry tunnel from the boards' edge to its door;
- a short ramp in the tunnel from the board level down to the floor (D-5's step down).

Unreal-ig's addendum 2 asks for exactly this: a room under untouched ground entered by a doorway in the trench wall.

## 7. Moving rooms — lifts and the tunnel train

### 7.1 The car

```mermaid
classDiagram
    class MovingRoom {
      <<new, unmanaged, recorded>>
      Template : FixedString32
      Position : WorldPoint
      Yaw : float
      LastDelta : Vector3
      LastYaw : float
      Stop : byte
      Door : byte
    }
    class MovingRoomTrack {
      <<new, unmanaged>>
      Kind : Vertical or Path
      Stops : fixed list of points
      Speed : float
    }
    class MovingRoomTable {
      <<new, per view, in DoorStates>>
      cars : the car pieces in world space this tick
      SurfaceOf(x, y, z)
      Blocks(from, to)
    }
    class DoorStates {
      <<existing>>
      Doors Decks Solids Craters ...
      +Moving : MovingRoomTable  NEW
    }
    class MovingRoomSystem {
      <<new>>
      moves each car along its track
      opens and closes landing doors
    }
    class OnMovingFloor {
      <<new, unmanaged, recorded>>
      Room : Entity
    }
    MovingRoomSystem --> MovingRoom : writes its own car
    MovingRoomSystem ..> MovingRoomTrack
    DoorStates *-- MovingRoomTable
    MovingRoomTable ..> MovingRoom : reads, tick-start view
    OnMovingFloor --> MovingRoom : the car under the rider
```

| piece | rule |
|---|---|
| car template | the building-template vocabulary for ONE storey: a floor ring, walls with openings (an optional door), no roof needed. Small: a lift cabin, a platform (floor only), a train car |
| track | vertical (a shaft: stops are floor heights) or a path (a tunnel line: stops are stations) |
| `MovingRoomSystem` | moves each car toward its next called stop at its speed, writing its own `MovingRoom` (position, `LastDelta`). At a stop it opens the car door and that stop's landing door (door entities, as today); it leaves only when both are shut, and a door shuts only when its doorway is clear |
| `MovingRoomTable` | the cars' floors and walls in world space for this tick, built from the tick-start view. `SurfaceZCore` / `SurfacesAt` take a car floor as a candidate surface; `SegmentBlocked` and movement treat car walls as panels and the car door as a door leaf. It rebuilds only on a frame where a car moved (the `DeckTable` / `CraterTable` caching shape); a steady frame reuses it with 0 B |

### 7.2 The rider

```mermaid
sequenceDiagram
    participant C as MovingRoomSystem (car entity)
    participant T as MovingRoomTable (tick-start view)
    participant R as CarKinematicsSystem (rider, own entity)
    Note over C: tick n
    C->>C: move the car, LastDelta = this tick move
    Note over R: tick n+1 (reads the tick-start view)
    R->>T: car floor under me? (my OnMovingFloor.Room)
    T-->>R: car k, LastDelta d
    R->>R: position += d (carried)
    R->>R: walk as ordered, walls of car k stop me
    R->>T: SurfaceZ: the floor under my feet now
    alt floor is car k's
      R->>R: keep OnMovingFloor(Room = k)
    else floor is a landing or the ground
      R->>R: remove OnMovingFloor (stepped out)
    end
```

*What the picture shows: the rider reads the car's last move and writes only himself, so the parallel rule holds with no command buffer. The
cost is a one-tick lag (2–3 cm at lift speed), absorbed by the step height and the wall tolerance.*

### 7.3 Telling the man or the vehicle — `OnMovingFloor`, NOT `IsEmbarkedTag` (D-7)

| | `IsEmbarkedTag` (existing) | `OnMovingFloor` (new) |
|---|---|---|
| means | in a SEAT: the carrier owns his position | standing on a car's floor: he owns his position; the car only adds its motion |
| movement | `CarKinematicsSystem` skips him (`:243`) | moves normally, plus the car's `LastDelta` |
| seen / hit | hidden when the cabin is enclosed | seen and hit through the car's openings, like anyone (the car's walls block sight) |
| set by | `EmbarkExecutor` (a command) | the rider's own movement step, when the floor it chose belongs to a car. Added WITH its value, removed when he steps off |
| who reads it | 251 sites | the rider's own carry step; the room survey (a man in a lift "is in" that car); the display (riders move with the car between frames); the AI's lift step (§7.5) |
| a vehicle | — | the same component on a vehicle on a freight lift or a flatcar: its kinematics add `LastDelta` the same way (⚠ the vehicle half is measured in the build, §9) |

"Inside a cabin" vs "on a platform" is a property of the car's template (walls or not), read through `Room`, so one component covers both.

### 7.4 The shaft

A shaft is a room of a building or a buried building whose storeys leave its floor out (per-storey floor rings, `house-2f`'s stairwell shape).
Each storey has a landing door into it. The car is a `MovingRoom` on a vertical track at the shaft's centre, with stops at the storeys' floor heights.

### 7.5 Paths and the AI

| piece | rule |
|---|---|
| lift links | an off-mesh link between every pair of a track's stops (landing to landing, station to station), new flag `Lift`, opened by the filter for every man and for vehicles that fit the car (the `Jump` / `Climb` precedent) |
| crossing | `OffMeshTraversalStartedEvent` on a `Lift` link starts the ride step: call the car, wait for the landing door, walk in, wait for the target stop, walk out. Behaviour code ⇒ the behaviours lane builds it, or it is written as a generic crossing step and reviewed there |
| a possessed man | walks in and out himself; the car is called from a landing button (a player interaction) — later |

## 8. On the wire and in the IG

| what | how |
|---|---|
| buried building | its building parts as today + one `buried` part per volume (the IG cuts its landscape where the ground lies inside the volume and draws the interior) |
| tunnel | the generated corridor as building parts + its volumes |
| moving room | an entity: its kind and position replicated like any entity's; the IG gets a car kit. Riders are ordinary people |

## 9. Build order and proof

| # | item | proof (rails red-proved; scenario rows) |
|---|---|---|
| 1 | `BuriedVolume` + `Placement.Buried` + the ground rule in the trace and `SurfaceZCore` | sight and fire from outside into a buried room blocked; from the trench straight through a tunnel opening clear; 1.5 m beside the opening blocked; from above blocked; a world without volumes: the same answers as before and 0 B per steady query |
| 2 | the navmesh / drawn-ground cut | a path from the trench into the room exists and passes the opening; no path elsewhere; the ground around unchanged (heights sampled before and after) |
| 3 | the tunnel feature (presets) + the side dugout rebuilt on it | `front-side-dugout`: the runner reaches the floor; realism row: a man inside is never seen except through the doorway |
| 4 | an underground building template with a stair shaft to a surface hut | the room survey clears an underground room (ClearRoom); a scenario: a squad through a trench tunnel into a two-storey underground building |
| 5 | `MovingRoom` + `MovingRoomTable` + `MovingRoomSystem` + `OnMovingFloor` | a man rides between floors and walks out; he cannot leave through a wall or a shut landing door; seen only through the car's opening; 0 B per steady frame; `stepped-hash.py --threads 1,4,8` equal |
| 6 | lift links + the ride step | an AI man ordered to another floor rides the lift; a train car carries men between two stations |
| 7 | vehicles on a car | a vehicle rides a freight lift — or a measured report of what the vehicle kinematics lacks |
| 8 | notes | unreal-ig: the `buried` part, the landscape holes, the car kit |
