<!--STATUS
state: LIVE
build-state: BUILDING
updated: 2026-12-24
current-answer: §2 the approach · §5 the decisions (approved, R-19000) · §6 as built: how to write a display
stale-below: §6 "Changed while building" lists what §2 planned otherwise (its diagrams are corrected)
related-designs:
  - ../air-attack/DESIGN_Air_Operations.md — OWNS an aircraft's route: waypoints, stops, the path it is compiled into (§5); this adds figures and smoke to a waypoint
  - ../air-attack/DESIGN_Air_Combat.md — OWNS the 3-D fighter integrator (`Steer3D`) and the ground-avoidance reflex; not used to fly a display figure (§3)
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS renderer-facing state (lights §6b): the shape the display smoke copies
  - ../airborne/DESIGN_Airborne_Insertion.md — §10.10: a team that keeps its spacing by plan, nobody watching anybody; the same idea here
  - ../../blueprints/batches/NOTE_UnrealIg_To_Coordinator_MB339_And_Display_Smoke.md — the imported MB-339 and what the image generator needs (S-1…S-6)
-->
# DESIGN — AN AIR SHOW: aerobatic figures, a display team, coloured smoke

🔒 **User, `2026-12-24`:** *"demonstrate an acrobatic aircraft model doing some maneuvers in the sky and emitting colored smoke in some phases … the waypoints can define when to
start emitting smoke of what color and when to stop … The acrobatic group might need some 'commander' … maneuvers are muscle role and planning and commanding is brain role."*

## 1. INVENTORY *(`2026-12-24`, grep only: the code graph indexed but its first query, `search_graph` `.*Smoke.*`, gave no answer in 2 minutes; coverage not confirmed)*

| need | what exists | gap |
|---|---|---|
| fly a route | `RoutePlan` / `RouteWaypoint` (speed, height, hold); saved, on the wire (`MapRoute`), edited on the map; `AirPath` flown by `FixedWingModel` | the path is measured in the horizontal plane (`AirPath.S`, "Metres along the path (XY)") and flown by heading and climb: it cannot hold a loop |
| fly a loop at all | `Steer3D` (quaternion attitude, g, energy); rail `AC3_ALoop_PassesTheVertical…` | a steering law: where the loop ends depends on speed and step, so it cannot be drawn, timed or shared by a team |
| attitude on other nodes | full quaternion and angular velocity on the wire (`WorldPos`) | none |
| smoke | clouds that block sight (`AreaEffectCloud`), wreck smoke, missile trails drawn from the round's straight path | nothing coloured, nothing switched on and off, nothing that follows a curved path |
| switchable state with one request path | `VehicleLights` + `LightsRequestEvent` + verb `SetVehicleLights` | the pattern to copy |
| planes in formation | none: `JoinFormation` is ground vehicles and boats; `ac-dogfight-2v2` is four independent orders | the display team |
| a commander with a timed programme | `MissionPlan` on a unit, triggers `TimerElapsed` / `BehaviorFinished`; the heavy-drop raid runs on one | no unit type for a flight of aircraft was found |
| the aircraft | the MB-339 model, imported by unreal-ig | no HROT type |

## 2. The approach

```mermaid
graph TD
  subgraph Saved in the scenario
    PLAN["MissionPlan on the display flight<br/>the programme: item after item"]
    ROUTE["RoutePlan entities<br/>waypoint: + figure, + smoke"]
  end
  subgraph Brain
    LEAD["AirDisplay - NEW behaviour on the flight<br/>who flies which route, slot and start time"]
  end
  subgraph Motion node
    FIG["DisplayFigures - NEW<br/>route + figures to one 3-D path"]
    FW["FixedWingModel - grows: flies that path in a slot, on time"]
    SMK["DisplaySmoke - NEW component"]
  end
  VERB["verb SetDisplaySmoke · gateway command"]
  DRAW["3-D map · Unreal"]
  PLAN --> LEAD
  ROUTE --> FIG
  LEAD -->|"route, slot, start time"| FW
  FIG --> FW
  FW -->|"switches at a waypoint"| SMK
  VERB -->|"SmokeRequest"| SMK
  SMK --> DRAW
```
*What it shows: the brain says who, where and when, once per programme item; the motion node does everything that happens many times a second, smoke switching included.*

```mermaid
classDiagram
  class RouteWaypoint { <<existing, grown>> Figure ; FigureSizeM ; FigureAngleDeg ; Smoke Keep-Off-On ; SmokeRgba }
  class AirPath { <<existing, grown>> Points ; Speed ; new Noses ; new Ups ; new OwnRoll ; new Smoke ; new LeadIn ; new StartAt }
  class DisplayFigures { <<NEW>> Compile ; LeadIn ; Sample }
  class FixedWingModel { <<existing, grown>> FlyDisplay ; FlyIn }
  class DisplaySlot { <<NEW component, 254, brain>> BackM ; LeftM ; UpM ; StartAt ; JoinUpM }
  class DisplaySmoke { <<NEW component, 253, motion node>> On ; Rgba ; OwnRgba ; Since }
  class DisplaySmokeRequestEvent { <<NEW event 5020, interaction 17>> }
  class DisplaySmokeSystem { <<NEW>> applies requests }
  class DisplaySmokeLayer { <<NEW, every map host>> remembered trails }
  class AirDisplay { <<NEW behaviour, the flight>> Routes ; Formation ; Spacing }
  class FlyDisplay { <<NEW behaviour, an aircraft>> Route ; place ; StartAt }
  RouteWaypoint ..> DisplayFigures
  DisplayFigures --> AirPath : refused when it breaks the type's g, stall or floor
  FixedWingModel --> AirPath
  AirDisplay --> FlyDisplay : orders one per aircraft
  FlyDisplay --> DisplaySlot : writes its own
  FixedWingModel --> DisplaySlot : reads
  FixedWingModel --> DisplaySmoke : switches
  DisplaySmokeRequestEvent --> DisplaySmokeSystem
  DisplaySmokeSystem --> DisplaySmoke
  DisplaySmokeLayer --> DisplaySmoke : reads
```

```mermaid
sequenceDiagram
  participant P as MissionPlan (the programme)
  participant L as AirDisplay (the flight's brain)
  participant B as FlyDisplay (an aircraft's brain)
  participant A as FixedWingModel (motion node)
  participant S as DisplaySmoke
  P->>L: next item - routes, formation
  L->>L: T = when the farthest aircraft can be at its first waypoint
  L->>B: this route, your place, start at T
  B->>A: DisplaySlot + follow the route
  A->>A: flies in to its place, as long and as fast as it takes to be there at T
  A->>A: from T on the same line for all, by the clock
  A->>S: at a waypoint - on, its colour / off
  A-->>B: route done
  B-->>L: finished
  L-->>P: item done, the next one starts
```

| part | how | why |
|---|---|---|
| a figure | a choice on a waypoint: it starts there and ends heading for the next one; built once into an exact 3-D line with the wings' direction at every point | it can be drawn on the map before it is flown, timed, and flown the same every time |
| its honesty | speed follows height gained and lost; a figure over the type's g, under its stall speed or under the safe height is refused when it is authored | exact must not mean impossible. A display loop is ROUND, so the g changes round it: about 5 at the bottom, near 0 over the top (⛔ corrected: this said "egg-shaped", which is how a loop flown at constant g looks) |
| formation | every aircraft flies the SAME line, shifted by its slot and rolled with it | nobody chases a leader; spacing holds through a loop by construction |
| crossings and splits | separate routes, one common time: each aircraft adjusts its speed on the way in to arrive on the second | an opposing pass works only if both are on time |
| safety | the smallest distance between any two aircraft is computed for the whole programme (a rail, §6) | the check the parachute team's rail does |
| smoke | generic: on, colour, since when; one nozzle; purely visual | ⛔ not a cloud: it must not blind units on the ground, and 45 s of it is about 7 km long |

## 3. The proven solution, and what was rejected

| | |
|---|---|
| ⭐ adopted | figures as fixed shapes strung together, as aerobatic pilots write a sequence down, flown by formation slots and called to a clock |
| ⛔ flying figures with `Steer3D` | it reacts instead of following a line: the exit drifts, and five aircraft would each drift differently |
| ⛔ recorded or hand-made animation tracks | not editable on the map, no speed or g check, one track per aircraft |
| ⛔ a figure as a behaviour of its own | every figure would need its own order, and the route already says where, when and what next |

## 4. The show

| # | item | figure | smoke |
|---|---|---|---|
| 1 | arrival, V of aircraft, low past the crowd | level pass | green · white · red |
| 2 | loop in formation | loop | white up, tricolour down |
| 3 | barrel roll in formation | barrel roll | white |
| 4 | two aircraft head-on, crossing in front of the crowd | knife-edge pass | one green, one red |
| 5 | heart, two aircraft | two mirrored half-loops | red |
| 6 | bomb burst: up together, then apart in all directions | vertical pull and split | tricolour |
| 7 | join up, final pass | level pass | green · white · red |

The figure set to build: level, knife-edge and inverted pass · aileron roll · barrel roll · loop · half loop with a roll out at the top (Immelmann) · half roll and pull through (split-S) · half Cuban eight · bomb
burst · half heart. ⏳ Later: the stall turn (it nearly stops in the air) and tail slides.

| slice | delivers | judged by |
|---|---|---|
| 1 | the MB-339 type; one aircraft; loop, rolls, half loop, split-S; waypoint smoke; smoke drawn on the 3-D map | `as-solo` |
| 2 | slots and `AirDisplay`; three aircraft, items 1–3 | `as-trio` (covers S-6 of the note) |
| 3 | timed arrivals, crossing, heart, bomb burst; five aircraft | `as-full-show` |
| 4 | picking figures and smoke on a waypoint in the editor, the figure drawn as you choose (a mockup first) | a frame test |
| 5 | the gateway: smoke out and in (S-4, S-5) | the gateway's lane |

## 5. Decisions ✅ *(R-19000)*

🔒 **User, `2026-12-24`, on the proposal with every lean below:** *"perfect, with demo scenario please"*.

| # | question | decided |
|---|---|---|
| **AS-1** | exact figures, or free flying by the fighter steering? | ⭐ exact, checked against the aircraft's limits |
| **AS-2** | how many aircraft? | ⭐ three first, five for the full show |
| **AS-3** | does the smoke affect the simulation (hide units, block sensors)? | ⭐ no, visual only; any entity may carry it |
| **AS-4** | who switches the smoke at a waypoint? | ⭐ the motion node, on crossing it: a round trip through the brain would come late and at a different moment for each aircraft. (The note leaned to the brain's side, as for lights) |
| **AS-5** | after a jump in a replay, the trail starts fresh at that moment | ⭐ accept for now: HROT and Unreal then behave alike |
| **AS-6** | who builds it? | ⭐ this lane builds the type, the figures, the smoke and the show (S-1, S-2, S-3, S-6); the gateway lane builds S-4 and S-5 |

## 6. As built *(`2026-12-24`, slices 1-3)*

**A waypoint's figure** starts at the waypoint, in the direction the aircraft arrives in, and leaves it flying level (in the saved scenario: `"Figure"`, `"FigureSizeM"`, `"FigureAngleDeg"`, `"Smoke": "On" / "Off"`, `"SmokeColor": "#RRGGBB"`).

| `Figure` | size means (0 = by speed) | leaves | height gained |
|---|---|---|---|
| `AileronRoll`, `Inverted`, `KnifeEdge` (angle's sign = side) | length | onward | 0 |
| `BarrelRoll` | its height | onward | 0 |
| `Loop` | height | onward | 0 |
| `Immelmann` | height | back | + size |
| `SplitS` | height | back | − size |
| `HalfCuban` | the circle's height | back | 0 |
| `Burst` (angle = the direction, 0 = back, 90 = to the right) | the first circle's height | by angle | about + 1.05 × size |
| `HalfHeart` | the heart's height above its tip | onward; smoke from the tip to the notch only | about + 0.3 × size at 165 m/s |

**To write a display:** the flight (type 307, *Aircraft Flight*) with the aircraft under it; on it a mission plan of `AirDisplay` items, each ending when the behaviour finishes; one route per item, or one per aircraft. Example: `scripts/gen-airshow-scenarios.py`. Start each route 1.5 km or more from where the last one ended: a jet needs that to turn round.

| rule | value | why |
|---|---|---|
| speed in a figure | the engine only makes up for drag, height is paid in speed; airbrakes 5 m/s² above the leg's speed | a real display loop is slow at the top |
| refused | over the type's `MaxG`, under −3.5 g, under the stall speed, under 30 m over the ground | the log names the place and the number; the route is then flown without figures |
| joining | at least 6 s straight on, the turn, 10 s straight in; spare time goes into the first straight; speed within a fifth of the display's | everybody is in place at the same second |
| changing places | each aircraft joins 20 m higher than the one before it: up on the first straight, down on the last | ⛔ found by `as-trio`: without it two collided between a V and a line |
| rolling in formation | each aircraft rolls about its own nose and keeps its place; only bends, banks and barrel rolls turn the formation | ⛔ seen on the burst's picture: places turned with the roll, so the outer jets were swung round the leader |
| a heart's tip | 0.707 × speed² / (5 g) past the waypoint: about 390 m at 165 m/s. The other half comes from the opposite side, its waypoint mirrored about the tip | pulling up at the tip itself would round it |
| the two crossing | start times are equal and routes mirrored, so they meet | no aircraft watches another |

**The safety check** of §2 is a rail, not something the program does while running: `AirDisplayTests.CE19005_TheWholeShow…` flies every show in the scenario files, commander and all, in seconds and fails on two aircraft within 9 m. A display drawn by hand in a new scenario is checked by its own `close` row.

**Changed while building** (from §2 as approved): the 3-D line lives in `AirPath` (no separate `FigurePath`), so a route has one compiled form · an aircraft's place is written by its own brain (`FlyDisplay`): a brain writes only its own entity · timing is a common start plus mirrored routes, not a meeting point on the way.

⏳ **Not built:** slice 4 (choosing figures in the editor; until then they are written in the scenario file) and slice 5 (the gateway, another lane) · smoke does not drift with the wind · after a jump in a replay the trail starts anew (AS-5).
