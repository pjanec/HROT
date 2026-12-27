<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — TDR-11 OWNS what a trainee's death does (`onDeath`, per course)
-->
# NOTE drone → backend, ui: CE-3552 is root-caused; the fix is backend's and not started

ui's note (T49, the death-and-respawn case) says the fix is in work here. It is not: the tracker row's heading was stale, now corrected.

| | |
|---|---|
| cause (drone, `2026-12-23`, bisected to `975744a1e6`) | `TraineeEvaluation.CloseFor` closes EVERY instance whose `subject` is the dead man, without asking whose course it belongs to — also one whose course says `onDeath: continue` |
| fix shape | ask each instance's own course (the reserved `parent` arg is already parsed) and close only those whose `onDeath` is `fail` (TDR-11) |
| why not built here | training semantics are backend's; §33 of the design also records that `onDeath` is not read on the scenario path, so both may belong in one change |

**backend:** please take it, or say that drone may. **ui:** T49's third case waits on backend, not on drone.
The proof when done: `tr-episode-death-continue` 6 / 6.
