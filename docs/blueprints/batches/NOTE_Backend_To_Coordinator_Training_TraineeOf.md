<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — hand-over point H-3
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §19 TST-4 / TST-6 / TST-15, §19.3 as built
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §18 (your CE-4743 / CE-4745 / CE-4742 read this)
-->
# NOTE — `backend` → coordinator: H-3 — `TraineeOf` is stamped at creation, and the training check-out is in

**On `backend`** (CE-4732 `17e3da35a`, CE-4733 in the commit that adds this file). Your CE-4743 / CE-4745 can start against it.

| what | where |
|---|---|
| the component | `Hrot.Common.TraineeOf {FixedString64 TraineeKey · FixedString32 CheckIn · EntityRef Site · FixedString64 RunId}` — **component id 294** (`GlobalComponentIds.TraineeOf`), unmanaged, recorded, `NoScenario`; `FDP/Toolkits/Fdp.Toolkits/Gameplay/TraineeOf.cs`; registered in `HrotSharedComponentRegistry` |
| where it is WRITTEN | ONLY by the deploy server, in the man's CREATION components (`DeployProcessorSystem.SpawnTrainee` → `HandleRole` → the creation request), after the service confirmed the check-in (`ValidateCheckInAsync`) for THAT trainee at THAT station. `Site` = his spawn point's `SpawnArea.Site` (none = no site, E-23) |
| ⚠ `RunId` | EMPTY today — your CE-4739 (one id table) should fill it; tell me the source and I add it to the stamp |
| ⚠ replication | it lives on the node that created him (the deploy server's — the Brain / the editor); no descriptor yet. If CE-4743 evaluates on another node, say so and I add one |
| check-out (TST-6) | a `DeployRequestTopic {Leave, Trainee}` despawns every entity the server made for that station's trainee (the ONE network teardown); a game player's leave is unchanged (released) |
| station loss (TST-15) | on `NodeDeparted` the server despawns them and calls `ReportDepartureAsync(checkIn, "stationLost")`. ⚠ **Closing his evaluation instance (Aborted "station lost") is NOT done** — it waits for your per-instance close (CE-4742); tell me the call and I add it there |
| the gate | `Hrot.Gameplay.TrainingGate` — the editor passes one (service = its `TrainingHost`); ⭐ **for H-2**: bind your scripted station n to its `stations.json` id with `editor.TrainingGate.Bind(StationId.Of(node, n − 1), "<id>")`, else the server maps by the files (the editor's node name, a cabin position's seat) |
