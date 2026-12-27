<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R94 (this row, CE-13280)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — batch 11 row 2 (dispatched at `c3f1a9ee94`)
  - docs/presentation/tutorials/TUTORIAL_T103_Slopes_And_Steep_Ground.md — the other "the ground decides" row of this batch
-->
# T104 — Mines that tell man from vehicle  *(batch 11 row 2, CE-13280)*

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

## 3 · Takes — ⏳ to be walked

⭐ Models checked at the start (PLAN §1), then the walk with `scripts/ui_walk.py`.
⚠ **The authoring question to answer in the walk:** a minefield is placed how — an entity from the picker, a map graphic, or a zone? ⭐ And **can a
side's knowledge be authored**, or is it only earned in play? ⇒ the second is the one the models make interesting.
