<!--STATUS
state: LIVE
doc-type: coordinator resumption — a STATE snapshot for the next coordinator session. ⛔ Verify every "in flight" line against git before acting.
updated: 2026-12-27 (10:45 UTC)
current-answer: §0 (RESUME HERE, 2026-12-27) → §1 (what you are) → §4 (machine traps)
stale-below: §2 / §2a / §3 are the 2026-12-26 snapshot — §0 supersedes them where they differ
related-designs:
  - ../DESIGN_Scenario_Regression.md — §23 (regression at scale, R-4441) and §23.5a (smoke designed from the catalogue, R-4442): the design this executes
  - ../CAPABILITY_CATALOGUE.md — 78 features · 629 capabilities · 906 / 906 scenarios (source: ../capabilities.json)
  - batches/STATUS_Coordinator_Smoke.md — the overnight log and the step table (§1 / §2)
  - RESUME_Coordinator_Tutorial_Watch.md — the tutorial-dispatch thread (this session ran it too since 2026-12-26); it shares the `coordinator` branch
  - batches/NOTE_Coordinator_To_All_Lanes_Duplicate_Fixes_At_Merge.md — what the all-lanes merge of 2026-12-27 found (seven fixes built twice)
-->
# RESUME — coordinator, the smoke suite (`2026-12-25`)

RELEARN

## 0. ⭐ RESUME HERE (`2026-12-27` 10:45 UTC — verify every line with git)

| | state |
|---|---|
| ⭐ **the last act** | **every lane merged into `coordinator`** (user: *"Merge lanes"*) and pushed at **`24ec65db70`**: terrain, drone, ui, ship, backend, behaviors, tutorial (aero had nothing new). Conflicts resolved in the merge commits; the join and the duplicates are in the [NOTE](batches/NOTE_Coordinator_To_All_Lanes_Duplicate_Fixes_At_Merge.md) |
| ⏳ **smoke on the merged tree** | was RUNNING at handoff (background in the old session, `JOBS=1 scripts/scenario-regression.sh --smoke`, log in that session's scratchpad) — ⛔ it dies with the old container. ⇒ **re-run it first**: `JOBS=1 scripts/scenario-regression.sh --smoke` in the background (~50 min, 77 canaries); a red canary ⇒ `--group <FEATURE>` and NOTE the owning lane |
| the merged tree's gates | builds green (Presentation, SimHost, Editor, AiShared tests); touched classes green (354 · 26 · 17 · 432); registry rails 4 / 5 — `TheFourRoutingTablesAgreeTests.ReadingARowAllocatesNothing("Device.Controls.*")` red twice in a larger run, green alone (treat as noise unless it repeats); catalogue **906 / 906**; rulings 892 / 892; wire ids clean |
| ⚠ **one duplicate left on purpose** | *Pick on map* for bare X / Y / Z: drone `PlacePickRow` (CE-15024) and tutorial `PointPickRow` (CE-18077) — Point first, Place as fallback; `CE15024_…` rail relaxed (either path, 5 cm). → **ui to unify** (the NOTE); not yet dispatched as a handoff |
| ⏸ **the hourly wake-up** | **PAUSED by the user** (`2026-12-27` 08:53): `trig_01HKZGctjyzVMUPjouk2TD6a`, enabled = false. ⛔ Do not re-enable or delete it unasked |
| CI | the nightly (`scenario-regression.yml`, smoke on `coordinator`) had NOT fired for `2026-12-27` by 10:45 (past nights it ran ~08:45–09:10 UTC; the 12-24…12-26 runs were on `main`'s old full set and failed) — check `gh api "repos/pjanec/HROT/actions/runs?per_page=3"` |

### 0a. Lanes at handoff

| lane | doing | dispatched by coordinator |
|---|---|---|
| **tutorial** | batch 10 (T93 Orders and commanders · T94 The platoon attack · T95 Houses held and cleared · T96 Units on the march · T97 Into the earth) | [handoff](batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md), CE-13263…13267 |
| **drone** | batch 3 (T89 Pilots and radars · T90 Damage at sea · T91 Loading, recovering and range · T92 Rams and crushes); batch 2's report in, its smoke was still running | [handoff](batches/HANDOFF_Coordinator_To_Drone_Tutorials_Batch_3.md), CE-13259…13262 · ⛔ R-4445: no FPV / bomber / swarm |
| **ui** | ⚠ quiet since `2026-12-27` 00:11 — batch 8 (T75–T78) dispatched, not started; CE-6668 (a saved half-built rule cannot be reopened) waits on ui's own decision | [handoff](batches/HANDOFF_Coordinator_To_Ui_Tutorials_Batch_8.md), CE-13245…13248 |
| **behaviors** | CE-3891 (the hill attack): two fixes — waves split by live rank, the start line behind the hill; ✅ the user has told behaviors to build both | — |
| **backend** | CE-18078 (a walker stops at a parked car), CE-3897 (not reproduced) | — |
| **ship** | CE-16034 (`uc-convoy-hit`: the carrier unloads 62 m short — measure, judge by realism) | [note](batches/NOTE_Coordinator_To_Ship_CE16034_Yours.md) |
| **terrain** | the archipelago: four terrains landed (`arch-karst`, `arch-peleliu`, `arch-lipe` + the composed set), unreal-ig told; the user steers it directly | [frame](batches/HANDOFF_Coordinator_To_Terrain_Archipelago_Showcase.md) |
| **aero** | idle since `2026-12-26` 18:41; has the generic small submarine type to register | [note](batches/NOTE_Coordinator_To_Aero_And_UnrealIg_Submarines.md) |

### 0b. Next, in order

1. ⭐ **Re-run smoke on `coordinator`** (above) and report it; then `scripts/registry-rails.sh` in the background once more (the one noisy row).
2. Write ui's handoff to **unify the two pick rows** (keep both lanes' rails' intent; one rounding rule) — ui is the editor's owner.
3. When a walker finishes: re-count the uncovered capabilities across `origin/{ui,tutorial,drone}` (the script pattern in the tutorial handoffs: names of every PLAN / tutorial doc / checks.json vs `docs/capabilities.json`) and dispatch the next batch of 4–5. ⚠ The water / air side is nearly covered; ~110 remain on tutorial's side, ~20 on ui's training side.
4. After every merge: the §2 "after EVERY merge" checks **plus** placing new scenarios in `docs/capabilities.json` (a tutorial key beside its PLAN row's models; keep the file's ONE-space indent — `json.dumps(…, indent=1, ensure_ascii=False)`).

### 0c. ⏳ Questions the user has NOT answered (each was given with a lean — re-raise, never decide)

| question | lean given |
|---|---|
| where design docs belong | ✅ **DECIDED `2026-12-27`** (user: *"We leave design doc as they are for now"*) — no move |
| training management next steps | ✅ **DECIDED** (user: *"No training management work, just close the stale item"*) — CE-3567 closed (its pages are built, T39 walked them) |
| reclaim ~30 component ids | ✅ **DECIDED** (user: *"Reclaim unused component ids if really unused"*) — re-audit running (the earlier list was never written down); reclaim only what the evidence shows unused, recordings checked |

**Ids now:** coordinator `CE-13268` next (tracker header); rulings next free **`R-4451`**. ⭐ Wire ids (attribute / component) have no lane blocks: collisions are resolved on merge (R-4448) — `python3 scripts/wire-id-check.py --ref origin/<lanes>` before every merge.

## 1. What you are

⭐ The **coordinator lane** on branch **`coordinator`** (commit + push there only, no PR). ⚠ **Another coordinator session (tutorials) commits to the same
branch** — `git fetch origin coordinator && git merge --no-edit origin/coordinator` before every commit; commit by path, never `git add -A`.

🔒 User, `2026-12-25`: *"we certainly cannot run more than 700 test scenarios quickly enough, not even overnight"* · *"for the tests anything that is
\"big\" is the wrong one"* · *"re-designing the smoke test scenarios from a known set of capabilities"* · *"every feature was developed with a testing
scenario so that way it is almost impossible to miss something"* · *"set up the hourly wakeup and go ahead, take the smoke tests as far as you can"*.
⛔ No lane is assigned to build this — the coordinator does it (user: *"assigning a lane is too early"*, then *"go ahead"*).

## 2. Where it stands (`2026-12-26` 02:35 UTC — verify with git)

| | state |
|---|---|
| the design | ✅ [§23 / §23.5a / §23.5b](../DESIGN_Scenario_Regression.md) — §23.5b is the measured v0 + the lean on test boards (NO for now; the user decides) |
| the catalogue | ✅ 785 / 785 (`python3 scripts/capability-catalogue.py --check`; re-run after every merge) |
| the tools | ✅ `regression-select.py` · ✅ `smoke-run.sh` (parser FIXED `2026-12-26`: it reads `passed`/`failed`/`void` and `windowed/`) · ⏳ `scenario-bisect.sh` still unproven on a real red |
| **smoke** | ✅ **v2 = the pinned list (`docs/smoke.json`, 14 pins incl. `front-line-terrain-short`): 76 / 76 PASS in 2 846 s (47 min) at `5eb60eb8e7`** |
| the reds v0 found | 10 canaries, every one replaced by its feature's smallest PASSING scenario; 9 fail identically at `517d14d769` (the clone's oldest commit) ⇒ older, not bisectable from a clone. Notes: `NOTE_Coordinator_To_{Behaviors,Air,Aero,Backend}_Smoke*.md`; ours: CE-13206 (trench defenders upright in enemy sight) + CE-13207 (`mk-engage-record`: a missed round has no record) |
| CI | ⭐ `.github/workflows/scenario-regression.yml`: the nightly = the smoke canaries, editor tier, on `coordinator` (the full set / a group / the cluster tier only on a manual dispatch); live on `main` since `2026-12-26` (`main` fast-forwarded to `4330b10bf8`). ⚠ A schedule runs `main`'s copy of the file |
| ⭐ after EVERY merge | `python3 scripts/capability-catalogue.py --check` · `tracker-counts.py --check` · `rulings-check.py` · ⭐ `scripts/registry-rails.sh` (R-4450, background — builds four test projects; ⚠ 2026-12-26: the two K-11 reds are known) · ⭐ `python3 scripts/wire-id-check.py` (R-4448 — a wire id given twice; before merging, `--ref origin/<lanes…>`) |
| the hourly wake-up | `trig_01HKZGctjyzVMUPjouk2TD6a` (:39) into session `017kP9xr…`; the old `trig_01H5…` disabled. ⛔ Never delete either |

## 2a. Lanes (user, `2026-12-26`)

| lane | state |
|---|---|
| behaviors · backend · drone | were idle ⇒ the smoke reds handed to them: [behaviors](batches/HANDOFF_Coordinator_To_Behaviors_Smoke_Reds.md) (B-1…B-5, incl. CE-13206) · [backend](batches/HANDOFF_Coordinator_To_Backend_Smoke_Reds.md) (K-1…K-3, incl. CE-13207) · [drone](batches/HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md) (GCAS + `af-takeoff`) — dispatched at `3c7cc4e8aa` |
| aero | absorbed `acro`; preparing maritime features (submarines) — FYI only on `af-takeoff` |
| terrain | absorbed `zones` |
| ship | the heli landing on the carrier, a bus red — no smoke red is ship's |
| ui · tutorial | building tutorials |
| air | no branch any more — its GCAS red went to drone |
| ⛔ drone | its flight reds done and merged; **no FPV / bomber / swarm work** — R-4445 (user `2026-12-26`): those items PAUSED; sea drones are allowed |
| backend | `2026-12-26` idle ⇒ [K-4…K-8](batches/HANDOFF_Coordinator_To_Backend_Silent_Drops_And_Notes.md): the loader names what it drops (CE-15005), the dropped-component audit, CE3094's cluster rail, two unreal-ig notes |

## 3. Next, in order

1. `af-takeoff` (aero's red, 11/12): its age cannot be measured at `517d14d769` (the airfield import outlasts the verifier's 30 s no-progress window there; a copied import is stale) ⇒ left to aero. ⏳ `scenario-bisect.sh` is still unproven: prove it on the next red that is NEW (passes at an older commit).
2. `mk-engage-record` is OURS: filed **CE-13207** (a missed round at a figure carries no record; not the run length — measured). Fixing it is product code (`CombatReport.cs:138` / `AimedShotSystem`) — a day task, not overnight.
3. Report to the user: v1 green in ~48 min, the reds and their lanes, the board lean (their decision), and that CAPABILITIES still marks the noted reds ✅.
4. Later (user decision): run smoke on every merge to `coordinator`; the GROUP tier for a feature whose canary goes red.

## 4. ⛔ Machine traps (measured this session)

| trap | do |
|---|---|
| ⛔ **the container is reclaimed when the session goes idle** (every wake found `uptime` = 0 min); a `setsid nohup` run dies at turn end | run long work as a harness-TRACKED background task (`run_in_background`, ≤ 2 h), resumable; ⚠ unproven that even that survives an idle session |
| ⛔ **two scenario processes at once VOID a run** (`steps: 0`) | JOBS=1, always |
| a first-use terrain import (`airfield`, `coast`) takes ~3 min and can end a verify "no progress" | NOT a scenario failure — re-run alone |
| the session ran out of disk / memory / time at 23:35 | build ONE worktree; delete `artifacts/` and the worktree when done |
| the Mermaid checker is not installed on a fresh VM | `npm install mermaid@11.4.1 jsdom@25.0.1` into a scratch dir, then `MERMAID_PREFIX=<dir> node scripts/mermaid-check.mjs <file>` |

**Ids (2026-12-26, ⛔ superseded by §0):** `CE-13207` · `R-4443`.
