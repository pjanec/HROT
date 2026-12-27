<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R83 (this row, CE-13263)
  - docs/DESIGN_Entity_Control.md — ⭐ the owning design: who may drive an entity, and the operator's order
  - docs/UX/DESIGN_Mission_Plan_Editor.md — the plan the order holds
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 1 (dispatched at `f685360120`)
  - docs/DESIGN_Simulated_User_Input.md — the camera recipe, the picker-name traps, the TKB-type rule
-->
# T93 — Orders and commanders  *(batch 10 row 1, CE-13263)*

## 1 · ⭐ What it teaches — **an order is a thing with a TIME and an OWNER**

| | |
|---|---|
| ⭐⭐⭐ **an order given while PAUSED is not lost — it takes effect on the NEXT TICK** | `intent-order-while-paused`: *no task runs before the order* · *it does not move before the order* · **the order runs at the next step** ⇒ ⭐ the tutorial can author with the clock stopped |
| ⭐⭐ **an operator's order OUTRANKS the mission plan, and HOLDS it** | `plan-held-by-order`: the plan waits until Resume — ⇒ ⭐ two authorities over one entity, and the newer one wins without destroying the older |
| ⭐⭐ **a direct attack order is CARRIED THROUGH — it is not replaced by the reflex** | `ia-attack-order-live` row 3: *"the attack is never replaced by the contact reaction (`FightFromCover`)"* ⇒ ⭐⭐ **that is the lesson**: an ordered man under fire keeps his order |
| ⭐ **and it works on a man, a vehicle or a squad alike** | `ia-…` (infantry) · `va-…` (vehicle) |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*OperatorOrder.*|.*DirectOrder.*|.*AttackOrder.*|.*OrderJournal.*","label":"Class"}` → **total 4**:
`AttackOrder` (`Hrot.AI.Behaviors/Orders/OrderDtos.cs`) · `ClassAttackOrders` (`Brains/ClassOrderBehaviors`) · `DroneOperatorOrder` ·
**`OperatorOrderOutcome`** (`FDP/Toolkits/Fdp.Toolkits/Behavior/Components/`).
⚠ **`label:"Class"` hides structs, fields and static rules** *(measured three times on `2026-12-25`)* — so the count is the CLASS set, not the mechanism.
⭐ **Owning designs:** `docs/DESIGN_Entity_Control.md` *(who may drive an entity; the operator's order)* · `docs/UX/DESIGN_Mission_Plan_Editor.md`
*(the plan the order holds)*.

| model | its rows |
|---|---|
| **`intent-order-while-paused`** | no task before the order · it does not move before it · **the order runs at the next step** · it stops within 6 m of (489, 296) |
| **`plan-held-by-order`** | the operator's order holds the mission plan until Resume |
| **`ia-attack-order-live`** | (1) Rifleman 1 fires · (2) Rifleman 2 is down by 120 s · **(3) the attack is never replaced by `FightFromCover`** |
| **`va-attack-order-live`** | the same, for a vehicle |

⭐⭐ **Row (3) is the realism row** (R-3130): a man who was *told* to attack does not silently fall back on his contact reflex. ⇒ the answer key copies it.

## 3 · Takes — ⏳ to be walked

⭐ The standing opening (`DESIGN_Simulated_User_Input.md`): pose the camera and **assert the map menu has items** *(the direct "the click landed
nowhere" signal — ⛔ never arithmetic on `rect2D`, which is `[minX, minY, maxX, maxY]`)*; resolve every type through `GET /tkb/types/{tkbType}`
and confirm the name is in the picker's `listed`.
⭐⭐ **Author with the clock PAUSED** — this tutorial's own first lesson is that an order given while paused lands on the next tick, so the walk
can use it rather than work around it.
