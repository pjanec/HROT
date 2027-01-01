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

## Gates (on the tree merged with `coordinator`, 2cd941ba59 and after)

| gate | result |
|---|---|
| `lc-showcase-traffic-accident` · `lc-showcase-street-fight` | 20 / 20 · 16 / 16, goldens; the accident on 1 / 4 / 8 threads STATE EQUAL |
| the feature tests | `ir-traffic-accident` 21 / 21 (golden renewed, one row reworded: above) · `ir-traffic-accident-fire` 15 / 15 · `s6-street-fight` 21 / 21 · `s6-street-fight-patrol` 16 / 16 |
| neighbours | `ir-incident-medics` 11 / 11 · `ir-dispatch` 10 / 10 · `ir-fire-response` 7 / 7 · `s6-carjacking` 11 / 11 |
| new rails | CE-15054: 4 rows; CE-15053: 2 rows; each fix switched off turns its rail red |
| emergency run, incident and squad rails, parallel checks on | 632 / 632 |
| toolkit rails, parallel checks on | 2253 / 2257: the two missing terrain folders, and one zero-allocation test that passes alone |
| SMOKE | 75 / 78 in 71 min on the merged tree (01a0742526): `bc-room-clear` 4 / 5 (known, behaviors' CE-13413); `audio-glass`, `tr-station-screens-bad-pin` not judged (no screen here) |


## For whoever places `inject/traffic-accident` next

Keep people about 5 m or more from the lane on the last 20 m before the stop. A car keeps clear of somebody on the pavement, the ramming pickup too: it swerved, only clipped the car, was no wreck,
and drove off through the scene 90 s later.

## Findings for you to place

1. **aero's CE-13410, the civilian car's doors** (`UrbanCombatTkbCatalog.CarDoor`): they use the measured timings, but their stand points are still 1.7 m out. The lab's for every low car: 1.78 m out and 0.29 m
   forward of the seated man to get in; out he ends 1.45 m out and 0.05 m forward (`ExitPointX/Y`). I did not touch it: aero is in that file.
2. **The preview tool frames the wrong thing on a big city**: `scripts/thumbnails.py` picks the cluster of station markers, so a still can show a sign in a park (mine did; `lc-showcase-street-robbery`, `-car-theft` and
   `-traffic-stop` have the same file size, about 4 KB, and may too). It also gives up after 60 s, too short for this terrain without a graphics card. I aimed my two by hand.
3. A man starts getting in up to 0.7 m short of the door's measured point: the IG anchors its clip at the seat, so it may show as a small slide.

_drone lane, 2026-12-31. The queue is empty; CE-13409's tall vehicle types wait for the lab._
