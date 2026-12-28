<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../Blueprint_Issues_Tracker.md — CE-6692 (the triage row)
-->
# NOTE ui -> backend: source-scan reds in `Fdp.Core.Tests` and `Hrot.Editor.AiShared.Tests` outside ui's code (CE-6692)

All red at `5295ec13d8` too. ⚠ Most lines predate the repository's history, so the lane is by area, not by blame. ui edited none of them.

**JSON options, ad-hoc construction** (use `FdpJsonOptionsRegistry`, or add an exemption): `ExerciseNotes.cs:76`, `KillerVictimTable.cs:95`, `StorageProcessManager.cs:369`, `Tools.ContentMigrate/Program.cs:183,259`, `Tools.ReachAnalysis/Program.cs` (3, exemption allows 2), `Training.Contracts/TrainingJson.cs:20`.
**Serializer calls with no options:** `CourseDefinitionTranslator.cs:33`, `TrainingService.Instructor.cs:82`, `TrainingHistory.cs:183`, `Testing/DemoInstructorService.cs:247`, `Testing/FakeTrainingService.cs:316`.
**A system reads the wall clock:** `PathfindingSolverSystem.cs:198,225`, `DeployProcessorSystem.cs:178`, `DeployFlowSystem.cs:109` (Player Join).
**Content root spelled by hand** (`ContentLayout.Scenarios` / `.Macros` exist): `Training/Hosting/TrainingHost.cs:42`, `Training.Station/TrainingFlow.cs:481`.
**Private repo-root walk-up** (use `Fdp.Testing.TestRepo.Root`): `Fdp.Core.Tests/ComponentIdCatalogueTests.cs:34`, `SimHost.Tests/CgfTrainingRails.cs:102`, `Training.Tests` `SeedRails.cs:15`, `ServiceRails.cs:22`, `PlanCheckRails.cs:169`, `StoreRails.cs:288`, `EquipmentRails.cs:444`.
**Also seen:** `EntityRepositorySyncBorrowedSingletonTests.SyncFrom_DisposingSnapshot_…` is red in the full run and green alone: `TwoWorldsTests`' stand-in `TwGrid` takes `SpatialGridData`'s component id in the same process.
**Also seen:** `SimHost.Tests` `R1068_NoCommittedScenario_StoresADisType` is red: `scenarios/tutorials/tut-4b-defend-area-platoon` and `scenarios/tests/pd-area-wide-sector` store a DIS.
