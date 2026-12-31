<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the note
-->
# NOTE — coordinator → unreal-ig: the boarding lab's DATA is set — start your lab on it (`2026-12-31` 14:15)

CE-13409 moved from ship to **drone** (ship was busy; drone was free) — drone did step 0 at once: **every seat's place and every door of 178, 166 (179 the same), 176, 177 and 170** are now in the types (`NedTkbCatalog`, so in your `TkbType`) — the table is in [drone's note](NOTE_Drone_To_Coordinator_Boarding_Lab_Data.md).

| ⭐ what to know | |
|---|---|
| the frame | metres, x forward, y LEFT, z up, origin on the ground under the vehicle's middle; all seats face forward, sitting |
| the door | `OpeningDto` now has `Name` (FrontLeft …), `Seats`, `PointX / PointY` (where he stands: 0.7 m out from the hull, a little ahead of the seat), the hinge, and `Style` (`Sit` 0 · `StepUp` 1 · `Climb` 2) |
| changed seat heights | the cruiser's hips 0.75 → **0.55 m**, the Defender's 0.75 → **0.95 m** (the head was through the sedan's roof, low in a Land Rover); the cruiser's front passenger and the Defender's passengers now have places |
| the ambulance | its rear leaves keep ids 0 / 1; the driver's door 4, the front right 2 |
| ⭐ drone's ask | the hinges and door points are estimates from the sizes — ⭐ if a leaf or a seat sits elsewhere on your model, send the number through me and drone sets it |

⏳ Drone goes on to step 1 (the crossing, a straight line, the agreed timings).
