<!--STATUS
state: LIVE
updated: 2026-12-24 (first walk — ui; PLAN_Tutorials R7)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R7) and its outline; this file is T17's takes
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the lift and the train (§7.6a stage D) and, since this walk, their editor authoring (§7.13, CE-6621…CE-6625)
  - ../../DESIGN_Add_Entity_Picker.md — OWNS the Add Entity gallery (the two cars as map graphics, the cabins out of Buildings)
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab (Move, Hold)
-->
# Tutorial T17 — Moving rooms: a lift and a train that carry men

Walked through the editor UI only (`POST /ui/input` with `mapClick` / `mapDrag` / `mapView`), editor on `ui`. ⭐ Every take is a gesture a person
makes; ⛔ no scenario file is edited and no authoring route is used (one exception, said: take 17.1's blank scenario came from `POST /scenario/new`
because the Start screen's *Create* did nothing — CE-6626). Model scenarios, green at the start (PLAN §1): `mb-lift-ride` 6/6, `mb-train` 9/9.

⛔ **The walk could not start without four editor gaps fixed** (CE-6621…CE-6624, §2): neither car could be placed, *Buildings* offered a static
cabin, a placed train car had no route, and nothing could couple cars. They were designed (moving rooms §7.13, with its mockup) and built first.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 17.1 | 🖥 | Start ▸ *New scenario…* ▸ `city-battle` ▸ OK ▸ folder `tutorials` ▸ Create | A blank scenario in the city. | ⚠ *Create* did nothing (CE-6626); the blank came from `POST /scenario/new`, then *File ▸ Save As* `tutorials/tut-17-moving-rooms` |
| 17.2 | 🖥 | right-click the ground ▸ *Add Entity ▸ Neutral…* ▸ search *lift* ▸ *Lift house* ▸ *Place on map* ▸ click (725, 73) ▸ Esc | A three-storey house with no stairs — only a lift shaft. | ✅ (after CE-6622 the search shows the house, not the static *Lift cabin*) |
| 17.3 | 🖥 | select the house ▸ **F** (frame it) — the shaft is the square at its east end | The shaft. | ✅ |
| 17.4 | 🖥 | right-click the ground ▸ *Add Entity ▸ Map Graphics…* ▸ *Lift car* ▸ *Place on map* ▸ drag from the shaft's middle (734, 76) westward ▸ Esc | The lift car, its door to the landings. | ✅ after CE-6621 (it was not offered anywhere) |
| 17.5 | 🖥 | *Add Entity ▸ Friendly…* ▸ *Rifleman* ▸ *Place on map* ▸ click inside the house, ground floor (727.5, 74.5) ▸ Esc | A rifleman downstairs. | ✅ (a right-click INSIDE the house opens the house's own menu — no *Add Entity*; open the picker from outside, then click inside) |
| 17.6 | 🖥 | *Orders ▸ + Add task ▸ Move* ▸ *Pick Map* ▸ click the spot (727.5, 76) ▸ type **8** in the third (height) field ▸ Apply | Go to the top floor. | ✅ (the pick writes z 0, and PgUp does not choose a storey while picking — P3, §2) |
| 17.7 | 🖥 | *Add Entity ▸ Map Graphics…* ▸ *Train car* ▸ *Place on map* ▸ drag (705, 55) → east; again (696.4, 55) → east ▸ Esc | Two train cars, one behind the other. | ✅ after CE-6623 — each is born with a 40 m route ahead of it |
| 17.8 | 🖥 | select *Train Car 1* ▸ toolbar *Edit Shape* — drag its second station if you want it elsewhere | Its route: two stations, 40 m apart. | ✅ (not moved in the key) |
| 17.9 | 🖥 | select *Train Car 2* ▸ *Unit* ▸ *Coupled behind* ▸ *Couple behind…* ▸ click *Train Car 1* | Car 2 is coupled behind car 1, 8.6 m. | ✅ after CE-6624: the row reads *8.6 m behind Train Car 1*, the Route line *follows the car in front* |
| 17.10 | 🖥 | *Add Entity ▸ Friendly…* ▸ *Rifleman* ▸ two clicks, in car 1 (705, 55) and in car 2 (696.4, 55) ▸ Esc | A man in each car. | ✅ |
| 17.11 | 🖥 | each rider ▸ *Orders ▸ + Add task ▸ Hold* ▸ Apply | They hold — and ride. | ✅ (without an order a rider may step off at the first stop — §2, NOTE to behaviors) |
| 17.12 | 🖥 | *File ▸ Save*; Preview ▸ Play | The rifleman calls the lift, rides up, walks out on the top floor; the train runs to its second station with both men aboard and shuttles back. | ✅ in the key (§3); ⚠ one live preview stopped the lift at the MIDDLE floor (§2) |

## 2. What the walk found

| id | priority | finding | owner | state |
|---|---|---|---|---|
| [CE-6621](../../blueprints/Blueprint_Issues_Tracker.md) | P1 | a lift car and a train car could not be placed from the editor (no `TkbMasterDto` ⇒ the picker dropped them) | ui | ✅ fixed `fe3d3e593` — Map Graphics rows, the ladder's shape; tiles draw the mockup's elevator / train glyphs (`fca26c45b`) |
| [CE-6622](../../blueprints/Blueprint_Issues_Tracker.md) | P2 | *Buildings* offered the cars' cabins (*Lift cabin* — a static box that never moves; *Swift deck*) | ui | ✅ fixed `fe3d3e593` |
| [CE-6623](../../blueprints/Blueprint_Issues_Tracker.md) | P1 | a placed train car had no route ⇒ it never moved, and *Edit Shape* had nothing to edit | ui | ✅ fixed `fe3d3e593` — born with two stations along its heading |
| [CE-6624](../../blueprints/Blueprint_Issues_Tracker.md) | P1 | no editor path to couple cars; a car's Unit tab showed a soldier's rows | ui | ✅ fixed `fe3d3e593` — *Track* section + *Coupled behind* (attribute `Track.CoupleTo`) |
| [CE-6625](../../blueprints/Blueprint_Issues_Tracker.md) | P1 | a SAVED train's trailing car never moved after a reload: its coupling (a plain `Entity`) resolved in the load's scratch world (`mb-train` passed by a coincidence of handles) | ui (terrain's component) | ✅ fixed `fca26c45b` — an `EntityLink` (R-184) |
| [CE-6626](../../blueprints/Blueprint_Issues_Tracker.md) → [CE-6590](../../blueprints/Blueprint_Issues_Tracker.md) | P1 | Start ▸ *New scenario* ▸ *Create* did nothing (the name had an autosave: its *Recover?* question went to the threaded editor's undrawn SIM-side run choice, and the busy door swallowed every later click) | ui | ✅ fixed — the New service opens through the UI's logic |
| [NOTE](../../blueprints/batches/NOTE_Ui_To_Behaviors_Idle_Rider_Steps_Off_A_Train.md) | P2 | a rider with NO order stepped out of car 2's open side door at the first stop and was left behind (car 1's rider stayed); with *Hold* both ride — the CE-5074 shape: a small move from inside a car planned on the ground's mesh | behaviors | 📋 noted |
| — | P2 | one live PREVIEW (threaded, entered at sim 24 s) stopped the lift at the middle floor: the rider got out at z 5, his move `FailedBlocked`, the car stood open at landing 1; ⛔ not reproduced in the key's deterministic run (top floor at 20.5 s, three runs) | terrain | 👁 watched — named here, no row until it reproduces |
| [CE-6592](../../blueprints/Blueprint_Issues_Tracker.md) | P3 | a house's right-click menu offers soldier items (*Embark…*, *Add rule about this unit*, *Copy plan*) and no *Add Entity* · a car still shows *Brain* and *Orders* tabs · a *Move* pick writes z 0, not the ground's 2 m, and PgUp does not choose a storey while picking · the New-scenario folder pane says *(empty)* for `tutorials` · a new / saved-as scenario never appears in Recent | ui | appended |

## 3. The answer key

`scenarios/tutorials/tut-17-moving-rooms` (saved from the editor after take 17.11), `checks.json` — 12 rows:

| row | kind | what |
|---|---|---|
| L1 | feature | Rifleman 1 rides the lift to the top floor (727.5, 76, 8) within 1 m before 90 s |
| L2 | realism | his move never fails |
| L3 | realism | he never passes a wall of the cabin |
| T1 | feature | the train reaches its second station (745, 55) before 40 s |
| T2 | feature | the coupled car stands 8.6 m behind it (736.4, 55) |
| T3 / T4 | feature | each rider is aboard his car, standing |
| T5 / T6 | feature | each holding rider is carried to the second station in his car |
| R3 | realism | nobody is left at the first station once the train has gone |
| R1 / R2 | realism | nobody passes a wall of either car |

⭐ **PASS 12/12** (`scripts/scenario-regression.sh tut-17-moving-rooms`, 287 s): the lift at 20.5 s, the train at its second station at 28 s with car 2
8.6 m behind, both riders carried. The models stay green: `mb-lift-ride` 6/6, `mb-train` 9/9.
