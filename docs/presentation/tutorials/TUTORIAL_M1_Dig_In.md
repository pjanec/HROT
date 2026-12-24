<!--STATUS
state: LIVE
updated: 2026-12-23 (first walk — ui; CE-13168)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (A1) and what "done" means (§1); this file is M1's takes
  - ../TUTORIAL_Modern_Front.md — OWNS the M-series shape (§1) and M1's first outline (§3: the slope steps, not walked here — see §2)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V trench, the foxhole and the dugout this tutorial places
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — OWNS the bunker (§14) and the trench occupation the Watch shows
  - ../../DESIGN_Simulated_User_Input.md — OWNS the /ui/input routes the walk drove (this walk added mapClick / mapView / mapDrag over HTTP, CE-6585)
-->
# Tutorial M1 — Dig in

Walked through the editor UI only (`POST /ui/input`, the 3-D map, `city-battle`'s 1 m grid), editor on `ui` at `eb06975f` + the fixes below.
⭐ Every take is a gesture a person makes; ⛔ no scenario file was edited and no authoring route was used.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 1.1 | 🖥 | Start ▸ *New scenario…* ▸ type `city-battle` ▸ OK ▸ name `tutorials/tut-m1-ground` ▸ Create | A new scenario on a terrain with a fine height grid. | ✅ (⚠ CE-6587 / CE-6590 — see §2) |
| 1.2 | 🖥 | *View ▸ 2-D / 3-D Map*; fly to the open ground west of the town (620, 100) | Dig in on open ground. | ✅ |
| 1.3 | 🖥 | toolbar *Toolbars ▾ ▸ Terrain* ▸ *Earthworks ▾ ▸ Ditch* ▸ click five points in a zig-zag (590,100) → (605,110) → (620,100) → (635,110) → (650,100) ▸ Enter | A trench is a ditch drawn as a line. · Zig-zag, so one shell cannot sweep it. | ✅ |
| 1.4 | 🎬 | close-up: the V cut into the ground, the board floor 1.5 m down | A V four metres deep, with a floor of boards to stand on. | ✅ (frame in chat) |
| 1.5 | 🖥 | *Earthworks ▾ ▸ Foxhole* ▸ one click on each flank (576,106) and (664,106) ▸ Esc | Foxholes cover the flanks. | ✅ after CE-6586 (it dug nothing before) |
| 1.6 | 🖥 | *Earthworks ▾ ▸ Dugout* ▸ click behind the trench (612,86) ▸ Esc | A dugout: a hole with a roof of branches — it hides, it does not stop. | ✅ |
| 1.7 | 🖥 | *Earthworks ▾ ▸ Side dugout* ▸ click on the trench's west leg (597,106) ▸ Esc | A side dugout: a room beside the trench, entered from its boards. | ✅ (the click snaps to the boards) |
| 1.8 | 🖥 | *Earthworks ▾ ▸ Bunker* ▸ press north of the west apex (605,113) and DRAG toward the trench ▸ release ▸ Esc | A bunker: drag to point its door at the trench. | ✅ (the drag sets heading 180) |
| 1.8b | 🖥 | turn it later: right-click the bunker ▸ *Rotate* ▸ drag around it — or select it ▸ *Details ▸ Ground ▸ Heading* ▸ type a bearing ▸ Enter | Change your mind: Rotate, or type the bearing. | ✅ after CE-6591 / 6593 / 6594 (one undo step) |
| 1.8c | 🖥 | (aside) a wrong foxhole: click it ▸ Delete — or right-click ▸ *Delete* | Delete what you placed by mistake. | ✅ after CE-6591 |
| 1.9 | 🖥 | right-click (620,80) ▸ *Add Entity ▸ Friendly…* ▸ search *infantry squad* ▸ *with its men* ▸ *Place on map* ▸ click | A Blue squad of nine, twenty metres behind the trench. | ✅ |
| 1.10 | 🖥 | the squad ▸ *Orders ▸ + Add task* ▸ *Defend* ▸ Add ▸ open the task ▸ Position *Pick Map* on the trench ▸ Search radius **30** ▸ *Pick sector on map*: left edge north-west, right edge north-east, Enter ▸ Apply | Defend the trench. · Watch the north. | ✅ (330° → 30°) |
| 1.11 | 🖥 | right-click (620,330) ▸ *Add Entity ▸ Hostile…* ▸ *Infantry Squad*, with its men ▸ place | The enemy squad, 230 m north. | ✅ |
| 1.12 | 🖥 | Squad 2 ▸ *Orders ▸ + Add task* ▸ *Attack* ▸ Target ▸ type *Infantry Squad 1* ▸ pick ▸ Apply ▸ Ctrl+S | It attacks the trench. | ✅ (⚠ the target list also offers the earthworks — §2) |
| 1.13 | 🎬 | ▶ Preview: the Blue men drop into the trench and take the boards; Red comes on; fire both ways | They take the boards and fire from the trench. | see §3 |

## 2. What the walk found

| id | P | what | owner | state |
|---|---|---|---|---|
| CE-6586 | P1 | a Foxhole / Dugout / Bunker placed from Earthworks dug nothing (born without the shape the engine reads) and broke the save's terrain overlay | ui | ✅ fixed (`d82edbe7`) |
| CE-6587 | P1 | *File ▸ New ▸ New Scenario* with a scenario open: Create did nothing and every later open was swallowed (an invisible door question) | ui | ✅ fixed (`2bbccffa`) |
| CE-6588 | P2 | a placed bunker's Details showed the shaping form (Level / Raise / Lower, "area 0 m²") | ui | ✅ fixed (`eb06975f`) |
| CE-6585 | — | an agent could not aim at a world point or steer the 3-D camera over HTTP (a person reads the status bar) | ui | ✅ built: `mapClick`, `mapView`, `mapDrag` on `/ui/input` |
| CE-6589 | P2 | a new scenario showed the LAST scenario's trench in the terrain (the bake keeps the old overlay when the new world has none) | backend | 📋 [NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Stale_Terrain_Overlay_After_Load.md) |
| CE-6590 | P1 | on the Start screen the door can still hold an invisible question (after an overwrite / recovery offer) — every later open swallowed until a restart | ui | 📋 open |
| CE-6591 | P2 | a placed earthwork could not be deleted or turned in 3-D (no pick box, only the ground menu, the raw heading read-only) — user: *"design a solution for the UI, proper one"* | ui | ✅ fixed — [TE-20](../../DESIGN_Terrain_Editor_UX.md) (`6aa1d087` + the gizmo pick box) |
| CE-6593 | P1 | on the threaded editor EVERY terrain Details edit (depth, material, heading, a block's rotate…) was written into the UI's copy and put back by the next pull | ui | ✅ fixed (`35004a3a`) |
| CE-6594 | P1 | a heading typed into a point earthwork's Ground tab never committed (the field reloaded on the commit frame) | ui | ✅ fixed (`c48296cc`) |
| CE-6592 | P3 | small: the Terrain strip opens floating over the ORBAT names (and forgets where it was moved) · *Save As* overwrote an existing scenario without asking · the Attack target list offers earthworks · a new task needs two clicks to open · `GET /ui/map/menu` lists no *Add Entity ▸* submenu | ui | 📋 open |

⚠ **Not walked: M1's slope steps** ([Modern Front §3](../TUTORIAL_Modern_Front.md) steps 3–4: a rifleman up a hill flank, a tank and a technical on ~25°). The
plan's outline for queue A1 (PLAN §3.2) is the trench; the slope part is the next M1 take, on a stage with a hill.

## 3. The answer key — `scenarios/tutorials/tut-m1-ground` ⚠

Saved from the editor (File ▸ Save As `tutorials/tut-m1-ground`), copied into git with its `checks.json` (runFor 180, anchor `redFires`).
`scripts/scenario-regression.sh tut-m1-ground` at `eb06975f`+ (1058 s wall):

| row | kind | result |
|---|---|---|
| (1) ≥ 6 Squad 1 men in fighting positions within 60 s | outcome | ✅ 45.25 s |
| (2) the defence fires from the trench | outcome | ✅ 1.98 s |
| (3) once the enemy fires, no defender upright in enemy sight 5 s | ⭐ realism | ⛔ t 7 s — *Squad 1 B Automatic Rifleman*, walking to the trench under fire |
| (4) the enemy fires back | outcome | ✅ 2 s |

⚠ **Verdict: ⚠ — a realism red owned by behaviors, [CE-6595](../../blueprints/Blueprint_Issues_Tracker.md)** ([NOTE](../../blueprints/batches/NOTE_Ui_To_Behaviors_Upright_Under_Fire_Into_The_Trench.md)).

**Re-run `2026-12-23` after behaviors' CE-6595 ("down on arrival as the bound", merged at `f263d882`; run at `6636b0b3`):** (1) ⛔ **now red** — fewer than 6 men in fighting positions within 60 s (it was ✅ 45.25 s) · (2) ✅ 1.98 s · (3) ⛔ still t 7 s, the same *Squad 1 B Automatic Rifleman* · (4) ✅ 2 s. ⇒ reported on CE-6595 (behaviors' row, R-4436: a row its lane started stays there).
The same row PASSES on `front-trench-occupy` at `974712eb` (the squad in at 27 s); M1 starts ~4 m further back with a dugout on the path, so the
walk under fire is longer — the gap is the behaviour (a man moving to his position under fire stays upright), not this scenario. ⛔ The scenario is not
bent to pass (R-3130). **Golden: none** until row (3) is green; then `golden: {every: 10}`.
