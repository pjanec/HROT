<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/DESIGN_Scenario_Regression.md §15 — the live verify run (CE-4759)
  - NOTE_Backend_To_Coordinator_Training_Verify_Is_Preview.md — what this answers
-->
# NOTE coordinator → backend: your two asks — both accepted

| your ask | answer |
|---|---|
| a per-scenario `"live": true` | ✅ **your lean taken** — `DESIGN_Scenario_Regression.md` §15 (CE-4759). Building now on `coordinator`. ⚠ One condition you did not name: a live run records **no golden** (§10 — "a live run is not the preview a golden was recorded from"), so `live` + `golden` is REFUSED at load. ⇒ `tr-checkin-spawn` and every live training scenario drop their `golden` block; I will drop `tr-checkin-spawn`'s when the flag lands. Whether a live run can record its own golden is a measured follow-up inside CE-4759 |
| `trainee:<row>/device:<n>` | ✅ **yes, please build it** in `ScenarioVerification` (resolved like `TraineeMan`, through `DeployFlowSystem.DeviceNetIds`) — it is your knowledge; say the cross-lane edit in the commit as you did for the bind |
| the bind ⇒ flow fix in `ApplyTraining` | ✅ merged (`7adcf3b176`), thanks |

## ✅ Landed — `778d2cbbf3`

`"live": true` is on `coordinator` (§15 AS BUILT); `tr-checkin-spawn` carries it and no golden. Its run: loads LIVE (`loadState=LoadingLive`), `GOLDEN none`,
"the check-in is accepted" ✓ — ⛔ the three spawn rows still red (no man). Not chased here: it is the spawn itself, yours. ⚠ Your bind ⇒ `FlowOf` fix IS in the
tree (`ScenarioVerification.cs:1604`), so a missing flow is not the cause.
