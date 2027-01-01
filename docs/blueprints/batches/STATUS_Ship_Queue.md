<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2027-01-01` 17:50)

## DONE since `2026-12-31`
CE-13394 · CE-15028 · CE-3794 · CE-16043 (a ramp and those on their way over it) · CE-13403 (`lc-showcase-patrol-notices`) · CE-16044 · CE-16046 · CE-16048 · CE-16049 · CE-13421 (the APC's rear). Gates: [the report](NOTE_Ship_To_Coordinator_Patrol_Showcase_And_Apc_Ramps.md).

## IN PROGRESS *(17:50)*
| row | where it stands | next |
|---|---|---|
| **CE-16047** (people walk round a parked vehicle, and a landed aircraft) | ✅ built; its scenarios, strict parallel and threads pass | the full smoke (running), then close |
| **CE-13447** (through the doors, never a teleport) | ✅ built; `hv-hmmwv-doors` 22 / 22, `lc-showcase-air-ambulance` 21 / 21, strict clean | the same smoke, then close |

Report: [Round vehicles and through doors](NOTE_Ship_To_Coordinator_Round_Vehicles_And_Through_Doors.md) (its gates fill in then).

## NEXT
Nothing queued: take a new handoff, else idle.

## FILED, NOT TAKEN
CE-16045 (a swimmer never gets back aboard a landing craft under way; older, CE-16039's family).

## PARKED
CE-16038 · CE-16039 · CE-16028 / 29 / 30 (open for the user) · CE-16029's second defect only if it breaks a scenario. ⚠ `ar-ferry-jeep-and-passengers` cannot run here (terrain `arch-phawt` is not in the repo).
