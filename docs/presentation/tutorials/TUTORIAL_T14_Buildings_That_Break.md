<!--STATUS
state: LIVE
updated: 2026-12-24 (first walk — ui; CE-13179)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R4) and its outline; this file is T14's takes
  - ../../DESIGN_Glass_Windows.md — OWNS a window's pane: crack, break (§7 the model scenario gw-shoot-the-window)
  - ../../designs/weapons/DESIGN_Weapon_Systems.md — OWNS the explosive charge as a weapon system; WS-5's Add Entity entries (CE-6616)
  - ../../DESIGN_Add_Entity_Picker.md — OWNS the Add Entity gallery and its groups (Weapon systems, CE-6616)
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab: the Wait task (E9) and the "then" picker
  - ../../DESIGN_Decision_Layer.md — OWNS reactions against tasks (§4.1: a reaction over an empty slot simply starts — why a Wait does not hold a man)
-->
# Tutorial T14 — Buildings that break

Walked through the editor UI only (`POST /ui/input` with `mapClick` / `mapView`), editor on `ui`. ⭐ Every take is a gesture a person makes;
⛔ no scenario file is edited and no authoring route is used. Model scenarios, green at the start (PLAN §1): `gw-shoot-the-window` 5/5,
`bd-destruction` 11/11, `sc-tank-through-garage` 6/6.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 14.1 | 🖥 | Start ▸ *New scenario…* ▸ *Blank, on a terrain* ▸ `bt-range` ▸ OK ▸ name `tutorials/tut-14-build` ▸ Create | A blank scenario on the building range. | ✅ |
| 14.2 | 🖥 | right-click inside House A by its east window ▸ *Add Entity ▸ Friendly…* ▸ *Rifleman* ▸ *Place on map* ▸ click (108.4, 103.6) ▸ Esc; *Unit ▸ Name* `Window Man` | A man stands behind the glass. | ✅ |
| 14.3 | 🖥 | *Brain ▸ Assign ▸ Rules of engagement*: *Fire* Hold fire, *Reactions* Stay on task | He holds his fire. | ✅ |
| 14.4 | 🖥 | right-click the street ▸ *Add Entity ▸ Hostile…* ▸ *Rifleman* ▸ *Place on map* ▸ three clicks (128, 103.6) (128, 102.4) (128, 104.8) ▸ Esc | Three riflemen in the street. | ✅ |
| 14.5 | 🖥 | each rifleman ▸ *Orders ▸ + Add task ▸ Attack* ▸ *Target* Window Man ▸ Apply | They attack him — through the window. | ✅ (an un-applied task is dropped without a word when another unit is selected — noted, §2) |
| 14.6 | 🖥 | right-click west of House A ▸ *Add Entity ▸ Friendly…* ▸ *Rifleman* ▸ three clicks (96, 104) (88, 103) (88, 105); names `Charge Man`, `Breach 1`, `Breach 2` | A sapper and two men to go in. | ✅ |
| 14.7 | 🖥 | right-click beside the Charge Man ▸ *Add Entity ▸ Friendly…* ▸ search *charge* ▸ *Explosive charge* (Weapon systems) ▸ place at (96.5, 105.5); Charge Man ▸ *Unit ▸ Carries ▸ Add…* ▸ click the charge | He carries an 8 kg charge. | ✅ after CE-6616 (no weapon system — the charge included — could be added in the UI) |
| 14.8 | 🖥 | Charge Man ▸ *Orders*: *Move to location* (99.45, 104), speed 1.5, arrival radius 0.3; then *Detonate charge*, Seconds 1 ▸ Apply | He walks to the wall and sets it off. | ✅ |
| 14.9 | 🖥 | each breacher ▸ *Brain ▸ Reactions* Stay on task; *Orders*: *Hold*, then *after* 0.25 min; *Move to location* (103, 104), speed 2, radius 1 ▸ Apply | They hold back, then walk in through the gap. | ✅ — ⚠ with a **Wait** first they walked up to the wall during it and the blast hit them: a Wait hands the man to his own reactions (by design, E9); **Hold** is the step that keeps him back |
| 14.10 | 🖥 | *File ▸ Save Scenario As…* ▸ folder *tutorials* ▸ `tut-14-buildings-that-break` ▸ Save | The answer key. | ✅ (the dialog opened at the root, not in `tutorials/` — §2) |
| 14.11 | 🎬 | ▶ Preview: the riflemen fire, the pane breaks, the Window Man falls; the charge bursts at the wall; 15 s later both men walk in through the gap | The glass breaks · the wall opens · they go in. | ✅ live: both breachers at (103, 104) inside House A by 25 s |

*The tank through a garage (`solid-yard`) is the second key, walked next.*

## 2. What the walk found

| id | what | state |
|---|---|---|
| [CE-6616](../../blueprints/Blueprint_Issues_Tracker.md) | an explosive charge — and every weapon system — could not be added in the UI: hidden "until the drawings exist", and they did | ✅ fixed `29c88b94b` (+ 10 atlas photos) |
| — | a **Wait** step does not keep a man still: his reactions take the empty slot even under *Stay on task* (`BehaviorIngressSystem.AdmitsWithReactions` rule ②) | ⭐ by design (Mission Plan Editor E9: a Wait hands the man to his SOP) — the tutorial teaches **Hold** |
| P3 | the Wait / *after* field is in minutes with one decimal: 15 s shows as `0.2 min` (the row's title says 15 s) | noted |
| P3 | a scenario made with *New scenario* is not in *Recent* (neither `tut-13-bridging-build` nor `tut-14-build`) | noted |
| P3 | reopened from `tutorials/`, the scenario is titled `tut-14-build` and *Save As* opens at the root | noted |
| P3 | the scenario stays *dirty* right after Save | noted (cf. CE-6592) |

## 3. The answer keys

`scenarios/tutorials/tut-14-buildings-that-break` — W1–W4 the window (gw-shoot-the-window's rows), B1–B3 the breach (bd-destruction act (a)),
R1–R2 realism: neither breacher is beside the charge before it bursts. ⭐ **PASS 9/9** (`scripts/scenario-regression.sh`, 40 s: the pane breaks at 0.35 s, the charge bursts at 4.45 s, both men inside at 23.3 s).
