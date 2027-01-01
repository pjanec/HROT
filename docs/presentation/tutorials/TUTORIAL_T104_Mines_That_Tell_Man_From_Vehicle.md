<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 the answer key and the final takes · §1 what it teaches
stale-below: §3 (the takes as first walked, 2026-12) — superseded by §0
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R94 (this row, CE-13280)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — batch 11 row 2 (dispatched at `c3f1a9ee94`)
  - docs/presentation/tutorials/TUTORIAL_T103_Slopes_And_Steep_Ground.md — the other "the ground decides" row of this batch
-->
# T104 — Mines that tell man from vehicle  *(batch 11 row 2, CE-13280)*

## 0 · The answer key and the final takes — walked `2027-01-01`, through the UI only

`scenarios/tutorials/tut-104-mines-that-tell-man-from-vehicle` on `test-town`: ⭐ **PASS 7 / 7**, golden recorded (`2027-01-01`): the man over eighty-one mines unhurt; the tank struck, its drill, not across

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 104.1 | 🖥 | *Map Graphics… ▸* **Minefield**, four corners, **Enter** | Eighty-one mines. |
| 104.2 | 🖥 | Details ▸ **Minefield ▸ Type** *AT (anti-tank)*, **Spacing** 4 | What they are for is a choice. |
| 104.3 | 🖥 | **InfantrySoldier** and **M1 Abrams** side by side west of it; each **Move** to the far side | One order. Two of them. |
| 104.4 | 🎬 | Preview: the man walks across; the tank sets one off, backs out on its own tracks and stands | A man is not heavy enough. |

**Weak spots — shown, not hidden:** a field is born *Mixed*, which hurts the man too: that is the field's own rule, not a fault.

**Editor gaps found:** ⭐ [CE-18139](../../blueprints/Blueprint_Issues_Tracker.md): the Minefield form could not be read or driven from outside — fixed.

## 1 · ⭐ What it teaches — **a mine CHOOSES, and what each side KNOWS is separate**

| | |
|---|---|
| ⭐⭐⭐ **the mine discriminates, and the model proves it BOTH ways** | `mf-at-vs-vehicle` (3 entities): *the Walker gets across* · **the Walker is never hurt** · *a mine goes off* · *the Tank is hurt* · *the Tank reacts `MineStrike`* ⇒ ⭐ an anti-tank mine is not "a mine that happens to miss men" — **the man crossing unharmed is asserted** |
| ⭐⭐⭐ **knowledge is PER SIDE, and it survives save and load** | `mf-knowledge-survives` (6): *after the load **Friend** knows Field E in full* · *Friend holds its one lane* · ⛔ ***Hostile* never knows Field E in full** · *never holds a lane* · *never knows a cell mined* ⇒ ⭐⭐ **three negative rows on the enemy** — without them, a save that leaked the field to everyone would pass |
| ⭐⭐ **and a unit acts on what it knows** | `mf-no-way-round` / `mf-way-round`: a squad **halts short** of a known field, or a route **skirts** it ⇒ ⭐ the pair is the point: the same knowledge produces a stop or a detour depending on whether a way exists |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*Minefield.*|.*MineStrike.*|.*MineKnowledge.*","label":"Class"}` → **50**. The shape that matters:
**`EntityMinefield`** and **`EntityMinefieldKnowledge`** are *separate* replicated descriptors (`SimDescriptors.cs:250-267`, `:292-313`), each with
its **own egress/ingress translator pair** (`EntityMinefieldEgressTranslator`, `…KnowledgeEgressTranslator`, …), plus `DdsMinefieldLane`.
⇒ ⭐⭐⭐ **the FIELD and the KNOWLEDGE OF IT are different things on the wire** — ⭐ that is exactly why `mf-knowledge-survives` can assert *"Friend
knows, Hostile never does"*, and it is the tutorial's deepest point: **a minefield is not a property of the ground, it is a fact plus who holds it.**
⚠ `label:"Class"` hides structs, fields and rules — the per-mine *fuze* rule that tells man from vehicle is **not** established by this query.

### ⚠ Models — **3 of 4** *(`20261227-174803`; re-run after merging behaviors + backend: identical)*

| | |
|---|---|
| ✅ `mf-at-vs-vehicle` **6/6** · ✅ `mf-way-round` **4/4** · ✅ **`mf-knowledge-survives` 15/15** | the discrimination, the detour, and the per-side knowledge across a load |
| ⛔ `mf-no-way-round` **8 pass / 2 fail** | every SAFETY row passes *(halts short, never enters, no mine, nobody hurt)* — ⛔ but **`MinefieldAhead` is never raised** and it is **not still halted at the end** |

⇒ ⭐⭐ **The outcome is right and the mechanism is not visible.** ⛔ With `MinefieldAhead` red the tutorial can show the squad stops, **but not that
it stops BECAUSE it knows** — which is §1's third row. ⇒ that lesson is ⏳ until behaviors answers
(`NOTE_Tutorial_To_Behaviors_T104_Minefield_Halt.md`).

## 3 · Takes — ⭐ **walked `2026-12-27`**

⭐ Answer key: **`scenarios/tutorials/tut-104-mines-that-tell-man-from-vehicle`** on **`test-town`** *(the models' own terrain)*.

| # | | the take | what the editor answered |
|---|---|---|---|
| 104.1 | ⭐⭐ | **Draw the field** — `Add Entity` ▸ `Map Graphics...` ▸ **`Minefield`**, a click per corner, then **`Return`** | **`Minefield 1`** (TKB **8830**) — ⭐ the same drawn-shape gesture as T103's ditch and T107's route |
| 104.2 | ✅ | **Put a man and a tank on the same approach** | `InfantrySoldier` (2002) and `M1 Abrams` (100) — ⭐ the pair the lesson turns on |
| 104.3 | ✅ | **Order BOTH to the same point beyond the field** | each saved as `MoveToLocation { target: [140, 105, 0] }` ⇒ ⭐⭐ **one order, two fates** — that is the whole tutorial in one gesture |
| 104.4 | ⭐⭐⭐ | **Read what the field actually holds** | `Minefield { **Type: "Mixed"**, AntiHandling, **LaneCount**, SpacingM: 10, OrientationDeg, Seed, **KnownAtStartSides: 0**, LaneAx/Ay/Bx/By[8] }` |

### ⭐⭐⭐ Take 104.4 answers §3's two open questions — **both yes**

| the question I left open when designing | the answer |
|---|---|
| *"a minefield is placed how?"* | ⭐ **a drawn map graphic**, like every other area |
| *"can a SIDE's knowledge be authored, or is it only earned in play?"* | ⭐⭐⭐ **authored — `KnownAtStartSides`** ⇒ this is what lets `mf-knowledge-survives` assert *"Friend knows Field E, Hostile never does"*: **the asymmetry is a FIELD, set before the run** |
| *(and the fuze rule the graph could not reach)* | ⭐⭐ **`Type: "Mixed"`** — ⛔ my INVENTORY said a `label:"Class"` query could not establish it; ⭐ the saved component did |

### ⭐⭐⭐ The answer key is a regression test — **and writing it found the lesson's real obstacle** *(`2026-12-28`)*

⭐ `checks.json`, **1/1**: *C1 the man crosses the Mixed field* (8.5 s).

⛔⛔ **I first wrote a second row — *"the man is never hurt"* — and it FAILED at 18.75 s.** ⚠ My instinct was that the mine had misfired.
📐 **It had not: the field I drew is `Type: "Mixed"`** *(take 104.4)*, and a mixed field carries **anti-personnel** mines too ⇒ ⭐ **hurting him is
CORRECT.**

⇒ ⭐⭐⭐ **The tutorial's own lesson needs an ANTI-TANK field, and the picker's default is Mixed.** ⛔ The `Type` can only be changed where the
**Minefield form** is — and that form **publishes no view model** *(**CE-18105**)*, so a walk can neither read nor set it.
⇒ 🔒 **CE-18105 is not just a harness inconvenience: it is what stops this row teaching its own lesson from the UI.** ⭐ Until then
`mf-at-vs-vehicle` — whose field is authored in the file — owns the *"never hurt"* half, and the key claims only the crossing.

### ⛔ What the walk could NOT do — **and it is not the minefield's fault** *(CE-18105)*

⛔ The **Minefield form cannot be read or asserted**: with the field selected (`GET /selection` → `primary: 1002`) and `chosenViewId` = `details.minefield`,
the panel still answers `selectionCount: 0`, `fields: []`.
⚠⚠ **My first reading was *"the Minefield form is empty"* — WRONG, and it would have sent someone hunting a minefield bug.** 📐 Counting the siblings
corrected it: **9 of 23 detail views publish a view model; 14 do not**, and `MinefieldDetailsView` is one of the fourteen. ⭐ The form is real and designed
*(CE-4624, with its own SVG mockup)*. ⇒ **CE-18105**, filed at that scope, and `ui` owns the files.

⭐ Models checked at the start (PLAN §1), then the walk with `scripts/ui_walk.py`.
⚠ **The authoring question to answer in the walk:** a minefield is placed how — an entity from the picker, a map graphic, or a zone? ⭐ And **can a
side's knowledge be authored**, or is it only earned in play? ⇒ the second is the one the models make interesting.
