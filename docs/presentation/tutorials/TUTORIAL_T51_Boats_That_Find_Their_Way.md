<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer keys
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R41 (this row, CE-13221)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS the boats' layers, depth and clearance
  - ../../designs/naval/DESIGN_Open_Sea_Navigation.md — OWNS a ship's route and her berth (OS-R4, OS-R5)
  - ../../DESIGN_Terrain_OSM_Bridges.md — OWNS bridge piers (§9)
  - TUTORIAL_T50_Boarding_By_Sea.md — the same sea: getting aboard
-->
# T51 — Boats that find their way *(batch 6 row 2, CE-13221)*

## 1 · The models

`nav-around-island` · `br-boat-under-bridge` · `sr-river-transit` · `os-carrier-docks` — all pass (`2026-12-26`). They stand on `coast`; the tutorial stands on `sparse-sea-tiny` and, for the bridge, on `te-osm-bridge` (200 × 200 m, a 20 m river).

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 51.1 | 🖥 | a blank scenario on `sparse-sea-tiny` · *Friendly* **Speedboat** west of the island at (1760, 1700) ▸ **Move to location** ▸ *Pick Map* on the far side (2240, 1700) ▸ **Apply** | Straight ahead is land. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 51.2 | 🖥 | **Swift boat (PCF)** at (2000, 1330), two **Speedboats** astern of it | Three boats, one behind the other. | ✅ ⭐ after CE-18063: boats drew as a 5 m box that never turned |
| 51.3 | 🖥 | the Swift ▸ **Convoy** ▸ *Destination ▸ Pick Map* (1760, 1850) · *Speed* 8 · the second the same, *Lead* the Swift, *Rank* 1 ▸ **Copy plan** ▸ the third ▸ **Paste plan**, *Rank* 2 | One leads. The others keep their place. | ✅ |
| 51.4 | 🖥 | *Neutral* **Cruise ferry (Cinderella)** at (2600, 3553), stern to the quay | A hundred and ninety metres of ship. | ✅ TKB 159 |
| 51.5 | 🖥 | *Map Graphics… ▸ Route*: (2600, 3554), (2600, 3598) ▸ Enter · select it in the ORBAT ▸ right-click ▸ **Edit Route** ▸ click the last point ▸ *Kind* **Moor**, *Target speed* 1.5 | The last point is not a place to pass. It is a berth. | ✅ ⚠ the route starts under the ferry: pick it in the ORBAT, not on the map |
| 51.6 | 🖥 | the ferry ▸ **Follow route** ▸ the route ▸ **Apply** · *Ctrl+S* | She backs in by herself. | ✅ ⭐ after CE-18065: a ship was not offered it |
| 51.7 | 🎬 | Preview | Round the island. In line. Alongside. | rows A – C |
| 51.8 | 🖥 | a second scenario on `te-osm-bridge` · *Toolbars ▾ ▸ Terrain* ▸ the water family ▾ ▸ **Bridge** ▸ click (78, 145), (104, 145), (122, 145) ▸ Enter | Three clicks: two banks and a pier. | ✅ ⚠ a pier in the middle of this river closes it: boats keep 2.5 m clear |
| 51.9 | 🖥 | **Speedboat** at (100, 30) ▸ **Move to location** (100, 180) | Under it, and past the pier. | ✅ |
| 51.10 | 🎬 | Preview | Beside the pier. Never through it. | rows D |

⚠ **A passenger for the ferry was tried and dropped:** this quay's face slopes, so she grounds 0.9 m before her ramp reaches dry land, and the man is refused (*"its ramp's foot is over water"*). The refusal is right, but it stands only in the log.

## 3 · The answer keys

`scenarios/tutorials/tut-51-boats-find-their-way` — ⭐ **PASS 12 / 12**, golden recorded (`2026-12-26`): the lone boat is round the island at 53 s, the column in place and in order at 111 s, the ferry moored at 51 s.
`scenarios/tutorials/tut-51b-under-the-bridge` — ⭐ **PASS 5 / 5**, golden recorded (`2026-12-26`): beyond the bridge at 14 s, clear of the pier.
