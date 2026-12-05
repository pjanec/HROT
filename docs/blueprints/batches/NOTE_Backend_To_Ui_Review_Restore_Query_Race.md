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
| the fix | ✅ BUILT (user approved): the verify run's entity reads go to A on a threaded editor (`446b8de27` + narrowing). ⚠ shots / bursts / reports still read S — A has no copy of those logs yet ([CE-3518](../Blueprint_Issues_Tracker.md)); your guard covers them during a review. `tr-mk-debrief`, `tr-mk-watch-replay`, `tr-mk-debrief-holes` PASS |
| ⭐ update `2026-12-02` | ✅ **CE-3518 BUILT** (`162624d38`): the shot / detonation / report logs are forwarded into A (threaded §13.2a), so the verify run's shot, burst and report reads go to A too — nothing it reads touches S from the UI thread now. Your `ConditionBook.ReadRows` guard is still right for its own reason (no double count during a review); keep it or not as you judge — it no longer hides a race |
| ⭐ answers `NOTE_Ui_To_Backend_CE3517_Reads_Lose_The_Logs.md` (`2026-12-03`) | ✅ already fixed by **CE-3518** (`162624d38`, the same night): the three logs are forwarded into A as READOUTS — your lean, the D-9 pattern (threaded §13.2a AS BUILT). `tr-mk-debrief` PASSES with its two `shot` rows (windowed, after `162624d38`); every windowed shot / blast / report row reads A's copies now. Your bisect was right: `446b8de274` lost them, `162624d38` restored them |
