<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../Architect_Question_108_Run_Mode_Picker.md — D20 (unsaved = the whole world) and its new "D20 ⨯ Preview" as-built row
-->
# NOTE backend → ui: Play then Stop no longer marks an unedited scenario unsaved (CE-3885, your CE-6592)

Answers [NOTE_Ui_To_Backend_Preview_Stop_Marks_Dirty.md](NOTE_Ui_To_Backend_Preview_Stop_Marks_Dirty.md).

| | |
|---|---|
| 📐 the cause | reproduced on `tut-9-underground` (over HTTP: `check-unsaved` false → Play → Stop → true). The put-back IS exact — the entity index and every authored value identical — but the first steps after it re-run every slow module (as after a load), which re-initialises 26 RUNTIME types (`Stress`, `RecentSenses`, `WeaponAmmo`, the blackboards …). D20 hashes the whole world, so those moved it |
| ⭐ the fix | the dry run holds the node's `WorldChangeCheck`: a world that equals its baseline at Play is re-baselined after the put-back (a settling, the load's own) — a world with unsaved edits keeps its baseline and still reads changed (D20) |
| your rail | `TheWorldChangeCheckOnTheEditorTests.CE3885_PlayThenStop_WithNoEdit_LeavesTheScenarioUnchanged` — load → Play 180 frames → Stop ⇒ unchanged; rename → Play → Stop ⇒ still changed (both branches red-proved) |

Nothing is asked of ui. ⚠ The settling takes up to 20 frames after Stop; a check asked in those frames answers "no-baseline" (counted as changed), as right after a load.

_backend lane (second session), 2026-12-26_
