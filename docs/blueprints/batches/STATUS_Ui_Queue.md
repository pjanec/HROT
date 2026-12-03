<!--STATUS
state: LIVE — running HANDOFF_Coordinator_To_UI_Marksmanship_Views.md under PROTOCOL_Autonomous_Lanes.md
updated: 2026-12-02
current-answer: §1
-->

# STATUS — ui, the queue

self-wake-up: `ui self-wake-up` (trig_01GvCYzQ23HCAw1cumGaHcRB, hourly at :15, into session_01LUo7ZUvjqJtXwv1B39x11y) — created 2026-12-01 21:15 (the 2026-11-18 one no longer exists); KEPT (R-4292).

## 1. Now
✅ DONE `2026-12-02` — the WIDE set: stopped at the 2 h limit after 164 scenarios, 18 red; ALL 17 re-run at `e4fde490ef` (before task 10) red on the same rows ⇒ none is ui's; NOTE_Ui_To_All_Lanes_Wide_Scenario_Reds_2026_12_02.md. (Was: the WIDE scenario set in the background — task 10's sampling rule (standing / regressing frames are now sampled) touches every scenario (§6a: once per several rows). Partial at 12:16: 27/29 green; reds `ac-attack-evades`, `ac-sam-dodge-route` (green 2026-11-17) — each red will be re-run at the commit before task 10 to tell mine from inherited.

▶ **RESUMED `2026-12-02` — H-3 LANDED** (backend `a84d98bc0`, NOTE_Backend_To_Ui_Marksmanship_H3.md; merged via coordinator at `50a3d25469`; `AimedShot.ShotIndex` `1d01fc6307` too). Worker task 17: gizmo on ShotIndex · U-2 indicator table · the shot cue's `by` for the trainee (backend's grammar-gap note) · `tr-mk-debrief`, `tr-mk-debrief-holes`, `tr-mk-watch-replay`. The hourly self-wake-up stays DISABLED (user).

✅ **BATCH DONE `2026-12-02`** — every item passes its scenarios (U-1 `mk-targets-placed` · U-2 `tr-mk-debrief`, `tr-mk-debrief-holes` · U-3 `mk-gizmo-visibility` · U-4 `tr-watch-replay`, `tr-mk-watch-replay`); the rack pick built (§19a.3, `ea1e9732f0`). Report: REPORT_Ui_Marksmanship_Views.md. Queue: idle — waiting for a handoff.

✅ **CE-4812 CLOSED `2026-12-02` — NOT BUILT, by user ruling R-1059** (self-training is a demonstrator and stays in the editor). The design and the measurements are in trainee §19a.4 (and its HISTORY); the review's findings are filed; NOTE to coordinator. The worker's abandoned move was swept into `364b388e67` by my own commit and is reverted by `b53feaa20b` (the code tree equals `531344f23c`). Queue: idle — waiting for a handoff.

▶ **STARTED `2026-12-02` — CE-4814 start self-training from the idle Start surface** ([handoff](HANDOFF_Coordinator_To_UI_Self_Training_Start.md), dispatched `3a4e66636f`, merged at `52d0d4f89b`). S-1 the menu entry (mockup first, Opus) · S-2 the two font-coverage reds + S-3 the frame rails on the product's fonts (worker task 20).

🌙 **OVERNIGHT `2026-12-02` (user: "once you finish your current job, take this new one and work autonomously overnight")** — the queue, in order: ① CE-4814: S-2 done; S-3 (worker task 20) finishing; S-1 the Start-surface button (designed §19a.5, `79337476f2`) → worker. ② **CE-4815** ([handoff](HANDOFF_Coordinator_To_UI_Self_Training_On_The_CGF_Node.md), dispatched `8d4d13c474`, merged `baca61bf7d`; R-4310): design first (§19a.6 + composition fold-back), then C-1 one `TrainingComposition`, C-2 one `TrainingStationBundle`, C-3 the multi-process proof, C-4 fold-back. The hourly self-wake-up is ENABLED again for the night.

▶ `2026-12-02` night — CE-4814: S-2 `6b99c9b39a` · S-3 `0427424df3` (4 rails re-baselined to the real font; CE-6509 filed) · S-1 `d756523e43` (the command in the shared `ScenarioMenuCommands`, `File/Self-training…`, desk pick, blue icon). ⏳ `tr-start-self-training` needed a grammar item (no ui row could reach Idle) ⇒ worker task 22: the `{"ui":{"command":"<id>"}}` row over `/editor/commands/{id}/invoke`, then the scenario. CE-4815 design reviewed + folded (`0871aeb609`), builds after.

▶ `2026-12-03` — task 22 done (`0f1acf6f03`: the `{"ui":{"command"}}` row; `tr-start-self-training` passes; ST-5 (a)(c) ✅, (b) log-out returns to T1 ⇒ ST-6 designed `4413d1c812`: Close the station on T1). ⚠ The container RESTARTED and lost the worker mid-task-23 (tree clean, nothing lost). A FRESH worker took task 23 with a self-contained brief (worker id recorded in the session, not here).

✅ **CE-4814 DONE `2026-12-03`** — `88e6ec2e81` (Close the station) completes it; REPORT_Ui_Self_Training_Start.md (`842370d40f`). ▶ **CE-4815 started**: worker task 24 = C-1 one `TrainingComposition` (new `Hrot.Training.Station`; CgfTraining + the editor's inline copy retired; behaviour unchanged). Next: C-2 (the station core + bundle + the joined wire + the routes), C-3 the multi-process proof script, C-4 fold-back.

▶ CE-4815: **C-1 DONE** `56d5b2eb0c` (one `TrainingComposition`, `CgfTraining` retired, one gate site; 4/4 scenarios, no golden moved). C-2 split: **C-2a** (worker task 25: the move into `Hrot.Training.Station` + `TrainingStationCore` (non-UI) + `TrainingStationBundle` (screens), editor only, behaviour unchanged) → **C-2b** (CGF composes them; the joined wire; the routes on the cluster API; StationFlow to CGF's RulesBundle; recording file; spool).

▶ `2026-12-03` CE-4815 **C-2a DONE** `db5fd14441` (the station moved into `Hrot.Training.Station`; `TrainingStationCore` non-UI + `TrainingStationBundle` screens; `StationSession` via Roslyn; 5 editor scenarios green, no golden moved). Worker task 26 = **C-2b** (CGF composes core + bundle, `JoinedGameplayWire`, the routes on the cluster API, StationFlow to CGF's RulesBundle, recording file, spool). ⚠ FOUND: `tr-mk-debrief`'s two `shot` rows red at base `348d338b44` (green at `ea1e9732f0`, task 18) — the shot cue sees NO shots while the debrief sees all 10 `AimedShot` (probe, measured); a BISECT runs in a separate worktree.

▶ CE-4815 **C-2b DONE** `2dada63203` (CGF composes the core + bundle; `JoinedGameplayWire`; `/training/*` on the cluster API; StationFlow to CGF's RulesBundle; greyed until elected). Worker task 27 = **C-3** the multi-process proof script `scripts/tr-cgf-self-training.py` + the runbook mode fix. The `tr-mk-debrief` bisect continues (bad at `06ca572aad`).

✅ **CE-4815 BUILT `2026-12-03`** — C-3 `df33964da5` (the two-process proof — 7/7 since `e9ff2eb67a`: the 6/7 was my script reading the wrong owner, backend's NOTE) + C-4 (trainee §19a.6 AS BUILT, Subsystem Composition §4.1ah); REPORT_Ui_Self_Training_On_The_CGF_Node.md. Open for others: the deployed man's muscle hand-over (backend), the false GO (coordinator to route), CE-3517's lost logs (backend), DECISIONS_Ui CE-4815 RV-2 (user). **Queue: idle — waiting for a handoff.**

▶ `2026-12-03` — merged backend (`9573ef0587`); took NOTE_Backend_To_Ui_Cabin_Shared_View_Key.md: **Alt+B** = `EmbodiedKeys.ViewShared` ⇒ `PossessionStation.ToggleSharedView()` in both embodied key frames (a key, no visible control ⇒ no mockup); devices §3v-C SV-5 as built. ✅ DONE `e2d886331d`: Presentation keymap+station rails 104/0; `tr-cabin-shared-view` 6/6, `tr-cabin-own-monitor` 4/4. RV-2 decided A (R-1060).

▶ **STARTED `2026-12-03` 11:20 — CE-4817 the ENGAGEMENT debrief** ([handoff](HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md), dispatched `b301a1786f`, merged at `63da3d1149`; scope FROZEN there). Designed marksmanship §9a; NOTE_Ui_To_Backend_Engagement_Record_Needs.md (5 asks for E-1/E-2). Now: the skeleton (StandardFigure, the model over hand-made rows, the controller, frame rails T11/T12) → worker. D-1's scenario + D-2 after backend's H-E1. Also: the proof script reads the dtWorldPos owner (backend's NOTE) — re-run in flight.

▶ `2026-12-03` — CE-4815 proof now **7/7** (`e9ff2eb67a`, my script read the wrong owner). CE-4817 **skeleton BUILT** (worker task 28 `82f59a0501`; review fix `960034beab`: the figure was mirrored — my E9-1 text and the mockup too): StandardFigure, the model over rows, the controller, the `figure(i)` cue; rails 11/0 (xvfb), marksmanship rails unchanged 7/0, cs-CZ clean. §9a as built. ⏸ **WAITING on backend's H-E1** (E-1 + `mk-engage-record`) for `FromWorld`, `tr-mk-engage-debrief`, D-2 `tr-mk-engage-watch`.

▶ `2026-12-03` — merged coordinator (`STEER_Coordinator_To_Backend_And_Ui_Engagement_Records_Outlive_The_Course.md`) and backend (`9801a729a9`). Steer S-4 folded into §9a E9-8 (`FromWorld` reads the AimedShot rows with the mark copied + the per-figure close records, never a figure entity). The skeleton's input rows ALREADY have that shape (`EngagementShotRow` part/local/face · `EngagementFigureRow` name/noShoot/down/exposedAt) ⇒ no code change; `FromWorld` maps the records 1:1 once backend's S-1/S-2 land. ⏸ still waiting on H-E1.
IN PROGRESS: [HANDOFF_Coordinator_To_UI_Marksmanship_Views.md](HANDOFF_Coordinator_To_UI_Marksmanship_Views.md) (dispatched `85ba2f638e`, taken
`2026-12-02 08:20`, scope FROZEN at that sha) — U-1 CE-4806 (targets in 3-D) → U-3 CE-4807 + U-2 CE-4805 (need backend H-1, coordinator H-3) → U-4 CE-4808.

⭐ **Sonnet worker** (CLAUDE.md SONNET DELEGATION): agent id `afbef756cab1826e0`, warm — reused by SendMessage. One build at a time.

### Queue 4 — HANDOFF_Coordinator_To_UI_Marksmanship_Views.md

| row | state | sha | rail | scenario |
|---|---|---|---|---|
| U-1 CE-4806 the targets in 3-D — design | DONE (marksmanship §5b) | `faaf7c3429` | n/a | n/a |
| U-1a the Target family, the stand kit, the face-quad drawer (face-independent) | DONE (worker task 7, reviewed) | `d453381815` | `TargetKitsTests` · `TargetFaceQuadFrameRail` (red-proved, xvfb); Presentation 232/0 | n/a |
| U-1b the face-reading half (VisualFamilies.Of, the ONE face picture, the plane, Add Entity ▸ Targets, thumbnails) | DONE (worker task 11, reviewed; six-target frame checked) | `1624df7450` | `TargetFamilyTests` · `TargetsFrameRail` (red-proved, xvfb, 0 B); `EntityTypeCatalogTests.CE2138_*` red PRE-EXISTING (backend `6edf766f13`) | — |
| U-1c `mk-targets-placed`: stable gallery tile ids + `ui` mapClick at a world point + a texture-loaded read (+ `mapView` 3-D pose, measured necessary) | DONE (worker task 12, reviewed) | `3139bbfc2c` | `PickerTileIdFrameRail` (red-proved) · `ScenarioChecksTests` 76/0 · Presentation picker/AddEntity/ImGui 193/194 (CE2138 backend's, fixed in its merge) | `mk-targets-placed` 18/18 · `tr-station-screens` 5/5 · `-bad-pin` 3/3 · `tr-watch-replay` 6/6 |
| U-3 CE-4807 AimedShotGizmo (hidden live, shown in review) | DONE (worker task 13, reviewed) — ⚠ the REVIEW's holes drawn inside a scenario wait for an M-2 step (H-3): a step load drops the pre-step records, N-1 has no face; folded into `tr-mk-debrief` · NOTE to backend: `AimedShot.ShotIndex` | `8c6854e2c5` | `AimedShotGizmoRail` 5/5 (red-proved) · `LayerControlGizmoTests.U3_*` · SimHost gizmo 45/45 · `ScenarioChecksTests` 77/77 · Presentation 419/419 · NodeEditor.UI.Tests picker 76/0 (task 12's owed gate) | `mk-gizmo-visibility` 8/8 · `mk-shot-record` 1/1 golden same |
| U-2 CE-4805 the marksmanship debrief (controller + body in T6) | BUILT except what waits for H-3 — controller, model, T6 wiring, the `flow(n).debrief` cue (task 14), T9 fidelity: zoom to the group + coloured icons (task 15), a sharp debrief face picture (task 16); all reviewed. ⏳ the indicator table + `tr-mk-debrief` / `-holes` wait for H-3. ⚠ known: the ring digits use the 5×7 pixel font (cosmetic). U-4b (shot-level replay) is in it: Seek = FiredAt − 2 s, Watch this string | `478ee2914e` `72ba74d8e8` `6f4da4f9ae` `6fd84bcdd2` | `MarksmanshipDebrief*` (hole px ±2 both views, 0 B, sharp texture; red-proved ×3) · Presentation filtered 98/0 · `TargetFace*`/`TargetsFrameRail`/`TrainingStationScreensFrameRail` 20/0 · Editor filtered 88/0 | `tr-mk-debrief`, `tr-mk-debrief-holes` (wait for H-3) |
| U-4 CE-4808 — design (marksmanship §5c) | DONE | `d74e3a9ba7` | n/a | n/a |
| U-4a the run-level Watch replay (DAR via ITimeTransportFacade) | DONE (worker tasks 8–10, reviewed). The hang: a review makes the verify run's rel stand / regress, so sim-time rows never land and expects were not sampled ⇒ do-rows `after` + `frames`, standing / regressing frames sampled (general rule), cue `flow(n).review` / `.review.state` | `7241ede654` · `3248e92c93` | `U4_WatchReplay_*` · `Station_WatchReplay_*` · `ScenarioChecksTests.CE1996_AfterAndFrames_*` (red-proved) 69/0 | `tr-watch-replay` 6/6 · `tr-station-screens` 5/5 · `dv-drone-paused` 9/9 · `dv-steer-view-toggle` 14/14 |
| U-4b the shot-level entry (shot n ⇒ FiredAt − 2 s) | TODO — with U-2 (needs H-1) | | | `tr-mk-watch-replay` |

### Queue 3 — 2026-12-01 overnight (HANDOFF_Coordinator_To_UI_Training_Station_Screens.md + the unreal-ig thermal handoff)

| row | state | sha | rail | scenario |
|---|---|---|---|---|
| CE-11086 thermal running gear + exposed skin | DONE | `b9e34732b3` | `ThermalSceneTests.CE11086_*` (red-proved), SensorViewFrameRail 16/0 xvfb | n/a (no sim change) |
| CE-4754 step 1 — the design (trainee §19a) | DONE | `75848f6afa` · `4d8996d7e9` | n/a | n/a |
| CE-4754 ① IndicatorBars + HUD T5 bars | DONE (scenario run pending — waits for the worker's builds) | `a098d70814` | `PlayerHudTests.CE4754_*` (cs-CZ, 0 B); HudFeaturesAreWired ×2 red PRE-EXISTING (`a7a0cb4fe1`, unreal-ig) | `tr-nav-hud` (new) — TODO run |
| CE-4754 ② ITrainingStation + editor adapter + T1 | DONE (worker task 1, reviewed) | `d654aaddc8` | `TrainingStationScreensFrameRail.T1_*` (red-proved, xvfb, 0 B) · `TheTrainingFlowTests.Station_Port_*` | |
| CE-4754 ③a pages T2 + T3 | DONE (worker task 2, reviewed; T3 matches the mockup) | `d4854db9ad` | `TrainingStationScreensFrameRail.T2_*` (red-proved, cs-CZ, 0 B) | |
| CE-4754 ③b pages T4 + T6 (+ the flow's debrief preview, cross-lane) | DONE (worker task 3, reviewed) | `01947189f9` | `T4_*` · `T6_*` (red-proved, 0 B) · `Station_Debrief_HasAPreview_*` | |
| CE-4754 ③c page T7 | DONE (worker task 4, reviewed) | `bed375e11e` | `T7_Progress_*` (red-proved, cs-CZ, 0 B) | |
| CE-4755 the ended phase (IStationFlow, EndOfRunSummaries) | DONE (worker task 4, reviewed: behaviour unchanged) | `bed375e11e` | `ThePlayersSummaryOpensAtTheEndTests` 17/0 unchanged + `CE4755_TheStationFlow_OwnsTheEnd_*` (red-proved) | |
| CE-4754 ④a scenarios | DONE (worker task 5) | `e11b0eb50e` | n/a | `tr-nav-hud` 6/6 PASS (first run, no fix needed) · `tr-nav-go` 6/6 · `tr-nav-give-up` 6/6 · `tr-station-screens` (windowed: T2 Train → T3 N-1 → Open briefing → T4 Start through the real screens) 5/5 PASS |
| CE-4754 ④b the ui row TYPES (grammar) + log-in through the T1 fields + a bad-PIN scenario | DONE (worker task 6) | `e5bcf665b3` | `ScenarioChecksTests.CE1996_AnImguiUiRow_CanType_*` (red-proved) 68/0 | `tr-station-screens` 5/5 (typed log-in) · `tr-station-screens-bad-pin` 3/3 · `tr-nav-hud` 6/6 |
| CE-4754 / CE-4755 close-out | DONE | `f72f1f12fa` | n/a | n/a |
| CE-4754 ③ pages T1–T4, T6, T7 | TODO | | frame rails per mockup | |
| CE-4754 ④ windowed ui-row scenario | TODO | | | |

## 2. The queue (in order)

| row | state | sha | rail | scenario |
|---|---|---|---|---|
| CE-1133 RTS right-click orders deselected units | NOT REPRODUCED (original); the RTS right-click found BROKEN at the merge (Convoy took the ground-click gesture) — FIXED under CE-1978 | (this push) | `RtsCommandToolTests` 13/13 incl. `CE1133_EachClickGesture_…` (red-proved) | n/a (editor input) |
| CE-1954 press on an unselected unit drags it (threaded) | DONE — DECIDED A: a plain left body press drives the unit's move gizmo in the one routing (both editors) | (this push) | `DataDrivenGizmoSystemRoutingTests.CE1954_…` (red-proved); gizmo 21/0; Presentation drag/selection 61/0 | n/a (editor input) |
| CE-1470 gizmo buffer overflow drops primitives | DONE — grows after an overflowing frame; drops reported in [FrameStats] | (this push) | `DebugPrimitiveBufferLayerTests.CE1470_…` (red-proved); Diagnostics.Contracts.Tests 67/0; Presentation gizmo suites 415/0 | n/a |
| CE-1955 three Presentation reds (five with S1 + LR1) | DONE — all stale tests vs other lanes' deliberate changes | (this push) | Map3DTests · EffectTests · TerrainAddEntityFrameRail 286/0 | n/a |
| CE-1298 FPS bare-hand fire does nothing | DONE — empty hands: SIGHT (no lock box) and the press strikes the crosshair's unit (`Melee.Strike`); Entity Control §8s | `640d30871` | `EmbarkNodesTests.CE1298_…` (red-proved); SimHost EmbarkNodes 28/0; Toolkits fire-mode 153/0; PossessionStation 83/0 | n/a (no scenario holds a possessed bare hand) |
| CE-1283 Debug this unit on a commander | DONE — ①③ superseded (CE-1317 / CE-1329); ② one global "Observe all brain units" switch (DBG-2) | `640d30871` | `UnitDebugSettingsTests.CE1283_…` (red-proved); Editor brain routes 7/0 | n/a |
| CE-1067 remote terminal panel → global gizmo | CLOSED — DECIDED A: not a defect today | (this push) | n/a | n/a |
| CE-1239 .ogg clip missing from a film | DONE — `OggReader` (raylib LoadWave) for the track | `28ce2fa8a` | `AudioTests.CE1239_…` (red-proved); Audio + FilmDirector 80/0 (3 skips pre-existing) | n/a |
| CE-1241 15 seeded takes the scout cannot complete | PARTLY — 54/58 found (was 40/55); cc-platoon-bound fixed; the 4 left are scenario content (note to behaviors; casualty-care / police-line need the beat in the scenario) | (this push) | `scripts/director-check.py scout-all --headless` ×2 | the five scenarios' regressions: 3 PASS, 2 FAIL (behaviors) |
| CE-1280 Brain tab: why-this-choice one line | DONE — superseded by CE-1325 W5 (one line per decision by name, the sheet inside) | `b461d8fca` | `UtilityDecisionViewTests.CE1325_*` (existing) | n/a |
| CE-1281 Brain tab: Recent changes scroll / menu | DONE — 8-row scrolling grid, row menu Open graph of … / Copy | `b461d8fca` | `TheBrainViewTests.CE1281_…` (red-proved); TheBrainViewTests 26/0 (xvfb) | n/a |
| CE-1286 (taken while dry) a C# behaviour's fields in the Watch | DONE — DECIDED A: section `Occurrence`, read by the slot reader, written by R-1041's writer; Add to Watch in the dump | (this push) | `TheBrainViewTests.CE1286_…` (red-proved); AiShared Watch/Variable/Brain 597/0; Editor live-value 20/2 — the 2 reds (`LiveBlackboardValueProviderTests.CE1412_…`, `CE1430_…`) expect the shipped SOP's sense list WITHOUT `AirSense`, which CE-7029 (another lane, already in the tree) added | n/a |
| CE-1979 (§7, ui's own find) threaded map faults on a dead entity | DONE — `SyncFrom` moves the structural clock when the source's structure moved | (this push) | `EntityRepositorySyncTests.CE1979_…` (red-proved); Fdp.Core 6 reds are source scans flagging other lanes' files (env names, a shared fixture component id, JSON options, wall clock); ModuleHost snapshot/sync 61/0; Toolkits gizmo/gate 242/0 | `bt-window-duel`: 0 faults (was 20) |
| CE-1147 (§7) stance replicates like every one-owner datum | SKIPPED — needs decision (`DECISIONS_Ui.md`: the network pack cannot see the stance types; lean A: NED references the animation replication) | | | |
| CE-1246 Stride mode 2 host actions | DONE — node `HostActions` + shared `HostActionsPumpSystem`; inspector + Details get them | `8952f8c3d` | `GlobalActionDispatchSystemTests.CE1246_…` (red-proved) 4/0; `HrotStrideApp.Game` builds (restored first) | ⚠ not run on a Stride window (Windows only) |

### Queue 2 — HANDOFF_Coordinator_To_Ui_Moved_Rows (from backend)

| row | state | sha | rail | scenario |
|---|---|---|---|---|
| CE-3468 threaded scoring root sees no scored children | DONE | the editor's loaded AI copy never contributed its rules tree to the phase (AiAssemblyLoad hook) + the last-tick view's same-version miss | AiHotReloadCoordinatorTests.CE3468, PerEntityRuleTests.CE3468, ScenarioRulesTests.CE3468 (red-proved); bw-archery-contest 5/5 (2 new rows), sr-objectives-march, sr-triggers-march pass; 2 goldens recaptured (had pinned the bug) | DESIGN_Parallel_Simulation §18 |
| CE-2438 paused-preview + run-to does not repeat (pc-defend-house) | DONE — not reproduced | stepped-hash 4,4 at 2 s and 60 s: STATE EQUAL; F-3 predates the report; a mid-run hot reload (a build into the runner bin) is the measured way to part a pair | stepped-hash pair ×2 (clean: 1 hot-swap per log) | RUNBOOK §9.0 |
| CE-1473 + CE-3451 ClusterRunner.Tests does not build; six rails drifted | 6 / 9 DONE, ②③④ SKIPPED → DECISIONS_Ui | it builds; 9 reds measured (6 stale ledgers / expectations / declarations + 3 world-boundary audits grown to 21 systems / 480 fields / 45 caches) | ClusterRunner.Tests 434 / 437 (the 3 = ②③④); touched suites: Toolkits mines/embarked/convoy/aggregate/air 149, SimHost mine/resolution 34, Core shared registry 4; mf-strike-and-halt, cv-blocked-road | DESIGN_Replay_Time_Axis §12l table |
| CE-1475 SumoNetPlacementTests F5/E1 on a Czech Windows | DONE | the fixture wrote culture commas; one invariant helper | Traffic SumoNetPlacementTests 19/19 + a cs-CZ rail (red-proved) | — (test only) |
| CE-1046 + CE-1038 LiveFromReplay under load; SimHost test count varies | CE-1046 PARTLY (frame waits; still 1/11 red under load, stays FlakyFact) · CE-1038 DONE — not reproduced | 2 full --blame runs: 3064/3064 reported, same failures; 9+1 pre-existing reds → CE-1980 (red at 1bc1cc911^) | LiveFromReplayTests 10/11 under full load | — |
| CE-4671 LK-S1 — Hrot.Look + EffectRules out of EffectSpawnSystem; HUD feeds out | DONE | a pure refactor: same types, places, order | Hrot.Look.Tests 3/3 (red-proved); Presentation effects + self-check 66/66; frame rails 240/246 (the 6 reds identical on the pre-change binary); CGF / editor pinned orders; full solution | design §7b |
| CE-4671 LK-S2 — PersonLook into Hrot.Look | DONE (KitFromTkb deferred to LK-S3, reason in §7c) | outfit rules + the seed / side / colour reads + Resolve's person half; Rgba; 20 map draw sites convert | PersonOutfitsRail parity (every person type × 4) + Look.Tests 4/4 (red-proved); outfit/kit rails 318/319 (MotorcycleModelRail: TKB seat count 3 vs 2, content not touched here); frame rails 262/267 (the pre-existing 5); full solution | design §7c |

## 3. Taken from new handoffs
- HANDOFF_Coordinator_To_Ui_Moved_Rows.md at 2026-11-18 15:20 (merged coordinator `fa5748b18`): CE-3468 · CE-2438 · CE-1473+CE-3451 · CE-1475 · CE-1046+CE-1038, in that order; §6a scenarios per row proportionate.
- `NOTE_Terrain_To_Ui_Obstacle_Drawing.md` (coordinator, 11:03 wake-up): its question MEASURED — all seven cultural-feature obstacles were drawn twice (an unknown box over the terrain box); fixed in `EntityBodyLayer3D.LookOf` (no-body look). Rail `Map3DTests.CE4656_…` (red before). Map3DTests + frame rails + ObstacleRow 287/3: `CE4388` wire-sphere (known, CE-1978), `E2b_V` (red at base too), `CE4582` (green alone with the fix, order-dependent in the suite).
- HANDOFF_Coordinator_To_Ui_Bug_Queue.md at 2026-11-18 09:00 (merged coordinator `5c0…` into ui)

## 4. Notes sent / received
- sent `NOTE_Ui_To_Convoy_Order_Gesture.md` — ConvoyOrder's GroundClick gesture removed (cross-lane), letter V

## 5. Gates (rule 8)
- CE-1133/1978: `Hrot.Presentation.Tests` RtsCommandToolTests · TheMenusAreGolden · MenuOrdersTests · Keymap · OrderMenu 63/0; `Hrot.Editor.Tests` OrderVocabularyTests 10/0. Goldens re-captured: only order ids + Convoy rows.


## Queue 3 — HANDOFF_Coordinator_To_Ui_Waiting_Work.md (taken 2026-11-18 23:05)

| row | state | finding | gates | design |
|---|---|---|---|---|
| CE-5034 GW-3 the look of glass | DONE BY TERRAIN (the coordinator reassigned it; the ui handoff withdrawn) — ui's parallel build (5f845eeb4) REMOVED at the merge of terrain; ui's one addition kept: the breaking-glass SOUND (EffectSpawnSystem.TrackWindows → SoundEvents.Glass, built-in 7356) | GlassFrameRail + AudioTests (see the merge commit) | AudioTests.CE5034_AShatteredPane_IsHeardAsBreakingGlass_Once | DESIGN_Glass_Windows §5a (+ HISTORY) |
| CE-4670 drawing — openings, lights, head out, light switches | DONE — the socket rule in Hrot.Look (VehicleSockets), the body layer's fittings, the commander's periscope eye, the station's H / U + HUD lines | Look 23/0 (+VehicleSockets); Presentation CrewControls/Fittings/PossessionStation/Keymap/MineClearer/Map3D 318/0 under xvfb; frames vs the mockup (scratchpad) | VehicleSocketsTests, CrewControlsTests (red-proved), VehicleFittingsFrameRail | DESIGN_Vehicle_Appearance_State §7d (+ as built); mockup UX/vehicle-openings-lights.svg | | | |
| CE-3451 ②③④ (DECIDED: ② build, ③ the rule moves into code — R-4297, ④ once in the egress shape; the decision's "CE-1980" = this) | DONE — attributes on the fields (849 rows migrated, 358 classified), the ledger retired, 7 + 23 world-boundary fixes, ④ IL-checked (36 of 45 reds were stale rows), 11 C listed as CE-1981 | the three rails green (`Hrot.ClusterRunner.Tests`); full solution build; feature suites (see the commit) | `IngressPendingForgetsTheLastWorldTests` (red-proved); ② red-proved | DESIGN_System_State_Inventory §9; NOTE_Ui_To_All_Lanes_State_Attributes |
| CE-1980 the nine pre-existing `Hrot.SimHost.Tests` reds (handoff row 3 names it) | TRIAGED — 2 now pass, 1 fixed by ui (ReplayBrowser → Orchestrator: `NodeIdRanges` → `Hrot.Core`), 7 handed back to their lanes (NOTE), ST0 flaky (measured) | OneBootstrapImplementationRails 5/0; Orchestrator NodeId 8/0; ReplayBrowser builds | — | NOTE_Ui_To_All_Lanes_SimHost_Rails_Drifted |

## Queue 4 — HANDOFF_Coordinator_To_Ui_Run_Gate.md (taken 2026-11-19)

| row | state | finding | gates | design |
|---|---|---|---|---|
| CE-5039 the run gate waits for the first live-overlay commit | DONE — ScenarioLoadStep ⑤ via StaticObstacleBakery.AwaitsLiveOverlay; te-make-enterable's atEnd row re-judged (cross-lane, terrain's scenario: it measured Idle's fidget) | te-make-enterable PASS 3/3; te-remove-building PASS (waited 0.7 s) and ua-tank-ammo PASS (no overlay: no wait); LiveOverlayBakeTests + ScenarioLoadStepTests + LoadPhaseChainTests 88 pass + the new rail (its first run red on its own no-op leg, removed; then 1/1) | LiveOverlayBakeTests.CE5039_* (red-proved: ⑤ off) | DESIGN_Cluster_Load_Phase §11.10d |

## Queue 5 — HANDOFF_Coordinator_To_Ui_Shared_Creature_Components.md (taken 2026-11-19)

| row | state | finding | gates | design |
|---|---|---|---|---|
| CE-4628 (+ CE-2250) shared creature components: Fear, Home, GroupMember / Group, Mood, AnimalTasks | DONE — built (worker: the moves; lead: the playback skip, the Mood writer, the review). ⭐ corrections to §10, measured: `Mood` = `Demeanour` (written now — CE-2250); ids KEPT (the space is near-full; `Group` 139, `AnimalTasks` 163; NOTE to all lanes); `AnimalState.FearBand` KEPT (a live `Fear` read moved the herd goldens — the band is the replicated snapshot the panic breach reads); an authored animal gets a radius-0 spawn Home | Toolkits civilians/animals/crowd/herd/CarKinem 415/0; SimHost civilian/animal/people/demeanour 58/0; FlightRecorder/Schema/Playback 135/0 (+4 skip); worker: NED 8/5 (5 pre-existing RoleGroupOwnership), parallel+read-check 57/0 + 110/1 (1 red at base), ClusterRunner state rails 4/0; scenarios 35/37 (ua-armed-blend-back, ua-civ-surrender red at base `79acf0ed6` too); goldens: 28 behaviour-identical to a base capture (diff shape: +Home/Mood/GroupMember/Fear/AnimalTasks, -AnimalHome/HerdMember), 4 not repeatable at the base itself (CE-1982) | rails: FlightRecorderTests.CE4628_* (red-proved), CrowdSystemTests.CE4628_ACivilianSeems…, AnimalFearTests.CE4628_* (Mood, PanicBreaks), SpeechAndDemeanourTests (version, red-proved), worker's (a)–(d) + tie-break (red-proved) | designs/animals/DESIGN_Animals.md §10a / §10b |
| CE-4628 §10c — `Mood` + `Gesture` → ONE replicated `Demeanour` (user: "go with Demeanour"; and no animal Mood — "no extra component just for display") | DONE — worker: the merge (54 files; `Gesture` id 398 + `dtGesture` 143 BURNED, `dtDemeanour` 153 gains Kind); lead: review + a civilian's Demeanour from birth (its two writers — the deferred gesture add in the parallel brain phase and the serial mood — never add over each other) | Toolkits civ/gesture/custody/animals 676/1 (1 red at base) + 40/0 after the fix; SimHost 140/3 (3 ownership reds at base); NED 8/5 (5 at base); Presentation Map3D+Film 292/0 (+6 skip), frame rails 52/2 (CE4388 red at base; E2b terrain, unrelated); state rails 4/0; parallel+read-check 57/2 (both red at base); scenarios: the 11 with gesture checks — 10 pass (ua-civ-surrender red at base); goldens: all 10 behaviour-identical (6 vs the committed reference, 4 vs a pre-merge capture) | `GestureTests.CE4628_GesturesAndMoods_NeverClobberEachOthersFields`, `BodyPartReplicationTests.CE4628_TheDemeanour_ReachesTheOtherNode…` (both red-proved) | designs/animals/DESIGN_Animals.md §10c |

## NOTE_Coordinator_To_Ui_Recapture_Golden.md (taken 2026-11-19)

| row | state | finding | gates | design |
|---|---|---|---|---|
| re-capture `df-civilian-ordered` on the merged tree | DONE — merged coordinator (`98cc1fd89`; `cp-vbied` golden conflict: ours, then `GOLDEN same` on the merged tree) | diff shape: positions / health / shots / verdicts IDENTICAL; components: `Mood` → `Demeanour` (10 unit-snapshots — CE-4628 §10c's rename) and `FrustrationTicks` / `NavigationStatus` / `LocomotionChannel` (5 — backend's CE-3449 determinism fix); ⚠ cross-lane: `ComponentIdCatalogueTests` (coordinator's) now skips `/.claude/` — agent git worktrees there are second copies of the tree and doubled every id (both rails red on this machine, green after) | `df-civilian-ordered` PASS, `cp-vbied` PASS; `ComponentIdCatalogueTests` 2/2 | — |

## Queue 6 — HANDOFF_Backend_To_Ui_Flame_Visuals.md (taken 2026-11-19)

| row | state | finding | gates | design |
|---|---|---|---|---|
| U-1 the flame jet · U-2 every burning spot · U-3 a burning man · U-4 scorched ground · U-5 the effect data (CE-4635, CE-4637) | DONE — `EffectLayer.ResolveStateInto`: the state as a second source of the same `Resolved` items (jet, spots in their holder's frame, burning man, scorch); the wreck rule retired; a Flamethrower shot makes no muzzle flash (the EffectRules row); `SimClock.TotalTimeOf` (cross-lane, Fdp.Toolkits Time: a 24 B box per frame gone). Merged backend FL-1 (the look section is §8). NOTE to backend: the flamethrower is heard as a rifle 10×/s | worker: 7 logic rails + 5 GL frame rails (xvfb, 0 skipped) + the Look rail, red-proved (frame rotation, cone, kind filter, 3-D case, out-when-out, A-2 0 B, the flash); Presentation 409 pass (+19 skip, 1 red at base); frame rails 296 pass, 7 red — 5 red at base (LR1, ADeadJet, ColourIcons, LabelFirstForms, CE4388) + E2b; ⚠ CE4582 / P7B red in the full run only, green alone at base and here — NOT proven pre-existing (gizmo / card-occlusion rails, no effects); Time suites: 4 S0 type-rail reds name other lanes' members + 2 order-dependent (green alone 13/13); scenarios: th-burning-wreck 10/10 (golden re-captured — behaviour identical; layout: Gesture → Demeanour, HeatSource), fl-flamethrower-cone 7/7 (golden same) | frames compared with the mockup (truck, jet, man, napalm cell, building, scorch) — FYI sent | designs/weapons/DESIGN_Flame_Weapons.md §6 · §8 (as-built) · UX/flame-visuals.svg |
| the flame ROAR (NOTE_Backend_To_Ui_Flamethrower_Sound_Answer: `SoundSourceClass.Flame`, 200 m) — a held loop while `FlameJets.TryGet` is lit (the flail's precedent), no gunshot per fuel shot, a synthesized FlameRoar clip | DONE (`4d5d508f9`) — `EffectRules.IsFuelShot`: ONE predicate drops both the flash and the shot sample; `SoundSources`: a lit flamer held as a `FlameRoar` loop (7357, own mixer key, reach widened to the Flame range from the cached acoustic signature, re-asked every frame so it stops with the jet); `SoundSynth.FlameRoar` a seamless 1 s loop | Audio/Sound/Effect/Flame 104 pass (+9 opt-in device skips, 1 red at base: LR1); Look 39/39; 4 rails red-proved (held/unheld/stops, no shot sample, the loop seam, alloc vs an engine); ⚠ found CE-1983 — the audio layer allocates ~256 B every frame (pre-existing) | `AudioTests.Flame` (a)–(d) | DESIGN_Flame_Weapons §8 · DESIGN_FPS_Audio §10 |
