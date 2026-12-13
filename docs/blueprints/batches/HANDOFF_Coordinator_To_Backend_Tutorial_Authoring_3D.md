<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - docs/UX/DESIGN_Scenario_Lifecycle_Review.md — OWNS the findings (§2.10 LC-36, LC-40)
  - docs/UX/DESIGN_Edit_Mode_Undo.md — undo by world snapshots (LC-36's suspect)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Backend_Tutorial_Authoring.md — the FIRST backend batch (B-1, B-2); this one is its sequel
  - docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorial_Authoring_3D.md — ui's half of the 3-D walk
-->
# HANDOFF coordinator → backend: a component lost after Recover + Undo, and the entity list that fails on it (CE-4963, CE-4966)

Dispatched at `f80692e17f` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that
INVALIDATES an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-13`:** *"prioritize the important stuff like ability to author the scenario at all — cosmetic stuff can wait"* (R-4391).
⭐ Take it after the first batch's B-1 (the Brain tab's lost Assign).

## The items

| item | P | LC | build | ⭐ done when |
|---|---|---|---|---|
| **C-1** CE-4963 | P1 | LC-36 | ⭐⭐ measured: the editor opened `tut-1-house-duel` (`POST /scenario/load/edit`), the person answered **Recover** to *"Recover unsaved changes from 10:07?"*, dragged a soldier onto a squad in the ORBAT and pressed **Ctrl+Z** — afterwards the squad (net id 1003) and Rifleman 1 (1002) had NO `MissionPlanQueue` (they had one at authoring) and `GET /entities` threw *"Entity(7, v1) missing MissionPlanQueue"*. ⇒ find which step drops it (the autosave slice's recovery, or the undo's world-snapshot restore — [Edit Mode Undo](../../UX/DESIGN_Edit_Mode_Undo.md)) and fix it there; a plan, a brain or a save that reads the component must not meet a unit without it | the same steps ⇒ every unit keeps its components; a rail per suspect step |
| **C-2** CE-4966 | P2 | LC-40 | `GET /entities` (and the list readers like it) report a broken entity INSIDE the answer (its id and what is missing) and list the rest — never fail the whole call | the C-1 state ⇒ the list answers, naming entity 7 |

## Rules that bind it

- Threaded editor default (R-4224): reproduce on it; the parallel rule's checks on any rail that runs a phase.
- Fold the as-built into §2.10 and the owning design (Undo / autosave) before you report; further ids from your block.

## Gates (rule 8)

One row per gate: verbatim command · pass / fail / skip · delta vs base · a `--no-build` column. Every red proven pre-existing at a named base sha.
⭐ The integration row: the undo / autosave / scenario-load suites.
