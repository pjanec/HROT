<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R44 (this row, CE-13224)
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10 OWNS a canopy that flies a route (AB-1 … AB-9), D-18 the way out of the aircraft
  - ../../designs/air-attack/DESIGN_Air_Operations.md — OWNS the aircraft's route
  - TUTORIAL_T10_Air_Assault_And_The_Drop.md — a whole squad dropped
-->
# T54 — Steering a canopy *(batch 6 row 5, CE-13224)*

## 1 · The models

`ab-canopy-route` · `ab-route-headwind` · `ab-too-high` — all pass (`2026-12-26`). Terrain `airfield`, theirs and the tutorial's.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 54.1 | 🖥 | a blank scenario on `airfield` · *Map Graphics… ▸ Route* (600, 700), (2800, 700) ▸ Enter · right-click it ▸ **Edit Route** ▸ each point ▸ *Height above ground* **2000** | The helicopter's way. Two kilometres up. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 54.2 | 🖥 | a second **Route**: (800, 700), (2270, 400), (3740, 700), (4300, 700) ▸ the last point ▸ *Kind* **Ground** | And the jumper's way. The last point is the landing. | ✅ |
| 54.3 | 🖥 | *Friendly* **UH-60A Black Hawk (doors off)** at (300, 700), dragged east ▸ *Height above ground* **2000** ▸ **Follow route** the first, *Speed* 35 ▸ **Apply** | It starts up there. | ✅ TKB 404 ⭐ after CE-18066 (the height) and CE-18072: an aircraft was not offered *Follow route* |
| 54.4 | 🖥 | **SF operator** on the ground · the helicopter ▸ *Crew & cargo ▸ From the ORBAT…* ▸ him | One seat, one man. | ✅ TKB 205 |
| 54.5 | 🖥 | he: **Disembark** ▸ *Exit* **JumpOut** · *Landing ▸ Pick Map* (4300, 700) ▸ **Follow route** the second ▸ **Apply** | Out of the door. Then fly it home. | ✅ ⭐ after CE-18073: *Exit* was a bare number |
| 54.6 | 🖥 | *Scenario* ▸ **+ Add wind level** ▸ *From* 270 · *Speed* 3 · *Ctrl+S* | A light wind from the west. | ✅ |
| 54.7 | 🎬 | Preview | Point to point, four kilometres on one canopy. | rows A |
| 54.8 | 🖥 | a second helicopter at (2000, 2200), *Height above ground* **800**, its route east at 800 · an **SF operator** aboard ▸ **Disembark**, *JumpOut*, *Landing* (2400, 2200) | This one jumps almost on top of his target. | ✅ |
| 54.9 | 🎬 | Preview | Far too high. So he turns, and turns. | rows B |
| 54.10 | 🖥 | a second scenario · the same, 1500 m up · his route's second leg runs back east · a wind level *From* **90**, *Speed* **12** | Now a wind faster than his canopy. | ✅ |
| 54.11 | 🎬 | Preview | That leg cannot be flown. He knows it. | rows C |

## 3 · The answer keys

`scenarios/tutorials/tut-54-steering-a-canopy` — ⭐ **PASS 14 / 14**, golden recorded (`2026-12-26`): three waypoints and the landing point at 448 s; the second man round in 34 s and down at 221 s.
`scenarios/tutorials/tut-54b-against-the-wind` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-26`): the route given up at 3 s, down within 50 m at 400 s.
