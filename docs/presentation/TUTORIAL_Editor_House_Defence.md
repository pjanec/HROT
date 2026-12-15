<!--STATUS
state: LIVE
updated: 2026-12-13 (3-D FIRST — the user: "focus the authoring on the 3d map"; §2.10 walk; §6 one priority table) · 2026-12-13 (first version — coordinator; T1 walked in the running editor, T1b walked, T2 blocked)
current-answer: §1 the plan · §2 T1 · §3 T1b · §4 T2 · §5 the answer-key scenarios · §6 what blocks filming
stale-below: nothing
known-rot: none
related-designs:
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

| # | story | teaches | model scenario | state |
|---|---|---|---|---|
| **T1** | one defender upstairs in a house · one attacker in the street | new scenario on a terrain · pick and place · upper floor · cover cars · a squad of one · a task · Preview | `bt-window-duel` | ⏳ blocked by LC-22, LC-24 |
| **T1b** | the same attacker follows a PLAN: move to cover → attack | the Orders tab · *+ Add task* · map picks · the target list | `TUTORIAL_Universal_Soldier` §4 | ✅ walkable today |
| **T2** | a squad defends the house · a squad attacks it | squads with their men · roles · squad tasks | `sq-defend-house` | ⏳ blocked by LC-22, LC-23, LC-25 |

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
| 2.5 | 🖥 / 🎬 | ▶ — he runs to the car (3.5 s) and holds his fire behind it (his blind shots would hit the car, CE-3571), breaks cover at 36.3 s, wounds the defender — and is shot down at 39.5 s | — | ✅ (deterministic run, re-measured on `592eaaa089`; before it the attacker cleared the house) |

⚠ The design's *right-click the ground ▸ Add task ▸ Move here* ([Mission Plan Editor §2.1](../UX/DESIGN_Mission_Plan_Editor.md)) is NOT built
(§5.12: waits for the action catalogue's ground target, ui A5) — the takes use the Orders tab.

## 4. T2 — squad against squad (walked live `2026-12-14`, answer key `tut-2-squad-house`)

| # | type | on screen | subtitles | walked |
|---|---|---|---|---|
| 3.1 | 🖥 | right-click behind the house ▸ *Add Entity ▸ Friendly…* ▸ *Units* ▸ *Infantry Squad* (the tile says *"9 — a squad leader and two fire teams of four, with their roles"*; **with its men** ticked) ▸ *Place on map* | A squad comes with its men. | ✅ (9 men, each named by role) |
| 3.2 | 🖥 | the ORBAT: expand the squad — Leader, A / B Team Leader, Automatic Rifleman, Grenadier, Rifleman; a man's *Role* row | Each man has his role. | ✅ (roles set by the switch — nothing to type) |
| 3.3 | 🖥 | the squad ▸ Orders ▸ *+ Add task* ▸ *Defend* (now in the squad's own orders) ▸ *Pick Map* the house ▸ **Search radius 8** ▸ Speed 2 ▸ Apply | The squad posts its men at the windows. | ✅ |
| 3.4 | 🖥 | right-click ~120 m up the street ▸ *Hostile…* ▸ *Units ▸ Infantry Squad* (with its men) ▸ Orders ▸ *Move* (*Pick Map* the assembly point) ▸ *+ Add task* ▸ *Attack* ▸ Target *Infantry Squad 1* ▸ Apply ▸ Ctrl+S | They gather, then assault. | ✅ authored · ⚠ see below |
| 3.5 | 🎬 | the fight | — | 📐 measured (deterministic, 180 s) |

📐 **What the fight actually is (measured; re-measured `2026-12-14` on behaviors' `58111f39e0` — hit model, rifle spread with height):** Squad 2 sees the house from its start, opens fire at ~117 m at 14 s and **never reaches its assembly point** — the contact cuts the *Move* short, so it is a slow long-range firefight, not an assault. 8 of 9 defenders fire; in 300 s **no defender is hit**, one attacker is wounded (79.75 s) and one falls (166.75 s). (Before that change it ran the other way: the defence lost two men by 137.5 s.) ⭐ Lean for the video: start Squad 2 **out of the house's sight** (round the corner of the cross street) so the *Move* to the assembly point plays before contact — a scenario choice, not a defect.

## 5. The answer-key scenarios — the tutorial's regression tests (R-4277)

Built THROUGH THE UI once the blockers are fixed, saved under `scenarios/tutorials/`, each with `checks.json`:

| scenario | expect rows |
|---|---|
| ✅ `tut-1-house-duel` — **built in the UI and committed `2026-12-14`** | the defender fires (17.9 s) · the attacker fires (4.5 s) · the attacker clears the house (the defender ≤ 30 %, 55 s) — PASS, golden captured |
| ✅ `tut-1b-house-duel-plan` — **built in the UI and committed `2026-12-14`** | the attacker reaches the car (3.5 s) · both fire · the defender holds: the attacker is down (39.5 s) — re-measured on `592eaaa089` |
| ✅ `tut-2-squad-house` — **built in the UI and committed `2026-12-14`** | two defenders fire (19.5 s / 22.0 s) · the attackers fire (21.75 s) · one of Squad 2's men is down by 180 s (166.75 s) — PASS, golden re-captured on `58111f39e0` and repeated · ⚠ no assault (see §4) |

## 6. What blocks filming — by priority

**P1** = a step of authoring cannot be done · **P2** = it can, but a person stumbles or gets a wrong result · **P3** = looks / words (waits).

| P | LC | gap | tracker | lane · handoff |
|---|---|---|---|---|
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
