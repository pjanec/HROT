<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R5, CE-13186)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R5) and its outline; this file is T15's takes
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — aero OWNS runways, parking, taxi, take-off and the divert
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab (Support command, Defend, Spot for fire, Wait, Move)
-->
# Tutorial T15 — The sortie

Walked through the editor UI only (`POST /ui/input` with `mapClick` / `drag` / `text` / keys), editor on `ui`. ⭐ Every take is a gesture a person
makes; ⛔ no scenario file is edited and no authoring route is used (the debug API was used only to MEASURE, §2). ⭐ What it teaches: a runway drawn
as a terrain feature; an aircraft parked on it; an HQ that sends a sortie at a target when its platoon is shelled; the field closed mid-mission so the
aircraft DIVERTS to a second field and lands there.

⚠ **Models at the start** (PLAN §1, one run each): `af-hq-sortie` 13/13 · `af-divert` 3/3 (after opening `airfield` once in the editor — its first
import took 257 s, past the regression's 30 s load stall).

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 15.1 | 🖥 | Start ▸ *New scenario…* ▸ *Blank, on a terrain* ▸ *airfield* ▸ folder `tutorials` ▸ name `tut-15-the-sortie` ▸ Create | A bare field. | ✅ |
| 15.2 | 🖥 | toolbar *Toolbars ▾ ▸ Terrain*; *Earthworks ▾ ▸ Runway*; click (2400, 1100), click (4400, 1100) — the panel reads *2000 m* ▸ Enter | A 2 km runway, a parking pad at each end. | ✅ (the first click after a pan can land off — check the length in the panel; Esc and redraw, §2) |
| 15.3 | 🖥 | the same tool: click (4700, 2300), click (6000, 2300) — *1300 m* ▸ Enter ▸ Esc | A second field, 2 km away. | ✅ |
| 15.4 | 🖥 | *Add Entity ▸ Friendly… ▸ A-10C Thunderbolt II* ▸ *Place on map* ▸ hold **Shift** and click runway 1's **west** pad ▸ Esc | The jet parks on its pad; its home runway is set by itself. | ✅ (the pad snap set `HomeRunway`, CE-13144). ⛔ the EAST pad: it never takes off — [NOTE → aero](../../blueprints/batches/NOTE_Ui_To_Aero_Plane_On_The_Far_Pad_Never_Departs.md) |
| 15.5 | 🖥 | *Add Entity ▸ Friendly… ▸ Infantry Platoon* ▸ **empty** ▸ *Place on map* (3900, 700) ▸ rename *Blue HQ*; *Orders ▸ + Add task ▸ Support command* ▸ Apply | The HQ. It answers its units' calls for support. | ✅ |
| 15.6 | 🖥 | *A-10 ▸ Unit* ▸ rename *A-10*; *Commander ▸ List… ▸ Blue HQ* ▸ OK | The jet answers to the HQ. | ✅ |
| 15.7 | 🖥 | *Add Entity ▸ Friendly… ▸ Infantry Platoon* ▸ **with its men** ▸ (5408, 1008) ▸ rename *Blue Platoon*; *Commander ▸ List… ▸ Blue HQ*; *Orders ▸ + Defend* ▸ position **5408, 1008** ▸ Apply | A platoon holding a hill — three squads, 27 men. | ✅ |
| 15.8 | 🖥 | *Add Entity ▸ Hostile… ▸ Artillery Battery* ▸ *with its men* ▸ (5900, 1600) | An enemy battery 770 m away. | ✅ (the picker has no mortar UNIT — *mortar* finds the tubes and a MortarTeam soldier; the battery's three guns do the job) |
| 15.9 | 🖥 | *Add Entity ▸ Neutral… ▸ Rifleman* ▸ (5408, 1118) ▸ rename *Spotter*; *Orders ▸ + Spot for fire* ▸ *Battery* ▸ *Artillery Battery 1*, *Rounds* **2** ▸ Apply | A man in plain clothes, watching the platoon for the battery. | ✅ |
| 15.10 | 🖥 | *Spotter ▸ Brain ▸ Assign ▸ Rules of engagement*: *Fire* **Hold fire**, *Reactions* **Stay on task** | He never shoots back — he would give himself away. | ✅ after the first run (his SOP made him return fire at the platoon; that revealed him Hostile and he was killed at 22 s, §2) |
| 15.11 | 🖥 | *Add Entity ▸ Neutral… ▸ BoxTruck* ▸ (3400, 1250); *Orders ▸ + Wait* **3.5** min *+ Move* **3400, 1100**, speed **6** ▸ Apply | A truck that will drive onto the runway mid-mission. | ✅ (a new task row opens on the second click — §2) |
| 15.12 | 🖥 | *File ▸ Save*; Play | The battery shells the platoon; the HQ sends the jet; it rolls, lifts off and bombs the battery. | ✅ in the key (§3): lift-off 66 s, the bomb on the battery 158.75 s |
| 15.13 | ⏸ | (watch) the truck parks on runway 1; the jet comes back, finds it closed and lands on runway 2 | The field is closed — it diverts. | ⏸ two other lanes' defects: the truck's Move is `FailedBlocked` in 10 s in a verify run (it drives there in the editor) — [NOTE → backend](../../blueprints/batches/NOTE_Ui_To_Backend_Truck_Move_Blocked_In_Verify.md); and each go-around restarts `ReturnToBase`, resetting its 5-min divert clock, so the jet circles runway 1 for ever — [NOTE → aero](../../blueprints/batches/NOTE_Ui_To_Aero_Go_Arounds_Reset_The_Divert_Clock.md) |

## 2. What the walk found

| id | what | resolved |
|---|---|---|
| NOTE → aero | ⛔ an A-10 parked on runway 1's **east** (B-end) pad never departs: ordered `AirPlatformStrike` at 48.5 s, its locomotion fails at once, no `NavigationIntent`, no `[AIR]` refusal. A/B through the debug API: the west pad lifts off, the east pad with either heading does not | open (aero, [NOTE](../../blueprints/batches/NOTE_Ui_To_Aero_Plane_On_The_Far_Pad_Never_Departs.md)); the walk parks on the west pad |
| behaviour, measured | a Neutral spotter with the default `BasicInfantrySop` returns fire at a platoon 110 m away, is revealed Hostile, and is killed — no fire is ever called. The model gives him `InertSop`; the editor's way is the ROE (*Hold fire*, *Stay on task*), which works | ✅ take 15.10 |
| [CE-6631](../../blueprints/Blueprint_Issues_Tracker.md) | the SOP picker (*Brain ▸ Assign*) did not offer `InertSop` (a bare Wait carries no SOP orders; the task picker hides Library/Sop) — offered nowhere | ✅ fixed `f43a326b2b` (rail red-proved) |
| P3 (CE-6592) | the Home runway list names a drawn runway by its GUID (`5b0660d5-… · 09/27`) · the map follows the selected unit, so a pan snaps back while something is selected · one middle-drag pans only a few pixels · the first map click after a pan can land elsewhere (a runway came out 655 m / 856 m) · an open dropdown swallows the mouse wheel · a newly added task row needs a second click to open · the floating Terrain toolbar covers the ORBAT tree | noted |
| watch | the battery's rounds wounded the spotter too (he stands 110 m from the platoon — danger close) | watch |

## 3. The answer key

`scenarios/tutorials/tut-15-the-sortie` — the scenario the walk saved (description = What · Judge), `checks.json` 4 rows, `runFor` 300.
**✅ PASS 4 / 4** (`scripts/scenario-regression.sh tut-15-the-sortie`, `2026-12-25`, ui `4bfd8c1d9c`).

| row | kind | what | t |
|---|---|---|---|
| F1 | outcome | the battery's fire on the platoon brings the HQ's sortie: the A-10 lifts off | 66 s |
| F2 | outcome | it bombs the battery (a blast by the A-10 east of x 5700, north of y 1450) | 158.75 s |
| R1 | realism | the spotter holds his fire — he stays Neutral | never broken |
| R2 | realism | the A-10 is never lost | never broken |

⏸ **Rows to add back when both NOTEs land** (they were in the 7-row key, measured red): *F3 the truck closes runway 1* (BoxTruck y ≤ 1123, after the lift-off,
before 400 s) · *R the A-10 is never down on runway 1 with the truck on it* (after the truck is on) · *F4 a touchdown on runway 2* (TouchdownPoint x > 4650,
y > 2250); `runFor` back to 900.
