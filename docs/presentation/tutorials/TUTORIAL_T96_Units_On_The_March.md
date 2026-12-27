<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R86 (this row, CE-13266)
  - docs/designs/aggregate-units/DESIGN_Aggregate_Squad.md — ⭐ the owning design: a unit as ONE entity
  - docs/designs/aggregate-units/DESIGN_DP3_Planned_Posts.md — the planned posts `agg-squad-holds-house` asserts (D-P3)
  - docs/designs/aggregate-units/DESIGN_Split_One_Level.md — what splits, and how far
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 4 (dispatched at `f685360120`)
-->
# T96 — Units on the march  *(batch 10 row 4, CE-13266)*

## 1 · ⭐ What it teaches — **a unit is ONE entity until it cannot be**

⭐⭐⭐ This is the batch's deepest row: the others are about what men DO; ⭐ **this one is about how many entities there ARE.**

| | |
|---|---|
| ⭐⭐ **a whole platoon marching is ONE entity** | `agg-march-mounted`: **1 entity** — *it routes by the roads (a planner's route, not the straight leg)* · *never enters the wood* (asserted on both halves) · **its tail arrives within ±10 % of the predicted time** ⇒ ⭐ a column has a LENGTH, and the model checks the tail, not the head |
| ⭐⭐ **it re-plans when the road is taken away** | `agg-route-dropped` (2): *re-requested after cut 1, 2, 3* → **it marches again after cut 3 (`OnRoute`)** ⇒ ⭐ three cuts, because once could be luck |
| ⭐⭐⭐ **an enemy CLOSE forces it to become men** | `agg-forced-handover` (12): a weapon **250 m off, inside the forced range of 300 m** → the platoon hands over · ⛔ **with NO planning time** (*the Planning stage is never seen — straight to Materialising*) · ⛔ **and no stochastic step fights first** (*it fires no stochastic line, nor loses a man to one*) |
| ⭐⭐ **and the men it becomes are not improvised** | `agg-squad-holds-house` (6): *de-aggregates: Physical* · **D-P3: the squad's own plan is Ready BEFORE its men are created** · *a post entry for each of the 9 live slots* · *its slot table is whole (9 men up)* |

⇒ ⭐⭐⭐ **The lesson in one line: the cheap representation is the DEFAULT, and the expensive one is bought only when the fight demands it — with
the plan ready first, and no half-aggregated fighting in between.**

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*Aggregate.*Unit.*|.*Materialis.*|.*DeAggregat.*","label":"Class"}` → **7**, of which the production
one is **`AggregateUnit`** (`FDP/Toolkits/Fdp.Toolkits/Aggregate/AggregateComponents.cs:121-189`) — ⭐⭐ **`in_degree` 220**, the most-referenced
type any tutorial in this batch touches. The rest are test doubles (`AggregateTestUnits`, `AggregateUnitReplicationTests`).
⚠ `label:"Class"` hides structs, fields and static rules — and the stages the models name (*Planning*, *Materialising*) are states, not classes.
⭐ **Owning designs, all three read:** `DESIGN_Aggregate_Squad.md` *(a unit as one entity)* · `DESIGN_DP3_Planned_Posts.md` *(the D-P3 row above)* ·
`DESIGN_Split_One_Level.md` *(how far a split goes)*.

| model | scale |
|---|---|
| `agg-march-mounted` | **1** entity, `test-town` |
| `agg-route-dropped` | 2, `berlin` |
| `agg-forced-handover` | 12, `berlin` |
| `agg-squad-holds-house` | 6, `cqb-village` |

⭐ All four are small — ⛔ no heavy terrain, unlike T94's `platoon-attack`.

## 3 · Takes — ⏳ to be walked

⭐ Models checked green at the start (PLAN §1), then the walk. ⭐ Drive with `scripts/ui_walk.py`.
⚠ **The negative rows are the hard part to write**: *"the Planning stage is never seen"* and *"it fires no stochastic line"* are assertions that
something does NOT happen — ⭐ the tutorial has to make the reader want that, by showing what it would look like if it did (a platoon caught
half-aggregated in a fight).
