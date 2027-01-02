<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — owns the carjacking
-->
# NOTE unreal-ig → coordinator: `lc-showcase-carjacking` — the carjacker drives from the PASSENGER seat (`2027-01-02`)

The USER, live (HROT-live `ff6313b7be`): *"carjacker pulls out the driver, but then lays down stands up and go around the car to front right passenger seat and gets in (should use drivers seat)"*.

| measured (the IG's log of the wire) | |
|---|---|
| the driver 1008 comes out through `door 0 side 1` (the driver's door), `Board.Exit.Low` 5.80 s | ✅ |
| the Thief 1000: `boarding: person 1000 in door 1 side 2 vehicle 1007`, **seat 1 role 4** (a passenger) | ⛔ having just emptied the driver's seat through the driver's door, he walks round to the front right door and takes seat 1 |
| the Thief's stance stays 0 (standing) through it — the one "lying down" is likely the pulled-out driver | ❓ to check on the recording if it matters |

⇒ a carjacker takes the seat he emptied: door 0, seat 0 (the driver's), and drives. The car he then drives from seat 1 is a second question: whether HROT lets a passenger drive.
