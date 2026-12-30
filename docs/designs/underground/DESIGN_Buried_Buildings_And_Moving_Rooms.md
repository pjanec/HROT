<!--STATUS
state: LIVE
updated: 2026-12-24
build-state: ⭐ §7.13 editor authoring BUILT (ui, 2026-12-24, CE-6621…6624) · STAGE D BUILT (terrain 2026-12-22, CE-3613…3618 — §7.6b AS BUILT; CE-3610 C6 open) · C5 slice 1 BUILT (2026-12-22, CE-3609 — a frame's doors, §7.5a AS BUILT) · STAGE A BUILT (backend, 2026-12-19, CE-3593…3600; §4.1 AS BUILT) · STAGE B BUILT (2026-12-20; B1 §3.1, B2 §6.1, B3 §6.2 AS BUILT; §8.1 the record for clients BUILT) · STAGE C BUILDING (C1 §7.1a, C2 §7.1b, C3 §7.2b, C4 §7.3a AS BUILT) · stages D–E DESIGN
current-answer: ⭐ §7.6a stage D + §7.6b AS BUILT (terrain, the lifts and the train) · §0 (decisions) · §3 + §3.1 (the model, the tunnel as built) · §4 (the ground rule) · §6.1 (the side dugout as built — §6's heights are SUPERSEDED) · §7 (moving buildings and their riders) · §2a (the open points, measured) · §9 → the PLAN (stages, tasks, scenarios)
stale-below: nothing yet
known-conflict: ../../blueprints/batches/NOTE_Coordinator_To_Backend_Side_Dugout_Earth_Lid.md — leans to an EARTH LID (a slab over a carve) and asked that terrain holes wait for the user; the user decided for the ground exception (§0, R-3131), so the lid is rejected (§2)
related-designs:
  - ../city-life/DESIGN_City_Pattern_Of_Life.md — §8: underground garages (D-3) and car-park lifts; cars created and removed on hidden levels
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — §17: a station is a placed entity wearing its building template, as TR-1's lift car does
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS a moving building under water: dry inside, a ladder climbed while it moves (DESIGN, 2026-12-24)
  - ../../blueprints/Architect_Question_103_Idle_Life.md — OWNS idle life (the restless step); it holds the step while a man is Aboard a frame (CE-2605)
  - ../../DESIGN_Add_Entity_Picker.md — OWNS the picker's groups and Map Graphics; §7.13 here adds the two cars to it and drops the cabin templates from Buildings
  - ../naval/DESIGN_Swimmers_On_The_Navmesh.md — OWNS how a swimmer finds his way round a vehicle in the water (slow hulls carved into the infantry mesh, a hull detour at sea)
  - ../vehicle-tactics/DESIGN_Vehicle_Collisions.md — OWNS a vehicle against a vehicle; generalises §7.10a's put-back (FrameContacts) to every HROT hull
  - ../airborne/DESIGN_Airborne_Insertion.md — §10 AB-7: a paratrooper stick leaves over the C-130's rear ramp
  - ../naval/DESIGN_Fighting_Aboard.md — uses frames for a bus and a gunboat's deck; proves §7.4b's open item (walking a path on a turning frame)
  - ../naval/DESIGN_Vehicles_With_Decks.md — OWNS a frame whose carrier is a VEHICLE (a boat, a truck): the measured seams (riders vs their own vehicle, hulls vs walls, depth on a deck) and the ramp as a shaped opening, not a §7.5 door (pending the user, D-1)
  - ../naval/DESIGN_Water_And_Boats.md — OWNS what moves a framed ship or landing craft on water (NavalMotionModel, the water surface, sinking, beaching, swimming) — §7's ship / stage E
  - ../motion-models/DESIGN_Link_Traversal.md — OWNS crossing a link over time; §7.6's lift ride is its Lift kind (LT-10)
  - PLAN_Buried_And_Moving_Buildings.md — OWNS the stages, tasks (CE-3593…CE-3626), success conditions and feature scenarios of this design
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
  - ../IG/DRAFT_Unreal_Image_Generator.md — U-35 OWNS how Unreal draws a buried volume (the landscape cut in MF_HrotGroundCut, the room from inside)
  - ../modern-front/DESIGN_Earthworks_V_Trench.md — §8 V-2 OWNS the climb links (CE-13037), the precedent for the lift links (§7.6)
-->
# Buried buildings, tunnels and moving buildings

**Rows:** CE-3591 (buried buildings and tunnels) · CE-3592 (moving rooms: lifts and the tunnel train). **Lane:** backend (the behaviour step in
§7.6 is the behaviours lane's, or reviewed by it).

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
| D-10 tilted floors | *"Of course the riders should stand on a tilted floor. And they stand upright, vertically, always. And when they are lying, they follow the tilt. Similarly like vehicles follow the terrain"* |
| D-11 earth over a room | a buried room keeps at least ~1 m of earth over it (lean approved: *"Okay, yes. In usual cases."*); the side dugout's entrance is the exception (§6) |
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
| ⑦ | does a door close only when its doorway is clear? | searched the door code: no occupancy check before closing | built with the lift (§7.5, §7.10) |
| ⑧ | does anything move a ship? | `MotionDomain.Naval` exists, marked "later" (`Locomotion.cs:17`); no model | a ship is a framed entity a naval model will move; until then it can be moved by a track (a path) |

## 2b. Independent review — findings and where they are answered *(`2026-12-19`)*

An independent reviewer read this design against the code: 13 findings, 10 confirmed in code. The two that changed the design most were
re-checked (`BallisticsSystem.cs:304, :345`; `EmbarkedStateSystem.cs:24`).

| # | finding | answered in |
|---|---|---|
| R1 | a round stops at the ground by its OWN point test (`BallisticsSystem.cs:304`, `:345`), not the sight trace ⇒ nobody could fire into a tunnel mouth | §4 — one shared `InEarth(point)` test, used by the trace AND ballistics |
| R2 | more ground readers: drone impact (`DroneImpactSystem.cs:110`), the crater trace (`GroundDamage.cs:362`, `TerrainWorld.cs:929, :937`), the river step (`CarKinematicsSystem.cs:1075`), spawn points (`SpawnPoints.cs:72, :114`), cover points (`TerrainCoverProvider.cs:135`), the under-fire eye (`UnderFireSight.cs:48, :54`) | §4 table |
| R3 | craters skip any building footprint in 2-D (`GroundDamage.cs:205-221`) ⇒ no craters over a tunnel gives it away | §4 — height test; a crater deeper than the earth over a room breaks into it |
| R4 | "which building am I in" is 2-D (`BuildingLayout.cs:457`; 9 callers: sound, room alert, aim point, terrain-change check) | §4 — a height argument; the callers audited |
| R5 | `EmbarkedStateSystem` already carries seated passengers, in Input, a frame early ⇒ a separate rider carry would be a second one | §7.3 — ONE carry after all motion for seats and `Aboard` |
| R6 | `DoorStates` is immutable once returned and held per batch; a table changing every tick breaks it or allocates | §7.1 — frame poses in their own double-buffered per-tick array, beside the bundle |
| R7 | door bits would be a second door system (and walls out of reach of breaching) | §7.5 — frame doors and panels in the EXISTING door and damage tables, keyed (frame, index) |
| R8 | rooms are cached per static building ⇒ a ship's cabins are no rooms | §7.1 — one room layout per template, asked in frame coordinates |
| R9 | aircraft write pitch and roll | §7.2a — tilted floors, men upright, the prone follow the tilt (D-10) |
| R10 | replication / save / a destroyed frame undesigned; `Entity` handles do not cross nodes | §7.7 |
| R11 | off-mesh links exist only in the bake (`RecastNavmeshBaker.cs:708`) | §7.4 — boarding a moving frame is a behaviour step; lift links stay (the shaft is static) |
| R12 | the walk, trajectories, look and impact systems are world-space; items, bodies, grenades never marked | §7.4, §7.10 |
| R13 | a moving wall sweeping a man; 1 cm of earth stops everything; the ceiling-below-ground invariant; a stale § reference; no module diagram for §7 | §7.10, §4 (minimum earth), header fixed, §7.11 |
| ✓ | the reviewer also showed the ground mesh ALREADY has an exclusion-polygon cut (`GroundBins._cutPolys`, `TerrainWorldMesh.cs:420-470`) | §4 — the volume clip EXTENDS it |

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

### 3.1 AS BUILT — stage B1, the tunnel (backend `2026-12-19`, CE-3601)

⛔ **SUPERSEDED in the table above:** *"infantry 1.2 × 2.0 m, vehicle 4.0 × 3.5 m"* — the infantry headroom is `TerrainBuildingExpander.PassableHeadroom` = **2.1 m** (CE-3700); the widths are **clear** widths and the vehicle's is **4.2 m** (4.0 measured: NO route on the Vehicle layer — its agent radius is 1.8 m, eroded by cells).

```mermaid
graph TD
    F["Ground feature, template tunnel-infantry / tunnel-vehicle[-open|-open-a|-open-b], line"] --> T["FeatureExpander.Tunnel (UndergroundFeatures.cs)"]
    T -->|"one per straight segment"| C["Corridor(): inline 1-room building, buried, baseZ = floor, props.mouths"]
    C --> P["parser: BuriedVolumesOf(.., mouths) → one BuriedVolume per segment"]
    P --> W["TerrainWorld.Buried (stage A's ground rule, mesh clip, sight, sound, cover)"]
```

*What the picture shows: nothing new downstream of the parser — a tunnel is stage A's buried building, generated.*

| rule | as built |
|---|---|
| authoring | LINE feature `Ground` with template `tunnel-infantry` (1.2 clear × 2.1) or `tunnel-vehicle` (4.2 clear × 3.5); `pad` = the cover, default `MinEarthCover` 1.0 m |
| depth | ceiling = **lowest ground under the line** − cover; ONE floor for the whole line (`ceiling − headroom`). The mouth zone of each END (`MouthLength` + the bank's ramp, `MouthRamp` = half width + headroom + cover) is NOT measured, so a tunnel is sized by the ground it lies under, never by the pit it opens into |
| segments | a polyline = one corridor per straight segment, end to end, **MITRED on the bisector at each bend** (CE-3703), at most `MaxTunnelTurn` = 90° per point (sharper ⇒ refused, naming the point). ⛔ SUPERSEDED: *"a bend is two boxes meeting at a corner, the outer corner earth"* — measured in review: each leg's long wall then ran across the other leg's passage and a 90° corner pinched to ~0.6 m (`TunnelTests.CE3703_*`) |
| ends | an end whose natural ground is above the ceiling gets an END WALL; one that meets air is OPEN. ⚠ the expander sees only the BASE world's ground, so an end opening into a pit or trench carved by a ground shape must say so: template suffix `-open` (both), `-open-a` / `-open-b` |
| ⭐ a trench end *(CE-6598, `2026-12-23`)* | an INFANTRY end inside a V trench (the composition's `ditch` features, named to the expander by every composer — `OverlayExpansion.TrenchesOf` — or a base world's carved V) opens at the trench's BOARDS: stepped boxes (the dugout's shape, ≤ 0.35 m steps, 0.5 m treads, bare where over the ground) go from the edge of the boards — past their end when the tunnel runs along the trench — down to the tunnel's floor, and the tunnel starts at their foot; no end wall. Too short to step down ⇒ refused. ⛔ SUPERSEDES for a trench: "an end opening into a pit or trench must say so" (a PIT still does) |
| earth cover | the parser's cover rule is waived within `MouthLength + MouthRamp` of an OPEN end (`props.mouths` = x, y, ramp) |
| the ground shapes | a BURIED building is **no island** for them (`TerrainWorldMerge.IslandsOf`, the parser's carve): the pit at a mouth is carved up to and over it. ⛔ before this the pit kept the natural ground in the footprint + 1 m, so the tunnel's mouth was a wall of earth |
| proof | `TunnelTests`: corridor + walls + earth; open end + route; vehicle layer; refusal; the two-pits shape; CE-3703 the bend (90° and 30°: route, the outer corner is passage) and the >90° refusal |

## 4. The ground rule — **earth is solid everywhere except inside a buried volume**

| reader | today | with the rule |
|---|---|---|
| ⭐ **the one test — `InEarth(point)`** | — | NEW on the world: a point is in earth when it is under the ground AND outside every volume. Every reader below asks it; ⛔ no reader re-derives it |
| sight / blast — `TerrainHeightGrid.Crosses` via `TerrainWorld.GroundCrosses`, and the crater trace `CraterTable.GroundCrosses` (`GroundDamage.cs:362`, used at `TerrainWorld.cs:929, :937`) | a line dipping under the ground is blocked; an END under the ground ⇒ "malformed", never blocked | the line is blocked where it is `InEarth`. An end inside a volume is legal. An end under the ground outside every volume stays malformed. Both traces |
| fire — `BallisticsSystem` (`:304`, `:345`) | a round stops where it passes under `GroundHeightAt` | stops where it passes into earth (`InEarth`): into a tunnel mouth it flies on; inside a tunnel it stops at the earth ceiling and walls |
| drones — `DroneImpactSystem` (`:110`) | crashes at `GroundHeightAt` | crashes into earth (`InEarth`): an FPV drone can fly into a dugout's doorway |
| craters — `GroundDamage` (`:205-221`) | skipped over any building footprint (2-D) | skipped only where the burst is over a building's FLOOR at its height; a crater whose depth reaches a volume's ceiling BREAKS INTO it (the volume's top is opened there: a hole in the ground, drawn, and sight/fire pass) |
| the river step — `CarKinematicsSystem` (`:1075`) | refused under a river footprint at the ground | not refused inside a volume (a tunnel under a river) |
| spawn / cover / under-fire eye — `SpawnPoints` (`:72, :114`), `TerrainCoverProvider` (`:135`), `UnderFireSight` (`:48, :54`) | at the surface | at the floor the query names (`SurfaceZ` with the level / the asker's height); cover points generated on buried floors too |
| which building — `BuildingLayoutCache.BuildingAt` (`BuildingLayout.cs:457`; 9 callers incl. `SoundPaths`, `RoomAlert`, `AimPoint`, `TerrainChangeCheck`) | 2-D footprint test | takes the height: inside only between the building's lowest floor and its top. Each caller passes its z |
| standing — `SurfaceZCore` | ground + floors within the step | unchanged for floors. The ground is no candidate where the point is inside a volume and the ground there lies between its floor and ceiling (the ground passing through a room is not a floor) |
| levels — `SurfacesAt` | ground = level 0, floors below = −n | unchanged |
| navmesh soup — `TerrainWorldMesh.AddGroundCell` | every ground cell's two triangles (cells ≥ 2 m); cells under a solid or water dropped by `GroundBins` (`_cutPolys`, `:420-470`) | ⭐ EXTEND `GroundBins`' cut (no second mechanism): a volume's footprint joins the cut polygons wherever the ground lies between its floor and ceiling, and the cut CLIPS the cell (the part outside emitted as triangles) instead of dropping it by its centre |
| the slope rule — `GroundGrade.OnGround` | a man within 0.15 m of the ground at both ends of a step meets the 45° rule (`CarKinematicsSystem.cs:1052`) | inside a volume, the ground between its floor and ceiling is not "the ground" — `OnGround` says no, so the trench wall over a tunnel opening cannot hold a man on the threshold (§2a ①) |
| the drawn ground (editor) | the same soup | the same cut, so the ground shows a hole where it passes through a room or a doorway |
| the wire (gateway) | parts | `BuriedVolume` sent as a part, so the IG punches its landscape where the ground lies inside it and draws the building as today |

⭐ **Minimum earth (D-11).** A buried volume places only where the ground over it is at least `MinEarthCover` (1.0 m) above its ceiling — except within `MouthLength` (2 m) of an opening, where the passage may rise to its doorway (§6). ⛔ Refused at placement with the shortfall named. It also keeps the invariant the navmesh needs: the ground over a floor is ≥ the agent height (1.8 m) above it, so the overhead ground never closes a passage.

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

### 4.1 AS BUILT — stage A (the ground rule), backend `2026-12-19` (CE-3593 … CE-3600)

```mermaid
classDiagram
    class BuriedVolume { Footprint · FloorZ · CeilingZ · Building · Storey · Contains() · InsideIntervals() }
    class TerrainWorld { Buried[] · InVolume(p) · InEarth(p) · GroundCrosses wraps the two traces }
    class IWorldQuery { HasBuried · InVolume · InEarth - default members }
    class GroundGrade { OnGround · Ahead - a volume's ground is no ground }
    class BuildingLayoutCache { BuildingAt(world, xy, z) }
    class GroundBins { CutsCell · AddClipped - the ONE ground cut }
    class CraterRule { OnFloor takes the burst height }
    TerrainWorld "1" o-- "0..*" BuriedVolume
    IWorldQuery <|.. TerrainWorldQuery
    TerrainWorldQuery --> TerrainWorld
    BallisticsSystem ..> IWorldQuery : EarthEntry via InEarth
    DroneImpactSystem ..> IWorldQuery : InVolume
    GroundGrade ..> IWorldQuery
    GroundBins ..> BuriedVolume : clips the cell
    CraterRule ..> TerrainBuilding : Buried -> the height
    BuildingLayoutCache ..> TerrainBuilding : Buried -> the height
```

*What the picture shows: one data piece (the volume), one test (`InEarth`) on the world and on the query seam, and each reader keeps its own place — nothing re-derives earth.*

| decision | as built |
|---|---|
| **authoring form (A1, decided by the coordinator)** | a `building` feature with `"buried": true` and an explicit `baseZ` (the floor depth); `Placement.Buried` ⇒ no pad, an explicit base, a floor slab always, **no flat roof slab** (the earth is the lid). The editor-facing route is `FeatureKinds.BuriedRoom` (Ground template `buried-room`, `pad` = the floor's depth under the LOWEST ground over the footprint, default 3.5 m): the bunker's room (4 × 3 m, door in its north wall) + a board approach slab out of the doorway |
| **volumes** | `BuriedVolume` per storey whose space reaches under the ground (`BuriedVolumesOf`: the maximum ground over the footprint above the floor); kept in `TerrainWorld.Buried`, merged with the overlay's (indices offset like every other part), carried through `StaticObstacles` |
| **minimum earth** | refused at the PARSE with the shortfall named; the 2 m mouth is measured from the footprint EDGE a door stands in (a strip), not from the door's centre (deviation from the lean: a room corner 2.2 m from the door centre was refused) |
| **ground trace** | `TerrainWorld.GroundCrosses` (both overloads) splits the line at the volumes' boundaries (`BuriedVolume.InsideIntervals`, allocation-free); a piece end that is a volume boundary and lies under the ground is EARTH ⇒ blocked; a real end under the ground stays "malformed ⇒ no crossing" as before; the crater view's ground is used at the boundary. A world with no volume takes the old path untouched |
| **fire / drone** | `BallisticsSystem`: with `HasBuried` the ground stop is `EarthEntry` (enter earth from air or from a volume; bisected stop point), else the old test; `DroneImpactSystem` crash test adds `!InVolume` |
| **man, slope, river** | `SurfaceZCore` drops the ground candidate where it lies inside a volume; `GroundGrade.Ahead` returns 0 for ground inside a volume (the mouth's ramp is the room he walks into) and `OnGround` is false there; the river step does not apply inside a volume |
| **ground cut (A7)** | `TerrainWorldMesh.GroundBins.CutsCell` + `AddClipped` — the ONE cut mechanism: each ground triangle is clipped against the footprint's triangles × the floor/ceiling band (convex pieces kept outside, above the ceiling, below the floor). Measured: the cut area is the footprint-in-band's within +3.4 % on a 1 m cell (the plan said ±1 %: the mesh plane approximates the grid's own triangles) |
| **which building (A5)** | `BuildingAt(world, xy, z)`; a BURIED building holds only z ∈ [lowest floor − 1, top + 0.2]; every other building answers by 2-D as ever. Callers with a height: `AimPoint`, `WorldSurveySolve`, `RoomAlert`, `SoundPaths` (ear and source each at its own). `TerrainChangeCheck` (a scenario entity standing in a blocking part, no z) stays 2-D |
| **craters (A4)** | `CraterRule.OnFloor` takes the burst height: a burst on the ground over a buried room is open ground. A bowl deeper than the earth breaks into the room BY THE RULE ITSELF — the crater view's lower ground puts the line's boundary point in air — no new record; the drawn hole is the A7 cut over the baked crater's ground |
| **spawn, cover, eye (A6)** | `SpawnPoints` use `SurfaceZ` at the point's own z when the world has volumes; `TerrainCoverProvider` drops a point in earth and a window firing point whose outside is earth; `UnderFireSightGrid.Build(…, z)` takes the eye at the floor (the record's `Point.Z`) |
| **gateway (A8)** | `ScenarioPartKind.Buried`: one part per volume (`<building>/buried/<storey>`, footprint ring at the floor, `BaseZ` = floor, `Height` = ceiling − floor); `NOTE_Backend_To_UnrealIg_Buried_Volumes.md` |

**CE-3702 fix (the load order).** On the editor the buried room, authored as a `TerrainFeature` entity, becomes terrain only when `StaticObstacleBakeSystem`'s live overlay commits its first bake; until then `GroundClampWhilePausedSystem` snapped a man placed under the ground onto the base world's ground. Now `GroundKinematicsModule` takes `terrainSettling` and the paused clamp does nothing while it answers true; the one composer (`SimHostCoreLogicPack.TerrainSettling` = `StaticObstacleBakery.AwaitsLiveOverlay`) passes it, false on every host with no live overlay. After the bake the clamp snaps with the body's own z (a man at −1.5 lands on the room floor). `ug-earth-rules` F1 passes from t = 0 (the earlier 3 s start is gone).

**CE-3701 fix (sound through earth).** `TerrainWorldQuery.TraceCore`, purpose Sound: when the world has volumes, ONE end is inside a volume and the buried-aware `GroundCrosses` says the line is in earth, two `earth-berm` crossings (soundDb 40, the AQ106 K two faces) are added; the hill rule for two ends in the open is untouched, a world with no volume takes nothing. Measured on `BuriedTestWorld`: ear in the room, source on the ground over it ⇒ `StraightDb` 80, route `Openings`, heard from the doorway (0, 2.0), path 5.77 m, `PathDb` 3, factor 0.435. 0 B per trace.

**Known gaps found while building (not stage A's to close — filed, ids CE-3700…):** ① ✅ FIXED (CE-3700, `2026-12-19`): the "no floor-level passage through the door over a pit" was NOT a buried-room defect — the bunker template's 1.9 m door (in a 2.0 m storey) is below the 2.1 m the navmesh needs at any height (1.8 m walker + two 0.15 m voxels lost to rounding); it passed or not by the floor's absolute height (open at −3.40 / −3.45 / −3.65, shut at −3.50 / −3.55 / −3.60). The bunker is now 2.2 m with a 2.1 m door (user-approved; DESIGN_Trench_Fighting B-4), a lower walk-through opening is warned at expansion (`TerrainBuildingExpander.PassableHeadroom`), and A7 ① is proved at six depths (`GroundBinsEqualityTests.CE3700_*`); ② `SoundPaths`' straight line ignores earth (a sound through 3.5 m of earth over a room is full strength) — the A5 sound rail could not be made red; ③ no tunnel feature or editor pick yet (stage B).

⭐ **CE-3705 (`2026-12-19`, found in stage B):** the earth-cover / "is it under the ground" sampling in `BuriedVolumesOf` takes equal steps of at most
0.5 m with at least one sample per axis (the centroid for a thin footprint turned off the axes). ⛔ SUPERSEDED: a fixed 0.5 m lattice from min + 0.25 —
a footprint thinner than 0.5 m (a side dugout's 0.25 m tread) got no sample at some positions and so no volume, silently.

⭐ **CE-3714 (`2026-12-20`):** the cut's clip (`ClipBy`) crosses an edge only on a STRICT sign change, merges corners within 1 mm and drops fan
triangles under 0.5 cm². ⛔ SUPERSEDED: the plain Sutherland–Hodgman step added a corner lying ON the line twice, which (with float noise at
hundreds of metres) fanned zero-area ground triangles inside a volume's band — Recast rasterised them as a hairline ceiling (the post's stair had no
route at most positions off the origin).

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

⭐ **CE-6568 step 1 `2026-12-22` (ui) — the refusal is SHOWN, and refuses only its own feature.** `BuriedRefusal.Of` (Fdp.Toolkits/Terrain) asks the parser's own earth-cover rule of one feature's
expansion on the base's relief — never a copy; the Ground Details view shows it as a red line (rail `GroundFeatureDetailsViewTests.CE6568_*`), and `LiveOverlay` leaves that one feature unbaked
(📐 before: one shallow buried feature failed the WHOLE live overlay's parse; rail `LiveOverlayBakeTests.CE6568_*`). ⚠ The scenario-save compile (`OverlayCompiler`) still throws, loudly. ⛔ Step 2 (a
*Buried building* pick) not built.

## 6. The side dugout as the first use — a buried room, NOT a hole *(user, `2026-12-19`)*

> 🔒 *"how will we solve the dugout on the side of the trench? Will it be a classical hole with the flat roof and the side opening as large as
> the 1 meter grid allows?"*

⭐ **No hole, and the 1 m grid does not limit it.** A volume is a polygon with a floor and a ceiling, tested exactly; the height grid is never
dug. The grid's only role is drawing: the editor's ground mesh is clipped to the polygon (§4), and Unreal's landscape hole is the IG's
resolution. The doorway is as wide as the passage (1.0 m).

| piece | value | why |
|---|---|---|
| the trench | boards at natural − 1.5 (`DitchPresets.BoardDepth`) | existing |
| the doorway in the trench wall | 1.0 m wide; its lintel at natural − 0.1 (1.4 m over the boards — the "~0.9 × 1.4 m" of unreal-ig's addendum 2) | the top of the trench wall stays whole |
| the step at the mouth | the passage floor steps 0.4 m below the boards just inside (one `MaxStepHeight`) | gives 1.8 m clearance under the lintel — the infantry navmesh agent's height (`RecastNavmeshBaker.cs:75`) |
| the passage | 1.0 × ~2.5 m, stairs or a ramp down 1.1 m (~25°, under the 45° rule) | it descends until the earth over it reaches 1 m (the `MouthLength` exception, §4) |
| the room | 4 × 3 m, floor at natural − 3.0, 2.0 m headroom ⇒ ceiling at natural − 1.0 | 1 m of earth over it (D-11) |
| walls | `log-earth` building walls (the template's), no roof | the ground is the cover; the IG draws a timber ceiling under it |

```mermaid
graph LR
    B[trench boards, natural -1.5] -->|doorway 1.0 x 1.4, lintel at -0.1| M[mouth: step down 0.4 to -1.9]
    M -->|passage 2.5 m, down 1.1 m| R[room 4 x 3, floor -3.0, ceiling -1.0, 1 m of earth over]
```

*What the picture shows: every height the man passes, so the 1.8 m clearance at the mouth and the 1 m of earth over the room can be checked
in one look.*

The CE-3590 v1 shape (a carve to board level, a thin roof) is **replaced**.

### 6.1 AS BUILT — stage B2, the side dugout (backend `2026-12-19`, CE-3602)

⛔ **SUPERSEDED in the table and picture above:** the mouth *"step down 0.4 to −1.9"*, the room *"floor −3.0, 2.0 m headroom"*. Every passage needs
`TerrainBuildingExpander.PassableHeadroom` = **2.1 m** (CE-3700: below it the navmesh passes a doorway only at lucky voxel alignments), so every height
moved down. unreal-ig's addendum (commit `1e9c584f7c`) asked for exactly this mouth.

```mermaid
graph LR
    B["trench boards −1.5"] -->|"0.35, in the open notch of the V's wall"| S0["−1.85"]
    S0 -->|"0.35, still open to the sky"| S1["−2.2"]
    S1 -->|"level, through the DOORWAY: lintel −0.1 (2.1 m)"| M["−2.2, ceiling −0.1"]
    M -->|"0.3, ceiling −0.1"| S3["−2.5"] -->|"0.3, ceiling −0.4"| S4["−2.8"] -->|"0.3, ceiling −0.7"| S5["−3.1"]
    S5 -->|"level, through an open door 1.0 × 2.1"| R["room 4 × 3 clear, floor −3.1, ceiling −1.0, 1 m of earth"]
```

*What the picture shows: every step a man takes (each ≤ 0.35, under the Infantry 0.4 climb), and that every ceiling is 2.1 m over the step he comes
FROM — a man stepping down under a ceiling has it over his head before he steps.*

| piece | as built (`FeatureExpander.SideDugout`, `UndergroundFeatures.cs`) |
|---|---|
| ⭐ the passage width (CE-3706, terrain `2026-12-20`) | **1.2 m clear** (was 1.0; the room's door follows it). 📐 On a trench DIAGONAL to the height grid (10° / 33°) a 1.0 m passage had no route past the doorway: after the navmesh's 0.3 m agent erosion it keeps ~0.4 m, and its walls rasterise as a voxel staircase that shut it. 1.2 m routes at every heading — the underground post's stair rule (CE-3707). A layout from the CARVED V's edge (the V is wider on a diagonal) was tried and removed: not load-bearing once the passage is 1.2 m. Rail: `CE3705_*` at 10° / 33° / 45° |
| form | six BURIED corridor boxes (⛔ SUPERSEDED: 1.0 m clear — now 1.2, row above) and the room; ⛔ no carve, no board slab, no thin roof (the v1 parts and `SideDugoutLength / Depth / DigMargin` are deleted) |
| the notch | the two steps (0.25 m treads) lie between the boards' edge and the V's top edge: their ceilings are over the ground, so they are bare (no walls) and the V's wall is cut over them — an open notch; the top of the trench wall stays whole |
| ⭐ the headroom rule (CE-3704) | each box's ceiling = 2.1 m over the HIGHER of its floor and the previous box's. ⛔ SUPERSEDED (the first WIP): 2.1 m over each box's own floor, with the first step straight under the lintel — 1.75 m from that step to the lintel, and the navmesh (1.8 m from the higher floor to the lower roof) joined them only at lucky voxel heights: the route existed at ground 2.0 m and not at 1.45 / 2.05 / 2.1 / 2.15 / 2.3 |
| heights | relative to the natural ground AT the trench point: −1.85, −2.2 (notch) · −2.2 doorway · −2.5, −2.8, −3.1 · room −3.1 |
| earth cover | waived within `MouthLength` + 1 m of the boards' edge (`mouths`): the doorway has 0.1 m (the lintel), the steps inside 0.1 / 0.4 / 0.7; the room has the full 1.0 m |
| the room survey | a buried room has no roof slab — the EARTH over it is its lid: `BuildingLayout` counts it indoors (`EarthLid`) |
| the editor | the pick stays "Side dugout" (`DitchPresets.SideDugout`); its text describes the buried room |
| proof | `TerrainWorldMergeTests.CE3602_*` (retargeted CE-3590 rails): the heights, the headroom rule along the chain, the lintel and the ground over it untouched (sampled), `log-earth`, the room survey's room + doorway; the boards-to-room route on a LADDER of ground heights (1.45 … 2.3 m); scenario `front-side-dugout` |

### 6.2 The underground post — stage B3 (backend `2026-12-19`, CE-3603) — READY TO BUILD

**INVENTORY** (`2026-12-19`): `scripts/cbm.sh search_graph {"name_pattern":".*(Buried|Bunker|Stair).*","label":"Class"}` → total 3 (`StairPlanner`,
`StairPlanner.Stair`, `StairPlannerDoorTests` — the importer's, not reusable here); BM25 `"buried volume underground stair hut template storey"` →
`TerrainWorldParser.Buried`, house-3f's stair-house rail (`TerrainWorldTests.UI2_House3f_*`); grep: the template's `stairs` / `fromRise` / `toRise` /
`landings` (CE-4379 switch-back, reused for the zigzag) and `roof` rings (UI-2, reused for the hut's lid) in `TerrainBuildingExpander.cs:150-205`;
`assets/buildings/*.building.json` (11 templates, `bunker` the one buried precedent). ⇒ nothing new below the expander: a template file, an inline
template, and one rule.

📐 **Measured first** — why the post is TWO buildings, not one template: a buried storey's volume is its WHOLE footprint
(`TerrainBuildingExpander.BuriedVolumesOf`, one `BuriedVolume` per storey under the ground) and the storeys of a template share one footprint. A
hut storey stacked on the post would need a 1 m "earth storey" between them, and that storey's volume would hollow the earth over the whole post.
⇒ the post's storeys and its entrance are separate buildings that meet at a door.

```mermaid
graph TD
    F["Ground feature, template underground-post[-zigzag], point + heading"] --> X["FeatureExpander.UndergroundPost (UndergroundFeatures.cs)"]
    X -->|"template file"| P["POST: assets/buildings/underground-post.building.json, buried, 2 storeys × 2.4 m, ceiling 1 m under the LOWEST ground over it"]
    X -->|"generated inline (sized to the rise)"| E["ENTRANCE: buried placement, floor = the post's upper floor"]
    E --> S0["storey 0 — the SHAFT: one flight, or two with a landing (-zigzag, CE-4379 switch-back)"]
    E --> S1["storey 1 — the HUT: floor 0.15 m over the HIGHEST ground under it, the stair hole open, a door, a flat roof"]
    P -->|"upper storey's end wall: open door 1.0 × 2.1"| S0
    S0 -.->|"cover rule waived: the storey ABOVE rises out of the ground (§3 'rising out')"| R["BuriedVolumesOf"]
```

*What the picture shows that prose hid: the only rule that changes is the earth-cover check — a storey whose next storey stands above the ground
is roofed by that storey, not by earth. Everything else is stage A's buried building, twice.*

| piece | rule |
|---|---|
| the post | 8 × 6 m, two storeys of 2.4 m (each ≥ `PassableHeadroom`), an inner wall per storey with a 1.0 × 2.1 door; the LOWER storey's inner wall has a window between the rooms; a 1.2 m stair from the lower to the upper storey; the upper storey's end wall has the open door to the entrance. `log-earth` walls, `roof: none` (the earth is the lid) |
| depth | upper ceiling = the LOWEST ground over the post − 1.0 m (D-11); lower floor 4.8 m under it |
| the shaft | rise = hut floor − upper floor; the straight flight's run = rise ÷ tan 35° (under the 45° people limit), a **1.2 m** wide stair (`PostStairWidth`; ⛔ SUPERSEDED 1.0 m — measured: no route at some positions, CE-3707), 1.2 m landings, the entrance 2.7 m clear; `-zigzag`: two flights of half the rise side by side, a landing at half height at the far end (the CE-4379 switch-back) — half the length |
| the hut | floor 0.15 m above the HIGHEST ground under it (a step up, so the ground lies inside the shaft's volume and is cut); its floor rings leave the stairwell open wherever the stair has under 2.1 m to the hut floor; a door (open) on the far side; a flat roof. ⛔ no pad, no sunken ring (D-4): it is a buried placement |
| the cover rule (CE-3603) | `BuriedVolumesOf` does not demand earth over storey k when storey k + 1 of the same building is above the ground (its floor at or over the ground everywhere): that storey is the lid |

| proof (plan §2 B3) | rail |
|---|---|
| ① both storeys and the hut are rooms | `BuildingLayout.Derive`: the post's two storeys each two indoor rooms; the entrance's hut storey an indoor room |
| ② a path from the hut's door down both storeys | the Infantry navmesh: hut door (outside) → the lower storey's far room, on a ladder of ground heights; both variants |
| ③ no sunken ring at the hut | the ground sampled round the hut equals the natural ground |
| the waiver is narrow | a buried building whose top storey is still under the ground is refused as before (`CE3593_*` stay green) |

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

⇒ ⭐ **one new world piece-source (the moving-building table), one rider component, one carry pass (the existing seat carry, moved and widened).** Every kind above is data: a template + a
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
    }
    class FramePieces {
      <<new, built once per template>>
      local prisms, panels, walkables, door leaves
      local navmesh
    }
    class FramePoses {
      <<new, per view, double-buffered, stamped by tick>>
      each framed entity: pose, world box
      SurfaceAt  Blocks  DeckAt via FramePieces
    }
    class DoorStates {
      <<existing, immutable once returned>>
      Doors Decks Solids Craters
      frame doors keyed frame and index
    }
    class Aboard {
      <<new, unmanaged, recorded, replicated>>
      Frame : EntityRef
      Local : Vector3
      LocalYaw : float
    }
    class CarrySystem {
      <<moved from EmbarkedStateSystem, after every motion system>>
      seats and Aboard, by frame depth
    }
    TerrainBuildingExpander --> FramePieces : expands at the origin
    FramedBuilding --> FramePieces : by template
    FramePoses ..> FramedBuilding : the entity Transform, this tick
    FramePoses ..> DoorStates : door state of frame doors
    Aboard --> FramedBuilding : the frame he stands in
    CarrySystem ..> Aboard
```

*What the picture shows: the static world and a moving building share the expander and the template; only WHERE the pieces stand differs
(baked once vs. placed each tick). There is no lift class, ship class or aircraft class.*

### 7.1 The table and its readers

`FramePoses` holds, per framed entity, its `FramePieces` and its transform this tick. Every reader that already takes the per-view
`DoorStates` (`TerrainObjects.cs:68`) reads it too, through the same entry points, so no caller changes:

| reader | uses the moving building as |
|---|---|
| `SurfaceZCore` / `SurfacesAt` (men) and `DeckHeight` / `HullPointZ` (vehicles, `TerrainWorld.cs:532`) | floors and decks in world space — a man stands on a ship's deck, a truck on a ferry's car deck |
| `SegmentBlocked` | its walls, closed doors and leaves block sight and fire; its openings let them through |
| `CrossesClosedBarrier` / `HullClearance.StepBarrier` | its walls and closed doors stop a step |
| the room survey | ⭐ one room layout PER TEMPLATE (`BuildingLayout.Derive` over the template's frame pieces, cached by template), asked in frame coordinates — the cache today is per static building (`BuildingLayout.cs:436-440`, R8). A ship's cabin is then cleared like a house room |

⭐ **Where the poses live (R6).** ~~`DoorStates` is immutable once returned … `FramePoses` is its own per-view array, DOUBLE-BUFFERED and stamped with the tick it was written for~~ ⛔ SUPERSEDED by the as-built (§7.1a): the poses ARE per view and never in the bundle, but they are DERIVED from the view's own components, so no double buffer exists. Rail: a background snapshot sees the poses of ITS tick (kept).

📐 **Cost (R-2084):** the pieces are NEVER moved. Each template's `FramePieces` carry their own spatial index in the frame's coordinates,
built once. The table holds only each framed entity's transform and world box, refilled in place each tick (no allocation). A query tests the
box, transforms the point or segment into the frame, and asks the local index. So a carrier with hundreds of rooms costs one transform
per query that reaches it, and a world with no framed entity has an empty table.

### 7.1a AS BUILT — C1, the frame's pieces and poses (backend `2026-12-20`, CE-3605)

| | as built |
|---|---|
| `FramedBuilding` | unmanaged, recorded, component id **244** (measured production-free on six lanes), registered in `HrotSharedComponentRegistry`; `Template : FixedString32` — `FDP/Toolkits/Fdp.Toolkits/Terrain/FramedBuildings.cs` |
| `FramePieces.Of(assets, template)` | the template expanded ONCE at the frame's origin by the ordinary parser + expander into a LOCAL `TerrainWorld` (`Local`) — its prisms, panels, walkables, doors and its own spatial indexes, in frame coordinates; the room layout is `BuildingLayout.Of(Local, 0)`, so it is cached per template for free (R8). One instance per (assets folder, template). ⚠ `Local` holds a flat 0 m ground that is NOT the building — a reader of the frame asks only its pieces (C2) |
| the frame's axes | ⭐ **identity rotation = the template as authored**; the frame's rotation is the entity's `SimTransform.Rotation` applied as it is. A building's `rotation` r in a terrain = a frame turned r° counter-clockwise about +Z. ⚠ NOT a compass heading: `WorldRotation.FromHeadingDeg(0)` is a 90° turn (north) — a body-forward +X entity carries its template's +X forward, so a ship's or aircraft's template is authored bow along +X |
| `FramePoses.Of(view, assets)` | ⭐ **deviation (R-219 precedent, `DoorStates`):** built from the VIEW's own `FramedBuilding` + `SimTransform` — a background snapshot copies per-entity components, so it reads the poses of its own tick by construction; ⛔ no double buffer, no singleton. Per THREAD and per VIEW (⭐ C2: a small per-thread set of tables, one per view — a second view's table never refills the first's), refilled IN PLACE (0 B steady, R-2084); re-read when the view changed, a new tick began, a framed entity came or went, or a transform was written this tick (⚠ then EVERY call re-reads its N poses — cheap for tens of frames; C2 measures it under the readers). ~~⚠ One table per thread~~ ⛔ SUPERSEDED by C2 (one table per view per thread; measured: a second view emptied the first's). ⚠ Keyed on the `TerrainAssets` INSTANCE — a caller passes one stable instance (C2: the resident terrain's), never a fresh one per call (each fresh instance forces a re-read; measured in the snapshot rail's red-proof) |
| `FramePose` | entity, `Position`, `Rotation`, `Inverse`, the pieces' world box; `ToLocal` / `ToWorld` / `BoxHolds` |
| the test mover | ⛔ test-only, in the rails (a framed entity moved along its `SimVelocity`). ⚠ `mb-platform-ride` needs a product mover — D1's `TrackMotionSystem` or a scenario mover, decided when C8 builds the scenario |
| rails | `FramedBuildingTests` ×7: ① the posed pieces = the template placed in a world at (x, y, r), 4 placements · ② a snapshot reads its own tick · ③ 10 frames moving, 0 B over 50 frames, one re-read per written tick · an empty view is free |

### 7.1b AS BUILT — C2, the readers take frames (backend `2026-12-20`, CE-3606)

| | as built |
|---|---|
| the one channel | ⭐ `DoorStates.Frames` — `DoorStates.Of(view, world)` adds `FramePoses.Of(view, world.FrameAssets)` (null when the view holds no frame), so every reader that already takes the view's door table reads the moving buildings, with no caller changed (§7.1's promise kept) |
| `TerrainWorld.FrameAssets` | the templates a frame's pieces come from: the world's `SourceFolder` (its own templates, then the shared ones), else the shared buildings; one instance per world |
| floors — `SurfaceZCore` (men and hulls) | the prism / walkable loops moved, unchanged, into `ConsiderPieces`; `ConsiderFrames` asks each frame whose box holds the point: the world vertical through (x, y, zHint) is taken into the frame, its pieces answer there, and a local floor h comes back as the height where that vertical meets the plane z = h (re-asked once at that point) ⇒ a tilted deck gives its tilted height (§7.2a). A frame tilted past ~78° has no deck under a vertical. A frame's solid the point stands in takes the ground away, as a static one does |
| the frame's lowest floor | ⭐ `FramePieces` expands the template RAISED at base 0 over a scratch ground `GroundDepth` (50 m) down, so the expander lays storey 0's floor slab like every upper one (a frame stands on no ground) |
| sight — `SegmentBlocked` | `FramesBlock`: each frame whose box the segment's box meets asks its own pieces in its own coordinates (`SegmentBlockedCore`); openings pass, walls and shut doors stop. The local copy has no height grid, so its scratch ground never blocks |
| fire — `QueryFire` | `AddFrameCrossings`: each frame's crossings from its own pieces (T unchanged under a rigid move), normals and tops turned into world axes, `Piece = −1` (a frame piece's key is (frame, index), C5); merged and sorted with the world's; a per-thread scratch list (0 B warm) |
| ⏳ not in C2 | `SurfacesAt` (the level list, allocating) and the barrier traces (`CrossesClosedBarrier`, `HullClearance.StepBarrier`) — the step trace aboard is C3's; `GroundCrosses` and the buried-volume readers need no frame |
| template | `assets/buildings/frame-platform.building.json` — a 10 × 6 m deck, a full-height south wall with a 2 m gap, a 1 m north railing (the C2 rails' frame; `mb-platform-ride`'s deck) |
| rails | `FrameReaderTests` ×5: ① a deck rolled 10° and turned 30° answers the tilted plane to 1 cm at three points · ② the wall blocks sight and fire, the gap does not, moved and turned; the entry normal in world axes · ③ a hull finds the deck 6 m up and the ground under it · ④ a world with no frame answers exactly as with no door table (floors, hulls, sight, fire over a two-storey house), and with a frame the queries allocate 0 B · plus `FramedBuildingTests.CE3606_TwoViewsOnOneThread_KeepTheirOwnTables` |

### 7.2a Tilted floors (D-10)

| | rule |
|---|---|
| a floor | is asked in the frame's coordinates (the deck is flat there) and returned in world space: the height of the TILTED deck under the man's (x, y) |
| a man standing | stays UPRIGHT (world vertical); his feet on the tilted deck. The 45° rule and the ledge rule read the deck's grade in the FRAME (a flat deck is walkable however the ship rolls) |
| a man lying, a body, an item | follows the deck's tilt — the way a vehicle's hull follows the terrain's slope today |
| `Aboard` | holds `Local` (position) and `LocalYaw`; his world pose = frame pose × Local, then made upright (prone: the frame's pitch and roll kept) |


### 7.2 The rider — `Aboard`, NOT `IsEmbarkedTag` (D-7)

| | `IsEmbarkedTag` (existing) | `Aboard` (new) |
|---|---|---|
| means | in a SEAT: the carrier owns his position | standing in a moving building: he walks; the frame carries him |
| movement | skipped by `CarKinematicsSystem` (`:243`) | walks normally; every step traced against walls (§7.4) |
| seen / hit | hidden when the cabin is enclosed | seen and hit through the building's openings, like in a house |
| position | the carrier's seat offset | `Local` (his pose in the frame); world = frame transform × `Local` |
| set by | `EmbarkExecutor` | his own movement step: the floor under his feet belongs to a framed entity ⇒ added WITH its value; a floor of the world ⇒ removed. ⭐ And at SPAWN, DROP and DEATH: an item put down, a body falling, a placed charge, a thrown grenade coming to rest on a frame's floor are marked by the system that makes them (R12) |
| a vehicle | — | the same component (a truck on a ferry, a jeep in the aircraft's cargo deck) |

⭐ Seats stay for what they are (a pilot, strapped-in troops, a paradrop jump order). A man can be seated or aboard, never both.

### 7.2b AS BUILT — C3, `Aboard` set by the rider's own step; every step near a frame traced (backend `2026-12-20`, CE-3607)

| | as built |
|---|---|
| `Aboard` | unmanaged, recorded, component id **196** (measured production-free on six lanes), registered in `HrotSharedComponentRegistry`: `Frame : EntityRef`, `Local : Vector3`, `LocalYaw` (rad, counter-clockwise from the frame's +X) — `FramedBuildings.cs` |
| who sets it | ⭐ `CarKinematicsSystem.FinishMove` → `MarkAboard`, the body's own step: after the step's floor is chosen, `TerrainWorld.FloorFrameAt(frames, position, 0.05 m)` asks each frame's own pieces whether he stands on its floor. A frame's floor ⇒ `Aboard` ADDED WITH ITS VALUE through the batch's command buffer (`BatchContext.Commands`; serial: straight to the world), updated in place while he stays; the world's floor ⇒ removed. ⛔ Never added and then written |
| the frames read | `_frames`, once per tick from the tick's world query (`TerrainWorldQuery.Doors.Frames`) — the frames at the tick's START, as §7.3 orders (riders walk before the frames move); only read by the parallel move |
| the wall trace | ⭐ every step of a man within a step of a frame's box (`TerrainWorld.NearAFrame`) is traced against closed barriers, not only an avoidance-bent one (CE-2304's trace, which since C2 includes the frame's walls) — the navmesh knows no moving building, so nothing else holds him off its walls |
| ⏳ not in C3 | the step's position stays in WORLD coordinates — the frame moving him is C4's carry; a body that is not a person (a truck on a ferry) is marked aboard by the same call, but its hull trace is unchanged |
| rails | `FrameRiderTests` ×2: ①② a man crossing the platform end to end — aboard with the right frame, place and heading from the first tick on the deck, never on the ground, removed when he steps off · ③ a man on the deck walking into its solid wall never passes it (no navmesh in the test world) |

### 7.3 Order in the frame — **ONE carry, after every mover (seats and `Aboard`)**

📐 **Measured (R5):** `EmbarkedStateSystem` (`EmbarkedStateSystem.cs:24`, Input phase) already carries SEATED passengers every frame — only where this node owns the passenger's position, kills them when the vehicle dies — and it is declared in every host by `CoreInfrastructureCapabilities.Interactions` (`CoreInfrastructureCapabilities.cs:152`). It runs a frame early (documented). ⇒ ⛔ no second carry: its carry MOVES into one `CarrySystem` at the end of PostSimulation that serves both seats (the seat formula `station.Place`, unchanged) and `Aboard` (frame × Local), walking the frame tree by DEPTH (§7.9). Its tagging/untagging stays where it is.


📐 **Measured:** people and ground vehicles move BEFORE aircraft, in the same phase (`SimHostCoreLogicPack.cs:149` then `:152`). A rider who
copied the frame's LAST move would lag one tick: ~1 m at 70 m/s. ⇒ the standard order (a character ticks after its movement base):

```mermaid
sequenceDiagram
    participant CK as CarKinematicsSystem (riders walk, ground vehicles drive)
    participant AM as AirMotionModule / TrackMotionSystem (frames move)
    participant RC as CarrySystem (seats and Aboard, by depth, own entity)
    participant T as FramePoses
    Note over CK: frame start, every frame where it was at the end of the last
    CK->>T: floor and walls of my frame, at its frame-start pose
    CK->>CK: walk, step traced, Local updated
    AM->>AM: aircraft / lift / ship moves (writes its own Transform)
    RC->>RC: world pose = Frame Transform x Local (this frame's)
    Note over RC: no lag, rider and frame agree at the end of every frame
```

*What the picture shows: the rider writes only himself in both passes, and reads his frame's transform AFTER it moved — a declared read of a
component an earlier system wrote, which the parallel rule allows.*

### 7.3a AS BUILT — C4, the carry (backend `2026-12-20`, CE-3608)

| | as built |
|---|---|
| `CarrySystem` | `FDP/Toolkits/Fdp.Toolkits/Terrain/CarrySystem.cs` — PostSimulation, every frame, ⭐ composed by the cross-role `CoreInfrastructureCapabilities.Interactions` on EVERY host, as `EmbarkedStateSystem` is — exactly the coverage the seat carry had (CE-3719). It places only positions this node OWNS: in a cluster the Muscle owns every carried position (bodies, flyers, weapon systems — a charge is one — devices; `HrotOwnershipGroups.HasKinematics`, user `2026-12-20`: "body position is only on the muscle in clustered configuration"), so on the player, the IG or a brain-only CGF it is a no-op; the editor's brain arm takes it as infrastructure (`EditorCapabilitiesTests`). ⛔ A first reason given — "a carried charge may be owned by a node with no movers" — was WRONG (measured: a charge is a weapon system, Muscle-owned). ⛔ Briefly (C4) in `SimHostCoreLogicPack` — SUPERSEDED. Ordered by `[UpdateAfter]` on every mover of the phase: `CarKinematicsSystem`, `LinearKinematicsSystem`, `AirMotionSystem`, `DescentLandingSystem` (measured: the scheduler's edges hold whatever the registration order; ⏳ D1's `TrackMotionSystem` adds its own) |
| what it places | each `Aboard` body whose position this node owns: frame pose THIS frame × `Local`, written only when it moved. ⭐ By DEPTH (§7.9): bodies on frames aboard nothing, then on frames that are aboard, … capped at 4 |
| posture (§7.2a) | a person standing or crouched: UPRIGHT, heading = the frame's + `LocalYaw`; a man prone (`StanceStatus.Prone`), a vehicle, a thing: the frame's rotation × `LocalYaw` (the deck's tilt) |
| seats | ⭐⭐ CE-3719 — **EVERY seat** is placed here, after the movers, by the one formula `EmbarkedStateSystem.SeatPose` (extracted unchanged: stations WS-2 / SD-S5b, the person carrier's load behind him), with the vehicle's velocity: ① every seat of a vehicle that stands in no frame, ② the seats of a carried vehicle right after it (by depth); ③ a team carry's second man (`AssistantPose`). A load whose carrier is down is not carried (`LoadGoesDown`, shared with the drop) |
| ~~⛔ deviation from §7.3~~ | ⭐ CLOSED by **CE-3719** (`2026-12-20`, user: "do 3719 first to unify the mechanism"): the ordinary seat carry LEFT `EmbarkedStateSystem` — §7.3 as first drawn. 📐 The cost measured at C4 turned out to be five tests, not five suites: `CE3110_I2c_APassenger_IsCarried…`, `WS2_AStationWeapon…`, `CE3233_AVestWornHidden…`, `TheCasualty_IsHeldBehindTheCarrier_ByMode`, `TA_TheSecondMan…` ran `EmbarkedStateSystem` alone; each now runs the carry after it, its assertions unchanged |
| ⏳ not in C4 | the rider's VELOCITY (dead reckoning on other nodes) — C7; a frame destroyed (its riders fall) — C6 |
| rails | `CarrySystemTests` (each mover ×4, 70 m/s, depth, prone; ⭐ CE-3719 `CE3719_AManInASeatOfAMovingAircraft_IsAtHisSeatThisFrame`) + `CE3719_EveryHost_CarriesItsPassengers_OnceInItsPostSimulationTier`: the carry sorts after every mover · ② a man standing on a frame at 70 m/s, with the real walker's step in the loop, within 1 cm of his spot over 120 frames · ③ a man standing in a jeep and one seated in it, both created before the jeep, placed after it as the frame flies · ④ a prone man takes the deck's tilt (pitch and roll = the frame's), a standing one stays upright |

### 7.4 Walking inside — the step trace and the local navmesh

📐 **Measured:** a walker following his path is kept off walls by the NAVMESH (a body radius short of them); only an avoidance-bent step is
traced against closed barriers (`CarKinematicsSystem.cs:1094`). A moving building has no place in the world navmesh. ⇒

| | rule |
|---|---|
| every step of a man `Aboard` is traced | against the frame's walls and closed doors (the CE-2304 trace, for every step, not only bent ones) |
| paths inside a big frame (ship, aircraft) | a NAVMESH BAKED ONCE PER TEMPLATE in its own frame (`FramePieces`), queried in local coordinates. 📐 `DotRecastNavmeshProvider`'s constructor takes any meshes (`:269`), so a second provider per template can be built; ⚠ pointing a rider's path query at it is not measured — the build's first navigation step |
| small frames (a lift cabin, a platform) | no navmesh: a straight walk to a point in the frame, guarded by the trace |
| moving between frames | lift links (§7.6 — the shaft is static, so its links are baked). ⛔ A link to a SHIP's or AIRCRAFT's door cannot exist: off-mesh links are written only at bake time (`RecastNavmeshBaker.cs:708`, R11) ⇒ boarding / leaving a moving frame is a BEHAVIOUR step: walk to its door point in world space, step aboard, continue on the frame's mesh |
| paths, trajectories, look, impact | ⚠ world-space today (the trajectory pool, formation targets, steering, `LookFollowSystem`, `VehicleImpactSystem`, `PathTraceSystem`). ⭐ A path planned on a frame's mesh is STORED in frame coordinates and turned into world points each tick by the frame's pose; within one tick every system sees the frame at its tick-start pose, so they agree; the carry then moves everything together. The build lists every world-space consumer first (item 7) |

### 7.4a E1 — measured: who composes the walk, and every world-space system it feeds *(`CE-3619`, `2026-12-22`; no code)*

**CGF does not compose the motion systems.** 📐 `GroundKinematicsModule` is built only by `SimHostCoreLogicPack.cs:131` (the muscle) and the path solver only by
`MuscleRoleInputs.cs:70` (`NavigationSolverModule`, the muscle's); `Hrot.CGF` references neither (grep: 0 files). ⇒ a rider's walk, path and look are the MUSCLE's —
the brain (CGF) only asks for a move.

| consumer | where | world-space today | how it takes a frame (E2…E4) |
|---|---|---|---|
| the path solver | `PathfindingSolverSystem.cs:64` (one `INavmeshProvider`, injected at `MuscleRoleInputs.cs:70`) | plans on THE world navmesh | ⭐ E2: a second provider per TEMPLATE (`DotRecastNavmeshProvider(meshes)`, `DotRecastNavmeshProvider.cs:289`; baked by `RecastNavmeshBaker.Bake`, `:255`) chosen when the start and end are aboard the same frame; ⚠ the solver holds ONE provider — the routing is the new seam |
| the trajectory pool | `TrajectoryPoolManager.cs:30` (`Vector3[] positions`) | world points | ⭐ E2: a frame path is stored in FRAME coordinates beside its frame; the follower turns its next point into the world by the tick-start pose (§7.4) |
| the walk | `CarKinematicsSystem.cs:939` (a person follows `walked`) · `:1048` (`RampLeg`, already frame-local: the first frame-aware step) | follows world points | ⭐ E2: the one place that reads a frame path's next point through `FramePose.ToWorld` |
| formation slots | `FormationTargetSystem.cs:84` ("ghost rails" on the pool) | world | ⏭ not needed aboard (a squad aboard walks single paths); unchanged |
| the path record for the map | `PathTraceSystem.cs:35` | world points | ⏭ draws the world points of the current tick — reads the follower's turned points; unchanged |
| the head | `LookFollowSystem.cs:47,65` | a world target | ✅ works aboard: the target and the body are both world positions of the same tick |
| the impact | `VehicleImpactSystem.cs:140` | world | ✅ a body carried by the vehicle is skipped (`Riding.CarriedBy`, CE-3748) |

*What the table shows that prose hid: only TWO seams need a frame — the solver's provider choice and the follower's next point; the rest already work aboard or draw what those two produce.*

### 7.4b E2 — the navmesh per template *(`CE-3620`, `2026-12-22`; ⚠ BUILT — see the as-built table at the end of this section; the two decision rows marked SUPERSEDED were changed by the build)*

📐 **Measured** (a throwaway probe, `house-2f` as a frame template, `RecastNavmeshFactory{Infantry}.Build(FramePieces.Local)`): the template's local world BAKES and
a path joins its two decks (ground floor (2, 2, 0.3) → upper floor (2, 6, 3.3): cost 21.8). ⛔ But the bake took **6 148 ms** — the local world's scratch ground is
±1 000 m (`FramePieces.Extent`); the same template on a **±40 m** scratch world baked in **206 ms**, the same path. ⇒ the bake world is the template on a scratch
world SIZED TO IT (its box + a margin), never the ±1 000 m one the readers use.

```mermaid
classDiagram
    class FramePieces { <<existing>> Local (±1000 m, the readers') · + NavWorld (NEW: the box + 10 m, the bake's) }
    class IFrameNavmeshes { <<NEW interface, Fdp.Toolkits/Navigation>> For(template) : INavmeshProvider? — null until baked }
    class RecastFrameNavmeshes { <<NEW, Navigation.Recast>> bakes a template on first ask, inside the background solver; cached per template }
    class PathfindingSolverSystem { <<existing>> + plans a request whose start and goal are aboard ONE frame on that frame's mesh, in frame coordinates }
    class TrajectoryPoolManager { <<existing>> + RegisterFrameTrajectory(local, key, frame) · PoseFrameTrajectories(frames): world points re-posed in place }
    class CarKinematicsSystem { <<existing>> calls PoseFrameTrajectories once per tick, before the move; reads world points as before }
    class MuscleRoleInputs { <<existing>> composes the solver: + the frame navmeshes }
    IFrameNavmeshes <|.. RecastFrameNavmeshes
    RecastFrameNavmeshes ..> FramePieces : NavWorld
    PathfindingSolverSystem --> IFrameNavmeshes
    PathfindingSolverSystem ..> TrajectoryPoolManager : RegisterFrameTrajectory(local points, frame)
    CarKinematicsSystem ..> TrajectoryPoolManager : PoseFrameTrajectories(frames)
    MuscleRoleInputs ..> RecastFrameNavmeshes : new
```
*What the picture shows that prose hid: the bake lives in the Recast assembly (the toolkit cannot see Recast) behind a toolkit interface — the same split as the world's `INavmeshProvider`; and only the solver and the walk change, exactly the two seams §7.4a measured.*

| decision | lean (taken) | why |
|---|---|---|
| when to bake | ⛔ SUPERSEDED by the build: ~~a background task~~ ⇒ on the FIRST path request aboard a template, SYNCHRONOUSLY inside the solver (already a background module) | ⭐ a bake landing on its own task makes the path depend on the wall clock (the determinism rule); the solver is off the main tick, so the one 0.2 s wait costs no frame |
| where a path is planned | on the frame's mesh only when start AND goal are aboard the SAME frame; boarding / leaving is E4's behaviour step | a mixed path would need links across a moving edge (R11) |
| the trajectory's coordinates | ⛔ SUPERSEDED by the build: ~~the frame on the trajectory, the walk turning points~~ ⇒ the POOL keeps the frame-local points beside the trajectory and RE-POSES its world waypoints once per tick (`PoseFrameTrajectories`, called by the walk before the move) | ⭐ every pool reader (the walk at four sites, the door passage, the trace, the execution) keeps reading world points and none changes — a frame field on the trajectory would have made each of them frame-aware. A turn keeps the XY arc length, so a walker's progress stays valid |
| proof | ① a path from the ground deck to the upper deck of `house-2f` carried as a frame; ② a man follows it while the frame turns 90° and never leaves the deck | the plan's success conditions |

**As built (`2026-12-22`):**

| piece | where |
|---|---|
| the bake world | `FramePieces.NavWorld` (box + `NavMarginM` 10 m) |
| the template meshes | `IFrameNavmeshes` (toolkit) · `RecastFrameNavmeshes` (Recast; per `FramePieces`, under a lock); composed by `MuscleRoleInputs.BuildSolver` → `NavigationSolverModule.FrameNavmeshes` → the solver |
| the routing | `PathfindingSolverSystem.SolveOnFrame`: ⭐ MEN only (the mesh is baked for men; a vehicle aboard is E5 — 📐 a jeep in the LCM got an infantry path and never left) · ⭐ only a template that OPTS IN (`"pathsAboard": true` — a closed hull; `house-2f` for the rails) — 📐 the LCM's well is open at the bow and a trooper's cover move walked over it into the sea; ⛔ a first fix skipping frames with a ramp did not hold: the solver's snapshot has no TKB, so its pose never knows the ramp (CE-3785) · start AND end inside one frame's box (+0.5 m) ⇒ planned on its mesh with ITS doors (`FramePose.Doors`), no roads; no mesh ⇒ the straight walk; baked and no way ⇒ unreachable. `TileSequenceAtPlan` 0 — a world rebake never replans a frame path |
| ⭐ CE-3785 — a goal one cannot STAND on aboard (`2026-12-22`) | `PathfindingSolverSystem.OnFrameMesh`: the goal's projection onto the frame's mesh must lie within `FrameGoalToleranceM` (0.35 m, a man's radius) — else UNREACHABLE, as on the world's mesh. 📐 Measured with the LCM opted in: Detour snapped a cover goal 0.4 m past the open bow onto the deck's edge and the walker's last leg stepped into the sea (`nv-well-firefight` R2 at 90.25 s, trooper 4, over the bow). ⛔ The first lean — a bake barrier at the ramp's hinge — rested on an assumed connection to the scratch ground, which lies 50 m below: wrong. ⇒ with it `nv-well-firefight` PASSES opted in. ⭐ refined (`61e309a961`): "aboard" is ON THE DECK'S MESH — a request whose start or goal nobody stands on aboard is not the frame's; the world plans it (an open sea still answers unreachable). ⏳ **`lcm-well` does NOT opt in yet**: opted in, `nv-landing-craft-jeep` F1 fails — 📐 measured: the jeep rolls to the ramp's foot (y ≈ 698–700) and never moves again; trooper 1 stands at the foot (y 699–701, on the centre line) until 19.5 s, where with paths aboard OFF he steps aside at 17 s and the jeep passes. ⛔ Refuted (three): the step-aside answered unreachable on the frame; a trooper against the jeep's bumper; CE-16000's frame request. ⭐ **MEASURED (every path request logged in both runs): with paths aboard OFF the scenario passes BY ACCIDENT** — troopers 2–5's 1.3 m shuffles at 6.1 s are planned on the BEACH mesh under the beached craft and carry them ~9 m to the bow; that crowd makes trooper 1 step aside at 16.2 s. With paths aboard they stay where they asked (right), and trooper 1 — set down at the ramp's foot by the dismount — never clears the jeep's lane: **CE-3792**. ✅ **Resolved `2026-12-22`:** the dismount now sets a man BESIDE the exit lane (CE-3792, the user's side step) and **`lcm-well` OPTS IN** — the five landing-craft scenarios pass opted in. Rail `PathfindingSolverSystemTests.CE3785_AGoalNobodyCanStandOnAboard_IsUnreachable` (`house-2f`) |
| ⭐ CE-3785 — a ramp that opens AFT | `OpeningDto.FacingDegrees` (0 forward — every ramp before, 180 aft): the frame pose's ramp (`FramePose.RampDirX/Y`, `RampOut`, `RampAlong`, `RampSide`), its floor and slab, the frame's box, the fire crossing's armour face (front / side / rear by the way it opens), the walker's walk-off leg, the foot (`VehicleOpeningsCatalog.RampFootLocal`) and "someone on the ramp" all read it. The **C-130** shapes its class's rear ramp (opening 1): hinge (−6.2, 0, −1.6) ⛔ SUPERSEDED → (−5.6, 0, −1.65), 3.2 × 3.1 m, §7.4c (CE-12042), 3.0 × 3.2 m, down 120° to the ground, facing 180; `c130-hold`'s rear WALL and its frame DOOR are gone (the ramp closes the rear). Rails `FrameReaderTests.CE3785_TheC130sRearRamp_*`, `CE3785_AManInTheC130sHold_WalksOffDownItsRearRamp` (red-proved: the facing ignored) |
| the frame path | `TrajectoryPoolManager.RegisterFrameTrajectory` / `IsFrameTrajectory` / `PoseFrameTrajectories` (in place, no allocation); a world registration at the same key drops it |
| the walk | `CarKinematicsSystem` re-poses the frame paths once per tick, serially, before the parallel move |
| rails | `PathfindingSolverSystemTests.CE3620_APathBetweenTheDecks…` (① — red-proved: no routing; a world path) · `CE3620_AFramePath_IsReposed…` (② the pool half — red-proved: no re-pose). ⏳ ② end to end (a man walking it while the frame turns) waits for a moving multi-deck template in a scenario (E3 / E6) |

### 7.4c E3 — the transport aircraft's layout *(`CE-3621`, `2026-12-22`; ✅ BUILT and attached to the C-130 — after CE-3786)*

| | as built |
|---|---|
| ⭐ **fitted to unreal-ig's NEW model** *(`CE-12042`, `2026-12-22`)* — the CURRENT numbers | 📄 [their note](../../blueprints/batches/NOTE_UnrealIg_To_Backend_C130_New_Model.md). Origin the centre of gravity, 2.7 m above the ground parked: `frameZ` **−1.65** · cargo floor x **−5.6 … +6.5** *(corrected `648f00468d`; was −7.8 … +4.5)*, y ±1.6 · **ONE storey 3.2 m**, hull walls x −5.6 … +9.5 · the flight-deck PLATFORM is a `landing` x **+6.5 … +9.5**, **1.1 m** up (z −0.55; their −0.3 would leave under the navmesh's 2.1 m) · stair x +4.0 → +6.5 · ramp hinge **(−5.6, 0, −1.65)**, **3.2 long × 3.1 wide**, ~19° down parked; closed it is a vertical barrier reaching the roof and spanning the 3.08 m between the side walls' inner faces, so CE-12040's lintel wall is gone and no slit is left · body box 29.7 × 38.8 × 10.0, centre (−3.5, 0, 2.3) · tyres nose (6.7, 0, −2.7) r 0.45, mains (−1.2, ±0.83, −2.7) r 0.55 |
| ⛔ SUPERSEDED by CE-12042 — the fit to the old model *(`CE-12040`)* | 📄 [their note](../../blueprints/batches/NOTE_UnrealIg_To_Backend_C130_Match_Our_Model.md) (user: no other model ⇒ HROT matches it). Aircraft frame, origin the centre of gravity 4.4 m above the ground parked: `frameZ` **−3.25** (floor 1.15 m up) · cargo floor x **−9.0 … +3.3**, y ±1.6 · storey 0 **3.35 m** ⇒ FLIGHT DECK x **+7.2 … +11.0**, z **+0.1** · stair x +1.8 → +7.2 (~32°) · hull walls x −9.0 … +11.0 · ramp hinge **(−9.0, 0, −3.25)**, 3.0 × 3.2 m, ~22° down parked · body box Height 12.4, BodyCentre (−1.5, 0, 1.8) · tyres nose (9.8, 0, −4.4) r 0.5, mains (−0.6, ±2.15, −4.4) r 0.65. ⚠ The CLOSED ramp stays a vertical barrier at the hinge in the simulation (the model draws it lying ~14° up along the belly — the IG's drawing only). A rear wall in storey 0 (merged, `hull-rear`) with one 3.0 × 3.0 m `gap` leaves only a 0.35 m LINTEL over the closed ramp's top (z −0.25); without it that slot would pass sight and rounds (rail `CE3785_TheC130sRearRamp_*`) |
| the layout ⛔ SUPERSEDED numbers (CE-12040) | `assets/buildings/c130-hold.building.json`: the C-130H's hold (12.3 × 3.2 m, 2.7 m high), the FLIGHT DECK forward a storey up, the stairs on the left of the hold's front, the rear wall's cargo RAMP DOOR (a frame door, §7.5a; 3.0 m wide, closed), hull walls (`hull-side/-front/-rear`, CE-3750), `pathsAboard` (§7.4b) |
| the origin ⛔ SUPERSEDED numbers (CE-12040) | ⭐ the C-130's catalog origin is its CENTRE OF GRAVITY (`ReferencePoint.CentreOfGravity`) ⇒ `frameZ` −1.6 (⚠ design estimate: a parked C-130H's cargo floor ~1.03 m above the ground, its centre line ~2.6 m) |
| attached to type 402 | ✅ one `DeckLayoutDto` line, AFTER the aircraft are defined (📐 the boats' section runs first: `KeyNotFoundException` for 402). It waited on CE-3786 — see the next row |
| ⭐ the aircraft carries *(`CE-3622`)* | type 402 declares 12 passenger seats (no crew seat). Its openings are arbitrated only for a vehicle with a `PassengerBuffer`: before, the ramp could never be lowered. Boarding on foot: scenario `mb-c130-board` |
| ⭐ CE-3793 — a man never walks under a frame | 📐 a walker's step near a frame was traced only at knee height (`HullProbeM` 0.5 m) — under the C-130 that line runs below the closed ramp's hinge and the cargo floor (1.05 m up), and `mb-c130-board` with the ramp shut put all four riflemen UNDER the 0.88 m belly. ⇒ `CarKinematicsSystem`: near a frame his step is traced a second time at HEAD height (`HeadProbeM` 1.5 m) against the frame's walls, shut doors and closed ramp (`TerrainWorld.FramesBlock`) — he stops at the ramp / the wall. Rail `FrameReaderTests.CE3793_WithItsRampShut_AManOnTheGround_NeverWalksUnderTheC130` (behind + side; red-proved). ⏳ he then waits at the shut ramp: asking it down is CE-3794 (the move order) |
| ⭐ CE-3786 — a hull hides its riders, not its carrier | 📐 the frame readers skipped only the ASKER's frame; a sensor aiming at a carrier's centre crossed its OWN hull (harmless for the open-topped LCM; the C-130's closed hold would have hidden it from every sensor). ⇒ `TerrainWorld.Target` (per thread, beside `Asker`): the frame the TARGET carries is skipped. Set by `TerrainWorldLosStrategy.Count` (every visual / thermal / radar sensor: asker = the observer, target = the target) and around a guided round's guidance (`GuidedRoundSystem`: target = its target). A man standing INSIDE a frame is no carrier ⇒ its hull still covers him. ⏳ gun aim points (`AimPoint`) do not set it yet — a gun aiming at a closed-hull carrier picks its aim as if the hull were cover. Rail `LosStrategyTests.CE3786_AClosedHull_HidesItsRiders_NotItsCarrier` (red-proved) |
| ⭐ the upper storey's hull walls run the WHOLE length | 📐 first built round the flight deck only: the hold was open above 2.7 m and the carrier's higher aim points were seen over the wall — the CE-3786 rail was vacuous until the shell was closed |
| proof | `FrameReaderTests.CE3621_TheC130Hold_…` — the decks, the stairs, the ramp door, a path from the ramp end up to the flight deck on its mesh, a solid shell, the ramp opening the rear (red-proved: no `pathsAboard`) |
| ② "not drawn by the terrain mesh" | by construction: a frame's pieces live only in its local world (`FramePieces.Local`), never in the world the terrain mesh is built from |

### 7.4d E6 — the small ship's decks *(`CE-3624`, `2026-12-22`; ✅ BUILT; re-scoped: the ship sails on terrain's navigation, not a path track)*

```mermaid
graph TD
    C[TKB 132 Ship_Small<br/>Gen.DeckLayout small-ship-decks] --> F[FramedBuilding on the ship<br/>pathsAboard]
    N[NavalPlanner + NavalMotionModel<br/>terrain, existing] --> C
    M[MoveToLocation with on = the ship<br/>CE-16000, existing] --> P[the frame's navmesh<br/>deck - door - stair - cabin]
    F --> P
```

| | as built (ship's frame: x forward, y left, z up; origin amidships at the water line) |
|---|---|
| hull | tapered bow: x −30 … +18 full 9.5 m, to 1.6 m at x +30; hull walls merged |
| cabin | x −4 … +4, full beam, floor **0.3**, headroom 2.4 m, plain bulkheads at both ends |
| weather deck | **2.7**, gunwale 1.0 m |
| companionway | stair x −2 → +2 on the centre line, 1.0 wide, rising from the cabin floor to the deck; the deck is open over it |
| deckhouse | x −2.6 … +3.4, y ±1.2, 2.3 m high; one 1.0 m door in its forward wall, **authored shut** (the walker opens it, `CE-3796`) |
| proof | `FrameReaderTests.CE3624_*` (red without the stair) · scenario `nv-ship-decks`: three sailors walk from the foredeck into the cabin by t ≈ 24 s while the ship sails |

**AS BUILT — a man opens a vehicle's own shut door** *(`CE-3796`, `2026-12-22`; ⛔ SUPERSEDES the interim "authored open")*. 📐 Before, `DoorPassageSystem`
read only the terrain's doors: men stopped before a shut frame door for good.

| | |
|---|---|
| one rule, two door sets | `DoorSpace` (`CarKinem/Systems/DoorSpace.cs`) says whose doors a path goes through: the terrain's, or — a path on a moving building — the building's own (`Pieces.Local.Doors`) with the path and the man in the BUILDING's coordinates (the pool's frame-local points: no pose error at any speed) |
| the door | the frame's ordinary door entity, found by `FrameDoors.Find(repo, frame id, index)` (no key string built); opened, held, turns and time-out as a terrain door. `DoorPassage.FrameId` tells the two apart |
| the walk | the door funnel (`CarKinematicsSystem.TryDoorFunnel`) reads the same `DoorSpace` |
| not covered | a door that IS a vehicle opening (a bus's) stays the arbiter's; a straight leg boarding from outside the template carries no door mark, so it opens nothing |
| proof | `DoorPassageSystemTests.CE3796_*` (ship still, and turned 90° sailing 8 m/s; 0 B in a steady frame; red with frame doors unread) · `nv-ship-decks`, `gb-deck-walk`, `bus-ride`, `mb-c130-board` pass |

### 7.5 Doors and openings

| | rule |
|---|---|
| the frame's own doors (a cabin's inner door, a ship's hatches, an aircraft ramp) | ⭐ the EXISTING door mechanism (R7): `DoorState` entities, `DoorCommandSystem`, `DoorPassageSystem`, `NavDoorways` — each frame door keyed (frame entity, door index in the template) instead of a world door index. Its walls in the existing damage table keyed the same way, so breaching reaches them. ⛔ No door bits. Plain openings need nothing |
| landing doors | doors of the STATIC building that holds the shaft (existing door entities) |
| the interlock | a lift leaves a stop only with its door and the landing door shut; ⚠ **a door that closes only when its doorway is clear does not exist** (searched: no occupancy check before a door closes) ⇒ built with the lift |

### 7.5a A frame's own doors — AS BUILT *(C5 slice 1, `CE-3609`, `2026-12-22`)*

```mermaid
classDiagram
    class DoorState { <<existing component>> State }
    class TerrainObjectKey { <<existing managed>> Key = "frame/<frame net id>/<door index>" }
    class DoorCommandSystem { <<existing>> opens / shuts any DoorState entity it owns }
    class FrameDoors { <<NEW static, Terrain/FrameDoors.cs>> KeyOf(id, i) · TryParse · HasDoors · StatesOf(view, frame, local, previous) }
    class FrameDoorSpawnSystem { <<NEW, cross-role Interactions>> the frame's owner asks once per frame }
    class FramePose { <<existing>> + Doors : DoorStates? }
    class FramePoses { <<existing>> Fill sets Doors · refilled on a DoorState write within a frame }
    class DoorStates { <<existing>> + OfFrame(states) (internal) }
    class TerrainWorld { <<existing>> frame readers pass f.Doors to the local world (was null) }
    FrameDoorSpawnSystem ..> EntityCreationRequest : one per template door (DoorState, TerrainObjectKey, SimTransform)
    FrameDoors ..> DoorState : reads
    FrameDoors ..> TerrainObjectKey : parses once per structural change
    FramePoses --> FramePose : fills
    FramePose --> DoorStates : Doors
    TerrainWorld ..> FramePose : ConsiderPieces · SegmentBlockedCore · QueryFire(local, f.Doors)
    DoorCommandSystem ..> DoorState : writes
```
*What the picture shows that prose hid: nothing new answers a door command — the frame door is an ordinary door entity, and only the READ side (the frame pose) learns to look it up.*

```mermaid
sequenceDiagram
    participant O as frame owner node
    participant S as FrameDoorSpawnSystem
    participant C as creation (ELM)
    participant D as DoorCommandSystem
    participant P as FramePoses.Of / Fill
    participant R as a sight / fire / floor reader
    O->>S: a FramedBuilding with a NetworkIdentity, template has doors, none exist
    S->>C: EntityCreationRequest × doors (the authored state, key frame/<id>/<i>)
    Note over C: replicates like any terrain door (the door egress / ingress)
    D->>D: DoorCommandEvent{Door} → DoorState Open (the owner of the door)
    R->>P: DoorStates.Of(view, world) → Frames
    P->>P: FrameDoors.StatesOf(frame) → FramePose.Doors (same instance while unchanged)
    R->>R: f.Pieces.Local.SegmentBlockedCore(lf, lt, f.Doors) — an open door is a gap
```

| ⭐ rule | why |
|---|---|
| the key is `frame/<frame NetworkIdentity>/<index in the template's local world>` | a string door key already rides the wire (`EntityDoorState`); ⛔ the world's `DoorIndexOf` answers −1, so no world table sees it |
| the frame's OWNER creates the doors, once (`HasAuthority(frame)`; skipped when they exist) | one owner per door, like a terrain door; a replica only reads |
| not saved (`TerrainObjectsSection` skips the key) and not reconciled (`TerrainObjectReconcile` skips it) | ⚠ the id is a runtime one; a frame's doors are remade, as the template authored them, with the frame |
| the pose cache refills on a DoorState write within a frame | 📌 red-proved: without it the opened door still blocks until the next frame |
| a frame with no `NetworkIdentity` (an editor-only test frame) has no door entities | its doors stay as authored |
| ✅ slice 2 (C5 ③, `2026-12-22`, user DECIDED A): a frame's walls BREACHED | ⭐ `BuildingDamage.FrameId` (0 = the world; else the frame's network id, `Building` 0, panels the template's own). The blast decides it in the frame's coordinates on its template's panels by the same rule (`AreaEffectSystem.BreachFrameWalls`); the damage system keys its record `frame/<id>` (`BuildingDamageSystem.FrameOf` / `FrameKeyOf`; no window record); the frame's own table (`BuildingDamageTable.OfFrame`, the same instance while unchanged) rides on `FramePose.Doors.Damage`, so sight, fire and the floor see the hole. ⛔ The world's table, the world remap, the scenario save and the reconcile never touch a frame record. ⭐ The WIRE is unchanged: the key `frame/<id>` names the frame (`EntityBuildingDamageIngressTranslator.FrameIdOf`) and the panels travel as they are — the decided field lives on the component only |
| rails (slice 2) | `FrameReaderTests.CE3609_AChargeBreaches…` (a Mk-82 against the shed-on-a-frame: a frame-keyed breach, its record asked for, sight through it; red-proved: no frame loop; no frame table) · `BuildingBreachTests.CE3609_AMovingBuildingsRecord_IsNeverReadByTheWorldsTable` (red-proved) · `EntityBuildingDamageTranslatorTests.CE3609_*` (red-proved: the frame branch dropped) |
| ⏭ a frame door's entity sits at the frame's spawn point (its `SimTransform` does not ride) | the readers never ask it; an AI door executor that walks to a door by its transform needs it carried (with the lift work, §7.6) |

### 7.6 The shaft, the lift links and the AI

| | rule |
|---|---|
| the shaft | a room of a static or buried building whose storeys leave the floor out (per-storey floor rings — `house-2f`'s stairwell shape) |
| the car | a framed entity on a vertical track, stops at the storeys' floor heights |
| lift links | off-mesh links between every pair of stops, new flag `Lift`, opened for men and for vehicles that fit (the `Jump` / `Climb` precedent, `NavDoorways.cs:620`) |
| the ride step | on `OffMeshTraversalStartedEvent` for a `Lift` link: call the car, wait for the doors, walk in, wait for the stop, walk out. Behaviour code ⇒ behaviours lane (or a generic crossing step they review) |

### 7.6a Stage D — the track, the lift links and the ride *(terrain, `2026-12-22`; CE-3613…CE-3618; READY-TO-BUILD)*

🔒 Dispatched by the coordinator ([HANDOFF_Coordinator_To_Terrain_Lifts](../../blueprints/batches/HANDOFF_Coordinator_To_Terrain_Lifts.md)).
INVENTORY (`2026-12-22`): `search_graph Class .*(Track|Lift|Elevator|Train).*` → 60 results, ⛔ no track, lift or train mover (sensor tracks,
director tracks); grep `TrackMotion` → none. Reused: `TraversalKind.Lift` = 7 (reserved by CE-13062), `LinkTraversal.Phase`, `LinkTraversals.Advance`,
the placed ladder's shape (`TerrainPlacedLadder` → `LadderLinks.TryPlaced`, its top FOUND at bake), `FramedBuilding` + `DeckLayoutDto`, `FrameDoors`,
`DoorCommandEvent`, `CarrySystem`, `Aboard`, the `near … in` / `aboard` / `throughwall` cues (the ship lane's, CE-13146).

```mermaid
classDiagram
  class Track { <<NEW component, unmanaged, authored>> Kind: Vertical | Path · Speed · PassMask }
  class TrackState { <<NEW component, unmanaged, recorded, NoScenario>> S · Phase · At · Target · PhaseTime · Calls (8 × 4 bits) · CallCount }
  class TrackStops { <<NEW, static>> Of(world, track, origin, heading, route) : the stops (world points) — the ONE function }
  class TrackCallEvent { <<NEW event>> Car · Stop }
  class TrackMotionSystem { <<NEW system, PostSimulation, before CarrySystem>> serves calls · doors · moves the car }
  class LiftLinks { <<NEW, bake>> a Lift link between every pair of a vertical car's landings · flag Lift }
  class EditablePolyline { <<existing>> a path track's route (stations = its points) }
  class FramedBuilding { <<existing>> the car's cabin template (the type's DeckLayout) }
  class DoorCommandEvent { <<existing>> the car's frame door, the landing doors }
  class LinkTraversal { <<existing>> Kind Lift · Phase wait / enter / ride / exit }
  class CarKinematicsSystem { <<existing>> the walker's step: the Lift phases (StepLift) }
  class CarrySystem { <<existing>> carries the riders (Aboard) after the car moved }
  Track "1" -- "1" TrackState
  TrackMotionSystem ..> TrackStops
  LiftLinks ..> TrackStops
  CarKinematicsSystem ..> TrackStops
  TrackMotionSystem ..> TrackCallEvent : consumes
  CarKinematicsSystem ..> TrackCallEvent : publishes (a command)
  TrackMotionSystem ..> DoorCommandEvent : publishes
  CarKinematicsSystem --> LinkTraversal
  TrackMotionSystem --> FramedBuilding : moves its entity
  CarrySystem ..> TrackMotionSystem : after
```
*What the picture shows that prose hid: there is ONE function for where a car stops (`TrackStops.Of`), read by the mover, the bake and the rider —
none of them can disagree; the rider never writes the car (it CALLS it, an event), and the car never writes a door (a door command).*

```mermaid
sequenceDiagram
  participant M as man (walker's step, StepLift)
  participant E as TrackCallEvent
  participant T as TrackMotionSystem (car's owner)
  participant D as DoorCommandEvent
  participant C as CarrySystem
  M->>M: his path's Lift mark in reach: LinkTraversal{Lift, Phase Wait, From landing i, To landing j}
  M->>E: call stop i
  E->>T: queued (served in order)
  T->>T: move to stop i (closed doors), arrive (±1 cm)
  T->>D: open car door + landing door i
  M->>M: Phase Enter: doors open and car at i ⇒ walk to the cabin centre, Aboard added WITH its value
  M->>E: call stop j
  T->>T: doorways clear ⇒ close doors (both shut) ⇒ move to j
  C->>M: carried (Aboard) each tick
  T->>D: open at j
  M->>M: Phase Exit: walk to landing j, Aboard removed, the traversal ends, his move resumes
```
*What it shows: a ride is the ladder's single entry, with phases that WAIT on the car — the AI's brain changes nothing (one path, one Lift mark).*

```mermaid
graph TD
  SP[SimHostCoreLogicPack - the muscle tier] --> TM[TrackMotionSystem - PostSimulation, UpdateBefore CarrySystem]
  SP --> GK[GroundKinematicsModule: CarKinematicsSystem - StepLift]
  CIC[CoreInfrastructureCapabilities.Interactions - every host] --> CS[CarrySystem]
  TM --> CS
  NAV[navmesh bake: StaticObstacleBake collects placed cars] --> LL[LiftLinks]
  LL --> P[DotRecastNavmeshProvider: Lift mark on the waypoint]
```
*What it shows: the mover sits beside the other movers (the muscle owns a car's position as it owns a vehicle's), so on a node that does not own it
nothing moves it twice; the links are made where the ladders' are.*

| # | decision | ⭐ lean (taken by the receiving lane; the user may overturn) | rejected (one line each) |
|---|---|---|---|
| **TR-1** | what a lift car IS | a PLACED entity of a car type (TKB, its `DeckLayout` the cabin template), with `Track` — the placed ladder's shape | a template `lifts:` row spawning an entity (a building spawning entities: no precedent, two owners of one car) |
| **TR-2** | where a vertical car stops | FOUND, like a placed ladder's top: every floor surface at its LANDING point (1.2 m out through its door, +X of the car) from its foot up to `MaxRiseM` — `TrackStops.Of` | authored heights (two sources that can disagree with the building) |
| **TR-3** | a path track (a train) | its route is its `EditablePolyline` (the features' polyline, local to the car), every point a station unless `PassMask` says passed | a new route component (a second polyline) |
| **TR-4** | calls | `TrackCallEvent` (any node, a command); the car's owner serves them FIFO, a stop already queued is not queued twice | writing the car's state (another entity — the parallel rule) |
| **TR-5** | doors | the car's frame door 0 and the landing door nearest the landing (a terrain door within 1.5 m) by `DoorCommandEvent`; a door closes only when its doorway is clear of bodies; the car moves only with both shut and its swept box clear | doors driven by their own timers (no interlock) |
| **TR-6** | the ride | `LinkTraversal` Kind `Lift`, phases Wait → Enter → Ride → Exit in the walker's step (`StepLift`); Enter adds `Aboard` with its value; Ride lets the carry move him (the step writes nothing); Exit removes `Aboard` | a separate lift-ride system (two writers of one body) |
| ↳ **TR-6 velocity** (`CE-3929`, `2026-12-30`, as built) | the ride's velocity | riding (`LiftRide.Ride`, `Aboard`), his `SimVelocity` is the CAR's — the carry's own move of him per tick (`CarrySystem.LiftVelocity`; a car type may carry no `SimVelocity`); 📐 before: his last walk's 6.8 m/s sideways, 0 up, the whole ride ⇒ the IG dead-reckoned him sideways and snapped (unreal-ig, `mb-lift-ride` live). ⛔ only a lift ride — a deck walker writes his own motion | |
| **TR-7** | who may take a Lift link | every man (as a ladder: `LadderModifier`'s owners) and a vehicle that fits the cabin (⏳ later — no vehicle lift in stage D's scenarios) | closed by default (an order would have to open it) |

⚠ **What stage D does not do:** a car stopping between floors on a fault, a car carrying a vehicle (TR-7 later), a cable cut (a destroyed car = §7.7's
destroyed frame, CE-3610).

#### 7.6b AS BUILT — stage D *(terrain, `2026-12-22`; CE-3613…CE-3618 — the diagrams in §7.6a hold; what the build changed or added)*

| piece | as built |
|---|---|
| the types | TKB `Lift Car` 8880 (cabin `lift-cabin`, Vertical, 1.5 m/s) · `Train Car` 8881 (`train-car`, Path, 8 m/s, a shuttle: Dwell 12 s); a `TrackDto` type is MUSCLE-owned (`HrotOwnershipGroups.HasKinematics`) |
| the components | `Track` 15 (from the type) · `TrackState` 16 (NoScenario; added WITH its value at first sight: Origin, Yaw, S, At, Target, Phase, PhaseTime, Calls FIFO, **V** — its speed) · `TrackCoupling` 17 (authored: Leader, Behind) · `TrackCallEvent` 5120 |
| the mover | `TrackMotionSystem` — `SimHostCoreLogicPack` PostSimulation; `CarrySystem` `[UpdateAfter]` it. ⭐ **Every departure goes through Closing** (📐 the first cut went Idle → Moving without reading the doors). It starts and brakes at 1 m/s² (📐 a train went 0 → 8 m/s in a tick; its speed is `TrackState.V` — a car type has no `SimVelocity`). The doorway hold is a **lift's** (a train's side openings are gaps). A landing door the car is not at is LOCKED |
| the links | a lift car is a placed link source in the ONE list the ladders use (`TerrainPlacedLadder.Lift`), collected by `StaticObstacleBake` at its ORIGIN and mixed into the bake signature; ⭐ the creation pack holds it Constructing until this node's bake has its links (as a static obstacle — 📐 without it the man planned before the lift existed). `LiftLinks` → `NavPolyFlags.Lift` 16, opened by the ladder permission; the link-filter table grew 16 → 32 |
| the ride | `LiftRide` + `CarKinematicsSystem.StepLift` (Wait 10 · Enter 11 · Ride 12 · Exit 13 in `LinkTraversal.Phase`); the car table built in the walker's serial pre-pass; `Track` / `TrackState` declared stable reads. ⭐ A lift mark is in reach only at the man's level, and ⭐ **`RoadGraphRouter.Append` merges two points only at one height** (📐 the top landing replaced the foot and the mark moved 6 m up — the man never rode) |
| the train | coupled floors MEET on 0.3 m gangway plates (the template), so a man walking between cars passes his `Aboard` from one to the other by the walker's own floor rule — no new code |
| scenarios | `mb-lift-ride` ✅ · `mb-lift-safety` ✅ (the Stander steps in once the Rider is inside — standing in the only way in, he was pushed aside) · `mb-train` ✅ (stations are open pits with platforms; the men leave by a side DOOR first — ⚠ CE-5074) |
| a destroyed car | ⭐ **R-5070** — held where it is as a standable wreck; a train with one destroyed car stops whole (rails `TrackMotionTests.CE5075_*`) |
| ⏳ not built | ⭐ **CE-5074 BUILT `2026-12-29` — §7.6c** (⛔ was: a move from inside a frame straight to a world goal plans on the ground's mesh, which does not know the frame: it walks into the frame's walls). ⭐ Until it is built, an idle man's restless step is HELD while he is `Aboard` (CE-2605, behaviors, [AQ103](../../blueprints/Architect_Question_103_Idle_Life.md) row B) — 📐 T17: the step led a rider with no order out through a stopped car's open door. ⚠ **CE-3610** (C6) — depenetration and items aboard open; the destroyed frame decided (R-5070, CE-5075 built) |

⭐ **CE-15027** *(drone, `2026-12-27`, tutorial T80)* — two ways a car stood open for good with its rider inside: a door reopened for a man while the car was already leaving (the call is off the queue; the open car now looks at its `Target`
too), and a landing door that refused to shut while a man stood in its leaf (told again after `CloseAgainSeconds`).

#### 7.6c AS BUILT — leaving a moving building for a goal outside it *(terrain, `2026-12-29`; CE-5074, R-5087 — user: "Yes, I'm approving lean B.")*

```mermaid
sequenceDiagram
  participant M as a man's move (world goal)
  participant S as PathfindingSolverSystem
  participant F as the frame's mesh (IFrameNavmeshes)
  participant W as the world's mesh
  M->>S: request (start on a frame's floor, end outside its box)
  S->>S: SolveOnFrame — both ends aboard? no
  S->>S: TryLeaveFrame — a man, not KeepAboard, a pathsAboard template WITH doors
  alt the frame moves (> 0.1 m/s) or every door is shut
    S-->>M: unreachable — he stays
  else stopped
    loop each OPEN door that leads OUT (one side on the deck's mesh, the other outside the box)
      S->>F: start → the doorway's inner point (0.8 m in)
      S->>S: the outer point (0.8 m out) + round the box (grown 1 m) until the goal is in view
      S->>W: the last corner → the goal
    end
    S-->>M: ONE world path (the frame leg posed once — the frame is still), the cheapest door
  end
```
*What the picture shows that prose hid: the world's mesh does not know the building, so the way ROUND it is the solver's own step — without it the world leg from the
back door ran straight back through the house (measured on the first build).*

| piece | as built |
|---|---|
| the routing | `PathfindingSolverSystem.TryLeaveFrame`, right after `SolveOnFrame` — the sibling of CE-3874's `TryDeckExit` |
| stopped | `FramePose.Velocity` below `FrameStoppedMps` 0.1 m/s |
| a way out | a template DOOR (`Pieces.Local.Doors`, its state from `FramePose.Doors`, else as authored) or a wall GAP (a doorway with no door, always open — 📐 the train car's sides: its "doors" are only `TrackMotionSystem`'s phases), whose two points `DoorwayStepM` 0.8 m either side of the doorway lie one ON the deck's mesh and one OUTSIDE the box (an inner door between rooms is not one) |
| round the building | `AroundBox`: the box grown by `AroundBoxMarginM` 1 m; the shorter of the two ways past its corners until the line to the goal clears it |
| ⛔ left as before | a move that keeps him aboard (`KeepAboard`); a template that is not a closed hull (no `pathsAboard`: the LCM's open well keeps its bank and ramp routes — 📐 the first build broke `CE3812`'s "ordered into the water"); ways out that are open but none of which plans ⇒ the old routes; a vehicle. ⭐ Every way out SHUT ⇒ unreachable |
| the train car | `train-car.building.json` opts in (`pathsAboard`: a closed hull) — 📐 without it `mb-train-leave` left all four men aboard and the train carried them back |
| ⚠ not covered | the frame starting to move while he walks out (the path was planned on a still frame); a building whose outline is not near its box (a long L-shaped one) |
| proof | rails `PathfindingSolverSystemTests.CE5074_*` (out by the open back door past the shut front, round the house — red-proved: no exit step; a moving building ⇒ unreachable — red-proved: no stopped check) · scenario `mb-train-leave` ✅ (the four men ordered straight from inside the stopped cars to the platform; walls never crossed) · `mb-train`, `mb-lift-ride`, `mb-lift-safety` ✅ |

### 7.7 Across nodes, save, and a destroyed frame (R10)

| | rule |
|---|---|
| the handle | `Aboard.Frame` is an `EntityRef` (`EntityRef.cs:26`), never a raw `Entity` (a local handle means nothing on another node) |
| who carries | ⭐ the node that OWNS the rider's position carries him (the existing seat rule, `EmbarkedStateSystem`); the world transform replicates as today |
| ⭐ the wire (CE-3611, as built) | `dtAboard` 275 (`EntityAboard`: Active, FrameId = the frame's network id, Local, LocalYaw), the Muscle group → every node; sent on boarding, on a move in the frame beyond 5 cm / 2°, and on leaving (Active 0) — never while he stands still. Ingress sets / removes it; ⛔ a receiver does not carry him (`CarrySystem` carries only a body whose position it owns). Rails `EntityAboardTranslatorTests` (red-proved: no frame id; an exact compare; no leave). ⏳ ① end to end (a split cluster, 60 s) not run — the wire half is proven, the positions travel as before |
| the replica's display | a receiver that holds the frame's replica and `Aboard` draws the rider at its frame replica × `Local` (presentation only), so the rider does not drift from the frame by two separate smoothings |
| save / load | ⛔ SUPERSEDED by the build (CE-3611): ~~`Aboard` saved with its frame as a link (the `IsEmbarkedTag` translator's shape)~~ ⇒ ⭐ `Aboard` is NOT saved (`DataPolicy.NoScenario`): it is DERIVED — the walk sets it from the floor under him on every step (`CarKinematicsSystem.MarkAboard`), and its link is a NETWORK id that a load reallocates (a saved link could name another entity). A loaded man standing on a deck is aboard again on his first step, a stale link corrected (rail `CarrySystemTests.CE3611_*`). Recorded as before |
| a frame destroyed or collapsing | ⭐ **R-5070 (user `2026-12-22`): A DESTROYED frame is a WRECK that stays standable** — its mover stops it where it is (`TrackMotionSystem`: a destroyed car, or a train with one, held; doors jammed; calls dropped — CE-5075), its floor still carries, the men in it stand in it and leave by an open door or a breach; seated riders as today (killed, their bodies stay aboard the wreck). Falling is only for what really falls (an aircraft shot down, by its own motion) or COLLAPSES (a separate state, as bridges and houses — ⏳ no moving building collapses yet). ⛔ SUPERSEDED: ~~`Aboard` riders: removed; they fall to the surface below~~ — it made every wreck a thing men fall and walk through |
| proof | a split cluster: a rider owned on one node, the frame on another — he stays inside the cabin on both (item 5) |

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

### 7.8a The layout as a client builds it — AS BUILT *(`CE-3787`, `2026-12-22`; unreal-ig's CE-11133 rule 2)*

> 🔒 User (via unreal-ig): *"most cases are just that the moving building in a vehicle has no inner walls or floors/roofs as they are merged with vehicle's hull (bus,
> smaller ships, truck). so unreal must know what walls/floors/roofs are merged to avoid rendering them"* · *"isn't the layout based on some template mentioned in TKB?"*

```mermaid
classDiagram
    class FrameLayouts { <<NEW static, Terrain/FrameLayouts.cs>> RecordsOf(pieces) · RecordsOf(assets, template) · RecordsOf(tkb, assets, type) — once per template }
    class BuildingRecords { <<existing, the ONE walker>> Of(world, group) }
    class FramePieces { <<existing>> Local — the template in the vehicle's frame }
    class PanelRecord { <<existing>> + Merged }
    class WalkableRecord { <<existing>> + Merged }
    class OpeningRecord { <<existing>> + DoorIndex (the live key frame/<id>/<index>) }
    class TerrainBuildingExpander { <<existing>> reads "merged" (wall) · "floorMerged" (storey) · "roofMerged" (template) }
    class TerrainWallPanel { <<existing>> + Merged }
    class TerrainWalkable { <<existing>> DrawnByEntity (CE-4692) carries the floor / roof mark }
    FrameLayouts ..> FramePieces
    FrameLayouts ..> BuildingRecords
    BuildingRecords ..> PanelRecord
    BuildingRecords ..> WalkableRecord
    TerrainBuildingExpander ..> TerrainWallPanel : Merged
    TerrainBuildingExpander ..> TerrainWalkable : DrawnByEntity
```
*What the picture shows that prose hid: no second expansion and no new record type — the template's marks ride the existing pieces into the existing walker.*

| rule | why |
|---|---|
| a pure FUNCTION of the type's template, nothing in HROT "sends" — the gateway calls it and publishes once per vehicle TYPE | 🔒 the user's correction; frames are rigid, so one result per template (cached) |
| every piece included, each `Merged` when the vehicle's model draws it | the user's rule: the IG must know what NOT to render |
| `lcm-well`: everything merged (its model — ui's kit — draws the well, deck and gunwales) · `c130-hold`: the hull walls and roof merged; the cargo floor, the flight deck and the stairs NOT (the model has no interior) | ④ of the note |
| a door keeps its place on its panel, merged or not, with its `DoorIndex` ⇒ the live door is `frame/<vehicle network id>/<DoorIndex>` (§7.5a) | per vehicle only its door states and riders differ |
| ⚠ the simulation ignores the mark (a merged wall blocks and is walked like any) | D-2 unchanged |
| 📐 the expander's per-building walkable copy dropped `DrawnByEntity` — fixed (red-proved) | the floor mark would never have reached a record |
| rail | `FrameReaderTests.CE11133_AMovingBuildingsLayout_…` (red-proved: the wall mark unread; the copy dropping the floor mark) |
| ⏳ rule 1 (`Aboard` replicated) | CE-3611 C7, next |

### 7.9 A room in a room, a frame in a frame *(user, `2026-12-19`)*

> 🔒 *"What if there is a tunnel, and in the tunnel there is a train where each car is our moving platform? … A room inside a room?"*

⭐ Yes, by the same rules, with ONE addition: **frames nest.** `Aboard` is on anyone or anything standing in a frame, and a frame entity can
itself be `Aboard` another frame (a train car in a tunnel is NOT aboard anything; a jeep in an aircraft is; a lift cabin inside a ship is).

| case | what it is |
|---|---|
| a train in a tunnel | the tunnel is a STATIC buried building (the world frame); each car is a vehicle entity on a track with a framed cabin. A man in a car is `Aboard(car)`. The car's floor is above the tunnel's floor, so `SurfaceZ` (highest within the step) puts him on it; the car's walls and the tunnel's walls both block; the ground does not count inside the tunnel's volume (§4) |
| walking from car to car | the end openings of coupled cars meet within a step; the floor under his feet changes frame, so his own step re-marks him `Aboard(the next car)` — the same rule as stepping out of a lift |
| a jeep in an aircraft, a lift cabin in a ship, a plane on a carrier's deck | the inner frame is `Aboard` the outer one; a man in it is `Aboard` the inner one |
| the carry | `CarrySystem` (§7.3) runs **by depth**: frames aboard nothing first, then what stands in them, then what stands in those (each pass per-entity, writing only itself). A man in a jeep in an aircraft is placed after the jeep, the jeep after the aircraft. Depth capped (4) — a deeper chain is refused at boarding |
| sight and fire | a ray is tested against every frame whose box it crosses, in any order: the walls of the car, of the tunnel and of the world all block |

**AS BUILT — the cap at boarding** *(`CE-3623` ②, `2026-12-22`)*. The rule: a body may board a carrier while it would have at most **4 carriers**
(`Riding.MaxDepth`, the one constant — `CarrySystem.MaxDepth` refers to it): `Riding.CarrierDepth` (the carrier and every carrier above it, seats or
`Aboard`) ≤ 4, `Riding.MayBoard`. Two doors into a carrier, both closed:

| way aboard | refusal |
|---|---|
| a SEAT (`Embarkation.TryEmbark` / `TryEmbarkAt` / `CanEmbark`) | `EmbarkResult.TooDeep` (appended); the use menu and the forms show it as not possible |
| a STEP onto a deck (`CarKinematicsSystem.FinishMove`) | held like a closed barrier; a body already aboard it is never thrown off. The carrier chain is read from the tick-start view (`Aboard` declared) |

Each refusal is logged once per body and carrier (`[Boarding] refused: … would nest 5 deep (max 4)`). Rails `FrameRiderTests.CE3623_*`,
`EmbarkationTests.CE3623_*` (red with `MayBoard` always true). ⚠ Only the chain ABOVE the carrier counts: a jeep with men in it boarding at depth 4
still takes its men to 5 (the carry places them at the cap). Part ① (a jeep in a flying transport) is aero's `CE-13162`.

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


### 7.10 Moving walls and men (R13)

| | rule |
|---|---|
| a lift / train car | moves only when its door's doorway, the landing door's doorway and its own swept path are clear of men and things; a door closes only when its doorway is clear (new, with the lift) |
| a free mover (ship, aircraft) | is not held by men. After the carry, a man or thing left INSIDE a frame's solid (a hull drifting against a man on the quay) is pushed out to the nearest free point — the standard depenetration — and nothing is ever left inside a wall |

#### 7.10a AS BUILT — what a moving building does to what stands in its way *(terrain, `2026-12-23`; CE-3610 C6)*

🔒 User `2026-12-23`: *"the moving building should stop. And damage the vehicle … we consider the vehicles impenetrable … they should basically stop, as we are not using any
advanced physics"* · *"Implement also the crash. By killing the guy"* · *"the vehicles controlled by HROT, not those from Sumo … make sure their correct bounding boxes are used from
the TKB"*.

```mermaid
sequenceDiagram
  participant M as the movers (walkers, vehicles, boats, aircraft, TrackMotionSystem)
  participant C as CarrySystem (the Muscle, after every mover)
  participant K as FrameContacts
  participant D as damage chain (DamageAssessedEvent → egress → the Health owner)
  M->>M: every body moves
  C->>K: ⓪ HoldAgainstVehicles: a frame that moved INTO an HROT vehicle's TKB hull
  K->>K: the frame put back where it stood last tick (it stops: every mover reads it next tick)
  K->>D: both hurt once per contact: (closing / 10 m/s)² × 2 × the other's share of the mass
  C->>C: ① seats · ② riders (Aboard) placed on the frames' poses · ③ team carries
  C->>K: ④ PushOutBodies: a man (not riding, not crossing, not this frame's PASSENGER) the frame moved INTO this tick (outside its box where it stood), feet to head
  K->>K: put at the nearest point OUTSIDE (never into it), ≤ 1 m, the way not shut by a wall or another frame
  K->>D: no room ⇒ CRUSHED: the run-over's lethal blow, the frame its source
  C->>K: Remember every frame's pose (next tick's "where it stood")
```
*What it shows that prose hid: no mover changes — the stop is ONE put-back after all of them, so a lift, a train, a ship and an aircraft stop the same way; and the crush is decided on the
Muscle but applied by the man's Health owner (the brain) through the existing chain (CE-3246's egress / ingress) — nothing new crosses the wire.*

| piece | as built |
|---|---|
| the vehicles | ground and water hulls (`Locomotions`: Wheeled, Tracked, Amphibious, Surface); ⛔ a SUMO car (`TrafficCar`) is passed over; ⛔ a frame against a frame waits for CE-5076; its own cargo (`Riding.CarriedBy`) is never met |
| the hull | `EntityFootprint.HullDimensions` — the TKB's: `VehicleParams` (from the type's `VehicleParametersDto`), else `BodyGeometryDto`; ⛔ no guessed fallback (a contact on a made-up box would stop a building on air) |
| a contact | only a NEW one (the frame moved into the hull this tick) — a vehicle already overlapping never freezes a frame; ⛔ the vehicle is never moved |
| the man | `PushOutBodies`; ⭐⭐ CE-2606 (behaviors, `2026-12-24`): **only a NEW contact** — the frame moved INTO him this tick (he was outside its box where it stood; on its first tick nothing moved), as for a vehicle; and a man in THIS frame's own passenger list is never pushed. 📐 the C-130's nine paratroopers in `ab-c130-heavy-drop-raid` were all crushed at t 0: on the run's first tick the Hercules' list is empty and no tag is set (the load boards them after the Muscle's first tick); the band is his whole height (1.7 m) — a hull over the quay reaches him under its deck; ⚠ a man standing at the deck's own height is ON its floor and becomes a rider (his step), never pushed |
| things at rest | `RestAboard.Mark` from `BallisticsSystem.NoteLying` (a grenade, a stone) and `Embarkation.Leave` (a load set down, a charge placed); a thing picked up again: its seat carries it, the deck's mark goes |
| rails | `FrameContactTests` (7, each red-proved) |

#### 7.10b ⏳ Vehicle against vehicle — the user's rules, for CE-5076 *(recorded `2026-12-23`; ⭐ SUPERSEDED as the owner by [DESIGN_Vehicle_Collisions](../vehicle-tactics/DESIGN_Vehicle_Collisions.md), which carries them as `contact-breach.json` columns, the tasks and the scenarios — this table is their first statement)*

🔒 User `2026-12-23`: *"if the vehicle is a tank … the other vehicle, if it is a personal car or something small … the tank would simply go over the small vehicle, making it flat …
is not stopped, is not damaged"* · *"If the vehicle is bulldozer … ramming into some other vehicle which is of lighter category … the small one should be moved out of the way"*.
📐 Today two ground vehicles only steer around each other: `HullClearance.StepBarrier` reads the terrain only — a vehicle that fails to avoid another drives through it.

| the pair | outcome | built from |
|---|---|---|
| a heavy armoured hull (Tracked, ≥ 17.5 t) meets a LIGHT car (Wheeled, ≤ 3.5 t) | ⭐ the tank is not stopped, not damaged; the car is DESTROYED (its crew killed by the existing rule) and left as a CRUSHED hulk that blocks nothing; the IG draws it flat or a ground mark (⏳ a crushed flag on the vehicle's appearance — measure the appearance state first) | `VehicleImpactSystem.CrushMassKg`'s run-over; `EmbarkedStateSystem`'s kill; `WreckObstacleSystem` makes no obstacle for a type without the wreck descriptor |
| a BULLDOZER (a bladed engineering hull) meets a LIGHTER vehicle | ⭐ PUSHED: put just ahead of the blade each tick, moved as far as the blade moved, damaged by the closing speed; the push stops (and the dozer with it) when the pushed one would meet anything | `ContactBreach`'s push; §7.10a's nearest-free-point. ⛔ no turning, no tipping, ONE level of push (a car pushing a car stops) — kinematic, never forces |
| any other pair | both STOP, both take damage by closing speed × mass | §7.10a's rule, a ground vehicle as the mover |

⛔ Rejected: a physics engine — it would cost the same result at every thread count, exact replay, and one owner per position (two bodies moving each other across nodes); its gain
(spinning, tipping, piles) is not what this simulation needs.

### 7.11 Who registers what, and who calls it each frame

```mermaid
graph TD
    CIC[CoreInfrastructureCapabilities.Interactions - declared by every host plan] --> ES[EmbarkedStateSystem - Input: tag / untag only]
    CIC --> CS[CarrySystem - end of PostSimulation: every seat, team carries, Aboard by depth]
    SP[SimHostCoreLogicPack - SimHost, editor muscle] --> GK[GroundKinematicsModule: CarKinematicsSystem]
    SP --> AM[AirMotionModule]
    SP --> TM[TrackMotionSystem - lifts, trains]
    GK --> CS
    AM --> CS
    TM --> CS
    CS --> FP[FramePoses - per view, double-buffered]
    FP --> Q[TerrainWorldQuery readers: SurfaceZ, SegmentBlocked, StepBarrier, ballistics]
```

*What the picture shows (⭐ as built, CE-3719 §7.3a): the ONE carry is in the cross-role set every host declares — where `EmbarkedStateSystem` is — so no node that owns a passenger lacks it (in a cluster that is the Muscle; elsewhere it is a no-op); it runs after the motion sources by `[UpdateAfter]` where they exist. ⚠ Not drawn as measured: whether CGF composes `SimHostCoreLogicPack`'s motion systems — the build checks it before item 5.*


### 7.12 Cover points and window positions *(user, `2026-12-19`)*

> 🔒 *"looking from cover inside a moving platform is only okay as a last resort if there is no other cover around."*

📐 **Measured — the two kinds that exist:**
- **Static cover is BAKED.** `TerrainCoverProvider` generates cover points and window firing positions (`CoverKind.WindowFiring`) along every
  wall once per terrain load, immutable after the build. A point inside a solid is dropped (`TerrainCoverProvider.cs:169`).
- **A vehicle is cover READ LIVE, and only while STANDING.** Its sides are cover points only below `VehicleCover.StandingSpeed` (0.3 m/s,
  `VehicleCover.cs:23`), computed from the query's own view, so a car that drives off stops being cover on the next query (CE-3142, R-243).

⇒ ⭐ **The rule, built from those two (no third mechanism):**

| where the cover is | how it is made | who is offered it, and how it scores |
|---|---|---|
| a static or BURIED building | baked as today: the buried walls are ordinary walls. ⭐ Extended: a cover point in EARTH is dropped (`InEarth`, beside `InsideSolid`), and a window position whose outside is earth is no firing position | everyone, as today |
| a MOVING building, for a man ABOARD it | the same generator run ONCE PER TEMPLATE in frame coordinates (`FramePieces`), placed by the frame's pose at query time — the vehicle rule's "read live" shape | ⭐ normal cover: the deck IS his world (a man on a ship's deck under fire takes cover behind its superstructure; a rifleman fires from a train's window) |
| a MOVING building, for a man NOT aboard it | the same points | ⛔ never while the frame moves (above `StandingSpeed`: the vehicle rule). Standing: offered as a **LAST RESORT** — scored below every static and buried point in reach, so it wins only when nothing else is near |

| ⭐ the scoring | |
|---|---|
| a point carries its FRAME (`CoverPoint.Frame`, null = the world) | one field on the existing struct; the providers fill it |
| the last-resort rule | a fixed penalty for a frame point to a man not aboard that frame, larger than any score gap between static points ⇒ a static point in reach always wins |
| a frame that starts moving while a man holds its cover | it is no longer offered; the man's next cover query moves him (the vehicle rule today) |

📌 *Why a last resort and not never:* a parked transport on an open airfield may be the only cover there, as a parked truck is today.

⭐ **A framed VEHICLE has two kinds of cover, and they rank differently** *(user, `2026-12-19`: "Imagine a bus. It's still a vehicle, and
probably much better cover is to go around it and hide behind it and not to go inside it.")* — for a man NOT aboard, from best to worst:

| rank | cover | made by |
|---|---|---|
| 1 | static and buried buildings, terrain, fighting positions | baked (`TerrainCoverProvider`), as today |
| 2 | BEHIND a standing vehicle — a bus's side, a parked transport's hull | the existing live vehicle cover (`VehicleCover`, CE-3142): its box, outside, unchanged |
| 3 | INSIDE a standing frame — the bus's seats, the transport's cargo deck | the frame's interior points (this section) — the last resort |
| ⛔ | anything on a frame that moves | never offered |

⇒ the frame's interior points carry a penalty larger than the gap between ranks 1 and 2, so getting into a bus never beats going around it.
For a man ABOARD, rank 3 is his normal cover (he is already in the bus).

⭐ **AS BUILT — CE-3627 (backend `2026-12-23`):**

| piece | as built |
|---|---|
| per template | `FramePieces.Cover` — `TerrainCoverProvider.Build(Local)` run once, **with the pieces** (`FramePieces.Build`, never by a query), in frame coordinates; points below the template (the scratch ground) dropped |
| placed at query time | `FrameCover.Append` (one helper): this view's `FramePoses`, each point posed; `CoverPoint.FrameId` (appended; the struct is 32 bytes — nothing stores or sends it). Skips a frame that moves (`VehicleCover.StandingSpeed`) unless the man is aboard it (`Aboard`, or seated in it) |
| who asks | `CoverPointsGenerator` (the EQS cover and window queries) and `UnderFire.CoverNear` (the reflex, stress, restless) |
| last resort | score − `FrameCover.LastResortPenalty` (10; a static point's whole spread is ≈ 6.5); `CoverNear` ranks a last-resort point behind every other |
| path cost | a frame point (result flag `OnFrame`, bit 9) is not judged by the world navmesh: straight distance, a metre of height counted as 3 (`PathCostScoreTest.FrameClimbFactor`) |
| the move (behaviors' `EqsTacticsNodes`, cross-lane) | a man aboard is sent by `WalkAboard` to the point taken into the frame (`FrameCover.ToLocal`, moved on by the answer's age); a new answer re-walks only for another place **on the deck**. 📐 With a world `MoveTo` he was re-sent every answer as the ship sailed and flipped between the cabin and the lee |

✅ Rails `TerrainEqsTests.CE3627_*`, `TacticsTreesTests.CE3627_*`; scenario `nv-deck-cover` (a sailor on the small ship's weather deck, under a PKM from the beach, takes the far side of the
deck by the deckhouse and stays — 📐 the gunwale and hull there hide him, so he does not go right behind the deckhouse).
⚠ Not covered: the reflex's prone crawl aboard is still a world `MoveTo` (re-planned in the frame by the solver, not re-aimed as she sails); a craft that does not opt into
`pathsAboard` gives points but no path to them; the man ashore reaches an interior point only by the ramp (no frame path from outside).

### 7.13 Authoring in the editor — a lift car, a train, its route and its couplings *(ui, `2026-12-24`; CE-6621…CE-6624; build-state: BUILT `2026-12-24` — as-built at the end of this section)*

📌 **Found walking tutorial T17** (PLAN_Tutorials R7, `mb-lift-ride` / `mb-train`): stage D (§7.6a) built the cars, but an author could place
neither — so the moving rooms existed only in hand-written scenarios. Mockup (R-4143): [`mockups/moving-rooms-editor.svg`](mockups/moving-rooms-editor.svg)
(`scripts/gen-moving-rooms-editor-mockup.py`).

**INVENTORY** (grep + the live editor; ⚠ the graph was not queried this session — coverage unchecked): the picker drops a type with no `TkbMasterDto`
(`EntityTypeCatalog.Build`, `:81`) — `NedTkbCatalog.CarTemplate` adds none ⇒ **neither car is listed**; side-less obstacles are listed from
`PlacementToolRegistry.Graphics` (the Ladder, CE-3723); a placed entity's birth extras are `MacroBirth` / `GameplayBirth` / `TerrainBirth` /
`LadderBirth` / `PlayableBirth`, all called from `ScenarioSpawnAdapter.ArmPlacement`; Edit Shape (`VertexEditGizmo`) edits ANY `EditablePolyline` as
offsets from the entity's origin — the same frame `TrackStops.Of` reads; the Unit form's relation rows are `FormList`s (`HrotForms`), and a reference
to another entity is written as an attribute carrying its network id (`DeviceLink` → `FormAttributes.WriteDeviceRef`, the four routing tables);
**nothing** in the editor reads or writes `TrackCoupling` (searched `Hrot/`, `FDP/`: only the mover and the registry). Searched `docs/` + `.dev/`
for an editor intent for cars: none.

| claim | code — how it IS | design basis |
|---|---|---|
| a car type is not in the picker | ✅ `EntityTypeCatalog.cs:81` (no master) · `NedTkbCatalog.cs:2753` | ⛔ none — §7.6a TR-1 says "a PLACED entity" and is silent on how |
| the Buildings group offers the cabins | ✅ measured: search *lift* lists **Lift cabin** (a static 2 × 2 m box) | TR-1: the cabin is the type's `DeckLayout`, not a placed building |
| a placed train car has no route ⇒ never moves | ✅ `TrackStops.Of`: `route == null` ⇒ no stops | TR-3: its route is its `EditablePolyline` |
| the route edits with Edit Shape as it is | ✅ `VertexEditGizmo.cs:118-134` (relative + origin) = `Tracks.cs:183` (origin + route[i]) | TR-3 |
| a car's Unit form shows soldier rows | ✅ measured: Aboard · Knows about · Commander · Carried by · Carries · Second man | CE-6592 ⑨: a non-actor shows no actor rows |

```mermaid
classDiagram
  class PlacementToolRegistry { <<existing, ui>> +Graphics : Ladder, ⭐ Lift car, ⭐ Train car }
  class EntityTypeCatalog { <<existing, ui>> +Build(tkb, …, terrain) ⭐ drops a pick a type wears as its DeckLayout }
  class TrackBirth { <<NEW, ui>> +BornWith(tkb, type, rotation, components)$ +DefaultRouteM = 40 }
  class ScenarioSpawnAdapter { <<existing, ui>> ArmPlacement : the point commit }
  class HrotForms { <<existing, ui>> ⭐ Track section · Coupled behind FormList · actor rows hidden for a car }
  class TrackCouplings { <<NEW, ui>> +CoupleBehind(w, car, front)$ refusal · +Uncouple(w, car)$ · +Describe(w, car)$ }
  class FormAttributes { <<existing, FDP>> ⭐ WriteTrackCouple(ctx, networkId) }
  class AttributeIds { <<existing, FDP>> ⭐ TrackCoupleTo }
  class TrackCoupling { <<existing, FDP>> Leader · Behind }
  class VertexEditGizmo { <<existing, ui>> Edit Shape }
  ScenarioSpawnAdapter --> TrackBirth : a path car gets an EditablePolyline
  VertexEditGizmo ..> TrackBirth : edits the route it gave
  HrotForms --> TrackCouplings
  TrackCouplings --> AttributeIds : Edits.Submit(Write)
  TrackCouplings ..> TrackCoupling : Uncouple = EditOp.RemoveComponent
  FormAttributes --> TrackCoupling : adds it on the owner, Behind measured there
```
*What the picture shows that prose hid: everything is an existing seam — the only new data path is ONE attribute, routed like `DeviceLink`; the
route needs no new tool at all.*

```mermaid
sequenceDiagram
  participant A as author
  participant P as Add Entity (Map Graphics)
  participant S as ScenarioSpawnAdapter
  participant F as Unit form (Track)
  participant O as owner node (FormAttributes)
  A->>P: Train car ▸ Place on map (drag = heading)
  P->>S: point commit
  S->>S: TrackBirth.BornWith — EditablePolyline [(0,0), 40 m ahead]
  A->>A: Edit Shape — drag station 2, add more
  A->>P: Train car again, placed behind the first
  A->>F: car 2 ▸ Couple behind… ▸ car 1
  F->>F: TrackCouplings.CoupleBehind — refuse self / not a path car / a loop
  F->>O: Edits.Submit(Write TrackCoupleTo = car 1's network id)
  O->>O: add TrackCoupling { Leader = car 1, Behind = their distance now }
```

```mermaid
graph TD
  REG[PlacementToolRegistry.Graphics] -->|listed by| CAT[EntityTypeCatalog.Build]
  CAT -->|Place on map| SPA[ScenarioSpawnAdapter.ArmPlacement — every host]
  SPA --> TB[TrackBirth.BornWith]
  FORM[HrotForms Unit form — drawn by the Details window each frame] --> TC[TrackCouplings]
  TC -->|Edits.Submit| ROUTER[the edit router — owner applies]
  ROUTER --> FA[FormAttributeInstaller → FormAttributes.WriteTrackCouple]
  FA --> MOVER[TrackMotionSystem — reads TrackCoupling at run time, unchanged]
```

| decision | why | rejected |
|---|---|---|
| **TE-1** the cars are Map Graphics (point tool, side-less) | the ladder's precedent: a side-less obstacle; one list, one tool | a `TkbMasterDto` on the template — lists it with a side (a car is nobody's) |
| **TE-2** a building template a TKB type wears as its `DeckLayout` is not offered in Buildings | one rule from the TKB; a cabin alone is never what an author means | a hand list of names (drifts) |
| **TE-3** a PATH car is born with two stations: its origin and `DefaultRouteM` (40 m) along its heading; a lift gets nothing | TR-3's route, editable at once with the existing Edit Shape; a lift's stops are FOUND (TR-2) | a new route tool (a second polyline editor) |
| **TE-4** *Couple behind…* on the TRAILING car names the car in front; `Behind` = their distance when coupled | WYSIWYG — the author places car 2 where it should ride; one attribute, the `DeviceLink` shape | typing the gap (a number nobody knows) |
| **TE-5** refusals: itself · not a path car · a loop (the chain from the car in front reaches this car) · already coupled (Uncouple first) | the mover follows a chain of at most 4 (`TrackMotionSystem.cs:118`) | — |
| **TE-6** a car (`Track`) shows the Track section and no actor rows | CE-6592 ⑨'s rule, one predicate | — |

**As built** (`2026-12-24`, ui): ⭐ the diagrams hold. TE-1 `PlacementToolRegistry.Graphics` rows *Lift car* / *Train car* · TE-2 the cabin filter in
`EntityTypeCatalog.Build` (the TKB's `DeckLayoutDto.Template` set) · TE-3 `TrackBirth` (`Hrot.Presentation/AddEntity`), called by `ArmPlacement`;
`TrackMotionSystem.YawOf` made public so the born route and the track share ONE heading rule · TE-4/5 `TrackCars` (`Hrot.Presentation/Forms`) +
`AttributeIds.TrackCoupleTo` (503) routed through the vocabulary (BrainLocal, the device-link shape), the JSON route (consumed, as `Weapon.AimTarget`),
`AttributeReaders` and `FormAttributes.WriteTrackCouple` (refusals said at once by the form, again on the owner) · TE-6 `IsActor` / `IsMan` exclude a car.
**Deviations:** the two cars land in the gallery's *Areas & routes* group (as the Ladder — the point-tool graphics' group), not a group named *Map Graphics*; the route row says *"N stations — Edit Shape on the toolbar drags them"* rather than offering its own button (the toolbar tool already
works on the selection). Rails: `EntityTypeCatalogTests.CE6621_*` / `CE6622_*`, `TrackBirthTests.CE6623_*`, `TheUnitFormDrawsTests.CE6624_*`,
`TheFourRoutingTablesAgreeTests.CE6624_*` (+ the attribute in all four tables' rails) — each red-proved.

⭐ **CE-6625 (found running the key):** `TrackCoupling.Leader` is now an `EntityLink` (R-184), read through `TrackCoupling.LeaderOf` — the plain `Entity` resolved in the cluster load's scratch world, so a reloaded train's trailing car stood still. File format unchanged (a GUID). Walked: [TUTORIAL_T17](../../presentation/tutorials/TUTORIAL_T17_Moving_Rooms.md), key `tut-17-moving-rooms` 12/12.

⏳ **Not here:** a lift car does not snap into a shaft (the template marks none — an author places it at the shaft's middle by eye, in 3-D); filed
with the walk's P3 items.

## 8. On the wire and in the IG

| what | how |
|---|---|
| buried building | its building parts as today + one `buried` part per volume (the IG cuts its landscape where the ground lies inside the volume and draws the interior) |
| tunnel | the generated corridor as building parts + its volumes |
| moving building | an entity with `FramedBuilding`: its template's parts are sent ONCE in the frame (the same building parts), attached to the entity; the IG draws them under the entity's actor. Riders are ordinary people whose `Aboard.Local` is replicated |

### 8.1 A scenario building's walls, openings, floors and stairs reach the client — `BuildingRecords` (backend `2026-12-20`, CE-3708) — BUILT

⛔ **SUPERSEDED in the table above:** *"its building parts as today"* / *"the generated corridor as building parts"*. 📐 Measured by unreal-ig
(CE-11130): a scenario building reached a client as ONE `Building` part — its footprint extruded from base to top — so the IG would fill every tunnel,
dugout and post with a solid block. Only a BASE terrain's walls reached the IG (`hrot-ig-export panels`, `BuildingPanelDump`).

```mermaid
classDiagram
    class BuildingRecords {
      <<new>>
      +Of(world, group) BuildingRecord
      +All(world) BuildingRecord[]
    }
    class BuildingRecord {
      <<new>>
      Key, Group, Kind, Template, BaseZ, Storeys
      Panels : PanelRecord[]
      Walkables : WalkableRecord[]
    }
    class PanelRecord { <<new>> Rank, A, B, Base, Top, Thickness, Storey, Material, Openings }
    class WalkableRecord { <<new>> Kind slab or ramp, Vertices, Triangles }
    class BuildingPanelDump { <<existing>> Write(world) — hrot-ig-export panels }
    class ScenarioTerrain { <<existing>> PartsOf(merged) · +BuildingsOf(merged) NEW }
    class BuildingPanelIndex { <<existing>> ToGlobal(world, group, rank) }
    class WallGroups { <<existing>> Count · IsBuilding }
    BuildingRecords ..> BuildingPanelIndex : the rank the wire's BuildingDamage.Panel uses
    BuildingRecords ..> WallGroups
    BuildingRecords --> BuildingRecord
    BuildingRecord --> PanelRecord
    BuildingRecord --> WalkableRecord
    BuildingPanelDump ..> BuildingRecords : serialises All(world)
    ScenarioTerrain ..> BuildingRecords : Of(merged, g) for the overlay's and the base features' buildings
```

*What the picture shows that prose hid: ONE walker over a world's wall groups; the export tool and the scenario's parts are two readers of it, so a
house gives the same walls whichever way it reaches a client.*

| rule | |
|---|---|
| one implementation | `BuildingPanelDump` writes `BuildingRecords.All(world)` — nothing else walks panels for a client. The dump of a terrain == the union of the records of its groups |
| what a record holds | the group key `BuildingDamages.KeyOf` (`<terrain>/<label>`), template (may be empty), base, storeys; every panel in `BuildingPanelIndex` rank with its **material** (new in the dump too) and its openings (kind, at, width, sill, head, glazed, door key/id); every walkable the building owns (`TerrainWalkable.Building`): each storey's floor slab, each stair/ramp, landings, a roof given as rings |
| `ScenarioTerrain.BuildingsOf(merged)` | the records of the buildings the scenario's overlay and the base terrain's own placed features (`FeatureWorld`, gateway R-175) add — in the MERGED world, so the ranks are the ones damage records use |
| cost | built once per world / live re-bake, ⛔ never per frame (R-2084) |
| ⛔ not here | how the gateway sends it on DPS (gateway DD-044, for the user) and how Unreal builds it |


## 9. Build order and proof

⭐ Moved to [PLAN_Buried_And_Moving_Buildings.md](PLAN_Buried_And_Moving_Buildings.md): five stages (A the ground rule · B tunnels and underground buildings · C moving buildings · D lifts and trains · E ships, aircraft, nesting), 34 tasks (CE-3593 … CE-3626) each with red-proved success conditions, and 14 feature scenarios with their expect rows.
