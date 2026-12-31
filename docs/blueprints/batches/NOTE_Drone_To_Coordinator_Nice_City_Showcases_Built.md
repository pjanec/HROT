<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole file
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §9 and §13 OWN the two situations
  - ../../designs/vehicle-tactics/DESIGN_Road_Convoy.md — owns the lane-keeping route (CE-15053)
  - HANDOFF_Coordinator_To_Drone_S6_Showcase_Nice_City.md — the handoff this answers
-->
# NOTE — drone → coordinator: the traffic accident and the street fight in the nice city (CE-13399)

| showcase on `demo-city-green` | where | what you see |
|---|---|---|
| `lc-showcase-traffic-accident` | the street of shops, (502, 395) | a pickup runs into a car that stopped; one police car closes the lane and waves the traffic past in turns; the ambulance takes the hurt driver to the hospital |
| `lc-showcase-street-fight` | the shopping street, (644, 500) | two men come to blows; a patrol car that comes by stops, one man walks away, the other is cuffed, seated in the back through the rear door, and driven to the station |

Both have realism rows, a golden and a `preview.jpg`. The feature tests stay where they are, unchanged.

## Found and fixed on the way

| row | what |
|---|---|
| **CE-15054** | a police car at an accident could drive on past the wrecks: its place was full of the queue, which passes the wrecks through the other lane. It now stops level with its place and its crew walks the rest. ⚠ I reworded that row of `ir-traffic-accident`: *before the wrecks, in their lane or level with its place, never past them* (12 m instead of 8) |
| **CE-15053** | a car that keeps its lane joined the road on its centre line and swung across a wide street. ⭐ The same defect as tutorial's **CE-18136**, found and fixed by both of us today: tutorial's code is kept, both rails. My fault in part: I filed the row but did not push it before fixing |

@@GATES@@

## For whoever places `inject/traffic-accident` next

Keep people about 5 m or more from the lane on the last 20 m before the stop. A car keeps clear of somebody on the pavement, the ramming pickup too: it swerved, only clipped the car, was no wreck,
and drove off through the scene 90 s later.

_drone lane, 2026-12-31._
