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

## 2b · ⭐ The weather preset and the sea — **re-walked `2026-12-28`** *(CE-18107, built by ui on this lane's design)*

| # | | the take | what the editor answered |
|---|---|---|---|
| 28.7 | ✅ | **empty-map click ▸ the Scenario tab** | ⭐ the form now offers **`Preset`** at the head of *Global weather*, and — because this terrain has water — **`Wave height · Wave period · Waves from`**. 📐 Measured live: 19 fields, the three sea rows among them |
| 28.8 | ⛔ | **pick *Fresh breeze* in the combo** | ⛔ **the WALK cannot** — an ImGui combo popup is not instrumented, so `ui_walk` has nothing to click (**CE-18109**, my harness). ⚠ **Not an editor fault:** the field is wired `Apply → WeatherPresets.Apply` in one undo step, and ui's `WeatherPresetTests` pass **3/3** |

⇒ ⭐⭐ **What T28 can now teach:** the sea is no longer invisible — a reader opens the Scenario form, picks a preset and the boats work a real sea.
⛔ **What this walk did NOT prove by itself:** that picking it works; that rests on ui's rails until **CE-18109** lets the harness reach the popup.

## 3 · The answer key

`scenarios/tutorials/tut-28-sea-drones` — ⭐ **PASS 10 / 10**, golden recorded (`2026-12-26`): all three at their stations at 53.75 s, arrived at 56.5 s, none aground.
