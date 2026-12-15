<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Map_Interaction.md — move / multi-select (P5, GroupTransform): what a drag on a unit is meant to do
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — §2.11, the tutorial walks
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — T2, rebuilt with the enemy squad round the corner (R-4395)
-->
# HANDOFF coordinator → ui: moving and deleting a placed squad (tutorial T2 rebuild, walk 5)

Dispatched at `72356b751b` on `coordinator`. ⭐ Your scope is FROZEN at that sha; later documents are FYI only. R-4393 holds: fill the gaps
in place, no reorganising. Walk-4 (CE-4974) stays queued ahead of this; this is the next batch.

**Context.** Rebuilding T2 (R-4395: *"the goal is to make tutorials, not regression tests"*) meant moving the placed enemy squad 180 m
round a corner, in the 2-D map, editor at `40082d3754`. A person would get stuck on each of the steps below.

| item | P | measured | ⭐ done when |
|---|---|---|---|
| **V-1** CE-4977 | P1 for T2 | **A placed squad cannot be moved by dragging it.** Press-and-drag on the squad's own symbol (Squad 2, selected) draws the yellow drag line (`EntityDragGizmo`). On release the squad is back at the centroid of its men: the squad's position is derived from the members, and the group is only the selection (the squad alone). Dragging ONE man moves him, and the squad's position follows. The only way that worked was a Shift band-select round the men, then a drag of a member. That band also took **four street lamps** (1247 / 1250 / 1318 / 1321, unnamed terrain-side entities) that had to be Ctrl-clicked out. | Dragging a squad's symbol moves the squad WITH its men, as one undo step (`GroupTransform` over the unit and its members — the [Map Interaction](../../UX/DESIGN_Map_Interaction.md) P5 shape). A band select takes units, not lamps or other scenery (or the design says why scenery is selectable). Rail: drag a squad 50 m ⇒ every member moves by the same offset; Ctrl+Z puts them all back |
| **V-2** CE-4976 | P2 | **Deleting a squad leaves its men behind, without asking.** ORBAT right-click ▸ *Delete* on *Infantry Squad 2* removed the squad and left its 9 men as loose soldiers in the ORBAT. Ctrl+Z restored the squad and its plan. No design record found (searched `docs/` for squad delete / members / orphan). | *Delete* on a squad asks *"Delete the squad and its 9 men / Only the squad (the men stay)"*, defaulting to both. One undo step either way |
| **V-3** CE-4978 | P3 (the agent's input, CE-4960) | **The injected `drag` moves on the frame after the press**, so the map's pick never sees the button down over the unit and nothing is grabbed. A press held about 0.8 s before slow moves works (`buttonDown` → `move`s → `buttonUp`). Separately, after one injected drag plus a context menu, the map ignored hover and the wheel until a middle click. | `drag` takes `holdFrames` (default enough for the map's pick, measured) before the first move, and leaves no button held. Rail: an injected `drag` on a unit moves it |

Gates: the gate report contract (CLAUDE.md rule 8). Run the map's own drag / selection suites first (T-1:
`EntityDragGizmoTests`, the P5 `GroupTransform` rails, `MapGestureBindings`). Also run
`scripts/scenario-regression.sh tut-1-house-duel tut-2-squad-house`.

**Ids:** CE-4976, CE-4977, CE-4978. Allocate any new row from ui's block.
