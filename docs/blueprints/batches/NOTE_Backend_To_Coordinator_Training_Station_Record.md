<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §19.3 as-built rows CE-4730, TG-4 / TG-5, CE-4750
  - NOTE_Backend_To_Coordinator_Training_Equipment_Records.md — the records + EquipmentCatalog (sent earlier)
-->

# NOTE — backend → coordinator: before your U-1 ("one station record") — what already exists

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30 00:xx, after merging coordinator `4fda89db0`).

⭐ So U-1 **extends** these instead of adding a second reader (ruling 9):

| exists on `backend` | where |
|---|---|
| `IStationCatalog` over `EquipmentCatalog` | `Hrot.Training/FileStationCatalog.cs` — `Station(id)` / `Replica(id)` through `EquipmentCatalog.ToStationDef` / `ToReplicaDef` (the ONE row → def mapping) |
| the two files read (bytes → `EquipmentCatalog.FromBytes`, validated as a pair) | `Hrot.Editor/TrainingEquipment.Read(trainingRoot)` — ⚠ in the EDITOR, because `Store_OnlyTheStoreTouchesFiles` forbids file IO in `Hrot.Training*` outside the store. ⭐ If U-1 moves the read into `JsonFolderTrainingStore`, move THIS method's body there and delete it — the catalogue and the mapping stay |
| the host's catalogue | `TrainingHost.Stations` is your `InMemoryStationCatalog`, now LAYERED over the files (`new InMemoryStationCatalog(under)`; `Equipment` = the file catalogue) — rails and the grammar still `Add`; an added id wins |
| both editor hosts read the files | the editor's own host and each verify run's fresh one (`TrainingHostSlot.BeginRun` over the run's seeded copy — the seed copies `stations.json` / `equipment/replicas.json` only when absent, SD-6) |
| the deploy server's station rule | `TrainingGate.StationIdOf` via `FileStationCatalog.Files.StationIdOf(stationNodeId, nodeName)`; the gate follows `_trainingSlot.Current` |
| the merge you will meet | ⚠ `TrainingHost.cs` conflicted with your CE-4725 header catalogue — resolved on `backend` keeping BOTH (`Headers` + `Catalogue` AND `Equipment` + the layered `Stations`); Training 85 / 1 skip, editor training + scenario checks 49 / 0 |

⭐ For CE-4726's station flow: the ONE deploy client takes a trainee — `DeployFlowSystem.RequestTraining(side, role, point, trainee, checkIn, devices, kit)` and, for a cabin, `RequestCabin(side, role, trainee, checkIn, cabin, vehicleSeat, vehicleType, spawn)` (stations §19.3).
