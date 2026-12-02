<!--STATUS
state: LIVE · updated: 2026-12-02 · current-answer: §1
related-designs:
  - ../../designs/training/PLAN_Training_Build.md — the plan this queue follows (coordinator: stages 1–4, 7, the 9 host + web app)
  - ../RESUME_Coordinator_Training_Build.md — the lane's resume doc (what is built, how the worker is used)
  - PROTOCOL_Autonomous_Lanes.md — how: push per row, the loop, decisions skipped and written
-->
# STATUS — coordinator, the training queue (overnight run)

🔒 User, `2026-11-29`: *"work autonomously overnight"*. Self-wake-up: the scheduled task `coordinator self-wake-up` (hourly), §1a text verbatim.
Decisions that need the user go to `DECISIONS_Coordinator.md` and the row is SKIPPED, never guessed.

## 1. Now
⭐ **`2026-12-02` — MARKSMANSHIP DISPATCHED** (user: *"i am lifting the block"* · *"now please write handoffs to different lanes"*; plan stage 10):
- → **backend** [HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md](HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md): CE-4801 test aim · CE-4798 scoring face · CE-4799 `AimedShot` · CE-4802 pop-ups · CE-4786 SD-S8 sight / cockpit view sources.
- → **ui** [HANDOFF_Coordinator_To_UI_Marksmanship_Views.md](HANDOFF_Coordinator_To_UI_Marksmanship_Views.md): CE-4806 3-D targets · CE-4805 debrief · CE-4807 shot gizmo · CE-4808 watch replay.
- **coordinator's own queue for it, in order:** CE-4741 (the episode payload: macro, site, args; two-step stop) → CE-4800 measures (after backend's H-1) → CE-4803 courses as episodes (⇒ H-2 to backend) → CE-4804 M-1…M-6 + the plan (⇒ H-3 to ui). Not dispatched: CE-4809 engagement, CE-4810 later courses.
- ⚠ the CE-4745 / CE-4746 / CE-4794 items below stay queued AHEAD of these unless the user reorders.
⏸ **PAUSED `2026-12-01 ~10:30` (user: *"pls pause once you are in a safe state"*).** Tree clean, everything pushed.
- **CE-4745** (death / respawn / re-check-in, R-4308) — BUILT as WIP: `76e912187d` + `2373844700` + `a195e02372`. Three scenarios pass; rails red-proved; SimHost 194/194 and editor groups 1–2 pass plain + parallel env.
  ⏳ **To resume — gates not yet run on the committed tree:** (editor flow groups 1–3 + `TheTrainingSeatsTests` PASS plain + parallel env — 6/10/15) ② `scripts/scenario-regression.sh` on the 3 new + every `tr-episode-*` / `tr-checkin-*` / `tr-checkout-*`; ③ the full Training.Tests; ④ `stepped-hash.py --verify tr-episode-death-continue --threads 1,1` (may differ until CE-4794 ②).
  ⚠ Local trap (CE-4797): the editor rails read the git-ignored `data/shared/training`, seeded once — copy a changed `training/stations.json` there by hand.
- **Queued after it (approved, R-4308):** CE-4746 L-1 (a restart opens a new attempt) + its pair scenario (needs CE-4745's per-station spawns — now built) · CE-4794 ①② the step-pinned landing for the obstacle bake and the training replies (Time Architecture §17.y).
- **Open question to the user:** CE-4746 L-2 — the parallel-safety test as a run setting on `tr-episode-verdict-per-trainee`, not a copied scenario (lean: yes).
- **With other lanes:** ui — HANDOFF station screens (CE-4754/4755, `74846a9938`); backend — the rifle device R-1…R-3 (CE-4783…4785).
⏸ **`2026-12-01 02:05` — waiting for the user** on four decisions (nothing else buildable): CE-4745 leans L-1…L-3 (§45) · CE-4746 L-1/L-2 (§46) · CE-4754 dispatch to ui · CE-4794 ①② the step-pinned landing (Time Architecture §17.y). Done since: CE-4746 B-1…B-6 `951481d9c2`, CE-4791 `d4f28aa340`, CE-4794 measured `bce930d63e` / root-caused `5ba434c7d3` / ③ `cf600bb02c` (`test-macro-insert` bit-equal at 1/4/8 threads).
✅ **`2026-12-01`** — CE-4744 the late joiner `f802d1e236` + `e9101738c6` (R-4306, data-and-rules §44; NotObserved engine-wide; CE-4788 filed). CE-4769 `f972366ca2`. ui merged (TI-2…TI-5), backend merged. 📤 rifle device → backend (R-4307, CE-4783…4785). ⏳ next: CE-4745 (death / respawn / re-check-in) → CE-4746 (restore + parallel safety) → a weakest-skill scenario. ❓ asked the user: dispatch CE-4754 (trainee station screens) to ui now.
⏳ **after CE-4769 lands:** merge `backend` (`NOTE_Backend_To_Coordinator_DCP5_Run_Step.md`: `DeviceClock.RunPausedStep`, one process-wide paused step) and REMOVE TI-1's per-world setter (`SimWorld` + `TI1_TheFixedPausedStep_*`) — ruling 9, one mechanism.
📐 **`2026-11-30 17:xx`** — CE-4744 designed (data-and-rules §44, `500e94b93a`): ⏸ leans L-1…L-4 with the USER (L-1 a new `ObjectiveState.NotObserved` — engine-wide). CE-4769 designed (macros §18, `221cf1c5ed`; K-1 per SR-65) ⇒ ⏳ BUILDING (worker).
✅ **CE-4778 TI-1 — test input enters the presentation world A** `1e8cd04edc` (R-4305, user-approved; `DESIGN_Simulated_User_Input.md` §8): switch removed, DCP-5's paused step on every device clock, 17 dv goldens re-recorded (the one-tick shift), sweep 82 scenarios = base apart from those; CE-1993 reverted ⇒ 7/8 red. ⏳ the A rail is being made to run composed without the env var. 📤 `HANDOFF_Coordinator_To_UI_Simulated_Input.md` (TI-2…TI-5) dispatched at `5a18fc9572`. ⚠ backend reports `EverySystemStateFieldIsClassifiedTests` red on the C/X cap 20 > 19 — `BridgeWorkSystem._progress` (behaviors' CE-4693), behaviors' call.
✅ CE-4726a `fa229ddd99` (§32). ✅ CE-4726b `0f0df129f0` (§33; NOTE to backend). ✅ CE-4726 DONE (A/B/C) · ✅ CE-4725 parts 1+2 (N-1/N-2; N-3/N-4 ⇒ D-3) · `tr-nav-go` / `tr-nav-give-up` PASS. ✅ CE-4727 (six tr-nav-* PASS; §35). ⏸ CE-4758 RE-SCOPED (measured: NOT the training cue — an editor-tier post-load catch-up; engine timing, left for daylight). ✅ FS-G6 the fake-replica do-row + `ReportReplicaAsync` `22b78a087a` (§14 AS BUILT; NOTE to backend: `SignalSeconds` is wall time ⇒ open windows). ✅ CE-4759 `"live": true` `778d2cbbf3` (§15). 📐 CE-4756 designed (`DESIGN_Atomic_File_Write.md`; CE-4760 filed). ✅ CE-4757 (cause: backend's CE-167 `d3240ca9d8`, by bisect; golden re-captured, SAME ×2). ✅ CE-4756 `fcdd172c7a` (one `AtomicFile`, six callers routed; full solution 0 errors). ✅ CE-4753 A the instructor service `606868e618` (§36; Training 121/0). ✅ CE-4753 B the web app `d12a34d41b` (§37). ✅ CE-4761 editor half `56995962c8` (§38; the cluster half ⇒ D-4). CE-4762 filed (the env-registration rail is red on the base, other lanes' names). ✅ **`2026-11-30` afternoon** — test-health CE-4773 / CE-4772 (one rail left to backend) / CE-4770; §43 part A `59f828724b` + part B `fa82b96402` (one check-in, many episodes). ⏳ next: CE-4744 (late joiner) · CE-4745 (death / respawn / re-check-in) · CE-4746 (restore + parallel safety, incl. stepped-hash on the episode scenarios). ✅ since R-4303: CE-4763, CE-4764/4765, CE-4766, CE-4767, CE-4761 (both halves), CE-4774/4775 (R-4304), CE-4777; ui CE-4771 merged. ✅ **D-1…D-4 DECIDED** (R-4303, user `2026-11-30`: *"Leans approved, go ahead, merge backend"*). ✅ D-1 ids 500–511 (`7bbb5f302f`; 496–499 were taken). ✅ **CE-4763** AvoidArea + N-3/N-4 `a41fbd33f1` (§39; 5 scenarios PASS). ⚠ CE-4769 filed (macro trigger targets by key collide across instances). ✅ **CE-4764 + CE-4765** episodes ①+② `b65e167b96` (§40). ✅ **CE-4761 part 2** the cluster half `1a3a47e684` (§41). ✅ backend merged `39846bca67` (§16 part ① + the cabin flow). ✅ CE-4766 the two-step stop `4b61fae6ff` (§42). ✅ CE-4767 the episode do-row + cue `7a6326c57e` (§18). Then (the `episode` do-row), CE-4768 (the recorder). Earlier: then (the flow's state machine) and C (the flow routes + do-rows). Investigation found: the editor has NO deploy client; no `ScenarioSession` load counter (run id ⇒ `scn-<ExerciseId>`); the debrief is headless-ready. ✅ CE-4743 part 1 `56f6d4ddbd`. ✅ M-1 `backend` merged (`2662cbb787`; Training 94 / 0, Editor + SimHost tests build). ⚠ Decisions open: D-1 (component ids), D-2 (CE-4741 parked — a cross-node programme, §29).

## 2. The queue (in order)
| row | state | sha | rail | scenario |
|---|---|---|---|---|
| CE-4740 an inserted macro carries its inserter's episode (§26) | ✅ DONE | `af1d206dfa` | `InsertedMacro_CarriesTheEpisode`, `…_WithoutAnEpisode_Unchanged` | `tr-episode-macro-tag` lands with CE-4741 |
| CE-4725 part 1 — the header `training` block (scenario + evaluation macro), the header step catalogue (removes `UseDevCatalogue`), N-1…N-4 authored | ✅ PART 1 DONE `6679927556` (§27); the scenarios after H-3 | | | the trainee-scoped verdict waits for H-3 |
| CE-4756 one atomic file writer (four copies) | TODO | | | — |
| CE-4739 one id table | ⏸ mostly BUILT by H-1 + CE-4720 (station-minted string `AttemptId`, `runKey` = `<runId>@<role>`); the rest (`scn-<load id>` minted by the station) lands with CE-4726 | | | `tr-run-ids` with CE-4726 |
| CE-4741 the episode payload grows; Stop in two steps; the `episode` do-row (FS-G4) | ⏸ SKIPPED — needs decision D-2 (measured: a cross-node programme, data-and-rules §29) | | | `tr-episode-stop-two-step`, `tr-episode-keep`, `tr-episode-macro-tag` |
| CE-4742 the per-instance close (`EvaluationClose`, `PhaseOf(world, self)` — every objective, every tick: the hot-path rule) | ✅ DONE `6a02f65211` (§28) | | | `tr-episode-per-instance-close`, `tr-exercise-end` |
| CE-4752 the HTTP host + the remote client (stage 9; needs only CE-4720) | ✅ DONE | `f2ef995986` + `b1206008af` | contract suite on both clients | — |
| CE-4743…CE-4746, CE-4726, CE-4727, CE-4723 parts 2/3 | ⏸ BLOCKED by backend CE-4732 (H-3: `TraineeOf` + the trainee spawn) | | | |

## 3. Taken from new handoffs
- `2026-11-30 00:05` (self-wake-up) — on `origin/backend`: ⭐ `NOTE_Backend_To_Coordinator_Training_TraineeOf` (**H-3 delivered**: `TraineeOf` id 294, stamped at creation; check-out + station loss), `…_Equipment_Records` (the stations / replicas records + `EquipmentCatalog` in `Hrot.Training.Contracts/Equipment.cs` as `StationRow` / `ReplicaRow` — asks `IStationCatalog` to return THEM: ruling 9, retire my `StationDef` / `ReplicaDef` / `PositionDef`), `…_Replica_Binding` (FS-G6 fake-replica do-row + a `ReportReplicaAsync(checkIn, replicaId, lost)` shape wait on me).
- ⇒ queued after CE-4752: **M-1 merge `backend`** · ~~U-1 one station record~~ (backend's as-built projects the file rows into `StationDef` through `FileStationCatalog` — a file shape and a resolved view, accepted; no change) · **N-1 NOTE to backend** (RunId source = CE-4726's station-minted `scn-<load id>`; no replication needed in slice 1 — the evaluation runs on the deploy server's node; the station-loss close call comes with CE-4743; accept `ReportReplicaAsync`) · then the H-3-unblocked rows: CE-4743, CE-4725 scenarios (+ remove `UseDevCatalogue`), CE-4726, CE-4727, CE-4723 parts 2/3, FS-G6.

- `2026-11-30`: fixed the backend-merge red `BinocularsParamsJsonDto.Zoom` (property → field, CE-3184) — `4d0b2fb472`.

- `2026-11-30 02:05` (self-wake-up) — `NOTE_Backend_To_Coordinator_Training_Station_Record` (on `backend`): `FileStationCatalog` + `TrainingEquipment.Read` already ARE the one station record — matches the decision taken at the merge (U-1 dropped). Backend's `0a942ac02c` CE-4733: a lost station closes his evaluation through `TraineeEvaluation.CloseFor` (§31). No action.

## 4. Notes sent / received
- sent: `NOTE_Coordinator_To_Backend_Training_Service.md` (H-1), `NOTE_Coordinator_To_Backend_Training_Station_Catalog.md`, `NOTE_Coordinator_To_Backend_Training_Grammar.md` (H-2)

## 5. Gates (rule 8)
Per row in its commit and the owning design's AS BUILT.
