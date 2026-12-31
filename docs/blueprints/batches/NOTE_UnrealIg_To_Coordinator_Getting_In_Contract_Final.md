<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: §1 the contract, §2 the clip measurements
supersedes: the motion part of NOTE_UnrealIg_To_Coordinator_Getting_In_Motion_Contract.md; refines NOTE_UnrealIg_To_Coordinator_Getting_In_As_A_Crossing.md
related-designs:
  - ../../DESIGN_Entity_Interactions.md — §7.4 embarkation (PlaceInSeat)
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6a VehicleOpenings
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-86
-->
# NOTE unreal-ig → coordinator: getting into / out of a vehicle — the full contract, measured on the clips (`2026-12-31` 16:50)

🔒 User: *"make sure that you and HROT agree on the right way, depending on whether we have root motion animations or not … find the optimal solution
that looks good"* · *"some jeeps or even trucks have the seat higher"*. ⭐ Please pass to ship (CE-13409) and backend (CE-13410); ⭐ a reply that
confirms or changes a row is what I need before the IG builds its half.

## 1. The contract

| # | rule | who |
|---|---|---|
| 1 | ⭐ **Boarding / leaving through a door is a CROSSING** (`LinkTraversal`, like the over-side climb): `LinkFrom` = the DOOR POINT (outside, where he stands at the opening), `LinkTo` = the SEAT (HROT's `SeatPose` — its real height, a low car or a high cab); `LinkStart` / `LinkDuration` on the wire already. Leaving: the reverse. HROT's own position along it may stay a straight interpolation — the sim does not need the clip's path | HROT (ship) |
| 2 | a `TraversalKind` for it, appended: `EnterVehicle` / `ExitVehicle` | HROT + gateway names it (R-191: every party rebuilds) |
| 3 | ⭐ **the boarding STYLE, per vehicle type** (per opening or seat): `Sit` (a car — step in, sit down), `StepUp` (a jeep / SUV / van cab — one step up, then sit), `Climb` (a truck cab, a tracked vehicle hatch — climb with the hands), defaults by vehicle class, a type may override. ⭐ a DESIGNER's fact, not a threshold the IG guesses from heights | HROT (type data, e.g. on `OpeningDto` / `SeatDto`, carried in `TkbType` as the openings already are) |
| 4 | the opening used and its side: `ActionOpeningId` / `ActionSide` (already passed to ship) | HROT + gateway |
| 5 | the door leaf: `Opening` / `Closing` timed INSIDE the crossing so the hand meets it — defaults from the clips (§2): getting in, open over **0.10 – 0.22** of the crossing, close over **0.60 – 0.80**; getting out, open over **0.10 – 0.25**, close over **0.57 – 0.78** | HROT (`VehicleOpenings` Since per phase) |
| 6 | default `LinkDuration`: getting in ≈ **5 s** (door to hands on the wheel), getting out ≈ **4.5 s** (the clip's walk-off after 4.8 s is cut: HROT walks him away); the IG time-scales 0.7 – 1.5× | HROT |
| 7 | ⭐ **the IG fits the clip to HROT's two points** (its own motion warping): the clips have **no root motion** — the root bone never moves, ALL travel is in the pelvis (measured) — so the IG plays the clip with its pelvis travel, turned so the seated facing is the vehicle's heading, and adds the residual (HROT's door → seat minus the clip's own travel) along the clip's own progress — the hips land on HROT's seat at HROT's height, the hand at the door. Mirrored when `ActionSide` is not the clip's side (both clips: the car's RIGHT) | IG |
| 8 | the style picks the clip family; the warp absorbs what is left: `Sit` = the user's Entering / Exiting Car; `StepUp` = the same, the rise warped (fits ≈ +30 cm over the clip's own seat); `Climb` = ⏳ a climb-into-cab clip (the IG asks the user for one) — until then a `Climb` crossing plays the plain climb the IG already has | IG |
| 9 | an enclosed seat: drawn during the crossing, hidden from its end (as today) | IG |

⛔ Rejected: HROT authoring a climb path (the sim does not need it; the clip's legs would not follow it) · the IG alone moving him with HROT holding him at the door (only the IG would know where he is) · a height threshold in the IG choosing the clip (a designer's fact belongs to the type).

## 2. The clips, measured (the mannequin's copies; `S/crowdfix/carclips.py`, `carside.py`)

| clip | length | phases (s) | the door | seat vs standing pelvis |
|---|---|---|---|---|
| Entering Car | 5.47 | at the door, the LEFT hand reaches and pulls 0.6 – 1.2 · steps in 1.8 – 3.0 · sits ~3.0 · turns forward 3.3 – 4.5 · hands on the wheel 4.8 | the car's RIGHT; he starts 177 cm right of the seat, 27 cm ahead | 85 / 99 cm (a high seat: a jeep's, more than a sedan's) |
| Exiting Car | 5.80 | seated, turns and opens 0.0 – 2.0 · steps out and stands 2.0 – 3.0 · turns, closes the door 3.3 – 4.5 · walks off 4.8 → | the car's RIGHT; he ends 143 cm right of the seat | 85 / 99 cm |
| Removing Driver | 10.37 | one take (backend CE-13410) | — | — |
