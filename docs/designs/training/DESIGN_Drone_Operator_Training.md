<!--STATUS
state: LIVE
updated: 2026-12-04 (round 7: malfunction model round 4 — requests via EditRequests, the reaction judge writes MalfunctionReactions, DroneLink / DroneBattery topics for the cluster) · 2026-12-04 (round 6: malfunction model round 3 — the drone owns its malfunctions; kinds in the TKB) · 2026-12-04 (round 5: the fault model generalised → DESIGN_Malfunctions.md) · 2026-12-04 (round 4: the independent review folded, §9 replaced, §10 the injection path) · 2026-12-04 (round 3: the build design §9) · 2026-12-04 (round 2: leans approved, mockups D1-D6)
build-state: READY-TO-BUILD — round 4: §9 as reviewed (DR-0–DR-15, slices DT-0–DT-5), §10 how a malfunction is injected end to end, §12 the review folded
current-answer: ⭐ §9 the build design AS REVIEWED · ⭐ §10 the injection path · §3 levels · §6 slice 1 · §7 decisions · §8 mockups · §12 the review
stale-below: nothing
known-rot: round 6's "MalfunctionRequests inbox / MalfunctionIntake / MalfunctionEvent" and "Generic" — SUPERSEDED by DESIGN_Malfunctions.md round 4 (see the round-4 note atop §9) · §9–§10's "MalfunctionSystem … the one writer / applies / judges" — SUPERSEDED by DESIGN_Malfunctions.md round 3 (the entity writes; the intake fills an inbox; see the note atop §9) · round 4's DroneFaults / DroneFaultSystem / DroneFaultRequestEvent / FaultReaction names — SUPERSEDED by the generic DESIGN_Malfunctions.md (renamed in §9–§12) · §4's "MalfunctionSet / MalfunctionScheduler" sketch and its classDiagram — SUPERSEDED by §9 DR-1–DR-3 (triggers fire malfunctions; the variant draws them; DroneFaults on the owner) · §1's row "a per-run random seed … not found" is stale (SimRng.RunSeed exists, CE-8003; not used here — SR-101) · §4's "one seed per run … a per-run seed is a NEW input" — SUPERSEDED by §9.3 DR-1 (the run VARIANT, drawn and recorded by the load, is the seed; no new input)
related-designs:
  - ../malfunctions/DESIGN_Malfunctions.md — OWNS the GENERIC malfunction model (Malfunctions on any entity, the request, the system, the verb, the judge, the measure); this design adds the drone kinds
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


## 9. The build design — slice 1, AS REVIEWED *(round 4 — 🔒 user, `2026-12-04`: "yes, fold it in with your leans")*

⚠ Round 3's §9 (commit `e9ec7417bf`) was reviewed independently (2 blockers, 10 major findings, every one checked against code); this section replaces it.
§12 lists each finding and where it went. ⛔ Do not quote round 3.

> ⭐ **Generalised `2026-12-04`** (🔒 user: *"the component is not named droneFaults but is more generic … malfunctions can be applied to basically any device"*): the fault state, its writer, the request, the verb, the judge and the measure are the GENERIC ones of [`DESIGN_Malfunctions.md`](../malfunctions/DESIGN_Malfunctions.md) — `Malfunctions` on any entity, kinds named `drone.link-loss` …; this design keeps only the drone kinds, their effects (§10.2) and their reaction rules (§10.3). ⛔ Round 4's names `DroneFaults` / `DroneFaultSystem` / `DroneFaultRequestEvent` / `FaultReaction` are superseded.

> ⭐⭐ **Round 3 of the malfunction model (`2026-12-04`, 🔒 user: *"the device logic decides about the requests for activation or deactivation"* · *"declare what kind of malfunctions are supported by what device … TKB"*):** the DRONE ITSELF writes its `Malfunctions` (a generic default step + its own logic, in its own tick); requests reach it through the `MalfunctionRequests` inbox with a sequence number (`MalfunctionIntake`, the one writer of the inbox); the drone type declares its kinds and their numbers in the TKB descriptor `Gen.Malfunctions` ([`DESIGN_Malfunctions.md`](../malfunctions/DESIGN_Malfunctions.md) §3–§4, its example IS the drone's). ⛔ Below, "`MalfunctionSystem` … the one writer", "applies the request" and "judges" read as: the intake fills the inbox, the drone's step and logic decide and write, `MalfunctionReaction` judges from the rows; §10.3's standards are the DEFAULTS the drone type's `Gen.Malfunctions` carries.

> ⭐⭐ **Round 4 of the malfunction model (`2026-12-04`, the independent review + 🔒 user: *"make sure that the system works in multi-node cluster with brain and muscle nodes separated"*):** a request is `MalfunctionCommands.Start / End` through the existing `EditRequests` path (the `RuleCommands` twin) into the drone's one-slot `MalfunctionControl`; the verdict is in `EditOutcomeLog`. The drone's step runs in its BRAIN tick. ⭐ **The reaction is judged by the drone's own `DroneReactionJudge`** (serial, after the ticks — it may read the station's `RemoteControl` and the drone's phase) by §10.3's rules, into the generic `MalfunctionReactions` (`RowId · ReactedAt · Met`); the flight tally (natural link losses, touchdown point and battery) is its own small component beside it. ⭐ **DR-14 for the cluster:** `Malfunctions` and `MalfunctionReactions` get flat topics (the muscle's `RotorcraftModel` reads the motor failure / gust / ATTI drift there); ⭐⭐ `DroneLink` and `DroneBattery` get their FIRST topics (📌 `HrotOwnershipGroups.cs:135` "No descriptor yet") — without them the station on another node sees no link and no `Alerts`. ⭐ A split-node rail in `SplitAuthoritySpawnTests` proves it (malfunctions design §3c). The drone's kinds carry no `Expected` in its `Gen.Malfunctions` (malfunctions §4): §10.3's standards are the judge's, ⛔ not row exits.

### 9.1 INVENTORY — the seams *(grep and file reads `2026-12-04`; the graph was re-indexing — its re-check is DT-0's first step; coverage cannot be checked)*

| seam | as it is | file |
|---|---|---|
| a trigger | an objective entity: `when` = the condition language (property match on any component, spatial, numeric), `Delay`, `Cooldown`, `MaxFires`; an instructor's Fire; `do` = verbs | `TriggerBehavior.cs:103, 119, 157, 357`; SR-95 |
| a verb that acts on another entity | runs on the trigger, asks the owner in a serial follow-up: `RuleAfterPhase.Run` → a request EVENT | `Verbs/VehicleVerbs.cs:60-94` |
| a request reaching the owner | an event; the owning node's system applies it; on another node the interaction transport carries it; the replicated component is the answer, no reply | `VehicleRequests.cs` (`LightsRequestEvent` → `LightRuleSystem`), `InteractionTransport.cs` |
| the run's random choice | the run VARIANT, resolved at load by `ScenarioVariants.Apply`; ⚠ `Uses` only sees Presence / Positions / macro lists | `ScenarioVariants.cs:162-237`, `ScenarioLoadStep.cs:198` |
| the drone's brain | `RemotePilotBehavior.Pilot`: the station's `RemoteControl` → phase → `ManualDrive`; writes `DroneLink` (link + telemetry) | `RemotePilotBehavior.cs:88-140`, `DroneLink.cs` |
| the station device | reads ONLY the drone's `DroneLink` (declared tick-start read), writes ONLY its own `RemoteControl` | `DroneStationBehavior.cs:20-25` |
| the battery | ONE writer `DroneBatterySystem`, serial, before the brain tick | `DroneBattery.cs:55-81`, `CgfLogicPack.cs:343` |
| the flight model | `RotorcraftModel.Manual`: the sticks ask a VELOCITY, released ⇒ it brakes to a hover and holds; a point mass, no wind | `RotorcraftModel.cs:12-20, 116-133` |
| the station's modes | `RemoteMode` Off · Idle · Armed · Fly · Land · ReturnHome — ⛔ no attitude (ATTI) mode | `RemoteControl.cs:7-21` |
| the wind | `WeatherField.WindAt(world, point, ground)` — the one reader | `WeatherField.cs:317-322` |
| part damage | ONE writer, the hit path: a part's level = its share of the body's health lost; a catastrophic aircraft zone kills the body | `HealthApplicationSystem.cs:130-146`, `BodyPartComponents.cs:9-12` |
| the position history | the recording's `PositionTrack` | `PositionTrack.cs:8-21` (CE-4059) |
| a generic measure | `Sample` over a registered input (`timeAbove`, `lowerIsBetter`) | `Measures.cs:257-313` |
| hardware input | ⛔ no production gamepad / joystick read; the device axes already map Mode 2 | `KeymapReader.cs:235`, `EmbodiedKeys.cs:248-252` |

### 9.2 Decisions *(each REPLACES round 3's)*

| # | decision | why |
|---|---|---|
| DR-0 | ⭐⭐ **DT-0 first — the flight model gains an ATTI (attitude) mode and WIND.** POS (today's): the sticks ask a velocity, the hold cancels the wind. ATTI: the sticks ask a tilt (an acceleration), no position hold, the wind carries it. `RemoteControl` gains the station's stabilise switch (POS / ATTI); the pilot passes it to `ManualDrive` (a flags byte); GPS loss FORCES ATTI | the review's blocker: level 2, the keyboard cap and GPS loss have nothing to bind to; wind never acted. ⚠ `ManualDrive` and the rotorcraft model are the flight / motion lane's (cross-lane, a wire field) |
| DR-1 | ⭐⭐ **a malfunction is FIRED BY A TRIGGER** — one trigger entity per possible malfunction: `when` = its anchor (the drone airborne: `DroneLink.Phase`; past a waypoint: a spatial zone), `delay`, `do: Malfunction {target, kind, severity, duration}`. The instructor's Fire on the same trigger = the live inject | triggers already ARE when + delay + fire (round 3's `MalfunctionSystem` duplicated them); SR-101 ③ already planned a drawn delay |
| DR-2 | ⭐⭐ **the variant draws WHICH and WHEN at load — two generic variant constructs**: `"Pick": {"group": "faults", "count": 2, "weight": 1}` on any entity (exactly N of a group stay) and `{"$between": [a, b]}` for any number in an entity's JSON (a delay, a severity, a duration). Variant 0 = the first N, the lower bounds. `Uses`, `VariantForms` and `PresetInPlace` learn both, through ONE shared draw | generic (useful for every scenario), one mechanism; fixes the blocker (a scenario whose only variant content is the faults was never prepared) |
| DR-3 | ⭐⭐ **the verb ASKS the drone's owner** — `Malfunction` → `RuleAfterPhase` → `MalfunctionEvent {Drone, Kind, Severity, Duration, Source}` → the interaction transport → **`MalfunctionSystem`** on the node that owns the drone's brain group (serial, Simulation, before the brain tick, registered by the CGF pack beside `DroneBatterySystem`, gated on authority) → **`Malfunctions`** (unmanaged, replicated brain group, recorded, `NoScenario`, 8 rows) | the lights / hatch pattern: one owner, one writer, the replicated component is the answer |
| DR-4 | ⭐⭐ **the effects stay in their one writers**, each asking `Malfunctions.Active(self, kind)` on ITS OWN entity (§10) | no second writer of the link, battery, drive or motion |
| DR-5 | ⭐ **the station learns it from TELEMETRY only** — the pilot adds `GpsSats` and an `Alerts` bit set (GPS · MOTOR · WIND · BATTERY) to `DroneLink`; the station and its OSD read `DroneLink` as today. Link lost ⇒ the telemetry freezes and LINK LOST shows | D-106: the station shows what the airframe reports — a real station cannot see a fault the radio does not tell it |
| DR-6 | ⭐ **motor failure is a fault row, not `PartDamage`** | `PartDamage`'s one writer is the hit path (a level = health lost; a catastrophic aircraft zone kills the body) — a motor failure costs no health and must not kill. Folded into body parts if that design grows a no-damage system fault |
| DR-7 | **`MalfunctionSystem` also JUDGES** each row's reaction (rules §10.3) and keeps the flight tally (natural link losses, touchdown point and battery) | serial, so it may read the station's `RemoteControl` and the drone's phase; one owner of the evidence |
| DR-8 | **measures**: `MalfunctionReaction` (Value = the share of faults handled to standard; the rows keep the detail) · `LinkLosses` (natural only; 0 is the best) · `LandingAccuracy` (the tally) · route adherence and battery margin = the generic **`Sample`** over two new inputs (`OffRouteMetres`, `BatteryLeft`); battery margin is "n/a" in a run that had a fast drain | the review: `ReactionTime` is taken, one Value per objective, reuse `Sample`, never penalise the exercise's own fault |
| DR-9 | **the flight path is the recording's `PositionTrack`**; no flight-log entities | reuse |
| DR-10 | **the debrief** `DroneDebriefController` (kind `drone`): the drone is the trainee man's station's `ControlledEntities` slot 0; it reads `Malfunctions` (replicated to the station) and the run's `PositionTrack` | `DebriefRun` names the man, not the drone |
| DR-11 | **route and waypoints = the existing zones** in order (`ReachArea`); the ROUTE chip, the waypoint marker, the corridor and the "past waypoint n" anchor all read them | the review: §9 had no route concept. ⏳ re-checked in DT-5 against any route marker the graph finds |
| DR-12 | **"Repeat — same"**: the station passes `$variant` on its load (today it passes none, `TrainingFlow.cs:400`) and the attempt records it; on the episode path the draw is salted by the course's stable key, not the instance GUID. **Q-2** is enforced by the training PLAN (a qualification is offered only when the trainee's attempts met each fault kind it enables), not at load. A new variant also re-rolls the world's other choices — accepted as more variety | the load cannot see the trainee's history |
| DR-13 | **hardware**: DT-4 builds the gamepad / joystick read (`IInputProvider` grows, SD-S2's plan); a transmitter in USB-joystick mode is proved on real hardware (the Windows session) before it is claimed; the attempt records `Input` | the review: no production pad read exists |
| DR-14 | **cluster**: component ids, `HrotSharedComponentRegistry`, the brain ownership group, DDS descriptors for `Malfunctions` and the `DroneLink` additions, an interaction-transport kind for the request | otherwise `HasAuthority` gating and the station's view do not work |
| DR-15 | **replay**: nothing re-fires — the systems are disabled in replay by the replay handler (`TogglableSimulationGroup.Enabled`, not their tick mode); the recorded `Malfunctions` plays back | the review corrected round 3's reason |

### 9.3 Classes

```mermaid
classDiagram
  class ScenarioVariants { <<existing, grows>> Apply · Uses : + Pick groups · + $between values }
  class VariantForms { <<existing, grows>> the authored Pick / $between kept for save }
  class PresetInPlace { <<existing, grows>> the Preview's writer — the SAME draw }
  class TriggerBehavior { <<existing>> when · Delay · Fire (the instructor's inject) }
  class MalfunctionVerb { <<NEW verb>> Malfunction target kind severity duration }
  class RuleAfterPhase { <<existing>> the serial follow-up }
  class MalfunctionEvent { <<NEW event>> Drone · Kind · Severity · Duration · Source · IsRemote }
  class InteractionTransport { <<existing, grows>> + kind MalfunctionRequest }
  class MalfunctionSystem { <<NEW serial, Simulation, before the brain tick, gated on authority>> apply · end · judge · tally }
  class Malfunctions { <<NEW unmanaged, replicated brain group, recorded, NoScenario>> Rows[8] Kind Severity StartedAt EndsAt ReactedAt Met · NaturalLinkLosses · TouchdownAt · TouchdownBattery }
  class MalfunctionKind { <<NEW, generic>> drone.link-loss · drone.gps-loss · drone.fast-drain · drone.motor-failure · drone.wind-gust }
  class RemoteLinks { <<existing, grows>> Of : LinkLoss ⇒ Lost }
  class DroneBatterySystem { <<existing, grows>> Drain × factor under FastDrain }
  class RemotePilotBehavior { <<existing, grows>> GPS loss ⇒ ATTI forced, RTH and the failsafe return refused · telemetry GpsSats Alerts }
  class DroneLink { <<existing, grows>> + GpsSats · Alerts }
  class ManualDrive { <<existing, grows>> + Flags (ATTI) }
  class RotorcraftModel { <<existing, grows DT-0>> ATTI tilt · wind · motor-failure limits · gust }
  class WeatherField { <<existing>> WindAt }
  class RemoteControl { <<existing, grows DT-0>> + Stabilise (POS / ATTI) }
  class DroneStationBehavior { <<existing>> reads DroneLink only }
  class DroneStationHudGizmo { <<existing, grows>> GPS · the alert banners from DroneLink }
  class MalfunctionReaction { <<NEW measure>> }
  class LinkLossesBehavior { <<NEW measure>> }
  class LandingAccuracyBehavior { <<NEW measure>> }
  class SampleBehavior { <<existing measure>> + inputs OffRouteMetres · BatteryLeft }
  class DroneDebriefController { <<NEW>> kind drone }
  class PositionTrack { <<existing, the recording>> }
  TriggerBehavior ..> MalfunctionVerb : do
  MalfunctionVerb ..> RuleAfterPhase
  RuleAfterPhase ..> MalfunctionEvent : publishes
  InteractionTransport ..> MalfunctionEvent : carries to the owner
  MalfunctionSystem ..> MalfunctionEvent : consumes
  MalfunctionSystem --> Malfunctions : the one writer
  Malfunctions --> MalfunctionKind
  RemoteLinks ..> Malfunctions : self
  DroneBatterySystem ..> Malfunctions : self
  RemotePilotBehavior ..> Malfunctions : self
  RotorcraftModel ..> Malfunctions : self (muscle, replicated)
  RotorcraftModel ..> WeatherField
  RotorcraftModel ..> ManualDrive
  RemotePilotBehavior --> ManualDrive
  RemotePilotBehavior --> DroneLink : the one writer
  RemotePilotBehavior ..> RemoteControl : the station's command
  DroneStationBehavior ..> DroneLink
  DroneStationHudGizmo ..> DroneLink
  MalfunctionReaction ..> Malfunctions
  LinkLossesBehavior ..> Malfunctions
  LandingAccuracyBehavior ..> Malfunctions
  DroneDebriefController ..> Malfunctions
  DroneDebriefController ..> PositionTrack
  ScenarioVariants ..> VariantForms
  PresetInPlace ..> ScenarioVariants : the same draw
```
*What the picture shows that prose hid: a fault enters through ONE door (the request event to the owner) and leaves through the EXISTING writers; the station's
side never touches `Malfunctions` — it sees only what the drone's telemetry says, exactly as a real ground station.*

### 9.4 Who runs it — the module view

```mermaid
graph TD
  LOAD["scenario load — ScenarioParams.Prepare"] --> APPLY["ScenarioVariants.Apply: Pick groups, $between values"]
  CGF["CgfLogicPack — every brain host (the CGF node, the editor)"] -->|registers, serial, before the brain tick| FAULTS["MalfunctionSystem (NEW)"]
  CGF -->|registers, serial| BATT["DroneBatterySystem (grows)"]
  CGF -->|the brain tick, per-entity parallel| BRAIN["BrainTick"]
  BRAIN -->|the trigger entities| TRIG["TriggerBehavior → Malfunction verb"]
  TRIG -->|RuleAfterPhase follow-up| REQ["MalfunctionEvent"]
  INSTR["instructor screen — Fire"] --> TRIG
  REQ -->|same node| FAULTS
  REQ -->|another node: interaction transport| FAULTS
  BRAIN -->|the drone| PILOT["RemotePilotBehavior (grows)"]
  BRAIN -->|the station device| STATION["DroneStationBehavior"]
  BRAIN -->|the objective entities| MEAS["MalfunctionReaction · LinkLosses · LandingAccuracy · Sample"]
  MUSCLE["the muscle node — motion"] -->|each frame| ROTOR["RotorcraftModel (grows DT-0)"]
  UI["the station adapter"] -->|each frame| HUD["DroneStationHudGizmo (grows)"]
  UI -->|run ended| DEB["DroneDebriefController (NEW)"]
  REPLAY["replay — the replay handler disables the simulation group"] -.->|nothing re-fires; Malfunctions plays back| FAULTS
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class REPLAY dead
```
*What the picture shows that prose hid: the fault system rides the SAME pack, phase and ownership gate as the battery, so every host that flies a drone runs it
by construction; the request reaches it from a trigger on ANY node, and in replay it is switched off with the rest of the simulation group.*

### 9.5 Slices — rails and feature scenarios *(R-4277: the expect rows up front)*

| slice | builds | rails | feature scenarios — `checks.json` expect rows |
|---|---|---|---|
| **DT-0** | the graph re-check of §9.1 · ATTI + `Stabilise` + `ManualDrive.Flags` · wind in the rotorcraft (POS holds against it, ATTI drifts) | POS holds within 1 m in a 6 m/s wind; ATTI drifts downwind; a steady frame allocates nothing | `dt-atti-wind`: ATTI drifts > 20 m in 30 s at 6 m/s · `dt-pos-wind`: POS stays within 2 m |
| **DT-1** | `Pick` + `$between` (Apply, Uses, VariantForms, PresetInPlace — one draw) · the `Malfunction` verb · the request event + transport kind · `MalfunctionSystem` apply / end · `Malfunctions` · the effects (§10) · telemetry `GpsSats` / `Alerts` | the draw: one variant = one draw, variant 0 = first N at lower bounds, a scenario with ONLY faults is prepared; the request crosses nodes; each effect on its one writer; parallel checks on | `dt-fault-link-loss` (the failsafe lands it home) · `dt-fault-gps-loss` (ATTI forced, drifts, RTH refused) · `dt-fault-fast-drain` (drains faster) · `dt-fault-motor` (descends, limited control) · `dt-fault-gust` (pushed off, recovers in POS) · `dt-fault-instructor` (a Fire injects the same) |
| **DT-2** | the judging (§10.3) · the tally · `MalfunctionReaction`, `LinkLosses`, `LandingAccuracy` · the `OffRouteMetres` / `BatteryLeft` inputs for `Sample` | each rule met / missed; natural link losses only | `dt-reaction-met` / `dt-reaction-missed` (a `ScriptedStation` flies them) |
| **DT-3** | the OSD additions from telemetry (D2 / D6) | frame rails under `xvfb-run -a` | the `dv-drone-*` stay green |
| **DT-4** | the pad / joystick read, the transmitter mapping, calibration, the keyboard map, `Input` on the attempt | keymap rails; a keyboard run cannot qualify ATTI rows | `dt-controls-keyboard` |
| **DT-5** | `DroneDebriefController`, the area (levels 0–2 — ⚠ `areas.json` starts at 1: level 0 is a guided run with no level), the route = zones, `$variant` on the station's load and the stable salt, Q-2 in the plan, the six training / qualification scenarios | `DroneDebriefTests` | each scenario's expect rows |

`TargetInView` moves to slice 2 with observation (it needs the camera's frustum against the target, which slice 1 does not build).

## 10. How a malfunction is injected into the device logic — end to end *(🔒 user, `2026-12-04`: "focus on the technical side of how the malfunctions will be injected into the device logic. And explain how it will work.")*

### 10.1 The path

```mermaid
sequenceDiagram
  participant L as load (Apply)
  participant T as trigger (brain tick)
  participant F as RuleAfterPhase (serial)
  participant X as interaction transport
  participant S as MalfunctionSystem (owner node, serial)
  participant P as RemotePilotBehavior (drone brain)
  participant M as RotorcraftModel (muscle)
  participant G as ground station device + OSD
  participant J as MalfunctionReaction measure
  L->>L: Pick 2 of the "faults" triggers · $between → delay 47 s, duration 18 s
  T->>T: when: the drone is airborne (DroneLink.Phase) → wait 47 s → fire
  T->>F: Malfunction {drone, LinkLoss, 18 s}
  F->>X: MalfunctionEvent (another node owns the drone)
  X->>S: the event on the owner node
  S->>S: a free row ⇐ LinkLoss, StartedAt = now, EndsAt = now + 18 s
  P->>P: RemoteLinks.Of(self): LinkLoss active ⇒ Lost
  P->>P: the EXISTING failsafe: hover 5 s, then return home
  P->>M: ManualDrive (the failsafe's drive)
  P-->>G: DroneLink: Lost (telemetry frozen)
  G->>G: LINK LOST · FAILSAFE — as on a real station
  S->>S: now ≥ EndsAt ⇒ the row ends · link back
  G->>P: the trainee presses FLY (a new RemoteControl.Seq)
  S->>S: the rule: a new mode command after the link is back ⇒ ReactedAt, Met (9 s ≤ 15 s)
  J->>J: Value = faults met ÷ faults fired
```
*What the picture shows that prose hid: the malfunction never touches the station or the HUD directly — it changes ONE thing on the drone (`Malfunctions`), the
drone's existing logic reacts as the real airframe would, and the station learns it only through the drone's telemetry. Every arrow but two (the request event
and `Malfunctions`) already exists.*

### 10.2 What each kind changes, and where

| kind | the ONE place it acts (on the drone itself) | what the drone then does (existing logic) | what the station sees (telemetry) |
|---|---|---|---|
| **LinkLoss** | `RemoteLinks.Of`: `Lost = 1` while active | the built failsafe (hover, return home, land) | LINK LOST, FAILSAFE, the picture frozen |
| **GpsLoss** | `RemotePilotBehavior`: forces ATTI in `ManualDrive.Flags`; refuses RTH and the failsafe's return (a failsafe lands where it is) | DT-0's ATTI: no hold, the wind carries it | `GpsSats 0` ⇒ NO GPS, the GPS LOST — ATTI banner, the drift cue |
| **FastDrain** | `DroneBatterySystem.Drain`: × severity (e.g. 4×) | the battery falls; at 0 down where it is (built) | the battery %, BATTERY LOW (built) |
| **MotorFailure** | `RotorcraftModel`: climb capped below hover (it sinks), a yaw drift, the top speed cut | the trainee must put it down | `Alerts.Motor` ⇒ MOTOR FAILURE |
| **WindGust** | `RotorcraftModel`: a gust vector added to `WindAt` for its duration | POS fights it (a short excursion); ATTI is carried | `Alerts.Wind` ⇒ WIND n m/s |

### 10.3 How the reaction is judged *(round 4: `DroneReactionJudge`, serial after the ticks — it may read the station and the drone; writes `MalfunctionReactions`)*

| kind | `ReactedAt` when … | default standard |
|---|---|---|
| LinkLoss | the station sends a NEW mode command after the link is back (`RemoteControl.Seq` changes) — sticks alone do not end a failsafe return | ≤ 15 s after the link is back |
| GpsLoss | he commands LAND, or the drone touches down | ≤ 60 s |
| FastDrain | he commands RTH or LAND | ≤ 20 s |
| MotorFailure | touchdown, not inside an authored no-land zone | ≤ 10 s |
| WindGust | back within 5 m of where the gust found him, after it ends | ≤ 5 s |

### 10.4 The rules it keeps

| | |
|---|---|
| ⭐ parallel | the effects read `Malfunctions` on THEIR OWN entity; ⭐ round 4: the drone writes it in its own brain tick ⇒ the measures and the station read it as a DECLARED tick-start read (`BrainReads.cs`), never a stable read |
| ⭐ determinism | WHICH faults and their numbers are fixed at load by the variant; at run time only WHEN a trigger's `when` holds depends on the trainee — no new random number |
| ⭐ recording | `Malfunctions` is recorded; replay plays it back, nothing re-fires |
| ⭐ no exercise tells | nothing on the station marks a fault as injected; the instructor's live Fire goes through the same trigger, so it looks the same |
| ⭐ hot path | 8 fixed rows, a bit test per effect; a steady frame allocates nothing |

## 11. Back-links

The FPV drone, scenario-rules and marksmanship designs now link here (`related-designs`).

## 12. The independent review, folded *(round 4, `2026-12-04`)*

| # | finding | resolution |
|---|---|---|
| 1 | BLOCKER: `Uses` never prepares a scenario whose only variant content is the faults | DR-2: `Uses` / `VariantForms` / `PresetInPlace` learn `Pick` and `$between` through one draw; a rail on exactly that scenario (DT-1) |
| 2 | BLOCKER: no ATTI mode; levels, the keyboard cap and GPS loss have nothing to bind to | DR-0, DT-0 |
| 3 | wind never acts on the drone | DR-0 (wind in the rotorcraft) |
| 4 | the link-loss rule contradicts the built failsafe; RTH without GPS | §10.3 (a new mode command); DR-4 GpsLoss refuses the failsafe return too |
| 5 | `ReactionTime` is taken; one Value per objective | DR-8 `MalfunctionReaction` |
| 6 | the scheduler duplicates triggers | DR-1 |
| 7 | duplicates: `Sample`, `PositionTrack`, `PartDamage` | DR-8, DR-9 reuse; DR-6 states why `PartDamage` does not fit |
| 8 | no route concept | DR-11 |
| 9 | Repeat-same, Q-1, Q-2 not buildable | DR-12 |
| 10 | cluster wiring | DR-14 |
| 11 | no hardware input | DR-13 |
| 12 | scoring penalises the exercise's own faults | DR-8 |
| minor | replay reason · wind citation · §1 seed row · `TargetInView` · D5 wording · GPS wording · motor-failure judge · `^param` before `Apply` · `Entity` in a fixed buffer · `areas.json` level 0 · the drone in the debrief · back-links | DR-15 · §9.1 · known-rot · §9.5 · mockup · §10.2 · §10.3 · ⏳ DT-1 (bind order measured there) · rows hold a `kind` / numbers only, no entity · §9.5 DT-5 · DR-10 · §11 |
