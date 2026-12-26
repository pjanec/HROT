<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the takes · §3 the answer key
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · R33 (this row, CE-13213)
  - TUTORIAL_T18_One_Unit_Many_Squads.md — OWNS one company as one unit; this one puts six of them under two commanders
-->
# T43 — A battalion fight *(batch 5 row 2, CE-13213)*

## 1 · The models

`agg-break-contact` passes. `agg-battalion-fight` and `agg-defend-fires` are red on this base: CE-18053 (→ backend; the lean is a squad's new roster, not proven). The tutorial stands on `basic-desert`, not on the models' `berlin`.

## 2 · Takes — walked `2026-12-26`, UI only

| # | type | on screen — the gesture | subtitle (≈ 3 s) | walked |
|---|---|---|---|---|
| 43.1 | 🖥 | a blank scenario on `basic-desert` | Open ground, and room for five hundred men. | ✅ ⚠ from `POST /scenario/new`, as in T17 |
| 43.2 | 🖥 | *Add Entity ▸ Friendly…* ▸ **Infantry Company** ▸ footer **as one unit** ▸ press and **drag east** — three times, one above the other | One symbol. Ninety men inside. | ✅ TKB 306 |
| 43.3 | 🖥 | a fourth, behind them, with **empty** | The battalion's headquarters: a unit with no men of its own. | ✅ ⚠ there is no *Battalion* in the picker: an empty company serves |
| 43.4 | 🖥 | *ORBAT*: drag each company **onto the fourth** | Drop them on it. Now it commands them. | ✅ the drop says *Attach to …* before you let go |
| 43.5 | 🖥 | the same four for **Hostile**, 500 m east, dragged west | And the other side. | ✅ |
| 43.6 | 🖥 | Blue's headquarters ▸ *Orders ▸ + Add task* ▸ **Attack** ▸ *Pick Map* ▸ Red's line ▸ **Apply** | One order, for the whole battalion. | ✅ it becomes the company-level attack by itself |
| 43.7 | 🖥 | Red's headquarters ▸ **Defend** ▸ *Position*: its own line · *Threat*: towards Blue ▸ **Apply** | Hold here. They come from there. | ✅ |
| 43.8 | 🖥 | *Ctrl+S* | Save. | ✅ |
| 43.9 | 🎬 | Preview: two Blue companies open fire, one waits; Red answers from its line | Nobody told the companies. The battalion did. | the key's rows |

⭐ No step was blocked. The walk script learned one thing: to pick a named place on a task that has several (`pick_location_of`).

## 3 · The answer key

`scenarios/tutorials/tut-43-battalion-fight` — ⭐ **PASS 16 / 16**, golden recorded (`2026-12-26`): both battalions run their plays and every company has its order at 0.25 s; the fire tells on both sides; the company held back stays put and is never sent to attack. ⛔ Who wins, and who is hit, is not judged. ⚠ Walked twice: the first build stood at y −400, beyond the terrain's edge (`basic-desert` is 0 … 600 m); this one stands at x 20 … 588, y 170 … 430.
