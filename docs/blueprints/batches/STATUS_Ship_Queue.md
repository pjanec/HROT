<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2026-12-31` 22:10)

## IN PROGRESS — CE-13394 (men jam on a landing craft's bow ramp) · `🟡 BUILDING (ship)`
⭐ **Cause NARROWED, nothing built.** From the recording (R-4475): every trooper who gets off has descended to `z ≈ −0.3`; both stalled men sit at
`z +0.3`, same y, **0.6 m apart — abreast at the lip**. ⇒ the coordinator's lean, evidenced.
⛔ **Ruled out by measurement:** the door path (`no DoorPassage component`) · the deck/ramp opt-in · the replan flag alone · the start height.
⚠ **Not measured:** the MECHANISM (narrow navmesh edge vs two agent radii vs avoidance deadlock). ⭐ Next: the walkable width at `y ≈ 697.5` vs the infantry agent radius.
📄 `NOTE_Ship_To_Coordinator_CE13394_Abreast_At_The_Lip.md` · ruling B WITHDRAWN by the coordinator after my correction.

## ⛔ Two corrections of mine on this row, both pushed
1. *"no production file knows both `DoorState` and `VehicleOpenings`"* — **FALSE** (`FrameDoors.cs` does; three production files do). An absence in a grep is not an absence in the repo.
2. *"the ramp is a door, `DoorPassageSystem` blocks them"* — **FALSE** (the stuck man has no `DoorPassage` component).

## QUEUED
- CE-13403 (ship's showcase) · `HANDOFF_Coordinator_To_Ship_S6_Showcase_Nice_City.md`
- CE-13324 / CE-13325 (EmergencyRun, the way home) — the S4 batch
- CE-16029 second defect (`PositionGeodetic` is all properties) — only if it breaks a scenario

## PARKED
CE-16038 (freeboard gate, hypothesis falsified) · CE-16039 (swim to a seat on a long hull, two fixes reverted) · CE-16028/29/30 (open for the user)
