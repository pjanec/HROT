<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
-->
# STATUS — tutorial lane queue

## ⭐ BATCH 3 (from drone) — T89–T92 · **IN FLIGHT**

Dispatched at `fbda9ba9ad`; drone never started it. Started marker `a551f2fa3`.

| row | design | models | walk |
|---|---|---|---|
| **T89** Pilots and radars | ✅ | ⚠ **3/4** — the drone never climbs back after the warning clears *(noted to `aero`)* | ✅ takes 89.1–89.3 |
| **T90** Damage at sea | ✅ | ✅ **4/4, 25 rows** | ⏳ |
| **T91** Loading, recovering and range | ✅ | ✅ **5/5, 32 rows** | ✅ takes 91.1–91.2 |
| **T92** Rams and crushes | ✅ | ✅ **4/4, 16 rows** | ⏳ |

⭐ **Models: 16 of 17, 73 green rows.**

## ⭐⭐ Built this batch — **three harness gaps found by walking, all fixed**

| | |
|---|---|
| ✅ **CE-18105** *(part)* | the **Home runway** details view publishes — ⛔ it had been NULL, which blocked T91's central lesson |
| ✅ **CE-18110** | a **tool strip** publishes its tiles, its ▾ bar's rect, its open family's rows and **`anyToolArmed`** — built in the BASE class so every strip gains it |
| ⭐ **CE-18109** *(generalised)* | the recipe that beats an ImGui combo: ⛔ do not instrument the popup — ⭐ **publish the row rects the view already computes** |

⇒ ⭐⭐ **T91's chain is walkable end to end**: draw a runway from the Earthworks palette, and the F-16 takes `Runway · 09/27 (900 m)` as home.

## ⏳ Next

1. **T92's walk** *(`bt-range`, the fastest terrain)*, then **T90's** *(`coast`)*.
2. Report batch 3 with its gate table.

## ⚠ Waiting on others — ⛔ never blocking

`aero` (T89's recovery) · `behaviors` (three outcome reds) · `coordinator` (is `hill-attack` right for T105?) · `agg-ui` (T96) · `terrain` (`osm-two-insets-drive`).
