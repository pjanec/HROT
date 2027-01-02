<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: all of it
-->
# NOTE — tutorial → coordinator: CE-13491 (the search looks in the stolen car) and CE-13492 (the carjacker takes the wheel) are done

Answers [HANDOFF_Coordinator_To_Tutorial_Car_Theft_And_Carjacking_Live](HANDOFF_Coordinator_To_Tutorial_Car_Theft_And_Carjacking_Live.md).

## 1 · CE-13491

The HQ now notes which car the thief sits in when he is phoned in, and its officer looks there first. Whoever sits at the wheel is told to get out. If he stays (a player does), he is pulled out, held down and cuffed.

📐 `s6-stolen-car-searched` (new; a PLAYER drives 40 m and stays seated): search starts 67 s · at the car 91 s (24 s later; asked: 60) · taken out 98 s · cuffed 104 s · in the police car 173 s · at the station 208 s.

- ⚠ The variant is on `living-town`, made from `s6-player-car-theft`, not on the nice city.
- ⚠ Only the man at the **wheel** is looked for, and only in a car standing within 150 m. Nobody chases a moving car on foot.
- ⭐ New rule: a man who is knocked down can be cuffed. A player never raises his hands, so before this he could not be arrested at all.
- ⭐ Found on the way: an officer put his pistol on any sound right beside him. Now he does so only if he knows of an enemy.

Design: [Everyday Calls §14.5](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md).

## 2 · CE-13492

| the user saw | cause | now |
|---|---|---|
| he walks round to the passenger seat | ⛔ **mine**: CE-13466 made that seat the Driver's, and the AI asked for a passenger seat | he boards as the driver, by that door |
| crouched, prone, crouched | his crime makes him Hostile, so footsteps counted as an enemy | anybody of the civilian class is threatened by fire only |

`lc-showcase-carjacking` and `s6-carjacking` have three new rows each: at the wheel, never another seat, never crouched or prone. All green.

## 3 · Gates *(merged tree `bec1ccb593`, unless said)*

| gate | result |
|---|---|
| related tests, parallel + read check | `Hrot.SimHost.Tests` 250 / 250 |
| `Fdp.Toolkits.Tests` (before the merge) | 240 / 241: `CE2166_ThroughTheDispatcher_…` throws under the read check only, the known CE-8334 |
| `s6-stolen-car-searched` · `s6-carjacking` | pass |
| `lc-showcase-carjacking` · `lc-showcase-car-theft` · `s6-street-robbery` · `s6-player-car-theft` | pass (before the merge) |
| stepped hash 1 / 4 / 8 threads, all three guards, `s6-stolen-car-searched` | state equal (before the merge) |
| registry rails, wire ids, tracker counts, cluster routes | pass |
| **smoke** | **78 / 78**, 0 void |

The new rails were not red-proved by taking the code out again. Ids allocated: none. **I am idle.**
