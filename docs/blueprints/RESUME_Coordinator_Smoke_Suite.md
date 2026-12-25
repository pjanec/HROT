<!--STATUS
state: LIVE
doc-type: coordinator resumption — a STATE snapshot for the next coordinator session. ⛔ Verify every "in flight" line against git before acting.
updated: 2026-12-25 (23:35 UTC)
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

## 2. Where it stands (`2026-12-25` 23:35 UTC, coordinator `67093f7cae`+ — verify with git)

| | state |
|---|---|
| the design | ✅ [§23 / §23.5a](../DESIGN_Scenario_Regression.md): three tiers (SMOKE canaries · feature GROUP · FULL rarely, split across sessions), automatic bisection, history-decided tiers, goldens out of routine lanes, big scenarios / showcases never regression tests; R-4441, R-4442 |
| the catalogue | ✅ `docs/capabilities.json` → `docs/CAPABILITY_CATALOGUE.md`; `python3 scripts/capability-catalogue.py --check` = 784/784. ⭐ Re-run `--check` after every merge: a new scenario with no capability FAILS it — place it in a feature |
| the tools | ✅ `scripts/regression-select.py` (`--smoke`, `--group <FEATURE>…`, `--features-of <scenario>`, `--red <summary.json>`) · ✅ `scripts/scenario-bisect.sh <scenario> <good> [bad]` (⏳ not yet proven on a real red) · ✅ `scripts/smoke-run.sh` (RESUMABLE, one at a time) · `docs/smoke.json` (`v0` = the list run; `canaries` = pins, empty) |
| zones | ✅ merged into coordinator (`5c8e844b10`); the zones-only 150-scenario check was DROPPED (user: *"forget about the zones scenario check … we will test it as part of the smoke canaries"*) |
| smoke v0 | 🔨 **4 of 76 run** — `ac-ir-hits-late` PASS 2/2 · `ad-radar-hit` PASS 4/4 · `ac-gcas-inverted` ⚠ FAIL 1/2 (not yet triaged) · `af-takeoff` / `agg-platoon-duel` killed mid-run (no result). The artefacts were on the dead machine — ⛔ gone; re-run from scratch |
| the hourly wake-up | ⏸ `trig_01H5vuJ5JXDuEgEy5GEgFct3` DISABLED (it fires into the old session). ⛔ Never delete it. A new session that wants an overnight wake-up asks the user for a new one into ITS session |

## 3. Next, in order (the step table is `batches/STATUS_Coordinator_Smoke.md` §1)

1. **Smoke v0** — a worktree at `origin/coordinator`, build the runner once, then **`scripts/smoke-run.sh`** in the background (tracked, `run_in_background`); re-run the same command after any interruption. `LIST="$(python3 -c "import json;print(','.join(json.load(open('docs/smoke.json'))['v0']))")"` keeps v0's exact list.
2. **Triage** — `steps: 0` / NORESULT ⇒ re-run alone; a real red ⇒ look at what the soldiers did (R-3130: realism strict, outcome / timing never blocks) ⇒ swap the canary for the feature's next-smallest passing scenario (a pin in `docs/smoke.json`) and NOTE the owning lane; a slow canary (by WALL time) ⇒ swap too.
3. ⭐ **Judge "big" by measured WALL time, not runFor** — most of the 7 gap features (airfield ops 0/10 small, parachuting 1/13, platoon attack, terrain scale, bridging, house clearing, defend area) are long in SIM time with 1–5 entities, which steps faster than real time headless.
4. **Gap features** — small scenarios only where the wall time is really long: a short note in §23 first, then author from the big one with shorter distances, on a small terrain (CLAUDE.md "DEVELOP ON MINIMAL DATA"), each run until it passes with its realism rows.
5. **Test boards** — a design note, then ONE pilot board (3–5 canaries of one mechanism, independent stations on one small map), measured against running them apart.
6. **Smoke v1** — the list (v0 + pins + gap canaries + the board if it pays), one full run, its total wall time ⇒ report to the user.

## 4. ⛔ Machine traps (measured this session)

| trap | do |
|---|---|
| ⛔ **the container is reclaimed when the session goes idle** (every wake found `uptime` = 0 min); a `setsid nohup` run dies at turn end | run long work as a harness-TRACKED background task (`run_in_background`, ≤ 2 h), resumable; ⚠ unproven that even that survives an idle session |
| ⛔ **two scenario processes at once VOID a run** (`steps: 0`) | JOBS=1, always |
| a first-use terrain import (`airfield`, `coast`) takes ~3 min and can end a verify "no progress" | NOT a scenario failure — re-run alone |
| the session ran out of disk / memory / time at 23:35 | build ONE worktree; delete `artifacts/` and the worktree when done |
| the Mermaid checker is not installed on a fresh VM | `npm install mermaid@11.4.1 jsdom@25.0.1` into a scratch dir, then `MERMAID_PREFIX=<dir> node scripts/mermaid-check.mjs <file>` |

**Ids:** coordinator CE block next free per the tracker header; rulings next free **`R-4443`** (R-4000–4999).
