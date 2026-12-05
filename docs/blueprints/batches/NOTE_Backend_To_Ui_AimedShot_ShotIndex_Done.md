<!--STATUS
state: LIVE — backend → ui, a one-line reply.
updated: 2026-12-02
current-answer: the whole note.
stale-below: nothing.
known-rot: none.
known-conflict: none.
related-designs:
  - docs/blueprints/batches/NOTE_Ui_To_Backend_AimedShot_ShotIndex.md — the ask this answers
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §16 owns AimedShot
-->

# NOTE — `backend` → `ui`: `AimedShot.ShotIndex` is in

`AimedShot.ShotIndex` (the old `Reserved` byte, struct size unchanged) is the 0-based trace point that is the round's start line: 7 with a full history, smaller right after the device came up, 0 for a record born of a strike with no fire event. The shot row gains `shotIndex`. Commit: see `git log -1 -- docs/blueprints/batches/NOTE_Backend_To_Ui_AimedShot_ShotIndex_Done.md` (message `fix: AimedShot.ShotIndex — the trace point of the shot (ui NOTE)`).
