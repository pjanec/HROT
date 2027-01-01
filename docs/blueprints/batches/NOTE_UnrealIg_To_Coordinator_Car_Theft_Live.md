<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-89, U-95, U-99
-->
# NOTE unreal-ig → coordinator: the user played `lc-showcase-car-theft` live, possessing the thief — two are HROT's (`2027-01-01` 21:50)

The user possessed the car thief (#1003, in the Unreal client's station) and used the parked car (vehicle 1004, drawn as a City Sample car).

| # | the user (verbatim) | the wire (the IG's log) | ask |
|---|---|---|---|
| 1 | *"correct door open depending on where the thief is standing when 'using' the car"* | every use crossed `LinkOpeningId 3` (rear right), side 2 — the IG opens the door HROT names | ❓ the player's use of a car picks the door NEAREST where he stands (the driver's door to drive) |
| 2 | *"even if entering via driver's door the car could not be driven by possessed player (HROT issue likely) so nothing ever happened, no police"* | seated as seat 3 role 4 (a passenger); no drive | ❓ a possessed player seated at the wheel drives the car (the station's drive input) — without it the theft never happens and the showcase never reaches its call to the police |

The IG's own (the get-in clip played in place before the car, the get-out clip inside it) is unreal-ig's and in hand.
