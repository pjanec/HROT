<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Marksmanship_Views.md — the batch this reports (scope frozen at 85ba2f638e)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §5b U-1, §5c U-4, §5d U-3, §5e U-2 (each with its as-built)
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a.3 the rack pick (found by this batch, user-approved)
-->
# REPORT — `ui`: the marksmanship VIEWS batch — DONE

**From** `ui`, 2026-12-02 · **Handoff** [HANDOFF_Coordinator_To_UI_Marksmanship_Views.md](HANDOFF_Coordinator_To_UI_Marksmanship_Views.md) · **Final commit** `ea1e9732f0`

## The items — each DONE by its scenarios (R-4277)

| item | what | scenarios (pass) | key commits |
|---|---|---|---|
| **U-1** [CE-4806](../Blueprint_Issues_Tracker.md) | targets in 3-D: stands, ONE face picture per type drawn from its zones, the Targets gallery group, placing from the picker in a scenario | `mk-targets-placed` | `d453381815` `1624df7450` `3139bbfc2c` |
| **U-2** [CE-4805](../Blueprint_Issues_Tracker.md) | the marksmanship DEBRIEF: controller per type (registry, generic fallback), overview with the indicator table, target view zoomed to the group (sharp face, numbered holes, group circle, Show aim), shot card | `tr-mk-debrief` (87 points, 10 holes, indicators, states) · `tr-mk-debrief-holes` (15 holes ± 2 px, both views) | `478ee2914e` `6f4da4f9ae` `6fd84bcdd2` `250d85077c` `ea1e9732f0` |
| **U-3** [CE-4807](../Blueprint_Issues_Tracker.md) | the `AimedShotGizmo`: hidden for a live trainee, shown in review; reads backend's `ShotIndex` | `mk-gizmo-visibility` · the review-holes proof inside `tr-mk-debrief` | `8c6854e2c5` `250d85077c` |
| **U-4** [CE-4808](../Blueprint_Issues_Tracker.md) | Watch replay (run, string, shot) through the cluster's During Action Review; Back returns to the same debrief state | `tr-watch-replay` · `tr-mk-watch-replay` (opens at the shot − 2 s ± 0.02) | `7241ede654` `3248e92c93` `ea1e9732f0` |

Kept green: `tr-station-screens`, `tr-watch-replay`, `mk-grouping-25`, `mk-kd-100`, `TrainingStationScreensFrameRail`, `TheTrainingFlowTests.Station_*`.

## Found by this batch

| finding | where it went |
|---|---|
| ⭐ a self-trainee spawned with NO device: T1 never had the rack pick (stations design `:63`) | 🔒 user approved → built: trainee §19a.3, `ea1e9732f0` (T1 rack list, ticks ride every self check-in, one `DevicesOf` for both modes; `StationDef.Rack` / `ReplicaDef.Name` — cross-lane, named in the commit) |
| the entity index changed under a UI-thread query during a REVIEW restore (`QueryCandidateIndex.Build:64`) | [NOTE_Ui_To_Backend_Review_Restore_Query_Race.md](NOTE_Ui_To_Backend_Review_Restore_Query_Race.md); the verify run no longer reads event rows in review (correct on its own: no double count) |
| T3 rows were addressed by INDEX, but the recommender orders them ⇒ scenarios clicked the wrong step silently | rows are `##ts_step_<stepId>` now; three scenarios migrated |
| a windowed scenario with `live: true` stalls in the load ("no progress for 30 s") | not needed by the self path; ⏳ ui to file a tracker row |
| a review freezes / regresses the verify run's clock | the do-row `after` + `frames`, and standing / regressing frames are sampled (`3248e92c93`) |
| the wide nightly set: 18 reds, all pre-existing at `e4fde490ef` | [NOTE_Ui_To_All_Lanes_Wide_Scenario_Reds_2026_12_02.md](NOTE_Ui_To_All_Lanes_Wide_Scenario_Reds_2026_12_02.md) |
| `AimedShot` had no shot index | asked backend → `ShotIndex` (`1d01fc6307`), now read by the gizmo and the debrief |

## Gate table (the last run of each, `--no-build` after one build of the TEST project)

| gate | result |
|---|---|
| `Hrot.Presentation.Tests` — `MarksmanshipDebrief*`, `AimedShotGizmo*`, `TrainingStationScreensFrameRail` (+ T1b / T4), `TargetFace*`, `LayerControlGizmoTests` (xvfb) | 22 / 0 |
| `Hrot.Editor.Tests` — `ScenarioChecksTests`, `Station_*`, `Flow_SelfRun*`, `Flow_PassesTheReplicasAsDevices` | 87 / 0 |
| `Hrot.Training.Tests` — `EquipmentRails` | 25 / 0 |
| `TheTrainingFlowTests` (whole class) | not run — red at base, CE-3515 (OOM) |
| red-proofs | hole pixels (twice), sharp texture, review-row guard, T1b submit — each restored, touched, rebuilt green |

## Deviations (each folded into its design)

- U-2: the T6 frame IS the shared `DebriefParts`; the controller has no `IsDone` (§5e U2-1). No scroll-zoom / drag-pan; ring digits use the 5×7 pixel font.
- One target ⇒ NEXT / PREVIOUS step through the SHOTS on the card.
- The three `tr-mk-*` scenarios were written by a scratch generator not kept in the repo: edit them by hand.
