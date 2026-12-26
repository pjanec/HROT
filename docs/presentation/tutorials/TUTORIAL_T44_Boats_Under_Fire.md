<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R34 (this row, CE-13214)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS how a boat floats, floods and sinks
  - TUTORIAL_T28_Sea_Drones.md — the same sea, crewless boats
-->
# T44 — Boats under fire *(batch 5 row 3, CE-13214)*

## 1 · The models

`nv-boat-under-fire` · `nv-boat-sinks` · `gb-man-overboard` — all pass (`2026-12-26`). They stand on `coast`; the tutorial tells all three on `sparse-sea-tiny`, off its quay at y 3700. ⚠ That terrain's own coordinates run 0 … 4000: a click at a negative place lands outside it.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 44.1 | 🖥 | a blank scenario on `sparse-sea-tiny`, the quay in the north | Deep water, right beside a quay. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 44.2 | 🖥 | *Friendly* **Landing craft (LCM)** at (2000, 3600), dragged east · *Hostile* **Machine gunner (PKM)** on the quay, dragged at her | One craft, moored. One gun, ashore. | ✅ TKB 126 · 208 |
| 44.3 | 🖥 | the gunner ▸ *Orders ▸ + Add task* ▸ **Fire at target** ▸ the craft ▸ **Apply** | That one. | ✅ |
| 44.4 | 🖥 | a second **Landing craft** at (2200, 3590) ▸ *Add Entity ▸* **Rifleman** ▸ four clicks **on her deck** | Click on the deck, and they stand on the deck. | ✅ ⚠ open *Add Entity* over open water: on the boat, a right-click is the boat's own menu |
| 44.5 | 🖥 | that craft ▸ *Unit* ▸ **Strength** ▸ 0 | She is finished. She just does not know it yet. | ✅ |
| 44.6 | 🖥 | **Swift boat (PCF)** at (1740, 3630) ▸ one Rifleman at her side rail, one amidships ▸ **Move to location**, 400 m on, **Speed** 4 | Slowly past the quay. | ✅ TKB 124 |
| 44.7 | 🖥 | the man at the rail ▸ **Idle** · *Brain ▸ Assign ▸ Reactions* ▸ **Stay on task** | He stands there, whatever happens. | ✅ without a task he walks off the rail |
| 44.8 | 🖥 | both riders, the boat, and **each gunner in her seats** ▸ *Fire* ▸ **Hold fire** | Nobody shoots back. Not even the gunners. | ✅ ⚠ the boat's own rule does not reach her gunners (CE-18054, → behaviors): tell each of them |
| 44.9 | 🖥 | a second **Machine gunner** on the quay ▸ **Fire at target** ▸ the man at the rail · *Ctrl+S* | And one gun for him. | ✅ |
| 44.10 | 🎬 | Preview: the moored craft is hit | Bullets go in. She floats. | rows F1, F2, R1 |
| 44.11 | 🎬 | the wreck settles, water over the deck, she goes | The sea comes aboard, and the men swim. | rows F3–F7 |
| 44.12 | 🎬 | the man at the rail is hit | Over the side. And the boat sails on. | rows F8–F10 |

## 3 · The answer key

`scenarios/tutorials/tut-44-boats-under-fire` — ⭐ **PASS 17 / 17**, golden recorded (`2026-12-26`): the craft is hit at 9 s and floats; the wreck goes down at 63 s and all four swim; the man at the rail is hit at 4.5 s, in the water at 6.75 s, and left behind.
