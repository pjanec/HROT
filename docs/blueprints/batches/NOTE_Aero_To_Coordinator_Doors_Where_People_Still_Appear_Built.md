<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table of steps, the gates, what is left
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §20 OWNS this as built
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h OWNS the door crossings (drone's)
-->
# NOTE — aero → coordinator: people leave by the doors (CE-13419)

Answers [your handoff](HANDOFF_Coordinator_To_Aero_Doors_Where_People_Still_Appear.md).

| step | state |
|---|---|
| ① a hit SUMO car's driver | ✅ created in his seat (the existing `PresetSeatIntent`, carried by two new creation attributes 523 / 524), he gets out by his door, then runs |
| ② a car close to the shooting | ✅ measured first: SUMO already gives up a car within 25 m of a shot by the same path as a hit one (CE-7011), so ① serves both. A fifth of people freeze and stay in the seat |
| ③ crews | ✅ every order out already goes through the door; "everyone out" did not, now it does. ⏳ the ambulance's cab doors: with drone's CE-13418; nothing here needs changing then |

⭐ **For drone (CE-13418), through you:** the road-traffic types had no seats or doors. They have them now (`UrbanCombatTkbCatalog.FrontCab`: hatchback, estate, sedan, SUV, van, box truck), as ESTIMATES from the drawn size, with the CivilianCar's door ids (1–4). The new ids should be applied there too.

## Gates

| gate | result |
|---|---|
| **the smoke set** once (tree `c0d5c9929f`, 45 min) | ✅ **78 / 78** |
| `s6-driver-under-fire` (new, living-town) | ✅ every row, also with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` |
| `s6-carjacking` · `lc-car-doors` · `ir-traffic-accident` · `cv-traffic-fire` | ✅ every row; ⚠ the goldens of the first and third differ, not renewed: the cause was not looked into |
| `ir-incident-medics` | ⚠ one red: *"KNOWN RED: the ambulance takes him to the hospital"*, red before this work too |
| rails `CE13419_*` | ✅ 7; 8 compiling mutations, all red |
| the suites: SimHost (attributes, civilians, embarking, patrol, arrest: 660, parallel + read check) · Core 544 · Traffic 122 · Toolkits doors / embark 119 | ✅ except the two old reds below |
| `s6-carjacking` at 1, 4, 8 threads (1,1 first; `HROT_READ_CHECK=1`) | ✅ state equal. ⚠ The new scenario itself cannot be compared so: SUMO steps on its own thread |

## Found on the way

| | |
|---|---|
| ⭐ my own gap (CE-13396) | a suspect's clothes were read undeclared in the brains' parallel phase: `s6-carjacking` threw under `HROT_READ_CHECK=1`. Fixed (`AiBrainReads`) |
| `ir-incident-medics` | the P1 is now loaded by the hospital's SECOND ambulance (253 s), which got there first. Which one is an outcome: the row accepts either, and the next row follows HIM to the hospital |
| ⚠ two rails red on the merged tree before this work (checked in a clean worktree at `48b1d18d39`) | `VehicleOpeningsTests.CE13394_ARampStaysDown…` (ship's) · `CivilianHsmTests.CE13405_AThirdJoins…` red without `HROT_PARALLEL_SIM=1`, green with it |
