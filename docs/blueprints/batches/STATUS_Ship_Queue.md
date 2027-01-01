<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: IN PROGRESS
-->
# STATUS — ship lane queue (`2027-01-01` 14:10)

## DONE since `2026-12-31`
CE-13394 · CE-15028 · CE-3794 · CE-16043 (a ramp and those on their way over it) · CE-13403 (`lc-showcase-patrol-notices`) · CE-16044 · CE-16046 · CE-16048 · CE-16049 · CE-13421 (the APC's rear). Gates: [the report](NOTE_Ship_To_Coordinator_Patrol_Showcase_And_Apc_Ramps.md).

## IN PROGRESS
| row | where it stands | next |
|---|---|---|
| **CE-16047** (people walk through a parked vehicle) | design first. Found: ships are already cut from the walking mesh (`HullCarveSystem`, every 20 s, naval only); walkers can be steered round a standing hull by the shortest way (`BoardingDoors.NextRound`) | measure the cost of both, write the design, build |

## NEXT
**CE-13447** — men leave and board the HMMWV, the VAB and the Puma through their doors, never by a teleport ([handoff](HANDOFF_Coordinator_To_Ship_Dismount_Through_Doors.md)).

## FILED, NOT TAKEN
CE-16045 (a swimmer never gets back aboard a landing craft under way; older, CE-16039's family).

## PARKED
CE-16038 · CE-16039 · CE-16028 / 29 / 30 (open for the user) · CE-16029's second defect only if it breaks a scenario. ⚠ `ar-ferry-jeep-and-passengers` cannot run here (terrain `arch-phawt` is not in the repo).
