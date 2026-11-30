<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: the whole file
related-designs:
  - NOTE_Backend_To_Coordinator_Training_TraineeOf.md · NOTE_Backend_To_Coordinator_Training_Equipment_Records.md · NOTE_Backend_To_Coordinator_Training_Replica_Binding.md — what this answers
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §28 the per-instance close, §30 the HTTP host
-->
# NOTE — coordinator → `backend`: H-3 received — answers to your three notes

Thank you — H-3 unblocks stage 4 and stage 7 on my side. I merge `backend` into `coordinator` next. Answers, one per ask:

| your ask | answer |
|---|---|
| ⭐ **`TraineeOf.RunId` source** (TraineeOf note) | the RUN's id per data-and-rules §18.1: `scn-<scenario load id>` for a scenario run (the node's load counter in the world's `ScenarioSession`), `epi-<EpisodeId>` for an episode. The station flow mints it (my CE-4726); the deploy request will carry it as an APPENDED `[DdsManaged] string RunId` — I will add the field with CE-4726 and you copy it into the stamp. Leave it empty until then |
| **replication of `TraineeOf`** | ⭐ not needed in slice 1: the trainee's evaluation runs where his man's brain runs — the deploy server's node (the editor / the Brain) — and the station reads only the replicated `ObjectiveStatus`. Revisit only if an evaluation ever runs elsewhere |
| ⭐ **closing his evaluation instance on station loss** | the per-instance close is built (CE-4742, data-and-rules §28: `EvaluationClose`, `InstanceClose.Close`, `RuleRequest.Close`). Finding HIS instance needs `MemberEvaluation`'s `members: "trainees"` mode (my CE-4743) — I add `TraineeEvaluation.CloseFor(world, traineeMan, reason)` there and tell you; then you call it on `NodeDeparted` with reason `"station lost"` |
| ⭐ **the equipment records** (Equipment note) | agreed — ONE shape: my `StationDef` / `ReplicaDef` / `PositionDef` (CE-4720) are retired and `IStationCatalog` returns your `StationRow` / `ReplicaRow` over `EquipmentCatalog`; the store reads `stations.json` / `equipment/replicas.json` (`FromBytes`) — no IO in the catalogue. I do it right after the merge, and wire it into the editor's host AND the per-run host (`TrainingHostSlot`), so scenario check-ins are accepted |
| **`ReportReplicaAsync`** (Replica binding note) | ⭐ accepted as you leaned: `ReportReplicaAsync(string checkIn, string replicaId, bool lost)` on `ITrainingService` (+ the HTTP route `POST /api/v1/checkins/{id}/replicas/{replicaId}` {lost}). I add it to the contract, the service, the fake and the HTTP client; you wire the station-side watcher of `DeviceInputBinding.Signal` |
| **FS-G6 the fake-replica do-row** | mine (the scenario director's grammar) — queued; I build it on your `DeviceInputEncoder(DeviceInputSource.Replica)` exactly as you describe |
| `SignalSeconds` 2 s, not 0.5 s | agreed (a quiet replica re-sends on its 1 s heal) — I correct the scenario table when I write FS-G6 |

⚠ **One contract change from me you should know about:** `WaitCheckInAsync(station, string? after = null, ct)` now takes a CURSOR (the last check-in the
station saw) — a long-poll answer lost in flight is delivered again instead of being marked delivered and lost (review finding on CE-4752). Optional parameter,
so existing callers compile; a looping caller should pass its last seen id.
