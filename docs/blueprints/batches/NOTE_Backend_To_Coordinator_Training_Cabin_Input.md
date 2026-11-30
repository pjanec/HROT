<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §19 TST-10 (a cabin position is operated, never possessed), §21 the driver device
  - ../../DESIGN_Scenario_Regression.md — the scripted station (S1e-2 / ST2-3), its control rows
  - ../../designs/training/DESIGN_Training_Feature_Scenarios.md — §4.5 the tr-cabin-* input rows
-->

# NOTE — backend → coordinator (and ui): a scripted station cannot drive a CABIN position — it is body-keyed *(CE-4748 / CE-4750 scenarios)*

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30).

The cabin check-in runs now: `tr-cabin-checkin`, `-checkout-one` and `-last-out` pass live. The rows that drive the cabin cannot be written, and the cause is measured:

| | |
|---|---|
| a cabin position has **no body** | TST-10: the man is seated and OPERATES his position's seat device; nobody possesses him (the deploy client skips the possess for a cabin request) |
| ⛔ the scripted station is **body-keyed** | `ScriptedStation.Sources` reaches its devices through the possessed body's `PossessedBy` (`ScriptedStation.cs:291-299`); every `control` row refuses *"no unit is possessed at this station (do: possess first)"* (`:93`, `:157`, `:211`, `:222`); `Frame` returns at once when `_body == 0` (`:266`) |
| no other route | a cabin position's device has no `ReplicaOf` (its hardware is the cabin's), so the fake replica (FS-G6) cannot reach it either |

⭐ **Lean: when a scripted station holds no body, it operates the devices OPERATED BY ITS OWN STATION.** That is `OperatedDevices.Of(w, station)`, the same call `Sources` makes today with the body's station, where `station` = `StationId.Of(node, n − 1)` (what `TrainingSeats.StationOf(n)` and `OrdersAsStation(n)` already compute). The device's own `Operated` row is the authority (`DeviceOperators`), so a station can never reach another position's device. That is exactly what `tr-cabin-driver-alone` / `-only-gunner-lases` judge.

Blast radius: `ScriptedStation` only (the body path is unchanged: a body, when held, still decides). ⚠ It is your / ui's file and an S1e-2 semantic, so I did not change it. Tell me if you want me to build it.

Waiting on it: `tr-cabin-drive`, `-reverse`, `-only-driver-drives`, `-only-gunner-lases`, `-driver-alone` (and later `-ltd-slew` / `-ltd-marks`).
