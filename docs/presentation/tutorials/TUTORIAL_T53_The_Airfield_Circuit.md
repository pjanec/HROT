<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R43 (this row, CE-13223)
  - ../../designs/air-attack/DESIGN_Air_Operations.md — OWNS the plane's flight and its routes
  - TUTORIAL_T15_The_Sortie.md — the same field: a sortie sent by an HQ, and a diversion
-->
# T53 — The airfield circuit *(batch 6 row 4, CE-13223)*

## 1 · The models

`af-takeoff` · `af-landing` · `af-wind-east` · `af-go-around` — all pass (`2026-12-26`). Terrain `airfield`, theirs and the tutorial's.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 53.1 | 🖥 | a blank scenario on `airfield` · *Toolbars ▾ ▸ Terrain* ▸ the earthworks family ▾ ▸ **Runway** ▸ click (2400, 1100), (4400, 1100) ▸ Enter | Two clicks: two kilometres of runway. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 53.2 | 🖥 | *Scenario* ▸ *Wind levels* ▸ **+ Add wind level** ▸ *From* **90** · *Speed* **8** | A wind from the east. | ✅ |
| 53.3 | 🖥 | *Friendly* **A-10C Thunderbolt II**, **Shift** held, on the west pad | Shift parks it. It knows its home by itself. | ✅ TKB 405 |
| 53.4 | 🖥 | *Orders* ▸ **Move** to (8400, 1100) ▸ **Return to base** ▸ **Apply** · *Ctrl+S* | Out, and back. The rest is his job. | ✅ |
| 53.5 | 🎬 | Preview | Taxi. Line up. Full power. | rows of the first key |
| 53.6 | 🎬 | the way back | Downwind. Final. And always into the wind. | rows of the first key |
| 53.7 | 🖥 | a second scenario, the same runway · an **A-10C** in the air at (−5400, 1100), dragged east · *Home runway* ▸ the runway · **Return to base** | He is coming home. | ✅ |
| 53.8 | 🖥 | *Neutral* **BoxTruck** at (3300, 1180) ▸ **Wait** 0.8 min ▸ **Move** onto the runway ▸ **Wait** 1 min ▸ **Move** off it ▸ **Apply** | And somebody is about to be in his way. | ✅ ⚠ the minutes box is a drag control: Ctrl+click to type |
| 53.9 | 🎬 | Preview | Runway blocked. Go around. | rows of the second key |

⚠ A truck can circle its spot when Preview runs at 8×; at 1× and in the key it does not.

## 3 · The answer keys

`scenarios/tutorials/tut-53-airfield-circuit` — ⭐ **PASS 8 / 8**, golden recorded (`2026-12-26`): lift-off at 52 s, touchdown heading east at 261 s, parked at 408 s.
`scenarios/tutorials/tut-53b-runway-blocked` — ⭐ **PASS 9 / 9**, golden recorded (`2026-12-26`): the truck on the strip at 57 s, the go-around at 82 s, down at 242 s once it is gone.
