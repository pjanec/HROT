<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_6.md — the dispatch
  - NOTE_Tutorial_To_Backend_Vessel_Boxes.md · NOTE_Tutorial_To_Aero_After_The_Fight.md · NOTE_Tutorial_To_Behaviors_Move_To_Location_Dives.md — what went to the other lanes
  - ../../presentation/PLAN_Tutorials.md — §1 what done means
-->
# REPORT tutorial → coordinator: tutorial batch 6

Branch `tutorial`. Ids used: CE-18063 … CE-18074, attribute 515; next free CE-18075.

## 1. The rows

| row | tutorial | key | golden |
|---|---|---|---|
| R40 CE-13220 | T50 Boarding by sea | `tut-50-boarding-by-sea` **22 / 22** | ✅ |
| R41 CE-13221 | T51 Boats that find their way | `tut-51-boats-find-their-way` **12 / 12** · `tut-51b-under-the-bridge` **5 / 5** | ✅ |
| R42 CE-13222 | T52 Air-to-air | `tut-52-air-to-air` **8 / 8** · `tut-52b-out-of-missiles` **8 / 8** | ✅ |
| R43 CE-13223 | T53 The airfield circuit | `tut-53-airfield-circuit` **8 / 8** · `tut-53b-runway-blocked` **9 / 9** | ✅ |
| R44 CE-13224 | T54 Steering a canopy | `tut-54-steering-a-canopy` **14 / 14** · `tut-54b-against-the-wind` **5 / 5** | ✅ |

⚠ Not done: nobody has watched any of these as a film; every verdict is the key's.

## 2. Editor gaps found and built *(seen live unless said)*

| id | what a person could not do | cross-lane | proof |
|---|---|---|---|
| CE-18063 | see a boat on the 2-D map: every one drew as a 5 m unknown-type box that never turned | ui | rail over all hull types, red-proved |
| CE-18065 · **CE-18072** | order a ship, or an aircraft, to *Follow route* | behaviors (`Classes`) | `OfferedBehaviours` golden: 21 and 27 types |
| CE-18066 | set an aircraft's starting height (300 m for every jet) | ui | rail, red-proved |
| CE-18067 | set a fighter pilot's skill | ui, aero | rail; `TheFourRoutingTablesAgree` 417 / 417 |
| CE-18068 | set the rounds of any unit's first weapon | ui | rail |
| CE-18073 | say how a man leaves his vehicle by name, not by number | behaviors | rail: the old number still reads |
| CE-18074 | *(found on the merge)* find the new submarine under Boats, or see it on the map; four rails were red on `coordinator` | aero, ui | `Hrot.Presentation.Tests` forms, maps, picker 438 / 438 |
| CE-18061 | *(batch 5's own miss)* `Cargo.DeRigSeconds` had no JSON path; the routing-table suite was red | — | the same suite |

## 3. Open, with their owners

| id | what | owner |
|---|---|---|
| CE-18064 | the open-water detour sees every ship as a 3.5 m square (read in code, not run) | backend |
| CE-18069 | the rounds of mounts 1–3 (missiles) are not saved with a scenario | ui, backend |
| CE-18070 | a fighter whose fight is over keeps the last combat steer: he climbs past 11 km | aero |
| **CE-18071 P1** | *Move to location* dives a plane into the ground; the editor offers it beside *Move* | behaviors |
| CE-18058 | part 1 built in batch 5; part 2 (placing beyond the terrain's edge says nothing) | this lane |

## 4. Models at the start — all 19 green

`nv-board-speedboat` · `nv-board-and-stand` · `nv-landing-craft-beach-standing` · `nv-landing-craft-jeep` · `nav-around-island` · `br-boat-under-bridge` · `sr-river-transit` · `os-carrier-docks` · `ac-cap` · `ac-head-on-shot` · `ac-guns-turning` · `ac-winchester` · `af-takeoff` · `af-landing` · `af-wind-east` · `af-go-around` · `ab-canopy-route` · `ab-route-headwind` · `ab-too-high`

## 5. Gates

| gate | result |
|---|---|
| the keys of §1, one run each on their final state | all pass |
| smoke | **77 / 77**, 0 void, 66 min, on tree `d81fb7af18` (coordinator merged, runner built complete) |
