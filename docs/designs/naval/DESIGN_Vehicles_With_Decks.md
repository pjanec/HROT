<!--STATUS
state: LIVE
updated: 2026-12-31
build-state: BUILT slice by slice — the AS BUILT sections §5a…§5n (§5n: a vehicle drives onto a deck, CE-5123); D-1…D-5 APPROVED (user 2026-12-21, §6); ⭐ two independent reviews folded in (§7 — they CORRECT H-2, H-3, H-7, H-11 and add items CE-3762…CE-3768)
current-answer: ⭐ §5a…§5q for what is built · §7 FIRST (the review's corrections override §3 where they differ) · §1 the concept · §2 the measured seams · §3 the rules · §5 the items
stale-below: the HISTORY at the end of the file (CE-13394's search) — its causes are all refuted, §5q has the measured one
known-rot: none
known-conflict: ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.5 makes a frame's ramp a DOOR (C5) and DESIGN_Water_And_Boats.md NV-11 / R-4426 a "door + a ramp link"; this design makes the ramp a piece driven by the vehicle's OPENING (§3 H-7) — resolved here once the user approves, then both are marked
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — §17: a STATIC station building whose garage bay vehicles drive out of, through a garage door bound to an opening
  - DESIGN_Gangway.md — OWNS the narrow ramp at a ship's side: men from a quay onto a deck, to a place, a seat or a gun aboard (DESIGN, 2026-12-25)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS a watertight layout (a submarine), hatches that open only above the water, flooding by room (DESIGN, 2026-12-24)
  - DESIGN_Shipboard_Aviation.md — OWNS the AIR half of a deck: how an aircraft lands on a moving deck, rides it (CE-3819) and takes off again, and the framed runway a carrier is
  - DESIGN_Open_Sea_Navigation.md — brings an open-sea ship to a berth and holds it MOORED (a standing frame) so its ramp meets the quay
  - DESIGN_Swimmers_On_The_Navmesh.md — OWNS a swimmer's way round a hull to a ramp (CE-3800): slow hulls carved into the infantry mesh, a hull-box detour at sea
  - DESIGN_Fighting_Aboard.md — the SCENARIOS of fighting aboard: a moving-bus firefight (B5), a gunboat's deck, manning its guns, a boat duel
  - DESIGN_Water_And_Boats.md — OWNS the boats (motion, floating, swimming, the landing craft's role NV-11, CE-13097 W5); this design is HOW its landing craft carries men and a jeep on a deck
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS the frame machinery this reuses (FramedBuilding, FramePieces, FramePoses, Aboard, CarrySystem; C1–C4 built); this design adds what a frame needs when its carrier is a VEHICLE
  - ../../DESIGN_Entity_Interactions.md — §7 OWNS seats (IsEmbarkedTag, PassengerExposure); "rides with" is widened here to men standing aboard (§3 H-2)
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — VA-4 / §6a OWNS VehicleOpenings (the ramp's state); §3 H-7 gives a Ramp opening geometry
  - ../engineering/DESIGN_Bridge_Laying.md — the laid bridge deck: the nearest precedent of a structure an entity owns (static, rebaked — not a moving one)
  - ../hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS vehicle parts, zones, PartDamage and the destruction kinds §3d / C-9 / C-10 build on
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
| **H-13** | ⛔ SUPERSEDED `2026-12-22` (user via unreal-ig, CE-11133): ~~the layout is never sent as a building~~ ⇒ ⭐ every framed vehicle's layout is available to a client as building records in the vehicle's frame, each piece marked `Merged` when the vehicle's model draws it (`FrameLayouts`, underground §7.8a); the gateway publishes it once per type. The SIMULATION side is unchanged (the layout has no health, D-2) | S11 |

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
| ⭐ **a magazine blows on enough damage** (user `2026-12-21`: *"magazine would blow on enough damage"*) | today ammo stowage matters only when the killing blow lands there | ✅ CE-3752: an ammo-stowage zone is `Catastrophic` at its threshold — for every type with ammo stowage |
| **authoring** | the template MAY name a room's part (`"part": 7` on a room) so an author sees which box it is; a rail checks the room and the box agree | ⛔ never a second source: the kit's boxes decide |

### 3d-1 As built — slice 1: the LCM's parts *(`CE-3751`, `2026-12-22`)*

| | as built |
|---|---|
| the plan | `BodyPlan.Watercraft` (7) — a boat or a ship; its part ids are the VEHICLE ones (`HitMarkPlace`, the forms treat it as a vehicle) |
| a fuel part | `VehiclePart.Fuel` (6, `Count` 7) — a boat's tanks are boxes of their own; a ground vehicle still keeps its fuel in the engine bay (`fuelStowage: [5]`) |
| the profile | `bodies.json` `LandingCraft` (DIS `1.3.*.11`): zones Hull [0] ×1.0 · Engine [5] ×0.8 ⇒ Mobility at ~~96~~ **48** (slice 2: at 96 = 38 % of its health on the engine alone, every hit also costing the craft health, it sank first) · Fuel [6] ×0.8; `fuelStowage: [6]` (⚠ design values) |
| the kit | GENERATED from ui's `BoatKits.LandingCraft` (17 colliding boxes, CE-3781) — ⭐ explicit naval ids in the parity rail (`NavalIds`: the engine box 13 ⇒ Engine, the fuel boxes 6 / 7 ⇒ Fuel, the rest Hull); a boat has no "largest hull box" engine region |
| ③ every part box inside the hull | ✅ rail `VehicleBodyParityTests.CE3751_*` — every posed box inside the TKB 126 box, the engine aft of the well, the fuel under its deck (red-proved: the profile unmatched; the engine id lost) |
| ✅ slice 2 ① (`2026-12-22`) — a round past the shell | `BallisticsSystem.StrikeInnerParts`: decided ONCE when the round crosses the hull (no per-round state): its way is followed from the plate on (≤ 40 m) through the layout by the SAME carry rule, and every NON-hull part box it enters (`BodyPartHit.Entries`, nearest first; one hit per part id) takes a part detonation with what the round has LEFT there, on the face entered — the existing zone pipeline (`DamageCalculationSystem`) scores it. Rail `FrameReaderTests.CE3751_ARoundPastTheShell…` (a 30 mm round from astern: the Engine, weakened; red-proved: no inner carry; hull boxes struck) |
| ✅ slice 2 ② — a burst's fragments to the parts | `AreaEffectSystem.SplitInnerParts`, for a vehicle WITH A LAYOUT only (tanks untouched): each inner part's share = its posed boxes' area facing the burst × the fragments its own line lets through (`FragmentTransmission`); its dose is the FULLY exposed one (the hull's exposure points are not its); the hull keeps the rest of its own dose. Rail `FrameReaderTests.CE3751_ABurstReachesTheEngine…` (a grenade inside the engine house reaches the engine; in the well the bulkhead shields it; red-proved: no trace; no split) |
| ⭐ the LCM layout grew (CE-3751) | the ENGINE HOUSE (x −8.05…−4.6, ui's kit parts 8–12) is in `lcm-well` now: its sides and aft wall are the hull (a round from astern met nothing before the well's wall — past the engine), its roof covers the house only; the well's rear wall is the house's front BULKHEAD — plain steel, 12 mm (⚠ design estimate), an inner wall: it stops a grenade's fragments, a Mk-82's pass |
| ✅ CE-3752 — the magazine blows at its threshold (`2026-12-22`) | ⭐ DATA, as C-9 planned: every `bodies.json` zone holding an `ammoStowage` part has a CATASTROPHIC stage — Tank / Afv / SpArtillery Turret at 200 (SpArtillery's Hull too), every aircraft's Stores at 160 (⚠ design values). A zone past it ends the body (CE-3215's rule) and the hit's part is ammo stowage ⇒ `DestructionKind.Catastrophic`. Rails `BodyPartDamageTests.CE3752_TheMagazineBlows…` (a tank's turret at 216 from a hit that is not lethal ⇒ Health 0, Catastrophic; the hull the same damage ⇒ alive) and `CE3752_EveryProfileWithAmmoStowage…` (by construction; both red-proved). ⏳ the scenario `nv-cb90-magazine` waits on the patrol craft's profile + kit (ui's `BoatKits.PatrolCraft` landed: a Magazine box) |
| ✅ scenario `nv-lcm-engine-hit` | a 12.7 mm technical 250 m north fires 8 rounds at the engine house: the rounds cross its side (the hull) and strike the ENGINE past its Mobility threshold at 4.25 s; the craft still floats. 📐 Authoring it found: a PKM at 250 m never passes the 8 mm side (correct — the engine untouched), and ⛔ 30 rounds of 12.7 mm SINK the craft in ~2 s (CE-3790) |
| ✅ CE-3752 — the PATROL CRAFT is hit as its parts (`2026-12-22`) | `bodies.json` `PatrolCraft` profile (DIS 1.3.*.7: the Swift 124, the CB90 125; ui's `BoatKits.PatrolCraft`): Hull [0], Engine [5] Mobility at 48, Fuel [6] (`fuelStowage`), ⭐ `VehiclePart.Magazine` = 7 (new) Catastrophic at 160 (`ammoStowage`). Rail `VehicleBodyParityTests.CE3752_ThePatrolCraft…` (16 boxes in the hull, engine aft < fuel < magazine forward; red-proved). ⏳ `nv-cb90-magazine` waits on CE-3791: the CB90 has no LAYOUT, and a round on a body with no layout meets only its OUTERMOST box — the magazine inside is never struck |
| ✅ CE-3791 — a round on a boat with NO layout goes on inside (`2026-12-22`) | ⭐ ONE walk, two callers: `InnerParts.Walk` (lifted out of slice 2's `StrikeInnerParts`) — from where the round crossed the hull, every non-hull part box it enters, one hit per part, nearest first. ① a round through a LAYOUT (`BallisticsSystem`, carried through the inner walls) ② ⭐ a round on a WATERCRAFT's hull box (`HitResolutionSystem`: the CB90, which has no layout) crosses the hull's armour on the face entered by the carry's own plate rule (`TerrainPenetration.Cross`) and walks on, nothing between the boxes. Watercraft only: a tank's nested boxes are not followed (unchanged). Rail `BodyPartDamageTests.CE3791_…` (a 30 mm-pen round abeam strikes the magazine, weakened; 3 mm stops at the 6 mm side; a tank hull hit not followed; red-proved). 📐 ⚠ `nv-cb90-magazine` still waits: ui's CB90 magazine sits at z ≈ −0.17 (0.73 above a keel 0.9 under the water) — BELOW the waterline, so a flat shot from the shore meets the sea first; and an ATGM's damage passes 160 on the FIRST hit, against the scenario's "never by the first hit alone". Both are scenario-shape questions (CE-3752's row) |
| ✅ CE-3752 — the scenario `nv-cb90-magazine` (`2026-12-22`) | ⛔ SUPERSEDES the two 'scenario-shape questions' above. 📐 ui's CB90 magazine reaches 0.19 m ABOVE the water (z −0.53 … +0.19), so a 12.7 mm fired from a few metres up at a point z 0.1 crosses the port side above the sea and strikes it (no ATGM, so no single round passes 160). 15 rounds into the pilot house first: no magazine hit, not destroyed. Then the magazine: struck and alive under 160 (t 16 s), past 160 at t 31.5 s ⇒ destroyed `Catastrophic`. Red with the profile's magazine stage removed. ⚠ A round AT the waterline is what reaches it: a flat shot from sea level still meets the water first |
| ✅ CE-3790 — a boat founders by FLOODING (`2026-12-22`) | `Flooding.Share`, applied in `DamageCalculationSystem` (where every round is scored): a watercraft's HULL hit (no part, or the Hull part) ABOVE its waterline (its origin height) costs it `AboveWaterlineShare` = 0.1 of the round (⚠ design value); at or below the waterline, whole; a part inside (engine, fuel, magazine) its full zone dose. 📐 Measured before: 30 rounds of 12.7 mm sank the LCM in ~2 s; now `nv-lcm-engine-hit` fires those 30 and the craft floats (R1) while its engine is knocked out (F2). ② a hit on a part INSIDE a watercraft (engine, fuel) takes the PART's level whole — the engine is knocked out — but the craft's HEALTH only `InnerPartShare` = 0.1 (`HealthApplicationSystem`): wrecking a part floods nothing; a magazine that blows still ends it (its Catastrophic stage). 📐 The first cut had ① only and `nv-lcm-engine-hit` still sank at 6.5 s — every engine hit cost the craft whole. Rail `BodyPartDamageTests.CE3790_…` (red-proved: each share not applied). ⚠ Blast and fragments from a burst beside a boat are still scored whole (`AreaEffectSystem`) — only rounds were measured sinking it |
| ⚠ CE-3789 | ✅ `2026-12-22` the BURST half: a burst inside the vehicle's own layout (its template's box, in the frame at its tick-start pose — `AreaEffectSystem.BurstInsideOwnLayout`) meets NO outside armour (0 mm) — the hull's dose and the inner parts' shares; the bulkheads still shield each part (its line traced through the layout). Rail `FrameReaderTests.CE3789_ABurstInsideTheCraft_IsNotStoppedByItsOutsideArmour` (the LCM armoured 10 mm; red-proved). ✅ `2026-12-22` the ROUND half: a round that ENTERS the layout's box from outside without crossing its shell (over the LCM's open well) is followed to the inner parts from where it entered (`BallisticsSystem.OpenTopEntry` → `StrikeInnerParts`, `InnerParts.Walk` through the bulkhead), with what it had as the segment began; no hull hit; once per round; a round fired from INSIDE is no entry. Rail `FrameReaderTests.CE3789_ARoundOverTheOpenWell_ThroughTheBulkhead_StrikesTheEngine` (red-proved). ⛔ SUPERSEDED: a burst INSIDE a vehicle still meets its OUTSIDE armour (`ArmorModel.FacingOf` from outside) — the rail runs an unarmoured hull. And a round entering over the open well and through the bulkhead (no hull crossing) does not follow to the engine — slice 2 follows from HULL crossings only |

## 3e. The interior in the 3-D map — drawn inside the hull, seen through an opening *(user, `2026-12-22`, CE-6571)*

🔒 **User:** *"The vehicle hull keeps rendering as vehicle hull, and only if some door opens we can see inside, or if we breach the outer hull. we will render only
the inner part if there are any. And they should be inside the hull … drawn as a building floors and inner walls, not part of the usual vehicle model."*
· on the mesh: *"yes build it that way"* (one shared mesh per type, doors apart, a breached vehicle its own copy).

```mermaid
classDiagram
    class EntityBodyLayer3D { <<existing>> draws the vehicle's ShapeKit — the HULL, unchanged }
    class FrameInteriorLayer3D { <<NEW, Hrot.Presentation/Map3D>> per framed vehicle: its type's interior mesh at the vehicle's transform; its doors }
    class FrameInteriorMeshes { <<NEW>> cache: template → mesh (shared) · (vehicle, damage version) → mesh (breached, own copy) · built OFF the frame thread }
    class FramePieces { <<existing, FDP>> Local — the template's TerrainWorld in the vehicle's frame }
    class TerrainWorldMesh { <<existing, FDP>> BuildInterior(local, damage) — NEW entry, same AddPrism/AddWalkable; no ground, no merged piece }
    class BuildingDamageTable { <<existing, FDP>> OfFrame(frame) — CE-3609 slice 2 }
    class FramePose { <<existing>> Doors (frame/id/DoorIndex states) }
    class DoorLeaf3D { <<existing>> a door leaf turned about its hinge }
    FrameInteriorLayer3D ..> FrameInteriorMeshes
    FrameInteriorMeshes ..> FramePieces
    FrameInteriorMeshes ..> TerrainWorldMesh : the ONE mesh builder
    FrameInteriorMeshes ..> BuildingDamageTable : a breached vehicle
    FrameInteriorLayer3D ..> FramePose : FramePoses.Of — pose, door states, damage
    FrameInteriorLayer3D ..> DoorLeaf3D : the doors, posed per frame
```
*What the picture shows that prose hid: no second building mesher — the interior is the template's local world through the SAME builder the terrain uses; the
hull stays the vehicle's kit, drawn by the layer that draws it today.*

```mermaid
sequenceDiagram
    participant F as frame (render thread)
    participant L as FrameInteriorLayer3D
    participant C as FrameInteriorMeshes
    participant W as worker thread
    F->>L: Draw(view)
    L->>L: each entity with FramedBuilding
    L->>C: MeshFor(template, vehicle, damage version)
    alt built
        C-->>L: mesh (shared by type, or the vehicle's own once breached)
        L->>F: draw mesh at the vehicle's SimTransform (one matrix, no rebuild)
    else not yet
        C->>W: build from FramePieces.Local without merged pieces (+ OfFrame damage)
        C-->>L: none this frame (the old mesh while a breach rebuilds)
    end
    L->>F: each door leaf, posed from FramePose.Doors
```

| rule | why |
|---|---|
| ⭐ the HULL is the vehicle's kit, drawn as today; the interior is ADDED inside it, never a cut-away | 🔒 the user: seen only through an opening — an open door or ramp, or a breach in the hull |
| ⭐ only pieces NOT `Merged` are drawn (§7.8a marks) ⇒ the bus, the truck, the landing craft draw NOTHING extra | the vehicle's model already is their walls, floor and roof |
| ⭐ one mesh per TEMPLATE, shared, drawn at each vehicle's transform | a ship's hundreds of pieces in one draw; a moving vehicle costs a matrix, never a rebuild (R-2084) |
| ⭐ doors are separate leaves, posed each frame from that vehicle's door states | the only per-vehicle difference besides damage |
| ⭐ a vehicle with frame damage gets its OWN mesh, rebuilt off the frame thread when its table changes; the old one drawn meanwhile | the terrain chunks' rule (`TerrainChunks3D.SetDamage`) |
| ⚠ a merged WALL marks its panel only (`TerrainWallPanel.Merged`), its prism is not `DrawnByEntity` ⇒ `BuildInterior` skips merged panels' prisms (and a merged panel's breach is not drawn — the hull is the vehicle's) | measured `TerrainBuildingExpander.cs:140` vs `TerrainWorldMesh.IsDrawn` |
| ⚠ the hull may not hide the interior perfectly (a kit is boxes; the template's outline is its own) | the rail checks the interior lies inside the type's box |

### 3e AS BUILT — CE-6571 *(ui `2026-12-22`)*

| built | where / note | rail |
|---|---|---|
| `TerrainWorldMesh.BuildInterior(local, damage)` | the existing mesher with the merged pieces and the scratch ground left out; ⚠ **deviation:** not `BuildDrawn` (it lays the ±1 000 m scratch ground and draws merged walls) — a new entry over the same `AddPrism` / `AddWalkable` / breach pieces | `FrameInteriorTests.CE6571_TheInterior_IsWhatTheHullDoesNotDraw` (red-proved: the merged-panel filter returning false), `…_TheC130Interior_LiesInsideItsBox`, `…_AFrameBreach_RecutsAnInnerWall` |
| `FrameInteriorMeshes` | shared per `FramePieces`; a vehicle with a damage table its own, built off the frame (`BackgroundMeshBuild`), the shared one drawn meanwhile; repaired ⇒ released | `…_FrameDamage_RebuildsOnlyThatVehiclesMesh` |
| `FrameInteriorLayer3D` | poses, door states and damage from `FramePoses.Of` (the simulation's own table); added after the body layer by `MapInteractionPack`, hidden with Units ▸ Entities | `…_TheLayer_SharesOneMeshPerType_…_AllocatesNothingWhenSteady` (0 B over 200 steady frames and 50 frames of a moving aircraft) |
| door leaves | every template door, posed by `DoorLeaf3D.Box`; `DoorSwing` now keys (owner, door), so a frame door swings like a world door. ⚠ they include the C-130's ramp door, which sits in a merged (hull) wall: it is how an open ramp shows. ⛔ a destroyed door draws nothing; no picking or selection of frame doors | same; `FrameInteriorFrameRail` (Xvfb, the C-130 seen without its hull) |
| one upload | `TerrainLayer3D.UploadStreams`, now shared by the whole terrain, the chunks and the interiors | — |
| ⛔ not done | a frame's glazed panes (no template has one) · no frustum cull (one draw per vehicle) | |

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

## 5. Items, success conditions and feature scenarios *(user, `2026-12-21`: "break all the stuff into tracked items with success conditions and feature test scenarios with automatic pass criteria; magazine would blow on enough damage")*

⭐ Every item is DONE when its rails pass (red-proved) AND its scenario passes `scripts/scenario-regression.sh` (R-4277). Scenarios live in
`scenarios/demos/naval/` (boats, `coast`) and `scenarios/demos/vehicles/` (land vehicles). Rows in the checks grammar (`docs/DESIGN_Scenario_Regression.md`
§3); ⚠ = a cue the grammar lacks, added with the item that needs it. R rows are REALISM (strict, R-3130); F rows are features.

| id | item | rails — success conditions | scenario — machine rows | needs |
|---|---|---|---|---|
| **CE-3745** | **groundwork** (§2 S9 S10 S12): the carry after the naval mover (H-9); sight in smoke sees frames (H-10); an `OpeningRequestEvent` `Lower` lowers a ramp / opens a door serving his seat (H-8) | ① a rider on a moving boat stands at his spot THIS frame (0 lag) ② a frame wall blocks sight with a smoke cloud on the line ③ a `Lower` request sets the ramp Opening; a `HeadOut` still opens only hatches | — (rails) | — |
| **CE-3746** | **slice A — out over the ramp, seated**: the ramp's shape in the TKB (`OpeningDto` hinge / length / width / down°, the LCM's (7.54, 0, 0.27), 95°); Disembark through a Ramp opening WAITS until it is down, then leaves at its FOOT (no over-the-side) | ① no `DisembarkEntityCommand` while the ramp is under 1, then one ② the leave point is the ramp's foot in the craft's frame, at any heading ③ a boat without a ramp still goes over the side | **`nv-landing-craft-seated`** — an LCM with 11 seated soldiers runs onto the sandy beach; at the stop all disembark and move 30 m up the beach: F the craft stops within 80 m of the waterline (`near`) before 120 s · F `field VehicleOpenings` ramp state Open before 150 s · F all 11 `near` the beach point (within 5 m) before 240 s · R `never` a soldier `field StanceStatus.Swimming == 1` · R ⚠ `never` a soldier off the craft while its ramp is not Open (a "while field of another unit" qualifier) | CE-3745 |
| **CE-3747** | **B1 — the deck**: `DeckLayoutDto` + its translator on every node (H-1); a template `frameZ` (H-6); depth measured from what he stands on (H-4); the LCM's well template | ① every node (a ghost too) gets `FramedBuilding` from the type ② a man on the deck over 2 m of water is DRY and `Aboard` for 600 frames ③ the deck at 0.27 m above the water line ④ a man in the sea beside it still swims | **`nv-deck-ride`** — 6 soldiers standing in the LCM's well while it crosses 300 m of sea: F all six `field Aboard` the craft at 60 s · F the craft `near` its goal before 150 s with all six aboard · R `never` a soldier swims · R `never` a soldier more than 3 m from the craft | CE-3745 |
| **CE-3738** *(exists)* | **BW-4 — aboard standing when no seat is free** | (its row) | **`nv-board-and-stand`** (§9d of Water_And_Boats) | CE-3747 |
| **CE-3748** | **B2 — riders ignore their own vehicle** (H-2): "rides with" = seated or standing aboard — fire, sight, avoidance, crush, the fragment shield; the boat's collider is its hull (H-11) | one rail per rule, each red with the rule removed: ① a man aboard sees out over the gunwale ② fires (not held as "a friendly on the line") ③ is not pushed off by avoidance ④ a truck never crushes a man on its bed ⑤ a burst outside still reaches him over the gunwale | **`nv-well-firefight`** — 6 soldiers standing in a moored LCM's well, an enemy squad on the shore 200 m off: F each side fires (`shot` by a man aboard) before 60 s · F an enemy is hit before 180 s · R `never` a soldier aboard leaves the deck (`field Aboard` absent) | CE-3747 |
| **CE-3749** | **B3 — walk off down the ramp** (H-7 piece, H-12): the ramp a wall when up, a floor when down; off the deck = to the ramp's foot, then the path | ① a man cannot pass the bow with the ramp up ② walks down it when down (his z follows the slope) ③ the ramp at progress 0.5 neither floor nor gap — a wall | **`nv-landing-craft-beach-standing`** — 15 soldiers standing in the beached LCM: F all `near` the beach point before 180 s · R `never` a soldier swims · R `never` a soldier inside the hull's walls (⚠ an "inside a frame's solid" cue) | CE-3746, CE-3747 |
| **CE-3750** | **B4 — the merged shell** (§3a): a frame crossing keeps its vehicle (`FireCrossing.Frame`); shell pieces take the TYPE's armour by face; a hit on the shell is the vehicle's, once; its collider skipped for that round | ① a rifle round into a bus side: the bus hit ONCE, the round continues weakened ② a round stopped in the hull still damages it ③ the same plate resists by the TKB armour (one number) ④ a man behind the gunwale hidden, a man above it hit | **`nv-boat-under-fire`** — an HMG fires at a moored LCM's side from 300 m: F the craft's `Health` below its start before 60 s · F the craft's `field Health` falls by more than the sum of its parts' only once per round (⚠ a "count of events" cue) · R `never` a soldier crouched in the well hit while the gunwale is between | CE-3747 |
| **CE-3751** | **B4′ — damage inside to the parts** (§3d): body profiles + kits for the LCM (and the bus, CE-3756); a round past the shell strikes every part box on its path; bursts traced to parts through inner walls | ① a round through the stern reaches the engine box weakened by the bulkhead ⇒ Mobility at its threshold ② a burst in the well reaches the engine only through an open hatch ③ every part box inside the shell (rail) | **`nv-lcm-engine-hit`** — an AT round into the LCM's stern: F `field ActorCapabilityState` without `CanMove` before 30 s · F the craft still floats (`Health` above 0) | CE-3750 |
| **CE-3752** | **the magazine blows on enough damage** (user `2026-12-21`): an ammo-stowage zone takes `Catastrophic` at its threshold, not only on the killing hit — the cook-off destroys the vehicle (`DestructionKind.Catastrophic`), ⭐ for every type with ammo stowage (a tank's turret ring too) | ① damage on the magazine part past its threshold ⇒ `Health` 0 and Catastrophic, though the hit itself was not lethal ② under the threshold: nothing ③ a tank whose turret stowage passes it brews up | **`nv-cb90-magazine`** — two ATGM hits on the CB90's mortar magazine: F the CB90's `Health` 0 before 60 s · F its destruction kind Catastrophic (⚠ a cue on the destruction kind, or `field`) · R `never` the CB90 destroyed by the FIRST hit alone | CE-3751 |
| **CE-3753** | **B5 — a jeep aboard drives off** (H-5 + underground E5): a carrier never stands on / rides / is traced by its own layout (measure S4 first); a vehicle aboard carried, drives over the ramp | ① a truck with a layout drives 100 m with no self-`Aboard` and its height unchanged ② a jeep in the LCM rides 300 m within 5 cm of its spot ③ drives down the ramp onto the sand | **`nv-landing-craft-jeep`** — an LCM with a jeep and 4 soldiers beaches: F the jeep `near` a point 40 m up the beach before 240 s · R `never` the jeep below the water surface (⚠ a depth cue) | CE-3749 |
| **CE-3754** | **B6a — windows of a vehicle** (§3b): the pane state keyed (vehicle, pane) — they crack and shatter as a house's | ① a bus window shatters at the house's threshold ② a shattered pane lets sight through, a whole one per glass | **`bus-window-shot`** — a rifleman fires at a parked bus's windows: F a pane shattered (⚠ a pane cue keyed by the vehicle) before 30 s | CE-3756, C5 CE-3609 |
| **CE-3755** | **B6b — holes in a vehicle** (§3c): breaches keyed by the vehicle; a burst finds the frame's panels; the frame's query reads its own damage | ① an HE round on a bus side leaves a hole sized by the rule (narrower than brick) ② a man inside is then seen / hit through it ③ a burst inside breaches a partition | **`nv-lcm-he-hole`** — an HE round on a beached LCM's side, a soldier crouched behind it: F a breach on the craft (⚠ a breach cue keyed by the vehicle) before 20 s · F the soldier is seen from outside (`seen`) after the breach | CE-3750, C5 CE-3609 |
| **CE-3756** | **a BUS and a TRUCK with a closed cargo box** — TKB types with a layout, kit, seats at their places (§3b), doors as openings | ① both spawn with their layout on every node ② the bus's 30 seats are at their declared places | **`bus-ride`** — 20 soldiers seated, 6 standing in a bus driving 1 km: F all `near` the bus at the end · R `never` a standing man more than 3 m from the bus | CE-3747, CE-3748 |
| **CE-3757** | **doors of a layout = the vehicle's openings** (§3b, one state per door) | ① a bus door closed blocks a man; open (from `VehicleOpenings`) lets him through ② no `DoorState` entity is made for it | covered by `bus-stand-and-sit` | CE-3756 |
| **CE-3758** | **seats at their places in a layout vehicle** (§3b); the 30 % occupant roll retires for them (the walls decide) | ① a seated man in a bus is at his seat's place ② a round through his window hits HIM, one through the far side hits the man there | covered by `bus-under-fire` (CE-3759) | CE-3756, CE-3750 |
| **CE-3759** | **stand up / sit down** (§3b): seated ⇄ standing aboard, for layout vehicles | ① stand: the seat freed, `Aboard` at the seat's place ② sit: a free seat taken ③ a full vehicle refuses a sit | **`bus-stand-and-sit`** — 4 men seated in a stopped bus are ordered to stand, walk out of the door and away: F all four `near` a point 10 m off before 60 s · R `never` a man passes a wall (⚠ the frame-solid cue) · **`bus-under-fire`** — a bus under fire with men seated (⏳ the reaction is behaviors', CE-3761): F a man hit through a window | CE-3757, CE-3758 |
| **CE-3760** | **a NOTE to unreal-ig**: the ramp's numbers are the TKB's now (one source), a layout is never a building on the wire, a vehicle's holes (whether and how the IG draws them) | the note pushed | — | CE-3746, CE-3755 |
| **CE-3761** | **→ behaviors: passengers react under fire** — drop to the floor, break for the door, board through a door to a seat | ⏳ theirs | theirs (`bus-under-fire` reaction rows) | CE-3759 |

### 5a AS BUILT — CE-3745 the groundwork *(backend `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| H-9 the carry after the naval mover | `CarrySystem` `[UpdateAfter(NavalMotionSystem)]` — a rider is placed from the boat's pose THIS tick | `CarrySystemTests.CE3608_TheCarry_RunsAfterEveryMoverOfItsPhase` — the `NavalMotionSystem` row |
| H-10 sight in smoke sees frames | `TerrainWorldQuery.SightBlocked` asks the frames (`TerrainWorld.FramesBlock`, now internal) before `QuerySight` when a cloud is on the line | `FrameReaderTests.CE3606_TheFramesWallsBlockSightAndFire_…` — the smoke lines |
| H-8 ③ an `OpeningRequestEvent` may lower a ramp | `OpeningVerb.Lower` / `Raise`: the RAMPS and DOORS serving his seat (HeadOut / HeadIn keep the hatches); a lowered ramp is held (marked exposed — the compartment behind it shows) past the idle close until Raise | `VehicleOpeningsTests.CE3745_ALowerRequest_…` |
| H-8 ①② a Disembark through a Ramp waits until it is down | ⏭ CE-3746 (with C-6: held on the node that moves him) | — |

### 5b AS BUILT — CE-3746 slice A, out over the ramp seated *(backend `2026-12-22`)*

| design said | built | rail / scenario |
|---|---|---|
| the ramp's shape in the TKB | `OpeningDto` `HingeX/Y/Z`, `LengthM`, `WidthM`, `DownDegrees` (length 0 = no shape); the LCM: (7.54, 0, 0.27), 95°, ⚠ length 2.6 m / width 3.4 m read off the 4.9 m beam (the IG's mesh decides) | — |
| ① no disembark while the ramp is under 1 · ⭐ C-6 held on the node that MOVES him | ⚠ **DEVIATION:** the Brain sends the command at once; **`EmbarkationSystem` holds it on the VEHICLE's owner** (`HoldForRamp`: asks the ramp down — `OpeningVerb.Lower` — and carries the command to the next frame) until progress 1. ⭐ Why not the Muscle: the vehicle's owner is ALSO the ramp's arbiter (both gate on `Embarkation.OwnsVehicle`) and is the node that applies the dismount (`Leave`) — so the hold reads the authoritative ramp, never a replica a frame behind: C-6's race cannot happen BY CONSTRUCTION, and no split-cluster rail is needed for it. `DisembarkExecutor`'s timeout grows by the ramp's lowering time | `VehicleOpeningsTests.CE3746_…` (red-proved: hold dropped ⇒ out at once) |
| ② the leave point is the ramp's foot in the craft's frame, any heading | `VehicleOpeningsCatalog.RampFootLocal` — the lowered lip + 0.6 m, spread across the width; `Embarkation.Disembark` uses it before the over-the-side rule | same rail, the craft turned 90° (red-proved: foot dropped ⇒ over the side) |
| ③ a boat without a ramp still goes over the side | unchanged path (`RampServing` false) | `CarKinematicsSystemTests.CE3735_…` green |
| the scenario | **`nv-landing-craft-seated`** — ⚠ the craft starts BEACHED (running onto the beach is the naval mover's, not this slice); the "never off while the ramp is not Open" row is said as "nobody past the bow before the ramp is down" (no qualifier grammar needed) | `scripts/scenario-regression.sh nv-landing-craft-seated` |

### 5c AS BUILT — CE-3747 B1, the deck *(backend `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| H-1 the type names the layout; a translator on every node | `DeckLayoutDto` (`Gen.DeckLayout`, `Template`) + `DeckLayoutTkbTranslator` in `TkbTranslatorSet.Base()` — the `FramedBuilding` at spawn wherever the entity is built (no wire); an authored one kept | `CarrySystemTests.CE3747_ATypesDeckLayout_IsItsFramedBuilding` |
| H-6 a template `frameZ` | top-level `frameZ` (m, default 0) read once per template (`FramePieces.FrameZOf`) and expanded as the frame's `baseZ` | `CarrySystemTests.CE3747_AManOnALandingCraftsDeck_…` — the deck at 2.27 over a 2 m sea line |
| H-4 / C-8 depth from what he stands on | `FinishMove` swims or wades a man only ON THE BED (CE-4695's floor test: z ≤ ground + `OnFloorTolerance`, not in a volume) — a man on a deck over water is dry. ⚠ the same applies to a STATIC deck (a bridge over a river, C-8's inferred defect — CE-3767's rail) | same rail: 600 frames dry and `Aboard`; a man in the sea beside the hull still swims |
| the LCM's well template | `assets/buildings/lcm-well.building.json` — a 12.1 × 4.6 m steel deck at `frameZ` 0.27, 1.6 m gunwales both sides and the stern end, the bow open (the ramp is CE-3749's piece); the LCM's `Gen.DeckLayout` | — |
| the scenario `nv-deck-ride` | ✅ PASS `2026-12-22` (six standing across 300 m: dry, aboard, arrived) | `scripts/scenario-regression.sh nv-deck-ride` |

### 5d AS BUILT — CE-3748 B2, riders ignore their own vehicle *(backend `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| C-1 ONE helper, replacing the copies; the chain to the ROOT; seat-mates ride together, two standers do not | `Fdp.Toolkit.Behavior.Riding` — `CarrierOf` (seat vehicle, else the `Aboard` frame) · `CarriedBy` (any depth ≤ 4) · `RidesWith` (one carries the other, or seat-mates). `LineOfFire.RidesWith` (and so the raycast's and the drone impact's skips), `FlameJets.RidesOn`, `Engagement.CarriesShooter` now forward to it; `RideGroups.Together` applies the same rule on its index maps (+ the `Aboard` frames) | `LosStrategyTests.CE3748_…` |
| ① sees out over the gunwale | `RideGroups`: his frame's collider does not blind him | same rail |
| ② fires (not held as a friendly on the line) | `LineOfFire.RidesWith` → `Riding.RidesWith`; the weapon phase declares `Aboard` a stable read | (the same helper) |
| ③ not pushed off by avoidance | `CarKinematicsSystem` avoidance skips the frame he stands in, and a hull its standing riders | — ⚠ no own rail (the helper's rule; the deck rail CE-3747 holds him 600 frames) |
| ④ a truck never crushes a man on its bed | `VehicleImpactSystem` skips a body its striker carries | `VehicleImpactSystemTests.CE3748_…` |
| ⑤ a burst outside still reaches him over the gunwale · C-2 no collider for rounds / sight / fragments / drones | `TerrainObstacles.IsFramed` — skipped by `ColliderOcclusion` (sight AND fragments, one test), the planar sight batch, the round's raycast, the drone impact (its terrain test sees the frame's pieces) | `LosStrategyTests.CE3748_…` (the outsider) |
| mines (C-1's missed site) | `MineTriggerSystem`: a body standing `Aboard` never sets one off | — |
| ⚠ C-2 consequence until H-3 (CE-3750) | a round now meets a framed craft only by its PIECES, which do not yet damage it (H-3: "a crossing on a shell piece is a hit on that entity") ⇒ small arms cannot damage the LCM until CE-3750; blasts still do (by its points) | — |
| the scenario `nv-well-firefight` | ✅ PASS `2026-12-22` (the men in the well fire and are fired on; a Red is hit) | `scripts/scenario-regression.sh nv-well-firefight` |

### 5e AS BUILT — CE-3749 B3 slice 1, the ramp as a piece *(backend `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| H-7 the ramp is the OPENING given a shape, ONE derived piece per query | `FramePose` carries the ramp (`RampOn` / `RampDown`, hinge, direction, length, width): posed each fill from the type's shaped Ramp opening and its replicated progress — a steel slab hinged at its foot, its top face on the line (sin a, 0, cos a). The readers ask it beside the template's pieces: floors (`ConsiderFrames`, `FloorFrameAt` — on the lowered ramp he is still aboard), sight (`FramesBlock`), fire and barriers (`AddFrameCrossings` → `Trace` → `CrossesClosedBarrier` / the hull step): a `door` crossing up or turning, a `slab` once down, steel either way | `FrameReaderTests.CE3749_TheRamp_…` |
| ① a man cannot pass the bow with the ramp up · ③ at 0.5 neither floor nor gap — a wall | the slab is a closed barrier until progress 1 | same rail (up, half-way) |
| ② walks down it when down (his z follows the slope) | the lowered ramp is a floor on its slope (0.27 at the hinge → its lip) | same rail (mid-ramp height, aboard) |
| C-4 the world box grows by the ramp | `Box` adds the slab's eight corners | same rail (the box holds the lowered ramp) |
| C-5 the lip stops at ground contact | the turn is cut at the first angle whose lip meets the ground under it (bisected, the bed under water, the sand on a beach) | same rail (raised ground) |
| C-5 never closes while anything stands on it | `VehicleOpeningsSystem` refuses a Raise and the idle close while a body `Aboard` the craft stands on the ramp's plan | `VehicleOpeningsTests.CE3749_ARampWithAManOnIt_DoesNotClose` |
| H-12 off the deck = a behaviour step (to the foot, then the path) | the WALKER's step, not the planner: ⚠ the path solver runs in a background module on a snapshot view (no singletons ⇒ no ramp pose there), so `CarKinematicsSystem.RampLeg` steers a man `Aboard` a frame whose ramp is down and whose way leads over its bow — first into the middle of the bow (never a gunwale), then to the ramp's foot, then on his path. His start over the sea is already planned from the bank (CE-3736) | `FrameReaderTests.CE3749_AManStandingInTheWell_WalksOffDownTheRamp` (red-proved: the leg off ⇒ he walks off beside the ramp, never on its slope) |
| the scenario `nv-landing-craft-beach-standing` | ✅ PASS `2026-12-22` (15 men: the ramp first, then off over it to the beach; nobody swims) | `scripts/scenario-regression.sh nv-landing-craft-beach-standing` |
| ⚠ C-4's other readers | `NearAFrame` reads the grown box; `HullClearance.StepBarrier` reaches the ramp through the trace (`AddFrameCrossings`) — no own rail | — |

### 5f AS BUILT — CE-3750 B4, the merged shell *(backend `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| a shell piece marked by its FACE (`"shell": "side"`) | ⚠ **DEVIATION:** the face is the piece's MATERIAL — `hull-front` · `hull-side` · `hull-rear` · `hull-top` · `hull-bottom` (`materials.json`). ⭐ Why: the material already rides on every crossing end to end; a new key would have to thread the expander, the prism and the crossing. Off a frame the hull materials are plain steel | — |
| C-7 the type's face armour rides on the frame pose | `FramePose.ArmourFront/Side/Rear/Top/Bottom` (kinetic, `ArmorModel.ArmourFor`), filled with the pose; `AddFrameCrossings` sets a hull crossing's resistance from it — ONE number for the wall and the vehicle (the LCM's 8 mm side, never 0.15 m × steel-plate = 150 mm) | `FrameReaderTests.CE3750_TheHullsWalls_…` (armour) |
| H-3 a frame crossing keeps its vehicle | `FireCrossing.Body` → `TraceCrossing.Body` (R-252: a MEANING — "a hit here is a hit on that entity"); the ramp's crossing is the hull's front | same rail (body) |
| a hit on the shell is the vehicle's, ONCE; the round continues | ⚠ **not through the raycast** (`HitResolutionSystem` ends a round at its first entity hit — the men inside could then never be hit): `TerrainPenetration.Carry` reports the body crossing with the round as it ARRIVED; `BallisticsSystem` publishes the vehicle's `DetonationNotification` once per round (`TerrainFlags` bit 2) — its own armour model takes it — and the round flies on with what the plate left. A warhead round bursts where it stops, never here | same rail (one body hit, the round on at 20 − 8 mm) |
| ④ a man behind the gunwale hidden, a man above it hit | the walls are real pieces (CE-3747 / CE-3748 — sight and fire meet them, the collider is gone) | — (no own rail) |
| the scenario `nv-boat-under-fire` | ✅ PASS `2026-12-22` (a PKM at 300 m: the craft's Health falls 0.67 s after the first shot; it still floats) | `scripts/scenario-regression.sh nv-boat-under-fire` |
| ⚠ the "count of events" row (the craft hit once per round) | not expressible in the grammar; the once-per-round rule is the rail's | — |

### 5g AS BUILT — CE-3753 B5, a jeep aboard drives off *(backend `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| measure S4 first | 📐 **measured:** a truck carrying the `lcm-well` layout stood at z 0.54 on its FIRST frame — on its own deck | `CarrySystemTests.CE3753_ACarrierWithALayout_…` |
| H-5 the readers take the asking entity and skip the frame it carries | `TerrainWorld.Asker` (per thread) — set by `CarKinematicsSystem.UpdateVehicle` around a carrier's own step; every frame reader (`ConsiderFrames`, `FloorFrameAt`, `NearAFrame`, `FramesBlock`, `AddFrameCrossings`) skips that frame ⇒ it never stands on, rides or is traced by its own layout. ⚠ The naval mover never asks the frames (it reads the water) — nothing to skip there | same rail (the skip off ⇒ 0.54) |
| ② a jeep in the LCM rides 300 m within 5 cm of its spot | unchanged machinery: a hull standing on a frame's floor is marked `Aboard` (`MarkAboard` runs for hulls) and carried (`CarrySystem`) | `FrameReaderTests.CE3753_AJeepAboard_…` (hull never aboard ⇒ left behind) |
| ③ drives down the ramp onto the sand | the raised ramp holds it in (a closed barrier for the hull); lowered, it drives off — ⚠ a lowered ramp lies under a hull's probe line, so for a HULL the turn decides, not the floor (a 0.27 m drop is within its step) | same rail (the ramp never turns ⇒ it stays at the bow) |
| H-12 for a VEHICLE — "a jeep drives the same two legs" | 📐 found by `nv-landing-craft-jeep`: the HMMWV never moved — its path request STARTED over the water (the deck) and the ground planner answered unreachable. `PathfindingSolverSystem`: a vehicle's start in the water ABOVE the still level (`+0.1 m`: standing on a deck) is planned from the nearest bank, the leg prepended; ⛔ a vehicle at / under the surface still never swims, and it never drives INTO the water | `PathfindingSolverSystemTests.CE3736_…` (the jeep's legs; red-proved) |
| the scenario `nv-landing-craft-jeep` | ✅ PASS `2026-12-22` (after the planner fix: the HMMWV drives off the ramp and up the beach, the troopers follow) | `scripts/scenario-regression.sh nv-landing-craft-jeep` |

### 5h AS BUILT — CE-3765 stages, CE-3766, CE-3767 *(backend `2026-12-22`)*

| item | built | rail (red-proved) |
|---|---|---|
| CE-3765 (C-9) stages within one zone | `BodyZoneDto.Stages` [{effect, at}] (rising; `effect` / `woundedAt` stay the first stage) → `ResolvedZone.Stages`; `bodies.json` reads `"stages"`, a type's override replaces the class's; `Wounds.Has` judges every stage, `Wounds.ZoneOf` names the zone that passed (indexed loop, no enumerator) | `BodyPartDamageTests.CE3765_AZonesStages_…` |
| CE-3766 one rides-with helper | = CE-3748's `Riding` (§5d) | — |
| CE-3767 a man on a static deck over deep water | 📐 the C-8 inference HELD (he swam on a pier slab over 2 m of sea) — fixed by CE-3747's floor test | `CarrySystemTests.CE3767_…` |

### 5i AS BUILT — CE-3781, the boats' 3-D families and the landing craft's kit *(ui `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| §3d the LCM's kit is authored in the layout's frame, every part box inside the shell, ONE source with ui's drawing | ⭐ `BoatKits.LandingCraft` (family `LandingCraft`, class key `LandingCraft`; 17 named hull parts, names in `BoatKits.LandingCraftPartNames`): bottom + skeg, two gunwales and the stern wall (the well is OPEN), the deck (top at `frameZ` 0.27), two fuel tanks under it, an engine house aft with the ENGINE in it, the coxswain's tower. Kit z runs from the KEEL (the TKB box = keel…tower top 5.05 m; the water line is kit z 1.45). ⚠ **DEVIATION:** the engine house is aft of the `lcm-well` footprint (the ask: "aft, under the tower") — backend's "inside the shell" rail must test the hull, not the 12.1 × 4.6 m well alone ([NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_LandingCraft_Kit.md)) | `Map3DTests.CE3781_TheLandingCraftKit_…` (the well empty — red-proved with a side that fills it) |
| H-7 the ramp is the opening given a shape, drawn by the 3-D map | ⭐ `VehicleSockets.ShapedRamp` poses an opening with `LengthM > 0` at its hinge in the vehicle's frame (before, a shaped ramp took the socket-less rule's STERN place); shut it stands up at the bow, down it lies ahead of the hinge | same rail (the panel shut / down) |
| the other boats and the robots | families `PatrolCraft` (Swift 124; ⛔ superseded: the CB90 shared it — see CE-6564 below), `Motorboat` (127), `Ugv` (the gun / kamikaze robots 129 / 130), `DroneTeamPost` (8828, a new class key `DroneTeamPost` = DIS `5.1.*.30.201` in `EntityClassTable`) — `UgvKits`, `BoatKits` | `Map3DTests.CE3781_TheNewTypes_MapToTheirFamily_…` · `BoatAndRobotModelRail` (the real frame, under `xvfb-run -a`) |
| the picker's pictures | nine renders of the rail packed into the atlas (R-4117; the rail's PNG stems are the TKB names `scripts/thumbnails.py --add-image` takes): the boats, the robots, the post, the HMMWV drone launcher (128), the Black Hawk drone carrier (414) | `EntityTypeCatalogTests.CE4967_…` |
| §3d / CE-3764 A the patrol craft's and the bus's part kits (ui authors them, ≤ 16 parts a ship) | ⭐ `BoatKits.PatrolCraft` 16 named parts (`PatrolCraftPartNames`): the 13 drawn + `Engine` aft, `Fuel`, `Magazine` under the pilot house, all inside `Hull`. `CarKits.Bus` / `BoxTruck` name their parts (`BusPartNames` / `BoxTruckPartNames`, wheels after the body) with an `Engine` and a `Fuel` tank. ⚠ the 16 cap is on part IDS (backend's naval plan groups boxes), not boxes; the bus / truck are STYLE kits the sim does not yet resolve ([NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Boat_And_Bus_Kits.md)) | `Map3DTests.CE3751_ThePatrolCraftBusAndTruckKits_…` |

**CE-6564** *(ui `2026-12-22`)* — the CB90's turret turns: family `CombatBoat` = a patrol craft whose TKB declares a turret (`VisualFamilies.Of`; ⚠ not a
class-table split — no new DIS class, so the picker folders are unchanged), kit `BoatKits.CombatBoat` (15 named parts `CombatBoatPartNames`: Engine / Fuel / Magazine
inside the hull; Turret + two Gun barrels as boxes, pivots from the `TurretDto` through `KitFromTkb`). Rail `Map3DTests.CE6564_*` (red-proved: the split dropped).
⚠ Backend's part names for the CB90 are `CombatBoatPartNames`, not `PatrolCraftPartNames`, when the naval plan reads them.

**CE-6581** *(ui `2026-12-22`, cross-lane)* — the sim hits the CB90 as it is drawn. The `PatrolCraft` profile (`bodies.json`) names a
`turretedKit`: `CombatBoat`; `VehicleBody` takes it for a type with a `TurretSuiteDto` — the map's own rule (`VisualFamilies.Of`). So the
CB90 is 15 boxes (turret and barrels follow the turret's pose; all non-compartment boxes are the `Hull` part — the profile has no turret
zone), the Swift stays 16. ⛔ SUPERSEDES §3d's *"the Swift 124 and the CB90 125 share `PatrolCraft`"*. Rails:
`VehicleBodyParityTests.CE3211` / `CE3752`.

### 5j AS BUILT — the BUS: CE-3756 · CE-3757 · CE-3758 · CE-3754 *(ship `2026-12-22`)*

| design said | built | rail (red-proved: CE-3756 seat in a doorway · CE-3757 `InDoorway` · CE-3758 no placed seat · CE-3754 world table reading frame records) |
|---|---|---|
| CityBus and BoxTruck carry their layouts; 12 seats (FA-14 — the list stays 12) | `UrbanCombatTkbCatalog.VehicleInteriors`; `bus-saloon` opts in `pathsAboard`. ⭐ **Refitted to the image generator's bus** ([NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md) §1): x ±5.55, y ±1.25, `frameZ` 0.37, roof 3.05, its window bays and doors, the two front wheel arches as solid blocks (top 1.17, 0.94 m of aisle — a path exists unnarrowed); type size 11.34 × 2.68 × 3.05. Driver (4.42, 0.32); passengers on the model's benches and three on the rear bench; a seat beside a window is a FIRING seat (30…150 / 210…330), the two opposite the middle door and the rear three are not. ⚠ the raised rear step is not modelled; the doors' heads are 2.1 m (the model's 1.92 m is under the navmesh's headroom); the box truck waits on the pickup / box decision | `TrafficInteriorTests.CE3756_*`, `BusSaloonTests.CE3756_*` |
| CE-16006 the box truck | `box-truck-cargo` refitted to the image generator's model ([NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Ship_Box_Truck_Model.md)): type size 11.6 × 2.5 × 3.3; the box x −5.75 … +3.35, y ±0.99, floor 1.08, 2.15 m high; the roll-up door is now a two-leaf door 2.0 m wide = opening 0. ⚠ No seats, no `pathsAboard`: nobody can climb 1.08 m yet (CE-16008) | `TrafficInteriorTests.CE16006_*`, `VehicleOpeningsTests.CE16006_*` (red-proved: the door not naming its opening) |
| CE-3757 doors = openings | a template door's `"opening": id` (`TerrainDoorDef.VehicleOpening`); `FrameDoors` reads `VehicleOpenings` (open only at progress 1); no door entity; `OpeningRequestEvent.DoorPlus1` (0 = by his seat; else id + 1), on the wire. A named request comes from a man seated, `Aboard` or within 3 m of the hull; a layout door opens only below 0.5 m/s, is not pinned (idle close), never shuts on a man within 0.6 m of the doorway. ⚠ those three rules apply to layout doors only (a car's doors are unchanged) | `VehicleOpeningsTests.CE3757_*`, `TrafficInteriorTests.CE3757_*`, `InteractionTransportTests.CE4670_*` |
| CE-3758 seats at their places | `CarrierStations.PlacedMask` (ordinary seats of a layout type) used by the ONE `SeatPose`; `CarrierSeats.ExposedMask` = all seats of a layout type (nobody hidden as "enclosed"); `HitOccupants` skips a vehicle with a `FramedBuilding`. ⚠ a seat's z is the sitting pelvis (LCM convention), so a seated man's body stands that much above the floor. Readers of `IsEmbarkedTag.Exposed`: `PhysicalPresence.IsEnclosedPassenger` (→ `IsHidden`), `OperatorSlots`, `Hrot.Look` `Carriage` | `CarrySystemTests.CE3758_*`, `EmbarkedStateSystemTests.CE4622_*` |
| CE-3754 windows | `WindowDamage.FrameId` as `BuildingDamage`'s (record `frame/<id>`, not saved, not remapped, the world's `WindowTable` skips it); a frame pane crossing keeps `Piece` + `Frame`; rounds, the muzzle, bursts and breaches reach frame panes; the house's three-hit rule; `DoorStates.Windows` of a frame pose; the wire carries its panels unchanged. ⇒ the `window … of` check cue reads it | `WindowDamageTests.CE3754_*`, `EntityWindowDamageTranslatorTests.CE3754_*` |

### 5k AS BUILT — CE-3755, holes in a vehicle *(backend `2026-12-23`)*

Already built (CE-3609 slice 2 / CE-3754, CE-3789): the frame's walls are breached by the one `BreachRule`, keyed `frame/<id>`, read by the frame's sight and fire,
and a burst inside breaches the inner walls in reach. Added:

| what | why |
|---|---|
| ⭐ **an impact warhead round STOPS on a vehicle's hull** and bursts just outside it (`BallisticsSystem`), whatever it could pierce; not on its own vehicle's walls; a time-fuzed round unchanged | §3c said so, the build did not: an HE / HEAT round was carried through like a kinetic one — an RPG flew out the far side of a landing craft and did nothing to it |
| **`materials.json` `breachResistanceMmRhaPerM`** (optional; sizes a breach only) = 3000 on the `hull-*` materials | §3c "narrower than brick": the rule scales by resistance per metre, and the hull's 1000 equals brick's. ⚠ design value. `steel-plate` (the inner bulkheads) is unchanged: 1000, the size of brick |
| `/combat/detonations` rows carry **`buildingBreaches`** ⇒ the breach cue is `on: blast, where: {buildingBreaches: [contains, "frame/"]}` | no new cue kind |

✅ Rails `FrameReaderTests.CE3755_…` (two); scenario `nv-lcm-he-hole`. ⚠ **Effect on others:** rockets now burst on every vehicle with a layout (bus, truck, train,
ship, C-130) — `bus-firefight-moving` F5 reworded (the casualties are the RPGs', the window hit no longer happens in that run). ⛔ SUPERSEDED for a SHAPED charge by CE-3798 (below); an HE round's direct armour hit stays unmodelled (the vehicle takes its blast only).

⭐ **CE-3798 — the shaped charge's jet** *(backend `2026-12-23`)*: a HEAT round stopped on a hull publishes ONE notification ON the vehicle at the burst — the direct
hit (judged against the face's `…Ce` armour, as on a tank) and the burst. The jet's penetration is the round's own (`BallisticProjectile.Penetration`; `WarheadDto`
states none). Past that face's CE armour it goes on along the travel to the parts inside (`InnerParts.Walk`, weakened by inner walls). An HE round keeps only its burst.
⭐ **CE-3802 — one warhead, one burst:** a part met INSIDE is marked `HasBodyPart = OnInnerPart` (2, on the existing byte: no layout, wire or recording change) and
every reader that makes a BURST effect of a notification skips it by the one test `DetonationNotification.IsInnerPart`: area effect, napalm, sound, shelled areas,
burst memory, the aggregate sink, traffic panic, and the drawn explosion (live 3-D and the film through `EffectRules`, the player's 2-D explosion). Kept per part:
damage, the combat report, aimed-shot / target / archery records, and the wire (`HasBodyPart` = 2 travels, so remote nodes skip alike). ⚠ An image generator
outside this repo draws from the wire and must skip value 2 itself — not verified.
✅ Rails `FrameReaderTests.CE3798_…`, `BodyPartDamageTests.CE3791_…` (its CE-3802 row).

### 5l AS BUILT — CE-3768, inside a moving frame *(backend `2026-12-23`)*

| row | state |
|---|---|
| ① a man walks to a seat / a place in a moving vessel | already built: CE-16000 (walk on a moving deck), proved by `nv-ship-decks` (CE-3624) |
| ② smoke in a cabin | **built** — `CloudRoom` (`Terrain/CloudRooms.cs`): a cloud whose point is in a ROOFED room of a frame obscures only lines through that room (`CloudTable`, derived on every node, no new wire); its owner puts it `Aboard` (`AreaEffectCloudSystem`), `CarrySystem` moves it, no wind inside. An open deck / well: an ordinary cloud |
| ③ the hull occludes sound | already so: the sound trace reads the frames' pieces (rail) |
| ④ a burst under a deck reaches riders through the floor | already so: the fire query crosses the floor slab, and the burst is outside the layout's box (rail) |

⚠ Not modelled: smoke LEAKING out of an open door or hole (lines through the opening see into the smoke; none spreads outside); the thrown canister itself is not
carried (it lies in the world; the cloud leaves it with the vessel). A fire volume (`burns`) inside a frame: not measured.
✅ Rails `FrameReaderTests.CE3768_…` (three); scenario `nv-ship-smoke`.

### 5m AS BUILT — CE-5121, the LCT car ferry's deck and bow ramp *(zones `2026-12-25`; [NOTE unreal-ig](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md) — the note lives on the unreal-ig branch)*

| item | built | rail |
|---|---|---|
| the deck | `assets/buildings/lct-cardeck.building.json` — floor z +0.85, x −30 … +23.62, ±3.8 lane, stern wall and two side walls (hull, merged), roof aft of x +3.4 (3.3 m headroom) | `FrameReaderTests.CE11133_…` |
| the ramp | `Gen.Openings` hinge (23.62, 0, 0.84), 9.75 × 7.6, **`DownDegrees` 105** (from vertical = the note's 15° below level); C-5 stops the lip on the sand | `NedTkbBuilderCombatTests.CE5121_TheCarFerrysDeckAndRamp` |
| drive-off | the same machinery as the LCM (CE-3753), no new code | `nv-ferry-jeep-drives-off` ✅ |
| not built | the closed ramp's rake (CE-5122) · ~~driving ON~~ ⇒ **built, §5n (CE-5123)** · the side walkways at z +4.55 | — |

**Cinderella's stern ramp and garage — CE-5112 (zones `2026-12-25`, the note's §②, HrotUnreal `c5bbc5e`):**

| item | built | rail |
|---|---|---|
| the garage | `assets/buildings/cinderella-garage.building.json` — floor z +2.13, x −90.70 … +40, ±13, 8.86 m high; side walls and forward bulkhead (hull, merged); stern open; 10 passenger seats aft (x −80 … −72, y ±6.9) | `FrameReaderTests.CE11133_…` |
| the ramp | hinge (−90.70, 0, 2.13), 9.12 × 19.3, `FacingDegrees` 180, **`DownDegrees` 91** (from vertical: 0.8° below level) ⇒ the lip at (−99.82, 0, +1.97), on the 2 m quay. The IG's 95° would put it under that quay; the door cuts the stern lip past 97.7° | `NedTkbBuilderCombatTests.CE5112_…` |
| on foot | a man walks from the quay up onto the garage floor, and off it down to the quay | `FrameReaderTests.CE5112_AManWalksThroughCinderellasSternRamp` (red-proved) |
| in use | she berths stern-first, men and a jeep board over the ramp (ship, CE-5132): [Open_Sea_Navigation §7 OS-R5a](DESIGN_Open_Sea_Navigation.md); `os-carrier-loads` ✅. Not built: closed it is drawn vertical (CE-5122) | — |

**The Damen LSV's main deck — CE-19040 (acro `2026-12-25`, [their note](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Damen_LSV.md)):** type 163, `assets/buildings/damen-lsv-deck.building.json`, z +3.7, x −4 … +18, ±5.1, a 1.0 m rail, men walk on it. The cranes, the davit boats, the deck block and the davit post stand on it as [unreal-ig measured them](../../blueprints/batches/NOTE_UnrealIg_To_Acro_Lsv_Deck_And_Gangway.md). ⚠ Not in it: the forecastle, the low aft deck.

### ⛔ HISTORY — the first slice plan (superseded by the items above)

| slice | was |
|---|---|
| A | CE-3746 · B1 → CE-3747 · B2 → CE-3748 · B3 → CE-3749 · B4 → CE-3750 · B4′ → CE-3751 · B5 → CE-3753 · B6 → CE-3754 + CE-3755 |

### 5n AS BUILT — CE-5123, a vehicle DRIVES ONTO a deck *(ship `2026-12-25`; the reverse of §5g; [HANDOFF](../../blueprints/batches/HANDOFF_Zones_To_Ship_Vehicle_Drive_On.md))*

**INVENTORY** *(graph on the merge `2d71e1b830`: `search_graph` name `.*(Ramp|DeckNodes|WalkAboard|DriveOn|MoveAboard).*` total 176, first 60 read; `.*(Deck|Aboard|Embark).*` Class total 60, all read; plus grep; index coverage cannot be checked through the CLI)* — what already goes aboard over a ramp: `DeckNodes` (CE-3738, men: to the ramp's foot, ask it down, wait, walk up in the craft's frame, ask it up) ·
`LocomotionMoveTo.WalkAboard` + `MoveAboardExecutor` + `PathfindingSolverSystem.SolveInFrame` (CE-16000, a goal in a vehicle's frame) · `VehicleOpeningsSystem` (the ramp's one arbiter) · `MarkAboard` / `CarrySystem` (hulls too). Outbound only: `RampLeg` (men), the bank splice (CE-3753).

```mermaid
classDiagram
  class MoveToLocation { <<existing>> target, on : the ship - its frame }
  class DeckNodes { <<existing, men>> Stand, +DriveOn - a vehicle }
  class LocomotionMoveTo { <<existing>> Issue - to the approach, WalkAboard - in the frame }
  class PathfindingSolverSystem { <<existing>> SolveInFrame - straight for a vehicle, +BoardingWater - the leg over the wash }
  class VehicleOpeningsSystem { <<existing, the ramp's arbiter>> +reach - the ramp's length and the wash }
  class MarkAboard { <<existing>> a hull on a frame's floor }
  class CarrySystem { <<existing>> }
  MoveToLocation --> DeckNodes : on a ship with a ramp, the mover a vehicle not aboard
  DeckNodes --> LocomotionMoveTo
  DeckNodes --> VehicleOpeningsSystem : Lower, Raise (OpeningRequestEvent)
  LocomotionMoveTo --> PathfindingSolverSystem
  PathfindingSolverSystem --> MarkAboard : up the ramp
  MarkAboard --> CarrySystem : a body that did not move itself keeps its place
```
*What it shows that prose hid: no new class, no new wire field and no second planner — drive-on is a second method beside the men's, over the same four pieces.*

```mermaid
sequenceDiagram
  participant B as the jeep's brain - MoveToLocation on the ferry
  participant G as the ground planner
  participant O as the ramp's arbiter
  participant K as the jeep's hull on the frame
  B->>G: to the far point, on the ramp's axis (skipped when already in line)
  B->>G: to the near point, clear of the ramp's swing
  B->>O: lower the ramp
  Note over B: stands until it is down
  B->>K: to the deck place, in the ferry's frame (straight up the ramp)
  K->>K: MarkAboard on the ramp, carried from there
  B->>O: raise the ramp (refused while anything is on it)
```

```mermaid
graph TD
  subgraph CGF["brain node, each brain tick"]
    ML["MoveToLocation"] --> DN["DeckNodes.DriveOn"]
  end
  subgraph SIM["SimHost, each tick"]
    BR["NavigationIntentBridge"] --> PS["PathfindingSolver"]
    VO["VehicleOpeningsSystem"]
    CK["CarKinematics - the climb, MarkAboard"] --> CS["CarrySystem"]
  end
  DN --> BR
  DN --> VO
  PS --> CK
```
*Caption: no new system is scheduled; every box already runs each tick.*

| decision | why | rejected |
|---|---|---|
| **the order is `MoveToLocation` with `on` = the ship**, the target in the ship's frame | the place stays right while the ship swings or sails; a height is part of it | a plain world point on the deck: `MoveToLocation` drops its height (it lands on the sea bed under the ship), and it goes stale when the ship moves |
| **the brain stages it** (approach → ramp → up), as the men's `DeckNodes` does | the ramp must be ASKED down and waited for, which only a behaviour does; the ground leg is an ordinary plan to a point on the beach | an END half in the planner, mirroring CE-3753's splice: the planner's snapshot has no TKB, so it cannot see the ramp (CE-3620), and it could not wait |
| **on the ramp's axis first**, then straight up | a hull cannot sidestep onto a 7.6 m ramp; a car needs its turn radius to come into line | steering for the ramp from anywhere (it meets the side of the slab) |
| **the near point is clear of the ramp's swing** by half the vehicle + 1.5 m, **and on dry ground** (3 m of it behind) | a ramp must not come down on the vehicle that waits for it; a vehicle's plan never ends in water, and a beached craft's ramp comes down in the wash | the men's 0.35 m |
| **the line-up is 3.5 turn radii long** (≥ 14 m) | 📐 with 14 m the HMMWV stood 3.5 m beside the line, and could not turn away from the water | a fixed length |
| **the leg aboard is marked Water** where it crosses a water polygon | 📐 without it the jeep stood at the water's edge before the lowered ramp (the CE-3848 entry rule). The fording depth still limits it: a car ferry beached too far out is refused | dropping the entry rule for a boarding vehicle |
| **a place off the ramp's line is reached in two moves**: in through the middle of the bow, then to it | a straight line to it crosses a corner of the side wall | — |

**Measured** (`nv-ferry-jeep-drives-on`, HMMWV, 4 m/s): on the ramp's line at 20 s, ramp down at 30 s, `Aboard` on the ramp at 33.5 s, at its place at 41 s, 0.5 m short of the point; the hull reads the ramp as its floor going UP (z −0.15 → 0.44 → 0.85) — the handoff's open question, no change needed. While the ferry backs off, turns and sails 300 m, its place on the deck does not change at all. 📐 Before, it crept 7 cm aft in one voyage: `AboardMarking` read a parked body's place back from its rounded world position every tick; a body that did not move itself now keeps its place (men and aircraft too — the one marker).

| rail | red-proved by |
|---|---|
| `EmbarkNodesTests.CE5123_AJeep_LinesUp_WaitsForTheRamp_AndDrivesAboard` | the drive-on branch off · the wait for the ramp dropped · the turn-in through the bow dropped |
| `VehicleOpeningsTests.CE5123_ARamp_IsAskedDown_FromClearOfItsSwing_NotFromAfar` | the wash out of the reach |
| `PathfindingSolverSystemTests.CE5123_AVehiclesLegAboard_OverTheWash_IsMarkedWater` · `CE16000_…` (a vehicle goes straight on a deck) | the mark dropped · the person test dropped |
| `FrameReaderTests.CE5123_AParkedJeep_KeepsItsSpot_OnATurningShip` | the marker always re-reads the place (2.7 mm in the rail) |
| scenarios `nv-ferry-jeep-drives-on` · `nv-ferry-jeep-round-trip` | — |

⭐ **The terrain is `beach-yard`** (`scripts/gen-naval-yards.py`, 400 × 560 m, one sloping beach): its navmesh loads in 1–4 s where `coast` takes 24–62 s. Use it for boat and ferry work that needs only a beach. The times above were measured on `coast`; on `beach-yard` the jeep is at its place at 39 s.

⭐ **Men on foot go first** (CE-16032, `2026-12-26`): in line, the vehicle stands off while a man is on the ramp or on its line in front of it (`DeckNodes.MenInTheLane`, over the men's per-frame grid the under-fire code already keeps); after a leg that ended blocked it goes round again. Both share one budget of 3 minutes, so a bystander does not hold it for ever. 📐 Before, it drove in among four marines at the ramp's foot, avoidance bent it off the line, and it gave up on the quay. Proof: `os-carrier-loads` (all ordered at once), rail `EmbarkNodesTests.CE5123_…`.

⚠ **Not covered:** a vehicle drives straight on a deck (the template's mesh is a man's), so it does not go round a vehicle already parked there; and a plain world point on a deck is still not a drive-on order — `on` names the ship.

### 5o AS BUILT — CE-3763, the carry meets the world *(backend `2026-12-26`; ② decided by the user, R-4446)*

**INVENTORY** (graph `search_graph` Class `.*(Aboard|Carry|Carried|Rider|RidesWith).*` → 24 incl. `CarrySystem`, `Aboard`, `AboardMarking`;
`.*(Stagger|Knock|Stumble|FallOff|KnockedDown).*` → **0**; `.*(InheritVelocity|FrameVelocity|LeaveFrame|StepOff|JumpOff|Disembark).*` → 9, none a carry; + grep):
`CarrySystem.Place` (`Terrain/CarrySystem.cs:215`, a man = frame × `Aboard.Local`, upright) · `CarrySystem.GoesOverTheRail` (CE-16001, a man down at a low rail goes over) ·
`AboardMarking.Mark` (on / off a frame's floor) · `VehicleState.Accel` (longitudinal, written by `BicycleModel` / `HumanGait` — ⛔ not by the naval mover) ·
`TerrainWorld.SegmentBlocked` (world solids) · the knock-down path `DamageAssessedEvent { Effect = Impact | Push }` → `HealthApplicationSystem` → `Effects.Apply`
(`EffectState.KnockedDownUntil`), as `FrameContacts.Crush`, `VehicleImpactSystem`, `Melee` publish it. ⇒ ⭐ **nothing new owns a knock-down: the carry PUBLISHES one.**

```mermaid
classDiagram
    class CarrySystem { existing: Place(), GoesOverTheRail() }
    class RiderJolts { NEW static: Check(repo, world, man, frame, standing) bool ; HardStopMs2 4 ; HeadClearM 1.75 }
    class DamageAssessedEvent { existing: HitEntity, Effect, EffectSeconds, Source }
    class HealthApplicationSystem { existing: the man's Health owner applies it }
    class VehicleState { existing: Accel }
    class TerrainWorld { existing: SegmentBlocked(from, to) }
    CarrySystem --> RiderJolts : after Place, a STANDING rider
    RiderJolts --> VehicleState : the frame's Accel
    RiderJolts --> TerrainWorld : chest to head
    RiderJolts --> DamageAssessedEvent : publishes a knock-down
    HealthApplicationSystem --> DamageAssessedEvent : applies
```
*What the picture shows that prose hid: the jolt adds NO owner — it is one more publisher on the existing knock-down path, so a rider's Health owner (any node) applies it.*

```mermaid
sequenceDiagram
    participant Mover as BicycleModel (the bus)
    participant Carry as CarrySystem
    participant Jolt as RiderJolts
    participant Bus as event bus
    participant HA as HealthApplicationSystem (his owner)
    Mover->>Mover: VehicleState.Accel = -6 m/s² (a hard stop)
    Carry->>Carry: Place(man) on the bus
    Carry->>Jolt: Check(man, bus)
    Jolt->>Jolt: standing and Accel ≤ -4, or chest→head blocked (a bridge)
    Jolt->>Bus: DamageAssessedEvent Push (stop) / Impact (bridge)
    Bus->>HA: next frame
    HA->>HA: EffectState.KnockedDownUntil = now + 1.5 s
    Note over Carry: next frame a man down at a low rail over water goes over it (CE-16001, unchanged)
```

| rule | ⭐ lean (TAKEN — say if any should change) | why |
|---|---|---|
| ③ a hard stop | a STANDING rider of a frame whose `Accel ≤ −4 m/s²` (0.4 g — hard braking; ordinary braking is ~2–3) is knocked down (`Push`, no damage, 1.5 s); crouched at −8; lying / seated never | 📐 the knock-down already stops his moving and firing (`Effects.IsDown`); ⚠ boats carry no `Accel` — not covered until the naval mover writes it |
| ① a low bridge | a STANDING rider whose chest → head (1.0 → 1.75 m over his feet) is blocked by a WORLD solid is struck (`Impact`, a small damage, 1.5 s down) — down, he lies on the deck under it; ⛔ never carried through standing | 📐 `SegmentBlocked` without frames (his own frame is not the bridge). ⚠ Thrown OFF the roof is not built: lying on the deck clears the bridge, which is what "never through it" asks |
| once | a man already down is not jolted again (`Effects.IsKnockedDown`) | no repeat per frame without a second state |
| ② leaving keeps the speed | ✅ **BUILT** (user R-4446, the four leans): `FramePose.Velocity` (filled in `FramePoses.Fill` from the frame's `SimVelocity`; the cache keyed on it) · `AboardMarking.KeepTheSpeed` adds `FrameMomentum { Velocity, Until }` (id 243, `NoScenario`) WITH its value to a PERSON leaving a frame faster than 0.5 m/s · `CarKinematicsSystem.Drift` adds it to `pos2D` at the top of `FinishMove` (before his ground), fading over 1 s, cut by `SegmentBlocked` at his waist and, for a manual man, by the walkable mesh · above 3 m/s a follow-up (`BatchContext.Later`) publishes the ordinary knock-down | ⭐ not `HumanGait`: `FinishMove` is the one finisher every walker step passes through |

**As built** (① ③, exactly as the diagrams): `Terrain/RiderJolts.cs`, called from `CarrySystem.Place` for an upright body it placed. **Rails** (`CarrySystemTests`, red-proved: the call removed ⇒ both red; the bridge test removed ⇒ ① red): `CE3763_AHardStop_KnocksAStandingRiderDown_NotOnOrdinaryBraking_ACrouchedOneOnlyHarder` (−2 nothing · −6 the standing man, `Push`, once · −9 the crouched one · never the lying one) · `CE3763_ALowBridge_StrikesAStandingRider_ACrouchedOrLyingOnePassesUnder` (a slab at 2.2 m, his head at 2.4: struck once at its edge, `Impact` 5 %). ② rails: `CE3763_APersonSteppingOffAMovingFrame_KeepsItsSpeed` (5 / 2 / 0.3 m/s, a person / a vehicle; red-proved: the hand-off removed) · `CE3763_TheKeptSpeed_CarriesHimAbout2p5m_AndAWallStopsIt` (red-proved: the drift removed). ⏳ **Not built:** the scenario `bus-roof-bridge` (it needs a bus roof a man can stand on).

### 5p AS BUILT — CE-6708, an EDITOR move or turn takes the deck with it *(ui `2026-12-30`; user: *"the jeep is NOT carried by the ferry, if i move the ferry, jeep stays - fake, wrong"*; [NOTE unreal-ig](../../blueprints/batches/NOTE_UnrealIg_To_Ui_Editor_Move_Carries_The_Deck.md))*

```mermaid
classDiagram
  class EntityDragGizmo { <<existing>> }
  class EntityRotatorGizmo { <<existing>> }
  class GroupTransform { <<existing, widened>> one gesture, one undo step; a rider takes its carrier's move and turn }
  class DeckRiders { <<NEW editor>> what stands on a moved deck, down the chain }
  class TerrainWorld { <<existing>> FloorFrameAt - the play-time rule }
  class FramePoses { <<existing>> }
  EntityDragGizmo --> GroupTransform
  EntityRotatorGizmo --> GroupTransform
  GroupTransform --> DeckRiders
  DeckRiders --> TerrainWorld
  DeckRiders --> FramePoses
```

*The editor adds no second rule: the gizmos already went through `GroupTransform` for squads and station posts (CE-4977, CE-6695), and the riders are found by play's floor test.*

| what | as built |
|---|---|
| who is carried | every entity with a TKB type whose position is on a moved vehicle's deck floor (or its lowered ramp): `FloorFrameAt` with `AboardFloorTolerance` (5 cm), the body as `Asker`; chained (a man on a jeep's deck on a ferry). `Aboard` is not read — nothing writes it while editing |
| move / turn | the rider keeps its place and heading on the deck; one undo step with the carrier. A rider dragged by itself moves alone |
| rotator UI | one vehicle with riders stays the one-unit tool (`ChosenCount`); the group ring and Tab show only for several chosen units |
| rails | `GroupTransformTests.CE6708_DraggingAVehicleWithADeck_…` · `CE6708_TurningAVehicleWithADeck_…` (both red with the riders not added; the turn also with a zero swing) |
| walked | editor, `nv-ferry-jeep-drives-off`: ferry dragged, undone, turned, saved, reloaded — jeep, its crew and weapon, and five troopers stayed at their places |

⚠ **Not covered:** a position or heading typed in a panel field, and deleting a vehicle, do not take the deck.

### 5q AS BUILT — CE-13394 · CE-15028 · CE-3794, a ramp and those on their way OVER it, off or on *(ship `2026-12-31`; coordinator's go-ahead `2026-12-31`)*

🔒 **The cause of the jam, from the recording:** 📐 `nv-landing-craft-jeep` — the ramp was lowered at 2.2 s for the seated trooper, idled, and **started CLOSING at 20.197 s**, while four men ordered
ashore at 18 s were still 3 to 7 m from it on the deck. "In use" meant a seat changing hands or a body standing ON the ramp; nobody was on it yet. At 23 to 25 s two men met it rising
(both at y 697.54 — **the ramp's hinge line**) and gave up; two slipped past BESIDE it (x 301.8 to 302.0, the ramp's edge being x 301.7). ⛔ **Not the width:** the ramp is 3.4 m wide, the two stood 0.6 m
apart; ⛔ not each other; ⛔ so no single file was built. (The search before it is in the HISTORY at the end of this file.)

```mermaid
sequenceDiagram
    participant B as the man's brain (MoveToLocation)
    participant W as RampTraffic (the one rule)
    participant A as VehicleOpeningsSystem (the arbiter)
    B->>W: Off(self, goal) - on a deck, the goal off it, the ramp usable?
    W-->>B: yes, and the ramp is up
    B->>A: OpeningRequest LowerToPass
    Note over B: he waits where he stands
    A-->>B: progress 1
    B->>B: the move starts
    loop the ramp idle past its time
        A->>W: Anyone aboard on his way off?
        W-->>A: yes - it stays down, the idle time starts again
    end
    A->>A: nobody - it comes up by itself
```
*Caption:* what the picture shows that prose hid — the same rule is asked at BOTH ends: by the one who wants to leave (is there a ramp to wait for?) and by the ramp (is anyone still coming?).

| decision | reason |
|---|---|
| ⭐ `RampTraffic` holds the rule; `Off` and `On` for the brain, `Anyone` for the arbiter | one rule, so the two can never disagree about who is leaving |
| ⭐ "on his way" = his move not ended, and he is `Aboard` with a goal outside the vehicle's body, or outside with a goal in THIS vehicle's frame | a man walking about the deck, and one who arrived or gave up, hold nothing |
| ⭐ only where a ramp is a way off: the vehicle stands (< 0.15 m/s over the ground; 📐 `nv-man-overboard`'s craft creeps at 0.4), not in the air, an open-sea hull at its berth, the ramp's foot in at most 1.2 m of water | else he goes as before (over the side, a swim) |
| ⭐ `OpeningVerb.LowerToPass`: as `Lower`, but not held | `Lower` stays down until somebody raises it; nobody is left aboard to do that |
| ⭐ a `Raise` is refused too while someone is leaving | the same as with a man ON it |
| ⭐ CE-3794: a MAN ordered to a place on a vehicle whose ramp is up walks to his own spot at its foot, asks it down, waits, goes up (`DeckNodes.WaitsForTheRampOn`) | from 25 m off he cannot ask (the arbiter takes a request within 3 m); a vehicle does the same since CE-5123 |
| ⭐ the spots lie at least 0.7 m inside the ramp's edges, in rows, and he steps back into that lane before he goes up | 📐 `mb-c130-board-ramp-up`, first build: a man waiting 0.15 m inside the edge was nudged and walked in UNDER the ramp |
| ⭐ CE-16043: a man, on foot or swimming, ordered to a SEAT of a small vessel with a ramp that lies still boards over it (`OverABoatsRamp`), as at a deep ship's berth (CE-5132) | 📐 `nv-board-and-stand`: since CE-16039 (board a vessel at her side, a SWIMMER's rule) five men on the sand before her bow waded to a point abeam and none got aboard; `tut-81-swimmers`: three swimmers were sent to the landing craft's 1.6 m gunwale (free seats; with none free they took the ramp, `nv-board-from-deep-water`) |
| ⚠ a goal in a vehicle's frame is LOCAL: read through `NavigationDestination.Of`, never as a map point | 📐 read as one, a stroll about the deck held the ramp down |
| ⏳ `FollowRoute` off a deck does not ask the ramp down (it is held for one already going) | no scenario shows it |

Rails: `VehicleOpeningsTests.CE13394_ARampStaysDown_ForAManOnHisWayOff_AndComesUpBehindHim`. Scenarios: `nv-landing-craft-jeep`, `nv-ferry-jeep-drives-off`, ⭐ `nv-ferry-ramp-up-drives-off` (nobody lowers it first; `beach-yard`) · ⭐ `mb-c130-board-ramp-up` (no loadmaster).

## 7. Independent review — findings and corrections *(`2026-12-21`, user: "run independent review to find gaps and flaws")*

Two reviewers, fresh, given the files not the conclusions: ① gaps and flaws of the design, ② every code claim re-verified. ✅ The verifier CONFIRMED every
load-bearing claim of §2 (a)–(l); four were PARTLY (corrected below). Spot-checked by the author: `FramedBuildings.cs:251` (the box from the template's pieces
only), `HealthApplicationSystem.cs:141-146` (a Catastrophic zone past its threshold already ends the body), `BodyPartComponents.cs:19` (16 parts),
`BodyParts.cs:11` (no naval plan), `MineTriggerSystem.cs:230` (only seats exempt), `CarKinematicsSystem.cs:1315` (the floor-vs-deck test), `PhysicsComponents.cs:20-36`
(a collider is a cylinder only).

### 7.1 Corrections — these OVERRIDE §3

| # | was | ⭐ now | why (the failure it prevents) |
|---|---|---|---|
| **C-1** H-2 | "rides with" = seated OR standing aboard, incl. two men standing in one frame | ⭐ **a rider rides with his CARRIER (the frame he stands in, the vehicle his seat is in) and his SEAT-MATES only; two men standing in one frame are ordinary bodies to each other** (friendly fire held by the ordinary friendly-on-the-line rule; a jeep and the infantry in one well avoid / can crush each other) | ⛔ else an enemy boarding party / a hijacker in a bus is untouchable and invisible to the defenders. ⭐ AND ONE helper replacing the copies: `LineOfFire.RidesWith`, `LosStrategies.RideGroups`, `FlameJets.RidesOn`, + the sites the first sweep missed — `RaycastSolverSystem.cs:238`, `DroneImpactSystem.cs:108`, `MineTriggerSystem.cs:230` (a man standing on a truck bed over a minefield would set off AP mines), `VehicleImpactSystem.cs:104`, avoidance `CarKinematicsSystem.cs:1802`; it resolves to the ROOT frame (a man in a jeep in the LCM rides with both) |
| **C-2** H-3 / H-11 | the collider skipped only for a round that crossed a SHELL piece; a boat gets a box collider | ⭐ **a type with a layout has NO collider for rounds, sight, fragments and drones — the layout is its only geometry for them**; the collider stays for movement / avoidance only. ⛔ `PhysicsCollider` cannot be a box (`PhysicsComponents.cs:20-36`, a cylinder) — H-11 is DROPPED; its height falls back to `BodyGeometryDto.Height` as `VehicleKinematicsTkbTranslator.cs:64-65` already does | ⛔ else a round through an open window / into the open well meets the collider: the vehicle is hit and the men behind the window can never be hit or seen |
| **C-3** precedent | "no hybrid exists" (§2 INVENTORY) | ⭐ **the STATIC OBSTACLE is the hybrid precedent** (a parked car, a laid bridge): its prisms are terrain, its collider skipped for rounds (`RaycastSolverSystem.cs:242`), a crossing names its entity by LABEL (`TerrainObstacles.IndexOfLabel`, `TerrainPenetration.cs:61/69`), its Health takes blasts (`ObstacleDamage`, `AreaEffectSystem.cs:322-346`), its decks drop when it dies (`DeckTable`), `DrawnByEntity` from the same bake ⇒ H-3 FOLLOWS IT: the frame crossing names its vehicle the same way; ⭐ its deck RAMPS at an authored slope (`StaticObstacles.DeckOf`) are the geometry H-7's ramp reuses | ⛔ else a second "crossing → entity" mechanism (ruling 9) |
| **C-4** H-7 | "one derived piece per query" | ⭐ the frame's WORLD BOX grows by the ramp's swept envelope (`FramedBuildings.cs:251` builds it from the template only — a lowered ramp's outer half is outside it and every reader skips it: a man on it falls through); the piece is served by EVERY frame reader — `ConsiderFrames`, `FloorFrameAt`, `NearAFrame`, `FramesBlock`, `AddFrameCrossings`, `CrossesClosedBarrier`, `HullClearance.StepBarrier` — listed in CE-3749's rails | ⛔ else the ramp works in a rail on its inner half only |
| **C-5** H-7 | a rigid slab turned to its full angle | ⭐ **the ramp stops at ground contact** (its lip rests on the bed / sand: angle = min(down°, the contact angle), asked of the muscle's world); **it does not close while anything stands on it** (the doorway-clear rule underground §7.5 lacks — built here for the ramp) | ⛔ else its foot is under the sand or in the air on a sloping beach, and a closing ramp traps a man or a jeep inside a wall |
| **C-6** H-8 | the Brain waits until progress 1, then sends the disembark | ⭐ **the man is held on the node that MOVES him** (the walker / the dismount on the Muscle reads the replicated `VehicleOpenings` + sim time — the same `Progress` rule); a split-cluster rail | ⛔ the Brain's "down" can reach the Muscle before its ramp is down (replication delay) — he walks into a wall |
| **C-7** H-3 strength | pieces cached per (template, type) | ⭐ the type's face armour rides on the FRAME POSE (filled with the pose, once per tick, from the type); `AddFrameCrossings` sets a shell crossing's resistance from it — ⛔ no per-type copy of the local world, no lookup per query | the cache is keyed per (folder, template) (`FramedBuildings.cs:85`) |
| **C-8** H-4 | depth measured from what he stands on | ⭐ REUSE CE-4695's test — on a floor = `z ≤ ground + OnFloorTolerance` and not in a volume (`CarKinematicsSystem.cs:1315`) — for BOTH `Swim.Deep` and `Swim.Wading` (`Swim.cs:30-37`) | ⚠ inferred: the same defect drops a man on a STATIC bridge deck over deep water into it — a rail first (CE-3767) |
| **C-9** CE-3752 | the magazine zone blows at a threshold — first "a part in TWO zones" | ⭐ **STAGES within ONE zone** (user `2026-12-21`: *"go with stages"*): a zone keeps one owner per part and gains `stages: [{effect, at}, …]` (rising), e.g. Turret `[{Firepower, 160}, {Catastrophic, 200}]`; `effect` / `woundedAt` stay as the one-stage shorthand; `Wounds.Has` loops a zone's stages. Already expressible the other way — a part listed in two zones (zones are part masks, `BodyZones.cs:21-28`; effects judged per zone, `Wounds.cs:22-36`) — ⛔ REJECTED: five readers take the FIRST zone listing a part (armour / multiplier `DamageCalculationSystem.cs:101`, `AreaEffectSystem.cs:413-419`; the destroyed look `VehicleLook.cs:202-209`; the report `CombatReport.cs:145`) ⇒ an order mistake silently moves armour and the look; displays never show the second zone; `ammoStowage` and a Magazine zone would be two sources. ⭐ So: the loader REFUSES armour / multiplier on a zone that is not a part's first (overlap stays effect-only and explicit); every `ammoStowage` part's zone must end in a `Catastrophic` stage (a rail) — one source for "ammunition here" | staged consequences on one part (a turret: firepower, then the brew-up; an engine: mobility, then fire; a ship's engine room: propulsion, then flooding) with no ordering ambiguity |
| **C-10** §3d | profiles + kits for the LCM and the bus | ⭐ + a NAVAL body plan (`BodyPlan` has none) and the PART CAP (`PartDamage.MaxParts = 16`, replicated) decided before a ship (CE-3764) — ✅ **DECIDED `2026-12-23` (backend, CE-3764): KEEP 16.** 📐 the small ship's kit names 15 parts (ui, CE-6579), the CB90's `PatrolCraft` profile fewer (CE-3790, its Magazine part 7) — both fit; `PartDamage` is replicated AND recorded, so a bigger cap changes its wire and recording layout for a ship nobody has. A larger ship groups its compartments into ≤ 16 zones (a zone is a damage part, not a room). Revisit only with a vessel whose zones measurably exceed it | a ship's compartments exceed 16 parts |
| **C-11** S14 | `Aboard.Frame` not patched on load | PARTLY: scenario load remaps every `EntityRef` field (`ScenarioEntityWalk.Apply`); ⏳ whether saves and replication CARRY `Aboard` is C7's (CE-3611) | — |
| **C-12** breaches | only detonations breach | PARTLY: rams, blades and pushes too (`BreachCause`, `ContactBreach.cs:162,459`); an impact round gets at most the 2.0 × 1.6 m row (rows filtered by fuze) | a bus rammed by a truck breaches by the same rule |

### 7.2 Contradictions to close *(when the first item touching each lands)*

| | fix |
|---|---|
| NV-11, Water_And_Boats §7's sequence ("a door and a link"), R-4426 still say "door + ramp link" | amend all three to "the ramp is the opening with a shape" (D-1); `known-conflict` lines updated |
| NV-2: a ship's side LADDER "in the ship's frame" is a baked link too — the same impossibility (R11) | ⭐ a ladder on a moving frame = a CROSSING toward a moving target — exactly CE-3737's OverSide step retargeted each tick (`CarrySystem.cs:118-135`) |
| underground §7.8 / §8: a moving building's parts are SENT and drawn under the actor; H-13: never | ⭐ for a VEHICLE whose model draws everything: never sent; a layout with drawn interiors (a ship's cabins) is §8's case — both stated, per template |
| underground §7.12 (cover aboard, CE-3627); `VehicleCover` ranks a 2 mm bus side as cover though rifles pierce it | CE-3748 reads cover aboard from the layout's pieces; `VehicleCover` for a layout type asks the pieces' resistance |
| `nv-landing-craft-beach` is defined twice (Water_And_Boats §8: squad + jeep + Beached; here: 11 seated) | here it is **`nv-landing-craft-seated`**; the §8 one is built by CE-3753 |
| related-designs: hit-location, Entity_Interactions, vehicle-appearance lack the back-link | added with this commit (hit-location here) and on the first touch there |

### 7.3 Scenario rows corrected

| row | ⛔ problem | ⭐ now |
|---|---|---|
| "never more than 3 m from the craft / bus" (`nv-deck-ride`, `bus-ride`) | `near` measures to the ORIGIN — a man correctly at the end of a 16 m craft is 7 m off | `field Aboard` (frame == the craft) via the C8 grammar's `aboard` cue (CE-3612) |
| "the craft stops within 80 m" | outcome, not the feature | `field` HullState Beached (⚠ HullState is not built — `NavigationPhase.Aground` today) |
| "Health falls … only once per round" | not machine-checkable | a RAIL (CE-3750 ①), not a scenario row |
| "an enemy is hit before 180 s" · "never destroyed by the FIRST hit alone" · "near within 5 m before 240 s" | outcome / timing (R-3130) | kept only as F rows of the feature they prove; the realism rows are the R ones; "not by the first hit" becomes a rail of CE-3752 |
| "never a crouched man hit while the gunwale is between" | needs a geometry qualifier | ⚠ marked; else a rail |
| every scenario needing `aboard` / "inside a frame's solid" | no item depended on the grammar | CE-3612 (C8) and CE-3610 (C6) added as needs where used |
| ⭐ every B item | parallel rules unstated | its rails run under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, its scenario under `stepped-hash.py --threads 1,4,8` (CLAUDE.md) — stated once here for all |

### 7.4 New items *(tracker)*

| id | item | success conditions | scenario | needs |
|---|---|---|---|---|
| **CE-3762** | **a deck that sinks, capsizes or tilts**: `Aboard` ends when the deck is under the water or steeper than walkable — he swims / falls (NV-10's "men on deck end up swimming") | ① a sinking boat's riders swim at the surface, never ride to the bed ② a bus on its side: nobody stands on the wall | **`nv-sink-with-riders`** — a loaded LCM destroyed in 3 m: F all riders swim before 60 s · R `never` a rider under the surface | CE-3747, NV-10 CE-13096 |
| **CE-3763** | **the carry meets the world; leaving a moving frame keeps its speed**: a carried man traced against world solids (a bus roof under a low bridge: knocked down / off); a man stepping / jumping off inherits the frame's velocity; a hard stop staggers standing riders | ① a man on a bus roof under a 3 m bridge is knocked off, never passes through ② a man stepping off at 5 m/s lands moving | **`bus-roof-bridge`** — 2 men on the roof of a bus passing under a low bridge: R `never` a man inside the bridge's solid | CE-3756 |
| **CE-3764** | **a NAVAL body plan and the part cap** — decide 16 → more (replicated `PartDamage`) and the ship's / CB90's parts | ① a CB90 profile with a magazine part ② the cap decision recorded | — (rails) | — |
| **CE-3765** | **a part in TWO zones** (C-9) — Turret (Firepower) + Magazine (Catastrophic) on one part | ① a tank's turret hit past the Firepower threshold is a firepower kill; past the Magazine threshold a brew-up ② `Wounds.Has` names the zone that passed | (CE-3752's) | — |
| **CE-3766** | **ONE rides-with helper** (C-1) replacing the copies + the missed sites (raycast, drones, mines, flame, crush, avoidance) | one red-proved rail per site; a boarding enemy on the same deck is hit | (CE-3748's) | — |
| **CE-3767** | ⚠ **a man on a STATIC bridge deck over deep water swims** (inferred from S3 — measure first, a rail) | ① a man on a laid bridge over 3 m of water is dry | — | — |
| **CE-3768** | **paths, smoke, fire and sound INSIDE a moving frame**: a path to a point on a moving deck (underground E2, CE-3620 — CE-3759's walk to a door needs it); a smoke / fire volume inside a cabin moves with it; the hull occludes sound; a mine under a deck vehicle vs its riders | ① a man walks to a seat in a moving bus ② smoke in a moving bus stays in it ③ a burst under a truck reaches men on its bed only through the floor | **`bus-smoke`** — a smoke grenade inside a driving bus: R `never` the cloud outside the bus while it moves | CE-3620, CE-3747 |

⇒ amended needs: **CE-3759** needs CE-3768 (paths on a deck); **CE-3749** carries C-4 / C-5 (the box, ground contact, closing refused); **CE-3746** carries C-6;
**CE-3748** carries C-1 + C-2 (and CE-3766); **CE-3750** carries C-3 + C-7; **CE-3752** becomes data + CE-3765; **CE-3751** needs CE-3764; scenarios needing
`aboard` need **CE-3612**; anything standing in walls needs **CE-3610**; anything on a split cluster or saved needs **CE-3611**.

## 6. Decisions — ✅ APPROVED as leaned (user `2026-12-21`: *"ok … the decisions are settled"*)

| # | question | ⭐ lean | why / blast radius |
|---|---|---|---|
| D-1 | the ramp: an OPENING with a shape (H-7) — retiring "a door + a ramp link" (NV-11, R-4426) and §7.5's ramp-as-door | ✅ yes | a baked link cannot reach a moving frame (§7.4 measured); a door entity duplicates the opening that is already replicated and drawn — two states for one ramp |
| D-2 | one damage owner (H-3): the shell is the vehicle's armour; the layout's walls take no damage | ✅ yes | otherwise a round is armoured twice or lost in a wall; inner walls of a big ship wait for C5 |
| D-3 | "rides with" widened to standing aboard (H-2) | ✅ yes | touches four shared rules (fire, sight, avoidance, crush) — each gets a rail; behaviour lane informed (squads in vehicles) |
| D-4 | the layout comes from the TYPE only (H-1), never per scenario | ✅ yes | no wire, every node identical by construction; a scenario cannot give a jeep a deck |
| D-5 | slice order A → B1 → B2 → B3 → B4 → B5 | ✅ | A is small and useful alone; B2/B4 are the edge cases the user expected, each proven by rails before a scenario |

## 8. AS BUILT — a carrier's flight deck *(`2026-12-23`, backend, CE-3818; no new machinery)*

`assets/buildings/cvn65-flight-deck.building.json` on TKB 139 (`Gen.DeckLayout`), the same frame machinery as the small ship's decks. The as-built numbers for the IG are in
[NOTE_Backend_To_UnrealIg_Carrier_Deck](../../blueprints/batches/NOTE_Backend_To_UnrealIg_Carrier_Deck.md).

| point | measured |
|---|---|
| polygon footprint and floor | ✅ a template takes any simple polygon (33 points, concave); no rectangles needed |
| size | 342 × 85 m: expansion ~50 ms; frame navmesh bake ~1 s cold, 256 tiles (60 fine) on a 362 × 362 m scratch world; 40 cover points |
| edge without a rail | the floor and navmesh end at the outline; men planned by `pathsAboard` stayed on |
| island | walls only (merged, lid at +50); men detour round it (red-proved: walls removed ⇒ a man walks through where it stands) |
| ⛔ parked aircraft | does NOT ride: nothing marks an air-domain body `Aboard` (only the walk / drive step and the put-down systems do). A UH-60 on the deck stayed at its world point, in the air once the ship had left. Open: aircraft parking (CE-13150 area) |
| ⚠ ship paths | the ships' navmesh class is baked for 4 m draught and 6 m from the bank (`NavalClasses`); a carrier draws 11 m and is 43 m wide, so a planned route can ground it. Not changed |
| ⚠ not tested | collisions of small craft with the carrier's hull below the deck (the layout has no pieces there) |

Proof: scenario `demos/naval/nv-carrier-deck`; rails `FrameReaderTests.CE3818_*`, `NedTkbBuilderCombatTests.CE3818_*`.

### 8a. Born on what it rests on — a ship on the water, an aircraft on her deck *(ui, `2026-12-24`; CE-6629, found walking tutorial T19 CE-13183, R-4436; build-state: BUILT)*

⭐ **CE-15006** *(drone, `2026-12-26`, tutorial T55)*: "the highest deck under (x, y)" is only right when an OPEN deck says so — a deck template with no `roof` gets the expander's default, a flat slab over the top storey that
nobody sees, and a gun clicked onto the Damen LSV was born on it (z 8.3, not 3.7). ⇒ **every carried deck's template names its `roof`** (`"none"` for an open one).

📐 **The gap, measured live (`coast`, editor):** *Add Entity ▸ Aircraft carrier* clicked on the sea was born at **z −25 — the sea bed** (the sim floated
her to 0 on the first step, but in Edit she lay submerged); a UH-60 then clicked onto her flight deck was born at −25 too — under the sea, never
`Aboard`, left behind when she sailed. ⭐ The models author the heli at the deck's height (19.54) and pass (`nv-carrier-heli-ride`), so the sim side
is right: only the BIRTH height was wrong.

**INVENTORY** (grep `SpawnLevels`, `SpawnHeightMode`, `ResolveLevel`, `TerrainWater.LevelAt`, `FloorFrameAt`, `SurfaceZ`, `AboardMarking`; the graph
was indexing — grep only, coverage not checked): ONE birth-level place, `SpawnLevels.Apply` (`NetworkSpawning/SpawnLevelRequest.cs`), resolves
`OnLevel` from `IWorldQuery.ResolveLevel` — the STATIC terrain's surfaces only. The water level (`TerrainWater.LevelAt`, NV-6) and a moving building's
floor (`TerrainWorldQuery.SurfaceZ` with the frame table, `TerrainWorld.FloorFrameAt` — what the air step marks `Aboard` by, CE-14006) already exist.

```mermaid
sequenceDiagram
  participant AE as Add Entity (the point tool)
  participant SL as SpawnLevels.Apply (the one birth level)
  participant TQ as TerrainWorldQuery
  AE->>SL: OnLevel 0 at (x, y)
  SL->>TQ: ResolveLevel(x, y, 0) - the ground (the sea bed)
  SL->>TQ: TerrainWater.LevelAt(x, y) ⭐ - above it? the water's surface
  SL->>TQ: frames whose box holds (x, y) ⭐ - SurfaceZ(x, y, frame top), FloorFrameAt = that frame
  SL-->>AE: z = the highest of ground · water · deck (never its own frame: Asker)
  Note over SL: the air step then marks a parked aircraft Aboard (AboardMarking) - no change there
```

| ⭐ | as built |
|---|---|
| where | `SpawnLevels.RestingOn` (private), called by `Apply` for level 0 — `OnLevel` (Add Entity's default: on it) and `AboveLevel` (a height above it: an aircraft placed airborne, 30 m for a helicopter, is 30 m over the SEA or the DECK, not over the sea bed — 📐 measured: a UH-60 placed airborne over her was born at 5 m, i.e. −25 + 30); an explicit level keeps the level rule |
| water | above the ground ⇒ the water's surface: a hull floats there in Edit too; a man placed on the sea is born at its surface |
| deck | the highest frame floor whose box holds (x, y) more than a step (0.3 m) above ⇒ that deck; `TerrainWorld.Asker` = the newborn, so a ship never rests on her own deck |
| frames in Edit | the frame table is read from the world (`FramePoses.Of(world, FrameAssets)`), not the tick's `Doors.Frames` — 📐 measured live: in Edit no tick fills `Doors.Frames`, so the deck was missed until this |
| rails | `SpawnSystemTests.CE6629_OnTheGround_OverWater_IsBornOnTheWatersSurface_AndOverADeck_OnTheDeck` (both halves red-proved) |
| live `2026-12-24` (`coast`, T19) | the carrier born at z **0** (was −25); a UH-60 clicked onto her centreline born at **19.54**, her deck; a click 40 m to starboard (off her deck) stays on the water |


## ⛔ HISTORY — the search for CE-13394's cause *(superseded by §5q: every cause named below, the door, the replan flag, the watchdog, the width, is NOT it)*

### ⭐⭐ `CE-13394` — **men jam on a bow ramp: the CAUSE, measured** *(ship, `2026-12-31`)*

🔴 **The defect is not a ramp mechanism at all — it is that a blocked man NEVER REPLANS.**

| 📐 measured by live probe (`nv-landing-craft-jeep`, port 8147, t ≈ 49 s) | |
|---|---|
| **Trooper 1** | `Result: Arrived` ✅ |
| **Trooper 3** | `Result: InProgress`, `ProgressS 53.1` — still walking, nearly there |
| 🔴 **Trooper 5** | `Result: FailedBlocked`, `ProgressS 9.7`, ⭐⭐ **`ReplanCount: 0`**, stopped at `(300.7, 697.5, 0.27)` — **42 m short, still at the craft** |

⇒ 🔒 **He gave up ONCE, after 9.7 s, and never tried again.** ⚠ Terrain's note placed the stall *"on the ramp's top"*; the probe puts trooper 5 **at the craft**, so the
description is approximate — the `ReplanCount: 0` is the hard fact.

| ⛔ ruled out, each by reading the thing itself | |
|---|---|
| **`DeckApproach`** | its header says *"A HULL'S PATH"*; its `FailedBlocked` is `CE-4697`, a **tank** held by `HullClearance` |
| **`RampLeg`** | `CarKinematicsSystem` only ⇒ vehicles. For MEN a ramp is ordinary walkable surface |
| **`DeckNodes`' 180 s hold** (`:254`) | the men fail at 9–27 s, far short of `HoldS = 180`, and the troopers carry **no authored `Behavior`** ⇒ that hold is not on their path |

### ⭐⭐⭐ The fix shape — **adopt the seam that already exists**
📌 **`DoorPassageSystem` already solves this exact problem for a door**, and documents it: a **Closed** door *"HOLDS the agent (`NavState.IsBlocked`: the mover stops,
path and progress kept)"*; a **Locked** one replans *"through the shared `NavigationExecutionSystem.RequestReplan`"*, and `FailedBlocked` is only *"when the intent
allows none"*.
⇒ ⭐ **A man blocked on a ramp should HOLD while the way is momentarily blocked, and REPLAN through the same shared seam if it stays blocked** — ⛔ not terminate at
the first block, which is what `ReplanCount: 0` shows today. ⛔ **No new ramp queue is needed**; that would be a second implementation of what the door path does
(ruling 9).

⏳ **Not built** — the next step is to find which system reports the man's `FailedBlocked` and give it the door path's hold/replan, then the rail and both scenarios' F2 rows.

#### ⭐⭐⭐ `CE-13394` — **ROOT CAUSE: no man's move ever ALLOWS a replan** *(ship, `2026-12-31`)*

🔒 **It is not the ramp, and it is not naval at all.** The chain, every link measured:

| # | measured | where |
|---|---|---|
| ① | the replan gate is `allowReplan && ReplanCount < max && !timeBudgetExceeded`, where `allowReplan = (intent.Flags & (1 << FlagBitAllowReplan)) != 0` | `NavigationExecutionSystem.cs:556` |
| ② | `intent.Flags` comes straight from the caller's `MoveToParams.Flags` | `MoveToExecutor.cs:79` |
| ③ | 🔴 **a man's move sets `Flags = WithRoadUse(onSurface ? FlagDestinationOnSurface : 0, roadUse)` — bit 0 is NEVER set** | `LocomotionMoveTo.cs:142` |
| ④ | `WithRoadUse` cannot touch bit 0 — road use is bits **5–7** (`FlagMaskRoadUse 0b1110_0000`) | `NavigationConstants.cs:131-134` |
| ⑤ | ⛔ **`FlagBitAllowReplan` is READ at the gate and SET NOWHERE in production** (`grep`, whole repo, tests excluded); there is no `bool AllowReplan` wrapper either | — |

⇒ 🔒 **Every man's move forbids replanning, so `RequestReplan` — *"one implementation for the frustration watchdog and the door passage system"* — can NEVER fire for
infantry.** ⇒ a man blocked once is `FailedBlocked` **for good**, with `ReplanCount: 0`. ⭐ That is exactly the probe: trooper 5 stopped 42 m short after 9.7 s.
⇒ ⚠ **Two features are inert for men today**: the frustration watchdog, and the door passage's locked-door replan.

| ⭐ design basis | |
|---|---|
| ✅ **the flag is an OPT-IN the design intended callers to use** — `Navigation_Design_v2_0.md:901` and `:930` define bit 0 `AllowReplan` (and bit 1 `FailOnBlocked`) | ⛔ **searched the corpus: NO design says men must not replan** |
| ⇒ this is the **silent-default pattern** CLAUDE.md records: *a production caller that HAS a dependency must pass it* | the caller holds the capability and never passes it |

### ⭐⭐ Ship's lean, and why it is not a silent patch
⭐ **Set `AllowReplan` on a man's move**, bounded by the existing `DefaultMaxReplans` and `ReplanTimeBudget`. ⚠ **Blast radius: EVERY man's move in the game starts
replanning** — behaviourally significant, and it revives two dormant features at once. ⇒ ⛔ not ship's to flip silently; it goes to the coordinator with this measurement.
⭐ **The narrow alternative, if the wide one is refused:** set the flag only on the deck / ramp move path, which fixes this row alone. ⚠ Ship has **not** yet
measured WHICH path issues the troopers' move — they carry no authored `Behavior` — and that is the one missing fact for the narrow fix.

#### ⛔ `CE-13394` — **arm B as BUILT does NOT fix it** *(ship, `2026-12-31`, `a48ef4fb43`)*

📐 **Measured after the change:** both scenarios' `(F2)` still FAIL, and the probe shows the two stuck troopers at **`ReplanCount: 0`** — unchanged.
⇒ 🔒 **Their move does NOT come through the two `DeckNodes` sites that opted in.** ⛔ Ship targeted the wrong call path; the opt-in itself is sound and stays
(default `false`, so nothing else changed), but **it fixes nothing here**.

| 📐 what the second probe adds | |
|---|---|
| both stuck men sit at **`(300.6, 697.54, 0.27)` and `(301.3, 697.54, 0.27)`** — same y, side by side | ⇒ they are stuck **together, at the craft**, not strung out along a ramp |
| `Result: FailedBlocked` with `ReplanCount: 0` | ⇒ a navigation intent DID fail for them, so a move exists — ⛔ just not one of the two ship changed |
| `EmbarkNodes.Disembark` runs **`DisembarkExecutor` (action 2)**, an interaction — ⛔ not a `LocomotionMoveTo` move | ⇒ the walk to `(300, 740)` is issued by something else again |

⭐ **The one fact still missing — and it is now the whole row:** **WHICH call path issues the troopers' move.** ⭐ The cheap way to get it: the live probe's
`/entities/{id}/journal`, which records the move's `MoveSource` (`LocomotionMoveTo.Issue` stamps it; a move that bypasses `Issue` leaves it unstamped — itself the answer).

#### ⭐⭐⭐ `CE-13394` — **the REAL call path, from the journal** *(ship, `2026-12-31`)*

📐 **`/entities/1006/journal`, the whole story in five lines:**

| t | entry |
|---|---|
| 18.03 | `TaskStarted: started **MoveToLocation (Superior)**, replacing Idle` · `MoveStarted: move action 1 to (300, 740)` |
| 25.52 | `TaskEnded: **MoveToLocation ended: Failure**` |
| 25.55 | `TaskStarted: started **Idle** (Sop)` ⇒ 🔴 **and he never tries again** |

⇒ 🔒 **The troopers are moved by a SUPERIOR'S `MoveToLocation` ORDER — not by `DeckNodes`, not by `EmbarkNodes`, not by anything naval.**
⇒ ⛔ That is why arm B changed nothing, and it is the fact ship was missing all along.

### ⭐⭐ The defect has TWO levels, and both are now measured
| level | what happens | evidence |
|---|---|---|
| ⭐ **navigation** | the move can never replan — `AllowReplan` (bit 0) is set by nothing in production | `ReplanCount: 0` after 2 runs, the gate at `NavigationExecutionSystem.cs:556` |
| ⭐⭐ **the brain / task** | `MoveToLocation` ends **Failure on the first block** and the man falls back to **`Idle` for good** — ⛔ nobody re-issues the order | the journal above, t 25.52 → 25.55 |

⇒ ⭐ **The handoff's words name the second level exactly: *"never give up while it is free"*.** ⭐ The fix belongs where the order is kept — `MoveToLocation` should
hold or retry while the destination is still reachable, instead of ending `Failure` at the first `FailedBlocked`; ⭐ the navigation flag (arm A) makes the retry
cheap but does not by itself stop the task giving up.

⏳ **Next:** find `MoveToLocation`'s task and give it the retry; the two scenarios' `F2` rows are the proof.

#### ⭐⭐⭐ `CE-13394` — **the whole chain, and why ARM A is the principled fix** *(ship, `2026-12-31`)*

📐 **The exact line, which documents itself:**
```csharp
if (OwnMoveFailed(world, self, x, y)) return NodeStatus.Failure;   // ⭐ CE-3458 — fails up, never re-issues itself
```
⭐ **`CE-3458` was RIGHT**: before it, *"the move nodes re-activated on ANY channel failure, their own included … so a failed move re-issued itself every tick for
good."* ⇒ ⛔ **an UNBOUNDED brain-level retry.** Removing it was correct.

| ⭐⭐ the gap CE-3458 left, and nobody noticed | |
|---|---|
| the brain-level retry was removed **because it was unbounded** | ✅ right call |
| ⭐ a **BOUNDED** retry already exists one layer down — `DefaultMaxReplans` + `ReplanTimeBudget`, enforced at `NavigationExecutionSystem.cs:556` | ⇒ it should have covered the gap |
| 🔴 **but it is switched off for everyone**: the gate needs `AllowReplan` (bit 0) and **nothing in production sets it** | ⇒ **neither layer retries** — the man fails up to a superior who never re-issues, and goes `Idle` for good |

⇒ 🔒 **So the defect is not that `MoveToLocation` fails up — it is that the bounded retry beneath it was never turned on.** ⭐ **That makes ARM A (set `AllowReplan`
on a man's move) the PRINCIPLED fix, not a convenience**: it restores a retry that is bounded by construction, exactly where CE-3458 intended the boundary to be,
and ⛔ it cannot bring back the every-tick loop CE-3458 killed, because the bound lives in the navigation layer.
⚠ **Still the coordinator's / user's call** — it changes every man's move — but the lean is now an argument, not a preference.

#### ⛔⛔ `CE-13394` — **THREE hypotheses REFUTED by measurement** *(ship, `2026-12-31`)*

⭐ Each was built or probed and each **failed to clear `F2`**. Recorded so nobody spends the time again:

| # | hypothesis | how it died |
|---|---|---|
| ① | **the ramp / deck walk blocks them** (`DeckNodes` opting into replan — arm B) | built `a48ef4fb43`: both `F2` red, **`ReplanCount` still 0** ⇒ their move never goes through those sites |
| ② | **the bounded retry is off** (`AllowReplan` default true — arm A) | probed atomically: **`0 of 2` pass** ⇒ replanning does not get them off |
| ③ | **they start BELOW the deck** (4 troopers at `z 0.32`, floor `z +0.85`, while trooper 1 at `z 1.2` arrives) | probed (all raised to `z 1.2`): **`0 of 1` pass** ⇒ the start height is not it either |

### ⭐⭐ What IS established (all measured, all still true)
⭐ the jeep gets off and the men do not · ⭐ they are moved by **`MoveToLocation (Superior)`**, which ends **Failure** ~7.5 s in, and they go **`Idle` for good**
(journal) · ⭐ `AllowReplan` is set by nothing in production, so the frustration watchdog and the door-passage replan ARE inert for infantry — **true, and not this row's cause**.

### ⭐⭐⭐ The ONE anomaly ship has not chased — the best next lead
📐 In both probes the stuck men read **`Result: FailedBlocked`** while **`LastFailureReason: 'InProgress'`**. ⇒ ⚠ **the failure REASON was never set** — the result
says blocked but nothing recorded what blocked it. ⭐ That inconsistency is where ship would look next: find who writes `Result = FailedBlocked` without a reason,
and the real blocker falls out of it. ⛔ Ship has NOT done this.

#### ⭐⭐⭐ `CE-13394` — **THE CAUSE: the men are stopped by a DOOR they cannot pass** *(ship, `2026-12-31`)*

🔒 **`FailBlocked` has exactly TWO callers**, and one is `DoorPassageSystem.CannotPass` (`:301`):
```csharp
if (NavigationExecutionSystem.CanReplan(...)) { RequestReplan(...); DoorReplans++; }
else NavigationExecutionSystem.FailBlocked(repo, e, in intent, ref status);   // ← our men
```
⇒ ⭐ and this design's own `known-conflict` line already said it: **`DESIGN_Buried_Buildings_And_Moving_Rooms.md` §7.5 makes a frame's ramp a DOOR (C5).**

### ⭐⭐ It explains EVERY observation, including the three refutations
| observation | explained by |
|---|---|
| `Result: FailedBlocked` but **`LastFailureReason` never set** | ⭐ `FailBlocked` writes the result and **no reason** — the anomaly ship spotted is the signature of this exact function |
| **`ReplanCount: 0`** | `CanReplan` is false (`AllowReplan` unset) ⇒ the `else` arm fires immediately |
| ⛔ **arm A did not fix it** | with replanning ON the door path would replan — ⚠ but **the ramp is the ONLY way off the craft**, so no new path avoids the door |
| ⛔ **arm B did not fix it** | the block is in `DoorPassageSystem`, nowhere near `DeckNodes` |
| ⛔ **the start height did not fix it** | the door stops them wherever they begin |
| ⭐ the **jeep** gets off fine | a vehicle's path over a laid span is `DeckApproach`/`RampLeg` — ⛔ not the man's door path |

### ⭐⭐⭐ Where the fix belongs — and what is still unknown
⭐ `DoorPassageSystem` holds an agent at a **Closed** door and raises ONE open request; a **Locked** door (or one that will not open) goes to replan/fail.
⇒ 🔒 **The question the row now reduces to: why is the bow-ramp door NOT passable for the men when it is down?** ⛔ Ship has not measured that — the candidates are
the door's replicated state never reading `Open` for them, `AnswerTimeoutSeconds` elapsing, or the ramp-as-door never being given an owner that answers.
⚠ **`DoorPassageSystem.DoorReplans` and the hold state are the instrumentation already in the code** — the next probe should read them rather than add new logging.

#### 🔒 `CE-13394` — **COMPLETE: two state systems that never meet** *(ship, `2026-12-31`)*

| 📐 the two halves, each measured | |
|---|---|
| ⭐ **a vehicle's ramp keeps its open/shut state in `VehicleOpenings`** | this design's own §5m S10: *"`VehicleOpenings` state only (`VehicleOpeningsSystem.cs`)"* |
| ⭐ **the men's door path reads `DoorState` / `FrameDoors`** — and when there is no door entity it falls back to **`def.Initial`**: `var state = door.IsNull ? def.Initial : …` | `DoorPassageSystem.cs:126-127` |
| 🔴 **`DoorPassageSystem` never reads `VehicleOpenings`** (grep: nothing), and **NO production file knows both types** — ⭐ the only files that do are **three TEST files** | measured `2026-12-31` |

⇒ 🔒 **The bow ramp is a DOOR to a man's navigation, but its state lives in a system the door path never consults.** ⇒ the men see its **initial** state for ever,
`CannotPass` fires, `CanReplan` is false (`AllowReplan` unset), and `FailBlocked` ends the move **with no reason recorded** — every observation accounted for.
⭐ The jeep is unaffected because a vehicle crosses by `DeckApproach` / `RampLeg`, never by the door path.

### ⭐⭐ The fix is a SEAM, not a patch — and it is the shape CLAUDE.md names
⛔ Do **not** mirror the ramp's state into `DoorState` as a second copy (ruling 9). ⭐ **One of:** `DoorPassageSystem` asks the opening's owner for a vehicle door, or
`VehicleOpeningsSystem` publishes the ramp as a `DoorState` the one door path already reads. ⚠ **Which belongs where is a design call ship has NOT made** — it
touches the door path every man uses.
⏳ **Still to do:** the choice, the build, a rail that red-proves a man passing a down ramp, and both scenarios' `F2` rows.

#### ⛔⛔⛔ `CE-13394` — **CORRECTION: the bridge ALREADY EXISTS (`CE-3757`). Ship's "no file knows both" was FALSE** *(ship, `2026-12-31`)*

🔴 **Ship asserted** *"`DoorPassageSystem` never reads `VehicleOpenings`, and NO production file knows both types — only three test files do."*
⛔ **That second half is WRONG and is retracted here.** 📐 `FrameDoors.cs` holds **both** (3 × `VehicleOpenings`, 11 × `DoorState`), and under `Terrain/` alone
**three** production files do: `FrameDoors.cs`, `FramedBuildings.cs`, `TerrainBuildings.cs`. ⚠ Ship's grep piped one `grep -rln` into another and reported only
tests; **an absence in a pattern is not an absence in the repo** — the failure this repo's own notes warn about.

### ⭐⭐ What is ACTUALLY true — and it is a better-targeted defect
⭐ **`CE-3757` already built the bridge**, in `FrameDoors.StatesOf`:
```csharp
// ⭐ CE-3757 — a door that IS the vehicle's opening has no door entity: its state is the vehicle's
if (local.Doors[i].VehicleOpening < 0) continue;
a[i] = IsOpeningOpen(repo, frame, local.Doors[i].VehicleOpening, ref moving) ? Open : Closed;
```
⇒ ⭐ the **POSE / geometry** path asks `VehicleOpenings` and gets the ramp's true state.

| 🔴 the real gap | |
|---|---|
| `DoorPassageSystem.cs:126` resolves a door by **ENTITY** — `FrameDoors.Find(repo, frameId, doorIndex)` | ⛔ but `CE-3757` says an opening-door **deliberately HAS no entity** ⇒ `door.IsNull` ⇒ `var state = door.IsNull ? def.Initial : …` ⇒ **the ramp's INITIAL state for ever** |
| ⇒ **the PASSAGE path does not use the bridge the POSE path already uses** | ⭐ that is the whole defect, and it is one question in one method, not a new publishing mechanism |

⚠ **This may change the ruling.** The coordinator ruled **B** (*`VehicleOpeningsSystem` publishes the ramp as a `DoorState`*) on ship's false premise that no
bridge existed. ⭐ With `CE-3757` in hand the smaller, duplicate-free fix is: **`DoorPassageSystem` asks the same question `StatesOf` asks** (the door's
`VehicleOpening` index → `IsOpeningOpen`) instead of looking for an entity that by design is absent. ⛔ Ship has NOT built either — the coordinator should
re-rule with this correction.

#### ⛔⛔⛔ `CE-13394` — **CORRECTION 2: it is the FRUSTRATION WATCHDOG, not the door path** *(ship, `2026-12-31`)*

📐 **The probe that settles it:** the stuck trooper has **NO `DoorPassage` component at all** (`has DoorPassage component: False`).
⇒ 🔒 **`DoorPassageSystem` never engaged him.** ⛔ The ramp-as-door theory — and ship's lean built on `CE-3757` — is **WRONG for these men** and is retracted.
⚠ Ship reasoned from *"`FailBlocked` has two callers; one is the door system; a ramp IS a door"* — **an explanation that FIT, reached without checking whether the
door system had touched this entity at all.** That is the *stop-on-fit* failure the rules name.

| ⭐ the REAL site | |
|---|---|
| `NavigationExecutionSystem.cs:458` — *"Hard failure: replan budget exhausted or not allowed"* ⇒ `FailBlocked(...)` | the **frustration watchdog**: the man is stuck/slow, it wants to replan, `CanReplan` is false (**`AllowReplan` set by nothing**) ⇒ the `else` arm fails him for good |

### ⭐⭐ What this does and does not settle
| | |
|---|---|
| ✅ **ship's FIRST diagnosis was right about the mechanism** — the dead `AllowReplan` flag is what turns "stuck for a moment" into "failed for ever" | the watchdog is one of the two features it leaves inert |
| ⛔ **and still NOT sufficient** — arm A was probed and `F2` stayed red (`0 of 2`) | ⇒ with replanning on he replans, exhausts the budget and fails anyway, because **something keeps obstructing him** |
| 🔑 **the open question, now sharp** | **WHAT physically obstructs two men standing 0.6 m apart at `y ≈ 697.5`?** The handoff's own words — *"a ramp narrower than two abreast"* — point at each other or the hull; ⛔ ship has not measured it. ⭐ `MoveBlockedEvent` is published at `:443` and is the thread to pull |

#### ⭐⭐⭐ `CE-13394` — **FROM THE RECORDING (R-4475): the two stuck men are ABREAST at the lip** *(ship, `2026-12-31`)*

📐 **Method:** one live run kept (`/exercises/keep`), opened as a replay, `/replay/search` for `NavigationStatus.Result` `Changed` on the stuck man ⇒ **frame 7492**
(t 38.4 s); progress changes run **6735 → ~6933** then stop. ⭐ Snapshot at **frame 7450**, just before he fails:

| trooper | position | progress | speed |
|---|---|---|---|
| T1 | `(301.9, 711.5, +0.4)` | 11.2 | 0.91 ✅ moving |
| T2 | `(302.0, 698.8, **−0.3**)` | 12.3 | 1.77 ✅ |
| 🔴 **T3** | `(301.3, **697.5**, **+0.3**)` | 11.3 | **0.00** |
| T4 | `(301.9, 699.4, **−0.3**)` | 11.5 | 1.79 ✅ |
| 🔴 **T5** | `(300.7, **697.5**, **+0.3**)` | 9.7 | **0.03** |

⇒ 🔒 **The three who get away have DESCENDED to `z ≈ −0.3`; the two who stall are still at `z +0.3`, at the SAME y, 0.6 m apart — shoulder to shoulder at the lip.**
⭐ That is the coordinator's lean (*two abreast on a ramp that takes one*) with evidence behind it, and it matches terrain's original note exactly.

| ⚠ stated honestly | |
|---|---|
| ⭐ **correlation is strong**: every mover is strung out and lower; both stalled men are level with each other and higher | ⛔ **the MECHANISM is still not measured** — a navmesh edge too narrow, two agent radii, or mutual avoidance deadlock are all consistent with this snapshot |
| ⭐ the next measurement | the walkable width at `y ≈ 697.5` against the infantry agent radius, and whether the two are each other's avoidance partner |
| ⛔ what is now RULED OUT by measurement | the door path (`no DoorPassage component`), the deck/ramp walk opt-in, the replan flag alone, the start height |
