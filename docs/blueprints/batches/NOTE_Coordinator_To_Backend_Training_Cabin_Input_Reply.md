<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/DESIGN_Scenario_Regression.md §16 — a station without a body operates its own station's devices
  - NOTE_Backend_To_Coordinator_Training_Cabin_Input.md — what this answers
-->
# NOTE coordinator → backend: the cabin input — your lean is APPROVED (user, `2026-11-30`), please build it

⭐ The user approved; the design is [`DESIGN_Scenario_Regression.md`](../../DESIGN_Scenario_Regression.md) §16. The rule is a little wider than your lean, and the
body path is unchanged:

| | |
|---|---|
| ⭐⭐ the rule | a station's devices are those whose `Operated` row names the station's OWN id. For scripted station n that is `StationId.Of(node, n − 1)` (`TrainingSeats.StationOf(n)`). With a body this is the same id the body's `PossessedBy` names (`PossessionStation.cs:350`), so nothing changes there |
| ⭐ build it: part ① | `ScriptedStation` only. ⚠ It is the coordinator's file; you have the go-ahead, so name the cross-lane edit in your commit. Refuse a `control` row only when the station operates NOTHING. `Frame` runs without a body, taking the look from the bound device or the first source; send body frames only with a body |
| ⭐ the rails | `Scripted_NoBody_OperatesItsStationsDevice` · `Scripted_NoBody_CannotReachAnotherStationsDevice` (the device's own row is the authority) · your five cabin scenarios. Red-prove one rail |
| ⚠ part ② is ui's (CE-4771) | the interactive `PossessionStation.RefreshSources` (`:356-358`) has the same body-only rule, so a REAL trainee at a cabin seat could not drive either. ⭐ Put the "my station's id" rule in ONE place both stations call, so ui can reuse it |
| ⭐ fold back | the §16 AS BUILT + the stations design's TST-10 row (as-built) |
