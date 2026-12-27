<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R64 (this row, CE-13244)
-->
# T74 — Panic in the street *(batch 8 row 5, CE-13244)*

## 1 · The models

`ua-civ-contagion` · `ua-civ-gathering` · `ua-civ-shelter` · `df-civilian-ordered` pass (`2026-12-27`).

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 74.1 | 🖥 | a blank scenario on `test-town` · **CivilianAdultMale**, *Neutral*, fifteen clicks in a line from (80, 200) to (140, 140), 6 m apart | Fifteen people. One street. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 74.2 | 🖥 | an *InfantrySoldier* at (10, 190) ▸ **Fire at target** the *Hostile* one at (10, 230), who holds his fire | Trouble at one end. | ✅ |
| 74.3 | 🎬 | Preview | The near ones hear it. The far ones only see people run. | rows of the first key |
| 74.4 | 🖥 | a second scenario · one man at the crossroads (200, 200) ▸ *Unit ▸ Strength* **40** · twelve **CivilianAdultFemale** 30 – 60 m up the four streets, no orders | One of them is hurt. | ✅ |
| 74.5 | 🎬 | Preview | Everybody comes to look. | rows of the second key |
| 74.6 | 🖥 | a third scenario on `bt-range` · four people round (105, 85) · the same two soldiers at (105, 58) and (140, 45) | Two houses. One is locked. | ✅ no order needed; the locked house belongs to the terrain |
| 74.7 | 🎬 | Preview | They find the open door. | rows of the third key ⚠ after 1 – 3 minutes indoors they leave the scene |
| 74.8 | 🖥 | a fourth scenario on `test-town` · two men beside a soldier who is shot at, each ▸ **Idle** · the second ▸ *Brain ▸ Assign ▸ Standing procedure* **InertSop** | Both were told to stay. One of them really will. | ✅ |
| 74.9 | 🎬 | Preview | Same fear. Different nerves. | rows of the fourth key |

## 3 · The answer keys

`scenarios/tutorials/tut-74-panic-in-the-street` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): five hear the shots at 1 s, three at the far end are frightened at 3 s without hearing any.
`scenarios/tutorials/tut-74b-the-hurt-man` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): all twelve within 11 m of him by 14 s.
`scenarios/tutorials/tut-74c-indoors` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): all four in the open house at 22 s.
`scenarios/tutorials/tut-74d-told-to-stay` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): both frightened at 1 s, only the first acts on it.
