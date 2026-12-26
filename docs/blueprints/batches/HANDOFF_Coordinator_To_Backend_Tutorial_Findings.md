<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md — what a unit is made of (CE-18053)
  - NOTE_Tutorial_To_Behaviors_And_Backend_T37_Findings.md — where tutorial filed them
-->
# HANDOFF coordinator → backend: two tutorial findings while CE-3763 ② waits for the user

Dispatched at `c0379a6172`. Scope frozen at the dispatch sha. Your queue is idle and CE-3763 ② (leaving a moving frame keeps its speed) waits on the user;
these two are rows tutorial filed walking batch 5 (tutorial's branch, [its note](NOTE_Tutorial_To_Behaviors_And_Backend_T37_Findings.md)). ⭐ Merge `origin/tutorial` for the
rows' full text (or read them there), merge `origin/coordinator`, push a started marker.

| # | row | what tutorial measured | |
|---|---|---|---|
| **K-9** | **CE-18053** (→ backend) | `agg-defend-fires` and `agg-battalion-fight` are red on what a unit is made of: a squad fires at ~500 m; the battalion's 270-man census is never met | ⭐ first: is it CE-168 again? (K-4's warnings now say whether either scenario authors a dropped component) |
| **K-10** | **CE-18059** (→ behaviors, *with backend*) | panicked cattle stand "fleeing" on the spot, and the vehicle yielding to them waits for ever | ⭐ take the motion / yielding half; behaviors owns the animal's flee behaviour — split it in the row and NOTE them |

Gates: the rows' scenarios pass (or a realism-reworded row, R-3130); the touched suite (T-1), new rails red-proved; `--smoke` once before the hand-back; ids from your block.
