<!--STATUS
state: LIVE
updated: 2026-12-04 (round 2: leans approved, mockups D1-D6)
build-state: DESIGN — round 2: the leans approved (§7), the mockups drawn (§8); the build UML (sequences, the module view) is the next step before READY-TO-BUILD
current-answer: §3 levels · §4 malfunctions in the scenario · §6 slice 1 · §7 decisions · §8 mockups
stale-below: nothing
known-rot: none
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
