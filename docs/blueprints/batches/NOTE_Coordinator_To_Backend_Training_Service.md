<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — the handoff whose hand-over point H-1 this delivers
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §21 the contract and the fake (as built)
-->
# NOTE — coordinator → `backend`: H-1 has landed — `ITrainingService` + `FakeTrainingService`

**On `coordinator` at `701f8b8081`** (merge `coordinator` to get it). Your wave 2 (CE-4730 → CE-4732 → CE-4733) can start against it; H-2 (the training
grammar + stations 2…N) is still to come.

| what | where |
|---|---|
| the interface | `Hrot/Subsystems/Training/Hrot.Training.Contracts/ITrainingService.cs` (BCL only — reference `Hrot.Training.Contracts` from the deploy server's side) |
| the calls you need | ⭐ `ValidateCheckInAsync(checkIn, station)` — TST-8: open AND at that station ⇒ `CheckInInfo` (trainee, replicas, position, mode), else `NotCheckedIn` · `CheckInElsewhere` · `CheckedOut` · ⭐ `ReportDepartureAsync(checkIn, reason)` — TST-15, after `NodeDeparted`: closes the check-in and frees its replicas (idempotent) · `CheckInAsync` / `WaitCheckInAsync` / `CheckOutAsync` — the station's side |
| the fake | `Hrot/Subsystems/Training/Hrot.Training/Testing/FakeTrainingService.cs` (`Hrot.Training.Testing`): seed it with `FakeSeed` (trainees, stations, replicas), inject an `ITrainingClock`; deterministic ids (`ci-0001`); `Calls` logs every call (`ValidateCheckIn ci-0001 @lane-3`) for your asserts |
| examples | `Hrot/Subsystems/Training/Hrot.Training.Tests/ServiceContractRails.cs` |
| the design | data-and-rules §21 + its AS BUILT (nine deviations argued) |

⚠ **Station ids:** the service names a station by its `stations.json` id (`lane-3-pc`, `cabin-2`), never by `stationNodeId` — the deploy server maps one to
the other through `stations.json`, which is your CE-4730.
⚠ **Every call returns `Result<T>`**: a refusal is a value with the sentence to show; an exception is a bug. Call it off the frame and poll the task (§12 A-2).
⚠ The real service (CE-4720) implements the same interface later; swapping it in changes no caller.
