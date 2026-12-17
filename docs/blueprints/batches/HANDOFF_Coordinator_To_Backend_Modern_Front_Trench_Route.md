<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the item below
stale-below: nothing
related-designs:
  - docs/designs/modern-front/PLAN_Modern_Front.md — §9 this dispatch (R-4406)
  - docs/DESIGN_Terrain_Height.md — §10 (your B-1 / B-2: slope speed, the navmesh layers) — the route cost lives beside it
  - docs/designs/modern-front/DESIGN_Fighting_Position.md — your B-3: which ditches are trenches
  - HANDOFF_Coordinator_To_Behaviors_Modern_Front_Trenches.md — the behaviour half (CE-13015, CE-13017)
-->
# HANDOFF coordinator → backend — the modern front: a route keeps to the trench (CE-13016)

**Dispatched at `ff4da04047` + the commit that adds this file** (coordinator). Scope is frozen there; later documents are FYI only. **Merge first:** `coordinator`.

🔒 User, `2026-12-17` (R-4406): *"shouldn't we consider the ditches the same? How can a soldier enter the ditch during the attack? How can it get out of
it later?"* — filed as four items; this one is yours.

| item | ⭐ lean (your design decides, step 1 with UML in `DESIGN_Terrain_Height` §10 or its own section) | done when |
|---|---|---|
| **CE-13016 — a man's route ignores a trench that would cover him.** A man ordered from one end of a zig-zag trench to the other takes the straight line through the open between its bays — the route cost knows slope and obstacles, not cover | ⭐ one rule in the route planner: for INFANTRY, a trench floor (your B-3's trench ditches) costs less than open ground when an enemy is known near the route — so the cheaper path is the covered one; ⛔ no second planner, no brain-side terrain read (R-4405). ⚠ "when an enemy is known near" must come from what the planner is told (the unit's contacts passed with the request, or a danger area), never from the brain reading the world. Your call: always cheaper (simplest, measurable) vs only under threat | `front-trench-move` rows (1)–(2) (row 3 is behaviors' CE-13017) |

⚠ Regression: the navigation and convoy scenarios (`scenarios/demos/navigation-and-terrain/`, `convoy/`) and `front-slope-walk`; R-3130 for timings.
⚠ Report per the gate contract (rule 8); ids from your block.
