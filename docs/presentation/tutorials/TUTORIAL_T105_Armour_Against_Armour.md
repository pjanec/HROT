<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R95 (this row, CE-13281)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — batch 11 row 3 (dispatched at `c3f1a9ee94`)
  - docs/presentation/tutorials/TUTORIAL_T94_The_Platoon_Attack.md — the platoon manoeuvre this row's `hill-attack` is the armour form of
-->
# T105 — Armour against armour  *(batch 11 row 3, CE-13281)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-105-armour-against-armour` on `basic-desert`: ⭐ **PASS 6 / 6**, golden recorded (`2027-01-01`): the kinetic round for the tank, never for the technical

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 105.1 | 🖥 | **basic-desert** ▸ Friendly **M1 Abrams**; Hostile **T-72** and **Technical (HMG)** | A tank, and a pickup with a gun. |
| 105.2 | 🖥 | the M1 ▸ **Attack** the T-72, *then, when done,* **Attack** the technical ▸ **Apply** | Nobody says which round. |
| 105.3 | 🎬 | Preview: the T-72 burns; then the gun changes its round | Steel for steel. |
| 105.4 | 🎬 | the technical is knocked out | Explosive for the rest. |

**Weak spots — shown, not hidden:** the hull-down pair is the model's (`hill-attack`, on a large terrain).

**Editor gaps found:** none.

## 1 · ⭐ What it teaches — **the gun picks its round, and the range picks the fight**

| | |
|---|---|
| ⭐⭐⭐ **the tank chooses ammunition by the TARGET, and the row says so in MILLIMETRES** | `ua-tank-ammo` (5): *the M1 fires a **kinetic** round (**≥ 600 mm**) at the T-72* → *the T-72 is destroyed* · *a **soft-target** round (**< 100 mm**) at the technical* · *and at a rifleman* ⇒ ⭐⭐ **the check is the penetration value, not the behaviour's name** — ⛔ a tank that fired "something" at everything could not pass |
| ⭐⭐ **stand-off is a RANGE decision, proved with a CONTROL** | `ua-ifv-standoff` (5): *the stand-off IFV fires* · *hits an RPG man* · **is never hurt** — ⭐ while *RPG Man C fires at **IFV Close*** ⇒ **the near IFV gets shot at and the far one does not**, which is what makes "stand-off" mean something |
| ⭐ **and a platoon attacks a hill in pairs, hull-down** | `hill-attack` — the armour form of T94's bound |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*AmmoSelect.*|.*Standoff.*|.*HullDown.*|.*AmmoLoadout.*","label":"Class"}` → **8**:
**`AmmoLoadout`** (`FDP/Toolkits/Fdp.Toolkits/Combat/Components/`) · **`HillCrestHullDownManeuver`** (`…/Squad/Maneuvers/`, with its tests) ·
`HullDownAttackIntentDto` · `HullDownAttackMapper` · `HullDownAttackParams` (`Brains/HillAttackDtos`).
⇒ ⭐⭐ **hull-down is a SQUAD MANOEUVRE with an intent, a mapper and params** — the same three-part shape as T94's `PlatoonBound`, ⇒ ⭐ a reader who
has done T94 already knows how to read it.
⛔⛔ **No `AmmoSelect*` class exists** — ⇒ **choosing the round is NOT a named behaviour**; it falls out of `AmmoLoadout` plus the target.
⚠ `label:"Class"` hides structs, fields and rules — the penetration figures the model asserts (600 mm / 100 mm) are **data**, not classes, and this
query does not reach them.

### ⚠ Models — **1 of 3** *(`20261227-180…`, tree level with behaviors)*

| | |
|---|---|
| ✅ **`ua-ifv-standoff` 6/6** | the far IFV never hurt, the CLOSE one shot at — stand-off proved by its control |
| ⚠ `ua-tank-ammo` **6/7** | ⭐ **the discrimination is GREEN** (kinetic at the T-72, soft at the technical, **never kinetic at either soft target**) — ⛔ the one red is *"fires a soft-target round at a rifleman"*: it **never engages him at all** |
| ⚠ `hill-attack` **2/4** | runs `PlatoonHillAttack`, fires at 21.6 s — ⛔ neither enemy tank dies. ⭐ **It RAN on warm Stechovice** (no VOID) |

⇒ ⭐ Both reds are **OUTCOME** rows (R-3130) and neither touches the lesson's core: §1's first two rows are fully carried by what passes —
the millimetre-level discrimination and the stand-off control. ⭐ Noted to behaviors; the *hill-down pairs* lesson is ⏳.

## 3 · Takes — ⭐ **walked `2026-12-27`**

⭐ Answer key: **`scenarios/tutorials/tut-105-armour-against-armour`** on **`basic-desert`** *(the models' own terrain)*.

| # | | the take | what the editor answered |
|---|---|---|---|
| 105.1 | ✅ | **Place one gun and TWO kinds of target** — `M1 Abrams` (100) vs **`T-72`** (103) and **`Technical (HMG)`** (104) | ⭐ the contrast the lesson needs, in three picks |
| 105.2 | ✅ | **Order the attack** — `Attack`, target picked **off the map** | `Order.Attack { Target: { NetworkId: 1003 } }` — ⭐ the same shape T93 taught |
| 105.3 | ⭐ | **Read the Attack form** | `Target (or position) · Position (or target) · Search radius · Speed · Hold back` — ⭐ identical to T93's: **one order, two ways to say where** |
| 105.4 | ⭐⭐⭐ | **Look at what the tank CARRIES** | **`AmmoLoadout { Count: 3, Ammo0: 6006 ×20, Ammo1: 6017 ×10, Ammo2: 6018 ×12, Loaded, SwitchRemaining, ChosenFor }`** |

### ⭐⭐⭐ Take 105.4 is the lesson's machinery, and it is readable

| the three natures | |
|---|---|
| **6006 — `120mm APFSDS`** ×20 | the kinetic round the model demands at **≥ 600 mm** for the T-72 |
| **6017 — `120mm HEAT-MP`** ×10 · **6018 — `tank HE-FRAG`** ×12 | the soft-target rounds, **< 100 mm**, for the technical and the rifleman |

⭐⭐ **And `ChosenFor` holds an ENTITY GUID** ⇒ the loaded round is recorded *as chosen for a particular target* — ⛔ not a global weapon mode.
⇒ **that is "the gun picks its round" made concrete**, and it is why `ua-tank-ammo` can assert *never a kinetic round at the technical*: the choice is
per target and visible in the save.

⚠ **Consistent with the INVENTORY's caveat:** §2 said *"no `AmmoSelect*` class exists ⇒ choosing the round is NOT a named behaviour"* — ⭐ the walk
shows where it lives instead: **data on the unit** (`AmmoLoadout`), not a behaviour to author.

⏳ **Not walked:** the hull-down pair (`hill-attack`'s manoeuvre) — ⭐ its models are the evidence, and its two reds sit with behaviors.

⚠⚠ **A caveat known BEFORE the run** *(worth stating because it cost a session on T94)*: `scenarios/tests/hill-attack` was **retired by user decision**
(*"Retire."*, `3df408dd0`), so `hill-attack` now resolves only to **`scenarios/showcases/stechovice/hill-attack`** — **9 entities on Stechovice**,
the heavy terrain whose obstacle bake trips the 30 s stall guard (**CE-18101**). ⭐ The terrain is warm in this container, so the run may land;
⛔ if it comes back VOID, that is CE-18101 and **not** a verdict on the model.
