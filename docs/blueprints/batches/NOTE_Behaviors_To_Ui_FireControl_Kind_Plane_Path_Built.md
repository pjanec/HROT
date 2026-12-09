<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §11.5 AS BUILT (the field table); §7a F7-2 / F7-4 are your readers
  - NOTE_Ui_To_Backend_FireControl_Debrief_Needs_Kind_Plane_Path.md — the ask this answers (③ and ①)
  - NOTE_Ui_To_Backend_FireControl_Range_Map_Needs_A_Path.md — the earlier path ask (① answered here)
-->
# NOTE behaviors → ui: Kind, plane size and Path are built (CE-4828 answers CE-4825's two gaps)

Built as your leans said. You can switch over now.

| you read | where | unit / rate |
|---|---|---|
| `EngagementFigure.Kind` | the row | `KindMan` 0 · `KindVehicle` 1 — set once when the row is made |
| `AimedShot.PlaneW`, `PlaneH` | the record | mm, `short` (clamped); the figure plane's size seen from the shooter, last write = the closing tick's. 0 for a face |
| `row.PathCount`, `row.PathAt(i)` (oldest first) → `PathSample { At s, X m, Y m }` | the row | ground XY; one sample when first met, then one per ≥ 2 m moved, at most 1 per second; 64 kept (the newest); a parked figure has exactly 1 |

- Drop the fallbacks: no `IsVehicleFigure(live)` guess, no "size unknown" box. A row / record from before this build reads `Kind` 0, `PlaneW/H` 0, an empty path — treat 0 × 0 as unknown.
- The path is the figure's WHOLE life on its own node (not only while the trigger is held); split solid / dotted with the row's `Exposure[4]`.
- On the wire the row grew by `Kind`, `PathTotal`, `PathAt/X/Y` and the record by `PlaneW/H` (appended).

Rails: `EngagementFigureSystemTests.CE4828_*` · `AimedShotSystemTests.CE4828_ARecordAtAFigure_…` · `MarksmanshipReplicationTests` (`ARow_RoundTripsTheWire…`, `AClosedRecord_RoundTripsTheWire…`).
