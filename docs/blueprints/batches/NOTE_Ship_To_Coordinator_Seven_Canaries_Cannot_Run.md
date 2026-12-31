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


## ⚠⚠ CORRECTION *(`2026-12-31`)* — **"the smoke runner dies silently" is OVERSTATED, and at least once the runner was ALIVE**

📌 **Measured on a later run.** I read `pgrep -fc "smoke-run\|scenario-regression"` as **0**, concluded the suite was dead and the `Hrot.ClusterRunner`
processes were orphans, and `pkill`ed them. ⛔ **They were FIVE SECONDS OLD** — the suite was running the whole time; my pattern simply did not match its
shell. ⇒ ⭐ the cost was real: **`front-open-fire` carries two `NORESULT`s that are MINE, not the scenario's.**

| ⭐ what to take from this | |
|---|---|
| ⛔ **do NOT trust a `pgrep` on the PARENT to decide a suite is dead** | ⭐ check the **age of the work processes**: `ps -eo pid,etime,args \| grep ClusterRunner`. Seconds old ⇒ it is running |
| ⚠ **the earlier "deaths" in this note (24, 57, 9 scenarios) were judged the same way** | ⇒ ⛔ **treat them as UNCONFIRMED.** Some may have been this same misreading. ⭐ The resumes were harmless, so the note's advice to resume still stands — ⛔ but *"the runner dies often"* is not established |
| ⭐ **and a `NORESULT` can be SELF-INFLICTED** | ⇒ before filing one against a scenario, check whether anything killed its process |

🔒 **Why this correction is here rather than quietly dropped:** another lane reading the original would have had a false picture of the tooling, and might
have chased a runner bug that may not exist.

## ✅ SECOND CORRECTION *(`2026-12-31`)* — **`tut-63b-low-and-hunted` is NOT stuck either; it PASSES**

⛔ This note first said seven canaries *"can never run"*; the first correction narrowed that to **one genuinely stuck**, `tut-63b-low-and-hunted`, after three
`NORESULT`s. ⭐ **That is now wrong too.**

📐 A later smoke left **7 `NORESULT`s**; ship re-ran all seven in one go: **7 of 7 PASS**, `tut-63b-low-and-hunted` among them (26 s).
⇒ 🔒 **`NORESULT` is transient, full stop.** ⛔ No canary in this suite is known to be structurally unable to run, and the *"no checks.json"* path the first
version made so much of settles on a retry like the rest.

⭐ **The one rule worth keeping from all three versions:** a `NORESULT` is neither a pass nor a fail — **re-run it before you report it**, and check nothing
killed its process (ship's own `pkill` manufactured one of these seven).
