<!--STATUS
state: LIVE
updated: 2026-12-05 (§9.7 DT-3 the OSD route chip and waypoint marker, BUILT, CE-2513) · 2026-12-05 (round 21: §9.2c ①–④ AS BUILT — the replica at check-in DC-16, ControlEntity clear explicit, the route scaled to the flight, the 6 s link window, macros/evaluation/drone deleted) · 2026-12-04 (round 20: §9.2c independent review folded — verb Running until Applied, holder = the rule's subject, kit at the site, kit destroyed at StopEpisode + dead-slot clear, one-node dependency, onDeath fail, measures name the kit drone) · 2026-12-04 (round 19: §9.2c the drone course — kit macro per trainee (mode B), check-in pick (mode A), the ControlEntity verb, RouteAdherence on a RoutePlan entity; DESIGN, awaiting approval) · 2026-12-04 (round 18: CE-2512 DT-2 as built §9.2b — the measures, OperatedDrones, Sample min + n/a, the drone evaluation macro; route adherence OPEN) · 2026-12-04 (round 17: CE-2510 MF-4 as built §13.12 — the judge in the pilot tick, MalfunctionReactions 40 B rows + dtMalfunctionReactions 262, the measure on the man, MalfunctionCards) · 2026-12-04 (round 16: CE-2509 MF-3 as built §13.11 — the five drone kinds, AirframeCondition dtAirframeCondition 261, the OSD's GPS status and banner slot) · 2026-12-04 (round 15: CE-2508 DR-0 as built §9.2a — ATTI, wind, the AirframeCondition seam; CE-2516 the split under load §13.5a) · 2026-12-04 (round 14: CE-2502 as built — FlightState.Airborne travels instead of a new FlightContact) · 2026-12-04 (round 13: merged coordinator's handoff — the eight topics allocated in its reservation 256…263; the current FlightLog sealed at touchdown / exercise end instead of its own topic) · 2026-12-04 (round 12: §9.6 the flight history as sealed SEGMENT RECORDS — unlimited, full resolution, user) · 2026-12-04 (round 11: measured the two open steps — the bars draw over the device view; the drone keeps its own FlightLog, §9.6) · 2026-12-04 (round 10: the RECONCILIATION — §9 rewritten as one current build design on malfunction round 4 + §13 + marksmanship §26; §4 / §6 / §8 / §10.1 aligned; DT-1…DT-5 tracked CE-2511…CE-2515) · 2026-12-04 (round 9: §13.10 adapted to backend's split rule — AirframeCondition, FlightContact, CE-2502) · 2026-12-04 (round 8: §13 — MF-3 / MF-4, the drone's malfunctions and their judge on malfunction round 4) · 2026-12-04 (round 7: malfunction model round 4 — requests via EditRequests, the reaction judge writes MalfunctionReactions, DroneLink / DroneBattery topics for the cluster) · 2026-12-04 (round 6: malfunction model round 3 — the drone owns its malfunctions; kinds in the TKB) · 2026-12-04 (round 5: the fault model generalised → DESIGN_Malfunctions.md) · 2026-12-04 (round 4: the independent review folded, §9 replaced, §10 the injection path) · 2026-12-04 (round 3: the build design §9) · 2026-12-04 (round 2: leans approved, mockups D1-D6)
build-state: READY-TO-BUILD — §9 (round 10) the whole slice, tracked: DT-0a CE-2508 · DT-0b CE-2502 · DT-1 CE-2511 · MF-3 CE-2509 · MF-4 CE-2510 · DT-2 CE-2512 · DT-3 CE-2513 · DT-4 CE-2514 · DT-5 CE-2515 (the generic MF-1/2/5: CE-2503…2507)
current-answer: ⭐ §9 the build design (round 10, reconciled) · §13 the malfunction detail (MF-3 / MF-4, §13.10 the split rule, §13.11 MF-3 as built, §13.12 MF-4 as built) · §10.2 / §10.3 the effects and the reaction rules · §3 levels · §7 decisions · §8 mockups
stale-below: nothing
known-rot: none in the live sections — round 4's §9 (DR-3 event + MalfunctionSystem, DR-7 serial judge, DR-14, the episode salt) is REPLACED (git a7336fd761); round 1's §4 sketch names (MalfunctionSet, MalfunctionScheduler, RunSeed, DroneFaults) are superseded by §4's current diagram; §12 records round 4's review as history
related-designs:
  - DESIGN_Fire_Control_Training.md — the fire-control operator area; its debrief copies D3's map-plus-timeline layout
  - ../malfunctions/DESIGN_Malfunctions.md — OWNS the GENERIC malfunction model (Malfunctions on any entity, the request, the system, the verb, the judge, the measure); this design adds the drone kinds
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS trainees, skill areas, levels, training vs qualification runs, proficiency, stations, the debrief frame; this adds the DRONE areas into it
  - DESIGN_Marksmanship_Training.md — the worked template this copies (areas, levels, scenario ladder, measures, debrief)
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the drone ground station device (§3.13c SD-S2: modes, link, battery, failsafe, gamepad input) and the pairing (D-147; D-147a = §9.2c's run-time write)
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone's simulation (rotor model, battery, jamming)
  - ../../DESIGN_Scenario_Rules.md — OWNS triggers, objectives, measures and run variants (SR-101) the malfunctions are built on
  - DESIGN_Training_Data_And_Rules.md — OWNS the attempt record: EpisodeRunStamp (§17.2) carries this design's draw (Variant, DrawSeed — §9.9)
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

## 4. Malfunctions in the scenario — variable, self-training *(the user's requirement; the shape reconciled `2026-12-04`, round 10)*

```mermaid
classDiagram
  class FaultTrigger { <<a scenario trigger, one per possible malfunction>> when (airborne / past a waypoint) · Delay · do Malfunction }
  class PickGroup { <<variant construct, DT-1>> "faults": count N, weight }
  class Between { <<variant construct, DT-1>> any number drawn in [a, b] }
  class RunVariant { <<EXISTING>> drawn at load, recorded on the attempt (DT-5) }
  class Malfunctions { <<generic, on the drone>> rows: kind · when · how it ended }
  class MalfunctionReactions { <<generic>> the trainee's reaction per row }
  FaultTrigger ..> PickGroup : member of
  FaultTrigger ..> Between : delay / severity / duration
  RunVariant ..> PickGroup : draws which
  RunVariant ..> Between : draws the numbers
  FaultTrigger ..> Malfunctions : starts a row (the generic request)
  MalfunctionReactions ..> Malfunctions : judged per row
```
*What the picture shows that prose hid: a malfunction is scenario CONTENT — a trigger the run's variant keeps or drops and times — so a replay and the debrief show
exactly what happened, and no instructor is needed. ⛔ SUPERSEDED (round 1's sketch): `MalfunctionSet` / `MalfunctionScheduler` / `RunSeed` / `DroneFaults`.*

| part | the rule |
|---|---|
| **pool and pick** | the scenario lists the faults that may happen (each enabled or not, with a weight); each run picks N of them |
| **variable timing and place** | `When` is a window (e.g. 60–180 s after take-off, or during a flight phase such as "on the route", "over the far waypoint"); `Where` is optional (inside a zone, beyond a distance from home). The exact moment and place are drawn inside the window |
| **severity** | per kind: e.g. link loss for 5–30 s or for good; GPS degraded or lost; battery dropping by X % |
| **one variant per run** | drawn at load, recorded on the attempt, shown in the debrief; "Repeat — same" loads the same variant (DR-12) |
| **expected reaction** | each kind's standard (§10.3) is judged by the drone's own judge (§13.4) from the fault's start; `MalfunctionReaction` scores it |
| **instructor** | Fire on the same trigger, or the Malfunctions tab in Details (malfunctions MF-5) — one request path |

⭐ The run VARIANT is the randomness (SR-101) — no new seed input.

## 5. Controls

| input | mapping |
|---|---|
| RC transmitter (USB joystick mode — standard for simulator use) | Mode 2 by default (left stick throttle / yaw, right stick pitch / roll), Mode 1 selectable; switches = flight mode, return home, arm; a calibration screen |
| gamepad | the same stick layout |
| keyboard and mouse (simplified adapter) | WASD = pitch / roll, arrows or Q/E + R/F = yaw / climb; number keys = modes; the mouse moves the camera gimbal and clicks HUD buttons; assisted modes only (§3) |

⭐ **CE-4851 AS BUILT** (`2026-12-08`, ui; §8 D3, DR-10, §9.5, §9.6): the drone debrief page, whole. `DroneDebriefController` (kind `drone`, in `DebriefControllers.Standard`; `Hrot.Presentation/Panels/Training/Debrief/`) draws, under the station's shared T6 frame, ① a header (malfunctions handled · the RUN LINE: `run variant N` or `no random variant`, `· input keyboard`, `· does not count: <Uncounted>` — from `DebriefRun.Attempt`, which the flow fills from the attempt's draft, `TrainingFlow.AttemptNote`; the Uncounted rule is `TrainingService.UncountedFor`, one place), ② the INDICATOR TABLE (`DebriefIndicators.Read`, x16, 21 px rows), ③ YOUR FLIGHT — the MAP (288×110 at x344): the route corridor (10 m, the kit's own `RouteAdherence` value) and waypoints, the flown path, home, the landing circle with its error (the `land` indicator's text), a numbered marker at each point carrying `EvMalfunctionStart` in the card's colour; ④ the BATTERY / LINK CURVES (58 high, full width): battery % and link % over the flight, a band per malfunction (its start → end events), a tick where each reaction landed (`MalfunctionCard.ReactedAt`); ⑤ one `MalfunctionCards` card per malfunction (missed first, camera = the one `TakeReplay`). **ONE flight-history reader:** `FlightLogs.History(world, droneNetId, drone, into)` (`Fdp.Toolkits/Motion/FlightLog.cs`): the sealed `FlightSegment`s by `Index` (a wire copy counts, a duplicate index once, a gap left), then the live `FlightLog` tail; the editor's `CombatReport.FlightRows` reads its points through it. **ONE route rule:** `DroneRoutes.OfDevice` / `.Of(man)` (`Hrot.Core/Components/Map/DroneRoutes.cs`) — the device's `ControlledEntities` slot 1 holding a `RoutePlan`; `DroneStationBehavior.RouteOf` calls it (cross-lane edit, behaviors' file). The map and curves are built ONCE in `Begin` and again only when the drone's log moved (`FlightLog.Segment/Count/Sealed`, three fields compared per Draw); 0 B per steady Draw (rail). Without records the slots show "flight history: not recorded yet". **The episode path opens the debrief:** `StationSession` begins the SAME controller when `TrainingFlow.EpisodeDebrief` turns non-null (the flow stays `OnSite`, §43 OS-6: no blocking state) with the episode's man, `SimStart` and id on the HOST's training block, and drops it when the view clears; `TrainingStationCore.StationOf(n)` gives every seat the adapter, so `flow(n).debrief.*` reads any seat. Cues: `flow(n).debrief.malfunctions`, `.malfunction(i).number|kind|verdict|reacted|seconds|title`, `.pathPoints`, `.runLine`. Scenario `dt-debrief` (plan step DR-EMERG-T, the emergency course on its host) passes in the editor and on the split cluster. ⚠ **SUPERSEDED (part 1's findings):** "a flow-run drone does not lift" was a WRONG PATH (a scenario step + a director-started episode), not a product defect — the step's run must name the EPISODE course and its HOST; the rack is ticked by a UI click. The self-episode run KEEPS its kit to the debrief (the flow stops the episode with `Keep`), so DR-10's "reads the LIVE drone" holds.

## 6. Slice 1 — multirotor, with malfunctions *(proposed)*

1. A drone skill area in `training/areas.json`: levels 0–2 (level 3 in slice 2).
2. Measures (subject = the man): `MalfunctionReaction`, `LinkLosses`, `LandingAccuracy`, route adherence and battery margin via `Sample` (DR-8); `TargetInView` → slice 2.
3. Malfunctions: `drone.link-loss` · `drone.gps-loss` · `drone.fast-drain` · `drone.motor-failure` · `drone.wind-gust` (§13), drawn by the run variant (§4).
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
| **D1** the run | the indicator bars (⚠ drawn in the right column; the BUILT bars are top-left, `PlayerHudLayer.cs:238` — D1 follows the as-built in DT-3) · the next waypoint in the picture · the ROUTE chip (ON / OFF ROUTE n m) | the ground station's OSD, devices-hud-drone.svg 12–15 |
| **D2** a malfunction | GPS status (GPS n / NO GPS) · GPS LOST — ATTI banner · ATTI mode chip · the drift cue — no exercise marking, no countdown | the OSD |
| **D3** the debrief | verdict · attempt, level, run variant · indicator table · the flight on a schematic map (corridor, path, landing error, numbered malfunctions) · battery and link over time with malfunction bands and reaction ticks · a card per malfunction (when, where, standard, what you did, replay at that moment) · Repeat new faults / Repeat same / Watch replay / Next | the station's top bar |
| **D4** controls | input choice and state · stick mode · both sticks live · switch assignments · Calibrate · the keyboard-and-mouse map · the level-cap notice | the station's top bar |
| **D5** the editor | the scenario's Malfunctions section: pick N, the variant, Preview; per row enabled · kind · weight · when · where · severity · standard | the Details window |
| **D6** the catalogue | per kind: the OSD cue, the simulated effect, the default standard reaction, what is measured | — |

⭐ **OSD additions the malfunctions need** (they belong to the ground station, `DESIGN_Simulated_Devices.md` §3.13c, as well): the GPS status, the GPS LOST banner and
the ATTI mode with its drift cue, a MOTOR FAILURE warning, a WIND warning. Link loss and low battery exist (devices-hud-drone.svg 13, 14).

⭐ **Nothing on the HUD tells the trainee a malfunction is an exercise or how long he has** — the reaction is measured silently and shown only in the debrief.


## 9. The build design — slice 1, RECONCILED *(round 10, `2026-12-04` — 🔒 user: "Do the reconciliation pass. We need the design to be up to date")*

⭐ **One build design, current.** It reconciles round 4's §9 (reviewed) with malfunction round 4 ([`DESIGN_Malfunctions.md`](../malfunctions/DESIGN_Malfunctions.md)),
§13 (MF-3 / MF-4) and backend's split rule (marksmanship §26: training logic on the brain, the muscle reports physical facts). ⛔ Round 4's §9 text is in git
(`a7336fd761`) — do not quote it. §13 holds the malfunction detail; this section holds the whole slice and points there.

### 9.1 INVENTORY — the seams *(file reads + two read-only sweeps + graph, `2026-12-04`; the drone / training graph queries are listed in §13.1; coverage cannot be checked — no `check_index_coverage` in the CLI)*

| seam | as it is | file |
|---|---|---|
| a trigger | an objective entity: `when` (property match on any component, spatial, numeric), `Delay`, `Cooldown`, `MaxFires`; an instructor's Fire; `do` = verbs | `TriggerBehavior.cs:103, 119, 157, 357`; SR-95 |
| asking an entity at run time | `EditRequests` → the owner node; verdict in `EditOutcomeLog` (`RuleCommands`) — ⭐ the malfunction request rides it (`MalfunctionCommands`) | `RuleCommands.cs:9-41` |
| the run's random choice | the run VARIANT, resolved at load by `ScenarioVariants.Apply`; ⚠ `Uses` sees only Presence / Positions / macro lists | `ScenarioVariants.cs:162-237`, `ScenarioLoadStep.cs:198` |
| the training load | `LiveLoadIntent(_scenarioPath, startPaused:false)` — ⛔ no variant passed; `AttemptRecord` has no variant field | `TrainingFlow.cs:399`, `Records.cs:41-78` |
| the drone's brain | `RemotePilotBehavior.Pilot` (parallel brain phase) — §13.1 | `RemotePilotBehavior.cs:79-252` |
| the station device + its OSD | reads ONLY the drone's `DroneLink`; writes ONLY its own `RemoteControl`; ONE OSD banner slot | `DroneStationBehavior.cs:20-195`, `DroneStationHudGizmo.cs:123-361` |
| the battery | `DroneBatterySystem` — serial, before the brain tick, authority-gated | `DroneBattery.cs:244-270` |
| the motion | `AirMotionSystem` → `RotorcraftModel` on the MUSCLE; no wind, no ATTI | `AirMotionSystem.cs:19-72`, `RotorcraftModel.cs:116-158` |
| ⛔ the split today | `RemoteControl` / `DroneLink` / `DroneBattery` have no topic; the brain reads the muscle's never-sent `FlightState` | **`CE-2502`**, §13.5, §13.10 |
| measures | static behaviours, subject = the MAN (the HUD bars, the debrief table and the attempt filter on it); `Sample` over a registered utility input (`ctx.Self` = the subject) | `Measures.cs:257-319`, `UtilityScorer.cs:32-90`, `PlayerHud.cs:142-145` |
| man → drone | `OperatedDevices.StationOf` → `ControlledEntities` slot 0 | `CarriedDevices.cs:49-98` |
| the debrief | `IDebriefController` per kind; reads the LIVE world; `DebriefRun` names the man | `DebriefTypes.cs:40-85`, `StationSession.cs:52-60` |
| the position history | the recording's `PositionTrack` (SimTransform, 2 Hz) — a replay-browser reader, used by no debrief | `PositionTrack.cs:21-104` |
| ⭐ a device's own history (the precedent) | `AimHistory`: the rifle device's OWN ring (8 samples, 7 / s), written by its own tick, `NoScenario` (recorded — a `NoReplay` ring failed the review's return check), 0 B per frame; `AimedShotSystem` copies the interesting part into the shot record, which reaches any node's debrief by its own topic (`dtAimedShotRecord` 251) | `WeaponDeviceAim.cs:66-95`, `AimedShotSystem.cs:88-90`, marksmanship §26 D-6 |
| ⭐ the player HUD over a device view (measured) | `PossessionStation.DrawOverlay` draws `PlayerHudLayer` for the possessed MAN every frame (`PossessionStation.cs:661`); a device view suppresses only the compass (`:580`) ⇒ ✅ the indicator bars already draw while he flies through the station — top-left (`PlayerHudLayer.cs:238`, x 14, y 62); the OSD's mode chip sits at its canvas (14, 14) (`DroneStationHudGizmo.cs:230`) | `PlayerHudLayer.cs:64, 238` |
| the wind | `WeatherField.WindAt(world, point, ground)` | `WeatherField.cs:317-322` |
| hardware input | ⛔ SUPERSEDED (§9.8, measured `2026-12-05`): the pad read EXISTS — `IInputProvider.GamepadAxis` (SD-S2a, Raylib); the device axes already map Mode 2 | `IInputProvider.cs:39-55`, `EmbodiedKeys.cs:248-252` |

### 9.2 Decisions

| # | decision | why · basis |
|---|---|---|
| DR-0 | ⭐⭐ **the flight model gains ATTI and WIND** — POS (today): the sticks ask a velocity, the hold cancels the wind; ATTI: the sticks ask a tilt, no hold, the wind carries it. `RemoteControl.Stabilise` (POS / ATTI) → the pilot → `ManualDrive.Flags`; GPS loss forces ATTI. The model also applies `AirframeCondition` (§13.10) | levels, the keyboard cap and GPS loss bind to it · ⚠ cross-lane (motion) · `CE-2508` |
| DR-1 | ⭐⭐ **a scenario malfunction is a TRIGGER** — one trigger per possible malfunction: `when` its anchor (airborne: `DroneLink.Phase`; past a waypoint: a zone), `delay`, `do: Malfunction {target, kind, severity, duration}`; the instructor's Fire on it = the live inject | triggers ARE when + delay + fire · malfunctions §3 (the verb) |
| DR-2 | ⭐⭐ **the variant draws WHICH and WHEN at load** — `"Pick": {"group", "count", "weight"}` on any entity and `{"$between": [a, b]}` for any number; variant 0 = every member at the lower bounds (⛔ SUPERSEDED `2026-12-04`: *"the first N"* — it contradicts SR-101 / CE-3389, as built in [DESIGN_Scenario_Macros §17.2](../../DESIGN_Scenario_Macros.md)); `Uses`, `VariantForms`, `PresetInPlace` learn both through ONE draw | generic; the round-4 review's blocker (a scenario whose only variant content is the faults was never prepared) · SR-101 |
| DR-3 | ⭐⭐ **the malfunction path is the generic one**: the verb → `MalfunctionCommands` (`EditRequests`) → the drone's `MalfunctionControl` → its step → `Malfunctions`; verdicts in `EditOutcomeLog` | malfunctions round 4 (M-2) · *(⛔ SUPERSEDED: round 4's event + `MalfunctionSystem`)* |
| DR-4 | ⭐⭐ **each effect stays in its one writer** — logic kinds in the pilot's tick, fast drain in `DroneBatterySystem`, physics through `AirframeCondition` on the muscle | §13.3, §13.10 · marksmanship §26 |
| DR-5 | ⭐ **the station learns it from TELEMETRY only** — `DroneLink.GpsSats`, `Alerts`; link lost ⇒ the telemetry freezes, LINK LOST | D-106 |
| DR-6 | ⭐ motor failure is a malfunction row, not `PartDamage` | `HealthApplicationSystem.cs:130-146` · malfunctions M-7 |
| DR-7 | ⭐⭐ **the reaction is judged by `DroneReactions`, a step of the pilot's own tick** — every rule reads only the drone and the command it received (§13.4) | §13 · *(⛔ SUPERSEDED: round 4's serial judge in `MalfunctionSystem`)* |
| DR-8 | ⭐⭐ **measures, all with the MAN as subject**: `MalfunctionReaction` (met ÷ judged) · `LinkLosses` (natural only — no active `drone.link-loss`; its own running state) · `LandingAccuracy` (the touchdown from `FlightContact` vs the landing zone) · route adherence and battery margin = `Sample` over two new inputs `OffRouteMetres`, `BatteryLeft` (read man → drone, declared); battery margin "n/a" in a run that had a fast drain | the readers filter by the man (`PlayerHud.cs:142`) · `ReactionTime` is taken · never penalise the exercise's own fault |
| DR-9 | ⭐⭐ **the drone keeps its OWN flight history (§9.6)**: its current segment `FlightLog`, and each full segment sealed into an immutable `FlightSegment` RECORD entity (the `AimedShot` pattern) — unlimited, full resolution, every event exact; the debrief, the cards and the curves read them — ⛔ not the recording | 🔒 user: *"maybe easier is to the drone to keep its flight history (or at least its interesting parts) similarly how marksmanship rifle device remembers their aiming history"* · ⛔ SUPERSEDED: "the recording's `PositionTrack`" — no debrief reads the recording today, and `PositionTrack` carries only the position |
| DR-10 | ⭐ **the debrief** `DroneDebriefController` (kind `drone`): man → station → slot 0; reads the LIVE drone's `Malfunctions` + `MalfunctionReactions` through `MalfunctionCards` (§13.7 MD-8) and its flight history — the `FlightSegment` records + the current `FlightLog` (the map's path, the curves, the event marks) | `StationSession.cs:52-60` |
| DR-11 | **route and waypoints = the existing zones in order** (`ReachArea`): the ROUTE chip, the waypoint marker, the corridor, the "past waypoint n" anchor | the review: no route concept existed |
| DR-12 | ⭐⭐ **SUPERSEDED `2026-12-05` (🔒 user: "Both approved, go ahead") — drone training is a course EPISODE (§9.2c), so the attempt records the pair (variant, salt = the kit instance's id) and "Repeat — same" starts the next episode with that pair (`StartEpisode` gains an optional `{variant, salt}`); the malfunction rows live in the kit as `Pick` groups; Q-2 is an unlock rule (`metMalfunctions`: a qualification is offered once his attempts met every kind it can draw).** ⛔ The text after this is the round-10 plan (a scenario load) — do not build it: ⭐ **"Repeat — same"**: the training flow passes the attempt's variant to the load (`LiveLoadIntent` gains it — today none, `TrainingFlow.cs:399`) and the attempt RECORDS it (`AttemptDraft` / `AttemptRecord` gain `Variant`); **Q-2** is enforced by the training PLAN (a qualification is offered only when his attempts met each kind it enables) | the load cannot see his history · ⛔ the old "episode salt by the course key" is dropped: drone training uses no courses |
| DR-13 | hardware: the gamepad / joystick read (`IInputProvider` grows); a transmitter in USB-joystick mode is proved on real hardware (the Windows session) before it is claimed; the attempt records `Input` | no production pad read exists |
| DR-14 | ⭐⭐ **the cluster**: `CE-2502` (station ↔ drone topics, `FlightState.Airborne` on the wire — BUILT) + the malfunction topics + `dtAirframeCondition`; every topic ≥ 256 (254 / 255 retired) | §13.5, §13.10 · 🔒 user: brain and muscle separated must work |
| DR-15 | replay: the simulation group is off — nothing re-fires; the registry, the reactions, `DroneLink` and the positions play back | `TogglableSimulationGroup.Enabled` |

#### 9.2a DR-0 as built *(CE-2508, backend, `2026-12-04`)*

| piece | as built | where |
|---|---|---|
| the switch | the station's 8th button **ATTI** (key G) toggles `DroneStationState.Stabilise` (its own state, in pause too); the station writes it into `RemoteControl.Stabilise` (`RemoteStabilise` Pos 0 / Atti 1, APPENDED, rides `dtRemoteControl` 256) | `DroneStationBehavior.cs`, `NedTkbCatalog.cs` (type 642), `RemoteControl.cs` |
| the drive | the pilot sets `ManualDrive.Flags = FlagAtti` in its Manual phase only — take-off, landing and the return home fly POS (they need the position); GPS loss forcing ATTI is CE-2505's, through the same flag | `RemotePilotBehavior.DriveFor`; `ManualDrive.Flags` APPENDED, rides `dtManualDrive` 128 |
| POS | unchanged in calm air; the axes ask a GROUND velocity, the airspeed it needs is `ground − wind`, capped at max(top speed, the asked ground speed) — a wind stronger than its top speed carries it at the difference; the tilt is drawn from the AIRSPEED (it leans into the wind to hold) | `RotorcraftModel.Manual` |
| ATTI | the sticks ask a TILT (full = 20° pitch / 30° bank); the tilt's thrust `g·tan(tilt)` against a drag `k = g·tan(20°) / top speed` (so full stick flies the top speed); airspeed integrates, ground = airspeed + wind; the collective still holds the height | `RotorcraftModel.Manual` |
| the wind | `WeatherField.WindAt(world, point, ground)` on the muscle (calm when the scenario states no weather ⇒ every flight before is unchanged); ⚠ only the MANUAL flight reads it — autonomous / route flight is unchanged | `RotorcraftModel.Manual` |
| ⭐ the `AirframeCondition` SEAM | ⛔ **not built** (behaviors' CE-2509 — the handoff's fence): `RotorcraftModel.AirframeOf(in MotionFrame)` returns `AirframeEffect.Healthy` (thrust 1, yaw drift 0, gust 0) and the manual flight already APPLIES all three (thrust × top speed, climb and acceleration; yaw drift; gust + wind). CE-2509 replaces that one method body with a read of its component — nothing else in the model changes | `RotorcraftModel.cs` |
| ⛔ not done | the OSD shows no POS / ATTI chip yet (the station state carries it; the HUD is the next touch of `DroneStationHudGizmo`) | — |

Rails: `RotorcraftModelTests.CE2508_*` (POS holds ≤ 1 m in 6 m/s and leans into it · ATTI drifts > 20 m in 30 s · ATTI full stick = top speed and coasts · a wind above top
speed carries POS at the difference · 0 B per steady windy frame) and `DroneStationTests` (the ATTI press → `RemoteControl.Stabilise` → the drive's flag). Feature
scenarios: [`dt-pos-wind`](../../../scenarios/training/drone/dt-pos-wind/scenario.json) · [`dt-atti-wind`](../../../scenarios/training/drone/dt-atti-wind/scenario.json)
(generated by `scripts/gen-devices-scenarios.py`). Editor: both PASS (ATTI 20 m east by 14.25 s). ⚠ The scenario's `Header.World` must carry the
`ScenarioClock` with the weather — `WeatherField.GlobalOf` reads the global weather only from an entity with both, and a weather-only header loads calm with no
warning (CE-3537; measured: the first runs passed POS in calm air).

#### 9.2b DT-2 as built *(CE-2512, `2026-12-04`)*

```mermaid
graph LR
  MAN["the trainee (the MAN, every measure's subject)"] -->|OperatedDrones.Of| DRONE["his drone"]
  subgraph M["measures (objective entities, the brain phase)"]
    LL["LinkLosses"] ; LA["LandingAccuracy (pad)"] ; SB["Sample(BatteryLeft, min)"] ; MR["MalfunctionReaction (CE-2510)"]
  end
  LL -->|DroneLink · Malfunctions| DRONE
  LA -->|DroneLink.Phase · FlightState.Airborne · SimTransform| DRONE
  SB -->|BatteryLeft input: DroneBattery · Malfunctions| DRONE
  MR -->|MalfunctionReactions| DRONE
  MACRO["macros/evaluation/drone: Flight = WeightedMean"] --> LA & SB & MR
  MACRO -.->|shown, not scored| LL
```
*What the picture shows that prose hid: ONE path (`OperatedDrones`) from the man to his drone — every drone measure and input reads through it, and CE-2510's measure was
routed onto it (it had its own copy). Every arrow is a declared tick-start read.*

| as built | why (measured) |
|---|---|
| `OperatedDrones.Of` (Fdp.Toolkits, `Behavior/Devices`) — the subject itself when it carries `DroneLink`, else the man's body-mode `PossessedBy` → the devices his station operates → a device's `ControlledEntities` slot 0 | MD-7; the ONE path (CE-2510's `JudgedOf` now calls it) |
| `LinkLosses`: a loss counts on the link's 0 → 1 while the PREVIOUS tick was flying (phase not Grounded) and no `drone.link-loss` is active; shown, not scored, in the macro | the station's link starts lost (power off) — a loss on the ground is no loss; DR-8: the exercise's fault never counts |
| `LandingAccuracy`: the LAST touchdown (`FlightState.Airborne` 1 → 0) after the pilot's phase left Grounded, horizontal distance to the `pad` (an `AreaLink`: its entity's position, else its centre); lower is better, target 3 m | the drone's initial `Airborne = 1` (FlightTkbTranslator) settles to 0 at the start — that is no landing |
| `BatteryLeft` input (a standard input, id 0xD3DB) — NaN once the drone has had a `drone.fast-drain` this run; `Sample` gained `min`, and a NaN reading makes it **Skipped** (excluded from every aggregate), reason *n/a …*, sticky | DR-8 "battery margin n/a in a run that had a fast drain"; an input has no other way to say "does not apply"; Skipped is the aggregates' existing exclusion (`ObjectiveAggregators`) |
| `macros/evaluation/drone` — root `Flight` (WeightedMean) over reaction, landing (pad: the launch pad 4 m ahead of the trainee, his frame), battery margin; link losses shown; indicators `batt` · `link` · `land` · `react` (icons `battery` / `signal` / `plane-arrival` / `stopwatch`, the mockup's colours) | DR-8; ⏳ it is used by a run once the drone AREA exists (CE-2515) — the HUD bar and the debrief row are proven there |
| ⏳ **route adherence (`OffRouteMetres`) is NOT built** — DR-11's "route = the zones in order (`ReachArea`)" does not fit as built: `ReachArea` counts the subject's MEN inside, and the man stays at his station; and an input has no params to name "his" route | ✅ ANSWERED by §9.2c (user, `2026-12-04`: *"route is an entity with waypoints on map"*) — a `RouteAdherence` measure over a `RoutePlan` entity. ⛔ SUPERSEDED lean: A = the route as authored data on the drone (waypoints + corridor, its brain advances it), read by the measure, DT-3's ROUTE chip and DT-5's map; B = teach `ReachArea`'s census that a man flying a drone is where his drone is |

Rails: `DroneStationTests.CE2512_*`, `ScenarioRulesTests.CE2512_Sample_*`. Scenarios: `dt-link-losses-natural` · `dt-landing-accuracy` · `dt-battery-margin-na`.

#### 9.2c The drone course — which drone, which route, which station *(round 19, `2026-12-04`, 🔒 user: "sounds good" to the shape below; round 20: the independent review folded — DC-3/4/8/9 amended, DC-12…15 added; build-state BUILT — ①–⑤/⑥b `2026-12-05` (CE-2517…2521: `dt-course-kit`, `-moved`, `-stop` editor 3/3 + split); ⑥ mode A dispatched to backend (CE-2522))*

🔒 User, `2026-12-04`, the rules this section follows: *"route is not data on drone, route is an entity with waypoints on map"* · *"macros should not be needed
for plain training scenario no matter how trainee registers"* · *"picking was only meant for drone predefined in scenario. if trainee check-in instantiates HIS
OWN drone there is nothing to pick"* · *"macro as a course activated when trainee check in should bring everything, nothing comes from the scenarion that hosts
the macro"* · *"i need consistency with marksmanship, not a second way"* · *"route from macro MUST move with macro if everything else moves with macro"* ·
*"action can be specific to linking device and controlled entity together … the trigger calling action verb is generic enough"*.

**INVENTORY** *(`2026-12-04`; graph: `search_graph name_pattern ".*(Carried|Carrier|DeviceEquip|Holder).*" label Class` → 40 rows, the device ones:
`CarriedDevices`, `CarrierSeats`, `CarrierStations`, `DeviceEquip`; grep + reads for the rest; coverage cannot be checked — no `check_index_coverage` in the CLI)*

| seam | exists | file |
|---|---|---|
| the route entity: `RoutePlan` (managed, waypoints `Vector3`, `RoutePlanTranslator`) | ✅ | `Hrot.Core/Components/Map/RoutePlan.cs` |
| ⭐ a macro's waypoints MOVE with it: `ScenarioEntityWalk.Apply` relocates every `RoutePlan` waypoint (the one walk, run by `SliceExpander` for a macro AND a paste) | ✅ — ⛔ **no rail proves it** | `Hrot.Core/Scenario/Map/ScenarioEntityWalk.cs:47-56` |
| a macro reaches OUTSIDE itself only through its args (SR-58); siblings by slice reference, remapped at insert | ✅ | `SliceExpander.cs:16-21` |
| the per-trainee macro gets `subject` (the man) + `parent` | ✅ rail MT-2 | `MemberEvaluationBehavior.cs:254-257` |
| a man's carried devices (his carry seats that are devices) | ✅ | `DeviceEquip.KitOf` (Hrot.Common) · `CarriedDevices` (Fdp.Toolkits) |
| a device controls an entity: `ControlledEntities` slot, written by attribute `DeviceControls` (327), ONE applier | ✅ | `FormAttributes.WriteDeviceRef` |
| the drone finds its station: the device whose `ControlledEntities` names it | ✅ | `RemotePilotBehavior.cs:45` |
| the man → his drone | ✅ | `OperatedDrones.Of` |
| a rule verb writing another entity's attribute: `EditRequests.Write` inside `RuleAfterPhase` | ✅ precedent | `RuleCommands`, `MalfunctionCommands` |
| a rule that fires once, the moment it exists: `ScenarioTime ≥ 0` + `fireIfTrueWhenArmed` + `maxFires 1` | ✅ precedent | `GmOneShot.cs:31-35`, `TriggerBehavior.cs:324-327` (CE-4166) |
| a sibling reference inside a trigger step's args is rebased to THIS instance (CE-4769); ⛔ a `^param` in step args is NOT bound (left for the run time) and `ParamBindings` is stripped from a transient child | ✅ | `SliceRefRebase.cs:8-14`, `SliceExpander.cs:106-109`, `MacroExpander.cs:133` |
| ⛔ `ControlledEntities` is BRAIN-LOCAL — applied on the device's brain node, never replicated (`BrainLocal: true`); a station on another node than its drone is SD-C (not built) | ✅ | `AttributeVocabulary.cs:139, :174-175`; devices design §3.13 "a station on another node is SD-C's" |
| a kit inherits the course's `EpisodeTag`; `StopEpisode` destroys every tagged entity | ✅ | `MacroExpander.cs:137`, `MacroInsertion.cs:36`; Training Data §42 V-5 |
| ⛔ a VERB that sets a device's controlled entity | ⛔ none — only the editor form (`DeviceEquip.SetControlled`, through the user's edit journal) | — |
| ⛔ a route-following measure | ⛔ none | — |

**Two modes, one link.**

```mermaid
graph TD
  subgraph A["Mode A — a drone the SCENARIO already has (no macro)"]
    CI["check-in: trainee + his station + the picked drone (one drone = no pick)"] -->|"DeviceControls attribute"| LA["his station controls that drone"]
    OBJ["objectives authored in the scenario, subject = the drone / the man"]
  end
  subgraph B["Mode B — a COURSE macro brings everything"]
    EP["StartEpisode(course, At = site)"] --> CM["course macro: MemberEvaluation(members: site)"]
    CM -->|"one per trainee, args: subject, parent"| KM["kit macro: drone · pad · route · link rule · measures · indicators"]
    KM -->|"link rule: ControlEntity verb → DeviceControls attribute"| LB["his station controls HIS drone"]
  end
  LA & LB --> APPLY["FormAttributes.WriteDeviceRef — the ONE applier, on the device's owner"]
  APPLY --> PILOT["RemotePilotBehavior: its station = the device naming it"]
  APPLY --> MEAS["measures: OperatedDrones.Of(man)"]
```
*What the picture shows that prose hid: both modes end in the SAME attribute and the SAME applier — the check-in, the rule and the editor form are three senders
of one write, never three mechanisms. Mode A has no macro at all; mode B takes nothing from the host scenario.*

| # | decision | why |
|---|---|---|
| DC-1 | ⭐ **the route is a `RoutePlan` ENTITY** (a map route with waypoints), read by the measure through a link — never data on the drone | user; the route already exists as an entity kind, shown on the map and moved by the one walk |
| DC-2 | ⭐ **mode B = the marksmanship shape**: a course macro at the site, whose `MemberEvaluation(members: "site")` inserts ONE **kit macro per trainee** holding the drone, the pad, the route, the link rule, the measures and the indicators | user: *"consistency with marksmanship"*, *"the macro brings everything"*. Every reference stays INSIDE the kit (siblings), the man comes in as `^subject` (SR-58) — no reference crosses from the course into the kit |
| DC-3 | ⭐ **the link is a RULE in the kit**: `Trigger { common.subject: ^subject, when: ScenarioTime ≥ 0, fireIfTrueWhenArmed, maxFires 1, do: ControlEntity { deviceType, entity: <the kit's drone> } }`. ⭐ (round 20, review B2) **the verb is RUNNING until the link is VISIBLE**: each tick it reads the device's slot (a declared read); slot = the drone ⇒ Success; else, once the drone has a network id and his device is found, it (re)sends the write at most once per sim second; Failure with the last reason after 30 s sim — the `SetAmbience` shape (`AmbienceVerbs.cs:72-104`: ask, Running until it appears on this node, fail after 30 s). State, not the outcome log: a silent refusal is simply retried, and the brain phase reads no shared log. So the one firing cannot be spent on a kit that is still expanding (`MacroExpansionSystem` may wait up to 300 frames for placement) | the engine has no "macro inserted" event and needs none — the GM one-shot does exactly this (`GmOneShot.cs`). ⛔ SUPERSEDED (round 19): "fires on its own first tick, after every entity of the kit exists" — expansion is multi-stage |
| DC-4 | ⭐ **`ControlEntity { device \| holder + deviceType, slot = 0, entity }`** — a GENERIC verb: a device (named directly, or the device of `deviceType` that `holder` carries) commands `entity` in a slot; `entity` absent clears it. ⭐ (round 20, review B1) **`holder` absent ⇒ the RULE's own subject** (`ObjectiveLinks.Subject` from `common.subject`, which IS bound — the `Message` verb's `{subject}` reads it the same way, `ScenarioVerbs.cs:350-356`) — a kit writes no `^param` into step args, where it would never be bound | user: specific to device ↔ controlled entity, never "ground station ↔ drone" |
| DC-5 | ⭐ **one write**: the verb, the check-in and the editor form all send `DeviceControls`; the verb through `EditRequests.Write` (the owner applies it, any node — the `MalfunctionCommands` precedent), the form through `Edits.Submit` (the user's journal), as today | shared and unified: one applier (`WriteDeviceRef`), one replicated row |
| DC-6 | **`deviceType` names the device's TKB type** (its name, as the TKB lists it; the id is accepted too); absent ⇒ the holder's ONLY carried device; two or more and no type ⇒ the verb fails, naming them | a kit knows the station type it was built for; a vague kit must not guess. ⚠ "can command" cannot be read from the device: `ControlledEntities` is ADDED on the first write (`WriteDeviceRef` doc), so a type is the only filter |
| DC-7 | ⭐ **`RouteAdherence` measure**: `{ route: <RoutePlan entity>, corridorM, target }` — while the drone is airborne and not in a malfunction's reaction window, the horizontal distance from its position to the route's polyline; score = the mean off-route metres (lower is better), with the time outside the corridor shown; ⭐ AS BUILT (CE-2519): not flown ⇒ Value 0, **Score 0** (as `LandingAccuracy`: not flown is no pass) — ⛔ SUPERSEDED: "n/a (Skipped) when the drone never flew" (a trainee who never took off must not drop out of the aggregate); no sample while any malfunction is live on the drone | DR-8 / DR-11's intent ("did he fly the route"), on the route entity; ⛔ `ReachArea` cannot do it (it counts the subject's MEN) |
| DC-8 | ⭐ (round 20, review I-7) **the kit lands at the SITE** — a new `MemberEvaluation` value `at: "site"`: the course's own anchor and heading (the place `StartEpisode` put it), so every attempt flies the same geometry; one trainee per site in a drone course | marksmanship anchors the course at the site / firing point (§19), never at the man. ⛔ SUPERSEDED (round 19): "where the trainee stands" — his heading at insertion would change the route per attempt, wrong for a qualification |
| DC-9 | **when his evaluation closes** (he leaves, dies) the kit's objectives close (`InstanceClose`, §28) and its entities stay; ⭐ (round 20, review I-4) **at `StopEpisode` the kit is DESTROYED** with every entity of the episode (it inherits the `EpisodeTag`). ⇒ a pairing to a destroyed entity is CLEARED by the device's owner (the `ControlledBy` pre-pass sees the dead slot) — generic, weapons too — so no save writes a GUID that names nothing | ⛔ SUPERSEDED (round 19): "STAY until the exercise ends" — wrong for an episode |
| DC-16 | ⭐ AS BUILT (CE-2520) — **his ground station comes with him as a REPLICA at check-in** (a `droneStation` replica, here the virtual `DS-V01` on desk-01's rack, `training/equipment/replicas.json`): the check-in makes the device in his kit with `ReplicaOf`, exactly as the marksmanship rifles and the binoculars come (`tr-checkin-spawn`). The kit's link rule then finds it by type on its subject. ⛔ SUPERSEDED: a person type whose carry seat starts with a station (216, built and withdrawn the same day) — a second way to bring a device | user: *"trainee must come with his device (ground control station) somehow at check in time"*; one way, the existing one |
| DC-12 | ⭐ (round 20, review I-3) **the drone and his station's DEVICE must run their brains on ONE node** — `ControlledEntities` is brain-local, and the drone finds its station only through it. Every split that exists today puts both on the sim node; the station on another node is SD-C (devices design) | stated as a dependency, not solved here. `cluster-verify-split.py` proves the shape that exists |
| DC-13 | (round 20, review I-5) **a drone course uses `onDeath: fail`** — a respawned trainee is not served again, so no second kit | `onDeath: continue` would insert a second drone, pad and route beside the first (`MemberEvaluationBehavior.cs:236-241`) |
| DC-14 | ⭐ (round 20, review I-6) **inside the kit, every drone measure names the kit's drone directly** (a typed `drone` link, a sibling reference); `OperatedDrones.Of(man)` stays the fallback for scenario-authored objectives (mode A) | `OperatedDrones` needs his body held at his station in body mode — a trainee not yet at it, or in a cabin seat (TST-10), would read "no drone" and lose the landing / link state |
| DC-15 | (round 20, review m-10) a rule verb now WRITES the pairing at run time — the devices design's D-147 "never written by a behaviour" is amended there: a VERB may (serially, through the attribute), a per-entity behaviour still never | folded into `DESIGN_Simulated_Devices.md` with the reciprocal link |
| DC-10 | ⭐ **mode A's pick is a check-in field** (the drone, chosen from the LIVE list the station is offered — never an authored network id, S8), applied as the same `DeviceControls` write at his spawn — ⇒ a BACKEND handoff; one drone in the scenario ⇒ no field needed (the only one is linked) | user: *"picking was only meant for drone predefined in scenario"*; check-in is backend's |
| DC-11 | ⭐ AS BUILT (CE-2520): `macros/evaluation/drone` is DELETED; the kit is `macros/training/drone/basic-route/Default` and the course `macros/training/drone/basic-route-course` (generated by `scripts/gen-drone-course.py`). `macros/evaluation/drone` (CE-2512's macro, pad hard-coded 4 m ahead) is **replaced by the kit macro** `macros/training/drone/<course>`; its measures and indicators move into the kit unchanged, the pad becomes the kit's pad entity | ⛔ two drone evaluation macros would be two implementations of one concept |

```mermaid
classDiagram
  class ControlEntityParams {
    EntityLink Device
    EntityLink Holder
    FixedString64 DeviceType
    int Slot
    EntityLink Entity
  }
  class ScenarioVerbs { <<existing, partial>> +ControlEntity(params) NodeStatus }
  class DeviceCommands { <<new, Fdp.Toolkits>> +Control(world, device, slot, entity) EditTicket +CarriedOfType(world, holder, type) Entity }
  class EditRequests { <<existing>> +Write(world, entity, changes) }
  class FormAttributes { <<existing>> +WriteDeviceRef(ctx, attr, slot, netId) }
  class DeviceEquip { <<existing, editor>> +SetControlled(world, device, slot, entity) }
  class ControlledEntities { <<existing>> Entity0..3 }
  class RouteAdherenceBehavior { <<new measure>> route · corridorM · target }
  class RoutePlan { <<existing>> Waypoints }
  class OperatedDrones { <<existing>> +Of(world, man) Entity }
  ScenarioVerbs ..> DeviceCommands : RuleAfterPhase
  DeviceCommands ..> EditRequests : DeviceControls
  DeviceEquip ..> FormAttributes : same attribute, through Edits
  EditRequests ..> FormAttributes : the owner applies
  FormAttributes --> ControlledEntities : writes
  RouteAdherenceBehavior ..> RoutePlan : reads (declared)
  RouteAdherenceBehavior ..> OperatedDrones : the drone
```
*What the picture shows that prose hid: the one new writer class (`DeviceCommands`) is the runtime twin of the editor's `DeviceEquip.SetControlled` — both end
in `WriteDeviceRef`. `DeviceCommands` sits in Fdp.Toolkits because the verb's project (Hrot.AI.Behaviors) does not reference Hrot.Common.*

```mermaid
sequenceDiagram
  participant I as instructor / rule
  participant C as course macro (MemberEvaluation)
  participant K as kit macro (his)
  participant T as link rule (in K)
  participant D as his station (device)
  participant P as drone pilot
  I->>C: StartEpisode(course, At = site)
  Note over C: tick n, the trainee is at the site
  C->>K: InsertMacro(kit, at = him, args subject + parent)
  Note over K: tick n+1, drone, pad, route, T, measures exist, moved with the kit
  T->>T: armed, the when is already true, fires once
  T->>D: ControlEntity(holder = subject, deviceType, entity = drone) as DeviceControls
  Note over D: tick n+2, the owner applies it, ControlledEntities.0 = drone
  P->>D: its station is the device naming it, the link is up
  Note over K: measures read OperatedDrones.Of(subject) and RouteAdherence reads the route
```

**Build items** *(🔒 user-approved `2026-12-04`; tracked: ① CE-2517 · ② CE-2518 · ③ CE-2519 · ④ CE-2520 · ⑤ + ⑥b CE-2521 · ⑥ CE-2522)*:

| item | success condition (a rail or a scenario decides it) |
|---|---|
| ① a rail: a macro's `RoutePlan` waypoints move with the macro (and a paste) | inserted at a moved and turned anchor, every waypoint is moved and turned the same way as the drone |
| ② `DeviceCommands` + the `ControlEntity` verb (+ `WriteDeviceRef` REPORTS its refusals with a reason — today it returns silently, `FormAttributes.cs:181-183`; + the dead-slot clear, DC-9) | the rule's subject + type finds his carried device; Running until Applied; a drone with no network id yet ⇒ waits, then links; ambiguity fails with the names; reads declared (`PassengerBuffer`, `DeviceInfo`, `TkbIdentity` — `BrainReads.cs`); runs under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` |
| ③ `RouteAdherence` measure (`RoutePlan` is a declared read, `AiBrainReads.cs:27`) + `MemberEvaluation at: "site"` (DC-8) | on route ⇒ ~0 m; a leg flown 15 m off ⇒ the mean rises and the time outside the corridor counts; never flown ⇒ n/a |
| ④ the kit macro `macros/training/drone/basic-route` (the pad = an area zone entity, the kind the scenario Zones use) + its course macro, replacing `macros/evaluation/drone` | scenario `dt-course-kit`: the trainee checks in, the course inserts his kit, the link rule fires, he flies the route and lands — expect rows: link up within 6 s (⭐ as built: 3 s was too tight on a split — measured 0.9 s editor, ~3 s split, the kit's placement waits), route adherence scored and < 10 m, landing scored; editor AND `cluster-verify-split.py` |
| ⑤ scenario `dt-course-kit-moved` | the same course at a second site, turned 90° — the same scores (the route moved with the kit) |
| ⑥b scenario `dt-course-kit-stop` | `StopEpisode` ⇒ the kit is gone and his station's slot 0 is clear; a second `StartEpisode` links the NEW drone |
| ⑥ ⇒ BACKEND handoff: mode A's check-in drone field | a scenario drone + check-in with its id ⇒ his station controls it; one drone, no field ⇒ linked |

### 9.3 Classes — the whole slice *(the malfunction boxes in detail: §13.3)*

```mermaid
classDiagram
  class ScenarioVariants { <<EXISTING, grows DT-1>> Apply · Uses : + Pick · + $between }
  class VariantForms { <<EXISTING, grows>> keeps the authored Pick / $between }
  class PresetInPlace { <<EXISTING, grows>> the Preview — the SAME draw }
  class TriggerBehavior { <<EXISTING>> when · Delay · Fire }
  class MalfunctionVerb { <<NEW, CE-2503>> Malfunction · EndMalfunction }
  class MalfunctionCommands { <<NEW, CE-2503>> EditRequests }
  class Malfunctions { <<NEW, CE-2503>> on the drone }
  class RemotePilotBehavior { <<EXISTING, grows>> DroneMalfunctions · DroneReactions · reads FlightState (replicated flag) }
  class RemoteControl { <<EXISTING, DT-0a BUILT>> + Stabilise · topic (CE-2502) }
  class ManualDrive { <<EXISTING, DT-0a BUILT>> + Flags }
  class AirframeCondition { <<NEW, MF-3>> brain → muscle }
  class FlightState { <<EXISTING, CE-2502: its Airborne flag now travels, dtFlightState 259>> muscle → every node }
  class RotorcraftModel { <<EXISTING, DT-0a BUILT>> ATTI · wind · AirframeOf seam }
  class DroneLink { <<EXISTING, grows>> + GpsSats · Alerts · topic }
  class DroneStationHudGizmo { <<EXISTING, grows DT-3>> GPS line · banner priority · ROUTE chip · waypoint marker }
  class MalfunctionReaction { <<NEW measure, MF-4>> }
  class LinkLosses { <<NEW measure, DT-2>> }
  class LandingAccuracy { <<NEW measure, DT-2>> }
  class SampleBehavior { <<EXISTING measure>> + input BatteryLeft · RouteAdherence measure (§9.2c DC-7) }
  class DroneDebriefController { <<NEW, DT-5>> kind drone }
  class MalfunctionCards { <<NEW, MF-4>> DebriefParts }
  class TrainingFlow { <<EXISTING, grows DT-5>> passes and records the variant }
  class AttemptRecord { <<EXISTING, grows>> + Variant · + Input }
  TriggerBehavior ..> MalfunctionVerb : do
  MalfunctionVerb ..> MalfunctionCommands
  MalfunctionCommands ..> Malfunctions : via the drone's step
  ScenarioVariants ..> TriggerBehavior : which triggers stay, their delays
  PresetInPlace ..> ScenarioVariants : the same draw
  RemotePilotBehavior ..> RemoteControl : the received command
  RemotePilotBehavior --> ManualDrive
  RemotePilotBehavior --> AirframeCondition
  RemotePilotBehavior --> DroneLink
  RemotePilotBehavior ..> FlightState
  RotorcraftModel ..> ManualDrive
  RotorcraftModel ..> AirframeCondition
  RotorcraftModel --> FlightState : writes (muscle)
  DroneStationHudGizmo ..> DroneLink
  MalfunctionReaction ..> Malfunctions
  LinkLosses ..> DroneLink
  LandingAccuracy ..> FlightState
  DroneDebriefController ..> MalfunctionCards
  TrainingFlow --> AttemptRecord
  TrainingFlow ..> ScenarioVariants : $variant on the load
```
*What the picture shows that prose hid: everything the slice adds hangs off FOUR existing owners — the variant draw, the trigger, the drone's pilot tick and the
motion model — and every new arrow between nodes is a named topic (§9.4).*

### 9.4 Who runs it — the module view

```mermaid
graph TD
  LOAD["scenario load — ScenarioVariants.Apply (Pick, $between, the flow's variant)"] --> TRIGS["the fault triggers that stay"]
  subgraph BRAIN["brain nodes — CgfLogicPack"]
    TRIGS --> VERB["Malfunction verb → MalfunctionCommands"]
    PILOT["the drone: RemotePilot + DroneMalfunctions + DroneReactions"]
    BATT["DroneBatterySystem"]
    STATION["the station device + its OSD"]
    MEAS["measures (subject the man): MalfunctionReaction · LinkLosses · LandingAccuracy · Sample"]
  end
  subgraph MUSCLE["muscle — SimHostCoreLogicPack"]
    ROT["AirMotionSystem → RotorcraftModel"]
  end
  subgraph UI["the training station (UI)"]
    DEB["DroneDebriefController + MalfunctionCards"]
    FLOW["TrainingFlow: the variant on the load and the attempt"]
  end
  VERB -->|EditRequests| PILOT
  STATION -->|dtRemoteControl| PILOT
  PILOT -->|dtDroneLink| STATION
  PILOT -->|dtManualDrive · dtAirframeCondition| ROT
  ROT -->|dtFlightState| PILOT
  ROT -->|dtFlightState| BATT
  PILOT -->|dtMalfunctions · dtMalfunctionReactions| MEAS
  MEAS --> DEB
  FLOW --> LOAD
  REPLAY["replay — the simulation group off"] -.->|nothing re-fires; the components play back| PILOT
  classDef dead stroke:#E65555,stroke-dasharray:4 3
  class REPLAY dead
```
*What the picture shows that prose hid: no training logic on the muscle (§26) — it receives a stick command and a physical condition and reports contact;
everything that decides, judges or scores sits on a brain node, so the slice works with brain and muscle on separate nodes.*

### 9.5 Slices — tracked, with success conditions and feature scenarios *(R-4277)*

⭐ Every item: its rails red-proved · `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` · 0 B per steady frame · its scenarios pass in `scripts/scenario-regression.sh` and in the
CLUSTER tier · `dv-drone-*` stay green · the design folded to the as-built. ⭐ DONE = the scenarios pass.

| item | slice | builds | feature scenarios — what each proves (expect rows in the tracker row) | needs |
|---|---|---|---|---|
| `CE-2508` | DT-0a | ATTI + wind + `AirframeCondition` applied | `dt-pos-wind` POS holds · `dt-atti-wind` ATTI drifts | — |
| `CE-2502` ✅ BUILT | DT-0b | the station ↔ drone topics · `FlightState.Airborne` on the wire · ordinal ≥ 256 | `dv-drone-fly` on the brain / muscle split (LAND ⇒ LANDED, the battery drains) + the three-node rail · ⛔ `dt-two-brains` dropped (user: "two brains is not required") | — |
| `CE-2503`…`CE-2507` | MF-1 / MF-2 / MF-5 | the generic malfunctions | malfunctions §8b | — |
| `CE-2511` | DT-1 | `Pick` + `$between` (Apply, Uses, VariantForms, PresetInPlace — one draw) · the drone's fault-trigger authoring | `dt-variant-pick` exactly 2 of 4 fault triggers fire · `dt-variant-zero` variant 0 = the first 2 at their lower bounds · `dt-variant-only-faults` a scenario whose ONLY variant content is the faults is prepared and draws | 2503 |
| `CE-2509` | MF-3 | the drone kinds | `dt-mf-*` (§13.8) | 2505, 2508, 2502 |
| `CE-2510` | MF-4 | the judge, `MalfunctionReaction`, the cards | `dt-reaction-met` / `-missed` | 2509 |
| `CE-2512` | DT-2 | `LinkLosses`, `LandingAccuracy`, input `BatteryLeft` + `RouteAdherence` (§9.2c, superseding the `OffRouteMetres` input) + the indicator rows | `dt-link-losses-natural` one natural loss + one injected ⇒ `LinkLosses` 1 · `dt-landing-accuracy` lands 3 m from the pad ⇒ the measure reads 3 ± 0.5 · `dt-battery-margin-na` a fast drain ⇒ battery margin n/a, not failed | 2502, 2509 |
| `CE-2513` | DT-3 | the OSD: ROUTE chip, waypoint marker; ✅ the indicator bars ALREADY draw over the station's view (§9.1, measured) — a frame rail proves they do not cover the OSD's left column, and D1 is updated to the built top-left placement | `dt-osd-route` OFF ROUTE shows outside the corridor (`hud` text) · `dt-osd-bars` the bars show for the man flying through the station (`hud` element) | 2512 |
| `CE-2514` | DT-4 | the pad / joystick read, Mode 1 / 2, calibration, the keyboard map, `Input` on the attempt | `dt-controls-keyboard` a keyboard run records `Input keyboard` and is not offered an ATTI qualification · ⚠ a real transmitter is proved by hand on the Windows session, not by a scenario | — |
| `CE-2515` | DT-5 | the area (levels 0–2), the flight history (§9.6: `FlightLog` + `FlightSegment` records, `dtFlightSegment`), `DroneDebriefController`, the variant on the load + the attempt, Q-2 in the plan, the six training / qualification scenarios | `dt-debrief` the debrief opens as `drone` with one card per malfunction (`training` cue paths) · `dt-repeat-same` "Repeat — same" loads the recorded variant (the same triggers fire at the same delays) · `tr-drone-basic` / `-route` / `-emergency` × training / qualification | 2510, 2512, 2513 |

`TargetInView` moves to slice 2 with observation (the camera's frustum against the target).

### 9.6 The flight history — the drone's current SEGMENT plus sealed SEGMENT RECORDS *(round 12, 🔒 user: "special flight history entities storing the buffer for segments of flight trajectory, new added when current segment buffer is full … allows unlimited trajectory")*

```mermaid
classDiagram
  class AimHistory { <<EXISTING precedent>> the rifle's own ring · recorded · NoScenario }
  class AimedShot { <<EXISTING precedent>> a record ENTITY created with its final value · published once, keyed node + seq }
  class FlightLog { <<NEW unmanaged, on the drone, recorded, NoScenario, ~1.3 KB>> double Origin · ushort Segment · byte Count · byte Sealed · float LastT · float LastX · float LastY · FlightPointArray Points }
  class FlightSegment { <<NEW record ENTITY, unmanaged, recorded, NoScenario, ~1.3 KB>> int DroneNetId · ushort Index · byte Count · int OriginNode · int RecordSeq · double Origin · FlightPointArray Points }
  class FlightPointArray { <<InlineArray 64>> FlightPoint }
  class FlightPoint { <<20 B>> float T · float X · float Y · float Alt · byte Battery · byte Link · byte Phase · byte Events }
  class RemotePilotBehavior { <<EXISTING, grows>> FlightLogs.Step — its own entity }
  class FlightSegmentSeal { <<NEW IPhaseFollowUp, serial>> creates the FlightSegment WITH its final value }
  class DroneDebriefController { <<DT-5>> segments by Index + the current log }
  FlightLog *-- FlightPointArray
  FlightSegment *-- FlightPointArray
  RemotePilotBehavior --> FlightLog : the one writer
  RemotePilotBehavior ..> FlightSegmentSeal : BatchContext.Later when full
  FlightSegmentSeal ..> FlightLog : reads (serial)
  FlightSegmentSeal --> FlightSegment : creates, never changes
  DroneDebriefController ..> FlightSegment
  DroneDebriefController ..> FlightLog
  AimedShot .. FlightSegment : the same record pattern
```
*What the picture shows that prose hid: the drone writes only its own small CURRENT segment; a full one becomes an immutable record entity — so the trajectory is
unlimited, at full resolution, and each sealed segment is recorded and sent exactly once.*

```mermaid
sequenceDiagram
  participant P as the drone's pilot tick (parallel, own entity)
  participant F as FlightSegmentSeal (serial follow-up, same frame)
  participant W as dtFlightSegment (keyed, once)
  P->>P: append a point — the 64th, a TOUCHDOWN, or the exercise leaving Running ⇒ Sealed = 1 · BatchContext.Later(seal, drone)
  F->>F: read the drone's FlightLog (the phase is over) ⇒ CreateEntity + AddComponent(FlightSegment WITH its value: Index, points, DroneNetId)
  F-->>W: published ONCE (node + seq), a copy built from the wire is never re-sent
  P->>P: next tick: Sealed ⇒ clear, Segment + 1, Sealed = 0 — then append as usual
```

| ⭐ the rule | why · basis |
|---|---|
| a point: time since `Origin` (the take-off), x, y, altitude above ground, battery %, link % (255 lost), the phase, an EVENT bit set (take-off · touchdown · link lost / back · malfunction started / ended · GPS lost / back) | everything D3's map and curves draw |
| a point at every EVENT (exact), else every 2 s or after 20 m — ⭐ one fixed resolution, NO compaction | unlimited by segments, so nothing has to be thinned |
| ⭐⭐ the drone writes ONLY its own `FlightLog`; the SEAL is a serial follow-up (`BatchContext.Later`, `ParallelEntities.cs:204` — a code and the entity, no payload ⇒ 0 B) that creates the record WITH its final value | the parallel rule (no cross-entity write, no add-then-write); 📌 `AimedShotSystem.cs:99-100` |
| the drone clears its buffer on the tick AFTER the seal (`Sealed` flag) | the follow-up plays at the end of the same phase, so the next tick always finds it done — deterministic, no handshake |
| a sealed `FlightSegment` NEVER changes | recorded once; no repeated chunk copies; the current log is ~1.3 KB and changes at most every 2 s |
| ⭐ `dtFlightSegment` — keyed (origin node + seq), published ONCE when created; ⭐ the current `FlightLog` has NO topic: it is also SEALED at every TOUCHDOWN and when the exercise leaves Running, so a debrief (which opens after the landing) reads only sealed segments | ⭐ fits coordinator's reservation 256 … 263 exactly (`AllDescriptors.cs:272`, made before §9.6 existed — it counted seven topics + one spare); one topic fewer, no live partial segment on the wire | 📌 `dtAimedShotRecord` 251 (`MarksmanshipTranslators.cs:19`): publish once, references as network ids, a wire copy never re-sent |
| the records live for the run, like the shot records | ⛔ no cleanup system for shot records was found — the same lifetime: the scenario's |
| the debrief / cards read the drone's sealed segments by `DroneNetId`, ordered by `Index` (a same-node live view may add the current log); the path is built ONCE at `Begin` and on a count change | 0 B per steady frame in `Draw` |
| a flight of 10 min at 2 s ≈ 300 points ⇒ 4 sealed segments + the current one | cheap; an hour is ~29 records |

| ⭐ rejected — one line each | |
|---|---|
| one bounded log with compaction (round 11) | caps the resolution of a long flight and rewrites a 2.6 KB value on every compaction |
| the recording's `PositionTrack` | position only; no debrief reads the recording today |
| the pilot creating the segment entity itself | a structural change from the parallel phase — ⛔ the per-entity rule; the follow-up IS the sanctioned door |

⭐ SUCCESS (in `CE-2515`): ① a 30-minute flight is kept whole at full resolution (segments + current); ② every event point is exact to its frame; ③ a sealed
segment never changes and is sent once; ④ 0 B per steady frame (the seal allocates nothing either); ⑤ the sealed segments (a touchdown and the exercise's end seal the partial one) reach the debrief's node
on a split, in order; ⑥ replay restores the same records. Scenario `dt-flight-log` (a long route with a link loss: expect `FlightSegment` records ≥ 2 for the
drone, contiguous `Index` 0…n, an event point with the link-lost bit at the malfunction's start ± one frame, the first point carrying the take-off bit).

**AS BUILT** *(behaviors, `2026-12-05`, CE-2515 slice A; build-state: BUILT — slices B–D remain)* — built as drawn; deviations named, the old text SUPERSEDED where it differs:

| what | as built |
|---|---|
| ids | components `FlightLog` = **92**, `FlightSegment` = **93** (the reserved constants in `GlobalComponentIds.cs`); ordinal `dtFlightSegment` = **263** (the reservation's spare); wire struct `FlightSegmentWire` (`Hrot.Network.NED/FlightSegmentWire.cs`, idl file `hrot-flight`) — the points as parallel lists (time, x, y, altitude, and battery · link · phase · events packed into one int) |
| files | `FDP/Toolkits/Fdp.Toolkits/Motion/FlightLog.cs` (the structs, `FlightLogs.Step` — the one writer — and the serial seal follow-up); the call sits in `RemotePilotBehavior.Pilot` after the link is finalised; `Replication/Map/FlightSegmentTranslators.cs` (egress once per sealed record of this node, ingress builds a copy by key and never sends it on; registered in `SharedTranslatorPack`); `HrotSharedComponentRegistry` registers both components. ⛔ No ownership-group bit and no `BrainReads` declaration: the log has no topic and the pilot reads only its own entity; a record is not a descriptor of an entity (the `AimedShot` pattern) |
| ⚠ SUPERSEDES the class box | `FlightLog` also holds `byte Flags` — the drone's state at its last point (airborne · link lost · GPS lost · malfunction live · started): an EVENT is a change of these bits, so no second pass over the registry is needed. `FlightSegment.OriginNode` / `RecordSeq` are 0 on a local record; the egress allocates the sequence when it sends |
| when it logs | from the FIRST take-off (nothing is written while it has never flown; the first point carries the take-off bit); it is added to the drone WITH its first point (the parallel rule); a grounded drone after a touchdown writes nothing until it takes off again |
| the seal | the 64th point, a touchdown, and the exercise leaving Running (`ExerciseResult.PhaseOf(world, self)` read in the pilot tick — a segment with points, the phase not Running) set `Sealed` and defer `FlightSegmentSeal` through `BatchContext.Later` (at once outside the parallel phase); the next tick clears |
| cue for the scenarios | the verification grammar gained `on: "flight"` (a drone's sealed segments: `segments · contiguous · points · lastIndex · firstPointTakeOff · <event>At · linkLossStartedAt · linkLostLagMs`), read from a `flights` array on the `/combat/shots` reply (`CombatReport.FlightRows`; `EditorVerifyWorld`, `ClusterVerifyWorld`) |

📌 Rails (`DroneStationTests` `CE2515_*`, `EntityDroneTranslatorTests` `CE2515_*`): the point rule and every event bit on its own frame, the 64th and the touchdown seals, the next-tick clear; a 30-minute flight keeps every point; a sealed segment's chunk version and bytes never change; 0 B steady and across a seal; the exercise's end seals; the pilot's own tick (take-off, a link loss within a frame, the touchdown seal) and under `BrainTickSystem`; the wire round-trip and "sent once, a copy never sent on" over real DDS. Scenario `dt-flight-log` (editor, parallel checks, and the split). ⏳ SUCCESS ⑥ (replay restores the same records) is not exercised here.

### 9.7 DT-3 — the OSD's ROUTE chip and next-waypoint marker *(behaviors, `2026-12-05`, CE-2513; build-state: BUILT)*

**INVENTORY** (`scripts/cbm.sh search_graph` `.*(Route|Waypoint).*` Class → 60+, paged: `RoutePlan`/`MapRoute` (the entity), `AuthoredRouteGizmo` (the editor's), the
navigation routes — ⛔ no HUD route element; `.*(Osd|HudGizmo|Project).*` Class → the device HUD gizmos + `CockpitHudProjector` — the ONE world→canvas pinhole
(`CockpitHudProjector.Project`, its fov a constant, no outside caller); grep `RouteAdherence` → `DroneMeasures.cs:158` (`DistanceToRoute`, the polyline rule);
grep `ControlledEntities` in `DroneStationBehavior` → `DroneOf` reads slot 0 only.)

```mermaid
classDiagram
    class DroneStationHudGizmo { <<EXISTING, grows>> RouteChip · WaypointMarker }
    class DroneStationBehavior { <<EXISTING, grows>> st.Route = slot 1 when a RoutePlan }
    class DroneStationState { <<EXISTING, grows>> + Entity Route (appended) }
    class ControlledEntities { <<EXISTING, D-147>> slot 0 drone · slot 1 its ROUTE }
    class ControlEntityVerb { <<EXISTING, CE-2518>> slot arg }
    class RoutePlan { <<EXISTING>> Waypoints · IsLoop }
    class RouteGeometry { <<NEW, Hrot.Core>> Nearest(p, plan, out next) }
    class RouteAdherenceBehavior { <<EXISTING>> DistanceToRoute → RouteGeometry }
    class ViewCanvas { <<EXISTING, grows>> Project(eye, rot, fovY, world) }
    class CockpitHudProjector { <<EXISTING>> Project → ViewCanvas.Project }
    ControlEntityVerb ..> ControlledEntities : the kit's link rule, slot 1
    DroneStationBehavior ..> ControlledEntities : reads
    DroneStationBehavior --> DroneStationState
    DroneStationHudGizmo ..> DroneStationState : st.Drone · st.Route
    DroneStationHudGizmo ..> RouteGeometry
    RouteAdherenceBehavior ..> RouteGeometry
    DroneStationHudGizmo ..> ViewCanvas : the marker
    CockpitHudProjector ..> ViewCanvas
    RouteGeometry ..> RoutePlan
```

*What the picture shows that prose hid: the chip and the measure judge the route by ONE geometry, and the station reaches its route by the SAME pairing that reaches its drone — nothing new is authored on the OSD side.*

```mermaid
sequenceDiagram
    participant K as the kit's link rule
    participant S as DroneStationBehavior (brain)
    participant G as DroneStationHudGizmo
    K->>S: ControlEntity slot 0 = drone, slot 1 = route
    S->>S: st.Drone = slot 0, st.Route = slot 1 (a RoutePlan)
    G->>G: d = RouteGeometry.Nearest(drone xy, plan, out next)
    G->>G: chip: d <= corridor ON ROUTE (green) else OFF ROUTE d m (amber)
    G->>G: marker: ViewCanvas.Project(drone eye, yaw + gimbal pitch, device fov, WP next)
```

| # | decision | why |
|---|---|---|
| DT3-1 | ⭐⭐ **the station's ROUTE is slot 1 of its `ControlledEntities`**, set by the kit's link rule (a second `ControlEntity`, `slot: 1`, `@Route`); the station writes `st.Route` beside `st.Drone` | one pairing for every "the device works with an entity" (D-147); the drone already arrives this way; works with no evaluation running |
| DT3-2 | ⭐⭐ **ONE route geometry** — `RouteGeometry.Nearest` (the polyline distance + the NEXT waypoint = the end of the nearest segment); `RouteAdherence` and the OSD both call it | ruling 9: the chip must never disagree with the judge |
| DT3-3 | ⭐ **the chip** under the heading tape (D1): ON ROUTE (green) within the corridor, OFF ROUTE n m (amber) beyond; the corridor is `RouteAdherenceBehavior.DefaultCorridor` (10 m) | ⚠ a course that authors another corridor is judged by its own while the chip keeps 10 m — named, not hidden |
| DT3-4 | ⭐ **the marker**: a gold diamond where the next waypoint is in the picture (`ViewCanvas.Project`, the cockpit's pinhole given the device's fov), "WP n" and its horizontal distance; a waypoint behind the camera draws nothing | the cockpit HUD's projection, generalised (its constant fov now an argument) |
| DT3-5 | ⭐ **no route ⇒ neither is drawn** (D1's grey "next WP" state has no meaning without a route) | deviation from D1, named |
| DT3-6 | ⭐ 0 B per steady frame: the texts cached per value (the gizmo's `Cached` pattern) | the hot-path rule |

Rejected: the OSD finds the `RouteAdherence` measure of its operator — couples the OSD to the evaluation, and the measure's params need not exist on the node drawing the OSD · the zones in order (DR-11) — superseded by §9.2c · a new `StationRoute` component — a second pairing beside D-147's.

⭐ **AS BUILT (`2026-12-05`)** — as designed. `RouteGeometry` (`Hrot.Core/Components/Map/RouteGeometry.cs`), `ViewCanvas.Project` (GizmoMap contracts; `CockpitHudProjector.Project` now calls it),
`DroneStationState.Route` + `DroneStationBehavior.RouteOf`, the gizmo's `RouteChip` / `WaypointMarker` (D1's numbers: the chip 104 × 20 centred at y 64, baseline 78.5; the
diamond 11 px, "WP n" at +16 / +9, the distance at +16 / +24 — mockup px), the kit's link rule's second act. Fidelity: the layout is MEASURED by the rails against D1's numbers;
⚠ no rendered side-by-side (no frame rail renders the drone OSD to an image). Measured on the way:

| | |
|---|---|
| the bars over the station | `hud.own-evaluation` holds the kit's three HUD indicators **and** the host evaluation's own row (`tr-flow-eval`): 4 rows — `dt-osd-bars` asserts the kit's rows by name |
| `HROT_WORLD_GUARD=1` and the 0 B rails | ⚠ the guard allocates (192 B per frame) in EVERY device HUD's 0 B rail (binoculars, rifle, designator, rangefinder, control units, the drone station…), with or without this change — the 0 B rails are judged with the parallel + read checks only |

Rails `DroneStationHudGizmoTests.CE2513_*` (red-proved); scenarios `dt-osd-route`, `dt-osd-bars` (editor, strict).

### 9.8 DT-4 — the controls: stick keys, Mode 1 / 2, calibration, `Input` on the attempt *(behaviors, `2026-12-05`, CE-2514; build-state: READY-TO-BUILD — DT4-6 approved)*

**INVENTORY** (`scripts/cbm.sh search_graph`: `.*(Gamepad|Joystick).*` → 34 (the `MapGamepad` enums, `IInputProvider`, `RaylibInputProvider`, the SD-S2 design §3.13c — ⛔ no joystick class); `.*Keymap.*` Class → `Keymap` · `KeymapReader` · `KeymapConflict` · `KeymapEntry` (+ tests); `.*InputProvider.*` Class → `RaylibInputProvider` + three test doubles; `.*(ControlSetting|StickMode|Calibrat).*` Class → none; grep `GamepadAxis` · `DeviceAxis(` · `DeclareDeviceType` · `AttemptRecord` · `AudioSettings`; coverage cannot be checked — no `check_index_coverage` in the CLI):

| seam | as it is | file |
|---|---|---|
| ⭐ the pad read — ⛔ §9.1's "no production pad read" is STALE | `IInputProvider.GamepadAvailable / GamepadAxis / GamepadButtonDown` (SD-S2a), Raylib-backed (pad 0) | `IInputProvider.cs:39-55`, `RaylibInputProvider.cs:46-49` |
| one deadzone for every pad axis | `KeymapReader.PadDeadzone` 0.15, rescaled | `KeymapReader.cs:85, 141-150` |
| the device's sticks — Mode 2 BY CONSTRUCTION | the device place maps left X / Y → axes 0 / 1, right X / Y → 2 / 3; the drone station's axes are YAW 0 · THROTTLE 1 · ROLL 2 · PITCH 3 | `EmbodiedKeys.cs:248-252`, `DroneStationState.cs:69` |
| a device TYPE's own key place | `DeclareDeviceType` declares one Press row per element with a `Hotkey`; ⛔ an AXIS element is skipped (no keys) | `EmbodiedKeys.cs:117-131`, `VirtualPanelAdapter.cs:196-215` |
| the axes reach the device | `VirtualPanelAdapter` → `Encoder.SetAxis(bound, a, DeviceAxis(a))`, the primary device only | `VirtualPanelAdapter.cs:186-189` |
| a per-user settings file | `AudioSettings` → `audio.json` in `UserFiles`, never in the scenario, a bad file ⇒ defaults | `AudioSettings.cs` |
| the attempt | `AttemptRecord` (schema 2): no input field | `Records.cs:52-79` |

```mermaid
classDiagram
    class DeviceElementDto { <<EXISTING, grows>> + PlusKey · MinusKey (an Axis's keys) }
    class EmbodiedKeys { <<EXISTING, grows>> DeclareDeviceType: two Axis rows per keyed axis }
    class VirtualPanelAdapter { <<EXISTING, grows>> axis = pad row + the type's key rows · notes the SOURCE }
    class DeviceDefDto { <<EXISTING, grows>> + RcSticks (Mode 1 / 2 applies) }
    class ControlSettings { <<NEW, Hrot.Presentation>> StickMode 1|2 · PadCalibration · controls.json }
    class PadCalibration { <<NEW>> per axis: Min · Centre · Max }
    class KeymapReader { <<EXISTING, grows>> pad axis = calibrate → deadzone }
    class DroneControlsWindow { <<NEW, D4>> input · mode · live sticks · Calibrate · key map · cap }
    class StationInput { <<NEW>> Keyboard · Gamepad — what moved the sticks this run }
    class AttemptRecord { <<EXISTING, grows>> + Input "keyboard" | "gamepad" | "" }
    ControlSettings --> PadCalibration
    KeymapReader ..> PadCalibration : applies
    VirtualPanelAdapter ..> ControlSettings : StickMode when RcSticks
    VirtualPanelAdapter ..> StationInput : writes
    DroneControlsWindow ..> ControlSettings : edits, saves
    EmbodiedKeys ..> DeviceElementDto
    AttemptRecord ..> StationInput : stamped at record
```
*What the picture shows that prose hid: nothing new reads a pad — the work is the two MAPPINGS in front of the one existing read (keys onto an axis, Mode 1 onto a stick) and one fact carried to the attempt.*

```mermaid
sequenceDiagram
    participant P as IInputProvider (pad / keys)
    participant K as KeymapReader
    participant V as VirtualPanelAdapter
    participant E as DeviceInputEncoder
    participant S as DroneStationBehavior
    P->>K: raw axis
    K->>K: calibrate (ControlSettings) → deadzone
    V->>K: DeviceAxis(a) (pad) + type key rows (W/S …)
    V->>V: Mode 1 and RcSticks ⇒ swap axes 1 ⇄ 3 · note source
    V->>E: SetAxis(station, a, v)
    E->>S: DeviceInput.Axes (YAW · THROTTLE · ROLL · PITCH)
```

| # | decision | why |
|---|---|---|
| DT4-1 | ⭐⭐ **keys on an axis are DATA on the element** — `DeviceElementDto.Axis(name, plusKey, minusKey)`; `DeclareDeviceType` declares a +1 and a −1 Axis row on the type's place, read beside the pad | ONE mechanism for every device type's keys (D-124); rebindable and listed in the Keyboard shortcuts window like every row; the type's place already shadows the body's WASD while the device is viewed |
| DT4-2 | ⭐ the drone station's keys: **W/S pitch · A/D roll · Q/E yaw · R/F climb**; the mode buttons keep their letters (P · Enter · T · L · H · G) | §5's map; ⚠ deviation: "number keys = modes" → the existing letters (already in the HUD chips and scenarios) |
| DT4-3 | ⭐⭐ **Mode 2 is the default and is what the axes already mean**; Mode 1 swaps the two stick Y axes (THROTTLE ⇄ PITCH) for a type marked `RcSticks` — applied where the pad meets the encoder, nowhere in the sim | the sim never knows the mode; the FCU and other devices are untouched by construction |
| DT4-4 | ⭐ **calibration per pad axis** (min, centre, max — "move both sticks to every corner, let go, Done") in `ControlSettings` (`controls.json`, the `AudioSettings` pattern); `KeymapReader` applies it before the ONE deadzone | a transmitter's sticks rarely span exactly −1…+1 or rest at 0; one place for every pad axis |
| DT4-5 | ⭐ **`Input` on the attempt**: `gamepad` when a pad stick moved the station during the run, else `keyboard`; `""` for a run with no station | the debrief and the instructor see how it was flown; Q-4's cap keys on it |
| DT4-6 | ⭐ **APPROVED `2026-12-05` (🔒 user: "Both approved, go ahead") — both halves.** **the keyboard cap (Q-4)**: a plan step that needs stick input (`needsSticks`) is not offered while the station has no pad connected, and a `keyboard` attempt of such a step does not count toward its level | the rule binds to slice C's area / plan (CE-2515 C) — the flag and the check are built here, the steps that carry it there |
| DT4-7 | ⭐ **D4** — a `Drone controls` window (the mockup's panel): input and its state · stick mode · both sticks live · switch assignments · Calibrate · the key map · the cap notice | the mockup is the acceptance spec (R-4138); a frame rail measures its layout |

Rejected: a joystick API beside Raylib's gamepad — an RC transmitter in USB-joystick mode reaches Raylib as a gamepad only when SDL's mapping knows it; that is proved BY HAND on the Windows session (DR-13), not designed around · Mode 1 in the sim (a `RemoteControl` field) — the sim would carry a presentation preference · a separate keyboard adapter behaviour — a second path to the same axes (ruling 9).

**AS BUILT** *(behaviors, `2026-12-05`, CE-2514; build-state: DT4-1…5 and DT4-7 BUILT — DT4-6 (the keyboard cap) pending with CE-2515 C)* — built as drawn; the deviations and the measured facts:

| decision | as built (files) |
|---|---|
| DT4-1 | `DeviceElementDto.PlusKey / MinusKey` + `Axis(name, plusKey, minusKey, min, max)` (`DeviceDefDto.cs`); `EmbodiedKeys.DeclareDeviceType` declares a +1 and a −1 Axis row per keyed axis on the type's place; `VirtualPanelAdapter` sums the type's key value into the pad value of that axis and clamps to −1…+1 before `SetAxis`; the rows show in Keyboard shortcuts like every other row, a rebind is kept |
| DT4-2 ⭐ **signs, MEASURED from `DroneStationBehavior`** | Forward = pitch, Lateral = **−roll** (roll + is RIGHT), Yaw = **−yaw** (yaw + is clockwise), Vertical = throttle (+ climbs) ⇒ **W, D, E, R are +1; S, A, Q, F are −1** (`NedTkbCatalog.cs`, drone station). Rail: `PossessionStationTests.DroneControls.cs` |
| DT4-3 | `DeviceDefDto.RcSticks` (the drone station sets it); the adapter reads pad axis 3 for device axis 1 and the reverse when `ControlSettings.StickMode == 1` — the pad only, the keys unchanged, Mode 2 is the identity |
| DT4-4 | `Hrot.Presentation/Controls/ControlSettings.cs` — `ControlSettings` (`controls.json` in `UserFiles`, the `AudioSettings` pattern, one instance per path via `ControlPreferences`), `PadCalibration`, `AxisCalibration` (Min → −1, Centre → 0, Max → +1, piecewise linear, clamped; a file out of order is the ideal pad). ⚠ **deviation:** `KeymapReader` lives in FDP and cannot see Hrot, so the calibration enters through the new `IPadCalibration` interface (`KeymapReader.PadCalibration`); `ControlSettings` implements it and `FpsCameraDriver` forwards it to both readers. Calibration is applied BEFORE the one deadzone |
| DT4-5 | `PossessionStation.InputKind` (`gamepad` once a pad stick, after calibration + deadzone, was non-zero on the primary bound device; sticky for the run; kept when the possession ends) + `ResetInputKind()`; `TrainingStationServices` → `TrainingFlowEnv.InputKind / ResetInput` (`PassesInputKind` forwarding rail, as `PassesManageEpisode`); both drafts set `AttemptDraft.Input`; `TrainingService.Build` copies it to `AttemptRecord.Input` (schema stays 2, additive). The editor host prefers a controlling scripted station (`ScriptedStation.InputKind` = "keyboard"), else the possession station; the CGF host passes nothing (headless: `""`). Cue path `lastAttempt.input` (`TrainingCue.cs`) |
| DT4-7 | `Hrot.Presentation/Windows/DroneControlsWindow.cs` (opened from `ControlsMenu.Register` — Settings ▸ Controls…); frame rail `DroneControlsWindowFrameRail` measures the item rects |

⭐ **D4 as built vs the mockup (side by side, frame rendered under Xvfb, `HROT_RAIL_SHOTS`, never committed):** the layout matches (Input · Stick mode rows, the two 150 × 150 sticks 230 px apart with LEFT / RIGHT captions and live axis values, the Switches column at x + 520, Calibrate under it, the two-column key map, the amber cap line, Done bottom right). ⚠ **deviations, named:** ① the switches column lists the PAD's buttons (A power · B arm · X take off · Y land · LB return home · RB camera tilt up) — the mockup's SA / SB / SF / S1 transmitter labels and their live positions are not built (the adapter reads a gamepad's buttons; a switch-position readout needs a transmitter to measure first); ② Calibrate covers the four STICK axes (corners, centre, Done → saved, Reset), not the switches; ③ the keys are plain text, not keycaps, and the cap notice is an amber line, not a boxed row (ImGui's text-only closest build); ④ the input line names the device and its calibrated state, not "calibrated 3 days ago"; ⑤ the key map's modes row is the station's real letters (P · Enter · T / L · H), not "1 2 3" (DT4-2). The window is opened from Settings ▸ Controls…; the station does not open it by itself (the mockup's "opens by itself when the transmitter is new" is not built).

⚠ **Not proved:** a real RC transmitter in USB-joystick mode reaching Raylib as a gamepad — proved BY HAND on the Windows session (DR-13), never by a rail or a scenario.

### 9.9 DT-5 slice B — the run's DRAW on the attempt, and "Repeat — same" *(behaviors, `2026-12-05`, CE-2515 B; build-state: READY-TO-BUILD — 🔒 user: "Both approved, go ahead", superseding DR-12's scenario-load plan)*

**INVENTORY** (grep + reads; `scripts/cbm.sh search_graph` `.*(Episode|Variant|Draw).*` Class (first page, paged) → `EpisodeSpec`, `EpisodeRunStamp`, `EpisodeTag`, `EpisodeAttempt`, `CgfEpisodeLoadHandler`, `EpisodeRemoval`, … and UI `*Drawer`s — ⛔ no draw/salt type; coverage cannot be checked — no `check_index_coverage` in the CLI):

| seam | as it is | file |
|---|---|---|
| ⭐ a macro's random draw | `ScenarioParams.Prepare(…, variant, salt)` → `ScenarioVariants.Apply(dom, variant, salt)`; inside a macro the salt is the INSTANCE GUID | `MacroExpander.cs:114`, `ScenarioParams.cs:30-34` |
| the variant | ⭐ the HOST scenario's (`ScenarioDescriptionResident` args) — one per run, the same for every episode | `MacroExpansionSystem.cs:425-427` |
| the instance GUID | DERIVED from the episode id: `EntityGuidDerivation.Derive(episodeId, "episode-course:" + course)` ⇒ every episode draws differently; ⚠ it is also the instance's IDENTITY (child GUIDs derive from it, SR-167) and a kept stop leaves the instance alive (§42 EP-21) ⇒ it cannot be reused | `CgfEpisodeLoadHandler.cs:154`, `MacroExpander.cs:70, 130` |
| the start | `TrainingFlow.TickStarting` — a fresh `EpisodeId`, `EpisodeSpec(id, null, course, at, args, true)` | `TrainingFlow.Episodes.cs:379-391` |
| the attempt's run | `EpisodeRunStamp(RunId, Course, Args, ArgsHash, Host, Lane, EpisodeId)` — ⛔ no draw | `Records.cs:20-21`, `TrainingFlow.Episodes.cs:218-219` |
| Repeat / Next | `StationSession.CloseAndChoose(step)` — the same step again, a NEW draw | `StationSession.cs:280-286` |
| a scenario drives the flow | `do.training.{choose,start,closeDebrief,…}` — the SAME call a button makes | `ScenarioVerification.cs:1964-1990` |

```mermaid
classDiagram
    class EpisodeDraw { <<NEW, Fdp.Toolkits value>> int Variant · Guid Salt }
    class EpisodeSpec { <<EXISTING, grows>> + EpisodeDraw? Draw }
    class MacroInstance { <<EXISTING record, grows>> + Guid? DrawSalt · int? DrawVariant (init-only) }
    class CgfEpisodeLoadHandler { <<EXISTING, grows>> spec.Draw ⇒ onto the MacroInstance }
    class MacroExpansionSystem { <<EXISTING, grows>> draw = mi.Draw* ?? (host variant, instance guid) }
    class MacroExpander { <<EXISTING, grows>> Flatten carries drawSalt beside instanceGuid }
    class EpisodeRunStamp { <<EXISTING, grows>> + int? Variant · Guid? Salt (the draw it RAN) }
    class TrainingFlow { <<EXISTING, grows>> RepeatSame() · _repeatDraw → TickStarting }
    class StationSession { <<EXISTING, grows>> RepeatSame() = CloseDebrief + same step + the draw }
    TrainingFlow ..> EpisodeSpec : builds (Draw when repeating)
    CgfEpisodeLoadHandler ..> EpisodeSpec : reads
    CgfEpisodeLoadHandler ..> MacroInstance : creates WITH the draw
    MacroExpansionSystem ..> MacroInstance : reads
    MacroExpansionSystem ..> MacroExpander : Expand(…, variant, drawSalt)
    TrainingFlow ..> EpisodeRunStamp : stamps the draw
    StationSession ..> TrainingFlow
    EpisodeSpec --> EpisodeDraw
```
*What the picture shows that prose hid: the draw's salt is SEPARATED from the instance's identity — the identity stays fresh per episode (no GUID collision with a kept instance), only the draw repeats.*

```mermaid
sequenceDiagram
    participant D as Debrief (Repeat — same)
    participant S as StationSession
    participant F as TrainingFlow
    participant H as CgfEpisodeLoadHandler (owner)
    participant X as MacroExpansionSystem
    D->>S: RepeatSame()
    S->>F: CloseDebrief, then Choose(the same step) with _repeatDraw = last attempt's (Variant, Salt)
    F->>F: Start → TickStarting: EpisodeSpec(new id, course, at, args, Draw)
    F->>H: ManageEpisode(spec)
    H->>X: MacroInstance { DrawSalt, DrawVariant } (a fresh instance GUID)
    X->>X: Prepare(…, DrawVariant, DrawSalt) ⇒ the same Pick / $between choices
    F->>F: the attempt's EpisodeRunStamp records (Variant, Salt) — equal to the first
```

| # | decision | why |
|---|---|---|
| DB-1 | ⭐⭐ **the DRAW is (variant, salt)** and the attempt records BOTH on its `EpisodeRunStamp` — the one it RAN: an override when repeating, else (the host's variant, the derived instance GUID) | the variant alone cannot reproduce an episode: the salt differs per episode (measured, `CgfEpisodeLoadHandler.cs:154`) |
| DB-2 | ⭐⭐ **the salt is not the identity**: `MacroInstance.DrawSalt` / `DrawVariant` (nullable, init-only — the component stays immutable) override ONLY the draw; the instance GUID stays derived from the NEW episode id | a kept instance (EP-21) holds the old GUID — reusing it collides; child identity (SR-167) must stay per episode |
| DB-3 | ⭐ **every draw in the expansion uses the draw salt** — a nested macro's draw salt derives from the draw salt as its GUID derives from the instance GUID | a kit that nests a `Pick` group in a child macro repeats too |
| DB-4 | ⭐ **"Repeat — same"** = `StationSession.RepeatSame()`: close the debrief, choose the SAME step, start it with the last attempt's draw; "Repeat — new faults" stays `CloseAndChoose` (a fresh draw) | one start path; the button is the debrief's (slice D) |
| DB-5 | ⭐ a scenario's `do.training.repeatSame` = the same call (the `closeDebrief` row's shape) | R-4277: the scenario presses what the trainee presses |
| DB-6 | ⭐ old records read `Variant` / `Salt` null ⇒ "Repeat — same" is refused for them ("this attempt did not record its draw") | additive JSON (schema unchanged); no guessing |

Rejected: reuse the episode id or the instance GUID — collides with a kept instance and with child identity · a per-episode seed input — SR-101: the variant IS the randomness · putting the draw in the args JSON (`$salt`) — args are the AUTHOR's, and the args hash would change between "same" runs.

**SUCCESS** ① a rail: one kit expanded twice with the same draw (two instance GUIDs) ⇒ identical picks and `$between` values; with two derived salts ⇒ they differ (seeded so they do) · ② the flow rail: `RepeatSame` puts the last stamp's draw on the next `EpisodeSpec`; the new stamp equals it · ③ the record round-trips (JSON) and an old record refuses · ④ `dt-repeat-same`: a drone course episode run, debrief closed with `repeatSame`, run again — the same malfunction KINDS start at the same delays after take-off (± one frame), on the editor and the split.


**AS BUILT** *(behaviors, `2026-12-06`, CE-2515 slice B; build-state: BUILT — slices C–D remain)* — built as drawn, with these deviations (the earlier text above is superseded where it differs):

| decision | as built (files) |
|---|---|
| DB-2 draw ≠ identity | `MacroExpander.Expand(…, drawSalt)` carried beside `instanceGuid` through `Flatten`; a nested macro's draw salt = `SliceExpander.ChildGuid(drawSalt, "macro:", local)` (DB-3). `MacroInstance.DrawSalt` / `DrawVariant` (init-only, never saved: an episode instance is transient and `MacroInstanceTranslator` writes only Macro / Args); the three `Expand` calls in `MacroExpansionSystem` use `mi.DrawVariant ?? VariantOf(repo)` and `mi.DrawSalt`. `EpisodeSpec.Draw` (`EpisodeDraw(Variant, Salt)`, `Variant −1` = the host's) travels the intent → master → node DTOs (`ManageEpisodePayloadDto` / `NodeEpisodePayloadDto` gain `DrawVariant` / `DrawSalt`, absent from an older sender) → `CgfEpisodeLoadHandler.PrepareCourseEpisode` → `MacroInstanceRequest.Build`. ONE helper derives the instance GUID: `EpisodeCourseIdentity.InstanceGuid` (the handler and the flow's stamp both call it) |
| ⚠ **deviation 1 — the kit is not nested, it is INSERTED** | the drone kit is inserted at run time by the course's `MemberEvaluation` (`MacroInsertion.Request`), a separate instance whose GUID derives from the tick — so the course instance's draw reached the course only. The draw now also travels on the episode's own `EpisodeTag` (`DrawSalt`, `DrawVariant`, copied by the expander onto every child; recorded, no migration), and `MacroInsertion.Request` derives the inserted instance's draw salt / variant from the INSERTER's own tag. ⛔ The first build read the instance entity's `MacroInstance` instead — `HROT_READ_CHECK` refused it (a cross-entity read in the parallel phase), which is why the tag carries it |
| DB-1 the stamp | `EpisodeRunStamp(…, int? Variant, Guid? **DrawSeed**)` — ⚠ **deviation 2: `DrawSeed`, not `Salt`** — the store's secret-shape rail (`StoreRails.Pin_Never_Readable`) forbids any public member named *salt* in the training assemblies. The flow stamps the draw it RAN: the armed override, else (`HostVariantOf(world)`, the derived instance GUID); `HostVariantOf` is **−1 when the station's world cannot see the variant** (the load stamps it on the brain only) and the owner then draws under its own host variant |
| DB-4 / DB-6 | `TrainingFlow.RepeatSame()` (Debriefing only; refuses `NoDrawRecorded` = "this attempt did not record its draw" when the stamp holds no seed; arms `_repeatDraw` for the SAME step — `Choose` of another step drops it; `TickStarting` puts it on the spec and uses it ONCE); `StationSession.RepeatSame()` queues the choice as `CloseAndChoose` does |
| DB-5 | scenario row `training: { repeatSame: true }` (`ScenarioChecks.FlowVerbs`, `ScenarioVerification`) |
| SUCCESS ④ — the grammar added | `EpisodeFaultLog` (verification only; fed every frame): per episode, the first frame its drone stood above 2 m and each malfunction row's start. Cues: `flow(n).episode(i).faults` (`kind@delay;…`), `flow(n).episode(i).faultsSameAs(j)`, and `trainee(k).attempt(i).drawSeed / drawVariant`. ⚠ **deviation 3: the tolerance is ±0.25 s, not ±0.05 s** — 📐 measured: the same two faults, delays 13.09 / 17.24 s vs 13.08 / 17.15 s on the editor (Δ 0.01, 0.09), 6.08 / 8.22 vs 6.17 / 8.22 on the split (Δ 0.09), and one earlier split run above ±0.15 s: the sim step is dynamic, a trigger's `delay` fires on the first tick at or after its time. The DRAWN delays are exactly equal (the expander rail, `MacroExpanderTests`) |
| kit | `macros/training/drone/basic-route-faults` (the basic-route kit + five fault triggers, Pick 2 of 5, `when` the drone is above 2 m, `delay` `$between [5, 20]`) and `…-faults-course`; plan step D-2 (`training/plans/dt-courses.json`) with host `training/drone/dt-repeat-same-host`; scenario `dt-repeat-same` (self-training screens: login, choose, start, fly, give up, **repeatSame**, choose, start, fly) — all generated by `scripts/gen-drone-course.py` |


### 9.10 DT-5 slice C — the drone area, the plan, Q-2 and the keyboard cap *(behaviors, `2026-12-05`, CE-2515 C + CE-2514 DT4-6; build-state: READY-TO-BUILD — 🔒 user: "Both approved, go ahead")*

**INVENTORY** (reads + grep; `scripts/cbm.sh search_graph` `.*(Unlock|Counted|Plan(Step|Part)).*` Class → `UnlockParser`, `UnlockEvaluator`, `UnlockClause`, `UnlockResult`, `Counted`, `PlanStep`, `PlanPart` (`RuleContext` is a record — read, not listed); coverage cannot be checked — no `check_index_coverage` in the CLI):

| seam | as it is | file |
|---|---|---|
| an area | `training/areas.json`: id, levels, skills, params | e.g. `navigation` |
| a plan | `training/plans/*.json`: parts → steps; a step's `run` = an episode (course + host + args) and its `unlock` | `fc-courses.json`, `Definitions.cs:52-75` |
| the unlock grammar | `always · released · stepPassed · partComplete · levelHeld · proficiency · allOf · anyOf` — parsed once, evaluated from scratch (R-2) | `UnlockParser.cs:30-58`, `UnlockEvaluator.cs:10-44` |
| what counts | `Counted.IsCounted(a)` = Go or NoGo (RE-2) — the ONE gate every level / proficiency rule reads | `Counted.cs:11` |
| a drawn fault | a `Trigger` entity with `Pick {group, count}` and `$between` params (DT-1) | `scenarios/tests/dt-variant-pick` |
| a trigger's timing | `when` (a property match) then `Delay` | `TriggerBehavior.cs:119, 357` |
| the drone course kit | `scripts/gen-drone-course.py` — today its malfunctions come from the CHECKS' `do` rows (a verify-only injection) | `gen-drone-course.py:304` |

```mermaid
classDiagram
    class Area_drone { <<NEW data, areas.json>> levels 0–2 · skills flight / route / emergencies }
    class Plan_dr_basic { <<NEW data, plans/dr-basic.json>> 6 steps: basic · route · emergency × training / qualification }
    class DroneKit { <<EXISTING generator, grows>> fault triggers: Pick "faults" N · when airborne · Delay $between }
    class PlanStep { <<EXISTING, grows>> + bool NeedsSticks }
    class MetMalfunctions { <<NEW UnlockClause>> kinds[] — every kind met in a counted attempt }
    class AttemptRecord { <<EXISTING, grows>> + string[] Malfunctions (kinds met) · + string Uncounted (why it does not count) }
    class Counted { <<EXISTING, grows>> IsCounted = Go/NoGo AND Uncounted empty }
    class StationOffer { <<EXISTING offer path, grows>> NeedsSticks and no pad ⇒ locked "needs stick input" }
    Plan_dr_basic ..> DroneKit : run.episode
    Plan_dr_basic ..> PlanStep
    PlanStep ..> MetMalfunctions : a qualification's unlock
    MetMalfunctions ..> AttemptRecord : reads Malfunctions
    Counted ..> AttemptRecord : reads Uncounted
    StationOffer ..> PlanStep : NeedsSticks
```
*What the picture shows that prose hid: both rules land on what ALREADY gates everything — an unlock clause and `IsCounted` — so no level, proficiency or recommendation code learns about drones or keyboards.*

```mermaid
sequenceDiagram
    participant F as TrainingFlow (station)
    participant S as TrainingService
    participant R as Rules (Counted / UnlockEvaluator)
    F->>S: RecordAttempt(draft: Input, Malfunctions met)
    S->>S: step.NeedsSticks and Input == keyboard ⇒ Uncounted = "keyboard on a stick step"
    S->>R: progress, levels, unlocks (from scratch)
    R->>R: IsCounted skips Uncounted · metMalfunctions over counted attempts
    F->>S: GetOffer — NeedsSticks and no pad at this station ⇒ locked, "needs stick input"
```

| # | decision | why |
|---|---|---|
| DC-1 | ⭐ **the `drone` area** — levels 0 Familiarisation · 1 Basic · 2 Qualified (§3; level 3 is slice 2); skills `drone.flight` · `drone.route` · `drone.emergencies` (the kit's indicators name them) | §3, §6 |
| DC-2 | ⭐ **one plan `dr-basic`**, six steps: `DR-BASIC-T/Q` · `DR-ROUTE-T/Q` · `DR-EMERG-T/Q` (training / qualification), each an EPISODE of the drone course kit with args (route, faults on/off, count) | §6 ⑤; the kit is the one course (§9.2c) |
| DC-3 | ⭐⭐ **malfunctions are KIT content**: one fault trigger per kind (`drone.link-loss · gps-loss · fast-drain · motor-failure · wind-gust`), `Pick {group "faults", count N}`, `when` the drone is airborne, `Delay $between [a, b]`; N = 1–2 in training, 2 in qualification (Q-3) | DB-1's draw then reproduces them; no verify-only injection |
| DC-4 | ⭐⭐ **Q-2 = `metMalfunctions: [kinds…]`**, a new clause: met when every kind appears in the `Malfunctions` of a COUNTED attempt of this trainee; the qualification's unlock lists the kinds its kit can draw | an unlock clause, evaluated from scratch (R-2) — no stored flag |
| DC-5 | ⭐ **`AttemptRecord.Malfunctions`** — the kinds that STARTED on his drone in the run (the drone's `Malfunctions` rows, read by the flow at the attempt's end) | the evidence DC-4 reads; also the debrief's list (slice D) |
| DC-6 | ⭐⭐ **DT4-6 counting half: `AttemptRecord.Uncounted`** (a reason, empty = counts); the service sets it when the step `NeedsSticks` and the draft's `Input` is `keyboard`; `IsCounted` = Go/NoGo AND `Uncounted` empty | ONE gate — every rule already reads `IsCounted` |
| DC-7 | ⭐ **DT4-6 offer half**: the station's offer shows a `NeedsSticks` step LOCKED with "needs stick input" while the station has no pad (`GamepadAvailable`) | the user's lean: never offer a run that cannot count |
| DC-8 | ⭐ `NeedsSticks` is on the ATTI steps only: `DR-ROUTE-Q` and `DR-EMERG-Q` (level 2 manual rows, §3) | Q-4: keyboard reaches level 2 assisted |

Rejected: a drone-specific "met" counter in the progress cache — a stored flag (R-2 forbids) · dropping keyboard attempts — the trainee and instructor must still see them · locking by a station setting — the pad's presence is the fact.

**SUCCESS** ① `UnlockParser` / `UnlockEvaluator` rails for `metMalfunctions` (met / one kind missing / only in an uncounted attempt ⇒ not met) · ② `Counted` rail: an `Uncounted` Go does not raise the level · ③ the service rail: `NeedsSticks` + keyboard ⇒ `Uncounted` set; gamepad ⇒ empty · ④ the offer rail: no pad ⇒ locked with the reason · ⑤ the seed rails (`SeedRails.Seed_RepoTreeIsValid`) green with the new area and plan · ⑥ scenarios `tr-drone-basic` / `-route` / `-emergency` × training / qualification (six), each with expect rows; `dt-controls-keyboard` gains "not offered an ATTI qualification" (DT4-6) · ⑦ editor + split for each.


**AS BUILT** *(behaviors, `2026-12-06`, CE-2515 C + CE-2514 DT4-6; build-state: BUILT — slice D remains)* — as drawn, with these deviations (the table above is superseded where it differs):

| decision | as built |
|---|---|
| DC-1 ⚠ deviation | the `drone` area ALREADY existed in `training/areas.json` (levels Basic / Qualified; skills **`drone.fly` · `drone.manage` · `drone.emergencies`** — the kit's indicators use exactly these): kept, nothing added; the design's `flight` / `route` names are NOT used |
| DC-2 / DC-3 | `training/plans/dr-basic.json`, six steps; the T steps unlock in order (`stepPassed`), each Q needs its T (`DR-EMERG-Q` also `metMalfunctions` over all five kinds); Q steps are kind `rehearsal` (a counted rehearsal Go is what raises the level). ⚠ **one course macro per step** (`macros/training/drone/dr-<step>-course`, host `scenarios/training/drone/dr-<step>-host`): the flow finds an instructor-led attempt's step BY ITS COURSE, so two steps over one course would be ambiguous. Faults reuse slice B's generator code: kit `basic-route` (no faults) · `basic-route-fault1` (the SAME triggers, `Pick` count 1) · `basic-route-faults` (count 2) — the "args" are the kit chosen by the course, not macro params |
| DC-4 | `MetMalfunctions(string[] Kinds)` (`UnlockClause`, `UnlockParser` `"metMalfunctions"`, `UnlockEvaluator`): the union over COUNTED attempts |
| DC-5 | `AttemptDraft.Malfunctions` / `AttemptRecord.Malfunctions`; the flow reads the drone's `Malfunctions` rows (`StartedAt >= the attempt's SimStart`, named by `MalfunctionKinds`) in `BuildEpisodeDraft`, where the draft is built — the course is still standing for a judged stop, so the drone is readable; an attempt whose course is already GONE (aborted) reads empty and counts nowhere. The drone is found by the episode's tag (one kit per trainee). The scenario-path draft (mode A) reads none |
| DC-6 | `AttemptRecord.Uncounted`; `TrainingService.Build` sets `"keyboard on a stick step"` when the step `NeedsSticks` (carried on `StartedAttempt` from the plan — `StepInfo` needed no change) and `Input == "keyboard"`; `Counted.IsCounted` = Go/NoGo AND `Uncounted` empty; ⭐ `RuleContext.Passed` was the one rule that read `Outcome == Go` directly — it now goes through `IsCounted` |
| DC-7 | `PlanStep.NeedsSticks` (omitted from JSON when false: no existing plan file changed) → `OfferStep.NeedsSticks`; the station: `TrainingStationServices` / `TrainingFlowEnv.PadConnected`, forwarded (`PassesInputKind` now also requires it — asserted in BOTH forwarding rails), both hosts through `StationInput.HasPad` (the possession's input provider, else the process's first gamepad; a headless host has none); `TrainingFlow.Choose` refuses "needs stick input" (`StepLocked`), `StationSession.Offer` shows such a step `Locked` with that Why. The scripted station reports no pad |
| cues | `lastAttempt.malfunctions` (`;`-joined), `lastAttempt.uncounted`; `trainee(k).step(id).state` reads `locked` for a stick step while seat 1 has no pad; the `history` row's attempts take `malfunctions` |
| scenarios | `tr-drone-basic-t` · `-route-t` · `-emergency-t` fly the course by keys on the self-training screens and expect the attempt (step, `Input keyboard`, counted; emergency: a drawn kind on it); `tr-drone-basic-q` (locked until its T passes) · `-route-q` · `-emergency-q` (T / faults seeded by `history`: the unlock holds, only the pad lock refuses "needs stick input") — ⚠ the Q steps are not flown: a stick step cannot be flown without a pad, and the scripted station has none; `dt-controls-keyboard` expects step `D-ATTI-Q` (needsSticks) reads `locked` |


## 10. How a malfunction is injected into the device logic — end to end *(🔒 user, `2026-12-04`: "focus on the technical side of how the malfunctions will be injected into the device logic. And explain how it will work.")*

### 10.1 The path *(reconciled, round 10)*

```mermaid
sequenceDiagram
  participant L as load (Apply)
  participant T as trigger (brain)
  participant P as the drone's pilot tick (brain)
  participant M as RotorcraftModel (muscle)
  participant G as ground station + OSD (brain)
  participant J as MalfunctionReaction (the man's measure)
  L->>L: Pick 2 of the "faults" triggers · $between → delay 47 s, duration 18 s
  T->>T: when: the drone is airborne (DroneLink.Phase) → wait 47 s → fire
  T->>P: Malfunction {drone, drone.link-loss, 18 s} — MalfunctionCommands (EditRequests to the owner)
  P->>P: the step: a row Active · DroneMalfunctions: link fault ⇒ RemoteLinks.Of Lost
  P->>P: the EXISTING failsafe: hover 5 s, then return home
  P->>M: ManualDrive (the failsafe's drive)
  P-->>G: DroneLink: Lost (telemetry frozen) — dtDroneLink
  G->>G: LINK LOST · FAILSAFE — as on a real station
  P->>P: 18 s ⇒ the row Ended, Passed · link back
  G->>P: the trainee presses FLY (a new RemoteControl.Seq) — dtRemoteControl
  P->>P: DroneReactions: a new command after the link is back ⇒ ReactedAt, Met (9 s ≤ 15 s)
  J->>J: Value = met ÷ judged
```
*What the picture shows that prose hid: the malfunction never touches the station or the HUD directly — it changes the drone's own registry, the drone's existing
logic reacts as the real airframe would, and the station learns it only through the telemetry. Nothing runs on the muscle but the motion.*

### 10.2 What each kind changes, and where

| kind | the ONE place it acts (on the drone itself) | what the drone then does (existing logic) | what the station sees (telemetry) |
|---|---|---|---|
| **LinkLoss** | `RemoteLinks.Of`: `Lost = 1` while active | the built failsafe (hover, return home, land) | LINK LOST, FAILSAFE, the picture frozen |
| **GpsLoss** | `RemotePilotBehavior`: forces ATTI in `ManualDrive.Flags`; refuses RTH and the failsafe's return (a failsafe lands where it is) | DT-0's ATTI: no hold, the wind carries it | `GpsSats 0` ⇒ NO GPS, the GPS LOST — ATTI banner, the drift cue |
| **FastDrain** | `DroneBatterySystem.Drain`: × severity (e.g. 4×) | the battery falls; at 0 down where it is (built) | the battery %, BATTERY LOW (built) |
| **MotorFailure** | the pilot writes `AirframeCondition` (thrust factor below hover, a yaw drift); `RotorcraftModel` on the muscle applies it (§13.10) — it sinks, the top speed is cut | the trainee must put it down | `Alerts.Motor` ⇒ MOTOR FAILURE |
| **WindGust** | the pilot writes `AirframeCondition.GustMps`; `RotorcraftModel` adds it to `WindAt` for its duration | POS fights it (a short excursion); ATTI is carried | `Alerts.Wind` ⇒ WIND n m/s |

### 10.3 How the reaction is judged *(the RULES; the judge is `DroneReactions`, a step of the pilot's own tick — §13.4)*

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

## 12. The independent review, folded *(round 4, `2026-12-04`; ⚠ the resolutions that named `MalfunctionSystem`, the event or the seed are carried by §9 round 10 and §13)*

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

## 13. MF-3 and MF-4 — the drone's malfunctions and their scoring, on malfunction round 4 *(`2026-12-04`, 🔒 user: "lets do the MF3 and MF4 designs")*

⭐ **This section is the malfunction DETAIL of §9 (round 10).** It superseded, for malfunctions only, round 4's DR-3 (the event + `MalfunctionSystem`), DR-7
(the serial judge), DR-14 (the cluster list), §9.3 / §9.4's malfunction boxes and §10.3's owner. §10.2 (what each kind does) and §10.3's RULES stand.
The generic model is [`DESIGN_Malfunctions.md`](../malfunctions/DESIGN_Malfunctions.md) round 4.

### 13.1 INVENTORY *(measured `2026-12-04`: two read-only sweeps + graph)*

Graph: `search_graph` `.*Drone.*` (29: `DroneLink`, `DroneBattery*`, `DroneImpactSystem`, `DroneJamming`, `DroneStation*`, `DroneOperatorBehavior`,
`DroneRecon*`, `DroneTeam*`), `.*Rotorcraft.*` (2), `.*Remote(Pilot|Control|Link).*` (5), `.*Debrief.*Controller.*` (4), `.*Measure.*` (15), `.*Gps.*` (0),
`.*Malfunction.*` (0) · `search_code` `DroneLink` (71), `ControlledEntities`. Plus grep. Coverage cannot be checked (no `check_index_coverage` in the CLI).

| seam | as it is | where |
|---|---|---|
| the drone's brain | `RemotePilotBehavior.Pilot` — a one-action BTree, `[SharedAiAction]`, parallel brain phase, always Running; finds its station by `ControlledBy.Of` (the serial pre-pass index); reads the station's `RemoteControl` (declared); a fresh `Seq` ⇒ the new command; link lost in flight ⇒ FailsafeHover → FailsafeReturn → FailsafeLand; battery empty ⇒ BatteryDown; writes `ManualDrive` and `DroneLink` (`Phase`, `AckSeq`) on itself | `RemotePilotBehavior.cs:79-252` |
| its phases | `PilotPhase`: Grounded · TakeOff · Manual · Land · ReturnHome · FailsafeHover / Return / Land · BatteryDown | `DroneLink.cs:9-29` |
| the link | `DroneLink {Quality, Jammed, Lost, Phase, AckSeq}`; `RemoteLinks.Of`: range quality, jamming bubble ⇒ `Lost` | `DroneLink.cs:42-94` |
| the battery | `DroneBatterySystem` — serial, Simulation, `WhenTimeAdvances`, gated on authority, before the brain tick | `DroneBattery.cs:244-270`, `CgfLogicPack.cs:343` |
| the motion | `AirMotionSystem` (PostSimulation, `WithOwned<SimTransform>` ⇒ the MUSCLE node) → `RotorcraftModel.Manual(frame, ManualDrive, dt)`: the sticks ask a velocity, reached at `AccelMps2`; released ⇒ brake and hold; ⛔ no wind | `AirMotionSystem.cs:19-72`, `RotorcraftModel.cs:116-158`, `SimHostCoreLogicPack.cs:124,152` |
| brain → muscle today | `ManualDrive` (topic `dtManualDrive`) | `AllDescriptors.cs:82`, `EntityPossession*Translators.cs` |
| crash | `DroneImpactSystem`, after the motion, on the muscle: a non-munition flyer that meets something crashes | `DroneImpactSystem.cs:26-182` |
| the station's OSD | `DroneStationHudGizmo` — reads the drone's `DroneLink`, `DroneBattery`, pose, `RemotePilotState`; ONE banner slot (BATTERY LOW / EMPTY); LINK LOST with a reason | `DroneStationHudGizmo.cs:123-361` |
| ⛔⛔ **the cluster today** | `DroneLink`, `DroneBattery` — brain group, **no topic** (`HrotOwnershipGroups.cs:133-136`); `RemoteControl` — **no group, no topic** ⇒ the pilot and its station work ONLY on one node | `HrotOwnershipGroups.cs` |
| a topic, end to end | 10 places (`FireControl` precedent): component id · shared registry · ownership bit · descriptor enum · topic struct · egress + ingress translators · ownership binding · translator pack · the descriptor-map test + composition snapshots · the protocol doc | `EntityFireControlTranslators.cs` and the files it names |
| a measure | a static behaviour: `Block {ObjectiveCommonBlock, ObjectiveRun}`, `Resolve`, `[SharedAiAction] Tick` → `ObjectiveHost.Enter / Settle`, `ObjectiveStatus.Value`; parallel brain phase, on its objective entity | `Measures.cs:257-319`, `ObjectiveHost.cs:47-118` |
| ⭐ a measure's subject | the readers (HUD bars, the debrief table, the attempt) keep measures whose subject is the MAN | `PlayerHud.cs:142-145`, `DebriefIndicators.cs:26-27`, `TrainingFlow.cs:721` |
| man → drone | `OperatedDevices.StationOf(w, body)` → `ControlledEntities.Resolve(station, 0)` | `CarriedDevices.cs:49-98`, `ControlledEntities.cs:24-38` |
| a debrief | `IDebriefController` registered in `DebriefControllers.Standard()`; reads the LIVE world; `DebriefRun` carries the man only; one shared reader `DebriefIndicators` (the design's `DebriefParts` is not built) | `DebriefTypes.cs:40-85`, `StationSession.cs:52-60` |
| name taken | `ReactionTime` is a marksmanship measure | `MarksmanshipMeasures.cs:217` |
| AI drones | `DroneOperatorBehavior` / `DroneRecon` / `DroneTeam` fly by ORDERS, not by `RemotePilot` | `DroneOperatorBehavior.cs:34-60` |

### 13.2 The proven solution

| | |
|---|---|
| how simulators do it | the failure acts inside the simulated subsystem (radio, GNSS, battery, propulsion, the air mass); the operator's station sees only the telemetry; the instructor's scoring watches the operator's INPUTS and the vehicle's state |
| adopted | each kind acts in the ONE writer of the thing it breaks · the station sees telemetry only (D-106) · the verdict is judged from the operator's commands as the drone RECEIVED them |
| adapted | the judge is a step of the drone's own pilot tick — every rule reads only the drone itself and the command it received (measured: §13.4), so no serial system and no new cross-entity read |
| rejected | a serial `MalfunctionSystem` / `DroneReactionJudge` (round 4's wording) — it would read the station's `RemoteControl` across nodes, which has no topic; the pilot already holds that command |

### 13.3 Classes

```mermaid
classDiagram
  class Malfunctions { <<generic, MF-1>> rows on the drone }
  class MalfunctionReactions { <<generic, MF-4>> Rows[8]: RowId · Met · Seconds · ReactedAt }
  class RemotePilotBehavior { <<EXISTING, grows>> + DroneMalfunctions.Step · + DroneReactions.Judge }
  class DroneMalfunctions { <<NEW static, the drone's kinds>> LinkFault · GpsLost · Alerts · Accept(kind) }
  class DroneReactions { <<NEW static, the judge>> Judge(ref reactions, in rows, phase, ackSeq, pose, airborne, now) }
  class RemoteLinks { <<EXISTING, grows>> Of(..., linkFault) ⇒ Lost }
  class DroneLink { <<EXISTING, grows>> + GpsSats · Alerts }
  class ManualDrive { <<EXISTING, grows DT-0>> + Flags (Atti) }
  class DroneBatterySystem { <<EXISTING, grows>> drain × severity while drone.fast-drain is Active }
  class AirMotionSystem { <<EXISTING>> muscle }
  class RotorcraftModel { <<EXISTING, grows DT-0 + MF-3>> ATTI · wind (WeatherField.WindAt) · applies AirframeCondition (thrust, yaw drift, extra wind) — knows NO malfunction }
  class AirframeCondition { <<NEW unmanaged, brain group, dtAirframeCondition — §13.10>> ThrustFactor · YawDriftDegS · GustMps (x, y) }
  class DroneStationHudGizmo { <<EXISTING, grows>> GPS line · the banner by priority · MOTOR / WIND / GPS LOST }
  class MalfunctionReaction { <<NEW generic measure, MF-4>> subject = the man ⇒ his drone }
  class MalfunctionCards { <<NEW generic debrief part, MF-4>> the first DebriefParts member }
  class DroneDebriefController { <<DT-5>> uses MalfunctionCards }
  RemotePilotBehavior ..> DroneMalfunctions
  RemotePilotBehavior ..> DroneReactions
  DroneMalfunctions ..> Malfunctions : own rows (reads, ends Healed)
  DroneReactions --> MalfunctionReactions : the one writer (own entity)
  RemotePilotBehavior ..> RemoteLinks
  RemotePilotBehavior --> DroneLink : GpsSats · Alerts
  RemotePilotBehavior --> ManualDrive : Atti while GPS lost
  DroneBatterySystem ..> Malfunctions : own drone, serial
  AirMotionSystem ..> RotorcraftModel
  RemotePilotBehavior --> AirframeCondition : from its motor-failure / gust rows
  RotorcraftModel ..> AirframeCondition : replicated to the muscle
  RotorcraftModel ..> ManualDrive : Atti
  DroneStationHudGizmo ..> DroneLink
  MalfunctionReaction ..> MalfunctionReactions : declared read
  MalfunctionReaction ..> Malfunctions : declared read
  MalfunctionCards ..> Malfunctions
  MalfunctionCards ..> MalfunctionReactions
  DroneDebriefController ..> MalfunctionCards
```
*What the picture shows that prose hid: no new system. The LOGIC kinds (link, GPS) and the judge ride the pilot's own tick; the battery kind rides the battery's
one writer; the PHYSICS kinds (motor, gust) ride the motion model on the muscle node, which reads the replicated registry. Every box writes only what it
already owned.*

### 13.4 The judge — every rule reads only the drone *(measured against §13.1)*

| kind | `ReactedAt` when … (§10.3's rules) | what the drone holds that says it | standard |
|---|---|---|---|
| link-loss | a NEW command after the link is back | the pilot's fresh `Seq` (`RemotePilotBehavior.cs:123-129`) — the station's command as RECEIVED | ≤ 15 s after the link is back |
| gps-loss | LAND commanded, or touchdown | the phase becomes `Land` / `Grounded` (`FlightState.Airborne`) | ≤ 60 s |
| fast-drain | RTH or LAND commanded | the phase `ReturnHome` / `Land` | ≤ 20 s |
| motor-failure | touchdown, outside an authored no-land zone | `Grounded`, its own pose vs the zones (a stable read — zones do not move) | ≤ 10 s |
| wind-gust | back within 5 m of where the gust found it, after the gust ends | its own pose; the gust's start pose kept in the judge's row | ≤ 5 s |

⭐ `Met` = it happened within the standard; a run that ended first ⇒ not met; a row the instructor ended (`Repaired`) before a reaction ⇒ not met.
⭐ Natural link losses (no active `drone.link-loss`) and the touchdown point are the `LinkLosses` / `LandingAccuracy` measures' own running state (DT-2) —
⛔ no tally component.

### 13.5 The cluster

```mermaid
graph TD
  subgraph B1["brain node A — the trainee's station device"]
    ST["DroneStationBehavior"] --> RC["RemoteControl"]
  end
  subgraph B2["brain node B — the drone's brain"]
    PILOT["RemotePilot + DroneMalfunctions + DroneReactions"] --> DL["DroneLink"]
    PILOT --> MD["ManualDrive"]
    PILOT --> REG["Malfunctions · MalfunctionReactions"]
    BATT["DroneBatterySystem"] --> DB["DroneBattery"]
  end
  subgraph M["muscle node — the drone's motion"]
    ROT["AirMotionSystem → RotorcraftModel"]
  end
  subgraph I["instructor / measures node"]
    MEAS["MalfunctionReaction · the Details tab · the debrief"]
  end
  RC -->|dtRemoteControl — NEW| PILOT
  DL -->|dtDroneLink — NEW| ST
  DB -->|dtDroneBattery — NEW| ST
  MD -->|dtManualDrive — exists| ROT
  PILOT --> AC["AirframeCondition"]
  AC -->|dtAirframeCondition — NEW| ROT
  ROT -->|dtFlightState — NEW: the Airborne flag| PILOT
  REG -->|dtMalfunctions · dtMalfunctionReactions| MEAS
```
*What the picture shows that prose hid: today only the `ManualDrive` arrow exists. The station ↔ drone pair needs THREE new topics before any malfunction can
work across nodes — that is DT-0's cluster half, not malfunction work, and it is a defect of the built drone (the station and its drone on two brain nodes
already fail today).*

#### 13.5a The split under CPU load *(CE-2516, backend, `2026-12-04`)* — ⭐ the HARNESS, not the product

📐 Measured on a CGF + SimHost split with one busy loop per core: the station's LINKED arrives **0.5 s** after POWER unloaded and **0.76–0.9 s** loaded
(first-LINKED 2.02 s vs 2.26 / 2.39 s, POWER at 1.5 s) — the old fixed ARM at 2.5 s raced it, and an ARM before LINKED is DROPPED by design
(`DroneStationBehavior.Apply`: armed only while linked and grounded). One loaded run also landed the POSSESSION after the fixed 1.0 s view ("device … is not
operated by this station's man") ⇒ POWER reached nothing. The link itself held in every run (0 problems once the presses landed). ⇒ the drone scenarios'
presses now wait on the STATE they need — the view on the station being operated, POWER on the view, ARM on LINKED, TAKEOFF on ARMED, the stick on HOVER
(`gen-devices-scenarios.py` `START` + `START_ANCHORS`; dv-drone-fly / -paused / -jammed / -battery-out, dt-pos-wind / dt-atti-wind). Split after the fix:
dv-drone-fly 5 / 5 loaded at 16 / 16, unloaded 16 / 16; jammed 9 / 9, battery-out 7 / 7 loaded. ⛔ dv-drone-paused's three in-pause rows fail on the split loaded, unloaded
AND with the pre-anchor checks: a `do: pause` holds only the editor's own step, and the live verify driver steps no clock (CE-3536) — editor 9 / 9.

### 13.6 The sequence — GPS loss, judged

```mermaid
sequenceDiagram
  participant T as trigger (the variant drew it)
  participant P as the drone's pilot tick (brain B)
  participant R as RotorcraftModel (muscle)
  participant S as the station + OSD (brain A)
  participant M as MalfunctionReaction (the man's measure)
  T->>P: MalfunctionCommands.Start(drone, drone.gps-loss, 40 s)
  P->>P: MalfunctionStep: a row Active (#4)
  P->>P: DroneMalfunctions: GpsLost ⇒ ManualDrive.Atti · RTH and the failsafe return refused · DroneLink.GpsSats 0, Alerts.Gps
  P->>R: ManualDrive (Atti) — dtManualDrive
  R->>R: no position hold — the wind carries it
  P->>S: DroneLink (GpsSats 0) — dtDroneLink
  S->>S: OSD: NO GPS · the GPS LOST — ATTI banner
  S->>P: LAND (a new Seq) — dtRemoteControl
  P->>P: phase Land ⇒ DroneReactions: row #4 ReactedAt, Met (22 s ≤ 60 s)
  M->>M: reads MalfunctionReactions (declared) ⇒ Value = met ÷ judged
```

### 13.7 Decisions

| # | decision | rests on (code) | design basis |
|---|---|---|---|
| MD-1 | ⭐⭐ **the drone's logic kinds and the judge are STEPS of `RemotePilot`'s tick** (`DroneMalfunctions`, `DroneReactions`, static, 0 B per frame) | the pilot already reads the received command and its own phase (`:99-137`) | malfunctions M-1 (the entity writes), M-3 |
| MD-2 | ⭐⭐ **the physics kinds act in `RotorcraftModel` on the muscle — through a PHYSICAL condition the drone's brain writes (`AirframeCondition`), never the malfunction registry** *(⛔ SUPERSEDED: "from the replicated `Malfunctions`" — §13.10)* | the motion runs where `SimTransform` is owned (`AirMotionSystem.cs:33`) | ⭐ marksmanship §26 (🔒 user: the muscle is "dumb", training logic never leaks to it) |
| MD-3 | ⭐ **fast drain in `DroneBatterySystem`** (its own drone, serial) | the battery's one writer (`DroneBattery.cs:262-270`) | §10.2 |
| MD-4 | ⭐⭐ **`RemoteControl`, `DroneLink`, `DroneBattery` get topics** — in DT-0, before MF-3; `RemoteControl` joins the brain group (its writer is the station device's brain) | `HrotOwnershipGroups.cs:133-136`; RemoteControl in no group | 🔒 user: brain and muscle separated must work |
| MD-5 | ⭐ **GPS is modelled only as lost / not lost** — `GpsSats` 0 or a fixed 12 (no constellation) | no GPS concept exists (graph: 0) | §10.2 |
| MD-6 | ⭐ **the OSD banner gets a priority**: LINK LOST (its own screen) > MOTOR FAILURE > GPS LOST — ATTI > BATTERY > WIND | one banner slot today (`DroneStationHudGizmo.cs:335-342`) | the D2 mockup |
| MD-7 | ⭐⭐ **the measures' subject is the MAN**; `MalfunctionReaction` finds his drone (`OperatedDevices.StationOf` → slot 0) and reads `MalfunctionReactions` + `Malfunctions` as DECLARED reads; `ControlledEntities` is declared too | the readers filter by the man (`PlayerHud.cs:142`, `DebriefIndicators.cs:26`) | trainee design §19a |
| MD-8 | ⭐ **`MalfunctionCards` is the first shared debrief part** (`DebriefParts`, design T-53) — reads the LIVE drone's registry at the debrief; a training run draws ≤ 8 malfunctions (validated at load), so nothing is evicted | the debrief reads the live world (`StationSession.cs:52-60`) | trainee design T-53 |
| MD-9 | AI-flown drones (orders, not `RemotePilot`): their types do not list drone kinds in slice 1 — the physics kinds WOULD act on them; their reaction is later work | `DroneOperatorBehavior.cs:34-60` | ⛔ searched `docs/`, no design for AI fault reactions |
| MD-10 | replay: the pilot and the battery are off with the simulation group; the registry, the reactions and `DroneLink` play back | malfunctions §3 | DR-15 |

### 13.8 Slices — rails and feature scenarios *(R-4277: up front)*

| slice | builds | rails | feature scenarios — expect rows |
|---|---|---|---|
| **DT-0** *(cross-lane: motion + cluster)* | ATTI (`ManualDrive.Flags`, `RemoteControl.Stabilise`) · wind in `RotorcraftModel` · ⭐ topics `dtRemoteControl`, `dtDroneLink`, `dtDroneBattery` | POS holds within 1 m in 6 m/s; ATTI drifts; ⭐ a split-node rail: station on brain A, drone on brain B, motion on muscle ⇒ takeoff, LAND acknowledged, the OSD reads the link; 0 B per steady frame | `dt-atti-wind` · `dt-pos-wind` · ⛔ `dt-two-brains` dropped (user) — `dv-drone-fly` on the brain / muscle split instead |
| **MF-3** | `DroneMalfunctions` (link fault into `RemoteLinks.Of`, GPS lost ⇒ ATTI + refusals + telemetry, `Alerts`) · fast drain · motor failure + gust in `RotorcraftModel` · the OSD (banner priority, GPS line) · the drone's `Gen.Malfunctions` record | each kind changes ONLY its writer's output; a malfunction does not reach the station except through `DroneLink`; frame rails under `xvfb-run -a` | `dt-mf-link-loss`: `{"on": "field", "who": "Quad-1", "path": "DroneLink.Phase", "op": "==", "value": "FailsafeHover", "after": "linkloss"}` · `dt-mf-gps-loss`: `{"never": {"on": "field", "who": "Quad-1", "path": "DroneLink.Phase", "op": "==", "value": "FailsafeReturn"}, "after": "gpsloss"}` + `{"on": "field", "who": "Quad-1", "path": "DroneLink.GpsSats", "op": "==", "value": 0, "after": "gpsloss"}` · `dt-mf-motor`: `{"on": "field", "who": "Quad-1", "path": "FlightState.Airborne", "op": "==", "value": 0, "before": "motor+40"}` · `dt-mf-drain` / `dt-mf-gust` — battery < 50 % at 60 s / displaced > 3 m during the gust |
| **MF-4** | `MalfunctionReactions` (+ topic) · `DroneReactions.Judge` · `MalfunctionReaction` measure (subject the man) + its indicator row in the drone evaluation macro · `MalfunctionCards` | each §13.4 rule met and missed; a Repaired row is not met; the measure's subject is the man and reaches his drone; the read check on (`HROT_READ_CHECK=1`) | `dt-reaction-met` / `dt-reaction-missed` (a `ScriptedStation` presses LAND at 20 s / never): `{"on": "field", "who": "Quad-1", "path": "MalfunctionReactions.Rows.*.Met", "op": "==", "value": 1}` · `{"on": "field", "who": "*Malfunction reaction", "path": "ObjectiveStatus.Value", "op": "==", "value": 1, "atEnd": true}` (missed: `0`) |

⚠ The scenario anchors (`linkloss`, `gpsloss`, `motor`) are the trigger that starts the malfunction; the cue spellings are proposals, fixed in MF-1's grammar
step. ⭐ Every one also runs in the nightly CLUSTER tier.

### 13.10 Adapted to backend's split rule *(marksmanship §26, `2026-12-04`, CE-3533 — 🔒 user: "SimHost is 'dumb' muscle"; training logic never on the muscle)*

| ours, checked against §26 | verdict | change |
|---|---|---|
| the judge, the measures, the cards, the registry's writer | ✅ all on the brain already | none |
| ⚠ the muscle read `Malfunctions` for motor failure and gust | ⛔ puts malfunction knowledge on the muscle | ⭐ the drone's pilot turns its motor-failure / gust rows into a PHYSICAL condition, `AirframeCondition {ThrustFactor, YawDriftDegS, GustMps}` (brain group, ~16 B, `dtAirframeCondition`, on change) — the `ManualDrive` shape: the brain decides, the muscle applies. ⭐ Any later cause (a hit rotor) writes the same component. `dtMalfunctions` now feeds only brain-side readers (the instructor, the measures) |
| ⛔⛔ the brain reads `FlightState.Airborne` — the muscle's NEVER-SENT state (`HrotOwnershipGroups.cs:169-172`) | 🐞 a defect of the BUILT drone on a split (**`CE-2502`**): Land → Grounded never happens (`RemotePilotBehavior.cs:255`), the battery's airborne gate is stale, and the judge could not see a touchdown | ⭐ the muscle REPORTS the physical fact: `FlightContact {Airborne, TouchdownAt, TouchdownSpeedMps}` (muscle group, `dtFlightContact`, on change — the `dtTargetMechanism` 250 shape); the pilot, the battery and the judge read it, never `FlightState` |
| descriptor ordinals | 254 / 255 are RETIRED and never reused (§26 D-5) | ⭐ our new topics are 256+: `dtRemoteControl`, `dtDroneLink`, `dtDroneBattery`, `dtAirframeCondition`, `dtFlightContact`, `dtMalfunctions`, `dtMalfunctionReactions` — re-measured free on every lane at build time |

⭐ All in DT-0 except `AirframeCondition` (MF-3). ⭐ DT-0's split rail adds: the drone lands on the muscle ⇒ the brain's pilot reaches Grounded and the battery stops.

⭐ **Tracked (`2026-12-04`):** DT-0a `CE-2508` · DT-0b `CE-2502` · MF-3 `CE-2509` · MF-4 `CE-2510` (the generic MF-1/2/5: `CE-2503`…`CE-2507`, malfunctions §8d). ⭐ DT-1…DT-5 reconciled in §9 round 10 and tracked: DT-1 `CE-2511` · DT-2 `CE-2512` · DT-3 `CE-2513` · DT-4 `CE-2514` · DT-5 `CE-2515`.

⭐⭐ **AS BUILT, CE-2502 (`2026-12-04`) — `FlightContact` is SUPERSEDED: `FlightState.Airborne` itself travels (`dtFlightState` 259).** 📐 Measured while building: the
never-sent `FlightState.Airborne` is read OFF the muscle not only by the drone's pilot and battery but by `ThreatEvaluationSystem.cs:151` (brain perception),
`DroneReconBehavior.cs:86`, `EntityBodyLayer3D.cs:1528`, `SoundSources.cs:342` and `Hrot.Look/Airborne.cs` — every aircraft's flag was stale off the muscle. ⭐ Replicating
the FLAG (only the flag; the copy keeps its other fields — `EntityFlightStateIngressTranslator`) makes every existing reader right on every node BY CONSTRUCTION, with no
reader changed and no new component. Touchdown time and place are what the pilot / measures observe at the flag's change. The other three topics as designed: `dtRemoteControl`
256, `dtDroneLink` 257, `dtDroneBattery` 258 (`EntityDroneTranslators.cs`, rail `EntityDroneTranslatorTests`). ⚠ `FlightState.VerticalSpeed` stays muscle-only — no
off-muscle reader needs it today (`SoundSources.cs:644` reads the copy's: a known, harmless staleness).

### 13.11 MF-3 as built *(CE-2509, `2026-12-04`)*

```mermaid
graph TD
  subgraph B["the drone's brain node"]
    REG["Malfunctions (its own rows)"]
    PILOT["RemotePilotBehavior.Pilot"] -->|reads once| DM["DroneMalfunctions.Of → DroneFaults"]
    DM --> REG
    PILOT -->|"link fault"| RL["RemoteLinks.Of(…, linkFault)"]
    PILOT -->|"GPS lost: ATTI flag, RTH refused, failsafe lands"| MD["ManualDrive"]
    PILOT -->|"GpsSats · Alerts · WindMps"| DL["DroneLink"]
    PILOT -->|"motor / gust"| AC["AirframeCondition (91)"]
    BATT["DroneBatterySystem.Drain"] -->|"× DrainFactor"| DB["DroneBattery"]
    BATT --> DM
  end
  subgraph M["the muscle node"]
    ROT["RotorcraftModel.Manual: AirframeOf"]
  end
  subgraph S["the station's node"]
    OSD["DroneStationHudGizmo: GPS status · banner slot · NO SIGNAL"]
  end
  AC -->|"dtAirframeCondition 261 — NEW"| ROT
  MD -->|dtManualDrive| ROT
  DL -->|"dtDroneLink 257 (+3 fields)"| OSD
```
*What the picture shows that prose hid: every kind lands in a writer that already existed — the pilot, the battery, the motion model — and the muscle and the
station each read ONE physical / telemetry component, never the registry. The only new component and topic is `AirframeCondition`.*

| as built | why (measured) |
|---|---|
| `DroneMalfunctions` lives in `Fdp.Toolkits/Malfunctions` beside `DeviceMalfunctions` (not in the behaviours) | the battery (`Fdp.Toolkits`) needs `DrainFactor`; one home for the drone's effects. The kinds are registered in `MalfunctionKinds.DroneKinds` (a static list beside `DeviceKinds` — a static constructor reaching into `DroneMalfunctions` would cycle) |
| severity per kind: fast drain = the multiplier (2 … 40) · motor failure = the share of thrust lost (0.3 … 0.6; yaw `MotorYawDegS` 40 × it) · gust = m/s (5 … 15), blowing along the wind where it is (calm: east) | the TKB's `Gen.Malfunctions` of all three station-flown types (recon, bomber, FPV — `DroneMalfunctionKinds()`); a motor failure lasts until something ends it |
| ⭐ a thrust loss SINKS: the collective's range shifts down by `(1 − thrust) × SinkShare (0.5) × climb rate`; the yaw authority falls with the thrust | the model's vertical is a commanded climb rate — without a sink, half the thrust would still hover |
| ⭐ a failed motor RELEASES the heading hold: the pilot sets its heading to where the nose is each tick | the model turns toward the drive's heading at 120 °/s — any drift below that is cancelled, so the yaw never shows |
| ⭐ a gust in POS moves it at `PosGustSlip` (0.35) of the gust — its position only, the hold keeps its velocity | the POS hold is a VELOCITY hold with no position memory: it cancels any wind below its top speed (30 m/s) outright. A real position loop is pushed off its point; it does not fly back here — that is the trainee's reaction (§10.3). In ATTI the gust is wind (carried) |
| GPS loss: ATTI on EVERY phase; RTH refused — in ONE place, `Advance`: a return (asked now or already flying) becomes Manual in the same tick, and the sticks still fly it (`DriveFor` takes the sticks while the refused command is RTH); the failsafe lands where it is | §10.2; the station shows its own command (RTH) but the drone's phase from the telemetry |
| `DroneLink` grew `GpsSats` (12 / 0 — MD-5), `Alerts` (`DroneAlerts` Gps · Motor · Wind) and `WindMps`; they travel in `dtDroneLink` | the station learns only through the link (D-106) |
| the OSD: the GPS status at the mockup's place (right column, baseline 86, `GPS 12` green / `NO GPS` red); ONE banner slot by priority MOTOR > GPS > BATTERY > WIND (`BannerOf`); a two-line banner is 350 × 48 from y 86 (amber for GPS / wind, red for the motor); a link lost IN RANGE and not jammed says NO SIGNAL | ⚠ deviations from mockup D2: its banner sits lower (y 180) — MD-6's one slot keeps the built slot's place (the battery banner, panel 13); its consequence line is shortened to *no position hold · it drifts* (the HUD text is 32 bytes). ⏳ Not built: D2's drift cue and the ATTI mode chip (marked PROPOSAL in the mockup) — CE-2513 (OSD for training) |
| `AirframeCondition` is registered in `HrotSharedComponentRegistry` | 📌 found by the rail: unregistered, the pilot's write was a silent no-op — on every host |

Rails: `RotorcraftModelTests.CE2509_*` (4), `DroneStationTests.CE2509_*` (6), `EntityDroneTranslatorTests` ④ (the topic across two nodes), `DroneStationHudGizmoTests.CE2509_*` (3).
Scenarios (`scenarios/training/drone/`): `dt-mf-link-loss` · `dt-mf-gps-loss` · `dt-mf-drain` · `dt-mf-motor` · `dt-mf-gust`.

### 13.12 MF-4 as built *(CE-2510, `2026-12-04`)*

```mermaid
sequenceDiagram
  participant S as MalfunctionStep (the drone's own step)
  participant P as RemotePilot.Pilot (the drone's tick)
  participant J as DroneReactions.Judge
  participant RX as MalfunctionReactions (the drone)
  participant M as MalfunctionReaction (a measure, subject = the man)
  participant C as MalfunctionCards (the debrief)
  S->>S: a row starts / ends (Passed · Repaired)
  P->>P: the phase, the acted-on Seq, touchdown (FlightState.Airborne)
  P->>J: Judge(phase, ackSeq, pose, touchedDown, now)
  J->>RX: a new row's slot (the clock, the anchors, the standard) · a verdict — only on change
  M->>RX: man → the station he operates → ControlledEntities[0] (declared tick-start reads) → Tally: met ÷ judged
  C->>RX: at the debrief: a card per row of the run, the missed first
```
*What the picture shows that prose hid: the judge, the measure and the cards are three readers / one writer of ONE component — nothing else learns of a reaction, and only
the drone's own tick writes it.*

| as built | why (measured) |
|---|---|
| ⭐ a reaction row is **40 B**, not the generic design's 16 B: + the clock's start (`Since`), the standard (`Within`), the anchors (`AnchorSeq`, `AnchorX/Y`) | the judge's own state has to live somewhere that is recorded and replicated; a link loss / gust clock starts at the fault's END and needs the command and the place it started from. `DESIGN_Malfunctions` §3a's 16 B row is SUPERSEDED by this |
| `Met` is a byte: 0 pending · 1 met · 2 missed (`ReactionVerdict`); a LATE reaction keeps its time (missed, `ReactedAt` set) | a check compares a number; the card says "too late" with the seconds |
| touchdown = `FlightState.Airborne` 0 (the replicated flag, CE-2502), not the phase | a motor failure sinks it to the ground without the phase ever leaving Manual |
| a type gets `MalfunctionReactions` at CREATION when it lists a kind a domain judges (`MalfunctionTkbTranslator.Judged`) | the measure reads it as a declared tick-start read — never added mid-frame (`BrainReads`) |
| ⏳ the §10.3 "authored no-land zone" is not built — searched `docs/` + code: no such zone exists; every touchdown counts | noted on the judge |
| the measure finds the man's drone: the man's body-mode `PossessedBy` → `OperatedDevices.Of(station)` → a device's `ControlledEntities` slot 0 carrying reactions; a subject that carries them itself is read directly | MD-7; `ControlledEntities` and `MalfunctionReactions` declared in `BrainReads` |
| ⏳ the measure's indicator row in "the drone evaluation macro" | that macro does not exist yet — it is DT-2's (CE-2512); the row lands there |
| `MalfunctionCards` (Hrot.Presentation `Panels/Training/Debrief`): a pure model (`Build` from the registry + reactions, `FromWorld` via `Begin`) and its `Draw`; missed cards first; title `#n  KIND · m:ss · duration`; the camera asks a replay 2 s before it struck | ⚠ deviations from mockup D3: `#1` instead of `①` (the UI font has no circled digits); no "near WP n" (the route is DT-3's). ⏳ hosted by the drone debrief controller (DT-5, CE-2515) — its frame fidelity is checked there |
| the five drone kinds got icons in the one icon map (`malfunction/link-loss` … `wind-gust`) | the Malfunctions tab drew "?" for them |

Rails: `DroneStationTests.CE2510_*` (8 — every rule met and missed, Repaired ⇒ missed, the man → drone path, the tally, the creation rule), `EntityDroneTranslatorTests.CE2510_*`
(the wire), `MalfunctionCardsTests` (4). Scenarios: `dt-reaction-met` · `dt-reaction-missed`.

### 13.9 Dependencies

| | |
|---|---|
| MF-3 needs | MF-1 (the registry, requests, `dtMalfunctions`) · ⭐ DT-0 (ATTI, wind, the three topics) |
| ⭐ descriptor ordinals — ALLOCATED in coordinator's reservation 256 … 263 (`AllDescriptors.cs:272`) | 256 `dtRemoteControl` · 257 `dtDroneLink` · 258 `dtDroneBattery` · 259 `dtFlightState` (CE-2502, BUILT) · 260 `dtMalfunctions` (CE-2505) · 261 `dtAirframeCondition` (CE-2509) · 262 `dtMalfunctionReactions` (CE-2510) · 263 `dtFlightSegment` (CE-2515) — eight, no spare; re-measured free at build time |
| ⚠ descriptor ordinals (history) | measured after merging backend `2c6715fc5b`: `dtCourseDefinition 254` / `dtCourseProgress 255` are the last used (⭐ since RETIRED, never reused — §13.10) ⇒ the topics here (`dtRemoteControl`, `dtDroneLink`, `dtDroneBattery`, `dtMalfunctions`, `dtMalfunctionReactions`) are the FIRST past 255. `EDescriptorType` is an `int` and the translators carry a `long` ordinal; grep found no 256 cap — ⭐ DT-0's first rail pins one ordinal ≥ 256 end to end (egress → ingress on a split) before the rest are added, and the numbers are re-measured free on every lane at build time (the ordinals comment's own rule) |
| MF-4 needs | MF-3 · `DebriefParts` starts here (T-53) |
| DT-5 (the drone debrief) needs | MF-4's `MalfunctionCards` · the flight map's track source (⏳ `PositionTrack` lives in the replay browser; whether the training station reaches it is measured in DT-5) |
