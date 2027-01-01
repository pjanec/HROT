<!--STATUS
state: LIVE
updated: 2026-12-27 (§3.10c CE-6672 BUILT, as-built folded in) · 2026-12-27 (§3.10c CE-6672 READY-TO-BUILD — a placed device's Parameters section, the Device.Params attribute, the restart in DeviceTickSystem, FormView.Running) · 2026-12-05 (D-149 extended to a station weapon that OperatesItself, CE-8333) · 2026-12-05 (sec 3.13h CE-6016 LethalitySettings BUILT - the scenario's drone-endurance and armour scales) · 2026-11-29 (sec 3.13d SD-S6b AS BUILT - Designations muscle index, GuidanceKind.Laser + GBU-12 6074 + A-10C GBU-12 413, dv-ltd-guided-bomb / -wrong-code / -no-lase; sec 3.13g SD-S4d MISSILE AS BUILT - GuidanceLink + Spike-LR 6075 + lock launchers 622-624 + lock-on missile units 647-648, FireControl.Guide, in-flight retargeting, GuidedFlight.State NoLock, D-178 AutoView + view cycle, HUD panels 28-30, dv-lock-fire / -lock-lost / -retarget-in-flight / -nolink-fixed / -view-cycle / dv-rws-point / dv-ai-ground-unchanged) · 2026-11-29 (sec 3.13b SD-S4b AS BUILT - crosshair CLOS rate feedforward, GuidanceKind.Manual + 9M14 Malyutka 6073 + Malyutka suitcase 621 + 9S415 box 646 + panel 11 STICK HUD, missile chase view + FollowCameraDriver.ChaseFlight + MISSILE badge; dv-steer-in-flight / -unsteered / -manual / -paused / -view-toggle + dv-ai-tow-unchanged) · 2026-11-29 (D-200 the rifle device's Magazine element, read by the man's brain — training stations §19 TST-13) · 2026-11-28 (§3.13g-R the review folded in — D-193 no added spread for a human shot, D-194 true point-mass ballistics with G7 drag and a solved zero, D-195 the shot from the device's world pose, D-196 the selector, D-197 the crosshair as a weapon mode, D-198 parallel reads, D-199 AI rounds unchanged) · 2026-11-28 (§3.13g SD-S7 the RIFLE DEVICE designed — a personal weapon aimed by the trainee: one fire path through the man's OperateWeapon, the crosshair and replica adapters, a human-aimed shot without the simulated aim error, D-185–D-192) · 2026-11-28 (§3.10b S5e backend AS BUILT — DeviceEquip in Hrot.Common, Device.Link / Device.Controls attributes, the Devices folder (still hidden: the ui pieces it needs), Take already by capability, do: body, dv-device-pickup) · 2026-11-28 (§3.13d S5c AS BUILT — the laser target designator: TKB 643, LaserPointing.Code, DesignatorHudGizmo to panels 16–19, dv-ltd-procedure + dv-ltd-linked) · 2026-11-28 (§3.13c S2d AS BUILT — the drone OSD: DroneStationHudGizmo to panels 12–15, the OSD rows in the 4 drone scenarios) · 2026-11-28 (§3.13c S2c AS BUILT — the drone ground station: ControlledEntities + ControlledBy, RemoteControl, DroneLink, RemotePilot with its failsafe, DeviceView, 5 dv-drone-* scenarios) · 2026-11-28 (§3.13d SD-S5b BUILT: the device link + stacking finished from the stopped WIP - a scenario-authored link needed its own translator (DeviceLinksTranslator + InitialDeviceLinksIntent + Genesis); dv-linked-target and dv-stacked-devices) · 2026-11-28 (§3.10a SD-S5d: one DeviceLooks kind rule in Hrot.Look, the forms raised / mounted / stacked — handed to the ui lane) · 2026-11-28 (§3.8a SD-S6a AS BUILT — ui: LaserVisibility + LaserLayer3D on every map host, D-34 moves to SD-C) · 2026-11-28 (§3.13e SD-S5v BUILT — the sparse device input + the virtual panel; S5v-1 / S5v-2 AS BUILT) · 2026-11-28 (§3.8a SD-S6a: one LaserVisibility rule, the band table, scatter by the weather's haze, LaserLayer3D — handed to the ui lane) · 2026-11-28 (§3.13f D-157: the control unit's mockups 20-23 and the box's panel 11 redrawn with the 3-position MODE switch - SINGLE / BURST / AUTO, greyed on a launcher) · 2026-11-28 (§3.13f D-156: the control unit's mockups, panels 20-23, drawn - `mockups/devices-hud-control.svg`; the sight sheet's panels 7-11 redrawn through HudPanel (D-128) and panel 11 reworked as the 9K11 box (D-155)) · 2026-11-28 (§3.13c S2a + S2b AS BUILT — the gamepad as keymap value sources; ONE DroneBattery, 7 drone scenarios) · 2026-11-28 (§3.13b D-112: ARM needs a round - user; the NO MISSILE screen is judged by `dv-sight-procedure` and the new `dv-sight-empty`) · 2026-11-28 (§3.13b D-100: the launcher sight unit's mockups, panels 7-11, drawn - `mockups/devices-hud-sight.svg`) · 2026-11-28 (§3.13c SD-S2: the gamepad as keymap value sources, one DroneBattery, the GCS device flying the drone through RemoteControl, the failsafe, one DeviceView rule) · 2026-11-28 (§3.13b SD-S4 + SD-S4b READY-TO-BUILD: the launcher sight unit, its procedure, the seq-echo launch, MCLOS, the missile's view) · 2026-11-28 (S1e AS BUILT in §5a — the device TKB type, the scripted-trainee grammar, the six SD-S1 scenarios) · 2026-11-28 (S1d-3 AS BUILT in §3.6 / §3.10 — the binoculars device, CE-1219 dropped, the view source and its one FOV rule; Q-5 lean) · 2026-11-27 (waits for DESIGN_Capability_Components — built first, user) · 2026-11-27 (rev 14 consolidated — §3bb's sixth review folded in and the live design restated as ONE current part, §1–§9; no decision changed) · rev 1 … rev 14's own update lines, tables and diagrams are kept verbatim in `## ⛔ HISTORY — the decision record` · 2026-11-28 (§3.10b S5e ui AS BUILT stage B — ui: the type add through the one gallery, Equip… / Mount device…, the Device form) · 2026-11-28 (§3.10b S5e ui AS BUILT stage A — ui: devices in the palette, Equip ▸, the Kit list; §3.10a form ⑤ lying) · 2026-11-28 (§3.10a SD-S5d AS BUILT — ui: devices drawn as themselves; ⚠ station 7 sits inside the HMMWV's cab) · 2026-11-28 (§3.13d S5c AS BUILT — the laser target designator: TKB 643, LaserPointing.Code, DesignatorHudGizmo to panels 16–19, dv-ltd-procedure + dv-ltd-linked pass) · 2026-11-28 (§3.13c S2c AS BUILT — the drone ground station: ControlledEntities + ControlledBy, RemoteControl, DroneLink, RemotePilot with its failsafe, DeviceView, 5 dv-drone-* scenarios pass) · 2026-11-28 (§3.13d SD-S5b BUILT: the device link + stacking finished from the stopped WIP - a scenario-authored link needed its own translator (DeviceLinksTranslator + InitialDeviceLinksIntent + Genesis); dv-linked-target and dv-stacked-devices pass, 9 / 9 device scenarios same) · 2026-11-28 (§3.13c S2a + S2b AS BUILT — the gamepad as keymap value sources; ONE DroneBattery, 7 drone scenarios pass) · 2026-11-28 (S1e AS BUILT in §5a — the device TKB type, the scripted-trainee grammar, the six SD-S1 scenarios: 6 / 6 pass, dv-replay-hud's H5 review SAME)
build-state: READY-TO-BUILD (user, `2026-11-27`: "yes, go ahead autonomously" — after the capability cleanup, §3.14; SD-S1 is built as S1a … S1e, §5)
current-answer: ⭐ §3.10c (CE-6672 a placed device's own PARAMETERS on its Device tab — BUILT, AS BUILT note at its end) · ⭐ §3.13h (CE-6016 LethalitySettings — the scenario's drone-endurance and armour scales, BUILT) · ⭐ §3.13g (SD-S4d the aim methods, the lock, the guidance mode in flight, the view cycle — REFINES D-92 / D-101 / D-149 / D-154 / D-87) · ⭐ §3.13g (SD-S7 the rifle device — DESIGN) · ⭐ §3.10b (SD-S5e Equip — the editor gives a unit a device, links and pairs it) · ⭐ §3.10a (SD-S5d a device drawn in its forms — ui lane) · ⭐ §3.8a (SD-S6a the beam on the 3-D map — the band × sensor table, ui lane) · ⭐ §3.13f (SD-S4c a control unit commanding weapons it is not mounted on — the RWS console and the 9K11 box) · ⭐ §3.13e (SD-S5v the virtual panel — clickable HUD buttons, the mouse/keyboard adapter) · ⭐ §3.13d (SD-S5b link + SD-S5c designator + SD-S6b laser-guided bomb READY-TO-BUILD) · ⭐ §3.13c (SD-S2 READY-TO-BUILD — the gamepad, the drone ground station) · ⭐ §3.13b (SD-S4 + SD-S4b READY-TO-BUILD — the launcher sight unit, the guided flight) · ⭐ §3.14 (what the capability cleanup already built) · ⭐ §3.13 (fire control, D-76–D-79) · ⭐ §2 (the diagrams) · ⭐ §3 (the design by area, §3.1–§3.12) · §4 (rejected) · §5 / §5a (slices, scenarios) · §6 (rules) · §9 (open questions, incl. the unresolved items)
stale-below: `## ⛔ HISTORY — the decision record` (every amendment round — §3's SD-1…SD-12, §3a … §3bb — the rev 13 diagrams, slices and scenarios) and `## ⛔ HISTORY — rev 1's diagrams and slices`: superseded by §1–§9, never quoted as current
known-rot: ⛔ SUPERSEDED by training §22 (when built, R-3121) — §3.13g-B1's "a RIFLE DEVICE fires his OWN weapon (mount 0)" ⇒ the weapon in his hands (RW-6, §22.6); one rifle device type for EVERY replica kind (RW-2) · `ValueBinding` (D-17 / D-23, §3.6) is kept as an option and is in no slice (no device needs it yet) · `BeginScope` / `EndScope` (§3.6) may change shape after R7-13's measurement (before SD-S1's ui half) · ✅ `2026-12-04` CE-3538 BUILT (§3.8 "CE-3538 AS BUILT"): the laser's wire exists — the old note (§2c's "LaserPointing replicated" not built) is history
known-conflict: ⭐ `2026-12-01` (coordinator, R-4307): the slice "the weapon sight and the cockpit as view sources" (D-66 / D-68 / D-69, §3v) was ALSO called SD-S7 — RENAMED **SD-S8**; SD-S7 is the rifle device only · two sections are numbered 3.13g after the lane merge (2026-11-29) - SD-S4d (this lane: aim methods, lock, guidance mode) and SD-S7 (coordinator: the rifle device); cite them by SLICE NAME, not by number (code comments say 3.13g for S4d, the training designs say 3.13g for SD-S7); D-172..D-181 is likewise used twice (S5e EQUIP in 3.10b, S4d in 3.13g) - cite with the section. ALSO: ../../DESIGN_Player_HUD_And_Debrief.md §1 (every HUD element a `hud.*` feature in ONE overlay) — reconciled by R3-7 (§3.6: the station's view filter applies the `hud.*` features to non-device sources; a device's own HUD is not feature-gated); open until SD-S7 moves the overlay's parts into projectors
related-designs:
  - ../../UX/DESIGN_Details_Forms.md — OWNS the forms (FormDecl / FormView); §3.10c here changes its `After` block to take a FormAccess (CE-6672)
  - ../naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS a self-operating defence gun and the ship's combat-centre console (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the periscope (optics on a mast) and the sonar console as devices (DESIGN, 2026-12-24)
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — §14 (R-4423): the drone control model (piloted / supervised / autonomous) sets the link source, seats and link-loss policy (DW-22…DW-24)
  - ../modern-front/DESIGN_Trench_Fighting.md — trench fighting: TrenchClear / TrenchDefend, the hand-held jammer and direction finding
  - ../group-maneuvers/DESIGN_City_Battle_Showcase.md — §4b OWNS the showcase's lethality knobs (accuracy by the skill amplifier); §3.13h here OWNS the battery and armour knob (CE-6016) it asked for
  - ../training/DESIGN_Fire_Control_Training.md — OWNS the training courses, measures and debrief for operators of the fire-control units (§3.13)
  - ../malfunctions/DESIGN_Malfunctions.md — OWNS malfunctions on ANY entity; its generic device.* kinds (power, display, input, video) act in this design's press reader, HUD scope and device view
  - ../training/DESIGN_Drone_Operator_Training.md — OWNS drone OPERATOR training (levels, malfunctions in the scenario, the controls mapping) built on the ground station; §9.2c the drone COURSE (a kit macro per trainee, the ControlEntity verb that sets this design's pairing at run time — D-147a)
  - ../training/DESIGN_Training_Stations_And_Equipment.md — §22 OWNS the replica's WEAPON (a carried weapon in his hands the rifle device fires); §3.13g-B4 here points at it
  - DESIGN_Device_Clock_And_Pause.md — OWNS the device clock (input timers: sim time running, wall in pause) and how a device behaves in pause; AMENDS D-115 (LASE in pause lights a Preview at once) — R-3120
  - ../../DESIGN_Simulated_User_Input.md — OWNS driving the device HUD over HTTP through the real UI path (layer ② addresses this design's PanelButtons by name)
  - ../training/DESIGN_Training_Stations_And_Equipment.md — a REPLICA registry (id → rifle-device type per weapon kind, kit, tracker, calibration) and the outfitting that equips the device and attaches the replica adapter at spawn
  - ../training/DESIGN_Trainee_Training_And_Assessment.md — OWNS training and assessment: §14 devices as measurement channels
  - ../training/DESIGN_Marksmanship_Training.md — OWNS the paper targets, scoring and courses the rifle device (§3.13g) shoots
  - ../../UX/DESIGN_Details_Forms.md — OWNS the Details forms and `FormList`; §3.10b adds the Unit form's Kit list, a type add to `FormList`, and a Device form
  - ../../DESIGN_Add_Entity_Picker.md — OWNS the one type picker (the gallery); §3.10b adds its Devices filter (device types stay off the map palette)
  - ../vehicle-tactics/DESIGN_Missiles_And_Ammo.md — OWNS the guided round and its guidance laws (M4 §3); §3.13b adds `GuidedRound.Device`, the device's guide line for `Command` and `GuidanceKind.Manual`
  - ../../DESIGN_Scenario_Regression.md — OWNS the checks grammar and the verifier (§3); S1e-2 added the scripted trainee (possess / view / control / pause, atPausedFrame), the field cue's memory and the hud cue there
  - ../../DESIGN_Capability_Components.md — BUILT FIRST (user, `2026-11-27`): one component per capability; this design's audit rows (R3-1, R4-1, R5-5, D-73, R6-7, R7-5, R3-4, R5-4) are its inventory and shrink to nothing when it is done
  - ../../DESIGN_Unit_Camera.md — OWNS the station camera (over the shoulder to move, from the eyes to aim — UC-3); §3.6 (D-68) extends the aim rule to switch the view's source to the weapon's sight
  - ../../DESIGN_Replay_Time_Axis_And_Review.md — OWNS the replay's two axes (sim time collapses a pause; the wall-clock axis keeps it) and the `ReplayState` stop (§12l) — the paused-device scenarios are judged on the wall-clock axis
  - ../../DESIGN_Unit_Intent.md — OWNS unit intent and the brain's inputs; a device is a brain of its own on the device entity
  - ../../blueprints/Architect_Question_114_Seats_On_One_Node.md — OWNS several stations on one node (StationId = node + seat index); each VIEW draws only the HUD of the source bound to it
  - ../../DESIGN_Entity_Control.md — OWNS the possession station (§8d, `PossessedBy`), the pilot station (§8f), the sight / lock (§8g), zoom and binoculars (§8j, §8k), and ⭐ §8m: a portable weapon is an ENTITY that boards a person's carry station, is dropped and picked up — THIS attaches a device the same way (its own kit stations, a host's `Station` seat) and adds `PossessedBy Mode = Operated`
  - ../../UX/DESIGN_Seats_And_Hats.md — OWNS seats and hats (Embodied); THIS adds a device scope and bound views inside the Embodied hat
  - ../../UX/DESIGN_Input_And_Commands.md — OWNS the one keymap and its scopes; THIS feeds device controls into it and adds axis sources
  - ../../DESIGN_Node_Features.md — OWNS node features (per node today); THIS asks for a per-station layer (SD-S5)
  - ../sensor-view/DESIGN_Sensor_View.md — OWNS the night / thermal views (map-wide; G-10 "tie to a unit's sight" deferred) — THIS ties a view's mode to its source (D-71)
  - ../../DESIGN_Player_Join.md — OWNS playable slots, deploy roles and kits; a slot's issued devices hang off it
  - ../../DESIGN_Node_Extensions.md — OWNS how an outside product joins a node; the external device driver is one
  - ../weapons/DRAFT_Weapon_Malfunctions_And_Physical_Devices.md — the earlier IDEAS (CE-4645) on physical devices; THIS is their design
  - ../weapons/DESIGN_Weapon_Systems.md — OWNS weapons as entities (stowed / deployed, manned, the `Station` seat and `OperatedBy`); a device mounts the same way and a weapon may carry one
  - ../../DESIGN_Player_HUD_And_Debrief.md — OWNS the player HUD; a device HUD draws beside it
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the FPV drone's simulation (battery, jamming, impact); the drone ground station device reads it
  - ../air-attack/DESIGN_Air_Combat.md — OWNS the fighter HUD (§4d) — the precedent for a HUD as a DATA MODEL; folded into a cockpit projector in SD-S8
-->

# Simulated devices — a trainee's equipment with its own logic, displays and controls

🔒 User, `2026-11-27`: *"We are still missing the support for training with simulated military equipment like smart devices … they have their own
logic, they have buttons, they have little displays, which is usually running separately from the engine, but requires some API from the device
logic to be usable"* · *"the screen for the trainee is basically the 3D map of HROT in player mode on player node"* · *"we need to be able to somehow
define what kind of devices the trainee is given, and the trainee needs to be able to switch those devices at will"* · *"Leans accepted"* ·
*"the protocol is generic and supports buttons, displays, lamps and analog values like those coming from the joysticks and gamepads … we will then
provide drivers … and even the virtual devices which are controlled via keyboard or mouse … will have their own adapter to this generic
interface"* · *"The device might be an entity having some components describing its logic state … some kind of generic state storage component.
Where the information layout is defined by the device logic and the recording system doesn't know about it"* · *"the device entity should somehow
support being attached to a player avatar … a non-attached state … its own world position … pre-attached to a player avatar entity in the
scenario for our development and testing … creating and attaching at runtime is not slice 1, the infrastructure needs to support that"*.

⭐ **The decision in one line:** a device is an **ENTITY** — carried in a person's kit station, mounted in a host's `Station` seat, manned where it
stands, or lying in the world — whose logic is a **behaviour on its own brain** (its state a `[UnitMemory]` record that never leaves the brain
node), ticked **every frame** by `DeviceTickSystem` (paused too, on sim time); its operator is **`PossessedBy Mode = Operated`**; it takes **one
control frame per device** from any adapter (keyboard / mouse, gamepad, a replica) and gives out a replicated **`DevicePanel`**, its **pose** and its
**laser**; its **HUD** is its type's gizmo projector, scoped by **`HudScope`** and drawn only by the **view bound to it**.

## 0. The proven solution

Training simulators separate a simulated device into **logic** (the device's state machine and menus), **I/O** behind a hardware-abstraction layer
(abstract buttons, axes, lamps and displays, with a driver per real or virtual panel) and **view** (the picture and the optic). The same logic then
serves a desktop trainee and a replica panel, and the recorder only needs the logic's state. ⭐ Adopted as is — each part maps onto a seam HROT
already has (§1).

## 1. INVENTORY — the queries run (`2026-11-27`)

| query / read | finding |
|---|---|
| `search_graph` `.*(Station|Hud|Hat|Seat|Sight|Binocular|Zoom|Camera|Kit|Device|Joystick|Gamepad|Input|Keymap|Feature).*` Class (351, paged) | the possession station (`PossessionStation`, `FpsCameraDriver` — `ICameraDriver`), hats (`Hat`, `HatArbiter`, `SeatHats`), the keymap (`Keymap`, `InputScope`, `KeyTrigger` Press / Hold / **Axis**, `IChordInput`), `SensorView`, `FighterHud` (a HUD data model), `NodeFeatures` |
| `search_graph` `.*(Carried|Lying|PickUp|Attach|Mount|Holder|Stow|Blob|Opaque).*` Class (112) | ⭐ the pick-up machinery (`PickUpGrantEvent`, `RoundPickUp`, `PickUpParams`) — and Entity Control §8m: a portable weapon is an entity that boards a person's **Hands / Back station** (`Embarkation.Check`), is taken / dropped (`PickUpExecutor` / `PutDownExecutor`) and lies in the world |
| grep `fixed byte` in Fdp.Core / Fdp.Toolkits | ⭐ `BlueprintBlackboard1024` / `4096`: a fixed-size memory component whose layout only its owner knows, in size TIERS — the precedent for a generic device state block |
| grep `Gamepad|Joystick|SDL_|DirectInput|XInput|HID` | ⛔ none in HROT (input is keyboard + mouse through `IInputProvider`) |
| grep `laser|rangefind|JTAC|9-line` | ⛔ no rangefinder / designator; the only "9-line" is a medevac request |
| per-station features | ⛔ node features are per NODE only |
| ⚠ `check_index_coverage` | not available through the CLI: absence claims rest on graph + grep |
| later rounds (recorded in HISTORY §3d-2, §3f, §3x, §3y, §3aa, §3bb) | `search_graph` `.*(Hit|Body|Spatial|Proximity)(Index|Grid|Hash|Volume).*` Class (13) · `.*(Attach|Attached|Mounted|Carried|Holder).*` Class (60) · `.*(IsWeaponSystem|ControllerOf|Controlled).*` Method (in-degree 15 + 14, 18) · `.*(Laser|Designat|Rangefind|DevicePanel|DevicePose|HudScope|TicksInPause|Mountable).*` Class and `.*(Device|Kit).*` Class (no duplicate of a new type) · `.*(DeviceTick|BrainPhase|DeviceInfo|PossessedBy|Possession).*` Class (23) · `.*(DeviceTick|BrainPhaseRunner|DeviceInfo|HudScope|Mountable|LaserSpot|DevicePanel).*` Class (0 — none built) · `.*(Visibility|Policy).*` Interface (4) · `search_code` `With<BehaviorState>` (37), `With<PossessedBy>` (7 production files), `AssignNow` |

What exists and is reused: the station's camera ownership and HUD layer, the binoculars / zoom / sight branches (to be turned into devices), the
sensor views, the fighter HUD model, possession of vehicles and aircraft, carried-item stations and pick-up / put-down, the one keymap, node
extensions, the control frame (HTTP / DDS).

## 2. The diagrams — current (rev 14)

⭐ **The overview picture** — [`devices-architecture.svg`](devices-architecture.svg): setup, mounting, the station, the brain, the muscle, and the
rules (drawn for rev 13; it shows devices only — §3.6's non-device sources are SD-S8). ⚠ The SVG shows the shape; **the mermaid below is the
authority** (rev 14's R7 items — the operator walk, the restart callback, the visibility-policy key — are drawn only here).

![Simulated devices — the planned architecture](devices-architecture.svg)

### 2a. The module view — who runs what, and who calls it each frame

```mermaid
graph TD
  subgraph STATION["station node — a player node, the editor (all-in-one), or the gateway's per-client station"]
    KM["keyboard / mouse — drive the FOCUSED view's device<br/>(gamepad: SD-S2)"]
    REP["replica panels and trackers — a node extension, one channel per device"]
    PS["PossessionStation (existing, every frame)<br/>one control frame PER operated entity, Target = it<br/>operated set = the PossessedBy rows naming it with Mode=Operated"]
    SUB["gizmo subscriber (existing, CE-215)<br/>cluster: keeps the last batch per producer ★"]
    VIEW["views — each bound to one SOURCE<br/>FrameFor keeps the bound source's HudScope run (one helper) ★<br/>every other reader skips it · screen pass · hud.* on non-device sources"]
    LL["LaserLayer3D ★ — every map host<br/>beams and spots, by the viewer's SensorView"]
    RA["replica adapter output — reads its device's DevicePanel"]
    GW["gateway → GizmoFrame → external IG"]
  end
  subgraph BRAIN["brain node — owns the device entity; its blackboard never leaves"]
    PSY["PossessionSystem (existing, WhenTimeAdvances)<br/>unit targets only · skips every Operated row"]
    ING["frame-apply ROUTINE ★ (extracted from PossessionSystem)<br/>OwnsBrain and HeldBy · newest Seq → the target's own OperatorInput"]
    BTS["BrainTickSystem (existing, WhenTimeAdvances)<br/>every brain EXCEPT devices · Prepare, cadence, SOP"]
    PDT["DeviceTickSystem ★ (EveryFrame · Simulation, after BrainTickSystem)<br/>DeviceInfo entities · off while ReplayState.IsActive · sim dt, 0 in pause<br/>① operator walk ② start or restart ③ ingest ④ tick"]
    BIS["BehaviorIngressSystem (existing, WhenTimeAdvances)<br/>its configured instance's AssignNow, called inline<br/>refuses assign or clear on a device from anyone else ★"]
    RT["BrainPhaseRunner ★ — the shared phase, serial and parallel<br/>BehaviorRunners · one restart callback · fault · no Prepare"]
    DB["the device's behaviour — one stateful action, origin Self<br/>its UnitMemory state · DevicePose · DevicePanel · LaserPointing with Power"]
    SGS["StatelessGizmoSystem (existing, PostSimulation)<br/>the type's HUD projector · BeginScope / EndScope → HudScope + screen primitives"]
    PUB["gizmo batch publisher (existing)"]
  end
  subgraph MUSCLE["muscle node"]
    LSS["LaserSpotSystem ★ (EveryFrame, off under ReplayState)<br/>terrain + bodies, synchronous → LaserSpot: Entity · Preview in pause"]
  end
  KM --> PS
  REP --> PS
  PS -->|"OperatorControlFrameEvent → the TARGET's owner (interaction transport)"| PSY
  PS -->|"a device target"| PDT
  PSY --> ING
  PDT -->|"③"| ING
  PDT -->|"① PossessedBy Mode=Operated, Epoch+1 (replicated)"| PS
  PDT -->|"② a device with no run"| BIS
  BTS --> RT
  PDT -->|"④"| RT
  RT --> DB
  DB -->|"DeviceMessageEvent to a linked device (command buffer → transport → its owner, next tick)"| RT
  DB --> SGS
  SGS --> PUB
  PUB -->|"DebugPrimitivesBatch"| SUB
  SUB --> VIEW
  SUB --> GW
  DB -->|"DevicePanel, replicated on change"| RA
  DB -->|"LaserPointing"| LSS
  LSS -->|"LaserSpot"| LL
  LSS -->|"LaserSpot"| DB
  GRS["GuidedRoundSystem (existing, WhenTimeAdvances)<br/>a device-launched round flies the device's line — SD-S4b"]
  DB -->|"FireControl: AimPoint · Steer · ViewFromRound (replicated)"| GRS
  GRS -->|"GuidedFlight: the round, Live (on the device)"| VIEW
  DB -->|"LaserPointing"| LL
```

*What the picture shows that prose hid: a device never enters `BrainTickSystem` — `DeviceTickSystem` ticks it every frame, paused or not, so each
event is read ONCE; the device tick alone WRITES the `Operated` row the station then sends frames for (①), so nothing waits for a frame to go first
(R7-1), and it alone (re)starts the device's run (②), in pause too. Both tick systems share ONE phase runner (without `Prepare`) and both frame
consumers ONE frame-apply routine. Every arrow into a brain is a frame or a message addressed to its TARGET, so nothing writes another entity and the
same routing holds across nodes. In the editor configuration the three node boxes are one process.*

### 2b. The classes

```mermaid
classDiagram
  class SeatDto { <<existing, grows>> Role Station · Accepts plus Device · OperatedBy · StartWith }
  class Mountable { <<NEW, moved out of WeaponSystemParams>> MountKinds · Portable — its PRESENCE is the item gate IsMountable }
  class Stations { <<NEW public lookup — generalises WeaponSystems.Controlled>> OperatedBy host seat → the items a seat runs · per-kind operator rule }
  class FrameIngest { <<existing code, extracted>> unit or device target · OwnsBrain and HeldBy · newest Seq }
  class PossessedBy { <<existing, grows>> StationNodeId · Mode plus Operated · Epoch — two writers split by Mode }
  class OperatorInput { <<existing>> the newest frame — on the unit AND on a device · cleared on an operator change }
  class DeviceDefDto { <<BUILT S1e-1, TKB Gen.Device>> channel names · message kinds · optic steps · stacking offset · the behaviour · profile with BrainTier, no DefaultBehavior }
  class DeviceTkbTranslator { <<BUILT S1e-1, every host>> writes Mountable kind Device + DeviceInfo at creation }
  class DeviceFrameSender { <<BUILT S1e-2, extracted from the station>> one DeviceFrameEvent per operated device · the look rel. to the mount · Viewed · the bound device's presses and axes }
  class ScriptedStation { <<BUILT S1e-2, the verifier>> do possess / view / control — presses by the TKB channel NAME · sends on change }
  class DeviceInfo { <<NEW, unmanaged, recorded>> DeviceTypeId — the device marker: device tick, HUD key, not a unit }
  class BrainTickSystem { <<existing, WhenTimeAdvances>> every brain except devices · Prepare · cadence · SOP }
  class DeviceTickSystem { <<NEW, EveryFrame, Simulation after BrainTickSystem>> DeviceInfo only · operator walk · start and restart · off under ReplayState }
  class BehaviorIngressSystem { <<existing>> AssignNow on the configured instance · refuses a device's assign or clear from others }
  class BrainPhaseRunner { <<existing code, extracted>> serial + parallel phase · BehaviorRunners · one restart callback · fault · no Prepare }
  class RangefinderParams { <<NEW, params DTO>> }
  class RangefinderState { <<BUILT S1c, UnitMemory, brain only>> Mode · Power · Menu · Ranging · LastRange · request Seq · Epoch and press counts — zoom S1d, link inbox SD-S5b }
  class RangefinderBehavior { <<NEW>> resolver · BTreeDefinition · StatefulAction · origin Self }
  class RangefinderHudGizmo { <<BUILT S1d-2, GizmoProjector Hud>> rule DeviceInfo + PossessedBy · its own visibility policy · ViewCanvas primitives on DeviceHud }
  class IGizmoVisibilityPolicy { <<existing>> IsEntityVisible — the device TYPE and HasAuthority of BehaviorState (S1d-2: the projector itself, fixed by the registry) }
  class ViewCanvas { <<BUILT S1d-2, GizmoMap.Contracts>> CoordinateSpace.ViewCanvas · 1280x720 fitted uniformly into the view · text align and baseline }
  class ViewCanvasDrawer { <<BUILT S1d-2, GizmoMap.Presentation>> THE screen pass, 2-D and 3-D · after the cards }
  class DevicePanel { <<BUILT S1c, unmanaged, written on change>> Revision · LampBits · BlinkBits · Values16 · Text4 }
  class DevicePose { <<NEW, unmanaged, replicated>> Orientation · Offset — written by the device only }
  class DevicePoses { <<NEW, one resolver>> World of view and device = the mount chain ∘ pose }
  class DeviceLinks { <<NEW>> Peer2 — where its messages go }
  class DeviceMessageEvent { <<NEW>> Target · From · Seq · Kind · 64 B binary or JSON }
  class OperatorControlFrameEvent { <<existing>> the BODY's frame — CE-1219's Binoculars byte DROPPED (S1d-3, D-75; layout hash updated, R-4301) }
  class DeviceFrameEvent { <<BUILT S1b-2, S1d-3 sent by the station>> one per operated device · DeviceControl: Axes4 · Presses16 · Orientation = the look rel. to the mount · Viewed }
  class DevicePressReader { <<BUILT S1d-3, the one press reader>> DevicePressTracker in each type's state · re-base on a new Epoch }
  class DeviceLooks { <<BUILT S1d-3>> Follow — its own DevicePose from its frame's Orientation, with its optic's field }
  class DeviceOptics { <<BUILT S1d-3, THE optic rule>> FovDegrees = 50° / magnification · FovOf the bound device }
  class CarriedDevices { <<BUILT S1d-3>> Any · AnyViewed — the devices in his own carry seats (declared tick-start reads) }
  class OperatedDevices { <<BUILT S1d-3>> Of station — the Operated rows naming it, by network id: the view cycle }
  class BinocularsState { <<BUILT S1d-3, UnitMemory>> Zoom step · Presses }
  class BinocularsBehavior { <<BUILT S1d-3>> one StatefulAction · ZOOM IN / OUT · DeviceLooks.Follow at the step's field }
  class BinocularsHudGizmo { <<BUILT S1d-3, GizmoProjector Hud>> two eyepieces · mil reticle at the step's field · zoom list · name }
  class DeviceHuds { <<BUILT S1d-3>> IsVisible — the one per-entity HUD policy (type · Operated · brain authority) }
  class PossessionStation { <<existing, grows S1d-3>> the view's SOURCE: BoundDevice · CycleView (B) · ViewLayer.BoundSource · BoundFovDegrees · VIEW label + strip · one DeviceFrameEvent per operated device }
  class OperatorControlBehavior { <<existing, S1d-3>> raises HeldItems Binoculars while CarriedDevices.AnyViewed, lowers after }
  BinocularsBehavior --> BinocularsState : self only
  BinocularsBehavior ..> DevicePressReader : presses
  BinocularsBehavior --> DeviceLooks : its own DevicePose
  RangefinderBehavior --> DeviceLooks : its own DevicePose
  DeviceLooks ..> DeviceOptics : the field
  BinocularsHudGizmo ..> BinocularsState : reads
  BinocularsHudGizmo ..> DeviceHuds : filtered by
  RangefinderHudGizmo ..> DeviceHuds : filtered by
  PossessionStation ..> OperatedDevices : the cycle
  PossessionStation --> DebugGizmoLayer : BoundSource
  PossessionStation ..> DeviceOptics : FovOf the bound device
  PossessionStation --> DeviceFrameEvent : Viewed · the look · the bound device's buttons
  OperatorControlBehavior ..> CarriedDevices : AnyViewed
  class LaserPointing { <<BUILT S1c, unmanaged>> On · Band · Power · Direction in the device frame · Seq echoed by the spot }
  class FireControl { <<NEW, unmanaged, replicated>> Ready · Target · AimPoint · LaunchSeq · Steer2 · ViewFromRound — on the device, written by it, SD-S4 / SD-S4b }
  class GuidedFlight { <<NEW, unmanaged, replicated>> Round network id · LaunchSeq · Live — on the device, written by the MUSCLE, SD-S4b }
  class FireControls { <<NEW, one resolver>> Of weapon → its fire-control device }
  FireControls ..> FireControl : finds
  GuidedFlight ..> FireControl : LaunchSeq
  class OperatorControlBehavior { <<existing>> the weapon controller's brain — fires through ITS weapon channel }
  RangefinderBehavior --> FireControl : self only (a launcher device)
  OperatorControlBehavior ..> FireControl : reads, previous frame · LaunchSeq moved and Ready
  class LaserSpot { <<BUILT S1c, unmanaged>> up to 4 points, each range, strength and the Entity hit · Preview in pause · PointingSeq — written by the muscle }
  class LaserLayer3D { <<NEW, every map host>> }
  class DebugPrimitiveBuffer { <<existing, Fdp.Diagnostics.Contracts, grown S1d-1>> BeginScope · EndScope · AppendHeld re-stamps — Count stamped at the scope's slot }
  class DebugGizmoLayer { <<existing, grows>> BoundSource + ViewFrame keep the bound source's run (S1d-1) · ScreenPass after the cards (S1d-2) }
  class HudScope { <<BUILT S1d-1, meta-primitive, protected>> Source network id · Count — drawn only by a bound view; HudScopes is its one reader }
  SeatDto ..> Stations : OperatedBy
  Stations ..> Mountable : Accepts
  DeviceTickSystem ..> Stations : the operator walk
  DeviceTickSystem --> PossessedBy : writes Mode=Operated
  FrameIngest ..> PossessedBy : HeldBy authorises
  FrameIngest --> OperatorInput : the target's own
  DeviceTickSystem --> FrameIngest
  DeviceTickSystem ..> DeviceInfo : filter
  DeviceTickSystem --> BehaviorIngressSystem : start or restart
  BrainTickSystem --> BrainPhaseRunner
  DeviceTickSystem --> BrainPhaseRunner
  BrainPhaseRunner --> RangefinderBehavior
  RangefinderBehavior ..> OperatorInput : reads its own
  RangefinderBehavior --> RangefinderState : self only
  RangefinderBehavior --> DevicePanel : PanelOut on change
  RangefinderBehavior --> DevicePose : self only
  RangefinderBehavior --> LaserPointing : writes
  RangefinderBehavior ..> LaserSpot : reads
  RangefinderBehavior ..> DeviceMessageEvent : sends and receives
  RangefinderBehavior ..> DeviceLinks : peers
  RangefinderBehavior ..> RangefinderParams : resolved from
  RangefinderHudGizmo ..> RangefinderState : reads
  RangefinderHudGizmo ..> DeviceInfo : keyed on
  RangefinderHudGizmo ..> IGizmoVisibilityPolicy : filtered by
  RangefinderHudGizmo ..> DebugPrimitiveBuffer : drawn inside a scope
  RangefinderHudGizmo ..> ViewCanvas : lays out on
  DebugGizmoLayer --> ViewCanvasDrawer : screen pass
  DebugPrimitiveBuffer --> HudScope : opens and stamps
  DebugGizmoLayer ..> HudScope : filters by
  DevicePoses ..> DevicePose : reads
  DevicePoses ..> Stations : walks the mount chain
  LaserLayer3D ..> LaserPointing : reads
  LaserLayer3D ..> LaserSpot : reads
  DeviceDefDto ..> Mountable : writes at creation
  DeviceDefDto ..> DeviceInfo : adds at creation
  DeviceTkbTranslator ..> DeviceDefDto : reads
  PossessionStation --> DeviceFrameSender : the keyboard and mouse
  ScriptedStation --> DeviceFrameSender : a scenario's trainee
  ScriptedStation ..> DeviceDefDto : channel names
  DeviceFrameSender --> DeviceFrameEvent : publishes
```

*What the picture shows that prose hid: a device TYPE is the four `Rangefinder*` boxes — params, state, behaviour, HUD — in one folder (D-57);
every other box is shared by all devices. Every arrow out of the behaviour is to its OWN components or to a message; the only cross-entity reads
are `DevicePoses` walking the mount chain and the muscle's `LaserSpot`; and `PossessedBy` has exactly one writer per `Mode`.*

### 2c. The sequence — a press while PAUSED changes the HUD

```mermaid
sequenceDiagram
  participant P as panel or keys (station)
  participant S as PossessionStation
  participant X as interaction transport
  participant T as DeviceTickSystem (brain, every frame)
  participant D as RangefinderBehavior (device entity)
  participant M as LaserSpotSystem (muscle)
  participant G as HUD projector (brain)
  participant V as view on the station
  Note over T: earlier: the walk found his body operating the device ⇒ PossessedBy Mode=Operated (replicated) ⇒ the station holds it
  P->>S: RANGE pressed (frame N, sim paused)
  S->>X: control frame, Target = the rangefinder, PressSeq + 1
  X->>T: delivered to the device's owner, readable at frame N+1
  T->>T: pre-pass — the walk (operator unchanged) · the run exists (else started inline)
  T->>T: frame-apply — HeldBy(device, station) ⇒ its OperatorInput = the frame (newest Seq)
  T->>D: BrainPhaseRunner (not while ReplayState.IsActive)
  D->>D: Epoch unchanged · a new press ⇒ LaserPointing On (its own component)
  D-->>M: LaserPointing replicated
  M->>M: trace terrain and bodies, synchronous · paused ⇒ Preview
  M-->>D: LaserSpot (range, the Entity hit)
  D->>D: state.LastRange = range (its UnitMemory)
  G->>G: BeginScope(device) · "452 m" from the state · EndScope ⇒ HudScope Count stamped
  G-->>V: gizmo batch (editor: the local buffer)
  V->>V: FrameFor keeps its bound source's run · draws it in the screen pass
  Note over T,D: devices tick every frame, paused or not, on sim time · in pause they write only themselves (R-4300) · each event is read once
```

*What the picture shows that prose hid: in pause the device still answers within a few frames (bus N+1, the muscle hop, the HUD); the spot it shows
is a `Preview` no other system acts on; and resuming re-reads nothing — the device tick is every-frame, so each frame's events are read exactly once.*

## 3. The design — current (rev 14)

⭐ Decision ids are the original ones, so each row traces to its round in HISTORY. Evidence is `file:line` as measured `2026-11-27`.

### 3.1 The device entity and its components

| # | decision | why / evidence |
|---|---|---|
| SD-1 | a device is an **ENTITY** of a device TKB type; it belongs to a holder in one of the ways of §3.2, or lies in the world with its own position | the user's requirement; carrying, dropping, picking up, replication and late join exist for portable weapons (Entity Control §8m) |
| SD-2′ | its logic state is a **`[UnitMemory]` struct per device type** (e.g. `RangefinderState`) in the DEVICE entity's blackboard store; ⛔ no new state block | `UnitMemory.cs` (Q87, R-237): allocated on first touch, layout-hash guarded, recorded, not scenario-saved |
| SD-6′ / D-7 | the device entity has its **own brain**; its logic is a behaviour on it, run on the node that owns the device | `BrainTickSystem.cs:176` walks every owned `BehaviorState`, not only units |
| D-8 | C# shape: one behaviour of **ONE stateful action** (`[BTreeDefinition]` `.StatefulAction(…)`), stepping a mode enum in its state; a hand-written HSM is allowed | `AdvanceToBehavior.cs` |
| D-57 | a device TYPE is one folder `Hrot.AI.Behaviors/Devices/<Device>/`: params DTO · `[UnitMemory]` state · behaviour (resolver + tree + action) · HUD projector · `PanelOut` · the message DTOs it sends (in `Devices/Contracts/`) | the library's shape (`AdvanceToBehavior.cs`, `HillAttackGizmo.cs`); logic and drawing side by side |
| SD-3 | world effects go through EXISTING seams (an order, a report, a weapon's control); the state is the device's own memory | other systems read typed seams, never a device's private layout |
| R5-8 | **`DeviceInfo { DeviceTypeId }`** — unmanaged, recorded, written once from the TKB at creation: the ONE device marker (the device tick's filter, the HUD key, the "not a unit" test) | recorded, so `dv-replay-hud` finds it; `ReplayState` (not a `NoReplay` tag) stops the tick in replay |
| R5-5 | unit queries that mean *a unit* add `Without<DeviceInfo>` — ~60 production sites read *has `BehaviorState`* that way (`GrenadeReflex.cs:372`, `MineBreadcrumbs.cs:101`, `StressSystem.cs:490`, `ProficiencyFillSystem.cs:65`, …); classified in SD-S1, with a rail that puts a device into a showcase and asserts no unit system touches it | ⚠ which sites misbehave is inferred (many also require `Health`) |
| R7-4 | the device's TKB shape: `DeviceDefDto` (channel names, message kinds, stacking offset, the behaviour) + a `BehaviorProfileDto` **with a `BrainTier`, no `DefaultBehavior`**; `BehaviorTkbTranslator` **skips the tactical block** (`EntityInfo`, ROE, channels, mission queue …) for `DeviceDefDto` types; creation writes `Mountable` and adds `DeviceInfo` — ✅ **built S1e-1** (`DeviceTkbTranslator`; §5a S1e AS BUILT) | the translator adds `BehaviorState` only for a profile and stamps soldier parts with a tier; a `DefaultBehavior` would queue a second start |
| D-26 / D-29 | channel MEANING is TKB data (`DeviceDefDto`: lamp 3 = "LASER", button 0 = "RANGE"); the wire is the same for every device | a new device = a TKB type + its folder |
| D-48 | **`DevicePose { Orientation (to its mount), Offset }`** — unmanaged, replicated, recorded, written ONLY by the device's brain; ONE resolver `DevicePoses.World(view, device)` = the mount chain ∘ the pose, used by the camera, the HUD, the laser and the renderer | one answer to "where does it look" |
| R5-13 | in mouse mode the device writes `DevicePose` from the frame's `Orientation`, which the station fills from the look when no tracker is bound | — |
| D-2 / RV-3 | slice logic is C# / BTree; blueprint access to unit memory is **CE-4705** (later) — a restored node reaches the state with no device change | `GetShared` / `SetShared` went with CE-440 (`StatefulSlotScope.cs:18`) |

### 3.2 Mounting, carrying, manning — and the item gate

| # | decision | why / evidence |
|---|---|---|
| D-1″ | **mounted** on a vehicle or a weapon: a full entity in a host seat of role **`Station`** (a mount point, not a crew seat) whose `OperatedBy` names the seat that runs it; `Accepts` gains `MountKinds.Device`; `StartWith` pre-mounts it (an AI vehicle's designator) | the HMMWV roof-M2 shape (`WeaponSystems.cs:53, :202-211`; `DESIGN_Weapon_Systems.md` §2); ⛔ not `WeaponMountInfo` / `PartMetadata` (CGF-only parts, no network id — `CombatComponents.cs:85`) |
| D-63 / R5-1 | **carried**: a person type gains kit stations **`Kit1…Kit4`** (`Accepts = Device`) beside Hands / Back / Hidden — carrying devices never costs a weapon slot; built in SD-S1 | `CarryStations.cs:77-80, :96-99` take an item by `Accepts & MountKinds`; without kits a rangefinder would displace the rifle |
| D-60 | **stationary**: a device type with one operator seat (role `Gunner`) is MANNED with USE, as a tripod gun is; no separate tripod entity | `OperatorUse.cs:296-304` |
| D-62 / D-46 | **portable**: TAKEN with USE — taking IS the attachment; dropping un-boards it and it lies at its world position; the existing Take / Drop verbs | `OperatorUse.Take`; `Mountable.Portable` |
| D-61 | **stacking** = mounting one device in another device's `Station` (`Accepts Device`): it follows by being mounted | one relation; `DevicePoses.World` walks the chain |
| D-45 / R3-1 / R4-1 | **`Mountable { MountKinds, Portable }`** — unmanaged, `NoScenario`, from the TKB — MOVES out of `WeaponSystemParams`; ⭐ **`Embarkation.IsMountable(e)` = has `Mountable` is the ITEM gate.** SD-S1 classifies BOTH `IsWeaponSystem` predicates (`Embarkation.cs:324`, `WeaponSystems.cs:32`) and every direct `WeaponSystemParams` check (`CarryStations.cs:77`, `OperatorUse.cs:298`, `Carriage.cs:86, :122, :155`, `EntityBodyLayer3D.cs:1648`, `StationWeaponBehavior.cs:118`, `Charges.cs:38` — a lower bound, re-enumerated with `search_graph` + grep at dispatch): item-meaning sites read `IsMountable`, fire-meaning ones keep `IsWeaponSystem`. ⭐ **Every weapon type gets `Mountable`** (`Portable = 0` for a static one) | otherwise a device is refused a station, never offered Take / Man, and is POSSESSABLE; with every weapon `Mountable`, no weapon falls to the body branch (`OperatorUse.cs:160-162`) |
| R3-1 | `Possessability` and `EmbarkOrders` refuse a `Mountable` — *an item is manned or taken, not possessed* | `Possessability.cs:19-20`, `EmbarkOrders.cs:53` refused only a weapon |
| D-47 | the TKB DTO keeps `MountKinds` / `Portable` (the authoring shape); only the runtime component moves | `NedTkbCatalog.cs` and its JSON untouched |
| R5-12 | the operated-set walk recurses ONE level into the stations of each item it finds (carried or manned) — a panel on a manned weapon, a launcher's sight unit (SD-S4, SD-S8) | `WeaponSystems.cs:194-196` is an if / else |
| D-65 / D-67 | a weapon is NOT a device; a weapon may CARRY one (a `Station` of the weapon, `OperatedBy` its gunner / firer — the shoulder launcher's sight unit) | one concept per entity |
| D-64 | every device is drawn where it is (lying, on its tripod, mounted; a carried one only while raised) by the 3-D body layer from its type's kit — SD-S5 | `EntityBodyLayer3D.cs:56, :442, :484` |
| R5-13 | a vehicle whose 12 passenger seats are full mounts a device only in place of a seat | `PassengerBuffer.Capacity` = 12 (`InteractionComponents.cs:19`); a raise is its own row |

⇒ **The devices a trainee has** are the ones his station operates — in his kit stations, in stations his seat operates, the one he mans. All of them
run; his views choose what each shows (§3.6).

### 3.3 The operator — `PossessedBy Mode = Operated`

| # | decision | why / evidence |
|---|---|---|
| D-73 | the operator is **`PossessedBy { StationNodeId, Mode = Operated, Epoch }`** — a new `PossessionMode`, never a new component: who, the take-over counter, the clean-input reset; ⛔ no brain swap | ruling 9; a device is never possessed (R3-1), so the modes never meet on one entity; `Possession.cs:142-147, :370-384` |
| R7-1 | ⭐ `DeviceTickSystem`'s pre-pass runs the operator **WALK every frame for every `DeviceInfo` entity**: operator changed ⇒ write `PossessedBy { the station of the operator's BODY, Operated, Epoch + 1 }` and clear `OperatorInput`; no operator ⇒ remove both. The station's operated set = the replicated rows naming it with `Mode = Operated` (it computes nothing) ⇒ `TryHeld` passes unchanged | the station sends frames only for what it holds (`EntityOrders.cs:271, :283-288`) — a frame-triggered write would never start |
| R4-2 / R3-14 / R2-2 | the walk is a PUBLIC **`Stations.OperatedBy(world, host, seat, dest)`** with no possession gate — `WeaponSystems.Controlled`'s walk generalised (his carry stations, the stations his seat operates, the item he mans); the FILTER is per kind: a weapon keeps `ControllerOf` (fire facts); **a device's operator is whoever carries it, sits in its station's `OperatedBy` seat, or mans it**. `Controlled` becomes its weapon-filtered caller | `ControllerOf` returns nobody for a non-weapon (`WeaponSystems.cs:43, :52`); `StationsOperatedBy` is private and possession-gated (`:202`) |
| R5-3 | the operator's **BODY** = the station's Riding soldier first (StationClaims' rule), else the unit it holds | a station in a vehicle holds the rider AND the vehicle (`StationClaims.cs:26-27`); a rider takes no frames (`Possession.cs:258`) |
| R7-10 / R6-1 | the device walk OWNS every `Operated` row; **`PossessionSystem` skips them entirely** (`ReleaseStation`, `ReleaseDeparted`, `ReleaseOtherFps`); removing an `Operated` row publishes **no** behaviour clear. Two writers of `PossessedBy`, split by `Mode` (`PossessionSystem`: `Fps` / `Riding`; the device walk: `Operated`), recorded on the component and in `HrotOwnershipGroups` | `Release` publishes `ClearBehaviorEvent{Origin=Possession}`, which outranks every origin (`Possession.cs:311-317, :386-391`); `ReleaseOtherFps` (`EntityOrders.cs:236`) |
| D-73 / R6-7 | the ~19 readers of `PossessedBy` outside the core are classified in SD-S1 — where *a human took over this unit* is meant, `Mode != Operated` (or `Without<DeviceInfo>`). First `PossessionSystem` and `EntityOrders`; then `DriveHandOver.HeldHere` (newest `Epoch` across entities, `DriveHandOver.cs:200-206`) and `StationClaims.TrySideOf` (the side of the last held entity, `StationClaims.cs:56-64`) — both exclude `Operated` | grep, a lower bound: squad roster, debrief, briefing, deploy, `HttpControlledUnits`, `HeatSourceSystem`, `HullBreakGate`, `WeaponSystems` |
| R7-5 | the side lock for an `Operated` device is its **operator's body's** side | `SideLock = StationMode.SideOf(world)` (`EntityOrders.cs:81`) would refuse a neutral device (`TryAddress` → `WrongSide`) |
| R7-11 | the device keeps in its state the `Epoch` it last saw; a new `Epoch` ⇒ its press counters re-base (no press fires) | the station's `Seq` is per station (`PossessionStation.cs:1622, :1911`); another station's counters would fire phantom presses |
| D-168 *(SD-S5b, `2026-11-28`)* | a device STACKED in another device's station is operated by the operator of the stack's ROOT (`DeviceOperators` rule ④, recursive, depth ≤ 4); its own look and tracker are ignored while stacked (D-56) — the master's tracker turns the whole stack | one operator per mount, as a crew seat runs its station; the stack is one physical unit |

### 3.4 Input — one control frame per device

| # | decision | why / evidence |
|---|---|---|
| D-43 / D-40 / D-44 | **one `OperatorControlFrameEvent` per operated entity, targeted at it**; the event itself grows: `Seq`, `Axes4`, `PressSeq16` (press COUNTERS), `Orientation`, `Position` (with present flags), and on the unit's frame `BodyOffset`; the unit-only fields go unused in a device's frame | latest-wins and counters work per target unchanged (`Possession.cs:76-104`); the transport delivers to the target's OWNER (`InteractionTransport.cs:385`); old recordings do not matter (🔒 user) |
| D-38 / SD-5 | the keyboard / mouse fill the frame of the **FOCUSED view's device** (the keymap's device scope, inside the Embodied hat); each replica / tracker fills ITS device's frame — no switching. Adapters: keyboard / mouse (SD-S1), gamepad (SD-S2 — `Raylib-cs 7.0.2` exposes it, HROT calls none yet), a physical replica (a node extension, SD-S5) | the logic never knows which |
| D-50 / D-56 | trackers are station input channels, each bound to ONE entity: orientation and / or position → that device's frame; every device has its own channel; a mounted (stacked) device ignores its own tracker while mounted | — |
| D-51 | a body tracker fills the UNIT's frame **`BodyOffset`** (a continuous vector) over the base the player still moves; `Lean` stays the discrete posture it is | `Lean` is a side, not a displacement (`PossessionStation.cs:1858-1863`; `Possession.cs:119-121`) |
| SD-15 / RV-6 | look and camera motion stay LOCAL on the station (mouse look, smoothing between steps, on the wall clock); the device owns the zoom STEP and the sensor mode | a round trip per mouse move would lag |
| R3-5 / R7-7 | the UNIT's frame names what its views show — **`ViewedDevice`** (network id or none) — so the body's brain raises the held binoculars; it **replaces** the frame's `Binoculars` level **in SD-S1** (D-75 — the user dropped CE-1219) — ⭐ **as built (S1b-2 / S1d-3): the DEVICE frame's `Viewed` flag**, read by the body's brain through `CarriedDevices.AnyViewed`; the `Binoculars` byte is gone from the body frame (§3.10 S1d-3 AS BUILT) | `OperatorControlBehavior.cs:104-108` |

### 3.5 The device tick

| # | decision | why / evidence |
|---|---|---|
| D-72 | ⭐ **`DeviceTickSystem` (`EveryFrame`) ticks every `DeviceInfo` entity, paused or not; `BrainTickSystem` ticks none** (`Without<DeviceInfo>`); `PossessionSystem` skips device targets. Each frame: ① return while `ReplayState.IsActive`; ② the serial pre-pass — the operator walk (R7-1), then start / restart (R6-2); ③ ingest the device frames with the frame-apply routine; ④ tick the behaviours through `BrainPhaseRunner` | 🔒 user: a device reuses the brain machinery, it is not an AI. One `EveryFrame` entry ⇒ every event is read ONCE (`SystemScheduler.cs:240-270`: only `WhenTimeAdvances` systems get the step window); no AI cadence policy reaches a device |
| R3-2 | the **frame-apply ROUTINE** is extracted from `PossessionSystem` and serves both: `OwnsBrain && HeldBy`, newest `Seq` → the TARGET's own `OperatorInput` (one input component for units and devices) | `Possession.cs:257, :259` |
| D-72 / R6-3 / R7-2 | **`BrainPhaseRunner`** — the extracted shared phase: the due list, the phase job, deferred follow-ups, `Finish`, the fault end; serial AND parallel (`Parallel` off, `HROT_SERIAL_BRAINS`); inputs: the behaviour registry, **ONE restart callback** (finish, fault, relayout — devices restart inline, `BrainTickSystem` keeps its event), the terminal-dedup record per owning system. ⛔ **No `BrainPhase.Prepare`** — `BrainTickSystem` keeps calling it. Cadence, SOP slots and the dead query stay `BrainTickSystem`'s | `BrainTickSystem.cs:321-425` (~100 lines), `:323`; `Prepare` runs world-wide AI hooks — `AirArenaSystem.PrepareFrame` is a world WRITER; `RestartIfRelaidOut` restarts by an event only the time-advancing ingress reads |
| R6-2 / R7-12 | the pre-pass **OWNS the device's run**: a device with no run (new, finished, faulted, relaid out) is started from its type (`DeviceInfo.DeviceTypeId` → the behaviour its `DeviceDefDto` names) **inline, by `AssignNow` on the configured `BehaviorIngressSystem` instance passed in** (as `RuleEditSystem(_missionControlModule.Ingress)`, `CgfLogicPack.cs:339`) — in pause too. A device's run never ends: finish, fault and relayout restart it | a behaviour starts only through the ingress (`WhenTimeAdvances`, `BehaviorIngressSystem.cs:38-44`; `AssignNow` `:1135`) and sessions boot paused ⇒ no brain, frames refused (`OwnsBrain`, `Possession.cs:405`); a new service would drop the ingress's configuration (`Holds`, `TasksTakenByOrders`) |
| R7-4 | the device's run has origin **`Self`**; the ingress **refuses an assign / clear aimed at a `DeviceInfo` entity** from anyone but the device tick — ✅ **built S1e-1** (in `Admit`, the one gate) | an order, a mission or a reaction could otherwise replace it |
| R6-6 / R7-12 | phase **`Simulation`, after `BrainTickSystem`**, registered by `CognitiveRuntimeModule`; it takes `gateOnAuthority` like the other cognitive systems (rails that index `SimulationSystems` by position are updated) | a device reads its carrier's state of THIS tick; the HUD projector (`PostSimulation`) draws what it just wrote |
| R6-4 / R-4300 | **pause = sim time** for a device (dt = 0, `GlobalTime` frozen): anything that simulates (a battery, a timer, a drone's state) freezes. In pause a device changes only ITSELF (state, panel, pose, pointing) — ⛔ no world effect. Only observation runs on the WALL clock — input and camera / joystick smoothing — and that lives on the station; a HUD's visual blink is the projector's, by frame count | 🔒 user: *"drone battery must freeze … only observation related stuff should keep working, using wall clock time"*; R-4300 is the device-local exception to R-3114 |
| D-72 / R3-10 | read once; newest `Seq`, the press counters and the message `Seq` stay as cheap guards | — |

⭐ **S1a AS BUILT (`2026-11-27`)** — `FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/DeviceTickSystem.cs` + `DeviceInfo.cs`. ⚠ **Deviation from D-72, argued:** NOT an
extracted `BrainPhaseRunner` — **`DeviceTickSystem` is a SUBCLASS of `BrainTickSystem`** with its own `[TickMode(EveryFrame)]` (the attribute is
`Inherited = false`, `SystemAttributes.cs:80`, so each type states its own mode): it runs LITERALLY the same tick code, serial and parallel, with
each instance's own records — less code than an extraction and no second loop. `BrainTickSystem` gains four hooks (`IsDeviceTick`,
`BeforeDeviceTick`, `RequestRestart`, the `Without<DeviceInfo>` / `With<DeviceInfo>` tier filter) and skips its AI-only steps on the device
instance (retiring the dead, `BrainPhase.Prepare`, the experimental cadence, the SOP slots). `DeviceInfo { DeviceType, Behavior }` (component id
219, recorded) is the marker AND names the behaviour the pre-pass starts (in pause too) and restarts after a finish; a refused start is not
retried every frame; nothing during a replay; registered by `CognitiveRuntimeModule(…, deviceIngress)` LAST, on the CGF pack's configured ingress.
Rails: `DeviceTickSystemTests` (6, incl. 0 B per steady frame). 📌 Found on the way: a lambda capturing a local in `ExecuteCore` allocated its
closure EVERY frame (32 B) — caught by the existing CE505 / CE417 0 B rails, fixed by building the queries in their own method.

⭐ **S1b-1 AS BUILT (`2026-11-27`)** — `PossessionMode.Operated = 3` (CONTROL without a body: `StationBody.IsBodyMode` is false for it, so every
body / side / briefing reader already ignores a device). `FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/DeviceOperators.cs` is THE walk and the ONE
writer of a device's row: operator = its own gunner seat (manned) · the person carrying it · the occupant of the seat operating its host station;
the row names the station of that operator's BODY, else no row; a change bumps the epoch and clears the input. Run by the device tick's pre-pass every
frame (R7-1 — the station reads the replicated row; the existing `HeldBy` gate then authorises its frames). The possession core never releases an
`Operated` row (ReleaseStation, ReleaseDeparted, ReleaseKilled, ReleasePossessionEvent) and never applies its frames (the device tick will, S1b-2).
Rails: `DeviceOperatorTests` (4; the release guard red-proved).

⭐ **S1b-2 AS BUILT (`2026-11-27`)** — ⚠ **Deviation from R3-2 / R3-5, measured:** the device section is NOT added to the body's
`OperatorControlFrameEvent` / `OperatorInput` — their recorded layout hashes are PINNED so earlier recordings replay (CE-11027,
`PossessionReplicationTests`; adding a field changed them and `SchemaValidator` refuses a changed event). ⇒ ONE `DeviceControl` (4 axes, 16 press
counters, tracker orientation / position + present-flags, body offset, `Viewed`) travels in its OWN `DeviceFrameEvent` (event id 5204) into its OWN
`DeviceInput` (component id 228) on the device; the device tick ingests it every frame (the `HeldBy` gate, `Operated`, newest `Seq`); a change of
operator clears it. `ViewedDevice` on the unit frame is replaced by the device frame's `Viewed` flag — the body's brain reads its carried binoculars
device's `DeviceInput` (a cross-entity read of another phase: allowed). `PossessionSystem.ApplyFrame` is now the ONE body frame-apply routine.
Local until SD-C (the interaction transport carries no device frame yet). Rails: `DeviceOperatorTests.S1b2_…` (red-proved).

⭐ **S1b-3 AS BUILT (`2026-11-27`)** — `MountKinds.Device = 32` (no weapon declares it); four KIT stations appended to the ONE person
carrier definition `CarrierDefDto.PersonCarrier()` (seats 4–7, `Accepts = Device`, stowed) — a weapon still finds its hands / back / hidden slot
(`Accepts & Carried`), a device the first free kit (rail `PersonCarrierTests.S1b3_…`, red-proved). ⚠ Every person type's seat data changed
(8 seats) ⇒ the scenario goldens that hash a person's `CarrierSeats` / `CarrierStations` / `PassengerBuffer` move hash-only at the next nightly
(as CE-4711). `DevicePose` (component id 229) + `DevicePoses.TryWorld`: ⚠ simplified from D-48's "walks the mount chain" — the engine already
places every embarked item at its host station each frame (`EmbarkedStateSystem.cs:144-149`, WS-2, chaining through a device on a device), so the
world pose is the device's own `SimTransform` ∘ `DevicePose` (seam law).

⭐ **S1c AS BUILT (`2026-11-27`)** — the laser rangefinder. **Components** (unmanaged, recorded, `NoScenario`; `FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/`):
`LaserPointing { On, Band, Power, Direction, Seq }` (id 231), `LaserSpot { Points[4] {Point, Range, Strength, Hit, Part}, Count, Preview, PointingSeq }`
(232), `DevicePanel { Revision, LampBits, BlinkBits, Values[16], Text[4] FixedString32 }` (233) + `DevicePanels.Write` (the one on-change writer,
bumps `Revision`). **`LaserSpotSystem`** (`EveryFrame`, `PostSimulation`, registered in `CombatModule` beside the round path — the SimHost's and the
editor's muscle): from `DevicePoses.TryWorld` along the pointing, terrain by `WorldQuery.Of(view).Trace(…, Fire)` (the first solid crossing, a wood's
share-stop skipped), bodies by `SpatialHashGrid.QuerySegment` + `BodyPartRay.TryHit` (the round's part test) else the collider's cylinder; never its
carrier / his ride / another device / carried gear; nearest first; `Preview` when dt = 0; off under `ReplayState`; written only on change; 0 B steady.
**The device folder** `Hrot/Subsystems/Hrot.AI.Behaviors/Devices/Rangefinder/`: `RangefinderState` (`[UnitMemory]`: mode, power, menu, ranging,
`LastRange` / `LastHit` / preview, request `Seq`, the epoch and the four press counters last seen) and `RangefinderBehavior` (`DeviceRangefinder`, one
`StatefulAction`, `NoParams`): presses = moved counters, re-based on a new `PossessedBy.Epoch` or on input appearing after none (R7-11); RANGE starts
a request (`Seq` + 1, laser on), the spot answering THAT seq gives the range (SINGLE: laser off; CONTINUOUS: on until RANGE again); MODE / MENU /
SELECT step the mode and the menu (MODE · POWER · EXIT); pointing and panel written on change; answers in pause. Rails: `LaserSpotSystemTests` (8),
`RangefinderBehaviorTests` (7, incl. end-to-end through the production registry + `DeviceTickSystem` + `LaserSpotSystem`, in pause, and 0 B).
⚠ **Deviations, argued:** ① `LaserPointing` gains a request **`Seq`** echoed by `LaserSpot.PointingSeq` — without it a device one hop from the muscle
reads the spot of its PREVIOUS emission as the answer; and it drops LS-14's "origin offset" — the origin is the device's world pose, which already
composes `DevicePose.Offset`. `Direction` is in the **device's frame** (zero = its forward +X), so a carried device never rewrites its pointing as its
carrier moves (sent on change only). ② `Preview` is per SPOT, not per point (all points come from one trace on one frame). ③ S1c writes the first
return only (`Count ≤ 1`); the four slots wait for partial obscurants (SD-S6). ④ `Hit` is this node's `Entity` — SD-C's descriptor translates it
(like `IsEmbarkedTag`), not an `EntityRef` now. ⑤ Strength is a documented stand-in, `Power / (1 + (range / 1 km)²)`; max range 10 km. ⑥ **No TKB
`DeviceDefDto` yet** (R7-4): `DeviceInfo.Behavior` already names the behaviour the device tick runs, and no translator creates a device from its type
until a scenario places one (S1e). The behaviour declares `[Behavior(Requires = DeviceInfo)]` so `BehaviorFit` offers it to no unit. Channels
(RANGE 0, MODE 1, MENU 2, SELECT 3) and panel slots are placeholders in `RangefinderChannels` / `RangefinderPanel` until the type names them (D-26).
⑦ `RangefinderState` holds no zoom step (the binoculars, S1d) and no link inbox (SD-S5b). ⑧ The device does NOT yet write `DevicePose` from the
frame's orientation (R5-13) — it needs the station's look, S1d.

#### CE-3538 AS BUILT (`2026-12-04`) — the laser's wire on a split (R7-8's descriptors, SD-C's laser half)

```mermaid
sequenceDiagram
  participant B as brain node (the device's logic: RangefinderBehavior / DesignatorBehavior)
  participant M as muscle node (CombatModule: LaserSpotSystem)
  B->>B: LaserPointing (Seq+1, On) and DevicePose (the operator's look), on the device
  B-->>M: dtLaserPointing 264 + dtDevicePose 265 (Brain group, on change)
  M->>M: trace from DevicePoses.TryWorld along Direction ⇒ LaserSpot ON the device (PointingSeq = Seq)
  M-->>B: dtLaserSpot 266 (the Muscle group, which a device has now, Hit as its network id)
  B->>B: the spot answering Seq ⇒ HasRange / the range on the panel
```
*What the picture shows that the prose hid:* the muscle needs the device's POSE as well as its pointing — the beam's direction is in the device's frame,
composed with `DevicePose` on the node that traces, so the pose crosses too (§2c named only the pointing).

| as built | where | why |
|---|---|---|
| ⭐ three descriptors, the `EntityFireControlTranslators` shape (whole component, on change, keyed by the device's network id): `dtLaserPointing` 264, `dtDevicePose` 265 (Brain group), `dtLaserSpot` 266 (Muscle group) | `EntityLaserTranslators.cs`, `SharedTranslatorPack`, `NedOwnershipGroupBinding`, `HrotOwnershipGroups` | LS-14, R7-8 |
| ⭐ **a device gets the Muscle group** (`HrotOwnershipGroups.HasKinematics`: `DeviceDefDto`) — R7-8's "a muscle-owned group by a device descriptor" | rail `RoleGroupOwnershipStrategyTests.CE3538_…` | 📐 measured on the split before: a device carried **no ownership map** (its creator, the brain, owned every descriptor), so the muscle's spot could never be published. Its place is still set on every node by `EmbarkedStateSystem` (WS-2, as a weapon system's) |
| `LaserSpotPoint.Hit` crosses as the body's network id (0 = terrain / unknown here), resolved on arrival — deviation ④ above is resolved | `EntityLaserSpotIngressTranslator` | — |
| ⏳ NOT in this slice: `DevicePanel` (the station is on the brain on every split that exists; a station on another node is SD-C's) · the station's map on a third node (D-162) now gets the beam through the same descriptors | — | handoff F-1 scope |
| 📐 measured: `dv-range-targets` through `cluster-verify-split.py` **9/9** (was 0/9) and the other nine laser scenarios — see the [report](../../blueprints/batches/REPORT_Backend_Split_Reds.md) | — | — |

#### CE-3539 AS BUILT (`2026-12-04`) — a round lives SIM seconds, never frames (the RWS at 600 m on a split)

| as built | where | why |
|---|---|---|
| ⭐⭐ **a round's lifetime is SIM time since it was fired** — `BallisticProjectile.SpawnAt` (APPENDED, sim instant) vs the lifetimes the code states in ticks at `GuidedRound.TicksPerSecond` (a bullet's 120 = 2 s, an arc round's 3600 = 60 s, `ArcLifetimeTicks`, a missile's `LifetimeTicks`) ÷ 60 | `FireProcessingSystem` (sets it) · `BallisticsSystem` (the expiry) | 📐 measured (`dv-rws-point`, split, `--dump-shots`): every RWS round ended `Expired` 215–230 m out — the headless SimHost ticks ~240 Hz, so 120 FRAMES were ~0.25–0.5 s. A 60 Hz node is unchanged (frame n is n/60 s); ⭐ a pause no longer ages a round either (sim time stands, frames do not) |
| ⚠ `SpawnTick` stays (the recorded layout) but no longer drives the lifetime; the tick counts that ARE ticks (the raycast lag: `StoppedRoundGraceTicks`, `ContactHitWaitTicks`) are unchanged | `CombatComponents.cs` | a raycast resolves in ticks, not seconds |
| ⭐ the aim half of CE-3539 is the harness's: a timed stick hold integrates its exact `for` at any frame rate (`ScriptedStation.HoldScale`, [Scenario Regression §11.6](../../DESIGN_Scenario_Regression.md)) | — | the cross landed ±0.002 rad off at the brain's ~18 Hz |
| 📐 measured: `dv-rws-point` through `cluster-verify-split.py` **10/10** (was 8–9/10); rail `BallisticsSystemTests.CE3539_*` (red-proved: the lifetime counted in frames ⇒ gone at frame 121 at 240 Hz) | | |

#### CE-3544 AS BUILT (`2026-12-05`) — the loaded split's timing rows wait on state (7 dv-* scenarios)

| as built | where | why (📐 measured loaded) |
|---|---|---|
| ⭐ TRACK waits on `SightHit`; the gun's FIRE and the pause wait on `on lay`; the yaw row waits on the nudge's release | `gen-devices-scenarios.py` `RWS_LOCK_ANCHORS`, `RWS_ON_LAY`, `RWS_NUDGE_*` | TRACK landed 0.5–1 s after the tank passed the cross; 🔴 the overlapping stick holds laid the line 5° down (one `_axesUntil`) so the muscle ranged the ground |
| ⭐ in-flight presses / windows from the `launched` shot anchor (`dv-steer-manual`, `-view-toggle`, `dv-retarget-in-flight` + its twin `dv-nolink-fixed`); states bounded by the next STATE row, not a fixed offset | same | the round leaves 0.5–1.1 s after FIRE; a VIEW before it flies is refused |
| ⭐ `dv-switch-devices`: the raise judged from its arrival (`raised`), the never-HUD windows end `-0.01` before the re-bind | same | WeaponPosture is the muscle's; the live driver applies then samples in one frame |
| ⛔ **not fixable by a wait:** `dv-steer-in-flight`, Shot 2 of `dv-steer-manual`, flight 1 of `dv-steer-view-toggle` | — | the brain aims at the tank's replica 9.7 m (1.1 s) behind and the stick reaches the muscle 1.1 s late; filed as [CE-3550](../../blueprints/Blueprint_Issues_Tracker.md) (loaded-only; no scripted lead, it would mask a real latency) |

### 3.6 Views and the HUD

| # | decision | why / evidence |
|---|---|---|
| D-38 / D-66 | a station has views (its 3-D map today, several side by side later); each **VIEW is bound to ONE source** — a device, the possessed unit's weapon sight, a vehicle / aircraft cockpit, or none (the plain eye); station-local UI state, never simulation | 🔒 user: several replicas run at once; the trainee picks what each map shows |
| D-21 / D-10 / D-15 / D-16 | a device type's HUD is a **`[GizmoProjector]` class** (`RangefinderHudGizmo`) run by the existing `StatelessGizmoSystem` **on the BRAIN** (as `HillAttackGizmo`), reading the type's `[UnitMemory]` state with `UnitMemory.GetInView`; the existing `DebugPrimitivesBatch` ships it. ⛔ The blackboard never leaves the brain; the station runs no device code | `CgfSubsystem.cs:755-777`; `HillAttackGizmo.cs:22`; the store is brain-owned, 0 wire refs (`HrotOwnershipGroups.cs:41-44`) |
| D-41 / R4-5 / R5-7 / R6-5 / R6-9 | the run is scoped by a meta-primitive **`HudScope { Source (network id), Count }`**, opened and closed by the SYSTEM — **`BeginScope(source)` / `EndScope()` on the `Fdp.Diagnostics.Contracts` `DebugPrimitiveBuffer`** (the one with `IsProtected` / `StoreProtectedWhenFull`): `Count` is stamped at the scope's ACTUAL slot after the projector ran (`0` when the scope was evicted or the run did not fit); a re-appended reused picture's scopes are re-stamped; an empty scope is dropped; `HudScope` is protected; the HUD layer is never refused at emit; an eviction inside a run leaves a meta shape (skipped by every drawer), counted in `DroppedCount` | the 64-byte primitive has no free field for a source (`DebugPrimitive.cs:18-27`); the buffer refuses by layer (`DebugPrimitiveBuffer.cs:82-88`) and evicts when full (`:94-106`); the other `DebugPrimitiveBuffer` (GizmoMap.Contracts) has no protection |
| R3-4 / R5-4 | ⭐ a `HudScope` run is **drawn ONLY by a view bound to its `Source`**, filtered ONCE per frame before triage (`DebugGizmoLayer.FrameFor`); every other buffer reader skips the WHOLE run through **ONE helper in `GizmoMap.Contracts`** beside the triage; `HudScope` joins every meta skip list (the 3-D triage, the 2-D renderer, Stride's `DebugPrimitiveRenderer3D`, `DebugApiService.Panels`); a rail per reader family | otherwise every unbound reader draws every HUD (the director-mode map, the CGF window, the Stride IG `StrideNodeShell.cs:232`, `GizmoViewerFrontend`, `GizmoFramePanel`, `MapSelfCheckSystem`, `TerrainLayer2D`) |
| R6-5 / R7-3 | projector keying: its **rule requires `DeviceInfo` + `PossessedBy`** (an un-operated device draws nothing); its per-entity **visibility policy** (`IGizmoVisibilityPolicy.IsEntityVisible`, supplied per projector by the registrar's resolver) tests **the device TYPE and `HasAuthority<BehaviorState>`**; it declares no G5 inputs (re-run each frame) | rules match component TYPES only (a bitmask); `BehaviorState` exists on every CGF node at ghost promotion; `StatelessGizmoSystem.cs:454` |
| R2-10 / R3-13 | the HUD family's policy is fixed in the registrar: visible while operated, `DrawsOffScreen`, no zoom LOD, exempt from the node's and the viewer's layer mask, never cut by the frame budget, never served from a held picture | `DebugGizmoLayer.cs:150-154`; CE-2402 |
| R2-1 | `Screen` primitives join the 3-D map's existing post-3-D screen pass (with the `EntityCard`s) — one screen-space drawer for both maps | `DebugGizmoLayer.cs:211-241`; `DebugPrimitiveTriage3D.cs:140-148` resolved only `EntityLocal` |
| D-3f | the HUD is a gizmo LAYER (`DebugTraceLayers.DeviceHud`) with its own projector family; on whenever a view shows a source — not a debug toggle | 🔒 *"basically just a layer"* |
| D-66 / R4-4 | a projector runs **where its data is**: a device's on the brain; a weapon sight's / cockpit's (replicated components) on the STATION only — it takes a station-only constructor service, so a brain registers none by construction | `GizmoReflectionRegistrar.RegisterAll` skips a projector whose services the host cannot supply (`reportUnserviceable`) |
| R3-7 | the station's view filter applies the station's `hud.*` features to NON-device sources' runs; a device's HUD is its own display, not feature-gated | `DESIGN_Player_HUD_And_Debrief.md:32` (R-4115) — STATUS `known-conflict` |
| D-68 / D-69 / D-70 | SD-S8: aimed with the camera at its front-most position ⇒ the view's source becomes the weapon's **SIGHT** (FOV from the type; a weapon carrying a sight DEVICE shows that device; releasing aim returns); the **cockpit** is a source (`FighterHud` folded into a projector, keeping its rail); the station's hand-drawn HUD parts migrate one source at a time, each with its rails and a frame rail against a mockup | the trigger exists (`PossessionStation.cs:62-66`, UC-3); no rush removals; R-4138 |
| D-71 | a view's day / night follows its source (`SensorView` per view, Sensor View G-10); the map-wide setting stays for the plain eye | one sensor-view rule, chosen per view |
| D-4′ | `StationId` = the node (low 16 bits) + a seat index (high 16) — the editor as server and the gateway's per-client stations each get their own | `StationId.cs:14-29`; `DeployFlowApi.cs:58` |
| D-17 / D-23 | `ValueBinding` (a meta-primitive the station fills with a local value — the look heading, the reticle; §3c in HISTORY) stays an option for a HUD that must follow the look with no round trip; in no slice yet | known-rot |
| D-20 | editor configuration: brain and station are one process — the projector draws straight into the local buffer | — |
| D-24 / D-27 | ⛔ change-only sending is NOT built (the publisher resends the node's buffer each frame a reader exists, `DebugPrimitivesBatchPublisherSystem.cs:33-50`; CE-1480 G5 only reuses the picture); lean: a GENERIC change gate in the publisher, safe once the subscriber keeps the last batch per producer (SD-C) | one rule for every gizmo |
| R7-13 | ⚠ `BeginScope` / `EndScope` assume no other producer appends mid-run (`AppendRaw` is a lock-free `Interlocked` append) — **measured before SD-S1's ui half**; if `PostSimulation` producers run concurrently in the threaded node, the scope is written per producer buffer and merged | ⚠ S1d-2: `ForeignAppendsInScope == 0` asserted in the end-to-end rail (also under `HROT_PARALLEL_SIM=1`); a THREADED-NODE run still unbuilt (see S1d-2 AS BUILT ⑤) |

⭐ **S1d-1 AS BUILT (`2026-11-27`)** — the scope and the bound-view filter. `DebugPrimitiveShape.HudScope = 16` (Meta ⇒ protected, never refused by
layer, never evicted; payload `HudScopeSource` long @24, `HudScopeCount` int @32 — no free field needed). ONE reader, **`HudScopes`**
(`GizmoMap.Contracts/Primitives/HudScopes.cs`, beside the triage): `Keep(frame, boundSource, ref scratch)` (the bound run kept with its marker
removed, every other run removed whole, the frame itself when it has no scope, 0 B), `Unscoped` (bound to nothing), `After(frame, i)` (the index-loop
skip, clamped). Buffer (`Fdp.Diagnostics.Contracts`): `BeginScope(source)` returns the slot; `EndScope()` stamps the count at that slot; an empty scope
rolls the cursor back (`EmptyScopesDropped`); a protected primitive evicting a run's line leaves a meta shape inside the run (already in
`DroppedCount`); `AppendHeld(span)` re-appends a held picture re-opening each scope (used by `StatelessGizmoSystem`'s two reuse paths — CE-1480 G5 and
CE-2402 — and by `DebugPrimitivesBatchSubscriberSystem`, so a run the receiving buffer refuses or drops in part never swallows the next producer's
primitives); `ForeignAppendsInScope` counts appends from another thread while a scope is open (R7-13). Views: `DebugGizmoLayer.BoundSource`
(station-local, 0 = the plain eye) + `ViewFrame()` — every read in the layer (2-D, 3-D triage, cards, the terminal's meta and picks, `FrameFor`) goes
through it. Readers that skip runs whole: the 3-D triage (`CulledByScope` — Stride's `DebugPrimitiveRenderer3D` and every raw triage), GizmoMap's
2-D renderer (the standalone `GizmoViewerFrontend`), `GizmoFramePanel`, `DebugApiService.Panels` (the HTTP dump; S1e's `hud` cue will read a run
through a bound view), `MapSelfCheckSystem`. Pass-through, scopes kept: the batch publisher, the DDS publisher, the held pictures, the subscriber.
Not readers of the shared buffer: `TerrainLayer2D` (its own plan buffers). Rails: `HudScopesTests` (5), `DebugPrimitiveBufferLayerTests.S1d1_*` (8),
`DebugGizmoLayerGizmoTests.S1d1_*` (3), `GizmoFramePanelTests.S1d1_*`, `PrimitiveKindTests` (the table row).
⚠ **Deviations, argued:** ① a run that OVERFLOWS keeps the count of what was STORED, not 0 — a 0 would release the stored part to every reader
(R5-7 meant "the run is not trusted"; trimming it to what fit keeps it scoped). ② A scope opened on a FULL buffer is not stored (`BeginScope`
returns −1, counted in `DroppedCount`) instead of evicting a plain primitive for a count-0 marker — the run's plain primitives could not be stored
either, so the slot would buy nothing. ③ The gateway (`HrotGizmoHost`, SimNetGateway) is outside this repo — its meta drop stays an SD-C row
(D-5). ④ The ingress translator (`DebugPrimitivesIngressTranslator`, to be retired at SD-C) still appends raw. ⑤ **R7-13's threaded-node rail is
NOT built:** no rail in the repo boots the threaded node with a gizmo producer; built instead the detector (`ForeignAppendsInScope`, railed with a
second thread) that such a run reads — S1d-2, whose projector opens real scopes, asserts it is 0 in a threaded-node run.

⭐ **S1d-2 AS BUILT (`2026-11-27`)** — the rangefinder's HUD. **Projector:** `Hrot.AI.Behaviors/Devices/Rangefinder/RangefinderHudGizmo.cs`
(`[GizmoProjector(typeof(DeviceInfo), typeof(PossessedBy), Hud = true)]`, D-57's folder) — reads `RangefinderState` (`UnitMemory.GetInView`; `RangePreview`
already in the state since S1c, no new field), declares no G5 inputs, 0 B per steady frame (constant texts built once, the range formatted into a
stack span). It IS its own `IGizmoVisibilityPolicy` (R7-3): the device TYPE (`DeviceInfo.Behavior` is the rangefinder's — the type id stays
data until `DeviceDefDto`), the row is `Operated`, `HasAuthority<BehaviorState>`. **The HUD family (R2-10 / R3-13):** `GizmoProjectorAttribute.Hud`;
`StatelessGizmoRegistry.Register` — where reflection AND hand registration both pass — fixes the family's policy: off screen, no zoom band, the
projector's own policy beats the host resolver's (⚠ deviation: the REGISTRY, not `GizmoReflectionRegistrar`, so no path can skip it);
`StatelessGizmoSystem` opens `BeginScope(NetworkIdentity.Value)` / `EndScope()` around each HUD draw (D-41 — the source is the network id the
station binds to; no network id or no buffer ⇒ nothing drawn, never an unscoped HUD), never budget-cuts a HUD rule, never holds it (CE-2402, CE-1480
G5 skipped). **Layer:** `DebugTraceLayers.DeviceHud = 253` — in the always-on range, so neither mask hides it and no film draws it (D-3f).
**The screen pass (R2-1):** ⚠ deviation — the HUD is NOT `CoordinateSpace.Screen` (pixels from the top-left cannot place a HUD whose view size the
brain never knows) but a new **`CoordinateSpace.ViewCanvas = 4`**: a 1280 × 720 canvas fitted uniformly and centred into the view (`ViewCanvas`,
GizmoMap.Contracts — the one writer/reader of its text alignment, carried in a canvas text's `LineOffsetPx`, and its baseline `TextY`). Both
renderers set canvas primitives aside (`DebugPrimitiveRenderer2D.ScreenPassPrimitives`, `GizmoRenderer3D.ScreenPass` — which also takes plain
`Screen` shapes, before drawn as metres in 3-D) and `DebugGizmoLayer.DrawOverlay` draws them after the cards with **one drawer**,
`GizmoMap.Presentation.ViewCanvasDrawer`, on both maps. Text styles `GizmoTextStyle.Halo` / `HaloBold` (the mockup's dark halo; bold = drawn twice —
the gizmo font has one face). **Fidelity (R-4146):** `RangefinderHudFrameRail` renders panels 2–5 on the real 3-D map bound to the device and measures
each element at the mockup's anchor (range centred bottom, lamp top-right, MODE chip, popup cursor row and ✓, PREVIEW tag) and that an unbound view
draws none. ⚠ Built the closest way: ① the window's inner corners are square (mockup generator updated, `rx` dropped); ② ▸ and ✓ are drawn (a triangle,
two strokes) — the gizmo font has neither; ③ the menu popup lists the values of the cursor's item (MODE: SINGLE / CONTINUOUS, POWER: LOW / HIGH, EXIT:
EXIT) with ✓ on the active one and the cursor row on the value SELECT would step to — the state has no cursor inside the list (S1c's menu model).
④ The mockup's context (compass, unit lines) is the station's, unchanged. ⑤ **R7-13:** `ForeignAppendsInScope == 0` is asserted in the end-to-end rail
(`RangefinderBehaviorTests.S1d2_…`, green under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`); a THREADED-NODE run is still not built — no rail boots the
threaded node with a gizmo producer, and the parallel phases run in `Simulation`, before `PostSimulation`'s gizmo group. Rails: `RangefinderHudGizmoTests`
(9), `StatelessGizmoSystemHudTests` (3), `RangefinderBehaviorTests.S1d2_…` (end to end), `RangefinderHudFrameRail` (xvfb).

⭐ **S1d-3 AS BUILT (`2026-11-28`)** — the view's SOURCE, its field of view, the device's look. **The source** (D-38 / D-66): `PossessionStation.BoundDevice`
— station-local UI, never simulation; the cycle is the plain eye → each device the possessed man operates (`OperatedDevices.Of(station)`, the replicated
`Operated` rows naming his body's station, by network id — the station computes nothing, R7-1) → the eye; **B / Shift+B** (Q-5's lean, the key CE-1219
freed); a device that leaves him (its row gone) drops the view to the eye; leaving FPS unbinds. Binding sets the map's gizmo layer `BoundSource` (the
device's network id — `PossessionStation.ViewLayer`, wired by `MapInteractionPack.AttachMapLayers`; forwarding rail on the constructed object).
**The field of view — ONE rule:** `DevicePose.FovDegrees` (a new field, written by the device from its state) read by `DeviceOptics.FovOf`; the driver's
`ZoomFovDegrees` takes the BOUND SOURCE's field first, else the weapon zoom, else the map's — ⛔ no binoculars branch. The optic rule is
`DeviceOptics.FovDegrees(m) = 50° / m` (an eyepiece's apparent field over its magnification: 5× 10° · 7× 7.1° · 10× 5°; the rangefinder's fixed 7×).
Through a device the camera is at his eyes (no shoulder view), and the mouse is the DEVICE's (D-38's device scope): LMB = its channel 0 (the `Fire`
row read as the device's — one chord, one row), RMB = 1, the wheel 2 up / 3 down; no shot, no trigger, no weapon zoom; **the middle button designates for
his men** (CE-1219's LMB designate, rehomed — B-1's capability kept). **The device frames** (D-43): the station sends one `DeviceFrameEvent` per device
it operates every input frame — `Orientation` = his LOOK relative to the device's mount (`Trackers` = orientation present — R5-13's mouse mode), `Viewed`
while bound, the bound device's button counters — on the local bus (⚠ the interaction transport carries no device frame yet: SD-C). 📌 Found on the way:
nothing in production REGISTERED `DeviceFrameEvent` (only rails did) — the device tick registers it now, as `PossessionSystem` registers the body's.
**The look:** `DeviceLooks.Follow` — every device behaviour writes its OWN `DevicePose` from its frame's orientation (identity without one) and its
optic's field, on change (S1c AS BUILT ⑧ closed); the rangefinder's laser therefore points where he looks (`LaserSpotSystem` already traced along
`DevicePoses.TryWorld`). **The label and the strip** (mockup panel 6): drawn by the station's overlay over the device HUD, in the mockup's frame numbers
through the HUD canvas's fit — `VIEW ▸ <device>` with its FontAwesome icon in its colour (eye blue, binoculars teal, crosshairs red — `HudText.Icons`) while
bound; the strip (eye · each device, the selection framed) for `SwitchStripSeconds` = 2 s after a switch (wall clock — observation). Through a device the
station draws no crosshair, spread ring or locked-shot marks (the device HUD has its reticle). Shared on the way: `DeviceHuds.IsVisible` (the one HUD
policy, the rangefinder's moved there) and `DevicePressReader` + `DevicePressTracker` (the one press reader — `RangefinderState`'s four counters folded
in). ⚠ **Deviations, argued:** ① the label is keyed on the device's behaviour (name, icon, colour) until `DeviceDefDto` names a type (D-26) — as the
channels; ② the strip is centred for any count (`90 n + 2` wide; the mockup's three sources land on its numbers); ③ the label also shows in panel 1's view
(panel 6's rule: *"always on while a view shows a device"*) — panel 1's mockup leaves it out of its scope. Rails: `PossessionStationTests.S1d3_…` (the
cycle, `BoundSource`, the FOV, the frames' `Viewed` and look, LMB as the device's button, the middle-button designate, a dropped device),
`PossessionStationTests.Keymap` (the rows), `EveryMapHostAttachesTheSharedLayersTests.S1d3_…` (forwarding), `DevicesViewFrameRail` (xvfb, panels 1 and 6),
`RangefinderBehaviorTests.S1d3_…` (end to end: the man he looks at).

### Mockups

🖼 **[`mockups/devices-hud.svg`](mockups/devices-hud.svg)** *(generated by `scripts/gen-devices-hud-mockup.py`; R-4138 / R-4143 — SD-S1's ui half builds the HUD projectors to it and renders each panel's frame to check fidelity)*. ⛔ Scope (R-4151): it specifies ONLY the device HUD drawn in a view bound to a device; the compass, the unit lines and the toolbar are context, drawn dashed and tagged *unchanged*; the 3-D scene is illustrative. ⚠ Every position is a proposal — the design names what the HUD shows, not where.

| panel | specifies | context (unchanged) | chosen where the design is silent |
|---|---|---|---|
| 1 binoculars | two-eyepiece frame (kept from CE-1219's overlay) · mil reticle (5-mil ticks, numbers every 10; true to today's 10° view, 1 mil = 1.48 px on the 259 px frame) · zoom step list with the current one lit · the device name | compass strip (`DrawCompass`) · unit lines (`Hud.Lines`) | the step values 5× / 7× / 10× are illustrative; the list sits in the right rim, the name bottom-centre; no range (no laser) |
| 2 rangefinder, idle | rectangular window with corner brackets · gapped reticle · name · MODE · POWER · LASER lamp off · LAST RANGE `— m` · menu line, cursor on MODE | as above | mode names SINGLE / CONTINUOUS and power LOW / HIGH are placeholders (the type's data); status top-left, lamp top-right, readout bottom-centre, menu line bottom-right |
| 3 rangefinder, ranged | lamp ON (blinks by frame count) · LAST RANGE `452 m` | as above · the red **spot**, which is a WORLD effect of `LaserLayer3D` (SD-S6, D-32), not of this HUD | SD-S1 shows the lamp and the range only; the spot is drawn as context |
| 4 menu open | popup under the status block: title, the modes, ✓ on the active one, the cursor row · the MODE chip framed | as above | the popup's place; reticle and range stay visible while it is open |
| 5 paused | the same HUD answering in pause · a **PREVIEW** tag beside a range measured in pause (R5-10, LS-13) | the toolbar's paused run controls (▶ shown) — measured: no in-view pause banner exists | the tag's look and place; the HUD adds no pause banner of its own |
| 6 switching | the `VIEW ▸ <device>` label (glyph in its colour) · the cycle strip eye · binoculars · rangefinder, selection framed | as above | all of it (the label's place, the strip shown only while switching and for how long); the wheel's key stays open (Q-5) |
| ⭐ 2–6 (SD-S5v, `2026-11-28`) | the rangefinder's four BUTTON chips (`HudPanel.Button`: label + hotkey key box, RANGE R · MODE O · MENU P · SELECT ENT) in a right-hand column under the VIEW label; RANGE lit while ranging, MENU lit while the menu is open, SELECT greyed while it is closed · the virtual panel's gold hover frame + POINT cursor on one chip (panels 2, 4) | as above | the column's place (the bottom-right row is the menu line's); the menu line (MODE / POWER / EXIT) stays the menu's DISPLAY — not buttons |

### 3.7 The panel and the replica adapters

| # | decision | why / evidence |
|---|---|---|
| D-28 | **`DevicePanel { Revision · LampBits · BlinkBits · Values[16] · Text[4] (FixedString32) }`** — unmanaged, ~200 B, on the device entity, brain-owned, replicated and recorded, written by the type's `PanelOut` only on change (replication is change-detected per component ⇒ sent on change; late join for free) | a lamp must reach the panel whatever renders — the gizmo stream is reader-aware, layer-masked and drops ragged batches (`DebugPrimitivesBatchPublisherSystem.cs:37`, `DebugPrimitivesBatchSubscriberSystem.cs:30-33`; the gateway drops meta, `HrotGizmoHost.cs:214`) |
| D-29 | each replica adapter on the station reads ITS device's `DevicePanel` and maps channels to hardware by the TKB names; its inputs come back as that device's control frame (§3.4) | the same numbering both ways |
| D-30 | the HUD stays gizmos, the panel a component — two consumers, one path each; a HUD that shows the lamps draws them from the same `[UnitMemory]` state | not a duplicate: a picture of the state vs a fixed channel set |

### 3.8 The laser

| # | decision | why / evidence |
|---|---|---|
| LS-9 | the laser path is generic over `LaserPointing` / `LaserSpot`, whoever carries them — a trainee's device or an AI's | one path (ruling 9) |
| LS-14 / D-31 / D-74 | **`LaserPointing { On · Band · Power · origin offset · Direction }`** (unmanaged, replicated, recorded) — written by whoever points: the device from its own pose (LS-2), or the AI; `Power` covers its low / high modes. **`LaserSpot`** — up to 4 points (the first hit and what the trace reports beyond it), each with its point, its STRENGTH (from the power, the range and the target) and the **`Entity`** (+ part) it hit (an `EntityRef`, null on terrain), and **`Preview`** when written on a paused frame — written by the **MUSCLE** | the muscle owns the bodies and the combat ray path (HL-2; `Hrot.SimHost/Modules/CombatModule.cs`); one writer per component; no request / reply — one hop late |
| LS-15 / LS-12 | **`LaserSpotSystem`** on the muscle, `EveryFrame`: terrain by `IWorldQuery` (synchronous), bodies by a synchronous `SpatialHashGrid.QuerySegment` + a live narrow phase; ⛔ never `RaycastRequestEvent`; returns under `ReplayState.IsActive` | `TerrainWorldQuery.cs:89-130`; `SpatialHashGrid.cs:230`; `RaycastSolverSystem.cs:47` is `WhenTimeAdvances`; precedent `UnderFireSight.cs:217`. ⚠ the entity grid is the last advanced tick's: an entity edited in pause is hit only after the next step (accepted for a preview) |
| R5-10 / LS-13 | a spot written in pause is `Preview`: the device's own HUD shows it; no consumer (a seeker, perception) acts on it. An AI-pointed designator does not re-point in pause | R-4300 (`RULINGS.md:824` — no designation in pause); R-3114 |
| LS-5 / D-33 | ONE visibility rule — *is this band, at this strength, visible to this viewer's sensor?* (eye / night / thermal, later a device optic) — asked by the 3-D map, the external IG and AI perception | the shared look-library pattern (`Hrot.Look`) |
| D-32 / D-34 / D-35 | ONE **`LaserLayer3D`** (Effects), attached by `MapInteractionPack.AttachMapLayers` beside `ProjectileLayer` ⇒ on every map host: the beam as segments through the spot points, a glow per spot, stateless over the components (pause shows it frozen, replay as it was); the trainee's own beam drawn from his local look. ⛔ not a gizmo | `ProjectileLayer.cs` header; `MapInteractionPack.cs:646-649` |
| RV-4 | an AI vehicle's designator is a DEVICE entity in a vehicle `Station` (`StartWith`), with no I/O and no HUD, pointed by the vehicle's AI | a device is always a full network entity |
| LS-6 | the spot is readable by other systems (perception, the AAR); what a weapon does with it is the weapons design's | — |
| D-36 | the external IG: the gateway forwards the two components as entity data — a SimNetGateway row with SD-S6 | the IG draws the world from entity data |
| LS-17 | a tracker row of its own: write the part-id ranges down in ONE place and give the turret lookups a kind check (`TurretParts.cs:66`, `RaycastSolverSystem.cs:371`, `TurretPoseSource.cs:45`) | the ranges are convention, written nowhere |

#### 3.8a SD-S6a — READY-TO-BUILD (ui lane): who SEES the beam and the spot — the band table and the haze *(user, `2026-11-28`: "is the laser beam and laser spot stuff already settled so that we could start rendering them in 3d map in view modes that are able to 'see' the laser light reflecting on air dust?")*

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the beam's data is built: `LaserPointing { On, Band, Power, Direction, Seq }` on the emitter, `LaserSpot` (≤ 4 points with strength, `Hit`, `Preview`) written by the muscle every frame | ✅ `Laser.cs:18-73`, `LaserSpotSystem` (S1c) | ✅ D-31, LS-14 |
| the emitter's world origin and direction | ✅ `DevicePoses.TryWorld` (`DevicePose.cs:81-95`); the look drives the pose (S1d-3) | ✅ D-48 |
| a 3-D map knows its sensor mode, and there is ONE rule for a self-luminous draw under it | ✅ `RenderContext.Sensor` / `SceneSensor { None, NightVision, Thermal }`, `SceneSensors.Emissive` (`CoreInterfaces.cs:156-175`) | ✅ `DESIGN_Sensor_View.md` D-1, §9 L-2 |
| world-effect layers attach on every map host and are stateless over components | ✅ `ProjectileLayer` / `EffectLayer`, `MapInteractionPack.AttachMapLayers` | ✅ D-32, D-35 |
| the weather carries what scatters light | ✅ `WeatherConditions.RelativeHumidity / VisibilityM / FogVisibilityM` (`WeatherConditions.cs:72, :97, :101`), sampled as `WeatherSample` | `docs/designs/weather/DESIGN_Weather_And_Time.md` |
| which band a sensor sees, and how bright the beam's scatter is | ⛔ not decided — D-33 named ONE rule and left its table empty | ⛔ this section |
| the proven solution | — | a beam is seen only by its SCATTER off aerosols (dust, haze, mist): faint in clean air, strong in haze; the SPOT is the diffuse return. Visible lasers (≈ 532 / 650 nm) are seen by the eye; near-infrared aiming / illuminating lasers (≈ 830–860 nm) by image-intensifier night vision, not the eye; a 1 064 nm designator only faintly by night vision (the tube's tail) — the eye and thermal see none; an eye-safe 1 540 nm rangefinder by NONE of them; thermal (8–12 µm) sees no laser of these bands. ⭐ adopted: the band × sensor table, scatter ∝ power × aerosol; ⛔ rejected: per-wavelength spectral rendering (no training need named) |

| # | decision | why |
|---|---|---|
| D-158 | ⭐⭐ **ONE shared rule `LaserVisibility`** (pure, `Fdp.Toolkits/Behavior/Devices/`, 0 B): `Beam(band, power, sensor, aerosol) → intensity 0..1` and `Spot(band, strength, sensor) → intensity 0..1`, `sensor ∈ { Eye, NightVision, Thermal }` (a toolkit-side enum; the map maps `SceneSensor` onto it). ⭐ Callers: the 3-D map's `LaserLayer3D` now; AI perception of a spot (LS-5) and the external IG (D-36) later — never a second table | D-33 named one rule; LS-5 |
| D-159 | ⭐⭐ **the band table** — `LaserPointing.Band`: **0 visible** (eye ✓ · NV ✓ bright · thermal ✗) · **1 eye-safe rangefinder** (1 540 nm — none ✗ ✗ ✗: only the device's own HUD knows it fired) · **2 designator** (1 064 nm — eye ✗ · NV ✓ faint, ×0.25 · thermal ✗) · **3 near-IR pointer / illuminator** (≈ 850 nm — eye ✗ · NV ✓ bright · thermal ✗; for aiming lasers and IR illuminators, no device uses it yet) | the proven figures; ⚠ the rangefinder (band 1) is INVISIBLE to every view — the trainee's rangefinder draws no beam; its range shows on its HUD |
| D-160 | ⭐ **the scatter**: `aerosol = clamp(1 − VisibilityM / 20 km, 0.05, 1)` raised by humidity above 80 % and by fog (`FogVisibilityM`); `Beam = table(band, sensor) × Power × aerosol`, fading along the beam with `exp(−d / VisibilityM)`; the spot does not need aerosol (it is a surface return), its brightness is `table × LaserSpotPoint.Strength` | dust / haze is what makes a beam visible — clean air shows almost nothing |
| D-161 | ⭐ **drawing**: `LaserLayer3D` (Effects, beside `ProjectileLayer`, every map host): per emitter that is `On`, a segment from its world origin (`DevicePoses.TryWorld` ∘ `Direction`) to the first spot point (or the max range when none), then through the later points — an additive thin line whose alpha is `Beam(...)`; a glow sprite at each spot point of size ~ its range-scaled pixels and alpha `Spot(...)`; under night vision drawn through `SceneSensors.Emissive` (white, saturating, blooming); under thermal nothing (D-159). ⭐ A `Preview` spot (pause) is drawn too — the map is observation (R5-10 forbids a CONSUMER acting on it, not seeing it). ⭐ The trainee's own beam from his local look (D-34); 0 B per steady frame | D-32–D-35 made concrete |
| D-162 | ⚠ **on a cluster** the station's map sees an emitter only once `LaserPointing` / `LaserSpot` replicate to it — ✅ they do since CE-3538 (264 / 266, §3.8 "CE-3538 AS BUILT"); formerly SD-C's descriptors (§5 SD-C). In the editor (one node) and replay they are there. ⇒ SD-S6a is judged in the editor; the cluster row waits for SD-C | measured: no descriptor carries them yet |

```mermaid
classDiagram
  class LaserVisibility { <<NEW static, Fdp.Toolkits, pure, 0 B>> Beam(band, power, sensor, aerosol) · Spot(band, strength, sensor) · Aerosol(weather) }
  class ViewSensor { <<NEW enum>> Eye · NightVision · Thermal }
  class LaserPointing { <<existing S1c>> On · Band · Power · Direction · Seq }
  class LaserSpot { <<existing S1c>> Points ≤ 4 (point, range, strength) · Preview }
  class DevicePoses { <<existing>> TryWorld — the beam's origin and frame }
  class LaserLayer3D { <<NEW, ui, Hrot.Presentation Effects>> every map host · beams + spot glows · stateless }
  class SceneSensors { <<existing>> Emissive — night vision white, saturating }
  class WeatherSample { <<existing>> VisibilityM · RelativeHumidity · FogVisibilityM }
  class MapInteractionPack { <<existing>> AttachMapLayers }
  LaserLayer3D ..> LaserPointing
  LaserLayer3D ..> LaserSpot
  LaserLayer3D ..> DevicePoses
  LaserLayer3D ..> LaserVisibility
  LaserLayer3D ..> SceneSensors
  LaserVisibility ..> ViewSensor
  LaserVisibility ..> WeatherSample : aerosol
  MapInteractionPack --> LaserLayer3D : attaches, every host
```

*What the picture shows that prose hid: the layer decides NOTHING about who sees a laser — it asks `LaserVisibility`, the one table the AI and the IG will ask too; and it
reads only replicated, recorded components, so pause and replay are right for free.*

**SD-S6a AS BUILT** *(ui, `2026-11-28`; mockup [`mockups/laser-beam-visual.svg`](mockups/laser-beam-visual.svg))* — matches the class diagram above: `LaserVisibility` +
`ViewSensor` + `LaserBands` (`FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/LaserVisibility.cs`), `LaserLayer3D` (`Hrot/Engine/Hrot.Presentation/Effects/LaserLayer3D.cs`),
added by `MapInteractionPack.AttachMapLayers` right after `ProjectileLayer` (and on `MapLayers.Lasers`). Where the build had to choose:

| # | as built | why |
|---|---|---|
| 1 | the fog enters through `WeatherSample.VisibilityM` (inside a fog layer the sample IS the fog's visibility) — `Aerosol(visibilityM, relativeHumidity)`; humidity > 80 % moves the haze half the way to 1 at 100 % | `WeatherSample` carries no `FogVisibilityM`; reading the conditions directly would bypass the regions' blend (W-2) |
| 2 | under night vision the colour is `SceneSensors.Emissive` (white) and the brightness rides on the ALPHA of an ADDITIVE draw | `Emissive` alone is opaque white ⇒ the designator would be as bright as a pointer; additive × alpha keeps D-159's × 0.25 and still saturates the tube where the table says 1 |
| 3 | the beam is drawn in `PiecesPerLeg` (6) pieces per leg, each at its middle's `exp(−d / visibility)`; a pixel-scaled thin cylinder (1.6 px); a spot is a core + a halo sphere (7 px at full brightness) | a fade along a single line needs pieces; pixel sizes so a 10 km beam and a 30 m beam both read |
| 4 | no spot return ⇒ the beam runs to `LaserSpots.MaxRangeM` along the device's pose ∘ `Direction` | D-161 |
| 5 | ⏳ **D-34 (the trainee's own beam from his LOCAL look) is NOT built** — in the editor and replay the replicated pose IS the local one; a player node's local look needs the cluster path, so it moves with D-162 to SD-C | no seam yet exists for a station's un-replicated look to reach a map layer; building one before SD-C would be guessed |
| 6 | ⚠ `Laser.cs`'s `Band` comment still says *"1 near infra-red (a rangefinder), 2 a designator's code band"* — the fence keeps `LaserPointing` unchanged; `LaserBands` names D-159's four values | the handoff's fence (coordinator owns the component) |

Rails: `LaserVisibilityTests` (Fdp.Toolkits.Tests — the full table, the haze monotonic, humidity, the fade, the spot, 0 B) · `LaserLayer3DTests` (what is drawn = what the rule
sees, band × sensor; the designator × 0.25; haze brighter and fading; no spot ⇒ max range along the pose; Preview drawn; off draws nothing; 0 B over 300 steady frames;
the shared attach builds it) · `LaserBeamFrameRail` (real GL frames, light ADDED by the laser: the eye sees band 0 only; night vision bands 0 / 3 bright, band 2 faint, band 1
none; thermal none; hazy > clear; a Preview spot drawn) · `EveryMapHostAttachesTheSharedLayersTests` (no host builds its own `LaserLayer3D`).

⭐ Scenario `dv-beam-visible` (§5a) is split: **SD-S6a** (this, ui) proves the PICTURE with frame rails (a band-2 beam drawn under night vision and not to the eye; band 0 under both; nothing under thermal; a hazy weather brighter than a clear one; a Preview spot drawn); its PERCEPTION half (*"the night-vision observer's perception reports it"*) stays SD-S6 with AI perception reading the same `LaserVisibility`.

### 3.9 Linked devices and messages

| # | decision | why / evidence |
|---|---|---|
| D-52 / D-58 / R3-10 | data between devices are **MESSAGES**: `DeviceMessageEvent { Target · From · Seq · Kind · payload }`, raised by the sender through its command buffer, delivered by the interaction transport to the target's owner, read by the receiver's own brain next tick into its `[UnitMemory]`. Two payload forms: **binary** (64 B, an unmanaged shared DTO, one arm of the interaction union) for frequent messages; **JSON** (`FdpJsonOptionsRegistry`; a managed event on its own managed topic, the `EntityBrainIntent` pattern) for rare ones. The receiver keeps the last `Seq` per peer and drops a repeat (a guard) | thread-safe by construction, deterministic, works across nodes (`ParallelEntities.cs:40, :204`); `BrainIntentMessages.cs:5-24`, `InteractionMessages.cs:262-299`; managed events are recorded (`RecorderSystem` `WriteEvents`) |
| D-53 | **`DeviceLinks { Entity Peer[2] }`** — set in the scenario or by pairing — says WHERE to send; independent of stacking | 🔒 *"stacked … but don't need to be"* |
| D-57 | message DTOs live in `Devices/Contracts/`, shared by sender and receiver; `Kind` names the DTO in both TKB types | — |

### 3.10 Binoculars — a held item AND a device

| # | decision | why / evidence |
|---|---|---|
| D-42 | the binoculars become a **DEVICE in SD-S1** (zoom steps, reticle); the station's binocular overlay and FOV branch move into its HUD projector and the branch is removed | `PossessionStation.cs:360, :488, :1681` (CE-1219); ruling 9 — one optic model |
| R3-5 | two layers, one concept each: the **HELD ITEM** (`HeldItems.BinocularsUp`) stays the body's pose and the perception factor (`VisualPerception.cs:65`) for every person, AI or trainee; the **DEVICE** is the trainee's operable optic | AI leaders keep pocket binoculars (`HeldItems.cs:45-48`, CE-1224) |
| R4-3 | carrying a binoculars device satisfies `HeldItems.Set`'s "does he carry binoculars" (pockets, leader, or the device in a kit station) | a non-leader trainee would otherwise get neither pose nor factor |
| D-63 | while a view shows a hand-held device he raises it (the held-item pose) and lowers it again | — |
| ~~R7-7~~ → **D-75** | ⛔ superseded by the user (`2026-11-27`): *"The current binoculars are not important at all. You can drop them right away"* ⇒ **SD-S1 drops CE-1219** — the frame's `Binoculars` level, the station's binocular overlay / FOV branch and the B key's raise; **`ViewedDevice` replaces `Binoculars` in SD-S1**. The trainee's binoculars are the DEVICE (pre-placed in the scenario's trainee kit in SD-S1; issued at run time from SD-S5); a possessed unit without one has no binoculars. The HELD ITEM stays for AI perception and the body pose (R3-5), raised by `ViewedDevice` | 🔒 user; no rush removal applies — the user removed it |

⭐ **S1d-3 AS BUILT (`2026-11-28`)** — the binoculars are a DEVICE; CE-1219 is gone. **The device** (D-57, `Hrot.AI.Behaviors/Devices/Binoculars/`):
`BinocularsState` (`[UnitMemory]`: the zoom step, the press tracker), `BinocularsBehavior` (`DeviceBinoculars`, one `StatefulAction`, `[Behavior(Params =
NoParams, Requires = DeviceInfo)]`, hosting snapshot +1 line): ZOOM IN (channel 0) / ZOOM OUT (1) step 5× / 7× / 10× (`BinocularsZoom` — ⚠ placeholder
constants until a TKB device type, as S1c's channels; 7× at the start), clamped, in pause too; its own `DevicePose` from the frame's look at the step's
field (`DeviceLooks.Follow`). `BinocularsHudGizmo` (mockup panel 1): the view darkened outside the UNION of two eyepiece circles (CE-1219's proportions —
r = 0.42 H, centres ± 0.55 r; cut into 56 strips of two triangles above and below the union's edge, since the canvas has no ring primitive), the mil
reticle TRUE to the step's field (`PxPerMil(fov)` — 5-mil ticks, numbers every 10, the cross clamped inside the eyepieces at a wide field), the zoom list
with the current step gold, the binoculars mark (teal) and the name; 0 B per steady frame. **CE-1219 dropped** (D-75 — the user removed it): the body
frame's and `OperatorInput`'s `Binoculars` byte (`OperatorControlFrameEvent`'s recorded layout hash `0x353FF5AEC55DF7B8` → `0x5F11007E565C7600`, UPDATED in
`PossessionReplicationTests` — R-4301), the transport's mapping and the HTTP `binoculars` key, the station's overlay (`DrawBinoculars`), its 10° FOV
branch, the B hold (`fps.binoculars`) and its "no binoculars" verdict. ⚠ The WIRE payload `ControlFrameInteractionPayload.Binoculars` is KEPT, ignored: the
external Unreal station (`tools/unreal/…/HrotDpsStation.cpp`) writes that DDS type's layout — it goes with that client's own CE-1219 removal (a necessary
difference, not a second implementation). **The held item** (R3-5 / R4-3 / D-63): `OperatorControlBehavior` raises `HeldItems` Binoculars while
`CarriedDevices.AnyViewed` (a device in his own carry seats whose newest frame says `Viewed`) and lowers it after; `HeldItems.Has(Binoculars)` also holds
for a man who CARRIES a device — ⚠ **generalised from R4-3's "a binoculars device" to every hand-held device**: D-63 raises every hand-held device the same
way, and `Set` refuses a man who `Has` none, so a rangefinder-only trainee could not raise his rangefinder otherwise. The body reads the device's
`DeviceInfo` and `DeviceInput` — declared tick-start reads (`BrainReads`: written once at creation / by the device tick's serial pre-pass, never in the
brain phase). AI leaders' pocket binoculars (CE-1224) are untouched — no device is involved. Rails: `BinocularsBehaviorTests` (3, incl. end to end + 0 B),
`BinocularsHudGizmoTests` (6), `EmbarkNodesTests.S1d3_…` (raised / lowered / put away — rehomes `CE1219_BHeld…`), `HeldItemsTests.S1d3_…` (R4-3 +
the leader), `DevicesViewFrameRail` (xvfb).

#### 3.10a SD-S5d — READY-TO-BUILD (ui lane): a device DRAWN in its forms *(user, `2026-11-28`: "If there are the device types already settled in tkb we could also ask ui to allow rendering them in their various forms")*

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the device TYPES are settled in the TKB: 640 laser rangefinder, 641 binoculars (`Gen.Device`, `DeviceDefDto`), the observer HMMWV 120 with a device station 7 | ✅ `NedTkbCatalog` `RegisterDevices`, `ObserverSeats` (S1e-1) | ✅ R7-4 |
| no renderer draws a DEVICE: a viewed device raises the generic held-BINOCULARS shape for every device (a rangefinder is drawn as binoculars); a device in a vehicle station or on another device is drawn by nothing device-specific | ✅ `BlockFigureHeldItems.cs:19-68` (one binoculars shape); grep `DeviceInfo` in `Hrot.Presentation` = only the station and the panel adapter | ✅ D-64 (*"every device is drawn where it is (lying, on its tripod, mounted; a carried one only while raised) by the 3-D body layer from its type's kit"*), D-63 (raised while viewed) |
| a mounted weapon is drawn at its station and turned with it, from a kind keyed in the SHARED look library | ✅ `WeaponKits` (`WeaponKits.Mounted`), `EntityBodyLayer3D.TurnedWithStation` (`:1487`); the kind rule moved to `Hrot.Look` (`FiringBlasts.KindOf`, CE-4671) so every renderer shares it | the look-library rule (R-4296) |
| stacking (a device on a device) | ⏳ SD-S5b building now (the pose chain, D-120) | D-61 |
| tripod (a manned device, D-60) and lying on the ground (SD-S5) | ⛔ not built | D-60, D-64 |

| # | decision | why |
|---|---|---|
| D-163 | ⭐⭐ **ONE device-look rule in the shared look library**: `DeviceLooks.KindOf(type) → DeviceKind { Binoculars, Rangefinder, Designator, DroneController, Console, Box }` + its size and colours, in `Hrot.Look` beside the weapon kinds (so the external IG draws the same, R-4296); the kind is TKB data on the device type (`DeviceDefDto.Look`, default by behaviour) — ⛔ never inferred from a name | the weapon kinds' pattern (CE-4671); one rule for every renderer |
| D-163 as built (ui, `2026-11-30`) | ⚠ the fire-control units added after SD-S5d (644 ATGM sight, 645 RWS console, 646 Malyutka box, 647 / 648 lock-on units) and the driver controls (650) stated no look ⇒ drawn as the generic olive Box and `DeviceLooksTests.D163` red ⇒ ⭐ all six state `Look = "Console"` (TKB data, `NedTkbCatalog`). ⛔ The violet / pink cube of older builds was the 3-D map's fallback for an UNCLASSIFIED entity (`EntityBodyLayer3D.DefaultColour`) at the device type's defined box — gone since SD-S5d | a device type with no look is a defect the rail names |
| D-164 | ⭐⭐ **the forms built now** — ① **RAISED in his hands** while a view shows it (D-63): the device's own kit replaces the generic binoculars held item (a rangefinder looks like a rangefinder); ② **MOUNTED in a vehicle or weapon station** (the observer HMMWV's station 7): drawn at the station place, turned by its `DevicePose` (where the trainee looks), through the same path as a mounted weapon; ③ **STACKED on another device** (once SD-S5b lands): drawn at its host's stacking place, following the chain (`DevicePoses.TryWorld` — the ONE pose resolver). ⭐ A CARRIED device that is not raised is not drawn (D-64) | D-64's forms, as far as the model has them |
| D-165 | ⭐ **later, named so the kits are ready**: ④ on its own TRIPOD (a manned device, D-60 — when built), ⑤ LYING where it was dropped (SD-S5's drop / pick up) — the same kit, a different place | no rush; one kit per kind serves every form |
| D-166 | ⭐ **every renderer reads the world pose from `DevicePoses`** (never its own composition) — the body layer, the laser layer (SD-S6a), the IG later | one pose, every view agrees |
| D-169 *(SD-S5b review, `2026-11-28`)* | ⭐ **a device's `SimTransform` is its MOUNT point; its POSE is `DevicePoses.TryWorld`** — `EmbarkedStateSystem` (Input) places a stacked device from its host's `SimTransform`, without the host's tracker rotation, so the two differ by the stack (up to the station offset in position, the whole master look in direction). ⛔ Nothing aims, traces or draws a device from its `SimTransform` | measured: every aiming reader (`LaserSpotSystem`, `LaserLayer3D`, the HUD cue, the scripted station) already reads `DevicePoses`; SD-S5d's renderer must too |
| D-170 *(user, `2026-11-28`)* | ⭐ **a device CARRIED by a person is used at his EYE**: `DevicePoses.TryWorld` starts a device in one of his carry stations at `TerrainWorldLosStrategy.EyeOf(man, stance)` — THE eye rule (feet + 1.7 m standing · 1.1 crouched · prone low, moved by his lean) that sight, the rifle's shot (`ShotOrigin`) and command guidance use (R-217); a stack on it rises with it; a device in a vehicle station keeps the station's place. ⛔ not a fixed height — a prone observer lases from where he lies | 🔒 user: *"should definitely not be 0 because that would originate from the ground level"*; measured: the kit seats have no place and nothing wrote `DevicePose.Offset` ⇒ the laser started at his feet. Rail `DeviceLinkStackTests.D170_*` |
| D-171 *(user, `2026-11-28`: "Yes, please add it")* | ⭐ **a device NOT carried by a person is used at its type's OPTIC above its base**: `DeviceDefDto.OpticOffsetX/Y/Z` (device frame; a tripod rangefinder ~1.3 m above its feet, a console's sight on top) → copied once into `DeviceInfo.OpticOffset` by `DeviceTkbTranslator` → `DevicePoses.TryWorld` = base (`SimTransform`, or the stacking place) ∘ `OpticOffset` turned by the base ∘ the look (`DevicePose`). Default 0 (a lying device stays on the ground; today's hand-held types unchanged). ⭐ The one pose rule for every device: *where its mount is* ∘ *where its optic sits on it* ∘ *where it points* — the carrier's eye replaces the first two (D-170) | the optic's height is the TYPE's, not anyone's look: a tripod's lens is where the tripod holds it whoever stands behind it. ⛔ rejected: the man's eye for a manned tripod (the optic does not move with him) · written into `DevicePose.Offset` by each behaviour (static type data every behaviour would have to remember). Rails `DeviceLinkStackTests.D171_*`, `DeviceTickSystemTests.S1e1_ADeviceType_…` (the copy). ⏳ the tripod TYPE comes with D-60's slice |
| D-167 | ⭐ **mockups first** (R-4143): the six kinds' block shapes at the house's block-figure scale, and the three forms (in hands, on the HMMWV's station, stacked) | R-4138 |

```mermaid
classDiagram
  class DeviceLooks { <<NEW, Hrot.Look, shared>> KindOf(type) · Size · Colours }
  class DeviceKind { <<NEW enum>> Binoculars · Rangefinder · Designator · DroneController · Console · Box }
  class DeviceDefDto { <<existing, grows>> + Look (the kind; default by behaviour) }
  class DeviceKits { <<NEW, Hrot.Presentation Map3D>> the block shape per kind — the WeaponKits pattern }
  class EntityBodyLayer3D { <<existing, grows>> raised device in hands · a device at a station · a stacked device }
  class BlockFigureHeldItems { <<existing, changes>> the held item is the RAISED device's kit, not always binoculars }
  class DevicePoses { <<existing; SD-S5b walks the chain>> TryWorld }
  DeviceLooks ..> DeviceKind
  DeviceLooks ..> DeviceDefDto : Look
  DeviceKits ..> DeviceLooks
  EntityBodyLayer3D ..> DeviceKits
  EntityBodyLayer3D ..> DevicePoses
  BlockFigureHeldItems ..> DeviceKits
```

*What the picture shows that prose hid: a device's look is DATA keyed in the shared library, and its PLACE comes from the one pose resolver — the body layer only
puts the two together, so the map, the IG and replay draw the same device in the same place.*

**SD-S5d AS BUILT** *(ui, `2026-11-28`; mockup [`mockups/device-looks-visual.svg`](mockups/device-looks-visual.svg))* — matches the class diagram: `DeviceLooks` + `DeviceKind`
(`Hrot/Engine/Hrot.Look/Devices/DeviceLooks.cs`), `DeviceDefDto.Look` (⭐ the one coordinator-owned field the handoff let ui add; 640 says `Rangefinder`, 641
`Binoculars`), `DeviceKits` (`Hrot/Engine/Hrot.Presentation/Map3D/DeviceKits.cs`), `VisualFamily.Device`, the body layer and `BlockFigureHeldItems` grown. Where the build
had to choose, or found something:

| # | as built | why / finding |
|---|---|---|
| 1 | a type is a device by its `Gen.Device` descriptor (`VisualFamilies.Of`, before the DIS chain); `TypeLook.Device` carries the kind; the size is the KIND's — the vehicle box the type was defined with is ignored | ⛔ before: no family ⇒ `Unknown` |
| 2 | ① raised: `HeldItemShown` asks `DeviceLooks.RaisedKind` (the VIEWED carried device, else the first carried) and `HeldItemArms(…, device)` puts that kind's kit in his hands — an optic at his eyes, a controller / console / box in front of his chest; his own pocket binoculars (no device) stay the old box | the raise itself is still `HeldItemKind.Binoculars` (S1d-3's one pose) — only the drawing tells the kinds apart. A man's parts shade HIS colour, so a held device's body is drawn in the fixed canvas (olive / tan kinds) or dark role |
| 3 | a device a PERSON holds (his carry seat) is neither drawn nor picked while not raised | D-64 |
| 4 | ② at a vehicle station: drawn AND picked at `DevicePoses.TryWorld` (D-166), ⭐ exempt from the enclosed-passenger skip — a device at a station is a MOUNT | the observer HMMWV's seat 7 is not declared exposed: without the exemption it would never be drawn |
| 5 | ⚠⚠ **FINDING — station 7 (X 0.6, Y −0.45, Z 1.45) is INSIDE the HMMWV's drawn cab (roof 1.83 m)**: its rangefinder is drawn and hidden by the hull in every view (measured on the frame). ⭐ Lean: the coordinator moves the station onto the roof (Z ≈ 2.0) — it is also where the laser's beam starts (`LaserSpotSystem` from `DevicePoses`) | ⛔ not changed here: the seat is the coordinator's data and moves the sim's laser origin. The rail proves the geometry on station 7 and the picture on a roof station |
| 6 | ③ stacked: no code of its own — a stacked device is a device at a station whose holder is a device, placed by the same resolver | ⏳ its frame row waits for SD-S5b (the pose chain) |
| 6a | ⭐ **form ⑤ LYING** (D-165, promoted by D-181): a device nothing holds rests on the ground under it by its heading only — `DeviceLooks.Lying`, the same rule for drawing and picking (`TryGetBox`); `LyingDevicesDrawn` | rail `D181_ALooseDevice_LiesOnTheGroundWhereItIs` (a designator placed 3 m up and pitched lies flat on the ground, drawn) |
| 7 | ⚠ a NAME CLASH: `Fdp.Toolkit.Behavior.Devices.DeviceLooks` (S1d-3: `Follow` — a device POINTS where its operator looks) vs this `Hrot.Look.Devices.DeviceLooks` (what it looks LIKE) | two meanings of "looks"; a file using both needs an alias (the rail does). Lean: rename the S1d-3 one `DeviceAim` when the coordinator next touches it |
| 8 | ⚠ `DeviceLooks.RaisedBy` walks the man's carry seats the same way `CarriedDevices.Find` does | the fence kept `Behavior/Devices/` read-only; ⭐ lean: `CarriedDevices.Viewed(w, man) → Entity`, both calling it (ruling 9) |
| 9 | 0 B: the reads the drawing added (a type's kind — cached per type, the raised device, its holder, its pose) allocate nothing once warm; ⚠ the held kit's ARRAY is allocated per frame, as every held item's arms already are (`HeldItemArms` clones) | the held-item path's allocation is older than this slice (CE-1169) |
| 10 | the catalogue golden gains 120 / 640 / 641 — red since S1e-1 added the types (pre-existing at the merge) | `EntityTypeCatalogTests.BuiltInGolden` |

Rails: `DeviceLooksTests` (every catalogue device type has a stated kind and the Device family; the default by behaviour; every kit inside its box; a raised
rangefinder is held as a rangefinder, binoculars as binoculars, pocket binoculars as the box; the viewed device is the one raised; 0 B) · `DeviceLooksFrameRail`
(real frames: rangefinder vs binoculars in his hands differ; a carried, unraised device draws nothing; a station device's box on station 7 and turned by its pose;
on a roof station drawn and turned).

#### 3.10b SD-S5e — READY-TO-BUILD: EQUIP — the editor gives a unit a device, links it and pairs it *(user, `2026-11-28`: "how I as a user of HROT editor activate a device on my screen?" → "yes design it first … with mockups")*

**INVENTORY** (`2026-11-28`): grep `HiddenFromPalette` (every device type 640–643 is hidden from the Add Entity palette, `NedTkbCatalog.cs:312-364`) ·
`FormList` (`FDP/Engine/Fdp.Presentation/ImGui/Forms/FormDecl.cs:209` — a form's list with *Remove* and an *Add* that picks an ENTITY) · the Unit form's lists
*Aboard* / *Knows about* (`Hrot/Engine/Hrot.Presentation/Forms/HrotForms.cs:318-340`) · `SeatPresets` + `PresetSeatIntent` → `Embarkation.TryEmbarkAt`
(`Hrot/Engine/Hrot.Common/EntityCreation/SeatPresets.cs` — a created entity boarded into a named seat once its host exists) · the map menu's *Embark…* with a map
pick (`MenuOrders.cs:104-134`) · the scenario generator's kit (`scripts/gen-devices-scenarios.py` `observer_with`: a device saved as a passenger of a kit seat —
`PassengerBuffer` + `IsEmbarkedTag`) · `search_graph .*(Details|Inspector).*(Section|Tab|Panel|Window).*` (the Details forms, `DESIGN_Details_Forms.md`).
Coverage could not be checked (no `check_index_coverage` in the CLI).

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a user CANNOT give a unit a device in the editor today: the device types are hidden from the palette; only a hand-authored scenario places one | ✅ `HiddenFromPalette` on 640–643; the demos are generated | ⛔ SD-S5 named run-time ISSUE, not editor authoring — searched, no authoring design |
| a device in a man's kit is saved as a passenger of a kit seat, and a scenario load puts it back | ✅ `PassengerBuffer` + `IsEmbarkedTag`, `InitialPassengersIntent` (the S1e scenarios) | D-63 |
| creating an entity INTO a named seat is one existing path | ✅ `PresetSeatIntent` → `Embarkation.TryEmbarkAt` (WS-4 / W-I) through the one creation path (`CreateEntityRequestSystem`) | `DESIGN_Weapon_Systems.md` W-I |
| a Details form already lists a unit's attachments with Add / Remove — but its Add picks an ENTITY on the map | ✅ `FormList.Add(world, unit, picked entity)`; *Aboard* · *Board…* · *Take off* | `DESIGN_Details_Forms.md` §4.0a part 4 (D4) |
| there is ONE type picker (the gallery) | ✅ the Add Entity picker | `DESIGN_Add_Entity_Picker.md` D1–D10, §2f |
| the links a device carries are authored references | ✅ `DeviceLinks` (Peer0 / Peer1), `ControlledEntities` (Entity0–3) — `EntityLink`s resolved by the loader (S5b review, R-184; S2c) | D-119, D-147 |

##### The classes

```mermaid
classDiagram
  class FormList { <<existing, grows>> + AddType(world, unit, type) string? · + TypeFilter — Add then opens the ONE type picker, narrowed }
  class AddEntityPicker { <<existing>> the gallery · + a filter "Devices" (DeviceDefDto types, HiddenFromPalette ignored for this filter) }
  class UnitForm { <<existing, grows>> + list "Kit": each carried device · Remove "Take away" · Add "Equip..." }
  class CrewCargoForm { <<existing, grows>> a DEVICE station row · Add "Mount device..." }
  class DeviceEquip { <<NEW static, Hrot.Common>> Equip(world, host, type) → CreateEntityRequest + PresetSeatIntent(first free station accepting Device) · TakeAway(world, device) }
  class DeviceForm { <<NEW form, Requires DeviceInfo>> Sends to: Peer0 / Peer1 (combo of the scenario's devices) · Controls: Entity0-3 (pick on the map, filtered) }
  class MenuOrders { <<existing, grows>> a person's right-click: Equip ▸ device types (the same DeviceEquip.Equip) }
  class PresetSeatIntent { <<existing>> }
  class Edits { <<existing>> the edit framework's Command op — a commit from a station that does not own the unit (Details forms §2.2) }
  FormList ..> AddEntityPicker : AddType opens it
  UnitForm ..> FormList
  CrewCargoForm ..> FormList
  UnitForm ..> DeviceEquip
  CrewCargoForm ..> DeviceEquip
  MenuOrders ..> DeviceEquip
  DeviceEquip ..> PresetSeatIntent : the one seat-at-creation path
  DeviceEquip ..> Edits : as a command
  DeviceForm ..> Edits : writes DeviceLinks / ControlledEntities
```

*What the picture shows that prose hid: nothing new creates or boards a device — Equip is the existing creation path with the existing into-a-seat intent; the only
new UI mechanism is a form list whose Add picks a TYPE instead of an entity, and the pairings are ordinary form rows writing authored references.*

##### The sequence — Equip, then link

```mermaid
sequenceDiagram
  participant U as user (Editor, Author hat)
  participant F as Details ▸ Unit form ▸ Kit
  participant P as the type picker (Devices)
  participant E as DeviceEquip
  participant C as CreateEntityRequestSystem (the unit's owner)
  U->>F: Equip...
  F->>P: open, filter = Devices
  U->>P: Laser rangefinder
  P->>E: Equip(world, the soldier, 640)
  E->>E: first free kit station accepting Device (4-7), else refuse "kit full"
  E->>C: CreateEntityRequest(640, PresetSeatIntent{soldier, seat}) — as an Edits command
  C-->>F: the device exists, aboard ⇒ a new Kit row
  U->>F: select the row ⇒ Details ▸ Device form
  U->>F: Sends to: Laser designator (combo of this scenario's devices)
  F->>E: DeviceLinks.Peer0 = it (an EntityLink, saved by GUID)
  Note over U,C: Save ⇒ PassengerBuffer + IsEmbarkedTag + DeviceLinks, as the demo scenarios hold them
```

*What the picture shows that prose hid: the user never edits a seat or a GUID — he picks a type, and later picks a device or a drone by name; the save holds exactly
what the hand-authored demo scenarios hold, so the two paths cannot disagree.*

##### Decisions

| # | decision | why |
|---|---|---|
| D-172 | ⭐⭐ **EQUIP is the existing creation path into a seat**: `DeviceEquip.Equip(world, host, type)` = one `CreateEntityRequest(type)` with a `PresetSeatIntent { host, the first free station that accepts Device }` (a person's kit seats 4–7; a vehicle's or a weapon's device station), sent as an edit command (a non-owner station commits through `Edits`, Details forms §2.2). A full kit refuses with the reason (*"kit full — 4 of 4"*). `TakeAway` deletes the device (the one delete path) | ruling 9 — the presets' own path; nothing new boards an entity |
| D-173 | ⭐⭐ **three ways in, ONE action**: ① Details ▸ **Unit** form ▸ new list **Kit** — rows = the carried devices (icon, name, its kit seat), *Take away* per row, *Equip…* opens the ONE type picker narrowed to **Devices**; ② Details ▸ **Crew & cargo** — a device station row, *Mount device…* the same; ③ the map's right-click on a person — **Equip ▸** with the device types (the quick path) | the user's question was "how do I"; three entry points, one implementation |
| D-174 *(its "Devices filter" rule refined by D-179: devices join the Add Entity palette; the picker opens on its Devices group)* | ⭐ **`FormList` grows a TYPE add**: `AddType(world, unit, type)` + `TypeFilter` — *Add* opens the type picker (the gallery) instead of a map pick. The picker gains a **Devices** filter that lists the `Gen.Device` types (their `HiddenFromPalette` keeps them OFF the map palette, not out of this filter) | the gallery is the one type picker (Add Entity D1) |
| D-175 | ⭐⭐ **a new Details form, Device** (`Requires DeviceInfo`; opened by selecting a Kit row — a carried device is not on the map): **Sends to** = `DeviceLinks.Peer0` / `Peer1` as combos of the scenario's devices (by name, with their carrier); **Controls** = `ControlledEntities` 0–3 as pick fields (*Pick on map*, narrowed by the device's `DeviceDefDto` — a drone station picks drones, a console picks weapons) | the pairings are authored references; a form row is how the editor authors one |
| D-176 | ⭐ **when**: in the Author hat (Edit mode) it is scenario authoring (saved); in the Instructor hat during a live run the same action ISSUES a device (SD-S5's run-time issue arrives through it — the device appears in his kit at once); ⛔ never in replay (read-only, Details forms §2.4) | one action, the hat decides what it means (Seats & Hats R-4131) |
| D-177 | ⭐ **pictures**: until SD-S5d's device looks exist, the gallery tile of a device type is its coloured glyph (binoculars teal, rangefinder and designator red, drone station blue); after SD-S5d the atlas picture via `scripts/thumbnails.py` (Add Entity §2j's documented way) | no empty tile |
| D-178 | ⭐ **mockups first** (R-4143) — `mockups/devices-equip.svg`: 27 the right-click *Equip ▸*, 28 the Unit form's *Kit* list, 29 the type picker on *Devices*, 30 the Device form's *Sends to* / *Controls* | R-4138 |

##### Mockups — Equip (panels 27–31)

🖼 **[`mockups/devices-equip.svg`](mockups/devices-equip.svg)** *(generated by `scripts/gen-devices-equip-mockup.py`; R-4138 / R-4143 — SD-S5e builds to it and
checks fidelity itself, R-4146)*. ⛔ Scope (R-4151): only the Equip entry and its submenu, the Kit list, the picker's Devices filter and tiles, and the Device form; the
map, the menu's other entries, the Unit form's other rows and lists, the picker's other filters and the Components tab are context (dashed, *unchanged*).

| panel | specifies | context (unchanged) | chosen where the design is silent |
|---|---|---|---|
| 27 map right-click | *Equip ▸* on a person; the submenu header *Into his kit (2 of 4 free)*; one row per device type in its colour; a full kit greys every row with *kit full — 4 of 4* | the map, the menu's other entries | *Equip* after *Embark…*; the header line |
| 28 Unit form ▸ Kit | one row per carried device (kit seat · icon · name · *Take away*); *Equip…*; the footer *2 of 4 kit stations free*; a selected row opens the Device form | the Unit form's rows, *Aboard*, *Knows about* | the list after *Knows about*; the cubes icon |
| 29 the type picker on Devices | the *Devices* filter chip; one tile per device type (its glyph in its colour, the name, the TKB id); the selection framed; *Equip* / *Cancel* | the search and the other filters | the window title naming the unit |
| 30 the Device form | *Type* and *Where* read-only (a kit seat, a station, a stack, or lying at x, y); **Link**: *Sends to* / *Sends to (2)* combos (Peer0 / Peer1), *Receives from* read-only; **Stacking**: *Stacked on* (devices with a free stacking station), *Carries* + *Take off*; **Controls**: pick fields narrowed by the type (greyed when it controls nothing) | the Components tab | the three captioned groups; the explanation lines |
| 31 a device placed loose | Add Entity's **Devices** group (the four types in their colours); the placement ghost; a loose device on the map (its symbol, name, *loose — ready to be taken*); the possessed trainee's prompt *Take — Binoculars (F) into his kit: Kit 3* | the map, the palette's other groups | the symbol box until SD-S5d's lying form; the prompt's wording |

##### ⭐ Added the same day — a device placed LOOSE on the ground, and STACKING edited in the form *(user, `2026-11-28`: "maybe we can extend the 'Add Entity' in the map context menu also to add a device to the scene as standalone object ready to be picked up. And the device needs some kind of editing the stacking to and linking with other device")*

| claim | code — how it IS | design |
|---|---|---|
| a trainee TAKES a portable item lying alone — but the verb is offered only for a portable WEAPON | ✅ `OperatorUse.Weapon` → `Take` (`OperatorUse.cs:294-318`: `Mountable` and not `Static`); `Embarkation.CanEmbark(…, CarryMode.Carried)` puts it in his first open station that accepts its kinds | `DESIGN_Entity_Control.md` §8m PK-2 (a portable weapon taken into his first open station) |
| a device is a portable `Mountable` (kind `Device`), and his kit stations accept `Device` | ✅ `DeviceTkbTranslator` (S1e-1), `CarrierDefDto.PersonCarrier` kit seats 4–7 (S1b-3) | D-45, D-63 |
| a device lying on the ground is DRAWN | ⛔ not yet — SD-S5d's form ⑤ (D-165, *later*) | D-64 |
| a device is placed on the map like any entity | ⛔ every device type is `HiddenFromPalette` | Add Entity D1 (one picker, a placement tool after it) |

| # | decision | why |
|---|---|---|
| D-179 | ⭐⭐ **a device can be PLACED LOOSE**: the device types join the Add Entity palette under a **Devices** group (`HiddenFromPalette` removed — one picker for both the map and *Equip…*, so D-174's special filter rule falls away); the placement tool puts it on the ground (Add Entity's ground placement, `SpawnHeight` level 0), unowned and unoperated, waiting to be taken | 🔒 user; the one picker and the one placement tool |
| D-180 | ⭐⭐ **TAKE is offered for any portable `Mountable` lying alone**, not only a weapon: `OperatorUse` routes by the capability (`Mountable` and not `Static`), so a possessed trainee — or an AI's `PickUp` — takes a device into his first free kit station (the existing path; no new verb). ⭐ Drop puts it back on the ground (SD-S5's issue / drop rides the same verbs) | ruling 9 — the item gate is already the capability (C1, `Items.IsMountable`) |
| D-181 | ⚠ **SD-S5d's form ⑤ (a device LYING where it is) is now needed**, not *later*: the ui lane's next handoff adds it (the same kit, laid on the ground); until then a loose device is drawn by its map symbol | D-165 promoted |
| D-182 | ⭐⭐ **STACKING is edited in the Device form**: **Stacked on** = a combo of the scenario's devices that have a FREE stacking station accepting this one (`DeviceDefDto` stacking station, S5b) — choosing one moves this device into that station through the one embark path (`Embarkation.Board` as an edit command); *— not stacked —* takes it off (back to the carrier's kit, or the ground where the host lies); **Carries** = the device in ITS stacking station, read-only with *Take off* | the stack is a mount, so the mount path edits it (D-61, D-120) |
| D-183 | ⭐ **LINKING stays in the Device form** (*Sends to*, D-175) and gains a read-only **Receives from** (the devices whose `DeviceLinks` name this one) so a pairing is visible from both ends | the user asked for both directions to be editable / visible |
| D-184 | ⭐ **mockups** — panel 30 redrawn with *Stacked on* / *Carries* / *Receives from*; new panel 31: the map with a loose device placed from Add Entity ▸ Devices (its ghost, then lying) | R-4143 |

##### Scenarios and rails (R-4277)

⭐ `dv-device-pickup` (D-179, D-180): a binoculars device placed loose; a scripted trainee walks to it and takes it ⇒ it is in his kit seat, then `view` binds it and its HUD shows. ⭐ `dv-equip-roundtrip` (a scenario authored by the action itself, the editor rail tier): Equip a rifleman with binoculars and a rangefinder, link the rangefinder to the
binoculars, Save, reload ⇒ the two devices in his kit seats, the link resolved, and **`dv-linked-target`'s rows hold on the reloaded scene**. Rails: Equip into the first
free kit seat; *kit full* refused; *Take away* deletes; *Mount device…* into a vehicle's device station; the Device form's combos list only devices, its pick only the
device's controllable kind; a non-owner commit through `Edits`; read-only in replay; a frame rail per mockup panel (R-4146).

##### ⭐ S5e backend AS BUILT *(`2026-11-28`, coordinator lane — the ui half builds against it)*

**Where:** `Hrot/Engine/Hrot.Common/EntityCreation/DeviceEquip.cs` (beside `SeatPresets` — every host that builds the entity-creation pack reaches it: the editor
and the gameplay hosts). Every action answers `null` when SENT (its outcome in the edit journal under the request id), else the whole reason.

| API (static `DeviceEquip`) | what it is — the ONE existing path it rides |
|---|---|
| `Equip(world, host, long type[, out Guid requestId])` · `CanEquip(world, host, type, out int seat)` | ONE `EntityCreationRequest(type)` with `[EntityInfo(type name, host's side), PresetSeatIntent{host net id, seat}, host's SimTransform]` as `EditOp.Create` — seat = `Embarkation.FreeStation(host, the type's MountKinds)` (a man's kit seat 4–7, a vehicle's device station); `CreateEntityRequestSystem` → `SeatPresetSystem` boards it (WS-4's own path). Refusals: *"kit full — 4 of 4"* (a person) · *"device stations full — n of n"* · *"… has no station that takes a …"* · *"type n is not a device"* · the gate's (a recording: `Edits.ReplayRefusal`, D-176) |
| `TakeAway(world, device)` | out of its carrier's list FIRST (`Embarkation.Unlist`, new — posted to the sim world on a threaded node, ahead of the delete's job), then `EditOp.Delete` (the one delete). ⚠ measured: nothing frees a seat whose occupant was deleted — the list must let go first. One undo step |
| `StackOn(world, device, host)` · `CanStackOn` · `Unstack(world, device)` | `EmbarkEntityCommand` as `EditOp.Interact` (the one embark path, D-182). ⭐ **Deviation:** D-182 named `Embarkation.Board`; `Board` only writes the tag — the move is `Embarkation.TryEmbark`, which now MOVES an item aboard another carrier (`Unlist` the old list in place, then seat) — 📐 before, it stayed listed on both. `Unstack` = embark into the man under the stack (his first free device station), else `DisembarkEntityCommand` (on the ground beside the host). A cycle (stacking on a device stacked on this one) is refused. ⚠ An Interact is not an undo step (edit framework rule) |
| `SetLink(world, device, slot 0/1, peer)` · `SetControlled(world, device, slot 0–3, entity)` | `EditOp.Write` of NEW attributes **`Device.Link.*` (235)** / **`Device.Controls.*` (327)** (sub-index = the slot, value = the other entity's network id, 0 clears) — vocabulary rows, JSON setters (consumed and ignored on a creation request, as `Weapon.AimTarget`), binary handler `FormAttributes.WriteDeviceRef` (writes `EntityLink(ref, RefSpec.ByExact(its EntityGuid))` — the picker's form, so a save names the GUID), readers. The handler ADDS the component when absent (owner = `AuthorityExtensions.HasAuthority`). ⇒ the ui lane's Device form rows are ordinary `FormRow`s on these two attributes |
| queries, ⛔ 0 B: `KitOf(world, host, Span<KitSeat>)` · `FreeKitSeats(world, host, out total)` · `StackableHosts(world, device, Span<Entity>)` · `ReceivesFrom(world, device, Span<Entity>)` · `StackedOn(world, device)` · `IsLoose` · `IsDevice` · `CarrierOf` | a cached `DeviceInfo` query per world; `ReceivesFrom` compares network ids (`DeviceLinks.Names`) |

| decision | as built |
|---|---|
| **D-179** palette | ⚠ **HALF built — stopped on a failed premise (R-106)**: each device template's `CategoryPath = "Devices"` (`NedTkbCatalog.DevicesFolder`, `NedTkbBuilder.DefineVehicle(…, categoryPath)`) — the picker's folder for a type with no DIS. ⛔ `HiddenFromPalette` is **KEPT** on 640–643: measured, listing them reds three ui-lane rails that ARE the missing ui pieces — ① the GALLERY groups a type ONLY by its DIS mask (`GalleryGroups.Classify`) ⇒ a device lands in *Other* (`EntityTypeCatalogTests.CE4142_GL1_EveryShippedTkbType_IsInExactlyOneGroup_OrOther`: nothing side-bearing in Other); ② no 3-D family until D-181's lying form (`Map3DTests.S1_EveryPlaceableBuiltInType_HasAFamily_UnitsExcepted`: "drawn as an unknown box"); ③ the picker snapshot (`CE2138_EveryBuiltInType_KeepsIts3dFamily_PickerFolder_AndIcon`). ⇒ the ui slice drops the four `HiddenFromPalette` calls together with a gallery selector a DIS-less type can name (its `CategoryPath`) and the lying family. ⛔ A DIS type was rejected: it moves `MapLayerAssignmentSystem`'s mask ⇒ every device golden. (Unhidden, all 17 device scenarios still passed, goldens same — measured.) |
| **D-180** Take | ✅ **already routed by the capability** — `OperatorUseActions.OnTarget` sends every `Items.IsMountable` to the take branch (`Mountable` not `Static`); a device type is OneMan by `DeviceDefDto`. Only renamed `Weapon` → `Item` (the claim table's ⛔ row was a NAME, not a gate). `PickUpExecutor` (the AI) has no weapon gate either (measured) — it publishes the same `EmbarkEntityCommand`. A taken device lands in kit seat 4 (the first open station accepting `Device`) |
| grammar | `do: {"body": {"walk": <unit> \| [x, y], "use": <unit>, "drive": <unit> \| [x, y]}}` (⭐ CE-13466 `drive`: once a `use` has put him at the wheel, the station's own hand-over — `DriveHandOver` — takes the vehicle and his frames steer it there) — `ScriptedStation.Body`: the possessed body's control frames through the host's control service (`EntityOrders.Control`, as `POST /entities/{id}/control`): forward + facing the target until within 0.9 m, a USE press (new `UseSeq`, verb 0, the unit's network id); sent only on change |

Rails: `Hrot.SimHost.Tests/DeviceEquipTests` (6), `OperatorUseActionsTests.SDS5e_ALooseDevice_…`, `ScenarioChecksTests.SDS5e_TheScriptedBody_…`, the two rows in
`TheFourRoutingTablesAgreeTests`. Scenario: `dv-device-pickup`. ⏳ the ui lane: the gallery's Devices group (above), the Device form / Kit list on this API,
`dv-equip-roundtrip`; a human's crosshair can only aim a lying device once it has pick boxes (D-181's lying form).

##### ⭐ S5e ui AS BUILT — stage A *(ui, `2026-11-28`; HANDOFF_Coordinator_To_Ui_Device_Equip / _2)*

| # | as built | note / deviation |
|---|---|---|
| 1 | **D-179 finished**: `HiddenFromPalette` dropped on 640–643 in the same commit as its two prerequisites — the gallery's **Devices** group (`groups.json` `"devices": true`; `GalleryGroups.Classify(device:)` — a device has no DIS type, so no mask can list it) and the **lying form** (§3.10a form ⑤ AS BUILT, below) | the catalogue golden re-recorded: 640–643 folder *Devices*, family *Device* |
| 2 | **D-173 ③ the map's Equip ▸** after *Embark…* (`DeviceMenu.Submenu`, `Hrot.Common/Actions`): the header *Into his kit (n of N free)* / *Into a device station …*, one row per device type with its kind's icon (`DeviceLooks.IconKey` — new `device/*` icons, coloured by meaning), each row greyed with `DeviceEquip.CanEquip`'s own reason; a pick ⇒ `DeviceEquip.Equip` (action ids 2450–2469); offered when `UnitFacts.DeviceStations > 0`, never in a recording | ⭐ `Hrot.Common` now references `Hrot.Look` (the one device-look rule); a full kit shows the reason on the row AND as its tooltip |
| 3 | **D-173 ① the Unit form's Kit list**: rows from `DeviceEquip.KitOf` (*Kit 1 · Laser rangefinder*), *Take away* ⇒ `DeviceEquip.TakeAway`, the footer *n of N kit stations free* | ⚠ **not yet like panel 28**: no icon per row (`FormListItem` carries no icon) and no *Equip…* (it needs the type pick, stage B); the map's Equip ▸ is the way in meanwhile |
| ⏳ | ~~stage B~~ — built, below | — |

Rails: `DeviceEquipUiTests` (Hrot.Editor.AiShared.Tests: the menu's header / rows / full kit / no station; the Kit list) 4 / 4 · `TheUnitFormDrawsTests` 25 / 25 under Xvfb ·
`EntityTypeCatalogTests.SDS5e_DeviceTypes_AreTheDevicesGroup` · `DeviceLooksFrameRail.D181_ALooseDevice_LiesOnTheGroundWhereItIs`.

##### ⭐ S5e ui AS BUILT — stage B *(ui, `2026-11-28`)*

```mermaid
sequenceDiagram
  participant L as FormView (a list with AddType)
  participant B as MapPickBroker (the host's Details-forms broker)
  participant A as AddEntityAction (the map's, via Chooser)
  participant G as the gallery (PickerRegistry)
  participant E as DeviceEquip
  L->>B: RequestTypePick(list path, "Devices", title, "Equip")
  B->>A: TypeList(group, title, action, chosen)
  A->>G: OpenPicker(TypePickRequest — the gallery on Devices, ONE footer action)
  G-->>A: PickerResult(ActionId "choose", the type's entry)
  A-->>B: chosen(tkbType)
  L->>B: TryConsumeTypePick(list path) — next draw
  L->>E: list.AddType(world, host, type) = Equip
```
*What the picture shows that the prose hid:* the type choice is NOT a second picker — it is the same gallery request builder with a different footer, and it lands
through the same one-pending-pick broker the entity list uses; the form never talks to the gallery.

| # | as built | note / deviation |
|---|---|---|
| 1 | **D-174 `FormList` TYPE add**: `AddType(world, host, type)` + `TypeGroup` / `TypeTitle` / `TypeAction`, and `Has` (the list shown only for a host with a station); `IMapPickContext.CanPickTypes` / `RequestTypePick` / `TryConsumeTypePick` (default members), forwarded by `ScopedMapPickContext`; `MapPickBroker.TypeList`; `AddEntityAction.OpenTypePick` / `TypePickRequest` / `Chooser` | ⭐ `TypeFilter` became `TypeGroup` — the gallery's Devices group already IS the filter (D-179); ⭐ both hosts' Details-forms brokers pass `Chooser(() => map.EntityAuthoring.AddEntity)` — a source rail counts them |
| 2 | **D-173 ①** the Kit list's *Equip…* ⇒ the gallery on Devices, footer *Equip* ⇒ `DeviceEquip.Equip`; **D-173 ②** Crew & cargo's new list **Device stations** (*Station n · name*, *Take away*, *n of N device stations free*, *Mount device…* ⇒ the same Equip) | ⚠ D-173 ② is a LIST of the vehicle's device stations, not a per-seat row of *Seats* (a device station is not a seat) |
| 3 | **D-175 / D-182 / D-183 the Device form** (`Hrot.Presentation/Forms/DeviceForm.cs`, Requires `DeviceInfo`): Type, Where; **Link** *Sends to* / *Sends to (2)* (combos of the scenario's other devices, *name — carrier*, via `SetLink`), *Receives from*; **Stacking** *Stacked on* (only `StackableHosts`, via `StackOn` / `Unstack`), list *Carries* + *Take off*; **Controls** *Controls 1–4* pick rows via `SetControlled`, or *— this device controls nothing —* | ⭐ new `FieldKind.EntityChoice` (candidates into a stack span — 0 B, the `EntityCandidates` delegate: a `Span` cannot be a `Func` argument); ⚠ *Controls* is not yet narrowed by the type's controllable kind (the pick takes any entity; `SetControlled` refuses) |
| 4 | ⚠ **found and fixed**: `HrotForms.Unit`'s list row words (`CarryWords`, `StationWords`, `KitWords`) were declared BELOW `Unit` ⇒ null when its lists were built (static initialisers run in file order) ⇒ *Carried by* / *Carries* / *Second man* / *Kit* never reached the label column | rail `D173_TheUnitFormsLabelColumn_HoldsEveryListsRowWords` |
| 5 | **fidelity, fixed from the rendered frames** (`DeviceEquipUiTests.D173_TheKitListAndTheDeviceForm_DrawInAFrame_…`, `kit-list.png` / `device-form.png`): a choice row reads as TEXT (it was read as a number ⇒ never drawn); nothing chosen shows its none word; the form strings are ASCII (the forms font has no em dash — it drew `?`); a list with no add shows no Add chip (`ListOptions.NoAdd`); the Unit form's *Carries* leaves out the devices in his kit stations (they are the Kit list's) | ⚠ panel 28's per-row device icon is still not drawn (`FormListItem` carries no icon) |
| ⏳ | **`dv-equip-roundtrip`** ([CE-6505](../../blueprints/Blueprint_Issues_Tracker.md)) — the scenario grammar has no verb to Equip, link, Save or reload, and a reload inside one run is the CE-3294 leak the regression suite avoids with a fresh process ⇒ it needs a grammar extension (lean: `do: {"equip": …}`, `{"link": …}` and a `save-reload` step that restarts the run on the saved file); · frame rails for panels 27, 29, 31 (27 and 31 are covered by `DeviceEquipUiTests` / `DeviceLooksFrameRail` without a picture; 29 is the gallery's own frame) | — |

##### ⭐ Three corrections found by walking the tutorial T34 *(tutorial, `2026-12-26`; CE-18037, CE-18038, CE-18039)*

| what the build did | ⛔ why it was wrong | ⭐ now |
|---|---|---|
| the Device form showed *Controls 1–4* only for a device that already HAD `ControlledEntities` | the component is added by the FIRST pairing (`WriteDeviceRef`) ⇒ a station equipped in the editor could never be paired; every paired station came from a generated scenario | the device's TYPE decides: `DeviceDefDto.RemoteStation` or `ControlUnit` (or paired already) |
| on the 2-D map a device in a man's kit kept its own symbol and pick box | it stands exactly where he stands, so it took his clicks; the 3-D map draws none (SD-S5d, D-64) | `PhysicalPresence.IsCarriedDevice` ⇒ no 2-D symbol, pick box or card while a PERSON carries it; at a vehicle's station, stacked or loose it keeps them |
| a Kit row only highlighted | D-175: the form is *"opened by selecting a Kit row"* — a carried device has no body on the map | `FormList.Open` (new, optional): a click on a row of *Kit* / *Device stations* / *Carries* publishes the one `SelectEntityCommand`, as an ORBAT row does; ⚠ in a read-only form (a replay) the whole form is disabled, rows included — the ORBAT is the way in there |

##### ⭐ CE-11080 / CE-11081 AS BUILT — the device data the IG gateway sends *(ui, `2026-11-30`; handoff [`HANDOFF_UiIntegration_To_Ui_Device_And_Thermal_Data_For_Gateway.md`](../../blueprints/batches/HANDOFF_UiIntegration_To_Ui_Device_And_Thermal_Data_For_Gateway.md))*

```mermaid
classDiagram
  class DeviceSensor { <<NEW component, id 107>> ViewSensor Mode }
  class DeviceSensors { <<NEW, Fdp.Toolkits>> ModesOf(DeviceDefDto) · Of(w, device) · Step(modes, now, presses) · Follow(w, self, presses) }
  class DeviceDefDto { <<existing>> + List~string~ Sensors }
  class BinocularsBehavior { <<existing>> + SENSOR press → DeviceSensors.Follow }
  class DeviceSources { <<NEW, Hrot.Look>> Of(w, device) → SourceLook }
  class SourceLook { <<NEW>> Label · Short · SourceGlyph Glyph · Rgba Colour }
  class PossessionStation { <<existing>> SourceLook(w, d) maps DeviceSources onto HudText / Color }
  BinocularsBehavior --> DeviceSensors
  DeviceSensors --> DeviceDefDto : the type's modes
  DeviceSensors --> DeviceSensor : writes (self only, on change)
  PossessionStation --> DeviceSources
  DeviceSources --> SourceLook
```
*What the picture shows that the prose hid:* both rules now live below the raylib layer — the station only MAPS them — so the gateway (no `Hrot.Presentation`) sends the
same label and the same sensor mode the 3-D station shows.

| # | as built | note / deviation |
|---|---|---|
| CE-11080 | the view source's label / short name / glyph / colour is `Hrot.Look.Devices.DeviceSources.Of` (`SourceLook`, `SourceGlyph`, the kit's `Rgba` colours); `PossessionStation.SourceLook` maps it onto its FontAwesome glyphs and raylib colours | ⭐ `Hrot.Look` (the shared look library, no renderer reference — its rail), not Fdp.Toolkits: the rule reads `BehaviorNames` and `TkbEntityTypes` (Hrot) |
| CE-11081 (D-71's DATA half) — ⚠ the Thermal binoculars (651) row is SUPERSEDED by the SENSOR SWITCH section below (merged into 641) | `DeviceSensor { ViewSensor Mode }` (component 107), written by the device's own logic through ONE rule `DeviceSensors.Follow` from its type's `DeviceDefDto.Sensors` (TKB data, in step order; the first is the start); a `SENSOR` button steps it, wrapping; absent = the eye. The new type **Thermal binoculars (651)**: the binoculars' behaviour + `SENSOR` (key O), `Sensors = Day, Thermal` | ⚠ **a component of its own, not the handoff's `DevicePose.Sensor`**: 📐 ≈ 40 device goldens hash `DevicePose`'s bytes, and a device with no modes must not move them — the component exists only on a type with modes. ⚠ the mode reuses the toolkit's viewer-sensor enum (D-158: "the viewer's sensor") — no fourth enum; ⭐ renamed `LaserSensor` → **`ViewSensor`** by Roslyn (71 references, 6 files), since it is now the device's sensor mode as well as the laser rule's input. ⏳ HROT's own view following it (D-71's VIEW half) is not built; ⚠ 649 was taken by backend's `Device_Rifle`, hence 651 |

Rails: `DeviceSourcesTests.CE11080_*` (Hrot.Look.Tests — no UI) · `PossessionStationTests.DeviceView` (the strip unchanged) · `BinocularsBehaviorTests.CE11081_AThermalDevice_*` (Thermal after the press, Day after the next, the plain binoculars untouched, 0 B).

##### ⭐ THE SENSOR SWITCH AS BUILT — one binoculars, night / thermal on the designator, the RWS and the missile sights *(ui, `2026-11-30`)*

> 🔒 **User, verbatim:** *"Please merge the binoculars and thermal binoculars into one single device. We really do not need two. And please add the option (switching
> button) of the night vision to the laser target designator. And please add the option of night vision and thermal view to the remote weapon station and to fire
> control unit head up displays."*

🖼 **[`mockups/devices-hud-sensor.svg`](mockups/devices-hud-sensor.svg)** *(panels 33–36, `scripts/gen-devices-sensor-mockup.py`)* — ① the SENSOR chip appended at the end of each HUD's
row (the binoculars: alone, bottom-right), lit while not in DAY · ② the mode word in the station's shared VIEW label · ③ the view in that mode.

```mermaid
sequenceDiagram
  participant B as a device behaviour (binoculars · designator · fire-control unit)
  participant DS as DeviceSensors (Fdp.Toolkits)
  participant C as DeviceSensor (component)
  participant H as the device HUD
  participant ST as PossessionStation (VIEW label)
  participant SV as SensorView (MapInteractionPack)
  B->>DS: Follow(w, self, moved) — after its press read
  DS->>DS: the type's modes + its SENSOR index (TKB, once per type)
  DS->>C: written only on a change, and only once off the first mode
  H->>DS: ChipState(w, device) — lit out of DAY
  ST->>DS: TryViewOf(w, bound) — the mode word
  SV->>DS: Source = TryViewOf(w, bound) — the view's mode while looking through it
```
*What the picture shows that the prose hid:* ONE rule answers the behaviour, every HUD, the station's label and the view — no reader decides a device's mode itself, and the
view follows the device without the device knowing there is a view.

| device | `Sensors` | its SENSOR (key O) | note |
|---|---|---|---|
| **binoculars 641** | Day, Thermal | the 3rd button | ⭐ **the thermal binoculars (651) are MERGED in and gone** — 651 lived one day, on `ui` only; nothing references it |
| laser designator 643 | Day, NightVision | the 5th (after RANGE) | its own 1 064 nm spot shows faintly under NV (D-159) — the laser rule unchanged |
| ATGM sight 644 | Day, NightVision, Thermal | the 5th (after VIEW) | the fire-control unit's sight profile (`FireControlUnitHudGizmo`) |
| RWS console 645 · lock-on missile units 647 / 648 | Day, NightVision, Thermal | the 8th (after TRACK) | the control-unit profile (`ControlUnitHudGizmo`): SENSOR closes the command row |
| 9S415 box 646 | — | — | ⚠ left out: a 1960s manual-guidance box has no night channel |

| ⭐ decision | why |
|---|---|
| a fresh device in its type's FIRST mode carries NO `DeviceSensor` (absent reads as that mode); written only once it leaves it | 📐 every device scenario's golden hashes its entities' components — a device nobody switches must record nothing new (`dv-sensor-switch` proves the switching, the rest stay byte-identical) |
| the SENSOR button is found BY NAME (`DeviceSensors.ButtonName`), appended last on every type | the channels keep their indices (no behaviour, keymap or rail moved); the sight's is the 5th and the console's the 8th — one rule finds both |
| ⭐ **D-71's VIEW half is BUILT**: `SensorView.Mode` is the device's mode while the view looks through a device that HAS modes, the user's own setting otherwise; F4 / the menu always set the USER's | a SENSOR button that changed nothing on screen would be a dead control; the user's setting returns when the view looks away (`SensorViewTests.D71_*`) |
| the mode word sits in the station's shared VIEW label, not in each HUD | ⭐ one place every device passes through (by construction); each HUD only gains its chip |
| ⭐ **a device's PARAMS may name its modes** (user: *"the parameters of the binocular could define whether the binocular supports different … sensor modes"*) — the binoculars' params gain `sensors` (`SensorSet`: `FromType` default · `Day` · `DayNightVision` · `DayThermal` · `DayNightVisionThermal`), recorded on `DeviceSensor.Set` at its first tick | the zoom's pattern (the type's steps, the params' `zoom`): the TYPE gives the default, the params override per device. ⭐ Recorded on the device, so every reader (the HUD chip, the view, the label) gets THIS device's modes from the one rule (`ModesOfDevice`); `Day` takes the switch away (no chip, no view mode). A named set, not a free list: the params editors show a drop-down and the strict read refuses a typo. Rail `BinocularsBehaviorTests.Sensor_TheBinocularsParams_*` |

Rails: `BinocularsBehaviorTests.CE11081_TheBinoculars_*` · `DesignatorBehaviorTests.Sensor_*` · `FireControlUnitTests.Sensor_*` (sight + RWS) · the four HUD suites' `Sensor_TheSensorChip_IsDrawn_AndLitOutOfDay` ·
`SensorViewTests.D71_*` · scenario **`dv-sensor-switch`** (binoculars DAY → THERMAL → DAY, the designator → NV, both HUDs' SENSOR chips).

##### Slice

**SD-S5e** (ui + one backend piece) — `DeviceEquip`, `FormList.AddType`, devices in the Add Entity palette (D-179), the Kit list, *Mount device…*, the Device form with Sends to / Receives from / Stacked on / Carries / Controls (D-175, D-182, D-183), the map's *Equip ▸*; ⭐ backend: TAKE for any portable Mountable (D-180); ⚠ the lying form (D-181) goes to the ui lane's next handoff (D-172–D-178).

#### 3.10c CE-6672 — BUILT (ui): a PLACED device's own PARAMETERS on its Device tab *(user, `2026-12-27`: "approve CE-6672 lean")*

📄 Question + decision: [`DECISIONS_Ui.md` CE-6672](../../blueprints/batches/DECISIONS_Ui.md) (found walking T78). 🖼 Mockup:
[`mockups/device-params.svg`](mockups/device-params.svg) panels 32 (Edit) · 33 (Live), by `scripts/gen-device-params-mockup.py`.

A scenario-placed device keeps its own params (`"DeviceParams": {"zoom": 7}` — training stations §16 E-45, the top layer above the type; loaded and saved by
`DeviceParamsTranslator`) but **no editor surface writes them**. This section adds one: a *Parameters* section at the foot of the Device form.

##### INVENTORY *(graph + grep, `2026-12-27`)*

| query | found | used as |
|---|---|---|
| `find.sh DeviceParams` (graph 23 files · grep 25) | `DeviceParams` (managed record, init-only, `NoScenario`) · `DeviceParamsTranslator` (scenario load/save) · `DeviceTickSystem` (starts the device's behaviour WITH it, `BehaviorParamsValidation` strict) · `DeviceParamsLayers` (training check-in layers) · `DeviceEquip.EquipAtSpawn` (creation) | ⭐ reused whole — nothing new stores params |
| `grep BehaviorParamsForm.` | THE one params form: `EntityAiDetailsView` (task / SOP / instance rows), `OrdersTab`, rules | ⭐ drawn here too — ⛔ no second params UI |
| `search_graph .*ComponentEditService.*` | `ComponentEditServices.CreateBuilder()` (the standard leaves) — `OrdersTab` builds its own the same way | ⭐ the section builds one lazily (no host wiring ⇒ no silent default) |
| `grep FormDecl` fields | `FormDecl.After(world, entity, editable)` — the form's own block (`WeatherLayersEditor`, `SlotsForm.DrawTable`) | ⭐ the section IS an `After` block |
| `grep "AttributeIds.RuleParams"` | `Rule.Params` → `RuleEdit`: a managed record REPLACED whole by an attribute (`RuleEditAttributeInstaller`) | ⭐ the precedent for `Device.Params` |
| `grep "AttributeIds.DeviceLink"` | `Device.Link` / `Device.Controls`: vocabulary · JSON path (`AttributeCompilerFactory`) · reader (`AttributeReaders`) · handler (`FormAttributeInstaller`) · `DeviceEquip.SetLink` | ⭐ the four registrations `Device.Params` mirrors; id **296** = `GlobalComponentIds.DeviceParams` (the device ids mirror their components', free) |
| `BlueprintBlackboardRenderers.BehaviorRegistry` | the ONE registry every host sets (editor, CGF, replay browser) | ⭐ the validator's registry |
| measured live (`tr-device-params-layers`, editor `:8132`) | ⚠ **in EDIT the device's behaviour is ALREADY RUNNING** (`BehaviorState.ActiveBehaviorHash` set, `BehaviorStartRecord.JsonParams {"zoom":5}`) | ⇒ "running" cannot tell Edit from Live, and an Edit-time change MUST restart it (else the editor shows the old params) |
| `grep VariableRunState` in Presentation | none — the run state reaches the Details host (`DetailsContext.Mode`) only, never a form's `After` | ⇒ `FormView.Running` (below) |

##### The decisions

| # | decision | why |
|---|---|---|
| **P-1** | the section is `DeviceForm.Decl.After`: `BehaviorParamsForm.DrawFields` over the params type of `DeviceInfo.Behavior` (`BehaviorParamsForm.ParamsTypeOf`), seeded from `DeviceParams.Json` (or `{}`) | ⭐ the one params form; a device whose behaviour has no params type shows *(this device has no parameters)* |
| **P-2** | **Apply** checks with `BehaviorParamsValidation.Validate` (the registry above) — a problem is shown in red and nothing is written; else ONE attribute write `Device.Params` = the whole JSON (`DeviceEquip.SetParams`), undoable like every edit. **Revert** reopens from the saved JSON | ⭐ the same check the device tick runs — a value Apply accepts is a value the device starts with |
| **P-3** | `Device.Params` (id 296, `CsString`) — the handler REPLACES the `DeviceParams` record (`RuleEdit`'s shape); gate `CanWriteManaged<DeviceParams>`; a device without one gets one | ⭐ CLAUDE.md "NEW COMPONENTS": a managed record is replaced whole, never mutated |
| **P-4** | ⭐ **`DeviceTickSystem` restarts a running device whose `DeviceParams` record is not the one it started with** (it keeps the started record per device, beside `_refusedAtInstance`; a reference compare — 0 B) | `DeviceParams`' own contract: *"a change is a NEW record and a behaviour restart"*. ⭐ In the ONE system that starts devices, so every writer (this form, the API, a scenario `do:`) gets the restart by construction |
| **P-5** | ⭐ **read-only in a live run** — `FormView.Running` (set by the Details host from `DetailsContext.Mode` each frame, as it sets `Trailer` / `Pick`) reaches `After` as `FormAccess { ReadOnly, Edit, Running }`; Running ⇒ the fields drawn disabled + *"Read-only while running — the device started with these. Change them in Edit."* | the user's call (CE-6672): no live restart from the editor. ⭐ `After` gains the run state for EVERY form's block (the three existing ones adapt in a line) — ⛔ not a DeviceForm-only static |
| **P-6** | ⛔ no *type value* hint beside a field | measured: no generic source for a type's value (the binoculars' steps live in `BinocularsZoom`); the DTO's default (`0` / `FromType`) already means "the type's" — mockup proposal dropped |

##### Classes

```mermaid
classDiagram
    class DeviceForm { <<static, Hrot.Presentation>> +Decl FormDecl; DrawParams(world, device, FormAccess) NEW }
    class FormDecl { +After Action~EntityRepository,Entity,FormAccess~ CHANGED }
    class FormView { +Running bool NEW; Draw(decl, world, sel, editable) }
    class FormAccess { <<enum NEW>> ReadOnly; Edit; Running }
    class FormDetailsView { Draw(DetailsContext) sets view.Running from Mode }
    class BehaviorParamsForm { <<existing>> ParamsTypeOf(); Open(); DrawFields(); CommitToJson() }
    class BehaviorParamsValidation { <<existing>> Validate(registry, name, json) }
    class DeviceEquip { <<existing, Hrot.Common>> SetLink(); SetControlled(); SetParams(world, device, json) NEW }
    class DeviceParams { <<existing managed record>> Json }
    class DeviceParamsAttributeInstaller { <<NEW>> Device.Params 296 → replace DeviceParams }
    class DeviceTickSystem { <<existing, EveryFrame>> _startedWith Dictionary~int,DeviceParams~ NEW; restart on a new record }
    FormDetailsView --> FormView : Running
    FormView --> FormDecl : invokes After
    FormDecl ..> FormAccess
    DeviceForm --> FormDecl : Decl.After = DrawParams
    DeviceForm --> BehaviorParamsForm
    DeviceForm --> BehaviorParamsValidation : Apply check
    DeviceForm --> DeviceEquip : SetParams
    DeviceEquip --> DeviceParamsAttributeInstaller : attribute write (edit framework)
    DeviceParamsAttributeInstaller --> DeviceParams : replaces
    DeviceTickSystem --> DeviceParams : reads, compares record
```
*What the picture shows that prose hid: the only NEW runtime piece is the restart in `DeviceTickSystem` — the form, the check, the store and the
translator all exist; and the run state reaches the block through `FormView`, the one object every Details host draws with.*

##### Sequence — Apply in Edit

```mermaid
sequenceDiagram
    actor U as User
    participant F as DeviceForm.DrawParams
    participant V as BehaviorParamsValidation
    participant E as DeviceEquip.SetParams
    participant H as Device.Params handler (owner)
    participant T as DeviceTickSystem (next frame)
    U->>F: edit Zoom 5 → 7, Apply
    F->>F: CommitToJson → {"zoom":7,"sensors":"FromType"}
    F->>V: Validate(registry, "DeviceBinoculars", json)
    alt problems
        V-->>F: ["zoom 6 is not one of …"] — shown red, nothing written
    else fine
        F->>E: SetParams(world, device, json)
        E->>H: attribute write 296 (edit framework, undoable)
        H->>H: SetManagedComponent(new DeviceParams { Json })
        T->>T: running, record ≠ started-with ⇒ stop + AssignNow(name, json)
        T-->>U: the device runs with zoom 7 (BrainDiagnostics StartZoom 7)
    end
```

##### Modules — who calls each frame

```mermaid
graph TD
    DH["FormDetailsView (Details host, every frame)"] -->|"Running = Mode is Running/Paused"| FV["FormView.Draw"]
    FV -->|"After(world, device, access)"| DF["DeviceForm.DrawParams"]
    DF -->|"Apply only"| DE["DeviceEquip.SetParams"]
    DE -->|"edit framework"| AI["DeviceParamsAttributeInstaller (AttributeCompilerFactory)"]
    AI --> DP[("DeviceParams")]
    DTS["DeviceTickSystem — EveryFrame, Simulation phase, every node owning the device; off while ReplayState.IsActive"] --> DP
    DPT["DeviceParamsTranslator — scenario load / save"] --> DP
```
*Caption: the restart sits in the system that already runs every frame on the owning node (paused too) — so an Edit-time Apply takes effect at once, and
in a replay nothing restarts (the tick is off).*

##### Acceptance

| | |
|---|---|
| rails | `DeviceEquipUiTests`: the section draws the binoculars' Zoom + Sensors rows · Apply writes `DeviceParams {"zoom":7}` · a refused value writes nothing and shows the problem · Running ⇒ disabled + the reason line · a device with no params type shows the empty line. `DeviceTickSystem` rail: a replaced record restarts the behaviour (StartZoom follows); an unchanged one does not (0 B per steady frame). Each red-proved |
| fidelity | the frame of panels 32 / 33 rendered (`HROT_RAIL_SHOTS`) and compared with the mockup (R-4146) |
| scenario | `tr-device-params-edit` — a `do:` attribute write of `Device.Params` at t ⇒ the binoculars' `StartZoom` changes (proves P-4 through the one write path) |

##### Slice

**CE-6672** (ui, one cross-lane piece in `FDP/Toolkits/…/Devices/DeviceTickSystem.cs` + the attribute registrations in `Fdp.Toolkits/Replication`).

##### AS BUILT *(ui, `2026-12-27`)* — the diagrams above hold; these differ or were silent

| # | as built | why |
|---|---|---|
| 1 | `DeviceForm` is `partial`; the section is `DeviceForm.Params.cs`. It keeps one edit session per device, reopened when the record or behaviour changes; `ParamsStateOf` / `ApplyParams` / `RevertParams` are public | rails drive the same methods the buttons call |
| 2 | the JSON written is the DTO's own names (`{"Zoom":7,"Sensors":"FromType"}`), not the `{"zoom":7}` of the Acceptance row | the ONE params form writes it so; every reader is case-insensitive |
| 3 | ⭐ **the binoculars needed a behaviour fix:** their zoom step is latched in unit memory, which survives a restart, so `BinocularsState.StartZoom` now remembers the value the step was set from and a changed param sets it again (`BinocularsBehavior.Tick`, behaviors-lane code) | without it P-4 restarted the device and nothing visibly changed |
| 4 | P-4: a running device with no remembered record is adopted as it is; a restart happens only when the running behaviour is the type's own; a refused replacement leaves the old run going and is judged once; a device REFUSED at its start is retried when its record changes | so a value fixed in the form starts it |
| 5 | layout: the params table's label column is the form's (`StructTable.Begin(labelColumn:)`, `BehaviorParamsForm.DrawFields(labelColumn:)`); the buttons and the reason line start at the value column. The labels are indented like every struct table's; no unit glyph after Zoom (the DTO declares none); the status line does not repeat the value | mockup fidelity (R-4138) |
| 6 | the JSON attribute path creates no record on a live device that has none (the gate has no authority bit to check); the binary handler — every edit-framework write — does | `ReplaceInvoker` gates on `CanWriteManaged` |
| 7 | scenario `tr-device-params-edit` replaces the record with a `do: set` of the `DeviceParams` component: the checks grammar has **no attribute-write step** | P-4 holds for any writer of the record; `Device.Params` itself is proven by rails (`DeviceEquipTests.CE6672_SetParams_…`, `DeviceEquipUiTests.CE6672_…`) |

### 3.11 Recording, replay, cluster

| # | decision | why / evidence |
|---|---|---|
| SD-12 / D-19 | recorded: the device's `[UnitMemory]`, `DeviceInfo`, `PossessedBy`, `DevicePanel`, `DevicePose`, `LaserPointing`, `LaserSpot`. ⛔ HUD primitives are never stored — replay re-runs the projector over the restored state | one source of truth; the store is recorded (§3.12) |
| D-6 | paused frames carry a wall-clock stamp and replay exactly in FULL recording; CHECKPOINTING writes nothing while paused — a debrief of paused device use needs FULL; `dv-replay-hud` is judged on the WALL-CLOCK axis | `RecorderTickSystem.cs:153, :175, :64-66` |
| R3-3 | nothing that writes runs in replay: `DeviceTickSystem` and `LaserSpotSystem` return while `ReplayState.IsActive(world)` | `DESIGN_Replay_Time_Axis_And_Review.md` §12l; `Charges.cs:191` |
| D-43 / RV-11 | authority: a device's frames and messages go to the DEVICE's owner wherever it lives — no rule moves the device after its operator; each device component has one writer, on the node that owns the device | `InteractionTransport.cs:385` |
| R7-8 | SD-C: `DeviceInfo`, `DevicePose`, `DevicePanel` and `LaserPointing` join the **Brain** ownership group; `LaserSpot` a **muscle-owned** group by a device descriptor (a device has no kinematics descriptor); `DevicePanel` / `DevicePose` descriptors and the interaction payload's growth are SD-C's. ⭐ Policy: **a device whose brain moves restarts from its type defaults** (its `[UnitMemory]` never leaves the brain) | stated, acceptable |
| R2-9 / R3-15 / R4-6 | SD-C: the gizmo subscriber (`DebugPrimitivesBatchSubscriberSystem`) is the ONE receiver on player nodes — it keeps the last batch PER PRODUCER and re-appends it each frame, with a pooled payload (0 B) and a 16-bit producer id; the test-only `DebugPrimitivesIngressTranslator` is retired; the Stride IG (`StrideNodeShell.cs:232`) is a consumer — its gizmo rails re-run | the subscriber appends only what arrives (`:82-106`) |
| D-5 / R3-8 | SD-C: the gateway's DPS wire carries no space and drops meta primitives (`DpsTopics.cs:1033`, `HrotGizmoHost.cs:196-214`) — a SimNetGateway change; `dv-two-stations` (a gateway seat) is judged there | — |
| §3x | `field` rows with `memory` are judged on the device's BRAIN node (the editor: the one node) | the state is brain-only |
| D-9′ | SD-S1 is built and judged in the EDITOR configuration (everything local, one or two frames of latency); the cluster numbers are in §3.12 | 🔒 user: the editor configuration is the common case |

### 3.12 Measured facts

| question | answer | evidence |
|---|---|---|
| can `BrainTickSystem` become `EveryFrame`? | ⛔ no — a `WhenTimeAdvances` system reads every event since its last run (the step window); an `EveryFrame` one only the frame's ⇒ every brain would miss paused-frame events. Devices ALONE can be every-frame | `SystemScheduler.cs:240-270` (CE-3293, R-3036) |
| what stops brains in replay | the world's `ReplayState` flag — every writer returns while `ReplayState.IsActive`; ⛔ `[RunsDuringReplay]` / the ReviewGate do not exist | §12l; `Charges.cs:191` |
| is a frame read in the frame it is sent? | no — the bus is double-buffered: visible next frame | `FdpEventBus.cs:88-89, :141` |
| do control frames reach the brain on a paused frame? | ✅ on the wire (`NedReplicationModule` is `EveryFrame`, no pause gate); `PossessionSystem`, the only consumer, is `WhenTimeAdvances` | `NedReplicationModule.cs:55, :719`; `Possession.cs:197` |
| are managed events recorded? | ✅ with their type name, after the unmanaged ones | `RecorderSystem.cs` `WriteEvents` |
| how is JSON carried? | a `[DdsManaged]` topic with an unbounded string (`EntityBrainIntent`, CE-3048); the interaction union's arms are fixed unmanaged structs | `BrainIntentMessages.cs:5-24`; `InteractionMessages.cs:262-299` |
| can `Lean` become the body offset? | ⛔ no — a discrete side driving posture ⇒ a new continuous `BodyOffset` | `PossessionStation.cs:1858-1863, :1923` |
| a screen-space pass on the 3-D map? | ✅ the `EntityCard` post-3-D pass; `Screen` primitives join it | `DebugGizmoLayer.cs:211-241` |
| does the verifier sample in pause? | ⛔ no — only when relative SIM time passes the next sample ⇒ the grammar extension of §5a | `ScenarioVerification.cs:1262-1264, :1326` |
| does the batch subscriber hold the last batch? | ⛔ no — it appends only what arrives ⇒ SD-C keeps one per producer | `DebugPrimitivesBatchSubscriberSystem.cs:82-106` |
| is the device's `[UnitMemory]` recorded and restored? | ✅ every blackboard tier is `NoScenario` only (not `NoReplay`) ⇒ recorded, restored, readable by `GetInView` | `BlueprintBlackboard256.cs:21`, `…1024.cs:16`, `…4096.cs:16`, `…16384.cs:16`; `DataPolicyAttribute.cs:41, :68` |
| does the editor run two `StatelessGizmoSystem`s over one world? | ✅ no — the one constructor is `MapInteractionPack.Build` (`:193`), once per host world; the editor does not host `CgfSubsystem` | grep `new StatelessGizmoSystem`; `EditorSubsystem.cs:2655` |
| the cluster round trip | ✅ live, 4 processes, `showcases/player-station`: station → brain applied ≈ 120 ms median (88–146); input → result back on the station ≈ 230 ms (146–352) ⇒ a device button → its HUD ≈ **~150 ms**; a RANGE press (device → muscle → device → HUD) ≈ **~200–300 ms**; the look, reticle and own beam are local | HISTORY §3t (`scripts/cluster-node.sh`; CE-4708 for the split) |

### 3.13 Fire control — a device that makes a weapon fire *(user, `2026-11-27`)*

🔒 User: *"the device is connected to the launcher and the device says that the weapon should fire … shoulder-fired … on a tripod … on a vehicle
… these should be handled the same way"* · *"Yes, I agree"* (the device as the weapon's fire control, no channel) · *"How the device entity will
tell the entity who has the weapon to initiate a fire sequence? … command bus event?"* → *"yes fold it in"* (state, not an event).

| claim | code | design |
|---|---|---|
| a channel is an actuator component on the SELF entity | ✅ `ChannelKind` (`SharedAiAttributes.cs:103`); `ChannelRelease.Release(world, self, kind)` | — |
| a weapon has ONE controller (the carrier, the man in its gunner seat, the station's operating seat), who fires it through HIS weapon channel | ✅ `WeaponSystems.ControllerOf` (`:41-60`); `OperatorControlBehavior.cs:303-317` → `AimAndFireParams` | W-D |
| writing another entity needs a command; READING one is allowed (a read of a component the SAME phase writes is declared and served from the tick-start view) | — | CLAUDE.md "BEHAVIOUR CODE RUNS IN PARALLEL" (R-4212) |
| the controller already reads another entity to fire | ✅ `OperatorControlBehavior.cs:295-297` (`WeaponMountQuery.MountEntity` → `WeaponState`) | — |
| a press counter compared to the last seen is the one-shot pattern | ✅ `OperatorInput.ShotSeq` / `UseSeq` (`Possession.cs:166-171`) | — |

| # | decision | why |
|---|---|---|
| D-76 | ⭐⭐ **a device that drives a weapon is its FIRE CONTROL, never its controller and never a channel holder.** It writes, on ITSELF, **`FireControl { Ready, Target (EntityRef), AimPoint, LaunchSeq }`** — unmanaged, replicated, recorded. ⭐ The weapon's ONE controller (`ControllerOf` — possessed or AI) finds the device structurally (a device in a `Station` of its weapon, D-67, or one it operates) and, in its own brain tick, fires through ITS weapon channel when `LaunchSeq` has moved past the last it saw and `Ready` holds, at the device's `Target` / `AimPoint`; after launch it keeps reading `AimPoint` every tick (command guidance). The same for a shoulder launcher, a tripod launcher and a vehicle station — only `ControllerOf` differs | one controller per weapon kept (W-D); the device writes only itself (R-4212); ⇒ **devices use no channels** (Q-13 closed). The reader (`BrainTickSystem`) runs before the writer (`DeviceTickSystem`, R6-6) ⇒ it reads the previous frame's value — one frame of latency, no same-phase read |
| D-77 | ⭐ **state, not an event**: a launch is not one-shot — guidance follows the device's aim every frame, which must be state anyway, so the counter rides in the same component; no routing to the controller's brain node, nothing stale when the operator changes, and the counter survives a cadenced AI brain, a late join and replay. ⭐ An event stays the tool for a discrete message to an entity with no structural link (`DeviceMessageEvent`, D-52) or for CHANGING another entity | ⛔ rejected: a fire event from the device to the controller (routing, staleness, a second mechanism beside the guidance state) |
| D-78 | ⭐ **no launch in pause**: a launch is a world effect (R-4300) ⇒ while paused the device keeps `Ready = false` and does not move `LaunchSeq` (its HUD may show the press refused) — otherwise the press would fire at resume, when the controller's brain next ticks | R-4300; the pause is observation (R6-4) |
| D-79 *(⛔ superseded by D-149, §3.13f — the weapon's own brain fires from a console; the device never becomes a controller)* | ⭐ **what would change it**: a weapon with NO human controller that a device fires alone — then the device is that weapon's controller (`ControllerOf` names it) and holds the weapon channel on itself | not in any slice |

#### 3.13a Steering the round in flight — the trainee guides it with the stick *(user, `2026-11-27`)*

🔒 User: *"add … the scenario where a device is able to fire a weapon, and the device allows the trainee to manually (via joystick) to steer the
projectile in flight"*.

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a guided round already steers every tick on the muscle | ✅ `GuidedRoundSystem` (`[TickMode(WhenTimeAdvances)]`, :21) over `GuidedRound` (muscle-local, `GuidedRound.cs:16-66`) | `DESIGN_Missiles_And_Ammo.md` §3 (M4) |
| `Command` guidance flies a SIGHT LINE — today the AI-perfect line, the gunner's eye → the target's middle, lost when blocked | ✅ `GuidedRoundSystem.cs:258-272`; `GuidanceKind.Command` (`MissileDto.cs:13`, "TOW-like") | M4; `DESIGN_Urban_Armour_Tactics.md:122` (SACLOS: break sight and it flies on) |
| the round already knows who guides it | ✅ `GuidedRound.Gunner` (*"a command round flies the gunner's sight line"*) | — |
| the device already publishes its aim every frame, and the controller keeps reading it after launch | ⛔ not built (`FireControl`, SD-S4) | ✅ D-76 (*"after launch it keeps reading `AimPoint` every tick (command guidance)"*) |
| a stick is a device AXIS on the device's own input | ✅ `DeviceControl.Axes[4]` → `DeviceInput` (S1b-2) | §3.4; the gamepad adapter SD-S2 |
| no MCLOS (stick-to-missile) mode exists | ⛔ searched code (`search_graph` Guidance / Guided / Steer / Mclos / Saclos, 12 classes) and `docs/`: none | ⛔ searched, none found |

| # | decision | why |
|---|---|---|
| D-80 | *(refined by D-96, §3.13b)* ⭐⭐ **the round flies the DEVICE's line, not the target's.** A round launched through a device's `FireControl` carries that device in `GuidedRound` (beside `Gunner`); a `Command` round with a device flies the line **eye → `FireControl.AimPoint`** — the crosshair the trainee holds with the stick (SACLOS by hand) — instead of eye → the target's middle. Off the target ⇒ it misses; the hit is the unchanged chain | ONE guidance path (ruling 9): only the line's far point changes; an AI gunner keeps today's line |
| D-81 | ⭐ **MCLOS — the stick steers the ROUND itself** — a second kind, `GuidanceKind.Manual`: the device writes a steer command (two axes, −1…1) into `FireControl`; the round turns by command × its turn rate in the device's frame; it never looks at the target. Same field, same reader, one more branch in `GuidedRoundSystem` | the literal reading of the request (the Malyutka class); cheap once D-80's reader exists |
| D-82 | ⭐ **the device writes only itself** (`FireControl.AimPoint` / the steer command); the MUSCLE reads it — replicated, last tick's — exactly as it reads the gunner's eye today. ⛔ the device never writes the round | the parallel rule (R-4212); one writer per component |
| D-83 | ⭐ **no steering in pause**: the round is frozen (`WhenTimeAdvances`); while paused the device keeps its guidance outputs where they were — the crosshair may move on the HUD (observation), the command it publishes does not, until time advances | R-4300 / D-78: a pause must not hand the trainee a free correction |
| ~~D-84~~ → D-88 | ⛔ superseded by the user's view toggle (`2026-11-27`): the device now KNOWS its round — the muscle writes it (D-88) | — |

🔒 User, `2026-11-27`: *"Build both steering modes, crosshair first. and add to the device the toggling the view from the missile (camera bound to
the missile in flight) and back from the shooter"* ⇒ Q-14 answered (D-80 then D-81, both in SD-S4b).

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a missile in flight EXISTS on every viewer node | ✅ the muscle replicates visible rounds as lightweight entities (`EntityMaster` + `WorldPos`, `LightweightRound`; `FireProcessingSystem.cs:418, :558`); viewers dead-reckon | ✅ `DESIGN_Visual_Effects.md` §8.5 (R-271, LR-1..4 BUILT) |
| a camera can already follow an entity on every map host | ✅ `FollowCameraDriver` (`Hrot.Presentation/Map3D/FollowCameraDriver.cs`; orbit / shoulder / eyes; `Lost` when the entity ends), installed by `MapViewModeLayer.cs:102`; `CameraSuggestion` names the source (`CameraSuggestion.cs:8-12`) | `DESIGN_Unit_Camera.md` UC-2 |
| the possession camera has a chase pose | ✅ `PossessionStation.cs:1554` (`ChaseBack`, `FlyerChaseBack`) | — |
| nothing tells the station WHICH round a device launched | ⛔ the round carries only `EntityMaster` + `WorldPos`; `GuidedRound` is muscle-local (`GuidedRound.cs:12-14`) | ⛔ searched, none |

| # | decision | why |
|---|---|---|
| D-85 *(refined by D-148, §3.13f: else the device commanding it)* | ⭐⭐ **ONE resolver finds a weapon's fire control** — `FireControls.Of(weapon)` (the device in a `Station` of the weapon, or the one its controller operates): the controller reads it to fire (D-76) and the MUSCLE reads it at launch to know which device guides the round | two readers, one walk (ruling 9) |
| D-86 | *(refined by D-95, §3.13b)* ⭐ **the round carries its device**: at launch `FireProcessingSystem` stores the resolved device on the round, in `GuidedRound` (a new field — no recording compatibility is kept, R-4301); `GuidedRoundSystem`'s command branch flies eye → `FireControl.AimPoint` (D-80), the `Manual` branch turns by `FireControl.Steer` (D-81) | the muscle owns the round; the device writes only itself (D-82) |
| D-87 *(extended by D-178, §3.13g: the view rules)* | ⭐⭐ **`FireControl` grows the two guidance outputs and the view request** — `AimPoint` (D-80), `Steer` (2 axes, D-81), **`ViewFromRound`** (a byte, toggled by the device's VIEW press) — all written by the device on ITSELF, replicated | one component for what the device asks of its weapon; the toggle is device state, so it works in pause and replays |
| D-88 | ⭐⭐ **the muscle writes `GuidedFlight { Round (network id), LaunchSeq, Live }` ON THE DEVICE** at launch and clears `Live` when the round ends — the same shape as `LaserSpot` (muscle-written on the device, LS-14) | the only node that knows the round tells the device's watchers which entity to follow; replicated, so every station resolves it by network id |
| D-89 *(refined by D-109, §3.13c: the station reads `DeviceView`)* | ⭐⭐ **the station's view follows the round**: a view bound to a device whose `FireControl.ViewFromRound` is set and whose `GuidedFlight.Live` round resolves on this node puts the 3-D camera on the round — the existing `FollowCameraDriver` on the round entity, at the chase pose behind it looking along its flight (`CameraSuggestion` `Follow` / `Chase`); toggled off, or the round's end (`Lost`), gives the camera back to the shooter's view. ⛔ No new camera rig | one follow camera (ruling 9); the view stays bound to the DEVICE, so its HUD stays drawn over the missile's picture |
| D-90 | ⭐ **what the stick steers in the missile's view**: crosshair mode (D-80) — the stick still moves the SHOOTER's crosshair (the missile's view is a watch; the HUD shows the crosshair's offset); manual mode (D-81) — the stick turns the missile, the natural TV-guided picture. Both from one press handling in the device | the guidance law decides, not the camera |
| D-91 | ⭐ **pause**: the toggle works in pause (observation, R6-4) — the camera can jump to the frozen round and back; steering stays frozen (D-83) | R-4300 |

#### 3.13b SD-S4 + SD-S4b — READY-TO-BUILD: the launcher sight unit, its procedure, and the guided flight *(user, `2026-11-28`: "Lets design the missing parts first")*

⭐ What was missing: SD-S4 named *"the operator panel of a manned weapon system … the procedure"* and nothing said WHICH device, WHAT procedure,
HOW the controller fires from it, or how the muscle tells a trainee's launch from an AI's. This section closes those; it REFINES D-76, D-80 and
D-86 (marked below) and supersedes nothing else.

**INVENTORY** (`2026-11-28`): `scripts/cbm.sh search_graph name_pattern=.*(Guidance|Guided|Seeker|Mclos|Saclos|Steer|Sight|FireControl).*`
`label=Class` (12 — `GuidedRound`, `GuidedRoundSystem`, `GuidedWeaponProfile`, air-combat steer classes; no sight unit, no fire control) ·
grep `Malyutka|9M14|Sagger` (0) · grep `GuidanceKind\.` in the catalogues (TOW and Kornet `Command`, Javelin / NLAW `FireAndForget`, MANPADS /
SAM IR / radar) · the launcher types (`NedTkbCatalog.cs:519-541`: Javelin shoulder, Kornet and TOW tripods with one Gunner seat, `:355-356`).
Coverage could not be checked (no `check_index_coverage` in the CLI).

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the round's shooter at launch is the WEAPON entity for a weapon system; the round keeps it as `Gunner` | ✅ `FireProcessingSystem.cs:69, :430-440` | `DESIGN_Weapon_Systems.md` §2 (*"the Muscle aims and fires a weapon system exactly as it fires a tank's turret"*) |
| a possessed gunner fires through `OperatorControlBehavior`: a press makes a pending shot at the crosshair's unit / point | ✅ `OperatorControlBehavior.cs:280-320` (`ws.Pending`, `AimAndFireParams`) | `DESIGN_Entity_Control.md` §8g (SIGHT / LOCK) |
| an AI command round flies the launcher's sight line onto the target's middle | ✅ `GuidedRoundSystem.cs:258-272` | `DESIGN_Missiles_And_Ammo.md` §3 (M4) row `Command` |
| a fire-and-forget lock IS the mount's aim time | ✅ D-D | `DESIGN_Missiles_And_Ammo.md:295` |
| the device walk already finds an operator for a device in a WEAPON's station (host station OperatedBy a seat) | ✅ `DeviceOperators` ③ (S1b-1); the tripods have one Gunner seat and no device station today | D-67, R5-12 |
| a request seq echoed by the muscle tells THIS request's answer from a stale one | ✅ `LaserPointing.Seq` → `LaserSpot.PointingSeq` (S1c) | §2 rules learned |
| the proven solution for a manned guided launcher's fire control | — | a sight / control unit with a power-up self-test, an arm switch, a fire switch, then the operator guides for the whole flight (TOW TAS, 9S415 for the MCLOS Malyutka); fire-and-forget adds a seeker lock (Javelin CLU). ⭐ adopted: the state machine and the guidance laws; ⛔ rejected: per-switch hardware fidelity (no training need named) |

##### The classes

```mermaid
classDiagram
  class FireControl { <<NEW, unmanaged, replicated, on the device, device-written>> Ready · Target EntityRef · LaunchSeq · GuideOrigin · GuideDir · Steer2 · ViewFromRound }
  class GuidedFlight { <<NEW, unmanaged, replicated, on the device, MUSCLE-written>> LaunchSeq echoed · Round network id · Live }
  class FireControls { <<NEW static, Fdp.Toolkits Combat>> Of(world, weapon) the device in a Station of it, else none }
  class AtgmSightBehavior { <<NEW, Hrot.AI.Behaviors/Devices/AtgmSight>> procedure OFF→TEST→STANDBY→ARMED→GUIDING · one StatefulAction }
  class AtgmSightState { <<NEW UnitMemory, brain only>> Phase · TestLeft · press tracker · LastSeenFlightSeq }
  class AtgmSightHudGizmo { <<NEW, HUD family>> mockup panels 7–11 }
  class OperatorControlBehavior { <<existing, grows>> a mount with a fire-control device: the device's LaunchSeq fires it, the man's trigger does not }
  class AimAndFireParams { <<existing>> Target · Point }
  class FireProcessingSystem { <<existing, grows>> at launch: FireControls.Of(weapon) and LaunchSeq moved past GuidedFlight.LaunchSeq ⇒ the round is the device's }
  class GuidedRound { <<existing, grows R-4301>> + Device Entity }
  class GuidedRoundSystem { <<existing, grows>> Command with a device: the device's guide line · Manual: turn by Steer }
  class GuidedFlightSystem { <<NEW, muscle, EveryFrame>> Live = 0 when the round is gone }
  class GuidanceKind { <<existing enum, grows>> + Manual }
  class DeviceOperators { <<existing>> ③ host station operated by a seat }
  class PossessionStation { <<existing, grows>> the view follows GuidedFlight.Round while ViewFromRound }
  class FollowCameraDriver { <<existing>> chase pose, Lost }
  AtgmSightBehavior --> AtgmSightState : self
  AtgmSightBehavior --> FireControl : self only
  AtgmSightBehavior ..> GuidedFlight : reads (its own entity)
  AtgmSightBehavior ..> DeviceOperators : operated by the gunner seat
  OperatorControlBehavior ..> FireControls : finds the device
  OperatorControlBehavior ..> FireControl : reads, tick-start view
  OperatorControlBehavior --> AimAndFireParams : writes its own
  FireProcessingSystem ..> FireControls
  FireProcessingSystem --> GuidedRound : Device
  FireProcessingSystem --> GuidedFlight : LaunchSeq · Round · Live=1
  GuidedRoundSystem ..> FireControl : GuideOrigin/Dir · Steer (replicated, last tick)
  GuidedRoundSystem ..> GuidanceKind
  GuidedFlightSystem --> GuidedFlight : Live=0
  PossessionStation ..> GuidedFlight : the round to follow
  PossessionStation ..> FireControl : ViewFromRound
  PossessionStation --> FollowCameraDriver : on the round
  AtgmSightHudGizmo ..> AtgmSightState
  AtgmSightHudGizmo ..> GuidedFlight
```

*What the picture shows that prose hid: the device writes ONE component (`FireControl`) and the muscle ONE (`GuidedFlight`), both on the device —
every other arrow is a READ. The man's brain fires, the muscle flies, the station films; nobody writes another entity. The seq echo
(`LaunchSeq` → `GuidedFlight.LaunchSeq`) is what makes a launch "the device's" — an AI shot from the same weapon moves no seq and flies today's
line.*

##### The sequence — POWER, ARM, FIRE, steer, VIEW

```mermaid
sequenceDiagram
  participant K as keys / stick (station)
  participant T as DeviceTickSystem → AtgmSightBehavior (device)
  participant B as OperatorControlBehavior (the possessed gunner's brain)
  participant M as FireProcessingSystem + GuidedRoundSystem (muscle)
  participant C as PossessionStation view (station)
  K->>T: POWER (frames carry the press)
  T->>T: OFF → TEST (TestSeconds of SIM time, frozen in pause) → STANDBY
  K->>T: ARM
  T->>T: STANDBY → ARMED · FireControl.Ready = loaded and deployed and not paused
  K->>T: FIRE (refused in pause, D-78)
  T->>T: FireControl.LaunchSeq + 1 · phase GUIDING
  B->>B: reads FireControl (tick-start view): LaunchSeq moved past his last and Ready ⇒ a pending shot along GuideDir (Target if set)
  B->>M: AimAndFireParams → weapon task (existing path)
  M->>M: launch: FireControls.Of(weapon) = the sight · its LaunchSeq > GuidedFlight.LaunchSeq ⇒ GuidedRound.Device = sight · GuidedFlight {seq, round, Live=1}
  loop every advancing tick
    T->>T: GuideOrigin/Dir from its world pose (the look + stick) · Steer from the stick (live frames only, D-83)
    M->>M: Command: fly eye→ the guide line · Manual: turn by Steer × turn rate
  end
  K->>T: VIEW
  T->>T: ViewFromRound = 1 (works in pause, D-91)
  C->>C: FireControl.ViewFromRound and GuidedFlight.Live ⇒ FollowCameraDriver on the round (chase)
  M->>M: the round hits or ends ⇒ GuidedFlightSystem Live = 0
  C->>C: Lost ⇒ the camera back on the shooter
  T->>T: Live = 0 ⇒ ARMED (a missile left) or STANDBY "NO MISSILE"
```

*What the picture shows that prose hid: the press reaches the weapon only through STATE the brain reads at its own tick (D-77) — a one-tick hop,
no event; and the station never asks anyone for the round — the muscle's `GuidedFlight` already names it.*

##### Decisions

| # | decision | why |
|---|---|---|
| D-92 *(refined by D-172, §3.13g: one unit behaviour, this is its mounted profile)* | ⭐⭐ **SD-S4's device is a LAUNCHER SIGHT UNIT — `AtgmSight`, one behaviour for every command-guided launcher**, mounted in a device `Station` of the weapon operated by its Gunner seat (D-67; the walk's ③). Its type data (`DeviceDefDto`): channels `POWER · ARM · FIRE · VIEW`, `TestSeconds`, its magnification | one procedure covers the TOW, the Kornet and the MCLOS launcher; the guidance law is the MISSILE's (`GuidanceKind`), not a sight setting |
| D-93 | ⭐⭐ **the procedure** — `OFF →(POWER) TEST (TestSeconds of sim time) → STANDBY →(ARM) ARMED →(FIRE) GUIDING → (the flight ends) ARMED, or STANDBY "NO MISSILE"`; POWER from any phase → OFF (a missile in flight flies on unguided — `Phase = Lost`). `Ready = ARMED ∧ a round in the weapon ∧ the weapon deployed ∧ not paused`; ⭐ ARM itself needs a round (D-112). In pause POWER / ARM / VIEW act, FIRE is refused (D-78) and the test timer stands still | the proven sight-unit cycle (TAS / 9S415), reduced to what a trainee practises |
| D-94 | ⭐⭐ **the controller fires from the device** — in `OperatorControlBehavior`, a mount whose weapon has a fire-control device (`FireControls.Of`) fires ONLY when the device's `LaunchSeq` passes the last he saw and `Ready` holds; the man's own trigger does nothing on that mount. The shot is the existing pending shot: `Target` = `FireControl.Target` if set, else a point along `GuideDir`. ⛔ An AI controller ignores the device (D-79) | one firing path (`AimAndFireParams`), one reader; refines D-76 |
| D-95 | ⭐⭐ **the launch is the device's by SEQ ECHO** — at launch the muscle resolves `FireControls.Of(weapon)`; when its `FireControl.LaunchSeq` is past its own `GuidedFlight.LaunchSeq`, the round is the device's: `GuidedRound.Device = it`, and `GuidedFlight { LaunchSeq = it, Round, Live = 1 }`. Otherwise (an AI shot) the round has no device and flies today's line | refines D-86: no wire change to the weapon task, the `LaserPointing.Seq` pattern |
| D-96 | ⭐⭐ **the guide line is the device's own, written on live frames only** — `FireControl.GuideOrigin / GuideDir` = the device's world pose (`DevicePoses.TryWorld`, the look the station sends + the stick's rate), `Steer` = the stick (axes 0, 1); written only when time advances, so a pause freezes the command (D-83) while the HUD's crosshair still follows the look | refines D-80 (the line, not an `AimPoint`); the muscle reads replicated device state (D-82) |
| D-97 | ⭐ **`GuidanceKind.Manual` (MCLOS)** — the round turns at `Steer × its turn rate` in the line-of-sight frame from the launcher; it never looks at the target. A new munition **9M14 Malyutka** (`Manual`, ~115 m/s, ~26 s) and launcher **Malyutka (suitcase)** with an `AtgmSight` station whose type is the 9S415 control box (`TestSeconds` 0 — a box with a joystick) | the literal stick-steered round (D-81) needs a missile that has one |
| D-98 | ⭐ **trainee variants, not changed AI types** — `TOW (tripod, sight unit)` and `Malyutka (suitcase)` are NEW types with the device station (`StartWith` the sight); the existing TOW / Kornet tripods are untouched | the observer-HMMWV precedent (S1e-1): no other scenario's golden moves |
| D-99 | ⭐ **`GuidedFlightSystem`** (muscle, `EveryFrame`, off under `ReplayState`) clears `Live` when the round is gone; the sight reads `Live` to leave GUIDING | one writer of `GuidedFlight` (the muscle) |
| D-100 | ⭐ **mockups before the build** (R-4143): panels 7 OFF / TEST · 8 ARMED on a tank · 9 GUIDING (crosshair, "IN FLIGHT", time of flight, missiles left) · 10 the missile's view (the same HUD over the chase picture, `VIEW ▸ MISSILE`) · 11 the MCLOS box (the stick's deflection shown) — ✅ drawn `2026-11-28` (§ Mockups below) | R-4138 fidelity |
| D-101 *(pulled in by D-174, §3.13g: the shared lock tracker)* | ⭐ **not now**: the Javelin CLU (a seeker lock device — `FireControl.Target` from its lock) — the same `FireControl`, a second behaviour; a line in SD-S8 | no training need named yet |
| D-112 | ⭐⭐ **ARM needs a round** — 🔒 user, `2026-11-28`: *"ARM should not work with empty launcher"*. While the weapon holds no round the unit is in STANDBY and a press of ARM is **refused** — the chip greyed, nothing remembered or queued (in pause too). The phase follows the weapon's round count, not only the flight's end: a flight that ends with the launcher empty lands in STANDBY "NO MISSILE" (D-93), a round taken out while ARMED drops the unit there too, and once a round is loaded ARM acts again. Mockup panel 7d | one fact, two readers: `FireControl.Ready` and ARM's gate both read `a round in the weapon` (D-93), so the unit cannot say READY with nothing to fire; a real arm switch arms a loaded launcher |

##### Mockups — the launcher sight unit's HUD (panels 7–11)

🖼 **[`mockups/devices-hud-sight.svg`](mockups/devices-hud-sight.svg)** *(generated by `scripts/gen-devices-sight-mockup.py`; R-4138 / R-4143 — SD-S4 builds `AtgmSightHudGizmo` to it and renders each panel's frame to check fidelity)*. ⛔ Scope (R-4151): it specifies ONLY what the sight unit's projector draws in a view bound to it; the compass and the unit lines are context, dashed and tagged *unchanged*; the 3-D scene, the missile's flare and the round in the chase picture are world effects, illustrative. ⚠ Every position is a proposal — the design names what the HUD shows, not where. One colour per procedure phase (OFF grey · TEST amber · STANDBY blue · ARMED green · GUIDING red) is carried by the phase chip alone.

| panel | specifies | context (unchanged) | chosen where the design is silent |
|---|---|---|---|
| 7a OFF | the dimmed optic · the name · the OFF chip · MISSILES · "press POWER to switch on" · only POWER pressable (ARM / FIRE / VIEW greyed) · READY off | compass · unit lines · scene | dim, not black; the hint line's words |
| 7b TEST | the TEST chip · SELF-TEST with a progress bar and the seconds left · POWER set · ARM / FIRE / VIEW refused until the test ends | as above | the bar and the countdown |
| 7c STANDBY | the STANDBY chip (blue) · the live optic with the reticle · MISSILES · "ARM TO FIRE" · POWER set · ARM pressable · FIRE / VIEW refused · READY off. Reached after the self-test, or by POWER on the Malyutka's box (`TestSeconds` 0) | as above | the message and its hint line |
| 7d STANDBY, NO MISSILE | the STANDBY chip · MISSILES 0 and "NO MISSILE" in amber · ARM / FIRE / VIEW refused · READY off — what the unit drops to when a flight ends and the weapon holds no round (D-93); ARM is refused while the weapon is empty (D-112). Judged by `dv-sight-procedure` (after its flight) and `dv-sight-empty` | as above | the amber and the message's words |
| 8 ARMED | the ARMED chip · the READY lamp (`FireControl.Ready`: armed, a round in the weapon, deployed, not paused) · the mil reticle (10×) · MISSILES · "MISSILE 1 READY" · FIRE pressable; in pause the lamp is off and FIRE greyed (D-78) | as above | the layout follows the rangefinder's (panel 2) so the two units read alike |
| 9 GUIDING | the GUIDING chip · the gold reticle (the line the round flies, D-96) · "IN FLIGHT  T+ 6.4 s" · MISSILES 0 · READY off · FIRE refused · VIEW pressable | as above · the flare and its trail (the round) | the gold reticle, the counter and the hint line |
| 10 the missile's view | the same HUD over the chase picture · `VIEW ▸ MISSILE` (rocket glyph) · the AIM ring: the shooter's crosshair relative to the round's heading, its offset in degrees · VIEW set | the unit lines · the picture and the round | the optic mask, the reticle and the compass strip are not drawn while the camera rides the round; the ring and its degrees line |
| 11 the 9K11 box, MCLOS flight | *(reworked `2026-11-28` for D-155 / D-154)* the 9S415 as a CONTROL UNIT: its name · GUIDING · the launcher lamps (1 in flight and selected, 2 and 3 loaded, 4 not connected) · the STICK gauge (axes 0 / 1) and the same numbers on the message line · the reticle is the boresight, no crosshair to hold · the MODE switch GREYED on SINGLE (a launcher offers SINGLE only, D-157) · the six chips POWER / SELECT / ARM / FIRE / ZOOM / VIEW, SELECT refused while a round flies. The box ARMED and selecting is panel 22 | compass · unit lines · scene · the flare | the gauge's and the lamp strip's place and look; the narrower field (8×) |

⭐ **Every chip on this sheet is a `HudPanel` button with its hotkey badge** (D-122 / D-124 / D-128 — redrawn `2026-11-28`): POWER P · SELECT S · ARM A · FIRE F · ZOOM Z · VIEW V are proposals (the type names its keys). The hover frame and the cursor are the virtual adapter's (panels 16–19).

##### Scenarios (R-4277) — replace §5a's S4 / S4b rows

| scenario | What | expect rows |
|---|---|---|
| `dv-sight-procedure` (S4) | a trainee at the TOW (sight unit), the launcher authored with ONE round, presses FIRE before POWER, then POWER, ARM before the test ends, ARM, FIRE; a second FIRE in pause; once the flight has ended he presses ARM and FIRE again | `memory` Phase follows OFF → TEST → STANDBY → ARMED → GUIDING → STANDBY · ⛔ `never` a launch before ARMED · ⛔ `never` a launch during the pause · `shot` by the launcher once, still once at the end · `hud` shows TEST, ARMED, IN FLIGHT, NO MISSILE in turn · ⛔ `never` Phase ARMED after the flight has ended (ARM refused on the emptied launcher, D-112) |
| `dv-sight-empty` (S4) | the same unit and presses, the launcher authored EMPTY: POWER, the test ends, ARM, FIRE, ARM again, ARM in pause; the twin of `dv-sight-procedure` (same script, a round loaded there) | `memory` Phase reaches STANDBY and stays · ⛔ `never` Phase ARMED, ⛔ `never` Phase GUIDING · ⛔ `never` a launch, `shot` none · `hud` shows NO MISSILE from the test's end, ⛔ `never` shows ARMED or READY · the ARM press in pause changes nothing and is not carried to the first live frame (D-112: refused, never queued) |
| `dv-steer-in-flight` (S4b) | as §5a, the TOW (sight unit), a crossing tank, the scripted look tracks it | `hit` on the tank · ⛔ `never` a hit on the decoy truck on the launch-time line |
| `dv-steer-unsteered` (S4b) | the same, the look held still | ⛔ `never` a hit on the tank |
| `dv-steer-manual` (S4b) | the Malyutka, scripted stick deflections | `hit` on the tank; the unsteered twin misses |
| `dv-steer-paused` (S4b) | pause 60 frames mid-flight, stick swung hard | the round's position unchanged through the pause · after resume no step to the swung line (its turn is the missile's limit from the pre-pause command) |
| `dv-steer-view-toggle` (S4b) | VIEW in flight, steer from the missile's view, VIEW back; a second flight ends while viewing | the station camera suggestion `Follow` bound to the round, then the shooter · after the round's end, the shooter · the round still hits · with the launcher authored with TWO rounds: after the second flight has ended and the camera is back on the shooter, the sight's `hud` shows NO MISSILE (D-112) |
| `dv-ai-tow-unchanged` (S4) | an AI TOW tripod (no sight unit) engages the tank | `hit` as today — the AI line is untouched (D-95) |

##### Slices

**SD-S4** = `FireControl`, `FireControls.Of`, `GuidedFlight` + `GuidedFlightSystem`, `AtgmSight` (behaviour, state, HUD to panels 7–9), D-94 in
`OperatorControlBehavior`, D-95 at launch, D-112 (ARM needs a round), the `TOW (tripod, sight unit)` type; `dv-sight-procedure`, `dv-sight-empty`, `dv-ai-tow-unchanged`, and
`dv-steer-in-flight` (the Command branch with the device's line, D-80/D-96). **SD-S4b** = `GuidanceKind.Manual` + the Malyutka missile and
launcher (D-97), the missile's view (D-87–D-91, panel 10, the MCLOS HUD panel 11), the other four `dv-steer-*`.

##### SD-S4 AS BUILT (`2026-11-28`, branch devices-launch-control) - the sight unit: backend AND its HUD (panels 7-10); NOT yet: S4b, S4c, S4d

**Built.** `FireControl` (id 289) with the WHOLE layout of D-151 / D-157 / D-173 - D-181 declared (S4 writes Ready, LaunchSeq, GuideOrigin / GuideDir, ViewFromRound; the
rest is written by S4b / S4c / S4d) and `GuidedFlight` (id 459, muscle-written on the device, `Round` as `DeviceView.Entity`: this node's handle, SD-C re-keys); `FireControls.Of`
(a device in a station of the weapon, else `ControlledBy`, D-148 - the one resolver) and `FireControls.ClaimLaunch` (D-95, the seq echo); `GuidedFlightSystem` (D-99, CombatModule
PostSimulation, after the systems that end a round); `GuidedRound.Device`; `GuidedRoundSystem` flies a Command round with a device along the device's sight line, lost (NO LOCK,
`GuidedFlight.State`) when the device is off or the line to the ROUND is blocked (D-96 / D-177); `OperatorControlBehavior` fires a weapon that has a device from its `LaunchSeq`
only (D-94); the behaviour `FireControlUnit` (`BehaviorNames.DeviceFireControlUnit`, `Hrot.AI.Behaviors/Devices/FireControlUnit/`, procedure D-93, ARM needs a round D-112, VIEW
rules D-178 (1) and (2)); `DeviceDefDto.FireControl` / `TestSeconds`; TKB 644 `Launcher sight unit` (POWER P, ARM A, FIRE F, VIEW V - proposals; 10x; a 3 s self-test) and TKB 619
`TOW (tripod, sight unit)` (Gunner 0, loader 1, device station 2 operated by seat 0; the AI TOW 607 is untouched).
**Judged.** Rails: `FireControlUnitTests` (8, Hrot.SimHost.Tests - also under `HROT_PARALLEL_SIM` + `HROT_READ_CHECK` + `HROT_WORLD_GUARD`, 0 B per tick), `FireControlRoundTests` (4,
Fdp.Toolkits.Tests); scenarios `dv-sight-procedure` and `dv-sight-empty` (generated by `scripts/gen-devices-scenarios.py`): the trainee's FIRE before POWER, ARM during the test, FIRE in a pause are
refused and never remembered, FIRE launches, the TOW hits the man held under the crosshair, the emptied launcher stays in STANDBY; `dv-sight-empty`: an empty launcher never arms (also in a pause), never READY / GUIDING, no shot.
**Deviations, argued.**
1. **`Ready` is published as 1 on the launch tick.** D-94 wants the controller to fire on LaunchSeq moved AND Ready, but D-93 makes Ready false in GUIDING and the unit is GUIDING
   the tick it bumps the seq - the first scenario run never fired. The device publishes Ready = 1 on that one tick (`FireControl.Ready`), its HUD lamp (`FireControlUnitState.Ready`)
   is already off.
2. **Ready also needs the weapon not to be reloading** (D-93 says round + deployed + live). A FIRE during a reload would be dropped by the weapon (`CanFireNow`) and leave the unit
   GUIDING until the launch grace ran out; the lamp now says why not.
3. **A weapon fired by a device is fired by a controller with NO body frame** (`OperatorControlBehavior.DeviceFiredMountOf`): the scripted trainee sends device input only, so the
   controller found no `OperatorInput` and never fired. Without a frame it still runs the first weapon it controls that has a fire control; a station that sends frames is unchanged.
4. **The shot is a POINT 400 m along the sight line** (`DeviceAimRangeM`), not a target: the round flies the line itself (D-96), the point only lays the turret and keeps
   `LineOfFire.MuzzleMasked` from refusing a point behind a distant ridge. A point shot has no `Target` in the shot log, so a `shot ... at` row cannot judge a device launch -
   the scenario judges the target's health.
5. **A launch the weapon never takes is given up after 10 s of sim time** (`LaunchGraceSeconds`): the unit returns to ARMED / STANDBY, never GUIDING for ever.
6. **The unit mirrors its type's constants** (`TestSeconds`, `Magnification`) as the other devices do; `FireControlUnitTests` pins them to TKB 644.
**Found on the way.** On this branch `DeviceLinks` (318) and `DeviceInbox` (319) collided with `Minefield` / `MinefieldStrikes` - every world threw "Component ID collision" and
the drone-station rails failed with it; moved to 235 / 236 exactly as `origin/coordinator` took them (that merge conflicts with this branch in six files - done by whoever merges).
**The HUD (FireControlUnitHudGizmo, Hrot.AI.Behaviors/Devices/FireControlUnit/, built to mockup panels 7a-7d, 8, 9, 10).** One stateless projector on the brain as every device HUD (keyed by DeviceHuds.IsVisible, drawn only by the view bound to the unit): the round eyepiece (outside darkened, the whole field dimmed 0.55 OFF / 0.35 TEST), the mil reticle true to the optic's field (white; gold while the round flies), the name, the phase chip (OFF grey, TEST amber, STANDBY blue, ARMED green, GUIDING red), MISSILES n (amber at 0), the READY lamp, the one message line (SIGHT OFF, SELF-TEST with its bar and the seconds left, ARM TO FIRE, NO MISSILE, MISSILE 1 READY, IN FLIGHT T+ n.n s) and the chips POWER / ARM / FIRE / VIEW as HudPanel buttons (lit = set, greyed = refused now). In the MISSILE view (VIEW pressed in flight) it drops the optic and the reticle and draws the AIM ring, the sight line's offset from the round's heading, with its degrees. The numbers are the mockup's own (a 460 x 259 frame x K = 1280 / 460), read from FireControlUnitState, GuidedFlight / FireControl and the sim time, 0 B per frame, invariant under cs-CZ.
**Judged.** FireControlUnitHudGizmoTests (13, Hrot.Player.Tests): the rule, nothing for an un-operated device / another type, one test per mockup panel (texts, colours, anchors, chip states), the chips' places and hotkeys, 0 B, cs-CZ; and the machine-judged hud rows of dv-sight-procedure / dv-sight-empty in the real editor run. A review aid renders the real primitives beside the mockup: `HROT_HUD_DUMP=<dir>` + the dump test, then `python scripts/render-hud-dump.py <dir>` (a PNG per panel and a contact sheet; the first look found the AIM ring on the wrong side - fixed and pinned).
**HUD deviations, argued.** (a) Texts that did not fit the 32-character text primitive were shortened: `FIRE is refused until armed` (mockup: tested - FIRE is refused until armed), `hold crosshair on the target`. (b) The mockup chips are 18 px high; the one HudPanel look is 20 px (as the other devices), so they are 2 px taller. (c) Armed but not ready, the mockup draws nothing: the message says why - RELOADING, NOT DEPLOYED or PAUSED (and LAUNCHING when the weapon has not yet taken the shot). (d) The AIM ring is a solid ring (no dashes) and is scaled by an assumed 60 degree chase field (ChaseFovDegrees; the mockup exaggerates the offset). (e) While the round's picture is shown the unit publishes no optic field (DevicePose.FovDegrees 0), else the chase camera would be zoomed 10x. (f) The mockup's compass, unit lines and the VIEW label are the station's, not drawn here. (g) **Not run here:** a real-frame rail (like DesignatorHudFrameRail) - it skips without a display; the primitives were rendered and compared with the mockup by the review aid instead.
**Completed in SD-S4b below:** `dv-ai-tow-unchanged`, `dv-steer-in-flight`.

##### SD-S4b AS BUILT (`2026-11-29`, branch devices-launch-control) - steer the round in flight (CLOS + MCLOS) and the missile's view

**Built.**
1. **Crosshair steering (`D-80`, `D-96`).** In `GuidedRoundSystem`, the device `Command` branch computes three-point CLOS angular-rate feedforward (`GuidedRound.PrevSight` / `SightRate`, `[DataPolicy(NoScenario)]`, smoothed with `CommandSightRateLagS = 0.1 s` and clamped to `TurnRateOf`) alongside the lateral lookahead onto `FireControl.GuideOrigin / GuideDir`, eliminating the steady-state crossing lag `v_target * CommandLookaheadSeconds` (~5 m at 10 m/s) while keeping a stationary sight line bit-identical and never reading `GuidedRound.Target`.
2. **Stick-to-missile MCLOS steering (`D-81`, `D-83`, `D-97`, `D-155`).** `GuidanceKind.Manual = 5` (`MissileDto`); `FireControls.ClaimLaunch` stamps `GuidedFlightState.Stick`, and `FireControls.TrySteer` reports false when both `GuideDir` and `LayDir` are zero so switching the box `OFF` mid-flight drops a `Manual` missile to `GuidedPhase.Lost` / `GuidedFlightState.NoLock` (`D-93`). `GuidedRoundSystem`'s `Manual` branch never reads `Target`, turns the round's velocity by `(Steer0, Steer1) * TurnRateDegPerSec * dt` (+X right = clockwise, +Y up = +el) and reports `NoteAim` back to `GuidedFlight`. TKB: munition **6073** `9M14 Malyutka` (`Manual`, 115 m/s, 26 s, min 100 m, pen 400, dmg 1000; `MunitionTkbCatalog.IsBuiltIn` upper bound raised to `TkbMalyutkaMissile`), weapon **621** `Malyutka (suitcase)` (`NeedsOperator = false` per D-155, 1 round of 6073, pintle), device **646** `9S415 control box` (`TestSeconds = 0`, 8x, buttons `POWER / ARM / FIRE / VIEW`, axes `YAW / PITCH`). `FireControlUnitBehavior` resolves `ControlledBy.SlotOf(self, 0)` before `IsEmbarkedTag.VehicleEntity`, caches per-type `TestSeconds` and `OpticFov`, mirrors `Stick0 / Stick1` to `FireControlUnitState` every frame (so the HUD observes the stick in pause) while writing `FireControl.Steer0 / Steer1` on live frames only (`0` when `Off`, frozen in pause, `D-83`). `FireControlUnitHudGizmo` draws panel 11's `STICK` gauge and `"turn  X +0.35 - Y +0.20"` readout (0 B steady, `InvariantCulture`).
3. **Missile chase view (`D-87..D-91`, `D-109`, `D-178`).** `VIEW` toggles `FireControl.ViewFromRound` and `DeviceView { Entity = round, Mode = Chase }` while `flightLive` holds (including in pause, `D-91`), and clears both automatically when `GuidedFlight.Live` drops to 0. `FollowCameraDriver.ChaseFlight` centres the chase pivot on the projectile and aligns yaw/pitch along `ReplicatedMotion.Of` velocity each frame (including `dt = 0` in pause, since projectiles keep `SimTransform.Rotation == Identity`). `PossessionStation.SourceLook` reports `"MISSILE"` with `HudText.Rocket` (`0xf135`) while chasing, `"9S415"` for 646, `"RWS CONSOLE"` for `ControlUnit`, and `"ATGM SIGHT"` for 644.

**Judged.** Unit rails: `FireControlRoundTests` (+2: rotating sight line hits crossing tank with zero lag; `Manual` turns at `Steer * TurnRate`, ignores `Target`, goes `Lost` / `NoLock` when `Off`), `FireControlUnitTests` (+1: TKB 6073/621/646 pin, `TestSeconds == 0`, stick frozen in pause while `VIEW` toggles `Chase` in pause, 0 B steady), `PossessionStationTests.DeviceView` (+1: `ChaseFlight` follows north->west missile velocity, works at `dt = 0`, `SourceLook` `MISSILE` -> `ATGM SIGHT`, `CameraSuggestion` `Follow` -> `Operator`), `FireControlUnitHudGizmoTests` (+1: panel 11 `9S415 CONTROL BOX` + `STICK` + signed hundredths under `cs-CZ`, 0 B steady). Scenarios (`scripts/gen-devices-scenarios.py`): `dv-steer-in-flight` (`PROBE` rows removed, crossing T-72 hit, launch-line decoy untouched), `dv-steer-unsteered` (held look misses), `dv-ai-tow-unchanged` (AI TOW 607 hits crossing tank with `GuidedFlight.LaunchSeq == 0`), `dv-steer-manual` (unsteered Shot 1 hits boresight decoy and spares off-axis tank; stick-steered Shot 2 draws `STICK` + numbers, hits tank, lands in `STANDBY`), `dv-steer-paused` (60-frame pause mid-turn: HUD sees swung stick, `FireControl` frozen, swung decoy untouched, resumes into tank), `dv-steer-view-toggle` (two rounds: `VIEW` refused early, `Chase` + `AIM` in flight, pause off/on toggle, steering from missile view hits tank, flight 2 left on `Chase` returns automatically to `Eyes` + `STANDBY` + `NO MISSILE`).

**Deviations, argued.**
1. **`GuidedFlight` lives on the weapon, not the device (`53543aa67`).** D-88 first placed `GuidedFlight` on the device; a weapon system is a Muscle-group entity whereas a device is Brain-owned, so `GuidedFlight` sits on the weapon where the muscle owns and replicates it.
2. **Three-point CLOS `SightRate` feedforward in `Command` guidance.** Pure static-ray lookahead lags a crossing target by `v_target * CommandLookaheadSeconds` (~5 m at 10 m/s, why `dv-steer-in-flight` previously missed behind the tank's tail); estimating `SightRate` from `GuideDir` alone keeps the round target-blind (`D-80`) and hits cleanly.
3. **`Malyutka (suitcase)` (621) is uncrewed (`NeedsOperator = false`), commanded by a carried `9S415 control box` (646) via `ControlledEntities` + `RemoteOperated`.** D-97 sketched the box in a launcher station; D-155 later made the 9K11 box separate from its uncrewed suitcase launchers. Building 621 uncrewed now matches the real 9M14 cable separation and lets the multi-launcher 9K11 console slice reuse 621 directly; the multi-launcher `ControlUnit` profile (`SELECT` + panel 22 launcher-lamp strip) remains in that next slice.
4. **Headless `dv-steer-view-toggle` judges `DeviceView` and HUD; `PossessionStationTests` pins `CameraSuggestion`.** Headless editor verification runs no `MapViewModeLayer` (the `dv-drone-camera` precedent), so `CameraSuggestion` (`Follow` -> `Operator`) and `MapCamera3D` chase alignment are pinned in `PossessionStationTests.DeviceView`.

#### 3.13c SD-S2 — READY-TO-BUILD (mockups pending): the gamepad and the drone ground station *(user, `2026-11-28`: "yes, design the gamepad and drone slice next")*

**INVENTORY** (`2026-11-28`): `search_graph name_pattern=.*(Drone|Uav|Gamepad|Joystick|Battery|Signal|GroundStation).*` `label=Class` (45 — drone:
`DroneImpactSystem`, `DroneJamming`, `DroneOperatorBehavior`, `DroneReconBehavior`, `DroneTeamBehavior`, `DroneTargets`; no gamepad, no battery
component, no link) · grep `IsGamepadAvailable|GetGamepadAxisMovement|Gamepad` over `*.cs` (0 callers — FontAwesome icon names only) · grep
`IInputProvider` (1 production implementation, `RaylibInputProvider`, 7 test fakes) · grep `EnduranceSeconds` (a `FlightParamsDto` field, read as a
TIMER by `DroneReconBehavior.cs:77` and `AirAttackBehaviors.cs:696`). Coverage could not be checked (no `check_index_coverage` in the CLI).

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| held inputs are keymap rows READ each frame — `Hold` and `Axis` (a key adds its `Scale`, a mouse value is multiplied by it) | ✅ `Keymap.cs:27-41`, `KeymapReader.cs:65-70, :131, :197` (`EditorKey.MouseWheel / MouseDeltaX …` are VALUE sources) | ✅ `DESIGN_Input_And_Commands.md` §6g (K4), Q4 |
| the input seam is `IInputProvider` — keys, mouse; no gamepad | ✅ `IInputProvider.cs`; `RaylibInputProvider.cs` | D-38 / SD-5 (*"gamepad (SD-S2 — Raylib-cs 7.0.2 exposes it, HROT calls none yet)"*) |
| a drone is already flown by hand: possession → `OperatorControl` → `ManualDrive` (+ a vertical axis) → the muscle's `RotorcraftModel` | ✅ `DESIGN_Motion_Domains.md` row "commands Brain → Muscle" (`ManualDrive.cs`) | ✅ `DESIGN_FPV_Drone.md` related (*"autonomous AND manual (FPS possession)"*) |
| a drone's BATTERY is no state — each AI behaviour times its own endurance from its start | ✅ `DroneReconBehavior.cs:22, :77` (`StartedAt`), `AirAttackBehaviors.cs:696` | ⛔ `DESIGN_FPV_Drone.md` §5c *"its battery's end … ⇒ down where it is"* — a behaviour rule, no component |
| jamming is a frame-built index any brain may READ in the parallel phase | ✅ `DroneJamming.Jammed` (`DroneJamming.cs`, `BrainPhase.PrepareToolkitFrame`) | ✅ `DESIGN_FPV_Drone.md` §5a |
| a device that drives ANOTHER entity writes a control component on itself; that entity's own brain reads it | ✅ the pattern of §3.13 / §3.13b (`FireControl` ← the weapon's controller) | ✅ D-76, D-77 |
| the proven solution for a ground control station (GCS) | — | a GCS sends stick and MODE commands (manual, take-off, hover, land, return-home) over a radio link; the airframe flies its own autopilot modes and enters a FAILSAFE on link loss (hover, then return-home or land); the operator sees the camera, battery, link quality, altitude, distance home on an OSD. ⭐ adopted: the mode set, the failsafe, the OSD content; ⛔ rejected: radio propagation physics (no training need named — range and jamming only) |

##### The classes

```mermaid
classDiagram
  class IInputProvider { <<existing, grows>> + GamepadAvailable · GamepadAxis(i) · GamepadButtonDown(b) — default no pad }
  class RaylibInputProvider { <<existing, grows>> pad 0 via Raylib }
  class EditorKey { <<existing enum, grows>> + PadLeftX · PadLeftY · PadRightX · PadRightY · PadTriggerL · PadTriggerR · PadA … PadDpad* }
  class KeymapReader { <<existing, grows>> pad values as value sources · ONE deadzone }
  class DeviceKeys { <<NEW rows, device scope>> pad sticks → DeviceControl.Axes 0-3 · face buttons → channels 0-5 }
  class FpsKeys { <<existing rows, grow>> pad left stick move · right stick look · triggers aim / fire }
  class RemoteControl { <<BUILT S2c, unmanaged, on the GCS device, device-written>> Mode · Forward · Lateral · Yaw · Vertical · CameraPitch · Seq }
  class ControlledEntities { <<BUILT S2c, D-147, on the device, authored>> Entity0-3 EntityLink — slot 0 the drone }
  class RemoteControls { <<AS BUILT: ControlledBy, serial pre-pass index>> Of(drone) → its station }
  class DroneLink { <<BUILT S2c, unmanaged, on the drone, drone-written>> Quality · Jammed · Lost · Phase · AckSeq (telemetry) }
  class DroneBattery { <<NEW, unmanaged, replicated, recorded, on the drone>> Remaining01 }
  class DroneBatterySystem { <<NEW, brain, WhenTimeAdvances>> drains an airborne drone by dt ÷ EnduranceSeconds }
  class RemotePilotBehavior { <<BUILT S2c, the drone's brain>> link ok: the mode (Manual sticks → ManualDrive, TakeOff, Hover, Land, ReturnHome) · link lost: FAILSAFE · battery out: down where it is }
  class ManualFlight { <<BUILT S2c, shared>> FromAxes(forward, lateral, yaw, vertical) → ManualDrive · Heading(heading, side) — OperatorControl, the station and RemotePilot }
  class DroneStationBehavior { <<BUILT S2c device TKB 642, Hrot.AI.Behaviors/Devices/DroneStation>> POWER · ARM · TAKEOFF · LAND · RTH · CAM UP/DOWN · 4 axes }
  class DroneStationHudGizmo { <<NEW, HUD family>> the OSD — panels 12-15 }
  class DeviceView { <<BUILT S2c, unmanaged, on the device, device-written>> Entity (local handle — SD-C re-keys) · Mode Eyes or Chase · Pitch }
  class PossessionStation { <<existing, grows>> a view bound to a device with DeviceView.Entity follows it }
  KeymapReader ..> IInputProvider
  DeviceKeys ..> KeymapReader
  DroneStationBehavior --> RemoteControl : self only
  DroneStationBehavior --> DeviceView : self only — the drone, Eyes, the gimbal
  DroneStationBehavior ..> DroneLink : reads (OSD state)
  RemoteControls ..> ControlledEntities : built in the serial pre-pass
  RemotePilotBehavior ..> RemoteControls : who controls me
  RemotePilotBehavior ..> RemoteControl : reads, tick-start view
  RemotePilotBehavior --> DroneLink : self only
  RemotePilotBehavior ..> DroneBattery : reads
  RemotePilotBehavior ..> ManualFlight
  DroneBatterySystem --> DroneBattery
  DroneStationHudGizmo ..> DroneLink
  DroneStationHudGizmo ..> DroneBattery
  PossessionStation ..> DeviceView
```

*What the picture shows that prose hid: the GCS writes two components on ITSELF (the command and the view); the drone writes its own link; the battery has
ONE writer. The pairing lives once, on the device (`RemoteControl.Vehicle`), and the drone finds its controller through an index built in the serial
pre-pass — never a write across entities. The same `DeviceView` serves the missile's view (§3.13b) and the drone's camera.*

##### The sequence — take off, fly, lose the link

```mermaid
sequenceDiagram
  participant G as gamepad (station)
  participant S as PossessionStation (view bound to the GCS)
  participant D as DroneStationBehavior (GCS device)
  participant P as RemotePilotBehavior (the drone's brain)
  participant M as RotorcraftModel (muscle)
  G->>S: A pressed · sticks (keymap rows, deadzone)
  S->>D: DeviceFrameEvent (channels, Axes 0-3)
  D->>D: POWER, ARM, TAKEOFF ⇒ RemoteControl.Mode = TakeOff, Seq+1 · DeviceView = the drone (Eyes, pitch)
  P->>P: pre-pass index: my controller · link = range and jamming ⇒ DroneLink (self)
  P->>P: link ok: TakeOff ⇒ climb to the hover height, then Manual
  P->>M: ManualDrive from the sticks (ManualFlight, shared with OperatorControl)
  S->>S: DeviceView.Entity ⇒ the camera rides the drone (FollowCameraDriver, Eyes, gimbal pitch)
  Note over P: an enemy jammer's bubble ⇒ DroneLink.Jammed, Lost
  P->>P: FAILSAFE: hover FailsafeSeconds, then ReturnHome, then Land · sticks ignored while lost
  D->>D: reads DroneLink ⇒ the OSD shows LINK LOST
  Note over P,M: paused: nothing moves, the battery does not drain (WhenTimeAdvances) — the GCS menus still answer
```

*What the picture shows that prose hid: the sticks never touch the drone directly — they are the GCS's own state, read by the drone's brain a tick later,
so the link can GATE them in one place (the drone), and a cluster needs no new path: `RemoteControl` replicates like any device component.*

##### Decisions

| # | decision | why |
|---|---|---|
| D-102 | ⭐⭐ **the gamepad is VALUE SOURCES of the keymap, not a new input path**: `EditorKey` grows the pad's sticks, triggers and buttons; `IInputProvider` grows `GamepadAvailable / GamepadAxis / GamepadButtonDown` with default "no pad" bodies (every test fake keeps compiling); `RaylibInputProvider` reads pad 0; `KeymapReader` applies ONE deadzone (0.15) to every pad axis. Bindings are rows — rebindable and shown with the rest | §6g's Hold / Axis model, one reader (ruling 9); the scenarios never need a pad (`do: control axis`) |
| D-103 | ⭐ **default rows**: device scope — left stick → `Axes 0/1`, right stick → `Axes 2/3`, A B X Y LB RB → channels 0–5 of the focused view's device; FPS scope — left stick move, right stick look, LT aim, RT fire, A jump/use as the keys' rows. ⭐ The GCS maps its axes Mode 2 (left: vertical + yaw, right: forward + lateral) in its own behaviour | one mapping for every device (channel by index — the TKB names them); the man is drivable by pad too, for free |
| D-104 | ⭐⭐ **the drone is flown THROUGH the GCS device, not possessed**: the GCS writes `RemoteControl { Vehicle, Mode, sticks, CameraPitch, Seq }` on itself; the drone's brain runs `RemotePilot`, which reads it (tick-start view) and drives its own `ManualDrive` / autopilot. ⛔ rejected: a second possession row on the drone — a station has ONE body (`StationBody`), and frames to a non-body entity would need their own epoch and release rules | the §3.13 pattern (D-76/77): the device commands, the driven entity's own brain acts; the link gates in ONE place |
| D-105 *(refined by D-147, §3.13f: the pairing is `ControlledEntities`, shared with the weapon consoles)* | ⭐ **pairing is authored once, on the device** (`RemoteControl.Vehicle`, set by the scenario or the type's preset); `RemoteControls.ControllerOf(drone)` is an index rebuilt in the brains' serial pre-pass (`BrainPhase.PrepareToolkitFrame`, beside `DroneJamming`) | R-4212: no lazy index mid-phase, no cross-entity write |
| D-106 | ⭐⭐ **`DroneLink`** — written by the drone's brain on itself each tick: `Quality` = 1 inside the type's link range from its controller device's world pose, falling to 0 over the last 20 %; `Jammed` = `DroneJamming.Jammed`; `Lost` = quality 0 or jammed or no controller. A new `RemoteLinkDto { RangeM, FailsafeSeconds }` on the drone types (recon 407 — 5 km, FPV and bomber — 3 km; FailsafeSeconds 5) | the proven range + jamming model; terrain masking left out (a line in §4 when a need is named) — ⚠ **REDESIGN `2026-12-21`** (user: the radio is the muscle's model): the radio fields move to a Muscle-written `RadioLink` with walls and the terrain profile — [Drone_War §13.9b](../modern-front/DESIGN_Drone_War_Behaviours.md) (CE-13077); `DroneLink` keeps the pilot's telemetry |
| D-107 | ⭐⭐ **the failsafe** — link lost: hover `FailsafeSeconds`, then return home (the launch point) and land; sticks ignored while lost; the link back ⇒ the GCS's mode again. Battery out ⇒ down where it is (the existing rule) | the proven GCS failsafe; the jammer now has a TRAINING effect on a trainee's drone |
| D-108 | ⭐⭐ **`DroneBattery` — ONE battery state** on every drone, drained by `DroneBatterySystem` (brain, `WhenTimeAdvances` ⇒ frozen in pause — 🔒 user `2026-11-27`: *"drone battery must freeze"*) while the drone is airborne, `dt ÷ EnduranceSeconds`. ⭐ The AI's two timers (`DroneReconBehavior.cs:77`, `AirAttackBehaviors.cs:696`) READ it instead ⇒ one rule (ruling 9). ⚠ blast radius: those AI drones now drain only while airborne (they drained from their order's start) — the drone scenarios' goldens may move; the recon / bomber / FPV rails are the gate | one owner per state ⭐ **In the editor** *(tutorial, `2026-12-26`, CE-18051)*: *Battery (%)* on a drone's Unit form, *Fuel (%)* on a plane's — one attribute, `Energy.Left` ([mockup](../../blueprints/img/drone-battery-row.svg)) |
| D-109 | ⭐⭐ **`DeviceView { Entity, Mode, Pitch }` — ONE "a view follows an entity" rule**: a view bound to a device whose `DeviceView.Entity` resolves on this node puts the camera on it (`FollowCameraDriver`, `Eyes` at the gimbal pitch for the drone; `Chase` for the missile); empty ⇒ the shooter's view. ⭐ REFINES D-89: the sight unit copies `GuidedFlight.Round` into its `DeviceView` while `ViewFromRound`; the station reads `DeviceView` only | one station rule for every device that films through something else |
| D-110 | ⭐ **the GCS device** `DroneStation` (type data: channels `POWER · ARM · TAKEOFF · LAND · RTH · CAM UP · CAM DOWN`; a hand-held kit device, D-48) — modes OFF → LINKED (the drone answers) → ARMED → (TAKEOFF) FLYING ⇄ HOVER; LAND / RTH at any time; in pause the menus act, a mode press is queued for the first live frame (R-4300) | the proven GCS mode set, reduced |
| D-111 | ⭐ **the OSD** (mockup panels 12 flying · 13 battery low · 14 LINK LOST + failsafe · 15 paused) — battery %, link bars, altitude AGL, speed, heading, distance home, the mode, the gimbal pitch, a centre mark; LINK LOST darkens the picture with the last-known frame's OSD | R-4138; drawn by `DroneStationHudGizmo` on the brain, the HUD family |

##### Scenarios (R-4277) — replace §5a's `dv-drone-operator`

| scenario | What | expect rows |
|---|---|---|
| `dv-drone-fly` | a trainee with a GCS paired to a recon drone: POWER, ARM, TAKEOFF; scripted sticks fly 200 m north; LAND | the drone's altitude > 8 m during the flight · it lands within 30 m of the goal (`still` + its position) · `memory` the GCS mode follows OFF → LINKED → ARMED → FLYING → LANDED · `field` `DroneBattery.Remaining01` falls |
| `dv-drone-paused` | pause 120 frames in flight | `atPausedFrame` 10 / 100: the drone's position and `DroneBattery` unchanged · the GCS menu still answers |
| `dv-drone-jammed` | fly into an enemy jammer's bubble | `field` `DroneLink.Jammed` · the drone hovers, then returns within 30 m of its launch point and lands · `hud` shows `LINK LOST` |
| `dv-drone-battery-out` | a drone authored with 3 % battery | it comes down where it is · `hud` shows the battery warning |
| `dv-drone-camera` | the view bound to the GCS | the camera suggestion is `Follow` bound to the drone · CAM DOWN tilts it (`DeviceView.Pitch` falls) |
| `dv-ai-drones-unchanged` | the recon, bomber and FPV showcases as today | their own expect rows still pass (D-108's gate) |

⭐ Rails (not scenarios): the pad's value sources and deadzone (`KeymapReaderTests`, a fake provider), the rows shown in the keymap view, 0 B per steady
frame for the reader and `RemotePilot`, the parallel checks on `RemotePilot` and `DroneBatterySystem`.

##### Mockups — the drone ground station's OSD (panels 12–15)

🖼 **[`mockups/devices-hud-drone.svg`](mockups/devices-hud-drone.svg)** *(generated by `scripts/gen-devices-drone-mockup.py`; R-4138 / R-4143 — SD-S2d builds
`DroneStationHudGizmo` to it and renders each panel's frame to check fidelity)*. ⛔ Scope (R-4151): it specifies ONLY the OSD the ground station's projector
draws in a view bound to it, riding the drone's camera; the operator's unit lines and the toolbar are context, dashed and tagged *unchanged*; the camera picture is
illustrative. Every glyph is in the app's FontAwesome set (`fa-solid-900.ttf`).

| panel | specifies | context (unchanged) | chosen where the design is silent |
|---|---|---|---|
| 12 flying | MANUAL chip (green = good link) + ARMED · battery % (green > 30, amber ≤ 30, red ≤ 15) · link bars · heading tape with the heading under a gold caret · gimbal pitch scale (0° … −90°) · centre mark · ALT (above ground) · SPD · ⌂ distance home · TAKEOFF / LAND / RTH, the active one lit · VIEW ▸ DRONE STATION | unit lines · the picture | the station's compass strip is NOT drawn while the view rides the drone (the tape is the drone's heading); all positions |
| 13 battery low | battery in red, blinking · BATTERY LOW — RETURN HOME banner · RTH chip and command lit · distance home falling | as above | the 15 % threshold; the banner's place; at 0 % it reads BATTERY EMPTY |
| 14 link lost | the last picture held and darkened · LINK LOST + the reason (JAMMED / OUT OF RANGE) · the failsafe's countdown and next steps · FAILSAFE chip · link bars 0 · readouts greyed · commands hidden | unit lines | holding the last picture darkened (not black, not snow) |
| 15 paused | the OSD answering in pause: the command menu opens, LAND chosen and shown *queued* (runs on the first live frame, R-4300) · CAM DOWN tilts the view (−45°) · SPD 0 · battery held | the toolbar's paused run controls · unit lines | the *queued* note; no OSD pause banner (as panel 5) |

##### Slices

**SD-S2a** the gamepad (D-102, D-103) — no simulation change. **SD-S2b** `DroneBattery` + `DroneBatterySystem` and the AI timers moved onto it
(D-108) — alone, so the golden movement has one cause. **SD-S2c** `RemoteControl`, `RemoteControls`, `DroneLink`, `RemotePilot`, the
`DroneStation` device, `DeviceView` (D-104–D-107, D-109, D-110). **SD-S2d** the OSD to mockup panels 12–15 (D-111) — ✅ mockups drawn `2026-11-28` (above).

⭐ **S2a AS BUILT (`2026-11-28`)** — the gamepad as keymap value sources (D-102 / D-103), no simulation change. `EditorKey` + the pad's sticks, triggers and
buttons (appended); `IInputProvider` + `GamepadAvailable / GamepadAxis / GamepadButtonDown / GamepadButtonPressed` (default bodies: no pad) over the new
`MapGamepadAxis` / `MapGamepadButton` (Raylib's codes, a direct cast); `RaylibInputProvider` pad 0; `ProviderChordInput` the map (a trigger 0 … 1, nothing with no
pad); **`KeymapReader.PadDeadzone` = 0.15 — the ONE deadzone, applied by the reader to every pad axis** (rescaled: the edge reads 0, full deflection 1).
Rows (`EmbodiedKeys`): the FPS rows gain the pad (left stick move · right stick look × `PadLookPixelsPerFrame` 12 · LT zoom · RT trigger + fire · A use (tap / held)
+ climb · B descend · Back = view next · Start = map · d-pad team / seat · stick clicks run / crouch · Y next round), declared AFTER the keys so a HUD hint still
names the key. ⚠ **Deviation from D-103, argued:** the device rows live in their OWN place of the Embodied hat — **`EmbodiedKeys.DeviceHat`** (*Embodied device
hat*: sticks → `DeviceControl.Axes` 0–3, Y up = +; A B X Y LB RB → channels 0–5) — because the same stick in ONE place would be a keymap conflict (`Keymap.Validate`:
the left stick is both the body's move and the device's axis) and would walk him while he flies. The station sets **`KeymapReader.Inner`** to the device place
while a view shows a device: an inner place shadows the outer one's rows on the same input, any trigger (the scope chain's own rule, one reader). The mouse's
device buttons (LMB = the `Fire` row, RMB, the wheel — S1d-3) are unchanged; `FpsCameraDriver.SendDeviceFrames` ORs the pad's channels into them and passes the
four axes to `DeviceFrameSender` (zeros at rest; S1d-3 passed none). Rails: `KeymapReaderTests.SDS2a_*` (value + deadzone, buttons press / hold through the
adapter, the adapter's map, the inner place, 0 B steady), `PossessionStationTests.K4_TheEmbodiedHatDeclaresEveryFpsKey…` (pad + device rows, no conflict, listed
in the shortcuts window) and **`SDS2a_ThePad_WalksHim_AndThroughABoundDeviceIsItsAxesAndChannels`** (red-proved: `Inner` never set ⇒ he walks while flying ⇒
red). Folded into `DESIGN_Input_And_Commands.md` §6g (as built). ⚠ The look's pad scale is per FRAME (as the mouse's pixels are) — a rate per second would
need the frame's dt in the reader; not needed by any scenario (`do: control axis` never uses a pad).

⭐ **S2b AS BUILT (`2026-11-28`)** — ONE `DroneBattery` (D-108). **`FDP/Toolkits/Fdp.Toolkits/Motion/DroneBattery.cs`**: `DroneBattery { Remaining01 }` (id 234 —
listed FREE by `ComponentIdCatalogueTests`; unmanaged, recorded, saved — no `NoScenario`, so a scenario may author a lower start by the component's name) ·
`DroneBatteries` (`IsUnmannedAir` = DIS 1.2.*.50 — ⭐ the ONE unmanned rule, `RadarSamBehaviors.Unmanned` now reads it · `IsBatteryDrone` = that + an endurance ·
`Empty` / `Remaining`) · **`DroneBatterySystem`** (`Simulation`, `[TickMode(WhenTimeAdvances)]` ⇒ frozen in pause; serial — a handful of drones, each writes only its
own battery; gated on `HasAuthority<DroneBattery>`; drains `dt ÷ FlightParams.EnduranceSeconds` while NOT `FlightGround.OnTheGround` — the existing one answer to
"is this aircraft down", not `Locomotions.InAir`, which is the class's domain and is true for a drone sitting on its feet; never below 0; query built once, 0 B).
**Creation**: `FlightTkbTranslator` gives a battery drone type its battery FULL (`overwrite: false` — an authored charge is kept); a helicopter (1.2.*.20, 7 200 s) gets
none. **Registered** in `HrotSharedComponentRegistry` (every node) · in the **brain group** (`HrotOwnershipGroups`, like `AirCombatState`: no descriptor carries it yet,
the binding links it to the group's anchor — R-165; ⏭ its wire topic comes with the OSD that reads it on a station node, SD-S2c / S2d) · the system in the **CGF
pack** before the brain tick (CgfCapabilities.Brain — the CGF node and the editor; `CgfLogicPackTests` 57 → 58 / 65 → 66). **The two AI timers READ it**:
`DroneReconBehavior.Recon` and `AirAttackNodes.Dive` — `DroneBatteries.Empty(world, self)` ⇒ the same "down where it is" path; ⛔ `DroneReconParams.StartedAt`
removed (it existed only for the clock; `AirAttackState.StartedAt` stays — the FPV's track sightings are timed from it) ⇒ the recon blackboard is 48 → 40 B and `Snapshots/BehaviourHosting/hosting.txt` moves by that one line (`HROT_RECORD_HOSTING=1`, R-4301). Folded into `DESIGN_FPV_Drone.md` (the
battery row, §6) and `DESIGN_Air_Operations.md` D-6. Rails: **`DroneBatterySystemTests`** (4: a drone type full / a helicopter none / an authored charge kept · drains
airborne only by dt ÷ endurance, never below 0 · frozen in pause + the authority gate · 0 B — red-proved: the airborne check dropped ⇒ the landed drone drains),
`AirAttackNodesTests` (the rig's drone carries the battery and `FlyDrone` steps it — the two battery rails keep their 60 s timing), `DroneOperatorBehaviorTests`,
`AirDefenceNodesTests` (the radar SAM's unmanned rule), also under `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` (44 / 44).
**`dv-ai-drones-unchanged`'s gate, run as the existing drone scenarios** (every scenario with a type 403 / 407 / 408 drone): `ac-guns-drone` (golden SAME) ·
`sam-site` · `ua-drone-shelter` · `cc-battalion` · `cc-battalion-collapse` · `cc-battalion-stall` · `city-battle` — **7 / 7 pass**, no golden moved by S2b (the drones'
batteries never empty inside these runs). ⚠ `ua-drone-shelter`'s golden reads *different* — measured IDENTICAL at `eeb4af028` (before S2a / S2b: the open tank's first
shot 5.55 s vs 5.58, its target at 10 s Drone B vs A), so it predates this slice; not recaptured here.

⭐ **S2c AS BUILT (`2026-11-28`)** — the drone GROUND STATION (D-104 – D-107, D-109, D-110; D-147's pairing). **The pairing** (D-147):
`ControlledEntities { Entity0 … Entity3 }` (id 327, `Behavior/Devices/ControlledEntities.cs`; authored on the device, recorded, saved) + **`ControlledBy`** — the
index rebuilt every frame in `BrainPhase.PrepareToolkitFrame` (beside `DroneJamming`; two flat arrays by entity index, 0 B) — `ControlledBy.Of(entity)` is the
device commanding it; the ground station's drone is slot 0, the SD-S4c console reuses the rest. **The command** (D-104): `RemoteControl { Mode, Forward,
Lateral, Yaw, Vertical, CameraPitch, Seq }` (328) on the station — `RemoteMode` Off · Idle · Armed · Fly · Land · ReturnHome; `Seq` moves per accepted mode press;
written on live frames only. **The link** (D-106): `DroneLink { Quality, Jammed, Lost, Phase, AckSeq }` (329, `Motion/DroneLink.cs`) written by the drone on
itself through the ONE rule `RemoteLinks` (`Quality` 1 inside 80 % of `RemoteLinkDto.RangeM`, linear to 0 at it; `Jammed` = `DroneJamming.InBubble`; `Lost` =
quality 0 or jammed or no station / station Off). `RemoteLinkDto { RangeM, FailsafeSeconds }` (`Gen.RemoteLink`, `NedTkbBuilder.WithRemoteLink`): recon 407 5 km,
FPV 403 and bomber 408 3 km, 5 s. **The pilot** (D-104 / D-107): `RemotePilotBehavior` (`BehaviorNames.RemotePilot`, `Requires DroneBattery`; a scenario gives
the drone `"Behavior": "RemotePilot"` — its autonomous behaviour therefore does not run) with `[UnitMemory] RemotePilotState` (phase, launch point, held
heading, the seq acted on, the failsafe's end, the station): `PilotPhase` Grounded → TakeOff (climb to `HoverHeightM` 15 m above its launch point — no world query in a steady tick, R-2084) → Manual (the sticks through
**`ManualFlight.FromAxes`** — the ONE axes → `ManualDrive` mapping, `OperatorControlBehavior` calls it too; the yaw stick through `ManualFlight.Heading`, the
station's old `FlyerHeading` lead rule, which now calls it) · Land · ReturnHome (to the launch point at ≥ 15 m, the last 30 m easing, then Land) · FailsafeHover →
FailsafeReturn → FailsafeLand · BatteryDown (down where it is, stays down). Everything is flown on the Manual axes the motion model already flies (take-off,
the hover hold, the touch-down on its feet). **The station** (D-110): TKB **642** `Drone station` (`DeviceDefDto.RemoteStation`), elements POWER `P` · ARM
`Enter` · TAKEOFF `T` · LAND `L` · RTH `H` · CAM UP `=` / wheel up · CAM DOWN `−` / wheel down and the axes YAW · THROTTLE · ROLL · PITCH (= the pad's axes 0–3:
left X / up, right X / up — Mode 2; the pad's A … RB press buttons 0–5); `Devices/DroneStation/` — `DroneStationBehavior` + `[UnitMemory] DroneStationState`
(`DroneStationMode` Off · NoLink · Linked · Armed · TakeOff · Flying · Hover · Landing · Returning · Landed · Failsafe, the command, the queue, the seq, the gimbal,
the drone). **The view** (D-109): `DeviceView { Entity, Mode Eyes/Chase, Pitch }` (398) on the device + `DeviceViews` (the one reader / writer); the station
camera: `FpsCameraDriver.DeviceFilm` — a view bound to a device whose `DeviceView` names a live entity drives the camera through a `FollowCameraDriver` on it
(made again only when the entity changes) with the new **`FollowCameraDriver.EyePitch`** (a gimbal: along the heading at that pitch), and the camera suggestion
is that follow's (`Follow`, `Eyes`, bound to the drone). No HUD (the OSD is SD-S2d; no scenario needed one).
⚠ **Deviations, argued:** ① **`ControlledEntities` holds `EntityLink`s, not `Entity[4]`** — a scenario's `Entity` field reaches the created world as a STAGING
handle (📐 measured: the first `dv-drone-fly` paired the station with the wrong entity); authored data uses the authored reference type
(DESIGN_Entity_Reference; the loader's `RefResolve` fills `.Ref` with the network id from the file's GUID — `ResolutionPolicy`'s precedent, explicit fields
because the walker does not enter an InlineArray), and SD-C needs network ids anyway. `DeviceView.Entity` stays a local handle (runtime state; SD-C re-keys it).
② **`DroneLink` carries the TELEMETRY** (`Phase`, `AckSeq`): the station's LANDED / RETURNING / FAILSAFE comes from what the airframe does — the proven GCS
downlink — not from what it was told. ③ **D-107 refined**: the link back during the failsafe HOVER gives the station's mode again; once the failsafe RETURN has
begun it goes on until the station sends a NEW command (a new `Seq`) — the proven rule (an RTH is not abandoned on a flicker of link) and what makes
`dv-drone-jammed`'s "returns home and lands" coherent (it leaves the bubble on its way home). ④ **A radio link is jammable** whatever `DroneJamming.DronesUnjammable`
says (A-6 is the user's ruling on the AI's optical-fibre drones; its own summary names a radio class as the exception) — `DroneJamming.InBubble` is the geometry
alone, `Jammed` = `!DronesUnjammable && InBubble`. ⑤ **Two engine rules met the remote pilot** — each found by `dv-drone-fly`, not by a rail: `PossessionSystem.LetGoOfManual`
("Manual motion lives only under a running possession") stripped the drone's Manual axes every frame ⇒ a unit a device commands (`ControlledBy`) is its second
owner; `DroneImpactSystem` read the take-off from the drone's feet (0.08 m, inside its 0.8 m contact radius) as a ground impact ⇒ **`ManualTouch`**: a live flyer
with gear on the Manual axes, climbing or coming down no faster than a landing (`LandingMps` × 1.25), nearly still, meets the ground on purpose (an
autonomous flyer is unchanged — its ground phases were already skipped). ⑥ **Cross-entity reads need the component from CREATION**: a component another phase
ADDS this frame is not in the tick-start view and the read throws under `HROT_READ_CHECK=1` (📐 measured) ⇒ `FlightTkbTranslator` gives a radio-flown type its
`DroneLink { Lost }`, `DeviceTkbTranslator` a `RemoteStation` device its `RemoteControl { Off }`; the pilot takes the station's place from its `SimTransform`
(its look offset is centimetres), so `DevicePose` is not read across. ⑦ The pad reaches buttons 0–5 (CAM DOWN by `−` / the wheel) and the four axes; the
keyboard reaches every button by its hotkey but no axis (the arrows stay the device look, S5v) — a keyboard stick needs axis hotkeys, not asked by any scenario.
⑧ RemoteControl is written on live frames only (a pause stops the world; POWER and the gimbal act at once on the station's own state and `DeviceView`).
**Rails** — `Hrot.SimHost.Tests/DroneStationTests` (10, also under `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` + `HROT_WORLD_GUARD=1`): the type's elements in
wire order + the drones' links · `ControlledBy` is the pre-pass index, 0 B · the link's falloff / no station / a jammer cuts it · the station flies the drone
(OFF → LINKED → ARMED → HOVER → FLYING → LANDED, never possessed, no crash) · the failsafe (sticks ignored, hover, a link back in the hover resumes, the
return goes on after the link returns, lands home) · RTH + the battery out down where it is · pause: the gimbal tilts, LAND queued for the first live frame ·
the view and the gimbal steps · `ManualTouch` · end to end through the brain tick, the device tick and `PossessionSystem`, a steady frame 0 B; `Hrot.Presentation.Tests/
PossessionStationTests.SDS2c_AViewBoundToADeviceFilmingADrone_RidesTheDroneAtTheGimbalPitch`. Red-proved, one compiling mutation per part: `ControlledBy` dropped from the pre-pass · the link reading `Jammed` · the station's command never written · the lost branch keeping the phase · a mode press in pause acting at once · `ManualTouch` false (the take-off's per-frame `Airborne` check) · `LetGoOfManual` without the device skip (end to end) · `DeviceFilm` never filming — each turned its rail red.
**Scenarios** (R-4277, `scripts/gen-devices-scenarios.py`): `dv-drone-fly` · `dv-drone-paused` · `dv-drone-jammed` · `dv-drone-battery-out` · `dv-drone-camera`
— **`dv-ai-drones-unchanged`** (the gate of the two engine rules ⑤): the 7 drone scenarios (`ac-guns-drone` · `sam-site` · `ua-drone-shelter` · `cc-battalion` · `-collapse` · `-stall` · `city-battle`). ⏳ Not judged yet (SD-S2d): the OSD rows (`hud` LINK LOST, the battery warning) — the STATE is judged instead (`DroneLink`,
`DroneStationState`); the 3-D camera itself (the headless run has no map camera — the frame-less rail above pins it).

⭐ **S2d AS BUILT (`2026-11-28`)** — the ground station's OSD (D-111, mockup panels 12–15). **`DroneStationHudGizmo`** (`Devices/DroneStation/`, D-57): a
stateless HUD projector on the brain (`[GizmoProjector(DeviceInfo, PossessedBy, Hud = true)]`, keyed by `DeviceHuds.IsVisible` — the station type, operated, the
brain's authority), the mockup's 640 × 360 frame × 2 on the `ViewCanvas`. It reads the station's `DroneStationState` and its drone's `DroneLink`, `DroneBattery`,
`SimTransform`, velocity (`ReplicatedMotion`) and `RemotePilotState` (the launch point, the failsafe's end) — ⭐ a read of ANOTHER entity is fine there: a projector
runs in the serial PostSimulation gizmo pass, never inside a parallel phase. Drawn: the mode chip (OFF · NO LINK · STANDBY · TAKEOFF · MANUAL · HOVER · LAND · RTH ·
LANDED · FAILSAFE from `DroneStationMode`; green a good link, amber RTH or a link under 0.5, red FAILSAFE / NO LINK) + ARMED / DISARMED; battery % (green > 30,
amber ≤ 30, red ≤ 15 blinking by frame count — `BlinkFrames` 15) with its glyph; the link bars (`ceil(Quality × 4)`, 0 when lost); the heading tape (±60°, 2.1 px/°,
the drone's `WorldRotation` heading under the gold caret); the gimbal scale 0° … −90° with `CameraPitch`; the centre mark; ALT above ground (`WorldQuery`
ground) · SPD · ⌂ distance from the launch point; the TAKEOFF / LAND / RTH chips through `HudPanel.Button` (one PanelButton each, the element index 2 / 3 / 4,
the TKB type's labels and key boxes; lit = the command in force or a press queued in pause, greyed = the press would do nothing now — the station's own `Apply`
rules); a queued press framed gold with `queued` over its chip (R-4300); `BATTERY LOW — RETURN HOME` at ≤ 15 %, `BATTERY EMPTY` at 0; LINK LOST — a 62 % dark
cover past the canvas, the camera-slash glyph, `LINK LOST`, the reason (`JAMMED` · `OUT OF RANGE` · `NO DRONE`), the failsafe line (`FAILSAFE: hover 3 s` ▸ return
home ▸ land, the step it is in white), the readouts greyed and HELD at the last values the link carried, the gimbal, centre and commands hidden. ⭐ 0 B per steady
frame: constant texts built once, each number formatted on the stack and kept until it changes; every number invariant (R-4221 — `8.4 m/s` under cs-CZ). The
station (`PossessionStation`): `SourceLook` names the drone station (`DRONE STATION`, the FA video icon in blue) and its VIEW label sits under the OSD's top row
(`ViewLabelTop`: 48/640 of the frame) — the label is still the station's one label; the man's compass strip is NOT drawn while the bound device films through an
entity (`DeviceViews.TryTarget`) — the OSD's tape is the drone's heading.
⚠ **Deviations, argued:** ① **the glyphs are SHAPES** (battery, house, warning, camera-slash) in their FA boxes — the gizmo font is Roboto only (`GizmoFont`), as
the rangefinder's ✓ / ▸; a glyph primitive would be a GizmoMap contract change no other HUD needs yet. ② **No COMMAND popup** (panel 15 draws one): the station has
no menu element (D-110: its buttons ARE the commands) — the queued press is shown on its own chip, framed gold and tagged `queued`. ③ **The chips carry their
key boxes and grey when inert** — `HudPanel` draws every device's chip one way (D-122 / D-128); the mockup's plain chips predate that. ④ **SPD reads 0.0 in
pause** — the velocity component keeps the last frame's value, the OSD says what the world does (panel 15's SPD 0). ⑤ **The failsafe line is anchored**, not one
centred string: the gizmo font has no ▸, and a width estimate of the capitals left a gap (render 1) — the middle step is centred where the mockup puts it and the
other two hang off it. ⑥ OFF draws only the OFF chip (the mockup has no OFF panel). **Rails:** `Hrot.Player.Tests/Gizmos/DroneStationHudGizmoTests` (9: the rule ·
nothing un-operated / without authority / another type · panels 12–15 texts, colours, anchors, the chips' PanelButtons · OFF · cs-CZ · 0 B steady, linked and lost;
red-proved: the lost branch drawing the commands ⇒ red) and **`Hrot.Presentation.Tests/Map3D/DroneStationHudFrameRail`** (the real frame of panels 12–15 under
`xvfb-run -a`, each element measured at the mockup's anchor; laid beside the mockup rasterised by Chromium and checked by eye). **Scenarios**: the OSD rows
(`hud` on `station:1`) — `dv-drone-fly` MANUAL · a battery % · ARMED; `dv-drone-paused` `queued` at paused frame 60; `dv-drone-jammed` LINK LOST + JAMMED;
`dv-drone-battery-out` BATTERY LOW — RETURN HOME then BATTERY EMPTY. `GizmoSchemaFollowsDeclarationRails.CE3123` names the skipped-assembly projectors: the binoculars' (missing since S1d-3 — red at base) and this one join the list.

#### 3.13d SD-S5b + SD-S5c + SD-S6b — READY-TO-BUILD (mockups pending): the laser target designator, the device link, the laser-guided bomb *(user, `2026-11-28`: "can we design the laser target designator device now? including the link?")*

🔒 User, `2026-11-27` (§3r): *"the binocular with a rangefinder … can send the target location to the laser target designator … two devices working more or
less independently. They might be mounted as stacked on the same tripod, but don't need to be … their communication needs to be somehow safe."*

**INVENTORY** (`2026-11-28`): grep `DeviceLinks|DeviceMessageEvent|Stacking` over `*.cs` (0 — not built) · grep `LaserGuided|SemiActive|Paveway|Hellfire|LaserCode|PrfCode`
(0 production — the Hellfire appears only in `Hrot.Look` test prose) · `GuidanceKind` (`MissileDto.cs`: Unguided, Command, FireAndForget, InfraRed, Radar — no laser) ·
grep `LaserSpot` (the S1c writer `LaserSpotSystem` and the rangefinder only — no consumer) · the bombs (`MunitionTkbCatalog.cs:83-85` Mk-82 6022, dropped by the A-10's
Release profile, `NedTkbCatalog.cs:1942-1947`) · `search_graph .*(Jtac|Designation|Laser|Strike).*` (Air Operations' own inventory, `DESIGN_Air_Operations.md:79`:
order designations only). Coverage could not be checked (no `check_index_coverage` in the CLI).

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a device's laser is `LaserPointing` (On, Band, Power, Direction, Seq) traced by the muscle into `LaserSpot`; `Band 2` is already named "a designator's code band" | ✅ `Laser.cs:18-30, :67-73`; `LaserSpotSystem` (S1c) | ✅ §3.8 LS-9 / LS-14 (*"generic over `LaserPointing` / `LaserSpot`, whoever carries them"*) |
| a spot written in pause is `Preview` and no consumer may act on it | ✅ `LaserSpot.Preview` | ✅ R5-10 / LS-13, R-4300 (*"no designation in pause"*) |
| no munition homes on a laser spot | ✅ `GuidanceKind` has no laser arm | ✅ `DESIGN_Air_Operations.md` A5 (*"guided bombs are guidance kinds in `GuidedRoundSystem` … laser later still"*), :818 (a guided bomb keeps gravity and pushes sideways ≤ 1.5 g against the miss), A7 (*"later: a designator type, Strike with clearance, the laser as the round's 'gunner'"*) |
| data between devices are messages, applied by the receiver's own brain; pairing is an address | ⛔ not built | ✅ D-52, D-53, D-58 (binary + JSON forms), D-59 (measure replay of a managed event first) |
| stacking is mounting one device in another device's `Station`, and `DevicePoses` walks the chain | ⛔ **`DevicePoses.TryWorld` does NOT walk the chain** — it composes the device's own placed `SimTransform` with its own pose (`DevicePose.cs:81-95`); the placement (`EmbarkedStateSystem`) uses the host's `SimTransform`, not the host DEVICE's pose ⇒ a stacked device would not follow its master's look | ✅ D-61, D-49's intent (*"resolved through A at the moment it is read"*) |
| a device type has a stacking offset | ✅ `DeviceDefDto.StackOffsetX/Y/Z` (`DeviceDefDto.cs:36-40`, S1e-1) — ⚠ corrected `2026-11-28`: an earlier version of this row said none, from a grep for `Stacking` that cannot match `StackOffset` | D-61 (the offset is the host's station place) — ⚠ RETIRED in S5b (no reader; the type's stacking STATION carries the place — S5b AS BUILT ①) |
| the proven solution for a laser target designator (LTD) and semi-active-laser (SAL) homing | — | the LTD emits a PULSE-CODED beam (a 4-digit PRF code, set on the designator and on the weapon); the weapon's seeker sees spots inside its cone, accepts only its code, steers on the strongest; the designator holds the spot through the weapon's terminal seconds ("lase on"); lase time is duty-limited; a JTAC hands the target to the shooter and clears it. ⭐ adopted: the code match, the seeker cone, lase-on timing, the duty limit; ⛔ rejected: pulse timing physics, spot jitter and backscatter (no training need named) |

##### The classes

```mermaid
classDiagram
  class LaserPointing { <<existing S1c, grows R-4301>> + Code — the PRF code, Band 2 }
  class LaserSpot { <<existing S1c>> points · Preview · PointingSeq }
  class Designations { <<NEW, muscle serial pre-pass index>> live non-Preview Band-2 spots · code · point · strength — rebuilt after LaserSpotSystem }
  class DesignatorBehavior { <<NEW, Hrot.AI.Behaviors/Devices/Designator>> OFF · STANDBY · LASING · COOLING · code set · range · lase timer }
  class DesignatorState { <<NEW UnitMemory>> Phase · Code · LaseLeft · CoolLeft · press tracker · Received target }
  class DesignatorHudGizmo { <<NEW, HUD family>> panels 16-18 }
  class DeviceLinks { <<NEW, unmanaged, replicated, on the device, scenario-authored>> Peer0 · Peer1 }
  class DeviceMessageEvent { <<NEW event 5205, unmanaged>> Target · From · Seq · Kind · Payload 64 B }
  class TargetLocation { <<NEW shared DTO, Devices/Contracts>> Point · Range · TakenAt · FromType }
  class DeviceMessages { <<NEW static>> Send via the batch's command buffer · Read into the receiver's own memory }
  class RangefinderBehavior { <<existing, grows>> SEND channel: TargetLocation to its link }
  class DevicePoses { <<existing, FIXED>> TryWorld walks a device mounted in a device: host world pose ∘ station place ∘ own pose }
  class DeviceStacks { <<NEW static>> Root(device) — the station's look drives the ROOT; a stacked device ignores its own look and tracker (D-56) }
  class DeviceDefDto { <<existing, grows>> + Stations: the stacking place }
  class GuidanceKind { <<existing enum, grows>> + Laser }
  class GuidedRoundSystem { <<existing, grows>> Laser: seeker cone, code, line of sight, strongest spot · gravity kept, ≤ MaxG sideways }
  class MissileDto { <<existing, grows>> + LaserCode default · SeekerCos · MaxG }
  DesignatorBehavior --> DesignatorState : self
  DesignatorBehavior --> LaserPointing : self — On, Band 2, Code
  DesignatorBehavior ..> LaserSpot : reads its own (range)
  DesignatorBehavior ..> DeviceMessages : reads TargetLocation
  RangefinderBehavior ..> DeviceMessages : sends TargetLocation
  DeviceMessages ..> DeviceLinks : where
  DeviceMessages --> DeviceMessageEvent : command buffer, after the phase
  DeviceMessageEvent ..> TargetLocation : payload
  Designations ..> LaserSpot
  Designations ..> LaserPointing : Code, Band
  GuidedRoundSystem ..> Designations : Laser branch
  GuidedRoundSystem ..> GuidanceKind
  DevicePoses ..> DeviceStacks
  DeviceDefDto ..> DeviceStacks : the stacking station
```

*What the picture shows that prose hid: the designator adds no new path for the beam — it is one more writer of the S1c `LaserPointing`, with a code; the
bomb reads the spots through ONE index on the node that already traces them; and the link is two small pieces (an address on the device, a message the
receiver applies itself) — no device ever writes another.*

##### The sequence — the rangefinder hands the target to the designator; the bomb homes on the code

```mermaid
sequenceDiagram
  participant R as Rangefinder (device A)
  participant L as Designator (device B, linked)
  participant M as LaserSpotSystem + Designations (muscle)
  participant A as A-10 (AI, Strike order on the area)
  participant G as GuidedRoundSystem (the GBU-12)
  R->>R: RANGE on the tank ⇒ its LaserSpot (point, range)
  R->>R: SEND ⇒ DeviceMessages.Send(TargetLocation) to DeviceLinks.Peer0
  R-->>L: DeviceMessageEvent (command buffer → the bus or the transport, next tick)
  L->>L: reads it into its own memory ⇒ the HUD's slew cue to the point
  L->>L: the trainee slews onto it (stacked: the same look) · CODE 1688 · LASE
  L-->>M: LaserPointing On, Band 2, Code 1688
  M->>M: trace ⇒ LaserSpot · Designations index (not Preview)
  A->>G: Release over the area (the existing Release profile) · bomb code 1688
  loop each advancing tick
    G->>G: spots with code 1688 inside the seeker cone, in sight ⇒ steer on the strongest (≤ MaxG sideways, gravity kept)
  end
  G->>G: no spot ⇒ falls ballistic from where it is
  Note over L,M: paused: a lase started in pause waits for the first live frame · spots are Preview · no seeker reads them
```

*What the picture shows that prose hid: the designator and the bomb never meet — the code on the beam and on the bomb is the whole contract, as on the real
kit; and the hand-over between the two devices is one message, one tick late, applied by the receiver.*

##### Decisions

| # | decision | why |
|---|---|---|
| D-113 | ⭐⭐ **the LTD is a DEVICE, `Designator`** (type data: channels `POWER · LASE · CODE · RANGE`, `LaseSeconds` 60, `CoolSeconds` 30, its magnification, a default code) — hand-held in a kit station, on a tripod (a manned device, D-60), or in a vehicle station (D-1″). Procedure: `OFF →(POWER) STANDBY ⇄(LASE) LASING → (LaseSeconds) COOLING → STANDBY`; CODE steps the 4-digit code (1111 … 1788, the proven range) in STANDBY only; RANGE fires one ranging pulse (the rangefinder's path, D-31) | the proven LTD cycle; the duty limit makes "lase on" timing a skill |
| D-114 | ⭐⭐ **the beam is the S1c laser with a code**: `LaserPointing` grows `Code` (R-4301); the designator writes `On = 1, Band = 2, Code` while LASING; `LaserSpotSystem` traces it every frame (already EveryFrame). ⛔ No second laser path | LS-9 |
| D-115 | ⚠ **AMENDED by R-3120** ([DESIGN_Device_Clock_And_Pause.md](DESIGN_Device_Clock_And_Pause.md) DCP-2: LASE in pause lights a Preview at once, never queued) · ⭐ **no designation in pause** (R-4300, LS-13): LASE pressed in pause is queued for the first live frame (the HUD shows it waiting); a lase running into a pause keeps its spot, written `Preview` — nothing homes on it; the lase timer stands still | the pause is observation |
| D-116 | ⭐⭐ **`Designations` — ONE index of live designations** (muscle, serial, after `LaserSpotSystem`): every non-`Preview` spot of a `Band 2` beam with its code, point and strength. Readers: the laser seeker (D-118); later AI perception of a spot (LS-5) | R-4212: built before the phase that reads it |
| D-117 | ⭐⭐ **`GuidanceKind.Laser` (semi-active laser)** in `GuidedRoundSystem`: the seeker sees spots of ITS code inside its cone (`SeekerCos`), within its range and in line of sight from the round; it steers on the STRONGEST; ⭐ a falling round (a bomb) keeps gravity and pushes sideways at most `MaxG` (Air Operations :818's shape, shared with the later GPS kind); a missile steers at its turn rate as today; no spot ⇒ it flies on ballistically from where it is (it never returns to an earlier spot) | A5, A7; one guidance system |
| D-118 | ⭐ **the weapons**: munition **GBU-12** (the Mk-82 + a laser kit: `Laser`, code 1688, cone 30°, MaxG 2) and an **A-10C (GBU-12)** variant type released by the existing Release profile on a Strike order (the scenario orders it; the strike's clearance flow stays A7's) | a designator needs a consumer to be judged; the A-10 + Release profile exist |
| D-119 | ⭐⭐ **the link — `DeviceLinks { Peer0, Peer1 }`** (⭐ `EntityLink`s — network ids, authored by GUID / `@Key`, R-184) on a device (scenario-authored; pairing in-sim is SD-S5's), and **`DeviceMessageEvent` (event 5205, the BINARY form of D-58: `Target · From · Seq · Kind · 64 B`)** sent through the batch's command buffer (played after the phase) and read by the receiver's OWN device tick next frame into its memory. The first DTO: **`TargetLocation { Point, Range, TakenAt, FromType }`** in `Devices/Contracts/`. The rangefinder gains a SEND channel; the designator shows a slew cue (an arrow and the angle to the received point). ⚠ The JSON form waits for D-59's measurement; the wire arm is SD-C's (in the editor configuration the bus carries it) — ✅ built S5b (AS BUILT below; a scenario-authored link needed its own translator, ②) | D-52, D-53, D-58 as designed; thread-safe by construction (§3r) |
| D-120 | ⭐⭐ **stacking — FIX the pose chain first**: `DevicePoses.TryWorld` walks a device mounted in a device (host's world pose ∘ the host's station place ∘ own pose); `DeviceStacks.Root(device)` names the chain's root; the station's look writes the ROOT's pose, whichever device the view is bound to; a stacked device ignores its own look and tracker (D-56). A device type that carries others gets a station in its `DeviceDefDto` (`Stations`, accepting `Device`) placed at its existing `StackOffsetX/Y/Z` — ✅ built S5b, ⚠ refined: the station is a `Gen.Carrier` seat and `StackOffsetX/Y/Z` are retired (S5b AS BUILT ①) | D-61 as designed; the as-built gap measured above |
| D-121 | ⭐ **mockups before the build** (R-4143) — ✅ drawn `2026-11-28`: 16 STANDBY + received target · 17 LASING + RMB LOOK · 18 COOLING · 19 a lase queued in pause, every chip through the virtual panel (§3.13e) | R-4138 |

##### Scenarios (R-4277)

| scenario | What | expect rows |
|---|---|---|
| `dv-ltd-procedure` | POWER, CODE to 1688, LASE, hold past `LaseSeconds`, wait the cool-down, LASE again; LASE pressed in a pause | `memory` Phase OFF → STANDBY → LASING → COOLING → STANDBY · `memory` Code = 1688 · ⛔ `never` a non-Preview spot during the pause · the queued lase starts on the first live frame |
| `dv-linked-target` | the rangefinder ranges a tank and SENDs; the designator (linked) receives | `memory` the designator's received point within 2 m of the tank · `hud` shows the cue · a third, unlinked device receives nothing — ✅ S5b built it with the BINOCULARS as the receiver (the designator is SD-S5c's), 8 rows, `scenarios/demos/devices/dv-linked-target` |
| `dv-stacked-ltd` | the designator stacked on a tripod rangefinder; one scripted look | the two devices' world directions agree (≤ 0.1°) · the bound view's source changes nothing about the pose — ⚠ S5b judges stacking by **`dv-stacked-devices`** (the binoculars stacked on the rangefinder, 7 rows, ✅ built); this row runs with the designator in SD-S5c |
| `dv-ltd-guided-bomb` | an A-10 (GBU-12) ordered to strike an area; the trainee lases a tank 150 m from the ordered point with code 1688 through the bomb's fall | `hit` on the tank by the A-10's bomb |
| `dv-ltd-wrong-code` | the same, the designator on 1511 | ⛔ `never` a hit on the tank — the bomb falls ballistic near the ordered point |
| `dv-ltd-no-lase` | the same, the lase stopped before release | ⛔ `never` a hit on the tank |

⭐ Rails: the `Designations` index (code, Preview excluded, 0 B), the seeker branch (cone, code, sight, strongest, gravity kept, ≤ MaxG), the message's one-tick
delivery and its parallel safety (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`), the pose chain (a stacked device follows its root).

##### Mockups — the designator through the virtual panel (panels 16–19)

🖼 **[`mockups/devices-hud-designator.svg`](mockups/devices-hud-designator.svg)** *(generated by `scripts/gen-devices-designator-mockup.py`; R-4138 / R-4143 — SD-S5c
builds `DesignatorHudGizmo` to it, SD-S5v the adapter's hover frame and cursor states)*. ⛔ Scope (R-4151): the designator's HUD in a view bound to it and the
station adapter's hover frame / cursor / LOOK hint; the compass, the unit lines and the toolbar are context (dashed, *unchanged*); the scene is illustrative.

| panel | specifies | context (unchanged) | chosen where the design is silent |
|---|---|---|---|
| 16 STANDBY, target received | STATE (green), CODE 1688 (gold), the received-target cue (an amber arrow at the window's edge toward the point, bearing offset, range, the sender), RANGE `— m`, the chips POWER P · LASE L · CODE C · RANGE R with their key boxes, the gold hover frame + hand cursor on CODE (POINT), the LOOK hint | compass · unit lines · scene | the cue at the left edge; the chips bottom-right; the hint bottom-left |
| 17 LASING, LOOK | the lamp lit, the reticle red, STATE LASING (red), the lase timer (42 s of 60), RANGE 1 240 m, LASE lit, CODE greyed, LOOK active (no cursor, the hint gold) | as above; the spot is the laser layer's (SD-S6) | the timer under CODE |
| 18 COOLING | STATE COOLING (amber), the cool-down bar, LASE and CODE greyed (disabled chips — hover still frames them, a click presses nothing) | as above | a disabled chip takes the hover frame |
| 19 PAUSED, lase queued | LASE lit with *queued*, no spot, POINT and LOOK still working | the toolbar paused · compass · unit lines | the *queued* tag above the chip (as the drone OSD, panel 15) |

##### Slices

**SD-S5b** the link: `DeviceLinks`, `DeviceMessageEvent` (binary), `TargetLocation`, the rangefinder's SEND, the pose-chain fix and stacking (D-119, D-120) —
`dv-linked-target`, `dv-stacked-ltd`. **SD-S5c** the designator: `LaserPointing.Code`, the `Designator` device and its HUD (D-113–D-115, D-121) —
`dv-ltd-procedure`. **SD-S6b** the laser-guided bomb: `Designations`, `GuidanceKind.Laser`, GBU-12, the A-10 (GBU-12) (D-116–D-118) — `dv-ltd-guided-bomb`,
`dv-ltd-wrong-code`, `dv-ltd-no-lase`. ✅ Mockups 16–19 drawn (above); SD-S5c builds after SD-S5v (§3.13e).

⭐ **S5b AS BUILT (`2026-11-28`)** — the link and stacking (D-119 / D-120); **9 / 9** device scenarios pass with every golden the same.
**The link** (`FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/DeviceLink.cs`): `DeviceLinks { EntityLink Peer0, Peer1 }` (id 318, scenario-authored by GUID — deviation ②) · `DeviceMessageEvent` (id 5205, network-id ends, the
BINARY form: `Target · From · Seq · Kind · Size · 64 B`) · `DeviceInbox` (319 — the newest two messages addressed to a device, `NoScenario`, recorded) ·
`DeviceMessages` (`Send` / `SendToPeer` / `Ingest` / `TryTake`) · `DeviceMessageTracker` (the last applied `Seq` per sender, in the RECEIVER's memory — R3-10) · the first
DTO `TargetLocation { Point, Range, TakenAt, FromType }` (kind 1, 32 B, `Devices/Contracts/`). The path: the sender's behaviour publishes (it rides the batch's command
buffer); the device tick's serial pre-pass **files** it into the target's inbox (a device this node runs; ⭐ no operator gate — the address is the authorisation, D-53);
the receiver's OWN behaviour takes it into its `[UnitMemory]` — self only, **one tick after the send**; a send is a device-local act, so it works in pause. The
rangefinder gains a **SEND** element (index 4, key Y; greyed with nothing measured or no link; lit with a green SENT tag for 2 s of sim time); the binoculars receive and
draw the **cue** through `HudCue` (`Fdp.Toolkits`, Diagnostics/Gizmos — ONE helper the designator, SD-S5c, will draw too).
**Stacking:** `DevicePoses.TryWorld` WALKS the chain (the host's world pose ∘ its station place ∘ own pose) with `StationSeat.Place` — the one formula
`EmbarkedStateSystem` shares; `DeviceStacks` (`HostOf` / `IsStacked` / `Root`, depth ≤ 4); `DeviceLooks.Follow` ignores a stacked device's own look (D-56);
`DeviceOperators` rule ④ — a stacked device's operator is its root's; the station's look reaches the ROOT because every operated device is sent it, and the virtual
adapter's tracker check asks the root (D-126). **Mockups** (`mockups/devices-hud-link.svg`, `scripts/gen-devices-link-mockup.py`; the SEND chip also in panels 2–6 of
`devices-hud.svg`): 24 SEND lit + the SENT tag · 25 the received-target cue OFF the view (an amber arrow on the eyepieces' edge, TARGET ◂ 20°, the range, the sender) · 26 the
same cue IN the view (an amber diamond on the point).
⚠ **Deviations, argued:** ① D-120 put the stacking station in `DeviceDefDto.Stations` at `StackOffsetX/Y/Z`; built as a **`Gen.Carrier` seat** (Role Station, Accepts Device —
TKB 640 carries one 8 cm above the rangefinder), the kit stations' one mechanism (boarding, the carry, the operator walk), and `StackOffsetX/Y/Z` are **retired** (no
reader; two fields for one place would drift — ruling 9). ② ⭐ **A scenario-authored link is an `EntityLink`, resolved by the ONE load walker** (R-184, `DESIGN_Entity_Reference.md` §3 — corrected `2026-11-28` on review, backend): the first scenario run found that `Entity` fields read by the generic serializer named the load pass's PLACEHOLDER (a device is created through its TKB type after the file's own entities), and the WIP answered it with its own `DeviceLinksTranslator` + `InitialDeviceLinksIntent` (id 241) + `MaterializeDeviceLinks` + a readiness blocker. ⛔ SUPERSEDED: an authored reference is an `EntityRef` by ruling, and a network id does not depend on creation order. ⇒ `DeviceLinks { EntityLink Peer0, Peer1 }` — the file keeps `{"Peer0": "<the peer's entity GUID>"}` (or `"@Key"`), the auto-serializer reads it through `EntityLink`'s converter, `StagingEntityExtractor`'s walk resolves it (`EntityRefRemap.WalkObject` + `RefResolve` over the load's `ScenarioRefScope`), the editor offers the entity picker; the translator, the intent (id 241 RETIRED), the materialize step and the blocker are DELETED. `DeviceMessageEvent.Target` / `From`, the inbox's `From`, the tracker and `BinocularsState.TargetFrom` are `EntityRef`s (network ids): the message needs no re-keying when SD-C carries it, and the ONE resolve is the receiver's ingest (a message is a button press — the lookup costs nothing); the HUDs' "linked?" tests compare network ids, never resolve. Rail `DeviceLinkStackTests.SDS5b_ALinkAuthoredByGuid_IsResolvedByTheOneLoadWalker_…`. ③ The
cue's "(linked)" means the RECEIVER's own link names the sender (a pairing, mockup 25), so `dv-linked-target` pairs Binoculars A back to the rangefinder. ④ `dv-stacked-ltd`
needs the designator, so S5b judges stacking by **`dv-stacked-devices`** (binoculars stacked on the rangefinder); `dv-stacked-ltd` stays for SD-S5c. ⑤ The look's world direction
is judged through what a device can SAY (the stacked binoculars' cue reads 0°): the `field` cue cannot read a nested struct path (`DevicePose.Orientation.Z`), and had the
stacked device applied its own look as well the cue would be tens of degrees off.
**Scenarios** (`scripts/gen-devices-scenarios.py`): `dv-linked-target` (8 rows: the range measured · no target before SEND · after it the binoculars A hold the marker's point
within 2 m, its range, the sender's type and name · the sender counts one send · the cue and its sender line "from LASER RANGEFINDER (linked)" are on the HUD · the binoculars B,
which no link names, never receive) and `dv-stacked-devices` (7 rows: the stacked binoculars sit in the station and are operated by the stack's operator · the root measures
the marker and its laser met it · the target reaches the stacked binoculars · their cue reads 0° and is drawn).
**Rails:** `DeviceLinkStackTests` (Fdp.Toolkits.Tests, 5: the inbox, the newest two and the repeat guard, 0 B, the pose chain and D-56, the stack's operator) · `DeviceLinkTests`
(SimHost, 2: end to end through the production registry, the device tick and the muscle's laser — also under `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`) · `HudCueTests` (2) ·
`BinocularsHudGizmoTests` / `RangefinderHudGizmoTests` (the cue and the SEND chip) · this finish: `IntentTranslatorTests.SDS5b_*` (3), `GenesisMaterializationSystemTests.SDS5b_*`
(2), `GenesisIntentComponentsTests.SDS5b_*`, `ScenarioLoadStepTests.SDS5b_*`. 🔴 **Red-proved:** the ingest removed ⇒ `DeviceLinkTests` red · the D-56 rule removed ⇒
`dv-stacked-devices`' cue row red (the others green) · no translator ⇒ `dv-linked-target`'s link rows red (its first run). ⏳ **Not built:** the frame rail of mockup panels 24–26
(R-4138; the HUD's geometry is in the unit rails above) · the JSON form (D-59) and the wire arm (SD-C) · `dv-stacked-ltd` (SD-S5c). ⚠ `Fdp.Toolkits.Tests` / `Hrot.Presentation.Tests`
run whole show red tests on this machine that are not the devices' (a decimal-comma locale and Windows path separators; a code scan of another lane's panel) — measured, not chased.

⭐ **S5c AS BUILT (`2026-11-28`)** — the laser target designator (D-113 – D-115, D-121); `dv-ltd-procedure` + `dv-ltd-linked` judge it; `LaserPointing`'s new field moved no golden hash.
**The device** (`Hrot.AI.Behaviors/Devices/Designator/`, D-57): TKB **643** `Laser designator` (`TkbEntityTypes.Device_LaserDesignator`, the next free id in 640–659) —
`DeviceDefDto` elements **POWER · LASE · CODE · RANGE** (buttons 0–3, hotkeys P · L · C · R — the type's own keymap place shadows them only while a view shows it),
`Magnifications { 10 }`, `Messages { TargetLocation }`, and a new descriptor **`Gen.LaserDesignator`** (`LaserDesignatorDto`: `LaseSeconds` 60 · `CoolSeconds` 30 ·
`DefaultCode` 1688, read once by `DesignatorBehavior.Resolve`). `DesignatorBehavior` (`DeviceDesignator`, curated, `Requires = DeviceInfo`) ticks every frame:
POWER OFF ⇄ STANDBY · the duty cycle on **sim-time stamps** (`LaseFrom` / `CoolFrom` — a pause stands them still by construction, D-115; a lase that reaches its
limit cools from EXACTLY `LaseFrom + LaseSeconds`) · its own spot's answer to the current request (`LaserSpot.PointingSeq`, the S1c seq echo): the range, and
**`Designating`** = lasing ∧ the spot answers this lase ∧ not `Preview` ∧ time advances · CODE (STANDBY only) · LASE (STANDBY: a live frame lases, a paused one
**queues** it; LASING: stops) · RANGE (one pulse) · the received `TargetLocation` (S5b's `DeviceMessages.TryTake`, dropped while OFF) · `DeviceLooks.Follow` at 5° ·
**`LaserPointing { On, Band 2, Power 1, Seq, Code }`** — `LaserPointing` grew **`Code`** (`ushort`, R-4301; no pinned layout hash moved). ⭐ No second laser path: the
one `LaserSpotSystem` traces it, and `LaserLayer3D` draws it faint under night vision with no change (D-159; `LaserLayer3DTests` / `LaserBeamFrameRail` green).
**The HUD** (`DesignatorHudGizmo`, mockup 640 × 360 × 2): window + brackets, the reticle (red while lasing), name, STATE, CODE, the LASE lamp (blinks by frame count),
the lase timer under CODE, RANGE (`HudCue.RangeText` — `1 240 m`), the chips through `HudPanel.Button` (`StateOf`: lit while lasing or a lase is queued; greyed: all but
POWER while OFF, CODE outside STANDBY, LASE while COOLING), `queued` over LASE, and the received-target cue through the one `HudCue`. The sender line is one helper now,
**`HudCueSender`** (`Devices/`), used by the binoculars and the designator (ruling 9 — it was the binoculars' private method). `PossessionStation.SourceLook` names it
`LASER DESIGNATOR` (red crosshairs).
⚠ **Deviations, argued:** ① **CODE steps like an odometer** over the valid set (last digit fastest, each digit in its range 1 · 1–7 · 1–8 · 1–8: 1688 → 1711, 1788 →
1111 — 448 codes); one button cannot set a digit directly. ⇒ `dv-ltd-procedure` judges the default (1688 after POWER) and ONE step across the carry (→ 1711) instead of
"CODE to 1688" (1688 IS the default). ② **A RANGE pulse is band 2 with `Code` 0** — uncoded, so no seeker (SD-S6b) can take a ranging pulse for a designation; while
LASING the spot ranges continuously, so RANGE adds nothing then (its chip stays Normal — the mockup's panel 17; the press is harmless). ③ **LASE while LASING stops to
STANDBY, no cooling** (the duty limit is per lase, D-113's arrow); a stop in a pause is immediate (turning a laser off designates nothing); LASE pressed AGAIN in the
pause un-queues. ④ **The lase bar drains, the cool-down bar FILLS** (the share cooled) — exactly the mockup's numbers (42 s ⇒ 0.7; 19 s left ⇒ 0.35). ⑤ **`Designating`
in the device's memory** is what a scenario judges "no designation in pause" by — `LaserSpot` is `NoScenario` (the `field` cue cannot read it, S5b's rule); it is 0 on
EVERY paused frame, also the first one after a lase ran into the pause (before the muscle has written the spot `Preview`). ⑥ **The duty cycle is its own descriptor**
(`Gen.LaserDesignator`), not three fields on the generic `DeviceDefDto` — only a designator has one. ⑦ **No `DevicePanel`** — nothing in production reads it (the
memory is the device's one state, as the binoculars / drone station). ⑧ **The chips at the one `HudPanel` look, 22 px high, centred in the mockup's 26-px row** (as the
drone OSD); **the cue in `HudCue`'s three lines** (TARGET ◂ 14° · 1 240 m · from LASER RANGEFINDER (linked)), the S5b layout of panels 25–26, not panel 16's two lines —
one helper. ⑨ **OFF** (no mockup panel) draws the window, the name, STATE OFF (grey) and the chips (only POWER live). ⑩ The gold hover frame, the cursor and the LOOK hint
are the station adapter's (S5v) — context here, unchanged.
**Rails:** `Hrot.SimHost.Tests/DesignatorBehaviorTests` (9: the type, the code's stepping, the procedure per press and phase, the RANGE pulse, the queue in pause, a
lase running into a pause — laser on, no designation, the timer standing; end to end through the production registry, the device tick and the muscle — the lase meets
the marker live and is a Preview paused, the queued lase starts live; the rangefinder's SEND reaches the linked designator one tick late; 0 B per steady frame — all
also under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) · `Hrot.Player.Tests/Gizmos/DesignatorHudGizmoTests` (9: the rule, nothing un-operated / without
authority / another type, panels 16–19 texts / colours / anchors / chip states, OFF, cs-CZ, 0 B) · **`Hrot.Presentation.Tests/Map3D/DesignatorHudFrameRail`** (the
real frame of panels 16–19 under `xvfb-run -a`, each element measured at the mockup's anchor; laid beside the Chromium-rasterised mockup and checked by eye). 🔴
**Red-proved:** the code off the beam ⇒ 3 behaviour rails red · the cooling arm of `StateOf` ⇒ panel 18 red · the duty-limit branch ⇒ the procedure rail red.
**Scenarios** (`scripts/gen-devices-scenarios.py`): `dv-ltd-procedure` (17 rows: OFF → STANDBY (1688) → 1711 → LASING (meets the marker, a live designation) → the code
never changes outside STANDBY → never lasing past 60 s → COOLING (LASE refused) → STANDBY → paused: LASE QUEUED, nothing designated on any paused frame → the lase starts
at the first sample after the pause (the book samples every 0.25 s; the exact frame is the rails') and designates · the HUD shows LASING, COOLING, `queued`) and `dv-ltd-linked` (7 rows: the rangefinder ranges and SENDs; the designator holds the
marker's point within 2 m, its range, the sender; its HUD draws TARGET and "from LASER RANGEFINDER (linked)"). ⏳ **Not built:** `dv-stacked-ltd` (S5b judged stacking
by `dv-stacked-devices`; the designator stacked on the rangefinder needs no new code — a scenario row for later).

**SD-S6b AS BUILT (`2026-11-29`, branch devices-launch-control)** - the laser-guided bomb (D-116 - D-118); `dv-ltd-guided-bomb`, `dv-ltd-wrong-code` and `dv-ltd-no-lase` judge it.
**Built.** `Designations` (`FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/Designations.cs`, `[NotState]` muscle index, 0 B steady): rebuilt at the end of `LaserSpotSystem.Execute` and at `GuidedRoundSystem.Execute`, collecting every live (`Preview == 0`, `On != 0`, `Band == 2`, `Code != 0`, `PointingSeq == Seq`) spot `(Code, Point, Strength)` so paused previews never enter the index (R-4300); `Designations.TryBest` filters by PRF code, range (`LaserSpots.MaxRangeM`), seeker cone (`SeekerCos`) and clear line of sight (`!SightBlocked`), returning the strongest matching return. `GuidanceKind.Laser = 6` and `MissileDto.LaserCode` (`ushort`, copied onto `GuidedRound.LaserCode`, R-4301). `FireProcessingSystem` and `GuidedRoundSystem`: a falling bomb (`BallisticProjectile.Warhead & WarheadRound.Arc`) skips the air-to-air rocket `Motor(...)` branch so `BallisticsSystem` keeps full vertical gravity (`vel.Z -= Gravity * dt`); when `Designations.TryBest` finds a spot, `GuidedRoundSystem` solves the exact 3-D constant-speed quadratic ballistic intercept direction (`dp + 0.5 * g * u * UnitZ`) and turns `vel` toward it by at most `MaxG * Gravity / speed * dt` (`<= 2 g`); with no matching spot, `vel` is untouched and the bomb continues on its ballistic arc from where it is. TKB munition **6074** `GBU-12 Paveway II` (`TkbGbu12Bomb`, Mk-82 warhead + `MissileDto { Guidance = Laser, LaserCode = 1688, SeekerConeDeg = 30f, MaxG = 2f, MaxFlightSeconds = 60f }`) and aircraft **413** `A-10C (GBU-12)` (`Jet_AttackA10Gbu12`, `DefineAttackPlane` specific 2, signatures + RCS). Rails: `LaserGuidedBombTests` (2: `Designations` filtering / strongest / 0 B steady; GBU-12 150 m cross-track intercept `< 2 m` at `<= 2 g`, wrong code 1711 unsteered, mid-fall lase cut continues on exact `BombBallistics.Impact` arc). Scenarios: `dv-ltd-guided-bomb` (1688 lase steers 150 m onto `Designated Truck`), `dv-ltd-wrong-code` (1711 lase ignored -> lands on `Basket Truck` at `(600, 0)`), `dv-ltd-no-lase` (STANDBY -> lands on `Basket Truck`). Note: codebase-memory CLI hung on Windows allocator init during inventory, so symbol absence checks were grep-confirmed across all remote branches.

#### 3.13e SD-S5v — ✅ BUILT (`2026-11-28` — S5v-1 + S5v-2 AS BUILT at the end of this section): the VIRTUAL PANEL — a clickable HUD and the mouse/keyboard adapter for every device *(user, `2026-11-28`)*

🔒 User: *"I will need to control the device virtually, by keyboard presses (and/or) mouse clicks that generate button press player inputs — the HUD need to
show the buttons and when that device is focused the HUD should be clickable and when we click on a button area it should be converted into player IO panel
input as if physical button on physical replica was pressed … Also … how to turn the view from the device while observing using mouse as the default
mechanism if there is not physical tracker and no physical replica … When the device HUD is focused the mouse cursor should be allowed to point at buttons
and maybe when pressing accelerator keys (similar to free flight camera) the view could rotate … The same apply to binocular and basically to any other device
with HUD and some player inputs. In case of weapon sight HUD … such HUD has not device so no adapter required as the player's controller already moves/rotates
the camera."*

**INVENTORY** (`2026-11-28`): grep `InputCaptureBinding|ContextMenuBinding` (the meta-primitive family: `DebugPrimitiveShape.cs:16-22`; the gizmo interaction
manager's exclusive raw-input capture, `GizmoInteractionManager.cs:96-106`) · grep `SetCursorLocked|DeviceFrameSender|MouseButton` in `PossessionStation.cs`
(the device view LOCKS the cursor and maps LMB / RMB / the wheel to channels 0–3 by index, `:2076-2103`, S1d-3) · `MapCamera3D.cs:21-24` (the free camera:
*right-drag looks; W/A/S/D move only while the right button is held; a right CLICK stays the context menu*) · `FollowCameraDriver.cs:146` (RMB drags the
orbit) · `ViewCanvas` (`GizmoMap.Contracts/Primitives/ViewCanvas.cs:18-24`, the 1280×720 canvas `Fit` into the view). Coverage could not be checked.

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a device's buttons reach it as the press counters of ONE control frame per device, from any adapter | ✅ `DeviceFrameSender` (S1e-2; the station, the scripted station, the pad) | ✅ D-38 / SD-5 (*"the logic never knows which"*), D-29 (a replica maps the same channel numbers) |
| the station draws no device code; the HUD is gizmo primitives from the brain, kept per bound view | ✅ `HudScopes.Keep` / `DebugGizmoLayer.BoundSource` (S1d-1) | ✅ D-21 |
| a meta primitive can tell the station something without drawing (bindings, scopes) | ✅ `ContextMenuBinding`, `InputCaptureBinding`, `HudScope` | ✅ D-41 |
| today a device view LOCKS the cursor (pure look) and maps mouse buttons to channels by INDEX — a button's meaning is lost | ✅ `PossessionStation.cs:1854, :2076-2103` | ⛔ no design said "by index" — S1d-3's interim choice |
| the house convention for "rotate the view while a button is held" is the right button | ✅ `MapCamera3D.cs:21-24`, `FollowCameraDriver.cs:146` | `DESIGN_Map_3D_Mode.md` M8 (the free camera) |
| the proven solution | — | the CLICKABLE COCKPIT of flight simulators: each panel control is a hit zone bound to the SAME control id as the physical panel and the key binding; a mode switch between pointing (the cursor free) and looking (the cursor captured); hover highlights the control. ⭐ adopted: one id per control for every input source, hover, point/look modes; ⛔ rejected: 3-D cockpit hit meshes (our panels are flat HUD canvases) |

##### The classes

```mermaid
classDiagram
  class DebugPrimitiveShape { <<existing enum, grows>> + PanelButton (meta, protected, only inside a HudScope run) }
  class PanelButton { <<NEW meta primitive>> Element (kind + index, D-142) · canvas Rect · State (normal, lit, disabled) · Hotkey char }
  class HudPanel { <<NEW static, Fdp.Toolkits Gizmos>> Button(draw, channel, rect, label, state, hotkey) — draws the chip AND emits its PanelButton }
  class RangefinderHudGizmo { <<existing, changes>> MODE · POWER · MENU · SELECT · EXIT chips through HudPanel }
  class DesignatorHudGizmo { <<NEW S5c>> POWER · LASE · CODE · RANGE through HudPanel }
  class DroneStationHudGizmo { <<NEW S2d>> TAKEOFF · LAND · RTH · CAM through HudPanel }
  class IDevicePanelIo { <<AS BUILT, Fdp.Toolkits — THE panel IO seam>> Source · Encoder · OwnsLook · OwnsLatching — outputs: DevicePanel (lamps, values, text) }
  class VirtualPanelAdapter { <<NEW, station, Hrot.Presentation — implements IDevicePanelIo>> the HUD's PanelButtons + mouse (POINT / RMB LOOK) + keys (hotkeys, arrows) + gamepad }
  class ReplicaPanelAdapter { <<SD-S5, a node extension — implements IDevicePanelIo>> the physical replica's buttons, axes, tracker · its lamps from DevicePanel }
  class ScriptedPanelAdapter { <<AS BUILT: ScriptedStation implements IDevicePanelIo>> do: control press / click / axis / aim }
  class DevicePanelIoBinding { <<AS BUILT, Fdp.Toolkits, PossessionStation.PanelIo>> the primary per device (D-141) — no composing }
  class DevicePanelClick { <<AS BUILT, Fdp.Toolkits>> THE click: PanelButtons.Hit on the kept run, then the element pressed }
  class DeviceInputEvent { <<NEW, replaces DeviceFrameEvent>> Device · Source + priority · SourceSeq · Fields mask · absolute values · Presses list }
  class DeviceInputMerge { <<NEW, in DeviceTickSystem's ingest>> every event in order · presses bump the device's own counters · fields: last writer unless a higher priority held it (D-139) }
  DeviceInputMerge ..> DeviceInputEvent
  DeviceInputMerge --> DeviceInput : the merged state
  VirtualPanelAdapter ..> DevicePanelClick : LMB
  ScriptedPanelAdapter ..> DevicePanelClick : do click
  VirtualPanelAdapter ..|> IDevicePanelIo
  ReplicaPanelAdapter ..|> IDevicePanelIo
  ScriptedPanelAdapter ..|> IDevicePanelIo
  DevicePanelIoBinding --> IDevicePanelIo : the primary, one
  IDevicePanelIo --> DeviceInputEvent : sparse, its own changes
  class DeviceDefDto { <<AS BUILT>> Elements: Name · Kind · Positions · Range · Hotkey · Wheel (D-142) }
  class DeviceInputEncoder { <<AS BUILT, replaces DeviceFrameSender>> per source: what changed since its last event }
  class HudScopes { <<existing>> Keep — the bound run }
  class PossessionStation { <<existing, changes>> a bound device ⇒ the adapter owns the mouse; no cursor lock; LMB / RMB / wheel by INDEX retired }
  class Keymap { <<existing>> the device scope rows: hotkeys per bound type, RMB look, arrows }
  HudPanel --> PanelButton : emits in the scope
  RangefinderHudGizmo ..> HudPanel
  DesignatorHudGizmo ..> HudPanel
  DroneStationHudGizmo ..> HudPanel
  VirtualPanelAdapter ..> HudScopes : the kept run
  VirtualPanelAdapter ..> PanelButton : hit test, canvas coordinates
  VirtualPanelAdapter ..> DeviceDefDto : hotkeys, wheel roles
  VirtualPanelAdapter ..> Keymap : rows
  PossessionStation --> DevicePanelIoBinding : the devices it operates
```

*What the picture shows that prose hid: the button's rectangle and its channel are emitted by the SAME call that draws it, on the brain — so what the trainee
sees and what he can click cannot drift; and the station-side adapter is GENERIC: it never knows a device type, it reads hit zones and hotkeys and writes
the one frame every other adapter writes.*

##### The sequence — point and click, then look

```mermaid
sequenceDiagram
  participant U as mouse / keys
  participant A as VirtualPanelAdapter (station, the device's IDevicePanelIo)
  participant V as the bound view's kept HUD run
  participant F as DeviceInputEncoder (the adapter's own)
  participant D as the device (brain)
  D-->>V: HudScope run with PanelButton {LASE, rect, hotkey L} (S1d-1 path)
  U->>A: cursor over the LASE chip
  A->>V: hit test in canvas coordinates
  A->>A: hover ⇒ a station-local hover frame over the rect
  U->>A: LMB click
  A->>F: press element LASE (Button k) — the same counter a replica button bumps
  F-->>D: DeviceInputEvent ⇒ the device merges it (DeviceInputMerge) ⇒ its logic
  U->>A: RMB held + drag
  A->>A: LOOK: the cursor hidden and captured, the drag turns the look (the stacking root's, D-120)
  A->>F: the look
  U->>A: RMB released ⇒ POINT again, the cursor where it was
  U->>A: L pressed (the hotkey) ⇒ the same press as the click
```

*What the picture shows that prose hid: clicking, the hotkey, a gamepad button and a physical replica button all end as the SAME press counter of the
same channel — the device's logic cannot tell them apart, which is what makes a virtual panel a faithful stand-in for the replica.*

##### Decisions

| # | decision | why |
|---|---|---|
| D-122 | ⭐⭐ **a HUD button is emitted by the drawing call**: `HudPanel.Button(draw, channel, rect, label, state, hotkey)` draws the chip and appends a `PanelButton` meta primitive (channel, canvas rect, state, hotkey) inside the open `HudScope`; ⛔ a projector never emits a hit zone separately | the visual and the hit zone cannot drift (by construction); the station still runs no device code (D-21) |
| D-123 | ⭐⭐ **one generic station adapter, `VirtualPanelAdapter`** (an `IDevicePanelIo`, D-131), owns the mouse while a view is bound to a device: **POINT** is the default — the cursor is FREE (⛔ no lock), hovering a `PanelButton` frames it (station-local), LMB on it presses its channel; **LOOK** while RMB is held — the cursor is hidden and captured, the drag turns the look, release returns to POINT with the cursor where it was (the free camera's convention, M8). LMB on no button does nothing | 🔒 user; the clickable-cockpit pattern; the house's right-drag-to-look |
| D-124 | ⭐ **hotkeys**: each channel of a device type may name a key (`DeviceDefDto.Channels` entries gain `Hotkey`, e.g. designator P · L · C · R); the adapter declares them as device-scope keymap rows while that type is bound (shown and rebindable with the rest); the HUD chip shows the key. ⭐ The arrow keys turn the look in fine steps (no mouse needed); the wheel drives the channel a type names for it (`Wheel = ZOOM`), else nothing | keyboard-only operation; one id per control |
| D-125 | ⭐⭐ **one press, every source**: click, hotkey, pad button (D-103), a scenario's `press` (S1e-2) and a replica button (SD-S5) all bump the SAME channel counter through `DeviceFrameSender`. ⛔ RETIRES S1d-3's by-index mapping (LMB = 0, RMB = 1, wheel = 2 / 3) — the binoculars name the wheel for ZOOM IN / OUT instead | D-38, D-29: the logic never knows which |
| D-126 | ⭐ **what takes over the look**: a physical TRACKER bound to the device (D-50) owns its orientation — RMB-look and the arrows then do nothing for that device; a stacked device turns its ROOT (D-120). With neither, the mouse is the default (D-123) | 🔒 user: the mouse is the fallback when there is no tracker and no replica |
| D-127 | ⭐ **no adapter for a source that is not a device** — the weapon sight and the cockpit (SD-S8, D-66 / D-68) are moved by the possession controller as today; their HUDs carry no `PanelButton`s | 🔒 user |
| D-128 | ⭐ **every existing device HUD adopts it**: the rangefinder's MODE / POWER / EXIT chips (and MENU / SELECT), the drone station's TAKEOFF / LAND / RTH / CAM chips, the sight unit's POWER / ARM / FIRE / VIEW (panels 7–11) — redrawn through `HudPanel` (✅ panels 7–11 redrawn `2026-11-28`; ✅ panels 2–6 redrawn and BUILT by SD-S5v — the rangefinder's chips are its four ELEMENTS RANGE · MODE · MENU · SELECT, see S5v-2 AS BUILT ①; panels 12–15 still to redraw); the binoculars have no chips (the wheel zooms) | one pattern for every device (ruling 9) |
| D-129 | ⭐ **pause**: POINT, hover, clicks and LOOK all work in pause (observation and device-local state — R-4300); what a press DOES in pause is the device's rule (queued, refused) | the device decides, not the adapter |
| D-130 | ⭐⭐⭐ **the HUD is never a path into the device — every input goes through the PANEL IO** *(🔒 user, `2026-11-28`: "the HUD interaction needs to be routed via adapter to usual panel IO in case of fully virtualized device … no shortcuts desired (HUD->device logic), so the adapter can be replaced in case we have physical replica of the device")*. A click on a `PanelButton` is an INPUT EVENT of the virtual adapter, exactly as a pressed key on a replica is an input event of the replica adapter; the adapter turns it into the channel press of the device's control frame (`DeviceFrameSender`, `DeviceFrameEvent` → `DeviceInput`), and the device's logic reads only that. ⛔ No device logic, no device state and no HUD code is called from a click; ⛔ no second path (a HUD-to-device event, a direct component write) | a fully virtual device and a physical replica must be indistinguishable to the device — the replica then replaces the virtual adapter and nothing else changes |
| D-131 | ⭐⭐ **`IDevicePanelIo` — ONE adapter seam, ONE PRIMARY adapter per device at a station** *(refined by D-133: additional press sources join it)*: inputs (channel presses by TKB channel, axes, the look or a tracker's orientation / position) out through `DeviceFrameSender`; outputs (`DevicePanel`: lamps, values, text) in. Implementations: `VirtualPanelAdapter` (the HUD's buttons + mouse POINT / RMB LOOK + keys + gamepad — D-122–D-126), `ReplicaPanelAdapter` (SD-S5, a node extension), `ScriptedPanelAdapter` (S1e-2's scripted station re-homed onto the seam). `DevicePanelIoBinding` picks: a replica attached for that device ⇒ the replica, else the virtual adapter — ⭐ swapping one for the other is a binding change only | D-29 / D-38 made one: the replica and the keyboard were already meant to be interchangeable adapters; S1d-3 / S2a put the mapping INLINE in `PossessionStation` — this extracts it |
| ~~D-132~~ → D-133 | ⛔ superseded by the user (`2026-11-28`): the HUD stays clickable beside a replica — see D-133–D-136 | — |

🔒 User, `2026-11-28`: *"the HUD might still allow clicking the virtual buttons even when physical replica is connected, by sending event containing just that single button press to avoid overwriting another IO state coming from the physical IO. That might mean having multiple input adapters at once, or integrating the HUD ones as some kind of 'additional source' to the main adapter … pls analyze"*

| claim | code — how it IS | design |
|---|---|---|
| a device's input is ONE whole-state frame — four axes, sixteen PRESS COUNTERS, the tracker pose, Viewed | ✅ `DeviceControl.cs:17-29` | §3.4 |
| the device keeps ONLY the newest frame: `Seq` ≤ the last ⇒ dropped, else the whole frame replaces its input | ✅ `DeviceTickSystem.cs` ingest (S1b-2: *"newest Seq"*) | §3.4 |
| a press is a counter that MOVED against the device's own tracker; a re-based tracker fires nothing | ✅ `DevicePressTracker` / `DevicePressReader` (`DeviceControl.cs:32-43`) | R7-11 |
| a replica's LATCHING switch or rotary selector (a position, not a press) | ⛔ not modelled — channels are momentary counters only | ⛔ searched, none found (D-26 names channels, not their kind) |

| option | verdict — the one fact that decides it |
|---|---|
| **A** two adapters, each sending its own full frame | ⛔ each sender has its own `Seq` and its own counters: the device keeps only the newest frame, so the HUD's frame **wipes the replica's axes and look**, the counters jump between two series (**phantom presses**), and frames from the lower-`Seq` sender are dropped outright |
| **B** the HUD sends a separate press-only event (`DevicePressEvent { device, channel }`) beside the replica's frame | ⚠ works, but it is a **second input path INTO every device** (the ingest merges two kinds; their order within a frame is undefined; replay records two input kinds) — the device would again know *where* a press came from, which D-125 / D-130 rule out |
| **C** ⭐ **one frame per device, COMPOSED at the station from several SOURCES** | ✅ the effect the user asked for — a HUD click is "just that single press" and overwrites nothing — with ONE frame, ONE `Seq`, ONE counter per channel, so the device and the wire are unchanged |

| # | decision | why |
|---|---|---|
| D-133 *(⛔ superseded by D-137 / D-138 — the device merges sparse events; kept for the record)* | ⭐⭐ **the panel IO is ONE composed frame per device** (`DevicePanelIoBinding` owns the device's `DeviceFrameSender` slot); **several input sources contribute to it at once**: the PRIMARY adapter (the replica, or the virtual adapter when there is none) and any number of ADDITIONAL press sources (the HUD's clickable buttons, the keyboard hotkeys, the gamepad) | option C above; the device never sees a source |
| D-134 *(⛔ superseded by D-138 / D-139)* | ⭐⭐ **merge rules, by field**: **momentary presses are ADDITIVE** — a source reports *"channel k pressed"* and the binding bumps the frame's ONE counter for k (two sources pressing in one frame = two presses); **axes, the look / orientation, the position are SINGLE-OWNER** — a tracker, else the replica, else the virtual adapter's mouse / arrows / stick; a non-owner's value for that field is ignored; **Viewed** is the station's (the view) | presses compose without loss; a continuous value has exactly one writer, so nothing is overwritten |
| D-135 | ⭐⭐ **a LATCHING control has ONE owner**: a channel the type declares `Latching` (a switch or a rotary position — `DeviceDefDto.Channels` gains `Kind = Momentary \| Latching`) takes its position from the replica when one is bound; its HUD chip is then drawn but not clickable (a click would put the device in a state the physical switch does not show). With no replica, the virtual adapter owns it and a click toggles it. Momentary chips stay clickable beside a replica | the one real conflict a second source can create: the device and the hardware disagreeing about a switch's position |
| D-136 | ⭐ **the replica's hardware lamps follow the device whoever pressed** — a HUD click that powers the device on lights the replica's POWER lamp through `DevicePanel` like any other change (D-28) | one state, two pictures (D-30) |

🔒 User, `2026-11-28`: *"have you analyzed the path when input frame does carry just changes, not a full state? that would allow sending inputs of whatever type
independently from whoever, last one winning."*

| claim | code — how it IS | design |
|---|---|---|
| an interaction EVENT crosses nodes Reliable + KeepAll (a burst is never collapsed to one sample) | ✅ `FireInteractionMessages.cs:27-31, :91, :279` (CE-3095: *"with no `[DdsQos]` the reader kept ONE sample"*) | the interaction transport (§3q) |
| the device ingest keeps ONE frame per device per frame (newest `Seq`) | ✅ `DeviceTickSystem.cs` ingest | §3.4 |
| the press counter is the SENDER's today | ✅ `DeviceFrameSender` bumps it | D-72 |

| option | verdict — the fact that decides it |
|---|---|
| **C** (D-133) one full frame composed at the station | ⚠ correct, but every source must live on the ONE node that composes — a replica served by another machine, an instructor's console or a script elsewhere cannot press |
| **D** ⭐ **sparse input events, merged by the DEVICE** — each source sends only what it changed, the device applies every event in order | ✅ sources become fully independent and any node may send (the transport is reliable and keeps every event, CE-3095); the merge is ONE place, the device ingest every device already runs. ⚠ "last one wins" alone is NOT enough for a CONTINUOUS value two sources send at once (a tracker every frame, the mouse when moved ⇒ the look flickers) — it needs a priority (D-139) |
| **pure deltas for continuous values** ("+3° yaw") | ⛔ a lost or duplicated delta drifts for good, and a late operator has no base — continuous values are sent as ABSOLUTE values of the changed FIELDS, not as differences |

| # | decision | why |
|---|---|---|
| D-137 | ⭐⭐ **SUPERSEDES D-133 / D-134's station composition — the input is SPARSE EVENTS**: `DeviceInputEvent { Device · Source (id + priority) · SourceSeq · Fields mask · the present fields' ABSOLUTE values (axes, orientation, position, latching positions, Viewed) · Presses (a short list of channels pressed) }`, sent by ANY source from ANY node through the same transport; ⭐ each source sends only what changed since its own last event | the user's path; independence of sources |
| D-138 | ⭐⭐ **the DEVICE merges, in its ingest** (`DeviceTickSystem`, once per frame, every event in arrival order — ⛔ no longer newest-only): a PRESS bumps the device's OWN counter for that channel in `DeviceInput` (the device owns the counters now, so presses from any number of sources add up and `DevicePressReader` is unchanged); a FIELD is written per field | one merge, on the device's node; the recorded `DeviceInput` stays the merged state, so replay is exact |
| D-139 | ⭐⭐ **per field, last writer wins — UNLESS a higher-priority source wrote it within `HoldSeconds` (0.5 s wall)**: tracker 3 > replica 2 > virtual (mouse, keys, pad) 1 > script 1. A live tracker keeps the look; the mouse takes it the moment the tracker goes quiet | "last one wins" without the flicker of two live writers |
| D-140 | ⭐ **self-healing**: a source re-sends its owned continuous fields at 1 Hz and at once on (re)bind, a new operator epoch, or a seek; a newly operated device starts from rest values (R7-11's clean input) | a late or restarted source never leaves a stale field |
| D-141 | ⭐ **what stays**: one `DevicePanelIoBinding` per device at a station still picks WHICH sources are live there (the replica, else the virtual adapter; the HUD clicks and hotkeys always) — it no longer composes; D-135 (a latching control owned by the replica, its chip not clickable beside it) and D-136 (the lamps follow whoever pressed) stand. ⭐ A bonus: an instructor's console may press a trainee's device button as one more source | the binding is a policy, the device is the merge |


##### The input event's encoding — how an input ELEMENT is identified *(user, `2026-11-28`: "how will we encode the input events, what that event could look like? we need to identify the input element somehow")*

| claim | code — how it IS | design / proven solution |
|---|---|---|
| a device type already NAMES its press channels, the index is the wire | ✅ `DeviceDefDto.Channels` (`List<string>`) + `ChannelOf(name)` (`DeviceDefDto.cs:23, :52`) | ✅ D-26 / D-29 (*"channel MEANING is TKB data … the wire is the same for every device"*) |
| the input today is a fixed frame: 4 axes, 16 press counters, a pose, Viewed | ✅ `DeviceControl.cs:17-29, :68-82` | §3.4 |
| buttons are presses only — no held level, no switch position | ✅ (counters only) | ⛔ D-135 needs a latching position; a hold-to-range button needs a level |
| the proven solution | — | **USB HID**: a device publishes a DESCRIPTOR listing its elements (usage, kind, range) and its REPORTS carry values keyed by the element's place in that descriptor; **MIDI**: sparse CHANGE messages keyed by a control number (note on / off, control change = value). ⭐ adopted: the descriptor = the TKB type's element list, the change = (kind, element index, value); ⛔ rejected: HID usage pages (our meanings are per device type, not universal) |

**The descriptor — the device type declares its elements** (`DeviceDefDto.Elements`, replacing the bare `Channels` name list; every index is the element's place within its KIND, so the wire stays small):

```
Elements:                                   kind      index  extra
  { Name: "POWER", Kind: Switch,  Positions: 2, Hotkey: "P" }   Switch   0      OFF/ON — latching (D-135)
  { Name: "LASE",  Kind: Button,  Hotkey: "L" }                 Button   0
  { Name: "CODE",  Kind: Button,  Hotkey: "C" }                 Button   1
  { Name: "RANGE", Kind: Button,  Hotkey: "R", Wheel: false }   Button   2
  { Name: "SLEW X",Kind: Axis,    Range: [-1, 1] }              Axis     0
```

**The event — `DeviceInputEvent`** (unmanaged, fixed size, event id 5204 reused — R-4301; one interaction-union arm on the wire):

```mermaid
classDiagram
  class DeviceInputEvent {
    <<NEW, unmanaged, ~112 B, replaces DeviceFrameEvent>>
    long Device «network id»
    uint Station «StationId — node + seat»
    byte Source «Virtual 1 · Script 1 · Replica 2 · Tracker 3 · Instructor 1 — the PRIORITY is the kind (D-139)»
    byte Count «changes used, ≤ 8»
    byte PoseMask «bit0 Orientation · bit1 Position · bit2 Viewed present · bit3 Viewed value»
    uint SourceSeq «per (Station, Source), monotonic»
    Quaternion Orientation
    Vector3 Position
    InputChange Changes[8]
  }
  class InputChange {
    <<NEW, 8 B>>
    byte Kind «ButtonDown · ButtonUp · Switch · Axis · HeldSnapshot»
    byte Element «the index within its kind, from the descriptor»
    ushort Count «ButtonDown: presses coalesced in this frame · else 0»
    float Value «Switch: the position · Axis: −1…1 · HeldSnapshot: the 16-bit held mask»
  }
  class DeviceDefDto { <<existing, grows>> Elements: Name · Kind · Positions · Range · Hotkey · Wheel }
  class DeviceInput { <<existing, grows R-4301>> Axes 4 · Presses 16 (the device's own counters) · Held 16-bit · Switches 8 · Orientation · Position · Viewed · per-field writer + time (D-139) }
  DeviceInputEvent *-- InputChange
  InputChange ..> DeviceDefDto : Element = an index in it
  DeviceInputEvent ..> DeviceInput : merged into (D-138)
```

*What the picture shows that prose hid: an element is never a string on the wire — it is (KIND, INDEX) into the type's descriptor, exactly as a HID report or a MIDI
control number; the NAME lives once, in the TKB type, where the HUD's chip, the hotkey, the replica's pin map and the scenario's `press "LASE"` all look it up.*

| example | the event |
|---|---|
| a HUD click on LASE (the virtual adapter) | `Source Virtual · Count 2 · [ButtonDown Button0 ×1, ButtonUp Button0]` — a click is a press and a release |
| the replica's RANGE held down, then released 2 s later | `Source Replica · [ButtonDown Button2 ×1]` … `[ButtonUp Button2]` — the device sees a press and `Held` bit 2 for the 2 s |
| the replica's POWER switch turned ON | `Source Replica · [Switch Switch0 = 1]` |
| a tracker every frame | `Source Tracker · PoseMask Orientation · Orientation = q · Count 0` |
| the scenario's `do: control {"press": "LASE"}` | the script source looks up `LASE` in the descriptor ⇒ `[ButtonDown Button0, ButtonUp Button0]` — the SAME bytes a HUD click makes |
| the 1 Hz heal of a replica (D-140) | `Source Replica · [HeldSnapshot = mask, Switch Switch0 = 1, Axis Axis0 = 0.12]` |

| # | decision | why |
|---|---|---|
| D-142 | ⭐⭐ **an input element is (KIND, INDEX) into the device type's descriptor** — `DeviceDefDto.Elements` (name, kind `Button` / `Switch` / `Axis`, positions, range, hotkey, wheel role); the index counts within its kind; ⛔ names never cross the wire; a type that changes its elements re-indexes (R-4301) | HID / MIDI; D-26's "meaning is data" extended from presses to every element |
| D-143 | ⭐⭐ **`InputChange` (8 B) — five kinds**: `ButtonDown` (a press — the device bumps its own counter by `Count` and sets the held bit), `ButtonUp` (clears the held bit), `Switch` (a latching position), `Axis` (an absolute value), `HeldSnapshot` (all held bits, for the heal); ⭐ the POSE (orientation, position, Viewed) rides a fixed block with a mask, not changes (16 + 12 B do not fit 8) | presses AND levels (hold-to-range, a trigger held) — the current counters-only frame cannot say "held"; a lost `ButtonUp` heals at the next snapshot (D-140) |
| D-144 | ⭐ **one event carries ≤ 8 changes**; more in one frame ⇒ a second event, the same frame, the next `SourceSeq` — the device applies them in order | fixed size, 0 B, one union arm |
| D-145 | ⭐ **the source is (Station, Source kind)**; the priority of D-139 IS the kind (Tracker 3 > Replica 2 > Virtual = Script = Instructor 1), so no separate field can disagree with it; `SourceSeq` per source lets the device drop a duplicate and log a gap | one fact, one place |
| D-146 | ⭐ **every adapter shares ONE encoder** (`DeviceInputEncoder`: name → (kind, index) from the descriptor, coalescing a frame's changes) — the HUD's `PanelButton` carries the (kind, index) it was drawn with, the replica's pin map names elements, a scenario names elements; ⛔ no adapter hand-builds an index | the HUD, the replica and the script cannot address the same element differently |

##### Rails and scenario rows

Rails: `HudPanel.Button` emits exactly one `PanelButton` inside the scope with the drawn rect (0 B) · the adapter's hit test in canvas coordinates at two view
sizes (the `ViewCanvas.Fit` letterbox) · click = hotkey = pad = scripted press (one counter) · RMB-look captures and restores the cursor · a tracker-owned device
ignores RMB-look · a frame rail per HUD with the hover frame drawn (fidelity, R-4146). Scenario rows: `dv-menu-and-modes` and `dv-ltd-procedure` gain a
`do: click {"station": 1, "button": "LASE"}` variant that must give the SAME `memory` rows as `press` — ⭐ a new `do: click` row of the S1e-2 grammar that
clicks the named button's rect through the adapter (the HUD is the path under test).

##### Slice

**SD-S5v** — `PanelButton`, `HudPanel`, the `IDevicePanelIo` seam with `DevicePanelIoBinding`, the `VirtualPanelAdapter` (the station's inline device mapping and the pad rows moved INTO it), the scripted station re-homed onto the seam, the hotkeys and wheel roles, the retirement of the by-index mapping, the rangefinder's chips redrawn (D-122–D-132). ⭐ Rails: a test adapter swapped in for the virtual one drives the device identically (D-131); a replica's events + a HUD click in the same frame ⇒ both presses counted on the device, the replica's axes and look untouched; a tracker holds the look against the mouse for 0.5 s; a lost source heals at 1 Hz (D-137–D-140); a latching chip is not clickable beside a replica (D-135). Before SD-S5c (the designator draws its chips through it) and alongside SD-S2d (the drone OSD's chips).

⭐ **S5v-1 AS BUILT (`2026-11-28`)** — the SPARSE input path, no UI change. **The descriptor** (D-142): `DeviceDefDto.Elements` (`DeviceElementDto`: `Name`,
`Kind` = `Button` / `Switch` / `Axis`, `Positions`, `Min` / `Max`, `Hotkey` — an `EditorKey` name, `Wheel` = `None` / `Up` / `Down`) replaces `Channels`;
`TryElement` / `ButtonOf` / `ElementAt` / `CountOf` (the index counts within the kind). TKB 640: RANGE `R` · MODE `O` · MENU `P` · SELECT `Enter` (keys the
operator does not need through a device — R next round, O the shoulder view; P and Enter free; ⛔ M / B / J / Esc are never shadowed); 641: ZOOM IN `Equals` +
wheel Up, ZOOM OUT `Minus` + wheel Down. `RangefinderBehaviorTests.S1e1_…` pins names, hotkeys and the wheel roles to the behaviours' constants. **The event**
(D-143 – D-145): `DeviceInputEvent` (event 5204, `PossessionEventIds.DeviceInput`; ⛔ `DeviceFrameEvent` and `DeviceFrameSender` deleted) = `Device`, `Station`,
`Source` (`DeviceInputSource` Virtual · Script · Instructor · Replica · Tracker — `DeviceInputSources.Priority` 1 · 1 · 1 · 2 · 3), `Count`, `PoseMask`
(orientation · position · Viewed present · Viewed on), `SourceSeq`, the pose block, `InputChanges` ×8 of `InputChange` (8 B). ⭐⭐ **Registered on EVERY world at bootstrap** (`HrotSharedComponentRegistry`, beside the body's `OperatorControlFrameEvent`, with `DeviceMessageEvent`; ui `CE-1993`, `2026-11-30`) — ⛔ never only lazily by `DeviceTickSystem`: the threaded presentation world A copies S's bus registrations ONCE at compose, before the tick's first run, and the encoder's `Flush` publishes nothing on a bus that does not know the event ⇒ 🔴 measured: every HUD click and hotkey of the threaded editor (the default) was dropped (rail `PossessionStationTests.CE1993_*`). **The encoder** (D-146):
`DeviceInputEncoder` — an adapter STAGES per device (`Press` by index or by NAME through `Encode`, `Hold`, `SetSwitch`, `SetAxis`, `SetOrientation` /
`SetWorldLook`, `SetPosition`, `SetViewed`); `Flush` sends each device ONLY its changes, ≤ 8 per event (more ⇒ the next event, the next seq), the pose on the
first; a momentary press = `ButtonDown ×n` + `ButtonUp` in one event; a held level going down = one press. **The merge** (D-138 / D-139): `DeviceInputMerge`, run
by `DeviceTickSystem`'s ingest for every event IN ORDER (the HeldBy / Operated gates unchanged); a `ButtonDown` ADDS to the device's own counter (so
`DevicePressReader` is unchanged); a field (axis, switch, orientation, position) is last-writer-wins unless a higher priority wrote it within 0.5 s (wall);
a duplicate `SourceSeq` is dropped. **`DeviceInput`** (R-4301): `DeviceControl` grew `Held` (16 bits) and `Switches` (×8), lost `BodyOffset` (no reader) and
the frame `Seq`. **Adapters**: `PossessionStation` (Virtual), `ScriptedStation` (Script — a switch steps from the device's merged position) and the pad rows
write through the encoder. ⚠ **Deviations, argued:** ① the per-field writer + time and the per-source seq are the MERGE's own state, NOT fields of
`DeviceInput` — `DeviceInput` is recorded and hashed by every golden, and a wall time in it would make each run's recording differ (S1e's frame-paced lesson);
the merged values alone replay exactly. ② `HeldSnapshot` speaks only for the bits its source holds (`Count` = that mask): an unscoped snapshot from the
virtual source would clear a replica's held button every heal. It is therefore not priority-held. ③ `SourceSeq` is process-wide monotonic, so a NEW encoder of
the same (station, source) — a re-possess builds a new driver — never restarts below the device's last; the merge also forgets a device whose input was
cleared (a new operator). ④ `Device` is a local `Entity` and the event rides the local bus — SD-C re-keys it by network id. ⑤ The heal (1 Hz + at once on a new
device or operator epoch) re-sends only what the source OWNS (switches / axes it set, its held buttons, the pose it set). Rails (`DeviceOperatorTests`,
red-proved: the counter SET instead of added, the hold disabled): `SDS5v_TwoSourcesPresses_AddUp_…`, `…_HoldsAField_ForHalfASecond`,
`…_ALostButtonUp_HealsOnTheSnapshot`, `…_ADuplicate_IsDroppedBySourceSeq`, `…_TheEncoder_SendsOnlyChanges_AtMostEightPerEvent`, `…_AllocatesNothing`. Scenarios: the six SD-S1 device scenarios judge that the merged input is unchanged in meaning.

⭐ **S5v-2 AS BUILT (`2026-11-28`)** — the VIRTUAL PANEL. **The hit zone** (D-122): `DebugPrimitiveShape.PanelButton = 17` (Meta ⇒ protected, never drawn,
skipped by every drawer through `PrimitiveKind.IsMeta`, never the map's pick); payload `PanelKind` @24, `PanelElement` @25, `PanelState` @26
(`PanelButtonState` Normal · Lit · Disabled), `PanelHotkey` @28 (an `EditorKey`), `PanelX / Y / W / H` @32–44 (canvas px). ONE writer and reader,
**`PanelButtons`** (GizmoMap.Contracts: `Make`, `Contains`, `Hit` — the topmost, `Find`, `ToCanvas` — the inverse of `ViewCanvas.Fit`, `CentreOnView`).
**`HudPanel.Button`** (Fdp.Toolkits Gizmos) draws the chip — fill, label, hotkey key box (`HudPanel.Badge`: a letter itself, Enter ⇒ ENT, Equals ⇒ =) —
AND appends its PanelButton in the same call. **The seam** (D-130 / D-131): `IDevicePanelIo` (`Source`, `Encoder`, `OwnsLook`, `OwnsLatching`),
`DevicePanelIoBinding` (`Attach` / `Detach` a primary per device, `VirtualIsPrimary`, `LookOwnedElsewhere`, `LatchingOwnedElsewhere`, `Flush` of every
attached encoder — a policy, never a composer), `DevicePanelClick` (THE click: `Hit` on the view's kept run, then `Press` the element — a button pressed, a
switch stepped from the position the DEVICE holds; a latching chip refused while another source owns latching) and `DeviceTypes.Of` (the one descriptor
lookup; `ScriptedStation.TypeOf` now calls it). **`VirtualPanelAdapter`** (Hrot.Presentation, owned by `FpsCameraDriver`; `PossessionStation.PanelIo` is the
station's binding): while a view shows a device — POINT (the cursor free, `Hovered` = the PanelButton under it, LMB = the `Fire` press row clicks it), LOOK
while RMB is held (the `Zoom` hold row: the cursor captured, the drag is the look delta the driver turns by; released ⇒ `SetMousePosition` back where it was —
a new default member of `IInputProvider`, raylib's), the arrows (device-place Axis rows `fps.device.look.x / y`, 2 px / frame), the type's hotkeys
(`EmbodiedKeys.DeclareDeviceType`: Press rows in the TYPE's own place `Embodied device · <type name>`, innermost in the chain — `KeymapReader.Inner` now walks a
chain of ≤ 4 inner places, so R is RANGE through a rangefinder, not the next round), the wheel's roles, the pad (S2a's rows, unchanged). A tracker
(`OwnsLook`) stops RMB-look and the arrows; an attached primary takes the look and the axes, the virtual panel still clicks and presses (D-141). The station
draws the hover frame (`DrawPanelHover`, gold; grey when refused), 15 % of the chip's height outside it. **By-index retired** (D-125): the `fps.device.button.2`
row (RMB press) and `EmbodiedKeys.DeviceButton` are gone; RMB is LOOK only. **The rangefinder** (D-128): four chips in a right-hand column (`ChipX` = 446 − 78,
`ChipY` = 124, pitch 24, mockup px) — RANGE lit while ranging, MENU lit while open, SELECT greyed while closed. **The grammar**: `do: click {"station": 1,
"button": "<NAME>"}` — `ScriptedStation.Click` encodes the name, finds the chip's PanelButton in the HUD run a bound view keeps (the published gizmo frame,
the headless gate touched; a scenario with a click keeps the feed drawing like one with a `hud` row) and clicks its CENTRE through `DevicePanelClick` — a
chip the HUD does not draw cannot be clicked. `dv-menu-and-modes-click` = `dv-menu-and-modes`' rows by clicking. ⚠ **Deviations, argued:** ① the
rangefinder's chips are its four ELEMENTS (RANGE · MODE · MENU · SELECT); the menu line (MODE / POWER / EXIT) stays the menu's DISPLAY — POWER and EXIT are
menu items, not elements of type 640, and a PanelButton IS an element (D-142); the chips sit in a right-hand column because the bottom-right row is the
menu line's (mockup panels 2–6 redrawn to it first, R-4143). ② `IDevicePanelIo` / the binding / the click live in Fdp.Toolkits, not Hrot.Presentation: the
scripted station (Hrot.Editor) is one more source and shares the click; ⛔ no separate `IDevicePressSource` — the virtual panel is always live for presses
(D-141) and the binding names only the primary. ③ The scripted click goes through the shared click core with the SCRIPT source's encoder, not through a
`VirtualPanelAdapter` instance (the headless editor has no mouse) — the HUD's PanelButton and the hit test are still the path under test. ④ LMB and RMB REUSE
the `Fire` press and `Zoom` hold rows (S1d-3's lesson: a second row on one chord in one hat is a conflict). ⑤ The pad stays by index (S2a D-103) — only the
MOUSE by-index mapping is retired. ⑥ A disabled chip still presses (the device decides, D-129); a refused latching chip is framed grey. ⑦ No LOOK hint and
no hand cursor shape (the input provider has no cursor-shape member; the xvfb frames carry no OS cursor) — the hover frame is the POINT cue. ⑧ The hover
frame's margin is relative to the chip's height (the station does not know a HUD's mockup scale). Rails: `PanelButtonsTests` (5), `PrimitiveKindTests`
(the row), `RangefinderHudGizmoTests.SDS5v_*` (2), `PossessionStationTests.SDS5v_*` (5 — click = hotkey = pad = wheel, RMB-look capture / restore + arrows,
a tracker stops RMB-look and an attached adapter drives the device, the latching rule, 0 B), `ScenarioChecksTests.SDS5v_AScriptedClick_…` (a click is the
same bytes as a press), the S1d-3 rail updated (LMB presses nothing off a chip), the frame rails `RangefinderHudFrameRail` (chips labelled / lit / greyed, key
boxes) and `DevicesViewFrameRail` (the hover frame) — red-proved: no PanelButton emitted, the click's hit test skipped, `LookOwnedElsewhere` false, no cursor
return, the latching refusal dropped. **Scenarios** (R-4277): the seven device scenarios 7 / 7 pass; `dv-menu-and-modes-click`'s
golden is BYTE-IDENTICAL to `dv-menu-and-modes`' (but the name) — a click IS a press (D-125); six goldens re-captured hash-only — 23 `DeviceInput` hash
lines and nothing else (S5v-1's layout, R-4301; the visible compare never saw them): `dv-menu-and-modes`, `dv-paused-operation`, `dv-range-targets`,
`dv-replay-hud`, `dv-switch-devices`, `dv-vehicle-station`.

#### 3.13f SD-S4c — RWS HALF BUILT `2026-11-28` (see SD-S4c AS BUILT above; the 9K11 box and RemoteOperated wait for S4b) - READY-TO-BUILD (mockups 20–23 drawn): a CONTROL UNIT that operates weapons it is not mounted on — the remote launcher box and the remote weapon station *(user, `2026-11-28`)*

🔒 User: *"how a control unit device (which might not be a weapon itself) operates the launcher the device is connected to — how it initiates the launch, how it
writes the steering inputs to the weapon (which might be another entity)"* · *"the 'launcher' could be also a firearm like MG mounted on a remote weapon station
which we also would like to train how to operate (it has some kind of HUD as well) so this fits the 'remote launcher operated from the box' case … yes please
design it"*.

**INVENTORY** (`2026-11-28`): grep `RWS|RemoteWeapon|CROWS|Protector` (the sentry gun's `7.62mm_RWS` mount, `NedTkbCatalog.cs:545`; no console, no remote
station type) · `DESIGN_Weapon_Systems.md` §4c (an automatic turret fights on its own) · grep `FiresPerPress` (`WeaponBrainProfiles.cs:71`, read by
`OperatorControlBehavior.cs:305`) · `TurretPose` (`Combat/Components/TurretPose.cs:13`, replicated as `EntityTurretPose`) · this design's §3.13 / §3.13b / §3.13c
(`FireControl`, `FireControls.Of`, `RemoteControl` + `RemoteControls`). Coverage could not be checked.

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| an UNCREWED weapon system is its OWN controller and fires its mount through its own weapon brain | ✅ `WeaponSystems.ControllerOf` (`:41-60`) | ✅ `DESIGN_Weapon_Systems.md` §4c (*"ControllerOf(sentry) = the sentry itself ⇒ fires its mount 0"*) |
| an automatic weapon fires while the trigger is HELD; a launcher fires per press | ✅ `WeaponBrainProfiles.FiresPerPress` (`:71`), `OperatorControlBehavior.cs:305` | CE-1079 |
| a weapon's brain slews its turret toward a point and the MUSCLE turns it at its rates; the pose replicates | ✅ `AimAndFireParams.Point` → the weapon task → `TurretPose` (`EntityTurretPose`) | `DESIGN_Weapon_Systems.md` §2 |
| a device driving another entity writes a component on ITSELF that the other's own brain reads | ✅ the §3.13 / §3.13c pattern | D-76, D-104 |
| a fire-control device is found only when MOUNTED in a station of the weapon | ✅ `FireControls.Of` as designed (D-85) | ⛔ a separate box was not covered — D-79 left it "not in any slice" |
| the proven solution | — | a remote weapon station (CROWS, Protector) and a wire-guided launcher box (the 9S415 of the 9K11, up to four launchers on cables): the console SLEWS the weapon by a stick (rate control), sees through the WEAPON's sight camera, selects the weapon, arms, and fires (held trigger for a gun, a press for a missile); the turret's own drives lag the command. ⭐ adopted: rate slew, the view from the weapon's sight, select, arm, the two trigger kinds; ⛔ rejected: stabilisation and ballistic-computer modelling (no training need named) |

##### The classes

```mermaid
classDiagram
  class ControlledEntities { <<NEW, unmanaged, replicated, on the device, authored>> Entity[4] — what this device commands (weapons, or a drone) }
  class ControlledBy { <<NEW, serial pre-pass index>> Of(entity) → the device commanding it }
  class FireControl { <<§3.13b, grows R-4301>> + Selected 0-3 · Trigger held · LayDir · Zoom · FireMode SINGLE/BURST/AUTO (D-157) }
  class FireControls { <<§3.13b, changes>> Of(weapon) = mounted in its station, else ControlledBy.Of(weapon) }
  class RemoteOperatedBehavior { <<NEW, the WEAPON's brain>> paired and selected: lay the turret along LayDir · fire on LaunchSeq (per press) or while Trigger (held) · else hold }
  class ControlUnitBehavior { <<NEW device, Hrot.AI.Behaviors/Devices/ControlUnit>> POWER · SELECT · ARM · FIRE · MODE (3-position switch) · ZOOM · VIEW · the stick slews LayDir (rate) }
  class ControlUnitHudGizmo { <<NEW, HUD family>> panels 20-23 }
  class DeviceView { <<§3.13c>> + Mode WeaponSight: the camera on the weapon's sight (its TurretPose) }
  class WeaponSystems { <<existing>> ControllerOf — an uncrewed weapon is its own }
  class OperatorControlBehavior { <<existing, §3.13b D-94>> a crewed weapon's possessed gunner fires from its fire control }
  class RemoteControl { <<§3.13c, changes>> Vehicle moves into ControlledEntities[0] }
  ControlUnitBehavior --> FireControl : self only
  ControlUnitBehavior --> DeviceView : self — WeaponSight of the selected weapon
  ControlUnitBehavior ..> ControlledEntities : its weapons
  ControlledBy ..> ControlledEntities : built in the serial pre-pass
  FireControls ..> ControlledBy
  RemoteOperatedBehavior ..> FireControls : my console
  RemoteOperatedBehavior ..> FireControl : reads, tick-start view
  RemoteOperatedBehavior ..> WeaponSystems : I am my own controller
  OperatorControlBehavior ..> FireControls
  ControlUnitHudGizmo ..> FireControl
  RemoteControl ..> ControlledEntities : the drone station uses it too
```

*What the picture shows that prose hid: there is still exactly ONE controller per weapon and the device still holds no weapon channel — an uncrewed weapon's OWN brain
fires it, a crewed weapon's gunner fires it, both from the same `FireControl`. The pairing is ONE component that the drone station shares (`ControlledEntities`),
found by ONE index (`ControlledBy`).*

##### The sequence — slew, select, fire

```mermaid
sequenceDiagram
  participant K as stick / mouse / keys (station, the console's panel IO)
  participant C as ControlUnitBehavior (console device)
  participant W as RemoteOperatedBehavior (the selected weapon's brain)
  participant M as muscle (turret drives, fire, flight)
  participant V as station view (DeviceView WeaponSight)
  K->>C: POWER · SELECT 2 · ARM (sparse input events, §3.13e)
  K->>C: the stick (or RMB look) — a slew RATE
  C->>C: LayDir += rate × dt (live frames only) · FireControl {Selected 2, LayDir, Ready}
  W->>W: ControlledBy ⇒ my console · selected = me ⇒ AimAndFire Point = along LayDir
  W->>M: the existing weapon task ⇒ the turret slews at ITS rates (lags the command)
  M-->>V: TurretPose (replicated) ⇒ the camera on the weapon's sight
  K->>C: FIRE held (a gun) — or pressed (a launcher)
  C->>C: Trigger = 1 while held · or LaunchSeq + 1
  W->>M: fire: held while Trigger (automatic) · once per LaunchSeq (FiresPerPress)
  M->>M: a guided round: GuidedRound.Device = the console (seq echo, D-95) · its guide line = the weapon sight's line
  Note over C,W: paused: SELECT / ZOOM / VIEW act · the lay and the trigger are frozen (D-78, D-83) · nothing turns or fires
```

*What the picture shows that prose hid: the console commands a DIRECTION, the weapon's own drives decide how fast it gets there, and the trainee watches through the
WEAPON's sight — so the lag of a real remote station is trained, not hidden.*

##### Decisions

| # | decision | why |
|---|---|---|
| D-147 | ⭐⭐ **one pairing for every "device commands an entity"**: `ControlledEntities { Entity[4] }` on the device (scenario- or preset-authored); `ControlledBy.Of(entity)` an index rebuilt in the brains' serial pre-pass (R-4212). ⭐ The drone station's `RemoteControl.Vehicle` (D-105) moves into it — ONE pairing mechanism | ruling 9; a box with four launchers, an RWS console with one gun, a drone station with one drone |
| D-147a *(`2026-12-04`, drone training §9.2c DC-15 — DESIGN, awaiting approval)* | ⭐ **amends D-147's "never written by a behaviour"**: a rule VERB (`ControlEntity`) may set a slot at run time — serially (`RuleAfterPhase`), through the SAME attribute `DeviceControls` and the one applier `WriteDeviceRef`, as the device form does; a per-entity behaviour still never writes it. The pairing stays brain-local (`BrainLocal: true`): the device and the commanded entity run their brains on one node until SD-C. A slot naming a DESTROYED entity is cleared by the owner in the `ControlledBy` pre-pass |
| D-148 | ⭐⭐ **`FireControls.Of(weapon)` = a device mounted in a station of the weapon, else `ControlledBy.Of(weapon)`** — the controller (D-94) and the muscle's launch (D-95) read it unchanged | refines D-85 |
| D-149 *(extended by D-175, §3.13g: a locked target is handed to the weapon's aim path; ⭐ CE-8333 `2026-12-05`: also a STATION weapon whose seat `OperatesItself` — the fire-control cabin's roof RWS (type 123), started `RemoteOperated` by its preset's `StartTask`; it is its own controller and keeps `CanShoot` aboard — stations §20a.1)* | ⭐⭐ **an UNCREWED weapon (`NeedsOperator = false`) commanded by a console runs `RemoteOperated`** — its own brain: when its console's `Selected` is it and `Ready`, it lays its turret along `FireControl.LayDir` (`AimAndFireParams.Point` far along it, the existing path) and fires — while `Trigger` is held for an automatic weapon, once per new `LaunchSeq` for a per-press one (`FiresPerPress`); unselected, unpaired or the console off ⇒ it holds (no autonomous SOP while paired). ⭐ **SUPERSEDES D-79**: the device never becomes a controller | the weapon's own brain acts (§3.13 pattern); one controller per weapon kept |
| D-150 | ⭐ **a CREWED weapon with a console** (a vehicle RWS operated by a crew seat): the controller is that seat's man (`ControllerOf`); his possessed brain fires and lays from the console exactly as from a mounted sight (D-94) — the console is found by `FireControls.Of` | no second path |
| D-151 | ⭐⭐ **`FireControl` grows** `Selected` (0–3, the weapon index in `ControlledEntities`), `Trigger` (held level — an automatic weapon), `LayDir` (the commanded direction, world), `Zoom` (the sight step); `LayDir` is integrated from the stick's RATE (or the RMB look, D-123 — for a console the look means the LAY) and written on live frames only ⭐ **AS BUILT CE-4811 (`2026-12-02`, user report: *"i was not able to aim with the RWS … by pressing RMB and moving mouse"*):** the console reads its WORLD look (`DevicePoses.TryWorld`) every tick and adds the CHANGE since last tick to the lay beside the stick's rate — live frames only; a pause re-bases the look (the lay held, no jump on resume); never while a lock tracks. World, not mount-relative: the station holds its look in the world, so a turning hull is no slew. ⚠ A script that does NOT aim sends the man's heading as the look, so on a turning vehicle the lay turns with the hull. ⚠ The look leaves from the operator's seat, the line from the weapon's ring: in the editor the parallax is corrected by eye (the camera is on the sight head); a scripted aim aims low (`dv-rws-look-lay`). | rate slew is the proven RWS control; frozen in pause (D-83) |
| D-152 *(refined by D-181, §3.13g: `SightMode = Slaved` for the RWS — the picture is the sight head's line, the gun follows)* | ⭐⭐ **the view is the WEAPON's sight**: the console's `DeviceView { Entity = the selected weapon, Mode = WeaponSight }` puts the station camera on the weapon's turret part looking along its replicated `TurretPose` (the ACTUAL aim, which lags `LayDir`), at the console's zoom; the HUD draws a lay marker where the command points relative to the actual aim | one view rule (D-109); the lag is visible |
| D-153 | ⭐ **a guided round from a remote launcher** is the console's by the seq echo (D-95); its guide line (D-96) is the line of the sight the operator looks through — the weapon sight's for a remote launcher with a TV sight, the console's own optic for a box with its own sight (a type datum `GuideFrom = WeaponSight \| Self`) | the line the operator holds the crosshair on is the line the round flies |
| D-154 *(refined by D-172 / D-178, §3.13g: one behaviour; the view cycle)* | ⭐ **the console's procedure**: `OFF →(POWER) STANDBY →(ARM) ARMED`; SELECT steps the weapon (STANDBY or ARMED); ARM needs the selected weapon loaded (D-112's rule); FIRE: per press or held per the weapon's kind; ZOOM steps; VIEW toggles a guided round's view (D-87). In pause SELECT / ZOOM / VIEW act, FIRE and the lay are frozen (D-78) | the proven RWS / box cycle |
| D-155 | ⭐ **the types**: `RWS console` (a kit / vehicle-station device) + `HMMWV (RWS)` — a crewed vehicle whose RWS station (the 7.62 MG system, `NeedsOperator = false`) is commanded by the console in the gunner's station (preset `ControlledEntities`); the **9K11 box** (D-97 refined: the 9S415 is a SEPARATE cable box, not a mounted station) commanding up to four `Malyutka (suitcase)` launchers (`NeedsOperator = false`), `GuideFrom = Self` (the box's own sight) | the user's two cases with existing parts |
| D-156 | ⭐ **mockups before the build** (R-4143): 20 RWS — the weapon-sight view, crosshair, lay marker, ammo, SINGLE / BURST, ZOOM, ARMED · 21 RWS firing (held) · 22 the box — four launcher lamps, SELECT, ARMED, a guided flight · 23 paused — ✅ drawn `2026-11-28` (§ Mockups below; the flight half of 22 is panel 11) | R-4138 |
| D-157 | ⭐⭐ **the console's fire MODE** *(🔒 user, `2026-11-28`: "yes add a mode button")* — a `MODE` element on the console, declared a **`Switch` with 3 positions SINGLE · BURST · AUTO** (D-142; latching, so a replica's rotary switch owns it and its HUD chip is display-only beside a replica — D-135; on the virtual panel a click or its hotkey steps it). `FireControl` grows `FireMode`. The weapon's brain fires (D-149 / D-150): **SINGLE** — one round per new `LaunchSeq` (`AimAndFireParams.Rounds = 1`); **BURST** — one burst per new `LaunchSeq`, its length the weapon's OWN burst planner's (`AimAndFireExecutor`'s burst stamp, CE-11033 — so a trainee's burst is an AI gunner's burst); **AUTO** — while `Trigger` is held. ⭐ A per-press weapon (a launcher) offers SINGLE only — MODE is greyed and refused (as ARM on an empty launcher, D-112). In pause MODE may be stepped (device state), nothing fires | 🔒 user; the real RWS selector; one burst rule for AI and trainee |

##### Mockups — the control unit's HUD (panels 20–23)

🖼 **[`mockups/devices-hud-control.svg`](mockups/devices-hud-control.svg)** *(generated by `scripts/gen-devices-control-mockup.py`; R-4138 / R-4143 — SD-S4c builds `ControlUnitHudGizmo` to it and renders each panel's frame to check fidelity)*. ⛔ Scope (R-4151): it specifies ONLY what the console's projector draws in a view bound to it while the camera rides the selected weapon's sight (D-152); the compass, the unit lines and the toolbar are context, dashed and tagged *unchanged*; the picture, the tracers, the impacts and the target are world effects. ⚠ Every position is a proposal. Phase colours as the sight unit's sheet (OFF grey · STANDBY blue · ARMED green); every chip a `HudPanel` button with a hotkey badge.

| panel | specifies | context (unchanged) | chosen where the design is silent |
|---|---|---|---|
| 20 RWS armed | the weapon-sight view · the ARMED chip · the weapon's lines: name, AMMO, AZ / EL of the ACTUAL aim · the reticle · the LAY marker (the commanded direction relative to the actual aim, dashed to the reticle: the gun still turning) · the MODE switch (D-157): SINGLE · BURST · AUTO with the set one lit (BURST), its hotkey badge · the READY lamp · ZOOM · "READY TO FIRE" with the mode's hint · the six chips (SELECT greyed: one weapon; VIEW greyed: a gun has no flight) | compass · unit lines · the picture and the truck | the weapon lines, the AZ / EL readout, the switch's place and look, the marker's look, the corner brackets |
| 21 RWS firing | the MODE switch on AUTO · the lamp relabelled FIRING (red; `Trigger` held) · FIRE set · AMMO falling (amber below a quarter belt) · the lay marker converged · "AUTO — FIRE held, release to stop". BURST and SINGLE fire on the press and show no held state | the tracers and the impacts on the truck (world) | the amber threshold, the FIRING relabel |
| 22 the 9K11 box armed | the box's own sight (`GuideFrom = Self`) · the ARMED chip · the LAUNCHER lamps (1 spent, 2 loaded and SELECTED, 3 loaded, 4 not connected) · the MODE switch GREYED on SINGLE (D-157: a launcher offers SINGLE only, a MODE press is refused) · READY · "LAUNCHER 2 READY" · SELECT and FIRE pressable, VIEW greyed | compass · unit lines · the picture and the tank | the lamp strip, the 8× field |
| 23 RWS paused | READY off · FIRE greyed · the lay marker HELD (tagged LAY HELD) while the stick is swung · the MODE switch stepped in pause (tagged "set in pause": device state, nothing fires — D-157) · ZOOM changed in pause · "FIRE HELD IN PAUSE" | the toolbar's paused controls · compass · unit lines | the LAY HELD tag, the message's words |

⚠ **Two deviations from D-156, argued:** ① *"22 … a guided flight"* — the flight half is drawn as panel 11 (reworked above: lamp 1 in flight, SELECT refused, the stick gauge), so 22 shows the box ARMED and selecting and the two do not repeat each other. ② *"SINGLE / BURST"* is drawn as a read-out of the weapon's fire mode, because D-154 gives the console no fire-mode channel (a per-press weapon reads SINGLE, an automatic one BURST); a mode SWITCH would need a channel — ✅ **closed by D-157** (`2026-11-28`): a 3-position MODE switch (SINGLE · BURST · AUTO) — ✅ the mockups are redrawn with it (the read-out is gone: panels 20 BURST, 21 AUTO, 23 stepped in pause, 22 and 11 the greyed switch of a launcher).

##### Scenarios (R-4277)

| scenario | What | expect rows |
|---|---|---|
| `dv-rws-mg` | a trainee in an `HMMWV (RWS)` slews onto a truck (scripted stick), ARMs, holds FIRE 2 s | `shot` by the RWS > 10 · `hit` on the truck · the turret pose within 2° of the lay after 3 s · ⛔ `never` a shot before ARMED |
| `dv-remote-launcher` | the 9K11 box with launcher 1 fifteen metres away: POWER, SELECT 1, ARM, FIRE, guide | `hit` on the tank by launcher 1's missile · ⛔ `never` a shot by the box |
| `dv-box-two-launchers` | the box with launchers 1 and 2, SELECT 2, FIRE | launcher 2 fires · launcher 1's rounds unchanged |
| `dv-rws-paused` | FIRE held through a pause, the stick swung | ⛔ `never` a shot during the pause · the turret pose unchanged |
| `dv-rws-modes` | the RWS on SINGLE: FIRE pressed 3 times · then BURST: 2 presses · then AUTO: held 1 s | `shot` count = 3 after SINGLE · then + 2 bursts (each the planner's length) · then a held run · ⛔ `never` a round while MODE is stepped without FIRE |
| `dv-sentry-unchanged` | an unpaired sentry gun meets an enemy | it fights on its own as today (D-149 only replaces the SOP while paired) |

##### Slice

**SD-S4c** — after SD-S4 (`FireControl`) and SD-S5v (the panel IO): `ControlledEntities` + `ControlledBy` (the drone station moved onto it), `FireControl`'s
growth, `RemoteOperated`, the `ControlUnit` device and its HUD (panels 20–23), `DeviceView` WeaponSight, the types (D-147–D-156).

##### SD-S4c AS BUILT (`2026-11-28`, branch devices-launch-control) - the remote weapon station: the control unit, the muscle's aim modes, the weapon-sight view and the HUD (panels 20, 21, 23); NOT yet: the 9K11 box and `RemoteOperated` for an UNCREWED weapon (with S4b), the lock / TRACK / RANGE chips (S4d) · ⛔ ~~the RMB look as the lay (D-123)~~ → ✅ BUILT `2026-12-02` CE-4811 (the note under D-151)

**Built - the muscle (user, `2026-11-28`: "the muscle node itself handles the aiming at moving targets so the brain just need to send correct instruction there").** `WeaponTask` +
`AimMode` (`AimModes`: Middle 0 - every AI order, unchanged - Led 1, Line 2), `Direction`, `RangeM`; `WeaponTaskStatus` + `AimPoint`, `MeasuredRange` - all APPENDED on the component, in `SimDescriptors`
and in the four translators (`EntityWeaponTask*`, rail: the two-node DDS `EntityTurretPoseTranslatorTests`). `LeadAim.For` generalises `LedAtAircraft` (the air case stays, its rails call it) and is
called from BOTH muscle places that aim at a unit - the dispatcher's turret pose and `FireProcessingSystem`'s round - so they agree by construction; `Inherited` is the one "what a round inherits from
its body" rule (the A4 block, extracted); `SightTrace` is the laser's trace factored out of `LaserSpotSystem`, so the rangefinder and the weapon's own ranging cannot differ. The dispatcher ranges a
LINE (measured, or held `RangeM`; the line leaves from the unit's `GuideOrigin`, else the weapon's eye; a miss aims 1 000 m out), aims at that point from the barrel's own pivot (parallax is solved) and
reports `AimPoint` (whole metres) / `MeasuredRange`. The 32-byte `AimAndFireParams` carries the mode in its `Operator` byte (`OperatorLed` 3, `OperatorLine` 4; `LineOrder` encodes a direction x a held
range >= 2 m, or the unit vector for "measure"; CE-4143's precedent). Rails: `AimModeTests` (5, the LED one red-proved).
**Built - the control unit.** ONE behaviour, two profiles (D-172): `DeviceDefDto.ControlUnit` is the type datum, `FireControlUnitState.Profile` its once-resolved memory, `FireControlUnitConsole`
(`Devices/FireControlUnit/`) the profile: POWER / ARM / FIRE / VIEW (the sight unit's indices) + SELECT, ZOOM (4x / 8x / 16x), the MODE switch (3 positions) and the RNG switch (AUTO / HOLD), the stick as a
lay RATE (30 deg/s, live frames only, while powered) turning `FireControl.LayDir`, the held `Trigger` (AUTO) or one `LaunchSeq` per press (SINGLE, BURST), `Aim = Line` (`FireControlAims`), the muscle's
status copied onto its OWN `FireControl.AimPoint` / memory (on target, the measured range, RNG's latch). `OperatorControlBehavior` (D-94 / D-150) turns `Aim = Line` into the order: `OperatorLine` with
`LineOrder(LayDir, RangeM)`, `Cap = fired + BurstRounds` for a BURST press, `Trigger` while `FireControl.Trigger` and `Ready` for AUTO. TKB 645 `RWS console`, 620 `RWS 7.62 mm MG` (the sentry's gun,
uncrewed, no sensor, a pintle), 121 `HMMWV (RWS)` (the crewed HMMWV, no vehicle SOP; ring station 4 = the MG, device station 6 operated by the Gunner = the console).
**Built - the view and the HUD.** `DeviceViewMode.WeaponSight`; `FpsCameraDriver.WeaponSightPose` (in `PossessionStation.cs`) puts the camera at the weapon's sight origin (`ShotOrigin.Eye`, where the muscle ranges from)
along `FireControl.LayDir`. `ControlUnitHudGizmo` (`Devices/FireControlUnit/`) draws the mockup's panels 20 (armed, slewing), 21 (AUTO, FIRING, AMMO amber below a quarter of the load) and 23 (paused: READY off, FIRE greyed,
LAY HELD, MODE "set in pause") plus OFF / TEST / STANDBY, in the mockup's own 640 x 360 numbers; `HudPanel.Switch` is the latching switch's one call (the picture and ONE PanelButton zone of kind Switch), `FireControlUnitHudGizmo`
draws only Profile != 2. Rails: `FireControlUnitTests` +7, `ControlUnitHudGizmoTests` (14, red-proved; `scripts/render-hud-dump.py` renders the panels), a weapon-sight camera rail, the scripted trainee's
`hold` / `release` (`ScenarioChecksTests`). Scenarios (generated): `dv-rws-mg` (the stick turns the lay 20 degrees, the gun is on the line within 2 degrees, the muscle measures ~60 m, AUTO fires > 10 rounds, the truck is hit, nothing
before ARMED), `dv-rws-modes` (SINGLE 3 presses = 3 rounds, BURST 2 presses = 10, AUTO held 1 s), `dv-rws-paused` (READY / trigger / belt / lay / aim frozen in the pause, MODE steps in it, no remembered press),
`dv-sentry-unchanged` (an unpaired sentry still fights alone) - with `hud` rows.
**Deviations, argued.**
1. **BURST is a fixed 5 rounds, not "the weapon brain's burst planner" (D-157 amended).** `FireBursts.Choose` plans NONE for a `MachineGun` / `Autocannon` (CE-11033, Weapon Layers sec 5l: a player's burst length
   is never known, so it is never planned), so for the 7.62 RWS the planner's length does not exist. The console's burst is `FireControlUnitConsole.BurstRounds`. If the user wants the burst planner's bursts for a console, the
   planner must first plan for a machine gun - a decision for the weapons design, not made here.
2. **The HMMWV's RWS is fired by the possessed gunner's own controller (D-150), not by `RemoteOperated` (D-149).** A weapon in a vehicle's Station is controlled by the host / the possessed gunner (`ControllerOf`),
   so the D-94 path already fires it from its `FireControl`; D-149's own-brain controller is for an UNCREWED weapon outside a station (the 9K11 box's launchers) and is built with S4b.
3. **`RemoteOperated` must not write the device's `FireControl.AimPoint` (D-149 amended).** Two writers on one component break the parallel rule; the DEVICE copies the weapon's `WeaponTaskStatus.AimPoint` /
   `MeasuredRange` into its own state (a declared tick-start read), which also keeps the muscle's numbers out of the brain's decisions.
4. **The picture is the slaved sight head's line (`LayDir`), not the barrel's `TurretPose` (D-152 refined by D-181)**: the cross turns at once, the HUD's GUN marker shows the barrel following - the lag is visible
   as drawn in panels 20 / 21 / 23. The camera starts from the muscle's own ranging origin.
5. **The pairing of a preset console with a preset weapon is `SeatDto.ControlsSeat`** (-1 = none): `CreateEntityRequestSystem` now allocates every preset's id before spawning any and gives the console
   `ControlledEntities.Of(that weapon's network id)` (a scenario-authored host with the presets filled keeps what it saved).
6. **The console reads its weapon from the serial pre-pass (`ControlledBy.SlotOf`), never `ControlledEntities.Resolve`, and reads nothing of another entity on its FIRST tick.** Resolving a slot reads the weapon's
   `NetworkIdentity`, and an entity created in the same frame is not in the tick-start view - the read check threw (measured: dv-rws-mg under `HROT_READ_CHECK=1`).
7. **`PossessedBy` is a stable read of the weapon dispatcher** (`WeaponDispatcherSystem`'s `IStableReads`): `ControllerOf` asks whether a station's gunner is possessed (CE-1210 MS-2); latent until a scenario
   put a possessed gunner on a station weapon under the read check. The possession systems write it serially.
8. **Only the stick lays; the RMB look as the lay (D-151 / D-123) is not built** - the scripted trainee turns the stick (`axis` + `for`), the virtual panel's RMB LOOK still points the device's pose, not `LayDir`.
9. **`WeaponFireIntent` is 86 bytes (was 85)**: `AimMode` appended (the brain-side path always sends 0; only the muscle's own engage sets it) - `CombatComponentTests` pins the size; `WeaponTask.Direction` and
   `WeaponTaskStatus.AimPoint` are named in the S0 rail's `NotSpatial` (a unit direction; the HUD read-out).
10. **Scenario grammar `hold` / `release`** (`docs/DESIGN_Scenario_Regression.md`): a button held DOWN for `for` seconds (the level a pad's held button sends) - FIRE for AUTO, held through a pause.

### D-150 AS-BUILT — the seated gunner's weapon (`CE-11107` / `CE-11108` / `CE-11109`, `2026-12-12`, unreal-ig; 🔒 user: *"yes go"*)

- **The Mount is the whole story.** `OperatorControlBehavior` fires through the console only when the man's frame names the CONTROLLED index (32+k); Mount 0 stays his rifle while he carries one (`WeaponSystems.PrimaryMount`). The DPS client sent 0 because the gateway listed no controlled slots, and HROT's own station selects the controlled one on taking the seat (CE-1307). ⭐ Now ONE rule for both hosts, `Fdp.Toolkit.Combat.OperatorSlots`: `Slots` (own mounts, then the weapons he controls), `Resolve`, `SeatDefault` (the slot a seat that works a weapon starts on) and `Effective`.
- **A CLOSED seat's gunner fires the station weapon only** (an RWS operator sits INSIDE): while `OperatesAStation` and `IsEmbarkedTag.Exposed == 0` his own mounts are not offered and any own-mount index names the first controlled weapon. In an EXPOSED seat (the M2 HMMWV's ring) both stay as before. Data: `RwsSeats` marks type 121's gunner seat (3) not exposed (effect: he is an enclosed passenger - not drawn or hit from outside, `PhysicalPresence.IsEnclosedPassenger`); the cabin variant 123 is unchanged.
- **Leaving the station releases the gun** (`CE-11108`): `Possession.Release` / `Embarkation.Leave` call `ReleaseTurrets` while he still controls it; otherwise the gun's task kept its last world aim (a leftover, not the D-151 design: `LayDir` is the CONSOLE's world line while it commands, an idle gun's pose is hull-relative).
- **The console's view** (`WeaponSight`) is `DeviceViews.WeaponSightPose` for every host: the gun's sight head (`ShotOrigin.Eye`, on the roof) looking along `LayDir`.

#### 3.13g SD-S4d — DESIGN (HUD mockups 27–32 drawn; no open design point): the aim methods, the lock tracker, the guidance mode in flight and the view cycle *(user, `2026-11-28`)*

🔒 User: *"some missiles are wire guided via joystick and some can lock on the target and have their own navigation … modes where the missile is self-navigated and then within the flight the operator selects manual control using the joystick … a new target is found and the missile needs to be retargeted … for remote weapon control stations, the logic inside the device should also support target locking … a camera on the remote weapon station which can lock at the target, and the device logic needs to take into account the ballistics"* · *"I guess for missiles we could have one brain, and for remote weapon station … a different brain"* · *"what about the switching of the view from the launcher and from the missile? … a button in a head-up display, and also a logic in the device"*.

**INVENTORY** (`2026-11-28`): `GuidanceKind` (`MissileDto.cs:8-22`: Unguided · Command · FireAndForget · InfraRed · Radar · Manual planned, D-97) · `GuidedRoundSystem.Steer` (`:249-` the Command branch needs a target and tests eye→target; the seeker branch flies on to `LastSeen` when it loses sight) · `TargetLead` / `BallisticAim` / `FireSolution` (`Fdp.Toolkits/Combat/`) · `DeviceViewMode { Eyes, Chase }` (`RemoteControl.cs:45`) · §3.13b's `ViewFromRound` / `GuidedFlight` (D-87–D-89, D-109). Coverage could not be checked. ✅ READ `2026-11-28` (`AimAndFireExecutor.OperatorFire` `:358-420`, `TurretPath` `:556-665`, `WeaponTaskDispatcherSystem` `:40-100`, `FireProcessingSystem.LedAtAircraft` `:583-609`, `AirCombatNodes` `:270-285`, `AirAttackBehaviors.RoundSpeed` `:1150`, `RangefinderBehavior` `:104-113`, `LaserSpotSystem` `:83-128`).

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| what differs between an ATGM box, a Javelin-class unit and an RWS is HOW the target is aimed, not the unit's procedure (power · select · arm · fire · zoom · view · pause rules) | ✅ every §3.13b / §3.13f element list repeats the same six | D-92 / D-154 — two behaviours with the same procedure |
| a seeker round that loses its target flies on to where it last saw it | ✅ `GuidedRoundSystem.cs` seeker branch (`LastSeen`) | `DESIGN_Missiles_And_Ammo.md` §3 / §3c |
| a direct-fire round FALLS (drop) | ⛔ **NO** — a direct round flies straight; only an ARC round has gravity (`BallisticsSystem.cs:224`, CE-1032), and `BallisticAim.Solve` bends the laid angles only for an indirect mount (`:49-60`). ⇒ for an RWS gun the ballistics that matter are the round's SPEED and ORIGIN | `DESIGN_Weapon_Systems.md` §2 |
| the weapon's own path LEADS a moving target | ⛔ **NO for a ground target** — the muscle aims at `AimPoint.Middle` (`WeaponTaskDispatcherSystem.cs:56`); the only lead is `LedAtAircraft` (an AIR target, a straight round, `FireProcessingSystem.cs:583-609`, CE-2183) | ⛔ searched, no ground-lead design found |
| operator fire accepts a target entity | ✅ `OperatorFire` aims at `AimPoint.Operator(target, point)` and the turret path sets `WeaponTask.Target` (CE-1078); `seen = Trigger ≠ 0`, no aim time, no ROE hold (`:615-617`) | CE-3172 S4d C-2 |
| the muscle decides the round's real direction at fire time | ✅ `FireProcessingSystem.cs:~190-200` — `delta = targetPos − origin` (`origin` = the barrel, `weapon.MuzzleVelocity` / the fired mount's / the missile's own speed); `LedAtAircraft` (`:590`, one caller, `:196`) is the ONLY lead, for an AIR target. A brain-side lead (`AirCombatNodes.cs:281`, CE-10005) exists but is a SECOND place that must re-read the mount's speed (`AirAttackBehaviors.RoundSpeed`) | CE-2183 AT2 (*"Here, not on the Brain: a shot at a UNIT is aimed by this node at fire time"*, `:192`) |
| a device finds what its camera is aimed at | ✅ the rangefinder's laser: `LaserPointing.Seq` ⇒ the muscle's `LaserSpot.Points[0].Hit` echoes it a hop later (`RangefinderBehavior.cs:104-113`, `LaserSpotSystem.cs:128`) | LS-14 |
| a seeker lock before launch from a device | ⛔ not built | D-101 *"not now: the Javelin CLU — `FireControl.Target` from its lock"* |
| a round can be re-commanded in flight | ⛔ not built; a round reads the device's line / steer only (D-80 / D-81) | ⛔ searched `docs/`, none found |
| the proven solution | — | a missile with a data link (wire, fibre, radio: Spike NLOS, Javelin-class lock-on-after-launch, TOW) offers the operator the seeker or the stick; a remote weapon station's tracker holds a target in the sight camera while it is visible and the fire-control computer leads it. ⭐ adopted: the two operator choices, the tracker, the lead by the weapon; ⛔ rejected: a ballistic computer in the console |

##### The classes

```mermaid
classDiagram
  class FireControlUnit { <<NEW device behaviour, REPLACES AtgmSight + ControlUnit — D-172>> the ONE procedure: POWER · SELECT · ARM · FIRE · MODE · ZOOM · VIEW · GUIDE · TRACK — which exist is TYPE DATA }
  class AimMethod { <<NEW, per type, ordered>> Lay · Line · Stick · Lock — what the unit writes to aim (D-173) }
  class LockTracker { <<NEW, pure, in the device, shared>> Step(camera pose, fov, FireControl) — holds a target while the camera sees it, drops after LockLossSeconds (D-174) }
  class FireControl { <<§3.13b / §3.13f, grows>> + Aim (the active AimMethod) · Guide Seeker/Stick/Line · Target EntityRef · TargetSeq · LockState }
  class GuidedFlight { <<§3.13b, grows>> + State Seeker / Stick / Line / NoLock / Ended (muscle-written, D-177) }
  class MissileDto { <<existing, grows>> + Link None / Wire / Radio — may the operator re-command this round (D-176) }
  class GuidedRound { <<existing, grows>> Link copied · Target re-set on a new TargetSeq }
  class GuidedRoundSystem { <<existing, grows>> per tick: Guide ⇒ the branch — Seeker · Stick (the Manual branch) · Line (the Command branch, sight→round LOS) }
  class RemoteOperated { <<§3.13f>> the unit's FireControl ⇒ the ORDER only: a lock ⇒ Target + AimMode LED, the cross ⇒ AimMode LINE + Direction + RangeM; the MUSCLE aims (D-175, D-181) }
  class DeviceView { <<§3.13c>> Eyes · Chase + WeaponSight (§3.13f) }
  class TargetLead { <<existing, Fdp.Toolkits/Combat>> Point(shooter, vel, roundSpeed, target, targetVel) — the one predictor }
  class LeadAim { <<NEW, pure, in the MUSCLE — generalises LedAtAircraft>> For(shooter, target, mount, ammo) — origin · round speed · target motion ⇒ the led point (D-175) }
  class WeaponTask { <<existing, grows>> + AimMode (MIDDLE today · LED · LINE) · Direction · RangeM }
  class SightTrace { <<NEW, pure, factored out of LaserSpotSystem>> Range(origin, dir, max) — the LRF's and the weapon's ranging, one trace (D-181) }
  class Inherited { <<NEW, pure, extracted from the A4 block>> Velocity(body, mount) — what the round inherits; the launch AND LeadAim use it (D-175) }
  FireControlUnit --> FireControl : self only
  FireControlUnit --> DeviceView : self — from ViewFromRound and GuidedFlight
  FireControlUnit ..> AimMethod : its type's list
  FireControlUnit ..> LockTracker : TRACK
  LockTracker --> FireControl : Target · LockState
  GuidedRoundSystem ..> FireControl : Guide · Steer · Target / TargetSeq (replicated, last tick's)
  GuidedRoundSystem --> GuidedFlight : State (the muscle's one writer)
  GuidedRoundSystem ..> MissileDto : Link
  RemoteOperated ..> FireControl : Target / LayDir
  RemoteOperated --> WeaponTask : Operator · Target · AimMode (D-175, D-181)
  LeadAim ..> Inherited : the shooter's velocity
  WeaponTaskDispatcherSystem ..> SightTrace : AimMode LINE
  LaserSpotSystem ..> SightTrace : the same trace
  WeaponTaskDispatcherSystem ..> LeadAim : the turret's pose
  FireProcessingSystem ..> LeadAim : the round's direction
  LeadAim ..> TargetLead : the one predictor
  LeadAim --> WeaponTaskStatus : AimPoint · MeasuredRange (HUD only)
```

*What the picture shows that prose hid: there is ONE device behaviour — the missile / gun split is not in it. What differs by type is a list of aim methods and which chips exist; the lock is one tracker used by the missile unit before launch and by the RWS camera, and the lead is computed by the muscle, one function for the pose and the round; the round is re-commanded only through state on the device (`Guide`, `TargetSeq`), never by a message, and only when its munition declares a link.*

##### The round's guidance mode in flight

```mermaid
stateDiagram-v2
  [*] --> Seeker : launched with a lock (FireControl.Target set, Guide = Seeker)
  [*] --> Stick : launched without a lock, Guide = Stick (wire, MCLOS)
  [*] --> Line : launched, Guide = Line (SACLOS crosshair)
  Seeker --> NoLock : the seeker no longer sees its target
  NoLock --> Seeker : a NEW lock — TargetSeq moves (needs a Link)
  NoLock --> Stick : GUIDE = STICK (needs a Link)
  Seeker --> Stick : GUIDE = STICK — the operator takes over (needs a Link)
  Stick --> Seeker : TRACK finds a target, GUIDE = SEEKER — retarget (needs a Link)
  Line --> NoLock : the sight line to the round is blocked
  Seeker --> Ended : hit · fuel · lifetime
  Stick --> Ended : hit · wire / flight time
  Line --> Ended : hit · lifetime
  NoLock --> Ended : flies on to LastSeen and ends
```

*What the picture shows that prose hid: "lost" is one state with one meaning for the operator (NO LOCK), but each mode reaches it by its OWN rule, and only a round with a link can leave it; a round without one flies on, as today.*

##### The sequence — retarget in flight, and the view

```mermaid
sequenceDiagram
  participant K as station (the unit's panel IO)
  participant U as FireControlUnit (the device)
  participant T as LockTracker
  participant M as muscle (GuidedRoundSystem)
  participant V as station view (DeviceView)
  K->>U: TRACK on the target A (sight view)
  U->>T: Step — A under the reticle
  T-->>U: LockState LOCKED · FireControl.Target = A
  K->>U: ARM · FIRE
  U->>U: LaunchSeq + 1 (live frames only)
  M->>M: launch: GuidedRound.Device = the unit (seq echo) · GuidedFlight State = Seeker
  K->>U: VIEW — ViewFromRound = 1
  U->>V: DeviceView { Entity = the round, Mode = Chase }  (the seeker picture)
  K->>U: GUIDE = STICK — the round is flown by the stick
  M->>M: round.Link ≠ None ⇒ the Manual branch · GuidedFlight State = Stick
  K->>U: TRACK on the new target B (in the missile's view)
  T-->>U: Target = B · TargetSeq + 1
  K->>U: GUIDE = SEEKER
  M->>M: Target = B (TargetSeq moved) · State = Seeker
  M-->>U: GuidedFlight.Live = 0 (hit) ⇒ ViewFromRound = 0 — back to the sight
  Note over K,M: paused: VIEW · GUIDE · TRACK-armed state act (device state) — the round is frozen, nothing is re-commanded until time advances (D-83)
```

*What the picture shows that prose hid: the operator never writes the round; the device writes `Guide` / `Target` / `TargetSeq`, the muscle reads them and reports back in `GuidedFlight`, and the view follows `GuidedFlight` — so a flight that ends gives the picture back by itself.*

##### Decisions

| # | decision | why |
|---|---|---|
| D-172 | ⭐⭐ **ONE device behaviour — `FireControlUnit` — not a missile brain and an RWS brain.** `AtgmSight` (D-92) and `ControlUnit` (D-147–D-157) are PROFILES of it: the sight unit is the mounted, one-weapon, no-lay case; the 9K11 box and the RWS console the paired, several-weapons case. The type data (`DeviceDefDto`) lists the elements it has (`POWER · SELECT · ARM · FIRE · MODE · ZOOM · VIEW · GUIDE · TRACK`), `TestSeconds`, `GuideFrom`, the aim methods and the lock-loss time. ⭐ REFINES D-92 and D-147ff | the procedure is the same six elements everywhere; two behaviours would copy it and drift (ruling 9). What varies is the aim, not the unit |
| D-173 | ⭐⭐ **four AIM METHODS, a per-type ordered list, one active (`FireControl.Aim`)**: **LAY** — the stick slews a rate (`LayDir`, D-151) · **LINE** — the crosshair line the round flies (`GuideOrigin / GuideDir`, D-96) · **STICK** — the stick turns the round (`Steer`, D-81) · **LOCK** — a tracker holds a target (`Target`, D-174). The unit writes only the active method's outputs, on live frames only (D-83). A type declares e.g. `Lock, Stick` (a Javelin-class unit), `Stick` (the Malyutka box), `Line` (the TOW), `Lay, Lock` (the RWS) | a method is a small writer over the one component; a new missile or station is a new LIST, not new code |
| D-174 | ⭐⭐ **ONE `LockTracker`, in the device, shared**: TRACK designates what the unit's camera has under the reticle; the lock is HELD while the camera sees the target (inside its field, `SightBlocked` false) and DROPPED after the type's `LockLossSeconds` unseen; it writes `FireControl.Target` and `LockState` (SEARCH · TRACKING · LOST). The missile unit locks BEFORE launch (pulls D-101 in: the seeker then flies at `Target`, `Guide = Seeker`); the RWS locks through ITS sight camera. **The candidate** is what the unit's camera ray hits, found the way the rangefinder finds it: TRACK bumps the unit's `LaserPointing.Seq` (an eye-safe band, D-159, nothing visible) and the muscle's `LaserSpot.Points[0].Hit` answers a hop later (`RangefinderBehavior.cs:104-113`); a hit that is a unit (not terrain) becomes `Target`, a miss leaves SEARCH. **The hold test** is a pure visibility query from the camera each tick, in the `FireControlSight.Sees` manner (the camera's field and `SightBlocked`), with the target's place from `ReplicatedMotion.Of`. In pause TRACK is refused (a lock designates: R-4300, as FIRE) | one lock rule for both; the seeker's own lock inside the round stays the round's (`GuidedRound.SeekerCos`, `LastSeen`) |
| D-175 | ⭐⭐ **the weapon AIMS ITSELF — lead and ranged point alike — in the MUSCLE, where the ammunition, the barrel and the round's speed live; the device and the brain never aim.** *(🔒 user, `2026-11-28`: the lead by the muscle; "the weapon on the muzzle calculates the lead automatically … the lead point is needed just for the head-up display")* The order carries an **`AimMode`** (`WeaponTask`, `WeaponFireIntent`; one byte, R-4301): **MIDDLE** (0 — today: the unit's middle, every AI order) · **LED** (1 — the target led: ONE function `LeadAim.For(repo, shooter, target, mount, ammo)`, which GENERALISES `LedAtAircraft` — CE-2183, the air case is LED always on) · **LINE** (2 — D-181: a sight line ranged and aimed at, no target). `LeadAim` takes the ORIGIN from `ShotOrigin`, the round's SPEED from the fired mount / the loaded round / the missile (as `FireProcessingSystem` resolves them), the TARGET's place and velocity from `ReplicatedMotion.Of`, and the SHOOTER's velocity from **`Inherited.Velocity(repo, body, mount)`** — the one function extracted from the A4 block (`FireProcessingSystem.cs:302-310`) that the LAUNCH uses to add the carrier's velocity to the round, so the lead and the launch cannot disagree. Today it is the carrier's velocity for an AIR shooter and **zero for a ground shooter**: a ground round does not inherit the vehicle's velocity (A4: *"a ground shooter is unchanged"*) — fire on the move is modelled by the moving dispersion ×2 (`DESIGN_Missiles_And_Ammo.md` §4, D-L), and a compensating RWS lands where the sim's round lands. A ground round that DID inherit would be a physics change: filed as CE-3507, lean NO (it would shift every fire-on-the-move golden for what D-L already abstracts); if it is ever made, `Inherited.Velocity` carries it and the lead follows with no change here. `LeadAim` is called from BOTH muscle places that aim at a unit — `WeaponTaskDispatcherSystem` (the turret's pose, today `AimPoint.Middle`, `:56`) and `FireProcessingSystem` (the round's direction, `:196`) — so the pose and the round agree by construction. `RemoteOperated` writes only the ORDER (`Operator = 1`, `Target` = the lock, `AimMode = LED`; the operator path already accepts a target, CE-1078, no seen-now gate). ⭐ **Exact, not approximate**: a direct round flies STRAIGHT (gravity only on an arc round, `BallisticsSystem.cs:224`), so `TargetLead.FlightTime` — a closed form on the round's speed — IS the flight time. An indirect mount or a guided round is not led here (a guided round leads itself; an arc round has `FireSolution`). **The stream back is for the HUD only**: the muscle writes the aim it is using into `WeaponTaskStatus.AimPoint` every tick, `RemoteOperated` copies it into `FireControl.AimPoint` (rounded to 1 m, so it replicates only when it moves) and the console draws the LEAD pipper beside the LAY marker (D-152); nothing the weapon needs flows back. Rails: `LeadAim.For` = `TargetLead.Point` for a crossing target, = the middle when `AimMode = MIDDLE`; an air shooter's velocity enters, a ground shooter's does not (and `Inherited.Velocity` is the one the launch adds); the dispatcher's pose and the fired round point at the same led point; a stopped target ⇒ no lead; the air case unchanged (CE-2183's rails) | the device and the brain know no ammunition; one function, one place that leads; the shooter's motion enters through the same rule the launch uses; an AI gunner flips the same field when the weapons design says so (CE-3506) |
| D-176 | ⭐⭐ **the operator may re-command a round in flight only if its munition has a LINK**: `MissileDto.Link` = None · Wire · Radio (copied onto `GuidedRound`). With a link the device's `Guide` (SEEKER · STICK · LINE) and `Target` / `TargetSeq` are read EVERY tick; a new `TargetSeq` re-sets the round's target (a retarget); `Guide = Stick` turns it by `Steer`. Without a link (a fire-and-forget Javelin in lock-before-launch use, a Stinger) the round flies as launched — GUIDE and a mid-flight TRACK are greyed | the proven split (Spike / Javelin-class data link vs a pure fire-and-forget); the round never has a hidden operator |
| D-177 | ⭐⭐ **"lost" means NO LOCK, and each mode reaches it by its own rule** (muscle-written, `GuidedFlight.State`): **Seeker** — the seeker no longer sees the target (cone / sight blocked, as today); the round flies on to `LastSeen`; **Line** (SACLOS) — the sight line from the device to the ROUND is blocked (the sight must see the flare; the target is irrelevant — REPLACES the Command branch's eye→target test for a round with a device); **Stick** (wire) — never lost by sight, it ends by flight time or the wire's length; **an operator takeover** is a switch (State = Stick), never a loss. A NO LOCK round with a link may take a new lock or the stick; one without flies on and ends | the operator needs one word for "this round is no longer guided onto anything"; the cause differs per mode |
| D-178 | ⭐⭐ **the VIEW cycle is the existing `ViewFromRound` byte (D-87 / D-89 / D-109), with three rules added**: ① the VIEW chip toggles SIGHT ⇄ MISSILE and is pressable only while `GuidedFlight.Live`; ② when the flight ends (a hit, `NoLock` flying out, the lifetime) the unit sets `ViewFromRound = 0` itself — the picture goes back to the sight without a press; ③ a type datum `AutoView` (default off) switches to the missile at launch (a TV-guided missile's natural view). In the MISSILE view the HUD draws the SEEKER picture when `Guide = Seeker` (the cone ring, the lock box) and the stick gauge when `Guide = Stick`; TRACK works in it (a retarget, D-176). `DeviceView` stays the ONE rule that puts the camera on `Entity` (`WeaponSight` for the RWS) | the view is device state, so it works in pause and replays; ruling 9 — no second camera path |
| D-179 | ⭐ **the HUD**: the VIEW chip shows the glyph of what it will switch TO (a rocket ⇄ a sight) and the current view's name; a GUIDE chip with the type's positions (SEEKER · STICK · LINE; a type with one position greys it); a TRACK chip; the lock box (SEARCH white dashed · TRACKING green solid · LOST red) over the camera picture; NO LOCK in amber where the READY lamp was; in the MISSILE view the aim ring (D-90) stays. Every chip a `HudPanel` button with a hotkey badge (D-122). ⛔ **mockups are drawn BEFORE the HUD is built (R-4143)** — ✅ drawn `2026-11-28` as panels **27–32** (24–26 are the link sheet's): 27 the RWS tracking a moving truck (lock box, the LAY marker leading it) · 28 a missile unit LOCKED before launch, SEEKER view · 29 in flight, NO LOCK, GUIDE → STICK offered · 30 the retarget (TRACK on B in the missile's view) · 31 the unlocked RWS, AUTO range (D-181) · 32 RNG HOLD | R-4138 / R-4143 |
| D-180 | ⭐ **pause**: VIEW, GUIDE and the aim list's position act in pause (device state, shown, nothing flies); FIRE, TRACK and every write of `Steer` / `Target` / `TargetSeq` to a round wait for a live frame (the round is frozen, D-83); a lock held across a pause is kept, its loss timer stands still | R-4300; a pause is observation |
| D-181 | ⭐⭐ **the UNLOCKED RWS aims at the POINT under its cross, at the MEASURED range — `AimMode = LINE`.** *(🔒 user, `2026-11-28`: "if the target is not locked … the weapon should aim automatically to the point which is selected by the user, given the measured distance … the user aims with the aiming cross by turning the view and the weapon fires there where aimed, applying correct super elevation")* ① **the sight is SLAVED** (a type datum `SightMode = Slaved`, the RWS console's default): the picture is the SIGHT HEAD's own line of sight — `FireControl.LayDir`, integrated from the stick's rate on live frames (D-151) — from the sight's place on the weapon station, NOT the barrel's pose; the cross is its centre; the gun follows and the HUD draws the GUN marker (where the barrel actually points) against the cross, so the lag is still seen (D-152 stays for `SightMode = OnWeapon`, the simple box / TV launcher). ② **the order**: `AimMode = LINE` with `Direction` = `LayDir` and `RangeM` (0 = measure, > 0 = a held range); the MUSCLE traces the line from the sight's place to the first terrain or body (the SAME trace the laser rangefinder uses — `LaserSpotSystem.cs:83-128`, factored into one pure `SightTrace` so the LRF and the weapon's ranging cannot differ), takes the point at that range (or `RangeM`), and from there the existing pipeline: the point goes to the weapon as an operator point at the BARREL's own origin — so the offset between sight and barrel (parallax) is solved, not ignored — `BallisticAim.Solve` lays it and the round is fired at it. ③ **super-elevation** is the weapon's: for a direct round it is ZERO today because a direct round flies straight (`BallisticsSystem.cs:224`; `Solve` bends the laid angles only for an indirect mount, `:49-60`); for an ARC mount (a 40 mm grenade launcher) the elevation comes from the range automatically (`ArcLaunch` / `FireSolution`); if direct rounds ever get gravity the correction lands in `BallisticAim.Solve` and nothing in the device or the order changes. ④ **ranging**: a type datum lists the ranging modes, switch `RNG`: **AUTO** — the muscle measures every tick (`RangeM = 0`), the range follows what is under the cross; **HOLD** — `RANGE` (the LRF button) latches the range the muscle last reported (`WeaponTaskStatus.MeasuredRange`, HUD-visible every tick) into `FireControl.RangeM`, the weapon then aims at that range along the moving cross until the next press (the proven RWS cycle: lase, fire, re-lase); a unit never ranged holds the type's `ZeroRangeM`. A pause freezes the latched range with the lay (D-83) | the device owns the trainee's input and the sight's line, the weapon owns every number that depends on ammunition and barrel; one trace, one lead function, one point pipeline — the lock (LED) and the cross (LINE) differ only in what the order names |

##### Mockups — the aiming HUD (panels 27–32)

🖼 **[`mockups/devices-hud-lock.svg`](mockups/devices-hud-lock.svg)** *(generated by `scripts/gen-devices-lock-mockup.py`, shared elements in `scripts/mockup_hud.py`; R-4138 / R-4143 — SD-S4d builds the aiming projector to it)*: 27 RWS TRACKING (lock box, LEAD pipper, GUN marker) · 28 missile unit LOCKED · 29 IN FLIGHT, NO LOCK · 30 RETARGET in flight · 31 RWS unlocked, AUTO range · 32 RANGE HELD. ⭐ **Sheets redrawn to this design (`2026-11-28`):** the control sheet [`devices-hud-control.svg`](mockups/devices-hud-control.svg) panels 20 / 21 / 23 (RWS) now draw the slaved sight — the cross is the commanded line, the **GUN** marker replaces the LAY marker (LAY stays only for `SightMode = OnWeapon`), plus RANGE, the RNG switch and the TRACK / RANGE chips; panel 22 (the box) is unchanged. The sight sheet [`devices-hud-sight.svg`](mockups/devices-hud-sight.svg) (7–11) is the one-weapon profile: no GUIDE / TRACK chip, VIEW per D-178 (header + panel 10 note). ⛔ Panel numbers: 24–26 belong to the link sheet; this sheet starts at 27.

##### Scenarios (R-4277)

| scenario | What | expect rows |
|---|---|---|
| `dv-lock-fire` | a Javelin-class unit: TRACK a tank, ARM, FIRE | `memory` LockState TRACKING before FIRE · `hit` on the tank · ⛔ `never` a launch while LockState ≠ TRACKING when the type requires a lock |
| `dv-lock-lost` | the tank drives behind a building after launch | `GuidedFlight.State` NoLock · the round ends at `LastSeen` · `hud` shows NO LOCK |
| `dv-retarget-in-flight` | lock A, FIRE, GUIDE → STICK, TRACK B, GUIDE → SEEKER | `hit` on B · ⛔ `never` a hit on A · State Seeker → Stick → Seeker |
| `dv-nolink-fixed` | the same presses with a no-link munition | GUIDE greyed · ⛔ `never` State ≠ Seeker · the round hits A or misses as launched |
| `dv-view-cycle` | VIEW in flight, again, a second flight ends while viewing; AutoView type | the camera suggestion Chase on the round · back on the sight by itself at the end · the AutoView type starts in MISSILE |
| `dv-rws-lock` | the RWS tracks a truck crossing at speed, AUTO fire | `hit` on the truck · its twin with TRACK never pressed ⛔ `never` a hit · the turret pose and the round both ahead of the truck by the lead (D-175) · its twin with the truck stopped fires with no lead · `dv-ai-ground-unchanged`: an AI gunner at the same truck aims at its middle as today (`AimMode = MIDDLE`) |
| `dv-rws-point` | the RWS unlocked, the trainee turns the view onto a parked truck at 600 m and fires | the `MeasuredRange` within 2 m of the true distance · `hit` on the truck · the GUN marker converges on the cross · ⛔ `never` a `shot` while the cross is still slewing the other way (the gun lags, D-152) |
| `dv-rws-range-hold` | RNG = HOLD: RANGE on the truck at 600 m, the cross swung to a nearer wall, fire | `FireControl.RangeM` = the 600 m reading and UNCHANGED while the cross moves · the round's aim point at 600 m along the cross (not on the wall) · a second RANGE on the wall ⇒ `RangeM` = the wall's range |
| `dv-rws-moving-shooter` | the RWS truck drives at 12 m/s past a standing target, AUTO fire at a lock | `hit` · the lead uses `Inherited.Velocity` = 0 on the ground (a rail on the function), the dispersion is the D-L moving σ |
| `dv-rws-lock-lost` | the truck passes behind cover for longer than `LockLossSeconds` | LockState LOST · ⛔ `never` a `shot` after the loss until a new TRACK |

##### Slice

**SD-S4d** — after SD-S4c: `LockTracker`, `LeadAim` (the muscle, generalising `LedAtAircraft`) + `WeaponTask.AimMode` / `Direction` / `RangeM` + `WeaponFireIntent.AimMode`, `WeaponTaskStatus.AimPoint` / `MeasuredRange`, `SightTrace`, `Inherited.Velocity`, the `LINE` path in the dispatcher and the sight-slaved view, `FireControl` `Aim` / `Guide` / `Target` / `TargetSeq` / `LockState` / `LayDir` / `RangeM` / `AimPoint` (declared in S4 so the layout is set once), `MissileDto.Link` + the retarget in `GuidedRoundSystem`, `GuidedFlight.State`, the VIEW rules of D-178, the HUD to mockups 27–32 (drawn), the ten scenarios. ⭐ SD-S4 builds `FireControlUnit` in its mounted one-weapon profile at once (D-172), so S4c adds a profile and S4d adds methods — no second behaviour is ever written.

##### SD-S4d AS BUILT (RWS LOCK) (`2026-11-29`, branch devices-launch-control) - the remote weapon station TRACKS and LEADS a moving target (D-173 LOCK, D-174, D-175, D-180); NOT yet: the missile half of S4d (GUIDE, retarget in flight, `GuidedFlight.State` NoLock, the view cycle), `dv-rws-point` / `dv-rws-range-hold` / `dv-rws-moving-shooter`, the RANGE chip, the RMB look as the lay

**Built.** `LockTracker` (`Fdp.Toolkits/Behavior/Devices/`, pure): `Sees` (inside half the field, `IWorldQuery.SightBlocked` clear), `Step` (the unseen clock, LOST at the type's seconds, a pause - dt 0 - stands it still), `Slew` (the sight head follows its lock at 60 deg/s). `DeviceDefDto.LockLossSeconds` (0 = no TRACK; the RWS console 3 s) and a TRACK button on TKB 645 (button index 6, hotkey T, `ControlUnitChannels.Track`). **The candidate is the muscle's:**
`WeaponTaskStatus.SightHit` (the NETWORK ID of the body the LINE trace meets first; wire: `EntityWeaponTaskStatus.SightHit`, appended, egress + ingress) is written by the dispatcher from the SAME `SightTrace` that ranges the line - also when the range is HELD (the aim point stays at the held range, the cross is still on the body). `FireControlUnitConsole.Lock`: TRACK (a LIVE frame only) takes `SightHit` as the target (`FireControl.Target`, `TargetSeq` bumped, `LockState` TRACKING, `Aim` = LOCK); a held lock is judged each tick (the field and the line of sight from the weapon's muzzle to the target's middle) and the sight head turns onto it (the stick is ignored while TRACKING); unseen for `LockLossSeconds` -> LOST: the target is dropped, `Ready` goes 0 and **fire is held until the next TRACK**; a target that dies or is gone releases the lock (SEARCH, not LOST). `OperatorControlBehavior`: `Aim = Lock` with a resolvable standing target becomes the order `OperatorLed` + `Target` (the console's trigger, burst and lay are unchanged - `consoleAim`); the MUSCLE leads it (`LeadAim`, S4c). The unit publishes the target's and the lead's bearings (`TargetAz/El/Range`, `LeadAz/El/LeadKnown`) so the HUD is a pure reader. `ControlUnitHudGizmo` (mockup 27): the TRACKING box (green corners) and its "TGT n m" label, the LEAD pipper (cyan diamond, dotted from the box), the "TRACKING" and "LOCK LOST" messages, the TRACK chip in the aim row above the six commands (lit while locked, greyed in a pause and while off, absent for a type with no tracker); `OffsetOf` is now the ONE rule for the GUN marker, the box and the pipper.
Rails: `LockTrackerTests` (3), `AimModeTests.SDS4d_Line_NamesTheBodyItMet...`, `FireControlUnitTests.SDS4d_*` (2: lock / follow / pause / release; LOST on sim time / fire held / death), the two-node DDS rail (`SightHit` crosses), `ControlUnitHudGizmoTests.SDS4d_TheLock_*` (+ the 0 B rail on a tracking frame). Scenarios (generated): `dv-rws-lock` (a T-72 crossing at 150 m: TRACK as it passes under the cross, the unit locks, the lead is reported, the gun gets onto it, more than 10 rounds of an AUTO burst HIT the moving tank; TRACK again lets go; the HUD says TRACKING / TGT / LEAD) and its twin `dv-rws-unlocked` (no TRACK: the burst goes down the line the tank has left - never a hit).
**Deviations, argued.**
1. **The candidate comes from the weapon muscle's own line trace, not from `LaserPointing.Seq` (D-174).** The console's `DevicePose` is its operator's look, not the slaved `LayDir`, and a laser would leave from the console, not the sight's place, and meet the vehicle it rides in; the muscle already traces exactly the sight line from the sight's place with the one `SightTrace` - so one more id on the status it already reports is the smaller, cluster-correct change (no device-side body access, no handle crossing nodes).
2. **TRACK on nothing lets a held lock go (a toggle), and after LOST it clears the state.** The design text says "TRACK again breaks the lock"; the candidate is only reported while the order is a LINE, so a TRACK on a locked target finds none by construction - the toggle is the consequence, not an extra rule. (Re-targeting a different body while locked needs the cross back on a line order: release, move the stick, TRACK.)
3. **The hold test looks from the muzzle, at the target's reference point + 1 m (`LockTracker.MidHeightM`), not from the sight head and the muscle's `AimPoint.Middle`.** The brain-side test must read little across entities (`SimTransform`, `Health`, the world query - all declared reads); the sub-metre difference only moves the instant a target at the field's edge is lost.
4. **Fire is held (READY off) while LOST** - D-174's scenario line "never a shot after the loss until a new TRACK" - and a lock released by the target's death does not hold it.
5. **Not built in the RWS-lock commit (built below in `SD-S4d AS BUILT (MISSILE)`):** `FireControl.Guide`, `MissileDto.Link`, the retarget in flight, `GuidedFlight.State` NoLock, D-178's view rules, `dv-rws-point` / `dv-ai-ground-unchanged`; still deferred: the RANGE chip, `dv-rws-range-hold` / `dv-rws-moving-shooter` / `dv-rws-lock-lost`.

##### SD-S4d AS BUILT (MISSILE) (`2026-11-29`, branch devices-launch-control) - `GuidanceLink`, `FireControl.Guide`, in-flight retargeting, `GuidedFlight.State` NoLock, the D-178 view cycle and mockups 28 - 30

**Built.** `GuidanceLink` (`None = 0, Wire = 1, Radio = 2`) on `MissileDto.Link`, copied onto `GuidedRound.Link` alongside `GuidedRound.TargetSeq` (R-4301); `FireControlGuides` (`Seeker = 0, Stick = 1, Line = 2`). `GuidedFlight` (and wire `EntityGuidedFlight`, egress + ingress) grew `SeekerHit`, `SeekerRangeM`, `TargetBearing10` and `TargetElevation10` so the muscle reports what is under the flying round's nose (`SightTrace` + 4 deg boresight acquisition gate) and where the active/locked target bears without the brain ever reading a round. `GuidedRoundSystem`: a round with `Link != None` reads `FireControl.Guide`, `Steer0/1` and `TargetSeq` on every advancing tick even after entering `NoLock` / `Lost`; `Guide == Stick` switches to the MCLOS stick-turn rule (`GuidedFlightState.Stick`), `Guide == Seeker` with an advanced `TargetSeq` retargets onto the new live entity and clears `TopAttack` / `Overfly` for direct terminal homing, and a seeker round losing cone or LOS reports `GuidedFlightState.NoLock` while flying toward `LastSeen`; an unlinked round (`Link == None`, e.g. `TkbJavelinMissile` 6014) ignores post-launch `Guide` and `TargetSeq` changes. `DeviceDefDto` grew `RequiresLock` and `AutoView`. `FireControlUnitConsole.TickMissileUnit` (the lock-on missile unit branch of the one `FireControlUnitBehavior`): looks through its own sight (`4x / 8x`, default `8x`), gates `Ready` on `LockState == Tracking` when `RequiresLock` holds, steps `GUIDE` (`SEEKER / STICK`, greyed and forced `0` when `HasLink == 0`) and `VIEW` in pause too while freezing world outputs (`D-180`), implements D-178 (`AutoView` sets `ViewFromRound = 1` at launch, `VIEW` toggles while `GuidedFlight.Live`, `ViewFromRound` resets to `0` automatically when flight ends), designates `SeekerHit` when `TRACK` is pressed in missile view, and guards the `GUIDE -> SEEKER` retarget handoff via `HandedTargetSeq` so a pre-handoff `NoLock` echo cannot wipe the new lock before the muscle receives it. `ControlUnitHudGizmo.DrawMissileUnit` draws mockup panels 28 (`LOCK-ON MISSILE UNIT`, `MISSILES / LOCK / FLIGHT / RANGE`, `GUIDE` switch, `8x` eyepiece, `LOCKED - READY TO FIRE`, `TRACK` lit), 29 (`GUIDING`, `NO LOCK` amber lamp + message, `SEEKER` dashed ring, red `LOST` box, `VIEW -> MISSILE` `1x`, greyed `GUIDE` + `TRACK` when `HasLink == 0`) and 30 (`STICK` gold lamp + stick gauge + `STICK - TARGET LOCKED` + `-> SEEKER hands over`). TKB types: munition **6075** `Spike-LR missile` (`FireAndForget`, `GuidanceLink.Wire`, 140 m/s, 40 deg cone), launchers **622** `Spike-LR (tripod, lock unit)`, **623** `Javelin (tripod, lock unit)` (`GuidanceLink.None`) and **624** `Spike-LR (tripod, auto-view)`, devices **647** `Lock-on missile unit` and **648** `Lock-on missile unit (auto-view)`. Rails: `FireControlRoundTests.SDS4d_*`, `FireControlUnitTests.SDS4d_TheLockMissileUnit_*` (under parallel + read-check + world-guard, 0 B steady), `ControlUnitHudGizmoTests.SDS4d_Panels28To30_*` (0 B steady). Scenarios: `dv-lock-fire`, `dv-lock-lost`, `dv-retarget-in-flight`, `dv-nolink-fixed`, `dv-view-cycle`, plus `dv-rws-point` and `dv-ai-ground-unchanged` (7 scenarios; 10 with SD-S6b).

**D-177 as built - an open point (CE-3508).** The fire-and-forget seeker's only lost-target rule is the MISSILE's own line to the target (`GuidedRoundSystem`, `SightBlocked(pos, targetPoint)`). Whether cover that stands between the launcher and the target also blocks a round that flies above it (a top-attack climb, a dive) is unproven, and D-177's *"the line is blocked"* does not yet say from where; `dv-lock-lost` is the scenario that judges it.

##### SD-S4e AS BUILT (REMOTE-OPERATED WEAPON) (`2026-11-29`, branch devices-launch-control) - an UNCREWED weapon commanded by a console it is not mounted on (D-149 / D-147): a free-standing remote weapon station, two guns on one console; NOT yet: the 9K11 box and its launchers (S4b: a guided round through `RemoteOperated`), `GuideFrom = Self`

**Built.** `RemoteOperated` (`Hrot.AI.Behaviors/Brains/RemoteOperatedBehavior.cs`, curated, `Requires WeaponSystemParams`, `BehaviorNames.RemoteOperated`; hosting snapshot +1 line): the brain of an uncrewed weapon, which is its own controller (`WeaponSystems.ControllerOf`). Its console is the device whose `ControlledEntities` names it (`FireControls.Of` -> `ControlledBy`, D-147/D-148). `CommandedNow` = the console's `FireControl.Selected` slot is THIS weapon (`ControlledBy.SlotOf`, 0 B). While commanded it runs **the gunner's controller's own routine**: `OperatorControlBehavior.OperateWeapon` was split and its body is now `OperateWeaponWith(world, self, ref ws, lastSeq, in input)` - the possessed gunner passes his frame, the weapon passes `new OperatorInput { Mount = 0 }`; so a sight LINE, a locked target led by the muscle (S4d), SINGLE / BURST per `LaunchSeq`, AUTO while `Trigger`, the burst cap, the pending rules - everything - is ONE code path, and a lock works through a remote gun with no further change. When it is NOT commanded (unpaired, or another weapon of the console selected) `HoldWeapon`: the turret's order goes back to Idle (`ReleaseTurrets`, the epoch kept), the operator action ends (`ActiveAction = 0`), and `ws.DeviceSeen` is cleared so the next selection re-bases the launch seq - **a press made while it was not selected is never carried to it**. A console that is OFF keeps its lay frozen at the gun's own aim and publishes no READY, so the gun stays where it was (no separate "console off" rule is needed).
Rails: `RemoteOperatedTests` (2: the selection decides who is commanded, unpaired never; HOLD ends the action / releases the turret / forgets the press). Scenarios (generated): `dv-rws-remote` (an uncrewed RWS gun with NO crew and NO vehicle, brain RemoteOperated; the Operator 30 m away carries the console in a kit station; the muscle ranges the line on the truck at 64 - 72 m, the gun's own brain lays it, AUTO fires > 10 rounds that hit, the truck is hurt, nothing before ARMED) and `dv-rws-two-guns` (one console, two guns: SELECT steps to the second, the console drops to STANDBY and ARM again arms it; the selected gun B fires and hits, the unselected gun A NEVER fires and its truck is never hurt - a paired weapon holds, it does not fall back to engaging on its own). The full device suite (27) and `ua-weapon-systems` pass.
**Deviations, argued.**
1. **"Unpaired holds" is for `RemoteOperated` only; an unpaired sentry keeps its own brain.** D-149's "no autonomous SOP while paired" is satisfied by construction: a gun that is commanded carries `RemoteOperated` INSTEAD of `WeaponSystemHold`; `dv-sentry-unchanged` (an unpaired sentry still fights alone) is untouched. Authoring is explicit (`"Behavior": {"Name": "RemoteOperated"}` on the gun) - nothing assigns it automatically when a console names a weapon (a device never writes another entity's behaviour, R-4212); a type preset that starts with it is the later convenience.
2. **SELECT drops the console to STANDBY.** A weapon seen for the first time is not read until a later frame (`FireControlUnitBehavior.Settled`), and ARMED needs a weapon - so after SELECT the unit is in STANDBY and ARM arms it on the new gun (it is also the real procedure: re-arm after changing weapon). `dv-rws-two-guns` states it (a row on Standby, then ARM again).
3. **A free-standing gun's sight is at its own eye height (1.7 m default) above its position**, the same rule every shooter uses, and its barrel's rest elevation can start the lay a degree off the horizon: a level line skims the roof of a 1.8 m truck at 67 m. The scenarios nudge the cross down by the stick (`dv-rws-remote`: -0.1 for 0.4 s) or retake the lay at SELECT (`dv-rws-two-guns`); the muscle's ranging row (64 - 72 m: the truck, not the ground at ~57 m) is what proves the line is ON the body. A real station is mounted on a mast; a TKB type for a mast-mounted remote gun would carry its own eye offset.
4. **`OperateWeaponWith` and `HoldWeapon` are public** (the rails call them); `OperateWeapon`'s two early returns stayed in the wrapper, so a possessed gunner is unchanged.

#### 3.13g SD-S7 — READY-TO-BUILD (R-4307, backend): the RIFLE DEVICE — a personal weapon aimed and fired by the trainee's own hands *(user, `2026-11-28`)*

> 🔒 User, verbatim: *"we might be missing a lot of stuff for that - like a personal weapon device allowing the trainee to aim and shoot, when trainee
> operates a physical weapon replica (rifle), while the rifle device provides the trainee avatar position in the virtual world and the device provides the line
> of sight direction (avatar's world position + devicePose Line of sight offset/direction) and fires the trainee's avatar weapon in the virtual world. … for easy
> testing without the physical weapon replica the rifle-device inputs could be taken from operator's FPS view center (aiming cross) if that could be used by a
> device adapter to provide the line of sights (no shortcuts here, the shooting path should go the whole chain even in the test mode, just the physical rifle
> replica will use different device input adapter than the player's FPS aiming HUD one."*

**INVENTORY:**
- `search_graph`:
  - `.*(Fire|Shoot|Trigger|Aim).*(Intent|Request|Command|Input|Controller|System).*` (Class) returned `FireProcessingSystem`, `FireRequestEvent`, `WeaponFireIntent` and the fire translators;
  - `.*(Possess|Operated|FpsView|FirstPerson|Crosshair|Reticle).*` returned `PossessionSystem`, `PossessionStation`, `OperatedDevices`, `PossessedBy`;
  - `.*(Target|Silhouette|…|PaperTarget|Popup).*` found **`ArcheryScoring`, `ArcheryTargetDto`** (the scored face — owned by DESIGN_Marksmanship_Training.md §2.1).
- Grep: `OperatorInput>` found ONE reader, `OperatorControlBehavior`.
- Read:
  - `Possession.cs:383-400` (`ApplyFrame`);
  - `OperatorControlBehavior.cs:227-322` (`OperateWeapon`);
  - `DeviceControl.cs`, `DeviceInput.cs:130-210` (orientation and position fields of the merge);
  - `FireProcessingSystem.cs:195-225`, `HitModel.cs:39-63`, `BallisticsSystem.cs:224`, `OperatorFireModes.SightPoint`.
- Coverage could not be checked.

| the decisions rest on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the FPS station's frame becomes the man's `OperatorInput`, and ONE behaviour fires from it (`OperateWeapon` → `AimAndFireParams` → the weapon task) | ✅ `Possession.cs:385`, `OperatorControlBehavior.cs:227-322` | ✅ `DESIGN_Entity_Control.md` §8e / §8r |
| a device's merged input already holds a tracker's ORIENTATION and POSITION (with priorities); a device's pose is relative to its carry station and resolved to the world by one routine | ✅ `DeviceControl.cs:24-31`, `DeviceInput.cs:186-189`; `DevicePoses.TryWorld` | ✅ §3r / D-126 (`OwnsLook`) |
| an FPS press LOCKS on the unit under the crosshair and follows it, and the SIGHT mode zeroes at the crosshair's own distance ⇒ both are aim help | ✅ `OperatorControlBehavior.cs:266-282`, `SightPoint` | ✅ §8e D-1, CE-1299 (gameplay) |
| every shot is deflected by σ = the mount's `DispersionMils` × moving × under fire × stance × wound × proficiency | ✅ `HitModel.cs:46-63`, `FireProcessingSystem.cs:217-225` | ✅ AQ85 (R-216), CE-3259 |
| a rifle bullet flies STRAIGHT: only an arc round falls | ✅ `BallisticsSystem.cs:224-226` | ⛔ searched, no design for bullet drop / wind |

```mermaid
classDiagram
  direction LR
  class IDevicePanelIo { <<EXISTS>> }
  class ReplicaRifleAdapter { <<new>> the replica: 6-DoF tracker · trigger · safety · selector · magazine }
  class CrosshairRifleAdapter { <<new>> the FPS station: the camera's look ray → orientation · LMB → Trigger · keys → safety / selector }
  class DeviceInputEvent { <<EXISTS 5204>> }
  class RifleDevice { <<new type, per weapon>> Behavior Rifle · Elements Trigger, Safety, Selector, MagRelease · Outputs Steadiness, TriggerSqueeze · WeaponMount 0 }
  class RifleBehavior { <<new, in the device tick>> writes DevicePose (the bore line), the shot presses, Steadiness }
  class WeaponDeviceAim { <<new, on the device>> Seq · Shots · Held · Safe · Auto }
  class OperatorControlBehavior { <<EXISTS — the man's brain>> OperateWeapon takes the bore line + trigger from his operated rifle device }
  class AimAndFireParams { <<EXISTS>> Operator = Human (new value) }
  class FireProcessingSystem { <<EXISTS>> a Human shot: σ = the mount's PrecisionMils only }
  ReplicaRifleAdapter ..|> IDevicePanelIo
  CrosshairRifleAdapter ..|> IDevicePanelIo
  IDevicePanelIo --> DeviceInputEvent
  DeviceInputEvent --> RifleBehavior : merged
  RifleDevice ..> RifleBehavior : descriptor
  RifleBehavior --> WeaponDeviceAim : writes on ITSELF
  OperatorControlBehavior ..> WeaponDeviceAim : reads (a declared stable read)
  OperatorControlBehavior --> AimAndFireParams
  AimAndFireParams --> FireProcessingSystem : the one fire path
```

*What the picture shows that prose hid: there is no second fire path. The rifle device only REPLACES WHERE `OperateWeapon` takes its aim ray and its trigger.
The test mode and the replica differ in ONE box, the adapter. Both feed the same device, so a crosshair shot in a test travels the same chain a replica shot
does.*

```mermaid
sequenceDiagram
  participant A as adapter (crosshair OR replica)
  participant D as rifle device (its tick)
  participant M as the man's brain (OperateWeapon)
  participant F as FireProcessingSystem
  participant T as paper target
  A->>D: Orientation (the bore line), [Position], ButtonDown Trigger
  Note over D: merge → RifleBehavior: pose, Shots++ (Safe off), Steadiness from the pose history
  M->>D: read WeaponDeviceAim + DevicePoses.TryWorld
  M->>F: AimAndFireParams Operator Human, Point = bore line at the sight zero
  F->>T: the round (σ = PrecisionMils only)
  T-->>T: the strike → AimedShot hit x,y + the scoring zone (marksmanship design §7)
```

| # | decision | why |
|---|---|---|
| D-185 | ⭐⭐ **a RIFLE DEVICE type per personal weapon** (`Behavior: "Rifle"`): elements `Trigger` (button), `Safety` (switch, 2 positions), `Selector` (switch: single / auto), `MagRelease` (button); outputs `Steadiness` and `TriggerSqueeze` (a replica's analog trigger, else 0). The device is carried in the man's HAND carry station and names the weapon mount it fires (`WeaponMount`, default 0 = his main weapon). | 🔒 user; ⭐ the device pattern: the descriptor carries the meaning (D-142) |
| D-186 | ⭐⭐⭐ **one fire path**: while the man operates a rifle device, `OperateWeapon` takes its aim ray from the device's WORLD pose (`DevicePoses.TryWorld`: the man's pose ⊕ the device's offset and orientation) and its trigger from the device's `WeaponDeviceAim` (written by the device on ITSELF, read by his brain). The station frame's own trigger, lock and aim are then IGNORED for that mount. ⛔ No direct write into the weapon, ⛔ no fire event from the device. | 🔒 user (*"no shortcuts … the whole chain even in the test mode"*); the per-entity rule (the device writes itself, the man's brain reads it — the RemoteControl / FireControl pattern, §3.13f) |
| D-187 | ⛔ **REVISED by D-197** (a weapon mode of the existing panel, no new class) — ⭐⭐ **two adapters, one device**: `CrosshairRifleAdapter` (the FPS station: the camera's look ray, relative to the man, is the orientation; LMB = `Trigger` down / up; keys for the safety and the selector) and `ReplicaRifleAdapter` (the tracker's orientation + position + the replica's switches). The station binds the crosshair adapter as the virtual panel's primary source when no replica is attached (D-131 / D-141). | 🔒 user |
| D-188 | ⛔ **SUPERSEDED by D-193 / D-194** — ⭐⭐⭐ **a HUMAN-aimed shot is not given a simulated aim error**: `AimAndFireParams.Operator = Human`, and the shot's σ is the mount's new `PrecisionMils` (the weapon and the ammunition alone, about 1 MOA ≈ 0.3 mil for a service rifle), WITHOUT the moving / under fire / stance / wound / proficiency factors. ⛔ No lock on a unit, ⛔ no zero at the crosshair's distance: the round leaves along the bore line, zeroed at the weapon's `ZeroRangeM`. | ⭐ the trainee's own wobble, posture and flinch ARE the error that is measured. Adding the AI's model on top would count it twice and hide his skill. ⚠ An FPS player WITHOUT a rifle device keeps today's behaviour |
| D-189 | ⭐ **the avatar follows the replica**: with a tracked POSITION, the man's place is the lane's firing point plus the tracker's offset (calibrated once per lane); his stance follows the rifle's height (standing / kneeling / prone bands, with hysteresis), written by his own brain from the device's reading. In the crosshair mode the stance keys apply as today. | 🔒 user (*"provides the trainee avatar position"*); the stance matters for what he sees and how exposed he is |
| D-190 | ⭐ **`Steadiness` is the device's OWN output**: the angular spread of its bore line over the last second (and per shot, the spread just before the press). With a replica it is his real hold; with the crosshair it is the mouse's. No extra sensor is needed. A weapon-mounted IMU is only another adapter feeding the same orientation. | ⭐ T-10 of the training design; the tracker already IS the sensor |
| D-191 | ⛔ **SUPERSEDED by D-194** (true ballistics) — ⚠ **bullet drop and wind are NOT in slice 1**: rounds fly straight (claim row 5), so slice 1's ranges stay within the flat-fire band (≤ 300 m, where a service rifle's battle zero keeps the round within a few cm of the line). Drop and wind are a later combat item for the advanced levels. | ⭐ stated, not hidden: a 500 m course would teach the wrong holdover |
| D-192 | ⭐ **the scenarios**: `dv-rifle-crosshair` (the crosshair adapter fires a paper target through the whole chain: the hit, its zone and `Steadiness` in the expect rows; a press with the safety on fires nothing), `dv-rifle-replica` (a recorded tracker stream through `ReplicaRifleAdapter`: the same rows, plus the stance from height) | R-4277 |

##### 3.13g-R — the independent review folded in *(🔒 user, `2026-11-28`: "yes fold into the design" · "Bullet drop: don't we need to use true bullet ballistics and iterative calculation (or at least some parabolic/other curve approximation analytically calculable for simplicity?) drop tables only work for horizontal aim" · "rifle-device has no added spread (all comes from the rifle itself as it moves when shot is made), HUD aim FPS mode device adapter does not add spread … either")*

⭐ This WINS over D-185–D-192 where they differ. The verified findings:
- `WeaponFireIntent` carries no operator flag (`WeaponFireEvents.cs:27-91`); σ is computed in `FireProcessingSystem` from `HitModel.Sigma`.
- `HitModel.Rotate` turns a shot only about the vertical (`HitModel.cs:110-116`).
- Only an ARC round falls, by gravity, and nothing models drag (`BallisticsSystem.cs:224-226`; `AmmoWeaponBallisticsDto.cs:40` *"gravity, no drag"*).
- A carried device and a man's rifle both sit at his eye (`ShotOrigin.cs:16-30`), so `ZeroRangeM` changed nothing.
- `FiresPerPress` excludes rifles, so a held trigger fires full auto (`WeaponBrainProfiles.cs:71-74`).
- `PossessionStation.SendDeviceFrames` already sends the look to every operated device (`:2165-2183`).
- `BrainReads` does not declare `DevicePose` / `CarrierStations`.

```mermaid
sequenceDiagram
  participant Dev as rifle device
  participant M as man's brain (OperateWeapon)
  participant F as FireProcessingSystem
  participant B as BallisticsSystem (per tick)
  M->>Dev: read WeaponDeviceAim + the device's WORLD pose (the tracked muzzle, the sight line)
  M->>F: WeaponFireIntent Human = 1 · origin = the muzzle · direction = the sight line turned up by the zero angle (in the WEAPON's frame)
  Note over F: Human ⇒ σ = 0, no lock, no SightPoint
  F->>B: a round flagged Ballistic (gravity + drag, the ammo's G7 coefficient)
  loop every tick
    B->>B: v += (g − k·|v|·v)·dt, then the segment ray-test (as today)
  end
```

*What the picture shows that prose hid: the round's flight is integrated in the WORLD frame, so an uphill or downhill shot and a canted rifle come out right with
no table. The zero is one angle, solved by the same integrator, and the trainee's own hold is the only error.*

| # | decision | why |
|---|---|---|
| D-193 | ⭐⭐⭐ **a human-aimed shot adds NO spread**: `WeaponFireIntent` gains `Human` (APPENDED, and its NED wire field); for it `FireProcessingSystem` uses σ = 0, no lock, no `SightPoint`. ⛔ SUPERSEDES D-188's `PrecisionMils`. ⚠ A real rifle and its ammunition still group about 1 MOA on their own; if that is ever wanted, it is an optional per-weapon value, OFF by default, drawn 2-D (azimuth AND elevation) from a sequence seeded per attempt. | 🔒 user (*"no added spread … all comes from the rifle itself as it moves"*) |
| D-194 | ⭐⭐⭐ **TRUE BALLISTICS for these rounds: a point-mass trajectory integrated every tick** (gravity + drag from the ammunition's G7 ballistic coefficient and muzzle velocity, TKB data). It runs in the existing per-tick flight (the arc round already integrates gravity, and the ray-test per segment is unchanged; at 60 Hz a segment is ~15 m and its sag is sub-millimetre). The **zero** is the angle between the sight line and the bore, solved once per (ammunition, zero range, sight height) by iterating the SAME integrator (bisection), and applied in the weapon's own frame, so a CANT moves the impact as in life. Wind = a later term in the same integrator. ⛔ SUPERSEDES D-191 (flat fire) and the drop-table idea. | 🔒 user (*"true bullet ballistics and iterative calculation … drop tables only work for horizontal aim"*); ⭐ the proven exterior-ballistics model (point mass + G7) |
| D-195 | ⭐⭐ **the shot leaves from the device's WORLD pose**: with a replica, `DevicePose.Offset` = the tracked muzzle − the man's eye (so a real kneeling or prone hold is where the round starts); the sight sits `SightHeight` above the bore (TKB). The man's stance bands (D-189) only choose his drawn pose. | finding 4 (eye height vs the tracked rifle) |
| D-196 | ⭐⭐ **the selector is obeyed**: the rifle device's MODE switch (one lever per the type's descriptor: Safe · Single · Auto, as the control unit's D-157) — Single = one shot per press whatever the hold (`OperateWeapon` treats it as `FiresPerPress`), Auto = while held, Safe = none. `MagRelease` is dropped for slice 1 (reload is automatic). | finding 5 |
| D-197 | ⭐⭐ **the crosshair adapter is a WEAPON MODE of the existing virtual panel**, not a new class: `SendDeviceFrames` already gives the device the look; in weapon mode LMB is `Trigger` (no HUD clicking; a key returns to point mode), and the station frame's `ShotSeq` / `Trigger` / lock and the empty-hands strike are bypassed for that mount. A frame rail drives the real station path; `ScriptedStation` stays the scenarios' adapter. ⛔ SUPERSEDES D-187's `CrosshairRifleAdapter` class. | finding 12 (seam law) |
| D-198 | ⭐ **parallel rules**: `DevicePose`, `CarrierStations` and `WeaponDeviceAim` are declared brain reads; `WeaponDeviceAim` exists from the device's creation (the SD-S2c trap); a press made while time is halted is DROPPED by the device, never fired on resume. | finding 14; the per-entity rule |
| D-199 | ⭐ **NARROWED to small arms by R-4458 (`CE-13341`, user: "Are the tanks using real ballistics, not just a straight line? Because they must. They are artillery guns.")** — every TANK-GUN and AUTOCANNON round (human or AI) flies the point mass, and the AI gunner aims for the drop (`PointMass.AimAngle`, as built in `FireProcessingSystem`; BCs estimated in `MunitionTkbCatalog`). ⭐⭐ **AI small-arms rounds stay STRAIGHT, permanently** (their dispersion model, no drag): only `Ballistic`-flagged (human-aimed) rounds integrate gravity + drag. A NECESSARY difference, stated (CLAUDE.md "a difference must be necessary, and say why"): thousands of AI shooters, and the true flight adds only consistency there. | 🔒 user `2026-11-29`: *"if AI rounds can stay simplified (straight linear for small arms) lets keep it, there could be thousands AI shooters and true ballistics adds nothing but consistency; performance wins here"* |
| D-200 | ⭐⭐ **the rifle device gains a `Magazine` element** (rounds left in the inserted magazine, magazines carried; sensed from the replica when it can, else counted) — ⭐ **the man's brain READS it** (the same tick-start read as `WeaponDeviceAim`) and reloads HIS weapon through the `Magazine` rule; ⛔ the device never writes the weapon. 🔗 `../training/DESIGN_Training_Stations_And_Equipment.md` §19 TST-13 (REVISES its W-5) |

##### 3.13g-B — the build: three slices, backend *(coordinator, `2026-12-01`; R-4307 — 🔒 user: *"lifted, give it to backend, go ahead"*)*

*build-state: READY-TO-BUILD. Step 0 of R-1 is the weapon-mode MOCKUP (R-4143: no UI built without one) — drawn by the builder over `scripts/mockup_kit.py`, beside the other device mockups, before any code.*

⭐ **Findings RE-MEASURED at `fe49e787c` (`2026-11-30`, backend — the review's dated findings against today's code; ⛔ = contradicts the text above):**

| finding | today |
|---|---|
| `WeaponFireIntent` has no operator flag | ✅ still none (`WeaponFireEvents.cs:27-99`; `AimMode` / `Device` / `DeviceSeq` appended since, never on the wire). Wire: `WeaponFireRequest` (`FireInteractionMessages.cs:30-84`, last `BurstIndex` :83), egress `WeaponFireIntentEgressTranslator.cs:108-126`, ingress `WeaponFireRequestIngressTranslator.cs:93-112` ⇒ `Human` is APPENDED there (the man's shot is raised on the brain node) |
| ⛔ the intent carries origin + direction | it carries a POINT only (`AtPoint` / `TargetPoint`); the muscle aims from the EYE (`FireProcessingSystem.cs:145, 191, 199-202`, `ShotOrigin.cs:16-30` — a rifleman has no `Muzzle`). ⇒ **R-1 (the crosshair) needs no origin field**: a hand-held device sits at the eye too (`DevicePose.cs:113-114`), so a point far along the device's bore line IS the bore line. A muzzle ORIGIN only matters for the replica's tracked muzzle (D-195) — not in these slices |
| σ in `FireProcessingSystem` / `HitModel.Sigma`; `Rotate` about the vertical only | ✅ (`FireProcessingSystem.cs:216-225`, `HitModel.cs:46-63, 110-116`); a 2-D `Pitch` exists for air targets (:148-157). Lock and `SightPoint` are BRAIN-side (`OperatorControlBehavior.cs:288, 334-340`) — the rifle branch simply does not use them |
| `AimAndFireParams.Operator` | 0 AI · 1 operator · 2 along-barrel · 3 led · 4 line ⇒ **5 = Human** (the 32-byte struct is full; the byte has room). A rifle has no turret ⇒ `OperatorFire` → `FireAtPointExecutor.ShootAtPoint` (`FireAtPointExecutor.cs:336-347`) |
| ⛔ `ZeroRangeM` / `SightHeight` / `PrecisionMils` exist | none exists; the only zero is `SightZeroMetres = 300` (`WeaponBrainProfiles.cs:121`) ⇒ R-2 adds the zero; R-1's rounds fly straight with σ = 0 |
| no drag / G7 data | ✅ none in `AmmoWeaponBallisticsDto` or the reference `ammo.json` (calibre, mass, velocity only); 5.56 / 7.62 balls (6003 / 6020) have NO ballistics descriptor ⇒ R-2 adds the G7 coefficient |
| `FiresPerPress` excludes small arms | ✅ (`WeaponBrainProfiles.cs:71-74`) ⇒ the MODE lever decides it for the rifle (D-196) |
| `SendDeviceFrames` gives every device the look | ⚠ it sets `Viewed` on every operated device but writes the LOOK only where the virtual panel is the primary input (`PossessionStation.cs:2319-2334`); LMB fire and the trigger are SUPPRESSED while any device is bound (`:2235-2236, :2264`); `VirtualPanelAdapter` has POINT and LOOK only ⇒ WEAPON mode is new station code (the windowed twin's path) |
| ⛔ `CarrierStations` undeclared | it IS declared (`AiBrainReads.cs:52`); `DevicePose` is NOT ⇒ declare `DevicePose` and `WeaponDeviceAim` |
| `DevicePoses.TryWorld` | `(w, device, out position, out rotation)` (`DevicePose.cs:87-125`) |
| the precedent: a device fires the man's weapon | `FireControls.Of` + `LaunchSeq` (`OperatorControlBehavior.cs:291-323`); created with the device by `DeviceTkbTranslator.cs:55-58` (`DeviceDefDto.FireControl`), registered `HrotSharedComponentRegistry.cs:290`, replicated `dtFireControl` ⇒ `WeaponDeviceAim` follows it |
| device ids | 640–648, 650 taken ⇒ **the rifle device is 649** (E-3's 650 is stale — CE-4748's driver device) |
| ⛔ archery scores a bullet | `ArcheryScoreBehavior.cs:63-75` counts only rounds whose look `Sticks` (arrows) ⇒ a bullet's zone needs `ArcheryScoring.RingAt` (`ArcheryScoring.cs:36-44`) applied to a bullet strike — measured when the scenario is built |
| `Magazine` | automatic reload only, no magazines carried (`Combat/Magazine.cs:52, 59`) ⇒ R-3's counted magazines are new |

⭐ **Step 0 DONE (`2026-11-30`, backend):** [`mockups/devices-hud-rifle.svg`](mockups/devices-hud-rifle.svg) (`scripts/gen-devices-rifle-mockup.py`), panels **33–36**: WEAPON mode SAFE (a press fires nothing) · SINGLE (one press, one shot; the strike on the face is the world) · AUTO held (STEADY worsens) · POINT mode (`P`; the chips clickable again, the lever steps in a pause, a trigger press in a pause refused — DCP-3). Keys `P` (weapon / point) and `Y` (the MODE lever) are PROPOSALS — free in the Embodied keymap (`V` is the station's next view). The bore-line crosshair is white while SAFE, red when it would fire, dimmed in POINT.

| slice | decisions | proof | unblocks |
|---|---|---|---|
| **R-1** (CE-4783) — the device, the crosshair weapon mode, ONE fire path | D-185 (minus `MagRelease`, D-196) · D-186 · D-190 · D-193 · D-195 · D-196 · D-197 · D-198 — the 3.13g-R rows WIN over D-185–D-192 | `dv-rifle-crosshair` (D-192: the hit, its zone, `Steadiness` in expect rows; safety on ⇒ nothing fires; Single = one shot per press); rails per decision, red-proved; the parallel checks + `stepped-hash.py --threads 1,4,8` | the marksmanship scoring (TR-S1b, coordinator) · CE-4736's `tr-checkin-no-kit` (kit picked by the rifle's mount) |
| **R-2** (CE-4784) — true ballistics for human-aimed rounds | D-194 · D-199 (AI rounds stay straight — the stated necessary difference) · the zero solved by the same integrator | a ballistics rail (drop and time of flight at 100 / 300 / 500 m against the ammo's G7 data; an uphill and a canted shot); `dv-rifle-crosshair` at a range past flat fire | courses beyond 300 m |
| **R-3** (CE-4785) — the `Magazine` element | D-200 (the man's brain READS it and reloads HIS weapon; the device never writes the weapon) | `tr-device-magazine` (CE-4738's scenario) | CE-4738 |

| ⚠ known before building | |
|---|---|
| the TKB ids in stations E-3 (rifle 650, pistol 651 …) are STALE — 650 is now the driver device (`DriveControl`, CE-4748) | allocate free ids from the lane's block; fix E-3 to the as-built |
| the replica adapter (D-187 / D-189: tracked position, stance bands) is NOT in these slices | the marksmanship design's "later" row; the crosshair mode is the test path the user asked for (*"no shortcuts … the whole chain even in the test mode"*) |
| SD-S8 (the weapon sight and the cockpit as view sources — formerly also called SD-S7) is a SEPARATE slice | CE-4786, not dispatched; it is what blocks the cabin's shared view (CE-4751) |

##### 3.13g-B1 — R-1 AS BUILT *(backend, `2026-11-30`; CE-4783)*

```mermaid
classDiagram
  direction LR
  class VirtualPanelAdapter { <<EXISTS, + WEAPON mode>> IsWeaponDevice · WeaponMode (P) · LMB ⇒ Encoder.Hold(TRIGGER) · cursor locked }
  class PossessionStation { <<EXISTS>> DrawWeaponBanner: WEAPON / POINT }
  class RifleBehavior { <<new, device tick>> presses · MODE switch · DeviceLooks.Follow · Steady · Write }
  class RifleState { <<new UnitMemory>> Mode · Shots · Refused · TriggerHeld · Steadiness · ShotSteadiness }
  class WeaponDeviceAim { <<new component 108, on the device>> Seq · Held · Mode · Steadiness · ShotSteadiness }
  class RifleDevices { <<new>> Of(man) · BorePoint(device) }
  class OperatorControlBehavior { <<EXISTS>> the rifle branch: Operator Human, Point = BorePoint }
  class WeaponFireIntent { <<EXISTS>> + Human (appended, on the wire) }
  class FireProcessingSystem { <<EXISTS>> Human ⇒ σ = 0 }
  class RifleHudGizmo { <<new>> crosshair · MODE · SHOTS · STEADY · chips TRIGGER (LMB) · MODE (Y) }
  VirtualPanelAdapter --> RifleBehavior : the device frame
  RifleBehavior --> RifleState
  RifleBehavior --> WeaponDeviceAim : writes on ITSELF
  OperatorControlBehavior ..> RifleDevices
  RifleDevices ..> WeaponDeviceAim : declared read
  OperatorControlBehavior --> WeaponFireIntent : FireAtPointExecutor.ShootAtPoint(human 1)
  WeaponFireIntent --> FireProcessingSystem
  RifleHudGizmo ..> RifleState : reads
```

*What the picture shows that prose hid: the station change is one adapter mode, the device writes only itself, and the man's brain is the only writer of a fire
intent — the test path and the replica path will differ in the adapter box alone.*

| as built — ⛔ = deviates from the text above, and why | file |
|---|---|
| TKB **649** "Rifle device": `Look = Box`, `WeaponDevice = true`, elements `Button("TRIGGER")` · `Switch("MODE", 3, "Y")`, hidden from the palette. ⛔ No `Safety` switch and no `MagRelease`: D-196's one MODE lever (SAFE · SINGLE · AUTO) holds the safety; `MagRelease` is R-3's | `NedTkbCatalog`, `TkbEntityTypes.Device_Rifle` |
| `WeaponDeviceAim` = component **108** (⚠ first taken as 280 — a SimHost fixture's id; the rails' "Component ID collision" by test order found it). Created with the device (`DeviceDefDto.WeaponDevice`, D-198), ⛔ NOT replicated: the man's brain and the device run on one node (the device's brain node) | `GlobalComponentIds`, `DeviceTkbTranslator` |
| `RifleBehavior.Tick`: presses → the MODE lever (`Switches[0] % 3`) → `DeviceLooks.Follow` → STEADY → a press on SAFE or in a PAUSE is `Refused` (DCP-3, never fired at resume), else `Shots` += presses → `WeaponDeviceAim` on change (`Held` only on AUTO on a live frame) | `Devices/Rifle/RifleBehavior.cs` |
| ⭐ STEADY (D-190): an exponential estimate on sim time, time constant = the 1 s window ÷ 3, rounded to 0.01 mil; ⛔ its rotation is the device's OWN `SimTransform` ∘ `DevicePose` — never `DevicePoses.TryWorld`, whose eye position reads the CARRIER (📌 `ParallelReadCheck` threw on Health under `HROT_READ_CHECK=1`) | same |
| the man's brain: `RifleDevices.Of` (his operated device carrying `WeaponDeviceAim`) ⇒ `Operator = 5` (Human), the point = the bore line 1000 m out (`RifleDevices.BorePoint`), SINGLE = one round per `Seq` step, AUTO = held. ⭐ Declared reads: `WeaponDeviceAim`, `DevicePose` and ⭐ `PossessedBy` (📌 also found by the read check) | `OperatorControlBehavior`, `BrainReads` |
| `WeaponFireIntent.Human` + `WeaponFireRequest.Human` APPENDED (egress / ingress) ⇒ `FireProcessingSystem` σ = 0 | `WeaponFireEvents.cs`, `FireInteractionMessages.cs` |
| ⭐ D-197: `VirtualPanelAdapter` WEAPON mode — a weapon device's view OPENS in it; the mouse always aims, the cursor is captured, LMB held = `Encoder.Hold(TRIGGER)`, nothing hovered or clicked, the type's hotkeys still press; **`P`** (`EmbodiedKeys.WeaponMode`) toggles POINT, where the trigger is let go. The banner *"WEAPON — LMB fires"* / *"POINT — LMB clicks the HUD"* is the STATION's (`DrawWeaponBanner`) | `VirtualPanelAdapter.cs:67-142`, `PossessionStation.cs:591, 752` |
| the HUD (mockup 33–35): ⛔ the title is "RIFLE" (no weapon name — the device does not know the mount's type name in slice 1); the chips use the one device-chip measure (`RangefinderHudGizmo.TextWidth + 34`), not the mockup's hand widths | `Devices/Rifle/RifleHudGizmo.cs` |
| the shot row's zone: `CombatReport` adds `ring` (`ArcheryScoring.RingAt` on a strike) ⇒ a `where: {ring: [">=", 8]}` row | `CombatReport.cs` |
| ⭐⭐ the ONE encoder (`DeviceInputEncoder.Hold`) now counts a held level's DOWN EDGE as the press when it happens — ⛔ it used to derive the press at the flush from the sent level alone, so a tap whose down and up both fell between two flushes was LOST. 📌 Measured: `dv-rifle-window`'s SINGLE click lost in 3 of 4 windowed runs. Every adapter that holds a level (the virtual panel, a replica) gains it | `DeviceInputEncoder.cs`, rail `DeviceOperatorTests.SDS7_ATapBetweenTwoFlushes_…` |
| ⭐ the scenario grammar gains `{"ui": {"button": "left"}}` — a click where the pointer is (cross-lane, the ui lane's `ScenarioChecks` / `DebugApiService.RunUiAction`, said in the commit) | `ScenarioChecks.cs`, `DebugApiService.UiInput.cs` |

##### 3.13g-B2 — R-2 DESIGN: the point-mass flight of a human-aimed round *(backend, `2026-11-30`; CE-4784; D-194 / D-199)*

*build-state: BUILT `2026-11-30` (`1aa5f4a3a`, `79f125ccb`, `87c7e5f9d`); ✅ the AI-rounds sweep passed `2026-12-01` (AI rounds unmoved). The diagrams below ARE the as-built; the
deviations are in the table after the proof.*

**INVENTORY:** `search_graph` `.*(Ballistic|Trajectory|Drag|Exterior|FireSolution|Zero).*` (Class) → `BallisticsSystem`, `BallisticProjectile`,
`FireSolution` (the vacuum arc solver of indirect fire: `TryArc`), `LeadAim`, `AmmoWeaponBallisticsDto`; nothing integrates drag. Grep `Gravity \*`: the ONE
gravity step, `BallisticsSystem.cs:225` (an `Arc` round), position by `LinearKinematicsSystem` AFTER it (the documented order, `BallisticsSystem.cs:31`).
The reference ammo (`Tkb/Reference/Data/ammo.json`) carries calibre, mass, velocity; no drag. Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class AmmoWeaponBallisticsDto { <<EXISTS>> MuzzleSpeed · + G7Bc (lb/in², APPENDED) }
  class PointMass { <<new, static, pure>> G7Cd(mach) · DragK(bc) · Step(pos, v, dt, k) · Fly(...) · ZeroAngle(v0, k, zero, sightHeight) }
  class BallisticProjectile { <<EXISTS>> + Flight (0 as before · 1 point mass) · + DragK · + TrueVelocity (APPENDED) }
  class FireProcessingSystem { <<EXISTS>> Human + a G7 profile ⇒ Flight 1, DragK, TrueVelocity }
  class BallisticsSystem { <<EXISTS>> Flight 1 ⇒ PointMass.Step over dt; SimVelocity = Δpos / dt }
  class LinearKinematicsSystem { <<EXISTS>> pos += v·dt (moves it exactly Δpos) }
  class RifleDevices { <<EXISTS R-1>> BorePoint(device, zeroAngle) }
  class DeviceDefDto { <<EXISTS>> + ZeroRangeM (APPENDED, default 100) }
  class OperatorControlBehavior { <<EXISTS>> the rifle branch: the zero angle raised in the DEVICE frame }
  FireProcessingSystem ..> AmmoWeaponBallisticsDto
  FireProcessingSystem --> BallisticProjectile
  BallisticsSystem ..> PointMass
  BallisticsSystem --> LinearKinematicsSystem : before
  OperatorControlBehavior ..> PointMass : ZeroAngle
  OperatorControlBehavior ..> DeviceDefDto
  OperatorControlBehavior ..> RifleDevices
```

*What the picture shows that prose hid: ONE integrator (`PointMass`) serves both the flight and the zero, so the zero is exact by construction; the
existing position owner (`LinearKinematicsSystem`) is kept — the ballistics step only hands it the tick's exact mean velocity; an AI round never meets
any new box (`Flight` 0).*

```mermaid
sequenceDiagram
  participant M as man's brain (rifle branch)
  participant F as FireProcessingSystem
  participant B as BallisticsSystem (every tick)
  participant K as LinearKinematicsSystem
  M->>M: θ = PointMass.ZeroAngle(v0, k, ZeroRangeM, 0)  (per press, 0 B)
  M->>F: WeaponFireIntent Human, AtPoint = BorePoint(device, θ) — θ about the DEVICE's own pitch axis, so a cant moves the impact
  F->>F: a G7 profile (ammo × weapon) ⇒ Flight 1 · DragK = ρ·π / (8·BC·703.07) · TrueVelocity = v0·dir
  loop every tick (dt > 0)
    B->>B: RK4 substeps (h ≤ 1/240 s) of a = g − k·Cd_G7(|v|/c)·|v|·v from (pos, TrueVelocity) ⇒ Δpos, v_end
    B->>K: SimVelocity = Δpos / dt, TrueVelocity = v_end
    K->>K: pos += SimVelocity·dt (= Δpos), then the segment ray-test as today
  end
```

| # | decision — lean, with the reason | rejected (one line each) |
|---|---|---|
| B2-1 | ⭐ the drag: the standard **G7** reference curve (Cd vs Mach, the published table, ~80 points, linear interpolation), ICAO sea-level air (ρ 1.225 kg/m³, c 340.3 m/s); a round's `DragK = ρ·π / (8·BC_SI)`, `BC_SI = G7Bc × 703.07` kg/m² | a drop table — wrong off horizontal (🔒 user) · G1 — a worse fit for boat-tail rifle bullets · air from the weather — later, same `DragK` |
| B2-2 | ⭐ the integrator: **RK4 in fixed substeps** (≤ 1/240 s) over each tick's dt, in `float`, no fused multiply-add | semi-implicit Euler per tick — ~6 cm off at 500 m at 60 Hz and dependent on the DYNAMIC step · double — no gain at this size, and a second code path |
| B2-3 | ⭐ position stays `LinearKinematicsSystem`'s: the ballistics step sets the tick's MEAN velocity (Δpos / dt) and keeps the true velocity in `BallisticProjectile.TrueVelocity` | the ballistics system writing the position — a second position owner for one entity (the "one owner" rule) |
| B2-4 | ⭐ the zero: `PointMass.ZeroAngle` — **bisection** on the launch angle until the round crosses the sight line at `ZeroRangeM` (default 100 m, the device type's) with the sight `SightHeightM` (0 for the crosshair: the round leaves from the eye); solved per PRESS on the brain (0 B, ~3 k steps), never cached in a static (the parallel rule) | a cache — static mutable state in a parallel phase · the muscle solving it — the muscle does not know the device's frame |
| B2-5 | ⭐ the zero angle turns the bore line about the DEVICE's own pitch axis (`RifleDevices.BorePoint(w, device, θ)`), so a canted rifle's zero leans with it and the impact moves sideways — as in life (D-194) | in the world vertical — a cant would change nothing |
| B2-6 | ⭐ D-199 (narrowed by R-4458 / CE-13341: tank-gun and autocannon rounds fly it too, AI-aimed with a superelevation): `Human` rounds whose ammo × weapon profile has `G7Bc > 0` fly `Flight 1`; every small-arms AI round is untouched (its fields default 0; the AI rails and goldens are the proof) | every small-arms round — thousands of AI shooters (🔒 user) |
| B2-7 | ⭐ data: `G7Bc` on the generic profile of 5.56×45 ball (0.151) and 7.62×51 ball (0.200), the reference values of M855 / M80-class rounds; a `Flight 1` round lives `ArcRoundLifetimeTicks` (a 1 000 m shot outlives the bullet's 2 s) | — |

**Proof:** `PointMassBallisticsTests` — ① vacuum (k = 0) equals the parabola to < 1 mm at 500 m; ② a constant-Cd round equals the closed form
`v(x) = v0·e^(−k·Cd·x)` (horizontal, no gravity) to < 0.1 %; ③a ⭐ the PUBLISHED reference — RWS's SS109 / M855-class sheet (914 m/s, G7 0.151):
time of flight 115 ms at 100 m and 567 ms at 400 m; the model gives 116.3 / 571.7 ms (within 1.1 %; tolerance ±3 %); ③ the 5.56 ball (930 m/s, zero 100 m):
drop below the sight line 0 / 0.478 / 1.965 m and time of flight 0.114 / 0.391 / 0.757 s at 100 / 300 / 500 m, held to ±10 % (drop) and ±4 % (time) —
⛔ the first guessed bands (0.20–0.40 m at 300 m) were too tight, and replaced by the validated model's values; ④ an uphill 30° shot hits HIGH of a horizontal-zeroed hold (the rifleman's rule), a canted rifle (30°) moves
the 300 m impact sideways toward the cant; ⑤ the result is the same for dt = 1/30, 1/60, 1/144 within 1 cm (the substeps); ⑥ an AI round is unchanged;
0 B per tick. `dv-rifle-crosshair` gains a 300 m face.

| as built — ⛔ = differs from the text above | file |
|---|---|
| `PointMass` (`G7Cd`, `DragK`, `Acceleration`, `Step`, `Fly`, `ZeroAngle`, `G7BcOf` — the ammo × weapon lookup, the `FireSolution.ChargesOf` rule); gravity IS `CombatConstants.Gravity` (one value) | `Fdp.Toolkits/Combat/PointMass.cs` |
| the zero on the brain: `RifleDevices.ZeroAngle(w, man, device)` — the man's mount 0 (`MuzzleVelocity`, `AmmoGuid`) + the device type's `ZeroRangeM` (default 100) — and `RifleDevices.BorePoint(w, device, out p, zeroAngle)` turns `(cos θ, 0, sin θ)` by the device's world rotation | `WeaponDeviceAim.cs`, `OperatorControlBehavior.cs` |
| the muscle: a `Human` single round (no pellets, no missile, no arc) with a G7 profile ⇒ `Flight 1`, `DragK`, `TrueVelocity`; the flight step replaces the arc's gravity line for it, and it lives `ArcRoundLifetimeTicks` | `FireProcessingSystem.cs`, `BallisticsSystem.cs` |
| ⭐ 📐 the soldier's rifle (`UrbanCombatTkbCatalog.RifleMuzzleVelocity`) is **800 m/s**, not the 930 of the reference ammo: zero 0.84 mrad, **0.66 m low at 300 m** (0.48 m at 930). ⇒ the scenario's 300 m row judges a strike BELOW the face (ring 0) — the measured physics, not a guessed band | `scripts/gen-devices-scenarios.py` |
| ⚠ the published check is a TIME OF FLIGHT (RWS: 115 / 567 ms at 100 / 400 m); no published DROP table for this exact zero was found, so the drops are the validated model's | `PointMassBallisticsTests` |
| ⚠ found on the way: test fixture `NoSaveVelocity` (Toolkits) held 293 = `DriveControl` (CE-4748) ⇒ "Component ID collision" by test order ⇒ moved to 8 | `TestComponents.cs` |

##### 3.13g-B3 — R-3: the MAGAZINE element *(backend, `2026-11-30`; CE-4785 / CE-4738; D-200, training TST-13)*

*build-state: BUILT; ✅ `tr-device-magazine` PASS `2026-12-01` (10/10, also under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`). ⚠ Found: a `shot` cue's `by` resolves unit NAMES only, never `trainee:<row>` — the scenario's shot rows take its only shooter. ⚠ Written with the build, not before it: the
shape follows R-1's `WeaponDeviceAim` read exactly (the seam law — the same declared tick-start read, one more field).*

**INVENTORY:** `search_graph` `.*(Magazine|Reload).*` (Class) → `Magazine` (the ONE rule: `Load`, `Ready`, `Spend`, `StartIfEmpty`, `Tick`), `WeaponState`
(`MagazineSize`, `MagazineRounds`, `ReloadSeconds`, `ReloadSecondsRemaining`); grep `Magazine.Tick` → `WeaponDispatcherSystem` (a BRAIN system) and `Magazine.Spend` →
`ShotLedger.Answer` (the brain, on the muscle's answer) ⇒ ⭐ the magazine state is the BRAIN's, on the man's own entity. No manual reload existed (grep
`ReloadRequest|ManualReload`: none). Coverage could not be checked.

```mermaid
sequenceDiagram
  participant R as replica (or the crosshair's R key)
  participant D as rifle device (its tick)
  participant M as man's brain (OperateWeapon)
  participant W as his WeaponState (the brain's)
  R->>D: MAG switch 0 → 1 (out) … 1 → 0 (in)
  Note over D: out ⇒ a trigger press is REFUSED (no magazine) · out → in ⇒ Reloads++
  D->>D: WeaponDeviceAim.ReloadSeq = Reloads (on ITSELF)
  M->>D: read ReloadSeq (the declared tick-start read)
  M->>W: a step ⇒ Magazine.Reload — his OWN entity
  Note over W: WeaponDispatcherSystem: Magazine.Tick fills it after ReloadSeconds
```

*What the picture shows that prose hid: the reload is ONE step of a number on the device, read by the one brain that owns the weapon — the device and the
weapon never meet, so the parallel rule holds by construction, and a replica that senses its magazine and the crosshair's R key make the same bytes.*

| # | as built — decision and reason | rejected (one line each) |
|---|---|---|
| B3-1 | ⭐ the element: `Switch("MAG", 2, "R")` on TKB 649 — **0 = IN** (a fresh switch is 0, so a fresh device is loaded), 1 = OUT; `R` from the crosshair (a device key shadows the embodied `R` while bound, as the designator's RANGE) | a button "reload" — a replica senses a magazine's PRESENCE (🔒 user, W-5), not a press · 1 = in — every fresh device would start empty |
| B3-2 | ⭐ the device: out → in steps `RifleState.Reloads` ⇒ `WeaponDeviceAim.ReloadSeq` (APPENDED); with the magazine OUT a trigger press is refused and AUTO holds nothing | the device writing `WeaponState` — the ⛔ of D-200 and the parallel rule |
| B3-3 | ⭐ the brain: a step of `ReloadSeq` past `ManualControlState.DeviceReloadSeq` ⇒ `Magazine.Reload(ref his WeaponState)` — the new manual entry of the ONE rule (starts only with a magazine model, a magazine not full, rounds left, no reload running); a new device's standing count is not a reload | a second reload path beside `Magazine` — two owners of one rule |
| B3-4 | ⚠ NOT in R-3: W-5's *"the automatic reload is OFF for a human-aimed weapon with magazine sensing"* — an emptied magazine still reloads by itself (`Magazine.StartIfEmpty`). The HUD shows no MAG chip yet (a UI change needs its mockup first, R-4143) | — |

**Proof:** `RifleDeviceTests.SDS7_R3_AMagazineOutThenIn_ReloadsHisWeapon_TheDeviceNeverWritesIt` (TKB element, refused press with the magazine out, the device's tick alone
leaves the weapon untouched, one insertion ⇒ one reload; red-proved: the `Magazine.Reload` call removed ⇒ red) · `tr-device-magazine` (the dev rifle replica `R-V01`,
`training/equipment/replicas.json`, racked at `desk-01`).

**Scenarios:** `dv-rifle-crosshair` (the scripted station: SAFE refused · SINGLE one round, human, ring ≥ 8 · STEADY < 0.5 mil · AUTO a burst) ·
`dv-rifle-window` (the windowed twin: menu possess · B · LMB on SAFE · Y · LMB · P · LMB in POINT fires nothing).
**Rails:** `RifleDeviceTests` (SimHost) · `FireProcessingSystemTests.SDS7_*` · the wire rails · `PossessionStationTests.SDS7_*` · `RifleHudGizmoTests` (Player) ·
`RifleHudFrameRail` (xvfb, panels 33–35) · `ScenarioChecksTests.CE1996_*` (the `button` row).

##### 3.13g-B4 — the rifle device fires the carried weapon in his hands; one device for every replica *(backend, `2026-12-01`; R-3121; build-state: DESIGN)*

⭐ **Owned by [training §22](../training/DESIGN_Training_Stations_And_Equipment.md)** — the diagrams and decisions RW-1 … RW-10 live there. What it changes HERE:
the rifle device (649) becomes the ONE weapon device for every replica kind (RW-2); the press fires the weapon the trainee carries in his HANDS — his primary by
`WeaponSystems.PrimaryMount`, no device → weapon link (training §22.6 R-1) — the zero, the cooldown,
the human flag and B2's point-mass flight read the weapon's mount 0, never the man's (RW-6). The magazine reload (B3) is marked by the brain and applied by the
executor on the weapon (RW-7). ⛔ A man holding no weapon keeps B1's own-mount-0 shot.

### 3.14 What the capability cleanup already built *(`2026-11-27`, docs/DESIGN_Capability_Components.md C0–C4)*

🔒 User: *"once we feel that it's right and that it's easy to extend, then it's time to start implementing the whole device stuff"*. The cleanup
ran FIRST; SD-S1's audit rows below are DONE in the engine and become plain uses:

| audit row here | built as | so SD-S1 only… |
|---|---|---|
| R3-1 / R4-1 / D-45 / D-46 — the item gate, every `IsWeaponSystem` site | C1: `Mountable { MountKinds, Portable, CarrySpeedFactor }` (component id 218) + `Items.IsMountable`, 25 item sites moved; `Possessability` / `EmbarkOrders` refuse a `Mountable` | writes `Mountable` from `DeviceDefDto` (+ `MountKinds.Device`) |
| R5-5 — "has a brain" read as "a person" | C2: `People.IsPersonBody` (a stance, not an animal); the grenade reflex and stress ask it. ⚠ measured: `HeatSource.IsCrewed` (engine vehicles only) and `ProficiencyFill` (needs a side; a device has none) are NOT proxies | gives a device NO stance and NO `EntityInfo` |
| D-73 / R6-1 / R6-7 / R7-1 / R7-10 — what possession assumes | C3: `StationBody` (`Driven`, `Own`, `StationOf`, `IsBodyMode`) owns the body; `HeldHere`, `TrySideOf`, `ReleaseOtherFps`, `Possess` (behaviour only for a body mode), `ReleaseKilled`, the briefing and debrief route through it | adds `PossessionMode.Operated` and makes `IsBodyMode` exclude it — the readers already ask the right question |
| R3-4 / R5-4 / R6-9 — meta shapes skipped by per-reader lists | C4: `PrimitiveKind` in `GizmoMap.Contracts` (the one classifier; anchors protected) | adds `HudScope` as ONE line in `PrimitiveKind.ClassOfShape` (Meta) |
| the probe | `CapabilityProbeTests` — a brain that is no person, unit, weapon or body: expected list EMPTY | adds the operated-device rows when `Operated` exists |

#### 3.13h CE-6016 — `LethalitySettings`: a scenario knob for the drone's battery and for armour *(backend, `2026-12-05`; the queue's G-5; build-state: BUILT — see its AS BUILT at the end of this section)*

> The row: [CE-6016](../../blueprints/Blueprint_Issues_Tracker.md) (showcase-world, found building CE-6008): *"drone battery and armour have no scenario knob … R-4018: a scenario names no TKB"*. Its lean is adopted: ONE recorded unmanaged component on the World Environment. 📄 City Battle [§4b](../group-maneuvers/DESIGN_City_Battle_Showcase.md) is the showcase that tunes the battle with it (accuracy is already a knob there); this section OWNS the battery half (D-108's `DroneBattery`) and the armour read.

**INVENTORY** *(`2026-12-05`, `backend@0593ab374`; graph `search_graph` for `ResolutionPolicy|SkillAmplifier|ArmorModel|PlatformOf|WorldEnvironment` + grep + reads; ⚠ `check_index_coverage` is not available through the CLI — coverage not checked)*: the battery is `DroneBattery.Remaining01`, written ONLY by `DroneBatterySystem.Drain` (`DroneBattery.cs:75-86`: airborne ⇒ `− dt × malfunction-factor ÷ FlightParams.EnduranceSeconds`; `FlightParams` is `NoScenario`, TKB-derived), the system registered by the CGF pack (`CgfLogicPack.cs:352`: every brain host) · what EMPTY does: `RemotePilotBehavior.cs:114` ⇒ `PilotPhase.BatteryDown` ⇒ it comes down **where it is** (lands — scenario `dv-drone-battery-out`: down within 150 m of the launch, never home); `DroneReconBehavior.cs:77` and `AirAttackBehaviors.cs:697` ⇒ the same ("down where it is"); nothing falls out of the sky · armour: `ArmorModel.ArmourFor(platform, facing, penetrator)` (a TKB DTO in, mm out) read at `DamageCalculationSystem.cs:93` (the hit; the zone override just below it), `AmmoChoice.cs:33` (the weapon brain's estimate of the SAME hit — R-212 "one model"), `AreaEffectSystem.cs:249` (fragments), `ThreatDanger.cs:214/238` and `FlameRules.cs:59` (estimates / a classification) · the World-Environment-component precedents: `ResolutionPolicy` (id 119, "a field ≤ 0 means the default", read by a per-call query, `ResolutionPolicy.cs:94-101`), `SkillAmplifier` (480), `TrafficDemand` (replicated, the template for a wire: `EntityTrafficDemandTranslators.cs`) · a scenario authors a World Environment component under `header.world` (`GameplaySettings` in `tr-episode-scoped`) · free component ids (`ComponentIdCatalogueTests`): 95 is named by no production constant and used only by an `Fdp.ModuleHost.Tests` fixture · free descriptor ordinal: 268 (backend's, from 264).

```mermaid
classDiagram
  direction LR
  class LethalitySettings { <<NEW unmanaged, recorded, saved, World Environment — id 95>> DroneEnduranceScale : float · ArmourScale : float · a field ≤ 0 or no component = 1 (the TKB unchanged) }
  class LethalityScales { <<NEW static reader>> Endurance(world) · Armour(world) — per-world cached query, 0 B }
  class DroneBatterySystem { <<existing, serial, every brain host>> Drain: dt ÷ (EnduranceSeconds × Endurance(world)) }
  class ArmorModel { <<existing>> ArmourFor(platform, facing, penetrator) — mm, the TKB's }
  class DamageCalculationSystem { <<existing — the Muscle>> armour × Armour(world) before HitDamage }
  class AmmoChoice { <<existing — the weapon brain's estimate>> ArmourFacing × Armour(world): the same hit }
  class AreaEffectSystem { <<existing>> fragment armour × Armour(world) }
  class EntityLethalitySettings { <<NEW DDS, dtLethalitySettings 268, Brain group>> the TrafficDemand pair: on change, held until the entity is known }
  LethalityScales ..> LethalitySettings : first one in the world
  DroneBatterySystem ..> LethalityScales
  DamageCalculationSystem ..> LethalityScales
  AmmoChoice ..> LethalityScales
  AreaEffectSystem ..> LethalityScales
  EntityLethalitySettings ..> LethalitySettings : the owner's value reaches every node
```

```mermaid
sequenceDiagram
  participant F as scenario file (header.world.LethalitySettings {DroneEnduranceScale: 0.03})
  participant B as brain node (loads it, owns it)
  participant W as World Environment entity
  participant M as muscle node (a split)
  participant D as DroneBatterySystem (brain host, serial)
  participant C as DamageCalculationSystem (muscle)
  F->>B: load ⇒ the component on the World Environment
  B->>M: dtLethalitySettings on change (held until the entity exists there)
  loop every frame time advances
    D->>W: Endurance(world) = 0.03 ⇒ the drone airborne loses dt ÷ (1200 s × 0.03)
  end
  Note over D: Remaining01 reaches 0 at (airborne start + 1200 × 0.03 = 36 s) ⇒ RemotePilot BatteryDown ⇒ it lands where it is
  C->>W: a hit: armour (mm, the TKB's) × ArmourScale ⇒ HitDamage
```

```mermaid
graph TD
  subgraph "every brain host (CGF node, the editor)"
    CGF["CgfLogicPack"] -->|registers, Simulation phase, serial, WhenTimeAdvances| DBS["DroneBatterySystem"]
    DBS -->|reads each frame| LS["LethalityScales (cached query)"]
  end
  subgraph "the node that resolves damage (the Muscle; the editor)"
    DAM["DamageAssessmentModule"] -->|registers| DCS["DamageCalculationSystem"]
    DAM -->|registers| AES["AreaEffectSystem"]
    DCS -->|per hit| LS2["LethalityScales"]
    AES -->|per burst| LS2
  end
  subgraph "the weapon brain (per-entity phase)"
    AMM["AmmoChoice.ArmourFacing"] -->|per decision — a DECLARED read| LS3["LethalityScales"]
  end
  WIRE["dtLethalitySettings (Brain group)"] -.->|"carries the owner's value to the muscle"| LS2
  NOCALL["ThreatDanger / FlameRules"]:::dead -.->|"keep the TKB armour: an estimate / a classification, not the hit"| LS
  classDef dead stroke:#c00,stroke-dasharray:4
```
*What the pictures show that prose hid:* the battery is read where it is WRITTEN (one system, one host family), but armour is applied on the MUSCLE — so on a split the value must cross the wire, or the knob works in the editor and silently does nothing in a cluster; and the AI's estimate (`AmmoChoice`) must read the same scale as the hit or the weapon brain mis-chooses its round. The dashed red edges are reads that deliberately do NOT scale.

| # | decision | rejected — one line |
|---|---|---|
| LS-1 | ⭐⭐ **ONE component `LethalitySettings { DroneEnduranceScale, ArmourScale }`** on the World Environment, id **95**, unmanaged, recorded, saved — authored `header.world.LethalitySettings` | a field on `FlightParams` / `CombatPlatformDef`: R-4018, a scenario names no TKB · one component per knob: two ids for one concept |
| LS-2 | ⭐⭐ **`≤ 0` or absent = 1.0 (the TKB unchanged)** — the `ResolutionPolicy` convention: a file holding only one field is complete, a default-initialised struct changes nothing, every scenario that exists is untouched. "No armour" is a tiny positive scale, as the policy says for "none" | `1.0` as the stored default: a struct nobody filled reads 0 and would silently zero the armour — the silent-default pattern |
| LS-3 | ⭐ **the battery scale acts in the ONE writer**: `DroneBatterySystem.Drain`, `endurance × scale`; ⛔ never on `DroneBattery.Remaining01` (an authored start survives, a mid-run change does not rewrite the charge) | scaling `Remaining01` in the reader: every reader would have to remember |
| LS-4 | ⭐ **the armour scale acts on the mm, at the three sites that APPLY or EXPECT a hit**: the damage (`DamageCalculationSystem`, after the zone override so a vest scales too), the weapon brain's estimate of that hit (`AmmoChoice`) and the fragments (`AreaEffectSystem`); `ThreatDanger` / `FlameRules` keep the TKB (an estimate of fear, a soft-skin classification) | scaling inside `ArmorModel.ArmourFor`: it has no world — every caller would change signature |
| LS-5 | ⭐ **replicated** (`dtLethalitySettings` 268, Brain group, the `TrafficDemand` pair) so the muscle of a split reads it | editor only: ⛔ a knob that works on one host is the silent-default failure |
| LS-6 | ⭐ **the reads are declared** for the parallel read-check (`BrainReads`: the weapon brain reads it in the per-entity phase; nobody writes it in that phase) | — |
| LS-7 | ⛔ **no verb in this slice** — `SetSkillAmplifier`'s twin needs its params struct, the action-sentence text and the GM-window wiring; the scenario value is the must (the row), the verb stays open | building the verb with no consumer |

**What a drone does at 0:** it LANDS where it is (`BatteryDown`), never falls and never goes home — so the scenario's expectation is *"`Remaining01` reaches 0 at the take-off + `endurance × scale`, then it is down within the landing time"*, derived: the bomber quadcopter (TKB 408) has a 1200 s battery, scale 0.03 ⇒ **36 s** of flight (the number `dv-drone-battery-out` reaches by authoring a 3 % start).

**Proof (R-4277):** scenarios `dv-drone-battery-scale` (the drain: empty no earlier than take-off + 36 s and no later than hover + 37 s, then `BatteryDown`, down) and `lethality-armour-scale` (a round that does NOT kill at scale 1 kills at a lower one — the numbers derived from the TKB's armour and the round's penetration through `ArmorModel`); rails: the reader (0 B, `≤ 0` = 1), the drain, the damage, the wire round trip, the descriptor-map lists. Editor, parallel env, and the split where the drone flies.

⭐ **§3.13h AS BUILT (`2026-12-05`, backend, CE-6016; the prior READY-TO-BUILD state above is SUPERSEDED where it differs — each difference is in the table).**

| row | as built |
|---|---|
| LS-1 / LS-2 | ✅ `Fdp.Toolkit.Combat.LethalitySettings` (id **95**, `FDP/Toolkits/Fdp.Toolkits/Combat/LethalitySettings.cs`), `LethalityScales.Endurance(world)` / `.Armour(world)` — the first component in the world, a field `≤ 0` or no component = 1; a `ConditionalWeakTable` holds one cached query per world (0 B, rail-proved) · authored `header.world.LethalitySettings` (the loader takes it like `GameplaySettings`) |
| LS-3 | ✅ `DroneBatterySystem.Drain`: `endurance × LethalityScales.Endurance(repo)` — the ONE writer |
| LS-4 | ✅ `DamageCalculationSystem` (after the zone override), `AmmoChoice.ArmourFacing`, `AreaEffectSystem` (fragments). ⚠ **Blast is NOT scaled:** `BlastSusceptibility` derives from the platform's side armour and stays the TKB's — so a very high `ArmourScale` removes the direct hit and the fragments, not the blast (`lethality-armour-scale` judges "alive", which the bounded blast does not move, as `BulldozerArmourTests` pins) |
| LS-5 | ✅ `dtLethalitySettings` **268** (`EntityLethalitySettings`, the `TrafficDemand` pair: on change, held until the entity is known), Brain group, shared pack, binding, descriptor-map lists, composition snapshots regenerated (additive: one component type, two translators per networked host) |
| LS-6 | ✅ declared in `BrainReads` (the weapon brain reaches it through `AmmoChoice`) |
| LS-7 | ⛔ no verb — unchanged: the scenario value is what the row asked for; a `SetLethality` twin of `SetSkillAmplifier` stays open (params, action sentence, GM window) |
| as built, differs | ⚠ the battery scenario is built on **`dt-pick-one`** (recon quadcopter TKB 407, 1800 s × 0.02 = 36 s), NOT on `dv-drone-battery-out`: the `dv-drone-*` family is red under `HROT_READ_CHECK=1` at base ([CE-3553](../../blueprints/Blueprint_Issues_Tracker.md)) so it cannot carry the parallel-checks proof · ⚠ the armour scenario varies the RPG half of `bulldozer-armour`, not its rifle half, whose squad-hits row is red at base ([CE-3554](../../blueprints/Blueprint_Issues_Tracker.md)); the knob is raised (`ArmourScale 100`: no rocket penetrates) instead of lowered |

**Rails:** `DroneBatterySystemTests.CE6016_TheEnduranceScale_…` (60 s of a 600 s battery drains 10 % at 1, 20 % at 0.5, empty at 0.1; ≤ 0 = the TKB's) and `…_TheScalesReader_DefaultsToOne_AndAllocatesNothing` (**0 B** over 1000 reads) · `DamageCalculationSystemTests.CE6016_TheArmourScale_MakesTheSameRoundKillOrNot` (400 mm vs the front's 500 mm: nothing at 1, the whole 1100 at 0.5; 600 mm: kills at 1, nothing at 2; the endurance knob leaves armour alone) · `EntityGroundDamageTranslatorTests.CE6016_…RoundTripByteForByte_OnOrdinal268` · the descriptor-map and role-group lists — red-proved by compiling mutations (the endurance scale dropped, the armour scale dropped, the `ArmourScale` copy dropped from `FromSample`). **Scenarios:** `scenarios/training/drone/dt-battery-scale` (not empty before takeoff + 36 s; empty by hover + 37 s — measured 38.9 s; `BatteryDown`; down) and `scenarios/showcases/city-battle/features/lethality-armour-scale` (3 rockets hit; alive 2 s after the third and at the end — at scale 1 it is dead then), `scripts/gen-lethality-scenarios.py` — PASS in the editor, under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, AND on `cluster-verify-split.py` (the armour scale crossing the wire to the muscle is what the split run proves).


## 4. Rejected — one line each

- **Typed components per device type** — dozens of types, each a component, descriptor and translator; the recorder must stay ignorant of layouts.
- **Device logic inside the station's code** (today's binoculars) — every new device would grow one class; no external panel could drive it.
- **A managed state object** — every change would allocate in replay (CLAUDE.md "new components").
- **A new `DeviceStateBlock` (rev 1)** — unit memory already is the generic, lazily allocated, recorded record (R-237).
- **Outputs as events only** — late join and replay would need the state rebuilt from them; a kept replicated state is that state.
- **One protocol per physical device** — the user's call: drivers adapt, the logic sees one model.
- **`DeviceButtonEvent` / `DeviceAxisEvent` (SD-13)** — they duplicate the control frame, whose press counters already survive latest-wins (RV-5).
- **A sibling `DeviceInputFrameEvent` (R2-7)** — the same concept; old recordings do not matter (D-40).
- **N device sections in one frame (D-39)** — the transport already routes one frame per target to its owner (D-43).
- **An "active device" / `ActiveIndex` (R2-5)** — several devices run at once; views choose what to show (D-38).
- **`BrainTickSystem` made `EveryFrame` (R2-3)** — the step window would lose every paused-frame event for every brain (§3t).
- **`PausedDeviceTickSystem` — one routine, two schedule entries (§3t, R5-11)** — devices were read twice at resume and shared `BrainTickSystem`'s state; one `EveryFrame` entry reads each event once (D-72).
- **`TicksInPause` (D-37)** — `NoReplay`, so absent in replay; `DeviceInfo` is the one recorded marker and `ReplayState` stops the tick (R5-8).
- **A paused `BehaviorIngressSystem` companion (R2-4)** — re-read in the step window at resume, not idempotent (R5-6).
- **The behaviour assigned at creation by the TKB translator (R5-6)** — no mechanism: sessions boot paused and a finish / fault ends the run (R6-2).
- **A shared service around `AssignNow`** — it would drop the ingress's configuration (`Holds`, `TasksTakenByOrders`); pass the instance (R7-12).
- **A `DeviceOperator` component / `StationId` + `Epoch` in `OperatorInput` (R5-2)** — `PossessedBy` already says who and since when (D-73).
- **`PossessedBy Operated` written when a frame arrives (D-73 as first written)** — the station sends frames only for what it holds; nobody goes first (R7-1).
- **A mode-aware `Release` in `PossessionSystem` (R6-1)** — still left `ReleaseStation` / `ReleaseDeparted` removing `Operated` rows; the device walk owns them all (R7-10).
- **A HUD projector keyed on `BehaviorState` as "brain-only" (R6-5)** — rules match types only and `BehaviorState` exists on every CGF node (R7-3).
- **`DeviceHudSystem` (D-14)** — it is exactly the stateless projector machinery (D-21).
- **A `StationHud` wire type / a `StationScope` keyed frame (D-15, D-22)** — the brain need not know the station's views; `HudScope { Source }` lets the view pick (D-41).
- **A `Host` property on `[GizmoProjector]` (R3-6)** — the registrar's constructor services already skip a projector per host (R4-4).
- **A source stamp in each primitive** — the 64-byte primitive has no free field on the HUD's shapes (R4-5).
- **A bare `Count` / "the run ends at the next scope" (R3-4)** — the buffer refuses and evicts, so the run breaks; the system opens and closes it (R5-7).
- **A HUD template in the TKB (D-3)** — the drawing belongs next to the logic that knows what changed (D-3′, 🔒 user).
- **A primitive list in a component (D-3′ / D-3a)** — a component cannot be that big (🔒 user, D-3″).
- **`DeviceOutputs` as the HUD's source (D-3″)** — the HUD needs the full state (D-10); the panel part became `DevicePanel` (D-28).
- **Replicating the device's blackboard (D-11)** — the HUD is drawn on the brain; the store never leaves it (D-15).
- **`PanelOutput` meta-primitives in the gizmo stream (D-25)** — the stream is for rendering; a lamp must arrive whatever renders (D-28).
- **A per-station production gizmo topic (SD-22)** — the existing batch + `HudScope` carries it (D-21, D-41).
- **A device in a person's Hands (D-1, the old SVG)** — it displaces the rifle; devices get their own kit stations (D-63, R5-1).
- **A `Station` seat of its own for a carried device / boarding as a passenger (D-1)** — the trainee, his seat and the device share one seat (🔒 user, D-1′).
- **`DeviceMount` (D-1′)** — the weapon `Station` seat with `OperatedBy` already is it (D-1″).
- **A tripod as a host with stations (D-54)** — a stationary device IS the entity, manned with USE (D-60).
- **`PoseFrom` (D-49)** — stacking is mounting; the mount chain already says it (D-61).
- **A designator as a `PartMetadata` part (LS-10 / LS-16)** — no network id, no lifecycle, keyed by its root (RV-4).
- **An independent beam entity / `LaserEmission` on the vehicle (LS-11)** — no pose of its own, spawn churn per lase; one emitter only.
- **The brain computes the spot (LS-3)** — only the muscle has the bodies and their poses (LS-14).
- **`RaycastRequestEvent` for the beam** — its solver does not run in pause (LS-12).
- **A weapon system turned into a device** — a weapon fires, a device is operated; a weapon may carry one (D-65).
- **Every slot issued a binoculars device in SD-S1 (R5-14)** — run-time issue is SD-S5, and the person type would equip every AI leader (R7-7).
- **`Lean` generalised into the body offset (D-51)** — it is a discrete side (§3t).

## 5. Slices

| slice | builds | where judged |
|---|---|---|
| **SD-S1** the framework + the BINOCULARS and the RANGEFINDER (CE-1219's station binoculars dropped, `ViewedDevice` replaces `Binoculars`, D-75) | **backend**: `Mountable` (moved out of `WeaponSystemParams`) on every weapon type + `MountKinds.Device` + the kit stations `Kit1…4`; `IsMountable` as the item gate at every site of both `IsWeaponSystem` predicates and every item-meaning direct check; `Possessability` / `EmbarkOrders` refuse a `Mountable` (§3.2) · `Stations.OperatedBy` with the device operator rule; a carried binoculars device satisfies `HeldItems` (§3.3, R4-3) · the frame-apply routine extracted; `PossessionSystem` skips device targets and `Operated` rows · `DeviceInfo` + the unit-query classification (`Without<DeviceInfo>`) and its rail · the device TKB shape (R7-4) · **`DeviceTickSystem`** (walk, start / restart via the passed ingress, ingest, tick; `Simulation` after `BrainTickSystem`; off under `ReplayState`; `gateOnAuthority`) with `BrainTickSystem` excluding devices and ONE extracted **`BrainPhaseRunner`** (restart callback, no `Prepare`) (§3.5) · `PossessedBy Mode = Operated` by the walk; the readers classified — `PossessionSystem`, `EntityOrders`, `DriveHandOver`, `StationClaims` first; the body's side; the `Epoch` re-base (§3.3) · the control frame per operated entity (`Target`, `Axes4`, `PressSeq16`, `Orientation`, `Position`, `BodyOffset`, `ViewedDevice` replacing `Binoculars`, D-75) · `DevicePose` + `DevicePoses.World` · `LaserPointing` (with `Power`) / `LaserSpot` (`Entity`, `Preview`) + `LaserSpotSystem` (the spot only) · `DevicePanel` · the two device folders · the binoculars device pre-placed in the scenario's trainee kit; CE-1219's rails in the gates · the checks grammar (§5a). **ui**: the HUD mockup FIRST (R-4143) · **R7-13's measurement** (concurrent `PostSimulation` producers) before the scope code · `Screen` primitives in the 3-D card pass · views bound to sources · `HudScope` + `BeginScope` / `EndScope` on the `Fdp.Diagnostics.Contracts` buffer (protected, empty dropped, never refused at emit) · the bound-view-only helper + `FrameFor` filter + every meta skip list · the HUD family's exemptions · the projector keying (rule + visibility policy) · the renderer-filter rail (two views, one buffer) · the keymap device scope + the keyboard / mouse adapter · the station's binocular branch removed (its overlay → the binoculars' HUD projector) | the EDITOR configuration (D-9′) |
| **SD-S2** the gamepad + the drone ground station (READY-TO-BUILD — §3.13c; mockups 12–15 drawn) | SD-S2a the gamepad as keymap value sources · SD-S2b one `DroneBattery` · SD-S2c the GCS device, `RemoteControl`, `DroneLink`, `RemotePilot` with its failsafe, `DeviceView` · SD-S2d the OSD | editor |
| **SD-S3** the pilot station device + a digital target message | the pilot device's HUD; a structured target message between two devices | editor |
| **SD-S4** the launcher sight unit (✅ BUILT `2026-11-28` / `2026-11-29` — §3.13b SD-S4 / SD-S4b AS BUILT) | `FireControl` + `FireControls.Of` + `GuidedFlight` / `GuidedFlightSystem`; the `AtgmSight` device (procedure D-93, HUD panels 7–9) in a station of a NEW `TOW (tripod, sight unit)` type; the controller fires from the device (D-94); the launch is the device's by seq echo (D-95); the Command branch flies the device's guide line (D-96) | editor |
| **SD-S4b** steer the round in flight + the missile's view (✅ BUILT `2026-11-29` — §3.13b SD-S4b AS BUILT) | **crosshair first, then manual (Q-14 answered)**: `FireControls.Of` the one resolver (D-85); the round carries its device (D-86); `GuidedRoundSystem`'s command branch flies eye → `FireControl.AimPoint` (D-80), then `GuidanceKind.Manual` turns by `FireControl.Steer` (D-81); `FireControl.ViewFromRound` (D-87); the muscle's `GuidedFlight` on the device (D-88); the station's view follows the round with the existing `FollowCameraDriver` and gives it back (D-89, D-90); frozen guidance, live toggle in pause (D-83, D-91). ⚠ After SD-S4 (`FireControl`); a real joystick needs SD-S2's gamepad — the scenarios script the axes | editor |
| **SD-S4c** the control unit (✅ BUILT `2026-11-28` - `SD-S4c AS BUILT`; SD-S4d / S4e on top) | `ControlledEntities` + `ControlledBy`, `FireControl` growth (Selected, Trigger, LayDir, Zoom, FireMode — D-157), `RemoteOperated` on an uncrewed weapon, the `ControlUnit` device, `DeviceView` WeaponSight, `HMMWV (RWS)` and the 9K11 box (D-147–D-156) | editor |
| **SD-S5b** linked devices + stacking (✅ BUILT `2026-11-28` — §3.13d S5b AS BUILT) | `DeviceLinks`, `DeviceMessageEvent` (binary), `TargetLocation`, the rangefinder's SEND, the pose-chain fix and stacking (D-119, D-120); trackers stay here, unscheduled | editor |
| **SD-S5v** the virtual panel (✅ BUILT `2026-11-28` — §3.13e, AS BUILT there) | `PanelButton` + `HudPanel` (the chip and its hit zone in one call), the `IDevicePanelIo` seam + `VirtualPanelAdapter` (POINT / RMB LOOK / hotkeys / wheel roles) — replaced by the replica's adapter when one is attached, every device HUD's chips through it, the by-index mouse mapping retired (D-122–D-129) | editor |
| **SD-S5c** the laser target designator (✅ BUILT `2026-11-28` — §3.13d S5c AS BUILT) | `LaserPointing.Code`, the `Designator` device, its procedure and HUD (D-113–D-115, D-121) | editor |
| **SD-S6b** the laser-guided bomb (✅ BUILT `2026-11-29` — §3.13d SD-S6b AS BUILT) | `Designations`, `GuidanceKind.Laser`, GBU-12, the A-10 (GBU-12) (D-116–D-118) | editor |
| **SD-S5** the replica panel + run-time issue | the replica adapter as a node extension (one generic protocol) · a device issued, dropped and picked up at run time (the existing Take / Drop verbs) · a device drawn where it lies (D-64) · per-station node features | editor |
| **SD-S6a** the beam on the 3-D map (READY-TO-BUILD — §3.8a, ui lane) | `LaserVisibility` (the band × sensor table, the haze), `LaserLayer3D` on every map host (D-158–D-162) — frame rails, the editor | editor |
| **SD-S5d** a device drawn in its forms (READY-TO-BUILD — §3.10a, ui lane) | `DeviceLooks` (the kind, in `Hrot.Look`), `DeviceKits`, raised in hands / mounted at a station / stacked (D-163–D-167) | editor |
| **SD-S5e** Equip — give a unit a device in the editor (READY-TO-BUILD — §3.10b) | `DeviceEquip` (the creation path into a seat), the Unit form's *Kit* list, `FormList.AddType` + the picker's Devices filter, *Mount device…*, the Device form (Sends to / Controls), the map's *Equip ▸* (D-172–D-184) | editor |
| **SD-S6** the visible beam | `LaserLayer3D`, the ONE visibility rule (eye · night · thermal) for the map, the IG (D-36) and AI perception; an AI vehicle's designator (`StartWith`) pointed by its AI | editor |
| **SD-S8** the weapon sight and the cockpit as view sources | a launcher's sight unit drives its launcher through `FireControl` (D-76) · non-device sources (D-66), the aimed-front-most switch (D-68), weapon-sight and cockpit projectors on the STATION only (a station-only constructor service, R4-4) gated by the `hud.*` features (R3-7), `FighterHud` folded in (D-69), a launcher's sight unit as a mounted device (D-67) | editor |
| **SD-C** the cluster tier | late join; the gizmo subscriber as the ONE receiver (a batch per producer, pooled, a 16-bit producer id; the ingress translator retired; the Stride IG's gizmo rails re-run); ⭐ the ownership rows — the device components in the Brain group, `LaserSpot` muscle-owned by a device descriptor — and the brain hand-over policy (restart from type defaults) (R7-8); `DevicePanel` / `DevicePose` descriptors and the interaction payload's growth; `field` / `memory` rows judged on the device's brain node; the gateway's wire carries the space and the meta primitives (D-5); the change-only gate (D-24); `dv-two-stations`; the nightly cluster run of every slice's scenarios | the nightly cluster run |

## 5a. The feature-test scenarios — the proof the concept works (R-4277)

⭐ Each scenario's `description` says **What** happens and how to **Judge** it, and `checks.json` states the same as `expect` rows. ⛔ Today the
grammar cannot drive a trainee (*"Possession is proven over HTTP, not here"* — `scenarios/showcases/player-station/checks.json`) nor read a device or a
HUD ⇒ SD-S1 EXTENDS IT (DESIGN_Scenario_Regression §3, *"a cue the grammar cannot say ⇒ extend the grammar"*):

| grammar extension | shape | what it does |
|---|---|---|
| `do: possess` | `{"at", "possess": {"who": "<unit>", "station": 1}}` | puts the scripted trainee at a station, as the HTTP possess does |
| `do: control` | `{"at", "control": {"station": 1, "press": "<button>" \| "axis": {"<name>": v}, "aim": "<unit or point>", "for": s}}` | writes the station's control frame for the device through the SAME path an adapter fills (a scripted panel) |
| `do: view` | `{"at", "view": {"station": 1, "source": "<device or none>"}}` | binds the station's view to a source (R7-6) |
| `do: pause` | `{"at", "pause": {"frames": n}}` | holds sim time for n frames while the run keeps stepping; ⭐ the verifier **samples every paused frame** under it, so `never` rows are judged inside the pause (R7-6) |
| `atPausedFrame` on a `do` row | `{"atPausedFrame": n, "control": …}` | applies the action on the n-th paused frame — `ApplyDue` sees only relative SIM time (`ScenarioVerification.cs:1330`) |
| `atPausedFrame` on an `expect` row | — | judges the row at the n-th paused frame (frames are wall-clock stamped — D-6) |
| the `field` cue's `memory` | `{"on": "field", "who": "<device>", "memory": "RangefinderState", "field": "LastRange", "op", "value"}` | the EXISTING `field` cue (`ScenarioVerification.cs:221`) reads a field of the entity's `[UnitMemory]` struct by name (`UnitMemory.GetInView`) |
| cue `hud` | `{"on": "hud", "source": "<device or unit>", "text": ["contains", "452"]}` / `"count"` | judges the frame's PUBLISHED batch (editor: the local buffer) filtered as a view bound to `source` filters it |

⭐ Rows written `device <field>` below mean the `field` cue with `memory`.

| scenario (slice) | What | expect rows (state, never a time) |
|---|---|---|
| `dv-menu-and-modes` (S1, laser-free) | a scripted trainee powers the device on, steps its modes and its menu | `Mode` / `Menu` follow each press · the `hud` shows each mode's layout · a second, untargeted device's state does not change |
| `dv-range-targets` (S1) | a scripted trainee possesses an observer holding the rangefinder, aims at three named markers — **hittable bodies**, named in the scenario — at 200 / 450 / 900 m and presses RANGE at each | `device range` within the device's accuracy of each marker's distance · `hud` shows each range · the device's `LaserSpot.Entity` is the marker |
| `dv-vehicle-station` (S1) | the trainee sits in a vehicle's commander seat; the vehicle type pre-mounts the rangefinder in a `Station` operated by that seat | the device is in the Station (its `OperatedBy` = the trainee's seat) · ranging works as above · the trainee's seat holds HIM, not the device |
| `dv-switch-devices` (S1) | two devices at one seat (the binoculars and the rangefinder); `do: view` re-binds the view | the `hud` for the view's source shows the second device's run after the re-bind, the first's before · a press reaches only the device its frame targets · the bound binoculars ⇒ the held item is raised (✅ S1d-3's `Viewed`; ⭐ as built it stays raised while the view shows ANY hand-held device — D-63 — and goes down at the eye) |
| `dv-paused-operation` (S1) | `do: pause` 120 frames; `do` rows `atPausedFrame` 10 / 40 step the menu and range a marker | `atPausedFrame` rows: the device's `mode` / `menu` change while sim time is unchanged · the range is measured (a `Preview` spot) · ⛔ `never` (sampled every paused frame): any unit moves, any shot, any order taken during the pause |
| `dv-replay-hud` (S1) | the paused run above, recorded FULL, then replayed (the H5 review check), judged on the WALL-CLOCK axis | the `hud` row at a paused frame gives the same text in replay as live — ⚠ as built (S1e): the H5 review shows the live world (the recorded state the HUD is drawn from — `DevicePanel` with its range text, `LaserSpot` with `Preview`, `DevicePose`, the device's memory) ✅; the HUD TEXT read in the review at a paused wall-clock frame ⏳ **CE-4713** |
| `dv-drone-operator` (S2) | ⛔ superseded by §3.13c's six `dv-drone-*` scenarios | — |
| `dv-target-message` (S3) | trainee A sends a target message; the pilot station shows it | the pilot device's `hud` contains the message · its map point is A's spot |
| `dv-operator-panel` (S4) | ⛔ superseded by §3.13b's `dv-sight-procedure`, `dv-sight-empty` and `dv-ai-tow-unchanged` | — |
| `dv-steer-in-flight` (S4b — ⭐ §3.13b moves it to S4; its rows there win) | a scripted trainee at a guided launcher's sight device fires at a tank CROSSING at a set speed; the crosshair starts on the tank's launch-time position and the `do: control axis` rows track the tank for the flight | `hit` on the tank by the trainee's launcher · its `Health` drops · ⛔ `never` a hit on the decoy truck parked on the launch-time line |
| `dv-steer-unsteered` (S4b, the control) | the same, the axes held at 0 | ⛔ `never` a hit on the tank — proves the stick, not the AI line, decided the first |
| `dv-steer-manual` (S4b, MCLOS) | the same crossing tank, a `Manual` missile; the axes are scripted turn commands | `hit` on the tank · the unsteered twin misses (as above) |
| `dv-steer-paused` (S4b) | `do: pause` 60 frames mid-flight with the axes swung hard | `atPausedFrame` rows: the round's position unchanged · after resume it continues from its pre-pause line (no step to the swung aim) |
| `dv-steer-view-toggle` (S4b) | mid-flight the trainee presses VIEW, steers from the missile's view, presses VIEW again; a second launch ends with the view on the round | `field` device `GuidedFlight.Live` while it flies · the station's camera suggestion is `Follow` bound to the round while toggled, the shooter after · after the round's end the camera is back on the shooter · the round still hits (steering from the missile's view works) |
| `dv-linked-pair` (S5b) | ⛔ superseded by §3.13d's `dv-linked-target` / `dv-stacked-ltd` | — |
| `dv-stacked-tracker` (S5b) | ⛔ superseded by §3.13d's `dv-linked-target` / `dv-stacked-ltd` | — |
| `dv-issue-drop-pick` (S5) | a device issued at run time, dropped, picked up by another trainee | it lies in the world after the drop · it is in the other's kit station after · his `hud` shows it |
| `dv-beam-visible` (S6) | a spot on a named target, seen by an observer with night vision and by one without | the spot is on the target · the night-vision observer's perception reports it, the other's does not |
| `dv-ai-designator` (S6) | an AI vehicle with a pre-mounted designator is ordered to designate a target | its `LaserSpot.Entity` is the target · in pause its pointing does not change |
| `dv-weapon-sight` (S7) | aiming at the front-most camera position, then releasing | the `hud` shows the sight source's run while aimed · the previous source after release |
| `dv-cockpit-hud` (S7) | a possessed jet's view | the view shows the cockpit run |
| `dv-two-stations` (**SD-C**) | two trainees on ONE node (Q114: the second a gateway seat), each with a rangefinder | each station's view shows only ITS device's run — needs the gateway's wire (D-5); SD-S1 keeps the renderer-filter rail |

⭐ Rails (not scenarios) for what a scenario cannot see: the adapters (a loopback replica adapter), 0 B per steady frame for the projector and the
device tick (R-2084), the parallel checks on the device tick (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`), the full-buffer `HudScope` rail, one rail
per buffer-reader family (R5-4), the no-unit-system-touches-a-device rail (R5-5), and a frame rail of each HUD against its mockup (R-4138).

⭐ **S1e AS BUILT (`2026-11-28`)** — the device TYPE, the scripted trainee, the six SD-S1 scenarios (`scenarios/demos/devices/`, generated by
`scripts/gen-devices-scenarios.py`): judged under `scripts/scenario-regression.sh`; `dv-replay-hud`'s H5 review
(`--verify-review-at 4`) **SAME** (review, return, after).
**S1e-1 — R7-4:** `Gen.Device` = **`DeviceDefDto`** (`Fdp.Toolkit.Tkb.Domain`: the behaviour, the channels by NAME in wire order, message kinds, the
optic's magnifications + default step, the stacking offset, `MountKinds` = Device, one-man) + a `BehaviorProfileDto` with a `BrainTier` and no default
(`NedTkbBuilder.WithDevice`). **`DeviceTkbTranslator`** (in `TkbTranslatorSet.Base()`, every host) writes `Mountable` (kind Device) and `DeviceInfo`
(the type + its behaviour) at creation — ⭐ the one creation path (the S1c–S1d-3 rails stamped `DeviceInfo` by hand); `BehaviorTkbTranslator` stamps
only `BehaviorState` for a device type (no `EntityInfo`, capabilities, ROE, channels, mission queue, SOP, journal, default start). **The ingress
refuses** an assign / clear aimed at a `DeviceInfo` entity from any origin but `Self` (the device tick's `AssignNow`) — in the ONE gate
(`BehaviorIngressSystem.Admit`; `BrainRefusal.ADevice`, appended). Types: **640** laser rangefinder (RANGE · MODE · MENU · SELECT, 7×), **641**
binoculars (ZOOM IN · ZOOM OUT, 5× / 7× / 10×), **120** the OBSERVER HMMWV (the no-crew HMMWV + a Commander seat 6 and a device Station 7 it operates,
`StartWith` the rangefinder — a scenario places it by type, the preset names it "Laser rangefinder"). A man's kit is placed in a scenario as any item
(`PassengerBuffer` + `IsEmbarkedTag`, seats 4–7). ⚠ **Deviation:** the behaviours keep their channel / zoom constants (`RangefinderChannels`,
`BinocularsZoom`); the TKB names them and `RangefinderBehaviorTests.S1e1_…` pins the two to ONE fact (a per-tick TKB lookup bought nothing).
Rails: `DeviceTickSystemTests.S1e1_*` (2, the refusal red-proved), `CreateEntityRequestSystemTests.S1e1_…`, `RangefinderBehaviorTests.S1e1_…`.
**S1e-2 — the grammar** (DESIGN_Scenario_Regression §3, rows added there): `do: possess / view / control / pause`, `atPausedFrame` (do and expect),
the `field` cue's `memory` (`UnitMemoryJson` — the struct by name on the BRAIN world; an entity reads as its unit's name), the `hud` cue
(`HudRuns.Read` — `HudScopes.Keep` over the PUBLISHED frame; ⭐ `"source": "station:1"` = what the station's view is bound to NOW, added because both
devices' runs are always published — the view filter is what a re-bind changes). **`ScriptedStation`** possesses through the HTTP possess
(`PostPossess`: the map's own station then sends nothing that would race it, CE-1464 — extended to its device frames) and sends one
`DeviceFrameEvent` per operated device through **`DeviceFrameSender`** — extracted from the S1d-3 station, which uses it too (ruling 9); presses by
the TKB channel NAME to the VIEWED device only, the look aimed at a unit's centre (+1 m) or a point. `do: pause` holds the run's step (`HoldStep`) for
n frames; every paused frame is sampled. Rails: `ScenarioChecksTests.S1e2_*` (6; the paused-frame sampling red-proved), `PossessionStationTests` 82 / 82.
**S1e-3 — defects the scenarios found, each fixed with a rail:** ① a device counted its own ticks (`RangefinderWork.Ticks`, `BinocularsWork.Ticks`)
EVERY FRAME, and the scripted frames' `Seq` moved every frame ⇒ the device's recorded memory and input depended on how many frames a sim instant had
— the H5 review differed from the live run at t = 0, and the run after the review from the straight one (`dv-replay-hud`) → the counters are gone
(`RangefinderBehaviorTests.S1e3_…`) and the scripted station sends a frame only when its control changes (`DeviceFrameSender.OnlyOnChange`, the
`ScriptedStation` rail); ② a `hud` row judged only on a later frame read an EMPTY frame — the headless editor's gizmo gate (CE-11045) had shut →
the verifier holds it open on every frame of a run that reads a HUD (`IVerifyWorld.KeepHudFeed`, rail in `S1e2_TheHudCue_…`); ③ the `hud` cue on the
plain eye never held (`count == 0` had no source to read) → it reads source 0. 📌 Measured, not a device defect: on a terrain with no world
(`berlin`) the collider grid stays [−750, 750)² — a marker at (0, 900) is met by no laser, as by no round (CE-2193 warns) ⇒ `dv-range-targets`
stands its observer west. ⚠ **Not judged (outside this slice):** `dv-paused-operation`'s *"any order taken during the pause"* — the grammar has no
"changed since" op; its other two `never` rows (no unit moves, no shot) are judged on every paused frame. `dv-replay-hud`'s HUD TEXT in the review
at a paused wall-clock frame needs the look-back to read the gizmo feed (it compares recorded components at sim-time snapshots) — **CE-4713**.
⛔ Not run here (forbidden broad runs; T3): the nightly cluster tier of these scenarios (SD-C).

## 6. Rules this respects

- **R-4212 parallel**: a device's behaviour runs ON the device entity and writes only it (its `[UnitMemory]`, `DevicePanel`, `DevicePose`, `LaserPointing`); data to another device is a `DeviceMessageEvent` through the command buffer; the laser spot is written only by the muscle; the operator walk and the start / restart run in the serial pre-pass. A device that drives a weapon writes only its own `FireControl`; the weapon's controller reads it (D-76).
- **One writer per component**: `PossessedBy` has one writer per `Mode` (`PossessionSystem` for `Fps` / `Riding`, the device walk for `Operated`).
- **Recorded components unmanaged**: the device's `[UnitMemory]` (brain only — never on the wire), `DeviceInfo`, `DevicePanel`, `DevicePose`, `LaserPointing`, `LaserSpot`; HUD primitives are a projection — never stored, re-derived in replay.
- **Hot path (R-2084)**: the device tick walks only `DeviceInfo` entities; the HUD projectors draw only OPERATED devices; the view filter runs once per frame over a `Count`-bounded run; all 0 B per steady frame (rails).
- **R-3114 / R-4300**: in pause a device changes only itself, on SIM time (dt = 0 — nothing that simulates moves); only observation (input, camera / joystick smoothing) runs on the wall clock, on the station; a paused spot is a `Preview`; nothing writes while `ReplayState.IsActive`.
- **Read once**: the device tick is `EveryFrame`, so every control frame and device message is read exactly once; newest `Seq`, press counters and the message `Seq` stay as cheap guards.
- **R-4295**: the wire carries its own types; translators convert.
- **R-4277**: every slice ships the scenarios of §5a, judged by the machine.
- **Ruling 9**: one input component (`OperatorInput`) and one ingest routine for units and devices; one "who controls it" component (`PossessedBy`); one phase runner for both tick systems; one view-HUD mechanism for every source; one item gate (`IsMountable`); one operated-set walk (`Stations.OperatedBy`, a per-kind operator rule); one per-host projector mechanism (the registrar's services); one device marker (`DeviceInfo`).

## 9. Open questions

| # | question | ⭐ lean |
|---|---|---|
| Q-2 | the replica protocol's transport | a node extension on a local socket, one generic frame: in = a device's control frame (`Axes4`, `PressSeq16`, tracker pose), out = its `DevicePanel`; DDS later if a replica sits on another machine |
| Q-4 | which lane | **ui** builds SD-S1's station half (the mockup first, R7-13's measurement, the keyboard / mouse adapter, the keymap device scope, views bound to sources, `HudScope` and the `FrameFor` filter, the screen pass in 3-D, the HUD projectors to the mockup); **backend** the brain half (`Mountable` / `IsMountable`, `Stations.OperatedBy`, the ingest routine, `DeviceInfo` + `DeviceTickSystem` + `BrainPhaseRunner`, `PossessedBy Operated`, the laser spot, the grammar extensions) — cross-lane allowed |
| Q-5 | the device wheel's key and the HUD layout | ⭐ **lean, as built S1d-3:** a CYCLE, not a wheel — **B** next / **Shift+B** previous (the key CE-1219's hold freed, and what a trainee already reaches for to look through binoculars); the strip shows the cycle for 2 s. What would change it: more than ~4 sources per station (then a held wheel, as T's command wheel). Layout: the mockup (panel 6) |
| Q-8 | the gateway's wire (D-5, D-36) | a SimNetGateway row when SD-C is dispatched: the primitive's space and the meta primitives on the wire; the beam's two components as entity data |
| Q-9 | an AI leader's pocket binoculars stay a held item only; a trainee is ISSUED a binoculars device | ⭐ as stated — what would change it: a need for AI to use device menus |
| ~~Q-14~~ | answered by the user (`2026-11-27`): both, crosshair first (D-80 → D-81) | — |
| ~~Q-15~~ | answered by the user (`2026-11-27`, R-4301): *"Old recordings not important, no compatibility required"* ⇒ the device goes straight into `GuidedRound` (D-86); a pinned layout hash that moves is re-recorded, not routed around | — |
| ~~Q-10~~ | does `LaserPointing` replicate to the muscle on a paused frame? | ✅ measured `2026-11-27`: YES — `NedReplicationModule` is `[TickMode(EveryFrame)]` (`NedReplicationModule.cs:55`; `DESIGN_Paused_And_Stepped_Execution.md` Appendix A row "NedReplicationModule … EVERY") ⇒ the muscle's every-frame `LaserSpotSystem` answers in pause, the spot marked `Preview` (D-78) |
| ~~Q-11 + Q-12~~ | answered — D-75 (the user drops the current binoculars in SD-S1) | — |
| ~~Q-13~~ | answered — D-76–D-78 (§3.13): the device is the weapon's FIRE CONTROL; devices use no channels | — |
| R7-13′ | measured `2026-11-27` (partial): `StatelessGizmoSystem` runs its projectors SERIALLY (no `Parallel`, no thread pool — grep of the system); the scheduler runs a BACKGROUND module's systems on its worker thread (`SystemScheduler.cs:23`, CE-3293 S2) — whether such a module writes the SAME buffer was not proven | ⭐ S1d adds a rail in the threaded node: a scope's run is contiguous (no foreign primitive inside); if it ever fails, the scope is written per producer and merged |
| ~~Q-1, Q-3, Q-6, Q-7~~ | answered | SD-2′ (unit memory) · §3f (Raylib gamepad) · R-4300 · §3k (the HUD is a projector; nothing stored) |

## ⛔ HISTORY — the decision record (rev 1 … rev 14)

Verbatim amendment rounds; superseded by §1–§9 above; do not quote as current.

*(The old §4 Rejected, §6 Rules and §9 Open questions are not repeated here: the new §4, §6 and §9 contain every line of them. The old §2 below is the rev 13 diagrams; the old §5 / §5a are the rev 13 slices and scenarios.)*

## 2. The diagrams — ⭐ rev 9 (`2026-11-27`): the settled shape (§3a … §3w)

⚠ rev 1's diagrams (a `DeviceRuntime` on the player node, a state block, `IDeviceLogic`) are moved to `## ⛔ HISTORY` at the bottom.

⭐ **The overview picture** — [`devices-architecture.svg`](devices-architecture.svg): setup, mounting, the station, the brain, the muscle, and the rules (redrawn for rev 11, §3y; it shows devices only — §3v's non-device sources are SD-S8; the mermaid below is the authority).

![Simulated devices — the planned architecture](devices-architecture.svg)

### 2a. The module view — who runs what, and who calls it each frame *(rev 12, §3k–§3z)*

```mermaid
graph TD
  subgraph STATION["station node — a player node, the editor (all-in-one), or the gateway's per-client station"]
    KM["keyboard / mouse + gamepad — drive the FOCUSED view's device"]
    REP["replica panels and trackers — a node extension, one channel per device"]
    PS["PossessionStation (existing, every frame)<br/>one control frame PER operated entity, Target = it<br/>the unit's frame names its views' ViewedDevice ★"]
    SUB["gizmo subscriber (existing, CE-215)<br/>cluster: keeps the last batch per producer ★"]
    VIEW["views — each bound to one SOURCE<br/>FrameFor: keep the HudScope{Source,Count} run once, before triage ★<br/>hud.* features on non-device sources · screen pass ★"]
    LL["LaserLayer3D ★ — every map host<br/>beams and spots, by the viewer's SensorView"]
    RA["replica adapter output — reads DevicePanel"]
    GW["gateway → GizmoFrame → external IG"]
  end
  subgraph BRAIN["brain node — owns the device entity; its blackboard never leaves"]
    ING["frame-apply ROUTINE ★ (extracted from PossessionSystem)<br/>authorised by HeldBy (PossessedBy) · newest Seq → the target's own OperatorInput<br/>devices: the walk writes PossessedBy Mode=Operated on an operator change ★"]
    PSY["PossessionSystem (existing, WhenTimeAdvances)<br/>unit targets only"]
    BTS["BrainTickSystem (existing, WhenTimeAdvances)<br/>every brain EXCEPT devices — cadence, SOP, step window"]
    PDT["DeviceTickSystem ★ (EveryFrame · Simulation, after BrainTickSystem)<br/>DeviceInfo entities · paused or not (sim dt — 0 in pause) · off while ReplayState.IsActive<br/>pre-pass: start / restart the device behaviour · ingest the device frames · tick"]
    RT["BrainPhaseRunner ★ — the shared phase, serial and parallel<br/>(BehaviorRunners · finish hook · fault) — no BrainPhase.Prepare"]
    DB["the device's behaviour — one stateful action<br/>its UnitMemory state, DevicePose ★, DevicePanel ★, LaserPointing ★ (with Power)"]
    SGS["StatelessGizmoSystem (existing, every frame)<br/>runs the device's HUD projector → HudScope + screen primitives"]
    PUB["gizmo batch publisher (existing)"]
  end
  subgraph MUSCLE["muscle node"]
    LSS["LaserSpotSystem ★ (every frame)<br/>terrain + bodies, synchronous → LaserSpot"]
  end
  KM --> PS
  REP --> PS
  PS -->|"OperatorControlFrameEvent → the TARGET's owner (interaction transport)"| PSY
  PS -->|"a device target"| PDT
  PSY --> ING
  PDT --> ING
  BTS --> RT
  PDT --> RT
  RT --> DB
  DB -->|"DeviceMessageEvent to a linked device (command buffer → transport → its owner, next tick)"| RT
  DB --> SGS
  SGS --> PUB
  PUB -->|"DebugPrimitivesBatch"| SUB
  SUB --> VIEW
  SUB --> GW
  DB -->|"DevicePanel, replicated on change"| RA
  DB -->|"LaserPointing"| LSS
  LSS -->|"LaserSpot"| LL
  LSS -->|"LaserSpot"| DB
  DB -->|"LaserPointing"| LL
```

*What the picture shows that prose hid (rev 12, D-72 / D-73): a device never enters `BrainTickSystem` — `DeviceTickSystem` ticks it every frame, paused or not, so each event is read ONCE; both tick systems share ONE phase runner and both frame consumers ONE frame-apply routine, authorised by `PossessedBy` (`HeldBy`). ⛔ The rest of this caption is rev 9 (history): the two brain-tick entries feed ONE routine — the measured reason for two entries is the step window
(§3t): the existing tick must keep reading every event since its last run, so the paused-frame tick is a separate EVERY-FRAME entry that only
devices pass. Every arrow into the brain is a control frame or a message addressed to its TARGET, so nothing ever writes another entity, and the
same routing works when the devices live on different nodes. In the editor configuration the three node boxes are one process.*

### 2b. The classes *(rev 12)*

```mermaid
classDiagram
  class SeatDto { <<existing, grows>> Role Station · Accepts plus Device · OperatedBy · StartWith }
  class Mountable { <<NEW, moved out of WeaponSystemParams>> MountKinds · Portable — its PRESENCE is the item gate (IsMountable) }
  class Stations { <<NEW public lookup — generalises WeaponSystems.Controlled>> OperatedBy(host, seat) → the items a seat runs }
  class FrameIngest { <<existing code, extracted>> unit or device target · HeldBy · newest Seq }
  class PossessedBy { <<existing, grows>> StationNodeId · Mode (+ Operated) · Epoch — two writers split by Mode · Release keeps an Operated behaviour }
  class OperatorInput { <<existing, grows>> the newest frame — on the unit AND on a device · StationId + Epoch, reset on an operator change }
  class DeviceDefDto { <<NEW, TKB>> channel names · message kinds · stacking offset }
  class DeviceInfo { <<NEW, unmanaged, recorded>> DeviceTypeId — the device marker: paused tick, HUD key, not a unit }
  class BrainTickSystem { <<existing, WhenTimeAdvances>> every brain except devices · cadence · SOP }
  class DeviceTickSystem { <<NEW, EveryFrame, Simulation after BrainTickSystem>> DeviceInfo only · starts / restarts the device behaviour · off under ReplayState }
  class BrainPhaseRunner { <<existing code, extracted>> serial + parallel phase · BehaviorRunners · finish hook · fault · no Prepare }
  class RangefinderParams { <<NEW, params DTO>> }
  class RangefinderState { <<NEW, UnitMemory, brain only>> Mode · Menu · zoom step · LastRange · last Seq and press counts · link inbox }
  class RangefinderBehavior { <<NEW>> resolver · BTreeDefinition · StatefulAction }
  class RangefinderHudGizmo { <<NEW, GizmoProjector>> HudScope then screen primitives }
  class DevicePanel { <<NEW, unmanaged, replicated on change>> LampBits · Blink · Values16 · Text4 }
  class DevicePose { <<NEW, unmanaged, replicated>> Orientation · Offset — written by the device only }
  class DevicePoses { <<NEW, one resolver>> World(view, device) = the mount chain ∘ pose }
  class DeviceLinks { <<NEW>> Peer2 — where its messages go }
  class DeviceMessageEvent { <<NEW>> Target · From · Seq · Kind · 64 B binary or JSON }
  class OperatorControlFrameEvent { <<existing, grows>> Target · Seq · Axes4 · PressSeq16 · Orientation · Position · BodyOffset · ViewedDevice }
  class LaserPointing { <<NEW, unmanaged>> On · Band · Power · Direction }
  class LaserSpot { <<NEW, unmanaged>> up to 4 points, each with the Entity hit · Preview in pause — written by the muscle }
  class LaserLayer3D { <<NEW, every map host>> }
  class DebugGizmoLayer { <<existing, grows>> Screen primitives join the card pass · FrameFor keeps the bound source's HudScope run }
  class HudScope { <<NEW meta-primitive>> Source network id · Count — BeginScope / EndScope · drawn only by a bound view }
  SeatDto ..> Stations : OperatedBy
  FrameIngest ..> PossessedBy : HeldBy authorises
  Stations ..> PossessedBy : the walk writes Mode=Operated
  FrameIngest --> OperatorInput : the target's own
  DeviceTickSystem --> FrameIngest
  RangefinderBehavior ..> OperatorInput : reads its own
  DebugGizmoLayer ..> HudScope : filters by
  Stations ..> Mountable : Accepts
  BrainTickSystem --> BrainPhaseRunner
  DeviceTickSystem --> BrainPhaseRunner
  DeviceTickSystem ..> DeviceInfo : filter
  RangefinderHudGizmo ..> DeviceInfo : keyed on
  BrainPhaseRunner --> RangefinderBehavior
  RangefinderBehavior --> RangefinderState : self only
  RangefinderBehavior --> DevicePanel : PanelOut on change
  RangefinderBehavior --> DevicePose : self only
  RangefinderBehavior --> LaserPointing : writes
  RangefinderBehavior ..> LaserSpot : reads
  RangefinderBehavior ..> DeviceMessageEvent : sends and receives
  RangefinderBehavior ..> DeviceLinks : peers
  RangefinderBehavior ..> RangefinderParams : resolved from
  RangefinderHudGizmo ..> RangefinderState : reads
  DevicePoses ..> DevicePose : reads
  DevicePoses ..> Stations : walks the mount chain
  LaserLayer3D ..> LaserPointing : reads
  LaserLayer3D ..> LaserSpot : reads
  DebugGizmoLayer ..> RangefinderHudGizmo : draws its run
  DeviceDefDto ..> Mountable : writes at creation
  DeviceDefDto ..> DeviceInfo : adds at creation
```

*What the picture shows that prose hid: a device TYPE is the four `Rangefinder*` boxes — params, state, behaviour, HUD — in one folder (D-57); every
other box is shared by all devices. Every arrow out of the behaviour is to its OWN components or to a message; the only cross-entity reads are
`DevicePoses` walking the mount chain and the muscle's `LaserSpot`.*

### 2c. The sequence — a press while PAUSED changes the HUD *(rev 12)*

```mermaid
sequenceDiagram
  participant P as panel or keys (station)
  participant S as PossessionStation
  participant X as interaction transport
  participant T as DeviceTickSystem (brain, every frame)
  participant D as RangefinderBehavior (device entity)
  participant M as LaserSpotSystem (muscle)
  participant G as HUD projector (brain)
  participant V as view on the station
  P->>S: RANGE pressed (frame N, sim paused)
  S->>X: control frame, Target = the rangefinder, PressSeq + 1
  X->>T: delivered to the device's owner, readable at frame N+1
  T->>T: the frame-apply routine — HeldBy(device, station) (PossessedBy Mode=Operated) ⇒ its OperatorInput = the frame (newest Seq)
  T->>D: the shared phase runner (a DeviceInfo entity · not while ReplayState.IsActive)
  D->>D: a new press ⇒ LaserPointing On (its own component)
  D-->>M: LaserPointing replicated
  M->>M: trace terrain and bodies, synchronous
  M-->>D: LaserSpot (range)
  D->>D: state.LastRange = range (its UnitMemory)
  G->>G: HudScope{Source = the device, Count} + "452 m" from the state
  G-->>V: gizmo batch (editor: the local buffer)
  V->>V: FrameFor keeps its bound source's run (Count primitives) · draws it in the screen pass
  Note over T,D: devices tick every frame, paused or not · in pause they write only themselves (R-4300) · each event is read once (no step window)
```

*What the picture shows that prose hid: in pause the device still answers within a few frames (bus N+1, the muscle hop, the HUD) — and resuming
re-reads nothing: the device tick is every-frame, so each frame's events are read exactly once (D-72).*

## 3. Decisions (leans — for the user's nod)

| # | decision | why |
|---|---|---|
| SD-1 | ⭐ **a device is an ENTITY** of a device TKB type (`DeviceInfo` + its state block); attached to a holder by **boarding one of his carried-item stations** (Hands, Back — the §8m machinery), else **lying in the world** with its own position | the user's requirement; carrying, dropping, picking up, replication and late join already exist for portable weapons (Entity Control §8m) — reused, not rebuilt |
| SD-2 | ⭐ **the generic state block**: `DeviceStateBlock` in size TIERS (e.g. 256 / 1024 bytes), unmanaged, recorded as bytes; a header names the device type and the layout version; the LAYOUT is the device logic's (a struct it overlays) — the recorder knows nothing about it | the user's call; the `BlueprintBlackboard` tier precedent; unmanaged ⇒ no GC churn in replay (CLAUDE.md "new components") |
| SD-3 | **what the world must know is not only in the block**: effects reach the world through EXISTING seams (an order, a report, a designated point, a weapon's control); the block is the device's own memory | the AI and other nodes read typed seams, never a device's private layout |
| SD-4 | ⭐ **the generic device I/O model** — `DeviceIo`: buttons (id, down / up), axes (id, −1…1 or 0…1), lamps (id, off / on / blink), displays (id, a text grid and simple glyphs; a bitmap later) | the user's call: ONE API for every panel, real or virtual |
| SD-5 | ⭐ **adapters ("drivers")**: keyboard / mouse (through the keymap's device scope), joystick / gamepad (a NEW input backend), a physical replica (a driver in a node extension speaking one small generic protocol) | the user's call; the logic never knows which |
| SD-6 | **the logic runs on the node that operates the holder** (the player node; with a gateway seat, the server node) and writes the block there; other nodes see the replicated block | the station already runs there; one writer per block (R-4212) |
| SD-7 | **the view owns the camera while a device is active**: FOV / zoom steps, a sensor mode (eye / night / thermal — the sensor view tied to the device, Sensor View G-10), a reticle; the HUD is a **data model** (`DeviceHudModel`, the `FighterHudModel` precedent) drawn by the station — so an external client can draw it later | the station owns the camera today; a data model keeps the DPS path open |
| SD-8 | **a device sub-mode of the Embodied hat**: the active device's controls are a keymap scope above the person's own keys; one key / a device wheel switches between the devices he carries; "none" returns to the plain soldier | Seats and Hats: one hat, one camera owner |
| SD-9 | **issued devices** = the devices attached to his avatar; slice 1 pre-attaches them in the scenario; creating and attaching at run time uses the same boarding path (later) | the user's call |
| SD-10 | **per-station feature switch** (later slice): which device types a station may use — a station layer under the node features | Node Features is per node today |
| SD-11 | **the existing binoculars / zoom / sight branches** in the station become the first devices (behaviour unchanged), so there is ONE device path, not a device framework beside hard-coded branches | ruling 9 |
| SD-12 | **recording and the debrief**: the block and `DeviceInfo` are recorded; replay restores them and the view can redraw a device's display as it was | the user's call |

## 3b. ⭐ rev 3 — one generic output description, the HUD as gizmos, the device in pause (user, `2026-11-27`)

🔒 User: *"Regarding the device output, I would like this to be some kind of generic description and not specific structure per each device … the
scheme of this structure will be known by the device logic, and the device adapter"* · *"What about drawing the head-up display on the player's
station? Couldn't it be expressed by the gizmo technology, leaving the logic on the brain node on one single place?"* · *"the looking from the
device, including the zoom levels, might need to be enabled also when the simulation is paused … the brain logic of the device might need to tick
also in pause, but it needs to be very well aware that this is a paused mode and not the live. Recording system already supports recording in pause."*

✅ **Measured:** gizmo primitives already travel between nodes — the `DebugPrimitivesBatch` DDS topic, applied by
`Hrot.Network.NED/Gizmos/DebugPrimitivesIngressTranslator.cs` (latest batch per node replaces the buffer), and GizmoMap draws **screen-space**
primitives (`CoordinateSpace.Screen`, `DebugPrimitiveRenderer2D.cs:312`). ⚠ It is a DEBUG path today: per node, not per station, not recorded.
⚠ **R-3114**: *"nothing a unit's AI does takes effect on a paused frame"* — a device ticking in pause must stay inside it (SD-19).

| # | rev 3 decision (supersedes) | why |
|---|---|---|
| SD-14′ | ⭐ **ONE generic output description for every device** — `DeviceOutputs` (unmanaged, recorded): a schema id + version, then an opaque bounded payload whose LAYOUT the device logic and the adapter share (the transport and the recorder never look inside) — ⭐ its standard content is a **display list**: screen-space primitives (text, lines, rectangles, symbols, a bitmap later) in the device's own display coordinates, plus lamp values and named fields; sent on change, in a few parts | the user's call: one transport for any device; a display list is generic AND drawable by any consumer |
| SD-17 | ⭐ **the HUD on the station = that display list drawn as SCREEN-SPACE GIZMOS** by one generic `DeviceHudProjector` — no device-specific drawing code on the player node; the logic stays on the brain, in ONE place | the user's call; GizmoMap already draws screen-space primitives |
| SD-18 | **a physical replica's adapter** renders the SAME display list onto its LCD and maps the lamps to its LEDs; the keyboard adapter's on-screen panel is the gizmo HUD itself | one description, every consumer |
| SD-19 | ⭐ **local bindings**: a display-list element may name a LOCAL value the player node fills each frame — heading, pitch, the current zoom, the point under the reticle — so a compass tape or reticle follows the trainee's head without a round trip (SD-15) | a display that must move with the camera cannot wait for the brain |
| SD-20 | ⭐ **the device ticks in PAUSE, knowingly**: the device runtime runs every frame (not only when time advances), and the behaviour gets `DeviceTick.Paused`; paused, it may change only the DEVICE's own state and outputs (pages, menus, zoom step, sensor mode, reticle, a measurement shown from the frozen scene) — ⛔ never a world effect (no order, no designation, no shot: refused, or queued for the first live frame, the device's choice and shown on its display) | R-3114 holds for the world; the instructor's "observe the frozen scene" works; the recorder already records in pause |
| SD-21 | **the replay draws the HUD** from the recorded `DeviceOutputs` (behaviours do not run in a replay) — the trainee's display exactly as it was | the debrief sees what the trainee saw |
| SD-22 | **the gizmo transport becomes a production path**: per STATION addressing (the `StationId`), on change, never a debug-only buffer | ⚠ to design with ui: today's `DebugPrimitivesBatch` is per node and debug-only — reuse its primitives and renderer, give device outputs their own topic (`DeviceOutputs` above), never the debug one |

✅ SD-20 APPROVED as ruling **R-4300** (user `2026-11-27`: *"Yes, record that exception."*) — an exception to R-3114 for device-local state only.

## 3c. Local bindings — how a gizmo reads a value the player node supplies (SD-19, investigated `2026-11-27`)

🔒 User: *"the idea of providing a local value to the gizmo renderer is interesting … What would it take? How to teach the gizmo renderer to take
some external provided value, and how to encode what value, what gizmo should be reading."*

✅ **Measured — the gizmo library already has both halves:**

| precedent | where | what it proves |
|---|---|---|
| **meta-primitives** — non-visual primitives that configure the renderer (`ContextMenuBinding`, `InputCaptureBinding`, `MainMenuBinding`, `LayerControlMask`) | `GizmoMap.Contracts/Primitives/DebugPrimitiveShape.cs` (11–14) | a binding can travel as ONE more primitive in the same batch, no new channel |
| **two-pass resolve** — `SpatialAnchor` primitives are cached in pass 1 and the primitives that reference them are resolved in pass 2, in place, on the receiving client | `GizmoMap.Presentation/Rendering/DebugPrimitiveRenderer2D.cs:70-90` | the renderer already late-binds data the sender did not know |
| **interned strings** — long text and JSON travel as a `StringHash` resolved through an intern map | `GizmoTextDraw.cs:28-35`, `DebugGizmoLayer.cs:80` | a format template can travel the same way |
| the primitive is a fixed **64-byte** union (a 40-byte payload per shape) | `DebugPrimitive.cs` | a binding fits in one primitive |

⭐ **The mechanism — a `ValueBinding` meta-primitive** (a new `DebugPrimitiveShape`), evaluated in the renderer's existing two-pass resolve:

| field (in the 40-byte payload) | meaning |
|---|---|
| `ValueKey` (uint) | WHICH local value — the FNV-1a hash of a dotted name from a fixed vocabulary (below) |
| `Mode` (byte) | WHAT it does to its group: **Translate** X / Y (value × scale + offset), **Rotate**, **Scale**, **Format** (text), **ShowIf** (visible when the value is in [min, max]) |
| `GroupId` (ushort) | the primitives it moves — those of the same batch whose `SubElementId` equals it |
| `Scale`, `Offset`, `Min`, `Max` (floats) | the mapping, the clamp, the wrap (a 0–360° heading tape wraps) |
| `FormatHash` (uint) | for Format: an interned template, e.g. `"{0:000}°"` |

- **Pass 1** collects the bindings (as it collects anchors); **pass 2** asks the player node's **`ILocalValueSource`** for each key once per frame and applies
  the mode to its group — array-backed, 0 B per frame.
- **The vocabulary** is a short, documented contract the device logic picks from: `camera.heading`, `camera.pitch`, `camera.fov`, `camera.zoomStep`,
  `reticle.range` (a local ray under the reticle), `station.paused`, `time.sim`. An unknown key hides its group and logs once.
- **Who supplies values**: the possession station (camera, reticle, pause); a physical replica's adapter may add its own (an encoder on the
  device) through the same interface.
- **A compass tape** = a ruler of lines and labels in one group + a Translate-X binding on `camera.heading` with wrap 360 + a clip window —
  ⚠ a **clip rectangle** meta-primitive (scissor) is the one more piece it needs.
- **Other renderers** (the Unreal client through the gateway) implement the same small binding table with their own camera — the binding is DATA,
  not code.

**What it takes** (a ui-lane slice inside SD-S1): the new shape + payload in `GizmoMap.Contracts`; the bind step in the two-pass resolve; the clip
rectangle; `ILocalValueSource` + the vocabulary; the station as the first source; a frame rail (a fake source moves a bound group by an exact
offset; 0 B per steady frame); one sample — the rangefinder's compass tape and range readout.

## 3d. A device's laser — the beam and the spot (user, `2026-11-27`)

🔒 User: *"Sometimes we need to render the laser beam going from the device … what part will be responsible for giving or controlling the beam
renderer? And how to make sure it responds to trainees' inputs … the laser beam is a global entity which needs to be displayed by every other node
if their sensor allows for it … the hit testing … needs a raycast … a laser spot … is seen by the observation devices having a sensor capable of
seeing it … so it needs to be replicated."*

| # | decision (lean) | why |
|---|---|---|
| LS-1 | ⭐ **the emission is a recorded, replicated component on the DEVICE entity** — `LaserEmission` (unmanaged): on / off, its band, the pointing (origin on the device, direction), the **authoritative spot** (the point it hits, the entity and part it hits, or none). ⛔ not a separate beam entity | the device already carries the pose, the owner and the recording; a second entity would have to be kept in step with it every frame |
| LS-2 | ⭐ **the pointing comes from the device's own orientation**, and that comes from the trainee's input through the device I/O: the mouse look in virtual mode, an orientation sensor (an axis set) on a physical replica — the SAME path either way | one rule for every panel (SD-4); turning the real device and moving the mouse are both axes |
| LS-3 | ⛔ *superseded by LS-14 (the muscle computes it, not the brain)* ⭐ **ONE node computes the spot**: the node that runs the device's logic (the brain, rev 2) traces the beam each frame while it is on — the existing world trace (`IWorldQuery`, the sight purpose: what stops light) plus the bodies on the line — and writes the spot; sent on change (a distance and rate threshold), smoothed on the receivers | one authoritative spot that every other system reads — never N nodes disagreeing about where the light is |
| LS-4 | ⭐ **the trainee's own view is predicted locally**: on his player node the beam and spot are drawn from his LOCAL look and a local trace, so they follow the mouse with no round trip; every other node draws the replicated emission | the same split as SD-15 (look stays local); the trainee never sees his own beam lag |
| LS-5 | ⭐ **visibility is ONE shared rule** — "is this band visible to this viewer's sensor?" (eye / night vision / thermal, and later a device's own optic) — called by HROT's 3-D map, by the external IG through the gateway, and by the AI's perception | the shared look-library pattern (`Hrot.Look`, renderer-facing rules in one place) |
| LS-6 | **the spot is a replicated point other systems may READ** — an AI observer's perception (a sensor that sees the band), the after-action review; what any weapon model does with it is owned by the weapons design, not here | the device only emits; consumers read through their own designs |
| LS-7 | **recorded**: the replay draws the beam and the spot as they were | `LaserEmission` is a recorded component (SD-12) |
| LS-8 | **in pause** (R-4300): the trainee may point and see where it would fall on the frozen scene; the emission is a device-local display — ⛔ no world effect is raised from a paused frame | R-4300 |

### 3d-2. An AI vehicle's designator, and tracing in pause (user, `2026-11-27`, investigated the same day)

🔒 User: *"What if the target designator is mounted on a vehicle which is driven by the AI with no actual device, purely as a game logic? Does it
make sense to create a device entity in this case? … If it is an overkill or problematic, then the independent laser beam entity is still an
option. Also not clear if the ray-cast queries are working in pause when sim time is frozen."*

📐 Measured (graph `search_graph` `.*(Hit|Body|Spatial|Proximity)(Index|Grid|Hash|Volume).*` Class — 13; grep `laser|designat` over the toolkits —
only the squad's *designated target*, no laser code exists):

| claim | code | design basis |
|---|---|---|
| a vehicle already carries its turret, mounts and sensors as PART entities | ✅ `PartMetadata.cs:14` (parent + instance id); `PartIndex.cs:10-22` (*"a weapon mount, a turret, a sensor, a behaviour-owned sensor"*) | Q79 §0.10 (parts reuse the instance id on the wire) |
| the terrain trace is a plain synchronous query — no per-tick cache | ✅ `TerrainWorldQuery.cs:89-130` (`SightBlocked`, `Trace` read `TerrainWorld`, the doors, the clouds) | — |
| the entity ray SOLVER does not run in pause | ✅ `RaycastSolverSystem.cs:47` `[TickMode(WhenTimeAdvances)]`, request/result EVENTS | R-3114 |
| the entity grid is rebuilt only when time advances, but can be queried synchronously | ✅ `SpatialHashSystem.cs:22` `WhenTimeAdvances`; `SpatialHashGrid.QuerySegment` (`SpatialHashGrid.cs:230`), already read that way by `BallisticsSystem` | — |
| a system that must work in pause declares `EveryFrame` and stays 0 B | ✅ precedent `UnderFireSightSystem` (`UnderFireSight.cs:217`, *"a scenario load while PAUSED must still get its sight"*) | R-4300 |

| # | decision (lean) | why |
|---|---|---|
| LS-9 | ⭐ **the laser system is generic over `LaserEmission`, whoever carries it** — it does not know about devices, I/O or HUDs. A device is ONE way to set the pointing; an AI is another | one laser path (ruling 9): the spot, the replication, the visibility rule (LS-5) and the recording are the same whether a trainee or an AI lases |
| LS-10 | ⭐ **an AI vehicle's designator is a PART entity of the vehicle** (`PartMetadata`, like its sensor or weapon mount), carrying `LaserEmission` and nothing else — no `DeviceIo`, no `DeviceOutputs`, no HUD. The vehicle's AI sets its pointing (aim at the ordered target, through the part's own orientation, as a turret aims); the laser system does the rest | ✅ not overkill: parts are the existing, indexed (`PartIndex`), replicated way a vehicle carries a sub-system, so this adds ONE part per designating vehicle and no new mechanism. ⭐ The trainee's device mounted on a vehicle station is the same shape — a child entity with `LaserEmission` — so the two cases meet by construction |
| LS-11 | ⛔ **not an independent beam entity** — and ⛔ not `LaserEmission` on the vehicle entity itself | a beam entity has no pose of its own (it must copy the emitter's every frame) and a lifecycle per lase (spawn / despawn churn on the wire). On the vehicle itself it would work for one emitter, but loses the mount's own orientation and offset, and a second emitter (a sight + a designator) cannot exist — the part costs about the same and has neither problem |
| LS-12 | ⚠ *the node is the MUSCLE (LS-14)* ⭐ **tracing in pause works, with one rule**: the laser step is `[TickMode(EveryFrame)]` (it must, for LS-8); it traces the terrain with `IWorldQuery` (synchronous, ✅ works frozen) and the bodies with a SYNCHRONOUS `SpatialHashGrid.QuerySegment` + a live narrow phase — ⛔ never `RaycastRequestEvent`, whose solver does not run in pause. It writes nothing that has a world effect on a paused frame (R-3114 / R-4300): in pause it only refreshes the drawn spot | ✅ the trace reads only state that does not change while time is frozen. ⚠ The one gap: the entity grid is the last advanced tick's, so an entity MOVED or PLACED by an edit during pause is found by the beam only after the next step — said, accepted for a preview (LS-8); a rail pins the frozen-world case |
| LS-13 | an AI-driven designator does NOT lase in pause | its pointing is set by the AI, which is frozen (R-3114); the last replicated emission stays drawn. Only a trainee's device (R-4300) re-points in pause |

### 3d-3. The brain asks, the muscle traces — and the part id space (user, `2026-11-27`)

🔒 User: *"the brain might not have direct access to the terrain with raycasts … it needs to send a request to the muscle node. So do not expect
the answer coming immediately. Only the muscle node knows the current state of the terrain in details necessary for the raycasting."* · *"is
that … entity indexing working for different kind of child entities … the sensors have some index range … the devices might need different
range … the index is shared, it's not per subentity type, correct?"*

| claim | code | design basis |
|---|---|---|
| the brain node HAS the static terrain world (every ECS node loads it) | ✅ `RoleLoadRequirements.cs:33-39` (`UniversalParts`) | R-182 / R-183, `DESIGN_Terrain_World.md` §5 |
| ⭐ but hitting BODIES lives on the muscle: the ray solver and ballistics are registered by the SimHost combat module | ✅ `Hrot.SimHost/Modules/CombatModule.cs` (the only production registrar) | HL-2 (people hit by their body parts — the muscle's pose) |
| perception's contact memory is muscle-only, sent to the brain as changes | ✅ `DESIGN_Sensors_And_Doctrine.md:63, :453` | R-185 |
| the part id is ONE space per parent, shared by every kind | ✅ `PartMetadata.cs:14-17` (parent + `InstanceId`); `PartIndex` sorts a parent's parts by id, ties in entity order | Q79 §0.10 (the wire keys a part by root + descriptor + instance) |
| kinds are kept apart partly by RANGE, partly by the kind's own component | ✅ TKB sensors `1000+i` (`SensorChildFactory.cs:25`), turrets `2000+i` (`TurretParts.cs:20`); weapon mounts `0..n` (`CombatTkbTranslator.cs:122`) and behaviour EQS sensors `1..` (`EqsChildSensor.cs:129`) OVERLAP and are told apart by `WeaponMountInfo` / `EqsSensor` | — |
| ⚠ some lookups trust the range alone | ✅ `TurretParts.cs:66`, `RaycastSolverSystem.cs:371`, `TurretPoseSource.cs:45` match `InstanceId == 2000` with no kind check | ⛔ searched, none found — the ranges are convention, written nowhere |

| # | decision (lean) | why |
|---|---|---|
| LS-14 | ⭐ **the MUSCLE computes the spot; the brain only sets the pointing.** Split the component the usual intent / status way: `LaserPointing` (on / off, band, direction — written by whoever points: the trainee's device logic or the AI) and `LaserSpot` (the hit point, entity, part — written by the muscle that simulates the emitter's body, every frame it is on). ⛔ no request / reply: the muscle reads the replicated pointing and answers through the replicated spot, ONE hop late | ✅ the muscle owns the bodies and their poses (HL-2) and the combat ray path; one writer per component. ⭐ The latency is hidden where it matters: the trainee's own beam is predicted locally (LS-4); everyone else sees the spot one hop late, like any other replicated state |
| LS-15 | ⭐ **the laser step runs on the muscle `[TickMode(EveryFrame)]`**, LS-12's synchronous trace, there | the muscle is where the entity grid and the bodies are |
| LS-16 | ⭐ **devices and designators take their own part-id range: `3000+i`**, written as a named constant beside the others; and their lookups check the kind's component too (`LaserPointing` / the device component), never the id alone | ✅ ids are one space per parent; a range keeps them off the turret's `2000` that three lookups trust blindly. ⭐ Both, because the id alone is how a collision would hide |
| LS-17 | file a tracker row: **write the part-id ranges down in ONE place** (a `PartIds` table: mounts `0..`, EQS `1..` by component, sensors `1000`, turrets `2000`, devices `3000`) and give the turret lookups a kind check | ⛔ today the ranges live only in three constants and the mounts / EQS overlap is safe only because every lookup of theirs filters by component |

⚠ Not measured: whether the brain's pointing replicates to the muscle on a PAUSED frame (R-4300 needs it for a trainee re-pointing in pause). The
trainee's own view does not depend on it (LS-4, local); everyone else's does ⇒ measure in SD-S1 before building LS-8 for other viewers.

⚠ To measure first: whether the trainee's look direction already reaches the brain node in the control frame (the frame carries aim fields —
`OperatorControlFrameEvent`), and the cost of one trace per lasing device per frame on the brain node.

## 3a. ⭐ rev 2 — the device runs on the BRAIN (user, `2026-11-27`)

🔒 User: *"Could we reuse the brain blackboard components and its dynamic allocation mechanism directly, meaning the device logic will run on the
brain … make the status in the form of an allocated record in the Blackboard made available for the blueprints … majority of the logic of the
device will be for sure written in C# … if we define that the device logic runs on a brain node then only all the inputs to it and outputs from it
towards the player are replicated … I lean to events … for the output side, the status structure is probably better for late join"*.

✅ **Measured — it already exists: UNIT MEMORY** (Q87, **R-237**, `FDP/Toolkits/Fdp.Toolkits/Behavior/UnitMemory.cs`): a `[UnitMemory]` struct is
ONE slot in an entity's blackboard store, keyed by its TYPE, allocated on first touch (appended mid-tick, nothing moves), guarded by a layout
hash (a changed struct or an older recording re-initialises, never mis-reads), **recorded, not scenario-saved**, shared by every behaviour of that
entity — reached by C# (`UnitMemory.Ref<T>`), by a BTree / HSM `ref` param, and ⛔ NOT by blueprints today (the **`GetShared` / `SetShared`** nodes were removed with CE-440 — restoring them is CE-4705)
(R-237; present in the blueprint compiler's node set — ⚠ end-to-end on a device not yet measured).

| # | rev 2 decision (supersedes) | why |
|---|---|---|
| SD-2′ | ⭐ **the device's logic state is a `[UnitMemory]` struct per device type** (e.g. `RangefinderState`) in the DEVICE ENTITY's blackboard — ⛔ no new `DeviceStateBlock` | ruling 9: the dynamic allocation, the layout guard, the recording and the blueprint access already exist |
| SD-6′ | ⭐ **the device entity has a brain; its logic is a BEHAVIOUR** (C# first — a BTree / HSM, or a blueprint) run as its task on the brain node; it reads its inputs, writes its unit memory, raises its effects through the existing seams | the user's call; blueprints can then operate a device too |
| SD-13 | **inputs → the brain as EVENTS** (the user's lean): `DeviceButtonEvent {device, button, down}` reliable and ordered; `DeviceAxisEvent {device, axis, value}` sent on change (dead-band, ≤ a rate) with LATEST-WINS per (device, axis) | few event types cover every panel; an axis is continuous, so only its newest value matters |
| SD-14 | ⭐ **outputs → the player as REPLICATED STATE**, not events: a `DeviceOutputs` (unmanaged — lamps, the fixed text grid of each display, the HUD model's fields, the view mode: zoom step, sensor mode, reticle) written by the behaviour, sent ON CHANGE, split into a few parts (lamps · displays · view) so one change sends one part | ⭐ late join comes free (the last value is kept); ⭐ the REPLAY shows exactly what the trainee saw from the recorded outputs, without running the logic (behaviours do not run in a replay); events re-sent on join would rebuild what a kept state already is |
| SD-15 | ⭐ **look and camera motion stay LOCAL** on the player node (mouse look, smooth zoom between steps, head movement) — the brain decides the device's MODE (which zoom step, which sensor), never the per-frame view | a round trip to another node per mouse move would lag; in the editor (one process) it is all local anyway |
| SD-16 | **the brain must tick an ACTIVE device every frame** (exempt from the brain cadence, CE-2382), an idle device rarely | a button must answer within a frame or two |

⚠ What to measure first (slice 1): ⛔ *superseded — §3f answered these before building (D-9)*; the brain cadence exemption; the
round-trip delay player node → brain → player node on a two-process run (the editor has none).

## 3e. ⭐ The independent review (`2026-11-27`) — findings and leans

A separate session reviewed the device infrastructure (§3d's beam sections were out of its scope). Spot-verified here:
`BrainTickSystem.cs:59` is `WhenTimeAdvances` · `StatefulSlotScope.cs:18` (*"its only consumer, GetShared/SetShared, went with CE-440"*) ·
`OperatorControlFrameEvent` (`Possession.cs:83`) carries the station's axes and COUNTED presses (`ShotSeq`, `CancelSeq`, `AmmoSeq` — *"a counter,
not a level, so a click … is never lost"*) · `RecorderTickSystem` checkpointing mode: *"a paused cluster writes nothing"*.

| # | finding (severity) | lean |
|---|---|---|
| RV-1 | 🔴 nothing ticks a device in pause: the brain tick is `WhenTimeAdvances` | ⭐ a **`DeviceTickSystem`, `EveryFrame`, on the brain**: it runs ONLY device behaviours, as a per-entity phase over device entities, with a `Paused` flag in the context; on a paused frame it may write only the device's OWN unit memory and outputs (R-4300's boundary), never a request to the world. Its input ingress is every frame too. ⚠ to measure in SD-S1: that the control frame reaches the brain on a paused frame |
| RV-2 | 🔴 the UML, §5's SD-S1 and §6 describe rev 1 | ⭐ **rev 4 redraws all three diagrams** for what rev 2/3 build (the brain behaviour, the input path, `DeviceOutputs`, the projector, `ValueBinding`, `DeviceTickSystem`) and re-scopes SD-S1 — after the leans here are approved, so it is drawn once |
| RV-3 | 🟠 blueprints cannot reach unit memory today (CE-440 removed the nodes) | ⭐ slice 1's device logic is **C# / BTree** (the C# accessor exists); a unit-memory BLUEPRINT node is its own later row (restore it on the R-237 shape). R-237 gets a known-rot note |
| RV-4 | 🟠 two parent links: a carried device boards a seat (a full entity), a mounted one was a `PartMetadata` part (no network id, no lifecycle, keyed by its root) | ⭐ **a device is ALWAYS a full network entity, and is ATTACHED BY BOARDING a station** — a person's Hands / Back, or a vehicle's device station (a designator's mount is a vehicle station). ⇒ input events address it, it can be dropped / destroyed, its authority is its own. ⛔ supersedes LS-10 / LS-16; the AI vehicle's designator is a device entity boarded in the vehicle (no I/O, no HUD — LS-9 unchanged). LS-17 (write the part-id ranges down) stays as a row of its own |
| RV-5 | 🟠 `DeviceButtonEvent` / `DeviceAxisEvent` duplicate the control frame | ⭐ **extend `OperatorControlFrameEvent` with a fixed DEVICE section**: the active device's id, N axes, and per-button press COUNTERS (the frame's own `ShotSeq` pattern — so presses survive latest-wins). ⛔ no second input path. A replica panel's extra controls fill the same section through its adapter |
| RV-6 | 🟠 zoom has two owners (the station today, the device output in SD-14) | ⭐ the **device output owns the zoom STEP**; the station only smooths the camera between steps. SD-11's migration says so |
| RV-7 | 🟠 SD-17 (a local projector, no gizmo wire) vs SD-22 (gizmo DDS per station) | ⭐ **keep SD-17**; SD-22 is limited to EXTERNAL renderers (an outside IG drawing the HUD) |
| RV-8 | 🟠 several stations on one node (the editor as server) | ⭐ the projector draws only the active device of THIS view's station (keyed by `StationId`); a rail with two stations on one node |
| RV-9 | 🟠 objectives cannot read an opaque payload | ⭐ `DeviceOutputs`' FIELDS are named (a name hash → value table, unmanaged) and a checks cue reads a field by name; each slice lists its expect rows; SD-S5 gets a scenario |
| RV-10 | 🟠 paused frames are recorded only in FULL mode, and all share one sim time | ⛔ *corrected by §3f D-6 (frames are wall-clock stamped)* ⭐ say it: a debrief of a paused device change needs FULL recording; the scrubber addresses paused frames by frame, not time — ⚠ measure the replay time axis in SD-S1 before promising more |
| RV-11 | 🟠 output authority / descriptors unstated | ⭐ the outputs are **separate components** (lamps · fields · display list), each its own descriptor in the device entity's descriptor group, **owned by the node that owns the device entity** (the brain running its holder) — one writer each |
| RV-12…16 | ⚪ minors: reuse `CadenceMode` (`Cadence.cs:12`) for SD-16; typos (§3b "SD-19" → SD-20; Q-6 answered by R-4300; §6's one-writer line); unbuilt dependencies named per slice (a device Take / Drop verb, a gamepad input source, a clip-rectangle primitive); a 0 B rail for the projector and the adapters too; `FighterHud` routed through the display list in a later slice | ⭐ accept all |

⚠ Not verified by the review (carried into SD-S1's first measurements): the control frame and replication on a paused frame · whether a
device entity can carry its own `BehaviorState` / blackboard (RV-1 runs device behaviours ON the device entity) · the round-trip delay · the
bundled Raylib gamepad API · `DESIGN_Player_HUD_And_Debrief`, Sensor View G-10, Air Combat §4d not yet read for contradictions.

## 3f. ⭐ The user's answers to §3e, and the measurements made BEFORE building (`2026-11-27`)

🔒 User: *"device entity cannot be boarded like a passenger, it can be attached to it"* · *"the unit memory access from the blueprints should be
likely issued like a tracked item … keep the infrastructure supporting that option later"* · *"how the head-up display on the player node knows
how to render the outputs … we do not desire to hard-code the rendering logic on the player node stations … it makes no sense to use gizmos for
the external image generator and not for internal 3D map. It should be a unified path. The head-up display should be keyed like the seat, the
same way as clients of the DPS, and the gateway is using"* · *"The recording is stamping the records with wall clock time … So we can replay
also happening during the pauses exactly"* · *"No measurements should go to the first implementation step … needs to be done prior
implementation and should go to the design"* · *"As most of the device logic will be hard-coded in C#, what shape would it have?"* · the other
§3e leans APPROVED.

### Measured (code, `2026-11-27`)

| question | answer | evidence |
|---|---|---|
| is there an attachment of one network entity to another that is not a passenger? | ✅ **the `Station` seat role**: a weapon ENTITY is mounted on a host by occupying a seat of role `Station` (it stands at the seat's place and facing; it is no passenger — no crew, no pose); a host type's `StartWith` fills it at placement | `DESIGN_Weapon_Systems.md` §2 (`SeatDto` role `Station`, `Accepts`, `StartWith`; *"a weapon in a Station seat stands at the seat's place, facing"*); DPS `SeatRoleStation` (`DpsTypes.idl:105`). graph `.*(Attach\|Attached\|Mounted\|Carried\|Holder).*` Class — 60, no entity-to-entity attach component |
| do control frames reach the brain on a PAUSED frame? | ✅ **yes on the wire, ⛔ no consumer**: `NedReplicationModule` is `EveryFrame` with no pause gate, so the interaction ingress publishes `OperatorControlFrameEvent` every frame; its only consumer `PossessionSystem` is `WhenTimeAdvances` | `NedReplicationModule.cs:55, :719` (grep `paus` → 0); `InteractionTransport.cs:139`; `Possession.cs:197` |
| can a device entity run its OWN brain? | ✅ **yes**: the brain tick walks every entity that has an owned `BehaviorState`, by brain tier — not only units ⇒ the device's logic and its `[UnitMemory]` live ON the device entity (self-only, R-4212 — no cross-entity write) | `BrainTickSystem.cs:176` (`WithOwnedWhen<BehaviorState>`), `:229` (tiers) |
| does the recorder separate paused frames? | ✅ **yes**: every frame carries a WALL-CLOCK stamp beside sim time, so a replay can play a pause back exactly (FULL mode). ⚠ CHECKPOINTING mode still writes nothing while paused | `RecorderTickSystem.cs:153, :175` (`wallClockTicks`); `:64-66` |
| how does the gateway key a station's HUD? | ⭐ **one DDS partition per station**; a station's gizmos go out as `GizmoFrame` keyed by **`Producer` (the station's partition) + `Layer`**, a complete list of primitives per sample; the gateway runs HROT's own gizmo projectors ON the station node. ⚠ the DPS primitive is world-space only and meta primitives are not sent | SimNetGateway `DD-017` §3.2a, `DPS-Client-Guide.md` "Gizmos" |
| a gamepad source? | ✅ the bundled `Raylib-cs 7.0.2` exposes `IsGamepadAvailable`, `GetGamepadAxisMovement`, `IsGamepadButtonPressed` … ; HROT calls none yet | the package's exports |
| how is a hand-written C# behaviour shaped? | ⭐ a blackboard struct + a `[BehaviorResolver]` (params → block) + a `[BTreeDefinition]` whose tree is often ONE stateful action | `AdvanceToBehavior.cs` — `.StatefulAction(bb => bb.Advance, bb => bb.State, PostureNodes.AdvanceAndAttack)` |
| the round trip player → brain → player | ⚠ **derived, not timed**: the frame leaves on the player's next egress, is applied by the device tick on the brain's next frame, and the changed outputs leave on that frame's egress ⇒ two transport hops + at most one brain frame. ⏳ a timed number needs a live cluster run — done before SD-S1 starts, not in it | the three systems above |

### Decisions (leans)

| # | decision (lean) | why |
|---|---|---|
| D-1 | ⛔ *superseded by §3g D-1′ (attached to a seat, occupying nothing)* ⭐ **a device is ATTACHED to its holder through a `Station` seat** — the weapon-entity mechanism: a person's Hands / Back stations and a vehicle's device station are seats of role `Station` that `Accepts` the device type; `StartWith` pre-attaches it (an AI vehicle's designator). ⛔ not a passenger seat, ⛔ not a new attach component. ⛔ supersedes SD-1's "boards as a passenger" wording and LS-10 / LS-16 | ✅ one existing attachment for entities that ride on another (ruling 9); a weapon already takes exactly this path, the DPS contract already names `SeatRoleStation` |
| D-2 | ⭐ blueprint access to unit memory is **CE-4705** (its own row, later); the device's state is a `[UnitMemory]` struct, so a restored node reaches it with no device change | the option stays open by construction |
| D-3 | ⚠ *the TEMPLATE half is superseded by §3g D-3′ (the device's C# produces the primitives); the one-layer-per-station half stands* ⭐⭐ **the HUD is ONE gizmo layer per station, drawn by every renderer**: the internal 3-D map and the external IG (through `GizmoFrame`, `Producer` = the station) draw the same primitives. ⭐ **No device-specific code on the player node.** The device TYPE carries a HUD **template** (data, in its TKB type: gizmo primitives — text, lines, boxes, sprites — whose values are BOUND to the device's named output fields); the device logic on the brain writes only the FIELDS (small, replicated, recorded). ONE generic projector on the station node fills the template from the fields (and the local `ValueBinding`s, §3c) into the station's `DeviceHud` layer | ✅ the rendering is data, not code, so a new device adds a template, not a renderer; the wire carries fields, not a picture; replay and late join need only the fields (the template is static). ⛔ rejected: the brain emitting the primitives itself — the HUD's drawing would live in device C#, and the whole picture would cross the wire on every change |
| D-4 | ⭐ **the HUD layer is keyed by the station** — `StationId` on HROT's player node, the station's partition (`Producer`) on the DPS wire; a node with several stations produces one layer per station | the same key the gateway already uses (DD-017 §3.2a) |
| D-5 | ⚠ *corrected `2026-11-27` (user: "you can define the screen space or world space for any primitive")* — ✅ **HROT's primitive carries its space** (`CoordinateSpace` World · Screen · EntityLocal on every `DebugPrimitive`), so the HUD's primitives are Screen and the internal map draws them so. ⛔ **The gap is only the GATEWAY's DPS wire**: its `GizmoPrimitive` has `Shape · Points · Colour · Width · Text` and no space (`DpsTopics.cs:1033`), and `HrotGizmoHost.cs:196-214` maps every primitive as world (a Text is put on the ground) and drops meta primitives. ⇒ a SimNetGateway change: carry the space on the wire (and resolve `ValueBinding`s before sending), filed there when SD-S1 is dispatched | measured in SimNetGateway `bf2a406` |
| D-6 | ⭐ RV-10 corrected: **paused frames replay exactly** (wall-clock stamped) in FULL recording; CHECKPOINTING records nothing while paused — a debrief of paused device use needs FULL mode | `RecorderTickSystem.cs:153` |
| D-7 | ⭐ **the device runs its OWN brain on the device entity** (a device brain tier); `DeviceTickSystem` (RV-1, `EveryFrame`) ticks that tier, and it reads the control frame's device section itself (the frame reaches it in pause; `PossessionSystem` does not run then) | measured above; self-only writes, so the parallel rules hold by construction |
| D-8 | ⭐ **the C# shape: one device = one behaviour of ONE stateful action** — a `[BTreeDefinition]` tree `.StatefulAction(bb => bb.Params, bb => bb.State, DeviceNodes.Rangefinder)`; the action reads the device's control section, steps its modes (an enum in its `[UnitMemory]` state — off · standby · ranging · menu …), writes its output fields. ⭐ a device with real mode structure may be a hand-written HSM instead; the infrastructure does not care | ✅ the library already writes behaviours this way (`AdvanceToBehavior`); the tree adds nothing for a device, the one action is the device |
| D-9 | ⭐ **measurements happen BEFORE a slice, in this design** — the timed round trip is the one left (⏳ above); every other question SD-S1 carried is answered here | 🔒 user |

⚠ Rev 4 (§3e RV-2) redraws the diagrams on D-1 … D-8 once they are approved.

## 3g. ⭐ The user's second answers — the seat, the station key, the HUD on the brain (`2026-11-27`)

🔒 User: *"The same seat needs to be occupied by the player, the trainee, and the device which the trainee is operating. So the device shouldn't
take another seat."* · *"I hope the station ID is not the same as node ID, because we still need to support the mode where the editor is the
server and we connect the players via … the DPS protocol."* · *"All the changes that are coming over the gizmos are actually those that really
need to be shown … like menus or whatever indicators … the device logic is still fully suited for producing the gizmos. They do not need to be
sent when they are not changing, but every change should travel over the network … which will keep the gizmo logic and the head-up display
drawing next to each other. It doesn't need to be the logic who draws it … but it's better to keep those together."* · *"often we will run
just the editor configuration, so it will have everything locally, and the latency will be minimal."*

| # | decision (lean) | why / evidence |
|---|---|---|
| D-1′ | ⛔ *superseded by D-1″ below (reuse the weapon station, no `DeviceMount`)* ⭐ **a device is ATTACHED TO A SEAT and occupies nothing**: `DeviceMount { Entity Host; byte Seat; }` (unmanaged, recorded, replicated, written by the device's owner). The seat keeps its occupant — the trainee's avatar in a vehicle's gunner seat, and the device mounted at that same seat; a person carrying a device in his hands is the host, his Hands carry station the seat. An AI vehicle's designator is mounted at a seat with nobody in it; the host type's seat lists the devices it starts with. The device stands at the seat's place (+ the device type's offset), read from the host — a read, never a write to the host. ⛔ supersedes D-1 (a `Station` seat of its own) | 🔒 user. ✅ not a second embarkation: embarkation OCCUPIES a seat (one occupant each); this is equipment AT a seat, and several devices may hang at one (the issued devices the trainee switches between) |
| D-1″ | ⭐⭐ **REUSE the weapon station — no `DeviceMount`** (user, `2026-11-27`: *"why do we need device mount? Isn't there something like that for weapons already?"*). A vehicle's device is a full entity in a seat of role **`Station`** — a MOUNT POINT in the host type's seat list, not a crew seat — whose **`OperatedBy`** names the seat that runs it: the trainee's avatar (and the player, and the `StationId`) are in the gunner / commander seat; the device is in the Station that seat operates, exactly as the HMMWV's roof M2 (Station 4, `OperatedBy 3`) is run from gunner seat 3. `Accepts` grows a `MountKinds.Device` kind; `StartWith` pre-mounts it (the AI vehicle's designator, `OperatedBy` its crew seat or −1 = the host). A hand-held device is on the soldier's carry station (`MountKinds.Carried`, Entity Control §8m). ⭐ what a seat operates is already answered by `WeaponSystems.StationsOperatedBy` (the active device of a station = its first device there; switching = the next) | ✅ `WeaponSystemDto.cs:56` (`MountKinds`: Ground · Pintle · Door · Carried · Cargo); `WeaponSystems.cs:53, :202-211` (`OperatedBy`, `StationsOperatedBy`); `DESIGN_Weapon_Systems.md` §2 (`SeatDto` `Accepts` · `OperatedBy` · `StartWith`; the HMMWV example). ⛔ NOT the other "mount": `WeaponMountInfo` + `PartMetadata` (`CombatComponents.cs:85`, `CombatTkbTranslator.cs:122`) are derived child PARTS — CGF only, never saved, no network identity — which is why a device cannot be one (§3e RV-4) |
| D-4′ | ✅ **the station is NOT the node**: `StationId` = the node in the low 16 bits + a seat index (0 … 1024) in the high 16; the editor as the all-in-one server and the gateway's one station per connected DPS client each get their own index — and the HUD layer is keyed by it | `StationId.cs:14-29` (CE-11027, `DESIGN_Player_Join.md` §12.2, Q114, R-11011); `DeployFlowApi.cs:58` allocates `StationId.Of(node, index)` |
| D-3′ | ⭐ **the device's C# produces its HUD as gizmo primitives, beside its logic**; ⛔ supersedes D-3's template. Each device type has a logic step AND a HUD step in the same class: the logic steps the modes, then the HUD step writes the display list (`DeviceHud` — a fixed-capacity unmanaged buffer of the existing 64-byte `DebugPrimitive`, text inline, `[UnitMemory]`-adjacent on the device entity) — ⭐ ONLY when it changed (a compare, so replication — change-detected per component — sends every change and nothing else, and the recorder keeps every change). On every display — the internal 3-D map and, through the gateway's `GizmoFrame`, the external IG — ONE generic projector copies the station's active device's list into that station's `DeviceHud` layer | 🔒 user: the drawing stays next to the logic that knows what changed. ⭐ **The only player-node code is generic**: the projector, and the `ValueBinding` resolution (§3c) — a meta-primitive IN the list that says *"put local value X here"* (the look heading, the reticle under the live mouse), filled from the player node's own values each frame. ⇒ device-specific code lives in ONE place (the device's class, on the brain); the player node never changes for a new device |
| D-3a | ⚠ **the list's capacity and text**: a fixed number of primitives per device (lean 64 × 64 B = 4 KB, sent only on change); text inline in the primitive (the gizmo contract's inline mode, `DebugPrimitive.cs:11-13`), a longer label split across primitives | recorded ⇒ unmanaged (CLAUDE.md "NEW COMPONENTS"); a HUD changes on a menu step or an indicator, not every frame |
| D-9′ | ⭐ **SD-S1 is built and judged in the EDITOR configuration** (the all-in-one server, everything local); the timed cluster round trip is measured before the CLUSTER slice, not before SD-S1 | 🔒 user: the editor configuration is the common case; the latency there is one frame |

## 3h. ⭐ rev 4 — the HUD is a GIZMO PROJECTOR over a small state component (user, `2026-11-27`)

🔒 User: *"The gizmos cannot be written to a component … Component cannot be so big. How does it work for the Map Gizmos?"*

📐 Measured: map gizmos never replicate primitives. **State** is replicated and recorded; every map host turns it into primitives LOCALLY each frame
with **stateless projectors** — `[GizmoProjector(typeof(SomeComponent))]` classes implementing `IStatelessGizmo.Draw(view, entity, draw)`, found by
`GizmoReflectionRegistrar` and run by `StatelessGizmoSystem` (`EveryFrame` ⇒ also in pause). ⭐ **The gateway runs the SAME registrar and projectors on
the station node** (SimNetGateway `HrotGizmoHost.cs:134-142`), so an external client gets what HROT's map draws. A behaviour's projector already lives
beside its behaviour (`Hrot.AI.Behaviors/Gizmos/HillAttackGizmo.cs`, `[GizmoProjector(typeof(BehaviorState), typeof(SimTransform))]`). The
`DebugPrimitivesBatch` DDS topic (`DebugPrimitivesBatchPublisherSystem`) ships a node's whole buffer for diagnostics — not recorded, not a state path.

| # | decision (lean) | why |
|---|---|---|
| D-3″ | ⚠ *the HUD's SOURCE is superseded by §3i D-10 (the full `[UnitMemory]` state, not `DeviceOutputs`); the projector pattern stands* ⭐⭐ **the device writes a SMALL state component; its HUD is the device type's own stateless gizmo projector** — `DeviceOutputs` (unmanaged, ~100 B: schema · mode · lamp bits · 16 values · a revision), written only on change; `<Device>HudGizmo : IStatelessGizmo`, `[GizmoProjector(typeof(DeviceOutputs))]`, in the SAME file as the device's action. ⛔ supersedes D-3′ / D-3a (a primitive list in a component) and the template of D-3 | ✅ the map-gizmo pattern exactly; the drawing sits next to the logic in source (🔒 *"better to keep those together"*); the wire and the recording carry ~100 B per change; replay and late join redraw from the state |
| D-3b | ⭐ **one HUD on every renderer by construction** — the internal 3-D map and the gateway both run the projector through `GizmoReflectionRegistrar`; the HUD primitives are `Screen` space (the gateway's wire still drops the space — D-5) | the gateway already runs HROT's projectors per station |
| D-3c | ⭐ **the projector draws only the VIEWING station's active device**: a node-local `ViewingStation` (set by the station host — the local view on the editor or player node, the DPS client's station in the gateway) → its seat → `StationsOperatedBy` → the active device; any other device draws nothing | a HUD is per station (D-4′); the gizmo system otherwise draws every matching entity |
| D-3d | ⭐ **local values are read by the projector directly** (the station's own look and zoom), ⛔ the `ValueBinding` meta-primitive (§3c) is no longer needed for the HUD — §3c is kept as history | the projector already runs on the station node; a binding resolved there added nothing |
| D-3f | ⭐ **the HUD is one more gizmo LAYER** — a `DebugTraceLayers.DeviceHud` layer and its own projector family, exactly as the other gizmos (`GizmoProjectorAttribute`: `RequiredComponents`, `Family`; the gateway sends by layer name). Three differences, all in its visibility policy, none in the machinery: it is **on whenever the viewer operates a device** (not a debug toggle in the layer menu, not driven by selection); it draws only the **viewing station's active device** (D-3c); its primitives are **`Screen` space** | user `2026-11-27`: *"the device head-up display is then basically just a layer similarly to other gizmos"* — yes |
| D-3e | ⭐ **objectives read `DeviceOutputs` by FIELD NAME** — the device type's `DeviceDefDto` names its 16 values (`"range"`, `"battery"`) | RV-9; the HUD and the checks read the same numbers |

## 3i. ⭐ rev 5 — the HUD reads the device's FULL state, not an output component (user, `2026-11-27`)

🔒 User: *"the head-up display gizmo cannot just read the output component because the device logic state is stored in the unit memory structure. So
the gizmo … would need to read the same structure to be able to render the gizmo from the full device state … the full head-up display … can contain
enormous amount of variability. So it's not just a few fields in some output components."*

| claim | code | design basis |
|---|---|---|
| a gizmo projector can read unit memory from its read-only view | ✅ `UnitMemory.GetInView<T>(ISimulationView, Entity)` (`UnitMemory.cs:58`) | R-237 |
| unit memory lives in the entity's blackboard store (`BlueprintBlackboard256 … 16384` tiers) | ✅ `UnitMemory.cs` header (*"one slot … in the unit's blackboard store"*) | Q87 |
| ⛔ the store is NOT on the wire today: brain-owned, 0 wire refs, `NoScenario` (recorded) | ✅ `HrotOwnershipGroups.cs:41-44` (brain group); grep `BlueprintBlackboard` in `Hrot/Network` → 0 | `DESIGN_Role_Affinity_Ownership.md` §3.9 (*"ABSENT … 0 wire refs"*) |

| # | decision (lean) | why |
|---|---|---|
| D-10 | ⭐⭐ **the device's `[UnitMemory]` state struct IS what the HUD draws from** — the HUD projector reads it with `UnitMemory.GetInView<RangefinderState>(view, device)`, the same struct and accessor the action writes. ⛔ supersedes D-3″'s `DeviceOutputs` as the HUD's source | 🔒 user; one state, read where it is written and where it is drawn — the HUD can be as rich as the state |
| D-11 | ⛔ *WITHDRAWN by §3j D-15 — the blackboard is never replicated* ⭐⭐ **replicate the blackboard store of DEVICE entities** (only theirs): a descriptor for the device entity's blackboard tier, brain-owned, sent on change ⇒ the station node (and the gateway's station host, and a late joiner) holds the same state. ⭐ In the EDITOR configuration (SD-S1) nothing is needed — the store is already local | ✅ a device runs its own brain on its own entity (D-7), so its store holds only the device's state — replicating it carries nothing of any unit's brain. ⚠ unit brains' stores stay off the wire |
| D-12 | ⭐ **everything else is PROJECTED from that state on the station node, by the device type's own class**: the HUD (`<Device>HudGizmo`), the replica panel's lamps and displays (`<Device>.PanelOut(in state, ref DeviceOutputs)` — `DeviceOutputs` becomes a LOCAL, unreplicated buffer for the adapter), the scenario's `device` cue (a field of the state struct BY NAME) | ✅ one replicated thing per device; every view of it is local code next to the logic |
| D-13 | ⚠ **measured BEFORE SD-C (the cluster tier)**: that a device's store does not change bytes on a steady tick — the brain framework's own slots (the action's working state, the cadence) must not churn, or the store would be resent every frame; and the store's tier size per device type (256 / 1024 B) | the replicated cost is "one store per CHANGE" only if a steady tick writes nothing |

⚠ What changes in §2: the edge *"DeviceOutputs, written on CHANGE (replicated)"* is now *"the device's blackboard store — its `[UnitMemory]`
state (replicated on change, recorded)"*, and the projector reads the state struct (diagrams updated in place).

## 3j. ⭐ rev 6 — the HUD is drawn ON THE BRAIN; the blackboard never leaves it (user, `2026-11-27`)

🔒 User: *"what's the issue with the replication? The brain runs on the brain node, it stores unit memory and whatever in the blackboard, and it never
needs to be replicated to anywhere else because the head-up display gizmos are running on the same brain node and send the head-up display gizmo
primitives over the network. So the blackboard basically never needs to be replicated and never should be replicated over the network."*

| claim | code | design basis |
|---|---|---|
| the blackboard store is brain-owned and off the wire, by design | ✅ `HrotOwnershipGroups.cs:41-44`; 0 refs in `Hrot/Network` | `DESIGN_Role_Affinity_Ownership.md` §3.9 |
| HROT already ships primitives between nodes | ✅ `DebugPrimitivesBatch` (`FrameNumber`, `NodeId`, a `DebugPrimitive` blob) + its subscriber (CE-215, `DebugPrimitivesBatchSubscriberSystem`) — but per NODE, the whole buffer, every frame: a diagnostic stream | — |
| the gateway keys a station's gizmos by station + layer, complete frames, state QoS | ✅ SimNetGateway `GizmoFrame` (`Producer` + `Layer`) | DD-017 §3.2a |

| # | decision (lean) | why |
|---|---|---|
| D-14 | ⚠ *the special system is superseded by §3k D-21 (an ordinary projector in StatelessGizmoSystem); "drawn on the brain" stands* ⭐⭐ **the HUD is DRAWN ON THE BRAIN**: a `DeviceHudSystem` (`EveryFrame`, after the device tick) finds every device that is ACTIVE at a station (`StationsOperatedBy` → the seat → its station), calls the device type's HUD drawing over its `[UnitMemory]` state (`UnitMemory.Get`), into a per-station buffer of `DebugPrimitive`s | 🔒 user; the state is read only where it lives |
| D-15 | ⚠ *the StationHud wire type is superseded by §3k D-21/D-22 (the existing batch + a StationScope meta-primitive); "the blackboard never leaves the brain" stands* ⭐⭐ **⛔ D-11 WITHDRAWN — the blackboard is never replicated.** What crosses the wire is the PICTURE: a `StationHud` frame (the existing batch encoding — a `DebugPrimitive` blob with its intern map — plus the panel outputs), **keyed by `StationId`, state QoS (a late joiner gets the last one), published only when its hash changed** | 🔒 user; no per-frame stream, no device state off the brain |
| D-16 | ⭐ **the station node runs NO device code**: the CE-215 subscriber, keyed by station, fills THAT station's `DeviceHud` layer, which the internal 3-D map draws and the gateway forwards as `GizmoFrame` (`Producer` = the station) | 🔒 *"we do not desire to hard-code the rendering logic on the player node"* — met by construction |
| D-17 | ⭐ **local values come back as `ValueBinding` meta-primitives (§3c, ⛔ D-3d withdrawn)** — the brain's picture says *"the look heading goes here"*, the station fills it each frame, so the reticle follows the mouse with no round trip | the picture is drawn far from the local values; §3c's two-pass resolve is exactly this |
| D-18 | ⛔ *superseded by §3m D-28 (a `DevicePanel` component, not the gizmo stream)* ⭐ **the replica panel's lamps and displays ride in the same frame** (`DeviceOutputs`, filled by the device's `PanelOut` on the brain) | one message per station change |
| D-19 | ⭐ **recording and replay**: the frames are NOT recorded; the device's store IS (on the brain). Replay re-runs the same projector over the restored state, so the HUD replays exactly, paused frames included (D-6) | one source of truth, the state |
| D-20 | ⭐ **the editor configuration** (SD-S1): the brain and the station are one node — the projector draws straight into the local buffer; the wire path is SD-C's | D-9′ |

⛔ Superseded by this section: D-10's *"on the station node"* (the drawing reads the state ON THE BRAIN), D-11 (replicate the store — withdrawn),
D-12's local projection (moves to the brain), D-13 (no store on the wire, nothing to measure), D-3c's `ViewingStation` (the brain draws per station),
D-3d (bindings are back). D-3f stands: the HUD is a gizmo LAYER (`DeviceHud`) on every station display.

## 3k. ⭐ rev 7 — no HUD system: the HUD is one more stateless projector on the brain (user, `2026-11-27`)

🔒 User: *"Why is the device HUD system needed? Isn't it exactly the same like for map gizmos or the gizmos that are now already using the entity brain
components like the HillAttack gizmos? … We already have one for the HillAttack gizmos. We might need to mark the gizmos with the station ID or
something."*

| claim | code | design basis |
|---|---|---|
| the brain (CGF) node already runs the stateless projectors and publishes its gizmo buffer to remote viewers | ✅ `CgfSubsystem.cs:755-777` (the map interaction pack's projectors; `CreateGizmoPublisherSystem(_cgfGizmoBuffer, NodeId)`) | CE-215 |
| a projector already reads brain state there | ✅ `HillAttackGizmo` — `[GizmoProjector(typeof(BehaviorState), typeof(SimTransform))]` (`Hrot.AI.Behaviors/Gizmos/HillAttackGizmo.cs:22`) | — |
| the batch is per node, the whole buffer, each frame a reader exists | ✅ `DebugPrimitivesBatchPublisherSystem.cs:33-50` (`FrameNumber`, `NodeId`, the blob; skipped with no reader or an empty buffer) | — |
| a primitive has no station field; scoping is done with META-primitives | ✅ `DebugPrimitive.cs:23-27` (Shape, Space, Color, TargetView, DebugLayer — the 64 bytes are full); meta shapes 10–14 (`SpatialAnchor`, `ContextMenuBinding`, …, `LayerControlMask`) in `DebugPrimitiveShape.cs:15-19` | — |

| # | decision (lean) | why |
|---|---|---|
| D-21 | ⭐⭐ **⛔ no `DeviceHudSystem`, ⛔ no `StationHud` wire type.** A device type's HUD is a `[GizmoProjector]` class (`RangefinderHudGizmo`), run by the existing `StatelessGizmoSystem` on the brain exactly as `HillAttackGizmo` is; it reads the device's `[UnitMemory]` state (`UnitMemory.GetInView`) and draws only when the device is ACTIVE at a station (`StationsOperatedBy`). The existing `DebugPrimitivesBatch` ships it with every other gizmo. ⛔ supersedes D-14 / D-15 | 🔒 user; ruling 9 — one gizmo machinery |
| D-22 | ⭐ **mark the HUD with its station by a META-primitive `StationScope { StationId }`** (shape 16): the projector emits it, then the HUD's primitives; a run ends at the next scope or the end of the device. A station node's subscriber keeps only the runs scoped to ITS station (and every unscoped primitive, as today) into its `DeviceHud` layer; the gateway keeps its station's run for `GizmoFrame` | ✅ the 64-byte primitive has no free field; meta-primitives are how the gizmo contract already binds menus, input capture and layer masks to a target |
| D-23 | ⭐ **everything else of §3j stands**: the blackboard never leaves the brain (D-15's half); the station node runs no device code (D-16); `ValueBinding` (D-17); the panel outputs (D-18 — a second meta-primitive run in the same scope); replay re-runs the projector over the restored state (D-19); the editor draws into the local buffer (D-20) | — |
| D-24 | ⚠ **"only when it changed"**: the batch today is resent every frame a reader exists. ⭐ Lean: a GENERIC change gate in the batch publisher (skip a frame identical to the last one sent, by hash) — every gizmo gains, the HUD included. ⚠ Before building it, measure that the subscriber HOLDS the last batch while none arrives (one-frame primitives, `LifetimeSeconds 0`); if it does not, the gate needs a keep-alive. Not needed in the editor configuration (SD-S1) | one rule for all gizmos rather than a HUD special case |

## 3l. ⭐ The generic output encoding — one protocol for every device (user, `2026-11-27`)

🔒 User: *"I guess sending the gizmos only on change is already implemented, isn't it? Please explain how we encode the device outputs that are
replicated in a generic way so the same transport can be reused by different devices without changing the network protocol."*

| claim | code |
|---|---|
| ⛔ **change-only sending of PRIMITIVES is NOT built**: the publisher writes the node's whole buffer every frame while a reader exists (it skips only "no reader" and "empty buffer") | `DebugPrimitivesBatchPublisherSystem.cs:33-50`; the NED factory wraps it with a plain writer (`NedNetworkFactory.cs:351-358`) |
| ✅ change-only IS built for the TEXT: interned strings are delta-published, each hash once, as keyed instances | `DdsStringInternPublisher.cs:4-30` (*"delta-publish only newly observed entries"*) |
| the primitive is a fixed 64-byte struct; text inline (32 chars) or by intern hash | `DebugPrimitive.cs:23-152` |

⇒ D-24 stays a lean to build (a generic gate in the batch publisher), measured above as missing.

### The encoding — nothing in it names a device

| what a device outputs | carried as | generic because |
|---|---|---|
| ⭐ its HUD — any layout, any amount of variability | ordinary `DebugPrimitive`s in `Screen` space (text, lines, boxes, filled triangles, arrows), inside a `StationScope` run | the primitive vocabulary is the gizmo contract's; a device draws with it like any projector, so a new device or a new HUD layout changes the projector's CODE, never the wire |
| a value the station fills locally (the look heading, the reticle) | a `ValueBinding` meta-primitive (§3c) — *"local value N here"* | the station knows a fixed set of local values, not devices |
| long or repeated text (menus, messages) | the intern hash in the primitive + the delta-published string topic | the text table is device-agnostic |
| ⭐ a replica panel's outputs — lamps, character displays, gauges, buzzers | ⭐ NEW meta-primitive `PanelOutput { Channel : ushort, Kind : Lamp · Text · Value · Blink, Value : float · or StringHash }` (shape 17), in the same `StationScope` run | a panel is a numbered set of CHANNELS; the replica driver maps channel numbers to its hardware |
| ⭐ the inputs coming back | the control frame's `DeviceSection` — axes and press counters by CHANNEL number | the same numbering, the other direction |
| what the numbers MEAN | the device's TKB type (`DeviceDefDto`): channel names and kinds (`3 = "LASER" lamp`, `0 = "RANGE" button`) — data, read by the replica driver and the keymap | a new device adds a TKB type and its C# class; the wire and the adapters stay as they are |
| the device's STATE | ⛔ never on the wire — `[UnitMemory]` on the brain (§3j) | — |
| what other SYSTEMS must read (the laser) | the standard components `LaserPointing` / `LaserSpot` — one shape for every laser device | a capability shared by many devices is a component, not a device output |

| # | decision (lean) | why |
|---|---|---|
| D-25 | ⚠ *the panel half is superseded by §3m D-28 (the panel is a `DevicePanel` component); the HUD half stands* ⭐⭐ **the device output protocol IS the gizmo primitive stream**: HUD = screen-space primitives; panel = `PanelOutput` meta-primitives; local values = `ValueBinding`; all inside one `StationScope` run per station, shipped by `DebugPrimitivesBatch` + the interned-string topic | ✅ no device-specific type on the wire; the gateway already forwards primitives (`GizmoFrame`) |
| D-26 | ⭐ **channels are numbered; their names and kinds are TKB data** (`DeviceDefDto`) | the only per-device knowledge outside its C# class is data |
| D-27 | ⚠ **change-only sending is NOT built** (measured) — D-24's generic gate is the work; the string topic shows the pattern (send each thing once, keyed) | until it is built, a HUD costs its primitives every frame a reader exists — small (tens of 64-byte primitives), and zero in the editor configuration |

## 3m. ⭐ The PANEL outputs are NOT gizmos — a small generic component (user, `2026-11-27`)

🔒 User: *"I remember that we did the performance optimizations by not sending the whole gizmo buffer if it doesn't change … I meant how the device
output that is going to the physical replicas like the lamp state or display text … you plan to send it as part of the Visual Gizmo stream and then
somehow parse it on the … player node? It might be an elegant idea, but it requires a special handling of the Gizmo stream. It's not just rendering
stuff anymore. Is it okay?"*

| claim | code |
|---|---|
| the optimisation that exists is on the PRODUCING side: CE-1480 G5 skips the match pass and REUSES a rule's last picture when its inputs did not move | `StatelessGizmoSystem.cs:363-370` (`skipPass`), `:457-461` (`RulePicturesReused`) |
| ⛔ the WIRE still carries the whole node buffer every frame a reader exists | `DebugPrimitivesBatchPublisherSystem.cs:33-50` — ⇒ D-27 stands, stated more precisely: the picture is not recomputed, but it is resent |
| the gizmo stream is shaped for RENDERING: one buffer per node, all layers mixed, sent only while a viewer reads it, a ragged batch dropped, meta-primitives dropped by the gateway | `DebugPrimitivesBatchPublisherSystem.cs:37` (reader-aware), `DebugPrimitivesBatchSubscriberSystem.cs:30-33` (ragged ⇒ dropped), SimNetGateway `HrotGizmoHost.cs:214` (meta ⇒ dropped) |

| # | decision (lean) | why |
|---|---|---|
| D-28 | ⭐⭐ **⛔ not in the gizmo stream** — the panel's outputs are the device's **`DevicePanel` component**: generic, unmanaged, fixed-size (~200 B): `Revision · LampBits · BlinkBits · Values[16] (gauges, counters) · Text[4] (FixedString32 — a display line each)`, on the DEVICE entity, brain-owned, **replicated and recorded, written by the device's `PanelOut` only when it changed** (replication is change-detected per component ⇒ it is sent on change, for free; a late joiner gets it). The replica adapter on the station node reads the station's ACTIVE device's `DevicePanel` and drives its hardware. ⛔ supersedes D-18 and D-25's `PanelOutput` meta-primitive | 🔒 *"it's not just rendering stuff anymore"*: a lamp must reach the panel whether or not anyone renders, whatever the layer masks, LOD and selection, and the gizmo stream offers none of that. A component gives on-change, late join and recording with no new transport |
| D-29 | ⭐ **channel MEANING is data** — the device's TKB type (`DeviceDefDto`) names each lamp bit, value and text line (`lamp 3 = "LASER"`, `text 0 = "range line"`) and the input channels; the replica driver maps them to its hardware. ⭐ The WIRE is the same `DevicePanel` for every device | a new device adds a TKB type and its C# class; the protocol does not change |
| D-30 | ⭐ **the HUD stays gizmos (§3k), the panel a component (D-28)** — two consumers, two shapes, each with ONE path: rendering through the gizmo machinery, hardware state through replication | ✅ not a duplicate: the HUD is a picture of the whole state; the panel is a small fixed set of hardware channels. ⚠ if a device's HUD shows the panel's lamps too, it draws them from the same `[UnitMemory]` state |

⚠ The earlier `DeviceOutputs` (rev 4–5) WAS this shape and was dropped because the HUD needs the full state; the HUD now reads the full state on the
brain (§3j–§3k), which leaves this small component exactly what the panel needs.

## 3n. ⭐ How every 3-D map shows the beam and its spots (user, `2026-11-27`)

🔒 User: *"explain how the laser beam and its spots are made shown by all nodes who have a 3D map"* (scope: drawing only).

| claim | code |
|---|---|
| world effects are drawn by 3-D map LAYERS attached on every map host in one place, derived from replicated components (stateless: a pause freezes them, a replay jump is right) | `ProjectileLayer.cs` header (*"On every map host (`MapInteractionPack.AttachMapLayers`) … everything is derived from the round's components and the sim clock (stateless)"*); `MapInteractionPack.cs:646-649` |
| the viewer's sensor mode (off · night vision · thermal) is a per-host display setting on the same map | `SensorView.cs` (CE-1984, *"Display only — it changes nothing in the simulation"*) |

| # | decision (lean) | why |
|---|---|---|
| D-31 | ⭐ **the beam is DATA on the emitting device, never a drawing**: `LaserPointing` (on · band · origin offset · direction — written by whoever points) and `LaserSpot` (written by the muscle) — ⭐ `LaserSpot` holds a short FIXED list of spot points (lean: up to 4 — the first hit and what the trace reports beyond it), each with its point and strength, so a reflected beam is several drawn segments and glows with no change to the shape | replicated, recorded components; fixed-size (CLAUDE.md "NEW COMPONENTS") |
| D-32 | ⭐⭐ **one `LaserLayer3D` (Effects), attached by `MapInteractionPack.AttachMapLayers`** beside `ProjectileLayer` ⇒ every node with a 3-D map has it by construction (editor, player node, CGF window). Each frame it walks the emitters that are on and draws: the beam as segments from the device's muzzle point through the spot points, and a glow at each spot | the `ProjectileLayer` pattern exactly; ⛔ not a gizmo (gizmos are the diagnostic / HUD path, §3k — the beam is part of the world) |
| D-33 | ⭐ **what THIS viewer sees is decided on his node**, by the ONE shared rule (LS-5) over the laser's band and the local `SensorView` mode: an invisible band draws nothing to the naked eye and a bright line under night vision; the layer asks the rule, it never decides itself | the same answer on the map, the external IG and replay — one rule, many callers |
| D-34 | ⭐ **the trainee's OWN beam is drawn from his local look** on his node (LS-4), so it follows the mouse with no round trip; every other beam from the replicated components | no visible lag for the one who points |
| D-35 | ⭐ **pause and replay**: the layer is stateless over recorded components ⇒ a pause shows the beam where it is, a replay shows it where it was | as `ProjectileLayer` |
| D-36 | ⚠ the external IG: the gateway forwards the two components as entity data on the DPS wire (a new state topic or fields on an existing one) — a SimNetGateway row with SD-S6, not a gizmo | the IG draws the world from entity data |

## 3o. ⭐ The second independent review (backend lane, `2026-11-27`) — 2 blocking, 10 important, 3 minor; leans

Spot-verified here: `DebugPrimitiveTriage3D.cs:140-148` (the 3-D path resolves only `EntityLocal` to world) · `Embarkation.cs:187, :299` (a
station's `Accepts` is matched against `WeaponSystemParams.MountKinds` only) · `WeaponSystems.cs:202` (`StationsOperatedBy` is `private`, and gated
on the man being possessed) · `BehaviorState.BrainTier` is a blackboard SIZE class, not a schedule · `DebugPrimitivesBatchSubscriberSystem` has no
production user. Unverified by the reviewer: the gateway, the gamepad exports (both measured here in §3f), what stops brains in replay, whether a
paused frame's control frame is consumed in that frame.

| # | finding | ⭐ lean | slice |
|---|---|---|---|
| R2-1 🔴 | the 3-D map cannot draw a SCREEN-space primitive | ⭐ the 3-D triage keeps `Screen` primitives and hands them to the 2-D renderer's EXISTING screen-space drawing as an overlay pass after the 3-D layers (ONE screen-space implementation, ruling 9) | SD-S1 (ui) |
| R2-2 🔴 | a Station seat accepts only weapons; the operated-by lookup is private and possession-gated; a carried device has no lookup | ⭐ ① the mount kinds move to a small `Mountable { MountKinds, Portability }` component that `Embarkation` reads for ANY item — a weapon's TKB translator writes it too (migration, the same values); ② a PUBLIC `Stations.OperatedBy(world, host, seat, dest)` with no possession gate — the weapon caller keeps its own gate; ③ host = the person ⇒ the same call over his carry stations | SD-S1 (backend) |
| R2-3 🟠 | a device tick system would be a second brain loop; there is no "device tier" | ⛔ *the EveryFrame flip is WITHDRAWN by §3t (it breaks the step window); one tick ROUTINE, two schedule entries* ⭐ **ONE loop**: `BrainTickSystem` becomes `EveryFrame`; on a frame where time does not advance it ticks ONLY entities carrying `TicksInPause` (a tag a device type gets), and nothing else — R-3114 holds for every other brain; the replay gate unchanged. ⛔ withdraws `DeviceTickSystem` and the "device tier" | SD-S1 (backend) |
| R2-4 🟠 | a behaviour cannot start or switch in pause (`BehaviorIngressSystem` runs only when time advances; sessions boot paused) | ⭐ the same filter on the ingress: on a paused frame it applies requests for `TicksInPause` entities only. ⭐ A device's behaviour is fixed by its TYPE (started at creation), so switching devices never switches a behaviour | SD-S1 (backend) |
| R2-5 🟠 | nothing owns "the active device"; the brain's copy of the control frame is stale in pause | ⭐ **the STATION owns the choice**: the input frame carries `ActiveIndex` among the seat's operated devices; each device reads the newest frame ITSELF every frame and writes its own `[UnitMemory]` (`Active`, the inputs) — a self-write; the HUD draws the device whose memory says active | SD-S1 |
| R2-6 🟠 | on a cluster the control frame reaches only the node owning the possessed unit's brain | ⛔ *dissolved by §3q D-43: a device's frame targets the device, and the transport delivers it to the device's owner* ⭐ **a device's authority follows its operator**: while a station's unit operates it, the device is owned by that unit's brain node (the existing ownership transfer); unoperated ⇒ its host's owner. Not needed in the editor | SD-C |
| R2-7 🟠 | extending `OperatorControlFrameEvent` changes its layout ⇒ old recordings throw | ⭐ **a sibling event on the SAME interaction transport**: `DeviceInputFrameEvent { Station, Seq, ActiveIndex, Axes[4], PressSeq[16] }`, sent only while a device is operated — ⛔ supersedes RV-5's "extend"; still ONE input path (the station → the transport → the brain) | SD-S1 |
| R2-8 🟠 | the editor has no station filter (two seats on one node draw both HUDs) | ⭐ the `StationScope` filter lives in the gizmo RENDERER — one place, every host (editor, player node, gateway) | SD-S1 (ui) |
| R2-9 🟠 | the cluster HUD path is not built (no player-node consumer; the ingress keeps one node's batch; `.ToArray()` per frame; a byte node id vs a 16-bit station node) | ⭐ named as SD-C's work: wire the subscriber on player nodes, keep one batch PER producer node, a pooled payload (0 B), a 16-bit producer id. ⛔ the diagrams' "existing" labels corrected | SD-C |
| R2-10 🟠 | a HUD drawn on the brain obeys that node's gizmo settings (visibility, culling, LOD) | ⭐ the HUD family's policy is FIXED in the registrar: always visible while active, `DrawsOffScreen`, no zoom LOD, its layer exempt from the node's mask | SD-S1 |
| R2-11 🟠 | the objectives cannot be machine-checked (`device` cue reads the superseded `DeviceOutputs`; unit memory unreadable by a cue; the verifier samples on sim time) | ⭐ the `device` cue reads a field of the device type's `[UnitMemory]` struct by name (`UnitMemory.GetInView` + the type's field table); the verifier also samples on PAUSED frames (the frame / wall-clock axis) for rows marked `atPausedFrame` | SD-S1 (backend) |
| R2-12 🟠 | binoculars would exist twice (`HeldItemKind.Binoculars`, the station's binocular zoom) | ⭐ SD-S1's device is **the rangefinder** — a new device, not binoculars; the existing binoculars stay as they are (no rush removal) and move into a device in a later slice — a tracker row | row |
| R2-13 ⚪ | the document contradicts itself (STATUS → §3h; §3a's blueprint claim; §6 / §9 still `DeviceOutputs` / the keyed frame) | ⭐ fixed in this commit | — |
| R2-14 ⚪ | 7 of 12 related designs had no link back; the replay time axis, unit intent and Q114 were missing; the replay-HUD scenario must name its axis | ⭐ fixed in this commit (10 back-links); `dv-replay-hud` is judged on the WALL-CLOCK axis (the sim axis collapses a pause) | — |
| R2-15 ⚪ | no HUD mockup; most S1 scenarios need the laser; `DevicePanel` has no descriptor; `CadenceMode` mis-cited | ⭐ the ui handoff's FIRST step is the mockup (R-4143); a laser-free scenario `dv-menu-and-modes` added; `DevicePanel`'s descriptor is SD-C's (the editor needs none); `CadenceMode` is in `Cadence.cs:12` | — |

⇒ **build-state back to DESIGN** until these leans are approved; then the diagrams are redrawn once more (one loop, `Mountable`, the sibling input
event, the renderer's filter).

## 3p. ⭐ The user's answers to §3o (`2026-11-27`)

🔒 User: *"how will we tag entities with TicksInPause - special tag component?"* · *"a trainee can have multiple physically replicated devices
active at the same time; so the 'active' flag is wrong name, we select what device to show on the single 3d map/camera we have on the station (and
even then in the future we would like to have multiple 3d maps in parallel, each handling different observation device), all belonging to the same
trainee, shown next to each other, the focused one controlled from player's primary input channels keyboard/mouse (physical replicas have their own
input channel each, no switching needed here)."* · *"Old recordings are of no issue. no need of separate DeviceInputFrameEvent … we still want to
unify rather then duplicate if it is same concept"* · *"I am not aware of any existing working binocular so no problem if we convert it into device
right away to unify implementations"* · the other §3o leans: no objection raised.

| # | decision (lean) | why / evidence |
|---|---|---|
| D-37 | ⭐ **`TicksInPause` is a tag COMPONENT** (unmanaged, one byte — the codebase's tags carry a field, e.g. `IsEmbarkedTag`), added at creation by the device type's TKB translator; `NoScenario \| NoReplay` (derived from the type, rebuilt on load). On a paused frame `BrainTickSystem` (and the behaviour ingress) run ONE extra query, `owned BehaviorState + TicksInPause` — zero work when no device exists | a component query is the cheapest filter the scheduler has; a flag inside `BehaviorState` would mean walking every brain to find the few devices |
| D-38 | ⭐⭐ **no "active" device: EVERY operated device runs all the time.** What the trainee chooses is which device a **VIEW** shows. A station has one view today (its 3-D map) and may have several side by side later; each view is bound to ONE device (or none = the plain eye) — station-local UI state, never simulation | 🔒 user; several replicas operate at once |
| D-39 | ⛔ *the N-sections-in-one-frame shape is superseded by §3q D-43 (one frame per device)* ⭐ **inputs are addressed to a DEVICE, not chosen by a flag**: the control frame carries up to N device sections (lean N = 4), each `{ Device (network id), Axes[4], PressSeq[16] }`. The primary keyboard / mouse section is addressed to the FOCUSED view's device; each replica's own input channel fills a section addressed to ITS device — no switching. A device reads the section addressed to it | one frame, one ordering, one transport for the whole station |
| D-40 | ⭐ **extend `OperatorControlFrameEvent` itself** (the sections above) — ⛔ R2-7's sibling event withdrawn: old recordings do not matter, and it is the same concept | 🔒 user |
| D-41 | ⭐ **the HUD is scoped to its DEVICE**: the brain draws the HUD of every OPERATED device (only those), each run opened by a `HudScope { Device }` meta-primitive (⛔ replaces `StationScope`); a VIEW's renderer keeps the run of the device bound to it — in one place for every host (R2-8). Several views ⇒ several devices' HUDs, side by side | the brain need not know the station's views; the view picks |
| D-42 | ⭐⭐ **the binoculars become a device in SD-S1** (⛔ CE-4707's "later" withdrawn). Measured: the station draws a binocular overlay and narrows the FOV (`PossessionStation.cs:360, :488, :1681` — CE-1219), and the frame carries a `Binoculars` field; the HELD-ITEM pose and its perception effect (`HeldItems.BinocularsUp`, `VisualPerception`) stay: the holder's own brain raises them when one of his views shows the binoculars device. ⇒ SD-S1 builds TWO devices — the **binoculars** (zoom steps, reticle; the station's overlay moves into its HUD projector) and the **rangefinder** — and the station's own binocular branch is removed | 🔒 user; ruling 9 — one optic model |

⛔ Superseded here: R2-5 (*"the station owns the choice … `ActiveIndex`"*) → D-38/D-39 · R2-7 → D-40 · D-22 / R2-8's `StationScope` → D-41's
`HudScope` (the renderer-side filter of R2-8 stands) · CE-4707's deferral → D-42.

## 3q. ⭐ Per-device input events, and what `Mountable` changes (user, `2026-11-27`)

🔒 User: *"if inputs are events, why combining multiple devices into one frame event, can't we split by device, each device getting own event
instance?"* · *"who will read/use the 'Mountable' component? What changes it introduces in existing code?"*

### Inputs — one event instance per device

| claim | code |
|---|---|
| the interaction transport sends an event to every node and **only the TARGET's owner applies it** | `InteractionTransport.cs:385` (*"only the target's owner applies it"*); the control frame's target is `e.Unit` (`:141`) |
| the brain keeps the NEWEST frame by `Seq` (latest-wins), and presses are COUNTERS so none is lost | `Possession.cs:76-104` (`Seq`, `ShotSeq` — *"a counter, not a level"*) |

| # | decision (lean) | why |
|---|---|---|
| D-43 | ⭐⭐ **one `OperatorControlFrameEvent` instance PER OPERATED ENTITY, targeted at it**: the unit's frame targets the unit (as today); each device's frame targets the DEVICE, carrying its `Seq` and the generic block the type gains: `Axes[4]` and `PressSeq[16]`. The keyboard / mouse fill the frame of the focused view's device; each replica fills its own device's frame. ⛔ supersedes D-39's N sections in one frame | ✅ latest-wins and the press counters work per target unchanged; ⭐ **R2-6 disappears**: the transport delivers a device's frame to the DEVICE's owner, wherever it lives — no ownership rule needed |
| D-44 | the unit-specific fields of the frame (motion axes, stance, shot) are simply unused in a device's frame | one type for one concept — *"a station's frame of controls for the entity it operates"* |

### `Mountable` — who reads it, and the change

📐 Measured — the mount kinds and the portability live in `WeaponSystemParams` (`WeaponSystemComponents.cs:19-39`, `NoScenario`, written from the
TKB `WeaponSystemDto`), and **six places** read them:

| reader | what it asks |
|---|---|
| `Embarkation.cs:185` | is a static weapon (or a vehicle out of the fight) boardable |
| `Embarkation.cs:187` | the first free station that accepts these mount kinds |
| `Embarkation.cs:213` | is this a portable weapon (for carrying) |
| `Embarkation.cs:299` | does this station accept the item |
| `CarryStations.cs:78` | may the item move to that carry station |
| `OperatorUse.cs:299` | a PORTABLE item lying alone is TAKEN (the pick-up verb), a static one is manned |

| # | decision (lean) | why |
|---|---|---|
| D-45 | ⭐ **`Mountable { MountKinds, Portable }`** (unmanaged, `NoScenario`, written from the TKB like `WeaponSystemParams`) — the TWO fields MOVE out of `WeaponSystemParams` into it. A weapon type gets it from its `WeaponSystemDto` (the same values ⇒ behaviour unchanged), a device type from its `DeviceDefDto`. The six readers above read `Mountable` instead | ✅ one source of "how this item mounts" for weapons and devices; the change is mechanical (six reads, one writer per type), done with the Roslyn rename/move where it applies |
| D-46 | ⭐ **a gain for free**: `OperatorUse` (the TAKE verb) and the carry-station moves then work for a portable DEVICE too — the pick-up of SD-S5 needs no new verb | the readers ask about mounting, never about being a weapon |
| D-47 | ⚠ `NedTkbCatalog.cs` builds weapon types with `MountKinds` / `Portable` on the DTO — the DTO keeps its fields (the authoring shape), only the RUNTIME component moves | the catalogue and its JSON are untouched |

## 3r. ⭐ Linked devices, trackers, and data between devices (user, `2026-11-27`)

🔒 User: *"Sometimes we need to link devices … the binocular with a rangefinder … can send the target location to the laser target designator …
two devices working more or less independently. They might be mounted as stacked on the same tripod, but don't need to be. If they are mounted on the
same tripod, we detect the … orientation … for one of the devices only, and the other one automatically gets the same … the devices take inputs from
some kind of orientation tracker … also position tracker if the device is physically movable in the training area, which might also move the trainee
avatar relatively to his base position and affect the viewpoint … the avatar's base position can be moved by the player as usual … share one tracker
across two devices … the other device is just getting the same information by linking to the other device, not by linking to the same tracker … the
device might receive or send some information from the other linked device … they might be calculated by different threads at the same time, so
their communication needs to be somehow safe."*

| claim | code | design basis |
|---|---|---|
| inside a per-entity parallel phase, a write to ANOTHER entity goes through a command / a follow-up (`BatchContext.Later`), played after the phase; a read of another entity that the same phase writes is DECLARED and served from the tick-start view | `ParallelEntities.cs:40, :204` (`BatchContext.Later`) | `DESIGN_Parallel_Simulation.md` §18.5–§18.8; CLAUDE.md "BEHAVIOUR CODE RUNS IN PARALLEL" |
| a station already sends a body offset of the operator in its frame — the lean | `Possession.cs:121, :174, :266` (`Lean`, CE-1212) | Entity Control §8j |
| the interaction transport delivers an event to its TARGET's owner, wherever it lives | `InteractionTransport.cs:385` | §3q |

| # | decision (lean) | why |
|---|---|---|
| D-48 | ⭐⭐ **a device has a POSE component**: `DevicePose { Orientation (relative to its mount), Offset (from its mount point) }` — unmanaged, replicated, recorded, written ONLY by the device's own brain (from the mouse look, a gamepad, or a tracker). ⭐ ONE function `DevicePoses.World(view, device)` = the mount point (host + station place) ∘ the pose — used by the views' camera, the HUD, the laser's direction, the renderer | where the device looks must be readable by other nodes and systems; one resolver so they all agree |
| D-49 | ⛔ *WITHDRAWN by §3u D-61 — stacking is mounting one device on another; no separate link* ⭐⭐ **a rigid link — `PoseFrom { Entity Source }`** on the FOLLOWING device (B, stacked on A's tripod): `DevicePoses.World(B)` = A's world pose ∘ B's fixed stacking offset (from its type / its station). B has NO tracker and copies nothing — its pose is RESOLVED through A at the moment it is read | 🔒 *"linking to the other device, not … to the same tracker"*; no copy ⇒ no lag, no second writer, nothing to keep in step. ⚠ inside B's own brain step, reading A's pose is a DECLARED cross-entity read (the tick-start view — one tick behind, deterministic); every reader outside the phase (camera, renderer, muscle) reads it current |
| D-50 | ⭐ **trackers are input channels of the station**, bound to ONE entity each in the station's setup: an ORIENTATION tracker and / or a POSITION tracker → a device's control frame (the frame gains `Orientation` (quaternion) and `Position` (vector) with "present" flags); the device's brain turns them into its `DevicePose` | the same path as every other input (§3q): one frame per target, addressed to the device |
| D-51 | ⚠ *§3t: `Lean` is a discrete side, so the frame gains a continuous `BodyOffset`; `Lean` stays* ⭐ **a body tracker moves the AVATAR relative to his base**: bound to the trainee's unit, it fills the UNIT's frame with a body offset; the unit's brain keeps it as an offset over the BASE position, which the player still moves by ordinary locomotion — the viewpoint and the held / mounted devices follow (they hang off the avatar's stations). ⚠ to measure before building: generalise the existing `Lean` (an eye offset the frame already carries) into this offset, rather than add a second one | one notion of "the body is displaced from its base"; ⛔ not a teleport of the base |
| D-52 | ⭐⭐ **data between devices are MESSAGES, never shared memory**: `DeviceMessageEvent { Target, From, Kind, a small fixed payload }` (e.g. *"target location"* = a point + a time), raised by the sender's brain through its command buffer (played after the phase), carried by the interaction transport to the TARGET's owner, and read by the receiver's OWN brain on its next tick into its own `[UnitMemory]`. The payload's meaning is the pair of device types' contract (`Kind` named in their TKB types) | ✅ thread-safe by construction: nobody writes another entity, the receiver applies it itself, the order is the batch's (deterministic); it works the same when the two devices live on different nodes; ⛔ never a device reading the other's `[UnitMemory]` (brain-local, and a cross-entity read of mutable state) |
| D-53 | ⭐ **a DATA link is just an address**: `DeviceLinks { Entity Peer[2] }` on a device (set in the scenario, or by the trainee pairing them) tells its logic WHERE to send; ⭐ the rigid link (D-49) and the data link are independent — two stacked devices need not exchange data, and two linked ones need not be stacked | 🔒 *"might be mounted as stacked … but don't need to be"* |
| D-54 | ⛔ *superseded by §3u D-60 / D-61 — a tripod device is the entity itself (manned with USE); stacking is mounting* ⭐ **a tripod is a host with stations** (a ground host type with one or two `Station` seats accepting `Device`) — the same mounting as a vehicle (§3q); stacking = two stations on one tripod, the upper device `PoseFrom` the lower | one mounting model |
| D-55 | ⭐ **scenarios** (§5a, a later slice): `dv-linked-pair` — a rangefinder sends a target location to a second device (`device` cue on the receiver's stored point, within tolerance); `dv-stacked-tracker` — one scripted orientation drives both stacked devices (their world directions agree) | R-4277 |

## 3s. ⭐ The user's refinements to §3r (`2026-11-27`)

🔒 User: *"agreed."* · *"usually devices have their own tracker input channel each, just the slave one is not using it when stack-linked to its master."* ·
*"'One C# class per device type' — shouldn't there be actually multiple? blackboard working state dto, device behavior (logic) action, gizmo
projector …"* · *"DeviceMessageEvent might even have a json formatted payload, not expected to be sent frequently, using shared Dto both devices are
using to serialize/deserialize. Or a fixed byte buffer payload with the unmanaged shared DTO for frequent events."*

| claim | code |
|---|---|
| a library behaviour is already several types: a blackboard struct, a resolver from its params DTO, a `[BTreeDefinition]` tree, its action node; its gizmo is a separate `[GizmoProjector]` class in `Gizmos/` | `AdvanceToBehavior.cs` (`AdvanceToBlackboard`, `[BehaviorResolver]`, `[BTreeDefinition]`); `Hrot.AI.Behaviors/Gizmos/HillAttackGizmo.cs` |
| the event bus takes MANAGED events too, and the command buffer can publish one | `IEventBus.cs:8` (`PublishManaged<T>`); `EntityCommandBuffer.cs:26` (`PublishManagedEvent`) |
| the interaction transport's wire payload is a UNION, one arm per kind | the generated `InteractionPayload` (`Hrot.NED.Messages`) |

| # | decision (lean) | why |
|---|---|---|
| D-56 | ⭐ **every device has its OWN tracker channel**; a device that is `PoseFrom` another (stacked) IGNORES its own tracker while the link holds, and uses it again when unlinked. ⛔ amends D-49 / D-50 | 🔒 user |
| D-57 | ⭐ **a device TYPE is a small set of types, in ONE folder** (`Hrot.AI.Behaviors/Devices/<Device>/`): ① its params DTO (TKB / scenario), ② its `[UnitMemory]` state struct, ③ its behaviour (resolver + `[BTreeDefinition]` + the action node — the logic), ④ its HUD projector (`[GizmoProjector]`), ⑤ its `PanelOut` (state → `DevicePanel`), ⑥ the message DTOs it SENDS (in a shared `Devices/Contracts/` folder, because the receiver uses the same DTO). ⛔ supersedes "one C# class per device type" (§2b, §3k, the overview picture) — the point stands: they live side by side, and nothing else changes for a new device | the library's own shape; one folder keeps logic and drawing together |
| D-58 | ⭐ **`DeviceMessageEvent` has TWO payload forms, one event concept**: ① **binary** — a fixed byte buffer (lean 64 B) holding an UNMANAGED shared DTO, for frequent messages (unmanaged event, allocation-free); ② **JSON** — the shared DTO serialised with the one shared JSON options (`FdpJsonOptionsRegistry`), for rare, richer messages (a MANAGED event, `PublishManaged`). Both carry `Target · From · Kind`, ride the SAME interaction kind on the wire (a union arm: bytes or a bounded string), and are applied by the receiver's own brain next tick | 🔒 user; ✅ the bus and the command buffer already carry managed events; the `Kind` names the DTO in both device types' TKB entries |
| D-59 | ⚠ **to measure before SD-S5b**: that a managed event is recorded and replayed like an unmanaged one (a debrief must show the message), and the wire's string bound for the JSON arm | the JSON form must not be the one thing replay cannot show |

## 3t. ⭐ Measured BEFORE building — every open question of §3e–§3s (`2026-11-27`)

🔒 User: *"measure what is still unclear, do not leave the measurements to the build phase"*.

| question | answer | evidence |
|---|---|---|
| ⭐⭐ can `BrainTickSystem` simply become `EveryFrame` (R2-3)? | ⛔ **NO.** A `WhenTimeAdvances` system runs inside a STEP WINDOW: on its run it reads *"every event since its own last run"*; an `EveryFrame` system reads only the frame's events. Flipping the brain tick would make every brain MISS events published on paused frames — an order given while paused would be lost at resume | `SystemScheduler.cs:240-270` (THE GATE, CE-3293, R-3036 rules 2 and 5: `stepOnly` ⇒ `OpenStepWindow`) |
| ⇒ the brain loop shape | ⭐ **ONE tick routine, TWO schedule entries**: `BrainTickSystem` stays `WhenTimeAdvances` (every brain, devices included, on advancing frames — its step window intact); a small `PausedDeviceTickSystem` (`EveryFrame`) does nothing on an advancing frame and, on a paused one, calls the SAME per-entity tick routine for `owned BehaviorState + TicksInPause` only. ⇒ ⛔ R2-3's "make it EveryFrame" WITHDRAWN; the duplicate-loop concern holds because the CODE is one. A device's inputs are idempotent (newest frame by `Seq`, press COUNTERS compared to the last seen), so the advancing tick re-reading paused-frame frames is harmless. The same pair for `BehaviorIngressSystem` (`WhenTimeAdvances`, `BehaviorIngressSystem.cs:42`) | measured above |
| what stops brains in replay | ⛔ *the ReviewGate / `[RunsDuringReplay]` was a SUPERSEDED lean (§12i) and does not exist in code* ⭐ **the world's `ReplayState` flag** (§12l, as built): every world writer returns while `ReplayState.IsActive(world)` ⇒ `PausedDeviceTickSystem` and the paused ingest do the same (§3w R3-3) | `DESIGN_Replay_Time_Axis_And_Review.md` §12l; `Charges.cs:191` |
| is a control frame sent on a frame read in THAT frame? | no — the bus is double-buffered: an event *"will be visible in the next frame (after SwapBuffers)"* ⇒ a press reaches the device one frame later in the editor | `FdpEventBus.cs:88-89, :141` |
| are MANAGED events recorded (D-59)? | ✅ yes — the recorder writes the managed streams with their type name for re-creation, after the unmanaged ones | `RecorderSystem.cs` `WriteEvents` (*"MANAGED EVENTS — written with type name for auto-recreation"*) |
| how is JSON carried on the wire (D-58)? | ✅ precedent: `EntityBrainIntent` — a `[DdsManaged]` topic with an unbounded `string IntentJson` (CE-3048). The interaction UNION's arms are fixed unmanaged payload structs ⇒ ⭐ the BINARY form rides the interaction union (one arm, a 64-byte buffer); the JSON form is its own managed topic on the `EntityBrainIntent` pattern (reliable, volatile — an event, not a state), both published on the bus as `DeviceMessageEvent` | `BrainIntentMessages.cs:5-24`; `InteractionMessages.cs:262-299` |
| can the existing `Lean` be generalised into the body-tracker offset (D-51)? | ⛔ no — `Lean` is a DISCRETE side (`LeanSide`: none / left / right) driving a posture and the shoulder side, not a displacement ⇒ ⭐ the frame gains a continuous `BodyOffset` (vector); `Lean` stays the posture it is | `PossessionStation.cs:1858-1863, :1923`; `Possession.cs:119-121` |
| does the 3-D map have a screen-space pass to reuse (R2-1)? | ✅ yes — the gizmo layer collects `EntityCard` primitives in its 3-D pass (`Renderer3D.Cards`) and draws them in SCREEN space after it (`EntityCardRenderer`); ⭐ `Screen` primitives join that same post-3-D pass (the 2-D renderer's screen drawing), so there is one screen-space drawer for both maps | `DebugGizmoLayer.cs:211-241` |
| does the verifier sample in pause (R2-11)? | ⛔ no — `Observe` runs every frame but samples only when the RELATIVE SIM TIME passes the next sample time ⇒ a paused frame never samples. ⭐ Rows marked `atPausedFrame` force a sample on the paused frames they name (by frame count) | `ScenarioVerification.cs:1262-1264, :1326` |
| does the batch subscriber hold the last batch when none arrives (D-24)? | ⛔ no — it appends only what arrives; nothing is redrawn without a new batch ⇒ ⭐ the cluster fix (R2-9) keeps the LAST batch PER PRODUCER and re-appends it each frame; with that, a change-only gate in the publisher is safe | `DebugPrimitivesBatchSubscriberSystem.cs:82-106` |
| the cluster round trip (D-9′) | ✅ **measured live, `2026-11-27`** — 4 processes (orchestrator, CGF brain, SimHost muscle, player station), `showcases/player-station` (~600 entities), Debug build, 4-core VM, headless nodes capped at 240 Hz; possession + a walk control frame (12 trials, ±30 ms polling): **station → brain applied ≈ 120 ms median (88–146)** — ~7 CGF frames, the CGF node at ~58 Hz, the cause not split (CE-4708) · brain → the applied seq on the other nodes +15–25 ms · **station input → the result visible back on the station ≈ 230 ms median (146–352)**. ⇒ ⭐ for a device in a cluster: a button → its HUD change ≈ the input hop (~120 ms) + one replication back (~20 ms) ≈ **~150 ms**; a RANGE press (device → muscle → device → HUD) ≈ **~200–300 ms**. The trainee's own look, reticle and beam are local (LS-4, D-17) and do not wait for it. In the EDITOR configuration (SD-S1) it is one or two frames | the subagent's run (`scripts/cluster-node.sh`; `POST /entities/{id}/control`; polling `/entities/{id}` on every node) |

## 3u. ⭐ Devices, avatars and USE — the attachment model in plain terms (user, `2026-11-27`)

🔒 User: *"you mentioned the tripod is just a host with one or two Station seats … i do not understand. the devices are entities. player avatar is an
entity. devices can be assigned to a player (player can use them - can cycle them on his single 3d map) and attached to player's avatar (attached
devices moves with the player base position/orientation plus the BodyOffset …)"* · *"what if a device is stationary? player can go close and press
'Use' … 'possess' the device in similar way how player possess a vehicle or a weapon system."* · *"what if a device represents a weapon system …
does it lead to treating any weapon system as a device?"* · *"what if a device is portable and pickable? will picking it establish the attachment?"* ·
*"could the unpicked (unattached) devices be rendered on their world locations?"* · *"how many devices can be picked? how is it different from
picking a weapon?"*

| claim | code |
|---|---|
| USE on a lone weapon: a PORTABLE one is **Taken** into the man's first open carry station; a STATIC one (a tripod gun) is **Manned** — he boards its own Gunner seat | `OperatorUse.cs:296-304` (CE-1207 PK-2, U-5) |
| a person has THREE carry stations: Hands (fired from), Back (stowed, seen), Hidden (concealed) | `CarryStations.cs` (CE-3233, B-11) |
| a weapon entity lying alone, carried or deployed is DRAWN by the 3-D body layer from its type | `EntityBodyLayer3D.cs:56, :442, :484` (CE-1087) |

**The model — three ways a device belongs to a trainee, all existing mechanisms:**

| situation | how (existing mechanism) | the device's world pose |
|---|---|---|
| ⭐ **carried** — binoculars, a rangefinder, a radio | it is IN one of his carry stations (Take = boarding his station); it moves with him | his base position / orientation **+ his `BodyOffset`** ∘ the station's place ∘ its own `DevicePose` (its tracker) |
| ⭐ **stationary** — a device on its own tripod, a fixed console | it is an entity with its OWN operator seat; **USE ⇒ "Man"** — he boards that seat exactly as he mans a tripod gun, and from then on his station operates it | where it stands ∘ its `DevicePose` |
| ⭐ **mounted on a vehicle / a weapon** | it is in a `Station` of the host, `OperatedBy` the crew seat he sits in (the §3q model) | the host ∘ the station ∘ its `DevicePose` |

⇒ **"assigned to a player"** = the devices his station OPERATES: those in his own carry stations + those in stations his seat operates + the one he
mans. All of them run; his VIEWS choose which one each shows (§3p) and he cycles them on his single 3-D map.

| # | decision (lean) | why |
|---|---|---|
| D-60 | ⭐ **a stationary device is MANNED with USE, as a static weapon is**: its type carries one operator seat (role `Gunner`, the existing `Man` verb); manning it makes it operated by his station. ⛔ supersedes D-54's "a tripod is a host with stations" — a tripod device IS the entity; no separate tripod | 🔒 user; ✅ `OperatorUse` already offers Man for a static item |
| D-61 | ⭐ **stacking = MOUNTING one device on another**: a device type may declare a `Station` (Accepts `Device`); the upper device sits in it, so its world pose is the lower one's ∘ the station ∘ its own pose — it follows the lower device BY BEING MOUNTED, and ignores its own tracker while mounted (D-56). ⛔ `PoseFrom` (D-49) is WITHDRAWN as a separate link — mounting already says it | one relation, not two; the pose rule of §3r stays (`DevicePoses.World` walks the mount chain) |
| D-62 | ⭐ **a PORTABLE device is TAKEN with USE, as a portable weapon is — and taking it IS the attachment** (it boards his carry station; dropping un-boards it, and it lies at its world position) | ✅ `OperatorUse.Take`; `Mountable.Portable` (§3q) makes the verb work for devices with no new code |
| D-63 | ⭐ **devices get their OWN carry stations, so carrying them never costs the weapon slots**: a person type gains device stations (lean: 4 — `Kit1…Kit4`, `Accepts = Device`) beside Hands / Back / Hidden. **Difference from a weapon:** a weapon goes to Hands (fired) or Back / Hidden (stowed); a device goes to a kit station and is OPERATED through a view; while a view shows a hand-held device he raises it (the held-item pose, as binoculars today) and lowers it again | ✅ the same stations / `Accepts` data — a soldier carrying binoculars, a rangefinder and a radio keeps his rifle |
| D-64 | ⭐ **every device is drawn at its world location** by the 3-D body layer from its type's look (a kit, as a weapon system's): lying, on its tripod, mounted; a carried one is drawn in his hands only while raised | ✅ the weapon-system drawing path, extended with a device kit |
| D-65 | ⭐ **a weapon system is NOT turned into a device.** A weapon whose operation needs a richer panel gets a DEVICE MOUNTED on it (a `Station` of the weapon, `OperatedBy` its gunner seat — the operator panel of SD-S4); the weapon keeps its own logic and effects, the device adds the panel, its HUD and its logic | ✅ one concept per entity: a weapon fires, a device is operated; ⚠ nothing stops one entity carrying both a weapon's components and a device behaviour later, but it is not the default |

## 3v. ⭐ One VIEW-HUD mechanism for devices AND possession — the sight unit, the weapon sight, the cockpit (user, `2026-11-27`)

🔒 User: *"what about a missile launcher unit (having its own eyepiece and HUD) which is portable and shoulder fired, acting as a device (having
buttons to switch day/night view etc, maybe various menus...)?"* · *"we do not have yet any specific HUD for usual weapons showing a view over their
sights … this HUD is pretty similar to the device HUD. I do not say that every weapon should become a device … But some others like the shoulder fire
sophisticated missile launcher might need one."* · *"when its over-the-shoulder-camera is in its front-most position and the weapon is in aimed
position, maybe we could render the 'weapon HUD' (view through the weapon sights, or some kind of cockpit view if we possess an aircraft..) Not sure
whether this non-device 'possession' HUD makes sense."* (Scope here: the VIEW and its HUD only — what a weapon does stays the weapons design's.)

| claim | code |
|---|---|
| the station already switches the camera when AIMING: over the shoulder to move, **from the eyes to aim (RMB)** — on by default | `PossessionStation.cs:62-66` (CE-1201 §8p OS-1, CE-1293 UC-3) |
| the possession HUD exists today as HAND-DRAWN station code: the crosshair spread and shock, the binocular overlay, the fire-mode lines; the aircraft has its own `FighterHud` model | `PossessionStation.cs:359-360, :488, :943`; `FighterHud.cs` |
| a gizmo projector reads ANY component it names, on every map host where the data is (the gateway too) | `[GizmoProjector(...)]`, `GizmoReflectionRegistrar` (§3k) |

| # | decision (lean) | why |
|---|---|---|
| D-66 | ⭐⭐ **a VIEW shows a SOURCE, and every source draws its HUD the same way**: a source is any entity the station operates — **a device**, **the possessed unit's weapon sight**, **a vehicle / aircraft cockpit**, or none (the plain eye). Each source type may have a HUD projector (`[GizmoProjector]`, opened by `HudScope { Source }`, screen-space primitives, the same renderer filter and screen pass). ⭐ The projector runs WHERE ITS DATA IS: a device's (its state is brain-only `[UnitMemory]`) on the brain; a weapon sight's or a cockpit's (replicated components: ammo, fire mode, speed, altitude) on any map host, the station's own included | 🔒 *"pretty similar to the device HUD"* — one mechanism, not a device HUD beside a possession HUD (ruling 9) |
| D-67 | ⭐ **a weapon is not a device; a weapon may CARRY one**: the shoulder-fired launcher's sight unit (eyepiece, day / night, menus) is a DEVICE MOUNTED on the launcher (a `Station` of the weapon, `OperatedBy` its firer) — carried with it (the launcher in his Hands carries its mounted device), operated through his view, with its own HUD, state and buttons. A plain rifle has no device: its view is the plain WEAPON SIGHT source (D-68) | D-65 kept; 🔒 *"likely not the one that is kind of default part of the entity"* |
| D-68 | ⭐ **the weapon-sight view for ordinary weapons**: the existing aim rule (aim ⇒ from the eyes, UC-3) is extended — **aimed with the camera at its front-most position ⇒ the view's source becomes the weapon's SIGHT**: the camera at the sight, its FOV from the weapon type (iron sight · optic), its HUD projector (reticle, rounds, fire mode); a weapon carrying a sight DEVICE ⇒ the view shows that device instead. Releasing aim returns to the previous source | ✅ the trigger exists; only the source behind it is new |
| D-69 | ⭐ **the cockpit is a source too**: a possessed aircraft or vehicle's view (first person at the pilot / driver seat) uses its type's HUD projector — ⭐ `FighterHud`'s model and drawing move into one (§3e RV-16), keeping its rail | the second HUD model disappears |
| D-70 | ⭐ **migration, not rush removal**: the station's hand-drawn HUD parts move into projectors one source at a time — the binoculars in SD-S1 (D-42), the weapon sight and the cockpit in a later slice (**SD-S8**, below) — each keeping its rails and its frame rail against a mockup | CLAUDE.md "no rush removals"; R-4138 fidelity |
| D-71 | ⭐ **day / night of a view follows its source**: a device or a sight with a sensor mode sets THAT view's `SensorView` mode (Sensor View G-10, *"tie to a unit's sight"*, deferred there) — the map-wide setting stays for the plain eye | one sensor-view rule, chosen per view |

| slice | builds | scenario |
|---|---|---|
| **SD-S8** the weapon sight and the cockpit as sources | the source model of D-66 for non-device sources; the aimed-front-most switch (D-68); weapon-sight HUD projectors (iron sight, optic); `FighterHud` → a cockpit projector (D-69); the station's hand-drawn reticle moved; a launcher's sight unit as a mounted device (D-67) | `dv-weapon-sight` — aiming at the front-most camera shows the sight source's HUD (`hud` cue), releasing returns; `dv-cockpit-hud` — a possessed jet's view shows the cockpit run |

### 3v-B. SD-S8 as designed — the WEAPON SIGHT and the COCKPIT as view sources *(backend, `2026-12-02`, CE-4786; D-66 / D-67 / D-68 / D-69 / D-70; build-state: READY-TO-BUILD)*

**INVENTORY** *(at `backend@2598c6854`; grep + reads; codebase-memory CLI)*: the station's view source is ONE field today — `PossessionStation.BoundDevice` / `BoundSource`
(`PossessionStation.cs:394-405`), and the 3-D layer keeps the HUD run of `BoundSource` only (`HudScopes.Keep`, `GizmoMap.Contracts/Primitives/HudScopes.cs`) ·
the AIM gesture exists: RMB `Zooming` (`:2150`), the zoomed FOV per weapon `FpsZoom.FovFor` (iron 30°, a scope's `ScopeFovDegrees`, `FpsZoom.cs:6-37`), the camera
at the eyes when the shoulder view is off (`ShoulderViewOn`, `:1909`) · the station's HAND-DRAWN crosshair, lock box, barrel ring, blocked-shot X and spread ring
(`DrawOverlay`, `:488-508`) are drawn whenever no device is bound · the fighter HUD is a model + a hand draw called by the station (`FighterHud.Build` / `Draw`,
`:593-594`; rail `FighterHudNow`) · a weapon's sight data: `WeaponMountDto.ScopeMagnification` / `ScopeFovDegrees` (`WeaponSuiteDto.cs:170-176`) · the sim's scope
rule `HeldItems.ScopeUp` reads only the man's OWN mounts (`ActiveMount < 32`, `HeldItems.cs:100-110`) ⇒ a CARRIED scoped weapon (training §22) is never "scoped" — a
gap · the `hud` cue judges a published run by its source (`ScenarioChecks.cs:1183`, `ScenarioVerification.cs:366`) · a device sight on a weapon is found one level
into the weapon's stations (R5-12). 📄 Mockup: [`mockups/devices-hud-weapon-sight.svg`](mockups/devices-hud-weapon-sight.svg) (panels 33–37, `scripts/gen-devices-weapon-sight-mockup.py`).

```mermaid
classDiagram
  direction LR
  class ViewSource { <<NEW readonly struct, presentation>> Kind Eye / Device / WeaponSight / Cockpit · Entity · Mount · ScopeKey (net id) }
  class PossessionStation { <<existing>> BoundDevice (the chosen device, as today) · + Source : the ONE rule each frame · HUD runs kept for Source.ScopeKey }
  class WeaponSightHudProjector { <<NEW GizmoProjector, station-side>> a possessed man's selected weapon: reticle (iron / scope) · rounds / magazines · mode · inside HudScope(weapon) }
  class CockpitHudProjector { <<NEW GizmoProjector>> FighterHud.Build → primitives inside HudScope(aircraft) · keeps FighterHudNow }
  class FighterHud { <<existing model>> Build kept · Draw moves into the projector }
  class FpsZoom { <<existing>> FovFor / PlatformOf }
  class HeldItems { <<existing>> ScopeUp + a CARRIED weapon (32 + k) }
  PossessionStation --> ViewSource
  PossessionStation ..> FpsZoom : aimed ⇒ the weapon, its FOV
  WeaponSightHudProjector ..> HeldItems : scoped?
  CockpitHudProjector ..> FighterHud
```

*What the picture shows that prose hid:* the station keeps ONE "what is this view showing" value; every HUD — a device's, a weapon sight's, a cockpit's — is a
projector's scoped run, and the station draws only the run of its current source. The hand-drawn reticle and fighter HUD stop being special cases.

```mermaid
sequenceDiagram
  participant P as player (RMB, wheel)
  participant St as PossessionStation (each frame)
  participant Pr as projectors (station host)
  participant L as 3-D layer (HudScopes.Keep)
  Pr->>Pr: publish every possessed man's weapon-sight run, every possessed aircraft's cockpit run, every device's run
  P->>St: wheel fully in (camera at the eyes) + hold RMB
  St->>St: Source = BoundDevice ? Device : aimed at the eyes ? (the weapon's sight DEVICE ? Device : WeaponSight) : first-person aircraft ? Cockpit : Eye
  St->>L: keep the run of Source.ScopeKey · FOV = FpsZoom.FovFor (sight) or the device's
  St->>St: Eye ⇒ draw the station crosshair · any other source ⇒ not
  P->>St: release RMB
  St->>St: Source back to what it was (Eye, or the bound device)
```

```mermaid
graph TD
  SIM[sim: WeaponState, WeaponPosture, FighterHud inputs — replicated, every node] --> PRJ[projectors — the STATION host, each frame]
  PRJ --> RUNS[scoped HUD runs in the gizmo frame]
  ST[PossessionStation — the station that possesses] --> SRC[Source, each frame]
  SRC --> LAYER[3-D layer keeps ONE run]
  RUNS --> LAYER
  RUNS --> CUE[the hud cue — the verify run, headless]
```

*Caption:* the projectors run where the data is replicated (D-66) — the station host — so a headless verify run judges the same runs a window draws.

| # | decision | rejected — one line |
|---|---|---|
| S8-1 | ⭐⭐ **ONE `Source` per frame by ONE rule** (the sequence's): a bound device wins; aimed (RMB) with the camera at the eyes ⇒ the selected weapon's platform (`FpsZoom.PlatformOf`) — its sight DEVICE if it carries one operated by him (D-67), else its `WeaponSight`; a possessed aircraft in first person ⇒ `Cockpit`; else `Eye`. Releasing RMB returns by the same rule | a second "weapon view" flag beside `BoundDevice`: two answers to one question |
| S8-2 | ⭐⭐ **the 3-D layer keeps the run of `Source.ScopeKey`** — a device's net id (as today), the weapon platform's, the aircraft's | — |
| S8-3 | ⭐⭐ **`WeaponSightHudProjector`** publishes, for every POSSESSED man, his selected weapon's sight run: the reticle (**iron**: front post in the rear aperture · **scope**: duplex crosshair in the scope circle when `ScopeMagnification > 1`), the rounds in the magazine and the magazines left, the fire mode — the text the station's `FireModeLine` shows today (one source; the worker measures where it reads it) | drawing it in the station: not judgeable headless, and the second HUD mechanism D-66 removes |
| S8-4 | ⭐ **the station's crosshair / lock box / barrel ring / blocked X / spread ring are drawn only for `Eye`** — any other source draws its own HUD (D-70) | keeping the crosshair over the sight: two reticles |
| S8-5 | the cameras are UNCHANGED: the sight = today's zoomed eye camera (`FpsZoom.FovFor`), the cockpit = today's first-person camera | a camera at the sight's own position: the eye camera is already there within centimetres |
| S8-6 | ⭐⭐ **`CockpitHudProjector`**: `FighterHud.Build` unchanged; its drawing moves into screen primitives inside `HudScope(aircraft)`; `FighterHudNow` stays the model the projector built (its rail kept) | leaving `FighterHud.Draw` in the station: the second model D-69 retires |
| S8-7 | **`HeldItems.ScopeUp` also answers for a CARRIED weapon** (a controlled index → that weapon's mount 0), so the sim's magnified sight and the view agree for a §22 trainee | leaving the gap: a scoped replica weapon would show a scope the sim does not use |
| S8-8 | ⚠ **the proofs split by where the fact lives**: the published runs are WORLD-side (the projectors) ⇒ judged by **headless scenarios with the `hud` cue**; "the view's SOURCE switched / its FOV / it came back" is STATION state ⇒ judged by **frame rails** on `PossessionStation` (`xvfb-run -a`), with the side-by-side against the mockup (R-4146). ⛔ No windowed scenario as a gate: the windowed rifle twin is flaky at base ([CE-3514](../../blueprints/Blueprint_Issues_Tracker.md)) | a windowed scenario per source: flaky today, and it would judge the same facts slower |

**Proof** *(the handoff's three, as S8-8 splits them)*: **`dv-rifle-sight-view`** (a possessed rifleman, headless): the `hud` cue on his weapon finds the iron-sight run
(the reticle element, the rounds text) · ⭐ rails: aimed at the eyes ⇒ `Source` WeaponSight, FOV 30°, no station crosshair; RMB released ⇒ `Eye`; over the
shoulder + RMB ⇒ `Eye` (zoom only) · **`dv-sight-device-view`**: a launcher with its sight device ⇒ the device's run (`hud` cue), rail: `Source` = that device while
aimed · **`dv-cockpit-view`**: a possessed fighter ⇒ the cockpit run (`hud` cue on the aircraft), `FighterHudNow` rail unchanged · the frame rail against panels 34 /
35 of the mockup · 0 B per steady frame for both projectors and the `Source` rule.

**✅ AS BUILT `2026-12-02` (`c15ad33b7`, CE-4786)** — as designed (`ViewSource`, `PossessionStation.Source` + `DrawsStationReticle`, `WeaponSightHudProjector`,
`CockpitHudProjector`, `HeldItems.ScopeUp` for 32 + k); rails `PossessionStationTests.B5_*`, `SightHudProjectorTests` (0 B, cs-CZ), `SightHudFrameRail` (xvfb);
the three scenarios pass, STATE EQUAL at 1 / 4 / 8 threads under the parallel env; 28 of 29 device-HUD scenarios unmoved, `dv-lock-lost` red AT BASE
`a71aa6c81` (CE-3508). The real frames of panels 34 / 35 match the mockup (reviewed). Deviations: ⚠ **the projectors run on EVERY host** — a `[GizmoProjector]`
is discovered everywhere, so R4-4's "station only" is not possible; the run is published where the data is replicated, which is what the headless cue needs ·
**the MODE text** — `FireModeLine` reads station-only state, so the projector shows the rifle device's `WeaponDeviceAim.Mode` (SAFE / SINGLE / AUTO), else the
operator's `FirePref` (SIGHT / LOCK) · **`Cockpit` whenever the possessed scheme is FixedWing** (today's fighter HUD was always drawn), not only in first person ·
`FighterHud.Draw` (Raylib) is KEPT for `FighterHudRail`'s real-frame test; the station no longer calls it; `FighterHudNow` = `CockpitHudProjector.ModelOf` ·
⚠ **`FpsZoom.PlatformOf` slot 0 follows `WeaponSystems.PrimaryMount`** — a hands-only man (a §22 trainee) zooms, sights and gets his HUD from the weapon he carries
(his `FovFor` changes) · `dv-cockpit-view` judges the g tag only (no missile mount selected headless; the cue is the FighterHud rails'), the Viper flies alone (a
second free jet made the golden jitter) · the source label reads `SIGHT: <type> IRON` without the mockup's eye glyph and separators (cosmetic) · a seated TOW gunner's
sight HUD resolves through `ControllerOf` — not rail-tested.

### 3v-C. The CABIN's SHARED VIEW — a vehicle EYEPOINT as a view source *(backend, `2026-12-02`, CE-4751; training stations TST-11, E-60; Feature Scenarios FS-G7, §4.5; build-state: READY-TO-BUILD)*

**INVENTORY** *(at `backend@5e50cf706`; grep + reads; `scripts/cbm.sh search_graph name_pattern=".*(Eyepoint|EyePoint|ViewSource|CabinDisplay|SeatEye|DevicePoses|StationDisplay).*"` → 37, none an eyepoint — ⚠ the index predates `ViewSource`, grep found it; coverage not checkable)*:
`ViewSource` {Eye · Device · WeaponSight · Cockpit} (`Map3D/ViewSource.cs`, §3v-B) · `DevicePoses.TryWorld` (a device's world pose, `DevicePose.cs:87`) · a seat's PLACE and facing exist only in the TKB (`SeatDto.X/Y/Z/FacingDegrees/Pose`, `CarrierDefDto.cs:97`); the world keeps roles (`CarrierSeats.Roles`) and the places of STATION seats only (`StationSeat`, `CarrierTkbTranslator.cs:100-116`); the drawing reads the TKB (`Carriage.InSeat`, `Hrot.Look/People/Carriage.cs:200`) · the cabin HMMWV (TKB 122) = `HmmwvSeats` + `CabinSeats` — **no Commander seat** (`NedTkbCatalog.cs:227-295`) · `stations.json` cabin `cabin-1` has positions, **no `display`** (`training/stations.json`; record `StationDefs.cs`) · the grammar: a `view` DO-row binds a scripted station to a device (`ScenarioChecks.cs:1109`), the `heading` cue reads a yaw (`ScenarioVerification.cs:625`), the hud cue's `station:n` source (ST2-4) — **no `on: "view"` cue**.

```mermaid
classDiagram
  direction LR
  class VehicleEyepoint { <<NEW static, Fdp.Toolkits — the ONE rule>> TryWorld(world, vehicle, seats : IReadOnlyList~SeatDto~, role, eye, out pos, out rot) · EyeHeight(pose, eye) }
  class DevicePoses { <<existing>> TryWorld(world, device) }
  class SeatDto { <<existing TKB>> Role · X Y Z · FacingDegrees · Pose }
  class CabinDisplay { <<NEW record, Hrot.Training.Contracts>> Source : VehicleSeat + Eye · Channels[] : YawDeg + FovDeg }
  class StationDef { <<existing>> + Display : CabinDisplay? (kind cabin only) }
  class ViewSource { <<existing>> + Kind VehicleSeat : Entity = vehicle, Mount = seat index }
  class CabinViews { <<NEW static, Hrot.Editor.Director>> Shared(world, station) · Own(world, station) → label + pose }
  class ViewCue { <<NEW cue on "view">> station · display shared or own · source · yawOf + tol }
  class PossessionStation { <<existing>> a cabin position: Display = Own (default) or Shared · camera from the chosen pose }
  StationDef --> CabinDisplay
  CabinViews ..> VehicleEyepoint : shared
  CabinViews ..> DevicePoses : own (the operated device)
  VehicleEyepoint ..> SeatDto
  ViewCue ..> CabinViews
  PossessionStation ..> CabinViews
  PossessionStation --> ViewSource
```

*What the picture shows that prose hid:* the shared view is a FUNCTION of the hull pose and static seat data — nothing stores it. The window's camera and the
headless `view` cue call the same `CabinViews`, so the verify run judges what a cabin would draw, and a replay gets the same view from the recorded hull pose by
construction (`tr-cabin-replay` ②).

```mermaid
sequenceDiagram
  participant C as caller (station camera each frame · view cue each sample)
  participant CV as CabinViews
  participant T as training stations (stations.json)
  participant W as world (replicated / recorded)
  C->>CV: Shared(world, station n)
  CV->>W: station n's man → CabinPosition → his vehicle (CabinOf)
  CV->>T: the cabin's Display.Source (vehicleSeat, eye)
  CV->>W: vehicle SimTransform · its TKB type's seats → the seat of that role
  CV-->>C: label "vehicleSeat:Commander/hatch" · pose = hull ∘ seat place ∘ eye height · channel yaw offsets
  C->>CV: Own(world, station n)
  CV->>W: the device station n operates (CabinPosition seat → StationSeat OperatedBy → PassengerBuffer)
  CV-->>C: label = the device type's name · pose = DevicePoses.TryWorld
```

```mermaid
graph TD
  TKB[TKB carrier def — seats, static] --> VE[VehicleEyepoint — Fdp.Toolkits]
  SIM[hull SimTransform — replicated + recorded] --> VE
  ST[stations.json display — the training service files] --> CV[CabinViews — Hrot.Editor.Director]
  VE --> CV
  CV --> CAM[PossessionStation camera — the window, a cabin position]
  CV --> CUE[the view cue — the verify run, headless]
```

*Caption:* nothing runs in a tick — no system, no component, nothing on the wire; the two readers call the function where they already run.

| # | decision | rejected — one line |
|---|---|---|
| SV-1 | ⭐⭐ **`VehicleEyepoint.TryWorld`** — position = hull ∘ (seat X, Y, Z) + up × `EyeHeight(pose, eye)`; rotation = hull ∘ seat facing. `eye`: `seat` (Sit 0.75 m above the place — the place is the hips; Stand 1.65 m — the place is the feet) · `hatch` (1.65 m above the place: stood up through the hatch) | a recorded `ViewPose` component: derived data recorded twice (CLAUDE.md "managed only when derivable") |
| SV-2 | ⭐⭐ **the cabin HMMWV gains a `Commander` seat** — appended (index 8, the saved indices stay), front right (X 0.35, Y −0.45, Z 0.55, Sit), starts EMPTY; only `CabinSeats` adds it | naming the driver's seat: TST-11's file names the Commander |
| SV-3 | ⭐⭐ **`StationDef.Display`** (`CabinDisplay {Source {VehicleSeat, Eye}, Channels[{YawDeg, FovDeg}]}`), kind `cabin` only; the catalog validator refuses it elsewhere, an unknown eye, a channel FOV outside (0, 180) | a per-scenario display: the projectors are the cabin's hardware |
| SV-4 | ⭐⭐ **`CabinViews`** (Shared / Own) is the ONE reader both callers use; `Own` = the device the position's seat OPERATES (its `StationSeat.OperatedBy` == his seat), label = the device type's TKB name (`LASER DESIGNATOR`) | the cue re-deriving it: two copies of one rule (ruling 9) |
| SV-5 | ⭐ **`ViewSource.Kind = VehicleSeat`** (Entity = the vehicle, Mount = the seat); a cabin position's `PossessionStation` shows `Own` by default and `Shared` on a toggle (channel 0 drawn; the side channels are the IG's projectors, SD-C) — no HUD for `Shared` | drawing three channels in the editor window: the projectors are the IG's |
| SV-6 | ⭐⭐ **the `view` cue**: `{"on": "view", "station": n, "display": "shared" \| "own", "source": "<label>", "yawOf": "<unit>", "tol": 1}` — holds when the label matches and (with `yawOf`) the display's yaw is within `tol` degrees of that unit's heading; `never` rows judge ③ (the shared yaw leaves the hull's during a slew) | a `heading` cue on the camera: the camera is station state, not judgeable headless (S8-8) |

**Proof:** `tr-cabin-shared-view` (FS-6: both stations' shared source = `vehicleSeat:Commander/hatch`; the hull turns 90° ⇒ shared yaw within 1° of the hull; a
designator slew ⇒ `never` the shared yaw off the hull) · `tr-cabin-own-monitor` (station 2's own source `LASER DESIGNATOR`; its yaw follows the designator's
look, `never` the hull's during a slew) · `tr-cabin-replay` (the recording of `tr-cabin-drive` replayed: path within 0.01 m, the shared yaw equal) · rails:

⭐ **AS BUILT `2026-12-02` (backend, CE-4751) — SV-1…SV-6 built; deviations named; ⏳ `tr-cabin-replay` is red on the product's H5 RETURN leg (CE-4792), not on the cabin.**

| piece | as built | deviation from the design above |
|---|---|---|
| SV-1 | `VehicleEyepoint.TryWorld` + `TryEyeHeight` (`Fdp.Toolkits/Behavior/Devices/VehicleEyepoint.cs`); rail `VehicleEyepointTests` (pose per eye, hull turned 90°, unknown eye / no seat ⇒ false, 0 B) | none |
| SV-2 | `CabinSeats` appends the Commander seat (index 8, front right, Sit, empty) | none; every tr-cabin-* / dv-ltd-* still passes |
| SV-3 | `CabinDisplay {Source {VehicleSeat, Eye}, Channels[{YawDeg, FovDeg}]}` (`StationDefs.cs`), `StationRow.Display` + the catalog validator (cabin only · eye seat/hatch · channel FOV in (0, 180)); `cabin-1` in `training/stations.json` (+ `data/shared/`, CE-4797); rails `EquipmentRails` (valid example + 3 refusals) | the cabin's `vehicle.spawn` map also names the three new scenarios (it is per scenario path) |
| SV-4 | `CabinViews.Shared / Own / ManOf / CabinIdOf` + `CabinViewPose` | ⚠ lives in `Hrot.Presentation/Map3D` (namespace `Hrot.UI.Common.Map3D`), NOT `Hrot.Editor.Director`: the station that draws it is in Presentation, which the Editor references, never the reverse. `Own` = the first device `OperatedDevices.Of` lists for the station; label = `DeviceSources.Of(...).Label` (`LASER DESIGNATOR`) |
| SV-5 | `ViewSourceKind.VehicleSeat`; `PossessionStation.CabinDisplaySource` (hook `(world, station) → (vehicle seat, eye)`), `CabinSharedOn`, `ToggleSharedView()`, `SharedCabinPose`; `Source` = VehicleSeat while on (no HUD of its own); `FpsCameraDriver.SharedCabinView` puts the camera at the eyepoint along the hull's heading (channel 0). Rail `PossessionStationTests.CE4751_…` | ✅ **wired on every host by the ONE composition point** (`2026-12-02`): `MapInteractionPack.AttachMapLayers` — where every host's possession station is built (editor, player, SimHost, CGF, Replay Browser) — sets `possession.CabinDisplaySource = new CabinDisplayReader().Read`. The reader (`Presentation/Map3D/CabinDisplays.cs`) finds the man's vehicle (`CabinViews.VehicleOf`), its cabin id (`CabinOf`) and reads `display.source` from `<NasRoot>/training/stations.json` once, keeping the answer per vehicle (0 B steady); null for a man in no vehicle / no file / a cabin with no `display`. Rails `CabinDisplayIsWiredOnEveryHostTests` (the CONSTRUCTED station carries it — red-proved by the pack not setting it; the reader resolves cabin-1 vs a display-less cabin). ✅ **the KEY (ui, `2026-12-03`): Alt+B** — `EmbodiedKeys.ViewShared` (`fps.view.shared`, beside B / Shift+B), read in BOTH embodied key frames (the body path and the operate-only cabin path, `PossessionStation.cs` beside `CycleView`) ⇒ `ToggleSharedView()`; rail `PossessionStationTests.Keymap` (the Alt+B row). ⛔ not Ctrl+B — Ctrl alone is the crouch hold; ⛔ not Y — a device panel hotkey. The camera pitch is the hull's (level) |
| SV-6 | the `view` cue `{station, display, source, yawOf, tol, op}` (`ScenarioChecks` / `ScenarioVerification.ViewHolds`, Scenario Regression §3 row, rail `ViewCue_Parses`) | `op` (default `<=`) compares the yaw difference with `tol`, so a `never` row with `op: ">"` says "the view stays on the hull"; a view cue's `source` is a LABEL (not a unit name) |

*Scenarios* `tr-cabin-shared-view` ✅ · `tr-cabin-own-monitor` ✅ (plain). ⛔ `tr-cabin-replay`: the review leg is `same` (17 snapshots, empty diff) and run B's rows hold (the replayed cabin shows the commander hatch, the replayed shared yaw stays on the replayed hull) — the scenario still FAILS on `returnDiff` / `after: different` (RuleEdit not restored after the return, random guids, a one-frame `RunSince` shift): the same H5 return defect as `tr-episode-seek` (CE-4792 / CE-4794), found in every live review run. It closes with CE-4792.

`VehicleEyepoint` (pose per eye, 0 B), `CabinViews` (shared / own, a station with no cabin ⇒ none), the validator, the cue parser.

## 3w. ⭐ The third independent review (backend lane, `2026-11-27`) — 2 blocking, 8 important, 5 minor; leans applied (rev 9)

🔒 User: *"pls try to apply the review results to the design"*. The leans below are folded into §2, §3t, §5, §5a, §6 and §9 in this commit;
build-state is DESIGN until the user nods on them.

Spot-verified here (backend, the same day): `Embarkation.IsWeaponSystem` = *has `WeaponSystemParams`* (`Embarkation.cs:324`), read at
`:143, :178, :181, :212, :296, :304, :512, :535, :569` · `OperatorUse.cs:160, :210` · `Possessability.cs:19-20` refuses a WEAPON only ·
`EmbarkOrders.cs:53` · `Possession.cs:257` (a frame is applied only by the brain's owner AND when the unit is held by the sending station) ·
`[RunsDuringReplay]` does not exist in code (`grep`: 0 hits); the as-built gate is `ReplayState.IsActive` (`DESIGN_Replay_Time_Axis_And_Review.md`
§12l; e.g. `Charges.cs:191`) · `DebugPrimitiveTriage3D.cs:123-130` skips meta shapes by an explicit list · `ScenarioVerification.cs:1324-1334`
(`Observe` / `ApplyDue` take the RELATIVE SIM time) · `DESIGN_Player_HUD_And_Debrief.md:32` (every HUD element is a `hud.*` feature in ONE overlay)
· `WeaponSystems.Controlled` (`WeaponSystems.cs:176`). ⚠ the reviewer ran no `search_graph` queries; `check_index_coverage` is unavailable.

| # | finding | ⭐ lean (applied) | slice |
|---|---|---|---|
| R3-1 🔴 | the real gate for mounting / taking / manning is *"has `WeaponSystemParams`"* (`Embarkation.IsWeaponSystem`, 9 sites; `OperatorUse` 2; `WeaponSystems`), not the two fields D-45 moves — so a device is refused a station, never offered Take / Man, and (worse) is POSSESSABLE (`Possessability` refuses only a weapon) and orderable to embark as a passenger (`EmbarkOrders:53`) | ⭐ **`Embarkation.IsMountable(e)` = has `Mountable`** becomes the ITEM gate (*"an item, not a man"*); each `IsWeaponSystem` site is classified in SD-S1 — the item-meaning ones read `IsMountable` (boarding, carrying, the stretcher / passenger-count tests, `OperatorUse`'s Take / Man branch), the fire-meaning ones keep `IsWeaponSystem` (`ControllerOf`, the fire paths). `Possessability` and `EmbarkOrders` refuse a `Mountable` (*"an item is manned or taken, not possessed"*). ⛔ amends D-45 (*"six reads"* → the whole gate) and D-46 (*"no new verb"* stays true; the gate change is the cost) | SD-S1 (backend) — ⚠ amended by §3x R4-1 |
| R3-2 🔴 | nothing receives or authorises a DEVICE's control frame: `PossessionSystem` applies a frame only for a unit HELD by the sending station (`Possession.cs:257`), only when time advances, into the unit's `OperatorInput`; the transport only routes | ⭐ **one ingest routine, two schedule entries** (the §3t pattern): the frame-apply code of `PossessionSystem` is extracted into a routine that also serves a device — target = a device ⇒ **authorised when the device is in the set the sending station operates** (`Stations.OperatedBy` over the station's held unit, R3-14), newest by `Seq` ⇒ written into the DEVICE's own `OperatorInput` (⛔ no `DeviceInput` beside it — one input component, ruling 9). The paused-frame companion (`EveryFrame`, `TicksInPause` targets only) runs it in pause; the brain's owner only | SD-S1 (backend) |
| R3-3 🟠 | §3t's replay stop is superseded: `[RunsDuringReplay]` / the ReviewGate were replaced by the world's `ReplayState` flag | ⭐ `PausedDeviceTickSystem` and the paused ingest return when `ReplayState.IsActive(world)`, as the combat systems do — a paused replay never overwrites the restored state. §3t's row corrected | SD-S1 |
| R3-4 🟠 | a `HudScope` run *"ends at the next scope"* — undetectable in a buffer; the next producer's primitives would join it; every consumer skips meta shapes by its OWN list, so a new shape would be drawn as geometry | ⭐ **`HudScope { Source, Count }`** — the run is the next `Count` primitives; the view filter runs ONCE per frame before triage (`DebugGizmoLayer.FrameFor`); `HudScope` is added to EVERY meta skip list (the 3-D triage, the 2-D renderer, Stride's `DebugPrimitiveRenderer3D`, `DebugApiService.Panels`) with a rail that a meta shape is never drawn | SD-S1 (ui) — ⚠ amended by §3x R4-5 |
| R3-5 🟠 | the binoculars (D-42, D-63): every leader has POCKET binoculars as a held item (`HeldItems.cs:45-48`, CE-1224) raised from the frame's `Binoculars` level (`OperatorControlBehavior.cs:104-108`) and read by AI perception (`VisualPerception.cs:65`); D-38 keeps the view binding station-local, yet the holder's brain must know when to raise them | ⭐ **two layers, one concept each**: the HELD ITEM stays the body's pose and the perception factor for every person, AI or trainee; the binoculars DEVICE is the trainee's operable optic (zoom steps, reticle, HUD). ⭐ the UNIT's frame carries `ViewedDevice` (network id, or none) — the station's view binding reaches the brain through the existing frame, and the brain raises the held item while it names a binoculars device. ⛔ the frame's `Binoculars` level is replaced by it (one path). A trainee slot is ISSUED a binoculars device; an AI leader keeps only the held item | SD-S1 — ⚠ amended by §3x R4-3 |
| R3-6 🟠 | a weapon-sight or cockpit projector running *"on any map host"* (D-66) draws its run twice on a cluster (the brain's published copy + the station's local one) | ⭐ **each projector family names ONE host role**: device HUDs run on the BRAIN only (their data is brain-only); weapon-sight and cockpit HUDs run on the STATION only (a NEW `Host` property on `[GizmoProjector]` — today it has `RequiredComponents` and `Family` — so the brain's registrar skips them). ⛔ amends D-66's *"any map host"* | SD-S8 — ⚠ the `Host` property withdrawn by §3x R4-4 |
| R3-7 🟠 | an undeclared conflict with the Player HUD design: every possession-HUD element is a `hud.*` Node Feature in ONE overlay (`DESIGN_Player_HUD_And_Debrief.md:32`, R-4115); a brain-side projector cannot see the station's features | ⭐ the **view filter on the station applies the station's `hud.*` features** to the runs of NON-device sources (weapon sight, cockpit — e.g. `hud.crosshair`); a DEVICE's HUD is that device's own display and is not feature-gated (D-3f). ⭐ declared in STATUS `known-conflict` until SD-S8 moves the overlay's parts into projectors | SD-S8 |
| R3-8 🟠 | `dv-two-stations` cannot run in SD-S1's editor: the second station is a GATEWAY seat (Q114 F), whose wire drops screen / meta primitives (D-5, SD-C) and which has no view binding | ⭐ moved to **SD-C** (judged in the nightly cluster run); SD-S1 keeps the renderer filter's RAIL (two views, two bound devices, one buffer) | SD-C |
| R3-9 🟠 | the grammar cannot check §5a: the `device` cue still says `DeviceOutputs`; `do` rows are scheduled on relative SIM time (`ScenarioVerification.cs:1330`), so steps inside a pause cannot be scripted; the `hud` cue *"runs the station's projectors"* though they run on the brain; two scenarios judge an *"active device"* D-38 removed | ⭐ ① the **`field` cue** gains `memory: <UnitMemory type>` (reads the device's `[UnitMemory]` field by name — one cue, not a new `device` cue); ② `do` rows accept **`atPausedFrame: n`** like `expect` rows (the verifier counts paused frames); ③ the **`hud` cue judges the published batch** (in the editor: the local buffer) filtered as a view bound to `source` would filter it; ④ *"only the active device answers"* → *"only the device the frame targets answers"*; `dv-menu-and-modes` cites R3-9 | SD-S1 (backend) |
| R3-10 🟠 | a device MESSAGE raised on a paused frame is read by the paused tick and again by the advancing tick's step window at resume (`SystemScheduler.cs:240-270`) — §3t argued idempotence only for control frames | ⭐ `DeviceMessageEvent` gains `Seq` (per sender); the receiver keeps the last applied `Seq` per peer in its `[UnitMemory]` and drops a repeat — the control frame's rule, applied to messages | SD-S5b |
| R3-11 ⚪ | the document contradicts itself (STATUS omits §3u / §3v and points at removed boxes; `known-rot` vs D-17 / D-23 on ValueBinding; §6 / §9 still describe the keyed frame, `DeviceOutputs`, `StationScope`, `DeviceTickSystem`; the SVG put a device in Hands; `HudScope{Device}` vs `{Source}`) | ⭐ fixed in this commit: STATUS rewritten; §6 / §9 rewritten to rev 9; the SVG shows Kit1…4 for devices and `HudScope{Source}` | — |
| R3-12 ⚪ | five back-links still said *"a recorded state block"*; the Player HUD design said *"station-scoped gizmo layer"* | ⭐ fixed in this commit (all six) | — |
| R3-13 ⚪ | the HUD can still vanish on the DRAWING side (the viewer's layer mask, `DebugGizmoLayer.cs:150-154`) and on the brain (the gizmo frame budget, a held older picture — CE-2402) | ⭐ R2-10's fixed policy extended: the HUD family is exempt from the viewer's layer mask, never cut by the budget, and never served from a held picture | SD-S1 |
| R3-14 ⚪ | `WeaponSystems.Controlled` (`:176`) already walks the three ways a unit operates something (stations, carried, manned) | ⭐ `Stations.OperatedBy` IS that walk generalised to `Mountable` items; `Controlled` becomes its weapon-filtered caller — one walk | SD-S1 (backend) — ⚠ amended by §3x R4-2 |
| R3-15 ⚪ | no HUD mockup; `TicksInPause` (`NoReplay`) has no named rebuild after a restore; `DevicePose`'s descriptor and the payload growth are not in SD-C; two gizmo receivers (`DebugPrimitivesIngressTranslator` — tests only; `DebugPrimitivesBatchSubscriberSystem` — no production user) | ⭐ the mockup stays the ui handoff's FIRST step; `TicksInPause` is re-added by the device type's TKB translator on load and on a restore (it is derived — the existing translator pass); `DevicePose`'s descriptor and the interaction payload's growth join SD-C; ⭐ **the subscriber is the ONE receiver** (it already appends per frame; R2-9 makes it keep a batch per producer) and the ingress translator is retired in SD-C | SD-C — ⚠ the subscriber HAS a production user, §3x R4-6 |

⛔ Superseded here: §3t's *"ReviewGate / `[RunsDuringReplay]`"* row → R3-3 · D-45's *"six readers"* → R3-1 · D-66's *"any map host"* → R3-6 · the
`device` cue and the *"active device"* expect rows of §5a → R3-9 · `dv-two-stations` in SD-S1 → SD-C (R3-8) · the frame's `Binoculars` level → the
frame's `ViewedDevice` (R3-5).

## 3x. ⭐ rev 10 — the coordinator's check of §3w against the code (`2026-11-27`) — 6 amendments

🔒 User: *"i meant if the changes are ok from the architectural point of view, if in the HROT game the changes would work as written"* · *"yes fold
them in"*. ⭐ §3w's direction holds (R3-1's possession hole, R3-2's frame gate and R3-3's `ReplayState` are confirmed: `Possessability.cs:19-20`,
`EmbarkOrders.cs:53`, `Possession.cs:257`, `Charges.cs:191`). Six of its leans would not work AS WRITTEN; each is amended here. ⭐ Measured with grep and
reads, confirmed by `search_graph(name_pattern=".*(IsWeaponSystem|ControllerOf|Controlled).*", label=Method)`: TWO `IsWeaponSystem` methods, in-degree
14 (`WeaponSystems`) + 15 (`Embarkation`) ≈ the ~30 grep sites; `Controlled` in-degree 18. ⚠ `check_index_coverage` is unavailable and the graph does
not model the direct `HasComponent<WeaponSystemParams>` checks (grep only) — R4-1's list is a lower bound, re-enumerated at dispatch.

| # | amends | what the code says | ⭐ lean (applied) | slice |
|---|---|---|---|---|
| R4-1 | R3-1 (the item gate) | the "is it a weapon" question is asked through **TWO** predicates (`Embarkation.IsWeaponSystem` `:324` and `WeaponSystems.IsWeaponSystem` `WeaponSystems.cs:32`, ~30 call sites) **and ~10 direct `WeaponSystemParams` checks** that bypass both — among them `CarryStations.cs:77` (a station's `Accepts` vs the item's `MountKinds` — the gate D-63's kit stations depend on), `OperatorUse.cs:298` (Take vs Man), `Carriage.cs:86, :122, :155` (how a carried / manned item is DRAWN — D-64), `EntityBodyLayer3D.cs:1648`, `StationWeaponBehavior.cs:118`, `Charges.cs:38`. And `OperatorUse.cs:160-162`: a thing that is not a weapon but has `Health` falls to the BODY branch | ⭐ SD-S1's classification covers **both predicates and every direct check** (the backend brief lists them by `file:line`, re-enumerated with `search_graph` + grep at dispatch); ⭐ **every weapon type gets `Mountable`** (also a static one with no mount kinds — `Portable = 0`), so moving an item-meaning site to `IsMountable` never turns a weapon into a body | SD-S1 (backend) |
| R4-2 | R3-14, R3-2 (the operated set) | `WeaponSystems.Controlled` keeps an item only when `ControllerOf(item) == unit`, and `ControllerOf` returns nobody for a non-weapon (`:43`) and, for a CARRIED weapon, the carrier only when `FireWhileCarried` (`:52`) ⇒ generalised as written, a carried device is never operated and every device frame is refused | ⭐ **one walk, two operator rules**: `Stations.OperatedBy` shares the WALK (his carry stations, the stations his seat operates, the item he mans); the FILTER is per kind — a weapon keeps `ControllerOf` (fire facts: `FireWhileCarried`, `NeedsOperator`, the possessed-gunner rule); **a device's operator is whoever carries it, sits in its station's `OperatedBy` seat, or mans it** — no fire conditions | SD-S1 (backend) |
| R4-3 | R3-5 (binoculars) | `HeldItems.cs:45-48` lets a man raise binoculars only when he LEADS or his type's pockets list them ⇒ a non-leader trainee ISSUED a binoculars device gets neither the pose nor the perception factor (`VisualPerception.cs:65`) | ⭐ **carrying a binoculars device satisfies that check** (the one writer `HeldItems.Set` asks "does he carry binoculars" — pockets, leader, or a binoculars device in his carry stations); the held item stays the only perception path (one concept) | SD-S1 (backend) |
| R4-4 | R3-6 (one host per HUD family) | `GizmoReflectionRegistrar.RegisterAll` already varies per HOST: a `visibilityPolicy` resolver (*"policy varies per HOST and per PROJECTOR, which neither an attribute … nor an interface member can express"*) and constructor `services` — a projector whose services the host cannot supply is skipped and reported (`reportUnserviceable`) | ⭐ **no new `Host` property** — a station-only projector (weapon sight, cockpit) takes a station-only service in its constructor (the station's view binding), so a brain registers none BY CONSTRUCTION (seam law; ruling 9) | SD-S8 |
| R4-5 | R3-4 (the HUD run) | the 64-byte primitive has no free field for a source on the HUD's shapes (`DebugPrimitive.cs:18-27`; `GizmoTypeId` at offset 60 is free only for `Box2D` / `StructInspector` / `ContextMenuBinding`, which is why `StampGizmoTypeId` skips the rest — `DebugPrimitiveBuffer.cs:240-262`; `Text` fills 32-63) ⇒ the scope STAYS a meta-primitive (D-21 / D-22). But the buffer can break a `Count` run: it REFUSES a primitive on an inactive layer at emit (`RefusedByLayer`, CE-1071, `:82-88`), and when full a protected primitive EVICTS the newest plain one (`StoreProtectedWhenFull`, `:94-106`) | ⭐ `HudScope { Source, Count }` kept, made robust: ① `HudScope` joins **`IsProtected`** (never refused, never dropped); ② the HUD family's layer is **never refused at emit** (R3-13's mask exemption applies in the buffer too, not only in the drawer); ③ **`Count` is stamped after the projector ran**, mark-then-range like `MoveDefaultLayer` / `StampGizmoTypeId` (`fromIndex` → the buffer's `Count`, capped at capacity) — so it is what actually got in; ④ an eviction inside a run puts a META shape there, which every drawer skips (R3-4's skip lists) — the run stays well-formed and only a HUD element is lost, counted in `DroppedCount` (a rail asserts 0 for the HUD in a steady frame) | SD-S1 (ui) |
| R4-6 | R3-15 (the one receiver) | ⛔ *"`DebugPrimitivesBatchSubscriberSystem` — no production user"* is wrong: the Stride IG uses it (`StrideNodeShell.cs:232`). The ingress translator IS test-only (no production constructor) | ⭐ the lean stands, stronger (the subscriber already serves a product); ⚠ R2-9's change (keep the last batch PER PRODUCER, re-append each frame) changes what the IG draws ⇒ SD-C names the **Stride IG** as a consumer and runs its gizmo rails | SD-C |

⚠ And one consequence of §6 (the device's `[UnitMemory]` is brain-only): the `field` cue's `memory` (R3-9) reads where the brain is — in the editor
(SD-S1) that is the one node; the nightly cluster run (SD-C) judges such rows on the device's brain node.

⛔ Superseded here: R3-1's site list (→ R4-1) · R3-14's *"`Controlled` becomes its weapon-filtered caller"* without a device operator rule (→ R4-2) ·
R3-6's new `Host` property (→ R4-4) · R3-4's unconditional `Count` (→ R4-5) · R3-15's *"no production user"* (→ R4-6).

## 3y. ⭐ rev 11 — the fourth independent review (coordinator lane, `2026-11-27`) — 3 blocking, 6 important, 5 minor; leans applied

🔒 User: *"pls run an independent review focusing on gaps and flaws of this designs"* · *"yes fold them in, redraw svg, go ahead"*. A read-only
reviewer given the design and the code, not the coordinator's findings. The coordinator re-checked the top claims: `MountKinds` has no `Device`
(`WeaponSystemDto.cs:56-68`); `Possess` gives a fresh `PossessedBy.Epoch` and clears the input (`Possession.cs:372-375`), a device has neither;
`StationClaims.cs:26-27` (a station holds its Riding soldier AND the vehicle it drives). Graph: `search_graph(".*(Laser|Designat|Rangefind|DevicePanel|
DevicePose|HudScope|TicksInPause|Mountable).*", Class)` and `(".*(Device|Kit).*", Class)` — no existing class duplicates the new ones; `search_code("With<BehaviorState>",
200)` — 37. ⚠ `check_index_coverage` is unavailable; R5-5 / R5-6 are partly inferred (marked).

| # | finding | ⭐ lean (applied) | slice |
|---|---|---|---|
| R5-1 🔴 | **SD-S1 needs D-63's kit stations, scheduled in SD-S5b.** A person's carry station takes an item only by `Accepts & MountKinds` (`CarryStations.cs:77-80`); Hands / Back are found by `Accepts & Carried` (`:96-99`) ⇒ without `Kit1…4` an S1 rangefinder displaces the rifle; `dv-range-targets`, `dv-switch-devices`, R4-3 break. D-64 (a device drawn where it is) is in no slice | ⭐ **D-63 (the kit stations + `MountKinds.Device`) moves into SD-S1**; D-64 joins SD-S5 (drop / pick up is when a device first lies in the world) | SD-S1, SD-S5 |
| R5-2 🔴 | **a new operator's frames are dropped.** The ingest skips `f.Seq <= stored Seq` (`Possession.cs:259`); only `Possess` / `Release` reset `OperatorInput` (`:373` *"the new station starts clean"*, `:389`); the station's `Seq` is per station (`PossessionStation.cs:1622, :1911`) ⇒ after a drop + pick-up, a player-node restart or another station, every frame is refused and the press counters fire phantom presses | ⭐ a device's `OperatorInput` carries the sending **`StationId` + an operator `Epoch`**; the ingest **resets it when the operator changes** (take, drop, man, unman, a station that differs) — the `PossessedBy.Epoch` rule (`:372`) applied to devices; a reset re-bases the press counters (no press fires on the first frame) | SD-S1 (backend) |
| R5-3 🔴 | **a station in a vehicle holds TWO units** (`StationClaims.cs:26-27`: the Riding soldier and the vehicle it drives); a rider takes no frames (`Possession.cs:258`) ⇒ the unit frame and `ViewedDevice` target the vehicle, the man's brain never raises his binoculars, and the operated-set walk must start from the man's `IsEmbarkedTag` (`WeaponSystems.cs:194-196`) | ⭐ authorisation and `ViewedDevice` use the station's **BODY** — its Riding soldier first (StationClaims' rule), else the unit it holds; `ViewedDevice` is delivered to the body even while it rides (the only frame field a rider takes) | SD-S1 (backend) |
| R5-4 🟠 | **every view with no bound source draws every HUD.** R3-4 skips only the `HudScope` shape, so its run's Screen primitives are drawn by every other buffer reader (`ReaderFrame()` / `GetFrame()`: the editor map in director mode, the CGF window, the Stride IG `StrideNodeShell.cs:232`, `GizmoViewerFrontend`, `GizmoFramePanel`, `DebugApiService.Panels`, `MapSelfCheckSystem`, `TerrainLayer2D`) | ⭐ ONE helper in `GizmoMap.Contracts` (beside the triage): a `HudScope` run is drawn **only by a view bound to its `Source`**; every other reader skips the WHOLE run; a rail per reader family | SD-S1 (ui) |
| R5-5 🟠 | **a device brain looks like a unit.** ~60 production queries read *"has `BehaviorState`"* as *"is a unit"* (`GrenadeReflex.cs:372`, `MineBreadcrumbs.cs:101`, `StressSystem.cs:490`, `ProficiencyFillSystem.cs:65`, `NodeBreakpointEvaluator`, `HillAttackGizmo`, the `BrainIntentTranslators` egress …); §3f checked only `BrainTickSystem.cs:176`. ⚠ which misbehave is inferred (many also require `Health`) | ⭐ the recorded marker **`DeviceInfo`** (R5-8) is the device test; SD-S1 classifies those sites (`Without<DeviceInfo>` where *unit* is meant) and a rail puts a device into a showcase and asserts no unit system touches it | SD-S1 (backend) |
| R5-6 🟠 | **the behaviour ingress's paused companion is not idempotent**: `BehaviorIngressSystem` is `WhenTimeAdvances` (`:42`) and re-reads the paused frames' events in its step window (`SystemScheduler.cs:240-270`) ⇒ an assign applied in pause is applied again at resume (⚠ the restart is inferred, not traced) | ⭐ **no paused ingress companion**: a device's behaviour is assigned SERIALLY at creation by its TKB translator, never by an event; a device changes behaviour only on an advancing frame. ⛔ withdraws §3t's *"the same pair for `BehaviorIngressSystem`"* | SD-S1 |
| R5-7 🟠 | **R4-5's `Count` stamping is underspecified**: a projector receives only an `IDebugDrawBuilder` (`StatelessGizmoSystem.cs:498`); a `HudScope` arriving when the buffer is FULL is stored in an earlier evicted slot (`StoreProtectedWhenFull`, `DebugPrimitiveBuffer.cs:94-106`), so *"the next `Count`"* would be another producer's; held / reused pictures re-append old counts (`:459`, `:507`); `Source` must be a NETWORK id (the batch crosses nodes) | ⭐ the SYSTEM, not the projector, opens and closes the run: **`BeginScope(source)` / `EndScope()` on the buffer**, recording the scope's ACTUAL slot and stamping `Count` there (`0` when the scope was evicted or the run did not fit); a reused picture's scopes are re-stamped when re-appended; `Source` = the network id; a full-buffer rail | SD-S1 (ui) |
| R5-8 🟠 | **the HUD projector's key is never named**: `TicksInPause` is `NoReplay` (absent in replay ⇒ `dv-replay-hud` draws nothing); `BehaviorState` probes every brain's store; G5 reuse (`:447-461`) would serve an old HUD if the blackboard store is not a declared input | ⭐ **`DeviceInfo { DeviceTypeId }`** — unmanaged, RECORDED, written once from the TKB at creation: the projector's required component, the device test of R5-5, and the paused-tick filter. ⭐ it **REPLACES `TicksInPause`** (one marker, ruling 9): the tag was `NoReplay` only so a paused replay would not tick — `ReplayState` now does that (R3-3) — so R3-15's *"re-added on restore"* disappears with it. The HUD projector declares no G5 inputs (re-run each frame) | SD-S1 |
| R5-9 🟠 | **§5 / §5a contradict §3n**: SD-S6 said *"a projector over `LaserPointing` / `LaserSpot`"* where D-32 says *"⛔ not a gizmo — `LaserLayer3D`"*; D-31 / §2b give a spot as points + strength, yet `dv-range-targets` / `dv-ai-designator` judge `LaserSpot.Entity` | ⭐ SD-S6 builds **`LaserLayer3D`**; each spot point carries the **`Entity` (+ part) it hit** (an `EntityRef`, null on terrain) | SD-S1 (the field), SD-S6 |
| R5-10 ⚪ | a laser switched on in pause is a world effect under R-4300 (`RULINGS.md:824`, no designation in pause), yet `LaserPointing` replicates and `LaserSpot` is rewritten on paused frames; `LaserSpotSystem` has no replay stop | ⭐ a spot written on a paused frame is flagged **`Preview`** (the device's own HUD shows it; no consumer — a seeker, perception — acts on it); `LaserSpotSystem` returns under `ReplayState.IsActive` | SD-S1 |
| R5-11 ⚪ | "one routine, two entries" shares state: the per-entity routine uses `BrainTickSystem`'s own fields (the terminal-event latch, cadence readers, `BrainJob{System=this}` `:366`); the companion skips `ChannelArbitration`, `CognitiveInterrupt`, `CognitiveCleanup` (all `WhenTimeAdvances`) | ⭐ `PausedDeviceTickSystem` calls the routine **on the `BrainTickSystem` instance** (it holds a reference), never a copy; **device behaviours use no channels** (a validator rule on a device type's tree) | SD-S1 |
| R5-12 ⚪ | R4-2's walk misses devices mounted on a MANNED weapon (`Controlled`'s manned branch is an if / else, `WeaponSystems.cs:194-196`) ⇒ SD-S4's panel and D-67's sight unit (man → launcher → device) are never found | ⭐ the walk recurses ONE level into the stations of each item it finds (carried or manned) | SD-S4, SD-S8 |
| R5-13 ⚪ | text rot: §5 *"`MountKinds.Device` on every weapon"* (R4-1 meant `Mountable`); SD-S5's *"a Take / Drop verb"* vs D-46 / D-62 (no new verb); the SVG (the `device` cue, `dv-two-stations` in S1, *"six readers"*, kits accepting `Carried`); `PassengerBuffer.Capacity` = 12 (`InteractionComponents.cs:19`) and the UH-60 uses all 12; mouse look → `DevicePose` undefined | ⭐ fixed in §5; SVG redrawn to rev 11; a vehicle type whose 12 seats are full mounts a device only in place of a seat (stated; a capacity raise is its own row if needed); in mouse mode the device's brain writes `DevicePose` from the frame's `Orientation`, which the station fills from the look when no tracker is bound | — |
| R5-14 ⚪ | dropping the frame's `Binoculars` in SD-S1 regresses CE-1219 (`OperatorControlBehavior.cs:104-108`): a possessed leader with no issued device loses the B key | ⭐ **every trainee slot is issued a binoculars device** when its type carries binoculars (pockets or leader, `HeldItems.cs:45-48`) — B shows that device; SD-S1's gates name CE-1219's rails | SD-S1 |

⛔ Superseded here: `TicksInPause` (→ `DeviceInfo`, R5-8) · §3t's paused companion for `BehaviorIngressSystem` (→ R5-6) · R4-5's bare `Count` stamp
(→ `BeginScope` / `EndScope`, R5-7) · D-63's slice (SD-S5b → SD-S1) · SD-S6's beam *"projector"* (→ `LaserLayer3D`).

## 3z. ⭐ rev 12 — a DEVICE TICK of its own, `PossessedBy` for the operator, the laser's power (user, `2026-11-27`)

🔒 User: *"wouldn't it be easier if we introduce a DeviceTickSystem that ticks the device brains always, as devices are not exactly entities with
autonomous game ai brain, they use brain just as a an infrastructure reusal for their device logic? … Could we share some of the code from
BrainTickSystem"* · *"how DeviceOperator differs from PossessedBy? … wouldn't one component suffice for both"* · *"yes fold them in and update the
svg. add just Power to the laser"*.

| claim | code | design |
|---|---|---|
| making ALL brains `EveryFrame` would lose events published on paused frames — devices ALONE can be: an `EveryFrame` system reads each frame's events exactly once | ✅ `SystemScheduler.cs:240-270` (the step window opens only for `WhenTimeAdvances`) | §3t row 1 |
| the behaviour EXECUTION is already shared; what `BrainTickSystem` adds is AI machinery | ✅ `BehaviorRunners.For(tier).Tick(...)` (`BrainTickSystem.cs:260, :400`); cadence + history readers, the experimental soldier cadence (would make a device periodic), SOP slots, the dead query (`:199-282, :428-580`) | DESIGN_Evaluation_Cost_And_Cadence |
| the duplicated part is the parallel-phase scaffolding and the finish / fault handling (~100 lines) | ✅ `RunParallel` / `BrainJob` / `AfterPhase` / `Finish` (`:321-425`) | DESIGN_Parallel_Simulation §18 |
| `PossessedBy { StationNodeId, Mode, Epoch }` already carries who, the take-over counter and the clean-input reset; the brain SWAP is done by `Possess`, not by the component | ✅ `Possession.cs:142-147, :370-384` | Entity Control §8d |
| the existing frame gate would authorise a device unchanged; the component already replicates and is recorded | ✅ `Possession.cs:257` (`OwnsBrain && HeldBy`); `dtPossessedBy` (`AllDescriptors.cs:84`) + its ingress translator | — |
| ~19 files outside the possession core read `PossessedBy` as *"a human controls this unit"* | ✅ grep (a lower bound): squad roster, debrief, briefing, deploy, `DriveHandOver` (13), `HttpControlledUnits`, `StationClaims`, `HeatSourceSystem`, `HullBreakGate`, `WeaponSystems` | ⛔ not yet classified |

| # | decision (lean) | why |
|---|---|---|
| D-72 | ⭐⭐ **`DeviceTickSystem` (`EveryFrame`) ticks every device, paused or not, and `BrainTickSystem` ticks no device** (`Without<DeviceInfo>`). Each frame: ① return while `ReplayState.IsActive`; ② ingest the control frames that target a device (the frame-apply routine `PossessionSystem` uses for units — `PossessionSystem` skips device targets); ③ run the device behaviours as a per-entity parallel phase. ⭐ The shared code is ONE extraction: **`BrainPhaseRunner`** — the due list, the phase job, the deferred follow-ups, `Finish` and the fault end — used by both systems; cadence, SOP slots and the dead query stay `BrainTickSystem`'s | 🔒 user: a device is logic that REUSES the brain machinery, not an AI. ⭐ one entry per device ⇒ every event is read ONCE: the resume double-read is gone, and with it R3-10's message `Seq` de-duplication as a NEED (kept as a cheap guard), R5-6's ingress concern and R5-11's *"same instance"* rule; no AI cadence policy can reach a device |
| D-73 | ⭐⭐ **the device's operator is `PossessedBy` with `Mode = Operated`** (a new `PossessionMode`), never a new component. The device ingest WRITES it when the operator changes — the station's BODY (R5-3) takes it, mans it, or sits in the seat that operates its station (the `Stations.OperatedBy` walk decides) — bumping `Epoch` and clearing `OperatorInput`, exactly as `Possess` does, but ⛔ assigning NO behaviour (no brain swap). A device frame is then authorised by the EXISTING `OwnsBrain && HeldBy` gate. ⭐ The ~19 readers are classified in SD-S1: where *"a human took over this unit"* is meant, `Mode != Operated` (or `Without<DeviceInfo>`) — ⭐⭐ `StationClaims` first (a station's held set and its side never count devices) | ruling 9: one *"who controls this entity, since when"* component; a device is never possessed (R3-1), so the two never meet on one entity. ⛔ withdraws R5-2's `StationId` + `Epoch` in `OperatorInput` (it would duplicate `PossessedBy`) — `OperatorInput` stays identical for units and devices |
| D-74 | ⭐ **`LaserPointing` gains `Power`** (the output level the device sets, its modes — low / high — included); the muscle derives each spot's strength from the power, the range and the target; the ONE visibility rule (LS-5) reads that strength, so the map, the IG and AI perception agree on how bright a spot is | 🔒 user (*"add just Power"* — no pulse code) |

⛔ Superseded here: `PausedDeviceTickSystem` and §3t's *"ONE tick routine, TWO schedule entries"* for devices (→ D-72; §3t's measurement stands — it
is why `BrainTickSystem` stays `WhenTimeAdvances`) · R5-11 (→ D-72) · R5-2's fields in `OperatorInput` (→ D-73) · R3-2 / R5-3's walk-based frame
authorisation (→ the walk WRITES `PossessedBy`, `HeldBy` authorises, D-73).

## 3aa. ⭐ rev 13 — the fifth independent review (coordinator lane, `2026-11-27`) — 2 blocking, 4 important, 3 minor; leans applied

🔒 User: *"run another independent review of the design"* · *"fold those in, fix svg, make measurements"* · on the pause clock: *"this is exactly
what we want. drone battery must freeze as the drone is not flying. paused mode is useful just for observation (turning camera) without changing
anything in the scene. only observation related stuff should keep working, using wall clock time (for user input processing and camera/joystick
acceleration/deceleration smoothing the wall clock time is anyway the right one)"*.

The coordinator re-checked the blocking findings: `ReleaseStation` walks every `With<PossessedBy>` the node owns and `Release` publishes
`ClearBehaviorEvent{Origin=Possession}` (`Possession.cs:311-317, :386-391`); `ReleaseOtherFps` (`EntityOrders.cs:236`); `BehaviorIngressSystem`
is `WhenTimeAdvances` (`:38-44`) with `AssignNow` an instance method (`:1135`); `BrainPhase.PrepareToolkitFrame` (`BrainPhase.cs:91-97`).
Reviewer's graph: `search_graph(".*(DeviceTick|BrainPhase|DeviceInfo|PossessedBy|Possession).*", Class)` — 23, none of the new types exists;
`search_code("With<PossessedBy>", 100)` — 7 production files (= grep).

**Measured here (the reviewer's two "could not verify"):**

| question | answer | evidence |
|---|---|---|
| is the device's `[UnitMemory]` recorded and restored in replay (`dv-replay-hud`)? | ✅ yes — every blackboard-store tier is `NoScenario` only (not `NoReplay`) ⇒ recorded, restored, and readable by the projector through `UnitMemory.GetInView` | `BlueprintBlackboard256.cs:21`, `…1024.cs:16`, `…4096.cs:16`, `…16384.cs:16`; `DataPolicyAttribute.cs:41, :68` |
| does the editor run TWO `StatelessGizmoSystem`s over one world (the HUD drawn twice)? | ✅ no — the one production constructor is `MapInteractionPack.Build` (`MapInteractionPack.cs:193`), built ONCE per host world; the editor builds its own (`EditorSubsystem.cs:2655`) and does not host `CgfSubsystem` (grep: comments only). In a cluster each host builds one over ITS world ⇒ R5-5's fix below (a brain-only key) keeps the projector off hosts without the state | grep `new StatelessGizmoSystem`, `MapInteractionPack.Build` (5 hosts) |

| # | finding | ⭐ lean (applied) | slice |
|---|---|---|---|
| R6-1 🔴 | **the possession core releases an `Operated` device and kills its behaviour**: `ReleaseStation` / `ReleaseDeparted` walk every `PossessedBy` the node owns; `Release` publishes `ClearBehaviorEvent{Origin=Possession}`, which outranks every origin; `ReleaseOtherFps` releases every other held entity when the station possesses a unit. D-73's audit was of readers OUTSIDE the core | ⭐ **`Release` is mode-aware**: for `Operated` it removes `PossessedBy` and `OperatorInput` and publishes **no** behaviour clear; `ReleaseOtherFps` skips `Operated` (the operator walk owns that row). `PossessedBy` has **two writers split by `Mode`** (`PossessionSystem` for `Fps` / `Riding`, the device ingest for `Operated`) — recorded on the component and in `HrotOwnershipGroups`. SD-S1's audit starts with `PossessionSystem` and `EntityOrders` | SD-S1 (backend) |
| R6-2 🔴 | **"the behaviour is set at creation" has no mechanism**: a behaviour starts only through `BehaviorIngressSystem` (`WhenTimeAdvances`); sessions boot paused ⇒ no device brain until the first advancing frame (`OwnsBrain` needs `BehaviorState`, `Possession.cs:405`) — frames refused, no HUD. A finish, a fault (`Finish` → `BehaviorIngressSystem.Clear`) or a relayout (`RestartIfRelaidOut`) ends the run and nothing restarts it | ⭐ **`DeviceTickSystem`'s serial pre-pass owns the device's behaviour**: a device with no run (new, finished, faulted, relaid-out) is started from its TYPE (`DeviceInfo.DeviceTypeId` → the behaviour its `DeviceDefDto` names) through the ingress's start code made callable (`AssignNow` behind a shared service, not an event) — in pause too. ⛔ a device's run never ends: finish, fault and relayout RESTART it. ⛔ withdraws R5-6's *"assigned by the TKB translator"* | SD-S1 (backend) |
| R6-3 🟠 | the `BrainPhaseRunner` extraction leaves out `BrainPhase.Prepare` (`BrainTickSystem.cs:323`): world-wide frame hooks — `DecisionCadence`, `PartIndex`, `DroneJamming`, `AirArenaSystem.PrepareFrame` (*"the stalemate clock"*, a world WRITER) | ⭐ **the runner excludes `Prepare`** — `BrainTickSystem` keeps calling it; devices get none (a device reads no AI index). ⛔ **SUPERSEDED in part `2026-12-05` (CE-8331, behaviors):** a device DOES read one — the RWS console's turret lookup (`FireControlUnitConsole` → `TurretParts.Find` → `PartIndex.PartsOf`). With no refresh before the device phase, a part added that frame (a course's vehicles) was folded into the index INSIDE the parallel phase and `HROT_READ_CHECK=1` threw (fc-console-exposure-record). ⭐ Devices now get their OWN serial pre-pass, `BrainPhase.PrepareDeviceFrame` (called by `DeviceTickSystem.BeforeDeviceTick`): the declared cross reads + `PartIndex.PrepareFrame` — the READ-only indexes, ⛔ never the brain pre-pass's writers (the stalemate clock). Rail `DeviceTickSystemTests.CE8331_*`. The runner's inputs, stated: the behaviour registry, a finish hook (devices: restart, R6-2), the terminal-dedup record per owning system, the serial AND the parallel paths (`Parallel` off, `HROT_SERIAL_BRAINS`) | SD-S1 (backend) |
| R6-4 🟠 | no time base for a device in pause: dt = 0 and `GlobalTime` is frozen | ⭐ **INTENDED** (🔒 user): pause is for OBSERVATION; a device's logic runs on SIM time, so anything that simulates (a battery, a timer, a drone's state) freezes with the world. Only observation runs on the WALL clock — input processing and camera / joystick smoothing — and that already lives on the STATION (the camera's and the adapters' code); the device receives the already-smoothed pose in its frame (`Orientation`) and needs no clock of its own. A HUD's purely visual animation (a blink) is the projector's, drawn by frame count | — |
| R6-5 🟠 | the HUD scope is per (projector × device): a projector keyed on `DeviceInfo` matches EVERY device type ⇒ N projectors × M devices give empty or wrong runs with duplicate sources | ⭐ a HUD projector is **keyed per device TYPE** (its rule matches `DeviceInfo.DeviceTypeId` of its type) **and on a brain-only component** (`BehaviorState`, as `HillAttackGizmo` keys) so a host without the device's state matches nothing; `EndScope` drops a scope that emitted nothing | SD-S1 (ui) |
| R6-6 🟠 | `DeviceTickSystem`'s phase and order are unspecified (`PossessionSystem`: `Input`, before the behaviour ingress; `BrainTickSystem`: `Simulation`, by array position in `CognitiveRuntimeModule`; `StatelessGizmoSystem`: `PostSimulation`) | ⭐ **`Simulation` phase, after `BrainTickSystem`, registered by `CognitiveRuntimeModule`** — so a device reads its carrier's state of THIS tick (a Take, the held item) and the HUD projector (`PostSimulation`) draws the state the device just wrote | SD-S1 (backend) |
| R6-7 ⚪ | two `PossessedBy` readers that break: `DriveHandOver.HeldHere` picks the newest `Epoch` across entities (`DriveHandOver.cs:200-206`) — a re-taken device outranks the man; `StationClaims.TrySideOf` takes the side of the last non-riding held entity (`StationClaims.cs:56-64`) — a neutral device flips the side | ⭐ both exclude `Mode == Operated` — named FIRST in D-73's classification, after the core (R6-1) | SD-S1 (backend) |
| R6-8 ⚪ | the SVG disagreed with the doc: *"brain loop (one)"*; *"Kit … StartWith a rifle"*; *"behaviour (set here)"* | ⭐ fixed in this commit | — |
| R6-9 ⚪ | two `DebugPrimitiveBuffer` classes share a namespace (`FDP/Diagnostics/Fdp.Diagnostics.Contracts/` — with `IsProtected` / `StoreProtectedWhenFull`; `FDP/ExtDeps/GizmoMap/GizmoMap.Contracts/Primitives/` — without) | ⭐ `BeginScope` / `EndScope` go on the **`Fdp.Diagnostics.Contracts`** buffer (the one the map writes and that protects / evicts); R5-4's "draw only by a bound view" helper sits beside the triage in `GizmoMap.Contracts` and is called by every reader | SD-S1 (ui) |

⛔ Superseded here: R5-6's *"assigned at creation by the TKB translator"* (→ R6-2) · D-73's audit scope (→ the core first, R6-1, R6-7) · D-72's
runner contents (→ R6-3).

## 3bb. ⭐ rev 14 — the sixth independent review (coordinator lane, `2026-11-27`) — 2 blocking, 6 important, 5 minor; leans applied

🔒 User: *"run another independent review of the design"* · *"Yes both"* (fold in, then consolidate). The coordinator re-checked: `Control` →
`TryHeld` refuses an entity the station does not hold (`EntityOrders.cs:271, :283-288`); every order is locked to the seat's side
(`SideLock = StationMode.SideOf(world)`, `:81`); a per-entity visibility policy exists (`IGizmoVisibilityPolicy.IsEntityVisible`,
`StatelessGizmoSystem.cs:454`). Reviewer's graph: `search_graph(".*(DeviceTick|BrainPhaseRunner|DeviceInfo|HudScope|Mountable|LaserSpot|DevicePanel).*",
Class)` → 0 (none built); `(".*(Visibility|Policy).*", Interface)` → 4; `search_code("AssignNow", 50)`.

| # | finding | ⭐ lean (applied) | slice |
|---|---|---|---|
| R7-1 🔴 | **nobody goes first**: the station sends a control frame only for an entity it HOLDS (`TryHeld`), and D-73 wrote `PossessedBy Operated` only when a frame arrived ⇒ no frame, no row, never operated | ⭐ **`DeviceTickSystem`'s pre-pass runs the operator WALK every frame for every `DeviceInfo` entity** and owns every `Operated` row: it writes `PossessedBy { the station of the operator's BODY, Operated, Epoch+1 }` when the operator changes and removes it when there is none. ⭐ The station's operated set = the replicated `PossessedBy` rows naming it with `Mode = Operated` (it computes nothing) ⇒ `TryHeld` passes unchanged | SD-S1 |
| R7-2 🔴 | the runner inherits `RestartIfRelaidOut`, which restarts by an EVENT only the time-advancing ingress reads ⇒ in pause: cleared, restarted by the pre-pass, and restarted AGAIN at resume by the stale event | ⭐ `BrainPhaseRunner` takes ONE **restart callback** for finish, fault and relayout: devices restart inline through the ingress's `AssignNow`; `BrainTickSystem` keeps today's event | SD-S1 |
| R7-3 🟠 | the HUD key cannot work: projector rules match component TYPES only (a bitmask), and `BehaviorState` is not brain-only (the TKB translators run on every CGF node at ghost promotion) | ⭐ the existing per-entity **visibility policy** (`IsEntityVisible`, supplied per projector by the registrar's resolver) tests **the device TYPE and `HasAuthority<BehaviorState>`**; the rule requires `DeviceInfo` + `PossessedBy` (an un-operated device draws nothing) | SD-S1 (ui) |
| R7-4 🟠 | the device's TKB shape is unstated; `BehaviorTkbTranslator` adds `BehaviorState` only for a `BehaviorProfileDto`, and with a `BrainTier` it stamps the soldier parts (`EntityInfo`, ROE, channels, mission queue …); a `DefaultBehavior` queues a second start; any order / mission / reaction can replace the device's run | ⭐ a device type carries a `BehaviorProfileDto` **with a `BrainTier`, no `DefaultBehavior`**, and the translator **skips the tactical block for `DeviceDefDto` types**; the device run's origin is **`Self`**; the ingress **refuses assign / clear aimed at a `DeviceInfo` entity** from anyone but the device tick | SD-S1 (backend) |
| R7-5 🟠 | the side lock refuses every frame to a device of another side or none (`EntityOrders` `SideLock`, `TryAddress` → `WrongSide`) | ⭐ for a `PossessedBy Operated` device the side test is its **operator's body's** side | SD-S1 |
| R7-6 🟠 | three S1 scenarios cannot pass: the `never` rows of `dv-paused-operation` are vacuous (the verifier samples on sim time); `dv-switch-devices` has no verb to bind a view; `dv-range-targets`' markers may not be hittable (⚠ inferred) | ⭐ the verifier **samples every paused frame under `do: pause`**; a **`do: view { station, source }`** row; the range markers are **hittable bodies** (named in the scenario) | SD-S1 |
| R7-7 🟠 | SD-S1 cannot *"issue every slot a binoculars device"* — run-time issue is SD-S5, and putting it on the person type equips every AI leader (against Q-9) | ⭐ **SD-S1 keeps the frame's `Binoculars` level** (CE-1219 unchanged); SD-S1's binoculars device is pre-placed in the scenario's trainee kit; `ViewedDevice` REPLACES `Binoculars` in SD-S5 with run-time issue | SD-S1, SD-S5 |
| R7-8 🟠 | SD-C lacks the ownership of the device's components (`DeviceInfo`, `DevicePose`, `DevicePanel`, `LaserPointing` — no group; `LaserSpot` has no muscle owner — a device has no kinematics descriptor) and a policy on brain hand-over (the `[UnitMemory]` never leaves the brain) | ⭐ SD-C row: the device components join the **Brain** group, `LaserSpot` a **muscle-owned** group by a device descriptor; ⭐ policy: **a device whose brain moves restarts from its type defaults** (stated, acceptable) | SD-C |
| R7-9 ⚪ | §5 still said *"assigned at creation (R5-6)"*; the gamepad adapter in both SD-S1 and SD-S2 | ⭐ fixed (consolidated §5); the gamepad adapter is SD-S2 | — |
| R7-10 ⚪ | *"two writers split by Mode"* was not true: `ReleaseStation` / `ReleaseDeparted` still remove `Operated` rows | ⭐ **the device walk owns every `Operated` row; `PossessionSystem` skips them entirely** (release, departure, `ReleaseOtherFps`) | SD-S1 |
| R7-11 ⚪ | re-basing the press counters after an operator change was lost with R5-2 | ⭐ the device behaviour keeps the `Epoch` it last saw in its state; a new `Epoch` ⇒ the press counters re-base (no press fires) | SD-S1 |
| R7-12 ⚪ | *"`AssignNow` behind a shared service"* duplicates a precedent and would drop the ingress's configuration (`Holds`, `TasksTakenByOrders`) | ⭐ the configured ingress INSTANCE is passed in, as `RuleEditSystem(_missionControlModule.Ingress)` (`CgfLogicPack.cs:339`); `DeviceTickSystem` takes `gateOnAuthority` like the other cognitive systems (rails index `SimulationSystems` by position — update them) | SD-S1 |
| R7-13 ⚪ | `BeginScope` / `EndScope` assume no other producer appends mid-run (`AppendRaw` is a lock-free `Interlocked` append) — whether producers run concurrently in the threaded node is unverified | ⭐ to MEASURE before SD-S1's ui half: if any `PostSimulation` producer runs concurrently, the scope is written per producer buffer and merged | SD-S1 (ui) |

## 5. Slices — ⭐ rev 13 (each with its feature-test scenarios, §5a)

| slice | builds | where judged |
|---|---|---|
| **SD-S1** the framework + the BINOCULARS and the RANGEFINDER | backend: `Mountable` (moved out of `WeaponSystemParams`) + `MountKinds.Device` + the kit carry stations `Kit1…4` (D-63, moved here by R5-1) · `Mountable` on EVERY weapon type (R4-1) + **`IsMountable` as the item gate** at every site of BOTH `IsWeaponSystem` predicates and every direct `WeaponSystemParams` check that means *an item* (classified, R3-1 / R4-1), `Possessability` / `EmbarkOrders` refusing a `Mountable` · the public `Stations.OperatedBy` (generalising `WeaponSystems.Controlled`'s walk, with a device operator rule beside `ControllerOf`, R3-14 / R4-2) · a carried binoculars device satisfies `HeldItems`' binoculars check (R4-3) · the frame-ingest ROUTINE extracted from `PossessionSystem` (unit or device target, R3-2) · `DeviceInfo` (recorded; the device marker, R5-8) + **`DeviceTickSystem`** (every frame, `Simulation` after `BrainTickSystem`: start / restart the device behaviour in its pre-pass, ingest the device frames, tick on sim time; off under `ReplayState`) with `BrainTickSystem` excluding devices and ONE extracted `BrainPhaseRunner` without `Prepare` (D-72, R6-2, R6-3, R6-6) · the device's behaviour assigned at creation, no paused ingress (R5-6) · `PossessedBy` `Mode = Operated` written on an operator change (epoch bump, clean input, no brain swap); `Release` / `ReleaseOtherFps` mode-aware; the readers classified — `PossessionSystem`, `EntityOrders`, `DriveHandOver`, `StationClaims` first (D-73, R6-1, R6-7) · the station's BODY authorises (R5-3) · the unit-query classification (`Without<DeviceInfo>`, R5-5) · every slot whose type carries binoculars issued a binoculars device; CE-1219's rails in the gates (R5-14) · the control frame per operated entity (`Target`, `Axes4`, `PressSeq16`, `Orientation`, `Position`, `BodyOffset`, `ViewedDevice` replacing `Binoculars`, R3-5) · `DevicePose` + `DevicePoses.World` · `LaserPointing` (with `Power`, D-74) / `LaserSpot` (each point with its `Entity`; `Preview` in pause; off under `ReplayState`, R5-9 / R5-10) + `LaserSpotSystem` (the spot only) · `DevicePanel` · the two device folders (params, state, behaviour, HUD projector) · the checks grammar (§5a: possess, control, pause, the `field` cue's `memory`, the `hud` cue on the published batch, `atPausedFrame` on `expect` AND `do` rows) — ui: the HUD mockup FIRST (R-4143) · `Screen` primitives in the 3-D card pass · views bound to sources + `HudScope { Source, Count }` (protected; opened / closed by `BeginScope` / `EndScope` on the `Fdp.Diagnostics.Contracts` buffer, an empty scope dropped, R5-7 / R6-5 / R6-9; projectors keyed per device type + `BehaviorState`; the HUD layer never refused at emit, R4-5) — drawn ONLY by a view bound to its source, every other reader skips the run (one helper, R5-4) — filtered once in `DebugGizmoLayer.FrameFor`, in every meta skip list (R3-4) · the HUD family exempt from the viewer's mask, the budget and the held picture (R3-13) · the renderer-filter rail (two views, one buffer) · the keymap device scope + the gamepad adapter · the station's binocular branch removed (its overlay → the binoculars' HUD projector) | the EDITOR configuration (D-9′) |
| **SD-S2** the gamepad + the drone operator station | the gamepad adapter; the drone ground-station device (battery, signal, link from the drone's simulation) | editor |
| **SD-S3** the pilot station device + a digital target message | the pilot device's HUD; a structured target message between two devices | editor |
| **SD-S4** the operator panel of a manned weapon system | a device that drives a weapon `Station` it is mounted beside (the walk recurses into a manned weapon's stations, R5-12) (optics, zoom, sensor modes, the procedure); what the weapon does stays the weapons design's | editor |
| **SD-S5b** linked devices + trackers (§3r, §3u) | stacking by mounting a device on a device (D-61), a stationary device manned with USE (D-60), trackers as frame inputs, the continuous `BodyOffset` (`Lean` stays, §3t), `DeviceMessageEvent` (with `Seq`, R3-10) + `DeviceLinks` | editor |
| **SD-S5** the replica panel + run-time issue | the replica adapter as a node extension (one generic protocol) · a device issued, dropped and picked up at run time (the existing Take / Drop verbs, D-46 / D-62) · a device drawn where it lies (D-64, R5-1) · per-station node features | editor |
| **SD-S6** the visible beam | the beam and spot drawn by `LaserLayer3D` (D-32, R5-9), the ONE visibility rule (eye · night · thermal) for the map, the IG and the AI's perception; an AI vehicle's designator (`StartWith`) pointed by its AI | editor |
| **SD-S8** the weapon sight and the cockpit as view sources (§3v) | the source model for non-device sources (D-66), the aimed-front-most switch (D-68), weapon-sight and cockpit HUD projectors running on the STATION only (a station-only constructor service — the registrar skips them on a brain, R3-6 / R4-4) and gated by the `hud.*` features in the view filter (R3-7), `FighterHud` folded in (D-69), a launcher's sight unit as a mounted device (D-67) | editor |
| **SD-C** the cluster tier | the timed round trip measured FIRST (D-9′); late join; the gizmo subscriber as the ONE receiver on player nodes, a batch per producer, a pooled payload, a 16-bit producer id (R2-9; the ingress translator retired, R3-15; the Stride IG's gizmo rails re-run — it uses the subscriber, R4-6); `field`/`memory` rows judged on the device's brain node; `DevicePanel` / `DevicePose` descriptors and the interaction payload's growth; the gateway's wire carries the space and the meta primitives (D-5); `dv-two-stations` (R3-8); the nightly cluster run of every slice's scenarios | the nightly cluster run |

## 5a. ⭐ The feature-test scenarios — the proof the concept works (R-4277)

⭐ Each scenario's `description` says **What** happens and how to **Judge** it, and `checks.json` states the same as `expect` rows. ⛔ Today the
grammar cannot drive a trainee (*"Possession is proven over HTTP, not here"* — `scenarios/showcases/player-station/checks.json`) nor read a device or a
HUD ⇒ SD-S1 EXTENDS IT (DESIGN_Scenario_Regression §3, *"a cue the grammar cannot say ⇒ extend the grammar"*):

| grammar extension | shape | what it does |
|---|---|---|
| `do: possess` | `{"at", "possess": {"who": "<unit>", "station": 1}}` | puts the scripted trainee at a station, as the HTTP possess does |
| `do: control` | `{"at", "control": {"station": 1, "press": "<button>" \| "axis": {"<name>": v}, "aim": "<unit or point>", "for": s}}` | writes the station's control frame — the device section through the SAME path an adapter fills (a scripted panel) |
| `do: pause` | `{"at", "pause": {"frames": n}}` | holds sim time for n frames while the run keeps stepping |
| `atPausedFrame` on a `do` row | `{"atPausedFrame": n, "control": …}` | applies the action on the n-th paused frame — the verifier counts paused frames, because `ApplyDue` sees only relative SIM time (`ScenarioVerification.cs:1330`, R3-9) |
| the `field` cue's `memory` | `{"on": "field", "who": "<device>", "memory": "RangefinderState", "field": "LastRange", "op", "value"}` | ⭐ the EXISTING `field` cue (`ScenarioVerification.cs:221`) reads a field of the entity's `[UnitMemory]` struct by name (`UnitMemory.GetInView`) — no separate `device` cue (R3-9) |
| cue `hud` | `{"on": "hud", "source": "<device or unit>", "text": ["contains", "452"]}` / `"count"` | judges the frame's PUBLISHED batch (editor: the local buffer) filtered as a view bound to `source` filters it — the run the view would draw (R3-9) |
| `atPausedFrame` | on an `expect` row | judges the row at the n-th paused frame (frames are wall-clock stamped — D-6) |

⭐ The cue rows below written `device <field>` mean the `field` cue with `memory` above.

| scenario (slice) | What | expect rows (state, never a time) |
|---|---|---|
| `dv-menu-and-modes` (S1, laser-free) | a scripted trainee powers the device on, steps its modes and its menu | `Mode` / `Menu` (the `field` cue's `memory`) follow each press · the `hud` shows each mode's layout · a second, untargeted device's state does not change (R3-9) |
| `dv-range-targets` (S1) | a scripted trainee possesses an observer holding the rangefinder, aims at three named markers at 200 / 450 / 900 m and presses RANGE at each | `device range` within the device's accuracy of each marker's distance · `hud` shows each range · the device's `LaserSpot.Entity` is the marker |
| `dv-vehicle-station` (S1) | the trainee sits in a vehicle's commander seat; the vehicle type pre-mounts the rangefinder in a `Station` operated by that seat | the device is in the Station (its `OperatedBy` = the trainee's seat) · ranging works as above · the trainee's seat holds HIM, not the device |
| `dv-switch-devices` (S1) | two devices at one seat (the binoculars and the rangefinder); the trainee re-binds his view | the `hud` for the view's source shows the second device's run after the re-bind, the first's before · a press reaches only the device its frame targets · the unit's frame names the bound binoculars ⇒ the held item is raised (R3-5) |
| `dv-paused-operation` (S1) | `do: pause` 120 frames; `do` rows `atPausedFrame` 10 / 40 step the menu and range a marker | `atPausedFrame` rows: the device's `mode` / `menu` change while sim time is unchanged · the range is measured · ⛔ `never`: any unit moves, any shot, any order taken during the pause |
| `dv-replay-hud` (S1) | the paused run above, recorded FULL, then replayed (the H5 review check), judged on the WALL-CLOCK axis (R2-14) | the `hud` row at a paused frame gives the same text in replay as live |
| `dv-two-stations` (**SD-C**, R3-8) | two trainees on ONE node (Q114: the second is a gateway seat), two stations, each with a rangefinder | each station's view shows only ITS device's run — needs the gateway's wire (D-5), so it is judged in the cluster run; SD-S1 keeps the renderer-filter rail |
| `dv-drone-operator` (S2) | the trainee flies the drone out and back with the gamepad section | `device battery` / `signal` equal the drone's simulation · the link lost ⇒ the lamp |
| `dv-target-message` (S3) | trainee A sends a target message; the pilot station shows it | the pilot device's `hud` contains the message · its map point is A's spot |
| `dv-operator-panel` (S4) | the trainee runs the panel's procedure | the weapon system reaches its ready state (its own component) |
| `dv-issue-drop-pick` (S5) | a device issued at run time, dropped, picked up by another trainee | it lies in the world after the drop · it is in the other's carry station after · his `hud` shows it |
| `dv-beam-visible` (S6) | a spot on a named target, seen by an observer with night vision and by one without | the spot is on the target · the night-vision observer's perception reports it, the other's does not |
| `dv-ai-designator` (S6) | an AI vehicle with a pre-mounted designator is ordered to designate a target | its `LaserSpot.Entity` is the target · in pause its pointing does not change |

⭐ Rails (not scenarios) for what a scenario cannot see: the adapters (a loopback replica adapter), 0 B per steady frame for the projector and the
device tick (R-2084), the parallel checks on the device tick (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`), and a frame rail of each HUD against its
mockup (R-4138 — the ui lane draws the mockup first).

## ⛔ HISTORY — rev 1's diagrams and slices (superseded by rev 4, `2026-11-27`)

### rev 1 — the diagrams

#### 2a. The module view — who runs what

```mermaid
graph TD
  subgraph SIM["every node — the simulation"]
    DEV["device ENTITY — NEW<br/>DeviceInfo · DeviceStateBlock (tiered) · Carried in a holder's station, or lying with its own position"]
    EFF["the device's world effects — through existing seams<br/>(an order, a report, a designation, a weapon's control)"]
  end
  subgraph PLAYER["the node that operates the holder (player node)"]
    RT["DeviceRuntime — NEW<br/>one IDeviceLogic per device type · writes the state block · raises effects"]
    IO["DeviceIo — NEW: the generic channels<br/>buttons · axes · lamps · displays"]
    VIEW["DeviceView — NEW<br/>owns the camera while active (FOV steps, sensor mode, reticle) · HUD from a data model"]
    KM["adapter: keyboard / mouse — via the keymap's device scope"]
    JOY["adapter: joystick / gamepad — NEW input backend"]
    STN["PossessionStation (existing) — the Embodied hat, device sub-mode"]
  end
  EXT["adapter: physical replica — a driver behind a NODE EXTENSION, one generic device protocol"]
  KM --> IO
  JOY --> IO
  EXT --> IO
  IO --> RT
  RT --> IO
  RT --> DEV
  RT --> EFF
  RT --> VIEW
  VIEW --> STN
  DEV -->|"replicated + recorded"| SIM
```

*What the picture shows that prose hid: the device logic never sees a keyboard, a joystick or a replica — only the generic channels; the recorder
never sees the logic — only the state block; and the device itself is an ordinary entity, so carrying, dropping, picking up and late join are the
existing machinery.*

#### 2b. The classes

```mermaid
classDiagram
  class DeviceInfo { <<NEW, unmanaged, recorded>> DeviceType (TKB) · Power · ActiveFor (station) }
  class DeviceStateBlock256 { <<NEW, unmanaged, recorded>> header (type, layout version) · fixed byte Memory[...] }
  class DeviceStateBlock1024 { <<NEW, tier>> }
  class IDeviceLogic { <<NEW interface, one per device type>> Describe() → channels · Step(in DeviceIo, ref state, context) · View(ref state) → DeviceHudModel }
  class DeviceRuntime { <<NEW>> finds the holder's active device · runs its logic off the hot path budget · writes the block through the holder's node }
  class DeviceIo { <<NEW>> Buttons · Axes · Lamps · Displays (text grid / glyphs) — the ONE generic model }
  class IDeviceAdapter { <<NEW interface>> Read(ref DeviceIo inputs) · Write(in DeviceIo outputs) }
  class KeyboardMouseAdapter { <<NEW>> }
  class JoystickAdapter { <<NEW>> }
  class ReplicaAdapter { <<NEW, in a node extension>> one generic protocol }
  class DeviceView { <<NEW>> camera rules · DeviceHudModel → drawn by the station }
  class Embarkation { <<existing>> a person's stations: Hands, Back, … }
  class PossessionStation { <<existing>> camera owner · HUD layer · Embodied hat }
  class BlueprintBlackboard1024 { <<existing precedent>> fixed memory, layout owned by its user }
  IDeviceLogic <|.. BinocularsLrfLogic
  IDeviceAdapter <|.. KeyboardMouseAdapter
  IDeviceAdapter <|.. JoystickAdapter
  IDeviceAdapter <|.. ReplicaAdapter
  DeviceRuntime --> IDeviceLogic
  DeviceRuntime --> DeviceIo
  IDeviceAdapter --> DeviceIo
  DeviceRuntime ..> DeviceStateBlock256
  DeviceRuntime ..> DeviceInfo
  DeviceView ..> IDeviceLogic
  PossessionStation --> DeviceView
  DeviceInfo ..> Embarkation : carried in
  DeviceStateBlock256 ..> BlueprintBlackboard1024 : same pattern
```

*What the picture shows that prose hid: one interface per axis of change — a new DEVICE TYPE is one `IDeviceLogic`; a new PANEL is one
`IDeviceAdapter`; neither touches the other or the recorder.*

#### 2c. The sequence — a button on a replica changes a display and the camera

```mermaid
sequenceDiagram
  participant P as physical replica (or keyboard / joystick)
  participant A as its adapter
  participant R as DeviceRuntime (player node)
  participant L as IDeviceLogic (the device type)
  participant S as device entity (state block)
  participant V as DeviceView (station)
  P->>A: button 3 pressed
  A->>R: DeviceIo inputs (button 3 down)
  R->>L: Step(inputs, ref state)
  L-->>R: new state · outputs (display lines, lamp 2 on) · effects (e.g. "measure range")
  R->>S: write the state block (replicated, recorded)
  R->>A: DeviceIo outputs
  A->>P: display text, lamp 2 on
  R->>V: the HUD model + camera rules (zoom step 2, thermal)
  Note over S: replay restores the block, the view redraws the device's display as it was
```


### rev 1 — §5. Slices — each with its feature-test scenario (R-4277)

| slice | builds | scenario · what its objectives judge |
|---|---|---|
| **SD-S1** the framework + binoculars / laser rangefinder | SD-1…SD-9, SD-11, SD-12: the device entity, the state block, `DeviceIo`, the runtime, the view, the keyboard / mouse adapter, a LOOPBACK replica adapter for tests, the binoculars and a rangefinder device; devices pre-attached in the scenario | `dv-observe-and-range`: a trainee (driven over HTTP in the test) switches to the rangefinder and measures named targets — objectives: each target's measured range within the device's accuracy; the device's display shows it; a dropped device lies in the world and another trainee picks it up; replay shows the same display |
| **SD-S2** joystick / gamepad + the drone ground station | the joystick adapter; the drone operator device: the operator's body stays on the ground, a control link to the drone, HUD with battery / signal / link state from the drone's simulation | `dv-drone-operator`: the trainee flies the drone to a point and back; objectives: the HUD's battery and signal match the simulation; losing the link is shown |
| **SD-S3** the pilot station device + digital target hand-off | the pilot device: flight HUD, a structured target message (9-line) received digitally from another trainee's device and shown on the pilot's display and map | `dv-target-handoff`: one trainee sends a target message from his device, the pilot station shows it and the point on its map |
| **SD-S4** the weapon aiming unit | a device that controls a manned weapon system (optics, zoom, sensor modes, the operating procedure) — its weapon effects stay with the weapon systems design | `dv-aiming-unit`: the trainee runs the procedure and the weapon system reaches its ready state |
| **SD-S5** per-station features + run-time issue | SD-10; creating and attaching devices at run time | — |

### rev 1 — §6. Rules this respects

- **R-4212 parallel**: one writer per block (the holder's operating node); effects through commands / existing seams.
- **Recorded components unmanaged**: the block and `DeviceInfo` are fixed-size.
- **Hot path**: the runtime steps only the ACTIVE device of each operated holder; adapters fill reused buffers (0 B per steady frame, a rail).
- **R-4295**: the wire carries its own device types; translators convert.
- **R-4277**: every slice ships its scenario with expect rows.
