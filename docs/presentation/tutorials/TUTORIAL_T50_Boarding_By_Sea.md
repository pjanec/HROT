<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R40 (this row, CE-13220)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS boarding over a boat's side (§9d)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — OWNS the landing craft's well and its ramp
  - TUTORIAL_T44_Boats_Under_Fire.md — the same sea, under fire
-->
# T50 — Boarding by sea *(batch 6 row 1, CE-13220)*

## 1 · The models

`nv-board-speedboat` · `nv-board-and-stand` · `nv-landing-craft-beach-standing` · `nv-landing-craft-jeep` — all pass (`2026-12-26`). They stand on `coast`; the tutorial stands on `sparse-sea-tiny`, on the south beach of its island (centre (2000, 1700), about 360 m across, 1.5 m up for every 10 m in).

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 50.1 | 🖥 | a blank scenario on `sparse-sea-tiny`, the island's south beach | One island. Three ways aboard, or ashore. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 50.2 | 🖥 | *Friendly* **Speedboat** at (1880, 1500) · four **Riflemen** on the sand | The boat cannot come to them. | ✅ TKB 127 · 200 |
| 50.3 | 🖥 | the first ▸ **Embark** ▸ *Vehicle* the speedboat ▸ **Apply** · right-click ▸ **Copy plan** · the others ▸ **Paste plan** | So they go to it. | ✅ |
| 50.4 | 🖥 | **Landing craft (LCM)** at (2000, 1504), dragged north, bow to the beach · on its deck: **HMMWV (M2, crewed)**, then three **Riflemen** behind it | Click on the deck, and things stand on the deck. | ✅ TKB 126 · 102 ⚠ too far aft is the wheelhouse roof |
| 50.5 | 🖥 | *Crew & cargo ▸ From the ORBAT…* ▸ one of the men | One of them sits. He is the key to the ramp. | ✅ |
| 50.6 | 🖥 | he: **Disembark**, then **Move to location** · the jeep and the others: **Wait** ▸ *when a unit finishes a task* ▸ him, task 1 ▸ then **Move to location**, each a place of his own · the jeep's *Speed* 4 | He gets out, and the ramp goes down. The rest wait for him. | ✅ ⚠ men standing on the jeep's mark block it |
| 50.7 | 🖥 | a second **Landing craft**, bow on the sand at (2075, 1530) · three **Riflemen** ashore ▸ **Embark** · the craft: **Wait** ▸ *when a unit finishes a task*, once for EACH man ▸ **Move to location** | It does not leave without them. | ✅ ⚠ waiting for one man only left another in the water: the first key showed it |
| 50.8 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 50.9 | 🎬 | Preview: the swim | In to the neck, then swimming, then over the side. | rows A |
| 50.10 | 🎬 | the ramp | Down it comes. The jeep first, feet dry. | rows B |
| 50.11 | 🎬 | the second craft | Last man in. Astern, and away. | rows C |

⭐ No step was blocked: everything it needed was already in the editor.

## 3 · The answer key

`scenarios/tutorials/tut-50-boarding-by-sea` — ⭐ **PASS 22 / 22**, golden recorded (`2026-12-26`): swimming at 14 s, over the side at 80 s; the jeep up the beach at 33 s, every man ashore dry; the second craft sails with all three.
