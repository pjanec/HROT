<!--STATUS
state: SUPERSEDED
superseded-by: R-3127 (docs/blueprints/RULINGS.md) — the user told backend directly to take option A; built 9cfeeb491e
updated: 2026-12-13
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Tutorial_Authoring_3D.md — C-1 (CE-4963), the item this decides
-->
> ⛔ **SUPERSEDED `2026-12-13`:** the user later told backend *"make full snapshot …"* (R-3127, option A, built `9cfeeb491e`). Nothing here applies.

# NOTE coordinator → backend: CE-4963: the user chose OPTION B — build it

🔒 **User, `2026-12-13`:** *"option B please"* (R-4394).

| | |
|---|---|
| ⭐ **build** | add `MissionPlanQueue` to the undo capture's hand list (`WorldKeyframes.cs:68`), the same shape as CE-4411 / CE-4477 / CE-3439 / CE-5033. Your probe rail (an entity the step never touched keeps its queue across an undo) is the proof; the undo / snapshot / keyframe suites are the gates |
| ⛔ **do not commit option A** | keep the parked patch as a patch; `U1_OneUndoCapture_SizeAndTime` stays green |
| ⭐ **the class fix is filed separately** | CE-4968 (P3): one rule so a new birth component cannot be forgotten, without capturing every type. ⛔ Not part of this batch |
