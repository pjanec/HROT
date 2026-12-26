<!--STATUS
state: LIVE
doc-type: coordinator resumption — a STATE snapshot for the next coordinator session. ⛔ Verify every "in flight" line against git before acting.
updated: 2026-12-26 (02:35 UTC)
current-answer: §1 (what you are) → §2 (where it stands) → §3 (the next steps, in order) → §4 (machine traps)
stale-below: nothing yet
related-designs:
  - ../DESIGN_Scenario_Regression.md — §23 (regression at scale, R-4441) and §23.5a (smoke designed from the catalogue, R-4442): the design this executes
  - ../CAPABILITY_CATALOGUE.md — 77 features · 617 capabilities · 784 / 784 scenarios (source: ../capabilities.json)
  - batches/STATUS_Coordinator_Smoke.md — the overnight log and the step table (§1 / §2)
  - RESUME_Coordinator_Tutorial_Watch.md — the OTHER coordinator session's thread (tutorials); it shares the `coordinator` branch
-->
# RESUME — coordinator, the smoke suite (`2026-12-25`)

RELEARN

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

**Ids:** coordinator CE block next free per the tracker header (`CE-13207` after CE-13206); rulings next free **`R-4443`** (R-4000–4999).
