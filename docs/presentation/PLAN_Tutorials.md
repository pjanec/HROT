<!--STATUS
state: LIVE
updated: 2026-12-23 (§2e reserve added — handed out overnight by the coordinator's hourly check) · 2026-12-23 (R-18000 folded in: the tutorial lane fixes the gaps it finds; T11's blockers built) · 2026-12-23 (queue B moved ship → drone → the new tutorial lane, user) · 2026-12-23 (first version — coordinator; R-4434)
build-state: READY-TO-WALK — two walkers in parallel: queue A (ui), queue B (the new `tutorial` lane — moved ship → drone → tutorial `2026-12-23`, user); the queue tables in §2 are the live state
current-answer: §2 the two queues (what to walk next, and its state) · §3 the outline of each tutorial · §1 what "done" means
stale-below: nothing
known-rot: none
related-designs:
  - TUTORIAL_Editor_House_Defence.md — OWNS T1–T4b (walked, answer keys green) and the T3 measurements (§7); its §1 rows T5–T8 are indexed HERE
  - TUTORIAL_Modern_Front.md — OWNS the M-series shape (§1 Build · Watch · Weak spots) and M1's outline (§3); its §2 order is indexed HERE
  - ../UX/DESIGN_Scenario_Lifecycle_Review.md — OWNS the findings the walks produce (the LC rows)
  - ../DESIGN_Simulated_User_Input.md — OWNS the `/ui/input` routes a walker drives the editor with
  - ../designs/modern-front/PLAN_Modern_Front.md — OWNS the modern-front programme M1 / M2 rest on
  - ../designs/naval/DESIGN_Water_And_Boats.md — OWNS boats, boarding and swimming (T11)
  - ../designs/airborne/DESIGN_Airborne_Insertion.md — OWNS the drop and assembly (T10)
  - ../designs/modern-front/DESIGN_Drone_War_Behaviours.md — OWNS the kill chain, the drone team post, the drone stock (M2)
-->
# PLAN — the editor tutorials: what to walk next, by whom, and when it is done

🔒 User, `2026-12-23` (R-4434): *"There is so many new features. Please … suggest what more tutorials we should implement. I mean the tutorials how
to edit the different features in the UI editors and how to show that it is editable and that it works."* · *"please record that as a tutorial plan
so we can follow it, even if it gets out of your context. And let's do one by one by ui lane. Or if it's possible to use 2 lanes at once, it would
help as well."*

⭐ **Read this file to resume.** §2's tables are the state: each walker updates ITS OWN rows when a tutorial starts and ends.

## 1. What a tutorial is, and when it is done

Every tutorial has the three parts of [TUTORIAL_Modern_Front §1](TUTORIAL_Modern_Front.md): **Build** (editing through the UI proves the feature
is EDITABLE) · **Watch** (running it proves it WORKS) · **Weak spots** (each visible gap named with its feature scenario).

```mermaid
graph LR
  A[merge coordinator] --> B[walk Build in the 3-D map through /ui/input]
  B -->|a step has no editor path| F[finding: tracker row + NOTE to owner]
  F -->|ui owns it and it blocks| X[ui fixes it in place, R-4393]
  F --> B
  X --> B
  B --> C[Preview: watch, judge realism R-3130]
  C --> D[save from the editor as the answer key]
  D --> E[checks.json + golden, scenario-regression passes]
  E --> G[tutorial file + this plan's row updated, push]
```
*What the picture shows: a finding never ends the walk — it is filed and the walk goes round it (R-106); only ui fixes editor gaps in place.*

| ⭐ done means — all of these | |
|---|---|
| **① walked through the UI only** — the agent drives the real editor with `/ui/input` (clicks, keys, drags, [Simulated User Input](../DESIGN_Simulated_User_Input.md)) and reads it back with `GET` routes and frames | ⛔ no scenario-file edits, no authoring HTTP routes while building: they hide exactly the missing editor paths a tutorial exists to find. ⭐ 3-D map first (R-4391) |
| **② the takes** — in the tutorial's own file, one row per step: type (🖥 editor / 🎬 3-D) · what is on screen · the subtitle (one card ≈ 3 s) | ⭐ the take format of [SCREENPLAY_HROT](SCREENPLAY_HROT.md); ⛔ no screenshots in git — frames go to chat |
| **③ every stumble is a finding** — P1 a step cannot be done · P2 a person stumbles or gets a wrong result · P3 looks / words | a tracker row from the WALKER's block, the owning lane named, a NOTE to that lane; ⭐ ui fixes its own P1s in place (R-4393: fill the gap, do not reorganise); ⭐ the tutorial lane designs and builds the gaps it finds too (R-18000), after filing the row, never one ui has started. ⭐⭐ **R-4436 (user): EVERY gap a walk finds — editor, simulation or behaviour — is resolved by the lane that found it; never routed to backend and left waiting** ([steer](../blueprints/batches/STEER_Coordinator_To_Ui_Tutorial_Gaps_Stay_With_The_Walker.md)) |
| **④ watched in Preview and judged by realism** | ⛔ never bend a scene to make an outcome happen (R-3130) |
| **⑤ the answer key** — the scenario built in the UI, saved from the editor, committed as `scenarios/tutorials/tut-<id>-<name>/` with `checks.json` (description *What* · *Judge*; realism rows) and `golden.json` | ⭐ `scripts/scenario-regression.sh tut-<id>-<name>` passes (R-4277) |
| **⑥ the record** — the tutorial file written, this plan's row set to ✅ with the sha, findings listed | ⭐ the tutorial file is `docs/presentation/tutorials/TUTORIAL_<id>_<Name>.md` — ONE FILE PER TUTORIAL, so two walkers never edit the same file |

**Gates** for a walk that changes no code: the new answer key + `scripts/scenario-regression.sh tut-1-house-duel tut-2-squad-house tut-4-defend-area`.
A walk that fixes editor code adds the normal gate report (CLAUDE.md rule 8).

## 2. The two queues — ⭐ THE LIVE STATE

**Running two walkers at once is safe by construction:** each runs its own headless editor on its own machine, writes its own tutorial files and
answer-key folders, takes ids from its own block, and edits only its own table below. ⭐ Merge `coordinator` before each tutorial; push after each.

### 2a. Queue A — the **ui** lane *(the ground and what is dug into it; ui owns those editor tools and fixes their gaps in place)*

| order | tutorial | answer key | rests on (all ✅ `2026-12-23`) | tracker | state |
|---|---|---|---|---|---|
| A1 | **M1 Dig in** — §3.2 | `tut-m1-ground` | `front-trench-move` · `front-foxhole-vs-rifle` · `front-trench-occupy` (4 / 4 after CE-2599) · `front-dugout-vs-bomber` · `front-bunker` | CE-13168 | ⚠ ui — re-run at `079e332d26` (2026-12-25): still 2 / 4 — (3) realism first broken at 14.25 s by the B Grenadier (behaviors' CE-6595; (1) measured a timing row by behaviors). Was, at `1e6aad74` after behaviors' CE-6595: 2 / 4 — (1) men in fighting positions and (3) upright in sight red, both on behaviors' CE-6595 — [takes](tutorials/TUTORIAL_M1_Dig_In.md) |
| A2 | **T9 Underground** — §3.3 | `tut-9-underground` | `ug-tunnel-under-river` · `lt-tunnel-shaft-exit` · `lt-placed-ladder` · `lt-ladder-roof` · `ug-fpv-into-dugout` | CE-13169 | ⚠ ui — re-run at `079e332d26` (2026-12-25): still 5 / 6, F1 red (CE-13017 / CE-6605). Was `1e6aad74` — re-walked after CE-6598 (backend) and CE-6604 (ui: a squad placed in a trench takes its bays): 5 / 6 — F1 red, the march sends the men out over the lip (CE-13017) ⇒ [CE-6605](../blueprints/Blueprint_Issues_Tracker.md) ⏳ user decision — [takes](tutorials/TUTORIAL_T9_Underground.md) |
| A3 | **T12 Mines and weather** — §3.4 | `tut-12-mines-and-weather` | `mf-clear-lane-and-cross` · `mf-recon-and-mark` · `mf-strike-and-halt` · `ua-weather-regions` | CE-13170 | ✅ ui — re-run at `079e332d26` (2026-12-25): **5 / 5** (F3 green — behaviors' CE-6603 landed). Was `1e6aad74` — 4 / 5 after behaviors' CE-6603 (the lane is now cut); F3 red: the convoy drives off the lane's axis onto a mine (on CE-6603, behaviors); fog now settable (CE-6602) — [takes](tutorials/TUTORIAL_T12_Mines_And_Weather.md) |

### 2b. Queue B — the **tutorial** lane (new, branch `tutorial`) *(what carries soldiers, and the drones; ⭐ R-18000, user: the lane DESIGNS and BUILDS the editor gaps it finds — after filing the row, and its hourly check drops any row ui has already started)*

| order | tutorial | answer key | rests on | tracker | state |
|---|---|---|---|---|---|
| B1 | **T8a The APC drop-off** — §3.5 | `tut-8a-apc-dropoff` | `uc-convoy-hit` ✅ | CE-13171 | ⏸ **4/6, waiting on drone's CE-18022** (`2026-12-24`, tutorial) — walked UI-only, takes 1.1–1.15, key committed. ❌ A1 the squad rides: *Put aboard…* embarks the UNIT and the men walk ⇒ **drone builds it** (D-1 / R-4440). ❌ A5: my own missing *then* on task 1 — folded into the SAME re-walk when drone's NOTE arrives, so the scenario is rebuilt once |
| B2 | **M2 The drone kill chain** — §3.6 | `tut-m2-kill-chain` | `front-seen-then-struck` · `front-team-post` · `front-recon-orbit` · `front-radio-vs-jammer` · `front-fibre-vs-jammer` ✅ | CE-13172 | ✅ **DONE `2026-12-24`** (tutorial) — walked UI-only, takes 2.1–2.8, key **5/5**; findings CE-18024 (P2, no UI for a post's drone stock) · CE-18025 (P1, no UI path for a hand jammer on a man) |
| B3 | **T10 Air assault and the drop** — §3.7 (absorbs T8b) | `tut-10-air-assault-drop` | `ua-air-assault` · `ua-airborne-drop` · `ab-c130-heavy-drop-raid` | CE-13173 | 📋 |
| B3b | **T10b The heavy-drop raid** *(user, `2026-12-24`: "also the ac130 multi-drop followed by land operation")* — a C-130 drops two HMMWVs + a nine-man stick; de-rig, mount, drive, clear a house | `tut-10b-heavy-drop-raid` | `ab-c130-heavy-drop-raid` (aero, all rows `2026-12-23`) | CE-13184 | 📮 dispatched `2026-12-24`, right after T10 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorial_T10b_Heavy_Drop_Raid.md)) |
| B4 | **T11 From the sea** — §3.8 | `tut-11-from-the-sea` | `nv-speedboat-to-beach` · `nv-wade-ashore` | CE-13174 | 📋 ⭐ UNBLOCKED `2026-12-24` — backend built CE-3737, three of CE-3739 and the swimmer band (S-1…S-6); verify `nv-speedboat-to-beach` / `nv-wade-ashore` green at the start |

### 2c. Waiting — taken by whichever walker is free first

| tutorial | waits on | tracker |
|---|---|---|
| **T3 re-walk** — the Bradley and the Apache attack a technical in the open ([House Defence §7](TUTORIAL_Editor_House_Defence.md)); answer key `tut-3-live-orders` | behaviors **CE-4992** (the Apache never hits) | CE-13175 |
| **T5** vehicle duel · **T6** tank platoon · **T7** convoy ambush ([House Defence §1](TUTORIAL_Editor_House_Defence.md)) | T5: a first walk (CE-2232 unmeasured) · T6, T7: behaviors **CE-4993** (vehicle-unit tactics) | — |
| **M3–M6** ([Modern Front §2](TUTORIAL_Modern_Front.md)) | their layers MF-3…MF-6 | — |

### 2e. Reserve — handed out by the coordinator's hourly check when a walker goes idle *(user, `2026-12-23`: "giving them more tutorial work if they finish and go idle")*

⭐⭐ **Only the two walkers get tutorials — ui and tutorial** ⚠ *(amended `2026-12-26`, R-4449: **drone** is a third walker — water and air)* (R-4439, user: *"ship lane is doing test component id cleanup, tutorial stuff should go to ui and tutoral lanes"*). ⭐ When a walker's queue is empty, the coordinator dispatches the next reserve row that fits its theme (ui: the ground, buildings and their tools ·
tutorial: what moves, flies and floats), else simply the next row — a HANDOFF naming the row, a tracker id from the coordinator's block, an answer
key `tut-<id>-<name>`. ⚠ The model scenarios are where the stage is copied from; their state is checked by the walker at the start (§1).

| order | tutorial | teaches (edited in the UI) | model scenarios | theme | dispatched |
|---|---|---|---|---|---|
| R1 | **M3 Soldiers vs drones in a trench** | the drone threat placed over a defended trench; the sky-watcher and the MG gunner; who may fire at what | `front-hold-fire` · `front-trench-assault-under-drone` · `front-jammer-burst` | tutorial | ✅ **ui** `2026-12-24`, CE-13181 — [takes](tutorials/TUTORIAL_M3_Soldiers_Vs_Drones.md), key `tut-m3-soldiers-vs-drones` 7/7, gaps CE-6618 / CE-6619 / CE-6620 fixed; ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorial_M3_Soldiers_Vs_Drones.md)) — moved from drone (R-4439) |
| R2 | **T13 Bridging** | an AVLB lays a bridge over a ditch; engineers build a floating bridge; a column crosses | `bl-assault-crossing` · `bl-floating-bridge` | ui | 📮 → ui `2026-12-23` 23:10, CE-13177 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorial_T13_Bridging.md)) · 🔨 ui started `2026-12-24` — assault half walked, key `tut-13-bridging` 4/5 (R1 realism red on CE-6614, asked); floating half waits on `bl-floating-bridge` red 6/7 ([takes](tutorials/TUTORIAL_T13_Bridging.md)) |
| R3 | **T5 Vehicle duel** *(House Defence §1)* | a Bradley and an ATGM technical placed in the streets; shoot and scoot with no order | `ua-tank-corner` · `ua-technical-scoot` (first walk measures CE-2232) | tutorial | ✅ ui `2026-12-24` (CE-13185) — key `tut-5-vehicle-duel` PASS 4/4; no editor gap; CE-2232 measured live → NOTE to behaviors (the Bradley never fires) |
| R4 | **T14 Buildings that break** | a window shot out, a wall breached, a tank through a garage | `gw-shoot-the-window` · `bd-destruction` · `sc-tank-through-garage` | ui | ✅ ui `2026-12-24`, CE-13179 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorial_T14_Buildings_That_Break.md)) — [takes](tutorials/TUTORIAL_T14_Buildings_That_Break.md); keys `tut-14-buildings-that-break` 9/9 + `tut-14b-tank-through-garage` 4/4; gap CE-6616 fixed |
| R5 | **T15 The sortie** | a runway drawn as a terrain feature, an HQ sends a sortie, it diverts and lands | `af-hq-sortie` · `af-divert` | tutorial | ✅ ui `2026-12-25` (CE-13186) — [takes](tutorials/TUTORIAL_T15_The_Sortie.md); key `tut-15-the-sortie` 4/4 (the sortie: lift-off, the bomb on the battery); ⏸ the divert takes — [NOTE → backend](../blueprints/batches/NOTE_Ui_To_Backend_Truck_Move_Blocked_In_Verify.md) (the truck's Move blocked in verify) + [NOTE → aero](../blueprints/batches/NOTE_Ui_To_Aero_Go_Arounds_Reset_The_Divert_Clock.md) (go-arounds reset the divert clock) + [NOTE → aero](../blueprints/batches/NOTE_Ui_To_Aero_Plane_On_The_Far_Pad_Never_Departs.md) (the B-end pad); gap CE-6631 fixed |
| R6 | **T16 Fighting aboard** | a gunboat's two guns on two targets, men walking its deck, a river ambush | `gb-two-guns-two-targets` · `gb-deck-walk` · `sr-river-ambush` | tutorial | 📮 → **tutorial** (after T11) `2026-12-24`, CE-13180 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorial_T16_Fighting_Aboard.md)) — moved from ship (R-4439) |
| R7 | **T17 Moving rooms** | a lift and a train that carry men; boarding and riding | `mb-lift-ride` · `mb-train` | ui | ✅ ui `2026-12-24` (taken per the T14 handoff) — [takes](tutorials/TUTORIAL_T17_Moving_Rooms.md), key `tut-17-moving-rooms` 12/12; gaps CE-6621…CE-6625 fixed, CE-6626 filed |
| R8 | **T18 One unit, many squads** | a platoon placed as one aggregate unit that splits into squads and merges back | `agg-platoon-splits-into-squads` · `agg-merge-back` | either | ✅ ui `2026-12-24` (CE-13182) — key `tut-18-one-unit-many-squads` PASS 11/11; gap CE-6628 fixed; three platoon models red → NOTE to backend ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorial_T18_One_Unit_Many_Squads.md)) — ui's queue done |
| R9 | **T19 The carrier** *(user, `2026-12-24`: "another tutorial could be with the aircraft carrier")* | a carrier placed and sailing; a helicopter launches from and lands on her moving deck, its men step off; a jet launches off her bow (its recovery ⏸ on aero's CE-14029); deck hands among parked aircraft | `nv-carrier-deck` · `nv-carrier-heli-ride` · `nv-carrier-heli-land` · `nv-carrier-heli-launch` · `nv-carrier-plane-recovers-underway` · `nv-carrier-jet-launch` · `nv-carrier-jet-round-trip` | tutorial | ✅ ui `2026-12-24` (CE-13183) — key `tut-19-the-carrier` PASS 9/9; gaps CE-6629 (born on the sea bed) + CE-6630 (helo home, deck runway) fixed; the helo's landing ⏸ → NOTE to aero |
| R10 | **T20 The checkpoint** *(batch 3, user `2026-12-24`: "propose tutorials now")* | a checkpoint manned on a road: a routine car is checked and waved on; a car rams the barrier; a car bomb — the guards' rules of engagement set in the UI | cp-routine-car · cp-ram-barrier · cp-vbied · cp-compliant-bomber | ui | ✅ ui `2026-12-25` (CE-13188) — [takes](tutorials/TUTORIAL_T20_The_Checkpoint.md); keys `tut-20-the-checkpoint` 10/10 (routine car + car bomb) and `tut-20b-ram-barrier` 4/4 (the ram, guards held to Warn); gaps CE-6632 (a drawn route born named) + CE-6633 (the ROE force level) fixed; [NOTE → behaviors](../blueprints/batches/NOTE_Ui_To_Behaviors_Slow_Car_Read_As_Threat.md) |
| R11 | **T21 Triggers and objectives** *(batch 3, user `2026-12-24`: "propose tutorials now")* | the scenario's RULES built in the editor: an objective (reach / hold an area), a trigger that sends reinforcements when it is met, the mission's end — what the user sees in the objectives and triggers panels | sr-objectives-march · sr-triggers-march · mission-demo-bp | ui | ✅ ui `2026-12-25` (CE-13189): [takes](tutorials/TUTORIAL_T21_Triggers_And_Objectives.md), key `tut-21-triggers-and-objectives` 8/8; fixed CE-6634/6635/6638, filed CE-6636/6637 |
| R12 | **T22 The crowd** *(batch 3, user `2026-12-24`: "propose tutorials now")* | a protest at a police line: civilians gather, one provokes, it escalates; others cower — the crowd and the police placed and given their mood | ua-civ-protest · ua-civ-police-line · ua-civ-escalation · ua-civ-cower | ui | ✅ ui `2026-12-25` (CE-13190): [takes](tutorials/TUTORIAL_T22_The_Crowd.md), key `tut-22-the-crowd` 8/8 (incl. a realism row); P3s on CE-6592 |
| R13 | **T23 Indirect fire** *(batch 3, user `2026-12-24`: "propose tutorials now")* | a mortar team and an observer: the observer sees the target, calls fire, the rounds land — the fire mission set up in the UI | ua-indirect-fire · bt-mortar-roof | ui | ✅ ui `2026-12-25` (CE-13191): [takes](tutorials/TUTORIAL_T23_Indirect_Fire.md), key `tut-23-indirect-fire` 8/8 (adjust 25 s, fire for effect 67 s; danger close declared); P3s on CE-6592 |
| R14 | **T24 Night, smoke and weather** *(batch 3, user `2026-12-24`: "propose tutorials now")* | a sentry at night with light discipline; a vehicle pops smoke under fire; weather that cuts what a man sees | va-lights-night · va-pop-smoke · th-man-at-dawn · ua-weather-sensing | ui | ✅ ui `2026-12-25` (CE-13192): [takes](tutorials/TUTORIAL_T24_Night_Smoke_And_Weather.md), keys `tut-24-night-smoke-and-weather` 4/4 + `tut-24b-pop-smoke` 6/6; fixed CE-6640; blacked-out take ⏸ CE-6639 |
| R15 | **T25 The wounded** *(batch 3, user `2026-12-24`: "propose tutorials now")* | a man is hit, a comrade carries him to cover, the leader reorganises — casualty care placed and watched | ua-casualty-care · ua-casualty-care-leader · ua-casualty-care-heavy | ui | ✅ ui `2026-12-25` (CE-13193): [takes](tutorials/TUTORIAL_T25_The_Wounded.md), key `tut-25-the-wounded` 9/9; ⏸ the drill-ends row (two models red → [NOTE](../blueprints/batches/NOTE_Ui_To_Behaviors_Casualty_Care_Drill_Never_Ends.md)) |
| R16 | **T26 Water crossing** *(batch 3, user `2026-12-24`: "propose tutorials now")* | an AAV7A1 swims a river; a truck fords when ordered; a HMMWV refuses water too deep; a convoy takes the bridge — what the water lets each vehicle do | am-river-swim · vf-truck-ford-ordered · vf-hmmwv-too-deep · vf-convoy-takes-bridge | tutorial | 📮 → **tutorial** in order, CE-13194 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_3.md)) |
| R17 | **T27 The air show** *(batch 3, user `2026-12-24`: "propose tutorials now")* | three aircraft fly a display: a solo routine, a trio in formation, the full show — routes and formations authored in the UI | as-solo · as-trio · as-full-show | tutorial | 📮 → **tutorial** in order, CE-13195 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_3.md)) |
| R18 | **T28 Sea drones** *(R-4445 `2026-12-26`: sea drones are allowed — the FPVs a carrier releases are not part of this tutorial)* *(batch 3, user `2026-12-24`: "propose tutorials now")* | Magura / Sea Baby USVs launched at a frigate or a moored ship; the ship's defence — ⏸ waits on CE-13187 (the new USV and frigate types) and a model scenario (none yet — the walker writes the first one with the owning lane's review) | — (none yet) | tutorial | 📮 → **tutorial** in order, CE-13196 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_3.md)) |
| R19 | **T29 Clearing a house** *(batch 4, coordinator `2026-12-25` — ui finished batch 3)* | a squad told to clear a house: it stacks at the door, takes room by room, meets defenders — the clear order, the doors, the defenders placed in the UI | bc-house-clear · bc-room-clear · bc-house-defended · bt-doors | ui | ✅ ui `2026-12-25` (CE-13197) — `tut-29-clearing-a-house` 7/7; ✅ `2026-12-26` the back / north / south doors locked in the editor (CE-6641), key 7/7 |
| R20 | **T30 Shaping the ground** *(batch 4, coordinator `2026-12-25` — ui finished batch 3)* | a dozer breaches a wall and shapes the ground; a squad crosses a danger area under the new cover — the ground tools and the dozer's order | tt-ground-shaping · tt-dozer-breach · va-dozer-breach-wall · ua-squad-danger-crossing | ui | ✅ ui `2026-12-25` (CE-13198) — `tut-30-shaping-the-ground` 7/7 |
| R21 | **T31 Fire and movement** *(batch 4, coordinator `2026-12-25` — ui finished batch 3)* | a squad crosses open ground by bounds: one team covers while the other moves; fire distributed over the targets — the squad's order and its tactics settings | ua-bounding-overwatch · ua-fire-and-movement · ua-squad-bound-open-ground · ua-fire-distribution | ui | ✅ ui `2026-12-25` (CE-13199) — `tut-31-fire-and-movement` 6/6 |
| R22 | **T32 Blow the bridge** *(batch 4, coordinator `2026-12-25` — ui finished batch 3)* | engineers blow a bridge; a column finds the gap too wide and recovers another way — the demolition order and what the column does | bl-blow-the-bridge · bl-too-wide · bl-recover | ui | ⚠ ui `2026-12-25` (CE-13200) — `tut-32-blow-the-bridge` 6/6; ✅ `2026-12-26` the Charge Man waits on Layer A's task again (CE-6644), 6/6; the crossing on a laid span waits on NOTE_Ui_To_Backend_A_Tank_Stops_On_A_Laid_Span |
| R23 | **T33 The trainee's devices** *(batch 4, coordinator `2026-12-25` — ui finished batch 3)* | what a trainee operates, set up in the editor: a laser designator guiding a bomb, a remote weapon station laid on a target, range targets — placing the device and the station | dv-ltd-procedure · dv-ltd-guided-bomb · dv-rws-look-lay · dv-range-targets | ui | ✅ ui `2026-12-25` — `tut-33-the-trainees-devices` 5/5; CE-6645 fixed ([takes](tutorials/TUTORIAL_T33_The_Trainees_Devices.md)) |
| R24 | **T34 The drone pilot** *(batch 4, coordinator `2026-12-25` — tutorial walked every unblocked row)* | a drone station given to a soldier: the drone flies, its camera looks, a jammer cuts the link, the battery runs out — the station and the drone placed and linked in the UI | dv-drone-fly · dv-drone-camera · dv-drone-jammed · dv-drone-battery-out | tutorial | 📮 → **tutorial** in order, CE-13202 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md)) |
| R25 | **T35 Traffic and the convoy** *(batch 4, coordinator `2026-12-25` — tutorial walked every unblocked row)* | civilian traffic on the roads: a convoy stops at red lights, nobody cuts into it, it leaves the road and rejoins, a blocked road — the traffic demand and the convoy authored | cv-red-lights · cv-no-cut-in · cv-offroad-join-leave · cv-blocked-road | tutorial | 📮 → **tutorial** in order, CE-13203 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md)) |
| R26 | **T36 Attack from the air** *(batch 4, coordinator `2026-12-25` — tutorial walked every unblocked row)* | an attack helicopter and a strike aircraft given targets: the run-in, the attack, the air defence that answers — the aircraft's orders and the target | ua-air-attack · ua-air-strike · ua-air-defence · ah-flame-attack | tutorial | 📮 → **tutorial** in order, CE-13204 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md)) |
| R27 | **T37 The motorcycle raid** *(batch 4, coordinator `2026-12-25` — tutorial walked every unblocked row)* | insurgents on motorcycles: a drive-by, a grenade, a swarm raid, a parked bomb — the riders placed and given their attack | ua-moto-drive-by · ua-moto-drive-by-grenade · ua-moto-swarm-raid · ua-moto-parked-bomb | tutorial | 📮 → **tutorial** in order, CE-13205 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_4.md)) |
| R28 | **T38 The rifle range** *(batch 5, coordinator `2026-12-26` — the capability catalogue's features with no tutorial: MARKSMANSHIP-COURSES · SHOT-SCORING · TRAINEE-RIFLE)* | a marksmanship course set up in the editor: the lane, the targets, a trainee checks in, fires, every round is scored on the figure | mk-basic-check · mk-shot-record · dv-rifle-crosshair | ui | 📮 → **ui** `2026-12-26`, CE-13208 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_5.md)) |
| R29 | **T39 Training plan operations** *(batch 5, coordinator `2026-12-26`; re-dispatched the same day — user: "yes re-dispatch T39 as the web app tutorial")* | in the training WEB APP from `File › Training management…`: draft a plan, check it, publish it, assign it to a trainee, release a step; a GO unlocks the next, a NO-GO brings the cool-down and retraining; retire a plan | `tr-plan-publish` · `tr-mk-plan-unlock` · `tr-mk-plan-retraining` | ui | 📮 → **ui** `2026-12-26`, CE-13209 ([steer](../blueprints/batches/STEER_Coordinator_To_Ui_T39_Training_Plan_Web_App.md)) |
| R30 | **T40 The fire-control course** *(batch 5, coordinator `2026-12-26` — the capability catalogue's features with no tutorial: FIRE-CONTROL-COURSE)* | a gunner's fire-control course: the console, the procedure recorded and judged | fc-course-smoke-l1 · fc-procedure-record | ui | 📮 → **ui** `2026-12-26`, CE-13210 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_5.md)) |
| R31 | **T41 Faults and the instructor** *(batch 5, coordinator `2026-12-26` — the capability catalogue's features with no tutorial: REPLICAS-MALFUNCTIONS)* | the instructor injects faults into a trainee's devices (input, video) and repairs them — set up and triggered in the UI | mf-input-fault · mf-device-video-loss · mf-instructor-repair | ui | 📮 → **ui** `2026-12-26`, CE-13211 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_5.md)) |
| R32 | **T42 The machine gun and the rifle line** *(batch 5, coordinator `2026-12-26` — the capability catalogue's features with no tutorial: CREWED-WEAPONS · SMALL-ARMS-FIRE)* | a crewed M2 and a line of riflemen engage at range: who fires what, at what distance | m2-engage · c8-open-200 · ua-weapon-systems | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13212 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_5.md)) |
| R33 | **T43 The battalion fight** *(batch 5, coordinator `2026-12-26` — the capability catalogue's features with no tutorial: AGG-COMBAT)* | aggregate units fight: a battalion attacks, a unit breaks contact, a defence calls its fires — placed and ordered as units | agg-battalion-fight · agg-break-contact · agg-defend-fires | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13213 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_5.md)) |
| R34 | **T44 Boats under fire** *(batch 5, coordinator `2026-12-26` — the capability catalogue's features with no tutorial: BOAT-DAMAGE-SINKING)* | a boat is shot at, takes damage and sinks; a man goes overboard | nv-boat-under-fire · nv-boat-sinks · gb-man-overboard | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13214 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_5.md)) |
| R35 | **T45 Animals, archers and the sound of it** *(batch 5, coordinator `2026-12-26` — the capability catalogue's features with no tutorial: ANIMALS · ARCHERY-MOUNTED · AUDIO)* | animals that bolt and herds on a road, an archery contest, and what each sounds like | an-rabbit-bolts · bw-archery-contest · audio-herd-road | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13215 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_5.md)) |
| R36 | **T46 The trainee's check-in** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in TRAINEE-CHECK-IN; ⛔ no FPV / bomber / swarm, R-4445)* | a trainee checks in and is spawned with his kit; a taken spawn point, a busy replica and a missing kit are refused; check-out removes what was made for him | tr-checkin-point-taken · tr-checkin-replica-busy · tr-checkin-authored-role · tr-checkout-despawn | ui | 📮 → **ui** `2026-12-26`, CE-13216 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_6.md)) |
| R37 | **T47 Devices in the hand** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in DEVICE-OPERATION; ⛔ no FPV / bomber / swarm, R-4445)* | a man picks a device up off the ground, works its menu by its buttons, switches its sensor day / thermal / night, and operates one device stacked on another | dv-device-pickup · dv-menu-and-modes · dv-sensor-switch · dv-stacked-devices | ui | 📮 → **ui** `2026-12-26`, CE-13217 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_6.md)) |
| R38 | **T48 The crew cabin** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in CREW-CABIN; ⛔ no FPV / bomber / swarm, R-4445)* | trainees check into one vehicle's seats; each works only his own seat's device; the gunner lases; the crew share a hull view | tr-cabin-checkin · tr-cabin-driver-alone · tr-cabin-ltd-marks · tr-cabin-shared-view | ui | 📮 → **ui** `2026-12-26`, CE-13218 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_6.md)) |
| R39 | **T49 Fair judging** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in EPISODES-EVALUATION; ⛔ no FPV / bomber / swarm, R-4445)* | a course judges each trainee on his own: one joins late, one checks out mid-course, one dies and respawns — what each verdict says and why | tr-episode-late-join · tr-episode-checkout-mid · tr-episode-verdict-per-trainee · tr-episode-death-continue | ui | 📮 → **ui** `2026-12-26`, CE-13219 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_6.md)) |
| R40 | **T50 Boarding by sea** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in BOAT-BOARDING; ⛔ no FPV / bomber / swarm, R-4445)* | soldiers swim out to a boat and climb aboard, walk up a landing craft's ramp, land on a beach over its ramp; a jeep drives off it | nv-board-speedboat · nv-board-and-stand · nv-landing-craft-beach-standing · nv-landing-craft-jeep | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13220 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md)) |
| R41 | **T51 Boats that find their way** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in WATER-NAVIGATION; ⛔ no FPV / bomber / swarm, R-4445)* | boats route round an island, under a bridge past its pier, up a river in column; a ship docks at an exact berth | nav-around-island · br-boat-under-bridge · sr-river-transit · os-carrier-docks | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13221 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md)) |
| R42 | **T52 Air-to-air** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in AIR-COMBAT; ⛔ no FPV / bomber / swarm, R-4445)* | fighters on patrol find bandits by radar, fire missiles only inside range, use the gun on a turning target, and leave the fight when out of weapons | ac-cap · ac-head-on-shot · ac-guns-turning · ac-winchester | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13222 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md)) |
| R43 | **T53 The airfield circuit** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in AIRFIELD-OPS; ⛔ no FPV / bomber / swarm, R-4445)* | a plane taxis, takes off, lands into the wind, and goes around when the runway is blocked | af-takeoff · af-landing · af-wind-east · af-go-around | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13223 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md)) |
| R44 | **T54 Steering a canopy** *(batch 6, coordinator `2026-12-26` — capabilities no tutorial touches yet, in PARACHUTING; ⛔ no FPV / bomber / swarm, R-4445)* | a jumper under a steerable canopy flies his route and pattern, cuts a leg he cannot fly into the wind, and spirals down when released too high | ab-canopy-route · ab-route-headwind · ab-too-high | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13224 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md)) |
| R45 | **T55 The harbour attack** *(user `2026-12-26`: "ask drone lane which is free for the harbor attack, including missile amd ram boat attack and the drone release and giving them their target zone" — ⚠ walked by the **drone** lane, and the FPV release + target zone are in scope: the user's exceptions to R-4439 / R-4445)* | the support ship and her unmanned guns, three crewless boats on plans that wait for each other: the carrier releases its FPVs and gives them their target zone, the missile boat fires, the ram boat is set off; the alarm and the gunners running to their guns | `usv-harbour-attack` · `usv-hatch-release` · `usv-orders` · `usv-plans-wait` · `gw-gunner-runs-aboard` · `gw-gangway-boards` | drone | ✅ **drone** `2026-12-26`, CE-13225 — [takes](tutorials/TUTORIAL_T55_The_Harbour_Attack.md); key `tut-55-harbour-attack` 18/18; gaps CE-15006 … CE-15010 fixed; smoke 76/76 ([report](../blueprints/batches/REPORT_Drone_Tutorial_T55_Harbour_Attack.md)) |
| R46 | **T56 The remote weapon station** *(batch 7, coordinator `2026-12-26` — ui walked batch 6; capabilities no tutorial touches, in REMOTE-WEAPON-STATION)* | a gunner lays a vehicle's RWS with the stick, picks single / burst / auto, locks and leads a moving target, ranges a parked one; one console commanding two remote guns | dv-rws-mg · dv-rws-modes · dv-rws-lock · dv-rws-point · dv-rws-two-guns | ui | 📮 → **ui** `2026-12-26`, CE-13226 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_7.md)) |
| R47 | **T57 Guided missiles** *(batch 7, coordinator `2026-12-26` — ui walked batch 6; capabilities no tutorial touches, in GUIDED-MISSILE-OPERATION)* | a command-guided missile fired through its sight, a manual one steered by stick, a lock-on one that will not launch untracked, a wire-linked one re-targeted in flight, a seeker that loses its lock behind cover | dv-sight-procedure · dv-steer-manual · dv-lock-fire · dv-retarget-in-flight · dv-lock-lost | ui | 📮 → **ui** `2026-12-26`, CE-13227 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_7.md)) |
| R48 | **T58 Running a marksmanship course** *(batch 7, coordinator `2026-12-26` — ui walked batch 6; capabilities no tutorial touches, in MARKSMANSHIP-COURSES)* | a qualification course raises its targets and records one GO / NO-GO; an engagement course with civilians; a stress course; fire positions on cue; movers that need lead | mk-qualification · mk-advanced-check · mk-stress · mk-positions · mk-movers | ui | 📮 → **ui** `2026-12-26`, CE-13228 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_7.md)) |
| R49 | **T59 The trainee's rifle** *(batch 7, coordinator `2026-12-26` — ui walked batch 6; capabilities no tutorial touches, in TRAINEE-RIFLE)* | wind drifts the round; an instructor gives the trainee a stoppage he clears by charging; natural stoppages only when a chance is set; a replica's magazine drives the man's weapon | mk-wind · wm-instructor-stoppage · wm-natural-seeded · tr-device-magazine | ui | 📮 → **ui** `2026-12-26`, CE-13229 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_7.md)) |
| R50 | **T60 Flame** *(batch 7, coordinator `2026-12-26` — tutorial walked batch 6; capabilities no tutorial touches, in FLAME-WEAPONS; ⛔ R-4445)* | a flamethrower burns what its jet reaches; flame put through a bunker's opening; incendiary rules that hold the flame near civilians; ground set burning by a napalm strike | fl-flamethrower-cone · fl-clear-the-bunker · fl-roe-holds · fl-napalm-strike | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13230 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_7.md)) |
| R51 | **T61 Archers** *(batch 7, coordinator `2026-12-26` — tutorial walked batch 6; capabilities no tutorial touches, in ARCHERY-MOUNTED; ⛔ R-4445)* | an ambush by silent archers; the arrow's arc led by its flight time; a crossbow's slow re-span; a bow nobody hears outside sight | archer-ambush · bw-arrow-arc · bw-crossbow · bw-unheard | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13231 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_7.md)) |
| R52 | **T62 The big map** *(batch 7, coordinator `2026-12-26` — tutorial walked batch 6; capabilities no tutorial touches, in TERRAIN-SCALE; ⛔ R-4445)* | a fine harbour inset joined to a coarse outer world: a boat sails out of the inset, men walk out of the village onto the coarse ground and take cover there, a vehicle crosses a river by bridge far outside | sp-boat-leaves-the-inset · sp-walk-out-of-the-village · sp-cross-country-bridge · sp-cover-out-there | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13232 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_7.md)) |
| R53 | **T63 The dogfight** *(batch 7, coordinator `2026-12-26` — tutorial walked batch 6; capabilities no tutorial touches, in AIR-COMBAT; ⛔ R-4445)* | pilot skill decides a duel; a low fighter beams a radar missile into the notch; two missiles inbound at once; a jet dodges the SAMs on its route | ac-skill-decides · ac-radar-chaff-beam · ac-two-missiles · ac-sam-dodge | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13233 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_7.md)) |
| R54 | **T64 Crossing danger** *(batch 7, coordinator `2026-12-26` — tutorial walked batch 6; capabilities no tutorial touches, in MARCH-DANGER-CROSSING; ⛔ R-4445)* | a squad marches in file; a lone man rates a road crossing and crosses it; a squad meets contact mid-crossing and fights; a squad low on ammunition holds | ua-squad-march-loose · ua-danger-crossing · ua-squad-danger-crossing-contact · ua-squad-danger-crossing-hold | tutorial | 📮 → **tutorial** `2026-12-26`, CE-13234 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_7.md)) |
| R55 | **T65 The submarine** *(drone's batch 1, coordinator `2026-12-26` — R-4449: drone is a third walker; capabilities no tutorial touches, in SUBMARINES; ⛔ R-4445)* | a Type 209 dives when it sees an enemy and is hidden by the water, looks round and surfaces; on the surface it puts a squad ashore in rubber boats; the squad goes inland at night and attacks a guard post | us-dive-and-hide · us-land-the-team · us-raid-ashore | drone | 📮 → **drone** `2026-12-26`, CE-13235 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Drone_Tutorials_Batch_1.md)) |
| R56 | **T66 The amphibious raid** *(drone's batch 1, coordinator `2026-12-26` — R-4449: drone is a third walker; capabilities no tutorial touches, in BOAT-BOARDING; ⛔ R-4445)* | a platoon asks its ship for lift, the ship launches RHIBs with the stowed squads, a landing craft beaches and backs off, a gunboat covers the landing and shifts its fire off the beach | sr-raid-opposed · sr-ship-raid-quiet · nav-beach | drone | 📮 → **drone** `2026-12-26`, CE-13236 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Drone_Tutorials_Batch_1.md)) |
| R57 | **T67 The gunboat fight** *(drone's batch 1, coordinator `2026-12-26` — R-4449: drone is a third walker; capabilities no tutorial touches, in BOAT-COMBAT; ⛔ R-4445)* | two gunboats duel and the damaged one withdraws; a gun run of repeated firing passes; riflemen on a fast deck; men in an open well fight over its sides | gb-duel · sr-gun-run · gb-deck-rifles · nv-well-firefight | drone | 📮 → **drone** `2026-12-26`, CE-13237 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Drone_Tutorials_Batch_1.md)) |
| R58 | **T68 Eject and evade** *(drone's batch 1, coordinator `2026-12-26` — R-4449: drone is a third walker; capabilities no tutorial touches, in HELI-TROOP-LIFT; ⛔ R-4445)* | a squad fast-ropes from a hovering helicopter onto a roof; a pilot ejects from a shot-up aircraft, lands under his canopy and moves away from the enemy | ua-fast-rope-roof · ua-eject · ua-shootdown-eject | drone | 📮 → **drone** `2026-12-26`, CE-13238 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Drone_Tutorials_Batch_1.md)) |
| R59 | **T69 Free-fall teams** *(drone's batch 1, coordinator `2026-12-26` — R-4449: drone is a third walker; capabilities no tutorial touches, in PARACHUTING; ⛔ R-4445)* | soldiers walk up a C-130's ramp; a HAHO team opens high and glides as a stack behind its leader; a HALO team opens low and lands together; a jumper shot under canopy | mb-c130-board · ab-haho-team · ab-halo-team · ab-route-shot-at | drone | 📮 → **drone** `2026-12-26`, CE-13239 ([handoff](../blueprints/batches/HANDOFF_Coordinator_To_Drone_Tutorials_Batch_1.md)) |

### 2d. Done

T1 · T1b · T2 · T4 · T4b — walked, answer keys `tut-1-house-duel`, `tut-1b-house-duel-plan`, `tut-2-squad-house`, `tut-4-defend-area`,
`tut-4b-defend-area-platoon`, all in the regression suite ([House Defence §5](TUTORIAL_Editor_House_Defence.md)).

## 3. The outlines — the walker turns each into its tutorial file

Each outline names the stage, the Build steps and what the Watch must show. ⚠ **Every editor path below is a GUESS until walked** — finding that it
is missing IS the walk's job (§1 ③). The model scenarios are where the stage, the numbers and the realism rows can be copied from.

### 3.1 Common stage rules

Copy the terrain and the place from the model scenario named; build everything else in the editor. Keep the scene small enough to film (≤ 3 min
of Watch). Name the units as a viewer would read them (*Squad 1*, *Drone team*).

### 3.2 M1 — Dig in *(queue A1; outline in [Modern Front §3](TUTORIAL_Modern_Front.md), now unblocked)*

- **Stage:** `city-battle` (its 1 m grid — earthworks do not form on a 10 m grid, CE-13001).
- **Build:** *Terrain ▸ Earthworks* — a **Ditch** as a trench, two **Foxholes**, a **Dugout**, a **Side dugout** off the trench, a **Bunker** on it ·
  a Blue squad with its men ordered to *Defend* the trench · a Red squad 200 m off ordered to *Attack* it · M1's slope steps (§3 of the M doc).
- **Watch:** the Blue men take the boards and fire from them; the man in the foxhole survives where a man in the open does not; Red goes to ground.
- **Rows:** ≥ 6 Blue men in fighting positions; none upright in enemy sight once Red fires (the `front-trench-occupy` rows).

### 3.3 T9 — Underground *(queue A2)*

- **Stage:** `city-battle`, by the river (`ug-tunnel-under-river`).
- **Build:** *Earthworks ▸ Tunnel* (a line) from a trench to the far bank · an **Underground post (zigzag shaft)** · the **Ladder** tool on a
  building wall · a squad ordered to *Move* through the tunnel to the far exit · a man ordered up the ladder to the roof · a Red FPV ordered at a man
  in a dugout.
- **Watch:** the squad goes down, through and out; the man climbs to the roof; the FPV flies into the dugout (`ug-fpv-into-dugout`).
- **Rows:** the squad's men reach the far exit; the climber is on the roof; the tunnel's men are never seen from above while inside.

### 3.4 T12 — Mines and weather *(queue A3)*

- **Stage:** the road of `mf-clear-lane-and-cross`.
- **Build:** the **Minefield** tool across the road · a convoy on a route through it · engineers ordered to recon and clear a lane · a
  **Weather Region** (fog) drawn over part of the route.
- **Watch:** the lead vehicle halts at the field (or strikes a mine and the rest halt); engineers mark and clear a lane; the convoy crosses; inside
  the fog the enemy is seen later (`ua-weather-regions`).
- **Rows:** the convoy crosses through the cleared lane; no vehicle enters the field off the lane after it is marked.

### 3.5 T8a — The APC drop-off *(queue B1)*

- **Stage:** `demo-city`, the street of `uc-convoy-hit`.
- **Build:** an armoured carrier and an infantry squad *with its men* · *Put aboard* the squad · the carrier's route with a **Hold: Unload** stop ·
  the squad's order after it dismounts (*Clear building* or *Defend*).
- **Four editor questions to measure first** (never measured, House Defence §1): where *Put aboard* lives (the carrier's form or the squad's) · whether
  the route offers *Hold: Unload* · how the squad's order after the ride is given · whether the carrier can be told to withdraw after the drop.
- **Watch:** the carrier drives in, stops, the squad dismounts at the rear and goes to its order.
- **Rows:** the squad is aboard at start; every man is out within 20 s of the halt; the squad starts its order.

### 3.6 M2 — The drone kill chain *(queue B2)*

- **Stage:** `front-line` (`front-team-post`) or `demo-city` (`front-seen-then-struck`) — the walker picks the one that films better and says why.
- **Build:** a **drone team post** with its drone stock · a recon drone ordered to watch an area · a Red mortar in that area · a Red soldier with a
  hand jammer · the scenario's share of fibre-optic drones.
- **Editor questions:** where the post's drone stock is set · where the fibre share is set · how a jammer is given to a man.
- **Watch:** the recon drone circles; it sees the mortar; minutes later a strike drone launches from the post and hits it; a radio drone dies in the
  jammer's range, a fibre drone flies on.
- **Rows:** from `front-seen-then-struck` and `front-radio-vs-jammer`.

### 3.7 T10 — Air assault and the drop *(queue B3)*

- **Stage:** `test-town` (`ua-air-assault`); the drop on `basic-desert` (`ua-airborne-drop`).
- **Build:** a UH-60 and a squad *Put aboard* · its route to a landing zone with *Hold: Unload* (or fast-rope) · the squad's order after landing ·
  a C-130 with paratroopers and a drop zone.
- **Watch:** the helicopter lands, the squad gets out and moves off; the paratroopers drop, land and assemble.
- **Rows:** from `ua-air-assault` and `ua-airborne-drop`.

### 3.8 T11 — From the sea *(queue B4, waits on backend)*

- **Stage:** `coast`.
- **Build:** a speedboat and a squad *Put aboard* · a route to the beach with *Hold: Unload* · the squad's order ashore · a man in the water off the boat.
- **Watch:** the boat runs in and grounds; the squad wades ashore and moves inland; the man swims to the bank.
- **Rows:** from `nv-speedboat-to-beach` and `nv-wade-ashore`.

## 4. Why these, in this order

| decision | why |
|---|---|
| finish what was promised before the new (T8a first in B; T3 the moment CE-4992 closes) | the user: *"maybe we haven't even implemented all the tutorials we wanted, so please get back to it"* |
| queue A = the ground, queue B = carriers and drones | the ground's editor tools (Earthworks, Ladder, Minefield, Weather Region) are ui's to fix; carriers and drones are mostly order and form questions a non-ui walker can measure and file |
| a new `tutorial` lane as the second walker | 🔒 the user, `2026-12-23`: *"Drone lane is still occupied. Please move the tutorials from drone to a new session that I will create. It's called tutorial."* A lane whose whole job is walking. ⛔ SUPERSEDED the same day: ship, then drone (both busy) |
| M2 before T10 and T11 | every scenario it rests on passes today; the drone war is the newest work and the most asked-about |
| T6 / T7 left waiting | their vehicle tactics are not built (CE-4993) — a tutorial now would film the gap |
