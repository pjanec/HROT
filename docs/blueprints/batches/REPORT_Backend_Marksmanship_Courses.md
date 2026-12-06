<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Courses.md — the dispatch (scope frozen at 628a518b50)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §18.1 CH-1, §18.2 CH-3a, §19.1 CH-2, §20.1 CH-3b: every as-built and deviation
  - NOTE_Backend_To_Ui_Marksmanship_H3.md — H-3 handed to ui
-->
# REPORT — backend: marksmanship courses (CH-1, CH-2, CH-3a/b, H-3)

Built on `backend`. Builds were done by the Sonnet worker; Opus designed and reviewed.

## 1. Items

| item | commits | as built |
|---|---|---|
| ShotIndex for ui | `1d01fc630` | `AimedShot.ShotIndex` |
| CH-1 (CE-4800): the measures | `0b5be3195` | §18.1: TargetScore, Dispersion, MissBias, ReactionTime + the `lastAttempt.indicator(<id>)` grammar |
| CH-3a: M-1 / M-2 (+ `RoundsFired`, `Hits`) | `a84d98bc0` | §18.2 |
| H-3 → ui | NOTE | [NOTE_Backend_To_Ui_Marksmanship_H3.md](NOTE_Backend_To_Ui_Marksmanship_H3.md) |
| CH-2 (CE-4803): courses as episodes | `3f252b2a7`, `24ff34a27`, `2c75a1ab6` | §19.1: `CourseDefinition` (174), `CourseProgress` (175), `CourseSystem`, the `CloseInstance` verb, member close via one shared `TraineeEvaluation` lookup, site isolation |
| CH-3b (CE-4804): plan + M-3…M-6 | `c87467ad9` | §20.1: plan `mk-basic`, M-3 / M-6 rehearsals with GO + NO-GO, M-5 positions, `tr-mk-plan-*` |

## 2. Scenarios and their expect rows

| scenario | judges |
|---|---|
| `mk-measures` | each measure's value on scripted shots |
| `mk-grouping-25` (M-1) · `mk-kd-100` (M-2) | rounds, group, bias, score 87 |
| `mk-field-fire` (M-4) · `mk-two-lanes` · `mk-course-swap` | course ends itself; two lanes isolated (both filters off ⇒ red); swap |
| `rehearsal/…/mk-basic-check` + `-nogo` (M-3) | 34 / 37 mm ⇒ GO, level 1, M-4 open · 34 / 84 mm ⇒ NO-GO, no level |
| `rehearsal/…/mk-qualification` + `-nogo` (M-6) | GO · 4 / 8 hits ⇒ NO-GO |
| `training/…/mk-positions` (M-5) | hits 2 / 1 / 2 per block, rounds 6, each cue once, each stance reached, course ends, step M-5 |
| `tr-mk-plan-unlock` · `-retraining` · `-nogo-cooldown` | M-1 GO ⇒ M-2 open; M-3 GO ⇒ level 2; NO-GO ⇒ refused until cool-down + re-training |

## 3. Gates (rule 8)

| gate | result |
|---|---|
| `scenario-regression.sh`, 36 scenarios (8 new + mk + `tr-nav-*` + `tr-episode-*`), `NO_BUILD=1` | 35 / 36 — red: `tr-episode-seek`, red identically at base `8d202517` |
| same, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` (8 new + field-fire, two-lanes, swap) | 11 / 11 |
| same, `LC_ALL=cs_CZ.UTF-8` (8 new) | 8 / 8 |
| CH-1 / CH-2 unit rails | as per §18.1 / §19.1 (built per slice, red-proved) |
| R-4309 1 / 4 / 8 threads (`stepped-hash --verify mk-qualification`) | ⚠ NOT equal — pre-existing for every live episode, [CE-3516](../Blueprint_Issues_Tracker.md) |
| `tracker-counts.py --check` | OK |
| Mermaid in the design | 27 / 27 parse |

Red at base, not caused by this work: `TheTrainingFlowTests` 16 / 33 ([CE-3515](../Blueprint_Issues_Tracker.md)) · `tr-episode-seek` · 12 Toolkits and 9 SimHost reds (base) · `UtmEverywhereTests` (local only).

## 4. Ids allocated

CE-3515 (TrainingFlowTests red at base), CE-3516 (live episodes not thread-count deterministic) · components 174 `CourseDefinition`, 175 `CourseProgress` · TKB type 8803 (course controller).

## 5. Open

- CE-3516: live episodes differ at 1 / 4 / 8 threads. Must be fixed before R-4309 can be claimed for any course.
- Per-position Steadiness (M-5): no stance record feeds it yet.
- A shot cue's `by` resolves unit names only (ui grammar gap).
- CE-4797: a dev machine with an existing `data/shared/training/trainees/` copies the three trainee files, the plans and the macros by hand.
