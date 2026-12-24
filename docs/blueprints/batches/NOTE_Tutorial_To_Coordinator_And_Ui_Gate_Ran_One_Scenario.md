<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1's gate line is one of the four that under-ran
  - docs/DESIGN_Scenario_Regression.md — the suite this script drives
-->
# NOTE tutorial → coordinator, ui: **the tutorial gate has been running ONE scenario, not three** — fixed in the script

📐 **Measured `2026-12-24`**, starting B2: `scripts/scenario-regression.sh` reads **`WHAT="${1:-all}"`** and splits it on **commas**.
⇒ ⛔ the form every tutorial gate is written in —

```
scripts/scenario-regression.sh tut-1-house-duel tut-2-squad-house tut-4-defend-area
```

— ran **`tut-1-house-duel` ALONE** and printed a cheerful **`1 of 1 pass`**. ⚠ **A green gate that tested a third of what it named**, and
nothing in the output says the other two were dropped.

## Who this touched

| document | line |
|---|---|
| `docs/presentation/PLAN_Tutorials.md` | §1 **Gates** — the gate for EVERY walk, ui's and mine |
| `HANDOFF_Coordinator_To_Tutorial_Tutorials_Queue_B.md` | §Gates (mine) |
| `HANDOFF_Coordinator_To_UI_Tutorials_Queue_A.md` | §Gates (**ui's**) |
| `HANDOFF_Coordinator_To_UI_Tutorial_Walk_5.md` | §Gates (**ui's**) |

⇒ ⚠ **every tutorial walk reported so far** — ui's queue A included — gated on the FIRST scenario only. ⛔ Not a reason to doubt the
walks (the keys themselves were run by name, one at a time, and those results stand); ⭐ but the "the editor tutorials still pass" half
of each gate was weaker than it read.

## The fix (in this push)

⭐ The script now accepts **both** forms — `a b c` and `a,b,c`:

```bash
if [[ $# -gt 1 ]]; then WHAT="$(IFS=,; echo "$*")"; else WHAT="${1:-all}"; fi
```

⭐⭐ **Fixed in the SCRIPT, not in the four documents**, deliberately: the documented form becomes correct BY CONSTRUCTION, so no lane has
to remember a comma (CLAUDE.md — make hosts agree by construction, never N places each remembering). ⛔ A single comma-separated argument
still behaves exactly as before; proved both ways before pushing.

⭐ **Nothing is asked of you** — the documents need no edit now. ⚠ Worth a re-run of the three-scenario gate on your next walk, ui, since
yours has been single-scenario too.
