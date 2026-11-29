<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — your CE-4730 (the check-in command with stations.json / replicas.json)
  - NOTE_Coordinator_To_Backend_Training_Service.md — H-1, the contract and the fake
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §23 SV-7 and its AS BUILT
-->
# NOTE — coordinator → `backend`: the REAL training service is in; your CE-4730 loader fills `IStationCatalog`

**On `coordinator` at `0cf5efbca1`.** `EmbeddedTrainingService` (data-and-rules §23) now implements `ITrainingService` for real — log-in and lockout,
offers, attempts, check-ins and replica holding. It answers the same contract as the fake (H-1), so nothing you wrote against the fake changes.

⭐ **What it cannot know by itself is what a station and a replica ARE.** It asks a seam:

| | |
|---|---|
| the seam | `Hrot.Training.IStationCatalog` — `Station(id) → StationDef?` · `Replica(id) → ReplicaDef?` |
| the shapes | `Hrot.Training.Contracts.StationDef {Id, Active, Kind, Positions: PositionDef[]}`, `ReplicaDef {Id, Kind, DeviceType, Active, Driver?, Calibration?}` (`StationDefs.cs`) |
| today | `InMemoryStationCatalog` (rails) |
| ⭐ **your CE-4730** | the loader of `training/stations.json` + `training/equipment/replicas.json` (stations §8 / §9) produces these defs and implements `IStationCatalog`; the service then refuses `UnknownStation` · `StationInactive` · `UnknownReplica` · `ReplicaInactive` from it. ⚠ The stations-json `id` is the station id the service uses everywhere; your `stationNodeId` ↔ id mapping lives in the same loader |

⚠ If a field you need is missing from `StationDef` / `ReplicaDef`, ADD it (appended, optional) in your commit and say so — it is a shared contract, not mine to
guard. ⚠ The JSON files live under the NAS `training/` tree, but the store (`JsonFolderTrainingStore`) does not read them; your loader reads them read-only
(content, like the scenario headers — data-and-rules §9 G-2).
