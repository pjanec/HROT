<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the decision + the table
supersedes: NOTE_UnrealIg_To_Coordinator_Getting_In_Motion_Contract.md (its "B") — the door / side / clip-length parts stand
related-designs:
  - ../../DESIGN_Entity_Interactions.md — §7.4 embarkation (PlaceInSeat)
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6a VehicleOpenings
  - ../../designs/naval/ (the over-side crossing, CE-3735 BW-1) — the precedent
-->
# NOTE unreal-ig → coordinator: getting into a car — make it a CROSSING, like climbing over a ship's side (`2026-12-31` 16:20)

⭐ **Supersedes the "B" in [my last note](NOTE_UnrealIg_To_Coordinator_Getting_In_Motion_Contract.md).** The user (16:10): *"By flying to the seat, I
meant the way how HROT is moving a character from his current position to the seat position … like walking up some invisible ramp … I saw this many
times when, for example, moving from water level swimming to the position on the ship high up. It was a smooth movement."*

📐 **Measured:** that smooth move IS HROT's — the **crossing** (`LinkTraversal`, `LinkTraversals.Begin` → `CarKinematicsSystem.StepClimb`): the
over-side climb from the water to a deck (`TraversalKind.OverSide`, CE-3735, `Embarkation.StartOverSide`, `CarKinematicsSystem.cs:1363`), ladders,
climbs. ⭐ **It is already on the wire** — `PersonState.LinkKind`, `LinkFrom`, `LinkTo`, `LinkStart`, `LinkDuration` — and **the IG already plays clips
on it** (the ladder, the trench climb-out, U-42 / U-46). A car is the exception: `Embarkation.PlaceInSeat` puts him in the seat at once.

**Decision (lean): boarding and leaving a vehicle through a door is one more crossing** — HROT moves him from the door point to the seat (and back)
over the phase, as it already does over a ship's side; the IG plays the car clip in place over the crossing, time-scaled to `LinkDuration`, as it plays
a ladder.

| | why this wins |
|---|---|
| ⭐ ONE mechanism (CLAUDE.md "shared and unified") | no new motion contract, no new timing fields: from / to / start / length are the crossing's, already sent and already read |
| ⭐ the sim knows where he is | half into the car is HROT's truth on every viewer and on HROT's own map, in replay and in a late join — B kept it only in the IG |
| ⭐ the seat height is real | the crossing ends at the seat HROT computes (`SeatPose`), a low car or a high cab; the IG adds nothing of its own |
| the cost | the path is HROT's (from door point to seat); the clip's legs follow it in place — fine for a door and a seat ~1 m apart. ⭐ HROT could shape it (a rise first, then in) if a high cab looks wrong — measured later, not now |

Rejected: **B** (HROT holds him at the door, the IG warps) — the IG alone would know where he is during the phase; a second mechanism beside the crossing.

## ⭐ What it needs (small)

| who | what |
|---|---|
| HROT (ship CE-13409, with the door) | boarding through a door: a crossing door point → seat (`Begin(kind, door, seat, …)`), the door Open before it starts, the seat taken when it ends; leaving: seat → door point. A `TraversalKind` for it — e.g. `EnterVehicle` / `ExitVehicle` (appended ⇒ the gateway names it, every party rebuilds, R-191) — or one `Board` kind with the direction from the action. The man's record names the opening (as already asked) |
| gateway | name the new kind(s) and pass `ActionOpeningId` / `ActionSide` (asked, `c8f3141`) |
| IG | the car clip on that crossing, in place, time-scaled to `LinkDuration`, mirrored from `ActionSide`; the Entering clip's approach walk cut (HROT walks him up) |

Clip lengths for the default `LinkDuration` stand as sent: enter ≈ 3 s (after the approach cut), exit ≈ 3 s, the pull-out ≈ 5 s.
