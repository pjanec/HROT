<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R52 (this row, CE-13232)
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — OWNS the insets, the ring, the portals and the crossing links (§6 the two mini maps)
  - TUTORIAL_T32_Blow_The_Bridge.md — a bridge on a fine map
-->
# T62 — The big map *(batch 7 row 3, CE-13232)*

## 1 · The models

MODELS62

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 62.1 | 🖥 | a blank scenario on `sparse-land-mini` · *Friendly* **InfantrySoldier** in the village centre (7000, 4000) | Eight kilometres. Only the village is fine. | ✅ TKB 2002 ⚠ from `POST /scenario/new`, as in T17 |
| 62.2 | 🖥 | ▸ **Move** ▸ *Pick Map* (6000, 3600), a kilometre outside the village ▸ **Apply** | Walk out. He won't notice the seam. | ✅ |
| 62.3 | 🖥 | *Friendly* **M1 Abrams** at (1700, 4000), west of the river ▸ **Move** (3200, 4000) | A tank, a river, and one bridge. | ✅ TKB 100 |
| 62.4 | 🖥 | on the ridge: *Friendly* **InfantrySoldier** at (5505, 5200), just over the crest · *Hostile* **InfantrySoldier** 70 m down the slope, **Hold stance**, *Hold fire*, *Stay on task* | On the skyline, in plain sight. | ✅ |
| 62.5 | 🖥 | the man on the crest ▸ **Take cover** ▸ **Apply** · *Fire* **Hold fire** | No wall out here. Only the hill. | ✅ ⚠ if the enemy may fire, the man dies before he moves: he is 80 m away |
| 62.6 | 🎬 | Preview, 8× | He goes back over the crest. The tank finds the bridge. | rows of the first key |
| 62.7 | 🖥 | a second scenario on `sparse-sea-mini` · *Friendly* **Speedboat** in the harbour (10000, 18100) ▸ **Move** (10000, 15500) ▸ a second **Move**, back to the harbour | Out to the open sea, and home. | ✅ TKB 127 |
| 62.8 | 🎬 | Preview, 8× | Five kilometres. No stop at the edge of the harbour. | rows of the second key |

## 3 · The answer keys

`scenarios/tutorials/tut-62-the-big-map` — KEY62
`scenarios/tutorials/tut-62b-out-of-the-harbour` — KEYB62
