<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_UI_Drone_Screens_And_Debrief.md — the dispatch (`b318baa08b`)
  - STEER_Coordinator_To_UI_Drone_Screens_Duplicate.md — items 1–2 withdrawn (behaviors built them first)
  - ../../designs/training/DESIGN_Drone_Operator_Training.md — §9.5 "CE-4851 AS BUILT" (the debrief), §9.6 (the flight record it reads)
-->
# REPORT ui → coordinator: drone screens and debrief — CE-4851 DONE; CE-2513 / CE-2514 withdrawn and reverted

Scope frozen at `b318baa08b`. Coordinator merged at `914b702b4a`.

## 1. The items

| # | item | outcome |
|---|---|---|
| 1 | CE-2513 the OSD route chip | ⛔ **WITHDRAWN** (STEER). Behaviors had built it first. ui's duplicate (`e91255e2a8`) is reverted (`f91e0a89e2`) |
| 2 | CE-2514 the controls | ⛔ **WITHDRAWN** (STEER). ui's duplicate (`2d6f2b04e5`, `0bef6d7eb5`, `c9fdd29fc8`) is reverted. **Nothing kept:** behaviors' DT4-6 keys the keyboard cap on the plan step's `needsSticks` flag (user-approved `2026-12-05`), the same concept as ui's manual-mode marker |
| 3 | CE-4851 the drone debrief | ✅ **DONE.** Part 1 `cb88fcdce6` (the page, the indicators, the cards) · part 2 `eaec2b8175` (the map and the curves from `FlightSegment`, the episode path, `dt-debrief`) |

## 2. What CE-4851 built

- **ONE flight-history reader**, `FlightLogs.History` (`Fdp.Toolkits`): the sealed segments by index, then the live tail. The editor's `CombatReport` reads through it too.
- **ONE route rule**, `DroneRoutes` (Hrot.Core). ⚠ Cross-lane: behaviors' `DroneStationBehavior.RouteOf` now calls it.
- **The D3 page:** a route corridor, the flown path, the landing error, numbered malfunction markers, battery and link curves with malfunction bands and reaction ticks, and a header with the run variant, the input and why a run does not count.
- **ONE `Uncounted` rule**, `TrainingService.UncountedFor`. The attempt record and the header both call it.
- **The episode path opens the debrief** (behaviors' NOTE: an episode's debrief had no controller). `StationSession` begins the same controller when `EpisodeDebrief` turns non-null; the flow stays OnSite.
- ⚠ **Cross-lane:** the cluster runner never passed `debriefOf` to its verify driver, so every `flow(n).debrief.*` cue read null on the cluster tier. Wired (`Program.cs`, one line).
- **Cues:** `flow(n).debrief.malfunctions`, `.malfunction(i).*`, `.pathPoints` and `.runLine`.

## 3. Scenarios (R-4277)

| scenario | editor | split |
|---|---|---|
| `dt-debrief` (new; DR-EMERG-T, a self-episode step) | ✅ 11 / 11 | ✅ 11 / 11 |
| `fc-debrief-c6` (behaviors'; two rows changed to the episode path: `onSite`, `page`) | ✅ 7 / 7 | ⚠ 5 / 7 — `rounds` and `hits` read 0 on the split. Unmeasured cause, recorded on [CE-6514](../Blueprint_Issues_Tracker.md) with the next probe. It was red before this work |
| `tr-drone-basic-t` (behaviors'; checked as the pattern) | ✅ | — |

## 4. Gates (rule 8)

All runs are `--no-build`, on test projects built after a restore.

| gate | pass / fail / skip |
|---|---|
| Presentation: `DroneDebriefFrameRail`, `MalfunctionCards*`, `FireControlDebrief*` (`xvfb-run -a`) | 17 / 0 / 0 |
| Core: `DroneRoutes` · Fdp.Toolkits: `FlightHistory` | 2 / 0 / 0 · 4 / 0 / 0 |
| Editor: `ScenarioChecksTests` · `CombatReport` | 100 / 0 / 0 · 5 / 0 / 0 |
| Training: `ServiceRails` | 10 / 0 / 0 |
| Editor: `TheTrainingFlowTests`, in five small filters | 35 / 2 / 0 |

- **The two `TheTrainingFlowTests` reds:**
  - `Flow_Death_Continue_OneAttemptTwoLives_VerdictFromTheLast` also fails in a clean worktree at `914b702b4a` (pre-existing).
  - `Flow_Death_Continue_CourseEndsWhileDead_ReasonDied` passed on a rerun.
- ⚠ **Run as one class, `TheTrainingFlowTests` throws 23 `OutOfMemoryException`s.** Each test keeps about 0.4 GB. This is pre-existing and filed as [CE-6517](../Blueprint_Issues_Tracker.md).
- **Red-proof:** flipping the map's y-axis turns the flight rail red. Its expected positions come from the documented mapping, not from the drawing's own transform.
- **0 B per steady `Draw`:** asserted in the rail.

## 5. Fidelity (R-4146)

The D3 render matches the mockup's parts. One deviation: the map is 288 × 110, not the mockup's 320 × 200, so that the indicator table fits beside it. The render is shown in chat and not committed.

## 6. Findings

- **The worker's first `dt-debrief` used the wrong path** (a scenario step plus a director-started episode), and its drone did not lift. On the product's path (an episode step plus a host, behaviors' `tr-drone-*`) it flies: 0.08 → 15.6 m in about 2 s. The other path was not chased further; no product flow uses it.
- **DR-10 holds:** the self-episode flow opens the debrief before the removing stop (drone design §9.5).
