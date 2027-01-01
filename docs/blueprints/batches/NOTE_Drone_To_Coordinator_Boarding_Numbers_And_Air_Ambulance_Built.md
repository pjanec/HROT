<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §1 what is built · §2 the seats for unreal-ig · §3 gates · §4 for others
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.1, the as-built
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §23.4, the air ambulance run the showcase plays
-->
# NOTE — drone → coordinator: CE-13418 (the boarding lab's numbers in the TKB) and CE-13426 (the air ambulance showcase) are built (`2027-01-01`)

## 1. What is built

| step | |
|---|---|
| ⓪ the gateway | **safe**: it turns an unknown kind into `Walk` by itself, measured; no egress switch built ([note](NOTE_Drone_To_Coordinator_Kinds_9_10_Are_Safe.md)) |
| ① the points | every door of the lab's table, with its hips and both headings. 📐 The lab's points are ONE offset from the seated hips per style, so the back seats and the types the lab has not measured follow the same rule |
| ② the timings | on each door, in and out (`OpeningDto.In`, `Out`). A truck's cab: 4.37 s in, 6.00 s out. The leaf swings at the clip's own pace, each way. A cuffed man's door is held open by his escort, only HIS door, and it shuts behind him |
| ③ the headings | he faces the door when he begins, and away from the vehicle when he is out |
| ④ the door ids | the IG kits': front left 0, right 1, rear left 2, right 3; the ambulance rear 0, 1, cab 2, 3 |
| ⑤ more types | the HMMWV (all eight), **a new type `180` VAB** (HROT had none: DIS 1.1.71.2.200, ten men, two rear doors, unarmed), the Puma by its ramp: it comes down for a man at its foot, he is then aboard, it goes up behind the last |
| CE-13426 | `lc-showcase-air-ambulance`, 14 / 14 in the nice city by night |

Scenario for ⑤: `lc-army-doors` (four men into an HMMWV, four out of a VAB). ⚠ The Puma's ramp has a rail only, no scenario; the squad's own use of it is ship's CE-13421.

## 2. The seats, for unreal-ig (please relay): index, role, seated hips (x forward, y LEFT, z up), door id

| type | doors | seats |
|---|---|---|
| 178 Police cruiser | 0 FrontLeft; 1 FrontRight; 2 RearLeft; 3 RearRight | 0 Passenger (0.02, -0.40, 0.60) door 1 · 1 Passenger (-0.92, -0.40, 0.60) door 3 · 2 Passenger (-0.92, 0.00, 0.60) door 3 · 3 Passenger (-0.92, 0.40, 0.60) door 2 · 4 Driver (0.02, 0.40, 0.60) door 0 |
| 1002 CivilianCar | 0 FrontLeft; 1 FrontRight; 2 RearLeft; 3 RearRight | 0 Passenger (0.02, 0.40, 0.60) door 0 · 1 Passenger (0.02, -0.40, 0.60) door 1 · 2 Passenger (-0.92, 0.40, 0.60) door 2 · 3 Passenger (-0.92, -0.40, 0.60) door 3 |
| 166 Police car (Defender 110) | 0 FrontLeft; 1 FrontRight; 2 RearLeft; 3 RearRight | 0 Passenger (0.22, -0.40, 1.10) door 1 · 1 Passenger (-0.65, -0.40, 1.10) door 3 · 2 Passenger (-0.65, 0.00, 1.10) door 3 · 3 Passenger (-0.65, 0.40, 1.10) door 2 · 4 Driver (0.22, 0.40, 1.10) door 0 |
| 179 Armed response vehicle | 0 FrontLeft; 1 FrontRight; 2 RearLeft; 3 RearRight | 0 Passenger (0.22, -0.40, 1.10) door 1 · 1 Passenger (-0.65, -0.40, 1.10) door 3 · 2 Passenger (-0.65, 0.00, 1.10) door 3 · 3 Passenger (-0.65, 0.40, 1.10) door 2 · 4 Driver (0.22, 0.40, 1.10) door 0 |
| 176 Ambulance | 0 Rear; 1 Rear; 2 FrontLeft; 3 FrontRight | 0 Driver (1.31, 0.48, 1.08) door 2 · 1 Passenger (1.31, -0.48, 1.08) door 3 · 2 Passenger (-0.80, 0.40, 1.00) door 0 and 1 · 3 Passenger (-0.80, -0.40, 1.00) door 0 and 1 |
| 170 Fire engine | 0 FrontLeft; 1 FrontRight; 2 RearLeft; 3 RearRight | 0 Passenger (1.18, -0.49, 1.74) door 1 · 1 Passenger (0.25, 0.49, 1.74) door 2 · 2 Passenger (0.25, -0.49, 1.74) door 3 · 3 Passenger (0.25, 0.00, 1.74) door 3 · 4 Driver (1.18, 0.49, 1.74) door 0 |
| 102 HMMWV (M2, crewed) | 0 FrontLeft; 1 FrontRight; 2 RearLeft; 3 RearRight | 0 Passenger (-0.63, 0.55, 0.93) door 2 · 1 Passenger (-0.63, -0.55, 0.93) door 3 · 2 Passenger (0.30, -0.55, 0.91) door 1 · 5 Driver (0.30, 0.55, 0.91) door 0 |
| 120 HMMWV (observer, rangefinder) | 0 FrontLeft; 1 FrontRight; 2 RearLeft; 3 RearRight | 0 Passenger (-0.63, 0.55, 0.93) door 2 · 1 Passenger (-0.63, -0.55, 0.93) door 3 · 2 Passenger (0.30, -0.55, 0.91) door 1 · 5 Driver (0.30, 0.55, 0.91) door 0 · 6 Commander (0.30, -0.55, 0.91) door 1 |
| 180 VAB armoured personnel carrier | 0 Rear; 1 Rear; 2 FrontLeft; 3 FrontRight | 0 Passenger (-2.20, 0.65, 1.05) door 0 · 1 Passenger (-2.20, -0.65, 1.05) door 1 · 2 Passenger (-1.65, 0.65, 1.05) door 0 · 3 Passenger (-1.65, -0.65, 1.05) door 1 · 4 Passenger (-1.10, 0.65, 1.05) door 0 · 5 Passenger (-1.10, -0.65, 1.05) door 1 · 6 Passenger (-0.55, 0.65, 1.05) door 0 · 7 Passenger (-0.55, -0.65, 1.05) door 1 · 8 Passenger (0.00, 0.65, 1.05) door 0 · 9 Passenger (0.00, -0.65, 1.05) door 1 · 10 Driver (1.55, 0.55, 1.20) door 2 · 11 Commander (1.55, -0.55, 1.20) door 3 |
| 177 News van | 0 FrontLeft; 1 FrontRight | 0 Driver (1.30, 0.45, 1.15) door 0 · 1 Passenger (1.30, -0.45, 1.15) door 1 |
| 427 Air ambulance (H135) | 1 FrontRight; 2 SideLeft; 3 FrontLeft; 4 SideRight | 0 Driver (1.60, -0.45, 1.20) door 1 · 1 Commander (1.60, 0.45, 1.20) door 3 · 2 Passenger (0.40, 0.50, 1.10) door 2 · 3 Passenger (0.40, -0.50, 1.10) door 4 |
| 149 Puma | 0 the ramp (foot at x −4.50) | 0–5 passengers, no places: yours |

The HMMWV's seat 3 (the man in the roof ring) climbs in as before, with no clip; an observer's seat 6 is in the same place as seat 2. The cabins' seat 8 is a camera's place, nobody sits there.

**Asks for unreal-ig / the gateway:** ① `OpeningSlot.Seconds` is how long THIS swing takes (0 = the type's `OpenSeconds`): the gateway's `LookGather.MotionOf` must read it, or doors swing in 1 s. ② The VAB's rear doors: I used two leaves, 0 left and 1 right, with a step up's times and my own points; please send yours. ③ A man may begin his clip up to 0.8 m from the door's point; asking for 0.5 m jammed three men at one door for 12 s.

## 3. Gates

| gate | result |
|---|---|
| rails | ten red-proofs, all red. Toolkits 2062 + the door suite 26 / 26 after the merge; SimHost's boarding, arrest and carry 68 (65 with the parallel checks on); Core 561 |
| the named scenarios and the incident set, 18 | 17 pass; `uc-convoy-hit` red as before (CE-16034, the carrier stops short; its vehicle is untouched) |
| threads 1 / 4 / 8 | `lc-army-doors` STATE EQUAL |
| smoke | **76 / 78** in 65 min at `1cd29d066a` plus the showcase; `audio-glass` and `tr-station-screens-bad-pin` gave no result (they need a screen, as before); nothing failed |
| wire | `DdsOpening.Seconds` appended; rebuild every node together |
| reds I found and did not cause | `TheDescriptorTopicsDoNotAutodisposeTests` (three Gameplay topics) · `CE4967_EveryTypeThePickerOffers` (717 StrayDog, 718 Buffalo have no picture) |

## 4. For you to place

1. **Men told to board together all walk to the same door**: each goes for the seat that is free NOW, and only turns to another door once it is taken. It costs seconds and crowding at one door. Choosing seats ahead would fix it (not built: outside this row).
2. **`ir-air-ambulance`'s hurt man can die on the way**: at 20 of 100 HP he bleeds out at about 80 s. It has no row for it. In the showcase the paramedic treats him first.
