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
| **CE-4748** driver device | 🟡 backend built — ⏳ NEXT: the driver HUD mockup (R-4143), then the HUD gizmo + its frame rail under `xvfb-run -a` | `DriveControl` 293, TKB 650 + 122, `DriverControlsBehavior`, `CabinVehicleBehavior`, `DriverDevices.Of` (+ the `LetGoOfManual` third owner) | `CabinDriverControlsTests` (5) · ⏳ `tr-cabin-drive/-reverse/-only-driver-drives` need CE-4750 + H-2 |
| **CE-4749** designator position | 🟡 backend built | the designator in the cabin HMMWV's station 7 (Gunner-operated); `HandlesLookAdapter` (rates → look relative to the mount) | `CE4749_TheHandles_…` · ⏳ `tr-cabin-ltd-slew/-marks` need CE-4750; ✅ `dv-ltd-procedure` / `dv-ltd-linked` PASS, goldens SAME |

## 2. Waits and findings

- ✅ **H-1 landed** on coordinator (`701f8b808`, `NOTE_Coordinator_To_Backend_Training_Service.md`): `ITrainingService` + `FakeTrainingService` ⇒ wave 2's code (CE-4730 → 4732 → 4733) can start after merging coordinator.
- ⏳ **H-2** (coordinator): every `tr-checkin-*` / `tr-cabin-*` scenario needs the `checkIn` grammar; those rows stay open until they pass.
- ⏳ **NEXT** (in order): ① merge coordinator, CE-4730 (the check-in command, `stations.json` / `replicas.json`) against the fake; ② the driver HUD mockup (R-4143) + gizmo + frame rail (CE-4748's UI half).
- 📐 Cross-lane fix, said: `EntityTypeCatalogTests.CE2138_…` was RED at the merged coordinator (types 413, 619–624, 640–648 missing from its golden) — regenerated from the actual (purely additive, 20 lines incl. our 122 / 650).
- 📐 **No game deploy scenario exists** in `scenarios/` (searched `SpawnArea`, `DeployRole`, deploy cues) — "the game deploy scenarios unchanged" is held by the
  Player Join rails instead (`GameplayDeployServerTests`, `GameplayDeployFlowTests`, `GameplaySpawnPointsTests`, both transports).
- ⭐ **Component ids**: the lane blocks are full (281–289 ours, 434–449 backend's) ⇒ this batch takes the FREE run **293–299** (`ComponentIdCatalogueTests`, 2026-11-29): 293 `DriveControl` (built); next `TraineeOf`, `ReplicaOf`, `DeviceParams`, `CabinOf`, `DeviceInputBinding`. TKB **650** *Driver controls*, **122** *HMMWV (cabin)*.
- ⚠ **finding for CE-4750 (§21 E-67)**: `DeviceOperators.Sync` derives a device's Operated row from its operator's BODY hold — a cabin position (no body, TST-10) needs its own rule.
