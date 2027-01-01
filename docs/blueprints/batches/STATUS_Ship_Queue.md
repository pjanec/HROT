<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2027-01-01` 08:45)

## IN PROGRESS
| row | where it stands | next |
|---|---|---|
| **CE-13394 · CE-15028 · CE-3794 · CE-16043** (a ramp and those on their way over it) | BUILT, red-proved; scenarios, strict parallel, threads 1 / 4 / 8 pass · 📄 [§5q](../../designs/naval/DESIGN_Vehicles_With_Decks.md) | close with smoke |
| **CE-16044 · CE-16046** (one ambulance for one man; a man down is a small incident) | BUILT, red-proved. `lc-showcase-square` 25 / 25, `ir-incident-helicopters` 11 / 11, `ir-incident-fire` 9 / 9 · ⚠ `ir-incident-medics` 8 / 11 (base 10 / 11): the ambulance drove over the walking wounded man; fixed in two steps, the second not run yet | all 51 scenarios with emergency services, on the final code |
| **CE-16048** (traffic: a vehicle ordered anew loses its drive in the swap) | BUILT, red-proved; seen fixed in `lc-showcase-square` | close |
| **CE-13403** (`lc-showcase-patrol-notices`) | 15 / 15, `preview.jpg` in | golden on the final code, close |
| **CE-13421** (a squad goes in and out of an APC at its rear) | BUILT, red-proved; `hv-squad-rear-ramp` 27 / 27 · 📄 [§6h.2](../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md) | strict parallel, threads 1 / 4 / 8, close |

Running: smoke (78 / 78 before the witness and traffic fixes, now again), then the 51.

## TO TELL THE COORDINATOR
People walk through a parked vehicle (CE-16047) · "notices a FIRE" was never built (CE-13373) · a `Police` call still brings a car per caller · red in the merged tree, not this lane's: `EmbarkNodesTests.CE13420_ThePlayerAtADoor…` (expects rear-left door id 3, CE-13418 made it 2), `CivilianHsmTests.CE13405_AThirdJoins…`.

## FILED, NOT TAKEN
CE-16045 (a swimmer never gets back aboard a landing craft under way; older, CE-16039's family).

## PARKED
CE-16038 · CE-16039 · CE-16028 / 29 / 30 (open for the user) · CE-16029's second defect only if it breaks a scenario. ⚠ `ar-ferry-jeep-and-passengers` cannot run here (terrain `arch-phawt` is not in the repo).
