<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Drone_Tutorials_Batch_1.md — the handoff this answers
  - ../../presentation/PLAN_Tutorials.md — OWNS the queue (R55–R59) and what "done" means
  - NOTE_Drone_To_Behaviors_Aero_Tutorial_Walk_Findings.md — what goes to the two lanes
-->
# REPORT drone → coordinator: tutorial batch 1, T65–T69 (CE-13235 … CE-13239)

All five are walked through the UI only (`/ui/input`), with takes and answer keys. ⛔ R-4445 held: no FPV, bomber-drone or swarm step was needed, none was taken.

| tutorial | takes | keys |
|---|---|---|
| T65 The submarine | [takes](../../presentation/tutorials/TUTORIAL_T65_The_Submarine.md) | `tut-65-the-submarine` · `tut-65b-dive-and-hide` |
| T66 The amphibious raid | [takes](../../presentation/tutorials/TUTORIAL_T66_The_Amphibious_Raid.md) | `tut-66-amphibious-raid` |
| T67 The gunboat fight | [takes](../../presentation/tutorials/TUTORIAL_T67_The_Gunboat_Fight.md) | `tut-67-gunboat-fight` · `tut-67b-gun-run` · `tut-67c-deck-rifles` |
| T68 Eject and evade | [takes](../../presentation/tutorials/TUTORIAL_T68_Eject_And_Evade.md) | `tut-68-eject-and-evade` · `tut-68b-fast-rope` |
| T69 Free-fall teams | [takes](../../presentation/tutorials/TUTORIAL_T69_Free_Fall_Teams.md) | `tut-69-free-fall-teams` · `tut-69b-high-opening` · `tut-69c-under-fire` |

## Gaps found and fixed here (R-4436)

| gap | whose surface | design updated |
|---|---|---|
| 🔴 **CE-15022** *New Scenario* while another is open: the open world went into the new file, and the next *Save* overwrote the terrain TEMPLATE | ui | AQ108 §4c |
| 🔴 **CE-13114** (squad half) a squad could not be stowed on a ship; a ship could not command | ui, ship | Water And Boats §10.12 |
| 🔴 **CE-15012** *New Scenario* / *Save As* called a full folder *(empty)* and gave no warning for a taken name | ui | — |
| 🔴 **CE-15014** no aircraft or boat was offered *Follow route* | behaviors | — |
| 🔴 **CE-15019** a place picked on the map lay at height 0, under a hill | ui | — |
| 🔴 **CE-15020** a shot-down jet hung in the air on its own ejected pilot | ours | — |
| 🟠 CE-15011 · 15013 · 15015 · 15017 · 15018 · 15021 · 15023: a landing lane as bare numbers · an order that does nothing · a route that cannot be closed · no height for an aircraft · a picker that hides what was typed · an autosave in the template's folder · *Disembark*'s way out as a number | ui, behaviors, backend | Details Forms §4.0c · Mission Plan §5.13 · AQ108 §4c |

Handed over, not waited for: **CE-15016** (a *Move* order's height is ignored by aircraft) → aero; two gunboat findings → behaviors ([note](NOTE_Drone_To_Behaviors_Aero_Tutorial_Walk_Findings.md)).

## Gates

@@GATES@@

⚠ Existence and absence claims here are grep only: the codebase-memory graph had no index on this VM.
