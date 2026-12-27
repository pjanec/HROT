<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R62 (this row, CE-13242)
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS hearing, contacts and how a squad merges them (§8.6e)
  - TUTORIAL_T71_Seeing_And_Hiding.md — the same for the eyes
-->
# T72 — What they hear *(batch 8 row 3, CE-13242)*

## 1 · The models

`pe-house-shot` · `pe-two-shooters` · `pe-steps-round-corner` · `pe-shelled` pass (`2026-12-27`).

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 72.1 | 🖥 | a blank scenario on `basic-desert` · *Friendly* **Infantry Squad** with its men at (105, 215) ▸ *Rules of engagement*: **Hold fire**, **Stay on task** | A squad. It only listens. | ✅ TKB 302 ⚠ from `POST /scenario/new`, as in T17 |
| 72.2 | 🖥 | 185 m north: two *Hostile* **InfantrySoldier**, 30 m apart ▸ **Fire at target** a *Friendly* **Insurgent** beyond them | Two rifles, thirty metres apart. | ✅ TKB 2002 · 2003 |
| 72.3 | 🎬 | Preview | They hear two. Not one. Not three. | rows of the first key |
| 72.4 | 🖥 | a second scenario on `bt-range` · an enemy in the west room of *House A* (102, 103) ▸ **Fire at target** the man beside him · four *Friendly* listeners: the next room, east, south, north | One shot inside. Four men, four walls. | ✅ |
| 72.5 | 🎬 | Preview | Every one of them knows somebody is in there. | rows of the second key |
| 72.6 | 🖥 | a third scenario on `bt-range` · two listeners east of *House A* · an enemy behind it, (96, 110.5) ▸ **Move** (106, 110.5), *Speed* 2.5 | He runs along the far wall. | ✅ ⚠ not at *House B*: he is seen through it |
| 72.7 | 🎬 | Preview | They hear steps. They know where to look, not where he is. | rows of the third key |
| 72.8 | 🖥 | a fourth scenario on `indirect-fire-range` · three listeners round (340, 275) · *Hostile* **M109 155 mm self-propelled howitzer** at (−3500, 0) ▸ **Strike** ▸ *Location* (340, 335) | The gun is almost four kilometres away. | ✅ TKB 107 |
| 72.9 | 🎬 | Preview | A shell bursts. That is where it fell, not where he is. | rows of the fourth key |

## 3 · The answer keys

`scenarios/tutorials/tut-72-what-they-hear` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): two enemies known from 1 s on, from 185 m, by ear alone.
`scenarios/tutorials/tut-72b-a-shot-in-the-house` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): all four know of him by 1 s and for 5 s after.
`scenarios/tutorials/tut-72c-steps-round-the-corner` — ⭐ **PASS 4 / 4**, golden recorded (`2026-12-27`): steps heard at 3.5 s, never a spot, never a sighting.
`scenarios/tutorials/tut-72d-shells-are-not-enemies` — ⭐ **PASS 2 / 2**, golden recorded (`2026-12-27`): the third shell at 54 s, no enemy imagined.
