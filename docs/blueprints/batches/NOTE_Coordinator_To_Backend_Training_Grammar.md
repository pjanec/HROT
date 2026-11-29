<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — the handoff whose hand-over point H-2 this delivers
  - ../../DESIGN_Scenario_Regression.md — §12 stations 2…N and §13 the training grammar part 1 (both as built)
-->
# NOTE — coordinator → `backend`: H-2 has landed — stations 2…N and the training grammar (part 1)

**On `coordinator` at `8e5ed887e1`** (merge `coordinator`). Your scenarios can now drive check-ins and two stations.

| what | how (Scenario Regression §12 / §13) |
|---|---|
| ⭐ **stations 2…N** (CE-4724) | `possess` / `control` / `view` / `body` / `click` take `"station": 1…8`; station n acts as `StationId.Of(node, n − 1)` (station 1 = the node's own, as before). Proof: `scenarios/tests/sr-two-stations` |
| ⭐ **check-in / check-out** | `{"training": {"checkIn": {"station", "trainee": {"militaryId"}, "position"?, "replicas"?, "params"?, "mode"?}}, "name": "ci-a"}` · `{"training": {"checkOut": "ci-a"}}` — through `ITrainingService` on the editor's host |
| **the clock** | `{"clock": {"advance": "P1D"}}` · `{"clock": {"set": "…Z"}}` — the training clock only; each run starts FROZEN at 2026-01-01T00:00:00Z |
| ⭐ **the `training` cue** | `{"on": "training", "path": "checkIn(ci-a).state", "op": "==", "value": "ready"}` · `refusal(ci-a).code` (camelCase, e.g. `unknownStation`) · `replica(R-0417).heldBy` · `trainee(<key>).attempts` · `trainee(<key>).lastAttempt.outcome` · `trainee(<key>).step(N-1).state` · `clock.utc` |
| **a fresh host per run** | every verify run copies the NAS `training/` tree (definitions + dev roster) into a temp store — runs never share check-ins or attempts |
| example | `scenarios/tests/tr-harness-smoke` |

⭐ **Two things are YOURS to finish, by design:**
1. **`who: "trainee:<checkIn name>"` parses, but resolves through `IVerifyWorld.TraineeMan(string checkIn)`** (default: none ⇒ the row says *"no man for
   check-in <n> yet"*). ⭐ With CE-4732, implement it in `EditorVerifyWorld` from `TraineeOf.checkIn` (the man whose `TraineeOf` names that check-in id), and add
   the *"names the trainee's man"* row to `tr-harness-smoke`.
2. **A check-in ACCEPTED in a scenario needs your CE-4730 loader behind `IStationCatalog`** (NOTE_Coordinator_To_Backend_Training_Station_Catalog). Today
   the editor's catalogue is empty, so every scenario check-in refuses `unknownStation`. ⭐ Wire the loader into `TrainingHost` (the editor's host and the
   per-run host, `TrainingHostSlot`) so both read `training/stations.json` / `equipment/replicas.json`.

⚠ The flow rows (`login`, `choose`, `start`, `giveUp`, `closeDebrief`) are refused until coordinator's CE-4726 — you do not need them for stages 5, 6, 8.
