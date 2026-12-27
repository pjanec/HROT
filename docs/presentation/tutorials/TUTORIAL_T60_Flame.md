<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R50 (this row, CE-13230)
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — OWNS the jet, the ground fire and the incendiary rules (F-2 … F-11)
  - TUTORIAL_T20_The_Checkpoint.md — the other rows of the rules of engagement
-->
# T60 — Flame *(batch 7 row 1, CE-13230)*

## 1 · The models

`fl-flamethrower-cone` · `fl-clear-the-bunker` · `fl-roe-holds` pass (`2026-12-26`). `fl-napalm-strike` is red in one row: its late walker stops at a parked car (CE-18078, → backend). Terrain `basic-desert`.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 60.1 | 🖥 | a blank scenario on `basic-desert` · *Friendly* **FlamethrowerSoldier** at (300, 300), dragged east · *Hostile* **UnarmedFighter** 20 m ahead, a second one 16 m behind him · *Neutral* **CivilianCar** between the two · a *Neutral* **UnarmedFighter** 12 m to the side | One in the jet. One behind the car. One beside it. | ✅ TKB 2022 · 2008 · 1002 ⭐ after CE-18076: the man had no health, and nothing could hurt him ⚠ from `POST /scenario/new`, as in T17 |
| 60.2 | 🖥 | the soldier ▸ **Fire at target** ▸ the first man ▸ **Apply** · *Brain ▸ Assign ▸ Rules of engagement ▸ Reactions* **Stay on task** · the others ▸ **Hold stance** | He does this and nothing else. | ✅ |
| 60.3 | 🖥 | 100 m north, the same again with a **CivilianAdultMale** behind the target | Now somebody who should not be there. | ✅ TKB 1101 |
| 60.4 | 🖥 | two **M67 flame tank**, a man in front of each ▸ **Fire at point** on him, *Rounds* 60 · the first ▸ *Rules of engagement ▸ Incendiary* **Forbidden** | The same order twice. One of them is not allowed to burn. | ✅ TKB 117 ⭐ after CE-18075: the rule had no row ⚠ the point is typed: no *Pick Map* yet (CE-18077) |
| 60.5 | 🎬 | Preview | Whoever the jet reaches. No one else. | rows of the first key |
| 60.6 | 🖥 | a second scenario · *Neutral* **Cqb house** at (160, 350) · an **UnarmedFighter** at (164, 352), on the window's line, another at (161.5, 353.6), tight behind the wall | One window. Two men. | ✅ |
| 60.7 | 🖥 | an **M67 flame tank** 28 m west ▸ **Fire at point** (160.2, 352, 1.4), the window | Aim at the window, not at the man. | ✅ |
| 60.8 | 🖥 | three **UnarmedFighter** in a line at (500, 100) · a fourth 105 m north ▸ **Move** through them, *Speed* 1.5 · a car 50 m to the side | Three in a line. And one who comes late. | ✅ ⚠ keep the car off his path: he stops at it (CE-18078) |
| 60.9 | 🖥 | *Friendly* **A-10C (napalm)**, 4 km west, dragged east ▸ **Strike** ▸ *Location* (500, 100), *Target* the middle man ▸ **Apply** | One bomb, along the line. | ✅ TKB 410 |
| 60.10 | 🎬 | Preview | The fireball lasts a second. The ground burns for minutes. | rows of the second key |

## 3 · The answer keys

⚠ *Clear of the flame* is 3 m in row B1: the jet's half-angle is 6° (`MunitionTkbCatalog`), 3.1 m at the civilian's 30 m. A first guess of 6 m was red.

`scenarios/tutorials/tut-60-flame` — ⭐ **PASS 14 / 14**, golden recorded (`2026-12-26`): the man in the jet alight at 1 s, the car at 2.5 s; no flame until the civilian is clear; the forbidden tank never fires.
`scenarios/tutorials/tut-60b-bunker-and-napalm` — ⭐ **PASS 12 / 12**, golden recorded (`2026-12-26`): in by the window at 0.5 s; the bomb bursts at 27 s, and the ground it lit kills the late walker at 71 s.
