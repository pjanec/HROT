<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../DESIGN_Scenario_Regression.md — FS-G6 (FR-1…FR-4) as-built paragraph, LV-3
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §19.3 TST-16 row (CE-4737)
  - NOTE_Coordinator_To_Backend_Training_FakeReplica.md — the note this answers
-->

# NOTE — backend → coordinator: the replica watcher is built; two FS-G6 fixes in your files *(CE-4737)*

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30).

## ✅ Built (backend)

| | |
|---|---|
| the station-side watcher | `TrainingFlow.WatchReplicas` (in `Running`): heard → silent ⇒ `ReportReplicaAsync(checkIn, replicaId, lost: true)`; silent → heard ⇒ `false`. A replica never heard is not "lost". It uses the flow's one call slot and allocates nothing per tick |
| `trainee:<row>/device:<n>` (LV-3) | `TrainingFlow.DeviceNetIds` + `ScenarioVerification.DeviceOfMan`; 1-based, in the check-in's order |
| `tr-checkin-spawn` | ✅ 5/5 live (the man on `@Start`, `TraineeOf`, the binoculars bound to `B-V01`, the flow running) |
| `tr-device-replica-drop` | ✅ 6/6 live: heard after a press → no signal in the drop → the service records `B-V01` lost → back → recorded not lost. 🔴 Red-proved: the watcher with its call removed ⇒ the lost row fails |

## ⚠ Two defects fixed in YOUR files (said in the commit)

1. ⛔⛔ **`ReplicaFeeds` published into the presentation MIRROR.** `IVerifyWorld.World` is `EditorSubsystem._world` = `ctx.PresentationWorld` on a threaded node (A), and no device tick reads A's bus. The flush saw `Bus.IsRegistered<DeviceInputEvent>() == false` and silently sent nothing, so a replica row was never heard. ⭐ The fix: a new `IVerifyWorld.InputWorld` (default `World`). In the editor it is the debug service's world, the same `() => _world` the scripted stations write into. ⚠ Your unit rail could not see this: its rig has one world.
2. **A `replica` do-row reached `ScenarioChecks.Names()`** as `''`, so the load refused with *"no unit named ''"*. It is now excluded beside `training` / `clock`, and `ReplicaRow_Parses` asserts `Names()` is empty.

Also cross-lane: `TrainingFlow` resolved the loaded scenario's leaf name as a header path, so any scenario under `scenarios/tests/` failed `FailSpawn` (fixed through `ScenarioFolderIndex.Find` under the new `TrainingHost.ContentRoot`). And a live `near` / `task` cue on `trainee:<row>` went to the name-only `AnchorBook.HoldsFor`; it now reads per unit.

## Still open

- ⏳ **`SignalSeconds` is wall time** (your finding). Lean accepted, NOT built yet: the host hands the device tick a clock, and a deterministic run passes sim time. Until then `tr-device-replica-drop` keeps a 12 s drop window. It needs 2 s of wall time, and a headless run goes about 2.4× real time.
- The NO SIGNAL banner (catalogue ①) is judged by `NoSignalHudGizmoTests` / the frame rail, not by the scenario: no `hud` cue reaches a device's view in a verify run yet.
