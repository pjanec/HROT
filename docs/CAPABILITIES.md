<!--STATUS
state: LIVE
updated: 2027-01-01 (coordinator: §12e the nice-city showcases, the doors on every vehicle, the player's door, several incidents / the city director in the making; §1f development by a team of AI agents and debugging from recordings) · 2026-12-29 (coordinator: §12e Living City — the emergency services at an incident, S3–S5) · 2026-12-29 (backend: §12e Living City S0 + S1, the lc-* scenarios) · 2026-12-28 (coordinator: §1c fire and firefighting; §2a large coarse terrains with high-resolution insets, sizes dropped; §2e jet skis and the tropical islands) · 2026-12-22 (coordinator: §2e sea, rivers and the shore; moving buildings — riding and fighting aboard; §10 airfields; drone rows) · 2026-12-20 (coordinator: §2c the modern front and §2d underground added, with a full scenario run; §10 drone fire discipline) · 2026-12-12 (backend: §12b the way in — the login page lists the dev accounts, File ▸ Training management…, the demo trainees, CE-3566) · 2026-12-07 (unreal-ig: §1e the SimNetGateway — connecting an image generator, DIS, HLA; filming a recording through the IG) · 2026-12-03 (coordinator: §12b training management and self-training, §12c marksmanship, §12a weapon sights / cockpits / the RWS look — marks from a coordinator run of 89 scenarios, 86 pass, `artifacts/scenario-regression/20261203-080009`) · 2026-11-30 (coordinator: §1d automated testing and bug replication — simulated user input, ui scenario rows, test input through the presentation world, the input flight recorder) · 2026-11-28 (coordinator: §12a simulated devices extended — the drone station, the designator, links and stacking, the virtual panel, the gamepad, the beam on the map; how to use a device in the editor) · 2026-11-28 (coordinator: §12a simulated devices — SD-S1's six scenarios) · 2026-11-26 (coordinator: the bridge-laying engineer is built — the not-built row corrected) · 2026-11-24 (coordinator: §7 the LLM commander — the decision contract, the duel) · 2026-11-22 (behaviors: §5 perception checked against the truth — the pe-* suite) · 2026-11-22 (coordinator: §1b external presentation clients — the linked client, client-server multiplayer through the editor) · 2026-11-19 (coordinator: §1b sensor views + the AI thermal sensor on °C; §12a flame weapons; §9 rotors and smoke dischargers; §3 the civilian mood seen everywhere; §6 the corridor street fight; §9b the engineers answer; §16 the dragon) · 2026-11-18 (coordinator: §1b data for external renderers — thermal drivers, vehicle appearance, the shared look library; §8 glass windows and removing a baked building; §9 vehicle damage / hatches / lights; §16 fixed today and in progress) · 2026-11-17 (backend: §16 bows, birds, the rabbit hunt, the warrior built; outfit data built) · 2026-11-17 (behaviors: a civilian stops on the signal; §3a / §9 firing seats engage on their own) · 2026-11-17 (coordinator: §7 NATO symbols on every unit, §9b the back-out, §13 the status table, §14.2 symbols, §15 merged, §16 being built now) · 2026-11-17 (§9 the vehicle checkpoint and ramming) · 2026-11-16 (§3a animals, §7 the battalion assault, §9 motorcycles, §10 realistic FPV / radar SAM / anti-drone fire, §9b minefields 🚧, §15 the stochastic unit 🧪, §14.7 the terrain editor; §13 refreshed) · 2026-11-15 (§2b dynamic terrain — built, the remainders marked 📐) · 2026-11-14 (§2b dynamic terrain — designed and planned, the 📐 mark; §2a's tree felling and §13 point there) · 2026-11-10 (§2a terrains from real places and at large scale; §1a, §9, §13 and §14.7 — the week's new features, from the tracker and the status files) · 2026-11-06 (§14 authoring, live control and review — what a user can change and when, per mode; from the editing-UX inventory) · 2026-10-30 (§1a running, reviewing and filming — run modes, DAR / AAR, the branch, the timeline index, the film director, scenarios as tests; §1's recorder and filming bullets point there) · 2026-10-21 (first version — coordinator; built from OVERVIEW_Rules_And_Demos.md, the scenario descriptions and a code sweep)
current-answer: the whole file — WHAT THE ENGINE CAN DO, by chapter, each with the ONE scenario that shows it best
stale-below: none
known-rot: marks not dated otherwise come from a 2026-10-21 snapshot of the live checks; the marks of `ts-fire-discipline`, `ts-house-defenders`, `ia-area-defend`, `rf-pinned-in-open`, `rf-wall-hugger`, `bc-room-clear`, `uc-urban-battle` and `pc-corridor-fight` were re-run 2026-12-07; the owning design's demo table wins
related-designs:
  - FUN_PACK.md — OWNS the off-duty scenarios (dragon, western, archery, hunting), split out of this file 2026-12-07
  - OVERVIEW_Rules_And_Demos.md — OWNS the rule-level index (every rule id → code → design §); this file is the reader's summary above it
  - OVERVIEW_Behaviour_Building_Blocks.md — OWNS the AI machinery (decision slots, sensors, EQS, library, groups, vehicles)
  - PLAN_Feature_Films.md — OWNS the clip list that films each chapter
  - DESIGN_Film_Production.md — OWNS the film process behind §1a's director bullets
  - DESIGN_Replay_Time_Axis_And_Review.md — OWNS the reviews (DAR, AAR) and the sim time axis behind §1a
  - blueprints/Architect_Question_108_Run_Mode_Picker.md — OWNS the run modes and the armed mode (§1a)
  - UX/DESIGN_Editing_UX.md — OWNS the editing UX (inventory behind §14, the target design, the Details-tab review)
  - PLAN_Dynamic_Terrain.md — OWNS §2b's programme: the tasks (CE-4596…CE-4604), their order and gates; the designs DESIGN_Ground_Patches_And_Road_Blockage.md and DESIGN_Vehicle_Breaching.md
  - DESIGN_Simulated_User_Input.md — OWNS §1d: simulated user input, the ui scenario rows, the input flight recorder
  - USAGES.md — OWNS what PEOPLE use the engine for and what it saves them (demo films, QA bug illustration, reviews, scenarios as tests …)
  - TECHNICAL_OVERVIEW.md — OWNS the engine architecture (ECS, cluster, replication, replay, tools); ../README.md is the product page
-->

# What HROT can do

> ⭐ **The complete set is [CAPABILITY_CATALOGUE.md](CAPABILITY_CATALOGUE.md)** — 77 features, 611 capabilities and every one of the 777 scenarios that prove them, derived from the scenarios themselves (`2026-12-25`, R-4442; `scripts/capability-catalogue.py --check`). This file is the readable selection and may lag it.

A short tour of the simulation's capabilities, one chapter per area. Each bullet is one capability; **▶** names the scenario that shows
it best (`scenarios/<category>/<name>/scenario.json` — showcases, demos by area, tests; a plain name finds it, R-4185). Every scenario carries a `description` saying what happens and how to judge it, and most have
a live check: `python3 scripts/utility-demo-check.py --launch <name>`.

- **Marks:** ✅ the live check passes · ⚠ shown, but its demo or a part of it is still pending · ⏸ parked, varies run to run · ⏳ not built · 🚧 **being built now** on a lane (the design is ruled and dispatched) · 🧪 **experimental** — built on a separate branch, not part of the product until the user takes it in · 📐 **designed and planned** — the
  design is ruled and its tasks are filed, the build has not started (it will come soon).
- **Off duty:** the dragon, the western war party, archery contests and hunting are in [the Fun Pack](FUN_PACK.md).
- **Deeper:** the rules behind each bullet, with code and design links, are in [OVERVIEW_Rules_And_Demos.md](OVERVIEW_Rules_And_Demos.md).
  The machinery is in [OVERVIEW_Behaviour_Building_Blocks.md](OVERVIEW_Behaviour_Building_Blocks.md). The engine architecture is in the
  [Technical overview](TECHNICAL_OVERVIEW.md).
- **Films:** [PLAN_Feature_Films.md](PLAN_Feature_Films.md) lists the clips that show each chapter.

## 1. The engine — in one screen *(depth: [Technical overview](TECHNICAL_OVERVIEW.md))*

- **ECS core (FDP):** zero-allocation entities and components, a double-buffered event bus, phases, a module host. (Technical overview §2)
- **A distributed cluster:** separate processes for the simulation host, the AI (CGF), the 2-D map, the instructor station,
  traffic, the editor and replay. They can run as one process (`--mode all`) or across machines. (Technical overview §3, §9)
- **Brain and muscle are split:** the AI decides (intent), the simulation acts and reports back (status).
- **Replication** over CycloneDDS with per-component translators, ownership transfer and dead reckoning, so every node sees the same
  world. (Technical overview §6)
- **Time control:** play, pause, step one frame, change the timescale. All nodes stay in step. (Technical overview §10)
- **AI authoring three ways:** behaviour trees, state machines (HSM) and blueprint visual scripts, with utility decisions and an
  environment query system (EQS). (Technical overview §4, §5)
- **Flight recorder and Replay Browser:** record a run, then load, seek and step through it. (Technical overview §8) — what it is used for: §1a
- **Tools:** the scenario editor (author, run, step and save in one process); missions and the order of battle (ORBAT) in panels; HTTP
  diagnostics and an MCP server so an AI agent can drive the engine; **filming** — the film director, §1a
  ([RUNBOOK_Filming.md](RUNBOOK_Filming.md)).

## 1a. Running, reviewing and filming *(added `2026-10-30`; what people do with these: [USAGES.md](USAGES.md))*

- **Run modes, one armed mode for the whole cluster:** Preview (a dry run, nothing kept), Live (recorded), and the reviews AAR and DAR. The
  armed mode shows on every host the same. ([AQ108](blueprints/Architect_Question_108_Run_Mode_Picker.md)) ✅
- **Every Live run is recorded** (a setting, on by default), and the recording keeps its own copy of the scenario, so it opens years later
  as it ran. (CE-4090, CE-4091) ✅ — every shot and hit is in it (the gap CE-4118 was fixed `2026-10-30`)
- **Review during the run (DAR):** pause a live exercise, go back to show what happened, and resume live where it paused — one continuous
  recording. ([Replay Time Axis](DESIGN_Replay_Time_Axis_And_Review.md); CE-4104) ✅
- **Review after the run (AAR) and branch from any moment:** a new exercise starts live from the chosen moment; the original recording
  stays untouched. (CE-4104) ✅
- **Edits are never lost by accident:** one guarded way in and out of a scenario asks before a step that would lose edits, checking every
  node of the cluster. (CE-4093, CE-4101) ✅ · A start screen: nothing runs before a scenario is opened. (CE-4096) ✅
- **Every node sees the same cluster facts** — state, armed mode, readiness — and controls wait until the cluster is ready.
  ([DESIGN_Cluster_View](DESIGN_Cluster_View.md), CE-1436) ✅
- **The timeline index of a run:** every shot, hit, blast, spawn, death, behaviour change, order, report and decision, plus every unit's
  position, each with its sim time — a zoomable event timeline, seek to the next event, live or recorded.
  ([Director Timeline §9](DESIGN_Director_Timeline_Editor.md)) ✅
- **The film director**, the same in the editor and the Replay Browser: takes and reels; camera keys tied to events; speed ramps, skips and
  instant replays; subtitles, on-screen graphics and the map view per moment; a drafter that proposes a shot sequence for an event; stills
  and contact sheets; MP4 with sound rendered from a recording; promote a take back to its scenario.
  ([Film Production](DESIGN_Film_Production.md), [PLAN_Feature_Films §1c](PLAN_Feature_Films.md)) (first clip from a Live recording pending)
  `2026-10-30`; gaps CE-4117, CE-4119
  ✅ *(2026-11-22, CE-11035)* the director's dip to black and its subtitle also reach a live client on the suggested camera (`Fade`, the caption's serial / position /
  alpha, the text on `FilmCaption`; [Look Rules §3.4](designs/vehicle-appearance/DESIGN_Look_Rules_For_Renderers.md)) — and on DPS `View` too (gateway DD-022 P-8, T-067)
- **Scenarios are tests:** each scenario carries machine-checkable conditions; a verify run checks them and records the run; a night run
  covers all of them. ([DESIGN_Scenario_Regression](DESIGN_Scenario_Regression.md)) ✅ · Their documentation as stills per check ⏳ (the take
  builder is built, the rendering is not wired)
- **Players:** a player in an image generator takes over a unit; the server and two players play one scenario. ✅ (CE-4080: every use case live
  `2026-11-05`, the defect it found fixed, CE-3367)
- *(added `2026-11-10`)* **The run mode switches at once** from one indicator button, which shows the mode the cluster IS in; the one **Save**
  button shows what Ctrl+S will do in that mode. ([AQ108 §0.A](blueprints/Architect_Question_108_Run_Mode_Picker.md); CE-3405…CE-3412) ✅
- **Run to …** a chosen sim time from Edit or Preview (CE-4316) ✅ · **Review** beside ▶ in Live (CE-4321) ✅ · **End** always works for an
  instructor or author (CE-4322) ✅ · **autosave** every 2 minutes while editing (CE-4099) ✅ · the start screen lists **recent** scenarios (CE-3414) ✅
- **Players are briefed** before a Live run and see a **summary** at its end. (CE-3416, CE-3418) ✅
- **Recordings collected and archived:** a finished exercise's recordings are gathered from every node into an archive, imported back, or
  deleted from it; one transfer at a time and never during a Live run. ([Recording Storage](DESIGN_Recording_Storage.md), CE-4330) 🟡 AAR
  placement on a different cluster: placed by node name then kind (built), the AAR's Start / Cancel question and the greyed *Go Live* when a
  file plays on another node's id wait for ui (CE-4331)
- **The merged review:** every station's recording opens as ONE world that plays; per unit, what its owner and each other station held
  (*By node*), a *Replica differs* lane, search across all stations, a per-station time offset. ([Review perspective §6](UX/DESIGN_Review_Perspective.md);
  CE-4354) ✅
- **Bookmarks and notes** on a run's timeline, kept beside the recording; the Replay Browser shows them. ([Bookmarks and notes](UX/DESIGN_Bookmarks_And_Notes.md);
  CE-4325, CE-1467) ✅

## 1b. Data for external renderers and thermal imagers *(added `2026-11-18`)*

Everything an outside image generator (a game engine, a physics-based thermal renderer, a DIS gateway) needs is SIMULATION STATE — recorded,
replicated to every node, renderer-agnostic — and HROT's own map reads the same state.

- ✅ *(2026-11-22)* **External presentation clients — the linked client** (CE-11018, CE-11026): an outside renderer (a game engine such as
  Unreal) joins a HROT node through the SimNetGateway node extension (§1e) and presents the simulation. Every load waits for it; the director's clips,
  prepared on HROT's own 3-D map, are rendered by the client instead — its pictures and its sound — when one is linked
  ([DESIGN_Linked_Client_Director](designs/IG/DESIGN_Linked_Client_Director.md)).
- ✅ *(2026-11-22)* **Client-server multiplayer through the editor** (CE-11027, [Q114](blueprints/Architect_Question_114_Seats_On_One_Node.md),
  R-11010 / R-11011): the editor works as the all-in-one, networkless SERVER — simulation, AI and HROT's own deploy server in one process —
  and SEVERAL external presentation clients connect to it through the gateway, each trainee a seat of his own (the gateway's `dps.seats`, each seat its own DDS partition, the world written once — [DD-023](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-023-Dps-Multiple-Players.md)): he joins,
  picks a side and a unit, deploys through HROT's deploy flow, possesses it and leaves, his seat freed. Note: this is different from HROT's own
  Player: a HROT Player is a PEER NODE of the cluster (a DDS participant with its own ECS world); a linked client is a thin presentation
  client of one server node ([Player Join §12](DESIGN_Player_Join.md)).

- ✅ **Thermal drivers, never temperatures** — every node and an outside thermal imager compute an entity's heat from states and the time they
  began: the engine or body (off · idle · running; standing · moving, and since when), each weapon's last burst, fire as spots on a vehicle, a
  building or a terrain cell (fire burns health; damage starts fire), the time of death, the weather's "since", a thermal class per terrain
  material, IR-blocking smoke, and the warm patch a vehicle leaves where it idled. Our AI's thermal sensor reads the same calculation.
  ▶ ✅ `th-idling-tank` (an idling crewed tank seen at night, a parked empty one not) · ✅ `th-burning-wreck` (a late-joining node sees the wreck
  burning) · `th-vehicle-left-warm-spot` ([DESIGN_Thermal_Drivers](designs/thermal/DESIGN_Thermal_Drivers.md), CE-4646, CE-4657…CE-4664)
- ✅ **Vehicle appearance** — partial damage per part (hull, turret, gun, each track, engine; aircraft parts) as Intact · Damaged · Destroyed ·
  Burning, the kill kind (knocked out · burnt out · catastrophic), hatches / doors / ramps that open when the squad dismounts and a crewman with
  his head out, and lights under a light discipline (normal · convoy · blackout) with darkness and engine state.
  ▶ ✅ `va-tank-kill-kinds` · ✅ `uc-convoy-hit` (the APC's ramp) · ✅ `va-lights-night` ([DESIGN_Vehicle_Appearance_State](designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md), CE-4670)
- ✅ **One look library for every renderer** (`Hrot.Look`, no presentation dependency) — which effect a shot, a burst or an impact makes, how a
  person is dressed, how a vehicle looks; our map and any gateway call the same functions, so every renderer shows the same picture
  ([§7 of the same design](designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md), CE-4671)
- ✅ **The DIS mapping is written down** for a gateway — damage, fire, engine, lifeform health ([NED_DDS_Protocol](reference/NED_DDS_Protocol.md))
- ✅ *(2026-11-19)* **Rotors, engines, smoke dischargers, the full DIS mapping** — rotor and engine speed derived from the engine state; a tank's
  smoke dischargers fire a fan of screening grenades (smoke that blocks sight and infrared); the gateway table now covers lights, hatches, the kill
  kind and the effect → DIS detonation-result codes; our map draws the hatches and lights (CE-4670)
- ✅ *(2026-11-19)* **Night vision and a thermal view in our own map** — `F4` cycles normal · night vision · thermal: night vision on the moon and
  light sources (a cigarette's ember shows), a thermal picture solved from the same thermal drivers (warm engines, the patch a tank left, roads as
  asphalt), the observer's outlines. ▶ ✅ `sv-night-and-heat` · ✅ `th-vehicle-left-warm-spot` (CE-1984, CE-1985, CE-1989)
- ✅ *(2026-11-19)* **The AI thermal sensor sees by temperature contrast** (°C against its background, not an abstract heat number) — same
  results at 1, 4 and 8 threads (CE-1987, R-1058)
- ✅ **A vehicle pops smoke when a missile is launched at it** ▶ ✅ `va-pop-smoke` (re-run `2026-12-07`)

## 1c. Flame weapons, fire and firefighting *(added `2026-11-19` — [DESIGN_Flame_Weapons](designs/weapons/DESIGN_Flame_Weapons.md), CE-4635, CE-4637; firefighting `2026-12-28` — [DESIGN_Water_Jets_And_Firefighting](designs/weapons/DESIGN_Water_Jets_And_Firefighting.md))*

- ✅ **The flamethrower** — a man-portable or vehicle-mounted jet: one ignition rule sets men, soft vehicles, roofs and grass alight; burning
  hurts in steps; the flame is heard as one roar; the jet is thrown into a bunker or a room. ▶ ✅ `fl-flamethrower-cone` · ✅ `fl-clear-the-bunker`
- ✅ **Rules of engagement hold it** — allowed for military forces by default, off in a police / civil scenario, never fired with a neutral in the
  flame. ▶ ✅ `fl-roe-holds`
- ✅ **Napalm** — a strike lays a burning ellipse on the ground that burns out and leaves a scorched mark. ▶ ✅ `fl-napalm-strike` · `fl-napalm-treeline`
- ✅ **Buildings burn** — a timber house catches and burns. ▶ `fl-timber-house`
- ✅ **Any house burns room by room** — its rooms' contents burn through its doors and up its stair; a hose at a door holds the fire on its side
  (CE-3906, R-3135). ▶ `fw-house-burns-room-by-room` · `fw-hose-holds-at-door`
- ✅ **Fire spreads** — through a wood, faster downwind, never over bare ground, lighting the timber houses in its path; a hosed house is kept
  (CE-3903). ▶ `fw-fire-spreads-wood`
- ✅ **Water puts fire out** — a hose or a fire engine's roof monitor throws its water on a ballistic arc to a real reach (CE-3900…CE-3902,
  CE-3904, CE-3915); the stream ends where the arc comes down — into a room through its window, against a solid wall outside — and puts out
  only the room it reaches. ▶ `fw-hose-douses-house` · `fw-fire-engine-monitor` · `fw-hose-through-window` · `fw-hose-at-solid-wall` ·
  `fw-monitor-upstairs-window`
- ✅ **Firefighters** — a firefighter told to put a house out finds a stand his water reaches (never inside the house) and sprays it room by
  room; a fire engine drives up, puts its crew out and plays its monitor; a unit's fire-service request makes the HQ send its free engine
  (behaviors, CE-2614, CE-2615). ▶ `ff-one-fireman` · `ff-crew-puts-out-house` · `ff-callout`

## 1d. Automated testing and bug replication — drive the real UI, record a person's input *(added `2026-11-30` — [DESIGN_Simulated_User_Input](DESIGN_Simulated_User_Input.md), CE-1994…CE-1997, CE-4778; it drives a node that has a UI)*

- ✅ **Simulated user input, with the window hidden.** Over the debug API (`/ui/*`, listed in `/help`), an agent or a test drives the real UI the way a person does: keys and mouse; a device HUD button by its NAME; an ImGui widget by its ID path (`"Properties/Apply"`); a unit's map context-menu item by its label. Every reader (the map, the HUD, ImGui, the shortcuts) reads ONE input frame, so injected input runs alongside a person's, and a route that cannot act says why (*"covered by the Message Log panel"*), never a silent success. ⚠ An injected click on a unit in the 2-D map picks nothing yet (CE-1998).
- ✅ **A UI bug kept as a regression test.** A scenario's `ui` rows (`{"do":"ui","hud":"POWER"}`) run in the windowed verify run (`"windowed": true`), through the hit test, key routing, the device's encoder and the hop into the simulation. **▶ `dv-hud-click`** — it goes red when HUD clicks are lost, the defect (CE-1993) that ~80 green device scenarios had missed.
- ✅ **Scripted trainees enter input where a person does.** The scenario grammar's scripted stations and fake replicas publish through the presentation world and its hop into the simulation, like a real station (CE-4778). Measured: they now catch the lost-click defect (7 of 8 device scenarios red), deterministic at 1, 4 and 8 threads.
- ✅ **An input flight recorder for bug reports.** Every window process keeps the last 2 minutes of the person's and the injected input in memory (no allocation per frame). One request saves it, or a recorded session, as a readable JSON Lines file (with the scenario and window size) to attach to a bug report; another replays it frame by frame into the same input path, refused when the window size differs. ⚠ It reproduces the HANDS, not the outcome: the simulation runs in real time, so the world is reproduced by the run's recording (§1a). A bug whose outcome matters becomes a `ui` scenario. 📐 A *Help ▸ Save input for a bug report* menu item is planned.

## 1e. Connecting an external image generator or simulator — the SimNetGateway *(added `2026-12-07`; the gateway's own repository: [pjanec/SimNetGateway](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md), its [rulings](https://github.com/pjanec/SimNetGateway/blob/main/docs/RULINGS.md) and [designs](https://github.com/pjanec/SimNetGateway/blob/main/docs/design))*

HROT's own maps are engineering and instructor views; trainees see the battle through an outside image generator. The **SimNetGateway** is the
bridge: a HROT **node extension** loaded into any node — the editor (all-in-one), the CGF brain, `--mode all` — that reads the node's world and
speaks three wires. One copy of the translation for every protocol; HROT itself stays protocol-free.

| wire | for | status |
|---|---|---|
| **DPS** — the DDS Player Station | an **image generator** (a game engine such as Unreal; any engine that reads DDS): the world to draw, and the trainee's controls back | ✅ Unreal is the first client — [client guide](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md), the IDL ([DpsTopics.idl](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/idl/DpsTopics.idl)), a minimal reference client in C# |
| **DIS 7** over UDP | DIS simulators and IGs | ✅ entities, appearance, fire and detonation ([DD-006](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-006-Gateway-Hrot-Dis.md), [DD-007](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-007-Hrot-Dis-Pack.md)) |
| **HLA RPR** | HLA federations (an RTI binding is a plugin) | ✅ the same entities through the shared publication ([DD-009](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-009-Hrot-Hla-Side-And-Shared-Publication.md)) |

**How an image generator connects (DPS).** The gateway joins DDS on the configured domain; each node is ONE station on its own DDS partition, with
no handshake — a client that joins late gets the current state (TRANSIENT_LOCAL) and keeps up by dead reckoning. The client renders the terrain
in the simulation's local frame (metres, x east, y north, z up) from HROT's terrain, and follows the contract in the [client guide](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md)
(start there: what to check out, the IDL, the QoS table, the reference client).

- ✅ **The world to draw** — units, people (what the body does, aiming, riding, carried wounded), vehicles' look (damage per part, kill kind,
  hatches, lights, rotors), rounds and effects, building damage, glass, bridges and roadblocks, the scenario's terrain parts, ambient SUMO traffic,
  weather and ambience, unit cards and status — all from HROT's [one look library](designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md),
  so the IG shows what HROT's own map shows (§1b).
- ✅ **Thermal** — HROT's temperature model as data (drivers, coefficients) so the IG computes the same heat as HROT's thermal view
  ([DD-038](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-038-Dps-Thermal-View.md); running gear and exposed skin, R-11023).
- ✅ **Trainees in the IG** — each client is a seat (as many as the gateway's `dps.seats` configures — DD-023): join, pick a side and a unit, deploy, possess, drive, aim and fire,
  work a device's view and HUD ([DD-037](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-037-Dps-Devices-Hud-And-Lasers.md)), leave; every load waits for the linked
  clients to hold the new world. ▶ the editor as server, two Unreal seats live (`2026-11-22`)
- ✅ **Marksmanship on the IG** — target faces, pop-up state, holes as state, body marks, and a seat as an instructor-led trainee station
  ([DD-039](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-039-Dps-Marksmanship-Targets-Holes-And-Trainees.md)); built for the editor, `--mode all` and a CGF + SimHost
  cluster (CE-3519, CE-11088).
- ✅ **The IG films for the director** (§1a) — the director's films and stills are rendered by the linked client instead of HROT's map:
  pictures and sound, frame-exact in lockstep with the simulation ([DD-022](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-022-Dps-Director-Rendering.md),
  [Linked Client Director](designs/IG/DESIGN_Linked_Client_Director.md)). `frames: client | map` chooses per job.
  ✅ *(2026-12-06)* **also from a recording** — a film or stills of the editor's review or replay through Unreal: 765 frames to the take's end,
  stills each with the world at its own moment (CE-11090…CE-11094, gateway T-093; the take `ig-director-check`).

## 1f. Developed by a team of AI agents — features and fixes, almost autonomously, debugged from recordings *(added `2027-01-01`; the how-to: [RUNBOOK_Replay_Analysis_Over_Http](RUNBOOK_Replay_Analysis_Over_Http.md); the rule: CLAUDE.md "Debug from the recording first")*

| | what | proved by |
|---|---|---|
| ✅ | **a team of AI agents builds HROT in parallel**: about ten working lanes, each on its own branch and task, with a coordinating agent that assigns the work, merges every lane every hour, keeps the tracker true and tells each lane what the others are doing — a person watches, decides and corrects | the tracker (4 200+ rows done), `STATUS_Coordinator_Queue.md` |
| ✅ | **new features, almost autonomously**: a person says what they want; the coordinating agent turns it into tracker rows and hands each to a free lane; each lane designs it (inventory of what exists, UML), builds it, proves it with its own scenarios and reports; the coordinator merges and asks the person only the real forks | `2027-01-01`: *"doors on every vehicle, Unreal's boarding animations"* asked at 00:30 ⇒ by morning built across four lanes (the lab's numbers in the type database, the drivers and crews by their doors, the player's door, an APC's rear ramp) and played by Unreal from the wire (CE-13418 / 13419 / 13420 / 13421) |
| ✅ | **every run is its own evidence**: each live run records every component of every unit at every frame; an agent opens the recording over the debug API and asks it *when* (search), *where* (seek) and *why* (the unit's state, brain and journal) — no re-run, no added logging | U-31 · `RUNBOOK_Replay_Analysis_Over_Http.md` |
| ✅ | **from a live look to a fix, almost on its own**: a person watches a showcase through the image generator and says what looks wrong; an agent measures each item from that run's recording and names its cause; the coordinator files a row and hands it to a free lane; the lane fixes it and adds a realism row so the machine catches it next time | `2027-01-01`, `lc-showcase-square`: seven findings seen live ⇒ measured from the recording (the ram car's health 300 → 150 and standing; the medics carrying the civilians' fear) ⇒ rows CE-13434 / 13435 / 13436 / CE-3936 to four lanes within the hour |
| ✅ | **a lane for it**: `windebug`, on the Windows machine beside the image generator, measures problems from recordings and reports them | CE-13437 |
| ✅ | **the machine keeps what was learned**: a fix is proven by a scenario row that fails without it; the row stays in the suite | R-4277, R-3130 |

## 2. The world

- **Terrain with real height:** a height grid, bridges and road heights, a desert with ridges and wadis. ▶ `ua-hill-attack`
- **Navmesh** (Recast) baked per tile and fine enough for doorways, cached on disk. ▶ `tt-nav-los`
- **Buildings with interiors:** storeys, roofs, windows, and doors that open, close, lock, unlock and can be breached. Several templates
  (two- and three-storey houses, an office, a market hall). ▶ `bc-house-clear`
- **demo-city:** a generated city with a SUMO road network; residential, business and commercial quarters; a market square, a 400 m
  battle street and a landing square. ▶ `uc-urban-battle`
- **Weather and time of day:** a scenario start time; global weather plus weather regions that blend into each other; wind, four cloud
  layers, fog, rain; a real sun position from the map's geographic origin. The 3-D map draws the sky, the sun, the clouds and the fog.
  ▶ `ua-weather-regions` (no live check)
- **Ambience layers — the war and the alarms around the scenario, by KIND** ✅ (CE-11034, R-11014, ui; slice 1; the editor picker and HROT's own mixer are slices 2–3, ⏳): an entity carrying `Ambience { Kind, Intensity, Radius, Until }` — a
  short dotted name (`battle.distant`, `alarm.airraid`, `event.drone` …, never a sample), positionless = heard everywhere, with a position = heard within its radius, ending at
  its sim time. A renderer maps the name to its own sound and an unknown child falls back to its parent (`alarm.airraid.preliminary` → `alarm.airraid` → `alarm`). A trigger, a
  behaviour or a director raises, updates (the same kind at the same place is ONE layer) or removes (intensity 0) one with the `SetAmbience` action; a late joiner hears what is
  sounding. Replicated (`dtAmbience`) for the gateway's DPS row. ▶ `ambience-air-raid` (judged by `scripts/scenario-regression.sh ambience-air-raid`).
  📄 [DESIGN_Ambience.md](designs/audio/DESIGN_Ambience.md)
- **Thermal sight sees engines and bodies by their heat** ✅ (CE-4658, CE-1987): a target is seen when its hottest part (an engine, a barrel, a body, a fire) differs enough in °C from the ground behind it — the same surface model the thermal view draws, so a sun-heated parked tank shows against cool grass but not against hot soil, and a man stays visible at dawn and dusk. An idling, crewed tank is seen at night, a parked cold one is not — `th-idling-tank`, `th-man-at-dawn`, `th-hull-in-the-sun`, `th-hull-on-hot-soil`; carried by the thermal observer (TKB 215: 4 K of contrast). 📄 [DESIGN_Thermal_Drivers.md §4e](designs/thermal/DESIGN_Thermal_Drivers.md)
- **Night-vision and thermal views of the 3-D map** ✅ (CE-1984, CE-1985, ui): F4 or View ▸ Sensor View cycles normal → night vision (sun, moon and starlight in lux, tube gain, grain, blooming lamps and fires) → thermal (every surface's °C from its material and the day's sun, sky and weather; engines hot at their end, men warm, fires saturating, the warm patch a vehicle left). A debugging view for an instructor: the °C under the pointer, a hovered unit's temperature and WHY (engine, barrel, fire, its signature against the selected observer's threshold), and corner brackets on every unit the selected observer's thermal sensor is hot enough to see — the AI's own rule. Judged by frame rails (`SensorViewFrameRail`) and its scene `sv-night-and-heat` (every heat and light source made by the simulation at night). 📄 [DESIGN_Sensor_View.md](designs/sensor-view/DESIGN_Sensor_View.md)
- **A destroyed vehicle burns, and its fire burns the men beside it** ✅ (CE-4660): fire is simulation state decided once on the Health owner (`FireState`), the same on every node and for a late joiner; a man inside the fire loses health each second and dies, one 40 m away is untouched; the 3-D flames read it — `th-burning-wreck`. ⏳ incendiary weapons, burning buildings and ground. 📄 [DESIGN_Thermal_Drivers.md §4g](designs/thermal/DESIGN_Thermal_Drivers.md)
- **The AI fires short bursts, and says so** ✅ (CE-11033, R-11012 / R-11013; Weapon Layers §5l): a rifleman fires 2–3 rounds inside 50 m or at a mover, 1–2 otherwise, a suppressing burst of 3–5 at a remembered spot, each round stamped with its burst (`BurstId` / `BurstRounds` / `BurstIndex` on the fire intent and notification); a player's rounds carry none. ▶ ✅ `rifle-bursts` (10 / 10) · ✅ the stamp crosses the brain → muscle and muscle → viewers DDS messages
- **A flamethrower sets men and soft vehicles alight** ✅ (CE-4635 FL-1, R-3111): the man-portable flamethrower (TKB 2022, its fuel 6069) throws no round — the jet is read off the weapon's burst record (`FlameJets`); a man in its cone burns after 0.3 s and burns on while the flame stays on him, a soft vehicle after 1.5 s; a wall or a hull stops it (an opening passes), an armoured hull never burns. ▶ ✅ `fl-flamethrower-cone` (7 / 7, under the parallel checks too) · ✅ napalm (FL-3), buildings (FL-4), the look (ui)
- **A flame tank burns men in a building through its opening, within the rules of engagement** ✅ (CE-3486 FL-2): the M67 (TKB 117) throws its flame INTO a window and lights who is inside on its line, never one behind the wall; no flame is released with a civilian anywhere in it (Protocol III, AW-20's rule run over the flame) nor where the ROE forbids incendiaries (`Roe.Incendiary`, down the chain; a police force's non-lethal cap holds it already). ▶ ✅ `fl-clear-the-bunker` (4 / 4) · ✅ `fl-roe-holds` (9 / 9, each hold beside a control)
- **A napalm strike burns men and leaves the ground burning** ✅ (CE-3487 FL-3): an A-10 with Mk 77 firebombs (TKB 410) lays an 80 × 25 m ellipse of fire along its run — every man inside is set alight at once, the ground burns 300 s (it burns whoever walks into it later) under a smoke cloud, and a burned patch is left; never released with a civilian inside the ellipse. ▶ ✅ `fl-napalm-strike` (7 / 7)
- **A timber house burns, and the men inside it** ✅ (CE-3488 FL-4): a flame jet held 2 s on a timber wall, or a napalm ellipse reaching the house, sets it alight — one fire over its footprint held on the building's damage record, burning its walls' time (600 s), and it burns whoever is inside even where the jet could not reach; brick, concrete and stone never burn. ▶ ✅ `fl-timber-house` (6 / 6, under the parallel checks too)
- **A rotorcraft with a flamethrower attacks on its own** ✅ (CE-3490, R-8012; [DESIGN_Breath_Attack.md](designs/air-attack/DESIGN_Breath_Attack.md) §7): ordered to attack a man it STRAFES — in at 60 m, down to 12 m and 10 m/s, breathing only inside its 50 m reach, over him, out and up, and back on a line 120° round, the line laid along the row of men it sees; ordered to strike a timber building it HOVERS 25 m off the nearest burnable wall and breathes on it 3 s; it never breathes on what cannot burn (brick, an armoured hull, an aircraft), nor under an ROE forbidding incendiaries, nor while a civilian is inside the flame it would throw. The same attack flies the dragon of the [Fun Pack](FUN_PACK.md). ⭐ **The FLAME HELICOPTER** (TKB 412 "AH-64 (flame)", BA-9, R-8013): the AH-64 with a chin flame projector (60 m) and its Hydra pod — it breathes on men and rockets armour; scenario ✅ `ah-flame-attack`
- **Vehicles show their hatches, doors, ramps and lights to every renderer** ✅ (CE-4670 VA-S2 / VA-S3): a carrier's ramp opens as its squad dismounts and closes after (`uc-convoy-hit`); a crew's light discipline at night — head and tail lights when dark, the convoy marker, or blacked out (`va-lights-night`); an aircraft's beacon while its engine runs; each type's openings and light groups come from its class, overridable per type; replicated to every node and a late joiner. ⭐ A crewman can put his head out of his hatch (it stays open, he rides exposed) and a station can switch the light discipline — both as requests carried to the vehicle's owner; brake lights are derived by each renderer from deceleration (`VehicleLook.Lights`). ⚠ no scenario yet for head out / the switch: nothing ASKS for them until behaviors' SOP / orders do (rails only); ⏳ our 3D map drawing openings and lights (ui), the searchlight's aim, interior and landing lights (CE-3475). 📄 [DESIGN_Vehicle_Appearance_State.md §6a–§6b](designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md)
- **A vehicle's partial damage and how it was destroyed are simulation state every renderer reads alike** ✅ (CE-4670 VA-S1): a destroyed track, engine or gun is a part state by its zone's threshold, and a kill is KnockedOut / BurntOut / Catastrophic from the part the killing hit landed on and the type's stowage (a T-72's hull carousel throws its turret) — replicated, the same for a late joiner, drawn on our 3D map (`va-tank-kill-kinds`; `Hrot.Look.Vehicles.VehicleLook`)
- **Weather changes what units sense:** night and fog shorten sight, thermal ignores night but not fog, wind and rain cover sound,
  parachutes drift on the wind (demo pending).
- **Background traffic (SUMO):** a traffic node drives hundreds of cars and pedestrians, mirrored to every node. A shot, a blast or a hit
  turns the pedestrians and cars nearby into real frightened civilians. ▶ `demo-city` (a recipe scenario)
- **Movement:** human gait (turns on the spot, never steps off a ledge); wheeled and tracked vehicles; helicopters and planes on routes,
  taking off and landing; rope and parachute descent; formations; shared and personal routes. Vehicles never drive into buildings and
  step over a man who is down.
- **Visual effects:** muzzle flash, tracers, bursts, impact marks, wrecks, bodies, fire and smoke, gas clouds. **Sound** for the
  operator, carried over the same ranges the AI hears.
- **Procedural sounds (no licensed audio):** shots, automatic fire round by round with its tail, a tracked and a wheeled engine (an idle and a run loop cross-faded by speed), animal calls by species, footfalls by the ground under the man (street on the road, dirt on open ground), breaking glass, a burning wreck's crackle, a flamethrower's ignition → hold → cut-off — each rendered from a small JSON model into a named WAV, a hand-placed WAV wins. ▶ ✅ `audio-rifle-bursts` · `audio-auto-fire` · `audio-dozer-breach` · `audio-herd-road` · `audio-guard-dog` · `audio-footsteps` · `audio-glass` · `audio-fire` · `audio-flamethrower` (judged by the `audio` cue: which clip source STARTED, `scripts/scenario-regression.sh <name>`, windowed). ⚠ the crash (with its rubble) and footsteps in water are railed only — no scenario can drive them (CE-6541, CE-6538). 📄 [DESIGN_Procedural_Sound_Models](designs/audio/DESIGN_Procedural_Sound_Models.md)
- **3-D map:** block figures with poses and gestures, vehicle and aircraft models, clothing by side, picking in 3-D.

## 2a. Terrains from real places, at large scale *(added `2026-11-10`; the programme: [PLAN_Large_Terrain](PLAN_Large_Terrain.md))*

- **Import a terrain made for another simulator:** its heights, every building with its storeys, doors and windows, its trees and its road
  network become an HROT terrain — every house enterable (open floors and a stair ramp), garages and sheds solid, pitched roofs. A town-size
  area imports and loads in seconds. ([Terrain Import UTM §10–§12](DESIGN_Terrain_Import_UTM.md); CE-4368) ✅ run on real data
  `2026-11-10` ([report](blueprints/REPORT_Terrain_Import_Real_Runs.md))
- **A terrain whose import input is committed imports itself on first use:** a node that is asked for a terrain it does not have (e.g. `Stechovice`) imports it from `assets/terrain-input/<name>/` — heights, buildings, trees, roads AND the navmesh — once, under a lock, and caches the folder; a changed input re-imports (the old version is kept). 4-core VM: 289 s once, then 0 s. ([Terrain Import UTM §13](DESIGN_Terrain_Import_UTM.md); CE-11037; rails `SourceImportTests`) ✅
- **A terrain from any place on OpenStreetMap:** File ▸ New ▸ Terrain from OpenStreetMap… — search a place, draw the area on the map,
  preview what will be built (buildings by height, woods, water, walls, roads, the counts and a load verdict), import with 30 m Copernicus
  heights and a SUMO road network, open it in a new scenario. Also a command-line tool. ([Terrain from OSM](DESIGN_Terrain_From_OSM.md);
  CE-4373…CE-4385) ✅ live on Windows
- **Synthetic test terrains** with the same statistics as a real one, generated from a seed (`hrot-terrain-synth`). ([Terrain Synth](DESIGN_Terrain_Synth.md)) ✅
- **Large coarse terrains with high-resolution insets — land and sea:** a large world is a coarse outer terrain of land and open sea that
  carries high-resolution insets such as cities, towns, harbours or islands; units stand at the right height in both, and men, vehicles and
  boats cross between the fine and the coarse ground on one route; a vehicle plans across the land by its bridges, a boat to the open sea and
  round the islands, each in seconds. ([DESIGN_Sparse_Terrain_Build](designs/terrain/DESIGN_Sparse_Terrain_Build.md); CE-5095) ✅
  ▶ `sp-two-insets-stand` · `sp-walk-out-of-the-village` · `sp-boat-leaves-the-inset` · `sp-big-land-town-to-town` · `sp-big-sea-loads-and-sails` ·
  `sp-carrier-off-the-inset` · 🚧 the sea's water from the outer level at scale (CE-5098)
- **Large terrains in budget:** thousands of houses and a thousand soldiers load warm within the 30 s budget, the navmesh baked
  at import so the first open does not wait for it, long ground sight lines ten times faster, the 3-D view drawn in chunks with less
  detail far away, the 2-D map at that size. ([Scale Rig](DESIGN_Scale_Rig.md); CE-4363…CE-4367, CE-4393, CE-3423, CE-4376) ✅ — frame rates
  on a real GPU being measured (CE-4385, CE-4387)
- **UTM coordinates:** a terrain placed on the UTM grid (local metres near zero, grid north). (CE-4394) ✅ · every terrain on UTM and the
  tangent plane retired ([Geo Origin §6](DESIGN_Geo_Origin.md), R-4197; CE-4396) ⏳ building
- **Trees and woods:** a wood hides what is inside it (sight lost per metre among the trees, from the air too), forbids wheeled vehicles
  and slows tracked ones, and stops some rounds; a lone tree is a trunk that blocks. Drawn as trees near and a canopy far. (R-4190; CE-4369,
  CE-4377) ✅ — felling a lone tree ✅ (§2b)
- **Destructible buildings:** a blast or a penetrating hit breaches a wall — a hole to see and shoot through, or a passage to walk through;
  a heavy bomb close by collapses the whole building into rubble and kills the people inside. The navmesh follows in the background and
  only the paths through the changed tiles replan; breaches are saved, replicated and drawn on every host. (R-4188; CE-4391, CE-4392)
  ▶ `bd-destruction`
- **Solid buildings collapse:** a garage, a shed or a solid house (a solid prism, not an enterable building) is flattened into a rubble mound by an HE shell whose explosive reaches `max(1.5 kg, 0.07 kg x its footprint m2)` bursting on it, or by a tank or a bulldozer that rams or pushes it (up to 40 m2); a car or an IFV is held. Sight and fire see the heap at once, the navmesh and the drawing follow; saved, replicated, replayed. (R-11025; CE-11116 ✅ - the gateway topic ⏳) ▶ `sc-garage-shelled` ✅ · `sc-tank-through-garage` ✅ · `sc-dozer-sheds` ✅
- **Breachable walls placed in a scenario:** a sandbag wall or a concrete barrier line is a terrain-feature wall of its material's thickness (sandbags 0.6 m,
  concrete 0.4 m), breached IN PART — by a charge, a ram, the bulldozer's blade — never removed whole (R-11022). Across a road it closes the lanes it crosses, and a
  lane re-opens where a gap wide enough to drive through is cut over it, the same on every node, for our road graph and SUMO's cars. A wall can stand in some run
  variants only, rolling with another entity (`PresenceWith`: a roadblock's walls with the roadblock). (CE-11069, CE-11070, CE-11071, CE-11072) ✅ `va-dozer-breach-wall`
- **Glass in windows:** a window has a pane that sight passes unchanged and that muffles sound (20 dB); rounds crack it (two cracks kept,
  the third breaks it), a man firing out breaks it at once, a grenade's fragments or a big blast's pressure shatter it, and a breach takes it
  with the wall. A broken window lets sound into the building and is an open hole again; no navmesh rebake. Saved and replicated; the
  3-D map draws the pane, a crack star at each hit, an open hole with shards in the frame, a shard burst and the sound of breaking glass,
  the same on every map node, a late joiner included. (R-5068; CE-5032, CE-5033, CE-5034) ✅ `gw-shoot-the-window` (the break; the crack states are rails, `WindowDamageTests` — CE-6542) · `gw-fire-out`

## 2b. Dynamic terrain — the ground and the walls change while the simulation runs *(✅ built `2026-11-14`…`15` by the `terrain` lane — the remainders marked 📐; the programme: [PLAN_Dynamic_Terrain](PLAN_Dynamic_Terrain.md), CE-4604)*

Everything in this chapter is **✅ built** (by the `terrain` lane, `2026-11-14`…`15`) unless marked 📐 — a named remainder with its owner.
Designs: [Ground patches and road blockage](DESIGN_Ground_Patches_And_Road_Blockage.md) · [Vehicle breaching](DESIGN_Vehicle_Breaching.md).
Pictures: [ground shaping and ditches](UX/ground-shaping-and-ditches.svg) · [vehicle breaching](UX/vehicle-breaching.svg).

- **Houses stand level on hills:** the importer levels the ground under every house at the house's lowest corner, cutting the uphill side
  with a gentle skirt, so no house is half buried and every door opens onto the ground. (P-1, CE-4403, R-4228; rails `ImporterTests.CE4403_*`, `HeightStoreTests.CE4403_*`) ✅ — 📐 still to come: a re-import kept as a new terrain version (D-4, awaits [Architect Question 112](blueprints/Architect_Question_112_Terrain_Versions_On_Reimport.md)); the hilly scale terrains re-imported (CE-4402)
- **Roads lie flat across a slope:** at import every road levels the ground across its own width (the grade along it kept, junctions
  levelled, bridges left alone); the SUMO road network is re-elevated to match, so SUMO's cars, the drawn road and our vehicles agree. Houses
  next to a road are tolerated — the ground ramps from the road's edge to the façade. (P-1, R-4231, R-4234; rails `ImporterTests.CE4403_ARoad*`, `CE4403_HousesByTheRoad*`, `CE4403_ABridgeOverAValley_*`) ✅
- **A house placed while authoring gets its own level pad,** on every node the same, and *Save terrain as* keeps every pad. (P-3, CE-4597; rails `TerrainWorldMergeTests.CE4597_*`, `TerrainBakeTests.CE4597_*`) ✅
- **Shape the ground while authoring a scenario:** draw an area and level it, raise a hill, lower a hollow or make a crater; roads stay
  level and keep working (SUMO's network follows after saving); a warning when a road gets too steep. (P-5, CE-4592) — ✅ built: the Level,
  Raise and Lower tools (the newest shape wins, houses stay on their ground; rails `TerrainWorldMergeTests.CE4592_*`), the Details read-out
  with the grade warning (`GroundEffectTests`), roads re-levelled under a shape (`TerrainWorldMergeTests.CE4592_AHillOverARoad_*`) and SUMO's
  network re-elevated in the saved overlay (`OverlayCompilerTests.CE4592_*`); the Crater mode stays greyed (a drawn crater is V-14)
- **Ditches and foxholes:** draw a ditch along a line or click a foxhole into place; a man in it is hidden by the ground, the AI finds it as
  cover and defending squads take their posts in foxholes; an anti-tank ditch stops every vehicle while infantry crosses. (P-6, CE-4593) — ✅ built:
  the ditch, anti-tank ditch and foxhole tools, every ditch closed to vehicles, cover along the banks and round a foxhole (rails
  `TerrainWorldMergeTests.CE4593_*`), the Details panel, a ditch stopping at a road (`CE4593_ADitchAcrossARoad_StopsAtTheRoad`); 📐 still to
  come: a defending squad taking its posts in foxholes (V-29 — the behaviors lane, R-5031)
- *(moved `2026-12-20`)* **The V trench, the board floor, the dugout, the bunker, the netted road** — now in §2c The modern front, below.
- **Craters:** a bomb or a shell leaves a hole in the ground on every node at once — the ground height, sight and fire change in the same
  moment; vehicles route round it, infantry crosses it, and after the gases clear its rim is cover. (P-4, CE-4591, R-4232, R-4233) — ✅ built:
  the crater record from the warhead's charge, the cratered ground for height, sight and fire the same tick on every node (a standalone brain
  included, over the wire), the navmesh closed to vehicles round it, a crater across a road cuts it (rails `CraterTests`, `CraterBakeTests`,
  `EntityGroundDamageTranslatorTests`, `BridgeClosureTests.CE4591_*`); saved with the scenario, and its rim is cover once the gases clear; and drawn with its scorch for as long as it exists
- **Blocked roads are blocked for everyone:** a roadblock, a wreck or a crater on a road makes SUMO's cars swerve round it or re-route, and
  our own road-following vehicles re-plan; clearing it re-opens the road. (P-2, CE-4590; rails `BridgeClosureTests.CE4590_*`, `CE4591_*`) ✅
- **Every wall stops a vehicle:** garden walls, fences and hedges hold every vehicle — AI or a player's — like a building's wall does; a low
  wall is met, never climbed onto; and avoiding a man on the road never swerves a vehicle into a wall. (B-1, CE-4598, CE-6014, R-4237,
  R-4239; rails `CarKinematicsSystemTests.CE4598_*`, `CE6014_*`; scenario `roadblock-blast`) ✅
- **A player's tank breaks through weak barriers:** a player driving a tank goes through fences, hedges, garden walls and sandbags (an IFV
  through the lighter ones; wheeled vehicles stop); a tank bumps a building wall open for the infantry without driving in; the driver sees
  and hears the break, or a "too strong" cue. The AI never breaks a wall by accident. (B-1…B-3, CE-4598…CE-4600, R-4236…R-4240, R-4243;
  rails `CE4600_*`, `AudioTests.CE4600_*`; a barrage on the showcase town measured — Breaching §7.17) ✅
- **Blasts breach garden walls too:** a charge, a shell or a bomb beside a garden wall, a fence or a hedge breaches it like a house wall —
  sight and fire pass at once, every node draws the gap, and a gap cut to the ground is walkable after the bake. (B-2, CE-4599, R-4236; rails
  `CE4599_*`) ✅
- **Every breach is a way in for the AI** — a gap by a blast, a tank or the bulldozer is a gap infantry walks through and the AI uses as a way
  into a building. (B-5, CE-4602; rail `BreachEntryTests`) ✅
- **Lone trees can be felled:** a bomb or a shell fells the lone trees round it, and a player driving a tank or an IFV fells one by ramming or
  pushing it; sight and fire pass at once on every node, the tree disappears from every view and the way opens; saved with the scenario.
  (B-6, CE-4603, R-4241; rails `TreeFellingTests`, `TreeFellingBakeTests`) ✅
- **The bulldozer clears on order:** point at a roadblock, a wall or a lone tree and the bulldozer pushes it away, cuts a gap or fells it.
  (B-4, CE-4601, R-4242; rails `ClearObstacleBehaviorTests.CE4601_*`) ✅ — the order and the cut; 📐 the map's "clear here" gesture
  ▶ `tt-dozer-breach`: a house wall opens ✅ · 🚧 a free-standing wall (a garden wall, a fence row) opened for infantry by the ordered cut
- **A real-map (OSM) bridge is a bridge:** an imported road tagged `bridge` becomes a deck from bank to bank at the banks' height — men, vehicles, the navmesh
  and SUMO's cars cross on it, the valley stays under it, and it collapses like an authored bridge (CE-5057 / CE-11063, `docs/DESIGN_Terrain_OSM_Bridges.md`;
  rails `ImporterTests.CE5057_*`; ▶ `te-osm-bridge` — 3 of 3 pass) ✅ — and on Stechovice: the Vltava crossings are decks, `stechovice-battle`'s bridge rows pass on them (road bridges only; rail excluded)
- **A laid bridge carries men and vehicles over a river, and can be blown:** a laid bridge (an assault or a floating span) is terrain on every
  node — the navmesh, the floor, sight and fire hold its deck — and road for our road-following vehicles while it stands; a charge on the deck
  drops it, whoever was on the span goes into the river, and the river is a barrier again. (BL-S1/S2, CE-4692, R-4299; rails
  `StaticObstacleBakeTests.CE4692_*`, `BridgeClosureTests.CE4692_*`, `ObstacleDamageTests.CE4692_*`, `FeatureKindsTests.CE4692_*`; scenarios
  `bl-placed-bridge`, `bl-placed-bridge-absent`, `bl-blow-the-bridge` — 3 of 3 pass) ✅ — the engineer who lays and recovers it is BL-S3 (backend, CE-4693)
- **An engineer lays and recovers a bridge on order:** `LayBridge {NearBank, FarBank}` to an assault bridge layer (TKB 118, an M104 Wolverine: 26 m deck over
  ≤ 24 m, 5 min) or a floating-bridge engineer (TKB 119: a ribbon bridge up to 100 m, 20 min); a gap wider than its span, or a bank in the water, is REFUSED
  with its reason on the engineer (`BridgeCarried.Refusal`); the deck is centred on the water gap, built after the laying seconds, baked and Open; the
  engineer backs off the approach; `RecoverBridge` takes it back (600 s) and the river is a barrier again; a bridge blown while being recovered is lost.
  Nothing on the ground wades into a river (men, animals, vehicles). (BL-S3/S4, CE-4693; rails `BridgeLayingBehaviorTests`, `BridgeLayerTkbTests`,
  `StaticObstacleBakeTests.CE4696_*`, `CarKinematicsSystemTests.CE4695_*`; scenarios `bl-too-wide`, `bl-recover`, `bl-assault-crossing`,
  `bl-floating-bridge` and the end-to-end `bl-river-crossing` judged by objectives — 5 of 5 pass) ✅ — a column crosses from the bridge's axis, one at a time
  (🚧 lining up onto a narrow deck from an angle)
- **Lone trees are felled** by a player's tank, a blast or the bulldozer; AI vehicles drive round them. (B-6, CE-4603, R-4241; rails `TreeFellingTests`, `TreeFellingBakeTests`) ✅
- **Everything is recorded:** every change is replicated to every node, saved with the scenario, restored on seek and replay, the same at
  any thread count. (rails `BuildingDamageSaveTests`, `CraterTests`, the translators `EntityGroundDamageTranslatorTests` / `EntityBuildingDamageTranslatorTests`;
  `stepped-hash.py --threads 1,4,8` equal on `bt-mortar-roof` and `roadblock-blast`) ✅

## 2c. The modern front — trenches, dugouts, bunkers and the drone-filled sky *(added `2026-12-20` — the programme: [PLAN_Modern_Front](designs/modern-front/PLAN_Modern_Front.md); research: [RESEARCH_Modern_Battlefield](RESEARCH_Modern_Battlefield.md))*

The war in Ukraine as a training ground: a front of scattered holes and trenches under constant drone observation, where survival depends on how
little a soldier shows. Every bullet below runs on all nodes and reaches the image generator through the gateway. ▶ marks are from a full run on
`2026-12-20` unless dated.

- **A real front-line terrain:** the farmland south of Robotyne from open data (OSM + Copernicus 1 m heights), with its trench lines,
  strongpoint and tree lines as authored earthworks that expand when the terrain loads. ▶ `front-line-terrain` ✅ (13 / 13, `2026-12-19`; a
  first import of the terrain must be run once by hand — CE-13059)
- **The V trench and the board floor:** a trench or a foxhole is a V cut into the ground with a 1 m board floor 1.5 m down; a man walks and fires
  from the boards, bays every 2.5 m, and leaves only where he is allowed to climb (climb links every 2.5 m). A soldier ordered along a trench moves
  crouched along it. ▶ `front-trench-move` ✅ (5 / 5) · `front-foxhole-vs-rifle` ✅ (6 / 6: the man in the foxhole survives where the man in the
  open does not) · ⏳ a squad taking up the trench and climbing out together (`front-trench-occupy` 1 / 4, `front-trench-exit` 2 / 4 —
  behaviors CE-13015, CE-13040)
- **The dugout and the side dugout:** a foxhole with a thin roof of branches hides a man from a drone overhead but stops nothing — an FPV that
  bursts on it still wounds him; a side dugout is a room dug off the trench, entered down two steps. ▶ `front-dugout-vs-bomber` ✅ (6 / 6) ·
  `front-side-dugout` ✅ (2 / 2) · `front-foxhole-vs-fpv` ✅
- **The bunker and the felled log:** a log-and-earth bunker on a trench (a one-room building with a firing slit); a felled tree trunk lies as a log
  beside its stump and gives a man lying behind it cover on flat ground. ▶ `front-bunker` ✅ (2 / 2, `2026-12-19`) · `front-log-cover` ✅ (2 / 2)
- **Slopes and earthworks for vehicles and men:** a man slows on a steep climb and reads the slope ahead; tanks and technicals tilt with the
  ground, cross berms and refuse anti-tank ditches and points they cannot reach. ▶ `front-slope-walk` ✅ (6 / 6) · `front-slope-vehicles` ✅
  (13 / 13) · `front-vehicle-unreachable` ✅ (5 / 5)
- **The netted road:** an anti-drone net laid over a road; an FPV diving through it bursts at the mesh, a few metres above the vehicle, which
  drives on; a burst tears its bay, so the next drone goes through. ▶ `front-netted-road` ✅ (4 / 4)
- **Fibre against the jammer:** a scenario sets the share of fibre-optic drones; a radio drone dies in an enemy jammer's bubble, a fibre drone
  flies on. ▶ `front-fibre-vs-jammer` ✅ (3 / 3) · `front-radio-vs-jammer` ✅ (3 / 3)
- **The hand jammer:** a soldier carrying one switches it on when an attack drone he has identified closes inside 150 m, and off 20 s after the sky is
  clear, so the other side cannot find him by it. ▶ `front-jammer-burst` ✅ (5 / 5)
- **Fire discipline under drones** *(R-4420)*: a small drone is not a big aircraft — soldiers hide, keep still and report a drone; only the
  machine gunner and the shotgun man fire, and only at a drone that is ATTACKING them, inside 100 m (the man it dives at: any small arm from 50 m, R-4427); a recon drone overhead is
  never shot at, nor is one only heard, and the defence keeps fighting the ground attack under it. Every air contact is classified (recon, FPV, bomber; attacking or
  not). ▶ `front-trench-assault-under-drone` ✅ the drone rows (5 / 6; the remaining row is the trench occupation, CE-13015) · `front-open-fire` ✅
  (3 / 3) · `front-hold-fire` ✅ (9 / 9: recon overhead, nobody fires; an FPV at the machine gunner, only he fires) · `front-fpv-bait` ✅ (6 / 6: a low
  pass, nobody fires; ⏳ the drone's half — a man fires and is recognised — not covered)
- **The recon drone at work:** it circles high, follows a man who walks off, and flies home at its battery's reserve. ▶ `front-recon-orbit` ✅ (10 / 10);
  ⏳ lingering over a man it only hears has no scenario
- **Drawn in Unreal and on the 3-D map:** trench walls in matt soil with grass at the lip, board floors, dugout and bunker roofs, camouflage nets,
  burnt woods, and every buried room and tunnel — sent through the gateway with their DIS codes (unreal-ig U-31…U-38, CE-11128…CE-11130). ⏳ the
  3-D map's colours for the earthworks (ui CE-13060)
- ✅ **The drone war — built** *(`2026-12-22`, [DESIGN_Drone_War_Behaviours](designs/modern-front/DESIGN_Drone_War_Behaviours.md))*: a sky watcher in every
  fireteam (he spots aircraft faster); the hand jammer goes on for an identified attack drone closing inside 150 m ▶ `front-jammer-burst` ✅ (5 / 5);
  a recon sighting becomes the HQ's strike after the kill chain's delay ▶ `front-seen-then-struck` ✅; the drone team's post is one hidden bunker
  ▶ `front-team-post` ✅; a drone flies into a house and looks room by room and up the stairs, a strike drone hits the enemy it finds, a squad asks
  for a drone look before it clears a house ▶ `front-drone-house-look` · `front-drone-house-strike` · `front-drone-house-radio` · `front-house-drone-first` ✅.
  🚧 built, its scenario in work (drone lane): the recon drone that follows, lingers and reports (`front-recon-orbit`); holding fire under a recon drone
  (`front-hold-fire`); the attacked man firing at a diving drone from 50 m — the outcome band (`front-fpv-vs-rifles-share`, 3 of 5, outside the band);
  an FPV hunting an area picks the drone crew before closer riflemen, circles a man who drops into a hole instead of forgetting him, and commits when he re-emerges ▶ `front-fpv-hunt` ✅ (12 / 12, `2026-12-22`).
- **Drones out of a boat's hatch:** a crewless boat (Magura V5 drone carrier) stops, opens its hatch and lets its drones out one by one; each pair is given its orders
  once clear and flies off, the hatch shuts; the same order again releases the next pair. ▶ `usv-hatch-release` ✅ (22 / 22, cluster too)
- 🚧 **Coordinated drone strikes and swarms — built, scenarios not yet written**: a vehicle stopped by its tracks or engine and finished by follow-up
  drones, several drones converging from different directions at once; drones as a stock at the post or a launch platform (a truck, a helicopter), each
  strike creating its own group; ⭐ **the same code carries autonomous swarms** (supervised over a satellite link, or fully autonomous after launch) — the
  mode is data (R-4423…R-4425). ⚠ the stop-then-finish aim waits on the dive's aim part (CE-13082 part 2). 📋 Also designed: combat ground robots
  ([DESIGN_Combat_Ugv](designs/modern-front/DESIGN_Combat_Ugv.md), R-4419); trench clearing and trench defence
  ([DESIGN_Trench_Fighting](designs/modern-front/DESIGN_Trench_Fighting.md))

## 2d. Underground — buried rooms, tunnels and underground posts *(added `2026-12-20` — [DESIGN_Buried_Buildings_And_Moving_Rooms](designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md), [PLAN](designs/underground/PLAN_Buried_And_Moving_Buildings.md), R-3131)*

- **The earth is solid, except where something is buried in it:** a room under the ground hides its men from sight and fire through the earth;
  a man in a trench is exposed where the trench is open; sound carries through earth muffled. ▶ `ug-earth-rules` ✅ (2 / 2)
- **Tunnels:** an infantry tunnel under a river — a squad walks from bank to bank underground and nobody wades. ▶ `ug-tunnel-under-river` ✅ (2 / 2)
- **Underground posts:** a two-storey post entered from a stair hut on the surface; the squad goes down both storeys, unseen by an observer on a
  hill. ▶ `ug-underground-post` ✅ (4 / 4)
- **Side dugouts in the fight:** men in a dugout stay hidden while the enemy walks the field above; a rifleman in the trench sees and shoots
  through the doorway; an FPV flown into the doorway bursts inside. ▶ `ug-dugout-hidden` ✅ (3 / 3) · `ug-dugout-doorway-fire` ✅ (2 / 2) ·
  `ug-fpv-into-dugout` ✅ (1 / 1)
- **Rendered:** buried rooms and tunnels reach the image generator as wall panels (gateway T-105) and are drawn there (unreal-ig U-37).
- ✅ **Moving buildings — riding and fighting aboard** *(updated `2026-12-22`)*: a vehicle carries a building inside it (one template; its outer walls drawn by
  the vehicle's own model): people aboard walk on its own navmesh, stand on tilted floors and are carried; sight and fire pass its windows and doors and stop
  at its walls; a hit through the hull is a hit on the vehicle; a vehicle's doors, breaches and inner walls are its own. Built for a landing craft's well, a
  patrol boat's deck (the Swift), a transport aircraft's hold and upper deck (the C-130) and a city bus's saloon (12 seats, the rest stand). ▶ `nv-deck-ride` ✅ ·
  `nv-well-firefight` ✅ · `gb-deck-walk` ✅ (three men walk a turning boat's deck) · `nv-ship-decks` ✅ (down a companionway into a sailing ship's cabin) ·
  a city bus rides with 11 men in their own seats and 4 in the aisle ▶ `bus-ride` ✅; men get in and out through its doors, which open for them, stand up
  and sit down ▶ `bus-stand-and-sit` ✅; its windows break pane by pane ▶ `bus-window-shot` ✅; under fire the men drop to the floor and break out by the
  door away from the gun ▶ `bus-under-fire` ✅; on the move men with rifles fire back from the windows and rounds come in through the glass
  ▶ `bus-firefight-moving` ✅ · 🚧 the gunboat set — `gb-duel` and the rest ([DESIGN_Fighting_Aboard](designs/naval/DESIGN_Fighting_Aboard.md)) ·
  📋 lifts and a tunnel train (terrain lane, stage D)
- **Boarding a parked transport:** men ordered to places in a C-130's hold walk up its lowered rear ramp and stand there. ▶ `mb-c130-board` ✅ (⚠ the order
  itself does not lower the ramp; a man aboard getting out does)


## 2e. Sea, rivers and the shore *(added `2026-12-22` — [DESIGN_Water_And_Boats](designs/naval/DESIGN_Water_And_Boats.md), [DESIGN_Small_Boat_Raids](designs/naval/DESIGN_Small_Boat_Raids.md))*

The water is part of the same world: one network of sea, river mouths, rivers and lakes, the same damage, sight and fire, and the same soldiers in and out
of it.

- **Boats:** a patrol boat (the Swift) with two machine guns, each fired by its own gunner; a combat boat (CB90) with a mortar turret; a landing craft with
  a bow ramp and a well for 11 troops; a speedboat; an assault RHIB with a bow machine gun; a small ship. They float on the water surface, pitch and roll on
  the waves of the scenario's sea state, and run aground where it is too shallow.
- **Finding the way:** a boat's move plans a route over the water as one network, only where the water is deeper than its hull; round islands, along a
  winding river, under a bridge between its piers; a ship that cannot float in a river is refused; a craft ordered ashore beaches on a gentle shore.
  ▶ `nav-sea-to-lake` ✅ (also on a cluster, where the SimHost moves the boat) · `nav-river-bends` · `nav-around-island` · `nav-unreachable` ·
  `nav-ship-too-deep` · `nav-beach` · `nav-river-to-reservoir` ✅ (7 / 7) · `br-boat-under-bridge` ✅
- **Damage at sea:** a round through the hull is a hit on the boat by its armour; an engine knocked out stops it; a flooded boat settles to the bottom and
  the men standing aboard swim off as the deck goes under. ▶ `nv-boat-under-fire` ✅ · `nv-lcm-engine-hit` ✅ · `nv-boat-sinks` ✅
- **People and water:** a man out of his depth swims (slowly, no weapon), wades where he can stand; a landing craft carries a squad standing in its well,
  beaches and lets it out over the ramp; the squad fights from the well; a squad under fire stays in a boat that is still afloat. ▶ `nv-deck-ride` ✅ ·
  `nv-landing-craft-beach-standing` ✅ · `nv-well-firefight` ✅ · `nv-landing-craft-jeep` ✅
- **A submarine dives and hides** (aero, CE-19009 / CE-19010; [DESIGN_Undersea_Warfare §10](designs/undersea/DESIGN_Undersea_Warfare.md)): the Type 209 goes down when it sees an enemy, keeps its course, comes up
  to look round and surfaces when nobody is there. Aircraft and ships do not see it through deep water. `SetDepth` orders the depth. ⏳ No weapons yet. ▶ `us-dive-and-hide`.
- **A submarine puts a squad ashore** (aero, CE-19048; [DESIGN_Undersea_Warfare §10.7](designs/undersea/DESIGN_Undersea_Warfare.md)): once it is on the surface, rubber boats appear beside it with the soldiers in them; they land,
  go inland and carry on with their platoon's next task, an attack for one. ▶ `us-land-the-team` · `us-raid-ashore`.
- **A helicopter and a ship under way** (aero, CE-14032 / CE-14037; [DESIGN_Shipboard_Aviation §77](designs/naval/DESIGN_Shipboard_Aviation.md)): it climbs off her moving deck, comes home to wherever she
  has sailed, lands on a free spot while she makes way or turns, and rides along. ▶ `nv-carrier-heli-lands-fast` · `nv-carrier-heli-plan-authored-return`.
- **A ship's gangway** (acro, CE-19038 / CE-19039; [DESIGN_Gangway §1b](designs/naval/DESIGN_Gangway.md)): the Damen LSV lowers it by herself when she lies still at a quay and raises it before she
  sails; men on foot go aboard over it (to the deck, to a seat, to a gun standing on her deck) and ashore again. `gw-gangway-boards` · `gw-gunner-runs-aboard` · `gw-ashore-again` (on `harbour-yard`).
- **Vehicles on a ferry's deck** (ship, CE-5123; [DESIGN_Vehicles_With_Decks §5n](designs/naval/DESIGN_Vehicles_With_Decks.md)): a car ordered to a place on a beached car
  ferry's deck (`MoveToLocation`, `on` = the ferry) drives into line with the bow ramp, waits clear of it on dry sand while it comes down, drives up through the wash and parks at its
  place; the ramp goes up behind it and it rides along. It also drives off. ▶ `nv-ferry-jeep-drives-on` ✅ · `nv-ferry-jeep-round-trip` ✅ · `nv-ferry-jeep-drives-off` ✅ ·
  ⚠ it does not steer round a vehicle already parked on the deck
- **A big ship loads at a quay** (ship, CE-5132; [DESIGN_Open_Sea_Navigation §7](designs/naval/DESIGN_Open_Sea_Navigation.md)): the Cinderella swings round off the quay, berths stern-first,
  lowers her stern ramp; soldiers walk aboard to their seats and a jeep drives into the garage; with the squad aboard she shuts the ramp and sails.
  ▶ `os-cinderella-berths-astern` ✅ · `os-carrier-docks` ✅ · `os-carrier-loads` ✅ · `os-carrier-sails` ✅
- **Swimmers on the navmesh — the shore band** (backend, CE-3824, S-1 of [DESIGN_Swimmers_On_The_Navmesh](designs/naval/DESIGN_Swimmers_On_The_Navmesh.md)): the water within 300 m of a
  shore is in the infantry mesh, by depth (shallow / wade / swim, priced by the gait), and a path may cross it only when the move MAY SWIM — a ford order, a boarding in the water, a
  goal in the water, a man already in it; a mission-plan move takes the bridge. ▶ `nv-unordered-no-swim` ✅ · `nv-archipelago` ✅ (coast's closest case: the river's deep reach at the
  lagoon channel — the lagoon's island is not reachable: CE-3827); a swimmer climbs out onto a steep bank or a quay by a SHORE LINK, an ordered man drops in off it (S-2, CE-3826) ▶ `nv-quay-climb` ✅; a slow vessel (< 1 m/s) is CUT from the swimmers' mesh every 20 s of sim time, the same on every node — a swimmer goes ROUND a landing craft to its ramp and climbs aboard, never through it, never by the bank (S-3, CE-3829) ▶ `nv-swim-round-the-hull` ✅
- ⚠ **Vehicles in water** (backend, CE-3841…CE-3848, [DESIGN_Vehicles_In_Water](designs/naval/DESIGN_Vehicles_In_Water.md)): each vehicle type has a fording depth; the
  vehicle mesh carries the river's bed, a ford open only to an ordered vehicle deep enough for it (a brook always), the road graph through a road's ford; in the water a
  vehicle never goes deeper than it can ford and slows (≤ 4 m/s, ≤ 2 m/s past half its depth). ▶ `vf-truck-ford-ordered` ✅ · `vf-hmmwv-too-deep` ✅ (round by the ford) ·
  ⚠ `vf-convoy-takes-bridge` (no truck fords unordered ✅; they do not reach the far bank — they overshoot the bridge's corner, CE-3850)
- 🚧 **Ship to shore and small-boat raids** (behaviors, ship): the landing force's commander plans waves (by time or on call), beach lanes and an exit
  line; a small ship answers as a support asset and creates the boats with their squads beside it — no soldiers stored on board; a gunboat covers the
  landing from the water, shifts its fire as the boats close, makes firing passes and drives through an ambush. ▶ `sr-ship-raid-quiet` ✅ ·
  `sr-river-transit` ✅ (a river column, the gunboat leading) · `sr-river-ambush` ✅ · `sr-gun-run` ✅ (a firing pass into a cove no stand-off point
  sees: braking into each end, turning out to seaward) · the raid set of [DESIGN_Small_Boat_Raids §8](designs/naval/DESIGN_Small_Boat_Raids.md)
- ⚠ **Open-sea ships and their berth** (terrain, CE-5087): a ship deeper than 4 m takes the open-water route round islands and shoals; a route ending or pausing in a **Moor** waypoint berths it on that leg's heading, holds it (timed, or until unloaded / picked up) and backs it out. ▶ `os-carrier-round-the-shoal` ✅ · `os-carrier-backs-out` ✅ · ⚠ no open-sea ship type can load from a quay yet (CE-5112); ships give way to each other (CE-5088) ▶ `os-ships-cross` ✅ · 📄 [DESIGN_Open_Sea_Navigation](designs/naval/DESIGN_Open_Sea_Navigation.md)
- ✅ **Gunboats** *(`2026-12-22`)*: each gunner picks his own target and fires his own gun inside its arc, at what he or the boat's lookout sees
  ▶ `gb-two-guns-two-targets` ✅ · riflemen on deck fire over the side, duck when rounds come close and come up again ▶ `gb-deck-rifles` ✅ · a man knocked down at
  the rail goes into the sea and the boat goes on without him ▶ `gb-man-overboard` ✅ · a duel between two gunboats: they keep moving with the enemy on the beam,
  change course and speed, and turn away when badly hit ▶ `gb-duel` ✅ · the Swift works round to the quarter of an RHIB that cannot fire astern ▶ `gb-duel-vs-rhib` ✅
  ([DESIGN_Fighting_Aboard](designs/naval/DESIGN_Fighting_Aboard.md))
- ⏳ **Sea drones** *(`2026-12-25`, CE-19027)*: crewless boats, among them a Magura V5 with a bay of four FPVs and a Magura V7 with two missiles, sail where ordered
  ▶ `usv-boats-sail` ✅ · FPVs leave through the hatch ▶ `usv-hatch-release` ✅ · they fire missiles and set off their charge when told ▶ `usv-orders` ✅ · they wait for one another ▶ `usv-plans-wait` ✅ · ✅ the harbour show `usv-harbour-attack` (editor and cluster) ([the demo](designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md))
- ✅ **Jet skis** *(`2026-12-28`; backend CE-3899, CE-3905)*: a soldier swims to a jet ski, takes its driver's seat and rides it to a point at full speed,
  carving hard turns. ▶ `nv-jet-ski-ride` · `nv-jet-ski-carves` · `nv-jet-ski-carve-g`
- ✅ **Tropical islands** *(`2026-12-28`; terrain CE-5504, CE-5510, CE-5511 — [DESIGN_Archipelago_Showcase](designs/terrain/DESIGN_Archipelago_Showcase.md))*: an archipelago
  of karst islands with sand beaches, villages and reefs on a coarse sea, each island a high-resolution inset; past the map's sea edge the sea carries on
  (CE-5505). ▶ `ar-loads` · `ar-beach-landing` · `ar-lipe-village` · `ar-sub-refuses-the-reef` · `ar-speedboat-between-towers` · 🚧 speedboat chases and
  duels, a helicopter hunting a boat, an air show over the bay (terrain's work in progress)

## 3. Civilians and crowds

- **One civilian brain** with Routine, Alarmed, Panic, Cower and Casualty moods. Fear comes from heard shots and near misses, and it
  fades. ▶ `ua-civ-routine-alarm` ✅
- **Shelter:** a panicking civilian runs to a house, opens its door, goes in and hides. A locked house is skipped. ▶ `ua-civ-shelter` ✅
- **Cower** when there is no building to run to, then calm down. ▶ `ua-civ-cower` ✅
- **Crowds form by themselves** from people standing close. Onlookers gather on a ring round a casualty. ▶ `ua-civ-gathering` (live demo pending)
- **Contagion:** fear spreads through a crowd to people who heard nothing. ▶ `ua-civ-contagion` ✅
- **Protest:** placards and raised fists, seen the same on every node. ▶ `ua-civ-protest` (live demo pending)
- **Provocation:** police who face a crowd, or strike it, make it angry. Each person has a hidden attitude, so only some of them riot.
  ▶ `ua-civ-provocation` ✅
- **Small things people do:** take out a phone on a pause, hold a stone ready to throw. (Shown inside the riot demos.)
- **Neutral people are never targets:** no unit aims at them, and they are not counted as threats. ▶ `ua-civ-neutral-gate` ✅
- **What a person wears comes from the TKB** (a type's wardrobe: garments, headwear, hair, colours; seeded variety inside its lists), with Middle-East dress — thobe, abaya, shemagh and agal, skullcap, hijab, niqab, chest rig, face wrap. Drawn on the block figure; verified by frame rails (`PersonOutfitsRail`), not yet by a scenario. ▶ `civ-middle-east-market` ⏳ not yet built
- **Afghan people** — Afghan civilians (man, woman, boy, girl, elderly man, elderly woman) and fighters (rifle, RPG, machine gunner) in perahan tunban, waistcoat, pakol, lungee turban, patu and the chadari. Seeded inside each type's own lists. ▶ `civ-afghan-village` ✅ (the look itself is held by the frame rails `PersonOutfitsRail`)

## 3a. Animals *(added `2026-11-16` — [DESIGN_Animals](designs/animals/DESIGN_Animals.md), CE-4623)*

- **Nine species** — cattle, sheep, horses, dogs, cats, hens, pigs, goats and birds — each with its own type, size, gait and sounds. They graze
  round their herd's spot, rest at night, grow uneasy, and flee from shots, vehicles and blasts. They are frightened by the SAME fear model as
  civilians, from every side.
- **Herds and flocks:** a herd moves and flees together; birds lift off as a flock and settle elsewhere. A frightened big animal breaks
  through a small fence (a wall or hedge holds); horses and goats jump low fences.
- **Species behaviours:** a guard dog barks at a stranger and bites one who comes close; a horse can be ridden, and its rider can fire from
  the saddle.
- **Animal areas:** draw an area, say what lives there and how many, and the animals are placed when the run starts.
- **Sounds that carry:** calls, alarm calls and barks are heard at their own ranges, and the soldiers' hearing picks them up.
- ▶ `farm-under-fire` ✅ (8 of 8 checks: a tank panics the herd, it flees, a cow breaks through the fence…) · feature scenarios (R-4277, `scripts/scenario-regression.sh <name>`): `ua-animal-guard-dog` ✅ 5/5 · `ua-animal-horse-rider` ✅ (the rider engages on his own from the saddle — CE-3454, no scripted order) · `ua-animal-flock-flush` ✅ 6/6 · `ua-animal-herd-road` ✅ 6/6 (⚠ the herd clears the road by fear; vehicles never yield to animals, CE-3457) · `ua-animal-village-fight` ✅ 5/5 · ⏳ a cat jumping onto a sill

## 4. Armed people, riots and police

- **"Is he armed?" is judged by each observer.** It depends on range, light and optics, and on whether the weapon is in his hands, on
  his back or hidden. (`ua-armed-identify` ⏳ needs a toy-gun item.)
- **Combatants are engaged because of who they are; civilians only because of what they do.** Drawing a weapon is not hostile. Aiming
  it at the forces is. ▶ `ua-armed-draw-aim` ✅
- **Units remember who acted.** A man who aimed and hid his weapon again is still known to the patrol that saw it, and only to that
  patrol. ▶ `ua-armed-blend-back` ✅
- **No shot through bystanders:** a neutral person in the line of fire, or in the spread, holds the shot. ▶ `ua-armed-shield` ✅
- **Surrender:** hands up holds fire. A soldier lays down his weapons, and he can feint. ▶ `ua-armed-surrender` ✅ · `ua-civ-surrender` ✅
- **Riots:** rioters strike in melee, pick up stones and throw them, and throw a gas canister back. Each one turns Hostile only by his
  own act. ▶ `ua-civ-riot-stone` ✅ · `ua-civ-melee` ✅ · `ua-armed-gas-throwback` ✅
- **Police force levels** (Warn, NonLethal, Lethal) and the **escalation ladder**: warn first, then non-lethal force, lethal force
  only after a warning is ignored. Self-defence lifts the cap against that one man. ▶ `ua-civ-escalation` ✅ · `ua-civ-escalation-warn` ✅ ·
  `ua-armed-self-defence` ✅
- **Police line and baton charge:** the police hold a post, use non-lethal fire and batons, and break the riot. ▶ `ua-civ-police-line` ✅
- **Celebratory fire:** a wedding guest firing into the air is warned, not shot. He is shot once he aims at the police.
  ▶ `ua-armed-celebration` ✅
- **Suicide bomber:** the vest stays hidden until he sets it off, and casualties fall with distance from the blast. ▶ `ua-armed-bomber` ✅
- **Command-wire IED:** the trigger man fires a placed charge when a hostile vehicle he can see enters the kill zone. ▶ `uc-convoy-hit` ✅

## 5. The soldier: sensing, threat, posture, weapons, injury

- **Senses:** sight, radar, thermal and hearing, plus danger areas along his route. What he remembers fades when the contact is no longer
  seen. A loud sound carries far: a shot is heard where the shooter cannot be seen. ▶ `tt-heard-shot` (recipe)
- **What he believes is checked against the truth** (CE-2474 / CE-2476 / CE-2477, behaviors `2026-11-22`): one shot heard by several men is ONE
  enemy; a shot from a man he sees is that man; two shooters 30 m apart are two; a burst is never an enemy; however long he listens, a lone ear
  is never surer than it can be. Judged by the `perceives` check (missed · phantom · duplicate against the real enemies) ▶ `pe-one-shot-four-ears` ✅
  `pe-seen-shooter` ✅ `pe-two-shooters` ✅ `pe-shelled` ✅ · `pe-house-shot` ✅ (a shot seen fired is that man's, whatever way its sound came — R-2144, CE-2490/2491) · `pe-steps-round-corner` ✅ · `pe-seen-then-hidden` ✅ · `pe-wall-and-door` ✅ (the first wavefront through a thin wall; a man heard walking is one contact, CE-2492) · ⏳ two nodes (P8).
  📄 [Sensing §8.6e](DESIGN_Thermal_And_Acoustic_Sensing.md)
- **Threat = danger × freshness.** Armed, visible and near contacts come first; a civilian counts 0. ▶ `ua-threat-ranking` ✅
- **Posture by utility:** advance and attack, take cover, suppress, flee, hold prone or hold, chosen from health, threat and cover,
  without flicker. ▶ `ua-posture` ✅ · the same tree decides the same on every host ▶ `ua-three-hosts` ✅
- **Cover by query (EQS):** take cover, fall back, flank, or find a firing position. A lost target is flanked or a new firing point is
  found. ▶ `ua-attack-approach` ✅
- **Peek and fire:** hide, show himself, aim if the target is seen, fire, hide again. A firing spot gets "burned" when used too much,
  and he bounds to the next cover. He reloads in cover. ▶ `bt-window-duel` ✅
- **Danger crossing:** he holds short of a road someone is watching and rushes across once it is clear. It is built both as a behaviour
  tree and as a blueprint. ▶ `ua-danger-crossing` ✅ (`-bp` for the blueprint)
- **Weapon choice per shot** from effectiveness, ammo and range band. ▶ `ua-weapon-choice` ✅
- **Injury:** ok, wounded (slower), incapacitated (cannot move or fire; bleeds out in 120 s; no longer a target) and dead.
  ▶ `ua-casualty-care` ✅
- **Revive:** one action puts a dead, incapacitated or wounded man back in the fight — full health, wounds / stun / his own fire cleared, move and fire
  back as his type allows; the Unit form's heart-pulse button beside Strength, `POST /entities/{id}/revive`, or a scenario's `revive` action; any node,
  answered by the owner of his Health (CE-11061, [Injury States §9](DESIGN_Injury_States.md)). Typing a Strength number sets only the number (R-11021).
  ▶ `ua-revive` ✅
- **Under fire:** a soldier moving under fire runs crouched, drops prone at a near miss, stays down while pinned, and rushes on when the
  fire stops. ▶ `uf-alone-under-fire` ✅ · 🚧 crawling from the open to the nearest cover (`rf-pinned-in-open`)
- **Lying down at a wall (CE-3568):** a man who goes prone where his lying body (head, forearms, rifle ~1.2 m ahead, legs ~1 m behind) would lie through a wall is pushed back (keeping his facing), else turned along the wall (not when aiming), else kept crouched and reported (`StanceStatus.ProneBlocked`). ▶ ✅ `bt-prone-wall-push-back` · ✅ `bt-prone-wall-turn` · ✅ `bt-prone-alcove-stays-crouched` · ✅ `bt-prone-berm-post` (a post behind a berm lower than his eye is not shifted: his arms and rifle rest on it — [DESIGN_Prone_Clearance §7 A-16](designs/behaviours/DESIGN_Prone_Clearance.md))
- **Who breaks and who holds:** militia break under fire, regulars hold (▶ ✅ `ts-fire-discipline`); the Coward breaks, the Waverer gives up, the Fanatic never does (▶ ✅ `ts-house-defenders`) — both re-run `2026-12-07`.
- 🚧 **Being hardened:** an area's guard firing first at a man closing in (`ia-area-defend`) · defenders grenading a man who hugs their wall (`rf-wall-hugger`)
- **Reflexes without orders:** a soldier with no task still reacts to fire by his type's standing orders (SOP); one stamped inert does
  not. A civilian ordered to stand still is frightened all the same. ▶ `df-lone-soldier-reflex` · `df-civilian-ordered`
- **Grenade or rifle:** against a man behind sandbags, the grenadier closes in and lobs a grenade while the rifleman fires.
  ▶ `ua-grenade-or-rifle` (in-process rail ✅, no live check)
- **Sentry:** a sentry watches his sector, notices a man creeping up behind him and turns to face him. ▶ `ld-sentry-surprise-360` ✅
- **One soldier, the whole kit:** a rifleman on a street with his own rules of engagement and drill, against three hostiles.
  ▶ `ua-universal-soldier` (in-process ✅; the live check is blocked by CE-2243)

## 6. The squad

- **The leader commands only through orders.** Phases move on when conditions are met: the covering men have fired, the movers are in
  cover.
- **React to contact:** assault, break contact, hold or rescue, chosen by utility. A far contact is closed by fire and movement.
  ▶ `uf-squad-under-fire` ✅
- **After a broken contact** (CE-2466): the squad remembers the ground each enemy covers (its side's `UnderFire` knowledge, which ages), rallies and
  reports (LACE + SPOT), never assaults frontally a force it broke from without 3 : 1, stays out when no longer fit, holds short of covered ground
  and bounds along a route priced round it. ▶ `uf-corner-fight` ✅
- **Fire and movement:** one half suppresses while the other rushes up to 15 m to cover, by halves or in buddy pairs.
  ▶ `ua-fire-and-movement` ✅ · `ua-fire-and-movement-pairs` ✅
- **Bounding overwatch:** one half moves while the other watches, and the watchers open fire at contact. ▶ `ua-bounding-overwatch` ✅
- **Fire distribution:** the leader spreads the squad's fire over the targets it has seen, at most two men per target.
  ▶ `ua-fire-distribution` ✅
- **Crossing a road:** security first, one pair at a time, far side secured, security last. Contact during it turns into a firefight.
  ▶ `ua-squad-danger-crossing` ✅ · `-contact` ✅
- **How to cross** (cross, bound or hold): open ground means bounding. ▶ `ua-squad-bound-open-ground` ✅
- **March:** the man nearest the goal leads, and laggards catch up. ▶ `ua-squad-march-loose` ✅
- **Casualty care:** a man goes down, covering fire starts, and the medic (never the leader) drags him to cover. Under heavy fire nobody
  goes until it slackens. ▶ `ua-casualty-care` ✅ · `-heavy` ✅
- **Succession:** a downed leader hands over command; the medic is skipped. ▶ `ua-casualty-care-leader` ✅
- **Carry:** only the incapacitated are carried. The carrier is slow, cannot fire, and drops the casualty alive if he is hit himself.
- **Embark and disembark** vehicles and helicopters. ▶ `uc-convoy-hit` ✅ · `ua-air-assault` ✅
- **Drills by recipe:** react to contact, suppress and flank, take cover, march in a wedge — small library scenarios that show one drill
  each. ▶ `tt-suppress-flank` · `tt-react-contact` (recipes, in-process rails ✅)
- **Standing orders (SOP):** the same fire makes one squad drop to cover and another march on through it, by their SOP. ▶ `sop-demo`

## 7. Platoon and command chain

- *(added `2026-11-17`)* **NATO symbols on the map for every unit** — squad, platoon, company and battalion, real or stochastic: the symbol
  is worked out from what the unit is made of (riflemen ⇒ infantry, tanks ⇒ armour), in its side's frame, drawn in the unit card's left cell or
  alone at the unit's centre with one echelon per zoom band, and in the ORBAT tree; one layer switch turns it on or off. A man or a vehicle never
  gets one. (agg-ui, CE-8608…CE-8611, [DESIGN_Unit_Symbols](UX/DESIGN_Unit_Symbols.md); rails `UnitSymbolDeriverTests`, `SymbolRendererFrameRail`) — shown in the
  stochastic-unit scenarios
- **Platoon march:** squads in columns, with one held back. ▶ `sl0-platoon-march` ✅
- **Platoon bound:** one squad supports while another moves to the objective. The platoon freezes both squads on contact and resumes when
  it is gone. ▶ `cc-platoon-bound` ✅
- **Platoon attack on an area,** objective by objective: base of fire 120 m off, a bound to a flank, fire lifted, the building cleared or
  assaulted through, then consolidate. A failed assault hands over to the reserve; a casualty calls the reserve. ▶ `pc-attack-dry` ✅
- **Platoon defence against a platoon attack,** AI on both sides. ▶ `pc-defend-house` ✅
- **Reports up the chain:** contact, SPOT (what was seen: vehicle, air defence, a mortar heard launching), SITREP, and requests for fire
  support or reinforcement. Nothing is sent without a report behind it.
- **The HQ answers:** air defence near the point → the strike plane on it first; otherwise the attack helicopter searches the point;
  otherwise the battery fires. A reinforcement request sends a free unit, never the one asking. ▶ `uc-request-chain-dry` ✅ ·
  `uc-reinforce-dry` ✅ · `uc-a10-zu23-dry` ✅
- **The flagship:** a convoy, an IED, an ambush round a corner, a spotter and a mortar, a ZU-23, an HQ with air and a reserve, and
  civilians, all in one battle on demo-city. ▶ `uc-urban-battle` ✅ (every check passes, re-run `2026-12-07`) — the IED, the dismount, the mortar,
  the remount

- *(added `2026-11-16`)* **A company assault under fire,** suppression first: the base of fire takes a covered building on the line of
  fire and opens up; mortars fire a sustained mission and a smoke screen; the assault crosses under smoke and is ordered forward again if its
  approach fails; a spent assault is relieved; IFVs fire on reported posts they cannot see; a drone team scouts and strikes; phase lines have
  deadlines. Three versions of the battle: the plan works, it stalls (the reserve is committed), or the defence collapses.
  ▶ `cc-battalion` ✅ · `cc-battalion-stall` ✅ · `cc-battalion-collapse` ✅ ([DESIGN_Assault_Under_Fire](designs/group-maneuvers/DESIGN_Assault_Under_Fire.md), CE-2436)

- 🧪 *(2026-11-22 … 24)* **An LLM in a commander's seat — opposing-force tactics from a language model** ([DESIGN_LLM_Commander](designs/llm-commander/DESIGN_LLM_Commander.md); CE-4676, CE-4679, CE-4680, CE-4681, CE-4683, CE-4684):
  - **The seat:** a platoon commander's orders come from a MIND — scripted, an outside agent over HTTP, or a language model HROT calls itself (an Ollama-style chat server) — while his squads fight with their own AI. ⛔ No ground truth: the mind gets only what was reported to him.
  - **What he is told:** a mission brief (task, purpose, constraints, time), his squads' orders and progress, the objectives his side may see, the enemy as reported (size, activity, equipment, age, confidence), and per named place what sees it, its cover, vehicle reach and walking minutes — places by name, never coordinates; ≈ 1 500–3 500 tokens per call.
  - **What he decides:** ONE schema-checked decision per cycle — assessment, intent, orders (the platoon plays or squad orders, each with start / complete / abort conditions), up to three contingencies HROT carries out on its own between decisions, and when to decide next. A bad decision is repaired once, else the squads CONTINUE; every prompt, answer and applied order is logged beside the recording.
  - **The clock:** held while the model thinks (development), or running on with stale decisions refused (continuous, 📐 L-4).
  - **Proven so far** with a small, fast model (Haiku at the lowest effort, standing in for a local 7–8 B model): it beat Red's defended house (`llm-platoon-attack` ✅ 6/6), two LLM commanders fought each other (`llm-platoon-duel` ✅ 10/10), and a company commander led three AGGREGATED platoons that split into squads on contact, still commanding them after the split (`llm-company-aggregated` ✅ — CE-4685, CE-4686): the company hears its platoons' sightings relayed up with their source and age, sees each platoon's role in a running play, and its base of fire stands at the support position and fires on the objective even after its platoon splits. ⏳ A real local model on a laptop GPU (L-3b) is next.

## 8. Buildings and close quarters

- ✅ *(2026-11-18)* **Glass windows** — a window has a pane: rounds crack it, then break it, and a soldier firing out through a closed window
  shatters it with his first shot; blast and nearby fragments break panes too. ▶ ✅ `gw-shoot-the-window` (the pane breaks; the cracks are `WindowDamageTests`, CE-6542) · ✅ `gw-fire-out`. ⏳ the glass drawn
  on our map (ui, CE-5034) ([DESIGN_Glass_Windows](DESIGN_Glass_Windows.md))
- 🚧 *(2026-11-18)* **Editing baked-in buildings** — removing a building that came with the terrain is built (the merge, CE-5027); ⏳ its doors and
  damage following, making an imported block enterable / adding a door, the toolbar tools and "Save terrain as" (CE-5028…CE-5031)
  ([DESIGN_Terrain_Base_Edits](DESIGN_Terrain_Base_Edits.md))

- **Doors:** a mover routes round a locked door and opens a closed one on the way. A locksmith unlocks a door. ▶ `bt-doors` ✅
- **Blast and fragments inside buildings:** fragments hit the body parts the stance exposes, so a prone man survives a grenade that
  wounds a standing one. A roof burst spares the floor below. ▶ `bt-grenade-posture` ✅ · `bt-mortar-roof` ✅
- **Throws and mortar rounds fly a real arc.** A door inside the lethal radius is breached.
- **Window duel:** each side fights from windows and cover points on each storey. ▶ `bt-window-duel` ✅
- **Room entry:** the squad stacks beside the door out of the window's view, breaches, and enters one man at a time to its points of
  domination. ▶ 🚧 `bc-room-clear` (being hardened)
- **House clearing:** a squad clears a house room by room from its front door, the fire teams taking turns, the civilians inside spared.
  ▶ `bc-house-clear` ✅
- **Defending a house:** defenders take window and roof posts and open fire as the enemy crosses their sector. ▶ 🚧 `sq-defend-house` (being hardened)

## 9. Vehicles and armour

- ✅ *(2026-11-18)* **A vehicle shows its damage** part by part (a destroyed track, a jammed turret, a burning engine deck), knows HOW it was
  killed (a thrown turret is catastrophic), opens its rear ramp for a dismount, and drives blacked out at night under its SOP — see §1b.
  ▶ ✅ `va-tank-kill-kinds` · ✅ `uc-convoy-hit` · ✅ `va-lights-night`
- ✅ *(2026-11-18)* **A move that cannot finish now says so** — an unreachable target fails instead of freezing the unit; a disabled vehicle
  stops running its route; a bike starting from a standstill no longer reports "blocked"; **vehicles slow and yield for animals** on the road
  (CE-3458, CE-9023, CE-3452, CE-3457)

- **3-D armour hits:** the face that is hit comes from where the round arrives (a steep or top-attack round hits the roof). Each face
  has its own armour against each penetrator. A round over the roof misses. ▶ `ua-drone-shelter` ✅ (a roof hit)
- **The weapon picks the round:** the cheapest round that is enough for the target. Switching rounds costs a reload.
  ▶ `ua-tank-ammo`
- **Guided missiles:** command, fire-and-forget and IR guidance, top attack, minimum range, no firing on the move.
  ▶ `ua-javelin-lock` ✅
- **Weapon choice per shot:** the TOW at the tank, the 25 mm at the man. ▶ `ua-weapon-choice` ✅
- **Fight from cover:** a vehicle hides, shows itself, fires and withdraws. How long it stays exposed depends on the threat's aim time.
  It reverses back to the same hide, or scoots to a new one. ▶ `ua-tank-corner` ✅ · `ua-technical-scoot` ⏸ (CE-2232)
- **Stand-off:** a 25 mm IFV kills RPG men at 300 m and more without being touched. Up close, an RPG hits it. ▶ `ua-ifv-standoff` ✅
- **Hull-down platoon:** four tanks attack over a crest in alternating pairs, one round per exposure, then back down.
  ▶ `ua-hill-attack` ✅
- ⏳ **MISSING (CE-4993, R-4400): vehicle-unit tactics** — a vehicle platoon's own move in formation, attack by bounding overwatch on any ground, defend from battle positions, delay, support by fire, contact drills and the mechanised overwatch of its dismounts. Today only the crest attack above and the road convoy exist; the other platoon plays are infantry plays and are not used for vehicles.
- **Anti-tank infantry:** an RPG man moves from window to window; a TOW gunner holds his sight on the target for the whole flight.
  ▶ `ua-rpg-window` ✅
- **Convoy under attack:** a carrier hit with troops aboard pushes through. A stopped carrier unloads its squad, and the squad fights.
  ▶ `uc-convoy-hit-ifv` ✅ · `uc-convoy-hit` ✅
- *(added `2026-11-10`)* **Shoot and scoot by the numbers:** an exposure lasts long enough to fire once; each gun declares a real aim time
  and spread (M256 0.3, 2A46 0.4, M242 0.5 mil — estimates); a firing point is never inside the weapon's minimum range; the vehicle turns
  to bring a limited-arc mount onto the target. (R-2086; CE-2430, CE-2431, CE-2432) ▶ `ua-technical-scoot`
- **Possessed weapons fire:** a player in a technical's heavy machine gun hits people; a possessed ZU-23 fires. (CE-1299, CE-2317) ✅

- *(added `2026-11-16`)* **Motorcycles:** bikes ride off-road by surface (open ground, scrub, forest), carry a rider and a pillion who
  fires while riding, and run three plays — a drive-by, a parked bomb on a timer, and a swarm raid from all sides. A **grey-zone dash** past
  drones: riders listen for them (riding dulls their hearing), break hard when one dives, and dismount at the edge.
  ⏳ no live demo yet ([DESIGN_Motorcycle](designs/vehicle-tactics/DESIGN_Motorcycle.md), CE-4621)
  ▶ feature scenarios (R-4277): `ua-moto-drive-by` ✅ 6/6 · `ua-moto-drive-by-grenade` ✅ 6/6 · `ua-moto-parked-bomb` ✅ 9/9 · `ua-moto-swarm-raid` ✅ 11/11 (the pillions engage the post on their own within 60 m, CE-3454 / R-2136) · ⏳ the grey-zone dash, no scenario yet ([DESIGN_Motorcycle](designs/vehicle-tactics/DESIGN_Motorcycle.md), CE-4621)
- *(added `2026-11-17`)* **A vehicle checkpoint:** a squad mans it on an approach road — a stopper at the stop line, two searchers, a machine gun
  and the rest behind at a stand-off worked out from the expected bomb. It judges each vehicle by its TIME to the stand-off: a car that slows on the
  signal is routine; one that ignores it is a threat and is laddered — a warning shot, disabling fire at the engine, then lethal fire, skipping a rung
  when time is short. A stopped car's people are told out, hands up, and they and the car (its boot) are searched, then let go — or held if something
  is found; a released car boards its people and drives on, waved through. A civilian car on any errand STOPS ON ITS OWN at the signal (a car on a ram never
  does). ▶ `cp-civilian-stops` ✅ (its route runs straight through the checkpoint: it stops, is searched, drives on) · `cp-routine-car` ✅ · `cp-vbied` ✅ (a car bomb that will not stop is hit and stopped short) · `cp-compliant-bomber` ✅ (a bomber
  who stops and sets it off as the searchers come — the price of a search) · `cp-moto-attack` ✅ (two men on one bike: a threat, no engine rung)
  ([DESIGN_Checkpoint_And_Ramming](designs/vehicle-tactics/DESIGN_Checkpoint_And_Ramming.md), CE-4622)
- *(added `2026-11-17`)* **Vehicles hurt the people they hit,** by speed and weight; a ramming car does not swerve for its target, and its ram is a
  lethal act once it is in its last 50 m, where it drives the straight line — through a weak barrier, not round it. ▶ `cp-ram-barrier` ✅ (through four barrels, then fired on)
- *(added `2026-12-23`)* **Vehicles do not pass through each other** — by rule, not a physics engine: a vehicle that drives into another stops at its bumper and both
  are damaged; a tank or IFV drives OVER a light car (≤ 3.5 t) without stopping or a scratch and leaves it crushed flat; a bulldozer shoves a lighter vehicle
  out of its way (it stalls when the car meets a wall or another vehicle). A moving building (a lift, a train, a ferry) stops at a vehicle the same way, pushes
  a man out of its way, or crushes him when there is no room. ▶ `vv-tank-crushes-car` ✅ · `vv-dozer-pushes-car` ✅ · `vv-car-rams-truck` ✅
  ([DESIGN_Vehicle_Collisions](designs/vehicle-tactics/DESIGN_Vehicle_Collisions.md), CE-5076; moving buildings: [§7.10a](designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md), CE-3610)

- 🚧 *(added `2026-11-17`)* **Road convoys:** a column of vehicles that never splits — every follower drives the LEAD's actual path at a spacing
  measured along it, never passes the vehicle ahead, stops with it, and the lead slows when the tail falls back. Off the road net it drives our own
  route (off-road → the road in its lane → off-road); SUMO's cars treat the whole column as one obstacle, so none cuts in. An attack or a new order
  breaks the column at once and each vehicle's own drill takes over. ▶ `cv-offroad-join-leave` ✅ · ⏳ `cv-red-lights`, `cv-no-cut-in`,
  `cv-blocked-road`, `cv-ambush`, `cv-mode-1-to-2` · ✅ in SUMO traffic the escort has its beacon and siren (red lights ignored at the front; a queue at a red holds it until green)
  ([DESIGN_Road_Convoy](designs/vehicle-tactics/DESIGN_Road_Convoy.md), CE-4631)

## 9b. Minefields *(🚧 being built now by the `terrain`, `behaviors` and `ui` lanes, `2026-11-16` — [DESIGN_Minefields](designs/minefields/DESIGN_Minefields.md), CE-4624)*

- 🚧 **A minefield is one object:** an outline, a mine type (anti-personnel, anti-tank or mixed), a spacing and a row direction. Thousands of
  mines are worked out from it, the same on every computer, never stored one by one.
- 🚧 **Stepping on a mine:** a man sets off an anti-personnel mine; an anti-tank mine needs a vehicle's weight and hits it from below. A mine
  goes off once. ▶ `mf-strike-and-halt` ✅ (a patrol strikes an unknown field: one blast, a man hurt, the patrol halts, the cells round it suspected) · *(`2026-11-17`)* ⭐ each man now BACKS OUT along his own footprints (MR-5, behaviors — the breadcrumbs are terrain's; ⏳ the scenario's re-run with the back-out is the lane's next report) · `mf-at-vs-vehicle` ❌ (a man crosses an AT field unharmed and a tank sets one off and stops — but the burst does not hurt the tank and hurts the man 35 m off: the AT mine's effects, terrain)
- 🚧 **Each side knows only what it has learned:** a strike makes the area round it SUSPECTED; engineers sweep it slowly and mark the cells
  clear or mined; a marked field is known to everyone who sees it; your own fields are known from the start. The knowledge is saved, replayed
  and shared by the whole side. ▶ `mf-recon-and-mark` ✅ (an engineer traces an unknown field on swept-clear cells only and marks it) · ⏳ `mf-side-knowledge-replay` (waits on the knowledge save entry)
- 🚧 **Routes avoid what the side knows,** and go through only when there is no other way — then the squad halts and calls the engineers.
  ▶ `mf-no-way-round` ✅ (a march halts short of a known field, never crosses it, calls the engineers) · ⏳ `mf-route-around` (waits on route pricing)
- 🚧 **Clearing a lane:** a mine-clearing tank with a plough or flail, or a line charge, cuts a marked lane; the company's breach play covers
  it with fire and smoke, and the squads cross in single file. ▶ ⏳ `mf-clear-lane-and-cross` (waits on the swath clear)

## 10. Drones, aircraft and air defence

- **FPV drones** search for a target, dive on it and hit the first thing in their path. A roof or deck shields what is under it.
  Vehicles hear the drone and hide under cover. ▶ `ua-drone-shelter` ✅
- **Air attack:** level bombing released on the weapon's cue, gun and rocket runs that lead the target, and a door-gun orbit that
  reverses when a gunner is shot. No weapon is used if its blast would catch a friend or a neutral. ▶ `ua-air-attack` ✅ · `ua-air-strike` ✅
- **Air defence:** SAMs and AA guns fire at the newest aircraft. Aircraft can be hit, and they fall. On a missile warning they drop
  decoys and break away; an IR seeker can be fooled. ▶ `ua-air-defence` (the flares and the re-attack: demo pending)
- **Air assault:** troops ride the helicopter, get out only once it lands, and it lifts off after the last man. ▶ `ua-air-assault` ✅
- **Air rescue:** a medic carries a downed pilot to a helicopter. ▶ `ua-air-rescue` ✅
- **Ejection:** a pilot ejects on his own when his aircraft drops to 20 % health or is wrecked. He lands, moves at least 100 m away and
  goes prone. ▶ `ua-eject` (the demo orders the eject; a shoot-down demo is pending)
- **Airfields and runways** *(added `2026-12-22`, CE-13131…13138 — [DESIGN_Airfields_And_Runways](designs/air-attack/DESIGN_Airfields_And_Runways.md))*: draw
  a runway as a scenario feature (a line and a width) — the ground is graded and paved, with a parking pad at each end. A parked plane given any task taxis
  to the runway end into the wind, takes off, flies the task; told to land it joins a 3° approach, lands, goes round if something is on the strip, brakes and
  taxis to a free spot. Several aircraft share one runway without a tower: each claims its spot and its turn on the runway (landing first), like soldiers
  claiming cover. ▶ `af-takeoff` · `af-landing` (both also on a cluster) · `af-go-around` · `af-wind-east` · `af-wind-west` · `af-ground` ✅ ·
  🚧 aircraft that return home by themselves, the HQ's sorties and turnaround, helicopters at the field, runways from OpenStreetMap (aero lane)
- **Command chain with air:** the HQ sends the strike plane at nearby air defence first; otherwise the attack helicopter searches the
  point. ▶ `uc-a10-zu23-dry` ✅ · `uc-request-chain` 🟡

- *(added `2026-11-16`)* **A realistic FPV pilot:** the drone dives on what its camera saw a moment ago, with the operator's delay, so a
  vehicle that turns hard at the last second can make it miss — though rarely by more than the warhead's wounding radius. ▶ `ua-drone-shelter` ✅
- *(added `2026-11-16`)* **Shooting drones down:** an anti-drone shotgun, machine guns, cannon, air defence, and any rifle at close range;
  the gunners stand and fire, everyone else takes cover. A scenario setting, the fibre-optic share (default 100 %), decides which drones a jammer can down: the drones it names as radio-guided lose their link inside an enemy jammer's bubble and come down where they are, the fibre-guided ones fly on (`header.world.FibreOpticShare`; the draw is fixed per drone). (CE-13022; shown in `cc-battalion`) ▶ ✅ `front-fibre-vs-jammer` · ✅ `front-radio-vs-jammer` (no editor row yet - NOTE to ui)
- *(added `2026-12-20`)* **Fire discipline against small drones** (R-4420): only an attacking drone is fired on, by the drone gunners inside 100 m; a recon drone is hidden from and reported, never shot at — see §2c The modern front. 📋 Coordinated strikes, autonomous swarms and drones inside buildings are designed there too.
- *(added `2026-11-15`)* **A radar SAM site:** a search radar finds aircraft, a tracking radar guides the missiles; aircraft get a radar
  warning when they are painted. ▶ `sam-site` ✅ (3 of 3, the same at 1, 4 and 8 threads) ([DESIGN_Radar_SAM](designs/air-attack/DESIGN_Radar_SAM.md))

- *(added `2026-11-17`, `air` lane — [DESIGN_Air_Combat](designs/air-attack/DESIGN_Air_Combat.md), CE-4647)* **Jets that hold their altitude and
  never fly into the ground:** a cruise leg holds one altitude over the hills; an automatic ground-collision recovery (Auto-GCAS) pulls up from a
  dive, inverted or not, and turns away from a ridge too steep to climb. ▶ `ac-cruise-altitude` ✅ · `ac-gcas-ridge` ✅ · `ac-gcas-inverted` ✅ ·
  `ac-gcas-steep-ridge` ✅ · `ac-map-edge` ✅
- *(added `2026-11-17`)* **Missiles that can be beaten:** a missile boosts, coasts and slows; a pilot drags it out of energy far out and beams it with
  flares or chaff near, or breaks hard at the last moment; a radar missile loses a low, beaming target. A late pilot is hit. ▶ `ac-ir-defeated` ✅ ·
  `ac-ir-hits-late` ✅ · `ac-two-missiles` ✅ · `ac-radar-chaff-beam` ✅ · `ac-sam-dodge` ✅ (a jet in transit beams the SAMs) · `ac-sam-dodge-route` ✅
  (the same on a route — it resumes the route where it was) · `ac-attack-evades` ✅
- *(added `2026-11-17`)* **Dogfights:** an F-16 and a MiG-29 merge, then fight with missiles (only inside the weapon's zone, one at a time) and the
  gun (it leads a turning target); out of weapons or hurt they leave. Skill decides: an Ace beats a Rookie. A combat air patrol finds bandits by radar
  and splits them between the wingmen. Lapses break a stalemate. ▶ `ac-dogfight-1v1` ✅ · `ac-skill-decides` ✅ · `ac-guns-drone` ✅ ·
  `ac-guns-turning` ✅ · `ac-head-on-shot` ✅ · `ac-winchester` ✅ · `ac-after-disengage` ✅ · `ac-after-the-kill` ✅ (the fight over, he circles where he is) · `ac-cap` ✅ · `ac-stalemate-lapse` ✅ · `ac-dogfight-2v2` ✅ (a gun hit, two
  kills; rounds now meet aircraft beyond a small terrain) · on a `--mode all` cluster the jets fight (merge, all missiles, a turning fight) —
  21 / 21 `ac-*` pass (`2026-11-17`)

## 11. Indirect fire

- **Fire solutions:** a low arc at the lowest charge that clears the ground, else a high arc, else the mission is refused. Dispersion is
  deterministic.
- **The observer adjusts** from 800 m down to 50 m by watching one gun's bursts, then calls fire for effect.
- **Battery play:** time on target (every round arrives together), and converged, parallel or open sheaf.
- **Danger close:** a friend within 600 m refuses the mission unless it is ordered danger close.
- ▶ `ua-indirect-fire` ✅ shows all four as vignettes. A **spotter** picks his own target and runs the mission ▶ `uc-request-chain` 🟡

## 12. Weapon systems and airborne

- **Weapons are entities:** a sentry gun, an M2 that is set up and manned, a Javelin that is carried, a Kornet team. Kill the gunner and
  the gun goes silent; weapons can break. ▶ `ua-weapon-systems` ✅
- **Brain and muscle:** the behaviour names the target; the weapon picks mount, round and rules of engagement; the muscle slews and fires.
  A person fires only within 75° of where he faces, or turns first.
- **Fast rope:** eight men rope onto a roof in under 8 s and form a ring. ▶ `ua-fast-rope-roof` ✅
- **Parachute:** a stick of eight jumps from a release point upwind, lands near their points and assembles. ▶ `ua-airborne-drop` ✅
- **Canopy routes:** a jumper under a steerable parachute flies a drawn route, turns into the wind to land, and drops the waypoints he can no longer reach. ▶ `ab-canopy-route` ✅ · `ab-route-headwind` ✅ · `ab-too-high` ✅ · `ab-route-shot-at` ✅
- **Parachute teams:** four men fly one route as a stack, from a high opening or a long free fall, land beside each other and assemble. ▶ `ab-haho-team` ✅ · `ab-halo-team` ✅
- **Transport aircraft drop:** a C-130 flies a drop run and releases vehicles over its ramp under cargo parachutes, then men by its side doors; the squad frees the vehicles, mounts, drives off and clears a house. ▶ `ab-c130-static-line` ✅ · `ab-c130-heavy-drop-raid` ✅
- **Going home:** a plane out of ammunition returns to its airfield, lands, parks and is rearmed, and diverts when its runway stays blocked; helicopters park at a free spot. ▶ `af-sortie` ✅ · `af-divert` ✅ · `af-heli-park` ✅ · `af-hq-sortie` ✅
- **Air show:** a jet flies loops, rolls, half Cubans, split-S, knife-edge and upside-down passes named on its route's waypoints, with coloured smoke switched there; a flight leader runs a whole programme in formation - loop in a V, head-on crossing, heart, diamond roll, five-way burst - all on the second and never closer than 9 m. The figures are written in the scenario file; no editor for them yet. ▶ `as-solo` ✅ · `as-trio` ✅ · `as-full-show` ✅
- **Falling hurts** above 6 m/s.

## 12a. Simulated devices — a trainee's equipment with its own logic and HUD *(added `2026-11-28`, extended the same day — [DESIGN_Simulated_Devices](designs/devices/DESIGN_Simulated_Devices.md))*

⭐ How to use one in the editor today: open a scenario where a man carries a device (`scenarios/demos/devices/`), right-click him ▸ **Possess (FPS)**,
press **B** (Shift+B back) to bind your view to each device he operates, then click its HUD buttons or use their hotkeys; hold the right button to look.

**The framework** *(SD-S1, SD-S5v)*
- **A device is an entity of its own type**, carried in a man's kit, pre-mounted in a vehicle station his seat operates, or stacked on another device;
  its logic runs on its own brain every frame, PAUSED OR NOT, writing only itself. ▶ ✅ `dv-vehicle-station` (the observer HMMWV's rangefinder, worked
  from the commander's seat)
- **Buttons by name, menus and modes:** MENU / SELECT / MODE step the device's own state; a press reaches only the device the view shows.
  ▶ ✅ `dv-menu-and-modes`
- **A clickable HUD — the virtual panel** *(§3.13e)*: the device's buttons are chips on its HUD with their hotkeys; with the cursor free he CLICKS one
  (or presses its key, or the gamepad's button) — the same press on the device, through the same panel input a physical replica uses; holding the
  right button looks around. Input travels as CHANGES only, from any source, merged by the device. ▶ ✅ `dv-menu-and-modes-click` (exactly the rows of
  the press run)
- **The gamepad** *(SD-S2a)*: sticks and buttons are keymap rows like the keys — the left stick walks him, and through a device the sticks are its axes.
- **Views bound to a device:** the view shows ONE device's HUD; switching re-binds it; a viewed hand-held device is raised (the held item).
  ▶ ✅ `dv-switch-devices`
- **Operated through the REAL UI** *(CE-1994 … CE-1997)*: a person's input injected into the window (hidden under xvfb) — possessed from the unit's map menu, B binds the
  designator, the HUD's POWER and CODE keys operate it through the station, the encoder and the hop to the simulation (CE-1993's path). ▶ ✅ `dv-hud-click` (windowed run)
- **Operating in pause:** the world stands still while he works the menu and takes a range (a PREVIEW, never acted on). ▶ ✅ `dv-paused-operation`
- **Reviewed as it was:** the paused run's review shows the device's recorded state as live. ▶ `dv-replay-hud` (the HUD text read back in the
  review: ⏳)

**The devices**
- **Laser rangefinder** *(SD-S1)*: ranges what he looks at — three marked men read 200 / 450 / 900 m and the man it met is named. ▶ ✅ `dv-range-targets`
- **Binoculars** *(SD-S1)*: zoom steps 5× / 7× / 10×, a mil reticle true to the zoom. ▶ ✅ `dv-switch-devices`
- **Laser target designator** *(SD-S5c)*: POWER · LASE · CODE · RANGE; a coded beam with a 60 s duty limit and a cool-down; no designation in pause (a lase
  pressed there waits for time to run). ▶ ✅ `dv-ltd-procedure`
- **Drone ground station** *(SD-S2c, SD-S2d)*: flies a paired drone — take-off, hand flight on the sticks, hover, land, return home — through the station,
  never by possessing the drone; the radio link fades with range and is cut by an enemy jammer, then the FAILSAFE hovers, flies home and lands; ONE
  battery per drone, frozen in pause; the camera rides the drone; its on-screen display shows battery, link, height, speed, distance home, LINK LOST.
  ▶ ✅ `dv-drone-fly` · `dv-drone-paused` · `dv-drone-jammed` · `dv-drone-battery-out` · `dv-drone-camera`

**Devices together** *(SD-S5b)*
- **Linked devices:** a rangefinder SENDs its target to the device it is linked to, which shows an arrow toward it. ▶ ✅ `dv-linked-target` ·
  `dv-ltd-linked` (into the designator)
- **Stacked devices:** a device mounted on another turns with it — one look drives both. ▶ ✅ `dv-stacked-devices`
- **A laser-guided bomb on the trainee's designation** *(SD-S6b)*: an A-10's GBU-12 homes on the spot he lases when its code matches the bomb's;
  on a wrong code, or with no lase, it falls ballistically on the strike point. ▶ ✅ `dv-ltd-guided-bomb` · ✅ `dv-ltd-wrong-code` · ✅ `dv-ltd-no-lase`
  (re-run `2026-12-07`)

**The trainee station screens** *(trainee design §19 / §19a, ui — CE-4754 / CE-4755)*
- **Self-training through the real screens:** log in with military id + PIN (T1, a wrong PIN refused with the service's reason), the skill areas
  (T2, the proficiency bar), the plan with its ★ recommendation and locked steps (T3), the briefing with how he is judged (T4), the debrief after
  every run with the proficiency change, Repeat · Next (T6), and his weekly progress with indicator trends (T7) — one set of screens over a port
  (`ITrainingStation`), drawn by the editor's station today. ▶ ✅ `tr-station-screens` (windowed: typed log-in → Train → N-1 → Open briefing →
  Start) · ✅ `tr-station-screens-bad-pin`
- **Start self-training from the idle Start surface** (CE-4814 S-1): a *Self-training…* button (blue person-rifle, after *Open recording…*; tooltip names the desk) binds the editor's desk to seat 1 and shows the T1 log-in; greyed with its reason where there is no training host. ▶ ✅ `tr-start-self-training` (windowed: `ui command scenario.close` → Start-surface click → typed log-in → N-1 → Start → give up → debrief → log out) + the Start-surface frame rail; log-out lands on the T1 log-in page (the desk waits for its next trainee); ⭐ T1's *Close the station* (bottom-left, ST-6) closes seat 1 and shows the Start surface again (refused while a run is active) — also before a log-in; proven in the same scenario
- **The HUD indicator bars** (T5): his evaluation macro's `hud: true` indicators as ICON · name · bar · value, top-left, coloured green → orange → red
  between their GOOD and BAD marks — the same bar rule on the screens. ▶ ✅ `tr-nav-hud`
- **The end of a run has ONE owner per station** (`IStationFlow.OnEnded`): a self-training station's own debrief, else the end-of-run summaries as
  before. ▶ ✅ `ThePlayersSummaryOpensAtTheEndTests` unchanged

**The marksmanship debrief, the aim gizmo and the shot replay** *(marksmanship design §5c–§5e, ui — CE-4805 / CE-4807 / CE-4808; trainee §19a.3)*
- **A self-trainee picks what he holds:** the T1 log-in lists the station's rack (tick · kind icon · name · id, nothing ticked by default); the ticked replicas ride every Start's self check-in and the man spawns with the replica's device and weapon; T4 shows "Your weapon: …" or the amber "none". ▶ ✅ `tr-mk-debrief` (ticks R-V01 and fires ten rounds) · frame rails `T1b_*` / `T4_WeaponLine_*`
- **The marksmanship debrief (T6 body):** per target points, hits, group and the face's real picture (sharp, 1600 px/m) with the holes numbered at their face x / y, the group circle, Show aim; the indicator table (score · group · … from the saved attempt's measures); a hole's card; ◀ ▶ through targets and shots. ▶ ✅ `tr-mk-debrief` (M-2: 87 points, the table's values = the saved indicators, the states) · ✅ `tr-mk-debrief-holes` (M-1, 15 rounds: every hole within 2 px of its face position, zoomed and whole face)
- **The aim gizmo:** aim traces and numbered holes in 3-D, coloured before / at / after the shot by the record's own `ShotIndex`; hidden from the trainee during a live run, shown in the review. ▶ ✅ `mk-gizmo-visibility` · ✅ `tr-mk-debrief` (the review shows ten holes)
- **Watch replay from the debrief:** the whole run, a target's string, or Seek on a shot (its `FiredAt` − 2 s); Back to the debrief returns to the same state. ▶ ✅ `tr-mk-watch-replay` · ✅ `tr-watch-replay`

**The rifle device** *(SD-S7, backend — CE-4783 / CE-4784)*
- **A trainee's rifle, through the whole chain:** the device has a TRIGGER and a MODE lever (SAFE · SINGLE · AUTO); its view opens in WEAPON mode
  (the mouse aims, LMB is the trigger, P switches to POINT); the man's own brain fires HIS rifle along the device's bore line as a HUMAN shot — no
  simulated spread: his hold is the only error, and STEADY on the HUD measures it. A press on SAFE or in a pause fires nothing.
  ▶ ✅ `dv-rifle-crosshair` (also under the parallel checks; the same golden at 1 / 4 / 8 threads) · ✅ `dv-rifle-window` (the real UI, windowed)
- **True ballistics for a human-aimed round:** gravity and G7 drag integrated every tick, the zero solved by the same integrator (validated against a
  published SS109 / M855 sheet within 1.1 %); an uphill shot hits high, a canted rifle moves the impact; AI rounds stay straight.
  ▶ ✅ `dv-rifle-crosshair`'s 300 m face (aimed at the centre, the round drops 0.66 m and strikes below the scoring face) · ✅ AI rounds unmoved (the 165 shot scenarios compared with the commit before)

- **The rifle's magazine:** a MAG switch (in / out — a replica senses it, R from the crosshair); with the magazine out the trigger fires nothing,
  and putting it in makes the man's own brain reload HIS weapon (the device never touches it). ▶ ✅ `tr-device-magazine` (a trainee checked in with
  the rifle replica R-V01)
- **The replica's REAL weapon, carried in his hands** *(training §22, R-3122)*: the replica row names its weapon (R-V01 → an M4A1); check-in makes the
  trainee an UNARMED body with that weapon in his HANDS beside the device in his kit, and the device fires whatever weapon he holds — its ballistics,
  its magazine, its rate (the reload and the round switch are his weapon task's, ordered by his brain). A role must offer an unarmed kit with free
  hands, else the check-in is refused naming the role and the weapon. ▶ ✅ `tr-replica-weapon-spawn` · ✅ `tr-checkin-no-kit` · ✅ `tr-device-magazine`,
  `dv-rifle-crosshair`, `dv-rifle-window` on a carried M4A1 (all under the parallel checks; the crosshair golden the same at 1 / 4 / 8 threads) · ✅ `tr-replica-pistol` (a Glock 17 replica: the weapon's own fire modes — its AUTO position reads SAFE; also under the parallel checks)

**Weapon sights, cockpits and the remote weapon station** *(SD-S8 CE-4786, backend · CE-4811)*
- **The view's source follows what he does:** aimed with the camera at its front-most position, the view becomes the weapon's SIGHT (its field of view, its
  reticle HUD) and returns when he lets go; a weapon carrying a sight DEVICE shows that device; a possessed aircraft's view uses its cockpit HUD.
  ▶ ✅ `dv-rifle-sight-view` · ✅ `dv-sight-device-view` · ✅ `dv-cockpit-view`
- **The remote weapon station is aimed like the other devices:** holding the right button and moving the mouse lays the line (beside the stick); the lay
  holds in a pause and never jumps after it. ▶ ✅ `dv-rws-look-lay` (by look alone onto a truck, then AUTO hits it)

**Seen by others** *(SD-S6a, ui)*
- **The laser beam and its spots on every 3-D map**, as each viewer's sensor would see them: a visible laser to the eye, the designator faint and a
  near-infrared pointer bright under night vision, nothing in thermal, the eye-safe rangefinder by nobody; brighter in haze.

**In progress / next**
- ✅ **Equip in the editor** *(SD-S5e, built `2026-11-28`)* — give a unit a device from its Details form or the map's right-click, place a device loose to be picked up,
  link / stack / pair from a Device form ▶ ✅ `dv-device-pickup` · rails `DeviceEquipTests`, `DeviceEquipUiTests`. ⏳ the editor round-trip scenario
  `dv-equip-roundtrip` waits on a grammar verb ([CE-6505](blueprints/Blueprint_Issues_Tracker.md)).
- 🚧 **Devices drawn as themselves** *(SD-S5d, ui)* — in his hands, at a vehicle station, stacked, lying on the ground.
- 📐 designed: the launcher sight unit and steering a missile in flight by crosshair or by hand, with the view from the missile *(SD-S4, SD-S4b)*;
  a 9K11 box *(SD-S4c — the remote weapon station's console is ✅ built: `dv-rws-mg`, `dv-rws-modes`, `dv-rws-paused`)*; the
  cluster tier *(SD-C)*.

## 12b. Training management and self-training *(added `2026-12-03` — [DESIGN_Trainee_Training_And_Assessment](designs/training/DESIGN_Trainee_Training_And_Assessment.md), [DESIGN_Training_Data_And_Rules](designs/training/DESIGN_Training_Data_And_Rules.md), [DESIGN_Training_Stations_And_Equipment](designs/training/DESIGN_Training_Stations_And_Equipment.md); the plan: [PLAN_Training_Build](designs/training/PLAN_Training_Build.md))*

⭐ How to use it today: on the idle Start surface press **Self-training…**, log in as a seeded dev trainee — the login page lists them (`DEV-001`,
`DEMO-001` …, PIN `000000`) — tick what you hold from the desk's rack, choose a step, read the briefing, Start. The same runs on a **CGF brain node with its
UI** while the muscle runs as a separate process (R-4310). Instructors press **File ▸ Training management…** (or the Start surface's button): it starts the
training backend if it is not running (port 8180, or `HROT_TRAINING_HTTP_PORT`) and opens the **web app** in the browser — sign in as `dev-instructor`, PIN
`000000`. ⭐ Two **demo trainees** come with a history (CE-3566): `DEMO-001` (navigation level 1 held, marksmanship with a fresh NO-GO in its cool-down, drone
started, a released step) and `DEMO-002` (old, faded navigation and a NO-GO an hour ago) — written once into a NAS whose demo trainees have none.

**Trainees, plans and progress** *(the training service)*
- **One training service**, embedded in the brain node or reached over HTTP — the same calls either way (a contract suite on both clients): trainees
  (military id, names, unit; a PIN kept only as a hash; deleted trainees kept, marked), plans, attempts, progress. All data through the service, never
  the files. Seeded for development as the scenarios are.
- **Plans with levels and unlock rules** — a step unlocks after a level is held, a step passed, a proficiency reached or an instructor's release
  (`allOf` / `anyOf`). ▶ ✅ `tr-nav-level-unlock` · ✅ `tr-nav-level2-go`
- **Rehearsals are earned:** after a NO-GO the rehearsal is refused for a cool-down (24 h) and until two re-training runs. ▶ ✅ `tr-nav-nogo-cooldown` ·
  ✅ `tr-nav-retraining-gate`
- **Proficiency per skill that fades with time, and a recommender** that offers the weakest skill (or the plan's order); a **guided** plan imposes
  the next step. ▶ ✅ `tr-nav-proficiency-fade` · ✅ `tr-nav-guided` · ✅ `tr-nav-order`
- **Nothing is lost:** an attempt written while the service is unreachable is kept and stored exactly once when it returns. ▶ ✅ `tr-nav-spool`
- **The web app** for instructors and trainees (Blazor): browse progress, put a trainee on a plan, release a step. ▶ ✅ the web-app rails (CE-4753)

**The trainee's run** *(the station flow — one composition and one screens bundle shared by the editor and the CGF node, CE-4815)*
- **Log in → choose → brief → run → debrief → progress**, every page a real screen (§12a). ▶ ✅ `tr-start-self-training` (from the idle Start surface,
  windowed) · ✅ `tr-station-screens` · ✅ `tr-station-screens-bad-pin`
- **The first training type, checkpoint navigation** (N-1 … N-4: checkpoints in order, a forbidden area, generous and tight limits) — the whole
  management stack proven on it, machine-driven. ▶ ✅ `tr-nav-go` · ✅ `tr-nav-give-up` · ✅ `tr-nav-forbidden-area` · ✅ `tr-nav-hud`
- **On a CGF brain node with its UI, the muscle on another process**: a scripted two-process run records the attempt with its verdict and unlocks
  the next step. ▶ ✅ `scripts/tr-cgf-self-training.py` (CE-4815)

**Check-in: who is at which station, with what** *(stations.json, replicas.json)*
- **A trainee checks in at a station with his replicas** (the physical devices and weapons he holds): he is spawned at the station's training site,
  on its exact spawn point, with his devices made with him and his weapon in his hands; the deploy server checks his check-in and refuses a retry,
  a busy replica, an inactive one, a missing kit — each refusal names its reason and stops only him. ▶ ✅ `tr-checkin-spawn` · ✅ `tr-checkin-two-sites` ·
  ✅ `tr-checkin-point-taken` · ✅ `tr-checkin-authored-role` · ✅ `tr-checkin-retry` · ✅ `tr-checkin-unauthenticated` · ✅ `tr-checkin-replica-busy` ·
  ✅ `tr-checkin-replica-inactive` · ✅ `tr-checkin-no-kit` · ✅ `tr-checkin-after-end`
- **Device parameters in layers** (the replica's own, then the check-in's), checked strictly against the device's behaviour before he spawns.
  ▶ ✅ `tr-device-equip-at-spawn` · ✅ `tr-device-params-layers` · ✅ `tr-device-params-typo` · ✅ `tr-device-params-range`
- **A placed device's own parameters are edited on its Device tab** (Apply restarts it with the new values; read-only while running). ▶ ✅ `tr-device-params-edit`
- **The hardware's input reaches his device and is recorded** (which replica, when it went quiet: *NO SIGNAL*). ▶ ✅ `tr-device-replica-input` ·
  ✅ `tr-device-replica-drop`
- **Check-out and a lost station** remove his man and devices and close his attempt; a game player's leave is unchanged. ▶ ✅ `tr-checkout-despawn` ·
  ✅ `tr-station-lost` · ✅ `tr-game-leave-unchanged`

**Courses as episodes, judged per trainee**
- **A course run is an EPISODE at a training site**: started and stopped while the exercise runs; stop closes and judges first, then removes;
  one check-in spans every episode on its site; every trainee gets HIS own verdict. ▶ ✅ `tr-episode-course` · ✅ `tr-episode-keep` ·
  ✅ `tr-episode-site-two-courses` · ✅ `tr-episode-verdict-per-trainee` · ✅ `tr-run-ids`
- **Between two courses on one host his man is RESET** — put back at his lane point, standing, before the next course starts (a brain's `PlaceRequest`, applied once per `Seq` by the node that owns his position). ▶ ✅ `tr-episode-lane-reset` (editor)
- **A late joiner** is judged as usual over his own time — a step that ended before he came is *not observed*, never a fail. ▶ ✅ `tr-episode-late-join`
- **Death, respawn and re-check-in:** `onDeath: fail` or `continue` (his next life on the same attempt); a re-check-in is a new attempt; a check-out
  mid-course closes his. ▶ ✅ `tr-episode-death-fail` · ✅ `tr-episode-death-continue` · ✅ `tr-episode-recheckin` · ✅ `tr-episode-checkout-mid`
- **Review without a false result:** a replay review during a course records nothing; a restart from a checkpoint opens a new attempt.
  ▶ ✅ `tr-episode-seek`

**A two-position vehicle cabin** *(stations §17 / §19, CE-4747 … CE-4751)*
- **Driver and gunner positions OPERATE their seat devices** (not FPS possession): one vehicle per cabin, found again by the second position; the
  driver's device drives (throttle, steer, brake, gear), only the gunner's device works the weapon system; a lone driver cannot fire.
  ▶ ✅ `tr-cabin-checkin` · ✅ `tr-cabin-second-finds-vehicle` · ✅ `tr-cabin-drive` · ✅ `tr-cabin-reverse` · ✅ `tr-cabin-only-driver-drives` ·
  ✅ `tr-cabin-only-gunner-lases` · ✅ `tr-cabin-driver-alone` · ✅ `tr-cabin-fps-contrast` · ✅ `tr-cabin-ltd-slew` · ✅ `tr-cabin-ltd-marks`
- **One shared view from the vehicle**, watched by every position, beside each position's own device view (Alt+B). ▶ ✅ `tr-cabin-shared-view` ·
  ✅ `tr-cabin-own-monitor` · ✅ `tr-cabin-replay`
- **The last one out takes the vehicle with him.** ▶ ✅ `tr-cabin-checkout-one` · ✅ `tr-cabin-last-out`

**In progress — further training types**
- 🚧 **The drone flying course** — a graded course for drone operators on the drone ground station (§12a): route flying, landing accuracy, battery
  management, flying in wind, its course kit and run variants; still to come: the station's route overlay, gamepad / RC-transmitter controls, its debrief
  page and the full scenario set ([DESIGN_Drone_Operator_Training](designs/training/DESIGN_Drone_Operator_Training.md)). ▶ `dt-course-kit` · `dt-landing-accuracy` ·
  `dt-battery-margin-na` · `dt-atti-wind` · `dt-pos-wind`
- 🚧 **Remote weapon station (fire-control) training** — a vehicle is a scored target like a paper figure; every shot from the console is recorded with
  its trace; tracking, burst discipline, use of the exposure window and procedure order are measured; the debrief shows each target with its hits
  ([DESIGN_Fire_Control_Training](designs/training/DESIGN_Fire_Control_Training.md)); still to come: the RWS training cabin, the courses from
  stationary to fleeting targets, moving-target paths in the debrief. ▶ `fc-vehicle-record` · `fc-nofire-record` · `fc-exposure-record` · `fc-sight-record`
- 📐 **Guided missile firing training** — from manually steered (MCLOS) through wire-guided (SACLOS) to fire-and-forget and man-in-the-loop missiles,
  from a vehicle mount or a dismounted tripod, with missile-specific measures and debrief; designed, build starting
  ([DESIGN_Fire_Control_Missile_Training](designs/training/DESIGN_Fire_Control_Missile_Training.md)).
- 📐 **Forward observer and JTAC training** — the trainee works from a terminal linked to his observation optics to request and adjust indirect fire
  and to control close air support; measures, courses and a debrief; designed, build starting
  ([DESIGN_Forward_Observer_And_Jtac_Training](designs/training/DESIGN_Forward_Observer_And_Jtac_Training.md)).

## 12c. Marksmanship *(added `2026-12-03` — [DESIGN_Marksmanship_Training](designs/training/DESIGN_Marksmanship_Training.md))*

- **Scoring faces:** one model for every paper target — ringed and zoned faces, five target types, archery routed onto it; a point on the face
  scores its zone. ▶ ✅ `mk-face-zones` · ✅ `mk-targets-placed` (placed from Add Entity ▸ Targets)
- **Every shot is recorded** with the hit in face millimetres, the target of a miss, and the last second of aim as a 15-point trace; a review
  re-reads it. ▶ ✅ `mk-shot-record` · ✅ `mk-shot-record-review`
- **The measures:** score, group size (extreme spread), miss bias, reaction time, hits, rounds — the attempt's indicators. ▶ ✅ `mk-measures`
- **Pop-up targets** that rise for an exposure and fall when hit or when it ends. ▶ ✅ `mk-popup` · ✅ `mk-popup-review`
- **Courses as macros run as episodes on a lane** — the same course on two lanes never mixes, and a course can be swapped. ▶ ✅ `mk-field-fire` ·
  ✅ `mk-two-lanes` · ✅ `mk-course-swap`
- **The courses M-1 … M-6 and the marksmanship plan** (grouping, known distance, basic check, field fire, positions, qualification) — training and
  rehearsal, GO and NO-GO, the plan's unlocks and re-training. ▶ ✅ `mk-grouping-25` · ✅ `mk-kd-100` · ✅ `mk-basic-check` · ✅ `mk-basic-check-nogo` ·
  ✅ `mk-positions` · ✅ `mk-qualification` · ✅ `mk-qualification-nogo` · ✅ `tr-mk-plan-unlock` · ✅ `tr-mk-plan-retraining` · ✅ `tr-mk-plan-nogo-cooldown`
- **Tests aim like a person:** a scripted aim at a face offset with a seeded sway. ▶ ✅ `mk-sway`
- **The debrief, the aim gizmo and watch replay** — §12a. ▶ ✅ `tr-mk-debrief` · ✅ `tr-mk-debrief-holes` · ✅ `mk-gizmo-visibility` · ✅ `tr-mk-watch-replay`
- ⏳ next: shooting at live figures with a debrief card per enemy (CE-4809); moving targets, shoot / no-shoot, the stress course, wind (CE-4810).

## 12d. Malfunctions on devices and brains *(added `2026-12-04` — [DESIGN_Malfunctions](designs/malfunctions/DESIGN_Malfunctions.md))*

- **A registry of malfunctions per device or brain-hosted entity** — what is active, since when, how it ended (passed, cleared, repaired, isolated); a
  type lists the kinds it HAS (TKB `Gen.Malfunctions`), and the entity itself decides: a kind its type does not list is refused with the reason.
  ▶ ✅ `mf-refused-kind`
- **Started by a scenario trigger** (the `Malfunction` verb) for a time, after which it passes on its own. ▶ ✅ `mf-passes`
- **The instructor starts or ends one** (`POST /entities/{id}/malfunction`; a scenario's `malfunction` do-row) — an end is always honoured (Repaired).
  ▶ ✅ `mf-instructor-repair`
- **Across nodes:** asked from any node, applied by the node that runs the entity's brain; the registry and the verdict reach the others. ▶ ✅ the three
  scenarios above on a two-process cluster (`scripts/cluster-verify-split.py`)
- **On the device itself** — a power loss darkens it (only POWER acts; the trainee's power cycle clears it), a display fault hides its HUD, an input fault
  drops presses (never queued), a video loss shows a black frame and NO VIDEO — on every device type. ▶ ✅ `mf-power-cycle` · ✅ `mf-device-video-loss` · ✅ `mf-input-fault`
- **The instructor's Malfunctions tab** in Details: start a kind the type lists, end one, see each request's verdict; read-only in replay.
  ▶ ✅ `mf-instructor-start`
- **The drone's own malfunctions** (MF-3) — a radio failure (the failsafe runs; NO SIGNAL), a GPS loss (ATTI, no RTH, the wind carries it), a fast
  battery drain, a motor failure (it sinks and yaws) and a wind gust (pushed off its point) — each acting where the real thing would, and the station
  learning of it only from the drone's telemetry; on one node or with the brain and the motion on two. ▶ ✅ `dt-mf-link-loss` · ✅ `dt-mf-gps-loss` ·
  ✅ `dt-mf-drain` · ✅ `dt-mf-motor` · ✅ `dt-mf-gust` (and each on the brain / muscle split)
- **The trainee's reaction to each drone malfunction is judged** (MF-4) — against its standard (re-take control after a lost link, land without GPS, turn back
  on a fast drain, put a failed drone down, fly back after a gust), by the drone itself; a measure on the trainee scores the share he met, and the debrief's
  cards say when, what was expected and what he did. ▶ ✅ `dt-reaction-met` · ✅ `dt-reaction-missed` (and on the brain / muscle split)

## 12e. Living City — the town, its emergency services and incidents *(added `2026-12-29`; S3–S5 added the same day; marks re-measured `2026-12-30` on `coordinator@9097b8cd`: 19 / 22 scenarios pass — `ir-blast-fire` green again after ship's fix (its "engine" had been an ambulance); [PLAN_Living_City](designs/city-life/PLAN_Living_City.md), [DESIGN_Urban_Incident_Response](designs/urban-incident/DESIGN_Urban_Incident_Response.md); terrain `living-town`)*

**The town (S0 + S1)**

| | what | proved by |
|---|---|---|
| ✅ | single, double and garage doors, opened and closed by the operator | `lc-door-kinds` |
| ✅ | a car drives out of a house garage through its door (which opens for it) and back in | `lc-garage-drive` |
| ✅ | a car park a vehicle drives up, and an underground garage it drives out of | `lc-carpark-ramp`, `lc-underground` |
| ✅ | stations (hospital, fire, police, news), ambulance, news van, air ambulance, police and news helicopters | `lc-new-types` |
| ✅ | the emergency beacon and siren: switched on by the crew, or lit and sounding while driving with priority (in SUMO traffic) | `lc-beacon` |
| ✅ | a station launches its ambulance with crew and takes it back into its bay; its helicopter off the roof pad and back | `lc-station-launch`, `lc-station-heli-launch` |
| ✅ | a helicopter lands on a flat roof and lifts off again | `lc-roof-landing` |
| ✅ | a population area fills its outline with civilians who stay inside it | `lc-population` |

**The incident and the emergency services (S3 – S5)**

| | what | proved by |
|---|---|---|
| ✅ | attack macros placed anywhere — car ram then blast, bomb, car bomb — hurt the people where they go off | `ir-ram-then-blast`, `ir-bomb-macros` |
| ✅ | the instructor drops an incident (street fight, accident, bomb, car bomb, ram then blast, civilian car) into the RUNNING exercise from the Game master (or `POST /incidents/insert`); it plays its own story — the car bomb bursts and calls the HQ (CE-13428) | `ii-instructor-car-bomb` |
| ✅ | civilians after a blast: they hear it, drop flat, one in five freezes, the rest run clear and take shelter away from the blast and the fire; the walking wounded walk to the casualty collection point | `ir-blast-civilians` |
| ✅ | a witness calls it in (a phone-call gesture) | `pl-witness` |
| ✅ | the nice city answers only what somebody saw: a car stolen with nobody near is never phoned in; a robbery on a busy pavement is phoned as a man with a gun, the officer finds the robber by his looks and the bag (an armed lookalike without the bag is held, not taken away — CE-3945) | `lc-showcase-noticing` |
| ✅ | a dispatch HQ (one macro) takes the town's stations under it, answers the call, sends the nearest ambulance or police car, keeps one incident picture; the police lead reaches its stand and the HQ orders the cordon; a small crew secures the posts it can hold; the scene is secured and the staged ambulance is called in | `ir-dispatch` (10 / 10, backend `f5397c09`), `ir-command-handover` |
| ✅ | **two incidents at once**: a street fight and, a minute later, a traffic accident; the one HQ keeps them apart, sends each its own police car and places, and a major incident's calls are answered first an incident closes when its units are done — what only held a place is sent home, its car is free for the next call — and its slot is reused a minute later (⏳ a lane closure stays: nothing tows the wrecks yet) | `ir-two-incidents` |
| ✅ | **a traffic accident**, answered small: two vehicles crash in the town's traffic and stay as wrecks, their drivers hurt; a passer-by phones it in; one police car closes the lane and waves the two sides past in turn; the medics get the driver out of his car and take him to hospital; an engine comes only when a car burns; no cordon, no helicopter | `ir-traffic-accident`, `ir-traffic-accident-fire` |
| ✅ | **an arrest** (the shoplifter): a guard holds a man who gave up and phones it in; one police car comes, its officer challenges, cuffs and searches him, walks him to the car, seats him in the back and drives him to the police station, where he is handed over; a man who has not given up is held by nobody and nothing comes | `s6-shoplifter`, `s6-shoplifter-unheld` |
| ✅ | **a street fight**: two men argue, then come to blows; people stand round at a distance, one phones it in; one police car comes, the officer tells them to stop; the one who listens walks away, the one who keeps on is arrested; neither becomes an enemy of the police for hitting the other; a police car on its beat that sees it deals with it alone | `s6-street-fight`, `s6-street-fight-patrol` (macro `inject/street-fight`) |
| ✅ | **people talk and argue**: pairs and threes stop, face each other and take turns, one at a time, and say goodbye; an ordered quarrel rises from talk to yelling and pointing, and either parts or grows into the street fight | `lc-street-talk`, `lc-street-argument` (`talkShare`; macro `inject/street-fight` `quarrel`, `blows`); showcase `lc-showcase-city-life` on `demo-city-green` (a park crowd, talk and a quarrel) |
| ✅ | **park benches**: people take a free seat, one per place, sit and talk beside each other, and get up and run at a fright; the 3-D map draws them seated (the nice city's parks have benches; ⚠ the small feature test is red on two rows, CE-13480 note) | `lc-park-benches`, `lc-park-benches-mini` |
| ✅ | the emergency run: beacon and siren to the rendezvous point, waiting there until called in, home with priority only while carrying a casualty | `ir-priority-run`, `ir-staging`, `ir-station-run` |
| ✅ | **police**: a post on every road crossing into the scene, the inside warned and cleared, no traffic through it | `ir-police-cordon`, `ir-no-run-over` |
| ✅ | **police**: cars patrol their district in traffic; a call is answered by a car that can reach it in time | `ir-patrol` |
| ✅ | **medics**: search, triage, the most urgent stabilised first, never two medics on one casualty | `ir-medics-treat` |
| ✅ | **medics**: two carry a casualty on a stretcher to the ambulance, which waits until he is aboard and drives to the hospital | `ir-triage-transport` |
| ✅ | **medics**: the hospital admits him (a bed of his priority taken, counted; the ambulance's crew are not patients) | `ir-hospital-admission` (5 / 5, ship `ba1080f9`) |
| ✅ | **fire service**: a bomb lights the rooms near it, the fire spreads; the fire commander sends the engine to its stand 15 m off, its monitor and the crews put the house out | `ir-blast-fire` (6 / 6), `ir-fire-response` (7 / 7) |
| ✅ | **fire service**: rescue first — no water while a man is trapped in the fire, and he lives beside the small incendiary where the 8 kg charge kills him; a firefighter goes in and carries him out | `ir-fire-rescue` (5 / 5, ship `e4ca9dd4`) |
| ✅ | **street robbery**: a man draws a hidden pistol on a passer-by, takes her bag, runs and hides; she phones, one police car comes, its officer searches round the place, runs him down and arrests him; no shot is fired | `s6-street-robbery` |
| ✅ | **carjacking**: a man pulls the driver out of a car waiting at a junction, gets in and drives off; the driver falls, gets up and runs; a witness phones; the player does it with the use key | `s6-carjacking` |
| ✅ | **dropped things**: a man who gives up, or is shot, lets go of the bag and the pistol in his hands; they lie on the ground; the officer who arrests him collects them, or the owner takes the bag back; a player drops and picks them up with the use key | `s6-gunman-drops-his-pistol`, `s6-bag-taken-back`, `s6-street-robbery` |
| ✅ | **getting in and out through the doors**: a person walks to his seat's door, it opens, he gets in over 5.5 s (out over 5.8 s; a truck's cab 4.4 and 6.0) and it shuts behind him; he faces the door, then walks away from it; one at a time through a door; the vehicle waits; a prisoner's door is held for him — police cars, the civilian car, ambulance, news van, fire engine, civil helicopters, ⭐ the HMMWV, the VAB by its rear doors, the Puma by its ramp (`lc-army-doors`) | `lc-car-doors` |
| ✅ | **armed response**: shots are phoned in, the patrol cars stay out of the fight, the police station's armed team goes in by halves and fires only at a man who endangers somebody; the ambulances wait until it reports the scene safe | `s6-armed-response` |
| ✅ | **background crimes**: now and then a place starts a mugging or a car theft among the people already there; the police come only when somebody saw it, and search by the description he gives (and let the wrong man go) | `s6-background-crime` · `s6-unseen-crime` |
| ✅ | **a weapon in view**: people keep away from a man with a rifle, freeze with their hands up when it is aimed at them, and one phones the police; a policeman frightens nobody | `s6-weapon-in-view` (15 / 15) |
| ✅ | **window rescue**: a man trapped upstairs over a fire is fetched by ladder: the firefighter raises it to his window, climbs in, and carries him down and away | `s6-window-rescue` (10 / 10) |
| ✅ | **helicopters**: police and news helicopters circle the incident; by night the police keep their searchlight on it (`ir-searchlight`); the air ambulance lands at the scene, takes a stretchered casualty aboard and lands on the hospital roof | `ir-helicopters`, `ir-air-ambulance`, in the nice city by night `lc-showcase-air-ambulance` |
| ✅ | water on a burning house knocks it down wherever it lands (outside at half strength), the engine 15 m off aiming at the outside (R-4459, R-4460) | ship, CE-13350 — `ir-fire-response` |
| ✅ | **the doors on every vehicle with a lab**: door points, seat heights, headings and timings measured in Unreal's boarding lab for the police car, Defender, HMMWV, ambulance (rear and cab), fire engine, VAB and the Puma's ramp, kept in the type database; a traffic car's driver is born in his seat and leaves by his door; every crew gets out by its doors | drone CE-13418, aero CE-13419 — `lc-car-doors` |
| ✅ | **the player boards by the door he stands at**: the use key offers the seats of that door (*"Get in (front right)"*) and he crosses that door | terrain CE-13420 |
| ✅ | **a squad mounts and dismounts an APC by its rear ramp / doors**: they walk round it, the ramp comes down before the first man, they go over it one at a time, it goes up after the last | `hv-squad-rear-ramp` |
| ✅ | **men get in and out through the doors, never appear beside the vehicle**: the HMMWV's gunner by the back right door, over the Puma's ramp at a walk, a rolling vehicle and a blocked door make them wait | `hv-hmmwv-doors`, `lc-army-doors`, `hv-squad-rear-ramp` |
| ✅ | **people on foot go round a vehicle that stands, and a landed aircraft** | `wk-round-parked-cars`, `lc-showcase-air-ambulance` |
| 🚧 | **several incidents at once**: an incident closes when its scene is done and frees its cars and crews; the HQ answers a second call elsewhere as a new incident | terrain CE-13432 (designed in Urban Incident Response §21.5a, building) |
| ✅ | **taxis**: a passer-by phones a taxi; the taxi station's dispatcher sends the nearest free one (or one out of its garage); SUMO drives it; he boards by a rear door, rides, gets out at a café or a front door and walks on; the roof sign lit while free | drone CE-13444 — [DESIGN_Taxi_Service](designs/city-life/DESIGN_Taxi_Service.md) (`tx-*`, `lc-showcase-taxi`) |
| ✅ | **a large dangerous animal**: an escaped buffalo is followed by a police car (nobody gets out), a Bell H-13 circles it and a sniper in its open door shoots it; everybody goes home, people calm down | drone CE-13465 — [Everyday Calls §17.3c](designs/city-life/DESIGN_Living_City_Everyday_Calls.md) (`s6-buffalo`, `lc-showcase-buffalo`) |
| 📐 | **household cars**: a planner (on the brain) sends households' cars to work and the shops by an hourly profile shared with SUMO; out of the house garage, SUMO drives the city, into a reserved open-lot bay or a garage; made and removed only behind a shut door | backend CE-13445 + drone CE-13446 — [Pattern of Life §8](designs/city-life/DESIGN_City_Pattern_Of_Life.md) (`pl-*` scenarios) |
| 📐 | **a city director**: seeded, paced incidents picked from the working ones (robbery, car theft, fight, accident, animal, fire, car bomb), per district and time of day; incidents the player causes; the instructor's live list is its manual half | [DESIGN_City_Director](designs/city-life/DESIGN_City_Director.md) (CE-13427, after the stabilisation) |
| ⏳ | the vehicles, doors, beacons, gestures and night lights drawn in Unreal | unreal-ig, CE-13306 / 13335 / 13336 |

**The showcases — every incident on the nice city** *(R-4472 / R-4477: no true showcase without the nice city; each on `demo-city-green`, the same story as its feature test, judged by its own realism rows)*

| | showcase | shows |
|---|---|---|
| ✅ | `lc-showcase-square` | a car rams the market hall and blows up: the whole response — police cordon, medics, fire, helicopters (25 / 25; ⚠ the user's live look found realism defects the rows did not see — CE-13434 / 13435 / 13436, CE-3936) |
| ✅ | `lc-showcase-traffic-accident` · `-street-robbery` · `-carjacking` · `-car-theft` · `-shoplifter` · `-traffic-stop` | the everyday police calls |
| ✅ | `lc-showcase-street-fight` · `-weapon-in-view` · `-armed-response` · `-noticing` · `-patrol-notices` | fights, weapons and what the town notices |
| ✅ | `lc-showcase-window-rescue` · `-crowd-panic` · `-air-ambulance` · `-dog-attack` · `-buffalo` | rescue, panic, the air ambulance at night, animals |
| ✅ | `lc-showcase-city-life` | the calm town at its everyday business: routines, people who stop to talk and argue |

## 13. Built but not shown, and not built yet

| | what |
|---|---|
| **built, no demo** | weather and night in perception · our vehicles driven by SUMO · ownership transfer · a pilot ejecting from a plane that was shot down · decoy flares you can see · the Stride host (Windows only) |
| **being built** | 🚧 minefields, §9b · 🚧 road convoys (§9, 5 of 6 scenarios) · 🚧 air combat — the 2v2 gun hits and the cluster run (§10) · 🧪 the stochastic unit, §15 (experimental, merged) · 🚧 the items in §16 |
| **designed, not built** | 📐 knowledge of other places per side (a destroyed bridge, a cleared building — the minefield built the shared machinery) · 📐 the fire / flamethrower / napalm, weapon stoppages, physical devices in the loop, thermal drivers beyond the engine / body state, the last burst and the wreck fire (death time) |
| **not built** | partial bridge damage (a laid or authored bridge stands or falls whole; walls and whole-building collapse are built, §2a) · knife attacks and closing fast · player fratricide · a toy-gun item (blocks `ua-armed-identify`) · team stretcher carry · a medic who stabilises · helicopter battle positions and pop-up attacks · counter-battery fire · rappel · wind drift on rounds |

## 14. Authoring, live control and review — what a user can change, and when *(added `2026-11-06`)*

One editing surface serves three modes: **Edit** (building a scenario offline), **Live** (an instructor steering a running exercise)
and **Review** (a recording: replay, after-action review, a review during the run). It is not tied to one program: the editor and the
AI station (CGF) show the same editing, and what is offered for a unit depends on what that unit has, not on which station shows it
(rulings R-4118, R-4119). Selecting anything shows its detail in one **Details** panel, in tabs.

- **Marks:** ✅ built and usable · 🟡 partial (raw fields, type-level only, or some modes) · ⚙ built, reachable only over HTTP / MCP or a
  file · ⏳ not built. **Modes:** ● offered · ○ view only · – not offered.
- **Where it goes next:** the target design for editing — [UX/DESIGN_Editing_UX.md](UX/DESIGN_Editing_UX.md) (step 1, the inventory
  behind this chapter, is written; the target layout follows).

### 14.1 Scenarios

| what you can do | Edit | Live | Review | status |
|---|:-:|:-:|:-:|---|
| Start a new scenario from a recipe (the recipe fixes the terrain and the starting units), open, save, save as, save as recipe | ● | ● | – | ✅ File menu; in Live, Save takes a checkpoint |
| Open with a preview: picture, description, terrain, unit count; *Open and go live* | ● | ● | ● | ✅ open picker |
| Scenario parameters (name, type, default) and a **Run Setup** per run (variant, overrides) | ● | ● | – | ✅ |
| Picture and description of a scenario | – | – | – | 🟡 shown, but written outside the editor (the thumbnail script, the file) |
| Change the terrain of an existing scenario | – | – | – | ⏳ |
| Scenario checks (*scenarios as tests*: what must happen, verified against a recorded golden) | ○ | – | – | ⚙ a file per scenario, run from the director's Verify tab or the command line |

### 14.2 Units and force structure

| what you can do | Edit | Live | Review | status |
|---|:-:|:-:|:-:|---|
| Place units from a thumbnail gallery by side (friendly, hostile, neutral) — click after click | ● | ● | – | ✅ |
| Move by dragging, turn with the rotate tool, delete | ● | ● | – | ✅ — a change to a unit another station runs is sent to it |
| Change a placed unit's type | – | – | – | ⏳ delete and place again |
| Side, name, health, ammunition | ● | ● | ○ | 🟡 only through the raw component fields |
| Copy, paste, duplicate; edit many selected units at once | – | – | – | ⏳ |
| Order of battle: who commands whom (drag in the ORBAT tree); the structure and scenario views | ● | ● | ○ | ✅ |
| New empty group or headquarters, rename an echelon | – | – | – | ⏳ groups come only from placing a composite type |
| Passengers: embark and disembark | ● | ● | – | ✅ unit menu, ORBAT drop |
| Crew and seat presets, weapon loadout | ○ | – | – | 🟡 set by the unit's type, not per scenario |
| Starting posture (e.g. prone) | – | – | – | ⏳ not saved |
| Heal, damage, resupply, repair a unit | – | – | – | ⏳ the menu items are reserved, no handler |
| Symbol style per unit | – | – | – | 🟡 the NATO symbol is derived from the unit's TYPE (a type can name its role); on / off per layer, not per unit (§7) |
| **Compositions (macros):** save a selection, insert by reference with arguments and a preview, bind fields to parameters | ● | ● | – | ✅ |

### 14.3 AI behaviour, missions and orders

| what you can do | Edit | Live | Review | status |
|---|:-:|:-:|:-:|---|
| Give a unit its task, standing procedure (SOP) and rules of engagement, with the behaviour's parameters | ● | ● | ○ | ✅ Details ▸ Brain |
| Character: risk, obedience, nerve, resolve, combat skill | ● | ● | ○ | ✅ Details ▸ Brain ▸ Settings |
| AI skill per side (−2 … +2) | – | ● | – | 🟡 Live only (Game master) or by a rule |
| See why a unit does what it does: doing, why, knows, squad, orders and reports | ○ | ○ | ○ | ✅ Details ▸ Brain |
| Mission plan: a list of tasks, each with its behaviour, parameters and a trigger | ● | ● | ○ | 🟡 trigger typed as text; no phases or phase lines |
| Orders from the map: move, engage, stop, a form with options; designate targets and areas; RTS command mode | – | ● | – | ✅ |
| Squad drills and formations | – | ● | – | 🟡 squad march only |
| Take direct control of a unit (first person, over the shoulder) | – | ● | – | ✅ |
| Draw routes (per-waypoint kind, height, hold), areas, zones | ● | ● | – | ✅ |
| Behaviour graphs (behaviour trees, state machines, blueprint scripts) with hot reload into running units | ● | ● | ○ | ✅ |
| Utility weights and curves, environment queries (EQS) | ○ | ○ | ○ | ⏳ viewable, written in code |
| Debug: breakpoints, pause and step, watch and edit variables | ● | ● | ○ | ✅ |

### 14.4 World and environment

| what you can do | Edit | Live | Review | status |
|---|:-:|:-:|:-:|---|
| Scenario start time and time zone offset | ● | ● | ○ | ✅ Details ▸ Scenario (click empty map) |
| Global weather; regional weather drawn as an area | ● | ● | ○ | 🟡 raw fields |
| Terrain zones, obstacles (car, sandbag wall, concrete block, crate), door states | ● | – | – | ✅ / 🟡 doors raw |
| Buildings and interiors | – | – | – | ⚙ terrain files |
| A house's level pad on a slope; ground shapes (level, raise, lower, crater an area); ditches and foxholes | ● | – | – | 📐 designed (§2b; P-3, P-5, P-6) |
| Order the bulldozer to clear a roadblock, a wall or a tree at a point | ● | ● | – | 📐 designed (§2b; B-4) |
| Traffic and pedestrians (density, seed, panic) | – | – | – | ⚙ scenario file only |
| Civilians, protesters and police (placed, given orders and attitude) | ● | ● | – | 🟡 no crowd-level settings |
| Gameplay for players: playable units, deploy roles and kits, spawn areas, respawn delay | ● | – | – | 🟡 kits and spawn facing in raw fields |
| Sides and their relations | – | – | – | ⏳ three fixed sides |
| Minefields, air defence sites, fire lines, freehand drawings, sound cues | – | – | – | ⏳ |

### 14.5 Rules, injects and running the exercise

| what you can do | Edit | Live | Review | status |
|---|:-:|:-:|:-:|---|
| Triggers: *when* (with hold, delay, cooldown, repeat) → *do* (orders, missions, messages, objectives, end exercise, insert a composition, AI skill, reporting) | ● | 🟡 | ○ | ✅ Rules window |
| Objectives and measures (take, hold, minimum men, deadline) and the exercise result | ● | ● | ○ | ✅ (`sr-objectives-march` 10/10, CE-3460 closed) |
| Injects: fire a trigger now, disarm, re-arm, run any action by hand (Game master) | – | ● | – | ✅ |
| Rule actions on the world (weather, time of day, traffic, sound) | – | – | – | 🟡 sound: `SetAmbience` (CE-11034); weather, time of day, traffic ⏳ |
| Run modes: Preview, Live, review during the run, after-action review — chosen in one indicator | ● | ● | ● | ✅ |
| Play, pause, step, time scale, stop | ● | ● | ● | ✅ |
| Checkpoint; go live from any moment of a recording (a branch) | – | ● | ● | ✅ |
| Players join, pick a side and a unit, deploy | – | ● | – | ✅ (full join → leave → rejoin cycle under test) |
| See whether a change sent to another station was applied or refused | – | 🟡 | – | 🟡 rules only |
| Undo | 🟡 | 🟡 | – | 🟡 parameters, rules, the AI section, graphs — not unit edits |

### 14.6 Review and filming

| what you can do | Edit | Live | Review | status |
|---|:-:|:-:|:-:|---|
| Timeline: seek, play from here, previous / next event, loop a range; click an event to see it in Details | – | ● | ● | ✅ |
| Replay Browser: step, scrub, search by condition, compare components, combine several stations' recordings, export | – | – | ● | ✅ separate windows |
| Bookmarks, notes and annotations on a recording | – | – | – | ⏳ designed (bookmarks) |
| Film director: takes, shots, anchors on events, reels across recordings, render queue, stills | ● | ● | ● | ✅ |

### 14.7 Added since `2026-11-06`

| what you can do | Edit | Live | Review | status |
|---|:-:|:-:|:-:|---|
| Scenarios filed in category folders (showcases · demos by area · tests); a plain name still opens one | ● | ● | ● | ✅ CE-4360, CE-4361 · the picker's folder order ⏳ CE-4397 |
| Scenario presets: a run's parameters saved and applied in place | ● | ● | – | ✅ CE-4317, CE-4326 |
| A scenario's problems in one window, counted on the toolbar, a click goes to each | ● | ○ | – | ✅ CE-4318 |
| *+ Add task* offers only the tasks that fit the unit, in one tree picker | ● | ● | – | ✅ CE-4350, CE-4359 |
| Rules: a gallery to add one, actions read as sentences, *Add rule about this unit…* from the map | ● | ● | – | ✅ CE-4307, CE-4308 |
| Component inspector: nested structs, fixed arrays and per-field editing in one table | ● | ● | ○ | ✅ CE-3374…CE-3404 |
| Create a terrain from OpenStreetMap (§2a) | ● | – | – | ✅ CE-4375, CE-4381 |
| The seat and hat you hold, on the status bar; the menus grey by seat | ● | ● | ● | ✅ CE-4329, CE-4279 |
| Keyboard shortcuts routed to the focused window, listed under View ▸ Settings | ● | ● | ● | ✅ CE-4282, CE-4337 |
| A node extension (a folder of plug-ins every node loads) | ⚙ | ⚙ | ⚙ | ✅ CE-4293 |
| Run the editor and its frame tests with no window on screen (`HROT_HIDDEN_WINDOW=1`) | ⚙ | ⚙ | ⚙ | ✅ CE-4386 |
| *(2026-11-16)* The terrain editor, the user-friendly way: draw walls, fences, hedges, ditches and berms that follow the slope; place a ROW of obstacles as one group; delete or edit several placed objects at once in one undo step | ● | – | – | ✅ CE-4594, CE-5008, CE-5015, CE-5017 ([DESIGN_Terrain_Editor_UX](DESIGN_Terrain_Editor_UX.md)) |
| *(2026-11-16)* Animal areas: what lives there, how many | ● | – | – | 🚧 |

## 15. The stochastic unit — whole units fought as numbers *(🧪 experimental, `2026-11-16` — ⭐ MERGED into `coordinator` `2026-11-17` (24 / 24 aggregate scenarios on its branch; the ordinary scenarios checked unchanged); ⏳ a platoon splitting into its SQUADS rather than 30 men is being built — three `exp/agg-*` lanes — [DESIGN_Stochastic_Units_And_Resolution](designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md) §23, CE-4616)*

- 🧪 **One entity for a whole platoon, company or battalion,** its men and vehicles kept as slots (health, ammunition, stress), so a large
  battle costs a fraction of one fought man by man. The SAME orders, reports and SITREPs as physical units.
- 🧪 **Movement, sensing and combat as probabilities:** the unit moves as a shape across the terrain at its slowest member's pace, detects
  by a chance that grows with exposure, and fights with killer–victim tables generated from the real weapon and armour models.
- 🧪 **Changing resolution mid-run:** a stochastic unit can split into real soldiers and vehicles when the fight comes close — keeping every
  identity — and merge back later.

## 16. Being built now *(added `2026-11-17` — every item judged by its scenarios when it lands)*

- ✅ / 🚧 **What a person wears comes from the catalogue** — BUILT and merged `2026-11-17` (the data by backend, the drawing by ui): see §3 —
  Middle-East dress and ⭐ the **Afghan people** (civilians 1111–1116, fighters 2019–2021 in perahan tunban,
  waistcoat, pakol, lungee, patu, chadari) ▶ `civ-afghan-village` ✅. ⏳ still to land: `civ-middle-east-market`, `me-fighters-ambush`
  ([DESIGN_Person_Outfits](designs/person-looks/DESIGN_Person_Outfits.md) §10, CE-4648)
- 🚧 *(2026-11-18)* **Street fighting from cover** — squads keep out of the open, spread rather than bunch, the base of fire stops when
  its rounds are gone, and a sound heard through a window is a place to look, not an enemy (D-7, D-8). ▶ `pc-corridor-fight`: the attackers
  hold every realism check ✅; the defenders' first-minute move into cover is being hardened
- ✅ *(2026-11-19)* **The civilian's mood is seen on every node** — fear and anger travel as one mood shared with animals (the face, the mood
  dot, an animal's alert look); civilians and animals now keep fear, home and group in the SAME components (CE-4628, CE-2250)
- 🚧 *(2026-11-19)* **The street fight on open ground** — the new `wide-corridor` terrain and `pc-corridor-fight` (a platoon attack across a
  ~30 m corridor between houses) judge it: a man going to his post under fire now reaches cover before he breaks, the base of fire spreads into
  covered posts, a man without a post keeps 5 m from the next, a squad on the move spreads across its line; the 26 scenarios those plays touch
  re-checked with no new failure (D-11…D-13, CE-4666)
- 🚧 *(2026-11-19)* **Minefields: the engineers answer** — an HQ sends engineers to a squad halted by a minefield; they trace and mark it and the
  clearer cuts a lane (▶ ✅ `mf-engineers-answer`; ⏳ `mf-clear-lane-and-cross` — the whole chain — and `mf-knowledge-survives`, waiting on the
  replay seek fix CE-5041)

