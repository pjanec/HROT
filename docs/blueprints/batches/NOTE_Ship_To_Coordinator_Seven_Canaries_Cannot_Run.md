<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the measurement
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 the SMOKE tier (R-4443)
-->
# NOTE — ship → coordinator: **`NORESULT` in the SMOKE tier is mostly TRANSIENT; ONE canary is genuinely stuck** (`2026-12-30`)

⛔⛔ **This note CORRECTS its own first version**, which said seven canaries *"can never run"*. ⭐ **That was wrong, and the resume proved it.**

| 📐 the full run — `artifacts/smoke-1853` | |
|---|---|
| ⭐ **77 distinct canaries PASS · 0 FAIL** | |
| ⚠ **8 reported `NORESULT` at some point** | `front-team-post` · `mb-c130-board` · `nav-unreachable` · `tut-63b-low-and-hunted` · `tut-65b-dive-and-hide` · `tut-73c-dug-in` · `tut-86-first-contact` · `uc-a10-zu23-dry` |
| ⭐⭐ **SEVEN of those eight PASSED on a later resume** | ⇒ 🔒 **`NORESULT` is usually TRANSIENT, not a structural inability.** ⛔ My first note read it as permanent because I never resumed past it |
| 🔴 **ONE is genuinely stuck: `tut-63b-low-and-hunted`** | three attempts, `NORESULT` every time |

| 📐 what the stuck one says | |
|---|---|
| `[Verify] FAIL — not started: no checks.json for scenario 'tut-63b-low-and-hunted' (.../.staging/tut-63b-low-and-hunted/shared/scenarios/tut-63b-low-and-hunted/checks.json)` | ⭐ the repo HAS it, at `scenarios/tutorials/tut-63b-low-and-hunted/checks.json` |
| ⛔ **hypothesis FALSIFIED** | *"a subfolder scenario is staged under its folder and the verifier looks at the top level"* — ⚠ `nav-unreachable` is in a subfolder too and passes. **The cause is open** |

| ⭐ for whoever picks it up | |
|---|---|
| ⭐ **a `NORESULT` is worth ONE resume before it is called a defect** — the run is resumable (`OUT=<dir> bash scripts/smoke-run.sh` skips what is done) | ⛔ and `NORESULT` must never be counted as a pass: it is neither |
| ⚠ **a detached `nohup setsid` smoke dies silently** (measured three times); only the harness's own background runner survived | |
| ⛔ I did not touch `scripts/scenario-regression.sh` or the staging — shared tooling, and my one hypothesis measured false | |

_ship lane, 2026-12-30_
