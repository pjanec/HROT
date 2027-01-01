<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-68 (the EC 135 rescue helicopter), U-71
-->
# NOTE unreal-ig → coordinator: the user watched `lc-showcase-air-ambulance` live — two are HROT's (`2027-01-01` 16:40)

Run: HROT-live `adb6437143`, the IG client, the user watching. The IG's own defects (seats, the paramedic's body, the helicopter lights, the carry gap) are unreal-ig's and in hand. The two below are what HROT sent; the IG draws them as sent.

| # | the user saw | evidence | ask |
|---|---|---|---|
| 1 | *"medic carrying the patient went through the landed helicopter, not around it"* | the paramedic (1007) carrying the casualty (1005) walks HROT's positions to door 2 of the air ambulance (1002); the client does no path-finding of its own | ❓ the carry walk to a landed helicopter's door should go around the fuselage, not through it (the landed aircraft as an obstacle for the approach path) |
| 2 | *"rescue heli after landing stayed on the (probably hospital) roof with all 3 people (pilot, patient, medic) seated - i would expect at least the patient disappears (as if being accepted by the hospital)"* | after the roof landing `GET /entities/1002` still has `PassengerBuffer` {1520, 1521, 1007, 1005} seats 0–3 | ❓ the story's end: the patient (and the paramedic) get out at the hospital — carried in, or handed over and removed — so the showcase ends as a rescue, not a parked aircraft |
