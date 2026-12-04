<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Engagement.md — the dispatch (scope frozen at b301a1786f; started f5f44d189)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §22 E-1, §23 E-2 / E-3 AS BUILT; §20.1 the M-6 correction
  - NOTE_Backend_To_Ui_Engagement_E1_Built.md · NOTE_Backend_To_Ui_Engagement_E2_E3_Built.md — H-E1 and the follow-up to ui
-->
# REPORT — backend: marksmanship ENGAGEMENT, the simulation side (CE-4809)

Built on `backend` (started `f5f44d189`, coordinator `1166b3033` merged). The Sonnet worker built; Opus designed (§22, §23) and reviewed.

## 1. Items

| item | commit | as built |
|---|---|---|
| E-1 the `AimedShot` for a figure | `4d73cfcdc` | §22: `ClosestFigure` beside `ClosestFace`, `FigurePlane`, `MarkSeq`, `Range` (row field `figureRange`), `FigureScoring` (106), `Engagement.Figures` / `IsNoShoot` (`CivilianFearSystem` routed) |
| H-E1 → ui | `3ecd0bef1` | [NOTE](NOTE_Backend_To_Ui_Engagement_E1_Built.md) |
| E-2 exposure + seven indicators | `f8610eca6` | §23: `FigureExposure` (105), `FigureExposureSystem` (serial, PostSimulation, 0 B steady), `EngagementMeasures` |
| E-3 the family | `95ce60fc2` | §23: course `mk-engage-patrol`, evaluation `marksmanship-engage`, plan part `p3` / M-7, level 3 in `areas.json`; ⭐ fixes CE-3521 |
| → ui | `cbe8fff48` | [NOTE](NOTE_Backend_To_Ui_Engagement_E2_E3_Built.md) |
| coordinator STEER: records outlive the course | `7cd95940b` (§24 designed), `12733b562` (built) | §24: the mark copied onto `AimedShot` + `PlaneOrigin` (`MarkSeq` removed); `EngagementFigure` rows (104; `FigureExposure` 105 retired) written live by `EngagementFigureSystem`; measures read rows + records only; the `figure` cue; [NOTE ui](NOTE_Backend_To_Ui_Engagement_Steer_Designed.md) |

## 2. Scenarios and their expect rows

| scenario | judges |
|---|---|
| `tests/mk-engage-record` | head hit, torso hit, miss; zone + points; `figureRange` 24.0 m ± 0.1 for the hits (derived: eye 1.7 + 1.0 m muzzle → torso centre 1.18 m) |
| `training/marksmanship/mk-engage-patrol` | GO; every indicator derived from the shot list (row names carry it); the time rows are BOUNDS (≥ 0, ≤ the course-start derivation + 3 ticks of 1/64 s), never fitted |
| `training/marksmanship/mk-engage-civilian-hit` | NO-GO; `NoShootHits == 1` |

## 3. Gates (rule 8)

| gate | result |
|---|---|
| `AimedShotSystemTests` (7 new figure rails + 0 B quiet tick) · catalogue | 19 / 19 · green |
| E-2 Toolkits rails (`FigureExposure` / `AimedShot` / `Engagement`), parallel checks | 23 / 23 |
| SimHost marksmanship (incl. 8 `E2_*`) · Editor `ScenarioChecksTests` + `CombatReportTests` | 33 · 90 passed (after E-1/E-2; ⚠ not rerun after E-3, which changed content only) |
| red-proofs | E-1: `ClosestFigure` forced empty ⇒ `ARoundAtAMan_…` red, 19/19 restored · E-2: `r.Zone is 0 or 1` → `is 0` ⇒ share rail red, 11/11 restored |
| all `mk-*` + `tr-mk-*` + the 3 new (28), `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, 2 shards | 28 / 28 (before the final tolerance-name patch; the two engagement scenarios rerun after it, plain + parallel: PASS) |
| `Hrot.Training.Tests` | 0 failed, 146 passed, 1 skipped |
| `tracker-counts.py --check` | OK |

## 4. Findings

| | |
|---|---|
| ⭐ CE-3521 (FIXED) | M-6 was authored at level 1 (the step table, §2.3 line 126, says level 2) ⇒ an M-6 GO never held level 2 ⇒ `p3` could never open. Found because M-7 was never offered |
| CE-3520 (open) | a figure record's `Range` reads ~0.15 m short on the third round of `mk-engage-record`; cause not found |
| ⚠ unmeasured | after a round passes beside a man, later aims at him missed (torso too); the same head aim as a FIRST round hits. Fits the enemies reacting under fire (designed behaviour); not measured — the checks could not read their stance. The scenarios give each man one kind of round |
| ⚠ `tr-mk-debrief` ⇒ [CE-3522](../Blueprint_Issues_Tracker.md) | red twice, only under load with the `mk-engage-*` scenarios as partners (values off, debrief present); with the base partner set: PASS ×2 at HEAD `736988cd4` and PASS ×2 at base `00d2f1c21` (where two OTHER scenarios failed once) ⇒ load-sensitivity, not an E-1…§24 regression; cause not measured |
| ⚠ the course has no end of its own | a `ScenarioTime` trigger is absolute, not instance-relative ⇒ the host's `episode.stop` or the instructor ends it |
| → ui | no `engagement` debrief controller (D-1, yours); the attempt record has no verdict reason |

## 5. Ids allocated

CE-3520, CE-3521, CE-3522 · components 105 `FigureExposure`, 106 `FigureScoring`. Next free in the backend block: CE-3523.

## 6. Open

CE-4809 stays open for ui's half (CE-4817: `tr-mk-engage-debrief`, the frame rails, the controller). Known reds not caused here: `tr-episode-seek`, `tr-cabin-replay` (CE-4792), `PersonHandsTests.CE3248_AThrow…` (red at `00d2f1c21`).
