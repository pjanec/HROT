<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R42 (this row, CE-13222)
  - ../../designs/air-attack/DESIGN_Air_Combat.md — OWNS the arena, the shot cap, skill and the disengage (AC-8 … AC-13)
  - ../../UX/DESIGN_Initial_State.md — §4.4 OWNS the height and pilot rows this walk added
-->
# T52 — Air-to-air *(batch 6 row 3, CE-13222)*

## 1 · The models

`ac-cap` · `ac-head-on-shot` · `ac-guns-turning` · `ac-winchester` — all pass (`2026-12-26`). Terrain `air-range`, theirs and the tutorial's.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 52.1 | 🖥 | a blank scenario on `air-range` · *Map Graphics… ▸* **Air Arena** ▸ click the middle | Eight kilometres of sky. Nobody leaves it. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 52.2 | 🖥 | *Friendly* two **F-16C Fighting Falcon** in the west, dragged east · *Hostile* two **MiG-29 Fulcrum** in the east, dragged west | Two against two. | ✅ TKB 401 · 409 |
| 52.3 | 🖥 | each ▸ *Unit* ▸ *Height above ground* **2000** · *Pilot* **Veteran** | Start high. And know your pilot. | ✅ ⭐ after CE-18066, CE-18067: neither could be set |
| 52.4 | 🖥 | the first F-16 ▸ **Air armed search** ▸ *Location ▸ Pick Map* the middle · *Radius* 8000 · *Seconds* 600 · *Height* 2000 ▸ **Apply** ▸ **Copy plan** ▸ the second ▸ **Paste plan** | No target named. They have to find one. | ✅ |
| 52.5 | 🖥 | each MiG ▸ **Attack** ▸ *Target* an F-16 of its own ▸ **Apply** · *Ctrl+S* | The MiGs know exactly what they want. | ✅ |
| 52.6 | 🎬 | Preview | Radar. Missile. Break. Then guns. | rows of the first key |
| 52.7 | 🖥 | a second scenario · one F-16 in the west ▸ *Unit* ▸ *Rounds* **0** | An empty gun. Four missiles. That is all. | ✅ ⭐ after CE-18068: rounds could not be set |
| 52.8 | 🖥 | three MiGs ahead of it, **Move** far to the east | Three that only want to get away. | ✅ |
| 52.9 | 🖥 | the F-16 ▸ **Attack** the first, the second, the third ▸ **Move** back in the west ▸ **Apply** | Three targets. Four missiles. Then home. | ✅ ⚠ without the last order he circles up for ever (CE-18070, aero) |
| 52.10 | 🎬 | Preview | Nothing left to shoot. A good pilot leaves. | rows of the second key |

⚠ Use **Move**, never *Move to location*, for a plane: the second takes it down to the ground (CE-18071, behaviors).
⚠ A MiG placed over the ridge starts higher than the others: the row is height above the *ground*.

## 3 · The answer keys

`scenarios/tutorials/tut-52-air-to-air` — ⭐ **PASS 8 / 8**, golden recorded (`2026-12-26`): both MiGs found and shot at by 19 s, guns from 55 s, no shot beyond 6 km.
`scenarios/tutorials/tut-52b-out-of-missiles` — ⭐ **PASS 8 / 8**, golden recorded (`2026-12-26`): the fourth missile at 30 s, he breaks off at once and is home at 81 s.
