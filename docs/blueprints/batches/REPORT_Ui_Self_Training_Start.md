<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file (short)
related-designs:
  - HANDOFF_Coordinator_To_UI_Self_Training_Start.md — the batch this reports (CE-4814, dispatched 3a4e66636f)
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a.5 (ST-1…ST-6, AS BUILT)
-->
# REPORT — `ui`: CE-4814 start self-training from the idle Start surface — DONE

| item | what | proof | commits |
|---|---|---|---|
| **S-1** | `Self-training…` (`training.self`) registered INSIDE the shared `ScenarioMenuCommands.Register` (so every Start surface has it, greyed with its reason where no station is passed); the editor binds seat 1 to the desk by node, else the first self-training desk (`StationPick.Desk`); blue person-rifle icon; an enabled-button tooltip path added to the Start surface | `tr-start-self-training` ✅ · Start-screen rails · desk-pick unit tests | `d756523e43` |
| **S-2** | the two real font-coverage reds: `📐` in `BasicVehicleSop.cs:131` → words (cross-lane, behaviors); 9 badge codepoints into `EditorFontService.NamedIconRanges` | `EditorFontCoverageTests` 4/4 (red-proved) · a node-badge frame rail | `6b99c9b39a` |
| **S-3** | the frame rails draw with the editor's fonts (`UiFrameSession` → `EditorFontService.Initialize`, the ONE loader): `—` / `⇒` render | 4 rails re-baselined to measured real-font pixel counts (reason in each message) | `0427424df3` |
| grammar | `{"ui": {"command": "<id>"}}` invokes a registered shell command over the existing `/editor/commands/{id}/invoke` path — needed to reach Idle from a scenario | `ScenarioChecksTests` + `TheCommandUiRowTests` | `0f1acf6f03` |
| **ST-6** | `Close the station` on T1 — the way back to the Start surface (`TrainingSeats.Close(n)`, `ITrainingStation.CloseStation()`); log-out returns to T1 for the next trainee | `tr-start-self-training` (log-out ⇒ T1; Close ⇒ Start surface; close before log-in) · frame rail (red-proved) | `88e6ec2e81` |

**The acceptance, as met:**
- *"log out ⇒ the Start surface again"* (the handoff) became **log out ⇒ T1; Close the station ⇒ the Start surface** (§19a.5 ST-6).
- Measured, after log-out seat 1's flow still exists, so T1 is the right next screen for the next trainee. Nothing on T1 led back, which was also a trap BEFORE a log-in.
- `Self-training…` lives under `File/` (drawn only while Idle), not `Run/`: the Start surface draws buttons in menu order, so `Run/…` would land after Exit.

**Found:**
- CE-6509: `OneWindowPerProcessTests` is red only in the full Presentation frame-rail sweep (likely test order).
- A full base sweep of `Hrot.Presentation.Tests` aborts the test host (the CE-084 family).

**Gates (last runs):**
- `tr-start-self-training` and `tr-station-screens` pass.
- `TrainingStationScreensFrameRail` 9/0, `TheTrainingSeatsTests` 6/0, `TheTrainingFlowTests.Station_*` 6/0, `ScenarioChecksTests` 81/0.
- `EditorFontCoverageTests` 4/4.
- The whole `TheTrainingFlowTests` class was not run (CE-3515, red at base).
