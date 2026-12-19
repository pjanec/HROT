<!--STATUS
state: LIVE
updated: 2026-12-19
build-state: DESIGN
current-answer: §0 (decisions) · §3 (the model) · §4 (the ground rule) · §7 (moving buildings and their riders) · §2a (the open points, measured) · §9 (build order and proof)
stale-below: nothing yet
known-conflict: ../../blueprints/batches/NOTE_Coordinator_To_Backend_Side_Dugout_Earth_Lid.md — leans to an EARTH LID (a slab over a carve) and asked that terrain holes wait for the user; the user decided for the ground exception (§0, R-3131), so the lid is rejected (§2)
related-designs:
  - ../motion-models/DESIGN_Motion_Domains.md — OWNS the motion domains (Ground, Air, Naval-later) whose bodies move a framed building; the carry pass (§7.3) runs after all of them
  - ../air-attack/DESIGN_Air_Operations.md — OWNS the air bodies (AirMotionModule) that carry a transport aircraft's framed building; §7.3 here orders the rider carry after it
  - ../group-maneuvers/DESIGN_Building_Clearing.md — OWNS the room clearing a buried or moving building's rooms take part in
  - ../modern-front/DESIGN_Earthworks_V_Trench.md — §11 OWNS the side dugout v1 (CE-3590, a carve + a thin roof); this design REPLACES its shape with a buried building (§6)
  - ../modern-front/DESIGN_Trench_Fighting.md — §14.4 OWNS the bunker (a house sunk to board level, kept as is, B-7); the side dugout's role in the trench fight
  - ../../DESIGN_Building_Interiors.md — OWNS the building template (storeys, walls, openings, stairs, per-storey floor rings); a buried building is that template, placed below the ground
  - ../../DESIGN_World_Query_Seam.md — OWNS IWorldQuery; its §"one flat ground" row already promises tunnels from SurfacesAt; this design is how
  - ../../DESIGN_Terrain_Height.md — OWNS the height grid and the ground trace (H2); §4 here changes what the trace counts as earth
  - ../engineering/DESIGN_Bridge_Laying.md — §3 OWNS entity-owned walkable decks per view (DeckTable); the moving-room table (§7) is its moving sibling
  - ../../DESIGN_Entity_Interactions.md — §7 OWNS embarking (IsEmbarkedTag = a SEAT); §7.3 here says why a lift rider is NOT embarked
  - ../modern-front/DESIGN_Earthworks_V_Trench.md — §8 V-2 OWNS the climb links (CE-13037), the precedent for the lift links (§7.5)
-->
# Buried buildings, tunnels and moving buildings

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
| D-8 platforms, cabins, ships, aircraft | *"the possibility for the moving platform to not be a closed car itself. Just a moving platform. As well as a closed cabin with inner doors, or at least with inner opening"* · *"soldiers are traveling on a board of a ship … Or even on the board of a flying aircraft … these both have their own movement"* |
| D-9 ONE concept | *"they basically behave like a building which is moving … The best would be if we find some unifying concept. Not a set of exceptions for everything."* |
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
| the navmesh soup's ground can be cut at a buried volume | ✅ ONE place makes a ground cell (`TerrainWorldMesh.AddGroundCell`, `:368`) and it already drops cells under solids and water (`GroundBins.Excluded`); ⚠ cells are ≥ 2 m (`DefaultCellSize` = max(2, extent / 256), `:25`) ⇒ a cell must be CLIPPED against the volume, never dropped whole (§2a) | ⛔ none |
| vehicles find floors through the same query | ✅ a hull's point height reads decks first (`TerrainWorldQuery.HullPointZ` → `TerrainWorld.DeckSurfaceAt`, `:532`); its wall test is `HullClearance.StepBarrier` over `IWorldQuery` ⇒ a deck or wall the query knows is a vehicle's too | ✅ `DESIGN_Bridge_Laying.md` §3 (decks) |
| the proven solution | moving platforms: a kinematic body; whoever stands on it inherits its motion each tick ("movement base"); paths cross it by a link with a wait; landing doors interlocked. Hollows: a void volume subtracted from the terrain (Unreal landscape holes + interior meshes). **Adopted**: both fit the per-entity rule (the car writes itself, each rider writes himself) and need no rebake | — |

**Rejected — one line each**

- **Earth lid** (coordinator's lean): a slab over a carve. It sinks the ground on the 1 m grid and changes the terrain, which the user ruled out (D-1, D-2).
- **Dig and fill flush:** the same objection. The 1 m grid also smears a 1 m doorway into a ~3 m notch.
- **A separate hollow shape:** a second kind of room, while buildings already are rooms (shared-not-duplicated).
- **Reusing `IsEmbarkedTag` for riders:** it is a seat. The rider would stop walking and be hidden (§7.2).
- **A navmesh that moves with the car / a rebake per move:** too slow. A link plus a mesh baked once in the frame is the standard answer.
- **A class per kind (lift, platform, ship, aircraft):** five exceptions where one concept, a building with a frame, covers all (D-9).
- **The rider copying the frame's last move:** one tick behind, about 1 m on a flying aircraft (§2a ⑤). The carry runs after the frames move.

## 2a. The open points — measured *(`2026-12-19`)*

| # | question | 📐 measured | ⇒ design |
|---|---|---|---|
| ① | does the slope rule hold a man at a tunnel opening? | the 45° rule acts only when the man is within 0.15 m of the ground at BOTH ends of a step (`CarKinematicsSystem.cs:1052`, `GroundGrade.OnGround`). At an opening the trench wall's ground is centimetres over his feet for the first step ⇒ **yes, it would hold him** (the CE-3589 bunker shape) | `OnGround` is false inside a volume where the ground lies in its band (§4) |
| ② | can the navmesh's ground be cut at a buried volume? | one maker of ground cells (`AddGroundCell`), already cutting cells under solids and water; cells are ≥ 2 m, map / 256 on big maps | clip the cell against the footprint; dropping whole cells would open a hole wider than the doorway (§4) |
| ③ | what stops a man at a wall? | the navmesh path (a radius short of walls); a step is traced against closed barriers only when avoidance bent it (`:1094`, CE-2304) | inside a moving building there is no world navmesh ⇒ every step of a man aboard is traced (§7.4) |
| ④ | can vehicles stand in it? | a hull reads decks first (`HullPointZ` → `DeckSurfaceAt`) and its wall test goes through `IWorldQuery` | a moving building's decks and walls in the query serve vehicles with no vehicle-side change (§7.1); a vehicle driving onto a frame needs a link, like a man |
| ⑤ | can a rider just copy the frame's last move? | people and ground vehicles move BEFORE aircraft in one phase (`SimHostCoreLogicPack.cs:149`, `:152`) ⇒ one tick behind, ~1 m at 70 m/s | the carry pass runs after every mover (§7.3) |
| ⑥ | can paths be found inside a ship / aircraft? | the provider holds one world mesh per layer (`DotRecastNavmeshProvider.cs:269`, a dictionary of meshes) ⇒ a second provider over a mesh baked in the frame can be built | ⚠ routing a rider's path query to it: not measured — first step of the navigation item (§9) |
| ⑦ | does a door close only when its doorway is clear? | searched the door code: no occupancy check before closing | built with the lift (§7.5) |
| ⑧ | does anything move a ship? | `MotionDomain.Naval` exists, marked "later" (`Locomotion.cs:17`); no model | a ship is a framed entity a naval model will move; until then it can be moved by a track (a path) |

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
| navmesh soup — `TerrainWorldMesh.AddGroundCell` | every ground cell's two triangles (cells ≥ 2 m) | a cell whose ground passes between a volume's floor and ceiling is CLIPPED: the part inside the volume's footprint is cut out and the rest is emitted as triangles (the ground there is no floor and no obstruction) |
| the slope rule — `GroundGrade.OnGround` | a man within 0.15 m of the ground at both ends of a step meets the 45° rule (`CarKinematicsSystem.cs:1052`) | inside a volume, the ground between its floor and ceiling is not "the ground" — `OnGround` says no, so the trench wall over a tunnel opening cannot hold a man on the threshold (§2a ①) |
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

## 7. Moving buildings — lifts, platforms, cabins, ships, transport aircraft

### 7.0 The one concept *(user, `2026-12-19`)*

> 🔒 *"The ship has top level board, but also some levels under, so they basically behave like a building which is moving. The same for an
> aircraft … The best would be if we find some unifying concept. Not a set of exceptions for everything."*

⭐ **A building has a FRAME.** Today every building's frame is the world: it is expanded once, baked, static. A **moving building** is the SAME
template expanded once in its own frame and attached to an ENTITY; each tick its pieces stand where that entity's transform puts them. Nothing
else differs: storeys, rooms, walls, doors, windows, stairs, floors come from the one `TerrainBuildingExpander`.

| it is | the template | the entity that moves it (its OWN motion) |
|---|---|---|
| a lift cabin | one storey: floor, walls, an inner door or a plain opening | a track entity (a vertical shaft) — `TrackMotionSystem` (new, the only new mover) |
| a lift / freight platform | one storey: a floor ring only (railings = low walls, optional) | the same track |
| a tunnel train car | one storey: floor, walls, side openings / doors | a track along a path (stations) |
| a ship | deck + storeys below (cabins, corridors, stairs) | a `Naval` body (⚠ no naval motion model exists yet — `Locomotion.cs:17` "later") |
| a transport aircraft | two storeys (cargo deck, upper deck), a ramp | an `Air` body — `AirMotionModule` |
| a truck bed, a flatcar | a floor ring | a ground vehicle — `GroundKinematicsModule` |

⇒ ⭐ **one new world piece-source (the moving-building table), one rider component, one carry pass.** Every kind above is data: a template + a
TKB / scenario field naming it on the entity. The buried building (§3) and the moving building are the same template with a different placement.

```mermaid
classDiagram
    class BuildingTemplate {
      <<existing>>
      storeys, walls, openings, stairs, floor rings
    }
    class TerrainBuildingExpander {
      <<existing>>
      Expand(template, placement) pieces
    }
    class FramedBuilding {
      <<new, unmanaged, recorded, on the moving entity>>
      Template : FixedString32
      Doors : ulong  door bits
    }
    class FramePieces {
      <<new, built once per template>>
      local prisms, panels, walkables, door leaves
      local navmesh
    }
    class MovingBuildingTable {
      <<new, per view, in DoorStates>>
      FramePieces placed by each entity Transform
      SurfaceAt  Blocks  DeckAt
    }
    class DoorStates {
      <<existing>>
      Doors Decks Solids Craters
      +Moving : MovingBuildingTable  NEW
    }
    class Aboard {
      <<new, unmanaged, recorded, replicated>>
      Frame : Entity
      Local : Vector3
      LocalYaw : float
    }
    class RideCarrySystem {
      <<new, after every motion system>>
      world pose of each rider = Frame transform x Local
    }
    TerrainBuildingExpander --> FramePieces : expands at the origin
    FramedBuilding --> FramePieces : by template
    DoorStates *-- MovingBuildingTable
    MovingBuildingTable ..> FramedBuilding : the entity Transform, this tick
    Aboard --> FramedBuilding : the frame he stands in
    RideCarrySystem ..> Aboard
```

*What the picture shows: the static world and a moving building share the expander and the template; only WHERE the pieces stand differs
(baked once vs. placed each tick). There is no lift class, ship class or aircraft class.*

### 7.1 The table and its readers

`MovingBuildingTable` holds, per framed entity, its `FramePieces` and its transform this tick. Every reader that already takes the per-view
`DoorStates` (`TerrainObjects.cs:68`) reads it too, through the same entry points, so no caller changes:

| reader | uses the moving building as |
|---|---|
| `SurfaceZCore` / `SurfacesAt` (men) and `DeckHeight` / `HullPointZ` (vehicles, `TerrainWorld.cs:532`) | floors and decks in world space — a man stands on a ship's deck, a truck on a ferry's car deck |
| `SegmentBlocked` | its walls, closed doors and leaves block sight and fire; its openings let them through |
| `CrossesClosedBarrier` / `HullClearance.StepBarrier` | its walls and closed doors stop a step |
| the room survey | its rooms are rooms (a ship's cabin is cleared like a house room) |

📐 **Cost (R-2084):** the pieces are NEVER moved. Each template's `FramePieces` carry their own spatial index in the frame's coordinates,
built once. The table holds only each framed entity's transform and world box, refilled in place each tick (no allocation). A query tests the
box, transforms the point or segment into the frame, and asks the local index. So a carrier with hundreds of rooms costs one transform
per query that reaches it, and a world with no framed entity has an empty table.

### 7.2 The rider — `Aboard`, NOT `IsEmbarkedTag` (D-7)

| | `IsEmbarkedTag` (existing) | `Aboard` (new) |
|---|---|---|
| means | in a SEAT: the carrier owns his position | standing in a moving building: he walks; the frame carries him |
| movement | skipped by `CarKinematicsSystem` (`:243`) | walks normally; every step traced against walls (§7.4) |
| seen / hit | hidden when the cabin is enclosed | seen and hit through the building's openings, like in a house |
| position | the carrier's seat offset | `Local` (his pose in the frame); world = frame transform × `Local` |
| set by | `EmbarkExecutor` | his own movement step: the floor under his feet belongs to a framed entity ⇒ added WITH its value; a floor of the world ⇒ removed |
| a vehicle | — | the same component (a truck on a ferry, a jeep in the aircraft's cargo deck) |

⭐ Seats stay for what they are (a pilot, strapped-in troops, a paradrop jump order). A man can be seated or aboard, never both.

### 7.3 Order in the frame — **the carry runs after every mover**

📐 **Measured:** people and ground vehicles move BEFORE aircraft, in the same phase (`SimHostCoreLogicPack.cs:149` then `:152`). A rider who
copied the frame's LAST move would lag one tick: ~1 m at 70 m/s. ⇒ the standard order (a character ticks after its movement base):

```mermaid
sequenceDiagram
    participant CK as CarKinematicsSystem (riders walk, ground vehicles drive)
    participant AM as AirMotionModule / TrackMotionSystem (frames move)
    participant RC as RideCarrySystem (riders, own entity)
    participant T as MovingBuildingTable
    Note over CK: frame start, every frame where it was at the end of the last
    CK->>T: floor and walls of my frame, at its frame-start pose
    CK->>CK: walk, step traced, Local updated
    AM->>AM: aircraft / lift / ship moves (writes its own Transform)
    RC->>RC: world pose = Frame Transform x Local (this frame's)
    Note over RC: no lag, rider and frame agree at the end of every frame
```

*What the picture shows: the rider writes only himself in both passes, and reads his frame's transform AFTER it moved — a declared read of a
component an earlier system wrote, which the parallel rule allows.*

### 7.4 Walking inside — the step trace and the local navmesh

📐 **Measured:** a walker following his path is kept off walls by the NAVMESH (a body radius short of them); only an avoidance-bent step is
traced against closed barriers (`CarKinematicsSystem.cs:1094`). A moving building has no place in the world navmesh. ⇒

| | rule |
|---|---|
| every step of a man `Aboard` is traced | against the frame's walls and closed doors (the CE-2304 trace, for every step, not only bent ones) |
| paths inside a big frame (ship, aircraft) | a NAVMESH BAKED ONCE PER TEMPLATE in its own frame (`FramePieces`), queried in local coordinates. 📐 `DotRecastNavmeshProvider`'s constructor takes any meshes (`:269`), so a second provider per template can be built; ⚠ pointing a rider's path query at it is not measured — the build's first navigation step |
| small frames (a lift cabin, a platform) | no navmesh: a straight walk to a point in the frame, guarded by the trace |
| moving between frames | off-mesh links: the lift links of §7.6, and a link from a quay / ramp to a ship's or aircraft's door when it is stopped there |

### 7.5 Doors and openings

| | rule |
|---|---|
| the frame's own doors (a cabin's inner door, a ship's hatches, an aircraft ramp) | bits in `FramedBuilding.Doors`; the table builds their leaves at the frame's pose. Plain openings need nothing |
| landing doors | doors of the STATIC building that holds the shaft (existing door entities) |
| the interlock | a lift leaves a stop only with its door and the landing door shut; ⚠ **a door that closes only when its doorway is clear does not exist** (searched: no occupancy check before a door closes) ⇒ built with the lift |

### 7.6 The shaft, the lift links and the AI

| | rule |
|---|---|
| the shaft | a room of a static or buried building whose storeys leave the floor out (per-storey floor rings — `house-2f`'s stairwell shape) |
| the car | a framed entity on a vertical track, stops at the storeys' floor heights |
| lift links | off-mesh links between every pair of stops, new flag `Lift`, opened for men and for vehicles that fit (the `Jump` / `Climb` precedent, `NavDoorways.cs:620`) |
| the ride step | on `OffMeshTraversalStartedEvent` for a `Lift` link: call the car, wait for the doors, walk in, wait for the stop, walk out. Behaviour code ⇒ behaviours lane (or a generic crossing step they review) |

### 7.7 Across nodes

`Aboard.Local` is replicated, so another node shows the rider at ITS replica of the frame × his local pose — the standard answer (relative
movement replicated on a moving base). Without it, a rider and a frame owned by different nodes would drift apart by the two replicas'
smoothing. ⚠ Ownership of riders vs. frames is not measured beyond this; checked in the build on a split cluster.



### 7.8 The frame's own look — the hull from outside, the rooms from inside *(user, `2026-12-19`)*

> 🔒 *"imagine the ship is an entity already, which has its own model … it needs to be rendered from outside as a ship and from inside as a
> building with walls, inner walls."*

⭐ Yes: the ship entity IS the frame, and its interior is the building attached to it. Two sources of looks, one of geometry:

| | simulation (sight, fire, walking) | drawn by |
|---|---|---|
| the hull's outer shell (the template's outer walls, the deck's top) | solid pieces of the template | ⭐ **the entity's own model** — the shell pieces are marked *drawn by the entity* |
| inner walls, floors, stairs, doors | solid pieces of the template | the building parts, under the entity's actor (the IG) / at its transform (the editor) |

📐 **The precedent exists:** a piece that is solid for the navmesh and sight but drawn by its entity — `DrawnByEntity` (CE-4656, the parked car;
CE-4692 BL-13, a laid bridge's deck; `TerrainWorldMesh.cs:68, :100`). A template marks its shell `drawnByEntity`, and the same rule applies
inside a frame. The ship's model and the template's outer walls must agree in shape; the template is the truth for the simulation.
⚠ How the IG shows the interior when the camera is inside the hull (a cut-away, back faces, a separate interior level) is unreal-ig's call.

### 7.9 A room in a room, a frame in a frame *(user, `2026-12-19`)*

> 🔒 *"What if there is a tunnel, and in the tunnel there is a train where each car is our moving platform? … A room inside a room?"*

⭐ Yes, by the same rules, with ONE addition: **frames nest.** `Aboard` is on anyone or anything standing in a frame, and a frame entity can
itself be `Aboard` another frame (a train car in a tunnel is NOT aboard anything; a jeep in an aircraft is; a lift cabin inside a ship is).

| case | what it is |
|---|---|
| a train in a tunnel | the tunnel is a STATIC buried building (the world frame); each car is a vehicle entity on a track with a framed cabin. A man in a car is `Aboard(car)`. The car's floor is above the tunnel's floor, so `SurfaceZ` (highest within the step) puts him on it; the car's walls and the tunnel's walls both block; the ground does not count inside the tunnel's volume (§4) |
| walking from car to car | the end openings of coupled cars meet within a step; the floor under his feet changes frame, so his own step re-marks him `Aboard(the next car)` — the same rule as stepping out of a lift |
| a jeep in an aircraft, a lift cabin in a ship, a plane on a carrier's deck | the inner frame is `Aboard` the outer one; a man in it is `Aboard` the inner one |
| the carry | `RideCarrySystem` runs **by depth**: frames aboard nothing first, then what stands in them, then what stands in those (each pass per-entity, writing only itself). A man in a jeep in an aircraft is placed after the jeep, the jeep after the aircraft. Depth capped (4) — a deeper chain is refused at boarding |
| sight and fire | a ray is tested against every frame whose box it crosses, in any order: the walls of the car, of the tunnel and of the world all block |

```mermaid
graph TD
    W[world frame: terrain + static and buried buildings - the tunnel]
    T[train car entity - FramedBuilding cabin, on a track, aboard nothing]
    A[transport aircraft - FramedBuilding, Air body, aboard nothing]
    J[jeep - Aboard aircraft, itself a frame with a floor]
    M1[man - Aboard train car]
    M2[man - Aboard aircraft]
    M3[man - Aboard jeep]
    W --> T
    W --> A
    A --> J
    T --> M1
    A --> M2
    J --> M3
```

*What the picture shows: one tree of frames rooted in the world; the carry walks it top-down by depth; nothing in it is specific to trains,
ships or aircraft.*

## 8. On the wire and in the IG

| what | how |
|---|---|
| buried building | its building parts as today + one `buried` part per volume (the IG cuts its landscape where the ground lies inside the volume and draws the interior) |
| tunnel | the generated corridor as building parts + its volumes |
| moving building | an entity with `FramedBuilding`: its template's parts are sent ONCE in the frame (the same building parts), attached to the entity; the IG draws them under the entity's actor. Riders are ordinary people whose `Aboard.Local` is replicated |

## 9. Build order and proof

| # | item | proof (rails red-proved; scenario rows) |
|---|---|---|
| 1 | `BuriedVolume` + `Placement.Buried` + the ground rule in the trace and `SurfaceZCore` | sight and fire from outside into a buried room blocked; from the trench straight through a tunnel opening clear; 1.5 m beside the opening blocked; from above blocked; a world without volumes: the same answers as before and 0 B per steady query |
| 2 | the navmesh / drawn-ground cut | a path from the trench into the room exists and passes the opening; no path elsewhere; the ground around unchanged (heights sampled before and after) |
| 3 | the tunnel feature (presets) + the side dugout rebuilt on it | `front-side-dugout`: the runner reaches the floor; realism row: a man inside is never seen except through the doorway |
| 4 | an underground building template with a stair shaft to a surface hut | the room survey clears an underground room (ClearRoom); a scenario: a squad through a trench tunnel into a two-storey underground building |
| 5 | `FramedBuilding` + `FramePieces` + `MovingBuildingTable` in `DoorStates` + `Aboard` + `RideCarrySystem` + `TrackMotionSystem` | a man rides a platform and a cabin between floors and walks out; he cannot leave through a wall or a shut door; seen only through the openings; on an aircraft at 70 m/s he stays inside the cabin (no lag); 0 B per steady frame; `stepped-hash.py --threads 1,4,8` equal |
| 6 | lift links + doors that close only when clear + the ride step | an AI man ordered to another floor rides the lift; a train car carries men between two stations |
| 7 | the local navmesh per template | an AI man aboard a two-storey transport aircraft walks from the cargo deck up the stairs to the upper deck while it flies |
| 7a | vehicles aboard | a jeep drives up the ramp into the aircraft and is carried; a truck on a flatcar |
| 8 | notes | unreal-ig: the `buried` part, the landscape holes, a framed building drawn under its entity |
