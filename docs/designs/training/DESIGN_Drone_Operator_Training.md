<!--STATUS
state: LIVE
updated: 2026-12-04 (round 3: the build design §9) · 2026-12-04 (round 2: leans approved, mockups D1-D6)
build-state: READY-TO-BUILD — round 3: the build design §9 (classes, the module view, the sequence, decisions DR-1–DR-9, slices DT-1–DT-5); the graph re-check of §9.1 is the first step of DT-1
current-answer: §3 levels · §4 malfunctions · §6 slice 1 · §7 decisions · §8 mockups · ⭐ §9 the build design (DR-1 SUPERSEDES §4's "one seed per run": the run VARIANT is the seed)
stale-below: nothing
known-rot: §4's "one seed per run … a per-run seed is a NEW input" — SUPERSEDED by §9.3 DR-1 (the run VARIANT, drawn and recorded by the load, is the seed; no new input)
related-designs:
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS trainees, skill areas, levels, training vs qualification runs, proficiency, stations, the debrief frame; this adds the DRONE areas into it
  - DESIGN_Marksmanship_Training.md — the worked template this copies (areas, levels, scenario ladder, measures, debrief)
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the drone ground station device (§3.13c SD-S2: modes, link, battery, failsafe, gamepad input)
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone's simulation (rotor model, battery, jamming)
  - ../../DESIGN_Scenario_Rules.md — OWNS triggers, objectives, measures and run variants (SR-101) the malfunctions are built on
-->
# DESIGN — drone operator training *(round 1, `2026-12-04`)*

🔒 User, `2026-12-04`: *"Main target is a small multi-rotor copter, but please think about how the training would differ for fixed wing … Assume the
station will have a standard drone control hardware, like for any radio controlled drone. But there needs to be some simplified adapter for just keyboard
and mouse as well. You please propose the assessment levels. The malfunctions should be part of it, but not just injected by the instructor. We need a
self-training … the malfunctions need to be part of the scenarios and with some variability … And yes, I need those in the first slice."*

Scope: flying the aircraft, managing it, handling malfunctions, and observing and reporting. Weapon employment is out of scope.

## 1. INVENTORY — what exists *(measured `2026-12-04`, grep + the device design's graph inventory of `2026-11-28`; coverage not checked — no `check_index_coverage` in the CLI)*

| need | exists? | where |
|---|---|---|
| drone ground station: Manual / TakeOff / Hover / Land / ReturnHome, failsafe on link loss | ✅ | devices §3.13c, `RemotePilotBehavior.cs:56` |
| battery, link quality, jamming as simulated state | ✅ | `DroneBattery.cs:20`, `DroneLink.cs:42`, `DroneJamming` |
| multirotor flight model | ✅ | `RotorcraftModel` (FPV §6) |
| fixed-wing flight model | ✅ for manned aircraft | `FixedWingModel.cs`, `AirMotionSystem.cs` — ⛔ no fixed-wing DRONE type, no remote-pilot modes for it |
| gamepad / joystick input | ⚠ partly — gamepad axes are keymap sources | `EmbodiedKeys.cs:227-229` (`EditorKey.PadLeftX…`); an RC transmitter in USB-joystick mode is the same path |
| keyboard and mouse | ✅ | `IInputProvider`, keymaps |
| training framework: areas, levels, training vs qualification runs, proficiency, fading, stations, self-training | ✅ | trainee design §3–§19a, `training/areas.json` |
| measures `TimeTo`, `Count`, `ReportLatency`, deadlines | ✅ | trainee design §9 |
| drone measures `BatteryMargin`, `LinkLosses`, `TargetInView` | ⛔ named, not built | trainee design §14 |
| run variants drawn at random at start | ✅ | `RunSetup.cs:30` (`RandomVariant`), SR-101 |
| a per-run random seed for in-scenario randomness | ⛔ not found — `SimRng` is deliberately the same every run (SR-101) | `SimRng.cs` |
| triggers (when → do) and objectives as scenario content | ✅ | `FDP/Toolkits/Fdp.Toolkits/ScenarioRules/` |
| a malfunction / fault model | ⛔ none | grep `Malfunction|FaultInject|Failure` (only BTree node names) |

## 2. What is trained — multirotor (slice 1) and fixed-wing (later)

| skill | multirotor | fixed-wing — what differs |
|---|---|---|
| launch and recovery | vertical take-off and landing on a pad | hand / catapult launch, landing approach into wind, belly / parachute / net recovery; a missed approach is a go-around, not a hover |
| flying | hover, precise positioning, manual and assisted modes | it can never stop: energy and airspeed management, stall avoidance, turns by bank, orbits instead of hover |
| navigation | short routes, mostly line of sight | waypoint missions planned before flight; long routes beyond line of sight; the autopilot flies, the operator monitors |
| energy and link | short endurance (≈ 20–40 min); battery is the hard limit | hours of endurance; the link range and terrain masking matter more than the battery |
| weather | wind drift and gusts limit hover | wind sets the ground speed, the landing direction and the fuel |
| emergencies | motor failure ⇒ land now; link loss ⇒ hover then return home | engine failure ⇒ glide to a field; link loss ⇒ loiter, then return home; stall recovery |
| observation | close-in inspection, keeping a point in frame | area and route survey, mapping strips, long-range surveillance, search and rescue patterns |

⇒ The fixed-wing course is a **second skill area with the same shape**. It needs a fixed-wing drone type on `FixedWingModel` with remote-pilot modes (Manual,
Stabilised, Loiter, Auto mission, Return home), a mission planner screen, and recovery types. It reuses everything else.

## 3. The levels *(proposed — one ladder per platform)*

| level | name | the trainee can … | qualified by |
|---|---|---|---|
| 0 | Familiarisation | name the controls, modes and HUD; arm, take off and land in the assisted mode in calm air | a guided run, no pass mark |
| 1 | Basic | fly a short route and land on the pad in the assisted mode with light wind; keep battery and link margins | qualification run: route time, landing accuracy, battery at landing |
| 2 | Qualified | fly in the manual mode; handle every slice-1 malfunction correctly; fly in moderate wind | qualification run with ≥ 2 random malfunctions; every one handled to standard |
| 3 | Advanced | complete an observation task (search an area, find and identify, report) under degraded conditions (wind, low light, jamming) | qualification run: detection time, identification correct, report accuracy, and the malfunctions still handled |

Keyboard and mouse can reach **level 2 in the assisted modes only**. The manual-mode rows of level 2 and above need stick input.

## 4. Malfunctions in the scenario — variable, self-training *(the user's requirement)*

```mermaid
classDiagram
  class MalfunctionSet { <<NEW, scenario content>> Pick (how many) · Pool }
  class MalfunctionSpec { <<NEW, scenario content>> Kind · Enabled · Weight · When · Where · Severity · ExpectedReaction }
  class MalfunctionKind { <<NEW enum>> LinkLoss · GpsLoss · LowBattery · CellFault · MotorFailure · CompassError · CameraFault · WindGust · Jamming }
  class RunSeed { <<NEW>> drawn at start, recorded }
  class MalfunctionScheduler { <<NEW, serial>> draws the run's faults from the seed; fires each when its window opens }
  class DroneFaults { <<NEW, unmanaged, recorded, on the drone>> active faults + since }
  class DroneLink { <<existing>> }
  class DroneBattery { <<existing>> }
  class ObjectiveRules { <<existing>> measures the reaction }
  MalfunctionSet "1" *-- "1..*" MalfunctionSpec
  MalfunctionSpec --> MalfunctionKind
  MalfunctionScheduler ..> RunSeed : draws
  MalfunctionScheduler ..> MalfunctionSet : reads
  MalfunctionScheduler --> DroneFaults : writes
  DroneFaults ..> DroneLink : degrades
  DroneFaults ..> DroneBattery : drains / cuts
  ObjectiveRules ..> DroneFaults : the reaction measured from the fault's start
```
*What the picture shows that prose hid: a malfunction is scenario CONTENT (like a target schedule in marksmanship), drawn per run from one recorded seed. So
a replay and the debrief show exactly what happened, and no instructor is needed.*

| part | the rule |
|---|---|
| **pool and pick** | the scenario lists the faults that may happen (each enabled or not, with a weight); each run picks N of them |
| **variable timing and place** | `When` is a window (e.g. 60–180 s after take-off, or during a flight phase such as "on the route", "over the far waypoint"); `Where` is optional (inside a zone, beyond a distance from home). The exact moment and place are drawn inside the window |
| **severity** | per kind: e.g. link loss for 5–30 s or for good; GPS degraded or lost; battery dropping by X % |
| **one seed per run** | drawn at start, recorded, shown in the debrief; a fixed seed can be set for a qualification run or for re-trying the same case |
| **expected reaction** | each kind states its standard (e.g. *link loss*: failsafe or return-home within N s; *low battery*: land within N s; *motor failure*: controlled landing); the objectives measure it from the fault's start |
| **instructor** | the same pool can be fired by hand from an instructor screen later — one implementation, two triggers |

⛔ Today `SimRng` is deliberately the same every run (SR-101), so a per-run seed is a NEW input. SR-101's own lean already names it ("ONE new input, the
run's seed").

## 5. Controls

| input | mapping |
|---|---|
| RC transmitter (USB joystick mode — standard for simulator use) | Mode 2 by default (left stick throttle / yaw, right stick pitch / roll), Mode 1 selectable; switches = flight mode, return home, arm; a calibration screen |
| gamepad | the same stick layout |
| keyboard and mouse (simplified adapter) | WASD = pitch / roll, arrows or Q/E + R/F = yaw / climb; number keys = modes; the mouse moves the camera gimbal and clicks HUD buttons; assisted modes only (§3) |

## 6. Slice 1 — multirotor, with malfunctions *(proposed)*

1. A drone skill area in `training/areas.json`: levels 0–2 (level 3 in slice 2).
2. Measures: `BatteryMargin`, `LinkLosses`, `TargetInView`, `RouteAdherence` (seconds outside a corridor), `LandingAccuracy`, `ReactionTime` (from a fault to the expected response).
3. Malfunctions: the model in §4 with LinkLoss, GpsLoss, LowBattery, MotorFailure, WindGust; the run seed.
4. Controls: the RC transmitter / gamepad mapping with calibration, and the keyboard-and-mouse adapter.
5. Scenarios: a training and a qualification run for each of: basic flight · route and return · emergencies (random malfunctions); each with `checks.json` expect rows (R-4277).
6. The drone debrief: flight path on the map, battery and link over time, each malfunction (when, where) with the trainee's reaction time against its standard, and replay from the debrief.

Slice 2: level 3 (observation and reporting, `ReportAccuracy`). Slice 3: the fixed-wing area (§2).

## 7. Decisions *(🔒 user, `2026-12-04`: "Your leans are fine.")*

| # | question | decided |
|---|---|---|
| Q-1 | a fixed seed for qualification runs, or random there too? | random, recorded; an instructor may fix it for a re-test |
| Q-2 | may a qualification run contain a malfunction the trainee never met in training? | no — only kinds his training runs have shown him |
| Q-3 | how many malfunctions per emergency run? | 1–2 in training, 2 in qualification |
| Q-4 | does the keyboard-and-mouse level cap (level 2 assisted only) suit you? | yes |

## 8. Mockups *(round 2 — 🔒 user, `2026-12-04`: "Please design the mockups for the debriefing or for whatever addition to the head-up display or something is needed.")*

![drone training mockups](mockups/drone-training.svg)

*Generated by `scripts/gen-drone-training-mockups.py` over `scripts/mockup_kit.py`. The ground station's OSD is drawn by the SAME helpers as the device design's
sheet (`mockup_hud.py` `drone_*`, lifted out of `gen-devices-drone-mockup.py` — that sheet regenerates byte-identical).*

| panel | specifies | context (unchanged) |
|---|---|---|
| **D1** the run | the indicator bars (right column) · the next waypoint in the picture · the ROUTE chip (ON / OFF ROUTE n m) | the ground station's OSD, devices-hud-drone.svg 12–15 |
| **D2** a malfunction | GPS status (GPS n / NO GPS) · GPS LOST — ATTI banner · ATTI mode chip · the drift cue — no exercise marking, no countdown | the OSD |
| **D3** the debrief | verdict · attempt, level, run seed · indicator table · the flight on a schematic map (corridor, path, landing error, numbered malfunctions) · battery and link over time with malfunction bands and reaction ticks · a card per malfunction (when, where, standard, what you did, replay at that moment) · Repeat new faults / Repeat same / Watch replay / Next | the station's top bar |
| **D4** controls | input choice and state · stick mode · both sticks live · switch assignments · Calibrate · the keyboard-and-mouse map · the level-cap notice | the station's top bar |
| **D5** the editor | the scenario's Malfunctions section: pick N, seed, Preview; per row enabled · kind · weight · when · where · severity · standard | the Details window |
| **D6** the catalogue | per kind: the OSD cue, the simulated effect, the default standard reaction, what is measured | — |

⭐ **OSD additions the malfunctions need** (they belong to the ground station, `DESIGN_Simulated_Devices.md` §3.13c, as well): the GPS status, the GPS LOST banner and
the ATTI mode with its drift cue, a MOTOR FAILURE warning, a WIND warning. Link loss and low battery exist (devices-hud-drone.svg 13, 14).

⭐ **Nothing on the HUD tells the trainee a malfunction is an exercise or how long he has** — the reaction is measured silently and shown only in the debrief.

## 9. The build design — slice 1 *(round 3 — 🔒 user, `2026-12-04`: "go ahead with the build diagrams")*

### 9.1 INVENTORY — what the build plugs into *(measured `2026-12-04`)*

Queries: grep over `*.cs` for `DroneLink`, `DroneBattery`, `RemoteLinks`, `RemotePilotBehavior`, `DroneBatterySystem`, `ScenarioVariants`, `SimRng.RunSeed`,
`IDebriefController`, `DebriefControllers`, `ObjectiveRole.Measure`, `WeatherConditions`, `ManualDrive`, `CgfLogicPack` (results below); `search_graph`
`.*(Drone|RemotePilot|GroundStation).*`, `.*(Debrief|Attempt|Indicator|Measure).*`, `.*(Variant|RunSeed|SimRng|ScenarioParam).*`, `label=Class` — ⚠ the graph
was re-indexing during this round and returned nothing in time: the existence claims below are grep-confirmed and RE-CHECKED by the graph before the build
(coverage cannot be checked — no `check_index_coverage` in the CLI).

| seam | as it is | file |
|---|---|---|
| the link | ONE rule `RemoteLinks.Of` (quality, jammed, lost) and ONE writer `RemoteLinks.Write`, called by the drone's own brain | `DroneLink.cs:42-95`, `RemotePilotBehavior.cs:109, :138` |
| the battery | ONE writer `DroneBatterySystem` (serial, Simulation, `WhenTimeAdvances`, gated on authority), registered by the CGF pack before the brain tick | `DroneBattery.cs`, `CgfLogicPack.cs:343` |
| the pilot | `RemotePilotBehavior.Pilot`: station command → phase (incl. failsafe) → `ManualDrive` (Forward, Lateral, Steer, vertical) | `RemotePilotBehavior.cs:88-140` |
| the run's random choice | ⭐ the run VARIANT (`$variant`): drawn at a live start, recorded with the run, 0 = as authored for a verify run; `ScenarioVariants.Apply` resolves `Presence` / `Positions` / one-of-N macros AT LOAD and keeps the authored form in `VariantForms` (a save writes it back) | `ScenarioVariants.cs:9-24, :162-226` |
| a second seed | `SimRng.RunSeed` (CE-8003): the aggregate units' Monte-Carlo seed — ⛔ not this (SR-101: the variant is the scenario's random choice) | `SimRng.cs:66-77` |
| a measure | an objective entity of role `Measure`, a behaviour that writes `Value` / `Target` and is scored by `ObjectiveRules` | `Objectives/Measures.cs` (`HitRatioBehavior`) |
| the debrief body | `IDebriefController` (`Begin(DebriefRun)` reads the run's world ONCE, `Draw`, `TakeReplay`, `Summary`), chosen by `DebriefControllers.For(debrief, area)` | `DebriefTypes.cs:40-85` |
| per-event records the debrief reads | marksmanship: one recorded `AimedShot` entity per round | `DESIGN_Marksmanship_Training.md` §3 |
| the wind | `WeatherConditions.WindFromDeg / WindSpeedMps` | `Weather/WeatherConditions.cs:79-81` |
| the station's OSD | `DroneStationHudGizmo` reads the drone's link, battery, transform, pilot state | `Devices/DroneStation/DroneStationHudGizmo.cs:130-133` |

### 9.2 Claim table — what the design rests on

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the proven solution for simulator failures | — | ⭐ flight simulators arm failures per flight by a time / altitude / position window or a mean time between failures; training simulators script them per exercise. **Adopted: the window (time or flight phase + an optional zone).** ⛔ Rejected: MTBF — a probability over time cannot guarantee the run contains the faults the scenario trains |
| the run's variant is the one per-run random input, recorded | ✅ `ScenarioVariants.cs:9-24`, `WithDefaultVariant` | ✅ SR-101 (`DESIGN_Scenario_Rules.md`), AQ108 D24 |
| drawing at LOAD keeps replay and restore identical | ✅ `Apply` resolves at load; the result is ordinary world state | ✅ SR-101 ("the same variant is the identical run") |
| a fault can act through the existing ONE writers | ✅ the link is computed in `RemoteLinks.Of`, the drain in `DroneBatterySystem.Drain`, the drive in `RemotePilotBehavior.DriveFor` — each on the drone ITSELF | ✅ the parallel rule (write your own entity) |
| a measure may read a component a serial system writes | ✅ precedent: measures read the men's records | ✅ CLAUDE.md parallel rule: a type nobody writes in the phase ⇒ a declared stable read |
| the debrief can read records from the run's world | ✅ `DebriefRun.World`; marksmanship reads `AimedShot` | ✅ marksmanship §5a |

### 9.3 Decisions

| # | decision | why |
|---|---|---|
| DR-1 | ⭐⭐ **no new seed: the malfunctions roll on the run's VARIANT**, resolved at load by `ScenarioVariants.Apply` like `Positions`. "Repeat — same" = the same variant; "Repeat — new faults" = a new variant. Variant 0 = as authored: the first N enabled rows, each at its window's START and its LOWEST severity (a verify run is deterministic) | SR-101 already rules that the variant is the scenario's random choice; a second seed would be a second mechanism for one concept. ⚠ The mockups say "run seed" — read it as the run's variant |
| DR-2 | the pool is authored ON THE DRONE (`Malfunctions` key on its entity); `Apply` writes the drawn **`MalfunctionSchedule`** (unmanaged, recorded, `NoScenario`, ≤ 8 rows) and keeps the authored pool in `VariantForms` | the faults happen to that drone; a save writes the pool back, never the draw. ⚠ D5's window title is the drone's Details, not the scenario's |
| DR-3 | ONE serial **`MalfunctionSystem`** (Simulation, `WhenTimeAdvances`, gated on authority) registered by the CGF pack next to `DroneBatterySystem`: arms each row on its anchor (take-off, a waypoint reached, airborne), fires it after its drawn delay and inside its zone, ends it after its duration, and JUDGES the reaction (rule per kind, §9.6) into the row | one owner of the schedule; serial, so it may read the station's command and the drone's phase |
| DR-4 | the EFFECTS stay in their one writers, each reading the drone's OWN `MalfunctionSchedule`: `RemoteLinks.Of` (link loss ⇒ Lost), `DroneBatterySystem.Drain` (fast drain ⇒ × factor), `RemotePilotBehavior.DriveFor` (GPS loss ⇒ no position hold: the wind's drift added; RTH refused; motor failure ⇒ capped climb and a yaw; gust ⇒ a drift for its duration) | no second writer of the link, the battery or the drive; the drift is the commanded-velocity model the pilot already flies (no Muscle change) |
| DR-5 | ONE serial **`FlightLogSystem`**: a recorded **`FlightLogSegment`** entity per 60 s of flight (1 Hz: position, battery, link quality, phase) and the drone's **`FlightTally`** (unmanaged: link-loss count, airborne seconds, touchdown point and battery) | the `AimedShot` pattern (a record entity the debrief reads); unmanaged and bounded — R "NEW COMPONENTS" |
| DR-6 | measures are objective behaviours of role `Measure` (as `HitRatio`): **`BatteryMargin`**, **`LinkLosses`**, **`LandingAccuracy`** read `FlightTally`; **`RouteAdherence`** samples the drone's position against a route and corridor; **`ReactionTime`** reads the schedule's judged rows | one scoring (`ObjectiveRules`), one debrief table |
| DR-7 | **`DroneDebriefController`** (kind `drone`) registered in `DebriefControllers.Standard`; `Begin` reads the schedule, the segments and the tally from the run's world | the T6 frame stays shared (U2-1) |
| DR-8 | the OSD additions (GPS status, the GPS LOST / ATTI banner and drift cue, MOTOR FAILURE, WIND) are drawn by `DroneStationHudGizmo` from the drone's active rows | the station shows the airframe's state, as for the link (D-106) — ⚠ a device-design change (SD-S2), cross-lane |
| DR-9 | the controls: the transmitter / gamepad axes and switches are keymap sources (`EditorKey.Pad*`, `EmbodiedKeys`) filling the station's `RemoteControl`; the keyboard map is a second keymap; the input used is recorded on the attempt | one input path (`IInputProvider` → keymap → the device frame) |

### 9.4 Classes

```mermaid
classDiagram
  class ScenarioVariants { <<existing, grows>> Apply(dom, variant) : + Malfunctions → MalfunctionSchedule }
  class VariantForms { <<existing, grows>> + MalfunctionsJson (the authored pool) }
  class MalfunctionPool { <<NEW, authored JSON on the drone>> Pick · Rows: Kind · Enabled · Weight · Anchor · DelayMin/Max · Zone · SeverityMin/Max · Standard }
  class MalfunctionSchedule { <<NEW unmanaged, recorded, NoScenario, on the drone>> Rows[8]: Kind · Anchor · Delay · Zone · Severity · Standard · ArmedAt · StartedAt · EndedAt · ReactedAt · Met }
  class MalfunctionKind { <<NEW enum>> LinkLoss · GpsLoss · FastDrain · MotorFailure · WindGust }
  class MalfunctionCatalogue { <<NEW static>> per kind: effect parameters · default standard · reaction rule }
  class MalfunctionSystem { <<NEW serial, Simulation, WhenTimeAdvances>> arms · fires · ends · judges }
  class Malfunctions { <<NEW static reader>> Active(world, drone, kind) — the ONE question every effect asks }
  class RemoteLinks { <<existing, grows>> Of() : link loss active ⇒ Lost }
  class DroneBatterySystem { <<existing, grows>> Drain() : fast drain ⇒ × factor }
  class RemotePilotBehavior { <<existing, grows>> DriveFor() : GPS loss drift · motor failure · gust · RTH refused without GPS }
  class FlightLogSystem { <<NEW serial>> }
  class FlightLogSegment { <<NEW unmanaged, recorded, record entity>> Drone · Start · Samples[60]: x y z · battery · link · phase }
  class FlightTally { <<NEW unmanaged, recorded, on the drone>> LinkLosses · AirborneS · TouchdownAt · BatteryAtTouchdown }
  class BatteryMarginBehavior { <<NEW measure>> }
  class LinkLossesBehavior { <<NEW measure>> }
  class LandingAccuracyBehavior { <<NEW measure>> }
  class RouteAdherenceBehavior { <<NEW measure>> }
  class ReactionTimeBehavior { <<NEW measure>> }
  class ObjectiveRules { <<existing>> Score }
  class IDebriefController { <<existing interface>> }
  class DroneDebriefController { <<NEW>> kind drone }
  class DebriefControllers { <<existing, grows>> Standard() registers drone }
  class DroneStationHudGizmo { <<existing, grows>> GPS status · banners per active kind }
  ScenarioVariants ..> MalfunctionPool : reads, strips
  ScenarioVariants ..> MalfunctionSchedule : writes the draw
  ScenarioVariants ..> VariantForms : keeps the pool
  MalfunctionSchedule --> MalfunctionKind
  MalfunctionSystem --> MalfunctionSchedule : the one writer
  MalfunctionSystem ..> MalfunctionCatalogue
  RemoteLinks ..> Malfunctions
  DroneBatterySystem ..> Malfunctions
  RemotePilotBehavior ..> Malfunctions
  DroneStationHudGizmo ..> Malfunctions
  Malfunctions ..> MalfunctionSchedule
  FlightLogSystem --> FlightLogSegment : creates
  FlightLogSystem --> FlightTally : the one writer
  BatteryMarginBehavior ..> FlightTally
  LinkLossesBehavior ..> FlightTally
  LandingAccuracyBehavior ..> FlightTally
  ReactionTimeBehavior ..> MalfunctionSchedule
  BatteryMarginBehavior ..> ObjectiveRules
  ReactionTimeBehavior ..> ObjectiveRules
  RouteAdherenceBehavior ..> ObjectiveRules
  DroneDebriefController ..|> IDebriefController
  DebriefControllers ..> DroneDebriefController : registers
  DroneDebriefController ..> FlightLogSegment
  DroneDebriefController ..> MalfunctionSchedule
  DroneDebriefController ..> FlightTally
```
*What the picture shows that prose hid: every effect goes through ONE reader (`Malfunctions.Active`) into the EXISTING writer of that state — nothing new writes
the link, the battery or the drive — and the schedule has exactly one writer after load.*

### 9.5 Who runs it — the module view

```mermaid
graph TD
  LOAD["scenario load — ScenarioParams.Prepare"] --> APPLY["ScenarioVariants.Apply<br/>(variant) draws the schedule"]
  CGF["CgfLogicPack (every brain host: the CGF node, the editor)"] -->|registers, Simulation, serial| BATT["DroneBatterySystem (grows)"]
  CGF -->|registers, Simulation, serial, NEW| MAL["MalfunctionSystem"]
  CGF -->|registers, Simulation, serial, NEW| LOG["FlightLogSystem"]
  CGF -->|the brain tick, per-entity parallel| BRAIN["BrainTick"]
  BRAIN -->|each frame, the drone| PILOT["RemotePilotBehavior (grows)"]
  PILOT --> LINK["RemoteLinks.Of (grows)"]
  BRAIN -->|each evaluation, the objective entities| MEAS["the five drone measures (NEW)"]
  MAL -.->|before the brain tick| BRAIN
  UI["the station adapter (editor / trainee station)"] -->|each frame| HUD["DroneStationHudGizmo (grows)"]
  UI -->|run ended| DEB["DebriefControllers.For('drone') → DroneDebriefController (NEW)"]
  REPLAY["replay"] -.->|NOT ticked in replay: the recorded schedule and segments play back| MAL
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class REPLAY dead
```
*What the picture shows that prose hid: the three serial systems ride the SAME pack and phase as the battery, so every host that flies a drone runs them by
construction; in replay none of them ticks (`WhenTimeAdvances`, gated on authority) — the recorded schedule and log segments are the truth the debrief and the
replay gizmo read.*

### 9.6 Sequences

```mermaid
sequenceDiagram
  participant L as load (Prepare)
  participant V as ScenarioVariants.Apply
  participant M as MalfunctionSystem (serial)
  participant P as RemotePilotBehavior (drone brain)
  participant B as DroneBatterySystem
  participant S as the station (RemoteControl)
  participant R as ReactionTimeBehavior (measure)
  L->>V: dom, variant
  V->>V: pick N rows by weight · draw delay, severity (Roll(variant, salt, drone key))
  V-->>L: MalfunctionSchedule on the drone · the pool kept in VariantForms
  loop each frame time advances
    M->>M: anchor reached? ⇒ ArmedAt · ArmedAt+Delay and in zone? ⇒ StartedAt
    P->>P: Malfunctions.Active(self, kind) ⇒ link Lost / drift / motor cap / RTH refused
    B->>B: Drain × factor while FastDrain active
    M->>S: read the command and the drone's phase
    M->>M: the kind's reaction rule met ⇒ ReactedAt, Met · duration over ⇒ EndedAt
    R->>R: Value = ReactedAt − StartedAt per row · Target = Standard
  end
```
*What the picture shows that prose hid: the draw happens ONCE at load, from the variant — at run time only the moment a row fires depends on what the trainee
does (the anchor, the zone), never on a new random number.*

| kind | effect (DR-4) | reaction rule — `ReactedAt` when … | default standard |
|---|---|---|---|
| LinkLoss | link Lost for the drawn duration (the failsafe runs as built) | the trainee re-takes control (a new command / stick input) after the link is back | ≤ 15 s after the link is back |
| GpsLoss | no position hold: the wind drifts it; RTH refused (land instead) | he commands Land, or lands, or stops the drift (horizontal speed < 1 m/s) | ≤ 60 s |
| FastDrain | the battery drains × factor | he commands RTH or Land | ≤ 20 s |
| MotorFailure | climb capped, a yaw, a slow descent | touchdown | ≤ 10 s |
| WindGust | a drift for its duration | back within 5 m of where the gust found him | ≤ 5 s after the gust ends |

### 9.7 Slices, rails and the feature scenarios *(R-4277 — the expect rows up front)*

| slice | builds | rails | feature scenarios — `checks.json` expect rows |
|---|---|---|---|
| **DT-1** | `MalfunctionPool` / `MalfunctionSchedule`, the draw in `ScenarioVariants.Apply`, `MalfunctionSystem` (arm / fire / end), the effects (DR-4) | the draw is the same for one variant and differs across variants; variant 0 = the first rows at their window start; each effect on its one writer; a steady frame allocates nothing | `dt-fault-link-loss`: the failsafe runs and the drone lands home · `dt-fault-gps-loss`: it drifts with the wind, RTH is refused · `dt-fault-fast-drain`: the battery falls faster than the base rate |
| **DT-2** | the reaction rules, `FlightLogSystem`, `FlightTally`, the five measures | each rule met / not met; a measure with no evidence scores 0 | `dt-reaction-met` / `dt-reaction-missed` (a `ScriptedStation` flies them): `ReactionTime` passes / fails |
| **DT-3** | the OSD additions (DR-8) | frame rails under `xvfb-run -a` | the existing `dv-drone-*` stay green |
| **DT-4** | the controls (DR-9): pad / transmitter keymap, calibration page, keyboard map, the input on the attempt | keymap rails; a keyboard run cannot qualify the manual rows | `dt-controls-keyboard` |
| **DT-5** | `DroneDebriefController` and the area in `training/areas.json`, the scenario ladder (§6) | `DroneDebriefTests` (the probe as `DebriefProbe`) | the six training / qualification scenarios, each with its expect rows |

⚠ Every behaviour-side rail runs under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; the measures' read of `FlightTally` / `MalfunctionSchedule` is
declared (written by serial systems only).
