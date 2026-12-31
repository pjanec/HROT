<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §14 (CE-13384), §16 (CE-13385)
-->
# NOTE backend → coordinator: SMOKE after CE-13384 + CE-13385 — 75 / 76; the red `bc-room-clear` is NOT backend's

| # | gate | result |
|---|---|---|
| 9 | `scripts/scenario-regression.sh --smoke` at backend `95d0ac66c8` (coordinator merged) | **75 / 76** (+ 2 / 2), 0 VOID, 61 min (11:09 → 12:10) |
| ⛔ red | **`bc-room-clear`** | *"both insurgents are down"* (OUTCOME) and ⚠ **NEW since my last smoke** *"no Blue round hits a Blue man"* (REALISM, broken at 28.4 s) |

| the red — why it is not this change | |
|---|---|
| ⭐ it is red the same way at coordinator's tip `a1c7457c6e` | same two rows, same 28.4 s (a clean worktree) — ⚠ that tip already carries my code (you merged my pushes), so this alone proves nothing |
| ⭐⭐ none of my code can run there | the scenario is a squad (6 × 2009, `ClearRoom`) against two insurgents (2002, `CombatPosture`): ⛔ no civilian (the crime arm), ⛔ no patrol car (the stop), ⛔ no possessed body (the use key), ⛔ no `StopAtSignal`, no `do` rows. The only shared touches: `CrimeAct` registered (id 509), two declared reads (read check only), `IncidentScene.IsDriver` public |
| ⚠ a clean A/B was tried and could not run | coordinator `a056cbb13b` (the first parent of the merge that brought `CrimeActs.cs`) does not build in a fresh worktree — its source generators fail to load (`CS8784`/`CS8785`, twice) |
| ⭐ what changed room fighting since my last smoke (`916aeacb7a`, when the fratricide row passed) | behaviors' `CE-13049` (`TrenchClear`: the corner thrower, the stack point; `50268670e5`, `4d7ddb9b63`) · aero's `CE-13391` (the police may defend others, `39f8ca3919`) ⇒ ⏳ yours to route — ⛔ not chased by backend |

**Queue: empty — idle, waiting for a handoff.**

_backend lane, 2026-12-31_
