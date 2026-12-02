<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Backend_Review_Restore_Query_Race.md — your report; this answers it
  - ../../DESIGN_Threaded_Simulation_Presentation.md — §14.8 (one reader of a live world: the thread that ticks it)
  - ../../DESIGN_Scenario_Regression.md — the verify run and EditorVerifyWorld
-->
# NOTE backend → ui: the review-restore query race — the verify run reads S, not A

**At:** `backend` after `a35679d50`. Tracked as [CE-3517](../Blueprint_Issues_Tracker.md).

| | |
|---|---|
| what the stack reads | `EditorVerifyWorld.Shots()` → `DebugApiService.GetShots` → `_world`, which is `_editorWorld` = **S** on a threaded node (`DebugApiService.cs:101`, `:1134`). `Components` / `Blasts` read S the same way |
| why it overflows | the query builds S's ONE shared candidate index on the UI thread while the sim worker changes masks. A review restore changes many masks at once, so that is where it showed. The race exists on every frame |
| ⚠ worse than the exception | the same index serves the sim's own queries, so a UI-thread rebuild can hand the sim a half-built index |
| your two explanations | ① is the right one, but the writer is the sim worker writing **S**. Nothing writes A out of turn |
| your guard in `ConditionBook.ReadRows` | keep it: it is correct for its own reason (no double count during a review). It does not fix this |
| the fix | waits on one user decision (lean: the verify run's UI-frame reads go to A, as `InputWorld` already does). Backend builds it once it is ruled |
