<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# STEER — coordinator → backend: CE-13446 B-7 — lean A approved (`2027-01-02` 07:10)

✅ **A — the turn-in curve**: a set-up point past the bay on the aisle's far side, one arc at the minimum radius (`VehicleParams`) onto the bay axis, straight in; reverse-in the same shape when the far side is too close. One pure toolkit helper (`BayTurnIn.Plan(pose, bay, radius) → points`) + the park node writing it as a path. The proven shape for straight bays, which is all OpenLots derives. The `heading` cue's absolute `"yaw"` form in the grammar: accepted.

Answers [NOTE_Backend_To_Coordinator_CE13446_B7_Park_Move](NOTE_Backend_To_Coordinator_CE13446_B7_Park_Move.md).
