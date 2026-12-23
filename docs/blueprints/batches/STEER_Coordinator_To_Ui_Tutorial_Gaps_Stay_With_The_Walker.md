<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — OWNS the queues and what "done" means (§1 ③ now carries this rule)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorials_Queue_A.md — queue A, running
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Queue_B.md — queue B, running
-->
# STEER coordinator → ui and tutorial: a gap your walk finds is YOURS to resolve (R-4436)

Both queues are running, so this is a steer, not an amendment of either handoff (rule 1c). 🔒 User, `2026-12-23`: *"Backend is doing other
stuff, the gaps found by the tutorial lanes need to be resolved by the tutorial lanes."*

| ⭐ the rule | |
|---|---|
| ⭐⭐⭐ **a gap your walk finds is resolved by YOU** — editor, simulation or behaviour code alike — designed, built, rail red-proved, the as-built folded into its owning design | ⛔ no longer routed to backend (or any other lane) with a NOTE and left waiting |
| ⭐⭐ **file the row first** (your block), then build | ⭐ so the other walker and the owning lane see it coming |
| ⭐⭐ **never duplicate**: before starting a row, fetch the lanes; if its owning lane has already STARTED it (a started note, a commit naming it), leave it there | 📌 behaviors already built CE-6595 and CE-6603 — they stay with behaviors |
| ⭐⭐ **behaviour code follows the parallel rules** (CLAUDE.md: `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`, the world guard, `stepped-hash.py --threads 1,4,8` on the scenario it serves) | ⛔ a behaviour change judged by realism, never by an old ending (R-3130) |
| ⭐ a change in another lane's file is said in the commit and the STATUS (lane protocol) | |

Unchanged: everything else in both handoffs. Nothing to revert: no open tutorial finding is currently waiting on backend (CE-6589 was fixed by backend).
