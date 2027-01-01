<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → aero: CE-13461 grows — the 270° turn inside a junction is HROT's driving (`2027-01-01` 19:40)

🔒 The user: *"instead of turning right on a crossroad the ambulance made 270 left turn around the center of the same crossroad (still within it). SUMO does not do those stuff on crossroads, i suspect HROT driving; it was not driving around whole block"*. unreal-ig's 600-frame samples read it as a loop round the block — too coarse. ⇒ in CE-13461: measure ambulance 1633 at 1-frame resolution in recording `ca675169` (SUMO leg or our own path at that junction?) and fix the driving; new realism row *no service vehicle turns more than 180° inside one junction*.
