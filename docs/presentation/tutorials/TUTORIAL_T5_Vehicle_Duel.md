<!--STATUS
state: LIVE
updated: 2026-12-24 (first walk — ui; PLAN_Tutorials R3, CE-13185)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R3); this file is T5's takes
  - ../TUTORIAL_Editor_House_Defence.md — §1 the T5 outline
  - ../../designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — §4a CE-2232 (shoot and scoot) — this walk is its first live measurement
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab (Attack, its target pick)
-->
# Tutorial T5 — Vehicle duel

Walked through the editor UI only (`POST /ui/input`), editor on `ui`. ⭐ Every take is a gesture a person makes. Models at the start (PLAN §1): `ua-tank-corner`
✅ 3/3 · `ua-technical-scoot` ✅ 4/4 (neither judges the scoot itself).

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 5.1 | 🖥 | Start ▸ *New scenario…* ▸ open *Blank, on a terrain* ▸ *demo-city* ▸ OK ▸ folder `tutorials` ▸ name `tut-5-vehicle-duel` ▸ Create | A long avenue in the city. | ✅ (⚠ typing *demo-city* in the search also matches the RECIPE of that name, and it came first — the walk picked it by mistake and deleted its two riflemen) |
| 5.2 | 🖥 | right-click the avenue's south end (332, 30) ▸ *Add Entity ▸ Friendly…* ▸ *M2 Bradley IFV* ▸ *Place on map* ▸ **drag** north ▸ Esc | A Bradley at the open end of the avenue. | ✅ (the drag sets its heading) |
| 5.3 | 🖥 | right-click behind the house at the north end (291, 650) ▸ *Add Entity ▸ Hostile…* ▸ search *technical* ▸ *Technical (ATGM)* ▸ *Place on map* ▸ drag south ▸ Esc | A pickup with an anti-tank missile, hidden behind a house 600 m away — its gunner and Kornet come with it. | ✅ |
| 5.4 | 🖥 | *Technical ▸ Orders ▸ + Add task ▸ Attack* ▸ *Target* ▸ *M2 Bradley IFV 1* ▸ Apply | It is told to attack the Bradley. | ✅ (⚠ with no order neither moves — §2; the target pick also lists its own gunner and Kornet — P3) |
| 5.5 | 🖥 | *File ▸ Save*; Play | The technical edges out to the corner, fires, and pulls back behind its house. | ✅ fires at 15.6 s, back 6.6 m by 18.3 s |
| 5.6 | 🖥 | (watch) | The Bradley, alone in the open, is hit. | ✅ destroyed at 17.75 s — ⚠ it never fires back nor reverses (§2, NOTE to behaviors) |

## 2. What the walk found

| id | what | resolved |
|---|---|---|
| [NOTE → behaviors](../../blueprints/batches/NOTE_Ui_To_Behaviors_T5_Exposure_Cycle_Live.md) | CE-2232 live: with NO order nobody engages (both SOPs hold; the outline's "no order" does not start a duel); with *Attack* the technical scoots 6.6 m after its shot and never enters the open; the Bradley in the open never fires and never moves | open (behaviors) |
| P3 (CE-6592) | the Attack target pick lists the attacker's own gunner and Kornet · the New-scenario search lists a recipe and a blank terrain of one name with the recipe first | noted |

No editor gap blocked the walk.

## 3. The answer key

`scenarios/tutorials/tut-5-vehicle-duel` — `checks.json` 4 rows, `runFor` 90: **✅ PASS 4 / 4** (`2026-12-24`).

| row | kind | what | t |
|---|---|---|---|
| S1 | outcome | the technical fires its Kornet | 15.6 s |
| S2 | ⭐ realism | after firing it pulls back toward its hide within 10 s | 18.25 s |
| R1 | ⭐ realism | it never drives out into the open avenue | — |
| O1 | outcome band | the Bradley, caught in the open, is destroyed | 17.75 s |
