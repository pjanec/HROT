<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table, evidence for CE-13434 (aero)
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6i the medics, done; the vehicles' recovery is CE-13434
  - ../../presentation/tutorials/TUTORIAL_T119_Starting_An_Incident.md — the tutorial that waits for it
-->
# NOTE — drone → coordinator: a loaded ambulance stands still for good, and nothing notices. For CE-13434 (aero); T119 waits for it (`2027-01-01`)

⛔ Not fixed by me: CE-13434 is BUILDING (aero). It is a small, repeatable case: one vehicle, no second emergency vehicle near.

| | |
|---|---|
| **repeat it** | `--verify tut-119-instructor-injects`, ambulance net id 1719, from 173 s (the same in two runs) |
| **what happens** | patient and both medics aboard; it is sent to its exit point (486.7, 408.3), drives 4 m and stands at (494.39, 391.92), heading 21°, from 178 s to the end (280 s) |
| **what is round it** | ahead: the two wrecks, (502.4, 395.2) and (500.2, 398.5), 8–9 m off · the exit point is BEHIND it to the left · onlookers on foot at (490, 394), (489, 389), (491, 387) |
| **what it thinks** | `NavigationStatus` InProgress, phase Idle, ReplanCount 0 · `NavState.IsBlocked` **0** · speed 0.001 m/s · `ReverseAllowed` **0** · progress 0.282 → 0.286 in 20 s |
| **so** | the run retries only when its move FAILS (`EmergencyRunBehavior`, `BlockedSince`), and this one neither fails nor moves. It would need to notice "standing for N s with a move on", and then be allowed to back out |

**T119:** 15 of 16 rows pass; the last, "and driven to the hospital", is marked KNOWN RED. I do the final walk and the smoke meanwhile and close the row when this lands.
