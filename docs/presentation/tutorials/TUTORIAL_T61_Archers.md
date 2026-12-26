<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R51 (this row, CE-13231)
  - ../../designs/weapons/DESIGN_Bows_And_Crossbows.md — OWNS the arrow's arc, the span and the silence (BW-1 … BW-9)
  - TUTORIAL_T45_Animals_And_Archers.md — an archery contest
-->
# T61 — Archers *(batch 7 row 2, CE-13231)*

## 1 · The models

`bw-arrow-arc` · `bw-crossbow` · `bw-unheard` pass (`2026-12-26`). `archer-ambush` is red, long known (CE-2451): most of its arrows that hit do no damage, so too few men fall; decided `2026-12-23` (measure first), measured by the drone lane, not tuned. The tutorial's second key therefore does not judge how many fall. Its archers stand behind the patrol, which has human eyes. Terrain `basic-desert`, not the model's farm.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 61.1 | 🖥 | a blank scenario on `basic-desert` · *Friendly* **Archer** at (100, 100), **Crossbowman** at (200, 100) · *Hostile* **Insurgent** 80 m and 60 m in front of them | A bow and a crossbow. | ✅ TKB 2013 · 2014 · 2003 ⚠ from `POST /scenario/new`, as in T17 |
| 61.2 | 🖥 | each ▸ **Fire at target** his own man ▸ **Apply** · *Brain ▸ Assign ▸ Reactions* **Stay on task** | One man each. | ✅ |
| 61.3 | 🖥 | the insurgents ▸ *Rules of engagement ▸ Fire* **Hold fire**, *Reactions* **Stay on task** · *Standing procedure* ▸ type `Inert` ▸ **InertSop** ▸ **Apply** | They only have to stand there. | ✅ ⚠ without it they creep sideways and the arrows miss |
| 61.4 | 🖥 | two *Hostile* **InfantrySoldier** at (100, 350) | And two who would hear a rifle. | ✅ TKB 2002 |
| 61.5 | 🎬 | Preview | The arrow flies an arc. The crossbow takes its time. Nobody turns round. | rows of the first key |
| 61.6 | 🖥 | a second scenario · four *Hostile* **InfantrySoldierHumanEyes** in file, dragged east ▸ **Move** (240, 450), *Speed* 1.3 ▸ **Copy plan** ▸ **Paste plan** | Four men on the march. | ✅ TKB 2029 ⚠ the plain *InfantrySoldier* sees all round (360°): he spots an archer behind him at once |
| 61.7 | 🖥 | three *Friendly* **Native American warrior**, 40 m behind them ▸ **Fire at target**: the rear man, the third, the second | From behind, the last man first. | ✅ TKB 2016 |
| 61.8 | 🎬 | Preview | No shot. No sound. The front man walks on. | rows of the second key |

⭐ An order on a unit you have since deleted says so in red (*"the entity no longer exists"*) and is one click to remove.

## 3 · The answer keys

`scenarios/tutorials/tut-61-archers` — ⭐ **PASS 7 / 7**, golden recorded (`2026-12-26`): the arrow in at 1.4 s over 80 m, the second bolt at 6.8 s, no reaction beyond.
`scenarios/tutorials/tut-61b-the-silent-ambush` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-26`): the rear man down at 6 s, the front man still walking, not one shot fired back.
