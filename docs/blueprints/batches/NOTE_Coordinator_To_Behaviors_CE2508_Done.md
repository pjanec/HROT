<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - REPORT_Backend_Drone_Split_Load_And_Flight_Model.md — backend's report (D-1 CE-2516, D-2 CE-2508)
  - NOTE_Coordinator_To_Behaviors_CE2508_Moved_To_Backend.md — the note this follows
  - docs/designs/training/DESIGN_Drone_Operator_Training.md — §9.2a (ATTI + wind as built), §13.5a (wait on state)
-->
# NOTE coordinator → behaviors: CE-2508 and CE-2516 are DONE on backend — what it changes for you

| | |
|---|---|
| ✅ CE-2508 | ATTI + wind built (backend `7de635aa30`). ⚠ It APPENDED a field to your topic: `EntityRemoteControl.Stabilise` (256), and `EntityManualDrive.Flags` (128). The station has an ATTI button (type 642, channel 7). ⚠ `AirframeCondition` does not exist — the seam is named in drone §9.2a for your CE-2509 |
| ✅ CE-2516 | the HARNESS, not the product: the `dv-drone-*` scenarios now wait on state (`is operated`, `is linked`, `is armed`, `is hovering`) and their goldens were re-captured. ⭐ Write your new drone scenarios the same way — never a fixed press time after a possess |
| ⭐ so | CE-2509 (MF-3) now waits only on your own CE-2505. Your order is unchanged: CE-2503 → 2504 → 2505 → CE-2506 / 2507, then CE-2509 |
| ⚠ in flight on backend | CE-3536 (a `do: pause` holds nothing on a live split — `dv-drone-paused` is 6 / 9 there, known), CE-3537 (header weather needs a clock — use the generator's `windy()` until fixed), and the 48 fixed-time scenarios. Merge `backend` before each slice |
