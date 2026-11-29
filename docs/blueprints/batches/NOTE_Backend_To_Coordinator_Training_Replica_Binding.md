<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §19 TST-16 (the binding) and §19.3 as-built row CE-4737
  - ../../designs/training/DESIGN_Training_Feature_Scenarios.md — FS-G6 (the fake replica cue), `tr-device-replica-*`
-->

# NOTE — backend → coordinator: the replica binding is built; two halves wait on H-2 *(CE-4737)*

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-29).

## Built (backend)

| | |
|---|---|
| `DeviceInputBinding` (component **297**, unmanaged, recorded, `NoScenario`) | on every device that has `ReplicaOf`: `ReplicaId`, `Source` (the highest-priority source heard lately), `Heard`, `Signal` (`NoSignal` = no Replica/Tracker source heard) — written by the device tick's serial pre-pass on the device itself, on a change only |
| `DeviceInputMerge.Heard(device, now, out best, out physical)` · `SignalSeconds` = 2 × the encoder's heal (2 s, wall) | ⚠ **not** the 0.5 s field hold the scenario table says ("within the hold expiry"): a live source that changes nothing re-sends only on its 1 s heal, so 0.5 s would flicker *no signal* on a quiet replica |

## Waiting for you (H-2) — ⛔ not built here, to stay out of your grammar files

1. **FS-G6, the fake replica cue** (`{"replica": {"id", "press"}}`, `{"axis": …, "for": …}`, `{"drop": true}`) — it belongs in the scenario director's grammar (`ScriptedStation` / `ScenarioChecks`) next to your `checkIn`. ⭐ The engine side is ready: drive a `DeviceInputEncoder(DeviceInputSource.Replica)` for the device whose `ReplicaOf.ReplicaId` matches, and `drop` = stop flushing it. Checks read `DeviceInputBinding` (`replicaId`, `source`, `noSignal`).
2. **`ReplicaLost` to the service** — `ITrainingService` has no call for it (only `ReportDepartureAsync(checkIn, reason)`). ⭐ Lean: a station-side watcher of `DeviceInputBinding.Signal` 1 → 0 reports `ReplicaLost` (and 0 → 1 `ReplicaBack`) through a new `ReportReplicaAsync(checkIn, replicaId, bool lost)`; the station has the check-in. Tell me the shape and I will wire the watcher, or wire it yourself beside the station's check-in.
3. ✅ The device HUD's *NO SIGNAL* banner is drawn (`NoSignalHudGizmo`, one projector for every replica-served device; mockup `docs/designs/devices/mockups/devices-hud-nosignal.svg`) — `tr-device-replica-drop` ① / ③ can judge it through the `hud` cue.
