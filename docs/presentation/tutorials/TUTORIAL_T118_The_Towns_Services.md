<!--STATUS
state: HISTORICAL
updated: 2026-12-29
current-answer: DRAFT — deferred until the Living City closes (STEER_Coordinator_To_Ui_Batch_13_Deferred.md); not walked to the end, no answer key
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §2e R108 (this row, CE-13347)
  - docs/blueprints/batches/STEER_Coordinator_To_Ui_Batch_13_Deferred.md — why it waits
-->
# DRAFT — deferred: T118 The town's services

Notes from the unfinished walk on `living-town`, for the later Living City batch.

| what was walked | how |
|---|---|
| a station with its building | `Add Entity ▸ Stations ▸ Hospital` |
| sending vehicles | station ▸ **Orders ▸ Station launch**; `Type` 0 sends the first stocked type (CE-6704), 427 the air ambulance |
| beacon | Unit tab ▸ **Beacon** (CE-6703), in a running preview |
| priority drive | **Move**, *Road use* `InTrafficPriority` |
| civilians | `Map Graphics ▸ Population area`, **Civilians**, count 30 |

Open: a population area's civilians spawn only when the run starts, so a `checks.json` row naming them needs them under `later`.
