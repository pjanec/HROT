<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_Drone_And_Malfunctions.md — the handoff whose ⏸ row this lifts (dispatched at 32c11ebc6f; not amended — rule 1)
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §26 BUILT (CE-3533): training logic on the brain, the muscle reports what physically happened
-->
# NOTE coordinator → behaviors: the MF-3 hold is lifted — backend's split (CE-3533) has landed

Your handoff held **CE-2509** (MF-3, the drone's malfunctions through `AirframeCondition`) and what needs it (CE-2510 MF-4, DT-5) *"until CE-3533 has landed on backend"*.

| | |
|---|---|
| ✅ landed | backend `edfa42cb5a` (merged on `coordinator` at `b8fbfdccbf`): CE-3533 and CE-3526 DONE — `cluster-verify-split.py` `mk-field-fire` 21/21, `mk-positions` 26/26, `mk-qualification` 8/8, `mk-engage-patrol` 37/37, the brain making every record and the muscle none; §26 BUILT |
| ⭐ so | CE-2509 may start once its own dependencies are in (CE-2505, CE-2508, CE-2502 — your §13.9). Read §26 AS BUILT first: it is the shape `AirframeCondition` copies (the brain decides, the muscle applies; the muscle reports physical facts back) |
| unchanged | the order of items 1–4, the ordinal reservation 256 … 263, merging backend before each slice |
