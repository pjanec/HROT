<!--STATUS
state: LIVE
doc-type: overnight work log — the coordinator's smoke-suite run (user, 2026-12-25: "set up the hourly wakeup and go ahead, take the smoke tests as far as you can")
updated: 2026-12-25
current-answer: §1 the steps and where each stands · §2 the log, newest first
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 / §23.5a, the design this executes
  - ../../CAPABILITY_CATALOGUE.md — the features smoke covers (docs/capabilities.json)
-->
# Overnight — the smoke suite (coordinator)

Limits (user-agreed): no product-code changes (defects → NOTE to the owning lane) · new scenarios only under `scenarios/`, each proven by its
own run · one heavy run on the machine at a time, JOBS=1 · a decision (retire a scenario, change the grammar, adopt boards) waits for the user ·
merge `origin/coordinator` before every commit (the tutorial session shares the branch).

## 1. Steps

| # | step | state |
|---|---|---|
| 1 | smoke v0 baseline — the smallest scenario per feature (76 canaries), coordinator `5c8e844b10` (zones merged) | 🔨 running since 22:53 UTC |
| 2 | triage v0 — reds re-run alone (void vs real); red / slow / flaky canary swapped for its feature's next-smallest passing scenario; a real red → NOTE | ⏳ |
| 3 | place the 7 new zones scenarios in the catalogue (`capability-catalogue.py --check` green) | ⏳ |
| 4 | tools — `scripts/regression-select.py`, `scripts/scenario-bisect.sh` | ⏳ |
| 5 | the 7 gap features — small scenarios (shorter distances, smaller casts), design note in §23 first | ⏳ |
| 6 | test boards — design + one pilot board, measured against separate runs | ⏳ |
| 7 | smoke v1 — the list, one full run, its total time | ⏳ |
| 8 | morning report to the user; stop the hourly wake-up | ⏳ |

Machine notes: the run is a detached chain in `/home/user/wt-suite` (`$SP/smoke-v0.sh`, log `$SP/smoke-v0.log`, output
`artifacts/smoke-v0`), SP = /tmp/claude-0/s/245927832342/scratchpad. ⚠ A container restart kills it — re-launch the chain.

## 2. Log

- `22:55` — v0 launched (76 canaries over 77 features; `PARACHUTING`/`AIRFIELD-OPS` etc. use their smallest even if big). Zones merged into coordinator (`5c8e844b10`); the zones-only scenario check dropped (user).
