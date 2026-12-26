<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the scope · §2 the takes · §3 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R18 (this row, CE-13196)
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — OWNS the sea drones' demo: missiles, the ram boat, the harbour
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS how a boat moves
-->
# T28 — Sea drones *(batch 3 row 3, CE-13196)*

## 1 · The scope

A boat with nobody aboard is ordered like any other. Three of them leave a frigate's side for their stations. ⛔ **Nothing attacks and nothing is released** (R-4445: sea drones yes; no FPV, bomber or swarm work). The attack on a harbour is the acro lane's demo, not this tutorial.
Terrain: `sparse-sea-tiny`, the smallest sea there is. Model: `usv-boats-sail` (passes 6 / 6, `2026-12-26`).

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 28.1 | 🖥 | a blank scenario on `sparse-sea-tiny` | Open water, nothing else. | ✅ ⚠ from `POST /scenario/new`, as in T17 · ⚠ the FIRST use of this terrain imports it for minutes (CE-15004): open it once before filming |
| 28.2 | 🖥 | *Add Entity ▸ Friendly…* ▸ **Frigate (FFG-7 Oliver Hazard Perry)** ▸ press at (1000, 150) and **drag east** | A frigate. Drag to turn her broadside. | ✅ TKB 147 |
| 28.3 | 🖥 | beside her, each dragged north: **Magura V5 USV** · **Magura V3 USV** · **Sea Baby USV** | Three boats. Nobody is aboard. | ✅ TKB 144 · 145 · 146 |
| 28.4 | 🖥 | each boat ▸ *Orders ▸ + Add task* ▸ **Move to location** ▸ *Pick Map*, 800 m out ▸ **Apply** | You order it like any vehicle. | ✅ |
| 28.5 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 28.6 | 🎬 | Preview: they pull away and spread out | No crew, no hands. They hold their stations. | the key's rows S |

⭐ No step was blocked: everything it needed was already in the editor.

## 3 · The answer key

`scenarios/tutorials/tut-28-sea-drones` — ⭐ **PASS 10 / 10**, golden recorded (`2026-12-26`): all three at their stations at 53.75 s, arrived at 56.5 s, none aground.
