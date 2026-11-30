<!--STATUS
state: LIVE
updated: 2026-11-30 (U-23, U-24 — coordinator: the input flight recorder; UI defects caught by tests) · 2026-11-10 (U-16 … U-19 — coordinator: real-place terrains, destructible buildings, real scale, the merged review; U-13 … U-15 moved back into §2's table) · 2026-11-08 (U-15 — ui) · 2026-10-30 (first version — coordinator, at the user's request)
current-answer: the whole file — §1 the picture, §2 the usages, §3 how to add one
stale-below: none
known-rot: the status marks are a 2026-10-30 snapshot; each row's evidence link wins
related-designs:
  - CAPABILITIES.md — OWNS what the SIMULATION can do (one bullet per feature); this file says what PEOPLE can use the engine for, and what it saves them
  - DESIGN_Film_Production.md — OWNS the film pipeline behind usages U-1, U-2 and U-3
  - PLAN_Feature_Films.md — OWNS the clip list (U-1) and §1d, the defects filming found
  - DESIGN_Replay_Time_Axis_And_Review.md — OWNS the reviews behind U-4 and U-5 (DAR, AAR, the branch)
  - DESIGN_Scenario_Regression.md — OWNS the verify runs behind U-3 and U-6
  - DESIGN_Simulated_User_Input.md — OWNS U-23 and U-24 (simulated user input, the input flight recorder)
  - RUNBOOK_Cluster_Debugging_Over_Http.md — OWNS driving a running cluster over HTTP (U-8, U-9)
-->

# What HROT is useful for — usages across the engine

🔒 **User, `2026-10-30`:** *"These filming is not good just for demos but it can serve as quick info about a bug reported by QA people. The
AI agent reproduces the bug from the recording and takes some screenshots or clips for illustration. As I would like to sell the benefits of
this engine to my superiors I would like you to create a markdown file where we will record such useful usages across the whole engine."*

⭐ **One entry per usage**: who gains, what it replaces, and how far it is real today. Every status links to its evidence. ⛔ A usage is
never listed as working on an assumption (see §3).

**Status:** ✅ done and shown end to end · ⚠ works, with a named gap · 🔧 the pieces are built, the flow has not been run yet · ⏳ designed,
not built.

## 1. The picture — one recorded run, many uses

```mermaid
graph LR
  RUN["a run: training, test, demo, QA repro"] --> REC["its RECORDING (on by default)"]
  REC --> IDX["its timeline index: every shot, hit, blast, order, decision, position, with its time"]
  IDX --> AAR["U-4 after-action review"]
  IDX --> FILM["U-1 demo film"]
  IDX --> QA["U-2 QA bug illustrated"]
  IDX --> DOC["U-3 overnight documentation"]
  REC --> BR["U-5 branch: what if, from any moment"]
  RUN --> DAR["U-4 review DURING the run, then resume"]
```
*What the picture shows that a list hides:* every usage downstream of the recording costs nothing extra at run time. A run is recorded once,
and the same file serves the trainer, QA, the documentation and the film-maker, on any machine with the folder, without the cluster.

## 2. The usages

| # | usage | who gains | what it replaces | status |
|---|---|---|---|---|
| **U-1** | ⭐ **Demo films cut from a recording.** One run is recorded, then cut as many times as wanted: cameras placed where the action *will* be, the dull approach sped through, the moment slowed, an instant replay from the other side, captions timed to the story. Rendered to MP4 overnight | sales, management, conferences | screen-recording a live run again and again, hoping the moment happens on camera | ⚠ the first clip was cut and rendered from a Live recording on `2026-10-30` (F-49, the A-10's bomb, [PLAN_Feature_Films §1c](PLAN_Feature_Films.md)); gaps CE-4118, CE-4119 (§1d) |
| **U-2** | ⭐ **A QA bug report, illustrated by an AI agent.** QA attaches the recording of the run that misbehaved. The agent opens it, finds the moment in the timeline index (*"the tank never fired at 0:42"*), takes stills or a short clip from the best angle, and attaches them with the exact time and the units involved | QA, developers | a written description, a phone video of the screen, *"cannot reproduce"* | 🔧 every piece is built and was used in the `2026-10-30` pilot (open a recording, read the index, `POST /director/stills`, render a clip); the flow has not been run on a real QA report yet |
| **U-3** | **Overnight documentation of the regression scenarios.** Every scenario's checks become stills at the moment each check passed or failed, beside the verdict, in a morning report | developers, reviewers | reading logs to learn what a failing scenario looked like | 🔧 the take builder is built ([Film Production §4a](DESIGN_Film_Production.md)); the night run that renders it is not wired yet |
| **U-4** | ⭐ **Review a training run while it runs, then carry on.** The instructor pauses a live exercise, rewinds to show the trainee what went wrong, and resumes live from where it paused, one continuous recording; or reviews it fully after the end (AAR) | instructors, trainees | stopping the exercise and talking over a whiteboard | ✅ the four mode switches proven end to end `2026-10-30` (CE-4104, [Blueprint_Issues_Tracker](blueprints/Blueprint_Issues_Tracker.md)) |
| **U-5** | **Branch from any recorded moment: *"what if he had turned left?"*** A new exercise starts live from that moment; the original recording stays untouched | instructors, analysts | re-running the whole scenario from the start and steering it back to the same situation | ✅ AAR → Live, the branch with its parent (CE-4104) |
| **U-6** | ⭐ **Scenarios are tests.** Each scenario carries machine-checkable conditions; a night run verifies all of them and records each run. A behaviour that silently stops working is found the same night and, from two recordings, bisected to the commit | developers, project management | *"it used to work"* discovered weeks later | ✅ two civilian regressions found and bisected to their commits ([PLAN_Feature_Films §1b](PLAN_Feature_Films.md), CE-4039, CE-4040) |
| **U-7** | **Filming finds bugs nobody was looking for.** Watching a scenario through a camera at its exact moments exposes what a pass/fail check does not ask about | developers, QA | — | ✅ the `2026-10-30` pilot found four defects in one afternoon (PLAN_Feature_Films §1d) |
| **U-8** | ⭐ **An AI agent drives the real product, not a mock.** Every host answers HTTP: load, run, step, inspect any entity, read the timeline, film. The agent reproduces, measures and reports with evidence | developers, QA | manual click-through testing | ✅ one run of the whole cluster found a defect ~8 000 tests missed (`2026-09-04`, [RUNBOOK_Cluster_Debugging_Over_Http](RUNBOOK_Cluster_Debugging_Over_Http.md)) |
| **U-9** | **See exactly what crossed the network.** A sniffer records every message between the nodes to a file, decoded | developers, integrators | guessing from logs on each side | ✅ `ddsmonitor` ([RUNBOOK_Cluster_Debugging_Over_Http §5a](RUNBOOK_Cluster_Debugging_Over_Http.md)) |
| **U-10** | **One process or many machines, same scenario.** Everything runs in one process on a laptop for a demo or a test, or split across machines (simulation, AI, image generator, instructor, traffic) for an exercise | IT, integrators, demos | a separate demo build | ✅ `--mode all` and the separate node launches ([RUNBOOK_Cluster_Debugging_Over_Http](RUNBOOK_Cluster_Debugging_Over_Http.md)) |
| **U-11** | **Change AI behaviour without restarting.** The behaviour library is swapped live while the scenario runs | AI authors | stop, rebuild, restart, steer back to the situation | ✅ the AI hot reload (`AiHotReloadCoordinator`, `FbtAssemblyHotReloader`) |
| **U-12** | **Replay anywhere, no cluster needed.** The Replay Browser needs only the recording's folder: a reviewer on another machine, or an agent in the cloud, opens the run as it happened | reviewers, remote support | shipping the whole setup to reproduce a run | ✅ the editor records, the Replay Browser opens and films it (CE-4102) |
| **U-13** | **The trainee and the player see the exercise from inside it.** Possess a man and the HUD shows what a training run asks (mission objectives with progress, *my standards* against target) or a game needs (tickets, capture points, round time, kill feed, streak) — the same status data the instructor's rules view reads | trainees, players, instructors | a separate HUD per scenario type; asking the instructor how it is going | ⚠ built `2026-11-03` and seen live on `showcase-bridgehead` / `showcase-crossfire` (CE-4226..4228, [DESIGN_Player_HUD_And_Debrief §6](DESIGN_Player_HUD_And_Debrief.md)); gap: a scenario cannot yet switch the other profile's elements off (CE-4229) |
| **U-14** | **After the exercise or the round, the trainee and the players read their own result.** The trainee debrief: each standard GO / NO-GO against the group's mean, went well / work on, his moments with a seek into the recording. The round summary: winner, scoreboard, awards, your best moment. Both open on a recording | trainees, instructors, players | the instructor reading numbers out of a log in the debrief room | ⚠ built `2026-11-03` (CE-4231, [DESIGN_Player_HUD_And_Debrief §7](DESIGN_Player_HUD_And_Debrief.md)); gaps: best moment falls back to the kill burst (CE-4232), no head mark / replay-from-my-eyes / progress across runs (CE-4233) |
| **U-15** | **The instructor marks a moment in the live run and finds it in the debrief.** One key (B) marks the instant — a restorable checkpoint — and a small popup takes an optional name, note and the selected unit; every station's timeline shows the ⚑ at once, the Marks window lists marks and notes (seek, edit, restart from a mark), and in the AAR the instructor adds notes at a time. The notes travel with the recording (`notes.json`) | instructors, observers, trainees at the debrief | scribbling times on paper during the exercise, then hunting for them in the replay | ⚠ built and railed ([Bookmarks and notes §5](UX/DESIGN_Bookmarks_And_Notes.md), CE-4325): the mark, the one CRUD message, the Marks window, `notes.json` on leaving; gaps — the standalone Replay Browser does not read the notes yet, a failed NAS write-back is not retried (CE-1467) |
| **U-16** | ⭐ **Train on a real place, built in minutes.** A terrain prepared for another simulator — or any place on OpenStreetMap, picked on a map in the editor — becomes an HROT terrain with real heights, every house enterable, woods and roads: 5.5 km imports in seconds | scenario authors, trainers | hand-modelling a terrain, or buying a terrain database per place | ✅ run on real data `2026-11-10` ([report](blueprints/REPORT_Terrain_Import_Real_Runs.md); CE-4368) · the OSM wizard live on Windows (CE-4383) · ⚠ an OSM-made terrain carries the ODbL attribution ([Terrain from OSM §9](DESIGN_Terrain_From_OSM.md)) |
| **U-17** | ⭐ **Urban combat where buildings come apart.** A charge opens a wall to enter, a shell punches a hole to shoot through, a bomb brings a house down — and the soldiers' sight, fire and routes follow at once | trainers, analysts | static buildings where only a door could be breached | ✅ `bd-destruction` (CE-4391, drawn CE-4392; [UTM §8](DESIGN_Terrain_Import_UTM.md)) · ⚠ the cost of a barrage on the 5.5 km terrain measured on Windows next (UTM §8.7) |
| **U-18** | **Exercises at real scale.** A 5.5 km area with ≈ 1 800 enterable houses and 1 000 soldiers with vehicles and aircraft, loading in under 30 s | exercise planners | small areas or hundreds of units | 🔧 warm load 25.3 s on the real terrain ✅; the frame budgets at 1 000 men are being finished on a many-core machine ([Scale Rig §7](DESIGN_Scale_Rig.md); CE-4387) |
| **U-19** | **See the exercise as every station saw it.** The recordings of all the stations open as ONE world that plays; for any unit, what its owner and each other station held, differences marked on the timeline | developers, integrators, QA | opening each station's recording on its own and comparing by eye | ✅ the better merge, S1–S5 ([Review perspective §6](UX/DESIGN_Review_Perspective.md); CE-4354) |
| **U-20** | ⭐ **Terrain that changes during the exercise.** Bombs leave craters that vehicles must route round; a tank drives through garden walls and fells lone trees; a bulldozer cuts a gap on order; authors dig ditches and foxholes, level or raise ground — and sight, fire, cover, navmesh and SUMO traffic follow on every node | trainers, scenario authors, analysts | fixed terrain: walls only door-breachable, no craters, ground shaped only by re-importing | ✅ dynamic terrain programme ([CE-4604](blueprints/Blueprint_Issues_Tracker.md), [CAPABILITIES §2b](CAPABILITIES.md), [close-out](blueprints/batches/STATUS_Terrain_Closeout.md)); scenarios `roadblock-blast`, `bt-mortar-roof` (stepped hash equal at 1 / 4 / 8 threads) |
| **U-21** | **An air-combat show over the map.** Jets merge in an authored arena above the terrain, fight with missiles that can be beaten and with guns, defend against SAMs, never fly into the ground; skill decides who wins and lapses break a stalemate — every fight inside view | trainers and demo audiences (air defence and ground units training under a live air picture) | hand-scripted fly-by paths, or an external flight simulator coupled in | 🟡 machine-checked in `--mode editor`: [`ac-dogfight-1v1`, `ac-skill-decides`, `ac-cap`, `ac-sam-dodge`](blueprints/batches/STATUS_Air_Combat.md) pass; ⚠ `ac-dogfight-2v2` has no gun hit; the cluster run is in STATUS |
| **U-22** | ⭐ **A trainee's equipment, operated and judged with no person at the station.** A scenario scripts the trainee — possess his man, bind the view to a device, press its buttons by their names, aim, even pause — and the machine checks what the device did, what its HUD showed and that the world stood still in pause; it runs as a regression test every night | device developers, QA, instructors writing exercises (a laser rangefinder ranges three marked men; a menu stepped in pause) | a person at a station pressing keys and reading the HUD by eye, or HTTP possession scripts outside the scenario | ✅ machine-checked in `--mode editor`: `dv-menu-and-modes`, `dv-range-targets`, `dv-vehicle-station`, `dv-switch-devices`, `dv-paused-operation`, `dv-replay-hud` (6 / 6, the H5 review SAME) — [DESIGN_Simulated_Devices](designs/devices/DESIGN_Simulated_Devices.md) §5a S1e AS BUILT |
| **U-23** | ⭐ **A bug report carries the user's hands.** The application keeps the last 2 minutes of keyboard and mouse input; the tester saves it with one request and attaches the file. A developer or an AI agent replays it into the same build, frame by frame, beside the run's recording for the world | QA, testers, trainees reporting a problem, developers | *"I clicked something and it stopped working"* — steps written from memory | ⚠ built and replayed live in a hidden-window editor `2026-11-30` ([Simulated User Input §12.1](DESIGN_Simulated_User_Input.md), CE-1995); gaps: no menu item to save it yet (an HTTP request), and it reproduces the input, not a real-time outcome |
| **U-24** | ⭐ **UI defects caught by tests, not by people.** A test or an agent drives the real UI by name — a device's HUD button, a menu item, an ImGui widget — and a scenario keeps the found bug as a nightly regression | developers, QA | a person clicking through the UI after every change; bugs like *"the HUD buttons do nothing"* found by users | ✅ `dv-hud-click` red-proved on the lost-click defect (CE-1993) that ~80 green device scenarios missed ([Simulated User Input §11](DESIGN_Simulated_User_Input.md), CE-1996, CE-1997) |

## 3. How to add a usage

| rule | |
|---|---|
| ⭐ **one row per usage, in the reader's words** | what someone DOES with the engine and what it saves them — ⛔ not a feature name (that belongs in [CAPABILITIES.md](CAPABILITIES.md)) |
| ⭐⭐ **the status links its evidence** | a tracker row, a design section, a report, a film. ⛔ No link ⇒ at most 🔧 |
| ⭐⭐ **say the gap** | ⚠ names what is missing, with its tracker row. ⛔ A usage that only works in a demo setup says so |
| ⭐ **any lane adds a row when its work makes a usage real** | the same commit that proves it; next free id `U-16` |
