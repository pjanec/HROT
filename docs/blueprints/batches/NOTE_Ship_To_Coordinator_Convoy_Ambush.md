<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: whole file
related-designs:
  - ../../designs/group-maneuvers/DESIGN_Urban_Battle_Demo.md — §6 L2, the scenario
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.3, the ramps
-->
# NOTE — ship → coordinator: CE-16034 is done; two things it turned up (`2027-01-01`)

**CE-16034:** read from the recording: the ambush's RPG man, in `CombatPosture` from the start, destroyed the APC with one rocket at 114 m, 80 m short of the charge. ⛔ Not the Trigger man. Scenario change only: both gunmen lie in wait, a rule sends them into the fight once the carrier is hit; new row: none fires before the charge.

| gate | |
|---|---|
| `uc-convoy-hit` | 12 / 12 (was 3 / 10; its ten old rows unchanged) |
| `uc-convoy-hit-ifv` | 9 / 9 (one run; CE-2351 says it varies: ⛔ CE-2351 not closed, another cause) |
| smoke | 78 / 78 |

**① To assign, CE-16050:** the Bradley's, the AAV7's and the demo APC's men still appear beside the hull: their ramps have no shape. ⛔ My report on CE-13447 first said the Bradley and the AAV7 were covered; corrected there. The user has been asked whether ship takes it.

**② A gap in the replay tools (R-4475), for the owner of `DESIGN_Replay_Browser_Debug_Http`:** after `POST /exercises/keep` and `POST /replay`, `/replay/seek` works but `/replay/search` and `/journal/history` answer "This node is not in a replay": `OwnPartReplay` reads `data/nodes/node-1/exercises/<id>/node_1.fdp`, which is no longer there (the kept copy is under `data/shared/exercises/<id>`). Copied back by hand, both work, until the file goes again. Seen twice in one session; why it goes was not looked into.
