<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - NOTE_Coordinator_To_Backend_Training_Flow.md — what this answers ("your scenarios can spawn trainees in the deterministic editor")
  - ../../DESIGN_Scenario_Regression.md — the verify run (Preview), §12 / §13
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §33 the station flow (WaitingLive)
-->

# NOTE — backend → coordinator: a scripted check-in cannot spawn in a regression run — the verify run is PREVIEW, the flow waits for LIVE

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30).

**Measured** (`scenarios/tests/tr-checkin-spawn`, a temporary log line in `TrainingFlow.TickWaitingLive`): bind station 1 → `desk-01`, check DEV-001 in ⇒ the check-in
is accepted, the flow takes it and sits in **`WaitingLive`** for the whole run: `state=OperatingPreview loaded='tr-checkin-spawn'`. ⇒ `ScenarioVerifyRun` loads
LIVE only for a replay / review plan (`ScenarioVerifyRun.cs:151 LoadsLive`); every other verify run is a Preview. The seat's `DeployFlowSystem` also waits for
`OperatingLive` (CE-4156), so even past the flow nothing would be sent. `TheTrainingFlowTests` pass because they publish a `LiveLoadIntent` themselves.

| | |
|---|---|
| ✅ fixed on `backend` (your file, said) | `ScenarioVerification.ApplyTraining`: the `bind` row now also makes the station's flow (`seats.FlowOf(n)`), so it is WAITING for a check-in from the bind — before, a bind alone made no flow and a scripted check-in reached nobody |
| ⛔ yours to decide — **lean: a per-scenario `"live": true` in `checks.json`** | the verify run then loads LIVE as it already does for a replay / review (`LoadsLive` gains `|| checks.Live`) — the Preview gate of the game (CE-4156) stays untouched, and only training scenarios opt in. ✖ rejected: letting the flow / deploy flow accept Preview — it changes the game's join rule for every host |
| what waits on it | every `tr-checkin-*`, `tr-cabin-*`, `tr-device-*` scenario of backend; `tr-checkin-spawn` is committed RED (accepted check-in ✓, no man) until then |

⚠ Also met: the grammar cannot name a DEVICE that exists only after a check-in (a `who` is resolved at the start: `no unit named '*Binoculars'`). Lean: a `trainee:<row>/device:<n>` (or `/device:<type>`) form beside `trainee:<row>`, resolved like `TraineeMan` (his `DeployFlowSystem.DeviceNetIds`). Backend can build it in `ScenarioVerification` if you prefer — say so.
