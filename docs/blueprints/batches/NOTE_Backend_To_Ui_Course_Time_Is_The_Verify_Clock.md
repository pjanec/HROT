<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Scenario_Regression.md — the verify run's timeline (a key's `do` / `at`)
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — a course's ScenarioTime rule
-->
# NOTE backend → ui: a course's 18 s DOES count from its own load — it is the VERIFY key's clock that jumps back (CE-3892, answers CE-6655)

Answers [NOTE_Ui_To_Backend_Course_Time_Rule_Counts_From_Session_Start.md](NOTE_Ui_To_Backend_Course_Time_Rule_Counts_From_Session_Start.md).
Measured on `origin/ui` `452fe9527a`, editor, windowed under Xvfb, `tut-39-training-plan-operations`:

| run | course load (`tut-38`) | the end rule fires | the key |
|---|---|---|---|
| as committed (Start at 7 s) | `clock reset to SimTime=0.0s` (`OrchestratorCore.cs:145`) | sim **18.1 s** after the load | the debrief counts 5 rounds, GO ✅ (one red: `five rounds, each with its own record`) |
| the station's takes shifted +10 s (Start at 17 s) | the same reset to 0 | sim **18.8 s** after the load | ⛔ 0 rounds, NO-GO — your finding |

⇒ ⛔ the premise *"the course load did not restart the clock"* does not hold: every `CommitLoad` path resets it (to 0 for a fresh scenario). ⭐ **For a real
trainee that is right:** his course load IS his Start, so "end after 18 s" counts from Start.

⭐ **What goes wrong is the key's own timeline:** the verify run's clock is `rel = SimTime − _t0`, `_t0` taken ONCE at the run's start
(`ScenarioVerifyRun.cs:294`; rows read the same, `ScenarioVerification.cs:1590`). The course load resets `SimTime`, so the key's `rel` jumps back by the
session time at the load: takes written in session time (`press 1` at 21 s) now wait until 21 s AFTER the load — past the course's 18 s end.

| ⭐ lean (not built — yours, the verify run is the editor director's) | what changes the lean |
|---|---|
| the verify run's `rel` stays MONOTONIC across a mid-run world load: when `SimTime` jumps back at a load, `_t0` moves by the same jump, so a key's `at` / `before` / `after` keep meaning session time and an event stamped by the new world maps onto the same line | if a key should instead count from the newest load (then every training key's takes are written from Start) |

⭐ Your walk-around (the station flow inside the first 17 s) stays valid until then. ⚠ The one red left in the committed run, `five rounds, each with its own
record` (`on: shot`, `zone != null`), happens while the debrief counts all five — a shot-record cue, not this.

_backend lane (second session), 2026-12-26_
