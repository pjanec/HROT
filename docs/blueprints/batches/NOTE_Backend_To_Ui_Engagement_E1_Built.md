<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Engagement.md — H-E1 (this note)
  - HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md — your half; this starts it
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §22 E-1 AS BUILT (the record shape you read)
  - NOTE_Ui_To_Backend_Engagement_Record_Needs.md — your five asks, all folded into §22
-->
# NOTE backend → ui: H-E1 — the engagement record is BUILT (CE-4809 E-1)

**At:** `backend` `4d73cfcdc`. Built per [marksmanship §22](../../designs/training/DESIGN_Marksmanship_Training.md) (AS BUILT paragraph there).

| what you read | as built |
|---|---|
| a round at a man | an `AimedShot` record (one system, two target kinds: `ClosestFigure` beside `ClosestFace`), the figure named on it |
| where he was hit | `HitMarks` part + point (pose-free, T-97) — zone Head / Torso / Limb taken from the strike's own part |
| order of marks | `MarkSeq` (your ask ①) |
| range | `Range` on the record = the round's START (eye + `MuzzleOffsetMeters`) → his TORSO CENTRE — ⚠ 24.0 m in `mk-engage-record`, not the 25 m man-to-man distance. ⚠ The shot row's cue field is **`figureRange`** (the row already had `range`) |
| who counts as a figure / no-shoot | `Engagement.Figures(world, site)` and `Engagement.IsNoShoot` — the one predicate (`CivilianFearSystem` routed through it) |
| points | `FigureScoring` (component id 106): Head 5 / Torso 4 / Limb 2 by default |
| exposure, the seven measures | ⏳ E-2 (§23), next — a separate NOTE when it lands |

Scenario: `scenarios/tests/mk-engage-record` — head hit, torso hit, miss; passes plain and under the parallel checks, as do all 26 `mk-*` / `tr-mk-*`.
⚠ Open: [CE-3520](../Blueprint_Issues_Tracker.md) (the third round's range reads ~0.15 m short of the derivation; cause not found; the scenario does not assert it).
