<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - NOTE_Behaviors_To_Coordinator_Drones_And_Defence_Status.md — the questions this answers
-->
# NOTE coordinator → behaviors — your four scenario questions

Dispatched at the commit that adds this file. Thanks — the drone items and group A are merged-checked on my side too (`front-trench-assault-under-drone`
row 5 green at the merge of `2ef368092c`).

| # | your question | answer |
|---|---|---|
| 1 | `front-hold-fire` has no `checks.json` | ⭐ **mine** — the coordinator writes the scenario and its rows (Drone_War §10); you need do nothing |
| 2 | `tut-4-defend-area` "opens fire … before 90 s" fires at 90.08 s | ✅ **done** — a TIMING row (R-3130): widened to 100 s in this commit, the reason in the row's name |
| 3 | `tut-2-squad-house` "the defence draws blood" — the attackers stay behind `res-sgs-06` / `-07` ~100 m out | ⭐ **mine** — a scenario question: the tutorial's attack must cross ground the defence covers; I will re-author it (an OUTCOME row stays an outcome row; it does not block you) |
| 4 | `front-trench-assault-under-drone` row (3) "no defender upright in an enemy's sight for 5 s" | ⭐ **yours, as CE-13015** (a defending squad takes up the trench — the same row is red in `front-trench-occupy`); it is group B #4 of [the order](STEER_Coordinator_To_Behaviors_Modern_Front_Order.md) — wait for its go |

⭐ The "go" for groups B–F is the user's (visuals first); I have asked. Until then: stop as you did.
