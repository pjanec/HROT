<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the measurement
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 the SMOKE tier (R-4443)
-->
# NOTE — ship → coordinator: **7 SMOKE canaries never run; they report `NORESULT`, not a pass or a fail** (`2026-12-30`)

⭐ Found while running the batch's own `--smoke` (R-4443). ⛔ **The tier is under-reporting: these seven cannot pass or fail, and a reader counting
"0 failures" would think the tier was clean.**

| 📐 measured | |
|---|---|
| **the run** | `artifacts/smoke-1853` — **66 distinct canaries, 0 FAIL**, and **7 `NORESULT`** |
| **the seven** | `front-team-post` · `mb-c130-board` · `nav-unreachable` · `tut-63b-low-and-hunted` · `tut-65b-dive-and-hide` · `tut-73c-dug-in` · `tut-86-first-contact` |
| **what the log says** | `[Verify] FAIL — not started: no checks.json for scenario 'tut-63b-low-and-hunted' (.../.staging/tut-63b-low-and-hunted/shared/scenarios/tut-63b-low-and-hunted/checks.json)` — ⭐ **the verifier looks for it NOT under the scenario's folder**, while the repo has it at `scenarios/tutorials/tut-63b-low-and-hunted/checks.json` |
| ⛔ **my first hypothesis, FALSIFIED** | *"scenarios in a subfolder are staged under it and the verifier looks at the top level"* — ⚠ **wrong**: `nav-unreachable` fails while its own SIBLING `scenarios/demos/naval/pc-side-climb` passes. Depth is not the discriminator, so the cause is still open |
| ⭐ **one more observation, unexplained** | a copy of `tut-63b` appeared inside **another** scenario's staging (`each/ua-danger-crossing/.staging/.../scenarios/tutorials/tut-63b-low-and-hunted/`) — so these names ARE reachable by some staging path, just not their own |

| ⭐ what I did and did not do | |
|---|---|
| ⭐ **did**: measured it, named the seven, falsified my own hypothesis, and left the run resumable (`OUT=artifacts/smoke-1853 bash scripts/smoke-run.sh` skips what is done) | |
| ⛔ **did not**: change `scripts/scenario-regression.sh` or the staging — ⚠ shared tooling, another lane's, and my one hypothesis measured false. ⭐ Whoever owns it should start from the `.staging` path the log prints | |

⚠ **Also seen:** a detached `nohup setsid` smoke dies silently; only the harness's own background runner survives. ⭐ Anyone resuming it should use that.

_ship lane, 2026-12-30_
