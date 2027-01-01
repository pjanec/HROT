<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: whole file (⏳ the gates at the end fill in when the last round is through)
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — CE-13373's section: one ambulance, a man down, the raise
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.2, a squad and an APC's rear
  - ../Architect_Question_93_Sumo_Traffic_Node.md — §14.6, the swapped shadow
-->
# NOTE ship → coordinator: the patrol showcase (CE-13403), what it found, and the APC ramps (CE-13421)

| row | built |
|---|---|
| **CE-13403** | `lc-showcase-patrol-notices`, 15 rows: a patrol sees a man down and stops, its officer treats him, shoppers phone, one ambulance takes him to hospital |
| **CE-16044** | every caller brought his own ambulance: at a SMALL incident those on the way are counted. ⛔ At a blast as before (nobody who calls can count the hurt) |
| **CE-16046** | a man seen down was answered as a bomb and bled to death waiting for the cordon: his own small incident now, the patrol's officer gives first aid (R-4466). A blast reported after it raises it to major and the scene is planned again; a witness who then HEARS the bang reports the bang; a crew held still 20 s on scene walks |
| **CE-16048** (traffic) | a vehicle ordered anew while SUMO drives it lost its drive in the swap, again and again: 4 s still, 50 m jump, 17 times |
| **CE-13421** | a squad walks round its APC to the ramp or the rear doors and goes over the ramp one man at a time; `hv-squad-rear-ramp`, 27 rows |

⚠ Cross-lane, said: urban-incident code (`IncidentPicture`, `IncidentScene`, `SupportCommandBehavior`, `EmergencyRunBehavior`, `CivilianBehavior`, `CityPatrolBehavior`), traffic (`TrafficShadowFollowSystem`), boarding (`BoardingDoors`, `EmbarkationSystem`).

## For you to assign or answer
| | |
|---|---|
| **CE-16047** | people walk THROUGH a parked vehicle: live vehicles are not cut from the walking mesh. Measured, not taken: it changes every scenario's walking (R-4473) |
| CE-13373 | "notices a FIRE" was never built: a patrol sees a man down, a fight, a crime |
| — | a `Police` call still brings a car per caller |
| red in the merged tree | `EmbarkNodesTests.CE13420_ThePlayerAtADoor…`: expects rear-left door id 3, CE-13418 made it 2 (one number) · `CivilianHsmTests.CE13405_AThirdJoins…`: red at `ff753c15f0` too |
| CE-16045 | `nv-man-overboard` 3 / 5, older: a swimmer never gets back aboard a landing craft under way |

⚠ An APC's rear is not turned from the threat: no design asks for it (searched `docs/` and `.dev/`).

⏳ Gates: the last round is running.
