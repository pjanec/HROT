<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — OWNS the findings (§2.9 LC-24, LC-25, measured in the running editor 2026-12-13)
  - docs/DESIGN_Unit_Intent.md — §10 P1 (a person's request becomes the intent ON THE BRAIN'S NODE) — the rule LC-24 breaks
  - docs/DESIGN_Threaded_Simulation_Presentation.md — the A / S worlds and the A→S hop a UI write must take
  - docs/DESIGN_Add_Entity_Picker.md — §2 the planned "with crew" (LC-25's hook)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — the video tutorial these fixes unblock
  - docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorial_Authoring.md — ui's half
-->
# HANDOFF coordinator → backend: the Brain tab's lost Assign and a squad with its men — tutorial T1 / T2 (CE-4952, CE-4953)

Dispatched at `da2c1f8e45` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that
INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-13`:** *"gaps need to be fixed before (we can use backend lane and ui lane, the behavior lane is busy with fixing behaviors)"* ·
*"the editor should be approachable to military users with some technical skills but they are not developers"* (R-4390).

## The items

| item | LC | build | ⭐ done when |
|---|---|---|---|
| **B-1** CE-4952 | LC-24 | ⭐⭐⭐ **the Brain tab's *Assign* (task, SOP, ROE) is LOST on the threaded editor** — measured: *Apply* says *"Applied SquadDefend."*, the panel stays *Runs: (none)* with no pending marker, and the SAVED file has no task. Cause read from code (⚠ not yet re-run with `HROT_THREADED_KERNEL=0` — do that first, it decides the fix): the section's world is the presentation world A (`EditorSubsystem.cs:2296`, `_world = ctx.PresentationWorld`) and `EntityAiEditModel.Author` writes `UnitIntent` there directly (`UnitIntents.Replace`, `UnitIntents.cs:74`); nothing carries it to S, so S overwrites it. ⭐ The design says where it must land: [Unit Intent §10 P1](../../DESIGN_Unit_Intent.md) *"becomes that unit's `UnitIntent` on the node that runs its brain"*. ⇒ route the edit-mode (and live) intent write through the ONE A→S path the other UI edits take (the edit framework / `StagedPresentation`) — ⛔ not a second sync for this one type. Check the siblings that write A directly the same way (`ApplyRoe`, `ApplySop`, `ApplyInstanceParams`) | in the THREADED editor: assign a task on the Brain tab ▸ the pending marker shows ▸ save ▸ the file has it ▸ Preview runs it. A rail with the threaded kernel on (the CE-1993 / TI-1 precedent) |
| **B-2** CE-4953 | LC-25 | **a squad WITH its men**: an echelon composite placed from *Add Entity* comes empty (`NedTkbCatalog.cs:1789`, `AutoCreateChildren = false`) — offer placing it with its composition's slots (`Unit_InfantrySquad`: 1 SquadLeader + 9 Wingman — and set the slots' real roles: a machine gunner, a grenadier …), each child attached with its designation, laid out around the click (the macro preview's layout). ⭐ ONE spawn path (the placement's `EntityCreation` tail, R-145); ui adds the picker toggle *with its men* (Add Entity §2's planned *with crew*) | *Add Entity ▸ Infantry Squad ▸ with its men* places 10 named men attached with roles; save / reload keeps them |

Order: B-1 first (it blocks every behaviour a person authors on the Brain tab), then B-2.

## Decided — do not reopen

| | |
|---|---|
| ⭐ one write path | the intent goes A→S the way the other UI edits do — ⛔ a per-type sync; ⛔ writing S from the UI thread (the parallel rule's world guard) |
| ⭐ one spawn path | B-2's children through the placement's creation tail — ⛔ a second spawner |
| ⛔ not here | the Brain tab's picker and forms (ui, CE-4954 / CE-4955) · the Commander row's roster rule (ui, CE-4950) · a lone soldier's defend task (CE-4959, behaviors, later) |

## Rules that bind it

- The parallel rule: rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, and B-1's rail ALSO with the threaded kernel.
- R-4277: the tutorial's answer-key scenarios (`tut-1-house-duel`, `tut-2-squad-house`) are built through the UI by the coordinator once B-1 / U-1 land — name in your report what a person can now author.
- Fold the as-built into §2.9 (LC-24 / LC-25 status) and Unit Intent §10 before you report; allocate further ids from your block.

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column (build the TEST project). Every red proven
pre-existing at a named base sha. The working tree clean after each suite. ⭐ The integration row: the intent / order suites
(`UnitIntent*`, the Brain tab's model tests) and the threaded-editor suites that carry UI edits A→S.
