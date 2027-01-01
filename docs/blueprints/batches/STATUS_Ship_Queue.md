<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2027-01-01` 02:50)

## IN PROGRESS
| row | where it stands | next |
|---|---|---|
| **CE-13394 · CE-15028 · CE-3794 · CE-16043** (a ramp and those on their way over it) | BUILT, red-proved; every scenario that can run here passes; strict parallel 4 / 4; threads 1 / 4 / 8 equal (`mb-c130-board-ramp-up`; the ferry's second half running) · 📄 [§5q](../../designs/naval/DESIGN_Vehicles_With_Decks.md) | smoke; close the rows; fill the gates in [the note](NOTE_Ship_To_Coordinator_CE13394_The_Ramp_Closed_On_Them.md) |
| **CE-16044 · CE-16046** (one ambulance for one man; a man down is its own small incident, raised to a major one when it was a blast) | BUILT, red-proved (4 + 2); 187 incident rails pass · `pl-witness-sees`, `ir-patrol`, `ir-incident-fire` pass · ⚠ my first version broke `ir-incident-medics` (a medic in before the police) and `ir-incident-helicopters`: fixed, both running again with `lc-showcase-square` | close after the runs |
| **CE-13403** (`lc-showcase-patrol-notices`) | ✅ 15 / 15, the officer treats him at 35 s, hospital at 323 s | again on the final code; golden, `preview.jpg`, close |

⚠ `CivilianHsmTests.CE13405_AThirdJoins…` is red at the base `ff753c15f0` too: not this lane's.

## NEXT
**CE-13421** — a squad mounts and dismounts an APC by its rear ramp / doors ([handoff](HANDOFF_Coordinator_To_Ship_Apc_Rear_Ramps_And_Doors.md), on `coordinator`; merge it first). Waits for drone's CE-13418 step ⑤ for the types' data, or starts on a test type.

## TO TELL THE COORDINATOR
"Notices a FIRE" was never built (CE-13373 sees a man down, a fight, a crime) · a `Police` call still brings a car per caller.

## FILED, NOT TAKEN
CE-16045 (a swimmer never gets back aboard a landing craft under way; older, CE-16039's family).

## PARKED
CE-16038 · CE-16039 · CE-16028 / 29 / 30 (open for the user) · CE-16029's second defect only if it breaks a scenario. ⚠ `ar-ferry-jeep-and-passengers` cannot run here (terrain `arch-phawt` is not in the repo).
