<!--STATUS
state: LIVE
updated: 2026-12-15 (§7 T3 — a helicopter and an armed vehicle ordered while it runs, measured; CE-4975) · 2026-12-13 (3-D FIRST — the user: "focus the authoring on the 3d map"; §2.10 walk; §6 one priority table) · 2026-12-13 (first version — coordinator; T1 walked in the running editor, T1b walked, T2 blocked)
current-answer: §1 the plan · §2 T1 · §3 T1b · §4 T2 · §5 the answer-key scenarios · §7 T3 (live orders) · §8 T4 (defend an area) · §6 what blocks filming
stale-below: nothing
known-rot: none
related-designs:
  - PLAN_Tutorials.md — OWNS the ORDER and the live STATE of every tutorial still to walk (T3 re-walk, T5–T8, T9–T12; R-4434); this file keeps T1–T4b and the T3 measurements
  - ../UX/DESIGN_Scenario_Lifecycle_Review.md — OWNS the findings this walk produced (§2.9 LC-22…LC-33 in 2-D, §2.10 LC-34…LC-42 in 3-D); a blocked take names its LC row
  - SCREENPLAY_HROT.md — the product video's screenplay; this file uses its take format (type · on screen · subtitles)
  - ../RUNBOOK_Filming.md — filming a scenario in the editor and in Unreal
  - ../designs/IG/DRAFT_Unreal_Image_Generator.md — demo-city-green as a filming terrain (the Unreal side)
  - ../UX/DESIGN_Mission_Plan_Editor.md — the Orders tab and the task picker T1b teaches; the map's *Add task ▸* (M3) is NOT built
  - ../DESIGN_Add_Entity_Picker.md — the picker T1 teaches (Recent, groups, search, the floor hint)
  - ../designs/group-maneuvers/DESIGN_Urban_Fight_Suite.md — U3 (house defence v clearing) is T2's grown-up form
  - ../TUTORIAL_Universal_Soldier.md — how CombatPosture and a plan of legs fight (T1b's narration source)
-->
# Tutorial — a house defence in the editor, for a video with subtitles

🔒 User, `2026-12-13`: *"prepare some scenario editing tutorial for a small infantry combat scene in urban environment … on a demo city terrain
(the green one prepared for nice unreal visuals) … one defender already in the house and one attacker … picking and placing the entities to a terrain,
giving them the instructions how they should behave, maybe using mission plan … Another tutorial is an extension, using squad on both sides."* ·
*"split works · gaps need to be fixed before"* (R-4390).

## 1. The plan

⭐ **`2026-12-23`: the order and the state of every tutorial still to walk live in [PLAN_Tutorials.md](PLAN_Tutorials.md) (R-4434)** — T8a is queue B1, the T3 re-walk waits on CE-4992; the rows below keep their history.

| # | story | teaches | model scenario | state |
|---|---|---|---|---|
| **T1** — ⭐ the EDITING tutorial (R-4398: *"T1 good as editing tutorial"*) | one defender upstairs in a house · one attacker in the street | new scenario on a terrain · pick and place · upper floor · cover cars · a squad of one · a task · Preview | `bt-window-duel` | ⏳ blocked by LC-22, LC-24 |
| **T1b** | the same attacker follows a PLAN: move to cover → attack | the Orders tab · *+ Add task* · map picks · the target list | `TUTORIAL_Universal_Soldier` §4 | ✅ walkable today |
| **T2** | a squad defends the house · a squad gathers round the corner, then attacks it | squads with their men · roles · squad tasks | `sq-defend-house` | ⏳ blocked by LC-22, LC-23, LC-25 |
| **T4** | a squad defends a crossroads with a DRAWN SECTOR; an enemy squad comes down the street | the Defend order · search radius · the sector | — | ✅ answer key `tut-4-defend-area` (the sector now drawn, CE-4984 ✅) · ⏳ T4b (a platoon) after CE-4988 |
| **T3** | a helicopter and an armed vehicle ADDED while it runs, ordered to Move, then Attack | Add Entity in Preview · the Orders tab on a live unit | — | ⏳ Move ✅, the vehicle's Attack blocked by CE-4975 (§7) |
| **T5** *(proposed `2026-12-16`)* | a vehicle duel: a Bradley vs an ATGM technical in the streets | shoot and scoot: the technical scoots, the Bradley reverses into its hide, smoke on a launch — no order needed (`BasicVehicleSop`) | `ua-tank-corner` ✅ · `ua-technical-scoot` ⏸ | ⏳ walk first (CE-2232 unmeasured) |
| **T6** *(proposed)* | a tank platoon attacks | the platoon's own tactics | `ua-hill-attack` ✅ (a crest only) | ⛔ waits on **CE-4993** — vehicle-unit tactics are missing; ⛔ not the squad plays (R-4400) |
| **T7** *(proposed)* | a mechanised column ambushed | a hit carrier: its squad dismounts under fire and fights | `uc-convoy-hit-ifv` ✅ | ⏳ (the vehicles overwatching their dismounts: CE-4993) |
| **T8a–c** *(proposed)* | embark / ride / dismount: an APC drop-off (T8a), a helicopter air assault (T8b), embark during the run (T8c) | *Put aboard*, a route with *Hold: Unload / Pickup*, the squad's order after it dismounts | `ua-air-assault` ✅, `uc-convoy-hit` ✅ | ⏳ walk T8a first — 4 editor questions unmeasured |

**Stage** (walked): `demo-city-green`, the residential "battle street" (x ≈ 650, north–south). Defender in `res-bw-05` (house-3f, west side,
door to the street), floor 1 of 0–2 → z 3 m, at (635.5, 70). Attacker 50 m north in the street (650, 118). Cars at (657, 92) and (645, 108).
[`premises.json`](../../assets/terrain/demo-city-green/premises.json) already promises the upper windows on this street see down it.

⭐ **The editor clips are shot in the 3-D MAP** (R-4391 — 🔒 user: *"most users would use the HROT's 3d map for editing the scenario … focus the authoring on the 3d map mainly"*); 2-D only where 3-D cannot do the step yet (LC-34).

Take types as in [`SCREENPLAY_HROT.md`](SCREENPLAY_HROT.md): 🖥 editor clip · 🎬 3-D / Unreal clip. Subtitles: one card ≈ 3 s.

## 2. T1 — one defender, one attacker

| # | type | on screen — the exact gesture | subtitles | walked |
|---|---|---|---|---|
| 1.1 | 🖥 | start screen ▸ *New scenario…* ▸ *Blank, on a terrain* ▸ `demo-city-green` (the preview: origin, "the terrain is fixed from now on") ▸ OK ▸ name `tut-1-house-duel` ▸ Create | Every scenario starts on a terrain. · Pick it once — it stays. | ✅ |
| 1.2 | 🖥 | *View ▸ 2-D / 3-D Map*; fly to the street — the status bar shows x / y / z | Author in the 3-D world. · The status bar shows where you point. | ✅ |
| 1.3 | 🖥 | right-click a house ▸ *Add Entity* ▸ *Friendly…* ▸ search *rifle* ▸ *Rifleman* ▸ *Place on map* | Right-click the map to add anything. · Search by name. | ✅ |
| 1.4 | 🖥 | hover the house: *level 0 of 2 · PgUp / PgDn* — PgUp to *level 1* — click | Inside a building, choose the floor. | ⛔ in 3-D (LC-34: the roof only) · ✅ in 2-D |
| 1.5 | 🖥 | *Terrain* toolbar ▸ *Place a car* — two clicks in the street | Cars give the attacker cover. | ✅ |
| 1.6 | 🖥 | *Add Entity ▸ Units ▸ Infantry Squad* beside the house · the rifleman ▸ Unit ▸ *Commander…* ▸ the squad (or drag him onto it in the ORBAT) — the window-duel way: a defender is a SQUAD OF ONE, because defending a house (window posts) is a squad play (`SquadDefend`) | One man is still a squad. · The squad gives him his windows. | ✅ LC-22 fixed (CE-4950) |
| 1.7 | 🖥 | the squad ▸ Orders ▸ *+ Add task* ▸ *Squad defend* ▸ *Pick Map* the house ▸ ⭐ **Search radius 8** (posts in THIS house — the default 30 m gives no fight, CE-4969) ▸ Speed 2 ▸ Apply | Pick the house. · Keep the search to this house. | ✅ walked live `2026-12-14` (CE-4970 fixed) · ⚠ re-editing a SAVED plan zeroes its Position until CE-4974 |
| 1.8 | 🖥 | right-click the street ▸ *Add Entity ▸ Hostile…* ▸ *Rifleman* ▸ place | Now the enemy. | ✅ (LC-30: named *Rifleman 2*) |
| 1.9 | 🖥 | select him ▸ Orders ▸ *+ Add task* ▸ *Attack* ▸ Target: *Rifleman 1* (the list shows side and distance) ▸ Apply | An order is a task in his plan. | ✅ |
| 1.10 | 🖥 | Save (Ctrl+S) ▸ ▶ (Preview) ▸ 4× | Save, then press play. | ✅ |
| 1.11 | 🎬 | the duel from the street (Unreal) | The defender shoots from the window. · The attacker uses the cars. | ⏳ after LC-24 |
| 1.12 | 🖥 | ■ — back to the authored start | Stop — and you are back at the start. | ✅ |

## 3. T1b — the attacker's plan (walked live `2026-12-14`, answer key `tut-1b-house-duel-plan`)

| # | type | on screen | subtitles | walked |
|---|---|---|---|---|
| 2.0 | 🖥 | *File ▸ Save Scenario … As…* (a copy of T1) ▸ right-click the street ▸ *Add Entity ▸ Neutral…* ▸ search *car* ▸ *Sedan* ▸ *Place on map* | Give him cover. | ✅ |
| 2.1 | 🖥 | the attacker ▸ Orders ▸ *+ Add task* ▸ *Move* ("Moves to a location") ▸ Add | A plan is a list of tasks. · Each starts when the last is done. | ✅ |
| 2.2 | 🖥 | the new task lands LAST ⇒ its ⋮ ▸ *Move up* | Order them. | ✅ (⚠ dragging the row handle does not reorder) |
| 2.3 | 🖥 | expand *Move* ▸ Location *Pick Map* ▸ click behind the car ▸ Apply ▸ Ctrl+S | Pick the place on the map. | ✅ |
| 2.4 | 🖥 | the plan drawn on the map: numbered markers; right-click the unit ▸ *Edit plan on the map* ▸ drag marker 1 | Drag a marker to change the route. | ⏳ not walked yet (drag exists since CE-4960) |
| 2.5 | 🖥 / 🎬 | ▶ — he runs to the car (3.5 s), fires from behind it (4.9 s), the defender answers from the window (9.8 s) — and the attacker wins: the defender is down at 41.25 s | — | ✅ (deterministic, re-measured `2026-12-16` after backend's CE-2584: before it he held his fire behind the car until 36.3 s and lost; ⭐ the winner is not the lesson — the plan is, R-4398) |

⚠ The design's *right-click the ground ▸ Add task ▸ Move here* ([Mission Plan Editor §2.1](../UX/DESIGN_Mission_Plan_Editor.md)) is NOT built
(§5.12: waits for the action catalogue's ground target, ui A5) — the takes use the Orders tab.

## 4. T2 — squad against squad (rebuilt `2026-12-15` per R-4395, answer key `tut-2-squad-house`)

🔒 User, `2026-12-15`: *"replace the T2, the goal is to make tutorials, not regression tests"*. The enemy squad now starts **round the corner**,
out of the house's sight, gathers, then assaults.

| # | type | on screen | subtitles | walked |
|---|---|---|---|---|
| 3.1 | 🖥 | right-click behind the house ▸ *Add Entity ▸ Friendly…* ▸ *Units* ▸ *Infantry Squad* (**with its men** ticked) ▸ *Place on map* | A squad comes with its men. | ✅ (9 men, each named by role) |
| 3.2 | 🖥 | the ORBAT: expand the squad — Leader, A / B Team Leader, Automatic Rifleman, Grenadier, Rifleman | Each man has his role. | ✅ |
| 3.3 | 🖥 | the squad ▸ Orders ▸ *+ Add task* ▸ *Defend* ▸ *Pick Map* the house ▸ **Search radius 8** ▸ Speed 2 ▸ Apply | The squad posts its men at the windows. | ✅ |
| 3.4 | 🖥 | right-click on the CROSS STREET, west of the corner (≈ 470, 158) ▸ *Hostile…* ▸ *Units ▸ Infantry Squad* (with its men) | The enemy gathers out of sight. | ✅ — ⚠ the walk MOVED a placed squad: a band select + a drag on a member (CE-4977, a squad drag snaps back) |
| 3.5 | 🖥 | its Orders ▸ *Move* ▸ *Pick Map* the assembly point behind the corner houses (≈ 605, 160) ▸ **Speed 3** ▸ *+ Add task* ▸ *Attack* ▸ Target *Infantry Squad 1* ▸ Apply ▸ Ctrl+S | First to the corner, then the assault. | ✅ |
| 3.6 | 🎬 | Preview: the gathering (×4 time, or a cut), the squad coming round the corner, the fight at the windows | — | 📐 measured (deterministic, 240 s) |

📐 **What the fight is (measured `2026-12-15`, editor at `40082d3754`):** Squad 2 walks unseen to its assembly point (the Leader there at **125 s**),
the attack starts and one of them comes past the corner toward the house at **155 s**; the fight opens at **~170–180 s** (Squad 2's B Team Leader at 169 s, Squad 1's A Grenadier answers at 182 s — re-measured `2026-12-15` after backend CE-3575), and each side has a man down by **~182–189 s**. ⭐ The walk is two minutes: film it at ×4
or cut. ⚠ Starting closer (545, 158) puts the attackers in sight of the defenders while they are still walking to their window posts (contact at
15 s) — the 75 m of extra street is what lets the defence get in first.

⛔ **HISTORY — the first T2 (`2026-12-14`):** Squad 2 started in the battle street at (650, 186), in the house's view, opened fire at ~117 m at 14 s and
never reached its assembly point — a long-range firefight, no assault.

## 5. The answer-key scenarios — the tutorial's regression tests (R-4277)

Built THROUGH THE UI once the blockers are fixed, saved under `scenarios/tutorials/`, each with `checks.json`:

| scenario | expect rows |
|---|---|
| ✅ `tut-1-house-duel` — **built in the UI and committed `2026-12-14`** | the defender fires (12.75 s) · the attacker fires (0.35 s) · the attacker clears the house (the defender ≤ 30 %, 47.75 s) — PASS, golden captured; re-measured `2026-12-16` on `coordinator` after backend's CE-4975 and behaviors' CE-4991 / CE-3577 (was 17.9 / 4.5 / 55 s) |
| ✅ `tut-1b-house-duel-plan` — **built in the UI and committed `2026-12-14`** | the attacker reaches the car (3.5 s) · both fire (4.9 s / 9.8 s) · the attacker, following his plan, puts the defender down (39 s) — golden captured; re-keyed `2026-12-16` after CE-2584 (it was the defender holding, 39.5 s); re-measured after CE-4975 / CE-4991 |
| ✅ `tut-4-defend-area` — **built in the UI `2026-12-15` (R-4397)** | the defence fires before 90 s (66.9 s) · the enemy never reaches the far crossroads · the enemy fires back (67.6 s) · a man down each side (100 s / 68.5 s) — ✅ **GREEN again `2026-12-16` evening** (behaviors' CE-4989 fire discipline + backend's CE-3575): an attacker down at 100 s, golden re-captured — it was red after CE-2584 (no attacker down in 240 s) |
| ✅ `tut-2-squad-house` — **rebuilt in the UI `2026-12-15` (R-4395)** | Squad 2's Leader at the assembly point (125 s) · one of them past the corner (155 s) · Squad 2's B Team Leader fires (169 s) · Squad 1's A Grenadier fires (182 s) · a man down on each side (182 / 189 s) |
| ✅ `tut-4b-defend-area-platoon` — **written by behaviors from T4's file `2026-12-16` (CE-4988)** | the line engages (a line squad fires — ⭐ CE-5067 `2026-12-20`: the 90 s window dropped, R-3130; 67 / 92 / 153 s across runs is the platoon's hold-fire plan, not a realism cue) · the enemy never reaches the far crossroads · an enemy man down (100.75 s) · the enemy fires back (67.9 s) — PASS; ⏳ re-walk through the UI for the take |

## 7. T3 — an aircraft and an armed vehicle ADDED WHILE IT RUNS (measured live `2026-12-15`, editor at `40082d3754`)

🔒 User, `2026-12-15` (R-4395): *"when adding helicopter or armed ground vehicle to the running scenario and ordered them to move or attack, it did
nothing; this would be a good other part to show working"*. Walked in Preview of `tut-walk-t1` (Rifleman 2 = the Hostile attacker, at the house):

| unit, added live | order (Orders tab ▸ *+ Add task* ▸ Apply) | what happened (read back over `GET /entities/{id}` + `/brain`) | verdict |
|---|---|---|---|
| AH-64 Apache (right-click ▸ *Add Entity ▸ Friendly* ▸ *Aircraft*) | *Move* (Pick Map) | flew there and climbed to ~100 m; the task ends Done | ✅ works |
| AH-64 Apache | *Attack* ▸ Target *Rifleman 2* (→ `AirPlatformAttack`) | flies the designed attack passes ([Air Ops](../designs/air-attack/DESIGN_Air_Operations.md) §9d/§9e: run-in at 60 m, rockets in [400, 2500] m, break 1.5 km right) — **13 rockets at ~245 s, from ~1.6 km**, no hit on one man in a street; after 3 passes the task ends **Failed** (B14) and it hovers where the last break left it, **1.7 km** south | ✅ as designed — ⚠ the wrong TARGET for a video (one rifleman between houses) |
| M2 Bradley IFV (*Ground vehicles ▸ Armored Fighting Vehicle*) | *Move* (Pick Map, 150 m) | drove there in ~20 s; Done | ✅ works |
| M2 Bradley IFV | *Attack* ▸ Target *Rifleman 2* (→ `LandPlatformAttack`), 221 m | **never fires** (300 / 7 / 2 rounds unchanged in 90 s): the attack starts, its own target raises *FirstThreat*, the SOP's contact row pauses it for `VehicleFightFromCover`, which shuffles within 20 m of where it stands, aims at a remembered man it cannot see, ends after 75 s, the attack resumes — and is paused again at once | ⛔ **CE-4975** — the user's *"did nothing"* |

📐 **Re-walked live `2026-12-16`** on `coordinator` (backend's CE-4975 merged), stage `tut-walk-t3` (T1's street + two Hostile *Technical (HMG)*
at crossroads (650, 650) and (600, 650), placed with *Add Entity ▸ Hostile*):

| unit, added live in Preview | order | what happened | verdict |
|---|---|---|---|
| M2 Bradley IFV at (650, 300) | *Attack* ▸ Target *Technical (HMG) 1*, 327 m ▸ Apply (65 s) | **one TOW (7 → 6), the technical KnockedOut** between 91 and 112 s; the task done, the Bradley idle | ✅ **works — CE-4975 fixed** |
| AH-64 Apache at (650, 200) | *Attack* ▸ Target *Technical (HMG) 2*, 454 m ▸ Apply (239 s) | 7 rockets from ~1.5–1.6 km, bursting hundreds of metres off; a few gun rounds into the street's buildings; the task **Failed** at ~400 s, the helicopter hovers 1.67 km away; the technical untouched | ⛔ **CE-4992** (→ behaviors) |

⚠ The target list still offers the knocked-out Technical 1 as a Hostile target (cosmetic; noted, not filed).

⭐ **Lean for the take** (once CE-4975 is fixed): the vehicle and the helicopter attack a **vehicle in the open** (an enemy technical down the street), not a man
inside the house — the Apache's run-in and rockets are built for that, and the take shows a kill instead of a miss. The answer key
`tut-3-live-orders` is built through the UI after the fix (expect rows: the Bradley fires · the Apache fires · the target is out of the fight).

## 8. T4 — defend an area with a drawn sector (walked live `2026-12-15`, answer key `tut-4-defend-area`)

🔒 User, `2026-12-15`: *"I will also need a \"Defend area\" order demonstrated … user defines/selects an area, game ai will make the units to
defend this area"* · *"what about the sectors … how can user draw/specify them?"* (R-4397).

| # | type | on screen | subtitles | walked |
|---|---|---|---|---|
| 4.1 | 🖥 | *Add Entity ▸ Units ▸ Infantry Squad* (with its men) at the crossroads (650, 403) — or drag a placed squad there (it moves with its men) | A squad to hold the crossroads. | ✅ (dragged, CE-4977) |
| 4.2 | 🖥 | Orders ▸ *Defend* ▸ *Pick Map* the crossroads ▸ Search radius **30** ▸ **Pick sector on map**: left edge north-west, right edge north-east (330° → 30°) ▸ Apply | Where to hold — and where to watch. | ⚠ the sector TYPED (330 / 30): the Orders tab shows no *Pick sector on map* row (CE-4984) |
| 4.3 | 🖥 | the enemy squad round the corner of the next cross street (541, 650) ▸ *Move* to the far crossroads (650, 650), Speed 3 ▸ *Attack* Squad 1 ▸ Apply ▸ Ctrl+S | The enemy comes down the street. | ✅ |
| 4.4 | 🎬 | Preview: the defenders take posts facing north; the enemy comes round the corner and is engaged at once | They choose their own posts, facing the sector. | 📐 measured (deterministic, 150 s) |
| 4.5 | 🎬 | *(the point of the take)* the same scene without a sector: the enemy walks to the far crossroads unopposed | Without a sector, nobody watches the street. | 📐 measured |

📐 **Measured (editor at `755cfe9c1f`):** with the sector the defence opens fire at **66.9 s** as the enemy comes round the corner, he never
reaches the far crossroads, and a man falls on each side (defenders 68.5 s, attackers 100 s). Without it (Left = Right = 0, all-round) the
enemy reaches the far crossroads unopposed at **70.5 s** and the defence's first shot comes at **119.9 s**.

### T4b — the same with an *Infantry Platoon* (walked live `2026-12-16`, scenario `tut-walk-t4b`; answer key `tut-4b-defend-area-platoon` ✅ after CE-4988)

Built entirely in the UI: Squad 1 deleted *and its men* · *Add Entity ▸ Infantry Platoon* (with its 27 men) at the crossroads · Orders ▸
*Defend* ▸ Pick Map ▸ **Pick sector on map** (330° → 30°) ▸ Apply · Squad 2's Attack showed its dead target as *gone · #1002* (worth a
subtitle: *"the editor tells you when a target is gone"*) ▸ target ▸ *Infantry Platoon 1* ▸ Apply ▸ Ctrl+S.

📐 **Measured** (deterministic, 200 s): the platoon splits the sector right (Squad 1 329° → 1°, Squad 2 359° → 31°, Squad 3 the reserve
40 m behind) — ⛔ but both line squads take posts round ONE point, mostly behind the crossroads, and the platoon's first shot comes at
**113.7 s** against one squad's 66.9 s; the enemy fires first and loses nobody. ⇒ not filmable yet: **CE-4988** (the line squads crowd
one point) and **CE-4987** (every squad's two grenadiers: health 100, vision 150 m, beside 25 / 500 m).

✅ **FIXED `2026-12-16`** — behaviors' CE-4988 (R-4399): a platoon Defend of 20 m or more is an AREA, each line squad gets its own place,
and a narrow sector (< 90°) is given whole to every line squad. Behaviors wrote the key `tut-4b-defend-area-platoon` from T4's file
(⚠ not walked through the UI — the coordinator re-walks it for the take). 📐 On `coordinator` after merging all lanes: a line squad fires
at **68.0 s**, the enemy never reaches the far crossroads, an enemy man down at **100.75 s**, the enemy fires back at 67.9 s — PASS.
⭐ Behaviors replaced *"a man down each side"* with *"the enemy fires back"*: dug in and first to fire, the platoon lost nobody in 240 s
(measured) — the right story for a defence, accepted.

## 6. What blocks filming — by priority

**P1** = a step of authoring cannot be done · **P2** = it can, but a person stumbles or gets a wrong result · **P3** = looks / words (waits).

| P | LC | gap | tracker | lane · handoff |
|---|---|---|---|---|
| ✅ (T4) | — | ~~a Defend order's sector can only be typed, never drawn~~ — drawn on the map (squad, platoon, the Orders tab: CE-4979, CE-4984) | CE-4979 | ui · [walk-6](../blueprints/batches/HANDOFF_Coordinator_To_UI_Defend_Area.md) S-1 |
| ✅ (T4) | — | ~~a platoon placed with its men has empty squads~~ — 27 men in 3 squads, checked live | CE-4980 | ui · walk-6 S-2 |
| ⚠ (T4) | — | NoFire areas in the Defend order: the field (behaviors CE-2585) and the chooser (ui) are built; not yet seen live with a drawn area | CE-4981 | behaviors + ui · walk-6 S-3 |
| ✅ (T1, T1b) | — | ~~the defender never fires once behaviors' CE-2588 and backend's CE-4975 are both in~~ — fixed by behaviors (a sound heard through an opening is not a man behind a wall): T1 12.75 s, T1b 9.8 s | CE-4991 | behaviors · [handoff](../blueprints/batches/HANDOFF_Coordinator_To_Behaviors_Tutorial_Fights.md) ① |
| P1 (T4) | — | since the blind-fire hold shrank to 4 m, the attackers fire ~95 % of their rounds into buildings 100 m short of the defenders, and the defence no longer puts anyone down | CE-4989 | behaviors (owner moved `2026-12-16`) · [note](../blueprints/batches/NOTE_Coordinator_To_Backend_Behaviors_Blind_Fire_Into_Buildings.md) |
| ✅ (T4b) | — | ~~a platoon ordered to Defend crowds both line squads onto one point and fires late~~ — fixed by behaviors (R-4399): first shot 68.0 s | CE-4988 | behaviors · [note](../blueprints/batches/NOTE_Coordinator_To_Backend_Behaviors_Platoon_Defend_T4b.md) |
| ⚠ (T2, T4) | — | ~~every squad's two grenadiers are another body~~ — fixed by backend `2026-12-16` (US grenadier 216). ⚠ T2's and T4's answer keys still hold the OLD grenadiers (2004, saved with full state) — a person following the tutorial now gets 216; re-place those squads through the UI when the takes are re-cut | CE-4987 | coordinator |
| ✅ (T4b) | — | ~~re-picking a sector with *Enter = no limit* keeps the old range · the *Max range* field shows `default` while the sector holds a range~~ — fixed by ui (`f98fb510dd`), checked live `2026-12-16`: the field shows the picked range, Enter clears it (⚠ nit: the field prints `200.19757`, unrounded) | CE-4985, CE-4986 | ui · [note](../blueprints/batches/NOTE_Coordinator_To_Ui_Sector_Range.md) |
| ⏸ (T1) | — | the defender who knows the attacker is inside does not wait for him at the way in, and waiting gives no first-shot advantage (R-4396) — ⏸ PARKED by the user `2026-12-15`: *"1:1 duel … mostly useless scenario for a military trainer"* | AQ104 H · CE-2582 | behaviors (parked) · [note](../blueprints/batches/NOTE_Coordinator_To_Behaviors_Defender_Waits_Inside.md) |
| P1 (T2) | — | a placed squad cannot be dragged to a new place (it snaps back to its men; a band select works but takes street lamps too) | CE-4977 | ui · [walk-5](../blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorial_Walk_5.md) V-1 |
| P2 | — | deleting a squad leaves its men behind, no question | CE-4976 | ui · walk-5 V-2 |
| ✅ (T3) | — | ~~an armed vehicle's *Attack* never fires~~ — fixed by backend; the Bradley kills a technical with one TOW, walked live `2026-12-16` | CE-4975 |
| P1 (T3) | — | an Apache ordered to Attack a technical never hits it (rockets from 1.5 km, gun into buildings) and gives up | CE-4992 | behaviors · [note](../blueprints/batches/NOTE_Coordinator_To_Behaviors_Apache_Attack_T3.md) | backend · [backend T3](../blueprints/batches/HANDOFF_Coordinator_To_Backend_Tutorial_T3_Vehicle_Attack.md) |
| P1 | LC-34 | 3-D places on the ROOF only — no floor inside a building (fix: PgUp / PgDn choose / move to a floor, no cutaway — R-4392) | CE-4961 | ui · [2nd ui handoff](../blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorial_Authoring_3D.md) |
| P1 | LC-22 | an empty squad cannot take a member | CE-4950 | ui · [ui](../blueprints/batches/HANDOFF_Coordinator_To_UI_Tutorial_Authoring.md) U-1 |
| P1 | LC-24 | the Brain tab's Assign is lost on the threaded editor | CE-4952 | backend · [backend](../blueprints/batches/HANDOFF_Coordinator_To_Backend_Tutorial_Authoring.md) B-1 |
| P1 | LC-35 | opening from the start screen loads nothing (the recovery question unseen?) | CE-4962 | ui · 2nd ui handoff |
| P1 | LC-36 | after Recover + Undo the plan component is gone | CE-4963 | backend · [2nd backend handoff](../blueprints/batches/HANDOFF_Coordinator_To_Backend_Tutorial_Authoring_3D.md) |
| P1 (T2) | LC-23, LC-25 | no role choice · no squad with its men | CE-4951, CE-4953 | ui U-2 · backend B-2 |
| P2 | LC-26, LC-27 | the Brain tab's raw picker · the params forms | CE-4954, CE-4955 | ui U-3, U-4 |
| P2 | LC-37 | a Hostile man dropped into a Friendly squad, no question | CE-4964 | ui · 2nd ui handoff |
| P2 | LC-38 | a plan marker next to an entity cannot be grabbed in 3-D | CE-4965 | ui · 2nd ui handoff |
| P2 | LC-29, LC-28 | labels steal clicks · keys after a picker | CE-4957, CE-4956 | ui U-6, U-5 |
| P2 | LC-39, LC-40 | the agent's 3-D map points · `GET /entities` fails on one broken entity | CE-1998, CE-4966 | ui · backend (2nd handoffs) |
| P3 | LC-30, LC-41 | polish · 309 of 424 types without a picture · animals under *Soldiers* | CE-4958, CE-4967 | ui — CE-4958 is U-7 (last in its batch); CE-4967 tracked, not dispatched (cosmetic waits) |
| P3 | LC-31 | a lone man's own *Defend* (the automatic one-man squad, CE-2375, is built; only the order lookup does not reach it) — ⛔ not needed: T1 uses a squad of one | CE-4959 | parked |
