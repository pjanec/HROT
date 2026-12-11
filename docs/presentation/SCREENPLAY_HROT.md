<!--STATUS
state: LIVE
updated: 2026-12-11
current-answer: the whole file — the takes in order, each with its subtitles
stale-below: none
related-designs:
  - PITCH_HROT.md — the message, the evidence for every claim, the gaps (this file supersedes its §2 sequence table)
  - ../CAPABILITIES.md — OWNS the capabilities and the scenario behind each demo
  - ../RUNBOOK_Filming.md — how to film a scenario (director, Unreal)
-->

# Screenplay — HROT, a CGF and simulation engine

🔒 User, `2026-12-11`: *"I basically need infographics and subtitles for the video sequences … just the description of the slides or takes or
stills and the subtitles … incorporate to the screenplay the capabilities with some demos."*

**Take types:** 🖼 infographic (`diagrams/NN-*.svg`) · 🎬 3-D clip (film the scenario named; Unreal or the 3-D view) · 🖥 editor clip (screen
recording) · 📷 still. **Subtitles:** one line per card, shown in order; ≈ 3 s each.
Every scenario named passes its machine checks today.

## 1. Opening

| # | type | on screen | subtitles |
|---|---|---|---|
| 1.1 | 🎬 | `uc-urban-battle` — a wide shot of the town battle | Forces that think. · On any terrain. · In any image generator. |
| 1.2 | 📷 | title card: **HROT** | Computer-generated forces, rebuilt for today. |
| 1.3 | 🖼 `07-capabilities-at-a-glance` | the nine areas | From one soldier to a battalion. · Every capability proven by a test scenario. |

## 2. The architecture

| # | type | on screen | subtitles |
|---|---|---|---|
| 2.1 | 🖼 `01-brain-muscle-contract` | the three columns, then each intent / status row lights up | The brain decides. · The muscle acts — and reports. · They share no code. Only components. |
| 2.2 | 🖼 `01` zoom on one row | `NavigationIntent` → / ← `NavigationStatus` | The brain writes an intent. · The muscle answers with a status. · One writer per component. |
| 2.3 | 🖼 `06-intent-status-animated` (MP4, ×2) | the order travels out, the unit moves, the status returns | An order, end to end. · Running … arrived. |
| 2.4 | 🖼 `03-four-seams` | the four columns, one by one | Four seams to the world: · what can I see and hear · find me a good place · how do I get there · move me, this way. |
| 2.5 | 🖼 `04-bring-your-own-muscle` ⭐ | the reference muscle, then "Your simulation host" slides in | HROT's muscle is a reference. · Replace it with your own. · The behaviours run unchanged. |
| 2.6 | 🖼 `02-one-process-or-cluster` | left half, then right half | One process on a laptop. · Or a cluster across machines. · The same scenario. The same result. |
| 2.7 | 🖥 | the editor running a scenario, then the same scenario on a cluster (node list in the orchestrator panel) | No broker. Nodes find each other. · A late node catches up. |
| 2.8 | 🖼 `13-centralized-player-stations` | the server, then the seats light up one by one | Or keep it simple: · one server — the editor. · Player stations join over DPS — one seat each. |
| 2.9 | 🎬 | two trainees at Unreal stations: join, pick a unit, possess it, drive and fire — the editor beside them | Each seat fully interactive. · One machine to run. One to maintain. |
| 2.10 | 🖼 `14-flexible-deployment` | A, then B, then C light up; the comparison strip last | Or make every station a full HROT node — · sharing the whole simulation, every detail live. · Or mix both. · Thin where it is enough. Full where it matters. |
| 2.11 | 🖼 `15-network-is-a-plugin` | the internals, the seam, then the three implementations | The internals never see a wire type. · Translators convert at the edge. · In one process: no network at all. · Across machines: DDS — or your own transport. |

### 2.12 The data model — for the technical audience

| # | type | on screen | subtitles |
|---|---|---|---|
| 2.12.1 | 🖼 `31-component-catalogue` | the families light up, largest first | Hundreds of component types, in families. · Every system shares them. · The same tools see them all. |
| 2.12.2 | 🖼 `32-component-model` | storage, then the two kinds, then the policies and patterns | Our own ECS, built for simulation. · Each entity carries just what it needs. · Every type says where its data goes: saved, recorded, or neither. |
| 2.12.3 | 🖥 the editor: the Entity Inspector on a soldier, then on a tank — different component sets; `GET /components` in a terminal | screen recording | The full list, with every field — on any node. |

## 3. Middleware — your image generator

| # | type | on screen | subtitles |
|---|---|---|---|
| 3.1 | 🖼 `05-middleware-any-ig` | HROT → gateway → three outputs | HROT is middleware. · The pictures come from your image generator. |
| 3.2 | 🎬 | the same moment: HROT's 3-D map, then Unreal | Our maps are engineering views. · Unreal renders the trainee's world. |
| 3.3 | 🎬 | a director film rendered by Unreal (`uc-urban-battle` take) | Films and stills — rendered frame by frame by the image generator. |

## 4. The editor — monitor and edit

| # | type | on screen | subtitles |
|---|---|---|---|
| 4.1 | 🖼 `11-editor-three-modes` | EDIT · LIVE · REVIEW | One editor. · Build, run, review. |
| 4.2 | 🖥 | the scenario opened: 2-D map, ORBAT, Details | Every unit, its orders and its state — in one place. |
| 4.3 | 🖥 | play · pause · step one frame · change the time scale | Play, pause, step a single frame. · Every node stays in step. |
| 4.4 | 🖥 | select a soldier → Details: his current decision and its inputs | See why: · the decision, its inputs, its history. |
| 4.5 | 🖥 | Add Entity picker → place a squad into the running battle | Add units while it runs. |
| 4.6 | 🖥 | draw a phase line / an area; give an order on the map | Orders and control measures, drawn on the map. |
| 4.7 | 🖥 | a scenario rule: *when* a squad reaches the bridge *do* send the reserve | Rules that react: when … do … |
| 4.8 | 🖥 | the instructor injects an event (a device fault from the Malfunctions tab) | Inject events and faults — live. |
| 4.9 | 🖼 `10-three-ways-to-author` | the three forms | Behaviour as graphs: · trees, state machines, blueprints. |
| 4.10 | 🖥 | open a behaviour tree; change a node; the unit in the battle changes behaviour | Edit a behaviour. · It takes over without a restart. |
| 4.11 | 🖥 | the same, connected to a live cluster | The same editor, on a live cluster. |
| 4.12 | 🖼 `09-record-review-branch` | the timeline | Every run is recorded. |
| 4.13 | 🖥 | pause the live run → rewind → show the moment → resume live | Pause. Rewind. Show what happened. · Resume live. |
| 4.14 | 🖥 | open a recording; seek; then *go live* from a chosen moment | Open it later. · Or start a new exercise from any moment. |

## 4b. The behaviour library — ready to use, tuned, explainable

| # | type | on screen | subtitles |
|---|---|---|---|
| 4b.1 | 🖼 `16-behaviour-library` | the big number, then the bars grow | Not a shell. · Well over a hundred ready-to-use behaviours, plays and standing orders. |
| 4b.2 | 🖼 `17-behaviour-catalogue` | the eight domains, one by one | From one soldier to aircraft and crowds. · ✓ = proven by a passing scenario. |
| 4b.3 | 🖼 `19-tune-with-sliders` | each slider moves | Tune a unit with five sliders. · Bravery. Obedience. Nerve. Resolve. Proficiency. · No programming. |
| 4b.4 | 🖥 `ts-fire-discipline` | the Brain tab: drag Nerve and Proficiency down on one squad; run; it breaks while the other holds | The same behaviour — different soldiers. |
| 4b.5 | 🖼 `20-standing-orders` | who decides, then the SOP rows light up one by one | Standing orders: what a unit does when nobody tells it. · The first true row wins. · Units are never brain-dead. |
| 4b.6 | 🖼 `21-utility-decisions` | the four steps, then the bars of the example | Utility decisions: scored, not scripted. · Inputs, curves, scores — the best option wins. |
| 4b.7 | 🖥 | a soldier under fire; the Brain tab's "Why" shows Take cover winning, then Suppress as the fire stops | See why — live: every decision, its inputs, its margin. |
| 4b.8 | 🖼 `22-composed-behaviours` | the chain from company to soldier | State machines command. Trees execute. A utility decision chooses. · Composed — not monolithic. |
| 4b.9 | 🎬 `cc-battalion` | the company assault, cut with the chain diagram | The whole chain, in one battle. |
| 4b.10 | 🖼 `23-aggregated-units` | the slot grid, then move · sense · fight, then the resolution ladder | Whole units fought as numbers. · They move, sense and fight by probability. · When the fight comes close — they split into real units. · And merge back after. |
| 4b.11 | 🎬 a stochastic-unit scenario (e.g. `llm-company-aggregated`) | NATO symbols moving on the map; one platoon splits into squads as the enemy nears | 🧪 Experimental — already merged. |
| 4b.12 | 🖼 `25-objectives-and-evaluation` | objectives, measures, rules, then the evidence strip | Judged by measurable conditions — not by impression. · Objectives. Measures. Rules that react. · Every score traces back to its moment. |
| 4b.13 | 🖼 `26-self-training` | the six steps, then management and the training types | Self-training: check in, choose, brief, run, debrief. · A plan that unlocks. Proficiency that fades. · Every attempt kept. |

### 4b.14 An LLM in the commander's seat 🧪

| type | on screen | subtitle |
|---|---|---|
| 🖼 | `diagrams/27-llm-commander.svg` | *A language model can command the platoon or the company.* · *It reads a text briefing: places, terrain facts, squad reports, the radio log.* · *It answers with one decision: intent, orders, contingencies.* · *Squads and soldiers stay game AI — tested, deterministic, recorded.* · *The model can run locally.* |
| 🎬 | `llm-platoon-attack` from the editor; the commander's radio log beside the map | *The commander only knows what his squads report.* |
| 🎬 | `llm-platoon-duel` — two model commanders against each other | *Two minds, one battle — and every call is logged for the debrief.* |

## 5. Capabilities — the demo reel

8–10 s per 🎬 clip; a chapter card (📷) before each chapter.

### 5.1 The soldier

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.1.1 | 🎬 `uf-alone-under-fire` | a man crosses, drops at a near miss, rushes on | Under fire: crouch, drop, wait, rush. |
| 5.1.2 | 🎬 `ua-attack-approach` | he picks cover from the candidates (EQS markers on) | Cover found by query — not scripted. |
| 5.1.3 | 🎬 `pe-seen-shooter` | the shooter heard but unseen, then seen | He acts on what he perceives — never on ground truth. |
| 5.1.4 | 🎬 `ts-fire-discipline` | militia break under fire; regulars hold | Stress per man. · Militia break. Regulars hold. |
| 5.1.5 | 🎬 `ua-casualty-care` | covering fire; the medic drags a wounded man to cover | Wounds, casualty care, evacuation. |
| 5.1.6 | 🎬 `ua-civ-neutral-gate` | soldiers among civilians; no one aims at them | Rules of engagement, built in. |

### 5.2 Squad, platoon and the command chain

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.2.1 | 🎬 `uf-squad-under-fire` | the squad reacts to contact | React to contact. |
| 5.2.2 | 🎬 `ua-bounding-overwatch` | one team moves, one covers | Bounding overwatch. |
| 5.2.3 | 🎬 `pc-attack-dry` | base of fire, flank, assault, consolidate | A platoon attack, objective by objective. |
| 5.2.4 | 🎬 `pc-defend-house` | defenders at windows; AI on both sides | A platoon defence — AI against AI. |
| 5.2.5 | 🖼 `08-command-chain` | orders down, reports up | A real command chain. · Orders go down. Reports go up. |
| 5.2.6 | 🖥 `uc-request-chain-dry` | the HQ's log: a SPOT report, then the strike it sends | The HQ answers with the right asset. |
| 5.2.7 | 🎬 `ua-casualty-care-leader` | the leader falls; the next takes command | A fallen leader hands over command. |
| 5.2.8 | 🎬 `cc-battalion` | a company assault with mortars and smoke; the reserve committed | A company assault — and a reserve when it stalls. |

### 5.3 Built-up areas

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.3.1 | 🎬 `bc-house-clear` | a squad clears a house room by room; civilians inside spared | House clearing, room by room. |
| 5.3.2 | 🎬 `bt-window-duel` | duel from windows, storey by storey | Fighting from a building. |
| 5.3.3 | 🎬 `bt-doors` | doors opened, locked, breached | Doors and windows that matter. |
| 5.3.4 | 🎬 `bt-grenade-posture` | a blast in a room: prone man spared, standing man hurt | Blast and fragments inside buildings. |

### 5.4 Vehicles

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.4.1 | 🎬 `ua-tank-ammo` | the tank picks a round per target | The round chosen for the target. |
| 5.4.2 | 🎬 `ua-tank-corner` | a tank fights from cover at a corner | Armour fights from cover. |
| 5.4.3 | 🎬 `va-pop-smoke` | a missile launch; the vehicle pops smoke | Smoke against an incoming missile. |
| 5.4.4 | 🎬 `uc-convoy-hit` | a convoy is hit; the squad dismounts and fights | Convoys: contact, dismount, fight, remount. |
| 5.4.5 | 🎬 `cp-routine-car` | a vehicle checkpoint at work | Checkpoints. |

### 5.5 Air and air defence

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.5.1 | 🎬 `ac-dogfight-1v1` | two jets in a turning fight | Dogfights, decided by pilot skill. |
| 5.5.2 | 🎬 `ac-ir-defeated` | flares; the missile misses | Missiles that can be beaten. |
| 5.5.3 | 🎬 `sam-site` | search and tracking radars, a launch | A radar air-defence site. |
| 5.5.4 | 🎬 `ac-gcas-ridge` | a jet pulls up over a ridge | Jets that never fly into the ground. |
| 5.5.5 | 🎬 `ua-drone-shelter` | an FPV drone dives; a vehicle hides under a roof | FPV drones — and the cover that beats them. |
| 5.5.6 | 🎬 `ua-air-rescue` | a medic carries a pilot to a helicopter | Air assault and rescue. |

### 5.6 Fires, obstacles and a changing world

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.6.1 | 🎬 `ua-indirect-fire` | the observer adjusts; fire for effect | Indirect fire: adjust, then fire for effect. |
| 5.6.2 | 🎬 `mf-engineers-answer` | engineers trace and mark a minefield, cut a lane | Minefields — and the engineers' answer. |
| 5.6.3 | 🎬 `bl-river-crossing` | a bridge laid; the column crosses | Gap crossing. |
| 5.6.4 | 🎬 `va-dozer-breach-wall` | a bulldozer breaches a wall; infantry pass | Walls, craters and trees change — for everyone at once. |
| 5.6.5 | 🖼 `18-dynamic-terrain` | the run column, item by item | A world that changes — while it runs. · Windows break. Walls breach. Craters. Bridges laid — and blown. · Every node sees it at once. The AI re-plans. |
| 5.6.6 | 🎬 `gw-shoot-the-window` | a window shot out, then the line of fire through it | Glass that breaks — and changes the fight. |

### 5.7 Civilians and the asymmetric fight

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.7.1 | 🎬 `ua-civ-routine-alarm` | daily life, then an alarm | Pattern of life. |
| 5.7.2 | 🎬 `ua-civ-police-line` | a police line and a crowd | Crowds, riots, police. |
| 5.7.3 | 🎬 `ua-armed-blend-back` | an armed man hides his weapon; the soldiers remember him | Hostile intent, judged by each observer. |
| 5.7.4 | 🎬 `civ-afghan-village` | a village with regional dress | Regional people and dress. |

### 5.8 Training — trainees in the loop

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.8.1 | 🖥 `tr-station-screens` | log in → choose → brief → run → debrief | The trainee station: a plan, levels, progress. |
| 5.8.2 | 🎬 `tr-checkin-spawn` | a trainee checks in with his replica rifle; he appears on his lane | Check in with real equipment. |
| 5.8.3 | 🖥 `tr-mk-debrief` | the marksmanship debrief: holes on the face, the aim trace | Marksmanship: every shot recorded and scored. |
| 5.8.3b | 🖼 `33-simulated-devices` | the six overlays light up one by one, then the strip below | Simulated devices — the trainee's own equipment. · Each with its own logic, screen and controls. · Worked like the real one — even while paused. |
| 5.8.3c | 🖼 `34-debriefs` | the four debrief pages, one by one | Every run ends in a debrief. · A verdict, the evidence, a replay from that moment. · And what to train next. |
| 5.8.4 | 🎬 `dv-drone-fly` | flying a drone from the ground station | Drone operator training. |
| 5.8.5 | 🎬 `dt-reaction-met` | a link loss injected; the trainee recovers; the card in the debrief | Faults injected. · The reaction judged. |
| 5.8.6 | 🎬 `dv-ltd-guided-bomb` | binoculars, rangefinder, the designator; the bomb follows the spot | Observe, range, designate. |
| 5.8.7 | 🎬 `tr-cabin-drive` | driver and gunner in one vehicle | Crew cabins: driver and gunner together. |

### 5.9 The exercise is judged

| # | type | on screen — demo | subtitles |
|---|---|---|---|
| 5.9.1 | 🖥 | the objectives panel ticking during `pc-attack-dry` | Objectives, scored live. |
| 5.9.2 | 🖥 | click a verdict → the evidence: when, who, the replay | Evidence for every judgement. |

### 5.10 Terrain and traffic

| # | type | on screen | subtitles |
|---|---|---|---|
| 5.10.1 | 🖼 `29-terrain-from-osm` | the five steps, then the feature table | Any place on OpenStreetMap. · Search, draw, preview, import. · Every house enterable. |
| 5.10.2 | 🖥 the editor: File ▸ New ▸ Terrain from OpenStreetMap…, search a town, draw the box, the preview counts, Import, then the new scenario on the 3-D map | screen recording, sped up during the import | Your area of operations — in minutes. |
| 5.10.3 | 🎬 `te-osm-bridge` | troops and traffic cross a bridge imported from the map | A bridge on the map is a bridge in the fight. |
| 5.10.4 | 🖼 `30-sumo-traffic` | the three boxes, then the interaction rows | Living roads. · SUMO drives the traffic. · Traffic that reacts to the fight. |
| 5.10.5 | 🖥 the `demo-city` recipe, live: an order to fire into the air by hand | busy streets; the shot; pedestrians scatter and shelter | A shot nearby — and the street empties. |
| 5.10.6 | 🎬 `cv-blocked-road` | a convoy driving in the traffic stops behind a broken-down truck, waits as one column, moves on when it is cleared | Our convoy drives in the traffic — and keeps its column. |

## 6. Trust and close

| # | type | on screen | subtitles |
|---|---|---|---|
| 6.1 | 🖼 `12-numbers` | the four numbers, one by one | The same result at 1, 4 or 8 threads. · Tens of thousands of automated tests. · Hundreds of scenarios judged by machine. |
| 6.2 | 🖼 `24-ai-agent-loop`, then 🖥 a terminal: an agent calls `/help`, loads a scenario, runs `/director/verify`, takes `/director/stills` | the seven steps around the loop, then the live calls | Hundreds of routes on every node. · An AI agent goes from requirement to a proven feature: · design, build, test scenario, judgement, snapshots, regression. |
| 6.2b | 🖼 `28-observability`, then 🖥 the editor: the Entity Inspector on a soldier, a field edited live, a data breakpoint stopping the run, the Watch panel; then the same calls over HTTP in a terminal | each tile lights in turn; split screen at the end — the window and the route | Built to be watched. · Every value visible — every value editable. · Stop the world on any condition. · The same tools for the developer and the AI agent. |
| 6.3 | 🖼 `04-bring-your-own-muscle` | the bring-your-own slide again | Keep your environment. · Take our brain. |
| 6.4 | 📷 | **HROT** + contact | — |

## Making the assets

| asset | how |
|---|---|
| infographics | `python3 scripts/gen-pitch-diagrams.py` → `docs/presentation/diagrams/` (1600 × 900; scale freely); PNG: `node scripts/render-slides.js` — see [README.md](README.md) §4 |
| the animation `06` as MP4 | render frames in a headless browser (`pauseAnimations`, `setCurrentTime(i/30)`, 300 frames) → `ffmpeg -framerate 30 -i f%04d.png -c:v libx264 -pix_fmt yuv420p 06.mp4` |
| 🎬 clips | director through Unreal ([RUNBOOK_Filming.md](../RUNBOOK_Filming.md)), or screen-record the 3-D view |
| subtitles | the cells above, one card per "·"; a `.srt` is a straight copy once the clips are timed |
