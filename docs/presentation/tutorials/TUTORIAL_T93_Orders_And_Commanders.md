<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R83 (this row, CE-13263)
  - docs/DESIGN_Entity_Control.md — ⭐ the owning design: who may drive an entity, and the operator's order
  - docs/UX/DESIGN_Mission_Plan_Editor.md — the plan the order holds
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_10.md — batch 10 row 1 (dispatched at `f685360120`)
  - docs/DESIGN_Simulated_User_Input.md — the camera recipe, the picker-name traps, the TKB-type rule
-->
# T93 — Orders and commanders  *(batch 10 row 1, CE-13263)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-93-orders-and-commanders` on `test-town`: ⭐ **PASS 9 / 9**, golden recorded (`2027-01-01`): the attack order carried out; the operator's order holds the plan, Resume releases it, the plan's own task ends where it should

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 93.1 | 🖥 | **test-town** ▸ Friendly **Rifleman**, Hostile **Rifleman**; the first ▸ **Orders ▸ Attack**, *Target* the second ▸ **Apply**, with the clock stopped | An order given in silence is not lost. |
| 93.2 | 🖥 | Friendly **Pickup (Toyota)** ▸ **Move** along the street ▸ **Apply** | It has a plan of its own. |
| 93.3 | 🎬 | Preview: the rifleman goes for his man; seeing him does not change his order | He keeps his order. |
| 93.4 | 🖥 | while it runs: the pickup ▸ an operator's **Move** to another point | The newest voice wins. |
| 93.5 | 🎬 | the plan waits; the pickup drives to the operator's point | It waits. It is not gone. |
| 93.6 | 🖥 | **Resume** | And it goes on. |

**Weak spots — shown, not hidden:** once he is SHOT AT he fights from cover first, and then goes on with the order: under fire an order pauses by design (`ia-attack-order-live` is red for that today). The operator's two inputs are `do` rows of the key: a person gives them.

**Editor gaps found:** none.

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

### ✅ Models — **4 of 4 pass** *(`20261227-111839`)*

| | |
|---|---|
| `intent-order-while-paused` | ✅ the order runs at the next step |
| `plan-held-by-order` | ✅ **the plan stays held until Resume** · drives north to the order's point (12.5 s) · **goes no further east while held** · Resume releases it (30.25 s) · the plan's task then reaches (489,296) at 75 s |
| `ia-attack-order-live` | ✅ Rifleman 1 fires (0.22 s) · Rifleman 2 down by 95 s · **the attack is never replaced by `FightFromCover`** |
| `va-attack-order-live` | ✅ the Bradley fires (1.6 s) · **never replaced by `VehicleFightFromCover`** |

⭐⭐ **`plan-held-by-order` is the richest of the four** — it asserts the hold *and* the release *and* that the plan's own task still completes
afterwards. ⇒ the order does not cancel the plan, it **suspends** it, and the key says so in those three rows.

## 3 · Takes — ⭐ **walked `2026-12-27`, UI only**

| # | ✓ | what the person does | measured |
|---|---|---|---|
| 93.1 | ✅ | **New scenario** on **`test-town`** | ⭐ a SMALL terrain, per *develop on minimal data* — the models use it too |
| 93.2 | ✅ | **Place the two men** — *Add Entity ▸ Friendly… / Hostile… ▸* `Rifleman` | `Rifleman 1` (1002) and `Rifleman 2` (1003), **both TKB 200, verified against the model** |
| 93.3 | ✅ | **Select the attacker ▸ Details ▸ Orders ▸ `+ Add task` ▸ `Attack`** | the task's own fields appear: **`Target (or position)` · `Position (or target)` · `Search radius` · `Speed` · `Hold back`** |
| 93.4 | ✅ | **Point it at the enemy** — the target chip ▸ *Pick on the map* ▸ click him | ⭐⭐ saved as `Order.Attack` with **`Target: {NetworkId: 1003}`** — the order names the MAN, not a place |
| 93.5 | ⏳ | give the order **while PAUSED** and step once | the model's own first lesson; the walk above authored it stopped, which is the same path |
| 93.6 | ⏳ | an **operator order** over a running plan, then Resume | `plan-held-by-order`'s three rows |

⭐ **Saved as `tut-93-orders-and-commanders`** — `scenarios/tutorials/tut-93-orders-and-commanders/`.

### ⭐ What the walk showed that the models could not

⭐⭐ **The Attack task offers a TARGET *or* a POSITION in one task** (`Target (or position)` / `Position (or target)`) — ⇒ *attack this man* and
*attack that place* are **one order with two ways to say where**, not two orders. ⭐ `Hold back` and `Search radius` sit beside them, so the same
form covers *"go for him"*, *"sweep there"* and *"do not close".*

### ⚠ Two harness mistakes of mine, named so they are not read as defects

⛔ **`POST /scenario/new` SUCCEEDED and I misread it** — the reply carries `created: <name>`, and I tested a key that is not in it, so I issued a
redundant load that collided with the staging (`409 loading: staging the scenario`). ⭐ The editor behaved correctly throughout.
⛔ **`pick_task_unit` already prefixes `task: `** — I passed the full label and got `the form has no field 'task: task: Target (or position)'`.
⭐⭐ **That error names what WAS offered**, which is exactly why `ui_walk.py` is written that way *(`RESUME_Tutorial_Lane.md` §4)* — the miss cost
one run, not an investigation.

## 4 · Notes

⭐ The standing opening (`DESIGN_Simulated_User_Input.md`): pose the camera and **assert the map menu has items** *(the direct "the click landed
nowhere" signal — ⛔ never arithmetic on `rect2D`, which is `[minX, minY, maxX, maxY]`)*; resolve every type through `GET /tkb/types/{tkbType}`
and confirm the name is in the picker's `listed`.
⭐⭐ **Author with the clock PAUSED** — this tutorial's own first lesson is that an order given while paused lands on the next tick, so the walk
can use it rather than work around it.
