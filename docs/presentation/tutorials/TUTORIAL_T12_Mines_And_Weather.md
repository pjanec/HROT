<!--STATUS
state: LIVE
updated: 2026-12-23 (first walk, in progress — ui; CE-13170)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key (not yet)
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (A3) and its outline (§3.4); this file is T12's takes
  - ../../designs/minefields/ — OWNS the minefield (its form MS-U3, the lanes MR-18, the engineers' recon and clearing)
  - ../../DESIGN_Threaded_Simulation_Presentation.md — OWNS the UI → simulation write path the walk found broken in four more forms (CE-6599)
  - ../../DESIGN_Simulated_User_Input.md — OWNS the /ui/input routes the walk drives
-->
# Tutorial T12 — Mines and weather

Walked through the editor UI only (`POST /ui/input`), on `test-town`'s open ground along y 80 (the line of `mf-clear-lane-and-cross`).
⭐ Every take is a gesture a person makes; ⛔ no scenario file is edited and no authoring route is used. Model scenarios:
`mf-clear-lane-and-cross`, `mf-recon-and-mark`, `mf-strike-and-halt`, `ua-weather-regions`.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 12.1 | 🖥 | Start ▸ *New scenario…* ▸ type `test-town` ▸ OK ▸ name `tutorials/tut-12-build` ▸ Create | A new scenario on the test town. | ✅ |
| 12.2 | 🖥 | right-click the ground ▸ *Add Entity ▸ Map Graphics…* ▸ search *minefield* ▸ *Place on map* ▸ click four corners (120,65) (140,65) (140,95) (120,95) ▸ Enter | A minefield across the line of march. | ✅ |
| 12.3 | 🖥 | click the field's OUTLINE ▸ *Details ▸ Minefield* ▸ Type *AT (anti-tank)* ▸ Spacing **4** | Anti-tank mines, four metres apart. | ✅ after CE-6599 (both snapped back) — 29 AT mines |
| 12.4 | 🖥 | right-click ▸ *Add Entity ▸ Friendly…* ▸ search *truck* ▸ *BoxTruck* ▸ *Place on map* ▸ drag east at (45,80), (33,80), (21,80) | A convoy of three trucks, west of the field. | ✅ |
| 12.5 | 🖥 | BoxTruck 1 ▸ *Orders ▸ + Add task ▸ Convoy* ▸ Destination *Pick Map* (180,80) ▸ Apply; BoxTruck 2 / 3 the same with *Lead* BoxTruck 1, *Rank* 1 / 2 | The convoy drives east, the lead first. | ✅ |
| 12.6 | 🖥 | *Add Entity ▸ Friendly…* ▸ search *engineer* ▸ *Mine Clearer (engineer tank)* ▸ place at (92,72), facing east | The engineers' mine clearer. | ✅ |
| 12.7 | 🖥 | the clearer ▸ *Orders ▸ + Add task ▸ Casualties and engineering ▸ Clear lane* ▸ Field: type *Minefield* ▸ *Minefield 1* ▸ Start X 112 Y 80 · End X 148 Y 80 ▸ Apply | It cuts a lane along the line of march. | ✅ after CE-6600 (the field was in no list) — Start / End typed: no *Pick Map* (CE-6601) |
| 12.8 | 🖥 | *Add Entity ▸ Map Graphics…* ▸ *Weather Region* ▸ four corners (150,40) (215,40) (215,120) (150,120) ▸ Enter ▸ its fog … | Fog beyond the field. | ⛔ drawn (*Weather Region 1*), but its fog cannot be set (CE-6602) — no fog row |
| 12.9 | 🖥 | *File ▸ Save Scenario As…* ▸ `tutorials/tut-12-mines-and-weather` ▸ Save | The answer key. | ✅ |
| 12.10 | 🎬 | ▶ Preview: the clearer cuts its lane, the trucks come on | The lane, then the convoy through it. | see §3 |

## 2. What the walk found

| id | P | what | owner | state |
|---|---|---|---|---|
| CE-6599 | P1 | the minefield form's edits (and the air-arena, animal-area and home-runway forms') were lost on the threaded editor | ui | ✅ fixed (`0e93695f`) |
| CE-6600 | P1 | a drawn minefield was born nameless — Clear lane's *Field* list showed only the trucks, the map pick never took it | ui | ✅ fixed (`6a0169ae`) |
| CE-6602 | P2 | a weather region's weather cannot be set in the UI (no weather tab; the inspector's double-click edit did not open) | ui | 📋 open |
| CE-6601 | P2 | Clear lane's Start / End are bare X / Y / Z fields, no *Pick Map* | behaviors (the params DTO) | 📋 open |
| CE-6592 | P3 | a minefield selected only by its outline · unit tabs on its Details · a stale *Draw Area* hint after finishing an area · the *engineer* search lists insurgent machine gunners | ui | 📋 open (added to the row) |
