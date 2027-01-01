<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2027-01-01` 04:35)

## IN PROGRESS
| row | where it stands | next |
|---|---|---|
| **CE-13394 · CE-15028 · CE-3794 · CE-16043** (a ramp and those on their way over it) | BUILT, red-proved; scenarios, strict parallel and threads 1 / 4 / 8 pass · 📄 [§5q](../../designs/naval/DESIGN_Vehicles_With_Decks.md) | smoke, close |
| **CE-16044 · CE-16046** (one ambulance for one man; a man down is a small incident, raised to a major one when it was a blast) | BUILT, red-proved; `ir-incident-helicopters` 11 / 11, `ir-incident-fire` 9 / 9, `ir-incident-medics` 10 / 11 as before this work | smoke, close |
| **CE-13403** (`lc-showcase-patrol-notices`) | 15 / 15 | golden, `preview.jpg`, close |
| **CE-13421** (a squad goes in and out of an APC at its rear) | BUILT, red-proved; `hv-squad-rear-ramp` 27 / 27 · 📄 [§6h.2](../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md) | parallel checks, smoke, close |

Smoke runs on the merged code. ⚠ `lc-showcase-square` 24 / 25: an ambulance called in while it drives freezes for seconds and a police car passes through it at 179 s; being compared with the base `ff753c15f0` (25 / 25 there).

## TO TELL THE COORDINATOR
People walk through a parked vehicle (CE-16047) · "notices a FIRE" was never built (CE-13373) · a `Police` call still brings a car per caller · red in the merged tree, not this lane's: `EmbarkNodesTests.CE13420_ThePlayerAtADoor…` (expects rear-left door id 3, CE-13418 made it 2), `CivilianHsmTests.CE13405_AThirdJoins…`.

## FILED, NOT TAKEN
CE-16045 (a swimmer never gets back aboard a landing craft under way; older, CE-16039's family).

## PARKED
CE-16038 · CE-16039 · CE-16028 / 29 / 30 (open for the user) · CE-16029's second defect only if it breaks a scenario. ⚠ `ar-ferry-jeep-and-passengers` cannot run here (terrain `arch-phawt` is not in the repo).
