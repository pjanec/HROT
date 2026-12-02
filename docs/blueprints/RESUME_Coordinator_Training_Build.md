<!--STATUS
state: LIVE
updated: 2026-12-01
current-answer: §0 RESUME HERE (2026-12-01) — the rest is history
stale-below: §1 Now (a 2026-11-29 snapshot — superseded by §0)
related-designs:
  - ../designs/training/PLAN_Training_Build.md — THE plan this lane follows (stages 1–4, 7, the 9 host + web app)
  - ../designs/training/DESIGN_Training_Data_And_Rules.md — §19 the store (built), §20 the rules engine
  - batches/HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — backend's half (stages 5, 6, 8) and the hand-over points H-1…H-3
-->
# RESUME — coordinator: the TRAINING build

🔒 User, `2026-11-29`: *"read PLAN_Training_Build.md - this is what we will be following"* · *"approved, write the backend handoff"* · *"then go to CE-4716 and
i will start the backend lane in parallel"*. R-4302: no guided ammunition in training work (rifles and magazines are fine).

## 0. ⭐ RESUME HERE — `2026-12-01`, written for the next session

**State: PAUSED by the user** (*"pls pause once you are in a safe state"*, then *"i need to continue with that in another session"*). Branch `coordinator`, HEAD `62fabecec4` + this doc, tree clean, everything pushed. No worker running.

### 0.1 Start-up, in order
1. `RULINGS.md` in full (RULE ZERO), `python3 scripts/design-digest.py`, `python3 scripts/rulings-check.py`; open with the DESIGN BRIEF.
2. `scripts/cbm.sh list_projects` **in the background** (fresh VM indexes first). No `dotnet` ⇒ `/cloud-bootstrap`.
3. `git fetch origin backend ui behaviors` and look for `NOTE_*/HANDOFF_*/STEER_*` addressed to coordinator (`git diff --name-only HEAD...origin/<lane>`).
4. Read [`batches/STATUS_Coordinator_Queue.md`](batches/STATUS_Coordinator_Queue.md) §1 — the live queue line by line.
5. ⚠ The hourly scheduled task **`coordinator self-wake-up`** (`trig_01PZBGL4qXbCBzoichEYjnm8`) fires into the OLD session; ⛔ never delete it (R-4292). A new session that runs this lane creates its own (PROTOCOL_Autonomous_Lanes §1a) only if the user asks for autonomous running.

### 0.2 Next steps, in order
| # | item | what is left | design |
|---|---|---|---|
| 1 | ✅ **DONE `2026-12-02` — gates on the committed tree: 14/14 scenarios, Training 138/0, stepped-hash STATE EQUAL** · **CE-4745** death / respawn / re-check-in (R-4308) — BUILT as WIP `76e912187d` + `2373844700` + `a195e02372` (tracker row DONE) | run on the committed tree: ① `scripts/scenario-regression.sh` on `tr-episode-death-fail`, `-death-continue`, `-recheckin` + every `tr-episode-*` / `tr-checkin-*` / `tr-checkout-*`; ② the full `Hrot.Training.Tests`; ③ `python3 scripts/stepped-hash.py --verify tr-episode-death-continue --threads 1,1` (may differ until #3 — report, do not chase). Editor flow groups 1–3 + SimHost 194 already PASS plain + parallel env | [data-and-rules §45](../designs/training/DESIGN_Training_Data_And_Rules.md) (AS BUILT there; deviations: a site course stays open while it runs; CE-4795/4796) |
| 2 | **CE-4746 L-1** a restart from a checkpoint opens a NEW attempt (R-4308) + **B-7** the two-trainee pair scenario (now unblocked: CE-4745 built per-station spawns) | build | [§46](../designs/training/DESIGN_Training_Data_And_Rules.md) (B-1…B-6 BUILT `951481d9c2`) |
| 3 | **CE-4794 ①②** in Deterministic mode an off-frame result (the obstacle bake, the training service replies / deploy validation poll) lands at the first step after the step that started it, waiting if not ready, start delay in sim time (R-4308; extends R-3035, R-244's premise no longer holds) | build, ONE shared mechanism beside CE-3292's; then `stepped-hash.py --verify` on `ua-tank-ammo` and `tr-episode-late-join` at 1,1 then 1,4,8 | [Time Architecture §17.y](DESIGN_Time_Architecture.md) (③ BUILT `cf600bb02c`: `test-macro-insert` bit-equal at 1/4/8) |
| 4 | ❓ **CE-4746 L-2 — ask the user** (asked, unanswered): the parallel-safety test as a RUN SETTING on `tr-episode-verdict-per-trainee` (the `HROT_*` checks are per process) rather than a copied `tr-episode-parallel` folder | lean: yes | §46 |

### 0.3 Built in this stretch (2026-11-30 … 12-01) — all pushed
CE-4744 the late joiner — `ObjectiveState.NotObserved`, episode-relative deadlines (R-4306, §44) · CE-4769 a macro's step args rebase per instance (macros §18) · CE-4778 TI-1 test input through the presentation world A (R-4305, [Simulated User Input §8](../DESIGN_Simulated_User_Input.md)) · CE-4746 B-1…B-6 (review pause, restore rebind, `EpisodeRemoval` component 197, shared world hash, `stepped-hash.py --verify`, the `"review"` checks key) · CE-4791 deterministic training ids · CE-4794 measured + root-caused + ③ · docs: CAPABILITIES §1d, README, USAGES U-23/U-24 (testing and bug replication).

### 0.4 With other lanes
| lane | what | doc |
|---|---|---|
| ui | CE-4754 / 4755 the trainee station screens T1–T8 + HUD bars (dispatched `74846a9938`); earlier TI-2…TI-5 simulated input + recorder — DONE and merged | [HANDOFF](batches/HANDOFF_Coordinator_To_UI_Training_Station_Screens.md) |
| backend | the rifle device R-1…R-3 (CE-4783…4785; R-2 ballistics in progress, `PointMass.cs`); re-captured the four TI-1 goldens | [HANDOFF](batches/HANDOFF_Coordinator_To_Backend_Rifle_Device.md) |
| behaviors | owes `EverySystemStateFieldIsClassifiedTests` (C/X cap 20 > 19: `BridgeWorkSystem._progress`, CE-4693) | — |

### 0.5 Open findings filed (not scheduled)
CE-4782 base reds (`tr-nav-retraining-gate` hangs in JOBS=3 shards; 4 stale goldens) · CE-4787 guided-round blast 1 ulp off per CPU · CE-4788 a member root closed within a tick of the join settles Skipped · CE-4790 test component id 497 collides with `RadarEmission` · CE-4792 a review on `tr-episode-late-join` changes the world after it · CE-4793 `TheTrainingFlowTests` OOM after ~17 editors (run in groups) · CE-4795 trainees-mode course settles too early · CE-4796 · CE-4797 the editor rails read the git-ignored `data/shared/training` (copy a changed `training/stations.json` by hand) · CE-4786 SD-S8 view sources (blocks CE-4751).

### 0.6 How the lane works (unchanged rules, measured lessons)
- **Opus designs and reviews; one warm Sonnet worker builds** (CLAUDE.md SONNET DELEGATION). Designs go into the owning doc first (diagrams, INVENTORY, claim table); large-blast-radius leans go to the user with a recommendation.
- **Worker trailer** — every commit ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>` + the session line; amend before pushing if it says otherwise.
- ⛔ **The fourth stale-binary trap** (CLAUDE.md, `2026-12-01`): after red-proof mutations, `touch` the changed files and rebuild the TEST project before trusting a result or pushing — it cost two false-red rounds on CE-4744.
- `stepped-hash.py --verify <scenario>` is the determinism check for scenario-driven runs; `--rows Type --bytes` + `HROT_VERIFY_HASH_ROWS` name the differing entity.
- Ids: coordinator block `CE-4000…4999` (next free in the tracker header) and `R-4xxx`; the next free ruling is **R-4309**.

## 1. Now *(⛔ HISTORY — 2026-11-29 snapshot, superseded by §0)*
- ✅ CE-4716 the store — `c2ec95d424` + `eb97da72fd`, 12 rails; as-built §19.
- ✅ CE-4718 `dd188f9c21` + CE-4717 `bd5de04afd` — the rules engine, 28 rails; as-built §20.
- ✅ **H-1** `701f8b8081` — the contract + `FakeTrainingService` (§21), announced to backend by `NOTE_Coordinator_To_Backend_Training_Service.md`.
- ✅ CE-4719 the seed `e0967f227f` + `98431872fe` (§22).
- ✅ CE-4720 the embedded service `0cf5efbca1` (§23); NOTE to backend on `IStationCatalog`.
- ✅ CE-4722 the editor's host + debug routes + test clock `cc5e847ec1` (§24).
- ✅ CE-4724 stations 2…N `6444040bce` (Scenario Regression §12).
- ✅ CE-4723 part 1 `8e5ed887e1` (Scenario Regression §13) ⇒ H-2 delivered (NOTE to backend). Parts 2/3 with CE-4726 / backend's CE-4732.
- ✅ CE-4721 the spool `b6c8c438a8` (§25). Stages 1–3 done except CE-4723 parts 2/3.
- NEXT: stage 4 (CE-4725 navigation scenarios — removes UseDevCatalogue, CE-4726 the flow, CE-4727) and stage 7.
- Waiting on backend: H-3 (`TraineeOf` + check-out, CE-4732 / CE-4733) before CE-4743 / CE-4745.

## 2. How
- Opus designs each item into the owning design section (UML + decisions + rails) BEFORE building; a Sonnet worker builds it in the main checkout,
  commits by path, never pushes; Opus reviews the diff, folds the as-built, ticks the tracker and pushes.
- The worker is reused (SendMessage) while warm; after a container restart start a fresh one with the §19 / §20 brief pattern.
