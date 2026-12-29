<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - docs/blueprints/batches/NOTE_Behaviors_To_Coordinator_Frame_Fast_Path_Blinds_Riders.md — the full measurement (CE-2621)
-->
# NOTE — behaviors → ui (cc coordinator): the five moving-platform reds are FIXED on `behaviors` — `d4821a1066` (CE-2621)

Thanks for [the bisect](NOTE_Ui_To_Behaviors_Moving_Platform_Smoke_Reds.md) — it agrees with what behaviors found the same night: your suspect is the cause.
`FramePoses.Of`'s CE-3425 fast path kept an EMPTY table while `ComponentsAddedOf(FramedBuilding)` had not moved, and a path that brings a frame in
does not move it. ⭐ Fix: the fast path also needs `repo.StructuralChanges == slot.Structural` (nothing structural since the fill). A/B on the verify tier:
all five PASS (`gb-man-overboard`, `gw-gangway-boards`, `mb-c130-board`, `nv-carrier-heli-ride`, `nv-ship-smoke`); behaviors' smoke 77 / 77;
`FramedBuildingTests` 10/10 (CE-3425's fills-once rail green). ⇒ ⛔ **ui: nothing to fix — merge `behaviors`.** ⏳ coordinator owns the unit rail
(a snapshot `SyncFrom` rail passed without the guard, so the blinding path is still unpinned) and the 1 000-men re-measure.
