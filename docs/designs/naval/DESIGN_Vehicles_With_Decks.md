<!--STATUS
state: LIVE
updated: 2026-12-21
build-state: DESIGN — measured (§2); D-1…D-5 APPROVED (user 2026-12-21, §6); H-3 refined to the MERGED SHELL (§3a); nothing built
current-answer: §1 the concept · §2 the measured seams (every row file:line) · §3 the rules that make the hybrid work · §5 the slices · §6 the decisions with leans
stale-below: nothing
known-rot: none
known-conflict: ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.5 makes a frame's ramp a DOOR (C5) and DESIGN_Water_And_Boats.md NV-11 / R-4426 a "door + a ramp link"; this design makes the ramp a piece driven by the vehicle's OPENING (§3 H-7) — resolved here once the user approves, then both are marked
related-designs:
  - DESIGN_Water_And_Boats.md — OWNS the boats (motion, floating, swimming, the landing craft's role NV-11, CE-13097 W5); this design is HOW its landing craft carries men and a jeep on a deck
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS the frame machinery this reuses (FramedBuilding, FramePieces, FramePoses, Aboard, CarrySystem; C1–C4 built); this design adds what a frame needs when its carrier is a VEHICLE
  - ../../DESIGN_Entity_Interactions.md — §7 OWNS seats (IsEmbarkedTag, PassengerExposure); "rides with" is widened here to men standing aboard (§3 H-2)
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — VA-4 / §6a OWNS VehicleOpenings (the ramp's state); §3 H-7 gives a Ramp opening geometry
  - ../engineering/DESIGN_Bridge_Laying.md — the laid bridge deck: the nearest precedent of a structure an entity owns (static, rebaked — not a moving one)
  - ../../DESIGN_Map_3D_Mode.md — CE-4656 / CE-8309: the parked car, the only true DrawnByEntity precedent ("the self-drawn car stays SOLID; only the DRAWN soup skips it")
-->
# Vehicles with decks — a ship is still a ship

🔒 **User, `2026-12-21`:** *"in slice B (moving building), how will we allow unreal to still render it like a ship 3d model with a tiltable ramp? btw how
such a 'moving building' would respond to ammunition hits? ship with a building inside with the roof as the topmost ship board not really a moving
building, it is still a ship. How to approach it?"* · *"i feel it might need quite a few measurements before we get to some level of certainty about how
to implement that; all code we have now is either vehicle or a building, no hybrid, so i expect a lot of edge cases"*

## 1. The concept

⭐ **The vehicle is the one thing.** Its TKB type, hull, armour, health, motion, openings and its 3-D model stay exactly what a vehicle is. A type MAY name a
**deck layout** — a building template (the frame machinery, underground §7) that gives the simulation the surfaces men and vehicles stand on and the walls
that hold them, inside the vehicle. The layout has **no health of its own, draws nothing, and is never sent as a building.**

```mermaid
classDiagram
  class VehicleType { <<existing TKB>> hull, armour, health, motion, openings, model }
  class DeckLayoutDto { <<NEW TKB descriptor>> Template : string }
  class DeckLayoutTkbTranslator { <<NEW, every node - ObstacleTkbTranslator precedent>> }
  class FramedBuilding { <<existing C1, id 244>> Template }
  class FramePieces { <<existing C1>> the template expanded once, in the vehicle's frame }
  class FramePoses { <<existing C1>> per view: the vehicle's pose each tick }
  class Aboard { <<existing C3, id 196>> Frame, Local, LocalYaw }
  class CarrySystem { <<existing C4>> seats + Aboard, by depth }
  class OpeningDto { <<existing, CE-4670>> +Hinge +Length +Width +DownDeg - NEW (H-7) }
  class RampPiece { <<NEW, derived each query>> a slope from the hinge at the opening's progress }
  class RidesWith { <<existing LineOfFire / LosStrategies>> +Aboard - widened (H-2) }
  VehicleType --> DeckLayoutDto : may name
  DeckLayoutTkbTranslator ..> FramedBuilding : adds on spawn, every node
  FramedBuilding --> FramePieces
  FramePoses ..> FramedBuilding
  OpeningDto ..> RampPiece : geometry
  RampPiece ..> FramePoses : read with the frame's pieces
  Aboard --> FramedBuilding : the vehicle he stands in
  CarrySystem ..> Aboard
  RidesWith ..> Aboard
```

*What the picture shows: nothing new is a "ship class" — the vehicle keeps everything; the deck is the existing frame machinery attached BY THE TYPE, and
the ramp is the existing opening given a shape. Two new things only: the TKB descriptor (+ its translator) and the ramp's geometry.*

## 2. The seams — measured *(`2026-12-21`; four read-only sweeps + spot-checks; every row file:line)*

**INVENTORY** — queries run: `search_graph` `.*(Frame|Aboard|Deck).*` Class (80 rows, none hybrid); grep `FramedBuilding` (no production writer —
only `FramedBuildingTests`, `FrameReaderTests`, `CarrySystemTests`, `FrameRiderTests`); grep `Frames` over `Combat/` (empty); the four sweeps' reads
listed per row. ⚠ `check_index_coverage` is not available through the CLI — the "nothing else" rows rest on grep + the graph, not on a coverage check.

| # | seam | today (code) | what breaks for a vehicle with a deck |
|---|---|---|---|
| S1 | **who adds the layout** | ⛔ nothing in production (spot-checked: no `new FramedBuilding` outside tests); no wire descriptor (`AllDescriptors.cs`, `NedOwnershipGroupBinding.cs`) | ⭐ a TKB translator on every node (the `ObstacleTkbTranslator` path, `TkbTranslatorSet.cs:118`, also handed to spawning / lifecycle / ghost promotion `:84-88`) needs no wire |
| S2 | **the deck's height** | the lowest floor is at the frame origin z 0 (`FramedBuildings.cs:112` `baseZ:0`); a boat's origin is its WATER LINE | the LCM's well is 0.27 m up (unreal-ig's hinge) — men would stand 27 cm low |
| S3 | **a man on a deck over deep water** | 🔴 `FinishMove` puts a person in the water when `Swim.Deep(pos2D)` — DEPTH under his x, y only (`CarKinematicsSystem.cs:1232`, `Swim.cs:37`); then `MarkAboard` finds no deck and drops `Aboard` | he falls through the boat into the sea the first tick he stands aboard |
| S4 | **the carrier's own deck** | every frame reader loops over EVERY frame, its carrier's own included (`ConsiderFrames`, `FloorFrameAt` `TerrainWorld.cs:746`, `FramesBlock`, `AddFrameCrossings :1624`) | boat: harmless (the naval mover reads water only, `NavalMotion.cs:22-44`). ⚠ a GROUND vehicle with a deck (truck, APC): its own clamp finds its own slab (inference), and `MarkAboard` runs for non-persons (`:1454`) ⇒ it can be marked `Aboard` ITSELF — ⛔ unmeasured, a rail first |
| S5 | **the boat's collider** | the LCM has no physics / body kit ⇒ `CombatTkbTranslator.cs:76-81`: a 2.5 m CIRCLE, height 0 = "blocks at every height" (spot-checked) | a wrong shape for a 16 × 5 m hull; and every rule below that meets it |
| S6 | **"rides with"** — who ignores whom | built ONLY from `IsEmbarkedTag` (seats): fire `LineOfFire.cs:388-397` (spot-checked), sight `LosStrategies.cs:374-386`, avoidance `CarKinematicsSystem.cs:1801`, crush `VehicleImpactSystem.cs:104` | a man STANDING aboard is not a rider: his own boat's circle blinds him (`SegmentCircle` from inside, `LosStrategies.cs:559`), holds his fire as "a friendly on the line", shields him from fragments, RVO pushes him off its centre point; a heavy deck vehicle would CRUSH its own riders (`VehicleImpactSystem.cs:139-157`) |
| S7 | **hits on the hull** | bullets: terrain + frames first, a stop truncates the entity raycast (`BallisticsSystem.cs:286-295, 389-395`); a pass hits the entity and the walls in front only lower the damage (`HitResolutionSystem.cs:143-148`) then the vehicle's armour applies AGAIN (`DamageCalculationSystem.cs:75-109`); a frame crossing loses its entity (`Piece = -1`, spot-checked `TerrainWorld.cs:1638`) | a round that STOPS in the side wall never damages the boat; one that passes is armoured twice. ⚠ a wall face exactly on the collider face: a float tie, unmeasured |
| S8 | **damage to the layout's walls** | bullets never damage building pieces; blasts breach / collapse only the WORLD's tables (`AreaEffectSystem.cs:576-701`); the frame's query runs with `doors = null` (`TerrainWorld.cs:1633`) | the deck's walls are indestructible — ✅ right for a steel hull (the vehicle owns the damage), ⚠ wrong for a ship's inner walls (C5) |
| S9 | **sight with smoke** | `SightBlocked` → `SegmentBlocked` (frames ✅) but with a cloud on the line → `QuerySight`, which has NO frames (`TerrainWorldQuery.cs:126-133`, spot-checked) | in smoke the hull walls stop blocking sight — an existing defect of every frame |
| S10 | **the ramp** | `VehicleOpenings` state only (`VehicleOpeningsSystem.cs`); opened AFTER a seat changes hands (`:84-113`); an `OpeningRequestEvent` masks out everything but hatches (`:138`, spot-checked — the TKB comment says otherwise); the hinge (7.54, 0, 0.27) and the 95° exist ONLY in a comment and the IG's note; nothing waits for it before a man leaves | a man is out before the ramp is down; the crew cannot lower it; the simulation has no ramp shape to walk on |
| S11 | **drawing** | frame pieces are drawn nowhere (editor) and never sent (`ScenarioTerrain.BuildingsOf` takes the merged world only); `DrawnByEntity` is set only by the obstacle bake; the template expander drops it (`TerrainBuildingExpander.cs:362-366`, spot-checked) | ✅ by luck the IG and the editor already draw only the vehicle; ⚠ a template cannot SAY so (the flag is lost) — needed only once a layout is ever drawn (a ship's cabins) |
| S12 | **carry order** | `CarrySystem` is after Car / Linear / Air / Descent (`CarrySystem.cs:30-33`, spot-checked) — ⛔ NOT after `NavalMotionSystem` | a rider on a boat may be placed from the boat's LAST pose — a one-tick lag (5 m/s ⇒ 8 cm) |
| S13 | **paths from a deck** | the world navmesh knows no frame (`TerrainWorld.cs:760`); a person's path from a deck point over water splices "start in the water → nearest bank" (`PathfindingSolverSystem.cs:249-293`) — a straight leg through the hull walls, held only by the near-frame step trace | walking off over the bow needs the ramp's foot as his first point (a behaviour step, underground §7.4); a jeep gets no splice at all |
| S14 | **save / replication of riders** | `FramedBuilding`, `Aboard` recorded, not replicated (C7 CE-3611 unbuilt); `Aboard.Frame` is an `EntityRef` the auto-serializer does not patch | split clusters and saves of men standing aboard — C7's |

## 3. The rules *(each answers rows of §2)*

| id | rule | answers |
|---|---|---|
| **H-1** | ⭐ **the type names the layout**: `DeckLayoutDto { Template }` in the TKB; a translator in `TkbTranslatorSet.Base()` adds `FramedBuilding` at spawn on EVERY node (no wire, a ghost too); ⛔ never authored per scenario | S1 |
| **H-2** | ⭐ **"rides with" = seated OR standing aboard**: one helper — *e rides with x* when they share a carrier by seat (today) OR one stands `Aboard` the other OR both stand aboard the same frame — used by fire (`RidesWith`), sight (`RideGroups`), avoidance (skip the frame you stand in, keep the other riders), the crush rule (a striker never strikes what stands on it), the fragment collider shield. ⭐ The layout's PIECES stay real for everyone: a man crouched behind the gunwale is hidden by it and shot over it | S6 |
| **H-3** | ⭐ **one damage owner — the vehicle**: a frame crossing keeps its frame's ENTITY (`FireCrossing.Frame`); a crossing on a SHELL piece (a template piece marked `shell`) is a hit on that entity (its armour by the side the normal faces), and the entity's own collider is skipped for that round (the parked-car skip, `RaycastSolverSystem.cs:242`) ⇒ no double armour, no "stopped in a wall that is not the boat". Inner pieces stop / pass rounds as walls (no damage until C5). Blast: the vehicle by its points, as today; the walls shield what is behind them (as today) | S7, S8 |
| **H-4** | ⭐ **depth is measured from what he stands on**: swim / wade only when no floor (a frame's deck, a static deck) holds him above the water; a man aboard a boat over the sea is DRY | S3 |
| **H-5** | ⭐ **a carrier never stands on, rides or is traced by its own layout**: the frame readers take the asking entity and skip the frame it carries (floors, `FloorFrameAt`, hull traces) | S4 |
| **H-6** | **the template states its deck height**: a top-level `frameZ` (m, default 0) — the frame's lowest floor above the vehicle's origin | S2 |
| **H-7** | ⭐ **the ramp is the OPENING, given a shape**: `OpeningDto` gains `Hinge (x, y, z)`, `Length`, `Width`, `DownDeg` (the IG's 95° turn, the same numbers it uses); each frame query adds ONE derived piece — closed: a wall across the bow gap; at progress p: a slab turned `p × DownDeg` about the hinge — walkable when down. ⛔ No door entity (underground §7.5 is for INNER doors), no baked link (§7.4 R11 — impossible on a moving frame), no template swap. ⭐ The same rule gives an APC's rear ramp and a transport aircraft's | S10, the three-answers conflict |
| **H-8** | **the ramp before the man**: a Disembark through a Ramp opening OPENS it first and the man leaves when it is down (progress 1); an `OpeningRequestEvent` may lower a ramp (the crew's / a behaviour's order) | S10 |
| **H-9** | `CarrySystem` `[UpdateAfter(NavalMotionSystem)]` | S12 |
| **H-10** | the frame readers include frames in `QuerySight` too (smoke) | S9 |
| **H-11** | **a vehicle's collider is its hull**: a boat type gets its box (`CollisionShapeDto` from its geometry), not the 2.5 m fallback | S5 |
| **H-12** | **off the deck = a behaviour step** (underground §7.4): walk to the ramp's FOOT in world space, then the ordinary path; a jeep drives the same two legs | S13 |
| **H-13** | **drawing stays the vehicle's**: the layout is never sent as a building; the expander KEEPS `drawnByEntity` (a template key) for the day a layout is drawn (a ship's cabins — unreal-ig's call, §7.8) | S11 |

```mermaid
sequenceDiagram
  participant B as Brain - squad order
  participant E as Embarkation - Disembark
  participant O as VehicleOpenings - the ramp
  participant W as CarKinematicsSystem - the man's step
  participant F as Frame readers - deck, walls, ramp piece
  participant C as CarrySystem - after NavalMotion
  B->>E: Disembark (landing craft, ramp exit)
  E->>O: open the ramp (H-8)
  O-->>E: down (progress 1, ~8 s)
  E->>W: he stands Aboard at his place (no seat), first point = the ramp's foot (H-12)
  loop each tick
    W->>F: floor under him: deck, then the ramp slab (H-7), never the sea while on it (H-4)
    W->>W: step, traced against the hull walls
    C->>C: place riders from the boat's pose THIS tick (H-9)
  end
  W->>F: past the foot: the world's floor - Aboard removed
  W->>W: the ordinary path to the order's point (wade if the bed is wet)
```

*What the picture shows: the man is never "teleported to the beach" — he walks the deck and the ramp because the readers he already uses now see the
ramp; the only new call is the ramp wait.*

```mermaid
graph TD
  TKB[TKB type - DeckLayoutDto + OpeningDto geometry] -->|TkbTranslatorSet.Base - every node| FB[FramedBuilding on the vehicle]
  FB --> FP[FramePoses - per view]
  VO[VehicleOpenings - Brain group, replicated 243] --> RP[ramp piece - derived per query]
  FP --> RD[frame readers: floors, walls, fire, sight]
  RP --> RD
  RD --> CK[CarKinematicsSystem - Muscle, each tick]
  RD --> BS[BallisticsSystem / AreaEffect - each tick]
  RD --> LOS[perception LOS - Brain and Muscle]
  NM[NavalMotionSystem - SimHost PostSimulation] --> CS[CarrySystem - every host, after NM]
  CK --> CS
```

*What the picture shows: every node derives the layout from the TKB and the ramp from the replicated opening, so the frame readers agree on every node
with no new wire; the carry must sort after the naval mover (H-9).*

## 3a. The merged shell — the hull IS the layout's outer walls *(user, `2026-12-21`)*

🔒 **User:** *"Note the 'vehicle with a moving building inside' is not just a ship, it could be a truck or even a bus where the soldiers can stand and move
'inside' or even on the top — roof of the 'inner building' = top level board or the roof of a vehicle … what if soldier will shoot from inside the bus through
bus windows? Or in opposite direction? the walls of a bus are for sure penetrable, same as ship's hull, depend on the ammo strength only. we might need to
somehow 'merge' the hull/top board with the outside walls/roof of the 'inner building'."* · *"there is already a system moving them with the 'carrier'
building"* (`CarrySystem` — H-2 only USES `Aboard`, it adds no carry)

| | rule (refines H-3) | measured basis |
|---|---|---|
| ⭐ **one geometry** | for a vehicle with a layout, its outer walls, floor and roof ARE its hull for direct fire: the round meets THEM (their shape, their windows) and the vehicle's own collider is skipped for that round (the parked-car skip, `RaycastSolverSystem.cs:242`) | today both exist and stack (§2 S7) |
| ⭐ **penetration is already generic** | a wall resists by its material × the round's path through it (`TerrainWorld.cs:1580`, `materials.json` `steel-plate` 1000 mm RHA / m); a pass carries on with less (`TerrainPenetration.Carry`) ⇒ a rifle round through a bus's 2 mm side, a heavy MG through a boat's 8 mm, nothing through a 20 mm deck — ✅ in, out, and from inside out, with NO new code; windows / gaps / doors are openings ⇒ open lines | `TerrainPenetration.cs:50-91` |
| ⭐ **one strength — the TKB's** | a shell piece is marked in the template by its FACE (`"shell": "front" \| "side" \| "rear" \| "top" \| "bottom"`); its resistance is the TYPE's armour for that face (`ArmorFront/Side/Rear/Top`), so the walls and the vehicle can never disagree — pieces cached per (template, type) | ⛔ else two numbers for one plate drift |
| ⭐ **damage goes to the vehicle** | a crossing on a shell piece is a hit on the vehicle at that point (its `FireCrossing.Frame`): the existing `ArmorModel.HitDamage` with the round's penetration against that face, and — for a type with a body kit — the part at that point (engine, wheel); the round goes on into the cabin with what is left (men inside hit as today) | `DamageCalculationSystem.cs:75-109`; the body-part lookup by point ⏳ measure at B4 |
| **inner walls** | stop / pass rounds by material; take no damage (C5) | §2 S8 |
| **the roof / top deck** | a storey's roof is a floor men can stand on (as on a house roof — ladders reach it, `TerrainBuildingExpander.cs:208-226`): men on a bus roof or a ship's top deck are `Aboard`, carried, and shot like any man in the open | ⏳ measure at B1 that a frame's roof is a walkable floor |
| **firing from inside** | the shooter's own walls stay REAL: through a window or a gap he fires out; at his own wall within 2 m the existing masking holds his fire (`LineOfFire.cs:148-168`) — a man does not shoot his own bus's side; from farther he would, and the round pays the wall's resistance (and the bus takes the hit) | `LineOfFire.MuzzleMasked` |
| ⚠ **glass** | a frame's window panes never crack (`Piece = -1` is skipped, `BallisticsSystem.cs:471`) — a bus window is then an open hole or a glazed one that never breaks; panes need the frame-keyed pane table (C5's family) | ⏳ C5 / B4 |
| **seated passengers in such a vehicle** | ⭐ lean: once a type has a layout, its seated men are placed IN it and the walls decide who is seen and hit (the cabin's exposure flag stops applying) — one rule for a man in a seat and a man standing next to him | ⏳ decide at B2 |

## 3b. Windows, doors, seats — what a vehicle with a layout reuses *(user, `2026-12-21`)*

🔒 **User:** *"the windows of a building can break today, cant they be 'merged' with the bus windows? For usual personal cars no change is necessary … trucks
with closed cargo space or train cars (both closed or open) or cargo planes could reuse the building inside including the door concept. Maybe just the ramp
door is something new? Do we have a fixed in-vehicle location of a seated passenger? … can seated passenger fire from the vehicle using his own weapon? Can we
turn seated passenger into freely-moving one and back and is it worth the effort?"*

| question | measured | ⭐ lean |
|---|---|---|
| **windows** | a building's panes crack and shatter by their index in the WORLD's pane table (`TerrainWorld.cs:365` `PaneLeaves`, `AreaEffectSystem.cs:576-604`); a frame's pane crossing has no index (`Piece = -1`) and is skipped (`BallisticsSystem.cs:471`) | ✅ the SAME pane state, keyed (frame entity, pane index) — the C5 keying (CE-3609) applied to panes; no second glass mechanism |
| **cars** | a car has a body kit, seats, openings — no room to stand | ✅ unchanged; a layout is only for types with space (trucks with a cargo box, buses, train cars, cargo aircraft, boats) |
| **doors** | the vehicle's doors / ramps are `VehicleOpenings` (state, replicated 243, drawn by the IG); a building's doors are `DoorState` entities (C5 plans them for frames) | ⭐ **ONE state per door**: a template door that IS a vehicle opening names its opening id, and its open state is READ from `VehicleOpenings` (no second door entity); doors the vehicle does not declare (a ship's cabin doors) are C5's `DoorState`. ⭐ The RAMP is then only a door whose leaf swings DOWN to become a floor — the one new thing (H-7's piece) |
| **seat place** | ⚠ an ordinary passenger is placed at the vehicle's REFERENCE POINT (`EmbarkedStateSystem.cs:184`); only a weapon STATION or a FIRING seat stands at its declared place (`:176-181, :251`). The TKB declares every seat's place (`CarrierDefDto.Seats` x, y, z, pose — `NedTkbCatalog.cs:2316`); the IG draws by those | ✅ for a type with a layout, EVERY seat stands at its declared place (the station formula) — the walls then decide who is seen and hit (§3a last row) |
| **firing from a seat** | only a FIRING seat (CE-4621: a pillion, a pickup bed — with an arc) or a station keeps `CanShoot`; an ordinary passenger loses it (`Embarkation.StrippedOn`); an enclosed passenger is hidden, and a penetrating hit on a soft skin hits ONE occupant by a 30 % roll (`EmbarkedStateSystem.cs:189-198`, CE-4622) | ⭐ with a layout the roll retires: the round meets the man where he sits; a seat by a window can be a firing seat (an arc through the window) — data, per type |
| **seated ⇄ standing** | both exist: a seat (`IsEmbarkedTag`) and standing aboard (`Aboard`), carried by the ONE `CarrySystem` | ⭐ worth it ONLY for layout vehicles, after B1–B2: **stand up** = leave the seat, `Aboard` at the seat's place; **sit** = take a free seat. Gains: passengers drop to the floor / break for the door under fire, board through the door and walk to a seat, a bus that empties through its doors; ⛔ the reactions themselves are behaviours (behaviors lane) |

## 3c. Holes — a shell into the hull, a shell bursting inside *(user, `2026-12-21`)*

🔒 **User:** *"What will we do if a tank shell hits the vehicle with inner building? not a brick wall hole anymore (but it still may be a hole, just different
shape and size). what if the shell goes inside through a window and explodes inside? inner walls in vehicle are also not brick-ones, but maybe we can reuse
same mechanism for holes?"*

**Measured — the building's hole is already material-neutral:** a breach is a RECTANGLE on one wall panel — along the wall `From…To`, up it `Bottom…Top`,
kind `Hole` (sight and fire pass, a man does not) or `Passage` (≥ 0.8 × 1.8 m on the floor: walkable) (`BuildingDamage.cs:8-17, :44`). Its size comes from ONE
rule: the burst's scaled distance d / ∛kg against a table, × the wall material's factor √(reference ÷ its resistance) — *"a wood wall breaks wider, a steel one
narrower"* (`BreachRule.cs:31-60`). Only a DETONATION breaches (*"false … a kinetic round"*); an impact-fuzed round bursts 0.1 m back along its flight, so the
wall it struck stands between the burst and what is behind it (`BallisticsSystem.cs:338-345`). The breaches of one building live on a `BuildingDamage` entity
(keyed by terrain + building label, replicated `dtBuildingDamage`), read by sight, fire, sound and paths through `DoorStates.Damage`. Steel exists in three
strengths: `car-body` 120, `fence-metal-sheet` 200, `steel-plate` 1000 mm RHA / m (`materials.json`).

| case | what happens — ⭐ the SAME mechanism | new for a vehicle |
|---|---|---|
| **AP / APFSDS (kinetic) into the hull** | no hole (as a kinetic round in a house); it pays each wall's resistance on its path (§3a) — through a bus's both sides, stopped by a boat's deck; the VEHICLE takes the hit where it struck (armour by face), men on its line are hit | — (§3a) |
| **HE / HEAT on the hull** | it bursts 0.1 m outside the wall it struck; the wall panel is breached by the rule — with `car-body` steel a narrower hole than in brick; men inside are reached through the new hole and by what the wall lets through; the vehicle takes the blast (its points, × susceptibility) and the hit | the breach is keyed by the VEHICLE, its panel is the template's (below) |
| **HE through a window, bursting inside** | the burst point is in the cabin; everyone is assessed by distance with the line traced through the walls — men inside are hit, men outside are shielded by the hull (fragments, the blast's closed-barrier rule); inner walls in reach are breached by the same rule; the vehicle's own points are next to the burst ⇒ heavy damage | ⚠ **no confinement** (a burst in a closed room is not amplified) — the same gap as a house today, ⛔ not vehicle-specific |
| **inner walls** | breached by the same rule, by their material (a partition of `car-body` / `fence-metal-sheet` breaks wide, a bulkhead of `steel-plate` narrow) | materials per template wall (data) |

| ⭐ what reuse needs — three seams | |
|---|---|
| **the key** | a vehicle's breaches on a `BuildingDamage` entity keyed by the VEHICLE (`"frame:<network id>"`) with the template's panel indices — the breach is in the vehicle's frame, so it moves with it |
| **the frame's query reads it** | today a frame's pieces are asked with NO door / damage state (`TerrainWorld.cs:1633` `doors = null`) ⇒ pass the vehicle's own damage there (the same per-frame keying as its doors and panes, §3b) |
| **the burst finds frame panels** | `BreachWalls` loops the WORLD's panels only (`AreaEffectSystem.cs:645-660`) ⇒ also the panels of each frame whose box the burst reaches, in the frame's coordinates |
| ⚠ **the IG** | a building's holes reach the IG by `dtBuildingDamage`; a vehicle's would need the same record in the vehicle's frame — whether and how the IG cuts its boat / bus model is unreal-ig's call (a decal is enough) |
| **a destroyed vehicle** | a hull past its health is destroyed as a vehicle (catastrophic kill: riders, the layout, sinking NV-10) — C6's rules; holes never "collapse" a vehicle (the collapse rule is for solid buildings) |

## 3d. Damage inside — the layout's rooms map to the vehicle's PARTS *(user, `2026-12-21`)*

🔒 **User:** *"if the shell goes inside and hits inner wall/floor/roof there (like to the armory ammo storage on a ship), we need to map this damage to the vehicle
total damage somehow (via zones maybe)"*

**Measured — the vehicle zone model exists (hit location S2 / S2b / S2c / S3, CE-3211…3215):** a vehicle's body PROFILE (`bodies.json`, by DIS class; a type
overrides it sparsely, `Combat.BodyZones`) names a KIT of part BOXES in the body frame and ZONES over them — each zone: its parts, armour per face, a damage
multiplier, an EFFECT at a threshold (`Mobility` ⇒ `CanMove` off · `Firepower` ⇒ `CanShoot` off · `Catastrophic` ⇒ `Health` 0) (`BodyZonesDto.cs:10-61`); 📌
the Tank: Hull, Turret (Firepower at 160), Gun, RunningGear (Mobility at 32), Engine (Mobility at 96), `ammoStowage: [1]`, `fuelStowage: [5]`. Damage is kept
PER PART (`PartDamage`, replicated). A KILLING hit on an ammo-stowage part ⇒ `Catastrophic` (the cook-off), on fuel ⇒ `BurntOut` (`DestructionKinds.cs:18-28`).
A burst's fragments land on the parts that FACE it, by projected area (S3, `FragmentSplit`). ⚠ Boats and buses have NO profile yet (no `1.3.*`, no bus kit) ⇒
they are hit as one plain cylinder (§2 S5).

⭐ **So the rooms do not get health — the PARTS do, and they already drive the vehicle's total.** The layout and the kit share ONE frame (the body frame),
so a point inside the vehicle IS inside some part box:

| | rule | new / reused |
|---|---|---|
| **one coordinate system** | a type with a layout also has a kit; its part boxes are authored in the same body frame as the template (the magazine box fills the magazine room); a rail asserts every part box lies inside the shell | reused: the kit, `VehicleBody` |
| **a round past the shell** | it does not stop at "the vehicle was hit": it carries on through the layout (§3a); EVERY part box its path crosses is struck with what is left (penetration and damage after each wall it passed — the walls in between subtract, `TerrainPenetration`), each a `DamageAssessedEvent` with that part — like the men on its line | ⭐ NEW: today a vehicle hit is ONE point → one part (the raycast's closest box); inside a layout the path continues |
| **a burst inside** | S3 as is: fragments land on the parts facing the burst by area — ⭐ but each part's line is TRACED through the inner walls (a bulkhead shields the magazine behind it; an open hatch does not) | reused S3; the trace through frame walls already exists (`QueryFire` + frames) |
| **the total** | every part's damage × its zone multiplier feeds `Health` as today; the zone effects follow (engine room ⇒ Mobility, the gun deck ⇒ Firepower, the bridge ⇒ a Catastrophic or a control kill); the magazine is `ammoStowage` ⇒ a killing hit there is the cook-off; fuel tanks `fuelStowage` ⇒ burnt out | reused: zones, `PartDamage`, `DestructionKinds` |
| **inner walls themselves** | take holes (§3c), never health | — |
| ⚠ **a ship's magazine should detonate on enough damage, not only on the KILLING hit** | today ammo stowage matters only when the killing blow lands there | ⏳ decide with the ship (a zone `Catastrophic` effect at a threshold already expresses "a magazine hit past N kills the ship" — data, no new rule) |
| **authoring** | the template MAY name a room's part (`"part": 7` on a room) so an author sees which box it is; a rail checks the room and the box agree | ⛔ never a second source: the kit's boxes decide |

## 4. Claim table *(the leans rest on these)*

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| a frame on a vehicle is the designed way | ✅ the frame machinery takes any entity with `SimTransform` (`FramedBuildings.cs:206`) | ✅ underground §7.0 table: "a ship — a Naval body"; NV-11 |
| the IG already draws only the boat + its ramp | ✅ frame pieces sent nowhere (S11); `dtVehicleOpenings` 243 replicated | ✅ §7.8 "the entity's own model"; ⚠ the IG's use of `OpenSeconds` not measured |
| bullets would bypass the boat today | ✅ S7 (`BallisticsSystem.cs:286-395`) | ⛔ searched `docs/`, `.dev/`: no design of hull-vs-wall damage (the sweep's finding) |
| a man aboard over the sea swims | ✅ S3 `Swim.Deep` reads depth only | ⛔ none — NV-1 assumed a man IN the water |
| the ramp has no shape anywhere in the sim | ✅ S10 | ⚠ three conflicting designs (NV-11, §7.5, §9a) — H-7 picks one |
| a ground vehicle with a deck rides itself | ⛔ **inference** (S4) — a rail decides it | ⛔ not designed |
| the proven solution for this class | ⭐ engines attach a "movement base" / platform to an actor (Unreal's based movement, Unity's moving platforms): the actor owns the mesh, physics and damage; standing characters are based on it and move with it; collision with your own base is ignored | we ADOPT it: H-1 (the actor owns it), H-2 (ignore your base), H-3 (the actor takes damage) — because S6/S7 measured exactly the failures it prevents |

## 5. Slices *(each ends green on its rails + a scenario)*

| slice | what | proves | needs |
|---|---|---|---|
| **A** | ⭐ the troops SEATED (as today) leave over the ramp: H-7's geometry in the TKB (no piece yet), H-8 the wait, the leave point at the ramp's FOOT; H-9 | `nv-landing-craft-beach` men rows (beached, ramp down, all ashore, none swims) | — |
| **B1** | H-1 + H-6 + H-4 + H-9: the LCM carries its well as a deck layout; a man stands aboard, dry, carried | `nv-board-and-stand` (CE-3738) | A |
| **B2** | H-2 + H-11: riders ignore their boat (sight, fire, avoidance, crush, fragments) | rails per rule (red-proved) + a man in the well fires over the gunwale | B1 |
| **B3** | H-7's piece + H-12: men walk off down the ramp; the ramp closed is a wall | `nv-landing-craft-beach` with standing men | B1 |
| **B4** | H-3 (+ H-10): hits on the hull are the boat's | rails: a round into the side wall damages the boat once; a man behind it is shielded | B1 |
| **B5** | H-5 + a jeep aboard driving off (underground E5) | the jeep row of `nv-landing-craft-beach` | B3, measured S4 first |
| **B4′** | §3d: a profile + kit for the landing craft / a bus; a round's path through the parts inside; S3 bursts traced through inner walls | rails: a round through the side reaches the engine-room box behind a bulkhead weakened; a burst inside reaches the magazine part only through an open door | B4 |
| **B6** | §3b + §3c: windows, doors and HOLES keyed by the vehicle (one pane / door / breach state per frame) | rails: a bus window shatters; an HE round on a bus side leaves a hole men are then hit through; a burst inside breaches a partition | B4, C5 (CE-3609) |

## 6. Decisions — ✅ APPROVED as leaned (user `2026-12-21`: *"ok … the decisions are settled"*)

| # | question | ⭐ lean | why / blast radius |
|---|---|---|---|
| D-1 | the ramp: an OPENING with a shape (H-7) — retiring "a door + a ramp link" (NV-11, R-4426) and §7.5's ramp-as-door | ✅ yes | a baked link cannot reach a moving frame (§7.4 measured); a door entity duplicates the opening that is already replicated and drawn — two states for one ramp |
| D-2 | one damage owner (H-3): the shell is the vehicle's armour; the layout's walls take no damage | ✅ yes | otherwise a round is armoured twice or lost in a wall; inner walls of a big ship wait for C5 |
| D-3 | "rides with" widened to standing aboard (H-2) | ✅ yes | touches four shared rules (fire, sight, avoidance, crush) — each gets a rail; behaviour lane informed (squads in vehicles) |
| D-4 | the layout comes from the TYPE only (H-1), never per scenario | ✅ yes | no wire, every node identical by construction; a scenario cannot give a jeep a deck |
| D-5 | slice order A → B1 → B2 → B3 → B4 → B5 | ✅ | A is small and useful alone; B2/B4 are the edge cases the user expected, each proven by rails before a scenario |
