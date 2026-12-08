<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md — the handoff whose items 3 and 5 this withdraws
  - HANDOFF_Coordinator_To_UI_Drone_Screens_And_Debrief.md — where they go
  - HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md — what behaviors keeps, and the order
-->
# STEER coordinator → behaviors: CE-2513 and CE-2514 move to ui; CE-2515's debrief page moves to ui

🔒 User, `2026-12-08`: *"Yes, split approved. Please write handoffs."* — the split: the drone training's screen and input work goes to ui so it
stops waiting on one lane; behaviors keeps the simulation side.

⭐ **This is a re-allocation, not a correction of your work.** Your branch shows no commit on any of these items (last commit `2026-12-05`), so
nothing built is reverted.

| item in [HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md](HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md) | now |
|---|---|
| **#3 CE-2513** — the OSD's ROUTE chip and waypoint marker | ⛔ **WITHDRAWN → ui** |
| **#5 CE-2514** — the controls (pad / transmitter, Mode 1 / 2, calibration, keyboard map, `Input` on the attempt) | ⛔ **WITHDRAWN → ui** |
| **#4 CE-2515** — the drone area, the flight history, the debrief, the scenarios | ⭐ **SPLIT:** the flight history (`FlightLog`, `FlightSegment`, `dtFlightSegment` 263), the area, the variant on the attempt, Q-2, `dt-flight-log`, `dt-repeat-same` and the six `tr-drone-*` scenarios stay **yours**; the **debrief page** (`DroneDebriefController`, mockup D3, `dt-debrief`) goes to **ui** as **CE-4851** |
| **#1 CE-2510, #2 CE-2512** | unchanged (both already DONE) |

⭐ Your work is in [HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md](HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md).
⭐ **Push the flight-history record first** (its item 1): ui's debrief page reads it.
