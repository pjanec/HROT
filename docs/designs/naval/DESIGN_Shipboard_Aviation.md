<!--STATUS
state: LIVE
updated: 2026-12-26
build-state: SLICE A BUILT (CE-14004…CE-14007, §11/§12/§14/§15 — CE-3819 closed); B, C, D are DESIGN. Measured (§2); ✅ all three decisions ANSWERED by the user 2026-12-23 (§6, R-14001): both kinds, a simplified short deck (§9 the length rule), aero owns it
current-answer: ⭐⭐⭐ §77 a helicopter and a deck under way (CE-14032, CE-14037, BUILT) · §3 the rules · §4 the diagrams · §5 the slices · §6 the answered decisions · §9 the length rule · §7 the scenarios
stale-below: §57 to §76 are the SEARCH for CE-14032 and are HISTORY: their causes (no brain, the act of her moving, a hover that lags) are wrong; the answer is §77
known-rot: none
known-conflict: none — this design ADDS the air half to DESIGN_Vehicles_With_Decks §8 (which records the gap as measured) and does not change it
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — a hospital or police station rooftop helipad, landed on as a framed deck (§10, §18)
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

## 6. ✅ The three decisions — ANSWERED by the user `2026-12-23` (R-14001)

1. **Fixed wing now, or A + B first?** ✅ **BOTH KINDS, AND C IS WANTED** — 🔒 *"the land and takeoff should support short runway on the carrier
   somehow, could be a simplification, does not need to be high fidelity"*. ⇒ slice C is in the programme, built to §9's simplification.
   ⚠ The slice ORDER is unchanged: A still ships first, because it closes an open defect (CE-3819) and B/C both stand on A's surface reader.
2. **Arrestor wires and catapults.** ✅ **THE LENGTH RULE, explained in §9** — 🔒 *"could be a simplification, does not need to be high fidelity"*.
3. **Who owns the framed runway?** ✅ **`aero` owns it** — 🔒 *"you own"*. `TerrainRunway.Frame`, `Airfields.Table`'s posing and every shipboard
   motion change are this lane's; the deck layout's one new field (CE-14009) is a cross-lane additive edit, named in the commit, with the as-built
   folded back into [Vehicles With Decks](DESIGN_Vehicles_With_Decks.md).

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
| a parked aircraft would otherwise be an air contact | ✅ **MEASURED `2026-12-23`, and it is NARROWER than this row claimed — see §11** | ⛔ searched Air Operations, Airfields, Vehicles With Decks: none found. ✅ Now railed: `FlightGroundTests.CE14005_*` |
| the ship's velocity is available to `Airfields.IntoWind` | ⛔ **not measured** — `IntoWind` takes `EntityRepository` and two points (`Airfields.cs:134`), so the ship entity must be reachable there | ⛔ none found. Load-bearing only for C, not for A or B |

🔒 **No ⛔-assumed row is load-bearing for slice A.** The two assumed rows decide SA-R2's urgency and C's shape, and both are named as the first thing
to measure in their slice.

## 9. ⭐ THE LENGTH RULE — how a 342 m deck launches and recovers an aircraft that needs 1 500 m

### 9.1 The problem, in numbers

A carrier's flight deck is **342 m** (measured, §8). A jet needs roughly **1 200–2 000 m** of runway to reach flying speed, and about as much to
stop. Reality closes that gap with two machines: a **catapult** that accelerates the aircraft to flying speed in ~90 m, and an **arrestor wire** that
stops it in ~100 m. Simulating either means hook geometry, wire dynamics, a shuttle, contact physics and bolters — weeks of work that the viewer
cannot see.

### 9.2 What the code does today — measured, and it is only two functions

```
Airfields.LongEnoughToTakeOff(r, p)  =>  r.Length >= p.TakeOffRun          Airfields.cs:145
Airfields.LandingNeed(p)             =>  FixedWingModel.AimM + p.LandingRun Airfields.cs:147
Airfields.LongEnoughToLand(r, p)     =>  r.Length >= LandingNeed(p)        Airfields.cs:148
```

⭐ **That is the entire "can this aircraft use this strip?" rule** — "the ONE length rules, asked by the muscle and by the editor's warnings"
(CE-13144). It compares the runway's **physical length** with the **type's required run** (`FlightParams.TakeOffRun` / `LandingRun`).
And the roll itself is equally simple: the speed changes by `Accel(p)` m/s² per tick, clamped between stall and top (`FixedWingModel.cs:446, :590`;
the default acceleration is **5 m/s²**, `:26`).

### 9.3 The rule

⭐⭐⭐ **A runway supplies the RUN AVAILABLE and the ASSIST. The terrain supplies its own length and no assist. A deck supplies a short length and a
large assist. Nothing else in the system learns that catapults exist.**

| | a terrain runway | a carrier deck |
|---|---|---|
| `Length` (physical, drawn, walked on) | 1 800 m | **342 m** |
| ⭐ `TakeOffRunAvailable` *(NEW on `TerrainRunway`)* | `= Length` | **1 800 m** — "the catapult is worth this much runway" |
| ⭐ `LandingRunAvailable` *(NEW)* | `= Length` | **1 800 m** — "the wire is worth this much" |
| ⭐ `LaunchAccelMps2` / `StopDecelMps2` *(NEW, 0 = none)* | 0 ⇒ the type's own `Accel(p)` | **sized so the aircraft reaches flying speed by the bow and stops within ~100 m** |

Then:
- the two refusal functions compare against **`TakeOffRunAvailable` / `LandingRunAvailable`** instead of `Length` — ⭐ **a two-token change**, and
  every caller (the muscle's refusal, the editor's warning, `RunwayChecks`, the brain's claim) is correct at once;
- the ground roll, on a runway whose `LaunchAccelMps2` is non-zero, substitutes that acceleration for `Accel(p)` — so the aircraft **visibly leaps
  off the bow at flying speed**, in the deck it actually has; the landing substitutes `StopDecelMps2` and **visibly stops hard**;
- ⭐ the aircraft type is untouched: the same jet needs 1 800 m ashore and launches from 342 m afloat, because the **runway** said so.

### 9.4 What this buys, and what we give up — stated honestly

| ✅ we get | ⛔ we do NOT get |
|---|---|
| a jet launching from and recovering on a moving carrier, at the right speeds, in the right distance | a hook, a wire, a shuttle or a holdback — ⚠ a **visual** matter: the IG can play a launch clip off the same take-off event, and that is unreal-ig's call, not this design's |
| ⭐ **correct type acceptance** — a C-130 (a long run, no assist that would help it) is REFUSED by the deck, loudly; a fighter is accepted. That refusal is where the realism actually lives for the viewer | a **bolter / wave-off**: a failed approach is a DIVERT, which already exists ([Airfields §19](../air-attack/DESIGN_Airfields_And_Runways.md)) and sends the aircraft to its alternate |
| one number per deck to tune, and a rail that pins it | deck spotting, elevators, the jet blast deflector, a foul deck |
| ⛔ **no new physics, no new model, no new wire value** | per-wire variation, engagement loads, a trap grade |

⚠ **The one thing to watch in a rail:** a substituted acceleration must not make the aircraft exceed its own top speed, and must not look like a
teleport — the launch is still integrated per tick at `LaunchAccelMps2`, over the ~2 s it takes. A rail asserts the aircraft is **airborne before the
bow** and **never above `Top(p)`**.

⇒ **CE-14012** is this section; **CE-14010** (the deck-relative roll) and **CE-14011** (wind over deck) are what make it land on the right spot.

## 10. ⭐⭐ WILL THE RUNWAY EQS FIND A VEHICLE-CARRIED RUNWAY? *(measured `2026-12-23`; user: "how can the runway EQS queries find out there is vehicle carried runway, will it work?")*

✅ **Yes — and NOT with new machinery. The EQS already answers from a moving frame, and it was built for a sailing ship.**

### 10.1 The precedent, already in the EQS folder

⭐⭐ **`FrameCover` (`Spatial/Eqs/FrameCover.cs`, CE-3627)** offers the cover points of MOVING buildings as EQS results. Its rail is
`TerrainEqsTests.CE3627_AManAboardASailingShip_IsGivenCoverBehindHerDeckhouse_ThatSailsWithHer`. It makes exactly three moves, and all three are
what a framed runway needs:

| `FrameCover` does | why a runway needs the same |
|---|---|
| reads `DoorStates.Of(repo, world).Frames` **inside the solve** and places each template point by `f.ToWorld(local)` | the deck's thresholds and spots are local constants; only the POSE changes, and it is read live |
| ⭐ puts the frame's network id **in the answer** (`CoverPoint.FrameId`) | ⇒ the consumer knows the result belongs to a ship, not to the ground |
| ⭐⭐ `FrameCover.ToLocal(repo, frame, world, ageSeconds)` — *"the point is moved on with the frame before it is taken into it (the answer is a world one; the frame has sailed since)"* | **this is the staleness answer**, already written and already proved |

### 10.2 Where the runway queries read their table — and why that part is easy

```
EqsRunway.Table(view) => repo.GetSingletonManaged<TerrainWorld>().Runways      Runways.cs:38
```
⭐ The table is read **from the solving node's own world, at solve time, every solve**. ⇒ a framed runway appended there with its pose-of-now is
seen by `RunwayEndsGenerator`, `ParkingSpotsGenerator`, `RunwayUsableTest` and `SpotClearTest` **with no change to any of them**.
⭐ And the solve happens on the MUSCLE (that is the whole point of AF-15 / R-4431: the brain may not touch terrain), which is the node that owns the
frame poses. **So the node question is settled: the solver already has what it needs.**

⭐ **Lean: append, do not rebuild.** The generator appends framed runways from the frames (the `FrameCover.Append` shape) rather than making
`TerrainWorld.Runways` a computed list — the terrain's table stays a baked immutable thing, and nothing allocates per solve (R-2084).

### 10.3 ⛔ The four places it does NOT work yet — each measured, each the same root cause

🔴 **Every one of them identifies a runway by its WORLD POSITION. For a runway that sails, that is wrong by construction.**

| # | where | what breaks on a moving deck | row |
|---|---|---|---|
| ① | `RunwayUsableTest.IsEndOf` (`Runways.cs`): `p == EqsRunway.Flat(r.A)` — **exact float equality on a world position** | fragile the moment the position is computed twice from a pose; silently matches nothing, so a closed deck reads as usable | **CE-14014** |
| ② | ⭐ `ParkingSpotsGenerator`: finds the named runway by **distance from a context point** (`TerrainRunway.MatchDistance`) | 🔴 **the real breakage.** The brain asks `FindRunways`, keeps a threshold, then asks `FindParkingSpots` with it — and **the ship has sailed in between**. At 8 m/s and a 2 s gap that is 16 m; `MatchDistance` is metres | **CE-14015** |
| ③ | `RunwayUsableTest.Usable` scans `world.Prisms` — the TERRAIN's solids | the carrier's island is a FRAME PIECE, not a terrain prism ⇒ the "is the strip clear?" test is blind on a deck | **CE-14016** |
| ④ | `SpotClearTest.Steep` reads `w.GroundHeightAt(x ± d, y)` — the **seabed under the deck**, not the deck | passes by luck over flat water; wrongly rejects over a sloping bed near shore. ⚠ It is measuring the wrong surface either way | **CE-14017** |

✅ **And one that already works, free:** `SpotClearTest`'s body check queries the spatial grid in plan and skips bodies more than `OverheadMetres`
(8 m) above the spot — so **a helicopter parked on the deck already takes its spot**. That is half of slice D for nothing.

### 10.4 ⭐ The fix — ONE move, the one `FrameCover` already made

🔒 **A framed runway is identified by its FRAME, never by where it was.**

- ⛔⛔ **SUPERSEDED `2026-12-24` — THIS WAS WRONG, and measuring before building is what caught it.** The draft said *"`EqsRunway.Result` sets
  `EntityId = 0` … that field is free, and it is exactly where the carrier's id goes."* 📐 **It is not free:** `AliveFilterTest.cs:29` does
  `new Entity((ulong)candidate.EntityId)` and `FactionFilterTest.cs:32` the same — **0 is the documented *"positional candidate, not an entity"*
  value** and the runway templates depend on it. ⛔ And there is no spare field: `EqsResult` is pinned at **32 bytes** and its last two padding
  bytes are already spent (`Stance` CE-3135, `Kind` CE-3158, `SignatureToken` CE-3283 — *"the struct's LAST two padding bytes … the layout rails
  pin it"*).
  ⇒ 🔒 **the identity question is a DECISION with real blast radius and is recorded, with a lean and its three options, in
  [`DECISIONS_Aero.md`](../../blueprints/batches/DECISIONS_Aero.md) §1 — not guessed here.** ⭐ The lean is a TOLERANT match (which fixes
  CE-14014 on its own merits) plus fixing CE-14015 on the ASKER's side, because a world-position handle to a thing that moves is wrong however it
  is carried.
- ⇒ ① becomes a **tolerant** match instead of exact float equality — strictly more correct for terrain runways too; ② is the asker's to fix
  (② can today match the wrong runway when two thresholds are within `MatchDistance`, which no answer-side id would cure either).
- ⇒ `TryReadPair` hands the frame back with the pair, so the brain's claim, its approach and `ReturnToBase` re-pose from the frame's CURRENT
  transform — the `FrameCover.ToLocal(..., ageSeconds)` rule, which already exists and is already proved.
- ⇒ ③ and ④ ask the FRAME's pieces and the DECK's surface (CE-14004's `Surface`) instead of the terrain's prisms and bare ground.

⚠ **Honest limit:** this makes the *query* correct. It does not make a 2-second-old ANSWER correct — it makes it **re-posable**, which is the most
any cached spatial answer can be. The brain must read a framed result through the helper, never straight out of the answer; a rail pins that
(`nv-carrier-find`).

⇒ **These four rows land in slice B**, not A — ① and ② are genuine defects of the existing terrain code that a deck merely exposes, so ① is worth
fixing on its own merits whatever happens to the carrier.

## 11. AS-BUILT — CE-14005, and what the measurement CORRECTED *(`2026-12-23`, aero)*

⭐⭐ **The measurement made the claim narrower and more useful than §3 SA-R2 assumed.** SA-R2 said "a parked aircraft on a deck is an air contact".
📐 Measured against `FlightGround.OnTheGround`, which is true when **either** the model put it down (`Airborne == 0`) **or** it is within
`GroundClearanceM` of the ground and still:

| the airframe | before | why |
|---|---|---|
| one its own model LANDED on the deck (`TouchDown` → `SetAirborne(…, 0)`) | ✅ already fine | the `Airborne == 0` arm answers first and never looks at a height |
| ⭐ one PLACED on the deck — a scenario, the editor, a spawn | 🔴 **flying, 6 m up** | it reads `Airborne` **1** (the translator's default; *"only a flying order lands them"*, CE-2436's own comment) and the height arm asked the BARE TERRAIN |

⇒ 🔒 **The defect is the PLACED case only — which is exactly CE-3819's** (*"a UH-60 **placed** on the carrier's flight deck"*) and exactly what the
`nv-carrier-deck` scenario does. ⭐ That is worth writing down because it also says **why the bug was never seen at an airfield**: on the ground the
two arms agree, and only a deck separates them.

### 11.1 The fix

⭐ **One line.** `FlightGround.OnTheGround` asks `world.SurfaceZ(at.X, at.Y, at.Z)` instead of `world.GroundHeightAt(at.X, at.Y)`.
⭐⭐ **No plumbing was needed: the query it already held could answer.** `WorldQuery.Of` returns a `TerrainWorldQuery` whose `Doors` carry the
frame poses (`TerrainWorldQuery.cs:68` → `World.SurfaceZ(x, y, zHint, Doors)`), so the deck was one call away the whole time. ⛔ The function asked
was wrong; nothing was missing.

### 11.2 Measured on the way — two things worth keeping

1. ⭐ **`frame-platform`'s deck IS the frame's origin** (local z 0 — `FramedBuildings` `baseZ: 0`, as Vehicles With Decks S2 records). The rail's own
   fixture guard caught this: a first draft asserted the deck was *above* the frame origin and failed with *"was 6"*. ⚠ A deck layout's floor is at
   z 0 unless the template lifts it — **which is S2's open point for a boat whose origin is its water line**, and it will bite slice B's framed
   runway the same way.
2. ⚠ **A behaviour change outside the carrier, stated so nobody is surprised:** a flyer resting on a **roof** is now "on the ground" too, so it is no
   longer an air contact. That is the same question answered consistently (and `AirMotionSystem:222` already uses `HighestSurface` for rope holds),
   but it is a change, and the gate below is what says whether anything relied on the old answer.

### 11.3 Gates

| gate | command | result |
|---|---|---|
| the new rail | `dotnet test … --filter FullyQualifiedName~FlightGroundTests` *(`--no-build`)* | **2 / 2 passed** (CE-14005's new one + CE-2436's existing one) |
| 🔴 red-proof | the one line reverted to `GroundHeightAt`, file touched, test project rebuilt | **CE-14005 RED, CE-2436 still green** — the mutation reddens exactly the new claim and nothing else |
| the touched project | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --no-build` | **see §12.4 — one run covers CE-14005 and CE-14004** |

⚠ **The fresh VM had never restored `Fdp.Toolkits.Tests`** (`project.assets.json` missing) — the third stale-binary trap, hit and handled before any
test was believed.

## 12. AS-BUILT — CE-14004, and the two fixture lessons *(`2026-12-23`, aero)*

### 12.1 It was FIVE sites, not the three §3 SA-R1 implied — and the missed one was the worst

| site | what it decides | §3 named it? |
|---|---|---|
| `RotorcraftModel` landing detect — *"is this destination on the ground?"* | whether the landing branch runs at all | ✅ |
| the two resting-pose fallbacks (point move, route `Landing` stage) | where it sets down with no body geometry | ✅ |
| `RestOn`'s probe (`terrain?.GroundHeightAt` → `SurfaceZ`, with the body's own z as the hint — every contact point of one airframe rests on the same deck it is over) | where it sets down WITH geometry (the real case) | ⚠ implied |
| 🔴 **the TAKE-OFF climb — `top = f.Ground(pos) + HoverHeightM`** | the height it climbs to before flying | ⛔ **missed** |

⭐ **The missed one is the worse bug:** a helicopter leaving a carrier's deck computed hover height from the SEA — **below the deck it was standing
on** — so `Position.Z < top` was already false and **it never climbed at all**. ⇒ the design's "three readers" count was wrong; the rail asserts both
halves (climb away from the deck, then land back on it).

### 12.2 `MotionFrame.Surface` — and why `Ground` stays

`Surface(x, y, zHint) => Terrain?.SurfaceZ(x, y, zHint)`: the highest surface at or below the hint (`SurfaceZCore`'s `reach = zHint + StepHeight`) —
a deck, a roof or the ground. ⛔ `Ground` keeps every cruise and terrain-following use: a flyer at 2 km does not care what is on a deck, and this
costs more (R-2084). **The split is by QUESTION, not by caller.**

### 12.3 ⭐⭐ Two fixture lessons, both worth keeping — neither was a production defect

1. 🔴 **A test flyer with no TKB template can never take off again.** `StaysDown` (`RotorcraftModel.cs:610`) returns true for a body that is down
   **and** has no `BodyGeometry` — a wreck. My first rail used the plain `Drone()` helper, landed fine, and then sat on the deck for ever; I read the
   take-off path three times before instrumenting the rail, which answered it in one run. ⇒ ⭐ **the existing `Heli()` helper** (with real UH-60 gear
   contacts) is the fixture for anything about taking off, and `B7_ARouteFromTheGround_TakesOff_FliesAndLands_OnItsGear` is the shape to copy.
   ⭐ Also found: **`StaysDown` ALREADY uses `SurfaceZ`** — *"the ground, a deck, a roof"* (CE-3579). Another sibling that had solved this before the
   aircraft path did.
2. 🔴 **The 10 × 6 m `frame-platform` is smaller than the helicopter.** Resting on it, the tail wheel (6.2 m behind the reference point) hangs over
   the side and the pose sat the body at **6.42** where the deck was 6.0 + 1.75 gear. ⚠ **That is correct behaviour on a wrong fixture** — and it is
   a real cue for slice D: an airframe whose contacts are not all on the deck sits wrong, which is what deck spotting is for.
   ⇒ the rail uses the **real `cvn65-flight-deck`** (342 × 85 m, floor +19.54), the same asset CE-3818 measures.

### 12.4 Gates

| gate | command | result |
|---|---|---|
| the feature's suites (T-1) | `--filter RotorcraftModelTests\|FlightGroundTests` *(`--no-build`)* | **34 / 34 passed** |
| 🔴 red-proof ① take-off | `top`'s `f.Surface` → `f.Ground`, touched, rebuilt | **1 failed / 31 passed** — only CE-14004 |
| 🔴 red-proof ② landing detect | `groundAtDest`'s `f.Surface` → `f.Ground` | **1 failed / 31 passed** — only CE-14004 |
| 🔴 red-proof ③ resting pose | `RestOn`'s `SurfaceZ` → `GroundHeightAt` | **1 failed / 31 passed** — only CE-14004 |
| the touched project | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --no-build` | **42 failed / 6502 passed / 2 skipped of 6546**, 7 m 56 s — ⭐ **delta against the base: ZERO** |

#### 12.4a The 42 reds, confirmed pre-existing against base `9c10debc` *(and how, because the first attempt was not a fair test)*

📐 **Method.** The three touched production files were reverted to the base commit, the TEST project rebuilt (and `touch`ed — the fourth
stale-binary trap), and the eleven failing classes re-run. ⇒ **40 of them fail at the base too.**

| class | n | |
|---|---|---|
| `EngagementFigureSystemTests` | 19 | pre-existing |
| `S0IdTypesRailTests` · `S0ComponentTypesRailTests` · `S0WalkerTests` · `S0AuthoredTypesRailTests` | 12 | pre-existing (one shows a `Component ID collision: CachedSpeedComponent and TraineeOf both declare [ComponentId(294)]` — cross-test registry pollution) |
| `TransientMasterBuilderTests` · `BinaryMergerTests` *(ReplayBrowser.Federation)* | 6 | pre-existing |
| `SquadCoordinationSystemTests` · `ContentLayoutTests` | 2 | pre-existing |
| ⚠ `ThreatEvaluationParallelRailTests.P1_ThreatEvaluation_Parallel_EqualsSerial_At1_2_4_8Threads` | 1 | **pre-existing — and it is a caller of `FlightGround.OnTheGround`, so it was the one to check hardest.** Red at the base, red after, green ALONE under either |
| ⚠ `MissionDirectorSystemTests.MissionDirector_DoesNotAdvance_WhenHealthAboveThreshold` | 1 | **the only name that differed** — red in the full suite with my change, absent from the base's isolated run |

🔴 **The last row was not a fair comparison and nearly became a false "mine".** The base list came from an ISOLATED run of eleven classes; the
after list from the FULL suite. ⇒ measured both ways: it passes **alone at the base** and **alone with the change**, and fails only in a full-suite
run. **A suite-order flake, not a regression.** ⚠ Same shape as the `ComponentId(294)` collision above — this project has cross-test registry
pollution, which is what makes a bare pass/fail count useless here.

⇒ 🔒 **The checkable claim: no test fails because of CE-14004 or CE-14005.** ⛔ What this does NOT say: that the 42 are harmless, or that the
flakes are understood. They are neither mine nor fixed.

⚠ **A process note worth recording:** the first full-suite run was piped through `tail -20`, so its 43 failures were counted and their NAMES were
thrown away — a run that cannot be compared against a base is a run that has to be done again. ⇒ **capture the whole log, filter afterwards.**

## 13. CE-14006 — the shared `Aboard` marker: the design point measured BEFORE writing it *(`2026-12-23`)*

⭐ SA-R3 says "the same `FloorFrameAt` call `MarkAboard` makes". 📐 Measured, that is **not quite enough**, and the reason is a number:

| | |
|---|---|
| `CarKinematicsSystem.AboardFloorTolerance` | **0.05 m** — *"the floor tolerance of a man's step"* (`:1476`) |
| a helicopter's reference point above its deck | **1.75 m** — the UH-60's gear (`RotorcraftModelTests.RestZ`) |

⇒ 🔴 **probing `FloorFrameAt(frames, aircraftPosition, 0.05f)` would never find the deck**: the aircraft's own position is 1.75 m above it. A man's
feet ARE his position; an aircraft's are its gear. ⇒ ⭐ **the marker is given the point the body RESTS on, not the body's position** — for a walker
that is unchanged, for an aircraft it is its lowest ground contact (`BodyGeometryDto.GroundContacts`, which `RestOn` already reads).
⛔ Do NOT widen the tolerance instead: 1.75 m of slack would make a man aboard a deck he is standing well above.

### 13.1 What is already right, and needs nothing

| ⭐ | |
|---|---|
| **a carrier that carries its own layout is already excluded** | `TerrainWorld.FloorFrameAt` skips a frame whose entity is the ASKER (`Skipped`, CE-3753 H-5), and `AirMotionSystem.Step` already sets `TerrainWorld.Asker = e` (CE-13162 — *"its own hold's floor is no ground under it"*). ⇒ the C-130-carrying-its-own-hold case the decks design flagged as S4 is handled for aircraft **by code that already runs** |
| **the carry** | `CarrySystem` is unchanged — it already runs after `AirMotionSystem` and places by depth, so a jeep in a helicopter on a carrier works by construction |
| **the write is parallel-legal** | the marker writes `Aboard` on the body's OWN entity, and `AirMotionSystem.Execute` is a serial loop in `PostSimulation` (no `BatchContext`) ⇒ the structural add goes straight to the world, exactly `CarKinematicsSystem`'s serial arm. ⭐ The shared helper still takes an optional `BatchContext?` so the parallel arm is there when a caller has one |

### 13.2 Where it is called

⭐ **In `AirMotionSystem.Step`, after the model runs — ONE place, so every air model gets it** (rotorcraft AND fixed wing) rather than each model
remembering to. That is the "make hosts agree BY CONSTRUCTION" rule, and it is why slice C's fixed wing will need no marker work of its own.

## 14. AS-BUILT — CE-14006, and **CE-3819 is closed** *(`2026-12-24`, aero)*

⭐⭐⭐ **A parked helicopter now rides a sailing carrier.** That was the whole of CE-3819, and slice A's point.

### 14.1 What was built

| | |
|---|---|
| ⭐ **`Fdp.Toolkit.Terrain.AboardMarking.Mark`** — NEW, and the ONLY new type in slice A | `CarKinematicsSystem.MarkAboard`'s body lifted out whole. ⛔ Not a copy: the walker's step now CALLS it, so there is one marker for a man on a deck and an aircraft on a deck (ruling 9) |
| ⭐ **`AirMotionSystem.Step` calls it after the model** | ONE place, so rotorcraft AND fixed wing get it by construction — ⇒ slice C needs no marker work of its own. ⭐ It sits INSIDE the `TerrainWorld.Asker` scope the step already opens (CE-13162), so a carrier never boards its own deck for free |
| ⛔ **`CarrySystem`: untouched** | exactly as §3 SA-R3 predicted — it already ran after `AirMotionSystem` and already placed by depth |

### 14.2 ⭐ §13's correction, made simpler by CE-14004

§13 said the marker must be given the point the body RESTS on (an aircraft's reference point is 1.75 m above the deck against a 5 cm floor
tolerance), and proposed reading `BodyGeometryDto.GroundContacts` for it. 📐 **CE-14004's surface reader made that unnecessary:** the body is probed
at `SurfaceZ(x, y, z)` — the deck under it — and `FlightGround.OnTheGround` has *just* established the body is within `GroundClearanceM` of that
surface. ⇒ **the surface IS what it rests on, and no body geometry is needed at all.** ⭐ Worth recording as the general shape: the earlier row of a
slice often removes work from the later one, which is an argument for the slice ORDER, not just its content.

### 14.3 Gates

| gate | command | result |
|---|---|---|
| the rail | `--filter CE14006_` | ✅ **1 / 1** — `CarrySystemTests.CE14006_AParkedHelicopterOnASailingCarrier_IsAboardIt_AndRidesIt`: aboard the ship, within **1 cm** of her deck spot every frame for 2 s at 8 m/s, carried 16 m |
| 🔴 red-proof | the `MarkAboard` call removed from `AirMotionSystem.Step`, touched, rebuilt | ✅ **1 failed / 0 passed** — no marker, no ride |
| every frame / carry / flight suite | `--filter CarrySystemTests\|FrameRiderTests\|FrameReaderTests\|FramedBuildingTests\|RotorcraftModelTests\|FlightGroundTests\|FrameContactTests` | ✅ **114 / 114** — ⭐ the walker path is unharmed by sharing the marker, which is the risk this row carried |

⚠ **A fixture note:** `Locomotion` lives in `Fdp.Toolkit.Motion`, not `Fdp.Toolkit.Tkb.Domain` (only `LocomotionClass` is in the latter) — the
compiler caught it, but it is the kind of thing that reads as right.

### 14.4 What slice A does NOT yet do

⛔ **CE-14007** (the hold releases on a deck) is still open: a helicopter that LANDS on a carrier under an Unload hold has not been proved to let its
passengers out. ⛔ And the scenario rows of §7 (`nv-carrier-heli-ride` and friends) are not written — the rails prove the mechanism, R-4277 still
wants the scenarios before the feature counts as working.

## 15. AS-BUILT — CE-14007, and SLICE A IS COMPLETE *(`2026-12-24`, aero)*

### 15.1 The fix, and what it is NOT

`AirHolds.OnTheGround` (`Hrot.AI.Behaviors`) ends in a height fallback that asked `GroundHeightAt`; it now asks `SurfaceZ(p.X, p.Y, p.Z)` — the
third and last of the three readers §2 named, and the only one outside `Fdp.Toolkits`.

⚠ **Narrower than SA-R4 implied, for the same reason CE-14005 was** (§11): the arms ABOVE the fallback answer first —
`Landed` / `Unloading` / `Loading` ⇒ down, `TakingOff` / `Landing` / `Roping` / `Dropping` ⇒ flying. ⇒ a helicopter whose own model LANDED on the
deck already released its hold. **The broken case is the phase-less one** — placed, or idling after an order that set no phase — which is CE-3819's
case again. ⭐ Three rows now, same shape: *the deck only breaks the paths that fall through to a height.*

### 15.2 Gates

| gate | command | result |
|---|---|---|
| the rail + its neighbour | `--filter CE14007_\|CE13115_` *(`Hrot.SimHost.Tests`, `--no-build`)* | ✅ **2 / 2** |
| 🔴 red-proof | `SurfaceZ` → `GroundHeightAt`, touched, rebuilt | ✅ **1 failed / 0 passed** |
| the owning suite | `--filter SquadManeuverTests` | ✅ **499 / 500**, 1 m 19 s — and the delta against base AirHolds is **+1 green, my own rail** |

⭐ **The one red, checked properly rather than waved through:** `ST0_TheStochasticReaders_Allocate_ZeroBytes` — an ALLOCATION rail, which is exactly
the kind my change could plausibly have caused (`SurfaceZ` does more work than `GroundHeightAt`; R-2084). 📐 Measured three ways: it passes ALONE
with the change · its body never names `AirHolds` / `OnTheGround` / `SurfaceZ` · and with `AirHolds.cs` reverted to base the suite is **498 / 500 —
`ST0` STILL RED**, with my own rail the second. ⇒ **pre-existing and suite-order sensitive**, the same shape as `CE-15001` (two allocation rails red
under load) and `CE-5023`. ⛔ Not cleared by inference: the base run is the evidence.

⚠ **`Hrot.SimHost.Tests` had never been restored on this VM either** — the third stale-binary trap, hit a second time, on a second project. ⭐ It is
worth expecting once per project per fresh VM rather than once per VM.

### 15.3 ⭐ Slice A complete — what a carrier can now do, and what it still cannot

| ✅ now | |
|---|---|
| an airframe standing on a deck is ON THE GROUND to every one of `FlightGround`'s 8 callers | CE-14005 |
| it is no longer an AIR CONTACT to its own side | CE-14005 |
| a helicopter LANDS on a moving deck, and CLIMBS from it | CE-14004 |
| a parked aircraft is `Aboard` and RIDES the ship | CE-14006 — **closes CE-3819** |
| its hold releases on the deck, so passengers get out | CE-14007 |

| ⛔ still not | |
|---|---|
| **the §7 scenarios** | R-4277: the rails prove the mechanism; the SCENARIOS are what make the feature count as working. ⭐ This is the next thing to do, before slice B |
| the EQS finding a deck as a runway | slice B (CE-14008, CE-14009) + the four world-position defects (CE-14014…CE-14017) |
| a fixed wing recovering or launching | slice C |
| aircraft as obstacles on the deck | slice D (CE-14013) — ⭐ half-free already, §10.3 |

## 16. ⭐⭐⭐ THE SCENARIO FOUND WHAT THE RAIL COULD NOT — CE-14018 *(`2026-12-24`, aero)*

🔒 **This is R-4277's whole argument, measured on this feature.** CE-14006's rail was green, red-proved, and joined by 114 green neighbours.
The scenario `nv-carrier-heli-ride` then failed **3 of its 5 rows** on the first run.

### 16.1 What was actually wrong

📐 Measured LIVE over the debug API, with the world running: the helicopter **is** `Aboard` while the carrier is stopped
(`Aboard: {Frame: 1000, Local: [40, 10, 19.54]}`), and **loses it the moment she sails**. After 30 s under way: carrier **x 1316.1**,
helicopter **x 1323.8** — their 40 m offset down to **7.7 m**, `Aboard` gone. It was being carried about half the frames.

🔴 **The cause, exactly:** the marker asked `FlightGround.OnTheGround`, whose last clause is *"and does not move"* — **against the WORLD**
(`StillMps` 0.5 m/s). A helicopter CARRIED by a ship making 4 m/s **is** moving at 4 m/s. ⇒ un-marked → not carried → falls behind → slows →
still → re-marked → carried → … **a feedback oscillation.**

### 16.2 The rule that fixes it — and the one that does NOT

⛔ **A velocity-RELATIVE test looks right and fails**, measured: `RotorcraftModel.Hover` **zeroes a parked body's velocity every frame**, so the
body always reads 0 against the ship's 4 and the oscillation returns. ⇒ 🔒 **the body's velocity is bookkeeping; its HEIGHT over the deck is the
physical fact.**

⭐⭐ **STILLNESS TO BEGIN, PROXIMITY TO STAY.** It BECOMES aboard when its model put it down (`Airborne` 0) or it is within
`GroundClearanceM` of the floor **and still in the world**; it STAYS aboard while it is within that height of the **SAME** frame, however fast
she is going. ⭐ The entry test still guards the case stillness was for: a helicopter **skimming** a deck at 10 m/s never becomes aboard, so it
never sticks. ⭐ And taking off un-boards it by height, with no extra code.

### 16.3 ⭐ Why the rail was blind, and what it now does

The rail moved the frame **by hand** and left the carried body's velocity at **zero** — so the world-stillness clause looked satisfied. In the
product `CarrySystem` copies the carrier's velocity onto what it carries (`CarrySystem.cs:196`), which is what made the clause bite.
⇒ ⭐ **fixed in place (T-1 ③), not routed around:** the rail now gives the ship a real `SimVelocity`, lets the carry copy it, and asserts
`Aboard` **on every one of the 120 frames**, not just at the end.

### 16.4 Gates

| gate | result |
|---|---|
| the frame / carry / flight suites | ✅ **59 / 59** with the strengthened rail |
| ⭐⭐ **the scenario** `scripts/scenario-regression.sh nv-carrier-heli-ride` | ✅ **PASS, 5 / 5 rows**, 66 s — F1 aboard at the end · F2 within 1 m of its deck spot · F3 she sailed > 250 m · F4 it was CARRIED past x 1500 (the defect left it at 1290) · R1 never below the deck |

### 16.5 Two process lessons worth more than the fix

1. ⭐⭐ **A green rail plus a red scenario is the NORMAL state of a new feature here, not a surprise.** Three of five rows red, after four rows
   of green rails. ⛔ Do not report a feature as working on rails alone (R-4277).
2. ⚠ **I guessed twice before measuring** — `SimVelocity` missing, then frames missing — and both guesses cost a ~10 minute scenario run.
   The debug API answered it in one pass once the world was actually RUNNING. ⭐ And the first HTTP probe was itself worthless because the
   cluster **boots paused** (`simTime 0`, runbook §2.2) — ⇒ **check `simTime` is advancing before believing any live read.**

## 17. SLICE A'S SCENARIOS — all three PASS *(`2026-12-24`, aero)*

| scenario | rows | what it proves |
|---|---|---|
| `nv-carrier-heli-ride` | ✅ **5 / 5** | a PARKED helicopter is `Aboard` and is CARRIED 250+ m by a sailing carrier (CE-14006, closes CE-3819; found CE-14018) |
| `nv-carrier-heli-land` | ✅ **4 / 4** | it LANDS on her deck (stopped — SA-R10's easy case first), within 5 m of the ordered point, model-down, never below the deck (CE-14004) |
| `nv-carrier-heli-launch` | ✅ **4 / 4** | it TAKES OFF from her deck while she is under way, climbs past 100 m, stops being aboard, never drops below her deck (CE-14004, CE-14018) |

### 17.1 ⛔ CE-14020 — a GROUND move ordered on an AIRCRAFT flies it into the sea

🔴 The launch scenario failed its first run — *not* an engine defect in slice A, but a trap I walked into and a scenario author will too.
📐 Measured LIVE: ordered `MoveToLocation` (the GROUND move) to `[1290, 530, 170]`, the helicopter left the deck and **descended to z 0 — the sea** —
then flew to the target's x, y **at sea level** and reported ARRIVED. Its ordered height was discarded: a ground move resolves its destination to the
SURFACE, which over deep water is 0.

⭐ **The aircraft's own move is `AirPlatformMove`** (120 m AGL by design). 📐 Same point, same helicopter: 0 → 36 → 85 → **116.9 m**, arrived.
⇒ the scenarios use it, and the trap is filed as **CE-14020** rather than worked around silently.

### 17.2 ⭐ What the three scenarios cost, and what they bought

⭐⭐ **Two defects and a trap, none of which the rails could see:**
**CE-14018** (the carried aircraft oscillated off its deck — a green rail, 114 green neighbours) · **CE-14020** (a ground move on an aircraft) ·
and **CE-14019** (a scenario run deletes a committed terrain preview), found only because the tree was checked after a run.
⚠ Against that: **four scenario runs were spent on my own guesses** before I measured anything (a missing `SimVelocity`, then frames, then an
order kind). 🔒 **The debug API answered each in one pass once the world was RUNNING** — and the first attempt to use it was worthless because the
cluster **boots paused** (`simTime 0`). ⇒ ⭐ **measure first, and check `simTime` is advancing before believing a live read.**

## 18. CE-14008 — HOW the framed runway is built, measured before building it *(`2026-12-24`, aero)*

⭐ §3 SA-R5 promised *"nothing downstream changes: `FindRunways`, `FindParkingSpots`, the claim, `ReturnToBase` and the editor's warnings all take
a `TerrainRunway` and keep taking one."* 📐 **Two measurements decide how that can be kept.**

### 18.1 The two facts

| # | measured | consequence |
|---|---|---|
| **①** | `TerrainRunway` is an **immutable class**: *"Built once with the world and immutable; **every member is allocation-free**"*. `A`, `B`, `Width` are get-only and `Length`, `Along`, `PadSide`, `PadRun`, `SpotsPerPad` are all derived **in the constructor** | a runway whose thresholds move each tick cannot be the same object unless something re-poses it |
| **②** | 🔴 **`Airfields.Table` is called ON THE HOT PATH** — `FixedWingModel.Airfield.cs:43` and `AirMotionSystem.cs:225`, inside the motion step, **every frame per air body** | ⛔ **constructing a posed `TerrainRunway` per call is forbidden** (R-2084: nothing per-frame per-entity that need not be). That is the obvious implementation, and it is wrong |

### 18.2 ⭐ The lean: ONE instance per framed runway, RE-POSED once a tick in the serial pre-pass

- `TerrainRunway` keeps its **local** `a`/`b` and gains an internal `Repose(in FramePose)` that recomputes only the **pose-dependent** members —
  `A`, `B`, `Along`, `PadSide`. ⭐ `Length`, `PadRun` and `SpotsPerPad` are **pose-invariant for a rigid frame** and stay exactly as built.
- It is reposed **once per tick per framed runway**, in the serial pre-pass that already builds `FramePoses` — ⛔ never per asker.
- `TerrainWorld.Runways` / `Airfields.Table` then answer terrain runways ∪ the framed ones, already posed.

| ✅ this buys | |
|---|---|
| **zero steady-state allocation** | one long-lived object per framed runway; `Repose` writes fields |
| **consumers genuinely unchanged** | they still receive a `TerrainRunway` whose `A`/`B` are world points — SA-R5's promise kept, not weakened |
| **immutability where it mattered** | it was immutable so that readers could trust it mid-solve; reposing in a serial pre-pass, before any reader runs, preserves exactly that |

⛔ **Rejected:** a fresh `TerrainRunway` per call (②: hot path) · a `(local, pose)` pair returned to consumers (breaks SA-R5 — every consumer would
transform) · making `Airfields.Table` allocate a combined list per call (same hot-path objection; the combined list is built once a tick too).

⚠ **To measure when building:** whether anything caches a `TerrainRunway` reference ACROSS ticks and would see it move under it. The readers found
so far all take it within one solve, but `HomeRunway` stores a NAME (`HomeRunwayDetailsView.cs:74` looks it up each draw), which is the right shape
— confirm there is no stored reference before relying on this.

### 18.3 Why this is written down before any code

🔒 The first draft of §10.4 was WRONG about `EqsResult.EntityId` and got as far as the design before measuring caught it
([`DECISIONS_Aero.md`](../../blueprints/batches/DECISIONS_Aero.md) §1). ⭐ The same half-hour of measurement here turned *"give `TerrainRunway` a
frame"* — which reads as a one-line change — into a hot-path constraint and a re-pose pass. ⇒ **the INVENTORY-before-design rule earning its keep
twice in one night.**

### 18.4 AS-BUILT — the re-pose, first piece *(`2026-12-24`)*

⭐ **Built exactly to §18.2, and the measurement §18.3 asked for was done first:** ⛔ nothing on the sim side stores a `TerrainRunway` across
ticks — `HomeRunwayOps.Find` looks one up **by name** each call (the shape §18.2 predicted), `RunwayChecks.RunwayOf` returns one per call, and the
only holder of a reference, the editor's `RunwayParking.ParkSpot`, is transient to a placement gesture. ⇒ the re-pose is safe.

| | as built |
|---|---|
| **the framed constructor** | `TerrainRunway(label, frame, localA, localB, width)` — stores the frame and the LOCAL thresholds, and otherwise builds exactly as a terrain runway does |
| **`Repose(in FramePose)`** | writes `A`, `B`, `Along`, `PadSide` only. ⛔ `Length`, `PadRun`, `SpotsPerPad`, `Width` are left alone — invariant under a rigid frame, so they never drift |
| **a terrain runway** | `Frame` is `Entity.Null` and `Repose` **does nothing** — railed, so a stray call can never move the field |
| ⭐ **every derived member** | `ToLocal`, `At`, `HeightAt`, `OnStrip`, `OnPad`, `Spot`, `Threshold`, `Heading` all read `A`/`Along`/`PadSide`, so they are correct again with **no further work** — which is what keeps SA-R5's "consumers unchanged" promise literal |

**Gates:** rail `TerrainRunwayTests.CE14008_AFramedRunway_FollowsItsShip_AndItsInvariantsDoNot` — the ship sails 400 m and turns 90°, the thresholds
and the bearing follow, the invariants do not, `At(10, 20)` lands where she now is, her old centreline is no longer on the strip, and a terrain
runway ignores a `Repose`. ✅ **36 / 36** across `TerrainRunwayTests`, `RunwayQueryTests`, `RunwayChecksTests`, `RunwayProcedureTests`.
🔴 **Red-proved:** the bearing recompute dropped from `Repose` ⇒ **1 failed / 7 passed**, only the new rail.

⚠ **A stale binary nearly reported this green:** the first build of the rail FAILED (`Assert.Equal` has no precision overload for `Vector3`) and
`dotnet test --no-build` then ran the PREVIOUS dll and printed **"Passed! 7"**. ⇒ ⭐ **read the build's error count before believing a test line** —
the fourth stale-binary trap wearing a new coat.

⏭ **Still to build for CE-14008:** the once-a-tick re-pose pass beside `FramePoses`, and `Airfields.Table` / `EqsRunway.Table` answering terrain ∪
framed. ⛔ Neither is started; the piece above is self-contained and changes no behaviour for a terrain runway.

## 18.5 ⛔ §18.2 WAS PARTLY WRONG — there is no serial pre-pass, and a shared mutable runway would be RACED *(`2026-12-24`, measured)*

§18.2 said the framed runway is *"re-posed once a tick in the serial pre-pass that already builds `FramePoses`."* 📐 **Measured: no such pass
exists, and the shape that does exist breaks the plan in a worse way.**

| # | measured | consequence |
|---|---|---|
| **①** | `FramePoses.Of` is **lazy and CACHED, per view PER THREAD** — `[ThreadStatic] Slot[] t_slots`, `SlotsPerThread = 4`, refilled only when a stamp moves (`SimTransform`, `FramedBuilding`, openings, doors). It is called from READERS (`TerrainObjects.Of`, `FrameContacts`), not from a pre-pass | ⭐ there is a natural re-pose moment — inside `Fill`, i.e. exactly when a pose changed, with no per-asker cost. §18.2's *when* is right; its *where* was invented |
| **②** | 🔴 **those tables are PER THREAD** | ⛔ a framed `TerrainRunway` living in the shared `TerrainWorld.Runways` and reposed from a per-thread table is **written by several threads at once** — a data race, and exactly what the parallel rule exists to stop. ⛔ **The first piece I built is safe only because nothing calls `Repose` yet** |

### ⭐ The revised lean: the posed runway lives in the PER-VIEW TABLE, not in the world

- a framed runway's **local** definition belongs to the deck layout (CE-14009) and is shared and immutable;
- the **posed instance** is created and reposed inside `FramePoses.Fill`, so there is **one per table** — per view per thread — and no two threads
  ever touch the same object;
- `Airfields.Table` / `EqsRunway.Table` answer **terrain ∪ that table's framed ones**, with the combined list built in `Fill` too, so the hot path
  (②'s objection in §18.1) still allocates nothing per call.

⚠ **What this costs:** a framed runway object per thread per view instead of one. For a handful of carriers that is nothing; for a fleet it is worth
measuring. ⛔ Not a reason to share one and lock — the per-entity parallel rule is explicit that a lock around per-entity work is the wrong answer.

### 🔒 Why this is recorded instead of built

This is the **third** design claim of mine that measurement has overturned tonight — after `EqsResult.EntityId` *"is free"* and *"CE-14014/16/17 are
independent"*. ⭐ The piece already pushed (the framed constructor and `Repose`) stands: it is self-contained, railed, red-proved, and changes
nothing for a terrain runway. ⛔ **The wiring does not, and building it on a premise I have just disproved is how the earlier two got as far as they
did.** ⇒ next session starts from this section, not from §18.2.

## 18.6 ⛔ A FRAMED RUNWAY CANNOT USE THE GENERIC PADS — measured before writing the template field *(`2026-12-24`)*

📐 **The carrier's deck** (`cvn65-flight-deck.building.json`): footprint **x −171.1 … 158.8, y −42.3 … 42.3** — about **330 × 85 m** — with the
ISLAND at **y ≈ −27, x −60 … −28** (CE-3818's rail probes exactly there).
📐 **`TerrainRunway`'s pads** are sized for a land airfield: `PadLength 160`, **`PadDepth 65`**, `SpotOffset 45`, `SpotPitch 25`, and they lie
**RIGHT of A→B** — for a centreline strip A(−160, 0) → B(150, 0) that is the **−Y** side.

| 🔴 what that gives on a deck | |
|---|---|
| **the pads fall in the sea** | the deck's half-width is **42.3 m**; a pad reaches **65 m** from the strip's edge, and a parking spot sits **45 m** out. Both are over the side |
| **and on the island** | the −Y side is where the island stands, so the near end of the pad runs through it |

⇒ 🔒 **A framed runway declares a STRIP and nothing else. Its generic pads and spots must be suppressed, not inherited.** Deck parking is
**CE-14013**'s (deck spotting), which is a different problem with different numbers — not `TerrainRunway`'s pads with a smaller offset.

⚠ **And this reaches further than CE-14009:** `FindParkingSpots` on a framed runway would answer spots **in the water**, so the parking half of
CE-14015 and CE-14017 is meaningless on a deck until this is settled. ⭐ The RUNWAY half (`FindRunways`, the claim, the length rules) is unaffected.

### Why this stopped the build rather than being coded round

⭐ Writing `"runway": {...}` into the deck template was two lines away. 📐 One measurement of the footprint against `PadDepth` showed it would have
shipped an asset whose derived parking is **40 m off the ship's side** — the kind of thing that looks right in a diff and is found later by a
scenario. ⇒ filed as **CE-14021**, and CE-14009 waits on its answer.

### 18.6a AS-BUILT — CE-14021 *(`2026-12-24`)*

⭐ The framed constructor forces **`PadRun = 0`, `SpotsPerPad = 0`**. ⇒ `ParkingSpotsGenerator`'s emit loop (`k < r.SpotsPerPad`) produces nothing
and `OnPad` / `PadOf` answer nothing, so **`FindParkingSpots` answers nothing for a framed runway BY CONSTRUCTION** — not by a filter that could be
forgotten. ⛔ The STRIP is untouched: `Length`, `OnStrip`, `At`, `Heading`, the length rules and the claim all work exactly as ashore.

**Gates:** rail `TerrainRunwayTests.CE14021_AFramedRunway_OffersNoPadOrSpot_AndTheFieldKeepsIts` — the deck reports no pad and no spot, her strip
still works, and **a terrain runway keeps its pads unchanged** (the point being that nothing ashore moves). ✅ **37 / 37** across the four runway
suites. 🔴 **Red-proved:** the two zeroing lines removed ⇒ **1 failed / 8 passed**, only the new rail.

⭐ **This unblocks CE-14009** — the deck template may now declare its runway without shipping parking in the sea.

## 19. AS-BUILT — CE-14009, the deck layout declares its runway *(`2026-12-24`, aero)*

⭐ `FramePieces.Runway` — a `FrameRunwayDef(Label, LocalA, LocalB, Width)` parsed from the template's optional top-level `runway`
(`{"a":[x,y], "b":[x,y], "width":m}`), at the template's `frameZ`. ⭐ Built beside `PathsAboard`, whose opt-in shape it copies exactly (CE-3620) —
⛔ no new asset kind, no new descriptor, no wire value, as SA-R6 promised.

| | as built |
|---|---|
| **the carrier** | a **310 m** centre-line strip, **30 m** wide, at **+19.54** — `a [-160, 0]`, `b [150, 0]`. It clears her ISLAND, which stands to starboard at y ≈ −27, x −60…−28 (CE-3818's rail probes exactly there) |
| **the ONE length / width rule, as ashore** | the parse REFUSES a declaration under `TerrainRunway.MinLength` (300 m) or `MinWidth` (10 m) and answers null — the same numbers a field is held to, not a second set |
| ⛔ **a local definition, not a runway** | the template is shared by every instance of it, so the POSED `TerrainRunway` belongs to a frame and a view (§18.5), never to the template. ⭐ This is what keeps the per-thread correction of §18.5 possible at all |
| ⭐ **every other template** | declares none and gets null — railed, so the field cannot leak into ordinary buildings |

**Gates:** rail `FrameReaderTests.CE14009_TheCarriersDeck_DeclaresItsRunway_AndAPlainTemplateDoesNot` — the thresholds, the width, the 310 m length,
the island clearance, and `frame-platform` answering null. ✅ **48 / 48** across `FrameReaderTests` + `TerrainRunwayTests`. 🔴 **Red-proved:** the
`runway` object removed from the asset ⇒ **1 failed / 0 passed**.

⏭ **What remains for slice B:** §18.5's `Fill`-side posing (per view, per thread — never the shared world), then `Airfields.Table` /
`EqsRunway.Table` answering terrain ∪ framed, then the EQS rows (CE-14014…CE-14017) which only then become red-provable.

## 20. AS-BUILT — the posing pass, built to §18.5's CORRECTED plan *(`2026-12-24`, aero)*

⭐ `FramePose.Runway` — the POSED `TerrainRunway` of a frame whose layout declares one, **in the per-view per-thread table**, made inside
`FramePoses.Fill` and re-posed on every refill.

| | as built, and why it is this way |
|---|---|
| ⭐⭐ **in the table, not in `TerrainWorld.Runways`** | §18.5's correction: those tables are `[ThreadStatic]`, so one shared mutable runway re-posed from several of them would be **written by several threads at once** |
| ⭐⭐ **the SAME object while the slot keeps the entity** | `Fill` already reuses `p.Pieces` that way; the runway follows it. ⇒ **a refill allocates no runway**, which is what the hot path needs (`Airfields.Table` is read every frame per air body) — ⭐ pinned by `Assert.Same(r0, r1)` across a move |
| ⭐ **re-posed exactly when a pose changed** | `Fill` runs only when a stamp moved (§18.5 ①), so this is §18.2's *"once a tick"* with the *where* corrected |
| ⛔ **a frame that declares none gets null** | railed with `frame-platform` beside the carrier in one table |

**Gates:** rail `FrameReaderTests.CE14008_TheCarriersRunway_IsPosedInTheTable_AndFollowsHer` — her strip starts at world x 840…1150 at z 19.54, she
sails 400 m and turns 90°, the thresholds follow to (1400, 340) … (1400, 650), her new centreline is on the strip and her old one is not, the
runway object is the SAME instance, and it carries CE-14021's zero pads. ✅ **69 / 69** across `FrameReaderTests`, `TerrainRunwayTests`,
`CarrySystemTests`. 🔴 **Red-proved:** the `Repose` call dropped from `Fill` ⇒ **1 failed / 39 passed**, only the new rail.

⏭ **One piece left before the EQS rows:** `Airfields.Table` / `EqsRunway.Table` answering terrain ∪ the view's framed runways. ⚠ Both are on the
hot path, so the combined list must be built in `Fill` too — ⛔ never per call.

## 21. AS-BUILT — the table accessors: a carrier IS a runway the EQS finds *(`2026-12-24`, aero)*

⭐⭐⭐ **SA-R5's promise is now literal and proved:** `FindRunways` answers a carrier's flight deck while she sails, and **the EQS did not change** —
the generator, the usable test and the pair reader all take a `TerrainRunway` and keep taking one.

| | as built |
|---|---|
| `FramePoses.RunwaysWith(terrain)` | the terrain's runways ∪ this view's framed ones. ⭐ **No deck in the view ⇒ the terrain's own list, returned unchanged** — so the common case costs nothing on a path read every frame per air body |
| **with a deck** | the combined list is built **ONCE PER FILL** and handed to every asker after that (keyed on the terrain list it was built from). ⛔ Never per call |
| `Airfields.Table` · `EqsRunway.Table` | both widened to ask it; every consumer downstream is untouched |

**Gates:** rail `RunwayQueryTests.CE14008_FindRunways_AnswersACarriersDeck_WhileSheSails` — her deck comes back **as a PAIR** like any runway
(x 4840 … 5150 at z 19.54, the pair's distance **= her 310 m length**), she sails 600 m north and the answer **follows her**, an asker ashore still
gets the land runways, and the table is **2 land + 1 deck**. 🔴 **Red-proved:** `Table` put back to `world.Runways` ⇒ **1 failed / 4 passed**.
✅ **98 / 98** across the six runway / frame / carry suites, twice.

⚠ **Reported honestly:** one run of those 98 showed **a single failure I could not name** — my command had piped the output through a grep that
discarded the test name, the same mistake as §17.2's `tail`. Two further runs were **0 / 98**. ⇒ I cannot call it reproduced, and I will not call it
nothing: it is unidentified, and the next full-suite run should be read with that in mind.

### 21.1 ⛔ CE-14022 — a STAGED copy of a building template shadows the edited one

🔴 The rail failed first, and the cause was neither the code nor the fixture's geometry. 📐 There are **two** copies of the deck template:
`assets/buildings/cvn65-flight-deck.building.json` (**tracked by git** — the one CE-14009 edited) and
`data/shared/assets/buildings/cvn65-flight-deck.building.json` (**untracked**, written by a scenario run's staging). ⭐
`TerrainAssets.DefaultSharedBuildingsRoot` resolves to the latter, so a world with **no `SourceFolder`** read the **stale staged copy** and the deck
declared no runway.

⇒ ⭐ the rail now sets `SourceFolder`, which is what makes `FrameAssets` search the source tree's `assets/buildings` first — the reason
`FrameReaderTests` (CE-14009's own rail) passed while this one failed. ⚠ **The trap is general:** edit a shared building template, and anything
resolving through the NAS root keeps the old one until the staging is refreshed. Filed as **CE-14022**.

## 22. AS-BUILT — CE-14016, and a CORRECTION to CE-14014's framing *(`2026-12-24`, aero)*

### 22.1 CE-14016 — a closed deck is now closed

🔴 `RunwayUsableTest.ExecuteBatch` looped **`world.Runways`** — the TERRAIN's list. A framed runway is not in it, so **a deck was never examined at
all** and a blocked strip would still have been offered. ⇒ it now loops the **same table the generator answered from** (`EqsRunway.Table`).

**Gates:** rail `RunwayQueryTests.CE14016_ASolidOnACarriersDeck_ClosesHerStrip` — a clear deck answers; a solid standing on her strip and rising
above it leaves the answer EMPTY. ✅ **99 / 99** across the six suites. 🔴 **Red-proved:** the loop put back to `world.Runways` ⇒ **1 failed /
5 passed**.

⚠ **What this does NOT yet cover:** `Usable` scans `world.Prisms`, the TERRAIN's solids. The carrier's own ISLAND is a **frame piece**, so it still
does not close anything — it happens not to matter, because the declared strip is on the centre line and the island is at y ≈ −27 (CE-14009), but a
layout whose strip crossed its own structure would not be caught. ⭐ Named here rather than left implicit.

### 22.2 ⛔ CE-14014's "fragile exact equality" is WEAKER than §10.3 claimed — measured

§10.3 ① said `RunwayUsableTest.IsEndOf`'s `p == EqsRunway.Flat(r.A)` *"matches nothing the moment the threshold is computed twice from a pose."*
📐 **Measured, that does not happen in a solve:** `RunwayEndsGenerator` emits `table[i].A` and the usable test now reads `table[k].A` — **the same
posed object, in the same solve, so the floats are identical by construction.** And `FramePoses` refills only when a stamp moved, which does not
happen between a generator and its filters.

⇒ 🔒 **CE-14014 is a LATENT fragility, not a live defect.** It would bite only if a future caller re-derived a threshold rather than reading the
table's object. ⚠ That lowers its priority and it should lower the weight given to it in
[`DECISIONS_Aero.md`](../../blueprints/batches/DECISIONS_Aero.md) §1 — ⭐ **CE-14015 (a world-position handle to a thing that MOVES, held ACROSS
solves) remains the real one**, and it is still the asker's problem, which is what the §1 lean already says.

## 23. CE-14017 is MOOT, CE-14023 is LATENT — and a rail that proved nothing *(`2026-12-24`, aero)*

### 23.1 ⛔ CE-14017 has no content left — closed without code

📐 `ParkingSpotsGenerator`'s **both** branches end in `Emit(table[i], …)`, and `Emit` loops `k < r.SpotsPerPad` — which **CE-14021 forces to 0 for
a framed runway**. ⇒ **a deck can never produce a parking candidate**, so `SpotClearTest.Steep` never sees one and *"it measures the seabed under a
deck"* can no longer happen. ⭐ The same argument retires the PARKING half of CE-14015. ⛔ No code was written: the row was dissolved by an earlier
row, and checking that before building is the whole point of asking *"does this row still have content?"*

### 23.2 ⚠ CE-14023 — real, but LATENT, and my first rail PROVED NOTHING

🔴 Reading that generator turned up a hole **CE-14021 itself opened**: the named branch does `Emit(…); break;` on the first threshold within
`MatchDistance`, so a runway with **no spots** would answer nothing **and stop the one with spots being considered**.

📐 **But measured, a CARRIER cannot trigger it:** `RunwaysWith` puts the terrain's runways **first**, so a deck is never matched before a field.
🔴 **My first rail used a deck and stayed GREEN with the guard removed** — a rail that cannot go red is worse than no rail, because it reads as
assurance. ⇒ rewritten to use a **spotless TERRAIN runway** sharing the field's threshold (a 40 m stub: `PadRun` 20 m, under one `SpotPitch`), which
is the case the guard actually protects.

**Gates:** rail `RunwayQueryTests.CE14023_ASpotlessRunway_DoesNotHideASpottedOnesSpots`. 🔴 **Red-proved properly this time:** the guard removed ⇒
**1 failed / 0 passed**. ✅ **100 / 100** across the six suites.

### 23.3 🔒 The habit this round is really about

⭐ Three rows in a row were settled by *measuring the row itself* rather than building it: **CE-14014 latent** (§22.2), **CE-14017 moot** (§23.1),
**CE-14023 latent and mis-railed** (§23.2). ⚠ In each case the first framing was mine and wrong, and the cost of checking was minutes.
⛔ The one that would have done real harm is §23.2's: a green rail asserting a defect that could not occur.

## 24. AS-BUILT — CE-14012, THE LENGTH RULE *(`2026-12-24`, aero; R-14001)*

🔒 **User:** *"the land and takeoff should support short runway on the carrier somehow, could be a simplification, does not need to be high
fidelity."* ⇒ §9's rule, built.

| | as built |
|---|---|
| `TerrainRunway.TakeOffRunAvailable` · `LandingRunAvailable` | the run the strip MAKES AVAILABLE. ⭐ **Ashore they are simply `Length`**, set in the one constructor, so nothing on land changes by construction |
| the deck declares them | `runway.takeOffRun` / `runway.landingRun` beside CE-14009's thresholds — the carrier's are **1 800 m each**: what her catapult and wire are worth in runway |
| `Airfields.LongEnoughToTakeOff` · `LongEnoughToLand` | compare against those instead of `Length` — ⭐ the **two-token change** §9.3 promised, and it reaches the muscle's refusal, the editor's warnings, `RunwayChecks` and the brain's claim at once |
| ⛔ what is NOT simulated | no wire, no hook, no catapult shuttle, no second set of numbers for decks |

**Gates:** rail `TerrainRunwayTests.CE14012_ACarriersDeck_AcceptsAJetItsLengthWouldRefuse_AndStillRefusesATransport` — her steel is **310 m**, her
catapult **1 800 m**; a jet needing 1 500 m is **accepted**, a transport needing 2 400 m is **refused**, and a land runway's available run is still
its own length with both verdicts unchanged. ✅ **81 / 81**. 🔴 **Red-proved:** both rules put back to `r.Length` ⇒ **1 failed / 0 passed**.

⭐ **The aircraft type was not touched.** The same jet needs 1 800 m ashore and launches from 310 m afloat, *because the runway said so* — which is
what makes the refusal meaningful rather than a special case.

### 24.1 ⭐ A find that makes CE-14010 much smaller

📐 `Flight.cs:52` — **`RollAccel => VrMps² / (2 × TakeOffRun)`**. The ground roll's acceleration is **already derived from the take-off run**.
⇒ ⭐ if the roll takes the RUNWAY's available run instead of the type's, the catapult acceleration **falls out of the existing formula** — no
substituted constant, no new physics. ⚠ Unmeasured: whether `FixedWingModel.Airfield`'s roll reads `p.TakeOffRun` directly (it does at `:207` for
the "lined up" check) and what else that number drives. ⇒ **the first thing to measure when CE-14010 starts**, not an assumption to build on.

## 25. CE-14010 — measured to two sites, and §9.3's SIGN was inverted *(`2026-12-24`, aero; plan, not built)*

### 25.1 The measurement §24.1 asked for

| site | what it does | what a deck needs |
|---|---|---|
| `FixedWingModel.Airfield.cs:250` | `s.Speed = min(s.Speed + p.RollAccel·dt, Top(p))` — the ground roll, at the **TYPE's** acceleration | the **catapult's** acceleration |
| `:207` | `if (lined && left < p.TakeOffRun * 1.05f) { backtrack and taxi }` — "is enough runway left?" against the **TYPE's** run | on a 310 m deck with a 1 500 m type this is ALWAYS true ⇒ 🔴 **a jet would taxi back and forth for ever and never roll** |
| `r.Length` at `:140 :198 :204 :348 :446 :487 :538` | the PHYSICAL strip — geometry, lining up, the threshold, the slope | ⭐ correct as they are; a deck's physical length is exactly what they want |

### 25.2 🔴 §9.3's sign was INVERTED, and the existing formula already says so

§9.3 proposed *"a `LaunchAccelMps2` sized so the aircraft reaches flying speed by the bow"*, and §24.1 cheered that `RollAccel = Vr² / (2 ×
TakeOffRun)` would make it fall out of the run. 📐 **It falls out of the wrong number:** a LARGER run gives a SMALLER acceleration. Feeding the
catapult's 1 800 m in would make the aircraft accelerate **more gently** and roll off the bow at taxi speed.

⇒ 🔒 **The correct reading: the ACCEPTANCE rule uses the run AVAILABLE (CE-14012, built); the PHYSICS uses the PHYSICAL distance.** On an assisted
strip the roll's acceleration is `Vr² / (2 × the physical roll distance)` — which is what *"airborne by the bow"* means, and it is the same formula
with `r.Length` where the type's run would be.

### 25.3 The plan — two bounded edits, both with `r` already in scope

```
assisted := r.TakeOffRunAvailable > r.Length
:250   accel := assisted ? max(p.RollAccel, vr² / (2 · (r.Length − LineUpM))) : p.RollAccel     // the catapult only ever ADDS
:207   need  := assisted ? min(p.TakeOffRun, r.Length) : p.TakeOffRun                           // a deck needs its own length, not the type's
```
⚠ **To rail:** a fixed-wing take-off from a framed runway — `RunwayProcedureTests`' fixture, which is heavier than anything used so far in this
programme. ⭐ The realism row is **airborne before the bow** and **never above `Top(p)`** (§9.4).

### 25.4 🔒 Why this is recorded and NOT built in this session

⛔ This is the **fixed-wing motion model**, and a wrong acceleration is both sim-critical and subtle — it would look like flight. ⚠ The session has
run ~12 hours, the rail needs the heaviest fixture in the programme, and §25.2 is the **fifth** time measurement has reversed one of my own
structural claims tonight. ⇒ ⭐ the measurement IS this row's work for now: the next session starts from two named lines and a corrected sign, not
from a sketch. ⛔ Landing an unprovable acceleration at the end of a long session is exactly the trade this design keeps arguing against.

## 26. CE-14011 — HALF of it needs the §1 decision, measured *(`2026-12-24`, aero; not built)*

📐 `Airfields.IntoWind(world, a, b, out end)` takes **two points**, and its four call sites split cleanly:

| caller | has | can it know the ship? |
|---|---|---|
| `FixedWingModel.Airfield.cs:187` (the motion node) | the `TerrainRunway` | ✅ yes — `r.Frame` is right there (CE-14008) |
| `ReturnToBaseBehavior.cs:234`, `AirfieldUse.cs:152` (the brain) | only the thresholds `a`, `b` **from an EQS answer** | ⛔ **no** |

⇒ 🔒 **The brain cannot apply wind-over-deck, because an EQS answer does not say which frame a threshold belongs to.** That is precisely
[`DECISIONS_Aero.md`](../../blueprints/batches/DECISIONS_Aero.md) §1 / CE-14015 — ⭐ **so that decision is no longer bookkeeping: a feature now
depends on it.**

⛔ **And the motion node's half alone is not worth building.** Its `IntoWind` is the fallback *"its own pick when no end is named"*; for a
brain-driven aircraft the brain NAMES the end through the claim, so a carrier's end would still be chosen without her deck wind. ⇒ building the
half that cannot change the behaviour would look like progress and deliver none — the same judgement that closed CE-14017 (§23.1).

⭐ **What the full row needs, once §1 is answered:** apparent wind = true wind **minus the ship's velocity** (a ship steaming at 4 m/s into still air
makes 4 m/s of wind over her deck, from ahead), then the existing `along` test unchanged — one term, exactly as §3 SA-R8 said.

## 27. AS-BUILT — CE-14014 + CE-14015, and the stopgap's MEASURED LIMIT *(`2026-12-24`, aero; user approved option A)*

### 27.1 The tolerant match (CE-14014)

`RunwayUsableTest.IsEndOf` compared a candidate to a threshold by **exact float equality**; it now matches within `TerrainRunway.MatchDistance`,
the rule its sibling `TerrainRunway.Matches` always used. ⚠ **No red-proof, and that is honest, not an omission:** CE-14014 is latent by
construction (§22.2), so no rail can redden it without a contrived seam. 🔴 I wrote one that used a nudged asker position, saw it would pass either
way, and **deleted it** — a rail that cannot fail is worse than none.

### 27.2 The re-anchor (CE-14015) — and what the FIRST rail proved

🔒 **Why asking more often is not the cure** (the user's question, measured): a runway's identity across this system **is** its two world endpoints
within 5 m — `RunwayClaims.On` (`:24-26`) decides two claims are the same runway that way, `AirfieldUse.cs:147` is how a plane recognises its OWN
claim, and `:149` says the named end must never move once named. ⇒ every re-ask returns a different point, so a plane would stop recognising its own
claim and two planes that asked a second apart would believe they are on different runways and **both claim her**. ⛔ More asking makes it worse.

⭐ So instead `Airfields.ReAnchor(world, ref a, ref b)` refreshes a handle onto the runway's **current** pose, called from the ONE funnel
(`AirfieldUse.RunwayOf`, all three paths) and before the parking ask. Every holder re-anchors onto the same posed object each tick, so they
**converge** instead of diverging.

| ⛔⛔ THE LIMIT, found by my own rail | |
|---|---|
| 📐 My first version moved her **60 m** and **FAILED** | `ReAnchor` is a TOLERANT MATCH: 60 m is 12× the 5 m key, so there is nothing left to match |
| ⇒ it refreshes a handle re-read **every tick** (0.5 m at 30 kn, 30 Hz) ✅ | ⛔ it **cannot** recover one held across the 2 s EQS ask→answer gap — 16 m out, names nothing |
| ⇒ 🔒 **the stopgap does NOT fix CE-14015 as filed** | ⭐ the rail now asserts BOTH halves, so nobody reads it as a cure |

### 27.3 ⇒ Only the frame-relative form actually fixes it

⭐ Hold the handle as **frame + local offset**, exactly as `Aboard { Frame, Local, LocalYaw }` already does for every carried vehicle: identity stops
being a position that rots, two planes agree because they name the same ship and the same offset, and ashore `Frame` is null and local = world, so
nothing on land changes. ⚠ It widens `CoverClaim` / `HomeRunway` / `ReturnToBaseState` — ⭐ cheaper than feared, since `CoverClaim` is **not
recorded** (`AirfieldUse.cs:22`: *"not saved, so a reload asks again"*). ⇒ **filed as CE-14024**, and it is the row CE-14013 (deck spotting) will
want anyway.

**Gates:** rail `RunwayQueryTests.CE14015_AHandleToASailingDeck_IsReAnchoredOntoHerCurrentPose` — one tick on she re-anchors in the caller's order,
60 m on she names nothing, and a handle to open country is left untouched rather than snapping to the nearest strip. 🔴 **Red-proved:** the
write-back removed ⇒ **1 failed / 0 passed**. ✅ **525 / 525** brain suites (`ReturnToBaseTests`, `RunwayClaimsTests`, `SquadManeuverTests`),
**154 / 154** mine.

## 28. DESIGN — CE-14024 (a frame-relative runway handle) + CE-14013 (deck spotting) *(`2026-12-24`, aero; user approved both)*

`build-state: READY-TO-BUILD`

### 28.1 INVENTORY

| query | result |
|---|---|
| `search_graph` `.*(ParkingSpot\|SpotClear\|DeckSpot\|Aboard\|CoverClaim\|HomeRunway).*` label `Class` | **20** — `Aboard`, `CoverClaim` (in 46), `HomeRunway` (in 24), `FindParkingSpots`, `ParkingSpotsGenerator`, `SpotClearTest`, `RestAboard`, `StowedAboard`, `MoveAboardExecutor`, the `EntityAboard` translators, `HomeRunwayOps`, `HomeRunwayDetailsView` |
| grep `RunwayA` (production) | **7 files** — `AirfieldUse` (12), `ReturnToBaseBehavior` (10), `HomeRunwayOps` (3), `HomeRunway` (2), `RunwayClaims`, `CoverClaim`, `HomeRunwayDetailsView` |
| ⭐ `ClaimUse.Parked` | **already declared** (`CoverClaim.cs:46`) and unused by aircraft — slice D's claim needs no new enum member |

### 28.2 🔒 THE SPLIT IS FORCED BY AN EXISTING RULING, NOT BY TASTE

📐 Measured, and it decides the whole design:

| holder | policy | may it hold a frame ref? |
|---|---|---|
| `CoverClaim` | `[DataPolicy(NoScenario)]` (`:19`) | ✅ **yes** — the same policy `Aboard` has |
| `ReturnToBaseState` | a brain blackboard, runtime only | ✅ **yes** |
| `HomeRunway` | ⛔ **SAVED** — its own header: *"Unmanaged and SAVED (a scenario authors it)"* | ⛔ **NO** |

🔒 **`Aboard`'s header says why, in the engine's own words:** *"NOT SAVED in a scenario … its frame link is a **NETWORK id, which a load
reallocates (a saved link could name another entity)**."* ⇒ ⛔ **a saved `HomeRunway` may not carry an `EntityRef`.**

⇒ ⭐⭐ **Each mechanism has a correct home, and today's re-anchor is not a stopgap everywhere:**

| | the handle | how it stays true |
|---|---|---|
| **runtime** (`CoverClaim`, `ReturnToBaseState`) | **frame + local** — CE-14024 | exact; nothing rots, no tolerance |
| **saved** (`HomeRunway`) | **world points** | resolved by `Matches` at use — which `HomeRunwayOps.cs:57` **already does** — and re-anchored (CE-14015) ⇒ ⭐ for THIS holder the re-anchor is the RIGHT mechanism, not a stopgap |

⚠ **Neither `CoverClaim` nor `HomeRunway` is on the wire** (measured: no descriptor, no translator) ⇒ **no IDL change, no wire change.**

### 28.3 The shape

```mermaid
classDiagram
    class CoverClaim {
        +Vector3 Hide
        +Vector3 Peek
        +ClaimUse Use
        +Vector3 RunwayA
        +Vector3 RunwayB
        +EntityRef RunwayFrame "NEW CE-14024: null ashore"
    }
    note for CoverClaim "NoScenario, not on the wire.\nWith RunwayFrame set, RunwayA/B and Hide are FRAME-LOCAL."
    class HomeRunway {
        +Vector3 RunwayA
        +Vector3 RunwayB
    }
    note for HomeRunway "SAVED: may NOT hold a frame ref\n(Aboard: a saved link reallocates).\nWorld points, resolved by Matches + ReAnchor."
    class AirfieldUse {
        +RunwayOf(world, plane, at, out a, out b) bool
    }
    note for AirfieldUse "THE ONE FUNNEL: returns WORLD points.\nPoses a framed claim; re-anchors a saved home."
    class FramePose {
        +TerrainRunway Runway
        +FrameSpotDef[] Spots "NEW CE-14013"
        +ToWorld(local) Vector3
        +ToLocal(world) Vector3
    }
    AirfieldUse ..> CoverClaim : reads
    AirfieldUse ..> HomeRunway : reads
    AirfieldUse ..> FramePose : poses through
    FramePose ..> CoverClaim : RunwayFrame names its entity
```
*What the picture shows that the prose hid: `RunwayOf` stays the ONE funnel and still hands out WORLD points, so **not one caller changes** — the two holders differ behind it, and only there.*

### 28.4 CE-14013 — deck spotting

⛔ CE-14021 left a deck with **no parking at all** (its generic pads would fall in the sea), so this is the only route to an aircraft parked on a
carrier. ⭐ The deck **declares** its spots, as it already declares its strip (CE-14009):

```json
"runway": { "a": [-160,0], "b": [150,0], "width": 30,
            "spots": [ {"at": [95,28], "yaw": 2.6}, … ] }
```
| | |
|---|---|
| parsed into `FrameRunwayDef.Spots` (local), posed on `FramePose` beside its `Runway` | the same lifecycle as the strip — one mechanism, not a second |
| `ParkingSpotsGenerator` emits them for a framed runway (where CE-14021 made it emit none) | ⛔ never `TerrainRunway`'s pads with a smaller offset — §18.6's measurement stands |
| claimed with `ClaimUse.Parked`, **already declared** | and its `Hide` is frame-local under CE-14024, so a claimed spot rides her |

### 28.5 Slices

| | |
|---|---|
| **1** | `CoverClaim.RunwayFrame` + the local convention; `RunwayClaims.On` compares frame then local; `AirfieldUse.RunwayOf` poses. Rail: a claim survives her sailing 60 m — **the case today's re-anchor provably cannot** (§27.2) |
| **2** | `ReturnToBaseState` the same |
| **3** | CE-14013: the template's spots, posed, emitted, claimed. Scenario: an aircraft parks on her deck and is still on its spot after she steams |

## 29. AS-BUILT — CE-14024 slice 1 (the claim) *(`2026-12-24`, aero)*

| | as built |
|---|---|
| `CoverClaim.RunwayFrame` | the ship, or null ashore. With it set, `RunwayA`/`RunwayB`/`Hide`/`Peek` are **frame-local** |
| `Airfields.Resolve` · `PoseOf` | the one table lookup (shared with `ReAnchor`) and the frame's pose |
| `RunwayClaims.WorldEnds` | poses a framed claim before it is judged — so `Holder`/`Holds` compare **today's** ends, and the named end rides her too |
| `AirfieldUse` | writes the claim frame-local when the runway is framed; `RunwayOf` hands back **world**, so ⛔ **not one caller changed** |

### 29.1 🔴 `EntityRef` was WRONG here, and a probe said so

⛔ I first used `Fdp.Toolkit.Replication.EntityRef`, because `Aboard` does. 📐 The rail went red and an instrumented probe gave the reason:
`EntityRef.Of(world, ship).Resolve(world)` **returns null** for a ship with no network id. ⇒ ⭐ **`EntityRef` is a NETWORK id; it exists so `Aboard`
can cross the wire (`dtAboard`). `CoverClaim` is measured NOT replicated — no descriptor, no translator — so it buys nothing and costs the
resolve.** ⭐ A plain `Entity` is correct here. ⚠ **Copying the nearest precedent without asking what it is FOR is the mistake**; the probe cost two
minutes and the guess would have shipped a feature that silently never engaged.

**Gates:** rail `RunwayClaimsTests.CE14024_AClaimOnACarriersDeck_SurvivesHerSailing` — a claim named while she lay at 5000 still holds her deck after
she steams **60 m**, its named end rides her, and her OLD position is not a runway she holds. ⭐ **That is exactly what CE-14015's re-anchor provably
cannot do** (§27.2). 🔴 **Red-proved:** the posing removed ⇒ **1 failed / 0 passed**. ✅ **526 / 526** brain, **136 / 136** mine.

⚠ **Pre-existing, reported not fixed:** `design-digest.py --check` fails at the base commit too (233 documents with no STATUS header, 53 with no
`INVENTORY`); ⭐ this design is in neither list.

⏭ **Slice 2** (`ReturnToBaseState` the same) and **slice 3** (CE-14013 deck spotting) remain.

## 30. AS-BUILT — CE-14024 slice 2 (the RTB handle) *(`2026-12-24`, aero)*

📐 `ReturnToBaseBehavior` sets `ws.RunwayA/B` **once per sortie** (`:82`, when `ws.Since == Zero`) from `Home`, which reads the **saved**
`HomeRunway` directly. ⇒ on a carrier that pair is stale within a second and stays so for the whole flight.

⭐ **Built as a per-tick refresh through the ONE funnel** — `AirfieldUse.RunwayOf`, which gives the exact posed ends of a framed **claim** (slice 1)
and re-anchors a **saved** home — with `ReAnchor` as the fallback before anything is claimed. ⛔ **No second handle convention in the blackboard**,
and the now-redundant re-anchor in `Choose` is removed.

| ⚠ what is PROVEN, and what is NOT | |
|---|---|
| ✅ the mechanism | slice 1's rail proves `RunwayOf` returns a framed claim's **current** ends |
| ✅ no regression | **23 / 23** `ReturnToBaseTests` + `RunwayClaimsTests` |
| ⛔ **end-to-end on a carrier: NOT yet proven** | 📐 `ReturnToBaseTests`' fixture has **no `TerrainWorld`**, and a real RTB-to-deck needs a **parking spot on her** — which does not exist until **CE-14013** (CE-14021 suppressed a deck's generic pads). ⇒ the proof is slice 3's rail and scenario, **a genuine dependency, not a deferral of convenience** |

## 31. AS-BUILT — CE-14013, deck spotting *(`2026-12-24`, aero)*

⛔ Since CE-14021 suppressed a framed runway's generic pads, **a carrier had no parking at all**. ⭐ She declares it instead, in the same object that
already declares her strip (CE-14009/CE-14012):

```json
"runway": { "a": [-160,0], "b": [150,0], "width": 30, "takeOffRun": 1800, "landingRun": 1800,
            "spots": [[-115,26], [-90,26], [-65,26], [-40,26], [-85,-26], [-60,-26], [-35,-26], [-10,-26]] }
```

| | as built |
|---|---|
| `FrameRunwayDef.Spots` → `TerrainRunway.DeckSpots` | local, posed in `Repose` **in place** (R-2084: no allocation per fill) |
| `ParkingSpotsGenerator.Emit` | a deck's declared spots when it has them, else the land pads — ⛔ never pads with a smaller offset (§18.6) |
| `HasSpots` | CE-14023's two guards now ask THIS, so a DECK is no longer skipped as "spotless" while a spotless runway still cannot swallow the match |

### 31.1 ⭐ The spots were MEASURED into her footprint, not eyeballed

📐 Each of the eight was checked **inside her real 33-point footprint with a 9 m margin**, clear of the 30 m strip, before it was written to the
asset — the very check CE-14021 exists to force. 📌 My first guesses (`-120,26` and the three at `y = -28` forward of the island) came back
**outside her deck** and were replaced; eyeballing would have shipped four spots in the sea.

### 31.2 🔴 The first red-proof was INVALID, and the error count caught it

⛔ I mutated the deck branch to `if (false)`, and the test printed **PASS** — but the build had reported **2 errors** (the mutation made a local
unused), so it ran a **stale binary**. ⚠ That is the first stale-binary trap, and it printed exactly like a real result. ⭐ Caught only because the
command prints the build's error count beside every run. ⇒ redone with a mutation that COMPILES (`deck.Length > 99`): **0 build errors, 1 failed /
0 passed.**

**Gates:** rail `RunwayQueryTests.CE14013_ACarrier_OffersHerOwnParkingSpots_AndTheyRideHer` — she declares 8 spots and still **0** generic pads,
`FindParkingSpots` answers her, every answer is **on her hull** (±171 m × ±43 m), and after she steams 300 m they have come with her. ✅ **137 / 137**
mine, **526 / 526** brain.

⏭ **What slice 3 does NOT yet have: the SCENARIO** (R-4277) — an aircraft that flies home to a sailing carrier and parks. ⭐ That is also slice 2's
missing end-to-end proof (§30), and it is now UNBLOCKED, because her deck finally offers a spot to park on.

## 32. CE-14025 — a carrier-based aircraft's HOME must TRACK her *(`2026-12-24`, aero)*

⭐⭐ **Found by writing TOWARD the scenario, before running it.** `HomeRunway` is SAVED, so by §28.2 it may not name a frame and holds WORLD points.
📐 `AirfieldUse.RunwayOf` re-anchored **a local copy** and returned it, leaving the stored pair at the **authored** position for ever. ⇒ the moment
she passed the 5 m key the match failed, and **her aircraft would have gone home to where she WAS** — a silent, total failure of carrier basing that
every rail so far would have missed, because they all start with a claim or a stationary ship.

⭐ **Fixed by writing the re-anchored pair BACK**, every tick. Each tick's step is centimetres, so the key is never outrun. ⭐ Parallel-safe: it
writes the aircraft's **own** component (R-4212).

**Gates:** rail `RunwayClaimsTests.CE14025_ACarrierBasedAircraft_HasAHomeThatTracksHer` — she steams 300 m **a tick at a time**, the funnel never
loses her, and the stored home ends up at her current ends. 🔴 **Red-proved:** the write-back removed ⇒ **1 failed / 0 passed** (0 build errors).
✅ **527 / 527** brain.

⚠ **An UNIDENTIFIED transient, reported not dismissed:** one run of the brain suites showed **1 failed / 526** and three later runs showed
**527 / 527**. 🔴 I lost the test's name to a count-only grep — **the third time this session**. ⇒ ⭐ the habit that keeps failing is grepping for the
SUMMARY instead of the failure; a run that may fail must capture the name in the same command.

## 33. THE SCENARIO THAT IS OWED — `nv-carrier-plane-recovers`, specified UPFRONT *(R-4277)*

⭐ Written before it is built, as R-4277 requires, so the next session starts from rows rather than from a sketch. ⚠ It is the R-4277 proof for
**CE-14013**, **CE-14024 slices 1–3** and **CE-14025** together, and it is slice 2's missing end-to-end proof (§30).

**What happens:** a carrier steams on a steady course. An aircraft airborne nearby is ordered home. It must find HER (not where she was), claim her
deck, land on it, and still be on its spot while she keeps sailing.

| row | kind (R-3130) | the cue |
|---|---|---|
| **R1** | ⭐ REALISM, strict | it never descends below her deck (`SimTransform.Position.2 >= 19.0`, `never`) — the CE-14004 cue |
| **R2** | ⭐ REALISM, strict | it is never `Aboard` a frame that is NOT her — it does not land on the sea or on another ship |
| **F1** | feature | it ends `Aboard` her (`on: aboard`, `of: Carrier`, `how: standing`), `atEnd` |
| **F2** | feature | it ends within a few metres of one of her DECLARED spots — in HER frame (`in: Carrier`), not world, which is the whole point of CE-14013 |
| **F3** | feature | she has MOVED at least 150 m between the order and the end (`SimTransform.Position.0`), so the recovery was onto a SAILING deck — ⛔ without this row the whole scenario could pass against a moored ship (SA-R10) |
| **F4** | feature | its `HomeRunway` at the end names her CURRENT ends, not the authored ones — the CE-14025 cue |

| ⚠ what to expect when it is first run, from this programme's record | |
|---|---|
| ⛔ **do not order the aircraft with `MoveToLocation`** | CE-14020: that is the GROUND move and resolves an aircraft's destination to the SURFACE — measured live, it flew to z 0, the sea. Use the aircraft's own move / the RTB behaviour |
| ⚠ the cluster boots **PAUSED** | `POST /sim/play` first; a read at `simTime 0` measures nothing (§16.5) |
| ⚠ a scenario run has **deleted a committed terrain preview** before | CE-14019 — check `git status` after the run, restore rather than commit the deletion |
| ⭐ SA-R10 says **prove the MOORED case first** | a failure there is a different bug; only then let her sail |

## 34. CE-14026 — THE SCENARIO FOUND IT: a parked aircraft was never ABOARD her *(`2026-12-24`, aero)*

🔒 **This is R-4277's whole argument, in one row.** Every rail was green; `nv-carrier-plane-recovers` went **red on its first run** — and what it
found was not in anything a rail was asking.

### 34.1 What the run said, and how it was narrowed

| | |
|---|---|
| first run | ⛔ **(F1) not aboard her**, ✅ (F4) its model put it down, ✅ (R1) never below her deck |
| ⭐ probe rows, bisecting the final position | X 1200–1380 · Z < 25 · Y > 240 ⇒ **it was standing ON her deck, on a +26 declared spot** — CE-14013 worked |
| ⭐ gear probes | Z ≥ 20.6 and < 21.6 ⇒ **1.1–2.1 m above her 19.54 m deck** — a UH-60 on its undercarriage |
| 🔴 the cause | `AirMotionSystem.Parked` gated on `FlightGround.GroundClearanceM` = **1 m**. ⇒ `agl ≈ 1.75 > 1` ⇒ never `Parked` ⇒ **`Aboard` never marked**: an aircraft standing on a carrier **did not ride her** |

### 34.2 The fix, and why 5 m is safe

⭐ `FlightGround.GearClearanceM = 5f`, used by the Aboard gate. 🔒 **An airframe's reference point does not sit on the surface — it rides on the
gear**, and CE-13143 had already measured this for the fixed wing (A-10 1.75, C-130 ≈ 4) and given `AirHolds.PlaneOnTheGroundMetres` the same 5 m.
⚠ **The rotorcraft half was missed then**: `AirHolds` still gives a rotorcraft only 1.5 m, which is **below the 1.75 m measured here**.
⭐ 5 m is safe because `Parked` ALSO requires the model to have put it down, or stillness, or that it is already aboard this frame.

**Gates:** ✅ `nv-carrier-plane-recovers` **4 / 4** · **155 / 155** my toolkit rails (the clearance change broke nothing).

### 34.3 ⚠ Filed, not fixed — two things this measurement implies

| | |
|---|---|
| **CE-14027** | `FlightGround.OnTheGround` still uses the **1 m** clearance, so by the same arithmetic a UH-60 parked on a deck reads as **NOT on the ground** — which is what CE-14005 set out to fix and what makes a parked aircraft an AIR CONTACT. ⚠ Its rail passes because the rail places the airframe within 1 m; the real one rests at 1.75 |
| **CE-14028** | `AirHolds` gives a **rotorcraft 1.5 m** and a fixed wing 5 m — two clearances for one question, in a second place. ⭐ Unify on `FlightGround.GearClearanceM` (ruling 9) |

⛔ Both are beyond what this scenario measured, so they are rows with the measurement attached, not edits made at the end of a long session.

## 35. CE-14027 CONFIRMED — and the OBVIOUS FIX is REFUTED *(`2026-12-24`, aero)*

### 35.1 It is real, but not for the reason I filed it

⛔ My filing said *"by the same arithmetic as CE-14026"*. 📐 **That skipped a branch:** `FlightGround.OnTheGround`'s FIRST arm is `Airborne == 0`,
which answers **true** for an aircraft whose model put it down — so the aircraft the scenario landed is fine. ⚠ The same error shape CLAUDE.md
records for `CE-147`: *read the branch, not the arithmetic above it*.

⭐ **It is nevertheless real, for the arm that IS reached:** a **PLACED** airframe reads `Airborne = 1` (the translator's default, CE-3819), so it
falls through to the height test — and a real one rests **on its gear**, 1.75 m for a UH-60, where the clearance is **1 m**. ⇒ it reads as airborne,
`AirContacts.IsAir` makes it an air contact, **and its own side's air defence can be cued at a helicopter parked on a carrier** — which is exactly
the bug CE-14005 set out to kill.

📐 **CE-14005's rail passes only because it places the airframe at `z = deck` — agl 0.** ⇒ the 1 m clearance is never stressed by it.

### 35.2 🔴 Why the obvious fix is WRONG — measured

⛔ **Do NOT give that arm `GearClearanceM` (5 m).** 📐 `LocomotionClass.Rotorcraft` is documented as *"A helicopter, **a quadcopter**"* — **one class
for both**. ⇒ a drone **hovering still at 4 m** would read as **on the ground** and stop being an air contact: **air defence would go blind to
hovering drones.** 🔒 That is a worse defect than the one being fixed, and it would have shipped as a one-line change.

### 35.3 ⭐ The direction that is actually right

⭐ The arm needs the airframe's **OWN resting height**, not a constant — the motion model already derives one from gear geometry
(`RotorcraftModel.RestOn`, `BodyGeometry`), which is why the landed aircraft sits at 1.75 and a quadcopter would sit at ~0.
⇒ **CE-14027 stays OPEN with this measurement attached**, and ⛔ **CE-14028's "unify on one constant" is withdrawn by the same finding** — the
question is not which constant, it is that a constant cannot answer it.

## 36. AS-BUILT — CE-14027, and CE-14026's constant CORRECTED by it *(`2026-12-24`, aero)*

### 36.1 The answer is never a constant — it is THIS airframe's gear

⭐ `BodyGeometry.RestingHeight(geometry)` **already existed**: the reference point's height above level ground when resting on every contact, and
**0** for a body with no gear contacts. ⇒ `FlightGround.RestHeightOf(repo, e)` wraps it, and both gates use `GroundClearanceM + RestHeightOf(…)`:

| | |
|---|---|
| `OnTheGround`'s height arm (CE-14027) | a PLACED UH-60 on its 1.75 m gear is **on the ground**, so it is no longer an air contact its own side can be cued at |
| `AirMotionSystem.Parked` (CE-14026, **corrected**) | 🔴 **the flat 5 m I shipped two hours earlier had exactly the flaw CE-14027 then refuted** — a quadcopter hovering still 4 m over a deck would have been marked `Aboard` and ridden her. ⭐ `GearClearanceM` is **deleted**: one mechanism, not two (ruling 9) |

🔒 **The drone is excluded by construction, not by a special case** — it has no gear contacts, so its rest height is 0 and it keeps the tight
clearance.

### 36.2 🔴 The rail did not bite at first — THE THIRD TIME THIS SESSION

📐 Red-proof A (flat 1 m) reddened the helicopter at once. ⛔ **Red-proof B (flat 5 m) PASSED** — my drone case proved nothing: hovering 4 m above a
DECK, `SurfaceZ` answers the ground **beneath** her, so the drone was excluded by the SURFACE and never by the clearance. ⭐ Moved over **open
ground**, where the clearance is the only thing that can exclude it, and then it bit.

⚠ **The pattern, named because it has now cost three rails** (§23.2, §27.2, here): **I assert the outcome I want and do not check WHICH MECHANISM
produces it.** ⇒ 🔒 a rail is not finished when it is green — it is finished when a mutation of *the line it is about* turns it red.

**Gates:** rail `FlightGroundTests.CE14027_APlacedHelicopterOnItsGear_IsOnTheGround_ButAHoveringDroneIsNot`, with a real UH-60 gear fixture.
🔴 **Both ends red-proved:** flat 1 m ⇒ the parked helicopter fails; flat 5 m ⇒ the hovering drone fails. ✅ **179 / 179** rails ·
`nv-carrier-plane-recovers` **4 / 4**.

## 37. ⭐⭐⭐ THE SAILING RECOVERY PASSES — the question the user asked, answered by the product *(`2026-12-24`, aero)*

🔒 **The user's question, `2026-12-23`:** *"can an aircraft ever land on the carrier which is a moving vehicle carrying a 'portable' runway?"*
✅ **`nv-carrier-plane-recovers-underway` — 5 / 5.** A UH-60 flies home to a carrier **under way at 4 m/s**, recovers onto a deck that has moved
several hundred metres since its home was authored, lands on one of her **declared** spots measured **in her frame**, and is **aboard** her —
riding her as she steams on.

| the row | what it proves |
|---|---|
| **F3** she has steamed **≥ 150 m** | ⛔ **without it the whole scenario could pass against a moored ship** — the row that makes this the MOVING case and not a repeat of §33's |
| **F1 / F2** aboard her, on a declared spot in HER frame | CE-14013 (a deck's own parking), CE-14024 (the claim kept frame-local), CE-14025 (its home tracks her) |
| **R1** never below her deck | CE-14004 / CE-14005 — the surface is her deck, not the sea 19.54 m below |

⭐ **It passed FIRST TIME** — and that is the SA-R10 argument paying off, not luck: the moored case (§33) had already found and fixed CE-14026, and
the frame-local chain had been built against rails that pinned exactly what a tolerant match could not do (§27.2 → §29). ⇒ by the time the deck
moved, the only thing left to test WAS the movement.

### 37.1 The programme's record on scenarios, kept honest

| scenario | found |
|---|---|
| `nv-carrier-heli-land` / `-launch` / `-ride` | CE-14018 (a carried helicopter oscillated off the deck), CE-14020 (a ground move flew an aircraft into the sea) |
| `nv-carrier-plane-recovers` (moored) | 🔴 **CE-14026** — a parked aircraft was never `Aboard` her, with every rail green |
| `nv-carrier-plane-recovers-underway` | ✅ nothing — because the moored one had already paid for it |

⇒ 🔒 **R-4277 restated from this programme's own evidence: a feature is not done when its rails are green. It is done when its scenarios pass —
and the cheap moored case first (SA-R10) is what makes the expensive moving one pass at once.**

## 38. AS-BUILT — CE-14010, and a jet launches from 310 m of steel *(`2026-12-24`, aero)*

✅ **`nv-carrier-jet-launch` 3 / 3** — an A-10, which needs **950 m** ashore, launches from her **310 m** deck, climbs away, and **never touches the
water**. ⭐ That last row is the realism cue: a jet that rolls off her bow below flying speed goes into the sea, which is exactly what the wrong
sign would have produced.

| site | as built |
|---|---|
| `RollAccelOn` | ashore the type's own `RollAccel`; on an **assisted** strip, what reaches Vr within `CatapultShare` of her deck. `Max`, so an assist only ever ADDS |
| the backtrack test (`:207`) | **skipped** on an assisted strip — the length rule (CE-14012) has already decided she can launch this type |

### 38.1 🔴 The scenario corrected the design TWICE, after §25 had already corrected it once

| what I built | what the run said |
|---|---|
| §25.3's `need = min(TakeOffRun, Length)` with the existing `× 1.05` | ⛔ **self-defeating**: 310 × 1.05 = 325 m can never be *left* once the aircraft lines up 20 m in ⇒ it **taxied back and forth for ever and never rolled** (probes: it crept east and stayed at deck height) |
| reach Vr by the **end** of the deck | ⛔ **no margin** ⇒ it rolled and went **into the water at t 30 s**. ⭐ A real catapult has it flying well before the bow ⇒ `CatapultShare = 0.6` |

⇒ 🔒 **Three corrections to one row, and only the first came from reading code.** §25 caught the inverted sign by measuring; the scenario caught both
of the others, and neither was visible in a rail. ⚠ This is the row I deferred at hour 12 for being *"sim-critical and subtle"* — it was, and what
made it safe was not more care in reading but **a scenario whose realism row is `never touches the water`.**

**Gates:** `nv-carrier-jet-launch` 3/3 · **156 / 156** rails — ⭐ the LAND take-off is untouched, because the assisted branch fires only when a strip
declares more run than it has.

## 39. CE-14020 REFRAMED — the ORDER path is correct; this is an AUTHORING trap *(`2026-12-24`, aero; measured, not fixed)*

📐 **`DESIGN_Air_Operations.md` §7 already rules it** — *"Move (point) → `AirPlatformMove`: fly there at the type's cruise height"* (R-278) — and
§981-984 records that **this exact defect was found and fixed once before**: *"before it an aircraft's Move resolved to `PlatformMove`, which moves
ON THE SURFACE — a helicopter flew down to the ground point."*

📐 **And the routing exists in code:** behaviours declare `Fulfils = nameof(OrderKind.Move)` with `Classes` through the
`ResolutionRoutingTable`, so an aircraft given a **Move ORDER** gets `AirPlatformMove` by class.

⇒ 🔒 **The engine is not wrong here. My scenario named a BEHAVIOUR directly** (`kind: "behavior", behavior: "MoveToLocation"`), which bypasses order
routing altogether — so CE-14020 is **a trap in the scenario-authoring surface, not a defect in the order path.** ⚠ My original row called it *"a
ground move ordered on an aircraft"*, which reads as the order path and is wrong.

| ⭐ what the row should now buy | |
|---|---|
| the fix is a **loud failure**, not routing | a ground move node given an aircraft should FAIL, not fly it into the sea — silence is what made this cost an hour |
| ⛔ where it does NOT belong | the order→behaviour routing, which R-278 already settled and which works |
| ⚠ why it is not built here | that guard sits in a behaviour used by everything that walks or drives; its blast radius is the whole order set, and nothing in the carrier work depends on it |

## 40. AS-BUILT — CE-14022, a staged copy no longer shadows the edited template *(`2026-12-24`, aero)*

📐 `TerrainAssets.ForFolder` searched `<terrain>/buildings` → `RecipesSibling` → the **NAS shared root**, and a scenario run stages the shared assets
into that root. ⇒ after one run an edited `assets/buildings/*.building.json` was shadowed by a stale untracked copy, and a correct rail failed for no
visible reason.

⭐ **Fixed by putting the SOURCE TREE's `assets/buildings` ahead of the NAS root** — only when `ContentLayout.TryFindSourceTree()` answers, which it
does not in production (it wants the marker **and** `assets/`), and only when the caller did not name a root, because a caller that named one meant it.

### 40.1 ⚠ The rail did not bite at first — the FOURTH this session, caught BEFORE committing

🔴 My first version used the repo's own `bt-range` terrain folder. 📐 For a folder **inside** the checkout, `RecipesSibling` already finds the source
copy — so it passed whatever the fix did. ⭐ The measured failure came through the **NAS `shared`** entry, so the rail now uses a terrain folder
**outside** the tree, where that entry is the only one that can answer.

⇒ 🔒 Same mechanism as §23.2, §27.2 and §36.2: **I asserted the outcome and not the path that produces it.** ⭐ The difference this time is that the
red-proof was run *before* the commit, which is the habit those three paid for.

**Gates:** rail `TerrainAssetLoadStateTests.CE14022_AnEditedSourceTemplate_BeatsAStaleStagedCopy` — the edit beats the staged copy, and an explicitly
named root still wins. 🔴 **Red-proved:** the source entry dropped ⇒ **1 failed / 0 passed**. ✅ **71 / 71** neighbouring suites.

## 41. 🔴 CE-14029 — A FIXED WING FINDS HER AND HOLDS OVERHEAD; IT NEVER LANDS *(`2026-12-24`, aero; found by the round trip)*

🔒 **The user's question, `2026-12-24`:** *"can an aircraft be born on the ship's deck and then take off from it and then return to it?"*

| the leg | measured |
|---|---|
| **born on her deck** | ✅ it starts parked on her |
| **takes off** | ✅ airborne off her bow, **3 km east at t 45 s**, never touches the water |
| **returns to her** | ✅ **it comes back and is OVER her** (X < 1500 at t 600) — ⭐ so the **SAVED `HomeRunway` found her**, which is the decision §1 was about |
| **lands on her** | 🔴 **NO** — it stays **above 100 m** and never descends. It holds overhead for 500 s |

### 41.1 What is ruled OUT

⭐ `Airfields.LongEnoughToLand` **passes**: her declared `LandingRunAvailable` is 1 800 m against an A-10's `AimM + 750`. ⇒ the refusal gate at
`FixedWingModel.Airfield.cs:169` is **not** what stops it, and CE-14012 is not at fault. ⇒ the blocker is in the **approach / descent**, after
acceptance.

⚠ **Suspected, NOT measured:** the rollout is the catapult's mirror and has no equivalent of CE-14010 — `Braking = Approach² / (2 · LandingRun)`
uses the **type's** 750 m, which on 310 m of deck would overrun. ⛔ That is a second gap at most; it cannot be what holds the aircraft at 100 m,
because it never commits to the descent at all.

### 41.2 ⭐ What this settles about the open decision

🔒 **The saved `HomeRunway` is NOT the problem** — the aircraft found her after a 7-km round trip from a home authored once at her start. ⇒ the
`DECISIONS_Aero` §1 question is **even smaller than §27.3 made it**: nothing measured so far needs a saved home to name a ship.

⛔ **The scenario is committed RED on purpose**, pinning CE-14029 with its probe rows, because a reproducing case is worth more than a tidy suite.
⭐ The rotary-wing recovery (§33, §37) lands on her correctly — so this is the **fixed wing's approach**, not carriers.

## 42. CE-14029 — HALF FOUND AND FIXED: a ship is not an obstacle on her own flight deck *(`2026-12-24`, aero)*

### 42.1 Why a returning jet held overhead for ever

📐 `Airfields.Busy` walks the bodies and skips one only when it is **high above the strip** or **rides with** the asker:

```
if (MathF.Abs(l.Y) > r.HalfWidth + b.Radius || … || b.At.Z - r.HeightAt(p) > LowM) continue;
if (!Riding.RidesWith(repo, self, b.E)) return true;
```

⛔ **The carrier fails both escapes on her own deck.** Her hull sits ON the strip — it runs down her centreline — and **BELOW** it (she is at z 0, her
deck at 19.54), so `b.At.Z - r.HeightAt(p)` is **negative** and the height escape never fires. ⇒ `RidesWith` decides, and **an aircraft in the air
does not ride with her** ⇒ her deck read as **permanently BUSY** and a returning jet sat in the circuit `AwaitingClearance` for 500 s.

⭐⭐ **The asymmetry that hid it:** ON her deck the aircraft **does** ride with her, so `RidesWith` is true and a **TAKE-OFF cleared normally** —
which is why §38 passed and nothing suggested the landing was blocked.

⭐ **Fixed:** `Busy` skips the frame the runway belongs to. ⛔ Anything **else** aboard her — a parked aircraft — still makes her busy, which is the
point of the test. ⭐ Land runways are untouched **by construction**: `r.Frame` is null there (**165 / 165** rails).

### 42.2 ⚠ What it bought, and what is STILL RED

| before | after |
|---|---|
| held above 100 m, never descended | ✅ **descends to the circuit, to deck height, and its model PUTS IT DOWN** |
| | 🔴 but it **touches the water at t 219 s** on the way in, and does not end aboard her |

⛔ **I did not guess at the rest.** The glide path is referenced to `r.HeightAt(…)`, which for a framed runway IS her deck, so the obvious suspect is
already correct. ⭐ One candidate remains **unmeasured**: `FixedWingModel.Airfield.cs:109` settles a stopped aircraft against `f.Ground` — the bare
terrain — where CE-14004 added `f.Surface` for exactly this family; ⚠ but that is a *settle-when-stopped* helper, not the approach trajectory, so it
is a lead and not a diagnosis.

⇒ **CE-14029 stays open with its half fixed and the scenario still RED**, pinning the water touch.

## 43. CE-14029 — the approach flies it INTO THE SEA; my braking hypothesis was WRONG *(`2026-12-24`, aero)*

### 43.1 What the sharpened probe settled

⚠ My `Z < 30` probe **could not tell her deck (19.54) from the sea (0)** — so *"it descends to deck height"* in §42.2 was a reading my own rail did
not support. ⭐ Replaced with `Z > 10`: it **FAILS**. ⇒ **the aircraft ends IN THE WATER**, and `F3` *"its model put it down"* was it settling on the
**sea**, not on her.

### 43.2 🔴 The hypothesis I built on it, and why it is dead

📐 I reasoned that it touched down correctly and **rolled off her bow**, because `Braking = Approach² / (2 · LandingRun)` sizes the deceleration for
the type's **750 m** against her **310 m** — the exact mirror of CE-14010's catapult. ⭐ I built `BrakingOn` and ran it.

⛔ **The water contact stayed at t 219.25 s — the SAME timestamp, to the frame.** ⇒ the change touched nothing on this path: **it never reaches her
deck to roll out at all.** 🔒 The hypothesis was plausible, symmetric, and wrong.

⇒ ⭐ **The change was REVERTED.** It is correct by reasoning and **proven by nothing**, and shipping an unproven motion-model change is what §38 only
avoided because a scenario proved it. ⚠ It stays recorded here as a **real future gap** — once the approach lands her, a 750 m rollout on 310 m of
deck will overrun — but it is **not** CE-14029.

### 43.3 Where CE-14029 actually stands

| leg | |
|---|---|
| born on her deck · takes off · returns over her | ✅ |
| **holds overhead for ever** | ✅ **FIXED** (§42, the ship is not an obstacle on her own deck) — and that fix is proven: it now descends |
| **the approach** | 🔴 it descends **into the sea at t 219 s** and never touches her deck. ⛔ Cause **not identified**; the glide path is deck-referenced (`r.HeightAt`), so the obvious suspect is already right |

⭐ **The next measurement is the trajectory, not another hypothesis:** the run's x/z over time between t 150 and t 230 — which the debug HTTP API
can read live (`RUNBOOK_Cluster_Debugging_Over_Http.md`) where an `atEnd` probe cannot. ⛔ I have now spent two guesses on this; the third move is
to watch it fly.

## 44. CE-14029 — THE TRAJECTORY, WATCHED LIVE: it flies a 5.5 km LAND CIRCUIT around a 310 m deck *(`2026-12-24`, aero)*

⭐ **The third move, as §43.3 committed: watch it fly.** `--mode all` under the debug HTTP API, orders issued by hand, the jet sampled every 2 s.

### 44.1 What the trace shows

```
dt=  0.1  x=   136   z=216  air=1  vs= +9.8  Landing     ← already LANDING, and heading WEST
dt= 39.8  x= -4231   z=245  air=1  vs=  0.0  Landing     ← 5.5 km WEST of her, the circuit's far turn
dt= 62.9  x= -2804   z=239  air=1  vs= -4.1  Landing     ← a long, constant descent begins
dt= 86.0  x= -1004   z=145  air=1  vs= -4.1  Landing
dt=144.7  x= -4230   z=245  air=1  vs=  0.0  Landing     ← and round again
```

| 📐 measured | |
|---|---|
| the circuit reaches **x ≈ −4 230** | ⭐ **5.5 km west of a ship at x 1 250**, for a strip **310 m** long |
| the phase is **`Landing` throughout** | ⛔ it never cruised to the ordered point 4 km EAST — it went west and began a pattern |
| the descent is a **constant −4.1 m/s** from 245 m | ⭐ about a 3° slope at its groundspeed: the glide itself looks right |

### 44.2 ⇒ The problem is the CIRCUIT, not the flare

🔒 **The aircraft is flying a LAND AIRFIELD's pattern around a carrier.** ⭐ That reframes CE-14029 completely: ⛔ it is not a flare, a rollout or a
height reference — all three were my earlier guesses, and §43 already killed two of them. ⭐ A pattern kilometres wide, flown over open water with
long descending legs, is what puts the aircraft at sea level short of a deck that is 310 m long.

⚠ **Stated as measured and no further:** the trace shows the circuit's size, its phase and its descent rate. It does **not** yet show which term
sizes the pattern (`PlanJoin`'s `radius`), nor that shrinking it would land her. ⛔ I am not guessing a fourth time.

### 44.3 ⭐ Two gotchas this cost, worth more than the hour

| | |
|---|---|
| ⛔ **`POST /scenario/load/live` does NOT replay a scenario's `do` rows** | they belong to the regression harness's `checks.json`. A live load gives you the world and **nothing happens**: my first watch sat at `Idle` for 500 s of sim. ⇒ issue the orders yourself with `POST /entities/{id}/order` |
| ⛔ **`POST` with no body answers `HTTP 411 Length Required`** | send `-d '{}'` even when the route takes nothing |

## 45. ⚠ CORRECTION to §44 — my own order confounded the trace *(`2026-12-24`, aero)*

⛔ **§44 read the trace as *"it circles, descends part-way, and goes round again"*. The second lap was MINE.** 📐 The timeline:

| | |
|---|---|
| dt 62.9 → 86.0 | ⭐ it was **descending steadily**, −4.1 m/s, 239 m → 145 m, closing on her from the west |
| **dt 86** | 🔴 **I issued `ReturnToBase`** — mid-approach |
| dt 88 → 102 | it **climbs again** (+15.2 m/s) and re-enters the pattern |
| dt 107 → 144 | the "and round again" §44 cited |

⇒ 🔒 **"It orbits instead of converging" is NOT established** — I interrupted an approach and then read the recovery from my own interruption as
the defect. ⚠ Exactly the shape this design has recorded four times for rails: **asserting the outcome without checking what produced it.** Here it
was a live trace instead of a rail, and I did it again.

### 45.1 What SURVIVES from §44, measured and uncontaminated

| ✅ stands | |
|---|---|
| the circuit reaches **x ≈ −4 230** — **5.5 km** west of her, for a **310 m** strip | the orders I sent do not change where the pattern's far turn lies |
| the phase is **`Landing`** from the first sample | before any order of mine |
| the descent is a **constant −4.1 m/s**, ≈ 3° | and it was **converging on her**, not failing to |
| `radius = p.TurnRadius` (`:159`) — **the aircraft's own turn radius sizes the pattern** | read, not inferred |

⛔ **What is NOT established:** that the circuit is too big to work, that it loops, or that the pattern is why the regression run ends in the sea.
⭐ The regression evidence stands on its own: water at t 219, ends in the sea.

### 45.2 The next measurement, stated so it cannot be confounded again

⭐ **Order the launch and then send NOTHING.** Watch to touchdown or to the water. ⛔ No mid-flight orders — the aircraft already entered `Landing`
unprompted, so it needs no help to show what it does.

## 46. CE-14029 — A FIXED WING **CAN** RECOVER ONTO HER; the approach DIPS INTO THE WATER *(`2026-12-24`, aero)*

### 46.1 The uncontaminated run: launch order only, nothing after

```
t=  2.3  x=1111  z=19.54  air=0  Taxiing      ← on her deck
t= 19.1  x=1136  z=19.54  air=0  TakingOff
t= 23.3  x=1330  z=19.54  air=1  TakingOff    ← rolling her 310 m
t= 25.4  x=1492  z=36.98  air=1  TakingOff    ← AIRBORNE past her bow
t= 33.8  …                       Following    ← flies the ordered move
t= 94.9  …                       Completed
t= 97.0  …                       Landing      ← ⭐ it begins the recovery BY ITSELF
t=269.9  x=1162  y=220  z=19.54  air=0  Taxiing   ← ⭐⭐ DOWN ON HER DECK
```

🔒 **So a fixed wing CAN launch from a 310 m deck and recover onto it.** ⭐ And it needs no order to come home: once its move `Completed` it entered
`Landing` unprompted, because its `HomeRunway` is her deck.

### 46.2 ⚠ And immediately, the limit of that reading

⛔ **Between `dt 132` and `t 269.9` I HAVE NO SAMPLES** — a `head -60` closed my watcher's pipe and killed it, and the second watcher attached when
the aircraft was already down. ⇒ **I cannot say the live run did not also dip into the water on the way in.** ⚠ I nearly reported *"it lands
cleanly"*; the regression says `z < 1` at **t 227**, and my own trace cannot contradict it.

### 46.3 What the two runs together DO establish

| ✅ | |
|---|---|
| the deck launch works end to end | taxi → roll → airborne past the bow |
| the aircraft recovers **unprompted** | `Completed` → `Landing`, no order |
| **it can finish on her deck** | `z 19.54, air=0` — not a hover, not the sea |
| 🔴 **the approach dips to/below the water** | the regression's realism row breaks at t 219–227 in every run |
| ⛔ removing the scenario's `ReturnToBase` at 90 s | **did NOT change the verdict** (t 219 → t 227). It was a real interruption (§45) but it is **not the cause** |

⇒ ⭐ **CE-14029 is no longer "a fixed wing never lands on a carrier".** It is **"the approach dips into the water"** — a realism defect on the way
in, which sometimes still ends on her deck and sometimes does not.

## 47. 🔴 CE-14029, MEASURED EXACTLY — the FLARE is land-sized: she is crossed 11 m high and the jet lands 137 m past her bow *(`2026-12-24`, aero)*

⭐ Sampled continuously to a file, launch order only, nothing after. Her deck spans **x 1090 → 1400** at **z 19.54**:

```
t=215.3  x=1051  z=37.29  vs=-4.1   ← approaching her stern threshold, a clean 3° glide
t=216.9  x=1174  z=30.87  vs=-4.1   ← OVER her deck, still 11.3 m ABOVE it
t=218.5  x=1297  z=24.96  vs=-2.6   ← the FLARE begins, over her deck, 5.4 m above it
t=220.1  x=1419  z=22.48  vs=-0.9   ← PAST HER BOW (1400), still 2.9 m above deck height
t=221.7  x=1537  z=-11.37 air=0     ← *** DOWN IN THE WATER, 137 m past her bow ***
```

| 📐 what this settles | |
|---|---|
| ✅ the **glide is right** | a constant −4.1 m/s ≈ 3°, dead on her centreline (`y = 220.0` to the decimetre) — ⛔ not a height-reference bug, not the circuit |
| 🔴 **the FLARE is land-sized** | it bleeds −4.1 → −2.6 → −0.9 m/s over a distance that needs **300 m+** to settle. Her whole deck from the threshold IS 310 m |
| 🔴 **the touchdown zone is beyond her** | it crosses her stern threshold **11.3 m high**, is still **2.9 m up at the bow**, and puts down **137 m past** her |

⇒ 🔒 **An aircraft must be flown ONTO a deck, not flared over it.** A land flare floats the aircraft the length of her deck and then some; a
carrier approach holds the glide to touchdown. ⭐ That is the defect, and it is now a number: **cross her threshold ~11 m too high and float 137 m
too far.**

⚠ **Earlier in the same configuration a run DID end on her deck** (§46, t 269.9, x 1162, z 19.54). ⛔ So the outcome VARIES between runs; this trace
is one run, measured exactly. ⇒ the fix must make the touchdown land **on** her every time, not more often.

### 47.1 Why this was worth four wrong guesses

📌 The rollout, the Busy gate, the height reference and the circuit were all plausible, and three of the four were wrong. ⭐ **The trace named the
defect in one run** — and it is none of them. 🔒 The lesson this lane keeps paying for: **when a behaviour is wrong, watch the behaviour**; reading
the code that produces it ranks the suspects, it does not choose between them.

## 48. ✅ AS-BUILT — CE-14029: an aircraft is flown ONTO a deck, and it lands on her *(`2026-12-24`, aero)*

| | as built |
|---|---|
| `AimOn(r)` | how far past the threshold the glide aims: ashore `AimM` (**300 m**); on an **assisted** strip a quarter of her deck, floored at 20 m. ⛔ 300 m on a **310 m** deck aimed 10 m short of her bow |
| the flare | ⛔ **none on an assisted strip** — `flare = !assisted && …`. A deck is flown onto, not floated over |

### 48.1 🔴 Proven by the trace, not by the suite

⚠ The scenario's verdict barely moved (water t 227 → 225.5), and on that alone I would have called the change dead — as I did the braking one
(§43). ⭐ **The live trace says otherwise, exactly as predicted:**

```
BEFORE          t=215.3 x=1051 z=37.29   …  t=220.1 x=1419 z=22.48  …  t=221.7 x=1537 z=-11.37  air=0   ← 137 m past her bow, in the water
AFTER           t=215.2 x=1024 z=26.91   …  t=216.8 x=1149 z=19.54  air=0                                ← ON HER DECK
                                                      MIN z = 19.54 — it NEVER went below deck height
```

⭐ Touchdown **59 m past her stern threshold**, inside her 1090→1400 deck, at **exactly** deck height; and at x 1024 it is **10 m lower** than
before, which is the smaller aim arriving. ⇒ 🔒 **the landing is FIXED and the trace proves it.** ✅ **165 / 165** land rails — the deck branch fires
only when a strip declares more run than it has.

### 48.2 ⚠ What still fails, and why it is a DIFFERENT defect

⛔ The regression still breaks its realism row at **t 225.5** — **after** the touchdown this trace shows at t 216.8. ⇒ ⭐ **the aircraft lands on her
and then something puts it in the water**, which fits `F3` (*put down*) passing while `F1` (*aboard her*) fails. ⭐ **The suspect is the TAXI-IN**:
after the rollout it taxis to a parking spot, and a land-sized taxi on a 310 m deck can drive off her.

⚠ **Not measured** — my sampler stops at `air=0`. ⇒ the next step is to sample **past** touchdown.

### 48.3 🔒 The lesson, since it reverses §43's rule

📌 §43 reverted a change because the scenario verdict did not move. ⭐ Here the verdict **also** did not move, and the change was **right** — the
trace showed it. ⇒ **a scenario's pass/fail is not the only evidence; when a fix targets a measured quantity, measure THAT quantity.** ⛔ Had I
applied §43's rule mechanically I would have reverted a correct fix.

## 49. 🔴 CE-14029, the REMAINDER MEASURED — it lands on her, then TAXIS OFF HER SIDE *(`2026-12-24`, aero)*

⭐ **Measured with the tool that works.** The live sampler failed three times on startup friction, so the question went to the regression's own
`atEnd` probes instead — one run, no API:

| probe on the END state | |
|---|---|
| `x > 1400` (past her bow) | ⛔ no |
| `x < 1090` (astern of her) | ⛔ no |
| ⇒ **x is INSIDE her 1090 → 1400 deck** | ✅ it is alongside her, not beyond either end |
| **`y < 175`** | ✅ **YES** — her hull spans **y 177.7 → 262.3**, so it is **off her PORT side** |
| `z > 10` | ⛔ no — **it is in the sea** |

⇒ 🔒 **It lands on her deck (§48), rolls out, and the TAXI-IN drives it off her port side into the water** — exactly the suspect §48.2 named, now a
measurement rather than a guess. ⭐ It fits every row: `F3` *put down* passes (it did land), `F1` *aboard her* fails (it is in the sea beside her),
and the realism row breaks at **t 225.5**, nine seconds after the **t 216.8** touchdown — the length of a short taxi.

### 49.1 The suspect, named but NOT measured

⚠ `TaxiIn` routes to a parking spot through the runway's **lane**: `lane = r.HalfWidth + TerrainRunway.LaneOffset` — **15 + 17.5 = 32.5 m** off her
centreline, which is still on her (y 187.5). ⛔ But a land **pad** reaches `PadDepth` **65 m** and a generic spot sits **45 m** out — both over her
side, which is why CE-14021 suppressed her pads and CE-14013 gave her declared spots at **±26 m**. ⇒ **the taxi may still route through land-sized
lane or pad geometry to reach a deck spot.** ⭐ That is the next thing to read — and it is a READ, not a run: `TaxiIn`'s legs against a framed
runway.

### 49.2 ⭐ Two lessons this row has now paid for twice

| | |
|---|---|
| ⭐ **when the instrument keeps failing, change the instrument** | three live runs died on startup; one regression run with `atEnd` probes answered it |
| ⭐ **probe the END STATE in three axes, not one** | `z` alone said *"in the water"* and I guessed twice; `x` **and** `y` **and** `z` together said *"alongside her, off the port side"*, which is the answer |

## 50a. ⛔⛔ CE-14043 — **SHE HELD HIM ON HER FLOOR WHILE HIS GEAR HELD HIM UP** *(aero, `2026-12-30`; unreal-ig's note, the user live in Unreal)*

🔒 **The user, in Unreal:** *"the jet when it starts the take off it suddenly jumps to the air high above the carrier and flutters there turning
randomly the whole time … and only when it should lift in the air it jumps back to the correct place"*.

⭐ **The IG was drawing exactly what HROT sent.** It dead-reckons between samples (`P + V·dt`), and the jet's sample said **z 19.54, climbing at
~100 m/s** — a velocity that disagreed with its own position.

### What was actually happening, measured frame by frame

| | |
|---|---|
| `AboardMarking.Mark` recorded `Aboard.Local` from the **surface probe** — the point on the DECK under the aircraft | ⭐ right for a man or a car, whose reference point IS on the floor |
| ⛔ **wrong for an aircraft**, whose reference point sits on its **GEAR** — this file's own caller says so: *"an aircraft's reference point sits on its gear, a UH-60's 1.75 m above the deck"* | |
| ⇒ `CarrySystem` put the body back at frame × `Local` (the floor) **every frame**, and the airfield model's `Rest` seated it on its gear again | |
| ⇒ `StepVelocity.Of` measured that fight: **`dz = 1.75 m` every frame, divided by `dt`** | 📐 traced: `beforeZ=19.540 afterZ=21.290 dz=1.7500` — **341 frames, never varying** |

⭐⭐ **That is why the number differed between the two traces and nobody could reconcile them:** ui measured **~105 m/s** at 60 Hz, I measured
**24–27 m/s** at the editor's ~15 Hz. ⇒ **the same 1.75 m, divided by a different `dt`.** ⛔ Not two bugs, and not a flaky one.

### The fix — **probe at the floor, ANCHOR where the body is**

`AboardMarking.Mark(..., anchorAt:)`: the FLOOR TEST still uses the surface probe (⛔ an aircraft probed at its own height is 1.75 m off a 5 cm
tolerance and would never be found aboard at all), while the RIDE ANCHOR is the body's own point. ⭐ The parameter defaults to the probe, so the
car and person callers are untouched — for them the two were always the same point.

⭐ **Proof:** `nv-carrier-jet-launch` **4/4** with a new realism row — *while it rolls on her deck it is never SENT climbing* — and the row is
🔴 **red-proved**: with the old anchor it fails at **t 5.25 s**, the moment the jet starts to taxi, while the three position rows stay green.
⚠ **A position-only scenario could never have caught this**: the jet's z never moved. It took a row about the VELOCITY.

⚠ **Not addressed here — `CE-14044`:** the jet turns a **full circle on the deck** before its run (yaw 0 → 180 → 0 over ~15 s). That is a realism
question about the taxi, not this defect, and it is filed rather than folded in.

## 50. ✅ AS-BUILT — CE-14029: a jet PARKS ON HER DECK. One transient dip remains *(`2026-12-24`, aero)*

### 50.1 Two fixes, both from the §49 measurement

| | |
|---|---|
| **the rollout's spot picker** | 🔴 For a framed runway `OnPad` is **false everywhere** (CE-14021 removed her pads), so it fell through to `r.Spot(end, 0)` — the LAND pad, **`SpotOffset` = 45 m** off her centreline — and the retry loop is `i < 2 * SpotsPerPad` = `i < 0` and **never ran**. ⇒ it taxied to **y = 220 − 45 = 175**, and her hull ends at **177.7**. 📐 The measured end was **y < 175**: an exact match. ⭐ Now a deck picks from `r.DeckSpots`, the table CE-14013 already gave the EQS |
| **`Rest`'s height** | 🔴 `float z = f.Ground(…)` unless `OnPaved` — and her declared spots sit **26 m** off the centreline, **outside** her 30 m strip, with no pads. ⇒ it rested on the **SEA**. ⭐ Now `f.Surface(…)` — the CE-14004 accessor, added for exactly this |

### 50.2 The verdict moved, and this time the suite shows it

| row | before | after |
|---|---|---|
| **F1** back **aboard the carrier** | ⛔ | ✅ |
| **F2** on one of her **DECLARED spots, IN HER FRAME** | ⛔ | ✅ |
| **F3** its model put it down | ✅ | ✅ |
| end `z > 10` (her deck, not the sea) | ⛔ | ✅ |
| **R1** never touches the water | ⛔ t 225.5 | 🔴 **still ⛔ t 225.75** |

⇒ 🔒 **A fixed wing is born on her deck, launches off her bow, flies its mission, recovers onto her, taxis, and PARKS ON ONE OF HER DECLARED SPOTS,
measured in her frame.** ✅ **193 / 193** rails.

### 50.3 🔴 What is left: ONE transient dip

⛔ `R1` breaks at **t 225.75**, ~9 s after the **t 216.8** touchdown, and the aircraft then recovers and parks correctly. ⇒ a **momentary** drop
below z 1 at the rollout→taxi handover, not a final state.

⚠ **I tried the obvious cause and it was not it:** giving `Rest` the runway's own height as the `SurfaceZ` hint instead of the aircraft's current z
left the water contact **at the same frame, t 225.75** ⇒ **reverted**, unproven, exactly as §43's braking change was. ⭐ The remaining suspect is a
frame where something other than `Rest` writes the position — `Rollout`'s own `Straighten`/`OnLine` — and finding it needs the trace **between t 216
and t 226**, which no `atEnd` probe can give.

## 51. ✅✅ CE-14029 CLOSED — the full round trip is GREEN *(`2026-12-24`, aero)*

```
PASS  (F1) it is back aboard the carrier at the end
PASS  (F2) it is on one of her DECLARED spots, measured IN HER FRAME
PASS  (F3) its model has put it down
PASS  (R1) it NEVER touches the water — neither off her bow nor coming home
PASS  (R2) it never ends past her bow or astern of her — it stops ON her deck
PASS       it really left — 3 km east at t 45
```

🔒 **Born on her deck → launches off her bow → flies its mission → recovers onto her unprompted → stops on her deck → parks on one of her declared
spots.** ⭐ All of it in the product, with every row machine-checked.

### 51.1 The last defect, and the revert that was RIGHT

📐 The full-rate trace (every HTTP sample, t 208 → 238) ended the guessing:

```
t=216.37  x=1140.9  z= 19.540  air=0   ← touchdown ON her deck
t=220.08  x=1401.1  z= 19.540  air=0   ← rolled out to her BOW (1400)
t=220.22  x=1409.7  z=-23.250  air=0   ← *** PAST her bow, through the sea ***
```

⇒ **260 m of rollout on 259 m of remaining deck.** ⭐ The fix is `BrakingOn` — her **arrestor wire**, the exact mirror of the catapult.

🔒 **And it is the change I BUILT AND REVERTED at §43.** ⚠ The revert was **right then**: the aircraft was still landing **137 m past her bow** and
never reached a rollout, so the change could not matter and nothing could prove it. ⭐ It is right **now** only because §48 put the wheels on her
deck first. ⇒ **"it changed nothing, so revert it" was correct AND the change was correct — a fix can be unprovable until an earlier one lands.**

### 51.2 What this row cost, and what it bought

| guesses that were WRONG | the Busy gate *(a real but separate fix)* · the height reference · the circuit · the braking *(premature)* · the `SurfaceZ` hint |
|---|---|
| **what found each real defect** | **the trace, every time** — the land flare and 300 m aim (§47), the land pad spot picker (§49), `Rest` on bare terrain (§50), the land rollout (§51) |

🔒 **Five fixes, four of them invisible to every rail, none found by reading code.** ⭐ The one lesson, paid for repeatedly: **when a behaviour is
wrong, watch the behaviour** — at full rate, in three axes, with nothing else touching it.

## 52. 🔴 CE-14030 — A REGRESSION I INTRODUCED: an aircraft recovering onto a ship STOPS HER *(`2026-12-24`, aero)*

⚠ **Found by re-running the carrier suite after the CE-14029 work** — which is why R-4277 says to run it.

| scenario | now |
|---|---|
| `nv-carrier-jet-round-trip` | ✅ green (the new one) |
| `nv-carrier-plane-recovers` (moored) | ✅ green |
| `nv-carrier-heli-ride` — **she sails 250 m with a parked helicopter aboard** | ✅ green |
| `nv-carrier-plane-recovers-underway` | 🔴 **RED** — every AIRCRAFT row passes (it recovers onto her and parks on a declared spot), but **F3 fails: she never steams.** Probes: her x is not even **> 1260** from a start of **1250** |

### 52.1 What it is NOT

⛔ **Not "framed ships cannot move"** — `nv-carrier-heli-ride` sails her **250 m** with a helicopter parked aboard, and it is green.
⛔ **Not an exception** — the log is clean and the run completes its full **10 801 steps / 180 s**.
⛔ **Not the scenario** — the order row is intact and she is named correctly.

⇒ 🔒 **The difference between the green `heli-ride` and the red `-underway` is that the aircraft is running `ReturnToBase` onto her.** ⇒ **an aircraft
RECOVERING onto a ship stops that ship from moving.**

### 52.2 The suspects, in order

| | |
|---|---|
| **CE-14024 slice 2** | `ReturnToBaseBehavior` now calls `AirfieldUse.RunwayOf` **every tick**, which calls `Airfields.Resolve` → `DoorStates.Of(world, terrain)` → a `FramePoses` build, from inside the brain phase |
| **CE-14025** | that path then **writes** `HomeRunway` with `GetComponentRW` every tick |
| **CE-14008** | `TerrainRunway.Repose` **mutates the shared posed runway** held by `FramePoses` |

⚠ **All three are mine, all three are per-tick, and all three touch the frame machinery the ship's own motion uses.** ⛔ I have not measured which.

### 52.3 ⭐ Why it is FILED and not fixed here

🔒 The honest reason: this session has run far too long to start a new investigation into per-tick frame-table interactions, and my last five hypotheses on the
neighbouring row were wrong four times. ⭐ What the next session gets instead is a **tight bisect target**: three named commits, a green control
(`heli-ride`) and a red case (`-underway`) that differ by one behaviour.

## 53. ✅ CE-14030 RESOLVED — **IT WAS NOT MY REGRESSION, AND THREE BISECTS SAID SO BEFORE I LOOKED** *(`2026-12-24`, aero)*

### 53.1 The cause

🔒 **Her goal was off the edge of another lane's new open-water grid.**

```
[Terrain] open-water grid for 'coast': 40 × 40 cells of 50 m   (CE-5092)   ⇒ 2000 m square
her ordered goal:  x = 2100                                                 ⇒ OUTSIDE it
```

⭐ `CE-5092` (terrain/backend, merged into aero in the ordinary lane merges) made a ship of ≥ 100 m plan on an **open-water route**, and *"a route must end at its
goal (within one cell) — else no route."* ⇒ a 310 m carrier ordered to a point **100 m beyond the grid** gets **no route and never moves.**
⭐ Goal **2100 → 1900** and the scenario is **5 / 5**, every row green, nothing else changed.

### 53.2 ⭐⭐⭐ The lesson — and it is about MY reasoning, not the bug

⛔ **I filed this as "a regression I introduced" and named three suspects — all mine. All three were WRONG, and the bisect proved it one by one:**

| bisect | result |
|---|---|
| CE-14024 slice 2 (the per-tick `RunwayOf`) **off** | 🔴 she still does not steam |
| CE-14025 (the `HomeRunway` write-back) **off** | 🔴 she still does not steam |
| CE-14026 (a landed aircraft becomes `Aboard`) **off** | 🔴 she still does not steam — **and F1 flipped red, proving the switch worked** |

⇒ 🔒 **Three eliminations bought more than my three hypotheses did**, because each was a fact whichever way it came out.
⭐ The answer appeared the moment I stopped guessing at my own code and **read the commit range** — which was full of OTHER lanes' work, including a ship-movement rewrite.

| ⭐ the habit this earns | |
|---|---|
| ⭐⭐⭐ **"I changed things and something broke" is a HYPOTHESIS, not a diagnosis** | ⛔ I wrote "a regression I introduced" into a tracker row, a design section and a commit message **before eliminating a single suspect** |
| ⭐⭐⭐ **On a lane that merges others, READ THE COMMIT RANGE before blaming your own diff** | 📌 `git log <last-known-good>..HEAD` named the cause in one screen: an open-water planner for ships ≥ 100 m. My carrier is 310 m |
| ⭐⭐ **A green CONTROL is worth more than a suspect list** | ⭐ `nv-carrier-heli-ride` sails her 250 m and stayed green — because **its goal is inside the grid**. That was the discriminator all along |
| ⭐⭐ **Bisect by DISABLING, one switch at a time** | ⭐ each run is information either way; ⛔ a hypothesis is only information when it is right |

### 53.3 What was actually wrong, and who owns it

⭐ **Nothing in the engine.** ⚠ **The scenario asked for something the new planner cannot do**, and the planner declined — correctly. ⇒ the fix is the scenario's goal.
⚠ **One residue worth another lane's eye:** the refusal is **silent in the scenario log** — `CE-5092`'s commit says *"else no route, loudly"*, and nothing loud reached
the run's log. ⭐ Filed as **CE-14031** to terrain/backend: a ship that refuses a route should say so where a scenario run can see it.

## 54. ⚠ CE-14019 CORRECTED — **"reproduced" was too strong; four probes came back NEGATIVE** *(`2026-12-24`, aero)*

### 54.1 What is actually known

| ✅ **the observation is real** | twice, with evidence: `git status` showed `assets/terrain/coast/preview.jpg` **deleted**, and it was restored with `git checkout --`. A committed 5 KB JPEG, gone |
|---|---|
| ⛔ **the TRIGGER I named is not supported** | I wrote *"a scenario run deletes it"* into the tracker. **Four targeted probes today say otherwise** |

```
① scripts/scenario-regression.sh nv-carrier-heli-land (coast)          → preview SURVIVES
② the same with assets/terrain/coast/ made READ-ONLY                   → survives, run still PASSES, nothing complains
③ a hand-driven --mode all + POST /scenario/load/live + kill           → survives
④ the same + POST /scenario/save                                       → survives (save ok:true)
```

⇒ ⭐ **the row is downgraded from *reproduced* to *observed twice, trigger unknown*** — and the four negatives are recorded so nobody spends the time again.

### 54.2 ⭐ The lesson, and it is the SECOND time today

🔒 **"It happened while I was doing X" is not "X does it."** ⛔ I wrote a mechanism into a tracker row from a correlation, exactly as I wrote *"a regression I
introduced"* into CE-14030 from one — ⭐ and both were wrong, both corrected by the cheapest possible experiment: **try to make it happen on purpose.**

| ⭐ the habit | |
|---|---|
| ⭐⭐⭐ **a row that claims a TRIGGER names the command that reproduces it** | ⛔ if you cannot write that command, the row says *observed*, not *reproduced* |
| ⭐⭐ **negative probes are worth recording** | ⭐ four ruled-out paths are most of the value here; ⛔ an un-narrowed bug invites the same four probes next time |
| ⚠ **probe ② is interesting on its own** | ⭐ the scenario **passes with its terrain folder read-only** ⇒ whatever writes there is **not needed by a run**, which is a useful fence for whoever finds the culprit |

## 55. ✅ CE-14011 BUILT — **WIND OVER THE DECK: her own motion makes her wind** *(`2026-12-24`, aero)*

### 55.1 The rule

🔒 **The apparent wind over a deck is the true wind MINUS her own velocity.** ⭐ `toward` is the direction the wind blows TOWARD, so a ship steaming
**into** the wind moves against that vector and subtracting her velocity **lengthens** it — which is exactly what a carrier turning into the wind buys
her aircraft. ⚠ Ashore the frame is null and the arithmetic is **bit-for-bit what it was**.

### 55.2 ⭐ The blocker had already dissolved

📌 The row was filed **HALF-BLOCKED**: *"the brain callers hold only thresholds from an EQS answer, which does not say whose frame they are."*
⭐ **`CE-14024` removed that** — `Airfields.Resolve` finds the live runway, and its `Frame`, **from exactly those two endpoints**. ⇒ the fix needed no
signature change and no new plumbing. ⚠ **Nobody re-checked the blocker when the thing that dissolved it was built**; it was found only by reading the
row against today's code.

### 55.3 ⭐⭐ Two entry points, ONE rule — and `R-2084` decided the shape

| caller | entry | why |
|---|---|---|
| ⭐ the **motion node**, EVERY FRAME | `IntoWind(world, TerrainRunway r, …)` | 🔴 it **already held `r`** and threw it away to pass two points — ⛔ making it pay `Resolve`'s table walk per frame would have been an allocation-free but needless hot-path cost |
| ⭐ the **brain**, at brain cadence | `IntoWind(world, a, b, …)` | it holds only an EQS answer's two points, and already resolves nearby |
| ⭐ both | `IntoWindOver(world, a, b, frame, …)` | **the single rule**; ⛔ no second implementation (CLAUDE.md: one implementation per concept) |

### 55.4 Gates

```
RunwayProcedureTests + the 11 neighbouring land classes   195 / 195   (0 build errors)
RunwayClaimsTests                                          12 / 12
nv-carrier-jet-launch                                      PASS
nv-carrier-heli-launch                                     PASS
🔴 red-proof: drop the SimVelocity term ⇒ ACarriersOwnMotion_MakesHerWind RED (1 failed), the ashore rail still green — correctly, it has no frame
```

⚠ **A trap caught in the act:** the first run printed **`Failed: 0, Passed: 21`** with **12 build errors** — the weather's fixed-size buffers need `unsafe`,
the test assembly never rebuilt, and the STALE BINARY reported a green. ⇒ ⭐ **printing the error count beside every test count is what caught it**, exactly as
CLAUDE.md's first stale-binary trap says.

## 56. ✅ CE-14019 DIAGNOSED AND FIXED — **a terrain RE-IMPORT deletes the committed preview** *(`2026-12-24`, aero; cross-lane into terrain's importer)*

### 56.1 The mechanism, found in the code

```
TerrainImporter.Swap(tmp, target, rep):
    Move(target, old)                 ← the WHOLE existing terrain folder is moved aside
    Move(tmp, target)                 ← the fresh import takes its place
    oldHash == null ⇒ Directory.Delete(old, true)        ⛔ the old folder, and everything in it, is DELETED
    else            ⇒ Move(old, versions/<oldHash>)      ⛔ or BURIED under versions/
```

⭐ **An import produces no `preview.jpg`** — measured on a fresh `airfield` import: heights, the SUMO net and roads, **no image**. ⚠ But `R-4117` (user) commits
`assets/terrain/<name>/preview.jpg` **on purpose** — it is embedded in the product. ⇒ **either branch takes the committed file out of the folder**, and the
working tree silently loses it.

### 56.2 Why my four probes missed it — and the correlation that cracked it

🔒 **A WARM terrain is never re-imported.** ⇒ ⛔ my two harness runs, the read-only probe, the live load and the save (§54) **all ran warm** and could not
possibly reproduce it. ⭐ A re-import happens only when the **input set changes**:

```
2dcab1d4  12-24 13:21  CE-3846: coast's test ford banked 1:3        ← another lane edits assets/terrain-input/coast
ec9347c1  12-24 14:37  aero CE-14019: reproduced — ... again        ← my next coast run loses the preview
(all four negative probes: after 17:00, terrain warm)
```

### 56.3 The fix, and why it is NARROW

⭐ `CarryCommittedPreview(old, target, rep)` — after the swap, copy `preview.jpg` across when the new folder has none. ⛔ **Only that one named file**, because
it is the only one the user's ruling commits into an import's own target; the rail asserts an ordinary file is **still** not carried.

```
the importer's whole suite        123 / 123   (0 build errors)
🔴 red-proof: disable the copy ⇒ CE14019 RED (1 failed), its neighbour still green
```

⚠ **The red-proof had to be done TWICE**: the first mutation (`if (false) Call(...)`) **broke the build**, so a stale binary printed `Passed: 2` — a false green,
the very trap CLAUDE.md names. ⭐ The compiling mutation then reddened exactly the right rail.

### 56.4 ⚠ Two findings that are not mine to fix

| | |
|---|---|
| ⛔ **a first-use terrain import RACES the harness's 30 s no-progress timeout** | 📐 `airfield` takes **~220 s** to import; `scripts/scenario-regression.sh` kills the load after **30 s with 0 steps**, so the run is VOID and the import never completes — **every** retry restarts it. ⭐ Warm it out of band first (a `--mode all` live load has no such timeout). ⇒ **this is why `ab-c130-heavy-drop-raid` could not be judged on this VM** |
| ⛔ **a killed import leaves ~250 MB of `<name>.import-<guid>` litter** | 📐 two abandoned dirs, **495 MB**, from my two killed runs — removed by hand. ⭐ `ImporterTests` already asserts no leftovers on the HAPPY path; nothing cleans up after a kill |

## 57. 🔴 CE-14032 — **a helicopter never comes home to a carrier that MOVED while it was away** *(`2026-12-24`, aero; ui's walk, reproduced by machine)*

### 57.1 Reproduced, from ui's note

⭐ `nv-carrier-heli-returns-after-she-moved` — ui walked this in the editor ([`NOTE_Ui_To_Aero_…`](../../blueprints/batches/NOTE_Ui_To_Aero_Helo_Recovery_Underway_Never_Lands.md));
this is the same thing as a **machine-checked scenario**, committed RED to pin it:

```
PASS  (F1) she really moved - at least 250 m        (Order.Move, as in ui's walk)
PASS  PROBE the helo really left her                (t 42.5 s)
FAIL  (F2) it is back ABOARD her at the end
FAIL  (F3) its model has put it down                ← still AIRBORNE at t 300
```

### 57.2 ⚠ Why my green `-underway` scenario did NOT catch it

| | `nv-carrier-plane-recovers-underway` ✅ | this one 🔴 |
|---|---|---|
| the aircraft | starts **AIRBORNE** | **parked on her deck**, launches |
| the ship | **steams continuously** while it recovers | **moves 350 m and STOPS** |

⇒ 🔒 **the recovering aircraft was never AWAY while she moved a long way.** ⭐ That is the gap, and ui found it by walking the product.

### 57.3 ⭐⭐ The leading cause — **named in §27 of this very design, a day before it bit**

⚠ **Hypothesis, not yet measured** — stated so nobody builds on it unchecked:

> §27: *"It holds while the deck moves less than `TerrainRunway.MatchDistance` between two reads — 0.5 m at 30 kn and 30 Hz."*

⭐ `Airfields.ReAnchor` works by `Resolve`, which matches a saved pair to a live runway **within 5 m**. ⇒ while an aircraft asks EVERY TICK the deck has barely moved and
the handle converges — ⛔ **but an aircraft that is AWAY stops asking, she moves 350 m, and the saved pair now matches NOTHING.**

⭐⭐ **And §27.3 already names the cure**: *"the cure is to hold the handle frame-relative, as `Aboard` does."* ⭐ `CE-14024` did exactly that **for CLAIMS**
(`CoverClaim.RunwayFrame`) — ⛔ **`HomeRunway` is still two WORLD points.** ⇒ the fix is to finish the job the design already specified.

⚠ **What I have NOT established:** whether `AirfieldUse.RunwayOf` then falls back to the EQS (which would find her deck at her new position) — ui saw *"`Choose` gets no
free spot"*, which is a SPOT failure, not obviously a runway failure. ⇒ **measure which of the two fails before building.**

## 58. ⛔⛔ CE-14032 MEASURED — **both hypotheses were WRONG, mine and ui's; the helicopter has NO BRAIN** *(`2026-12-24`, aero)*

### 58.1 What the instrument said

```
helo 1001  ship 1000
t= 25.9 … 46.9   x 1234 → 1843   air=1  phase=Following      ← it flies its ordered move
t= 52.2          x 1860.7        air=1  phase=Completed      ← and then just SITS there, airborne
=== HELO BRAIN ===   {"hasBrain": false, "note": "No BehaviorState on this entity."}
=== HELO TRACE ===   {"tier": "none", "note": "Entity has no BehaviorState."}
ship at end: x 1594  (she moved her 350 m)
```

| ⛔ hypothesis | verdict |
|---|---|
| **mine (§57.3)**: `ReAnchor`'s 5 m match is stale after she moves 350 m | 🔴 **WRONG — not reached.** `ReturnToBase` never runs at all |
| **ui's**: the spot query / `Taken` uses spots posed where she WAS | 🔴 **WRONG for THIS run** — `Choose` never runs either |

⇒ 🔒 **The aircraft completes its ordered move and has no behaviour left to run.** ⭐ The measurement cost one scripted run; **both hypotheses had survived a day of
reasoning.**

### 58.2 ⚠⚠ AND IT MEANS MY "REPRODUCTION" IS NOT YET ui's BUG

⛔ **I must retract half of §57.** ⭐ ui's walk authored a PLAN through the editor (*Wait → Move → Return to base*) — a **mission plan, and therefore a brain**.
⛔ **My scenario ordered over the API instead, and its helicopter has no `BehaviorState` at all.** ⇒ the two end the same way — *"it never comes home"* — ⛔ **but
not demonstrably by the same mechanism.**

🔒 **So `nv-carrier-heli-returns-after-she-moved` pins A defect. It is not established to pin ui's.**

### 58.3 ⭐⭐ What it DID find, and it is sharper than what I was looking for

📐 **The jet round trip (§51) returns home UNPROMPTED with no brain either** — that path is the **MOTION model**: `FixedWingModel` + `HomeRunway` enter `Landing`
when a move `Completed`. ⭐ **This helicopter, in the same situation, does not.**

⇒ 🔒 **The crisp question, which neither hypothesis would have reached: why does a FIXED WING go home when its move completes and a ROTORCRAFT does not?**
⭐ `FixedWingModel.Airfield.cs` holds the whole field procedure; ⚠ whether `RotorcraftModel` has any equivalent *"my move is done, my home is a deck"* path is
**the next thing to measure** — and it is a far better question than the one I started with.

### 58.4 The lesson, and it is today's third of the same kind

⛔ I filed a tracker row, a design section and a NOTE to another lane naming a cause — **§27's re-anchor** — that **the first measurement did not even reach**.
⭐ I had marked it *"hypothesis, not yet measured"*, which is why this costs a correction and not a wrong build. ⇒ 🔒 **the marking is what made it cheap; the
guess is still what made it necessary.**

## 59. ⛔⛔⛔ CE-14032 — **FOUR hypotheses dead, including §58's. I am STOPPING the guessing and recording the state** *(`2026-12-24`, aero)*

### 59.1 The measurement that killed §58, one hour after I wrote it

```
nv-carrier-plane-recovers-underway  (GREEN - it recovers aboard her)   z=122.2  hasBrain: False  Aboard: False
nv-carrier-heli-returns-after-she-moved (RED)                          z= 19.5  hasBrain: False  Aboard: True
```

🔒 **The GREEN scenario's helicopter has NO BRAIN EITHER, and it lands aboard her perfectly.** ⇒ ⛔ *"no `BehaviorState`"* **cannot be the cause**, and §58's
account — *"it has no brain, so `ReturnToBase` never runs"* — is **WRONG as an explanation of the difference**.

### 59.2 ⛔ The scoreboard on this ONE row, in one day

| # | hypothesis | killed by |
|---|---|---|
| 1 | **mine**: `ReAnchor`'s 5 m match goes stale after she moves 350 m | the brain probe — never reached |
| 2 | **ui's**: the spot query / `Taken` uses spots posed where she WAS | the same probe — never reached |
| 3 | **mine (§58.3)**: a fixed wing goes home via `FixedWingModel` + `HomeRunway`, a rotorcraft has no such path | ⛔ **`HomeRunway` appears in NEITHER motion model** — only in the brains and the UI |
| 4 | **mine (§58.1)**: this helicopter has no `BehaviorState`, so nothing runs | ⛔ **the GREEN one has none either** |

### 59.3 ⚠ And a flaw in my OWN measurements, stated plainly

⛔ **I sampled the two scenarios at different times** — the red one at **t 52**, the green one at **t ≈ 8**. ⭐ A `BehaviorState` could be created later, so
*"hasBrain false at t 8"* is **not** *"never has a brain"*. ⇒ **row 4 is killed as an EXPLANATION, but the green scenario's brain state over time is NOT established.**

### 59.4 🔒 What is actually KNOWN, and what the next session should do

| ✅ measured | |
|---|---|
| the red scenario's helo reaches **`phase=Completed`, airborne, at t 52** and stays there | |
| it is **`Aboard: True`** at spawn (parked on her deck); the green one is **`Aboard: False`** (airborne) | ⭐ **the one measured difference left standing** |
| `HomeRunway` is read **only** by `ReturnToBaseBehavior`, `AirfieldUse` and the UI | ⛔ never by a motion model |

⭐ **The next step is a COMPARISON, not another hypothesis**: sample BOTH scenarios on the SAME clock (t 10, 30, 60, 120, 200) for `hasBrain`, `Aboard`,
`phase` and position. ⛔ Do not touch code until that table exists.

### 59.5 The honest summary

⚠ **Four causal accounts in one day on one row, every one of them confident, every one of them wrong.** ⭐ What kept the cost to corrections rather than wrong
builds: each was written down as a hypothesis, each was cheap to kill, and **no code was changed on any of them.** ⛔ What it cost anyway: a wrong NOTE to another
lane (corrected), and a design section I had to overturn an hour later.

## 60. ⭐⭐⭐ THE COMPARISON TABLE — **and it convicts MY OWN feature test** *(`2026-12-24`, aero)*

### 60.1 Both scenarios, one clock, no hypothesis

```
nv-carrier-plane-recovers-underway   (GREEN - "the under-way recovery")
     t        x        z  air        phase  brain  Aboard
  10.6   1171.4   104.01    1    Following  False   False
  31.3   1210.0    19.54    0       Landed  False    True     ← LANDED at t 31
 281.5   1210.0    19.54    0       Landed  False    True     ← and sits there

nv-carrier-heli-returns-after-she-moved   (RED)
  20.9   1180.7    19.54    1    TakingOff  False    True
  60.4   1860.3    95.00    1    Completed  False   False     ← move done
 282.0   1860.3    95.00    1    Completed  False   False     ← and sits there, AIRBORNE
```

### 60.2 ⛔⛔ What it convicts — **my own scenario does not test what its name says**

🔒 **The GREEN helicopter never "recovers" at all.** It starts **airborne 200 m from her**, flies its INITIAL navigation intent, and **lands at t 31** — while she
has barely moved. ⛔ **There is no sortie, no return, and no brain.** ⇒ **`nv-carrier-plane-recovers-underway` tests *"an aircraft lands on a deck"*, not
*"an aircraft RECOVERS onto a ship under way"*.**

⚠⚠ **And I told ui the opposite** — *"the under-way recovery is tested again"* — in a NOTE, today. ⭐ **Corrected in that note.** 🔒 `R-4277` says a feature works
when its scenarios pass; ⛔ **a scenario that passes while testing something weaker than its name is worse than no scenario**, because it buys false confidence —
and it bought mine.

### 60.3 ⭐ What is now solidly known

| | |
|---|---|
| ✅ **an aircraft with no brain that COMPLETES a move just sits** — airborne, forever | both scenarios, every sample |
| ✅ **neither helicopter scenario exercises a return-to-base at all** | the green one lands off its initial intent; the red one never starts one |
| ✅ **the JET round trip (§51) DOES fly a full sortie and recover** — launch, 3 km out, back, down on her deck at t 269.9 | its own trace |
| ⛔ **why the jet comes home and these do not is STILL OPEN** | ⚠ and I will not guess it a fifth time |

### 60.4 The next measurement, named precisely

⭐ Run the **same table** against `nv-carrier-jet-round-trip` — the one case that demonstrably returns. ⭐ Its `brain` / `Aboard` / `phase` columns at the moment
its outbound move completes are the whole question: **something there starts a recovery, and in the helicopter cases nothing does.** ⛔ No code until that row exists.

### 60.5 ⛔ The jet row is NOT measured — the probe went VOID, and the instrument is the problem

📐 Attempted twice. ⛔ **`t` stayed at `0.0` for every sample** — the sim never advanced, so the run says **nothing** about the jet:

```
jet 1001 | the ONE case that demonstrably returns
   0.0   1110.0    19.54    1         Idle  False   False     ← and 14 more identical samples
```

⚠ **Four failures on this hand-rolled probe in one evening**: an HTTP **409** on the load, the wrong entity key (`data` is a LIST), the wrong order params
(`Location`/`Speed`, not `target`/`speed`), and now a **sim that never started**.

| ⭐ the lesson for the next session | |
|---|---|
| ⭐⭐⭐ **`scripts/scenario-regression.sh` already does all of this correctly** — load, wait for the gate, play, replay the `do` rows in SIM time, judge | ⛔ my probe re-implements it badly, and every defect in it costs a 6-minute cycle |
| ⭐⭐ **so put the question in the SCENARIO, not in a probe** | ⭐ an `expect` row with `after`/`never` can ask *"is it still airborne at t 200?"* as well as any sampler, and the harness guarantees the run actually RAN (`steps`, `simEnd`) |
| ⚠ **the one thing the harness cannot give is `hasBrain`** | ⭐ that is the only reason to reach for the API at all — and `GET /entities/{id}/brain` works fine; it was everything AROUND it that failed |

⇒ 🔒 **`CE-14032`'s next step is unchanged and still unmeasured**: the jet's `brain` / `Aboard` / `phase` at the moment its outbound move completes.
⛔ **Nothing about the jet may be asserted from this evening's runs.**

## 61. ✅ CE-14032 — **the question answered, through the HARNESS, in one run** *(`2026-12-24`, aero)*

### 61.1 The measurement the probe could not get

⭐ Asked as an `expect` row in **both** scenarios, so the harness ran it and proved the runs RAN:

```
PROBE  it has a RUNNING BEHAVIOUR at the end  (BehaviorState.ActiveBehaviorHash != 0)
  nv-carrier-jet-round-trip              ✅ PASS   ← and this is the one that RECOVERS onto her
  nv-carrier-heli-returns-after-she-moved ⛔ FAIL   ← and this is the one that never comes home
```

⇒ 🔒 **The aircraft that returns has a running behaviour; the one that does not, has none.** ⭐ Measured in **one** run after **four** hand-rolled probes failed —
exactly the lesson §60.5 drew.

### 61.2 ⚠ This REHABILITATES §58 — and shows why §59 killed it wrongly

⛔ §58 said *"the helo has no brain, so nothing runs"*; ⛔ §59 killed it because **the GREEN `-underway` helo has no brain either and lands fine.**
🔴 **That kill was invalid, and §60 is why**: the green helo **never returns at all** — it lands off its INITIAL intent. ⇒ I compared the red case against a
scenario that **does not do the thing in question**, and drew a conclusion from it.

| ⭐ the real shape, consistent with every measurement so far | |
|---|---|
| **recovers onto her** ⇔ **has a running behaviour** | the jet |
| **no running behaviour** ⇔ **never recovers** | both helicopters (the green one only LANDS, off its initial intent) |

⚠ **Stated as a correlation over three cases, not a proven cause** — ⛔ I have been wrong four times on this row by calling a correlation a mechanism.

### 61.3 ⭐ The next question, now sharp

🔒 **Why does the jet get a running behaviour and the helicopter not?** ⭐ Both are spawned from `scenario.json`; ⚠ **the helicopter even carries a `Behavior` key
and the jet does not** — so the obvious reading is backwards, and that is where to look first.

## 62. ✅ TWO DEFECTS, SEPARATED — **ui's is now reproduced by machine, and the hypotheses I buried are back** *(`2026-12-24`, aero)*

### 62.1 ui built the faithful case; aero ran it long

⭐ ui's [NOTE](../../blueprints/batches/NOTE_Ui_To_Aero_The_Plan_Authored_Version_Exists.md): their walk already exists as **`scenarios/tutorials/tut-19-the-carrier`**,
with the return authored as a **PLAN step** — so the brain runs it. ⭐ Copied to **`nv-carrier-heli-plan-authored-return`** (their key untouched) and run to
**t 420**, as they invited:

```
PASS  PROBE it HAS a running behaviour at the end     ← ReturnToBase IS running
FAIL  (F1) it is back ABOARD her at the end
FAIL  (F2) its model has put it down                  ← still AIRBORNE after 420 s
```

### 62.2 🔒 The two defects, now cleanly separated

| | aero's `…-returns-after-she-moved` | **ui's** `…-plan-authored-return` |
|---|---|---|
| the return is | an **API order** | a **PLAN step** |
| a running behaviour at the end | ⛔ **none** | ✅ **yes — `ReturnToBase`** |
| what fails | it completes its move and **sits** | **`ReturnToBase` runs for 420 s and never lands** |

⇒ ⭐ **They are different defects.** ⛔ Everything I measured for most of tonight was on MINE, while ui's note was about THEIRS.

### 62.3 ⚠⚠ AND THIS REVIVES THE HYPOTHESES §59 BURIED

🔒 **§59 killed my re-anchor story and ui's spot-query story because *"the brain never runs, so neither is reached."*** ⭐ **In ui's case the brain DOES run** ⇒
`RunwayOf`, `ReAnchor`, `Choose` and the spot query **are all reached**. ⛔ **Both hypotheses are candidates again** — ⚠ **not conclusions; I am not re-asserting
either.** 🔒 What killed them was evidence from the WRONG CASE, which is the same error as §59's own.

### 62.4 ⭐ The next measurement, on the case that now has a brain

⭐ Run ui's case with the brain trace armed (`POST /trace/observe`, then `GET /entities/{id}/trace`) **or** add `expect` rows for the runway handle, and see which
of the two reaches its failure: **the runway lookup** (my §27 re-anchor) or **the spot pick** (ui's `Choose`). ⛔ No code until that is measured.

## 63. ⭐⭐⭐ CE-14032 NARROWED — **it FOLLOWS her and never CLAIMS. ui's instinct was right; mine was not** *(`2026-12-24`, aero)*

### 63.1 The discriminator, asked through the harness

```
DX3  she really sailed north (y > 400)                       ✅ PASS
DX4  the HELO followed her north (y > 400)                   ✅ PASS   ← it TRACKS her
DX1  does it hold a runway claim at all? (RunwaySince > 0)   ⛔ FAIL   ← NO CLAIM
DX2  is the claimed runway at her CURRENT y?                 ⛔ FAIL   (no claim ⇒ nothing to place)
PROBE  a running behaviour at the end (ReturnToBase)         ✅ PASS
```

### 63.2 🔒 What that settles

| | |
|---|---|
| ⛔ **MY re-anchor story is NOT supported** | 🔒 **`DX4`: the helicopter follows her to her CURRENT position.** ⛔ A stale 5 m handle would have left it circling where she WAS — it does not. ⇒ the handle is good enough to bring it over her |
| ⭐ **ui's instinct is the one standing** | they wrote *"`Choose` gets no free spot"*. 📐 **It holds NO claim at all** (`RunwaySince == 0`) while hovering over her with `ReturnToBase` running ⇒ **the failure is at or before the CLAIM, and the spot pick is the live candidate** |
| ⚠ **stated honestly** | `DX1` is an **end-state** sample: it could in principle have claimed earlier and released. ⛔ But it hovered for **400 s** with no claim at the end, which is the shape ui described |

### 63.3 ⭐ Why the harness got this and four probes did not

🔒 **Every one of DX1–DX4 is one `expect` line.** ⭐ `CoverClaim` is a COMPONENT — `RunwaySince`, `RunwayA`, `RunwayB`, `RunwayFrame` are all readable by a field
row — so *"does it hold a claim, and where?"* needed **no probe, no trace, no API**. ⇒ ⭐⭐ **the question I spent four failed probes on was always expressible in
the thing that already works.**

### 63.4 The next step, on the live candidate

⭐ Measure the **spot pick** in ui's case: `FindParkingSpots` near the deck, and `SpotClearTest` / `Taken` against her **declared** `DeckSpots` (CE-14013) at her
CURRENT pose. ⚠ **`CE-14023` already made a runway with no spots fail to swallow the match** — ⭐ so the first question is whether her deck's spots are being
OFFERED at all once she has moved. ⛔ Still no code until that is measured.

## 64. ⭐⭐⭐ CE-14032 — **the parking sensor is POINTED ONCE AND NEVER RE-POINTED.** A named candidate, not yet proved *(`2026-12-24`, aero)*

### 64.1 What the code says

```csharp
// ReturnToBaseBehavior.Choose
var child = EqsChildSensor.Find(world, self, SpotSite, ws.Diverts);
if (child.IsNull)                                   // ⛔ ONLY when it does not exist yet
    EqsChildSensor.Ensure(world, self, SpotSite, new EqsSensor {
        BlueprintId = FindParkingSpots.BlueprintId, SearchRadius = 500f,
        ContextPoint1 = ws.RunwayA, …               // ⛔ the anchor, FROZEN at creation
    }, ws.Diverts);
```

🔒 **`ContextPoint1` appears EXACTLY ONCE in the whole file.** ⛔ There is no repoint and no `Refresh`.

⭐⭐ **And the sibling node does it properly** (`EqsTacticsNodes.cs:544-556`):
```csharp
repoint = Moved(new ThreatAim(ws.Threat, ws.HeardId, ws.HeardPoint), in threat);
if (repoint) { EqsChildSensor.Refresh(world, child, in config); ws.LastAnswerTick = 0; }
```
⇒ 🔒 **`EqsChildSensor.Refresh` already exists and is under-adopted** — the seam law's exact shape, for the N-th time on this repo.

### 64.2 ⭐ Why it fits EVERY measurement

| measured | explained |
|---|---|
| `DX4` the helicopter **follows her** to her current position | ⭐ `ws.RunwayA` IS re-anchored every tick (CE-14024/14025) — **the aircraft's aim is fine** |
| `DX1` it holds **no claim** after 400 s | ⛔ the SENSOR still searches around where she WAS; with `SearchRadius = 500` and a ~350 m move her declared deck spots fall at or past the edge ⇒ **no free spot** |
| ui: *"`Choose` gets no free spot… it asks again forever"* | ⭐ exactly this: `ws.Since` resets, it re-asks, and the sensor is never re-pointed |
| aero's API-ordered case is DIFFERENT | ⭐ there no behaviour runs at all, so `Choose` is never entered |

### 64.3 ⛔ NOT PROVED — and today is why I am saying so

⚠ **This is a code reading plus a consistent story. It is NOT a measurement.** 🔒 **Five causal accounts on this row have already been wrong today**, and each felt
at least this solid. ⇒ **no code until a rail red-proves it.**

| ⭐ the proof, named | |
|---|---|
| **the rail** | `RunwayQueryTests`-style: a framed runway, the ship **moves 350 m**, the ask made the way `Choose` makes it — anchored at the **ORIGINAL** `RunwayA`, `SearchRadius = 500` ⇒ **expect NO spots**; then with the anchor refreshed ⇒ **expect her spots** |
| **the fix, if it holds** | adopt the sibling's pattern: when `ws.RunwayA` has moved more than some metres, `EqsChildSensor.Refresh(world, child, in config)` and clear the answer — ⛔ **not a second mechanism; the one that already exists** |
| **the gate** | `nv-carrier-heli-plan-authored-return` goes GREEN, and ui's T19 landing take unblocks |

## 65. ⚠⚠ CE-14032 — **the repoint is REAL and it does NOT fix ui's case** *(`2026-12-24`, aero)*

### 65.1 Both halves, measured

| ✅ the mechanism is real | 🔴 and it is not the cause |
|---|---|
| **`CE14032_AParkingAskAnchoredWhereSheWas_VersusWhereSheIs` PASSES**: anchored at her ORIGINAL threshold after a 350 m sail her declared spots are **out of reach (0)**; re-pointed at her current one she **offers them**. Same call, same radius — **only the anchor differs** | **The scenario did not move at all.** With the repoint built (`EqsChildSensor.Refresh`, the sibling's pattern), `nv-carrier-heli-plan-authored-return` returns **the identical table**: `DX1` still no claim, `F1`/`F2` still red |

⇒ 🔒 **A real defect, fixed — and NOT the one ui reported.**

### 65.2 ⚠ Why the code is KEPT rather than reverted

⭐ §43 and §50's rule is *"a change that moves nothing measurable is unproven ⇒ revert it"*. ⚠ **This one is different and the difference is the rail**: the
mechanism is **red-proved in isolation** (0 spots vs her spots, decided by the anchor alone), and it adopts the **sibling node's existing pattern** rather than
inventing one. ⛔ **But it must not be mistaken for a fix of `CE-14032`** — the tracker and this section say so plainly.

### 65.3 ⭐ What the next session must find out FIRST

⛔ **Do not propose another cause.** 🔒 **Find out whether `Choose` is reached at all, and whether the repoint fires**:

| ⭐ the question | ⭐ how |
|---|---|
| is `Choose` even entered? | the brain trace (`POST /trace/observe` → `GET /entities/{id}/trace`) names the active node |
| does the repoint fire? | `PointsAt` is false once her threshold moves > 30 m — ⚠ but if `ws.RunwayA` itself is not what the sensor was pointed at, it never fires |
| does the sensor ANSWER? | `EqsCognitiveBuffer.IsReady` on the child — ⛔ if it never readies, `Choose` returns `Running` for ever and no spot is ever considered |

⚠ **That last row is the one I have never checked**, and it would present exactly as ui described: *"it asks again forever."*

## 66. ⛔⛔⛔ TWO INSTRUMENTS DISAGREE — **and that puts §61 and §62 in doubt** *(`2026-12-24`, aero)*

### 66.1 The contradiction, in one scenario, at one moment

```
the harness probe   "it HAS a running behaviour at the end (BehaviorState.ActiveBehaviorHash != 0)"   ✅ PASS
the API at t 200    {"hasBrain": false, "note": "No BehaviorState on this entity."}                   ⛔
                    CoverClaim: null
                    pos (1249.3, 885.6, 137.3)   ← EXACTLY where ui said it hovers: "(1250, 885, 137)"
```

🔒 **Both cannot be true.** ⭐ The position is a perfect match for ui's walk, so the RUN is faithful — ⛔ it is the two READINGS that disagree.

### 66.2 ⚠⚠ What it puts in doubt — my own best-supported findings

| at risk | why |
|---|---|
| ⛔ **§61** *"the jet has a running behaviour, the helo does not"* | that rested ENTIRELY on this probe shape. ⚠ **If an `on:field` row against a MISSING component passes `!=` vacuously, the jet's PASS is vacuous too** — and the whole jet/helo distinction evaporates |
| ⛔ **§62** *"two different defects"* | it was built on §61's split |
| ⚠ **but the two helos gave DIFFERENT verdicts on the same row** | `…-returns-after-she-moved` **FAILED** it, `…-plan-authored-return` **PASSED** it ⇒ ⛔ a uniformly vacuous row cannot do that. ⇒ **something real differs, or the row's semantics depend on the component being present at all** |

### 66.3 ⭐ The resolution, before ANY further conclusion

| ⭐ step | |
|---|---|
| **①** | ⭐⭐⭐ **settle the row's semantics**: what does an `on:field` `!=` row do when the component is ABSENT — pass, fail, or error? ⛔ Read `ScenarioVerification`; ⚠ **do not infer it from these two runs** |
| **②** | ⭐ **then re-read §61 and §62** and mark whatever does not survive |
| **③** | ⚠ **and check whether `/entities/{id}/brain` and the harness read the SAME world** — the runbook warns the HTTP API addresses ONE node |

⛔⛔ **Until ① is done, no conclusion in §61 or §62 may be quoted**, including in notes to other lanes. ⚠ ui has §62's *"two defects"* in their hands already;
**if it falls, they must be told.**

### 66.4 The honest note

⭐ This is the **seventh** account on this row to be put in doubt today — ⛔ but it is the first time the DOUBT is about **my instrument rather than my reasoning**.
🔒 That is worse, because every conclusion drawn with that instrument inherits it. ⇒ **the instrument gets checked before the row goes any further.**

## 67. ✅ §66 RESOLVED — **the HARNESS is sound; the API reading is the doubtful one** *(`2026-12-24`, aero)*

### 67.1 The semantics, read rather than inferred

```csharp
// ScenarioVerification.Compare, line 1810
if (value is null) return op == "==" && want is null;
```

🔒 **An absent field makes `!=` return FALSE.** ⇒ ⭐ **a `!=` row against a MISSING component FAILS — it never passes vacuously.**

### 67.2 ⭐ So it is the opposite of what I feared

| | verdict |
|---|---|
| ✅ **§61 SURVIVES** — *the jet has a running behaviour, the helicopter does not* | the jet's PASS means it genuinely holds `BehaviorState.ActiveBehaviorHash != 0`; a missing component could not have produced it |
| ✅ **§62 SURVIVES** — *two different defects* | it rests on §61 |
| ⛔ **§58 and §59 are the DOUBTFUL ones** | both were drawn from **`GET /entities/{id}/brain`**, the instrument that now disagrees with a verified-sound harness on the same entity at the same moment |

⚠ **And that matters for the live row**: §58 concluded *"the helo has no brain"* from `/brain`, and §59 killed it using `/brain` on the green scenario.
⇒ 🔒 **Both were built on the weaker instrument. The harness says the plan-authored helicopter DOES have a running behaviour** — which is also what **ui observed
in the editor** (*"its brain reported `doing: ReturnToBase` for 100 s+"*). ⭐ **Two independent sources agree against the API.**

### 67.3 ⚠ What is probably wrong with `/entities/{id}/brain`

⭐ The runbook's own warning: **the HTTP API addresses ONE node**. ⚠ A brain lives on the node that runs it; a reader on another node sees no `BehaviorState`.
⛔ **Not measured here** — recorded as the likely explanation, and as a caution for every lane that uses that endpoint.

### 67.4 🔒 The standing instruction this leaves

⭐⭐⭐ **Where the harness and the API disagree, believe the HARNESS** — its comparison semantics are now read and sound, it proves its run actually ran
(`steps`, `simEnd`), and on this row it agreed with a human watching the product while the API did not. ⛔ **The API is for what a scenario cannot express, and a
lone API reading is not evidence enough to overturn a scenario row.**

## 68. ⭐⭐⭐ CE-14032 — **`Choose` DESTROYS its sensor before it can answer, and asks again for ever** *(`2026-12-24`, aero)*

### 68.1 First: "never claims" is now properly established

⛔ `DX1` was **`atEnd` only**, so *"it never claims"* had never actually been tested. ⭐ **`DX5`** asks it at **any** moment:

```
DX5  does it EVER hold a runway claim, at any moment?   ⛔ FAIL   ← in 420 s, never once
```

### 68.2 The loop, read in `Choose`

```csharp
if (child.IsNull) EqsChildSensor.Ensure(world, self, SpotSite, in config, ws.Diverts);   // ① created
…
bool answered = … GetComponentRO<EqsCognitiveBuffer>(child).IsReady;
if (!answered && now - (double)ws.Since < AskSeconds) return NodeStatus.Running;          // ② 10 s grace
if (answered) { …pick a spot… }
if (!child.IsNull) EqsChildSensor.Destroy(world, child);                                  // ③ DESTROYED — answered or NOT
if (!plane) { if (spot == Vector3.Zero) { ws.Since = (SimInstant)now; return Running; } } // ④ and it asks again
```

🔒 **If the answer takes longer than `AskSeconds` (10 s), ③ destroys the sensor before it ever readies, ④ resets the clock, and the next tick recreates it at ①.**
⇒ **for ever** — ⭐ **which is ui's sentence, word for word**: *"`Choose` gets no free spot, so `ws.Since` is reset and it asks again forever."*

### 68.3 ⭐⭐ And it EXPLAINS the repoint's null result — which is evidence, not a story

📐 §65: the repoint is **red-proved in isolation** yet changed **nothing** in the scenario. ⛔ That looked like a loose end. ⭐ **In this loop the sensor is
re-created from scratch every cycle, so its `ContextPoint1` is ALWAYS current** — ⇒ **a repoint can have no effect, exactly as measured.**
🔒 **That is a prediction this account makes and the measurement already confirms**, which is more than any of the seven earlier accounts could say.

### 68.4 ⚠ Still a code reading — what would make it a measurement

| ⭐ | |
|---|---|
| **the question** | does the parking sensor EVER reach `IsReady` within 10 s in this scenario? |
| **why it is hard** | the child is **brain-local, `networkId 0`** ⇒ the HTTP API cannot read it (measured: every read 404s) |
| ⭐ **the cheap proof** | a RAIL that drives `Choose`'s loop, or a temporary `AskSeconds` raised far above 10 **in a scratch build** to see whether the claim then appears — ⛔ **not committed**, just to decide the question |
| ⚠ **do NOT "fix" it by raising `AskSeconds`** | ⛔ that hides a slow or never-answering sensor. ⭐ The fix, if it holds, is to **keep the sensor alive until it answers** (as the sibling does) rather than destroying one that was never read |

## 69. ⛔ §68 FALSIFIED BY ITS OWN EXPERIMENT — **and what is left is sharper** *(`2026-12-24`, aero)*

### 69.1 The experiment §68 named, run

```
scratch build, AskSeconds 10 → 300 (30×, never committed; reverted)
  DX5 does it EVER hold a runway claim?   ⛔ STILL FAIL
  F1 aboard / F2 put down                 ⛔ STILL FAIL
```

🔒 **With a 300 s grace inside a 420 s run, `Choose` cannot reach its `Destroy` for the first 300 s** — ⛔ and the claim still never appears.
⇒ **the destroy-before-answer TIMING is not what prevents the claim.** §68's account is **dead**, killed by the measurement it prescribed, in one run.

### 69.2 ⭐ What that leaves, and it is narrower than before

| ⭐ still standing | |
|---|---|
| **(a) the parking sensor NEVER ANSWERS in this scenario** | ⭐ **now the leading candidate**: with a 300 s grace, `Choose` sits in `return Running` waiting for `IsReady` that never comes. ⚠ This is ui's *"no free spot"* in a stronger form — **the EQS never returns at all** |
| **(b) it answers and every spot is rejected** (`Taken`) | ⚠ possible, but nothing else holds a claim in this scenario |
| **(c) `Choose` is not the stuck node** | ⚠ not excluded — the behaviour runs, but which node is unmeasured |

⚠⚠ **And a caution about my own rail**: `CE14032_AParkingAskAnchoredWhereSheWas_VersusWhereSheIs` proves the EQS **template** answers for a moved deck — ⛔ **it
calls `Generate` directly.** 🔒 **It does NOT prove the live pipeline ever solves a brain-local CHILD sensor for an aircraft**, which is what (a) doubts.

### 69.3 ⭐⭐ The method note — the one thing going right

📐 **Eight accounts on this row have now been falsified.** ⭐ But the last three were each **named, given an experiment, and killed within ONE run**:

| # | account | killed by |
|---|---|---|
| 6 | the stale sensor anchor | the scenario did not move (§65) |
| 7 | "it has no brain" | the harness semantics, read (§67) |
| 8 | destroyed before it answers | **its own prescribed scratch test** (§69) |

🔒 **That is the loop working**: a wrong account now costs one run and a paragraph, instead of a day and a wrong NOTE to another lane. ⛔ **Nothing has been built on
any of the eight.**

## 70. ✅ THE CONTROL — **the whole `ReturnToBase` pipeline WORKS ashore. The defect is specific to a DECK** *(`2026-12-24`, aero)*

### 70.1 The control, found by T-1 rather than invented

⭐ `scripts/find.sh` on `ReturnToBase` turned up the feature's own coverage — **this is what T-1 is for**, and I should have run it eight accounts ago:

```
ReturnToBaseTests                     12 / 12  PASS
af-heli-park  (a LAND airfield)       PASS
     F Dustoff 1 lands on the first free spot    (t 67.75 s)
     F Dustoff 2 lands on the next one           (t 68.25 s)
     R the parked A-10 is not touched · R never stands on the strip · R never lost
```

### 70.2 🔒 What it settles

| | |
|---|---|
| ⛔ **candidate (a) is DEAD** — *"the parking sensor never answers"* | ⭐ **ashore it answers within ~68 s and TWO helicopters claim spots** through the identical `Choose` ⇒ `EqsChildSensor` ⇒ `FindParkingSpots` path. The brain-local child sensor pipeline **works** |
| ⭐⭐ **the defect is SPECIFIC TO A FRAMED RUNWAY** | 🔒 same behaviour, same node, same template, same component — **a deck fails where a field succeeds** |
| ⚠ **and it is not the template either** | 📐 my rail drives `Generate` **and both filter passes** against a moved deck and gets her spots ⇒ **template + filters are fine in isolation** |

### 70.3 ⭐ So the question is now as small as it has been

🔒 **What differs between the LIVE land ask (works) and the LIVE deck ask (never answers or never yields)?** ⭐ Both run the same node; the differences are
exactly: **the runway is framed**, **the ship moves**, and **the spots are `DeckSpots` rather than generated pads**.

⛔ **I am not naming a ninth account.** ⭐ The next step is a comparison in the same shape that has worked all evening: **run `af-heli-park` and the deck scenario
with the same probes** (`DX5` "does it EVER claim", plus the behaviour probe) and diff the two tables. ⭐ One of the three differences will show.

### 70.4 ⚠ The lesson, and it is an uncomfortable one

📌 **`af-heli-park` existed the whole time.** 🔒 **T-1 — *"every feature has its own rails; FIND and RUN them FIRST"* — would have given me this control before the
first hypothesis.** ⛔ Instead I ran eight accounts, four hand-rolled probes and a scratch build to arrive at a narrowing that **one existing green scenario
delivers in 112 seconds.**

## 71. ⭐⭐⭐ THE SPLIT — **moored she lands, under way she does not. And the CLAIM was never the point** *(`2026-12-25`, aero)*

### 71.1 One variable removed, two things learned

⭐ `nv-carrier-heli-return-she-is-MOORED` — the SAME plan-authored return, her mission plan emptied so she never sails:

```
PROBE  ReturnToBase running at the end     ✅        (F1) back ABOARD her        ✅  ← IT LANDS
(F2)   its model has put it down           ✅        DX6 she really did NOT move ✅
DX5    does it EVER hold a runway claim?   ⛔  ← and it lands WITHOUT one
```

| 🔒 what it settles | |
|---|---|
| **① the difference is that SHE MOVES** | ⭐ FRAMED and `DeckSpots` are **both present here and it lands fine** ⇒ neither is the defect. Of §70's three differences, **only her motion survives** |
| **② the CLAIM was never the point** | ⛔⛔ **`DX5` fails in the SUCCESS case too.** ⇒ a runway claim is **not required to land**, so *"it never claims"* — which I chased from §63 to §69 — **was never the discriminator.** I introduced that red herring myself |

### 71.2 ⚠ And it revives §57, which §63 dismissed

📌 §57's original hypothesis was **her motion / the stale handle**; §63 dismissed it because *"the helicopter FOLLOWS her to her current position"* (`DX4`).
🔒 **`DX4` was true and the inference was wrong**: **following her is not landing on her.** ⇒ her motion is back as the live cause — ⛔ **but not the 5 m
re-anchor specifically**, which §63 did fairly rule out, and not the sensor anchor, which §65 red-proved and §69 showed changes nothing.

### 71.3 ⭐ The question, now one variable wide

🔒 **What about her MOTION stops a landing that succeeds when she is still?** ⭐ The landing is the motion model's (`RotorcraftModel` descends on a point);
⚠ a point that moves under a descending helicopter is the obvious shape — ⛔ **and I am not asserting it.**

⭐ **The next experiment is already set up**: the two scenarios differ in exactly one thing. ⭐ Vary her SPEED (she sails at 4 m/s) — a slow sail that still fails
and a crawl that succeeds would give the threshold, and a threshold is a mechanism's fingerprint.

### 71.4 The method note

⭐⭐ **This is the first clean split of the whole chase, and it came from REMOVING a variable rather than adding an account.** ⛔ Eight accounts and four probes
produced less than one copied scenario with one field emptied. ⚠ It also **retired a probe of my own that was measuring the wrong thing** — `DX5` looked like the
heart of the matter for six sections and gates nothing.

## 72. ⭐⭐ THE SWEEP — **no threshold: ANY motion breaks it. The fault is BINARY, not a chase that loses** *(`2026-12-25`, aero)*

### 72.1 Three speeds, one answer

```
she is MOORED   (0 m/s)   F1 aboard ✅   F2 put down ✅
she sails at    1 m/s     F1 ⛔          F2 ⛔        DX7 she really moved ✅
she sails at    2 m/s     F1 ⛔          F2 ⛔        DX7 ✅
she sails at    4 m/s     F1 ⛔          F2 ⛔        (§71)
```

### 72.2 🔒 What a NEGATIVE result buys here

⭐⭐ **A threshold would have been a fingerprint** — *"it lands below X m/s"* points straight at a chase: a descent that cannot keep up with a moving point.
⛔ **There is no threshold.** At **1 m/s** — a walking pace, slower than the helicopter's own `LandingMps` of 2.5 — it still never lands.

⇒ 🔒 **The fault is BINARY: it is "she moves AT ALL", not "she moves too fast".** ⭐ That **rules out** the whole family of *"the deck slides out from under the
descent"* explanations, which is the family I was about to reach for.

| ⭐ what a binary fault looks like instead | |
|---|---|
| a branch taken only when her velocity is non-zero | e.g. a moving frame is treated differently from a still one |
| a value cached while she was still and never refreshed once she starts | ⚠ **but NOT the sensor anchor** — §65 built and red-proved that repoint and §69 showed it changes nothing |
| a test comparing a point in HER frame against one in the world frame | ⭐ equal while she is at her origin, divergent the moment she is not |

⛔ **I am naming none of these as the cause.** ⭐ They are the SHAPE the next search should have, and the third is the one a frame-carried deck makes most likely.

### 72.3 The next experiment, still removing variables

⭐ **Move her and put her BACK**: let her sail, then return to her starting pose before the helicopter commits. ⚠ If it then lands, the fault is **her current
displacement from where something was captured**; if it still fails, it is **the act of having moved** (a flag, a dirty bit, a branch). ⭐ One more copied
scenario, one more field.

## 73. ⚠ THE THERE-AND-BACK EXPERIMENT IS DESIGNED BUT I COULD NOT AUTHOR IT *(`2026-12-25`, aero)*

### 73.1 Two attempts, both INVALID — and they tell nothing about the row

```
attempt 1   a third plan task appended           → VOID: 0 steps  (my taskId "…00000000back" is not hex)
attempt 2   + a Then trigger on the out task     → she moves OUT (DX9 ✅ at t 52.75) and NEVER RETURNS (DX8 ⛔)
```

⛔ **Neither run answers displacement-vs-act**, because in both she ends away from her origin — ⭐ **which is just the §71 case again.**

### 73.2 🔒 What actually blocked me: authoring a mission plan by hand

⚠ **The failure is mine and it is specific**: a plan's tasks hand on through **triggers**, and copying the wait task's `Then`/`PropertyMatch` onto the move task
**did not sequence the third task**. ⇒ 🔒 **I do not understand this plan format well enough to author a variant**, and two runs proving that is two too many.

### 73.3 ⭐ Where it should go, and why that is not a dodge

⭐⭐ **ui authored `tut-19-the-carrier` THROUGH THE EDITOR**, which is exactly the tool this needs. ⭐ The variant is *"give the carrier a second Move back to her
start"* — ⛔ for me, several failed runs; ⭐ for them, a minute in the Orders tab. ⇒ **asked in the note, with the reason and the exact question it settles.**

### 73.4 🔒 The findings that DO stand, unaffected

| ✅ | |
|---|---|
| **moored she lands; under way she never does** | §71 |
| **no threshold — 1, 2 and 4 m/s all fail** ⇒ the fault is BINARY | §72 |
| **a runway claim is NOT required to land** — `DX5` fails in the success case | §71 |
| **the whole pipeline works ashore** (`af-heli-park`, `ReturnToBaseTests` 12/12) | §70 |

## 74. ⛔ DISPLACEMENT-vs-ACT IS NOT REACHABLE WITH HER — **both variants defeated by her SIZE** *(`2026-12-25`, aero + ui)*

### 74.1 Two attempts, two physical defeats

| variant | who | outcome |
|---|---|---|
| **there and back** — a short leg out, then back to her exact start | ⭐ **ui authored it** (`nv-carrier-heli-return-she-moved-back`) | ⛔ **a 310 m hull on an 80 m leg must TURN ROUND**: leg 1 overshoots to **y 357.7** (radius 5), leg 2 **stalls at (1309.3, 404.9), speed 0, task never ending** ⇒ she ends **190 m** from her start |
| **a 4 m move** — inside the 5 m `ReAnchor` key | ⭐ ui proposed, aero ran (`nv-carrier-heli-return-she-moved-4m`) | ⛔ **she never moved**: `DX10` (y past 222) RED, `DX11` (under 226) green ⇒ **her arrival radius is 5 m and the move was 4 m — she was already "there"** |

⇒ 🔒 **Both are defeated by the same fact: she is a 310 m ship and cannot be positioned finely.** ⭐ The 5 m `ReAnchor` key is *smaller than her own arrival
tolerance*, so "move her, but less than the key" is **not expressible with this vessel**.

### 74.2 ⭐ What the 4 m run DID confirm

✅ **F1 aboard her · F2 its model put it down** — ⇒ a helicopter lands on her whenever she does not actually move, **a third independent sighting** of §71's
moored result.

### 74.3 ⭐ What would still settle it

| | |
|---|---|
| ⭐ **a SMALLER framed vessel** — a boat or landing craft with a deck | its arrival tolerance and turning circle are small enough that "moved, but inside the key" is reachable ⚠ needs a framed-deck asset that is not the carrier |
| ⭐ **or move the KEY, not the ship** — raise `TerrainRunway.MatchDistance` in a SCRATCH build and see whether the helicopter then lands after a 350 m sail | 🔒 **the same discriminator, reached from the other side**, and it needs no new asset. ⛔ Not run yet |

⚠ **I am not proposing to raise the key as a FIX** — only as the measurement. ⭐ That second option is the cheapest remaining way to answer the question, and it
is aero's to run.

## 75. ✅ DISPLACEMENT IS RULED OUT — **it is the ACT of her moving, not the distance** *(`2026-12-25`, aero)*

### 75.1 The measurement §74 named, run

⭐ A **scratch** build with `TerrainRunway.MatchDistance` **5 → 600 m** — 120× the real key, and far larger than her 350 m sail — then the plan-authored return
(never committed; reverted):

```
F1 back ABOARD her        ⛔ FAIL      DX3 she really sailed north   ✅ PASS
F2 its model put it down  ⛔ FAIL      DX4 the HELO followed her     ⛔ FAIL   ← and it stopped following
```

### 75.2 🔒 Two findings

| | |
|---|---|
| ⭐⭐⭐ **DISPLACEMENT IS NOT THE FAULT** | a key **120× too big** — so big that her whole sail is inside it — **does not make her landable.** ⇒ the stale-handle family (my §57, and the §63 re-anchor reading) is **finished**: it is not how far she has moved |
| ⚠⚠ **and the big key made it WORSE** | `DX4` had PASSED in every earlier run (the helicopter followed her); with a 600 m key it **FAILS** ⇒ a key that loose presumably matches the **wrong** runway, so the handle resolves to something wrong. ⭐ **Raising it is actively harmful** — a useful thing to know, since it was the obvious "fix" |

⇒ 🔒 **What remains is exactly what §72's no-threshold result predicted: the ACT of her moving.** ⭐ Not the distance, not the key, not the sensor anchor, not
the claim — **the fact that her velocity is non-zero at all.**

### 75.3 ⭐ The shape to look for now, with everything else gone

⛔ Ruled out across §65–§75: the sensor anchor · the brain's absence · the spot claim · the runway object · the end/offset/heading · **the displacement**.
⇒ ⭐ **a velocity-gated branch, or a comparison that is exact only while she sits still** — e.g. something that compares a point in HER frame with one in the
WORLD frame, which agree at her origin and diverge the moment she is under way. ⚠ **Named as a SHAPE, not a cause** — ⛔ I have not found the code that does it.

### 75.4 ⛔ First search for the shape: NOT in the rotorcraft's own motion code

⭐ Searched `RotorcraftModel`, `AirMotionSystem` and `AirHolds` for a velocity gate: **every `SimVelocity` / `.Linear` read there is the AIRCRAFT'S OWN**
(its hold, its gust response, its touchdown zeroing). ⛔ **Nothing in the landing path reads the SHIP's velocity.** ⇒ the velocity-gated branch, if it exists,
is **not in the rotorcraft's motion model**.

⚠ **And one measured fact narrows where it can be**: under way the helicopter **follows her** (`DX4` green in every run but the 600 m one) and never descends
⇒ **the failure is the FOLLOW → DESCEND transition**, not the descent itself.
⛔ **I did not find it, and I am not guessing further** — ⭐ the next search should start at that transition (what decides the aircraft is over its spot and may
come down), with the knowledge that it is **not** speed-dependent (§72) and **not** the handle (§75).

> ⛔ **HISTORY (`2026-12-26`): §76's threshold is real, its cause is not. It never reached the hover: see §77.**

## 76. ⭐⭐⭐ THERE **IS** A THRESHOLD — **§72 was wrong, and the lead came from the follow→descend gate** *(`2026-12-25`, aero)*

### 76.1 The measurement

```
she CRAWLS at 0.1 m/s   F1 back ABOARD ✅   F2 its model put it down ✅   DX12 she really moved ✅
she sails at 1 m/s      F1 ⛔  F2 ⛔
          at 2 m/s      F1 ⛔  F2 ⛔
          at 4 m/s      F1 ⛔  F2 ⛔
```

🔒 **The helicopter lands on a deck moving at 0.1 m/s and on none moving at 1 m/s.** ⇒ ⭐⭐⭐ **there is a threshold between 0.1 and 1 m/s.**

### 76.2 ⛔ This OVERTURNS §72, which I had written up as established

⚠⚠ **§72 concluded *"no threshold ⇒ the fault is BINARY"* and used that to RULE OUT the whole *"the deck slides out from under the descent"* family.**
⛔ **It was wrong**, and the reason is plain: **I sampled 1, 2 and 4 m/s — all three above the threshold** — and read three identical failures as "no threshold
anywhere". 🔒 **Three points on one side of a boundary say nothing about where the boundary is.** ⇒ §72's exclusion is **withdrawn**, and the chase family is
back.

### 76.3 ⭐ And the lead that produced it was a code read, not a guess

🔒 §75.4 narrowed the failure to the **follow → descend transition**. ⭐ Reading that gate in `Land`:

```csharp
if (status == NodeStatus.Success && ws.Down == 0 && !AirfieldUse.IsPlane(world, self)) { ws.Down = 1; … }
```

⇒ **the descent needs the move to the hover point to report `Success`** — i.e. the helicopter must ARRIVE. ⭐ A helicopter holding on a **moving** point lags it;
**above some speed the lag exceeds the arrival radius, it never arrives, and it follows for ever.** 📐 **0.1 m/s lands and 1 m/s does not is exactly that
shape.**

### 76.4 ⭐ The fix direction, and what still must be measured

| ⭐ | |
|---|---|
| **the shape of the fix** | the arrival test for a landing on a MOVING deck should be **frame-relative** — *"am I over the spot IN HER FRAME?"* — not a world-absolute point the aircraft can never catch |
| ⛔ **not yet measured** | **where** the arrival test lives and what radius it uses; and whether the lag really exceeds it (a trace of the gap between the helicopter and its hover point while she sails) |
| ⚠ **and I am not building on this yet** | 🔒 **§72 looked this solid too.** ⭐ The next step is the trace, not the patch |

### 76.5 ⭐⭐ The number: **a 1.5 m arrival radius against a deck moving 1 m/s**

```csharp
public const float SpotRadiusM = 1.5f;   // ReturnToBaseBehavior.cs:53
public const float OverSpotM  = 30f;     //   …the hover point is 30 m above the spot
```

🔒 **`Choose` issues the move to the hover point with `SpotRadiusM` — 1.5 m — and `Land` will not start the descent until that move reports `Success`.**
⇒ ⭐ the helicopter must hold within **1.5 m** of a point that is **sliding away at the deck's speed**.

| 📐 and the numbers fit the threshold | |
|---|---|
| at **1 m/s** a position hold's steady-state lag is of the order of a metre or more | ⇒ it sits **outside 1.5 m**, never reports `Success`, never descends — **it follows for ever** |
| at **0.1 m/s** that lag is ~10× smaller | ⇒ **inside 1.5 m** ⇒ it arrives, `ws.Down = 1`, and it lands — ⭐ **which is exactly what was measured** |

⚠ **Still not the lag itself** — ⛔ I have read the radius, not measured the gap. ⭐ But the account is now quantitative and the threshold sits where it
predicts.

### 76.6 ⭐ The fix, in this design's own words

🔒 §27.3 already names the cure for this whole family: **hold it frame-relative, as `Aboard` does.** ⇒ ⭐ **the arrival test should ask *"am I within 1.5 m of
the spot IN HER FRAME?"***, where the deck's motion cancels and the lag is against her, not against the world. ⛔ Widening the radius would be the wrong fix: it
would trade one magic number for another and still fail at a higher speed.

### 76.7 ⛔ The lag is STILL unmeasured — **both probe sets were mis-designed, and that is the signal to stop**

📐 Two attempts, both worthless:

```
LAG  within 2 / 5 / 10 / 25 / 60 m of ONE declared spot, in her frame   → all FAIL
OVER within 50 m of her CENTRE, in her frame                           → FAIL
OVER within 100 / 175 / 400 m                                          → PASS … at t 0 s
```

⛔ **`t 0 s` gives it away: the passes fired at SPAWN**, when the helicopter was parked on her deck — I omitted `atEnd`, so they are "ever" probes and were
satisfied before the sortie began. ⚠ **They measure the spawn, not the hover.** ⛔ And the `LAG` set is suspect for the same reason in reverse: it never passed
even at spawn, where the geometry says it should have, so its point or `dz` is wrong too.

🔒 **So the lag is still unmeasured**, and §76.5's account — a 1.5 m radius against a moving deck — remains **read, not measured**, exactly as it was.

⚠⚠ **And this is the moment to stop.** 📌 Two consecutive measurements invalidated by my own probe design is the same pattern that cost hours earlier
(§60.5's four failed probes). ⭐ **The reliable signal is not the failure, it is the REPEAT** — ⇒ the next session should write the probe with `atEnd`, check its
geometry against a known-good moment first, and only then trust it.

## 77. ⭐⭐⭐ CE-14032 SOLVED — **it never came near the hover: it had lost its home** *(`2026-12-26`, aero; BUILT)*

### 77.1 The measurement that ended the search

📐 The helicopter's and the ship's places, read live through the debug API every few seconds while the scenario ran, at 1 m/s:

| t | helicopter | its saved home | her runway is at |
|---|---|---|---|
| 75 s | at its outbound point, 137 m up, order done | y 60 … 370 | y 108 … 418 |
| 110 s | the same place, not moving | y 60 … 370 | y 137 … 447 |
| 420 s | the same place, not moving | y 60 … 370 | y 400 … 710 |

⇒ ⛔ **It followed nothing and hovered over nothing.** No landing move was ever given. §76.5's lag was never reached.

### 77.2 Four faults, one behind another

| # | fault | why it hid | fix |
|---|---|---|---|
| 1 | **its home was not tracked while it was away.** The home is two world points matched within 5 m; only a plane's claim step and a running return re-anchored it | the threshold of §76: by 75 s she had moved 4 m at 0.1 m/s and 40 m at 1 m/s | `AirfieldUse.TrackHome`: every aircraft with a home, every tick |
| 2 | **the spot was a world point**, chosen once: over it, then down to it, while she sails on | fault 1 came first | the spot is a place in HER frame (`Airfields.SpotOnDeck`, `ReturnToBaseState.SpotShip`), flown by the order a man walks a moving deck by (`LocomotionMoveTo.WalkAboard`) |
| 3 | **a point move brakes for its point**, so it trails a moving one by v²/2a: 0.2 m at 1 m/s, 10 m at 8 m/s | faults 1 and 2 | within 200 m of its place on her it flies in her frame (`AirMotionSystem.DeckVelocity`: her way and her turn) |
| 4 | **CE-14037: a helicopter PLACED on a deck under way was destroyed as it lifted off** (📐 at 3.6 m/s), or, once that was mended, dragged 220 m along the deck at full climb | every earlier scenario launched her slower, or from an aircraft that had already landed once | standing `Aboard` is on its wheels (`RotorcraftModel.OnGear`), so the take-off is reported and the deck is no crash; climbing lets go of her (`Parked`); it climbs in her frame |

```mermaid
sequenceDiagram
  participant U as AirfieldUseSystem
  participant B as ReturnToBase
  participant A as AirMotionSystem
  participant R as RotorcraftModel
  participant C as CarrySystem
  loop every tick, wherever it is
    U->>U: TrackHome - the home follows her
  end
  B->>B: a free spot (EQS) becomes ship + place on her
  B->>A: move to that place + 30 m, in her frame
  A->>R: the place where it is NOW, her motion taken off
  R-->>B: arrived
  B->>A: move to the place itself
  A->>R: landing, 2.5 m/s down, over the moving spot
  R-->>A: down
  A->>C: Aboard - she carries it from here
```
*What it shows: who turns her frame into the world: only the motion node, every tick. The brain names a place on the ship once.*

### 77.3 What proves it

| | |
|---|---|
| rails | `CE14032_AHelicoptersHome_FollowsItsShip_WhileItIsAway` · `CE14032_AHelicopter_LandsOnItsSpotOfADeck_ThatSailsAndTurns` (12 m/s and turning: 1.1 m from its spot) · `CE14037_AHelicopterPlacedOnADeckUnderWay_TakesOff_StraightUpFromItsSpot`. All red-proved |
| scenarios | ▶ `nv-carrier-heli-lands-fast` (new: off her and back at 4 to 8 m/s) · `nv-carrier-heli-plan-authored-return` (4 m/s, ui's case) · `nv-carrier-heli-return-she-sails-1ms` · `nv-carrier-heli-returns-after-she-moved` (it had never been ordered home; now it is) |

⚠ Dropped from two scenarios: the probes asking whether the helicopter holds a RUNWAY claim. It never does (CE-13150: it claims a spot).
⚠ Not covered: a ship that sinks while it is on its way (it chooses again and finds none); a planes' landing already works in her frame (§28).

🔒 **User, `2026-12-26`: "Yes delete them"** ⇒ the search's five experiment scenarios are gone (`nv-carrier-heli-return-she-` … `sails-2ms`, `crawls`, `moved-4m`, `moved-back`, `moved-and-came-BACK`); where §57 to §76 name them, read git history.

### 77.4 The lesson

🔒 Two days of hypotheses rested on scenario rows that could only say yes or no. **One trace of positions over time answered it in three minutes.** When a thing "does not happen", first look at what it does instead.

