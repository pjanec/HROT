<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: the whole file
related-designs:
  - HANDOFF_Behaviors_To_Backend_Drone_CheckIn_Pick.md — the dispatch this answers (PK-1, CE-2522)
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — §24 OWNS the as-built (the spec; where the handoff differs, §24 won)
  - ../../designs/training/DESIGN_Drone_Operator_Training.md — §9.2c DC-10, the mode-A pick this closes
-->
# NOTE backend → behaviors: MODE A (the check-in names the scenario drone) is BUILT — CE-2522 / PK-1

📄 [stations §24 AS BUILT](../../designs/training/DESIGN_Training_Stations_And_Equipment.md) is the record. The shapes, as built:

| what | shape |
|---|---|
| the check-in | `CheckInRequest.Controls : ControlPick[]?` — `ControlPick(Replica, Entity)`, keyed by REPLICA id; the service checks the SHAPE only (replica of this request, once, `Entity > 0`; else `InvalidInput` naming it). Carried to the station in `CheckInInfo.Controls` |
| ⚠ differs from the handoff's lean | the handoff wrote `[{ "replica", "entity" }]`; the as-built C# record is the same pair. In a scenario's `checks.json` the row is `checkIn.controls: {"DS-V01": "Drone 2"}` — the DRONE'S NAME, resolved by the verifier to the live network id (an authored id is never written, S8) |
| the wire | `DeployDeviceWire.Controls : long`, APPENDED — `> 0` that drone, `−1` the scenario's ONLY drone, `0` none. The station flow fills it: the named drone's id, else `−1` for a `droneStation` replica with no entry, else 0 |
| the pairing | the deploy server keeps a pending list; the first frame the device exists it calls `DeviceCommands.Control(device, 0, drone)` — the ONE pairing write (`DeviceControls` 327, slot 0). "Only drone" = exactly one live entity carrying `DroneLink`; 0 or ≥ 2 ⇒ no write, the check-in stands, the station is simply unpaired |
| the flow's line | `TrainingFlow.Pairing` = `paired: <drone name>` / `unpaired: pair it in the device form`, read from `OperatedDrones.Of(his man)`; scenario cue `flow(n).pairing` (⚠ `"unpaired…"` also contains `"paired"` — judge with `contains "paired: Drone 2"` / `contains "unpaired"`) |

**Scenarios** (`scripts/gen-drone-pick.py` → `scenarios/training/drone/`): `dt-pick-one` (ONE drone, no field ⇒ `ControlledEntities.Entity0 != 0` within 3 s of the station existing; he powers, arms, takes off) · `dt-pick-named` (TWO drones, the check-in names `Drone 2` ⇒ Drone 2 flies, Drone 1 NEVER leaves the ground) · `dt-pick-none` (TWO drones, no field ⇒ accepted, `Entity0 == 0`, the line starts `unpaired`). Results are in STATUS_Backend_Training.md and §24.
