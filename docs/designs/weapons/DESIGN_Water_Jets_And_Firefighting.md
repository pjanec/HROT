<!--STATUS
state: LIVE
updated: 2026-12-28
build-state: §6 (the CREW and the CALLOUT) DESIGN — READY-TO-BUILD (behaviors) · W1/W2/W3/W5 BUILT under DESIGN_Flame_Weapons §9 (CE-3901…3903)
current-answer: §6 the crew and the callout (behaviors, `2026-12-28`, aero's handoff) — §1 the insight still holds
stale-below: §2–§5 are the `2026-12-27` proposal: W1 the stream, W2 the douse, W3 the engine and the fireman, W5 the spread are BUILT (DESIGN_Flame_Weapons §9, W-1…W-15) — ⛔ do not quote §2's "nothing puts a fire out" / "no such types" / §5's "fire does NOT spread"
known-rot: §2 rows "anything that puts a fire OUT: nothing", "a fire engine, a fireman: no such types" and §5 "fire does NOT spread" — all overtaken by CE-3901/3902/3903 (`2026-12-27`)
known-conflict: none
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — the urban incident: one dispatch HQ answering FireService with ambulances and police, and a blast that ignites rooms
  - DESIGN_Flame_Weapons.md — OWNS the projected stream: FlameJets, FlameSystem, the cone per tick, and the "short ballistic stream — v2" this proposes to build (its F-1 row)
  - ../naval/DESIGN_Piracy_And_Ship_Defence.md — the OTHER use of a hose: pushing a boarder off a rail; it needs the PUSH that firefighting does not
  - ../../CAPABILITIES.md — §1c flame weapons; this would extend that section
  - ../../blueprints/batches/HANDOFF_Aero_To_Behaviors_Firefighting_Callout_And_Crew.md — the handoff §6 answers (aero → behaviors, `2026-12-27`)
  - ../minefields/DESIGN_Minefields.md — §13 the ENGINEERS request: the request → free asset → order shape §6's callout copies (CE-2442 / CE-4624)
-->
# DESIGN — WATER JETS: a hose that puts fires OUT

🔒 **User, `2026-12-27`:** *"the waterhoses, that is an interesting 'weapon', might be worth simulating? As a stream of water (gravity driven trajectory) able to
push people"* · *"with hoses and firefighter cars and firemans we can show extinguishing house fires etc"*.

## 1. ⭐⭐⭐ The insight — **a hose is the flamethrower with its sign flipped**

🔒 **`DESIGN_Flame_Weapons` already built a projected-stream weapon, and already deferred exactly this:** its **F-1** row ends *"a scenario where a flame must arc
over a wall (then: **a short ballistic stream — v2**)"*.

⇒ ⭐⭐ **a hose IS that v2**, carrying water instead of fuel, and **subtracting** from a fire where the flamethrower adds to one.

## 2. ⭐ What already exists — measured `2026-12-27`

| piece | state |
|---|---|
| **a projected stream weapon** | ✅ `FlameJets.TryGet` is the ONE reader; `FlameSystem` applies a CONE each tick while the jet is lit; ⭐⭐ **no component of its own** — *"the jet IS the active mount's burst record"* (`WeaponPosture` + `WeaponAmmo` + the munition) |
| **a fire, per terrain cell, with intensity and life** | ✅ `FireState` / `FireSpot`, an `ICellRecord` written by `GroundFireSystem : CellRecordSystem` |
| **fire that damages** | ✅ `BurnSystem`: a body in a burning spot loses `BurnPerSecond` × intensity of its maximum, one sample a second |
| buildings and wrecks that burn | ✅ lit by `FlameSystem` / a death crossing, burning for their `FireSeconds` |
| smoke and fire in the sensor views | ✅ bloom in night vision, saturated in thermal (`DESIGN_Sensor_View`) |
| ⛔ **anything that puts a fire OUT** | **nothing** — a fire burns for its `FireSeconds` and ends on its own |
| ⛔ **a fire engine, a fireman** | **no such types**; ⭐ `CivilianCar` (502) and the civilian people (1101…) are the pattern |
| ⛔ **a push on a person** | **nothing found** — no knockback, stagger or impulse |

## 3. ⭐⭐ The proposal — **four pieces, and only one of them is large**

| # | piece | size | why |
|---|---|---|---|
| **W1** | ⭐ **the ballistic stream** — the flame design's own v2: the same mount, the same burst record, the same per-tick volume test, a **gravity arc** instead of a cone | **medium** | ⛔ the only genuinely new mechanic; ⭐ it also unblocks the flame case the F-1 row wanted (a flame over a wall) |
| **W2** | ⭐⭐⭐ **the inverse effect** — the jet **subtracts** from the `FireSpot`s of the cells it covers, as the flamethrower adds to them | ⭐ **small** | 🔒 **this is the whole capability, and it writes to a structure that already exists.** A fire's life is already a number per cell; the hose shortens it |
| **W3** | a **fire engine** and a **fireman** | small | ⭐ copy `CivilianCar` and the civilian people; the engine carries the hose as a mount, as a gun boat carries a gun |
| **W4** | ⚠ **the PUSH** (a man knocked back by the stream) | unknown | ⛔ **not needed for firefighting** — ⭐ it is what the PIRACY design wants (a boarder blown off a rail), and it would serve a blast wave and a vehicle shunt too. **Keep it separate** |

⇒ 🔒 **W1 + W2 + W3 give a whole firefighting scene**, because everything else — the fire, the damage, the burning building, the thermal view, the vehicles, the
crowds fleeing — **is already built and simply has not been pointed at this scene.**

## 4. ⛔ What is NOT measured, and must be before anything is built

| | |
|---|---|
| ⚠ **can a `FireSpot`'s life be shortened from outside its writer?** | 🔒 the record is **OWNER-LOCAL** — *"only the owner writes a record"* (`HeatSource.cs:97`) ⇒ ⭐ the hose must go through `GroundFireSystem`, not around it. **W2's size depends entirely on this** |
| ⚠ **does a BUILDING fire live in the same structure as a ground fire?** | ⛔ unchecked — if not, W2 is two writes, not one |
| ⚠ **what stops a fire spreading?** | ⛔ unchecked whether spread exists at all; a hose that shortens a fire but cannot hold a line is a weaker scene |

⭐ **A non-military demo is worth something on its own** — the same engine showing a house fire, an engine arriving, a crew on the hose, civilians evacuating and
thermal imaging through the smoke. ⇒ a row in [`USAGES.md`](../../USAGES.md) when it is real, ⛔ not before.

## 5. ✅ §4 MEASURED — **fire does NOT spread, and dousing has an exact mirror to follow** *(aero, `2026-12-27`)*

| §4's question | 📐 measured |
|---|---|
| ⭐ **does fire SPREAD?** | ⛔ **NO.** Nothing propagates a fire to a neighbouring cell — every "spread" in the code is a weapon's dispersion. ⇒ a fire today is **laid where it is lit and burns out in place** |
| ⭐⭐⭐ **can a fire's life be shortened from outside its writer?** | ✅ **YES, and the path already exists in the opposite direction.** `NapalmSystem` **publishes a `GroundFireEvent` on the bus** (`NapalmSystem.cs:74`) and the cell-record writer consumes it the same frame ⇒ ⭐ **a hose publishes a MIRROR event and the owner applies it** — the owner-local rule is respected by construction, not worked around |
| **a `FireSpot`'s shape** | `X, Y, Z, Radius, Since, Seconds, Intensity` — ⚠ its fields are **readonly**, so shortening means the writer REPLACES the spot, it does not mutate one |
| ⚠ **a BUILDING fire vs a ground fire** | ⛔ **still unchecked** — it stays an open question for whoever builds this |

⇒ ⭐⭐ **W2 is small and well-shaped after all**: a mirror of a path that already runs. 🔒 **And the absence of spread turns out to be the more interesting
finding** — ⭐ it is what stands between "a hose shortens a fire" and the scene the user actually wants, **a house fire that grows and is fought**.

### 5.1 ⭐ So the proposal gains a piece — and it is the one that makes the scene

| # | piece | why it matters |
|---|---|---|
| **W5** | ⭐⭐ **fire SPREADS** — a burning cell lights its neighbours, by a rate the surface and the wind decide | 🔒 **without it a hose is a stopwatch**: the fire was always going out, the hose only decides when. ⭐ **With it the hose holds a line**, and that is the whole drama of firefighting |

⚠ **W5 is the largest piece and it was not in §3.** ⭐ It is also optional for a FIRST cut — ⛔ but a first cut without it should be sold honestly as *"a hose that
shortens a fire"*, never as a firefighting simulation.

## 6. ⭐⭐ THE CREW AND THE CALLOUT *(behaviors, `2026-12-28`; aero's handoff — 🔒 user: "house burns, firetruck comes, firefighters jump out and start spraying water … like a squad asks for air support")*

### 6.0 INVENTORY — what the crew and the callout are built from (graph + grep, `2026-12-28`)

| query | found | ⭐ use |
|---|---|---|
| grep `IsWater` / `FireDouseEvent` | `WaterJetSystem` → `FireDouseEvent` → `FireDouseSystem` (W-5, CE-3901): a water stream that LANDS in a room douses it | ✅ the extinguishing exists — a hose only has to be FIRED at the room |
| `fw-fire-spreads-wood` scenario | its `Firefighter` (1117) runs the existing **`FireAtPoint`** behaviour at a point on the house, `Roe` FireAtWill | ✅ **a brain CAN aim a hose at a fire** (aero's first unmeasured question) — at a POINT: the room, through its opening or wall |
| `BuildingDamageSystem` W-11/W-12 (Flame §9) | one fire spot per ROOM on the building's damage record, room by room through its doors | ✅ what a firefighter aims AT: the burning room's point (aero's second question) |
| `FireZones` | `Collect` / `Inside` / `KeepOutM` (2 m) — the shared "never into a fire" rule the cover search already uses | ✅ the realism row "never inside a burning room" by construction |
| `SupportCommandBehavior` | an HQ answers `RequestKind` FireSupport / Reinforce / Engineers / Lift with a FREE asset (`Free(world, self, SupportAsset.X, …)`), one job at a time | ✅ **the callout is this chain** (aero's third question): a new `RequestKind` + `SupportAsset`, ⛔ no second request mechanism |
| `MemberOrderKind.Disembark` / `SquadDismount` | the passengers of a stopped vehicle get out (the landing craft's path) | ✅ the crew's dismount |
| grep `Firefight\|Extinguish` in `Hrot.AI.Behaviors` | **0** | ⛔ the ONE new behaviour |
| ⛔⛔ ~~`FireDousing.SameSide`~~ — **SUPERSEDED `2026-12-29` by `R-4460` / `CE-13350`** | ⚠ it USED TO block: a douse reached only the spots on the water's side of the walls. ⭐ **Now it SCALES**: `FireDousing.ShareOf` returns 1 on the water's own side and `ExteriorShare` (**0.5**) across them — water on the outside of a burning house knocks its fire down at half strength. 🔒 The user: *"spraying water on the house should somehow suppress the fire, no matter where the water actually lands"* | ⭐ the stream NO LONGER has to go through an opening for a BUILDING fire — ⛔ the hand line's stand (F-2) still aims through one |
| R-2037 / R-4405 | the brain never reads world geometry: a place to stand is an EQS query on the muscle | ⭐ F-2 is an EQS template (`FindGunRunWater`'s shape), not brain code |

### 6.1 The shape

```mermaid
classDiagram
  class SupportCommandBehavior { <<exists>> FirstRequest(kind) · Free(asset) · Answered() }
  class RequestKind { <<exists, enum>> +FireService (APPENDED 8) }
  class SupportAsset { <<exists, enum>> +FireService (APPENDED 8): a unit whose roster holds a 170 engine or 1117 firemen }
  class Firefight { <<NEW behaviour, the engine's unit>> drive to a stand-off · dismount · post each man · monitor on the house }
  class Extinguish { <<NEW behaviour, one fireman>> nearest burning room · asks FindHoseStand · FireAtPoint until out · next room }
  class FindHoseStand { <<NEW EQS template, solved on the muscle>> reach ring · not in fire · the stream lands inside the room }
  class FireAtPoint { <<exists>> fire a mount at a point }
  class FireZones { <<exists>> Collect · Inside · KeepOutM }
  class BuildingDamageRecord { <<exists>> one fire spot per room (W-11/W-12) }
  class FireDouseSystem { <<exists>> a landed water stream cools the room }
  SupportCommandBehavior --> SupportAsset : Free(FireService)
  SupportCommandBehavior --> Firefight : orders the free engine unit to request.At
  Firefight --> Extinguish : one per dismounted fireman (a room each)
  Firefight --> FireAtPoint : the engine's roof monitor
  Extinguish --> BuildingDamageRecord : reads the burning rooms
  Extinguish --> FindHoseStand : asks where to stand (R-2037)
  FindHoseStand --> FireZones : RejectPositionsInFire
  Extinguish --> FireAtPoint : sprays the room
  FireAtPoint ..> FireDouseSystem : the stream lands, the room cools (exists)
```
*Caption:* what the picture shows that prose hid — only TWO boxes are new (`Firefight`, `Extinguish`) and two enums gain one appended value each; the water, the douse, the fire record, the "never into a fire" rule and the request chain all exist.

```mermaid
sequenceDiagram
  participant R as a unit that sees the fire
  participant HQ as SupportCommand (the HQ)
  participant E as the engine's unit (Firefight)
  participant F as a fireman (Extinguish)
  R->>HQ: REQUEST FireService at the burning house
  HQ->>HQ: Free(FireService) - waits in the picture until one is free
  HQ->>E: order Firefight at the house
  E->>E: drive to a stand-off point clear of the fire (FireZones), stop
  E->>F: dismount, each man a burning room
  F->>F: walk to a point with a line into his room, outside every fire
  F->>F: FireAtPoint at the room until its fire is out (the douse, exists)
  F->>F: the next burning room of the house, until none
  E->>HQ: done (the house is out) - the job ends, the unit is free again
```

### 6.2 Decisions (behaviors' leans; frame from aero)

| # | decision | ⭐ lean | rejected |
|---|---|---|---|
| **F-1** | how a fireman sprays | the EXISTING `FireAtPoint` node at the room's point (its fire spot's centre, or the nearest opening into it) | ⛔ a hose-specific fire node (ruling 9) |
| **F-2** | where he stands | ⭐⭐ **an EQS ask solved on the MUSCLE** (`FindHoseStand`, a sibling of `FindGunRunWater`): candidates on the navmesh round the burning room within the hose's reach (munition 6081: ~20 m) · ⛔ none inside a fire (`FireZones.RejectPositionsInFire`, the cover search's own filter) · ⭐ a NEW test: the stream from that point (`LiquidStreams.Trace`) lands INSIDE the room — through a door or window (⚠ **`CE-13350` / `R-4460`, `2026-12-29`: the parenthetical USED TO read *"water on the outside wall does NOT reach the room"* — that is SUPERSEDED. Outside water now douses at `FireDousing.ExteriorShare` = 0.5. ⭐ The HAND LINE still aims through an opening — this F-2 test is unchanged and its rail `HoseStandTests` is green — but the ENGINE's `FindEngineStand` has DROPPED its equivalent filter**) · nearest the man first. The brain reads the answer, never the layout | ⛔ the brain reading `BuildingLayout`'s outside portals (📐 my first lean — it breaks **R-2037**, *"the brain never reads world geometry"*, and R-4405) · ⛔ aiming at the wall (it douses nothing inside) |
| **F-3** | the crew | `Firefight` on the engine's UNIT: drive (`MoveToLocation`) to a stand-off clear of the fire, stop, dismount (the existing dismount), then each fireman `Extinguish` with his own room; the engine's roof monitor `FireAtPoint` on the house meanwhile | ⛔ the engine as a man's mount |
| **F-4** | the callout | `RequestKind.FireService` (appended) answered by `SupportCommand` like `Engineers`: the oldest request, a FREE `SupportAsset.FireService` unit, order `Firefight` at the request's point, one job per unit | ⛔ a second request mechanism (aero's handoff, ruling 9) |
| **F-5** | who REQUESTS | ⏳ **open, the one unmeasured piece**: a unit that SEES a burning building — ⚠ whether perception reports a building fire at all is unmeasured. First cut: the scenario / operator raises the request (a `do` row posts it), so the crew and the HQ are proved first; a sighting SOP row follows once perception's fire report is measured | ⛔ an HQ that knows every fire (omniscience) |

### 6.3 Acceptance (R-4277) — written after reading DESIGN_Scenario_Regression §3a

| scenario | rows |
|---|---|
| `ff-crew-puts-out-house` | F: the engine stops within 40 m of the house · F: ≥ 2 firemen dismount · F: water lands in the house (a douse) · O: the house is out by 300 s · ⛔ R: **never** a fireman inside a burning room · ⛔ R: **never** a fireman hurt by fire |
| `ff-callout` | F: before the request the engine has no task (a `never` row, `before` the request) · F: after it the HQ orders `Firefight` · F: the engine arrives · O: the house is out by 400 s |

### 6.4 As built — `FindHoseStand` *(behaviors, `2026-12-28`, CE-2615 piece 1 of 4)*

| | |
|---|---|
| `FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/HoseStand.cs` | `StreamLandsInsideTest` (FilterExpensive): the stream from the candidate's nozzle (1.05 m) to the room point (slot 1), traced as the water flies (`LiquidStreams.Trace`) and classified (`LiquidStreams.Classify`) — kept only when it lands INSIDE the aim's building and room; ⛔ a candidate inside that building never (the realism rule) · `FindHoseStand` template: 4 rings × 20 round the room, 3–18 m, `StreamLandsInsideTest` then `NavmeshReachableTest`, nearest the man first; the fire filter comes with every template |
| 📐 measured on the rail | from 5 m in front of a room's outside opening the water lands in the room; round the house some points do and some do not (blank walls); a 20 m/s hand line reaches v²/g ≈ 41 m (the 18 m ring is a choice: a man close enough to work the hose, never the ballistic limit) |
| rail | `HoseStandTests.CE2615_AHoseStand_PutsTheWaterIntoTheRoom_ThroughAnOpening_NeverFromInside` (bt-range House A) — red-proved twice ("landed anywhere" ⇒ red; "inside allowed" ⇒ red); EQS / water / room-fire 193 / 193; `EqsModuleTests` 49 / 49 (the template is discovered) |
| ⛔ SUPERSEDED (§6.5) | one trace per candidate — ⭐ the filter now needs a MARGIN (`ReachesWithMargin`) |

### 6.5 As built — `Extinguish` *(behaviors, `2026-12-28`, CE-2615 piece 2 of 4)*

```mermaid
stateDiagram-v2
    [*] --> PickRoom
    PickRoom --> Ask: a burning spot within SearchMetres of the house (FireZones.CollectSpots)
    PickRoom --> [*]: none left = Success
    Ask --> Go: FindHoseStand answers (first kept point)
    Ask --> PickRoom: empty (3 empty = Failure)
    Go --> Spray: arrived (LocomotionMoveTo)
    Go --> PickRoom: not reached
    Spray --> PickRoom: that spot is out
    Spray --> PickRoom: after 2 s his own stream is not INSIDE (3 dry stands = Failure)
```
*What the picture shows that prose hid: two different give-up counters — no stand found (`Misses`, reset by a found stand) and a stand that puts no water in (`Dry`, never reset) — and that a dry stand goes back to a FRESH ask (a new child-sensor id), not the same one.*

| | |
|---|---|
| `Hrot/Subsystems/Hrot.AI.Behaviors/Brains/ExtinguishBehavior.cs` | the four stages above; spraying is the existing `FireAtPointNodes.FireAtPoint` (the douse exists: `WaterJetSystem` → `FireDouseSystem`). Offered to Civilian, Infantry, SecurityForce (`Library/Combat`); params `Target` (the house), `SearchMetres` 25, `Seconds` 900, `Mount` |
| ⭐ the stream check (R-2037-clean) | he reads only his OWN `LiquidStream` (the result of his own spraying): not `Inside` after `StreamCheckSeconds` 2 s ⇒ another stand. ⛔ never the building |
| ⭐ the margin in `StreamLandsInsideTest` | 📌 **measured on `ff-one-fireman`**: one trace from the feet + 1.05 m slipped through the edge of the house's opening, while the real stream — leaving the MUZZLE 0.6 m ahead (`ShotOrigin.From`, pose-dependent) — hit the wall beside it at (303.5, 299.9, 1.57); he sprayed the outside wall for 100 s. ⇒ `ReachesWithMargin`: the stream must get in from the nozzle AND from the barrel reach ahead (`BarrelReachM` 0.6), each ± `SideMarginM` 0.25 to the side. 📐 Ruled out on the way: smoke (no cloud on the line), vehicle boxes (none), a door/view mismatch (the solver's view and the live one block the same piece) |
| ⭐ parallel | `FireState` declared a brain-phase read (`BrainReads`) — 📌 `HROT_READ_CHECK=1` threw on `FireZones.CollectSpots` from the brain; the fire and douse systems write it outside the phase |
| scenario | `scenarios/demos/weapons-and-fires/ff-one-fireman` 4 / 4 (the house catches fire · he spends water · ⭐ the house is out by 120 s · he is never hurt), also under `HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 HROT_PARALLEL_SIM=1` |
| rail | `HoseStandTests.CE2615_AHoseStand_NeedsAMargin_NotAPassOnTheOpeningsEdge` — red-proved (margin → one trace ⇒ "0 rejected"); EQS / water / room-fire / stream 319 / 319 |
| ⛔ SUPERSEDED (§6.6) | "next: Firefight" — built |

### 6.6 As built — `Firefight` *(behaviors, `2026-12-28`, CE-2615 piece 3 of 4)* — ⚠ DEVIATES from F-3

```mermaid
sequenceDiagram
  participant E as Fire engine (Firefight)
  participant M as each rider (Extinguish)
  E->>E: stand = 25 m short of the house on its line, a 2-D point, crew = its own PassengerBuffer
  E->>E: drive there (LocomotionMoveTo, on-surface)
  E->>M: Disembark (CommandOrders.Assign, once - Gave)
  Note over E: until none of them is still among its riders, or 15 s
  E->>M: Extinguish on the house (once)
  M->>M: finds his own stand (FindHoseStand), sprays room by room (§6.5)
  E->>E: roof monitor FireAtPoint on the burning spot nearest it
  E->>E: no fire left near the house = Success (monitor released)
```
*What the picture shows that prose hid: the engine never reads its men — whether a man is still aboard is answered from ITS OWN `PassengerBuffer`, and every order goes out once through the command helper; the men choose their own stands.*

| | |
|---|---|
| ⚠ **deviation from F-3** | F-3 put `Firefight` on the engine's UNIT (a squad play over a roster). ⭐ Built on the ENGINE itself, its RIDERS as the crew: firemen ride their engine, so the riders ARE the crew; no crew-unit authoring; the callout's asset (F-4) can be the engine. ⛔ The rejected "engine as a man's mount" is unchanged (the men are passengers, each with his own hose). F-3's row above is the prior state |
| `Hrot/Subsystems/Hrot.AI.Behaviors/Brains/FirefightBehavior.cs` | stages: plan (stand-off point, crew from its own `PassengerBuffer`, ≤ 4) → drive → crew out (`Disembark`) → fight (`Extinguish` to each man out, the monitor on the nearest fire). Offered to `WheeledUtility` (the fire engine, TKB 170: 4 passenger seats + the roof monitor). Params `Target`, `StandOffMetres` 25, `SearchMetres` 25, `Seconds` 900. The crew's order JSON is built once per thread (hot path) |
| ⭐ shared | `ExtinguishBehavior.ReleaseFire` — the one "stop the fire-at-point action" both behaviours use (lifted out of `Extinguish`, ruling 9) |
| ⭐ the stand-off *(CE-18115, `2026-12-30`)* | counted from the edge of every fire of the house, no longer from its middle (`ClearOfFires`; Urban Incident §16b) |
| 📌 measured on the way | ① the stand at the engine's own z (7.9 m on a slope) was UNREACHABLE — a vehicle move is sent as a 2-D point with the on-surface flag, as `MoveToLocation` does (`CgfNodes.WriteMoveTo`, CE-1035 Q0b) ⇒ `StandOff` returns z 0 and `Issue(…, onSurface: true)`; ② from the south the roof monitor's water went through the opening and put the room out before the crew sprayed (realistic for a deck gun) ⇒ the scenario sends the engine from the house's BLANK north side, so the crew must work round to the openings |
| scenario | `scenarios/demos/weapons-and-fires/ff-crew-puts-out-house` 6 / 6 (catches fire · the engine stops within 40 m · ≥ 2 firemen out near the house · the crew spends water · ⭐ out by 300 s · ⛔ no fireman hurt), also under `HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 HROT_PARALLEL_SIM=1` |
| rail | `FirefightTests.CE2615_TheEngineStopsShortOfTheHouse_OnItsLine_AsA2DPoint` (`Hrot.SimHost.Tests`) — red-proved (the engine's z kept ⇒ red) |
| ⛔ SUPERSEDED (§6.7) | "next: the callout" — built |

### 6.7 As built — the CALLOUT *(behaviors, `2026-12-28`, CE-2615 piece 4 of 4)*

| | |
|---|---|
| `RequestKind.FireService = 8` (appended, `FDP/Toolkits/Fdp.Toolkits/Squad/Command/CommandReports.cs` — a cross-lane FDP file) | the request a unit raises up the chain; the debug API and a scenario `do` row name it `"FireService"` (`POST /entities/{id}/reports`) |
| `SupportAsset.FireService = 8` + `SupportCommandBehavior.IsFireEngine` | a WHEELED or TRACKED vehicle whose first mount is a `WaterCannon` (the roof monitor) — ⛔ a man with a hose is not one. In `KindOf` before the gunboat / strike tests |
| `SupportCommandBehavior.FireService` | the oldest FireService request → the first FREE engine (`Free`) → `Firefight` at the request's point (`CommandOrders.Assign`), answered once; none free ⇒ it waits in the picture; a busy engine is not taken off its job — the `Engineers` shape (F-4) |
| F-5 (who requests) | ⏳ still the first cut: a scenario `do` row / the operator raises it; a sighting SOP row follows once perception's building-fire report is measured |
| scenario | `scenarios/demos/weapons-and-fires/ff-callout` 7 / 7 (catches fire · no Firefight before the request · the HQ orders it at 15.25 s · the engine arrives · the crew sprays · ⭐ out by 400 s · ⛔ no fireman hurt), also under `HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 HROT_PARALLEL_SIM=1` |
| rail | `SquadManeuverTests.CE2615_AFireServiceRequest_SendsTheFreeFireEngine_Firefight` — red-proved (the water-mount test changed ⇒ no asset ⇒ red); the HQ rails CE13023 / CE13120 / CE2442 / CE5047 7 / 7 |
| ✅ CE-2615 | all four pieces built (§6.4–§6.7) |
### 6.7 ⭐ Measured — how a doused fire dies down *(behaviors, `2027-01-02`, CE-13495; 🔒 the user: *"the fire intensity is long time the same, no matter how much water was already sprayed … then suddenly goes away quickly"*)*

📐 `lc-showcase-square`, live, the market hall's ONE spot (radius 13.9 m), sampled every 4 s:

| t (s) | 43 → 152 | 156 | 165 | 177 | 189 | 194 | 198 |
|---|---|---|---|---|---|---|---|
| intensity | 1.00 *(no water yet)* | 0.93 | 0.73 | 0.55 | 0.34 | 0.18 | out |

⭐ **HROT's curve is already steady**: the even split and `FireDousing.Douse`'s linear law bring the spot down at about 0.02 per second from the first water to out (45 s). The *"long time the same"* is the 110 s BEFORE the first water (the call, the drive, the hose). ⇒ If the flames look unchanged until they vanish, the IG is not scaling them by `Intensity` — unreal-ig's half. ⛔ No HROT fix.
⭐ **The rows that keep it so** (both PASS, `lc-showcase-square` and `ir-incident-fire`): *within 30 s of the first water the strongest spot burns at 0.6 or less* · *once doused it never burns near full again* — through the `fire` cue's new `strength: [op, value]` (the strongest burning spot near the point; 0 when none; `ScenarioChecksTests.CE13495_*`).

