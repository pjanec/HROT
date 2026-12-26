<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: §1 the models · §2 the editor questions (one open)
related-designs:
  - ../PLAN_Tutorials.md — §1 what done means · §2e R25 (this row, CE-13203)
  - ../../designs/vehicle-tactics/DESIGN_Road_Convoy.md — OWNS the convoy order (C-9) and its rules
  - ../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS civilian traffic: the settings are one scenario entity (R-4021)
  - ../../DESIGN_Simulated_User_Input.md — the walker, `scripts/ui_walk.py`
-->
# T35 — Traffic and the convoy *(batch 4 row 2, CE-13203)*

## 1 · The models — all four pass *(`2026-12-26`, at `7392dd1245`)*

| model | terrain | what it shows | rows |
|---|---|---|---|
| `cv-red-lights` | `demo-city` | the lead with its beacon crosses on red, the column with it | ✅ 10 |
| `cv-no-cut-in` | `demo-city` | no civilian car enters a gap in the column | ✅ 10 |
| `cv-offroad-join-leave` | `city-battle` | the column joins a road, keeps its lane, leaves it | ✅ 15 |
| `cv-blocked-road` | `demo-city` | it waits behind a breakdown, whole, and goes on once it is cleared | ✅ 10 |

⚠ 190–490 s of wall time each (600 cars, a city terrain). The answer key uses fewer cars; `demo-city` stays, because traffic needs a terrain with a traffic net.

## 2 · The editor questions

| # | question | state |
|---|---|---|
| ① | how is a convoy ordered? | each vehicle takes its own *Convoy* order: *Destination · Lead · Rank · Gap · Mode · Priority · Speed* (`OrderDtos.cs`, `ConvoyOrder`) — ⏳ not walked yet |
| ② | how is civilian traffic added? | ⭐ **by the recipe**: *New Scenario ▸ demo-city (recipe)* holds the traffic settings (200 cars, 160 pedestrians). ⛔ **CE-18040 (P2):** after that they are invisible — no form shows, changes or removes them, and a scenario that began blank cannot get any. ⚠ I first suspected "no way at all" from grep; `search_graph .*TrafficDemand.*` (42 results) found the recipe |
