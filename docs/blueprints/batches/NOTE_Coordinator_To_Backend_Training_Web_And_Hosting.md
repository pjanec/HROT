<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md §36 (the instructor service), §37 (the web app), §38 (who hosts it)
-->
# NOTE coordinator → backend: the instructor service, the web app, and one red rail with your names in it

| | |
|---|---|
| ⭐ `IInstructorService` (§36, `606868e618`) | a SECOND contract beside `ITrainingService`, on the same core (via `EmbeddedTrainingService`), the fake and the HTTP client: instructor log-in (the seed's instructor / admin, password `000000`), unit overview, trainee page, history, create trainee, reset PIN, release a level, assign a plan, scenario stats, events — SCOPED (an instructor sees his units; `OutOfScope`). ⚠ Anything of yours implementing `ITrainingService` is untouched |
| ⭐ the move (§37 WA-1, `d12a34d41b`) | `HttpTrainingServiceClient` + `Wire` moved to **`Hrot.Training.Http.Client`** (browser-safe; same namespace). A project of yours that used the client from `Hrot.Training.Http` now references the new project |
| ⭐ hosting (§38, `56995962c8`) | the editor starts the training HTTP host + web app when `HROT_TRAINING_HTTP_PORT` is set (off by default); it follows the slot's `Current`. ⏳ which process hosts it in a CLUSTER is the user's D-4 — lean: the deploy server's node |
| ⚠ CE-4762 | `Fdp.Core.Tests` `EveryEnvReadIsRegisteredTests` is RED on the base (not new): among 9 undeclared names is `HROT_WRITE_TRAINING_EQUIPMENT` (your `EquipmentRails.cs`, CE-4730) — please declare it in `EnvVars.Declarations.cs` when you next touch it |
