<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: §1 (items), §2 (waits and findings)
stale-below: none
related-designs:
  - HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — the dispatch (stages 5, 6, 8)
  - ../../designs/training/PLAN_Training_Build.md — every item's success conditions
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §19 (TST-1…17) and §20 (E-59…62) win
  - ../../designs/training/DESIGN_Training_Feature_Scenarios.md — §4.2 / §4.3 / §4.5, the scenarios that decide DONE
-->

# STATUS — training stages 5, 6, 8 *(built on `exp/agg-backend`; the handoff addressed `backend`)*

⭐ The user asked this lane (`exp/agg-backend`) to merge coordinator and follow the backend training handoff (`2026-11-29`). Merged coordinator at
`ce2b17606` (a fast-forward: coordinator already held every agg-backend commit). Ids: tracker rows are the handoff's own (CE-4728…4751); any new
component id comes from the free ids `ComponentIdCatalogueTests` prints (the lane blocks, ours 281–289 and backend's 434–449, are full).

## 1. Items

| item | state | what | rails / scenarios |
|---|---|---|---|
| **CE-4731** deploy wire fields | ✅ built | `DeployRequestTopic` + Trainee, CheckIn, `List<DeployDeviceWire>` Devices, Cabin, VehicleType, VehicleSpawnNetId, VehicleSeat; `DeployStatusTopic` + DeviceNetIds, VehicleNetId, VehicleCreated, SeatDeviceNetId — all APPENDED (TST-5) | `GameplayDeployServerTests.TheTrainingFields_RoundTripTheWire_RequestAndStatus` + `AGameRequest_CarriesNoTrainingFields`, each over REAL DDS (the generated IDL marshalling, two participants) and the in-process hub |
| **CE-4728** point spawn points | 🟡 built, scenarios wait for H-2 | `SpawnArea` + Mode (Area · Point), Role, Site (`EntityRef`s); `SpawnPoints.PickPoint` (exact point + facing; held while a man spawned for it stands within 1.5 m; `SpawnTaken` names him; `SpawnRefusesRole`); points never drawn at random; the deploy server routes a named point there and remembers which man it made for which point | `GameplaySpawnPointsTests` (3 new), `GameplayDeployServerTests.ANamedSpawnPoint_…` (both transports); ⏳ `tr-checkin-two-sites`, `tr-checkin-point-taken` need the `checkIn` grammar (H-2) |
| **CE-4729** authored roles | ⏳ | the server already refuses a kit on an implicit role (`DeployProcessorSystem.cs:242`); what is left is the scenario | ⏳ `tr-checkin-authored-role` needs H-2 |
| **CE-4747** brake + gear | ✅ built | `ManualDrive.Brake` (0…1) + `Gear` (0 auto = as before, −1 R, −2 N, 1…n forward); `ManualMotion.Vehicle` reads them; both appended to `EntityManualDrive` on the wire | `CarKinematicsSystemTests.CE4747_*` (3, red-proved), `PossessionReplicationTests` |
| **CE-4748** driver device | ⏳ IN PROGRESS — next step: the design (§21 in stations: `DriverControls` device + `DriveControl` + the vehicle's brain reading it, UML) and the HUD mockup FIRST (R-4143) | the drone ground station is the precedent (`DroneStationBehavior` writes `RemoteControl` on itself; `RemotePilotBehavior` on the drone reads it) | |
| **CE-4749** designator position | ⏳ | | |

## 2. Waits and findings

- ⏳ **H-1 / H-2** (coordinator): every `tr-checkin-*` scenario needs the `checkIn` grammar; the wave-1 rows stay open until they pass.
- 📐 **No game deploy scenario exists** in `scenarios/` (searched `SpawnArea`, `DeployRole`, deploy cues) — "the game deploy scenarios unchanged" is held by the
  Player Join rails instead (`GameplayDeployServerTests`, `GameplayDeployFlowTests`, `GameplaySpawnPointsTests`, both transports).
- ⚠ **Component ids**: the lane blocks are full (281–289 ours, 434–449 backend's) — `TraineeOf`, `ReplicaOf`, `DeviceParams`, `CabinOf`, `DriveControl`,
  `DeviceInputBinding` will take holes `ComponentIdCatalogueTests` lists as free, each named in the report.
