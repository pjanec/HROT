<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R63 (this row, CE-13243)
  - ../../designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md — OWNS units placed as one: slots, fire, preparation, splitting
  - TUTORIAL_T18_One_Unit_Many_Squads.md — the same units splitting into men when somebody comes close
-->
# T73 — Units that fight as one *(batch 8 row 4, CE-13243)*

## 1 · The models

`agg-platoon-duel` · `agg-out-of-ammo` · `agg-shelled-unit` pass (`2026-12-27`). `agg-prepared-defence` was red in a timing row; backend has reworded it and reports it green. `berlin` is not needed: the tutorial uses `basic-desert` and `indirect-fire-range`.

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 73.1 | 🖥 | a blank scenario on `basic-desert` · *Friendly* **Infantry Platoon**, footer **as one unit**, at (300, 250) · *Hostile* **Infantry Squad**, as one unit, at (300, 550) | Twenty-seven men. Nine men. Two symbols. | ✅ TKB 305 · 302 ⚠ from `POST /scenario/new`, as in T17 |
| 73.2 | 🖥 | each ▸ **Defend** ▸ *Position ▸ Pick Map* its own place ▸ *Threat ▸ Pick Map* the other's | Hold here. They will come from there. | ✅ |
| 73.3 | 🎬 | Preview | Both lose men. The small one breaks. | rows of the first key |
| 73.4 | 🖥 | a second scenario · a squad as one unit ▸ *Unit ▸ Resolution ▸ Ammunition (%)* **5** · a platoon 270 m north, *Ammunition (%)* **0** · both **Defend** | A handful of rounds each. And the others have none. | ✅ ⭐ after CE-18087: a unit's ammunition had no row (walked before CE-3896, when *Hold fire* did nothing on such a unit) |
| 73.5 | 🎬 | Preview | They fire until the last round. Then it is quiet. | rows of the second key |
| 73.6 | 🖥 | a third scenario on `indirect-fire-range` · two platoons as one unit, 3 km apart ▸ *Prepared*: one **Prepared**, one **Fortified** ▸ **Defend** · an **Infantry Company** 500 m south of each ▸ **Attack** the platoon | The same attack twice. One of them has dug deeper. | ✅ TKB 306 |
| 73.7 | 🎬 | Preview, the first 50 s | Digging in buys time. | rows of the third key ⭐ after CE-18089: in a second Preview no unit fought |
| 73.8 | 🖥 | a fourth scenario · two **M109** at (−3500, ±40) ▸ **Strike** (340, 300), *Rounds* 6 · a platoon as one unit there, another 600 m north | Two guns, one target. | ✅ TKB 107 |
| 73.9 | 🎬 | Preview | One platoon is under it. The other only hears it. | rows of the fourth key |

⚠ 73.7: stop at 50 s. Once the attacker is inside 300 m the fortified platoon falls first (a note to backend, `NOTE_Tutorial_To_Backend_A_Fortified_Platoon_Falls_First.md`).

## 3 · The answer keys

`scenarios/tutorials/tut-73-units-that-fight-as-one` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): both hit within 4 s, the squad broken at 7 s and mostly down at 16 s.
`scenarios/tutorials/tut-73b-out-of-ammunition` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): the last round gone at 30 s, silence after.
`scenarios/tutorials/tut-73c-dug-in` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): the prepared platoon's third man at 22 s, the fortified one's not within 50 s; the same order with the two levels swapped.
`scenarios/tutorials/tut-73d-shelled` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): hit and suppressed at 33 s; the platoon 600 m away untouched.
