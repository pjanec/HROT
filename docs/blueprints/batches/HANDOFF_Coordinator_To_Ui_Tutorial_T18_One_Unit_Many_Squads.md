<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R8 (this tutorial)
-->
# HANDOFF coordinator → ui: reserve tutorial R8 — T18 One unit, many squads (CE-13182)

Dispatched at `77fcc4b30d` on `coordinator` by the hourly check: ui's tutorial queue is done (T17 ✅ 12/12), the user asked for idle walkers to get more
tutorial work (`2026-12-23`). R8 is the reserve row marked *either*; the other two left (R3 T5, R5 T15) are the tutorial lane's theme.
Scope frozen at the dispatch sha (later documents FYI only).

| | |
|---|---|
| **teaches (edited in the UI)** | a platoon placed as ONE aggregate unit on the map, given an order, splitting into its squads when it meets the enemy, and merging back afterwards — what the user sees and edits at each stage (the unit's form, its members, the order it keeps across the split) |
| **model scenarios** (copy the stage; check them green at the start, PLAN §1) | `scenarios/demos/aggregates/`: `agg-platoon-splits-into-squads` · `agg-split-keeps-order` · `agg-platoon-merges-back` (or `agg-merge-back`) · `agg-merge-keeps-order` |
| **answer key** | `tut-18-one-unit-many-squads` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_T18_One_Unit_Many_Squads.md`, every editor gap filed AND resolved by you (R-4436), the key passes `scripts/scenario-regression.sh` |

⭐ Rows are realism rows where a cue exists (R-3130): the squads deploy rather than freeze, the merged unit keeps the order it had. A model that is red at the
start: name it in the takes and its owning lane in a NOTE — ⛔ not yours to fix unless the walk itself finds an editor gap.

Set PLAN_Tutorials §2e R8's *dispatched* cell to 🔨 when you start, ✅ with the sha when done. ⭐ Also on your plate whenever behaviors lands its rows:
re-run M1 (CE-6595), T9 (CE-13017) and T12 (CE-6603) — queue A's three ⚠.
