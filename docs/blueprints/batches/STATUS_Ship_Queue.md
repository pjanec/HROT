<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2027-01-01` 00:38)

## IN PROGRESS
| row | where it stands | next |
|---|---|---|
| **CE-13394 · CE-15028 · CE-3794 · CE-16043** (a ramp and those on their way over it) | BUILT, red-proved; every scenario that can run here passes; strict parallel 4 / 4; threads 1 / 4 / 8 equal (`mb-c130-board-ramp-up`; the ferry's second half running) · 📄 [§5q](../../designs/naval/DESIGN_Vehicles_With_Decks.md) | smoke; close the rows; fill the gates in [the note](NOTE_Ship_To_Coordinator_CE13394_The_Ramp_Closed_On_Them.md) |
| **CE-16044 · CE-16046** (one ambulance for one man; a man down is its own small incident) | BUILT, rails pass; found by the showcase | red-proofs; `pl-witness-sees`, `ir-patrol-finds`, `pl-witness`, `ir-patrol`; the incident feature group |
| **CE-13403** (`lc-showcase-patrol-notices`) | 4th run going: R1 (one ambulance) passes since CE-16044; he must now live (CE-16046) | golden (`--verify-capture`), `preview.jpg`, close |

⚠ Checking: `CivilianHsmTests.CE13405_AThirdJoins…` is red, alone too; being run at the base `ff753c15f0`.

## NEXT
**CE-13421** — a squad mounts and dismounts an APC by its rear ramp / doors ([handoff](HANDOFF_Coordinator_To_Ship_Apc_Rear_Ramps_And_Doors.md), on `coordinator`; merge it first). Waits for drone's CE-13418 step ⑤ for the types' data, or starts on a test type.

## TO TELL THE COORDINATOR
"Notices a FIRE" was never built (CE-13373 sees a man down, a fight, a crime) · a `Police` call still brings a car per caller · a later blast does not raise a small incident to MAJOR.

## FILED, NOT TAKEN
CE-16045 (a swimmer never gets back aboard a landing craft under way; older, CE-16039's family).

## PARKED
CE-16038 · CE-16039 · CE-16028 / 29 / 30 (open for the user) · CE-16029's second defect only if it breaks a scenario. ⚠ `ar-ferry-jeep-and-passengers` cannot run here (terrain `arch-phawt` is not in the repo).
