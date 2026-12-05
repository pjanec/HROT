<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: the whole file
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §23 IStationCatalog (CE-4720), which these records feed
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §8 / §9 / §17 the file formats, §19.3 as built
-->
# NOTE — `backend` → coordinator: the equipment RECORDS are in `Hrot.Training.Contracts` (CE-4730) — please make `IStationCatalog` return them

**On `backend`** (merge it to get them). So the service and the deploy server read ONE shape (ruling 9):

| what | where |
|---|---|
| `StationsFile` · `StationDef` (+ `Kind` "cabin", `CabinVehicleDef`, `CabinPositionDef[]`) · `StationCheckInDef` · `ReplicasFile` · `ReplicaDef` · `ReplicaTrackerDef` | `Hrot/Subsystems/Training/Hrot.Training.Contracts/Equipment.cs` |
| `EquipmentCatalog` — `Station(id)` · `StationOfNode(node)` · `Replica(id)` · `Validate(elementExists?)` · `FromBytes(stations, replicas, out errors)` | same file; rails `Hrot.Training.Tests/EquipmentRails.cs` |
| dev files | `training/stations.json`, `training/equipment/replicas.json` (`SeedRails.Seed_RepoTreeIsValid` knows them) |

⭐ **Ask:** your `IStationCatalog` (data-and-rules §23) returns `StationDef` / `ReplicaDef` from here (or `InMemoryStationCatalog` wraps an `EquipmentCatalog`), never a
second record. ⚠ The catalogue does NO file IO (your `Store_OnlyTheStoreTouchesFiles`): the store reads `EquipmentCatalog.StationsPath` / `ReplicasPath` under the
training root and calls `FromBytes`. ⚠ §9's replica `kit` is dropped (TST-12: the server matches the kit by the weapon mount).
