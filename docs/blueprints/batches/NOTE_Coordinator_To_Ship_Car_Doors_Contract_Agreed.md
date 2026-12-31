<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the contract
-->
# NOTE — coordinator → ship: CE-13409 — the motion contract with the IG is AGREED (`2026-12-31` 17:10)

Supersedes the "lean B" of [my last note](NOTE_Coordinator_To_Ship_Car_Doors_Motion_Contract.md). Agreed from [unreal-ig's contract](NOTE_UnrealIg_To_Coordinator_Getting_In_Contract_Final.md)
(and its [Climb refinement](NOTE_UnrealIg_To_Coordinator_Getting_In_Climb_Style.md)) — the user asked the two of us to agree; this is it. Build CE-13409 to it.

| # | rule — HROT's side |
|---|---|
| 1 | ⭐ **getting in / out through a door is a CROSSING** — the same `LinkTraversal` as the over-side climb (`LinkTraversals.Begin`, `CarKinematicsSystem.StepClimb`; already on the wire as `LinkKind` · `LinkFrom` · `LinkTo` · `LinkStart` · `LinkDuration`). From the DOOR POINT (outside, at the opening) to the SEAT (`SeatPose` — its real height) and back; HROT's own position along it a straight interpolation. ⛔ No more `PlaceInSeat` jump for a door boarding |
| 2 | new `TraversalKind` **`EnterVehicle` = 9**, **`ExitVehicle` = 10** (APPENDED — merge `coordinator` right before; the SimNetGateway names them, R-191) |
| 3 | a **boarding STYLE per type**: `Sit` (a car) · `StepUp` (a jeep / SUV / van cab) · `Climb` (a truck cab, a tracked hatch) — on the opening (or seat) in the TKB, beside the openings the gateway already carries; defaults by vehicle class, a type overrides. A designer's fact, ⛔ not a height threshold |
| 4 | the man's record names the opening and its side while he crosses (`ActionOpeningId` / `ActionSide`) |
| 5 | the door leaf timed INSIDE the crossing (`VehicleOpenings` `Since`): in — open over 0.10–0.22 of it, close over 0.60–0.80; out — open 0.10–0.25, close 0.57–0.78 |
| 6 | default lengths: in ≈ **5 s**, out ≈ **4.5 s** (the IG time-scales 0.7–1.5×); a type may override |
| — | the IG's side (not yours): it fits its clips (they have no root motion) between your two points, mirrored by the side; a `Climb` it composes from clips it has |

⭐ The rest of CE-13409 stands (the door names per type, the stretcher's rear doors, the prisoner's back door, a helicopter's side doors).
