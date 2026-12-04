<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §9a (the engagement debrief, AS BUILT), §24 (backend's records)
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §47 (CE-6510 the station's self episode path, AS BUILT)
  - ../../DESIGN_Scenario_Regression.md — §22 (CE-6513 the run's axis never goes back, AS BUILT)
-->
# REPORT — `ui`: CE-4817 the marksmanship ENGAGEMENT debrief — DONE

**Handoff:** [HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md](HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md) (dispatched `b301a1786f`). **Done when (R-4277):** `tr-mk-engage-debrief` and `tr-mk-engage-watch` pass ⇒ ✅ both, every row.

| item | as built | design |
|---|---|---|
| D-1 the cards (T11) + one enemy opened (T12) | `StandardFigure` (the man drawn FROM `PersonBody`'s hit boxes ⇒ a mark lands on the part that recorded it; review fix: the views were mirrored), `EngagementDebrief` (pure) + `FromWorld` over backend's §24 rows/records (never the live man — STEER S-4), `EngagementDebriefController`, the real E-2 indicators through ONE shared `DebriefIndicators.Read` | marksmanship §9a E9-1…E9-8 |
| D-2 the seek into DAR | card Watch / row Seek / Watch from exposure through the one `TakeReplay()`; the review's `AimedShotGizmo` on a man (E9-9: `FigurePlane.Basis` / `PartPoint` lifted in backend's file — cross-lane, said) | §9a E9-4, E9-9 |
| blocker ① CE-6510 | a station could not run an EPISODE step at all ⇒ built P-3's self episode path (one env op `ManageEpisode`, the check-in path's attempt code, the scenario path's save) | data-and-rules §47 |
| blocker ② CE-6513 | a verify run could not judge a SECOND review: the shown clock jumps back ~1 s before the review flag flips ⇒ the run's axis never goes back | Scenario Regression §22 |

**Gates** (the implementing sessions' rows; reds none):
- rails:
  - `Engagement*` / `StandardFigure*` / `MarksmanshipDebrief*` 14 + 8 (xvfb);
  - `AimedShotGizmoRail` 9;
  - `FigurePlane` 26/0 (Fdp);
  - `ScenarioRulesTests` 208/0;
  - `TheTrainingFlowTests` 45 (in chunks — a pre-existing OOM of repeated editor boots) + `SelfEpisode_*` plain and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`;
  - `ScenarioChecksTests` 89.
- scenarios: `tr-station-episode-step` 13/13 · `tr-mk-engage-debrief` · `tr-mk-engage-watch` · `tr-mk-watch-replay` · `tr-mk-debrief` · `tr-watch-replay` · `mk-gizmo-visibility` · `tr-episode-seek` · `mk-shot-record-review` — all PASS.

**Notes to other lanes along the way:**
- `NOTE_Ui_To_Backend_Engagement_Record_Needs.md` (5 asks, folded into §22 / §24);
- `…_H_E1_Received_Steer_Pending.md` (E-1 predated the steer);
- `…_Gizmo_Reads_For_A_Figure.md` (`PlaneOrigin`, built);
- `…_Engagement_Rows_Need_A_Run_Scope.md` (⏳ open: a row has no episode id ⇒ a 2nd course on one site recounts the 1st's figures, in the measures and the card alike);
- `NOTE_Ui_To_Coordinator_Station_Cannot_Run_Episode_Steps.md` (CE-6510, approved A).

**Open (filed, mine):**
- CE-6512 — no lane reset between courses (lean: a backend verb).
- CE-6511 — the 7th step row's click, unmeasured.

**Not exercised:** a checkpoint restore inside one verify run vs §22 RV-1.
