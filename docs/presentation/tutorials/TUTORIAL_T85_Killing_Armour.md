<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R75 (this row, CE-13255)
-->
# T85 — Killing armour *(batch 9 row 2, CE-13255)*

## 1 · The models

`ua-weapon-choice` · `ua-javelin-lock` · `dv-ai-tow-unchanged` · `va-tank-kill-kinds` pass (`2026-12-27`).

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 85.1 | 🖥 | a blank scenario on `basic-desert` · **M2 Bradley IFV** at (100, 520), dragged south while placing, so it faces them · *Hostile* **InfantrySoldier** (100, 220) and **T-72** (480, 160), both *Brain ▸ Assign ▸ Standing procedure* **InertSop** | One vehicle, a gun and a missile. Two targets. | ✅ TKB 101 · 2002 · 103 ⚠ from `POST /scenario/new`, as in T17 |
| 85.2 | 🖥 | the Bradley ▸ **Fire at target** the man ▸ **Fire at target** the tank · *Reactions* **Stay on task** | Nobody tells it which weapon to use. | ✅ |
| 85.3 | 🎬 | Preview | The gun for the man. The missile for the tank. | rows of the first key |
| 85.4 | 🖥 | a second scenario on `test-town` · **JavelinTeam** at (300, 385) ▸ **Fire at target** an **M1 Abrams** in the open at (40, 385) · a second team at (100, 225), a second M1 behind the houses at (262, 135) ▸ **Attack** that team | The missile needs four seconds of clear sight. | ✅ TKB 2006 · 100 ⚠ *Javelin* alone is the launcher without its men |
| 85.5 | 🎬 | Preview | One tank gives it four seconds. The other does not. | rows of the second key |
| 85.6 | 🖥 | a third scenario on `basic-desert` · an M1 ▸ **Hold**, a *Hostile* T-72 220 m north · a *Neutral* T-72 beside it ▸ *Unit ▸ Details for experts ▸ RunningGearL* **255** | One will be hit. One just has a broken track. | ✅ |
| 85.7 | 🎬 | Preview | The ammunition sits under the turret. | rows of the third key |
| 85.8 | 🖥 | a fourth scenario · **TOW (tripod)** at (100, 300), dragged east · a **Rifleman** beside it ▸ **Man weapon** ▸ **Fire at target** the T-72, which has a **Move** across, 400 m away | Man the launcher. Then follow the tank all the way. | ✅ TKB 607 · 200 ⚠ an *InfantrySoldier* sees only 150 m and never fires |
| 85.9 | 🎬 | Preview | He keeps it in the sight, and the missile follows. | rows of the fourth key |

⚠ 85.1: leave the T-72 its own brain and it throws smoke when the missile leaves; in the key run the missile then fell 41 m short, in Preview it hit. Worth a take of its own.

## 3 · The answer keys

`scenarios/tutorials/tut-85-killing-armour` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): the man down at 2.5 s by the gun, the tank hit at 6.3 s by the missile.
`scenarios/tutorials/tut-85b-four-seconds` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): the tank in the open hit by the missile fired at 5 s; the other fires at 17 s and is never hit.
`scenarios/tutorials/tut-85c-how-a-tank-dies` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-27`): a catastrophic kill at 19 s.
`scenarios/tutorials/tut-85d-the-tripod` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): fired at 7 s, hit at 8.5 s.
