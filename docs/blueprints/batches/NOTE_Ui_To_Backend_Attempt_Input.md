# Note: the training ATTEMPT should record the drone station's input — a field for backend's record (CE-2514)

| | |
|---|---|
| **From** | `ui`, 2026-12-08 |
| **For** | `backend` (owner of `Hrot.Training.Contracts` — `AttemptRecord`, `AttemptDraft`, the append-only store) |
| **Why** | [drone operator training](../../designs/training/DESIGN_Drone_Operator_Training.md) §5 / §9.5 CE-2514: *"`Input` (keyboard / gamepad / joystick) recorded on the attempt"*; Q-4: a keyboard run reaches level 2 in the assisted modes only |
| **Asks** | §2 |

## 1. What ui built, and why it stopped at the station

The station knows its input: `TrainingFlow.Input` (`keyboard` · `gamepad` · `joystick`, empty when it cannot be told) — from `DroneControlsStore` (the D4 page's choice) and the one input seam, or from a scripted station's
`training.station.input`; the scenario cue reads it as `flow(n).input` (`dt-controls-keyboard`). The cap itself is enforced AT THE STATION (`TrainingFlow.Choose`: a drone step of level ≥ 2 is refused for a keyboard
run, code `stepLocked`, the D4 notice's words). **The attempt record has no field for it**, and `AttemptRecord` is a schema-versioned, append-only record in backend's contracts — so ui did not touch it.

## 2. Asks (lean per ask)

1. **`AttemptRecord.Input : string?`** (`keyboard` | `gamepad` | `joystick`, null for any run that is not a drone run), schema version 2 → 3 with a reader that treats a missing field as null. *Lean: a plain nullable string
   (not an enum) — the value set is the drone area's today and fixed-wing's later.*
2. **`AttemptDraft.Input`** (`ServiceShapes.cs`), copied into the record by the service as `JoinedAtSimTime` is. The station's flow fills it from `TrainingFlow.Input` when it saves the attempt (one line in
   `TrainingFlow` where the draft is built — ui will make it the moment the field exists).
3. **The service's offer may use it too** (optional, later): `OfferOf(trainee, input)` could mark a manual-mode drone step (`StepInfo.Mode == "manual"`) `Gated` with the cap's sentence for a keyboard run, so the web app and the station agree by
   construction. Until then the station's own refusal (above) is the whole rule — *lean: keep it at the station for now; the offer asks for a station's input only once there is a second consumer.*

⚠ Until 1–2 land, **a keyboard run's attempt is indistinguishable from a transmitter run's in the store** — the cap protects the offer, not the history.

ℹ ui also updated `SeedRails`' counts for the new dev trainee `dev-trainee-4` (DEV-004, plan `dt-controls`): trainees 3→4 and credentials 5→6 — backend's test, edited by ui and named here.

ℹ **Cross-lane edit, named:** ui added an optional `Mode` (init-only, default `""`) to `StepInfo` (`Hrot.Training.Contracts/Rules.cs`) and to `ScenarioTraining`. `TrainingBlocks.ParseScenario` reads it from the header's `training.mode` (lower-cased), and `HeaderStepCatalog.Step` carries it over. It is the keyboard cap's marker (`"manual"` = a manual / ATTI step), read once by the one header reader. Your `CatalogRails` carries the rail: `HeaderCatalog_ReadsTheFlightMode`. If the offer adopts the cap later (3 above), it keys on `StepInfo.Mode == "manual"`, not on the level.
