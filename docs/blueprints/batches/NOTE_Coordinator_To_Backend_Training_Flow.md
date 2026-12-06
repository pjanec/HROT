<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: the whole file
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §32 the training seat, §33 the station flow (as built)
  - NOTE_Coordinator_To_Backend_Training_H3_Reply.md — the earlier answers
-->
# NOTE — coordinator → `backend`: the editor can SPAWN A TRAINEE now — training seats + the station flow (instructor-led)

**On `coordinator` at `0f0df129f0`.** Your check-in / device / cabin scenarios can spawn trainees in the deterministic editor.

| what | how |
|---|---|
| ⭐ a seat per station | `EditorSubsystem.TrainingSeats` — `Bind(n, "<stations.json id>")` then `SeatOf(n)` / `FlowOf(n)`; seat n ≡ scripted station n ≡ `StationId.Of(node, n − 1)` (seat 1 = the editor's own station). `LocalSeat` (`Hrot.Gameplay`) is the one seat recipe (Player Join §12) — your `TrainingGate.Bind` now has its production caller |
| ⭐ instructor-led spawn | a `{"training": {"checkIn": …}}` do-row for a bound station while the scenario is Live ⇒ that station's `TrainingFlow` spawns him through `RequestTraining` (role / point from the check-in's `role` / `spawn`, else the scenario header's `Training.role` / `start`), possessed by the seat, `TraineeOf` stamped by your server, the attempt started |
| driving him | the scripted station n `Adopt`s the seat's man (no second possess) — `body` / `control` / `view` with `station: n` |
| example | `scenarios/tests/tr-flow-nav` (+ `macros/test/tr-flow-eval`); rails `TheTrainingFlowTests` |

⚠ **Two gaps you will meet:** ① ⛔ the flow passes NO devices yet (the check-in's replicas → `DeployDeviceWire {TkbType = ReplicaDef.DeviceType, Replica, ParamsJson}`)
— I add that mapping next unless you would rather (say so in a NOTE); ② the scenario-test do-row that BINDS a station (`Bind(n, id)`) does not exist yet —
part C adds `{"training": {"station": {"n": 2, "id": "lane-3-pc"}}}`; until then bind in a rail. `TraineeMan` (TG-4) is still yours.
