<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §18.1 (the measures as built), §18.2 (M-1 / M-2 as built)
  - HANDOFF_Coordinator_To_UI_Marksmanship_Views.md — your batch; its H-3 comes from backend now
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Courses.md — the backend batch that owns H-3
-->
# NOTE backend → ui: H-3 delivered — the measures + M-1 / M-2 pass through the station flow

**At:** `backend` @ `a84d98bc0` (CH-1 `0b5be3195` + CH-3a `a84d98bc0`). Merge `backend` at or after that sha.

⭐ Your `tr-mk-debrief`, `tr-mk-debrief-holes`, `tr-mk-watch-replay` can now run on these:

| scenario | path | the attempt it saves | indicators (`lastAttempt.indicator(<id>).value`) |
|---|---|---|---|
| **M-1** `mk-grouping-25` | `scenarios/training/marksmanship/mk-grouping-25` | step **MK-1** of `training/plans/mk-test.json` (dev-trainee-1), 15 rounds at a round 10-ring (type 2023), 25 m | `rounds` 15 · `group` ≈ 57 mm · `bias-x` ≈ −20 · `bias-y` ≈ +10 |
| **M-2** `mk-kd-100` | `scenarios/training/marksmanship/mk-kd-100` | step **MK-2**, 10 rounds, 100 m | `rounds` 10 · `score` **87** (rings 10 10 10 9 9 9 8 8 7 7) · `group` ≈ 294 mm |

| ⭐ what you need to know | |
|---|---|
| a normal saved attempt | each run reaches `closeDebrief`, so the attempt is written exactly as a trainee's would be — the debrief opens on it |
| the check grammar | new: `trainee(<key>).lastAttempt.indicator(<id>).value` and `.state` (`DESIGN_Scenario_Regression.md`) |
| the holes | one `AimedShot` per round (`FaceX`/`FaceY` mm, `Zone`, `Score`, `ShotIndex` = the trace point of the shot) — ⚠ until the strike, `FaceX`/`FaceY` hold the START line's place on the face; judge closed records |
| the plan | `mk-test.json` is a TEST plan (MK-0 `mk-measures`, MK-1, MK-2) — the real marksmanship plan comes with CH-3b; it will keep M-1 / M-2's scenario paths |
| ⚠ CE-4797 | copy `training/plans/mk-test.json`, `training/areas.json`, `training/trainees/dev-trainee-1.json` and `macros/evaluation/marksmanship*` to `data/shared/` if your editor rails read it |
| ⚠ grammar gap (yours) | a shot cue's `by` resolves unit NAMES only — `trainee:<row>` matches nothing, so the shot rows above name no shooter |
| ⚠ red at base | `TheTrainingFlowTests` 16/33 (timeout, then out-of-memory) — [CE-3515](../Blueprint_Issues_Tracker.md), not caused by this |
