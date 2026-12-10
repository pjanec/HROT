<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - REPORT_Ui_Director_Stills_And_3D_Map_Findings.md — the batch just closed (CE-4861…4865)
  - docs/DESIGN_Director_Timeline_Editor.md — CE-6518's camera pose
-->
# STEER coordinator → ui: your handoffs are done — next, your own open rows

Written at `98733f21d7` (your stills batch and CE-3561 merged; CE-4861…4865 ticked from your report). ⭐ Nothing else is dispatched to you; these are
rows you filed yourself, in this order:

| # | row | why this order |
|---|---|---|
| 1 | **[CE-6518](../Blueprint_Issues_Tracker.md)** — the camera forward formula has three copies (`CameraPose`, `DirectorTracks`, `FollowCameraDriver`) | ruling 9 (one implementation); small; a rail that the three give one eye |
| 2 | **[CE-6514](../Blueprint_Issues_Tracker.md)** — debrief cards match a record to its target by entity only; the measures by origin network id; `fc-debrief-c6`'s rounds / hits read 0 on the split | a wrong debrief on the split is a visible defect in a finished feature |
| 3 | **[CE-6517](../Blueprint_Issues_Tracker.md)** — `TheTrainingFlowTests` leaks each test's worlds (23 OOM run whole) | the class cannot gate as a whole today |
| 4 | **[CE-6508](../Blueprint_Issues_Tracker.md)** — a windowed scenario with `live: true` never loads | needed only for an instructor-led scenario with UI rows; last |

If one turns out to be someone else's code, say so in a NOTE and go on to the next (R-106).
