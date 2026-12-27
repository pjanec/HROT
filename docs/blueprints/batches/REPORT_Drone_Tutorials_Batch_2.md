<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Drone_Tutorials_Batch_2.md — the handoff this answers
  - ../../presentation/PLAN_Tutorials.md — OWNS the queue (R69–R73) and what "done" means
  - NOTE_Drone_To_Behaviors_Aero_Tutorial_Walk_Findings.md — what goes to the other lanes
-->
# REPORT drone → coordinator: tutorial batch 2, T79–T83 (CE-13249 … CE-13253)

All five are walked through the UI only (`/ui/input`), with takes and answer keys. ⛔ R-4445 held: no FPV, bomber-drone or swarm step was needed, none was taken.

| tutorial | takes | keys |
|---|---|---|
| T79 Ships at sea | [takes](../../presentation/tutorials/TUTORIAL_T79_Ships_At_Sea.md) | `tut-79-ships-at-sea` · `tut-79b-stern-to-the-quay` · `tut-79c-out-of-the-berth` |
| T80 Life aboard | [takes](../../presentation/tutorials/TUTORIAL_T80_Life_Aboard.md) | `tut-80-life-aboard` · `tut-80b-car-ferry` · `tut-80c-the-lift` |
| T81 Swimmers | [takes](../../presentation/tutorials/TUTORIAL_T81_Swimmers.md) | `tut-81-swimmers` · `tut-81b-the-ford` |
| T82 The busy airfield | [takes](../../presentation/tutorials/TUTORIAL_T82_The_Busy_Airfield.md) | `tut-82-busy-airfield` · `tut-82b-shot-down` · `tut-82c-ground-traffic` |
| T83 The bus | [takes](../../presentation/tutorials/TUTORIAL_T83_The_Bus.md) | `tut-83-the-bus` · `tut-83b-under-fire` · `tut-83c-on-the-move` |

## Gaps found and fixed here (R-4436)

| gap | whose surface | design updated |
|---|---|---|
| 🔴 **CE-15033** the first men out of a bus stopped at its door and jammed it, under fire too; the model `bus-stand-and-sit` was red, now green | ship | Fighting_Aboard §11f |
| 🔴 **CE-15027** a lift stood open for good with its rider inside (two causes) | terrain | Buried_Buildings §7.6b |
| 🔴 **CE-15026** a scenario saved since the start was missing from *Load Scenario* | ui | Add_Entity_Picker |
| 🔴 **CE-15032** nobody could be put at the wheel of a vehicle | ui | Details_Forms §4.0c |
| 🔴 **CE-15031** a taxiing jet saw a crossing vehicle too late | aero | Airfields §20 |
| 🟠 **CE-15030** deleting a gun truck left its gunner and cannon in the air | ui | Map_Interaction ③a |
| 🟠 **CE-15029** an aircraft placed on the ground stood with its gear in it | backend | Add_Entity_Picker |
| 🟠 **CE-15025** ships and large aircraft were drawn as a 5 m box | ui | Entity_Symbology §3.8 |
| 🟠 **CE-15024** orders with bare X / Y / Z had no *Pick on map* | ui | Details_Forms §4.0c |

Handed over, not waited for ([note](NOTE_Drone_To_Behaviors_Aero_Tutorial_Walk_Findings.md) rows 6–10): **CE-15028** (a ferry's ramp does not come down for a vehicle driving off) and a bus that drives off with a man in its
doorway → ship; the Type 209 submarine has no 3-D shape or picture, the plain UH-60A never flies and nothing says so → aero.

## Gates

| gate | `--no-build` | result |
|---|---|---|
| the fourteen keys | yes | all PASS, each in its final form |
| the 20 model scenarios | yes | 19 PASS at the first check; `bus-stand-and-sit` red, PASS after CE-15033; re-run after it: `bus-ride`, `bus-under-fire`, `bus-firefight-moving` PASS |
| `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests` (whole) | test project built | 6788 / 44 / 2 |
| `dotnet test Hrot/Engine/Hrot.Presentation.Tests` (whole, xvfb) | " | 2493 / 24 / 7 |
| `dotnet test Hrot/Editor/Hrot.Editor.AiShared.Tests` (whole, xvfb) | " | 2444 / 5 / 0 |
| `dotnet test Hrot/Subsystems/Hrot.Editor.Tests` (whole, xvfb) | " | 1054 / 15 / 2, then the test host crashed |
| `dotnet test Hrot/Subsystems/Hrot.SimHost.Tests` (whole, xvfb) | " | ⚠ NOT COMPLETE: stopped by my 40-minute limit; 12 reds seen until then |
| ⭐ those reds against the base `dd6976aab4` (a clean worktree, the same classes) | built there | **none is this batch's.** All also red at the base, except: 2 toolkits, green alone (`SetComponent_MultipleTypes…`, `CE4518_…`); 5 seen only inside a full run, green in the class run (`EngineEditorTheme_GetFont…`, `CE4582_…`, `CE1039_…`, `CE3345_…`, `CE11082_…`); and `UtmEverywhereTests.TheEightCommittedTerrains…`, red here only because this checkout holds 7 downloaded, untracked terrains (one is 2·10⁻⁹° off) |
| ⚠ the Editor test host's crash | — | not tracked down; the 15 failing classes run through at both commits |
| red-proofs | — | CE-15024 … 15027, 15029 … 15033: each rail red under its mutation, sources restored |
| ⭐ SMOKE | yes | **77 / 77 PASS, 0 VOID**, 56 min of runs (resumed once, after a job time limit), tree `ce7ed0c018` |
| `tracker-counts.py --check` | — | OK |
| ids | — | CE-15024 … CE-15033 |

⚠ Editor tier only: the keys were not run on a cluster.

⚠ Existence and absence claims here are grep only: the codebase-memory graph had no index on this VM.
