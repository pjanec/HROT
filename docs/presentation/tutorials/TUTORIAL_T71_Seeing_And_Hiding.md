<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R61 (this row, CE-13241)
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the dugout and what the earth hides (§6.1)
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — OWNS the trunk as cover (§14.3) and the still man's concealment
  - ../../DESIGN_Terrain_Editor_UX.md — OWNS the Terrain strip (TE-5b the trunk)
  - TUTORIAL_T9_Underground.md — tunnels, posts and dugouts in full
-->
# T71 — Seeing and hiding *(batch 8 row 2, CE-13241)*

## 1 · The models

`tt-nav-los` · `ug-dugout-hidden` · `front-log-cover` · `front-still-vs-recon` pass (`2026-12-27`). The tutorial uses `test-town`, `basic-desert` and `solid-yard`; the models' `coast` and `city-battle` are not needed.

## 2 · Takes — walked `2026-12-27`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 71.1 | 🖥 | a blank scenario on `test-town` · *Friendly* **InfantrySoldier** at (300, 80) · *Hostile* one at (345, 80), behind the high wall, one at (322, 150), in the open | Two enemies. He can see one. | ✅ TKB 2002 ⚠ from `POST /scenario/new`, as in T17 |
| 71.2 | 🖥 | all three ▸ **Hold stance** · *Rules of engagement*: **Hold fire**, **Stay on task** | Nobody shoots. This is about eyes. | ✅ |
| 71.3 | 🎬 | Preview | The wall hides one of them. For good. | rows of the first key |
| 71.4 | 🖥 | a second scenario on `basic-desert` · *Friendly* **Observer (binoculars)** at (50, 500), dragged east · 500 m away *Hostile* **Sniper (M24)** ▸ **Hold stance**, and **Insurgent** ▸ **Move** at *Speed* 1.2 · the same rules | One stands still, in camouflage. One walks. | ✅ TKB 217 · 209 · 2003 ⚠ not at y 400: *Rock 2* stands in the way |
| 71.5 | 🎬 | Preview | He sees the walker at once. The sniper takes him longer. | rows of the second key |
| 71.6 | 🖥 | a third scenario on `solid-yard` · *Toolbars ▾ ▸ Terrain* · *Earthworks ▾ ▸ Ditch* (302, 90) → (338, 90), Enter · *Earthworks ▾ ▸ Side dugout* ▸ click the ditch at (320, 90) | A trench, and a room under the ground. | ✅ |
| 71.7 | 🖥 | two *Friendly* **InfantrySoldier** on the room ▸ click each ▸ **PgDn** · *Hostile* one at (320, 106) ▸ **Move** (320, 92), straight over them | PgDn takes them downstairs. He walks over their heads. | ✅ both at −3.1 m |
| 71.8 | 🖥 | *Trees ▾ ▸ Log* ▸ click (350, 40) · a *Friendly* man behind it, *Unit ▸ Posture* **Prone**, **Hold stance** ▸ *Stance* **Prone** · another standing beside it · an enemy 21 m north | Lie down behind the trunk. Or stand next to it. | ✅ ⭐ after CE-18085 (the trunk could not be placed) and CE-18086 (the posture was lost on load) ⚠ *Hold stance* says *Standing* unless told otherwise |
| 71.9 | 🎬 | Preview | Earth hides two. The trunk hides one. The fourth is seen. | rows of the third key |

⚠ A man lying down 21 m away is not seen in the open either (CE-3588): row R3 of the third key does not prove the trunk, row B1 does.

## 3 · The answer keys

`scenarios/tutorials/tut-71-seeing-and-hiding` — ⭐ **PASS 3 / 3**, golden recorded (`2026-12-27`): the man in the open seen at 0.25 s, the one behind the wall never.
`scenarios/tutorials/tut-71b-the-still-man` — ⭐ **PASS 3 / 3**, golden recorded (`2026-12-27`): the walker seen at 2.25 s, the still sniper at 5.25 s, 500 m away.
`scenarios/tutorials/tut-71c-earth-and-timber` — ⭐ **PASS 6 / 6**, golden recorded (`2026-12-27`): he walks over the room at 7 s and never sees into it.
