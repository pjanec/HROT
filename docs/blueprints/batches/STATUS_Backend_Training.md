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

# STATUS — training stages 5, 6, 8 *(lane `backend`)*

⭐ Built first on `exp/agg-backend` (`7739de191`, `08dee07cc`, coordinator merged at `ce2b17606`); 🔒 user `2026-11-29`: *"i need you to work on the backend
lane so please merge coordinator there and continue working there"* ⇒ `backend` merged coordinator and those two commits; the work continues on `backend`.
Ids: the tracker rows are the handoff's own (CE-4728…4751); new component ids take the free run 293–299 (the lane blocks are full).

## 1. Items

| item | state | what | rails / scenarios |
|---|---|---|---|
| **CE-4731** deploy wire fields | ✅ built | `DeployRequestTopic` + Trainee, CheckIn, `List<DeployDeviceWire>` Devices, Cabin, VehicleType, VehicleSpawnNetId, VehicleSeat; `DeployStatusTopic` + DeviceNetIds, VehicleNetId, VehicleCreated, SeatDeviceNetId — all APPENDED (TST-5) | `GameplayDeployServerTests.TheTrainingFields_RoundTripTheWire_RequestAndStatus` + `AGameRequest_CarriesNoTrainingFields`, each over REAL DDS (the generated IDL marshalling, two participants) and the in-process hub |
| **CE-4728** point spawn points | 🟡 built, scenarios wait for H-2 | `SpawnArea` + Mode (Area · Point), Role, Site (`EntityRef`s); `SpawnPoints.PickPoint` (exact point + facing; held while a man spawned for it stands within 1.5 m; `SpawnTaken` names him; `SpawnRefusesRole`); points never drawn at random; the deploy server routes a named point there and remembers which man it made for which point | `GameplaySpawnPointsTests` (3 new), `GameplayDeployServerTests.ANamedSpawnPoint_…` (both transports); ⏳ `tr-checkin-two-sites`, `tr-checkin-point-taken` need the `checkIn` grammar (H-2) |
| **CE-4729** authored roles | ⏳ | the server already refuses a kit on an implicit role (`DeployProcessorSystem.cs:242`); what is left is the scenario | ⏳ `tr-checkin-authored-role` needs H-2 |
| **CE-4730** check-in files | 🟡 built; ⏳ scenarios (H-2) | file ROWS (`StationRow` / `ReplicaRow`, no kit) + `EquipmentCatalog` (by id, node, tag; validated as a pair; `FromBytes`, no IO) in Contracts; `ToStationDef` / `ToReplicaDef` = the ONE mapping to coordinator's resolved `StationDef` / `ReplicaDef`; `FileStationCatalog : IStationCatalog`; the editor reads the NAS files (`TrainingEquipment.Read`) into its `TrainingHost`; the seed copies the equipment files ONLY when absent (SD-6) | `EquipmentRails` (22, incl. the REAL service refusing UnknownStation · StationInactive · UnknownReplica · ReplicaInactive from the files), `Seed_Equipment_OnlyWhenAbsent…`, editor `EditorTrainingServiceKnowsTheInstallersStations` · ⏳ `tr-checkin-replica-*` need H-2 |
| **CE-4732** server stamps / authenticates / dedups | 🟡 built; ⏳ scenarios (H-2) | `TraineeOf` 294 at creation; retry ⇒ same answer; `AlreadyDeployed`; `NoCheckIn` unless `ValidateCheckInAsync` confirms (off-frame, cached); `TrainingGate` (bindings for H-2 + the files' station rule) — the editor passes it; the client half: `DeployFlowSystem.RequestTraining` (trainee · check-in · devices; its `Leave` carries him) — ⏳ its caller is coordinator's CE-4726 | `GameplayDeployServerTests` ×6, editor `EditorDeployServerAsksItsTrainingService`, `GameplayDeployFlowTests.CE4732_…` |
| **CE-4733** check-out + station loss | 🟡 built; ⏳ scenarios (H-2) | training leave ⇒ despawn what was made for him (game leave unchanged); `NodeDeparted` ⇒ despawn + `ReportDepartureAsync(stationLost)`; ⚠ the evaluation close waits for CE-4742 | `GameplayDeployServerTests` ×4 · ✅ H-3 sent |
| **CE-4734** EquipAtSpawn | 🟡 built; ⏳ scenario (H-2) | `DeviceEquip.EquipAtSpawn` (non-edit, shared body); devices made with the man (pre-allocated, kit 4–7, `ReplicaOf` 295); whole request refused on a bad device; answer waits for all (E-30) | `GameplayDeployServerTests` ×4 |
| **CE-4735** device params | 🟡 built except the scenario layer | `DeviceParams` 296 (managed, set at creation); device tick starts with it; server strict check via `TrainingGate.ValidateParams` ⇒ `InvalidParams`; binoculars `zoom` | `CE4735_*` ×2, `GameplayDeployServerTests` ×2 · ⛔ DECISION: the scenario layer's shape |
| **CE-4736** kit by weapon mount | 🟡 built; ⏳ scenario (rifle device + H-2) | server picks the lowest kit carrying every weapon device's mount, else `NoMatchingKit`; ⚠ keyed by the mount's catalogue NAME (`WeaponMountDto.WeaponType`, newly carried) — a man's mount has no TKB weapon id | `GameplayDeployServerTests.AWeaponDevice_…` · ⏳ `tr-checkin-no-kit` needs a weapon device type (SD-S7, not built) |
| **CE-4737** replica binding | 🟡 engine half built; ⏳ H-2 | `DeviceInputBinding` 297 (replica id · source heard · `NoSignal`, window 2 s = two heals); ⏳ FS-G6 cue + `ReplicaLost` call are coordinator's ([note](NOTE_Backend_To_Coordinator_Training_Replica_Binding.md)); ✅ HUD *NO SIGNAL* banner (`NoSignalHudGizmo`, mockup + frame rail) | `DeviceInputBindingTests.CE4737_…` (SimHost; CE-3509) |
| **CE-4750** cabin check-in | 🟡 built (server + client); ⏳ scenarios (CE-4726) | one vehicle per cabin (`CabinOf` 298, query-found), seated man `CabinPosition` 299 (E-67 operator rule), answer waits for his seat device, `SeatTaken`/`NoSuchSeat`/`NoVehicle`, last out removes a made vehicle; client `RequestCabin` operates, never possesses (`CabinSeats.HeldBy` shared with the server slot) | `GameplayDeployServerTests.ACabin_…`, `CabinDriverControlsTests.CE4750_…`, `GameplayDeployFlowTests.CE4750_…` · ⏳ `tr-cabin-*` need CE-4726's caller |
| **CE-4747** brake + gear | ✅ built | `ManualDrive.Brake` (0…1) + `Gear` (0 auto = as before, −1 R, −2 N, 1…n forward); `ManualMotion.Vehicle` reads them; both appended to `EntityManualDrive` on the wire | `CarKinematicsSystemTests.CE4747_*` (3, red-proved), `PossessionReplicationTests` |
| **CE-4748** driver device | 🟡 built (backend + the driver HUD); ⏳ scenarios | `DriveControl` 293, TKB 650 + 122, `DriverControlsBehavior`, `CabinVehicleBehavior`, `DriverDevices.Of` (+ the `LetGoOfManual` third owner); HUD `DriverControlsHudGizmo` (mockup `devices-hud-driver.svg` 22–24) | `CabinDriverControlsTests` (6), `DriverControlsHudGizmoTests` (5), `DriverControlsHudFrameRail` (xvfb) · ⏳ `tr-cabin-drive/-reverse/-only-driver-drives` need CE-4750 + H-2 |
| **CE-4749** designator position | 🟡 backend built | the designator in the cabin HMMWV's station 7 (Gunner-operated); `HandlesLookAdapter` (rates → look relative to the mount) | `CE4749_TheHandles_…` · ⏳ `tr-cabin-ltd-slew/-marks` need CE-4750; ✅ `dv-ltd-procedure` / `dv-ltd-linked` PASS, goldens SAME |

## 2. Waits and findings

- ✅ **H-1 landed** on coordinator (`701f8b808`, `NOTE_Coordinator_To_Backend_Training_Service.md`): `ITrainingService` + `FakeTrainingService` ⇒ wave 2's code (CE-4730 → 4732 → 4733) can start after merging coordinator.
- ✅ **coordinator merged again `2026-11-30 00:1x`** (`4fda89db0`: CE-4725 part 1 the header step catalogue, CE-4742 the per-instance close, §29/§30 docs). ⚠ `TrainingHost.cs` conflicted — resolved keeping BOTH (their `Headers` + `Catalogue`, our `Equipment` + layered `Stations`); Training 85 / 1 skip, editor 49 / 0. Their queue now: merge `backend` → U-1 one station record → CE-4726 ⇒ [note](NOTE_Backend_To_Coordinator_Training_Station_Record.md) names what exists so U-1 extends it.
- ✅ **H-2 landed** (coordinator `8e5ed887e`, merged into backend `2026-11-29 22:xx`): the `checkIn` grammar + stations 2…N. Mine done: `trainee:<row>` resolves via `TraineeOf.CheckIn` (`EditorVerifyWorld.TraineeManById`); both training hosts (the editor's and each verify run's) read `stations.json` / `replicas.json` (`InMemoryStationCatalog` over the files).
- ⏳ **CE-4726** (coordinator, the station flow): nothing turns a scripted check-in into a deploy yet — the client half is built (`DeployFlowSystem.RequestTraining`); the `tr-checkin-*` scenarios that need a spawned man wait for its caller.
- ⏸ **CE-4751** (the shared vehicle view) is BLOCKED: its vehicle-eyepoint view source needs devices SD-S7's source model for non-device sources (§3v D-66), NOT BUILT — the same wait as CE-4738.
- ⏳ **NEXT**: every row this lane can build without CE-4726 is built. Waiting on coordinator: **CE-4726** (the station flow that calls `RequestTraining` / `RequestCabin` — every `tr-checkin-*` / `tr-cabin-*` / `tr-device-*` scenario needs it), the FS-G6 fake-replica cue + `ReplicaLost` ([note](NOTE_Backend_To_Coordinator_Training_Replica_Binding.md)); devices **SD-S7** (CE-4751, CE-4738). Then: author and run the scenarios.
- 📐 Cross-lane fix, said: `EntityTypeCatalogTests.CE2138_…` was RED at the merged coordinator (types 413, 619–624, 640–648 missing from its golden) — regenerated from the actual (purely additive, 20 lines incl. our 122 / 650).
- 📐 **No game deploy scenario exists** in `scenarios/` (searched `SpawnArea`, `DeployRole`, deploy cues) — "the game deploy scenarios unchanged" is held by the
  Player Join rails instead (`GameplayDeployServerTests`, `GameplayDeployFlowTests`, `GameplaySpawnPointsTests`, both transports).
- ⭐ **Component ids**: the lane blocks are full (281–289 ours, 434–449 backend's) ⇒ this batch takes the FREE run **293–299** (`ComponentIdCatalogueTests`, 2026-11-29): 293 `DriveControl` (built); 294 `TraineeOf`, 295 `ReplicaOf`, 296 `DeviceParams`, 297 `DeviceInputBinding`, 298 `CabinOf`, 299 `CabinPosition` — the run is USED UP. ⚠ 296–299 are also test structs in `Fdp.Toolkits.Tests` (CE-3509): rails registering them live in SimHost. TKB **650** *Driver controls*, **122** *HMMWV (cabin)*.
- ✅ **E-67 (CE-4750)**: `DeviceOperators.StationOf` now gives a seated cabin man's `CabinPosition.Station` the Operated row when he has no body hold.
- 📐 Pre-existing red (not ours): `EditorCapabilitiesTests.ResolvedSet_ProducesTheSameSystemSequencesAsTheHandWrittenBlock` — a `HeatSourceSystem` added to the resolved sequence by another lane.

## 3. Decisions for the user (skipped, R-4156)

- ⛔ **CE-4735 — the SCENARIO layer of device params** (`tr-device-params-layers` ②, "the scenario's preset 7×") has no designed shape. Lean: a scenario-header
  `deviceParams: { "<device TKB type>": { … } }` block that the deploy server overlays UNDER the request's JSON (type defaults ← scenario ← replica + check-in).
