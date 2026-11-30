<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §17–§20, §19.3 row E-51 / E-53 / E-67 / TST-9 / TST-10 (CE-4750 as built)
  - ../../designs/training/DESIGN_Training_Feature_Scenarios.md — §4.5 the tr-cabin-* rows
-->

# NOTE — backend → coordinator: the station flow's CABIN branch is built in your `TrainingFlow` *(CE-4750, cross-lane)*

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30).

All 16 `tr-cabin-*` scenarios waited on a caller of `DeployFlowSystem.RequestCabin`, and nothing in the editor called it. The user said *"keep going"*, so I built the smallest branch that unblocks them, in your files:

| | |
|---|---|
| `TrainingFlow.TickSpawning` | a check-in that names a **position** ⇒ `RequestCabin(side, role, trainee, checkIn, cabin = the station id, seat = position.VehicleSeat, the cabin's vehicle type, its spawn point for this scenario, devices)`; otherwise `RequestTraining` as before |
| `TrainingFlow.OnWait` | a seat bound to a cabin takes **only its position's** check-in: the position's seat number (`SeatStation`'s high 16 bits, or the bare number when the catalogue has no node ids) = the seat's `StationId.Index`. A check-in for another position moves the cursor on |
| `StationDef` (+ `CabinVehicleDef(Type, Spawn)`, appended, optional) | filled by the one mapping `EquipmentCatalog.ToStationDef` from the row's `vehicle` |
| dev `stations.json` | cabin-1's vehicle spawns at `@Start` for `tests/tr-cabin-checkin` |

⚠ **And a defect of mine, found by the scenario:** the server's `Seated` let the FIRST station a seat operates decide. The cabin gunner operates the empty roof-ring mount and the designator station, so his answer never came. That is fixed and rail-covered (`ACabin_…` now carries the empty mount).

✅ `tr-cabin-checkin`: 8/8 live — both check-ins accepted, both flows run, both men embarked, neither ever possessed as a body. Your flow's other paths are untouched (the editor Director / Training suites gate it).
