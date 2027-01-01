<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R86 (this row, CE-13266)
  - docs/designs/aggregate-units/DESIGN_Aggregate_Squad.md — ⭐ the owning design: a unit as ONE entity
  - docs/designs/aggregate-units/DESIGN_DP3_Planned_Posts.md — the planned posts `agg-squad-holds-house` asserts (D-P3)
  - docs/designs/aggregate-units/DESIGN_Split_One_Level.md — what splits, and how far
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 4 (dispatched at `f685360120`)
-->
# T96 — Units on the march  *(batch 10 row 4, CE-13266)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

Two keys. `tut-96-units-on-the-march` on `test-town`: ⭐ **PASS 7 / 7**, golden recorded (`2027-01-01`): one entity along both streets, never across the open ground; done only when the tail is in · `tut-96b-the-squad-becomes-men` on `cqb-village`: ⭐ **PASS 5 / 5**, golden recorded (`2027-01-01`): nine men born in the house, three or more upstairs, nobody leaves it

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 96.1 | 🖥 | *New scenario…* ▸ **test-town** ▸ *Add Entity ▸ Friendly… ▸* **Infantry Platoon**, footer **as one unit**, dragged east | Twenty-seven men. One counter. |
| 96.2 | 🖥 | **Orders ▸ Move**, *Pick Map* across the town, **Road use** *prefer* ▸ **Apply** | Stay on the streets. |
| 96.3 | 🎬 | Preview: the counter goes down one street and up the other; its order ends when the tail is in | The head is there. The tail is not. |
| 96.4 | 🖥 | *New scenario…* ▸ **cqb-village** ▸ **Infantry Squad**, **as one unit**; **Defend**, *Position* on the tall house ▸ **Apply** | Hold that house. |
| 96.5 | 🖥 | three Hostile **InfantrySoldier** 280 m north, facing it | Too close for a counter. |
| 96.6 | 🎬 | Preview: nine men stand in the house, four of them upstairs | Each is already at his post. |

**Weak spots — shown, not hidden:** the men appear; nobody is seen walking in. On foot a unit with *Road use* unset crosses the open ground.

**Editor gaps found:** ⭐ [CE-18140](../../blueprints/Blueprint_Issues_Tracker.md): a unit placed as one unit ignored its order's *Road use* — fixed. ⛔ §3's "no way to place an aggregate" was wrong: the picker's footer *as one unit* (CE-6628) is it.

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

### ✅ Models — **4 of 4** *(`20261227-131546`)*

| | |
|---|---|
| ✅ `agg-march-mounted` | routes by the roads · never enters the wood (both halves) · **its tail arrives within ±10 % of the predicted time** (44 s) |
| ✅ `agg-route-dropped` | re-requested after cuts 1, 2, 3 (10.25 · 20.25 · 30.25 s) · marches again (31 s) · ⭐⭐ **and it GIVES UP correctly: no fourth re-request, the order ends, the unit stays `RouteFailed`** (70 s) |
| ✅ `agg-forced-handover` | hands over at 250 m with **no Planning stage** and **no stochastic shot fired or man lost** · ⭐⭐ **and the CONTROL: at 450 m it DOES plan first, then hands over** |
| ✅ `agg-squad-holds-house` | every man on a **stable key** `uuid5(unit, child:N)` · at the handover every man is **inside the house** (all four bounds) · **≥ 5 on the upper storey** · **≥ 5 on the wall facing the enemy** · `SquadDefend` within 3 s · **the men START on their posts** (no walk to a surveyed post) · still holding at 20 s |

⭐⭐⭐ **Two of these are models of a kind the other tutorials do not have — they assert the NEGATIVE and the CONTROL:**

| | |
|---|---|
| `agg-route-dropped` | ⭐ proves re-planning **and then proves it STOPS** — *no fourth re-request* ⇒ ⛔ a unit that re-planned forever would pass a naive "it re-plans" row |
| `agg-forced-handover` | ⭐⭐ pairs *"inside 300 m ⇒ no planning time"* with *"at 450 m it DOES plan"* ⇒ ⛔ without the control, a unit that NEVER planned would pass |

⇒ ⭐ **That is the pattern worth teaching in this tutorial**: a row that says *"X happens"* is half a test; the other half says *when X must NOT*.

## 3 · Takes — ⛔ **BLOCKED `2026-12-27` on a gap the walk found (CE-18102)**

⭐ **The walk could not start**, and the reason IS this tutorial's subject.

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 96.1 | ✅ | **New scenario** on **`test-town`** | `agg-march-mounted`'s own ground |
| 96.2 | ⛔ | **Place an aggregate platoon** | ⛔⛔ **there is no way to.** The picker holds **374 entries**, none aggregate; `Infantry Platoon` spawns **120** live entities and `Tank Platoon` **25**, every one PHYSICAL (`Tank Platoon 1` carries no `AggregateUnit`); the unit's form offers `Name · Side · Aimed at · Strength · Playable` and no toggle |

⇒ ⭐⭐⭐ **The tutorial's own claim — *a unit is ONE entity until it cannot be* — cannot be AUTHORED in the editor today.** ⭐ The models prove the
simulation does it; ⛔ the editor only ever makes the expensive representation. **Filed as CE-18102, mine to design and build** (R-18001/R-4436).

### ⚠ A hypothesis of mine, measured WRONG — recorded so it is not inherited

⛔ The picker lists **`Tank Platoon`** *and* **`Tank Platoon (Auto Spawn)`**, and I took that pair for the aggregate/physical distinction.
📐 **It is not**: the plain `Tank Platoon` spawned 25 physical entities too. ⚠ Whatever "(Auto Spawn)" means, it is **not** "this one stays aggregate".

### ⚠ And one check I could NOT complete

⛔ The Details' **`Components`** view is selectable (`details.components`) but publishes **no fields and no rows** for the unit ⇒ ⭐ I cannot tell from
outside whether it is genuinely empty or simply unpublished — **the same shape as CE-18032/33/34, which I fixed earlier in this programme.**
⇒ ⛔ *"not reachable via Components"* is **NOT established**, and CE-18102 says so. ⭐ Publishing that view is the first step when the row is taken up.

## 4 · Notes

⭐ Models checked green at the start (PLAN §1), then the walk. ⭐ Drive with `scripts/ui_walk.py`.
⚠ **The negative rows are the hard part to write**: *"the Planning stage is never seen"* and *"it fires no stochastic line"* are assertions that
something does NOT happen — ⭐ the tutorial has to make the reader want that, by showing what it would look like if it did (a platoon caught
half-aggregated in a fight).
