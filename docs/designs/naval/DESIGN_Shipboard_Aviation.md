<!--STATUS
state: LIVE
updated: 2026-12-23
build-state: DESIGN — measured (§2); nothing built; §6 carries the three decisions for the user (leans given)
current-answer: §3 the rules · §4 the diagrams · §5 the slices · §6 the open decisions · §7 the scenarios
stale-below: nothing
known-rot: none
known-conflict: none — this design ADDS the air half to DESIGN_Vehicles_With_Decks §8 (which records the gap as measured) and does not change it
related-designs:
  - DESIGN_Vehicles_With_Decks.md — OWNS the deck itself (the frame machinery, FramedBuilding / FramePieces / FramePoses / Aboard / CarrySystem, the ramp, the hull); §8 is the carrier's flight deck AS BUILT and §8's table records the gap this design closes
  - DESIGN_Open_Sea_Navigation.md — OWNS how the carrier gets anywhere (OS-R1…OS-R9: the deep-water grid, the sea route, MOORED as a standing frame); a moored ship is the easy case for everything here
  - ../air-attack/DESIGN_Airfields_And_Runways.md — OWNS the runway (TerrainRunway, FeatureExpander, FindRunways / FindParkingSpots, the claim, ReturnToBase, §20 helicopters at a field); this design makes a runway able to belong to a FRAME instead of the terrain
  - ../air-attack/DESIGN_Air_Operations.md — OWNS the aircraft route (§5 Ground waypoints, holds, ReleaseHold), RotorcraftModel's take-off / landing (§5b) and FixedWingModel (§6a)
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS the frame machinery and CarrySystem's by-depth placement (a jeep in an aircraft on a ship is the same chain)
  - ../../DESIGN_Swimmers_On_The_Navmesh.md — the sibling that already solved "depth is measured from what he stands on" (CE-3747); the same move, for an aircraft
-->
# Shipboard aviation — landing on a deck that moves

🔒 **User, `2026-12-23`:** *"the questions if an aircraft can ever land on the carrier which is a moving vehicle carrying 'portable' runway (it is
contains a big inner building 'floor' with navmesh…) How could we support that kind of landing? there was an issue reported about helicopter not being
carried when landing on the craft, maybe is it still open and belonging to the same category. Both fixed wing aircraft and helis should be able to land
and takeoff from a ship. How to approach that?"*

**Short answer.** Yes — and the reported helicopter issue is **[CE-3819](../../blueprints/Blueprint_Issues_Tracker.md), still open, on the `aero` lane, and
it is the same category.** Three machineries already exist and already work: the deck (a frame), the carry (`CarrySystem`), and the landing
(`RotorcraftModel` / `FixedWingModel` / `ReturnToBase`). They fail to meet at exactly **one measured place** — *every* air decision about "where is the
ground / am I on it" goes through two shared helpers that read the BARE TERRAIN and have never seen a deck. The sibling descent code already reads the
right thing. The helicopter is therefore small; the fixed wing needs one genuinely new idea, and it is the user's own: **a runway that belongs to a
frame instead of to the terrain.**

## 1. INVENTORY *(`2026-12-23`; graph + grep + `scripts/find.sh`. ⚠ `check_index_coverage` is not available through the CLI, so no coverage check backs
the "nothing else" rows — they rest on the graph AND grep agreeing)*

| query | found |
|---|---|
| ⭐ `search_graph` `.*(Runway\|Airfield\|Deck\|Hangar\|Helipad\|Carrier).*` Class | **45, and not one is a deck-aviation class.** The runway surface is complete and ALL of it keys on the ONE `TerrainRunway`: `EqsRunway`, `FindRunways`, `RunwayEndsGenerator`, `RunwayUsableTest`, `RunwayChecks`, `RunwayClaims`, `RunwayClaimKey`, `RunwayParking`, `HomeRunway`, `RunwayRules` (OSM), `Airfields.RunwayLog`. ⇒ **SA-R5 reaches every one of them by changing one type** |
| `search_graph` `.*Aboard.*` | 199 — `Aboard`, `CarrySystem`, `FrameRider`, and otherwise RAILS (`CE3607_SteppingOntoAFramesFloor…`, `CE3611_AManLoadedOnADeck…`, `CE3627_AManAboardASailingShip…`). ⛔ no air-side writer |
| `search_graph` `.*(Aboard\|Carry\|Frame).*` Class | 413 (paged) — `FramedBuildings`, `FramePose(s)`, `FramePieces`, `FrameDoors`, `FrameLayouts`, `FrameEntityGrid`; ⛔ nothing hybrid air/frame |
| grep `MarkAboard` | 3 call sites, all in `CarKinematicsSystem` (the walk / drive step) — ⛔ **nothing in the air path writes `Aboard`** |
| `scripts/find.sh FlightGround` | ⭐ **8 production call sites** of `FlightGround.OnTheGround` — "the ONE answer to *is this aircraft on the ground?*" — in `RotorcraftModel`, `DroneBattery`, `AirContacts`, `ThreatEvaluationSystem`, `RemotePilotBehavior` |
| grep `GroundHeightAt` under `Motion/` + the air brains | `MotionFrame.Ground` (`IMotionModel.cs:29`), `FlightGround` (`:21`), `AirMotionSystem:189, :219`, `AirHolds.cs:119`, `Steer3D.cs:188`, plus the `FixedWingModel` AGL sites `:76, :122, :149, :355, :411` |
| grep `SurfacesAt` | `IWorldQuery.SurfacesAt` (`:155`); `TerrainWorldQuery.SurfacesAt` → `World.SurfacesAt(x, y, out i, Doors)` (`:84`) — ⭐ **`Doors` carries `FramePoses`, so this ALREADY sees a moving deck** |
| grep `HighestSurface` | `DescentRules.HighestSurface` (`DescentModels.cs:106-111`) = ground ∪ `SurfacesAt` — used by the parachute / rope path and by `AirMotionSystem:222` |
| the runway object | `Airfields.Table(world) => q.World.Runways` (`Airfields.cs:126`) — the TERRAIN's list; `TerrainRunway` is fitted by `FeatureExpander`, which also GRADES the ground under it (Airfields §16a) |
| the carry | `CarrySystem` is already `[UpdateAfter(AirMotionSystem)]` and `[UpdateAfter(DescentLandingSystem)]`, and its own summary says "AFTER every mover of the frame (… **the air bodies, a landing**)" |
| the deck | `assets/buildings/cvn65-flight-deck.building.json`, TKB 139 `Gen.DeckLayout`, 342 × 85 m, built and measured (Vehicles With Decks §8) |
| the reported bug | **CE-3819**, OPEN `2026-12-23`, → `aero`: *"a UH-60 placed on the carrier's flight deck stayed at its world point … hanging in the air"* |

## 2. The measurement that decides everything

```
MotionFrame.Ground(x, y)  =>  Terrain?.GroundHeightAt(x, y)      IMotionModel.cs:29      ← bare terrain
FlightGround.OnTheGround  =>  … GroundHeightAt(at.X, at.Y) …     FlightGround.cs:21      ← bare terrain
DescentRules.HighestSurface => GroundHeightAt ∪ SurfacesAt       DescentModels.cs:106-111 ← SEES DECKS
```

⭐ **A paratrooper already lands on the carrier. An aircraft cannot — only because it asks a different function.** Every landing decision in
`RotorcraftModel` (the "a point this close above the ground is a LANDING" test `:101-103`, the resting pose `:108` / `:425`, `RestOn` `:572`,
`TouchDown`) and every AGL in `FixedWingModel` goes through `MotionFrame.Ground`; "am I down?" goes through `FlightGround.OnTheGround`;
"may I release the hold?" goes through `AirHolds.cs:119`. **Three functions, one idea, all three bare terrain.**

⇒ 🔒 **The helicopter half is not new machinery. It is routing three existing readers to the surface function the descent code already uses, plus one
new writer of `Aboard`.** That is ruling 9 (one implementation per concept) working for us, not against us: the seam is already singular.

## 3. The rules

| # | rule | why |
|---|---|---|
| **SA-R1** | ⭐⭐ **NEAR THE GROUND, AN AIRCRAFT READS THE SURFACE, NOT THE TERRAIN.** A new `MotionFrame.Surface(x, y, zHint)` = `HighestSurface` restricted to surfaces near `zHint`; the landing, resting, touch-down and on-the-ground paths take it. ⛔ `MotionFrame.Ground` STAYS and keeps every cruise / AGL / terrain-following use | a flyer at 2 km does not care about decks, and `SurfacesAt` is not free (R-2084: nothing per-frame per-entity that need not be). The split is by QUESTION, not by caller |
| **SA-R2** | ⭐⭐ **`FlightGround.OnTheGround` becomes surface-aware — once, for its 8 callers.** An aircraft parked on a deck is "on the ground" to the threat model, the air-contact filter, the battery and the remote pilot | ⛔ otherwise a helicopter on a carrier is an AIR CONTACT and gets shot at by its own side's SAMs; this is the row that makes the feature *not* break other features |
| **SA-R3** | ⭐⭐⭐ **AN AIR BODY THAT IS DOWN IS `Aboard` THE FRAME UNDER IT.** The same `TerrainWorld.FloorFrameAt` call `CarKinematicsSystem.MarkAboard` makes, written at the end of the air step for a body with `OnGear` / `NavigationPhase.Landed`; take-off removes it. ⛔ **ONE marker, shared** — the existing `MarkAboard` body is lifted to a static helper both steps call, never copied | this is CE-3819 verbatim. `CarrySystem` then carries it with no change at all — it already runs after `AirMotionSystem` and already places by depth, so a jeep in a helicopter on a carrier works by construction |
| **SA-R4** | ⭐ **A HOLD RELEASES ON THE DECK.** `AirHolds` "on the ground" uses SA-R1's surface | ⛔ otherwise a helicopter that lands on a deck never reports down, never unloads, and hovers for ever — the exact shape of CE-2207 |
| **SA-R5** | ⭐⭐⭐ **A RUNWAY MAY BELONG TO A FRAME.** `TerrainRunway` gains an optional owner: `Frame` + `A`, `B` in the frame's LOCAL coordinates. `Airfields.Table` answers the terrain's runways **plus each framed runway posed this tick**. ⛔ Nothing downstream changes: `FindRunways`, `FindParkingSpots`, the claim, `ReturnToBase`, the length refusals and the editor warnings all take a `TerrainRunway` and keep taking one | the user's "portable runway", made literal. ⛔ A deck can never be a terrain runway: `FeatureExpander` GRADES the ground under a strip, and a deck is not ground and does not stand still |
| **SA-R6** | ⭐ **THE DECK RUNWAY IS DECLARED BY THE DECK LAYOUT** — one new field on the building template already shipped (`cvn65-flight-deck.building.json`), read by the deck's TKB translator | ⛔ no new asset kind, no new descriptor, no wire value; the deck already arrives on every node |
| **SA-R7** | ⭐⭐ **A GROUND ROLL IS RELATIVE TO THE DECK.** `FixedWingModel`'s roll, braking and arrival run along the POSED centreline, with the ship's velocity added: speed over the deck = airspeed − ship. A landing aircraft's touchdown point moves with the ship | this is the whole realism of a carrier recovery, and it is arithmetic, not a new model |
| **SA-R8** | ⭐⭐ **WIND OVER THE DECK.** `Airfields.IntoWind` (already the ONE rule, read by the motion node and the brain alike, `Airfields.cs:134`) adds the ship's own velocity to the wind | a carrier turns into wind and makes its own 30 kt; the code that picks the end already reads the weather, so this is one term |
| **SA-R9** | ⭐⭐ **ARRESTOR WIRES AND CATAPULTS ARE A LENGTH RULE, NOT PHYSICS.** A framed runway declares an EFFECTIVE take-off run and landing run independent of its physical length; the existing "ONE length rules" (`Airfields`, §16c refusals) then accept the right types and refuse the rest | ⛔ a wire-and-hook simulation is weeks and shows the viewer nothing a 60 m stop does not. ⚠ A deviation from reality we state: a bolter / wave-off is a divert (§19), not a wire miss |
| **SA-R10** | ⭐ **A MOORED SHIP IS THE EASY CASE, AND IT IS THE FIRST ONE TO PASS.** Open Sea OS-R6 makes a moored ship a standing frame; every rule above degenerates to the field case when the ship's velocity is zero | ⛔ never ship a carrier recovery whose only proof is a stationary ship — but DO prove the stationary one first, because a failure there is a different bug |

⛔ **Rejected** *(one line each)*:
**bake the deck into the terrain / the runway table at spawn** — it moves, and the whole decks design exists because a deck is a frame, not terrain ·
**a bespoke "carrier landing" behaviour beside `ReturnToBase`** — a second implementation of spot-claim → land → turnaround (ruling 9); `ReturnToBase`
already serves helicopters (Airfields §20) ·
**parent the aircraft to the ship on touchdown with its own carry** — `CarrySystem` already carries by depth after every mover; a second carry is the
duplicate this repo keeps producing ·
**widen `GroundHeightAt` itself to include frames** — it is the TERRAIN function that ballistics, craters, swimming, the navmesh and the grade reader
all share; the surface function already exists for exactly this question ·
**a navmesh-driven taxi on the deck** — the deck's frame navmesh is baked and walkable already (§8: 256 tiles, men plan on it); an aircraft taxis on the
posed centreline, and the men are the ones who need the mesh.

## 4. Diagrams

```mermaid
classDiagram
  class MotionFrame { <<existing>> Ground(x,y) terrain only · +Surface(x,y,zHint) NEW }
  class DescentRules { <<existing>> HighestSurface = ground U SurfacesAt - THE SIBLING THAT ALREADY WORKS }
  class TerrainWorldQuery { <<existing>> SurfacesAt passes Doors - Doors carries FramePoses }
  class FlightGround { <<existing, 8 callers>> OnTheGround - becomes surface-aware SA-R2 }
  class RotorcraftModel { <<existing>> landing detect · RestOn · TouchDown }
  class FixedWingModel { <<existing>> +deck roll SA-R7 }
  class AirHolds { <<existing>> on-the-ground test SA-R4 }
  class AirAboardMarker { <<NEW, shared with MarkAboard>> a down air body gets Aboard SA-R3 }
  class Aboard { <<existing C3>> Frame · Local · LocalYaw }
  class CarrySystem { <<existing, UNCHANGED>> after AirMotionSystem, by depth }
  class TerrainRunway { <<existing>> A · B · Width · Spot · +Frame +EffectiveRuns NEW SA-R5 SA-R9 }
  class Airfields { <<existing>> Table · IntoWind +ship velocity SA-R8 · the length rules }
  class FindRunways { <<existing EQS, UNCHANGED>> }
  class ReturnToBase { <<existing, UNCHANGED>> spot · claim · land · turnaround }
  class DeckLayoutDto { <<existing TKB>> +RunwayLocal NEW SA-R6 }
  MotionFrame ..> DescentRules : Surface reuses
  DescentRules ..> TerrainWorldQuery
  RotorcraftModel ..> MotionFrame
  FixedWingModel ..> MotionFrame
  FlightGround ..> MotionFrame
  AirHolds ..> FlightGround
  RotorcraftModel ..> AirAboardMarker
  FixedWingModel ..> AirAboardMarker
  AirAboardMarker --> Aboard
  CarrySystem ..> Aboard
  DeckLayoutDto ..> TerrainRunway : declares a framed one
  TerrainRunway --> Airfields
  Airfields --> FindRunways
  FindRunways --> ReturnToBase
```
*What the picture shows that the prose hid: **almost every box already exists, and the two that are new are small.** The only NEW class is the shared
`Aboard` marker; everything else is a field on an existing type or a second method beside an existing one. `CarrySystem`, `FindRunways` and
`ReturnToBase` are reached with **no change at all** — that is the test that the seam was found rather than invented.*

```mermaid
sequenceDiagram
  participant B as brain - ReturnToBase
  participant E as EQS FindRunways / FindParkingSpots
  participant A as Airfields.Table
  participant F as FramePoses - the ship this tick
  participant M as RotorcraftModel / FixedWingModel
  participant K as AirAboardMarker
  participant C as CarrySystem
  B->>E: where can I land?
  E->>A: the runways
  A->>F: pose each framed runway by its ship NOW
  A-->>E: terrain runways + the deck, where it is this tick
  E-->>B: a spot on the deck, claimed
  B->>M: fly to it (an ordinary move / a Ground waypoint)
  M->>M: Surface(x,y,zHint) SA-R1 - the DECK, not the sea bed
  M->>M: TouchDown on the deck, Landed
  M->>K: down - which frame is under me?
  K->>K: FloorFrameAt - the SAME call MarkAboard makes
  K-->>C: Aboard { Frame, Local, LocalYaw }
  loop every frame after
    C->>F: the ship's pose THIS tick
    C-->>M: the aircraft placed at pose x Local - it rides
  end
  B->>M: take off
  M->>K: airborne - remove Aboard
```
*What it shows that the prose hid: **the claim, the EQS answer and the move are untouched** — the deck enters the system once, in `Airfields.Table`'s
posing step, and leaves it once, in the marker. Nothing in the brain knows it landed on a ship.*

```mermaid
graph TD
  TKB["deck layout TKB 139 - every node"] --> FB["FramedBuilding + FramePieces"]
  FB --> FP["FramePoses - the ship's pose each tick"]
  NM["NavalMotionSystem / open-sea route"] --> FP
  FP --> AT["Airfields.Table - poses the framed runway"]
  FP --> SF["MotionFrame.Surface via Doors.Frames"]
  FP --> CS["CarrySystem - PostSimulation, after every mover"]
  AT --> EQS["FindRunways / FindParkingSpots"]
  EQS --> BR["the brain phase: ReturnToBase"]
  BR --> AMS["AirMotionSystem - the motion node"]
  AMS --> SF
  AMS --> MK["AirAboardMarker"]
  MK --> CS
  IG["unreal IG / editor"] -. "draws the SHIP and the AIRCRAFT; never the layout" .-> FB
  CGF["a brain-only CGF node"] -. "owns no kinematics: CarrySystem places nothing here" .-> CS
```
*Who calls what each frame, and the dead edges: **the deck layout is never drawn** (Vehicles With Decks S11 — by luck today, by declaration later), and
**`CarrySystem` places nothing on a node that does not own kinematics** (its own summary: the MUSCLE owns every carried position). So this feature costs
a brain-only node and an IG node nothing per frame.*

## 5. The slices *(each shippable alone; A closes an open bug)*

| # | slice | what it is | ids |
|---|---|---|---|
| **A** | ⭐⭐⭐ **the helicopter rides the deck** — SA-R1…SA-R4. One `Surface` reader, one surface-aware `OnTheGround`, one shared `Aboard` marker, the hold fix | **closes CE-3819** | CE-14004…CE-14007 |
| **B** | ⭐⭐ **the framed runway** — SA-R5, SA-R6. `TerrainRunway.Frame` + local A/B, `Airfields.Table` poses it, the deck layout declares it. The EQS, the claim and `ReturnToBase` unchanged | the carrier becomes a field a brain can find | CE-14008, CE-14009 |
| **C** | ⭐⭐ **the fixed wing recovers and launches** — SA-R7…SA-R9. The roll relative to the deck, wind over deck, the effective runs | the user's "both fixed wing and helis" | CE-14010…CE-14012 |
| **D** | ⭐ **the deck as a working place** — aircraft are obstacles to the men on the deck and to each other; a spot is claimed while an airframe stands on it (`CoverClaim` `ClaimUse.Parked`, already declared) | the showcase's density | CE-14013 |

⚠ **A is independent of B and C.** It is worth shipping alone: it closes a measured open defect, it is the row the `nv-carrier-deck` scenario has a
`⛔ parked aircraft` line for, and it is what makes the existing carrier demo show a helicopter at all.

## 6. ⭐ The three decisions, with leans *(for the user)*

1. **Do we want fixed-wing carrier ops now, or is A + B enough for the showcase?**
   ⭐ **Lean: A first and alone, then B, and C only if the showcase needs a jet on the deck.** A closes an open bug in days, uses no new concept, and is
   what the IG can already draw. C is the only part with real new motion work, and a parked jet that rides the deck looks the same as a landed one.
   *What would flip it:* if the demo's story is a strike launched from the carrier, C is the point of the whole thing and B+C go together.
2. **Arrestor wire and catapult: simulated, or the effective-length rule (SA-R9)?**
   ⭐ **Lean: the length rule.** It gives correct type acceptance (a C-130 refused, a fighter accepted) and a correct-looking stop, for one field.
   *What would flip it:* if a training use ever needs the trap itself judged — then it is its own design, not a slice here.
3. **Who owns the framed runway (B)?** It is half the runway object (`aero`) and half the frame (`backend` / `terrain` own the decks).
   ⭐ **Lean: `aero` owns `TerrainRunway.Frame`, `Airfields.Table`'s posing and all the motion; the deck layout's one new field is a cross-lane additive
   edit, named in the commit.** The decks design is linked both ways and gets the as-built.
   *What would flip it:* if backend is mid-flight on the layout schema — then the field waits for their slice and A ships regardless.

## 7. Feature-test scenarios *(R-4277 — each states its expectation twice; R = realism, strict; F = feature; O = outcome band, never blocking)*

All extend the existing `scenarios/demos/naval/nv-carrier-deck` set, whose `$doc` already records the missing aircraft row.

| scenario | slice | the rows that decide it |
|---|---|---|
| `nv-carrier-heli-ride` | A | **R** the helicopter is never at its old world point once the ship has moved · **R** it is never below the deck and never in the air while parked · **R** its position relative to the deck never drifts more than 0.5 m over 60 s · **F** it is `Aboard` the carrier · **F** the deck hands walk past it without walking through it |
| `nv-carrier-heli-land` | A | **R** it descends onto the DECK, not through it to the sea · **R** it is never an air contact to its own side once down (SA-R2) · **F** `NavigationPhase.Landed` on a sailing ship · **F** its Unload hold releases and its passengers get out onto the deck (SA-R4) · **O** down within 120 s |
| `nv-carrier-heli-launch` | A | **R** `Aboard` is gone before it is 2 m above the deck · **R** it never clips the island · **F** it flies a route after take-off from a moving ship |
| `nv-carrier-find` | B | **F** `FindRunways` answers the carrier's deck while the ship sails · **F** `FindParkingSpots` answers deck spots, and a spot with an airframe on it is not answered · **F** `ReturnToBase` with the carrier as home lands a helicopter on it, unchanged code |
| `nv-carrier-recover` | C | **R** the aircraft never stops short of the deck or runs off its bow · **R** it never flies an approach that crosses the island · **F** it comes to rest on the deck and rides it · **O** stopped within the effective landing run |
| `nv-carrier-launch` | C | **R** it is airborne before the bow · **F** the end chosen is the one into the deck wind (SA-R8) · **F** a type whose take-off run exceeds the effective run is REFUSED, loudly (SA-R9) |
| `nv-carrier-moored-*` | A, C | the same rows with the ship MOORED (Open Sea OS-R6) — **run first**: a red here is a different bug from a red under way |

⚠ Every slice also runs `python3 scripts/stepped-hash.py --threads 1,4,8` on `nv-carrier-heli-ride` (the parallel rule — the marker writes a component
from the air phase, which is exactly the shape the per-entity rule governs: it writes **its own** entity only, and reads the frame's tick-start pose).

## 8. Claim table *(the leans above rest on these)*

| the claim | code — how it IS | design basis — how it was MEANT to be |
|---|---|---|
| every air landing decision reads bare terrain | ✅ `IMotionModel.cs:29`, `FlightGround.cs:21`, `AirHolds.cs:119`, `RotorcraftModel.cs:101-103, :108, :425, :572`, `FixedWingModel.cs:76,122,149,355,411` | ✅ Air Operations §5b (the model owns take-off / landing); ⛔ no design ever said it must be the terrain — it was the only surface when written |
| the surface function already sees decks | ✅ `TerrainWorldQuery.cs:84` passes `Doors`; `DescentModels.cs:106-111` | ✅ Buried & Moving §7 (frames are read through the doors view); Vehicles With Decks S3 / CE-3747 did the same move for a man |
| nothing in the air path writes `Aboard` | ✅ grep `MarkAboard`: 3 sites, all `CarKinematicsSystem` | ✅ **recorded as a known gap** — Vehicles With Decks §8 "⛔ parked aircraft … does NOT ride", and CE-3819 |
| `CarrySystem` needs no change | ✅ `CarrySystem.cs` `[UpdateAfter(AirMotionSystem)]`, `[UpdateAfter(DescentLandingSystem)]`; its summary names "the air bodies, a landing" | ✅ Buried & Moving §7.3 / §7.9 (by depth, after every mover) — it was DESIGNED for this |
| a deck cannot be a terrain runway | ✅ `Airfields.cs:126` reads `q.World.Runways`; Airfields §16a: `FeatureExpander` grades the ground under the strip | ✅ Airfields §13 (R-4431): the runway *stays* a terrain feature — so a deck runway must be a different owner, not a terrain feature |
| `FlightGround` is the one "on the ground" rule, with 8 callers | ✅ `scripts/find.sh FlightGround` | ✅ its own summary, CE-2436 AU-5: *"the ONE answer"* |
| a parked aircraft would otherwise be an air contact | ⛔ **inferred** from `AirContacts.cs:23` (`IsAir` = not `OnTheGround`) — ⚠ not run on a deck yet | ⛔ searched Air Operations, Airfields, Vehicles With Decks: none found. **This is SA-R2's whole reason and it is the one row to measure first in slice A** |
| the ship's velocity is available to `Airfields.IntoWind` | ⛔ **not measured** — `IntoWind` takes `EntityRepository` and two points (`Airfields.cs:134`), so the ship entity must be reachable there | ⛔ none found. Load-bearing only for C, not for A or B |

🔒 **No ⛔-assumed row is load-bearing for slice A.** The two assumed rows decide SA-R2's urgency and C's shape, and both are named as the first thing
to measure in their slice.
