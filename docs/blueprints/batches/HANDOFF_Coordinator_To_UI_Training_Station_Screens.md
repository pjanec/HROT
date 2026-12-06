<!--STATUS
state: LIVE
updated: 2026-12-01
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md — OWNS the screens: §19 the mockups T1–T8 (mockups/training-self-training.svg), §17.4 the HUD bars, §23.2 the ONE station flow
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — OWNS the flow and the service the screens read: §33 the station flow, §36 the instructor service, §44 NotObserved, §45 death, the training cue
  - docs/designs/training/PLAN_Training_Build.md — stage 9 rows CE-4754 / CE-4755
-->
# HANDOFF coordinator → ui: the TRAINEE STATION SCREENS (CE-4754) and the ended phase (CE-4755)

Dispatched at `74846a9938` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only — a later change that INVALIDATES an item ⇒ stop that item and report it.

🔒 **User, `2026-12-01`** (R-4308): *"Otherwise approved"* — the station screens go to ui now.

## What exists — the screens are a VIEW over built machinery

| built (coordinator) | where |
|---|---|
| the ONE station flow per station — `TrainingFlow` (`Idle → Choosing → Briefing → Loading → … → Running → Debriefing → …`), its `Snapshot()` | `Hrot.Editor/Director/TrainingFlow*.cs`; design data-and-rules §33, trainee §23.2 |
| the service the screens read: log-in + PIN lockout, offers per plan (unlocked / locked + why, ★ recommendation with its reason), proficiency, attempts, the debrief draft | `ITrainingService` (embedded + remote, one contract), data-and-rules §23, §36 |
| per-objective GO / NO-GO / **NotObserved** (a late joiner's step — show it as *not observed*, never failed), the attempt's indicators | §44 (`ObjectiveState.NotObserved`, `IndicatorValue.State`) |
| the scripted path that drives all of it headless | the `training` do-rows and cue (`tr-nav-*`, `tr-episode-*` scenarios PASS) |

⭐ **The screens add NO training logic.** Every value on them comes from the flow's snapshot or the service — ⛔ never recomputed in the UI (ruling 9).

## The rows

| row | build | done when |
|---|---|---|
| **CE-4754** | ⭐ **Step 1 — your design:** extend trainee §19 with the as-to-be-built UML (which panel, which host draws it — the Player and the editor's station, one shared panel; what it reads; the input through your InputFrame). The mockups T1–T8 already exist (`mockups/training-self-training.svg`) — ⭐ they are the acceptance spec (R-4138): build to them, check fidelity yourself (R-4146). **Then:** T1 log-in · T2 skill areas · T3 the plan (★ the recommendation and its reason) · T4 briefing · T5 the run's HUD bars (`hud.indicators`, §17.4: ICON · name · bar · value, the green → orange → red ramp between `Good` and `Bad`) · T6 debrief (GO / NO-GO / Aborted, *not observed* rows, the proficiency change) · T7 my progress · T8 the bar's anatomy | frame rails per mockup state under `xvfb-run -a` (layout measured, icons and colours asserted); ⭐ **`tr-nav-hud`** passes; ⭐ a windowed `ui`-row scenario that LOGS IN and CHOOSES a step through the real screens (your TI-4 do-row) — the screens' own regression; the side-by-side in your report |
| **CE-4755** | the ENDED phase under every station flow (Q-35): the existing end-of-run summaries open as before | rails: the summaries unchanged |

⚠ **Out of scope** (say so if a mockup draws it): T6's numbered target faces and miss-bias arrows need the marksmanship scoring (TR-S1b) — draw the section empty with *"no targets in this course"*; the instructor web app (built, W1–W4).

## Rules that bind it

- **Hot path:** the HUD bars and every panel are drawn every frame — no LINQ, no steady-state allocation; a 0-byte steady-frame rail.
- **Language-neutral output:** every number formatted invariant; a rail under `cs-CZ`.
- **Colour icons** (R-4139) — FontAwesome glyphs in the colour of their meaning.
- Allocate tracker ids from your block; fold the as-built into trainee §19 / §17.4; gates per rule 8.
