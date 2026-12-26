<!--STATUS
state: LIVE
updated: 2026-12-26
build-state: §10 BUILDING (slice 1, diving and hiding: §10.6, and slice 5, the team ashore: §10.7, BUILT 2026-12-26); the rest DESIGN. US-1…US-16 APPROVED by the user 2026-12-26, with two weapons added (§10.1)
current-answer: ⭐⭐⭐ §10 the FIRST version (what is being built, and where it differs from §3 to §8) · §3 the decisions · §4 the pictures · §5 the parts · §7 scenarios · §8 the build order · §9 re-checked against the code 2026-12-26, with the first step proposed
stale-below: nothing
known-rot: §3 US-11 and §5d (a torpedo is an entity like the FPV drone) are replaced by §10.2 (a guided round); §8's order by §10.5; the weapon parts of §10.2 / §10.4 by the scope note in §10.5
known-conflict: DESIGN_Water_And_Boats NV-10 / §9f ("a man whose floor is under the surface swims", CE-3762, CE-16005) is right for a sinking boat and wrong for a watertight hull: US-4 adds the exception there
related-designs:
  - ../naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS slice 1: the attack boats, the net, the raid and the harbour's guard; anti-ship missiles and a ship's own defence
  - ../naval/DESIGN_Water_And_Boats.md — OWNS the water (bed, level, waves), the boat motion, swimming, sinking, ship to shore; this adds what is BELOW the surface
  - ../naval/DESIGN_Open_Sea_Navigation.md — OWNS the open-water route (CE-5092, built) and berths; a submarine plans on the same grid
  - ../naval/DESIGN_Vehicles_With_Decks.md — OWNS an interior carried by a vehicle, its ramp and openings; the submarine's rooms are one more layout
  - ../naval/DESIGN_Small_Boat_Raids.md — OWNS the raid from RHIBs; the submarine is one more ship it can start from
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS moving buildings (frames, `Aboard`, walking inside, lifts); §7.4b the mesh per template
  - ../motion-models/DESIGN_Link_Traversal.md — OWNS ladders as crossings; here one runs inside a hull that moves
  - ../minefields/DESIGN_Minefields.md — OWNS a minefield as one zone, who knows of it, and clearing; sea mines are new mine types in it
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — OWNS drones as a stock, the radio link, swarms and the kill chain; sea drones are one more body in it
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS "a drone that is its own warhead"; a torpedo is the same idea under water
  - ../devices/DESIGN_Simulated_Devices.md — OWNS devices in stations (binoculars, sights, the drone station); the periscope and the sonar console are two more
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS hearing in air and the anonymous contact; sonar is hearing in the other medium
  - ../air-attack/DESIGN_Radar_SAM.md — OWNS "who radiates is found": an active ping copies `RadarEmission`
-->
# DESIGN — UNDER THE SEA: submarines you can walk in, sonar, sea drones, torpedoes and mines

🔒 **User, `2026-12-24`:** *"We will soon have open sea support. Can we have also submarines? … What motion model and capabilities? What kind of interaction with the simulation makes sense? What kind of game ai might
be useful?"* · *"Submarine vehicle can have inner building with floors and shaft and ladder, all we already support. Soldiers can get in and out and walk inside"* · *"we also have bino device that can play the role of the periscope.
We might need sonar sensor."* · *"we might also need underwater drones and mines and similar"* · *"Write undersea design"*.

## 1. INVENTORY *(`2026-12-24`, on coordinator `fdf7fdd986`)*

Code graph, `search_graph` with label Class, over an index of the C# files alone (9 819 files; the full index crashes on a document, so nothing outside `*.cs` was asked). Coverage could not be checked from the command line; grep agrees on every row.

| `name_pattern` | total | what it says |
|---|---|---|
| `.*(Submarine\|Sonar\|Torpedo\|Underwater\|Submerge\|Ballast\|Hydrophone\|Periscope\|Subsurface).*` | **0** | ⛔ nothing of the kind exists |
| `.*(Naval\|HullF\|Flooding\|Swim\|WaterR\|WaterG\|WaterS).*` | 21 | one motion model (`NavalMotionModel`), one planner, `HullFloat`, `HullFlooding`, `Flooding`, `WaterRoute`, `TerrainWaterGrid`, `WaterSurface`, `Swim` |
| `.*(Acoustic\|Hearing\|Sound…\|Radar\|Sensor…\|Sonar).*` | 46 | one hearing pipeline, one radar pipeline, one `SensorKindRegistry`: sonar is a kind in it |
| `.*(Mine\|Minefield).*` | 76 | one minefield; ⭐ also the behaviours `ReconMinefield`, `MinefieldAhead` and `MineStrike`: the ship versions start there |
| `.*(DroneBatter\|DroneStock\|DroneJam\|DroneImpact\|RadioLink\|…\|Seeker).*` | 39 | one stock, one radio, one impact test; no seeker outside `GuidedRound` |
| `.*(Aboard\|CarrySystem\|Frame…\|DeckLayout\|LadderLink\|LinkTraversal).*` | 39 | one frame machinery; ⭐ `MoveAboardExecutor`: men are already ordered to places aboard |

| need | what exists *(measured)* | gap |
|---|---|---|
| a hull that dives | `NavalMotionModel` (turn, throttle, column, aground, flooding); `Move` sets the height from `HullFloat` every tick (`NavalMotion.cs`) | ⛔ a boat cannot leave the surface |
| a route at sea | ✅ BUILT (CE-5092): `TerrainWaterGrid` + `WaterRoute.Plan(grid, from, to, draught, clearance)`, used by hulls over 4 m draught | takes ONE depth for the whole route, which is what a dive needs |
| rooms, floors, walking inside | ✅ frames carry a full 3-D attitude (`FramePose.Rotation`); men stand upright on tilted floors; `pathsAboard` bakes a mesh per template (`RecastFrameNavmeshes`) | a template for a submarine |
| ladders | ✅ `LadderLinks` go into every bake, so into a frame's own mesh as well | ⚠ the crossing holds fixed WORLD points (`LinkTraversal.From / To`); only the climb over a boat's side is retargeted each tick (CE-3737). ⛔ No moving template has a ladder, so this is unproven |
| **a dry crew** | ⛔ a standing man more than 1.2 m under the surface swims, unless he is in a buried volume (`CarKinematicsSystem.cs:1579`); a seated one is put out of the boat (`CarrySystem.cs:138`, CE-16005) | the crew of a dived submarine would be thrown into the sea |
| **sight and water** | `TerrainWorldQuery.SightBlocked` multiplies in clouds; ⛔ nothing about water | a hull 100 m down is seen from the air as if there were none |
| **sound and water** | `SoundEmissionRing`, `AcousticEmitter`, an answer = position with an error circle | ⛔ no medium: a man on the beach hears a submarine's engine as a car's |
| something that listens and gives a bearing | ⛔ `TargetMemory` holds a POSITION with a radius | a sonar bearing has no range |
| "who radiates is found" | ✅ `RadarEmission` (one component, replicated, read by the warning receiver and the direction finding) | the same for a ping |
| drones without a crew | ✅ `RadioLink` on the motion node (range, jamming, walls), `DroneStock`, swarms, fibre (`DroneJamming.IsFibre`), the ground station; ⚠ `RadioLinkSystem` reads bodies with a `DroneBattery`, and the type rule for one is AIR only (`DroneBatteries.IsUnmannedAir`) | the rule widened to boats |
| a body that is its warhead | ✅ `DroneImpactSystem` + `DetonatesOnImpact` (flyers only) | the same swept test for a torpedo |
| mines | ✅ one zone, positions derived, known per side, cleared cells; ⛔ `MineTriggerSystem` handles people, wheels, tracks and animals, never a hull | mine types with a depth and a trigger for ships |
| a view through optics | ✅ binoculars as a device; ✅ a device mounted in a vehicle's station (D-1″) | an eye on a mast |
| flooding | ✅ `HullFlooding` for the whole hull, `Flooding.Share` (above / below the waterline) | rooms that flood one by one |
| DIS | ✅ domain 4 Subsurface, class `SubsurfacePlatform` | types |

## 2. The proven solutions, and what we take

| problem | how it is solved elsewhere | here |
|---|---|---|
| a submarine's motion | ordered depth held by planes (needs speed) and by ballast (slow, works when stopped) | ⭐ taken: both, as two rates. ⛔ Not taken: a full 6-degree model with trim tanks; nothing in a scenario would show it |
| sonar | the sonar equation in decibels: source level − loss − noise ≥ threshold | ⭐ taken, with one loss curve. ⛔ Not taken: ray tracing through sound-speed profiles; one LAYER depth gives the tactic (hide under it) at the cost of one comparison |
| range from bearings | the listener turns and compares bearings (target motion analysis) | ⭐ taken as a QUALITY that grows with the listener's own manoeuvre. ⛔ Not taken: solving the equations; the result would be the truth plus an error anyway |
| torpedo and one-way underwater drone | run to a point, search, home on what the seeker hears | ⭐ ONE body for both (as FPV and munition are one), different numbers |
| naval mines | derived from a zone; ship counters, influence triggers | ⭐ taken in the existing minefield |

## 3. Decisions — ✋ for the user, each with my lean

| # | question | ⭐ lean | why · what it touches |
|---|---|---|---|
| **US-1** | a new motion model? | ⭐ a new class `Subsurface` in the NAVAL domain; its model reuses the boat's turn, throttle, route and flooding and adds depth | one naval system; at depth 0 it IS the boat. ⚠ `Embarkation.IsBoat` and four more places ask for class `Surface` alone: they ask "is it a vessel" instead |
| **US-2** | who orders the depth? | ⭐ the brain (`DiveOrder`: a depth and a manner); the motion node flies it. A route waypoint gets a `DepthM` | the same split as every other order. A route still means what is drawn |
| **US-3** | the route while dived | ⭐ planned for the depth of the PERISCOPE; along it the hull goes as deep as ordered but never closer than its keel clearance to the bed, so it rises over a shoal by itself | planning for the ordered depth would refuse any route with one shallow stretch |
| **US-4** | how does the crew stay dry? | ⭐ a layout says `watertight`; inside it a man is dry, whatever the sea does, except below his ROOM's own water level | the exemption for tunnels under a river already exists (CE-3595); this is the same question asked of a frame. ONE rule for the standing and the seated man |
| **US-5** | what does water do to sight? | ⭐ a haze: each metre of water on the line dims it, multiplied in where clouds already are (`TerrainWorldQuery`: `SightBlocked` and the sight trace). Clear depth about 8 m, less in waves | every eye, camera, seeker and lock passes through that query. ⛔ Not a hard surface: a hull just awash and a swimmer must stay visible |
| **US-6** | sound in two media | ⭐ every sound is made in air or in water and heard only there | the surface stops nearly all of it. Without this row, sentries hear submarines |
| **US-7** | what does sonar give the operator? | ⭐ **TRACKS**, a new component on the listener: bearing, sound type, strength, and a range that is unknown until earned. A track good enough becomes an ordinary anonymous contact | all existing decisions read contacts, so they work unchanged; only the sonar station and the sonar behaviours read tracks |
| **US-8** | active sonar | ⭐ a `SonarEmission`, the twin of `RadarEmission`: exact range at once, and everybody in the water hears it at about twice the distance | the risk is the game |
| **US-9** | how detailed is the sea? | ⭐ three numbers in the weather: ambient noise (from the waves), clear depth, and ONE layer depth | anything more is invisible to a player |
| **US-10** | the periscope | ⭐ a device mounted in the control room's station, its eye on a MAST of so many metres: it sees when the mast's top is above the water, and the mast is a small target that can be seen and picked up by radar | reuses the binoculars' optics. The same mast idea serves a radio mast (US-12) |
| **US-11** | torpedoes and attack drones | ⭐ one entity kind that is its own warhead; a torpedo is fast, short-lived and loud, an attack drone slow, long-ranged and quiet | the FPV precedent (R-3007). ⛔ Not a guided round: `BallisticsSystem` stops every round at the water |
| **US-12** | radio under water | ⭐ none deeper than half a metre. A drone runs on its plan, trails a fibre, or comes up to talk | `RadioLink` gains one reason to be lost; the brain already knows what to do with a lost link |
| **US-13** | sea mines | ⭐ three new mine types in the existing minefield: MOORED (touch), BOTTOM (feels a passing hull), TORPEDO mine. Settings: depth, smallest hull, "let the first N pass" | knowledge per side, cleared lanes and avoiding are inherited. ⚠ spacing 50…200 m, so the grid's cell size is measured first |
| **US-14** | flooding by room | ⭐ last. Water level per room, let in through a breach, held by a shut hatch, pumped out; the whole weighs the hull down | the most distinctive part and the most work; nothing before it depends on it |
| **US-15** | first step | ⭐ surface drones and a harbour raid: mostly existing parts, and today's most used weapon at sea | shows value before the new physics |
| **US-16** | left out | nuclear weapons and reactors, seabed sensor chains as a system, cables as entities (a cable is a zone with an owner), currents, decompression | none changes a decision a player makes |

**What would flip the big leans:** US-1, if a hull ever has to loop or tumble · US-7, if the tracks turn out to be needed on many nodes each frame · US-11, if a scenario needs hundreds of torpedoes at once.

### 3a. Claim table

| the lean rests on | how it IS | how it was MEANT |
|---|---|---|
| US-1 the boat's step can be shared | ✅ `Move` computes speed, heading and grounding before the height; only the height comes from `HullFloat` | ✅ Water_And_Boats NV-8: draught, not kind, decides where a hull goes |
| US-3 one route call is enough | ✅ `WaterRoute.Plan` takes the draught as a parameter (`NavalMotion.cs`, `PlanOnOpenWater`) | ✅ Open_Sea OS-R2 / OS-R3; built as CE-5092 |
| US-4 two places decide "he is in the sea" | ✅ `CarKinematicsSystem.cs:1579`, `CarrySystem.cs:138`; path planning already skips men aboard (`PathRequests.InTheWaterNow`) | ✅ CE-3762 and CE-16005 were written for sinking boats; CE-3595 for dry tunnels |
| US-5 one place covers all eyes | ✅ `SightBlocked` is called by vision, seekers, locks, aim points and the drone crash test, and already multiplies in clouds | ✅ World Query Seam: one trace per purpose. `HasLineOfSight` (EQS, flames) ends there too (`ILosService.cs:43`). ⚠ Vision also asks `Trace(…, Sight)` (`LosStrategies.cs:290`): the haze goes into BOTH arms of the one query |
| US-6 hearing can be told the medium | ✅ `SoundEmission` has a position; the medium follows from it and the water level | ✅ Sensing R-205: a sound has a carry. ⛔ Water searched, no record |
| US-11 a torpedo cannot be a round | ✅ `BallisticsSystem.cs:374, :417` stop rounds at the surface (CE-3769) | ✅ FPV design: a munition may be an entity that moves itself |
| US-13 the trigger can learn hulls | ✅ one `switch` on the mover's class (`MineTriggerSystem.cs:217`) | ✅ Minefields MF-1…MF-4: types with their own victims |
| ladders inside a moving hull work | ⚠ the bake: yes · ⛔ the crossing: world points, not retargeted | ✅ Decks §7.2: "a crossing toward a moving target, retargeted each tick" |

## 4. The pictures

```mermaid
graph TD
  subgraph Brain node
    CAP["SubmarineCaptain · HuntSubmarine · HarbourGuard<br/>NEW behaviours"]
    WATCH["SonarWatch - NEW<br/>names tracks, asks for a turn"]
    MEM["TargetMemory - existing"]
  end
  subgraph Perception node
    SON["SonarSensor - NEW kind in the one sensor form"]
    VIS["vision, radar - existing"]
  end
  subgraph Motion node
    NAV["NavalMotionSystem - existing<br/>+ SubsurfaceMotionModel NEW"]
    SEEK["UnderwaterSeekerSystem - NEW"]
    MEET["swept meeting test - lifted out of DroneImpactSystem"]
    MINE["MineTriggerSystem - existing, + hulls"]
    CARRY["CarrySystem and the walkers - existing<br/>+ dry hull"]
    RL["RadioLinkSystem - existing, + under water"]
  end
  MEDIUM["WaterMedium - NEW, pure functions<br/>which side of the surface · haze · sonar loss"]
  CAP -->|"DiveOrder, route"| NAV
  WATCH --> CAP
  SON -->|"SonarTracks"| WATCH
  SON -->|"good track = contact"| MEM
  MEM --> CAP
  NAV --> CARRY
  NAV --> SEEK --> MEET
  MEDIUM --> SON
  MEDIUM --> VIS
  MEDIUM --> CARRY
  MEDIUM --> RL
```
*What it shows: the only new per-frame systems are the seeker and the sonar sensor. Everything else grows an existing one, and all of them ask the SAME few functions what the water does.*

```mermaid
classDiagram
  class NavalMotionModel { <<existing, shared steps lifted out>> turn, throttle, route, flood }
  class SubsurfaceMotionModel { <<NEW>> Autonomous ; Manual ; depth step }
  class DiveParamsDto { <<NEW, Gen.Dive>> MaxDepthM ; CrushDepthM ; PeriscopeDepthM ; KeelClearanceM ; DiveAngleDeg ; BallastMps ; QuietMps }
  class DiveOrder { <<NEW component, brain>> DepthM ; Manner Keep-Quick-Blow-Bottom }
  class HullFlooding { <<existing>> }
  class RouteWaypoint { <<existing, grows>> DepthM }
  class WaterMedium { <<NEW, pure>> SideOf ; Haze ; SonarLoss }
  class TerrainWorldQuery { <<existing>> SightBlocked }
  class FramePieces { <<existing, grows>> Watertight rooms }
  class CarrySystem { <<existing>> }
  class UnderwaterNoiseDto { <<NEW, Gen.UnderwaterNoise>> QuietDb ; FullSpeedDb ; Class }
  class SonarSensorDto { <<NEW, beside AcousticSensorDto>> GainDb ; BlindAsternDeg ; Active }
  class SonarTracks { <<NEW component, 8 slots, unmanaged>> Bearing ; Rate ; Class ; StrengthDb ; Quality ; RangeM ; LastHeard }
  class SonarEmission { <<NEW component, twin of RadarEmission>> Mode ; RangeM ; OnSince }
  class TargetMemory { <<existing>> }
  class UnderwaterSeeker { <<NEW component>> Phase Run-Search-Home-Lost ; Aim ; Target ; RunLeftS }
  class Minefield { <<existing, grows>> Type + Moored, Bottom, TorpedoMine }
  class SeaMineSettings { <<NEW component>> DepthM ; MinHullM ; PassCount }
  class MastDeviceDto { <<NEW, on a device>> HeightM ; SightM ; RadarM2 }
  class RoomWater { <<NEW component, last slice>> level per room, 8 }
  NavalMotionModel <|.. SubsurfaceMotionModel : same steps
  SubsurfaceMotionModel --> DiveParamsDto
  SubsurfaceMotionModel --> DiveOrder : reads
  SubsurfaceMotionModel --> HullFlooding
  TerrainWorldQuery --> WaterMedium
  CarrySystem --> FramePieces
  CarrySystem --> RoomWater
  SonarTracks --> TargetMemory : quality over one half
  SonarSensorDto ..> UnderwaterNoiseDto : hears
  SonarSensorDto ..> WaterMedium
  UnderwaterSeeker ..> UnderwaterNoiseDto : hears
  Minefield --> SeaMineSettings
  DiveOrder <.. RouteWaypoint
```
*What it shows: nine new types, each beside its existing neighbour; no second motion system, no second minefield, no second contact memory.*

```mermaid
sequenceDiagram
  participant S as SonarSensor (submarine)
  participant W as SonarWatch
  participant C as SubmarineCaptain
  participant M as motion node
  participant T as torpedo
  S->>W: track 1 - bearing 040, a ship's screws, no range
  W->>C: turn 60 degrees to get a range
  C->>M: new course, quiet speed
  S->>W: bearing drifts - quality grows
  W->>C: 3 800 m, good enough
  C->>M: DiveOrder periscope depth
  C->>C: one look, ten seconds, name the ship
  C->>M: DiveOrder below the layer
  C->>T: launch - run to the point, then search
  T->>T: hears the ship, homes, meets the hull
  Note over C,M: the launch was heard - turn away, deep and quiet
```
*What it shows: every step buys information or safety with the other: the turn costs time, the look shows a mast, the shot gives the position away.*

## 5. The parts

### 5a. Diving *(US-1…US-3)*

| rule | first value *(⚠ design values, not sourced)* |
|---|---|
| with way on, the nose tilts and depth changes at speed × sin(angle) | angle 10°, quick dive 25° |
| stopped, ballast alone | 0.3 m/s; blowing the tanks 3 m/s, once until surfaced |
| waves fade with depth | rocking × e^(−depth / 10 m) |
| never closer to the bed than the keel clearance; `Bottom` sets it down, silent | 10 m; bed slope under 5° |
| past `MaxDepthM` the hull takes damage each second; at `CrushDepthM` it is lost | 300 m / 450 m |
| no fight for the surface: a hull meeting a ship above stops both (R-5072) | the existing meeting rule, with height bands |

### 5b. The hull and its people *(US-4)*
A `submarine-inner` layout: two decks, control room, torpedo room, berths, engine room, a **trunk** with a ladder to the bridge, a hatch at bow and stern; watertight. **Hatches open only when their sill is above the water**; an order to dive waits until everyone on deck is
inside (a time limit, then the order is refused and says who is outside).
The ladder is the one thing to prove first: a climb must be stored in the FRAME's coordinates and followed each tick.

### 5c. Sonar *(US-6…US-9)*
- **Heard when** `source dB − 15·log10(r) − 0.0005·r − layer ≥ ambient + own noise − gain`. Layer = 15 dB when listener and source are on different sides of it.
- **Own noise** grows with the listener's speed: a fast ship is nearly deaf. **Blind** 30° astern unless it tows an array.
- **Quality** 0…1 grows with the change of bearing caused by the LISTENER's own turn, fades in 60 s of silence. Range error = 60 % at quality ½, 10 % at 1. The error is deterministic (`AcousticPerception.Error`).
- **Who listens:** submarines, ships with a sonar, a helicopter's dipping sonar while it hovers low, sonobuoys (a dropped sensor with a battery), torpedo and drone seekers, mines.

### 5d. Torpedo and attack drone *(US-11)*
Launched as an entity through a tube (the drone-stock pattern: a count, a creation request). Runs to its aim point, searches in a widening snake, homes on the loudest hull in its cone, bursts on or just under the hull. A burst under water harms hulls and swimmers, not
men in the air; a burst in the air does not harm a dived hull. **Defence:** hear it, turn away, drop a **noisemaker** (an entity that is louder than the hull for 60 s), a net across a harbour mouth.

### 5e. Drones at sea *(US-12, US-15)*

| kind | body | control |
|---|---|---|
| attack boat | a speedboat type without a crew; its own warhead, or a gun, missiles or FPV drones in its stock | radio, jammable, from the drone station |
| underwater attack drone | §5d, slow | a plan; comes up for a position; or fibre |
| scout | small, a mine-hunting sonar, an operator's camera | plan or fibre |
| large robot submarine | a submarine type with no interior and no crew | plan; carries mines or scouts |

### 5f. Sea mines *(US-13)*
Moored: a hull whose draught reaches the mine's depth and passes within its touch. Bottom: a hull of at least `MinHullM` within 30 m above it, after `PassCount` others. Torpedo mine: hears a submarine, releases §5d. **Finding:** a mine-hunting sonar marks cells as swept
(`MinefieldCellsSwept` exists); **clearing:** a scout sets a charge; **sweeping:** a towed noisemaker sets off influence mines behind it.

### 5g. The periscope *(US-10)*
Raised and lowered by its operator. While up: optics as the binoculars (zoom, bearing scale, rangefinder), a contact seen through it is a named contact. The mast is a small visual and radar target and leaves a feather of foam above 3 m/s. A **mockup comes before**
the periscope view and the sonar console are built.

### 5h. Flooding by room *(US-14)*
A breach in a room lets water in, faster the deeper; it spreads through open hatches only. Men in it wade, then swim, then drown without a way out. Tasks: shut the hatch, plug, pump, abandon. The total lowers the hull; too much and it cannot surface.

## 6. The AI

| behaviour | who | decides |
|---|---|---|
| **SubmarineCaptain** | the submarine | ⭐ a utility decision re-scored on events: close quietly · turn for a range · look · ping · shoot · evade · break off. Inputs: track quality, how likely it is itself heard, distance to the target's path, torpedoes left |
| **SonarWatch** | the sonar station, or the ship's own | which track matters, when to ask for a turn, "that is a torpedo" |
| **HuntSubmarine** | a group of ships and helicopters | a search area that grows with time since the last contact; one listens while the other attacks; dips in a barrier across its likely way |
| **ConvoyEscort at sea** | the road convoy's roles (already lent to boats, CE-13124) | screens ahead and beside; zigzag; who breaks off to hunt |
| **HarbourGuard** | a port | patrol boats, watchmen, guns, the net and its gate; what is allowed in |
| **SeaDroneRaid** | drones | from several sides at the same second, one pretending, the rest at the gap |
| **MineHunt** | a tender and its scouts | lanes to sweep, then buoys the clear lane |
| **crew drills** | the men inside | battle stations, damage control, abandon ship: named stations per room, as aboard the gunboat |

## 7. Scenarios *(R-4277: written first; R = realism, strict · F = feature)*

| scenario | shows | machine rows |
|---|---|---|
| `hr-…` *(was `us-drone-harbour-raid`)* | the harbour raid | 📄 Harbour_Raid_And_Ship_Defence §8 |
| `us-dive-and-surface` | dives, crosses a shoal, sits on the bed, surfaces, men come out on deck | F reaches each depth · R never closer to the bed than its clearance · R **nobody inside ever swims** · R no hatch opens under water |
| `us-walk-the-boat` | under way and turning, men go from the torpedo room up to the bridge | F every man arrives by the ladder · R never outside the hull |
| `us-land-the-team` | surfaces at night, eight men, two inflatables, ashore, dives, fetches them | F all eight ashore, then all aboard · R it is dived while they are ashore |
| `us-periscope` | a look at a patrol boat | F the ship is named after the look, not before · R an aircraft sees the hull at the surface and not at 60 m |
| `us-minefield-strait` | a scout sweeps a lane, a convoy follows | F the convoy passes · R a ship outside the lane strikes · F "let two pass" catches the third |
| `us-sonar-chase` | a loud freighter, a quiet submarine, a destroyer | F no range before the turn, a range after · R the shore patrol hears nothing · F the destroyer loses it under the layer |
| `us-torpedo` | shot, search, hit; the same with a noisemaker | F hits the ship · F the decoyed one misses |
| `us-hunted` | a helicopter dips, ships attack | F found from a ping · O escapes or is sunk in a band over several seeds |
| `us-flooding` | a hit in the engine room | F the hatch is shut · R the next room stays dry · F it surfaces |

## 8. Build order

| slice | task | delivers | judged by |
|---|---|---|---|
| **0** | CE-19007 | the scenarios above with their rows, red for the right reason; two proofs: a ladder climbed in a moving, turning hull; a minefield grid at 100 m spacing | they load |
| **1** | CE-19008, 19018…19020 | the harbour raid | 📄 Harbour_Raid_And_Ship_Defence §9 |
| **2** | CE-19009 | `WaterMedium`: haze for sight, two media for sound | rails; `us-periscope`'s aircraft row |
| **2** | CE-19010 | diving, the submarine type, the route's depth | `us-dive-and-surface` |
| **2** | CE-19011 | the dry hull, the layout, the trunk ladder, hatches, the periscope | `us-walk-the-boat`, `us-periscope` |
| **3** | CE-19012 | the landing and the pick-up | `us-land-the-team` |
| **4** | CE-19013 | sea mines and mine hunting (first by eye and camera, by sonar after slice 5) | `us-minefield-strait` |
| **5** | CE-19014 | sonar, tracks, pings, dipping sonar, sonobuoys; the console (mockup first) | `us-sonar-chase` |
| **6** | CE-19015 | the underwater body with a warhead: torpedo, attack drone, noisemaker | `us-torpedo` |
| **6** | CE-19016 | SubmarineCaptain, HuntSubmarine, the escort | `us-hunted` |
| **7** | CE-19017 | flooding by room, damage control | `us-flooding` |

Slices 1 and 2 do not depend on each other. Every slice is judged in the editor, on a cluster, and at 1, 4 and 8 threads.

⏳ **To measure before the slice that needs it:** the cost of a sonar pass with 30 listeners and 200 sources (it reads every source, no grid) · how far the water haze changes existing `coast` scenarios (swimmers, sinking boats) · what Unreal needs to show a hull going under (a note to unreal-ig with slice 2).

## 9. Re-checked against the code *(`2026-12-26`, aero; the user asked "How could we support submarines?")*

Code graph, label Class: `.*(Submarine|Sonar|Torpedo|Underwater|Submerge|Ballast|Hydrophone|Periscope|Subsurface|WaterMedium).*` ⇒ **0**. Grep agrees; index coverage could not be checked.

| what §1 to §3 rest on | today |
|---|---|
| no class of motion below the surface | ✅ still so: `LocomotionClass` ends at `Quadruped = 10` |
| the height comes from `HullFloat` alone, the route takes a draught | ✅ still so: `NavalMotion.cs:450`, `:796` |
| sight dims in ONE place | ✅ still so: `TerrainWorldQuery.SightBlocked` multiplies the clouds in |
| a ladder crossing holds world points | ✅ still so: `LinkTraversal.From / To`; only a climb over a boat's side is retargeted (`CarrySystem.cs:149`) |
| US-10 / §5b the submarine | ⭐ NEW: Unreal has a **Type 209** (56 m, hull 5.9 m wide, `Boats/DA_Sub_Type209`), its water line measured. 5.9 m holds two decks. The generic one (22 m, hull 3.0 m) holds none a man can stand on two levels of |
| US-15 first step: surface drones | ⭐ CHANGED: the sea-drone attack is built as a demo (`usv-harbour-attack`, CE-19030), so the value it was to show first is shown |
| the test sea | ⚠ `sparse-sea-tiny` is 40 m deep at most (Sparse_Terrain_Build), so §7's "not at 60 m" cannot be asked there. At a clear depth of 8 m, 25 m asks the same and needs no larger terrain |

⭐ **Proposed first step (awaits the user):** the ladder proof of slice 0, then slice 2 whole: diving, water that hides, a crew inside that stays dry. Then slice 3 (a team landed at night). The harbour raid's remaining parts, mines, sonar and torpedoes follow as §8 has them.

## 10. ⭐⭐⭐ THE FIRST VERSION *(approved `2026-12-26`; built by aero)*

### 10.1 What the user asked for

🔒 *"Approved with both weapons added, no depth charges. What i will need first is a submarine that can dive to hide from aircraft and ships, firing torpedos and missiles, and aicraft firing homing torpedos. And behaviors for hiding when enemy spotted and surfacing when no danger. And submarine allowing to dismount soldiers on inflatable boat - boat just materializes next to the submarine, with soldiers created in it."*

⇒ All of US-1…US-16 approved. **Added:** torpedoes dropped from aircraft; missiles launched by a submarine at ships and land. **Out:** depth charges.
⇒ The soldiers are CREATED in the boat, so the first version needs **no interior, no crew men, no ladder, no dry-hull rule** (US-4, slice 2c wait).

### 10.2 INVENTORY and the decisions it leads to

Graph (`search_graph`, Class): `.*(Guided|Seeker|Missile|…|DroneLaunch|Bomb).*` 85 · `.*(Withdraw|Hide|Evade|Threat|…).*` 102 · `.*(CreateEntityRequest|SpawnRequest|…).*` 14. Coverage could not be checked; grep confirms the call sites below.

| # | decision | reuses | why · rejected |
|---|---|---|---|
| **F-1** | diving is a DEPTH STEP in the boat's own `Move`; class `Subsurface` runs the same `NavalMotionModel` | `NavalMotion.cs` `Move`, route, turn, flooding | at depth 0 it is the boat. Rejected: a second model class: every line but one would be a copy |
| **F-2** | the ordered depth is a component of the brain, `DiveOrder`, sent like `RamOrder` | `EntityRamOrder…Translator` | the move order and the depth have different writers. Rejected: a field in `NavigationIntent`: a new move would reset the depth |
| **F-3** | who decides: a SIDE STEP of the submarine's standing orders | `BasicVehicleSop`'s hatch, lights and smoke steps (`VehicleCrewNodes`) | it runs beside any task: a submarine on a route dives without losing its route. Rejected: a reaction that replaces the task |
| **F-4** | ⭐ **a torpedo is a GUIDED ROUND** (changes US-11) | launch, seeker cone, lifetime, ammunition, `GuidedRoundSystem`, the network's drawn round | the same finding as HR-7: an entity would write seeker, launch and magazine twice. The one obstacle, rounds stop at the water (`BallisticsSystem`, CE-3769), is one exception. Nobody steers a torpedo by hand, which is what an entity is for |
| **F-5** | the missile is a guided round that LEAVES the water: straight up, then its existing climb, cruise and dive | `GuidedRoundSystem` top attack | radar search over water stays with HR-8 |
| **F-6** | an aircraft's torpedo is the same round on its rack: it falls, and starts to run in the water | bomb mounts, `Arc` flight | |
| **F-7** | the team: the ship's launch path with a load of men | `DroneStrikeGroups.Launch`, `CarriedLoad`, `BoatWave` (`ShipToShore`) | exactly "the boat appears beside it with soldiers in it"; new: the launch point beside the hull and a squad created with them |
| **F-8** | sight under water in `TerrainWorldQuery` (US-5) | beside the smoke clouds | both arms: `SightBlocked` and the sight trace |

### 10.3 The pictures

```mermaid
graph TD
  subgraph Brain node
    SOP["SubmarineSop side step: DepthByThreat - NEW"]
    ORD["SetDepth order - NEW"]
    TEAM["PutTeamAshore order - NEW"]
    FIRE["AimAndFire - existing"]
    HUNT["TorpedoAttack, aircraft - NEW"]
    LAUNCH["DroneStrikeGroups.Launch - existing"]
    MEM["TargetMemory - existing"]
  end
  subgraph Motion node
    NAV["NavalMotionSystem - existing, + depth step"]
    FP["FireProcessingSystem - existing, + launch under water"]
    GR["GuidedRoundSystem - existing, + torpedo steering"]
    BAL["BallisticsSystem - existing, torpedoes pass the surface"]
  end
  subgraph Every node
    WQ["TerrainWorldQuery - existing, + water haze"]
  end
  MEM --> SOP
  ORD -->|"standing rule"| SOP
  SOP -->|"DiveOrder, over the network"| NAV
  TEAM --> LAUNCH
  TEAM -->|surface| SOP
  HUNT --> FIRE
  FIRE -->|"weapon task"| FP --> GR --> BAL
  WQ --> MEM
  WQ --> GR
```
*What it shows: no new per-frame system. Each new part hangs on something that already runs every frame on that node.*

```mermaid
classDiagram
  class NavalMotionModel { <<existing>> Move + depth step }
  class HullParamsDto { <<existing>> }
  class DiveParamsDto { <<NEW, Gen.Dive>> AxisBelowWaterM ; MaxDepthM ; PeriscopeDepthM ; KeelClearanceM ; DiveAngleDeg ; QuickAngleDeg ; BallastMps ; MastM }
  class DiveOrder { <<NEW component, brain, to every node>> DepthM ; Quick ; Standing Auto-Surface-Periscope-Deep }
  class HullFlooding { <<existing, grows, motion, now to every node>> DepthM ; SinkingMps }
  class WaterHaze { <<NEW, pure>> Transmittance ; Submerged }
  class TerrainWorldQuery { <<existing>> SightBlocked ; Trace }
  class MissileDto { <<existing, grows>> Underwater ; HearsM ; VerticalLaunch }
  class GuidedRound { <<existing, grows>> Underwater ; HearsM }
  class SubmarineSop { <<NEW>> DepthByThreat }
  class DroneHqDto { <<existing, grows>> LaunchSideM }
  NavalMotionModel --> DiveParamsDto
  NavalMotionModel --> DiveOrder : reads
  NavalMotionModel --> HullFlooding : writes
  SubmarineSop --> DiveOrder : writes
  SubmarineSop --> HullFlooding : reads its depth
  TerrainWorldQuery --> WaterHaze
  GuidedRound ..> MissileDto
```
*What it shows: ONE new component (ids are nearly used up: 509 and 510 are left of 512). The brain writes the order, the motion node the depth; each has one writer.*

```mermaid
sequenceDiagram
  participant P as its lookout
  participant S as SubmarineSop
  participant N as motion node
  participant A as aircraft
  P->>S: hostile seen
  S->>N: DiveOrder deep, quick
  Note over N: the nose tilts, the hull goes under, the aircraft loses it
  A->>A: keeps the last place it saw
  S->>S: quiet for 60 s
  S->>N: DiveOrder periscope depth
  N-->>S: the depth it measured
  P->>S: 15 s of looking, nobody
  S->>N: DiveOrder surface
  alt somebody is seen
    S->>N: DiveOrder deep again
  end
```
*What it shows: under water it is blind, so it cannot know the danger has passed. It must come up and look, and that is the risk.*

### 10.4 First values *(⚠ design values unless marked)*

| | |
|---|---|
| Type 209 | 📐 from Unreal's note: 56.0 × 5.92 m, axis 3.33 m above the keel and 2.54 m under the water line when surfaced, sail top 8.17 m and masts 14.33 m above the axis. Speed 10 m/s |
| depths (of the axis, below its surfaced place) | periscope 10.3 m (the mast 1.5 m out of the water) · deep 25 m, or as deep as the bed allows · limit 250 m |
| sight | half gone every 3 m of water; nothing seen through more than about 8 m |
| the rule | danger = a hostile seen within its sensor range. Quiet 60 s, look 15 s |
| 533 mm torpedo | 18 m/s, 600 s, hears a hull under way at 1 500 m, one that lies still at a third of that; warhead 260 kg |
| light torpedo | 20 m/s, 300 s, the same ears at 1 000 m; warhead 45 kg |

### 10.5 Slices and what judges them

> ⚠ **SCOPE CHANGED BY THE USER, `2026-12-26`.** Order: the submarine without weapons first, *"then add wepons"*. No homing and no tuning of target navigation: *"Avoid building torpedo navigation"*; a torpedo runs straight,
> *"same as bullets"*; missiles use *"same mechanism"* and what the engine already has. ⇒ **SUPERSEDED, do not build from them: F-4, F-5, F-6 in §10.2 and the weapon rows of §10.4.** Slices 2, 3 and 4 need a new design before they are built.

| slice | delivers | judged by |
|---|---|---|
| **1** CE-19009, CE-19010 | dive, water haze, radar, the Type 209, `SubmarineSop`, `SetDepth` | `us-dive-and-hide` |
| **2** CE-19015 | the torpedo; from a submarine at a ship | `us-torpedo` |
| **3** CE-19046 | the submarine's missile, at a ship and at a place ashore | `us-missile` |
| **4** CE-19047 | a helicopter's torpedo and `TorpedoAttack` | `us-hunted-from-the-air` |
| **5** CE-19048 | the ships' own `AmphibiousAssault`, from a submarine (✅ §10.7) | `us-land-the-team`, `us-raid-ashore` |

### 10.6 Slice 1 as built *(`2026-12-26`, CE-19009, CE-19010)*

| | |
|---|---|
| the split | 🔒 User: *"Note motion is on muscle and intents sent from brain."* The brain sends `DiveOrder` (`dtDiveOrder`, 282); the motion node dives and sends back the depth it measured (`HullFlooding`, `dtHullState`, 283). ⛔ The first draft worked the depth out on the brain from the water level: R-2037 forbids it. The look round starts when the REPORTED depth is periscope depth |
| hiding | `WaterHaze`, in both sight arms. Radar gets no echo from a hull under water. Its engine is heard on the surface only (`SoundEmissionSystem`) |
| its eyes | dived, it looks through its mast (14.3 m above the axis), so it is blind below periscope depth |
| rails | `CE19010_ASubmarine_DivesUnderWay_KeepsOffTheBed_AndSurfaces` · `CE19009_WaterHidesADivedHull_FromTheAirAndFromAShip` · `CE19010_ASubmarine_DivesFromAnEnemy_LooksRound_AndSurfacesWhenNobodyIsThere` (all three red-proved) · `CE19010_ASubmarinesOrderedDepth_AndItsMeasuredDepth_CrossTheWire` |
| scenario | ▶ `us-dive-and-hide`: 8 of 8 in the editor. On the cluster the same dive, look and surfacing; its two `exposed` rows judge nothing there (the cue is editor only) |
| ⚠ found | the UH-60 types have no sight at all (no `SensorRange`): `SightNow.Sees` answers yes for such a unit. The scenario flies an AH-64 |

⏳ **Not in slice 1:** a depth on a route's waypoint (US-2) · the mast as a small target (US-10): at periscope depth it is as hidden as the rest · sound under water (US-6), beyond its silence in the air · no rail for the radar and the engine sound yet.

### 10.7 Slice 5 as built: a squad put ashore *(`2026-12-26`, CE-19048)*

⛔ `PutTeamAshore` was not built: the ships already do it. A squad `StowedAboard` the submarine, its platoon under it with the task `AmphibiousAssault`; the lift, the boat wave and the landing are the ships'
([DESIGN_Water_And_Boats §10.11](../naval/DESIGN_Water_And_Boats.md)).

```mermaid
sequenceDiagram
  participant P as Raid platoon (AmphibiousAssault)
  participant S as Submarine (ShipToShore.Answer)
  participant W as BoatWave
  P->>S: Lift, every 30 s
  S-->>P: nothing while the reported depth is over 1 m (DroneHqs.CanLaunch)
  Note over S: surfaced
  S->>W: as many CRRCs as the men need, created beside the hull with them aboard
  W->>W: each boat to the beach, the men out, the empty boat back offshore
  P->>P: the squad 40 m inland, in LINE, then the platoon's next task
```

| what is new | |
|---|---|
| beside the hull | `DroneHqDto.LaunchSideM` (the Type 209: 8 m to its left), boats one behind the other. 0 keeps the ships as they were |
| nobody lost | a squad bigger than a boat's passenger seats takes as many boats as it needs, all of it or none. ⛔ Before, men past the last seat were never created, with no word |
| the CRRC | has a coxswain, who brings it back |
| off the beach in line | `SquadMarch`, line, 3 m apart. 📐 The formation before put a team behind its leader, back in 1.2 m of water, and a man swam |
| ⛔ tried and dropped | a strip of beach per boat: 📐 not needed once the squad leaves in line. The boats' collision on the way back is older than this and stays with it or without (CE-19052) |
| rail | `CE19048_ASubmarine_LaunchesOnlySurfaced_BesideItsHull_AndNoManIsLeftBehind`, red on two mutations (the depth not asked · one boat per squad) |
| scenarios | ▶ `us-land-the-team` 7 of 7 · `us-raid-ashore` 7 of 7: at night, against two guards on `PersonHold`; the post is taken by about 300 s (on `CombatPosture` they left it: CE-19051). 📐 By day the same guards killed everyone in both boats, 59 and 24 m off the beach |
| terrain | `beach-deep` (400 × 1000 m, `gen-naval-yards.py`): the smallest beach a submarine can lie dived off |

📐 **Hand-back check** (`2026-12-26`): the smoke set, 77 of 77 (`regression-select.py --smoke`, one per feature; runner built at `6896ed6aa2`).
