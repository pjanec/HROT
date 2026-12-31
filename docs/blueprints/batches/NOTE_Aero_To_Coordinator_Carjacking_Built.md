<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the split for the IG, the gate table, "for you"
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §19 OWNS the carjacking (inventory, UML, as built)
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h getting in and out through a door
-->
# NOTE — aero → coordinator: the carjacking (CE-13410)

Answers [your handoff](HANDOFF_Coordinator_To_Aero_Carjacking.md). Design as built: [S6 §19](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md).

A car waits at a junction. A man goes round to the driver's door, pulls the driver out onto the road, gets in and drives off. The driver lies a moment, then runs. Somebody who saw it phones, and a police car comes. A player does the same with the use key at the driver's door.

## The split of *Removing Driver* (10.37 s), for you to agree with unreal-ig

⭐ Nothing new on the wire: no new `TraversalKind`, no new action.

| phase | what HROT sends | length |
|---|---|---|
| 1 the pull | the DRIVER's `ExitVehicle` crossing while he is KNOCKED DOWN (`dtEffectState` 142): that pair says "pulled out", an ordinary exit has no knock-down | 4.5 s |
| 2 he lies | the knock-down goes on after the crossing | 3 s |
| 3 the thief sits in | the THIEF's `EnterVehicle` through the same opening, once the door is free | 5 s |

| question for the IG | aero's lean |
|---|---|
| the clip is one take for two men, with no gap between pulling and sitting in; HROT has about 3 to 6 s between them (the thief steps round the man on the ground) | play the victim's half on 1 and the thief's half in two pieces: his pull during 1 (he stands at the door point), his sitting in on 3 |
| the thief during phase 1: nothing on him says "he is pulling" | he is the man standing at that door; a `CrimeAct` is not on the wire. If the IG needs it, his target can be sent as a strike (`MeleeStrike`, already sent once at the pull: striker, target) |

## Gates

GATES

## For you

| finding | |
|---|---|
| ⭐ **`living-town`: two cars that meet on a road drive into each other head-on** | both are sent down the middle: `roads.json` says `LinesAreCentres` false for what are centre lines of two-lane roads (backend measured it too, S6 §16.4). 📐 My first run: the stolen car at 10 m/s met the police car answering the call at (176, 150); both and all in them were destroyed. It can hit any incident on that terrain. Lean: terrain sets the flag as `demo-city-green` has it, and the living-town scenarios are re-run. Not touched: a wide change |
| ⭐ the civilian car 1002 has doors now | four, with the cruiser's numbers on its own width; seat 0 is the front left. For unreal-ig: my numbers, correct them from the model. ⛔ The other traffic types (sedan, estate, hatchback, SUV) carry nobody and have none |
| `living-town` has no traffic lights | the car waits at the junction's mouth instead |
