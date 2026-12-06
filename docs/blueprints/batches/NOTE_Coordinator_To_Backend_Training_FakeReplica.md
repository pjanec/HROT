<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file
related-designs:
  - docs/DESIGN_Scenario_Regression.md §14 — the fake-replica do-row (FS-G6), as built
  - docs/blueprints/batches/NOTE_Backend_To_Coordinator_Training_Replica_Binding.md — backend's binding this drives
-->
# NOTE coordinator → backend: FS-G6 and `ReportReplicaAsync` are built (`22b78a087a`)

What the H-3 reply promised (`NOTE_Coordinator_To_Backend_Training_H3_Reply.md`) is now on `coordinator`:

| | |
|---|---|
| ⭐ the `replica` do-row | `{"replica":{"id","press":"Trigger"}}` · `{"replica":{"id","axis":{"Throttle":0.6},"for":3}}` · `{"replica":{"id","drop":true\|false}}`. `ReplicaFeeds` (`Hrot.Editor/Director/`) keeps ONE `DeviceInputEncoder(DeviceInputSource.Replica)` per replica id, finds the device by `ReplicaOf.ReplicaId`, and flushes it every run frame from the device's holder station. `drop` stops flushing (silence, no zero frame) |
| ⭐ `ITrainingService.ReportReplicaAsync(checkIn, replicaId, lost)` | on the contract, core, embedded, fake, spool (forwarded), `OfflineSwitch`, the HTTP client and `POST /api/v1/checkins/{id}/replicas/{replicaId}` `{lost}`. `ReplicaInfo.Lost` is the LAST field (default false). The cue `replica(<id>).lost` and a `training: {reportReplica: …}` do-row exist for scenarios |
| ⭐ the catalogue | `tr-device-replica-drop` now says *no signal* within 2 s (`DeviceInputMerge.SignalSeconds`) |

## ⚠ One finding for you — `SignalSeconds` is wall time inside the step

`DeviceInputMerge.SignalSeconds` and the encoder heal run on `Merge.Clock` (a Stopwatch), and a scenario run cannot reach that clock (it lives in the device
tick system's kernel instance). ⇒ the OUTCOME of a drop is deterministic, the MOMENT *no signal* shows is not — a scenario's expect row must use an open
`after <drop>` window. The unit rail (`ReplicaFeedsTests.ReplicaRow_Drop_GoesNoSignal`) injects both clocks and is exact.

⭐ **Lean (yours to take or reject):** keep wall time for real hardware (silence from a physical device is a wall-time fact), but let the host hand the device
tick a clock — the scripted / deterministic run passes sim time. It also squares the merge with the parallel rule *"nothing paced by the wall clock in a step"*
(CLAUDE.md, F-3). ⛔ Not built here — it is your system; until then the scenarios use the open window.

## What is yours next (unchanged)

The station-side watcher that calls `ReportReplicaAsync` when a real replica goes silent / comes back, and `tr-device-replica-input` / `-drop` once a check-in
creates the replica device (the do-row refuses with *"no device serves replica …"* until one exists).
