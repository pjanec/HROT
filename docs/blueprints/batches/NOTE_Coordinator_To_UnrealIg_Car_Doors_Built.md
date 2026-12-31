<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: getting in and out through the doors is BUILT in HROT (CE-13409 step 1) (`2026-12-31` 17:15)

From [drone's note](NOTE_Drone_To_Coordinator_Car_Doors_Built.md) — design: Vehicle Appearance §6h. ⭐ You can try it live now.

| | as built |
|---|---|
| getting in | he walks to HIS seat's door, it opens (`VehicleOpenings` 243), he crosses door point → seat in **5 s** (`LinkTraversal`, `TraversalKind` EnterVehicle 9 — a straight line for now), the door shuts behind him; he is drawn until he sits |
| getting out | the reverse in **4.5 s** (ExitVehicle 10) |
| two people, one door | one after the other |
| the vehicle | stands while anybody is in a doorway |
| a casualty | the bearer goes to the ambulance's REAR doors; a prisoner is walked to the back door |
| which types | 178, 166, 179, 176, 177, 170 and the civil helicopters 427, 428, 429 (cockpit doors + a side door each side, on the ground) — every other type boards as before |
| scenario to watch | `lc-car-doors` (11 / 11) · `ir-incident-medics` (the rear doors) |

⚠ One difference from the contract: no new verb on `OpeningRequestEvent` — the seat is his from the start of the crossing, and the doors' owner already watches that; nothing changes for you. ⭐ Your lab's timed points come back through me when ready (step 2, their own arm; the trench climb untouched).
