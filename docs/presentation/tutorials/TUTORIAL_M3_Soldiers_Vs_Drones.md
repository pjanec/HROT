<!--STATUS
state: LIVE
updated: 2026-12-24 (first walk — ui; CE-13181)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R1) and its outline; this file is M3's takes
  - TUTORIAL_M1_Dig_In.md — M1's trench and squads, which M3 starts from (the M-series shape: each builds on the last key)
  - ../../designs/modern-front/DESIGN_Drone_War.md — OWNS the drone threat: recon drone (report, do not shoot), the FPV, the sky watcher (§6.2a)
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — OWNS the hand jammer burst (§6, TF-6 / TF-7)
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab and its task picker
-->
# Tutorial M3 — Soldiers vs drones in a trench

Walked through the editor UI only (`POST /ui/input` with `mapClick` / `mapView`), editor on `ui`. ⭐ Every take is a gesture a person makes;
⛔ no scenario file is edited and no authoring route is used. Model scenarios: `front-hold-fire` 9/9 · `front-jammer-burst` 5/5 ·
`front-trench-assault-under-drone` 5/6 at the start (row (3) *no defender upright in an enemy's sight 5 s* is red — pre-existing, behaviors'
CE-13057 / the under-fire move, not M3's).

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| M3.1 | 🖥 | *File ▸ Open Asset…* ▸ `tut-m1-ground` ▸ Open (*Open the saved one*); *File ▸ Save Scenario As…* ▸ folder *tutorials* ▸ `tut-m3-build` ▸ Save | Start from M1's trench: the squad defends it, the enemy squad attacks. | ✅ (a stale autosave of M1 asked to be recovered — §2) |
| M3.1b | 🖥 | ORBAT ▸ right-click *Infantry Squad 2* ▸ *Delete* ▸ *Delete Infantry Squad 2 and its 9 men* ▸ Delete | M3 is about the drones: the enemy squad goes. | ✅ — ⚠ kept, its assault killed the sky watcher before the FPV came (a probe: `hp 0` at 55 s), and no one jammed |
| M3.2 | 🖥 | right-click north of the trench (625, 128) ▸ *Add Entity ▸ Hostile…* ▸ search *recon* ▸ *Recon drone* ▸ *Place on map* ▸ click | An enemy recon drone. | ✅ (the search put *Mine Clearer* first — §2) |
| M3.3 | 🖥 | the drone ▸ *Orders ▸ + Add task* ▸ *Drone recon* ▸ *Location ▸ Pick Map* on the trench ▸ *Radius* 60 ▸ *Height agl* 80 ▸ Apply | It circles over the trench, 80 m up — watching, not attacking. | ✅ |
| M3.4 | 🖥 | zoom out; right-click 800 m north ▸ *Add Entity ▸ Hostile…* ▸ *FPV drone* ▸ place | An FPV: a flying bomb with a camera. | ✅ |
| M3.5 | 🖥 | the FPV ▸ *Orders ▸ + Add task* ▸ *Attack* (for a drone it is the air attack) ▸ *Target* ▸ type *1 A Automatic* ▸ *Infantry Squad 1 A Automatic Rifleman* ▸ Apply | It is sent at the machine gunner. | ✅ (⚠ *Platform attack* fits APCs, not drones — *Attack* is the one) |
| M3.5b | 🖥 | the FPV ▸ *Orders ▸ + Add task ▸ Wait* ▸ row ⋮ ▸ *Move up* ▸ *after* **0.75** min ▸ Apply | It launches 45 s in — once the squad is in the trench and its watcher looks up. | ✅ — ⚠ without it the FPV (≈ 600 m out: the terrain ends 800 m north) was on the gunner in 10 s, before the Defend order had posted the sky watcher (42 s) |
| M3.6 | 🖥 | ORBAT ▸ *Infantry Squad 1 ▸ A Rifleman* (his *Role*: Wingman) ▸ *Unit ▸ Kit ▸ Equip…* ▸ *Hand jammer* ▸ Equip | The wingman is the fireteam's sky watcher — and he carries a hand jammer. | ✅ |
| M3.6b | 🖥 | click empty ground ▸ *Details ▸ Scenario ▸ Drones ▸ Fibre-optic drones* ▸ Ctrl+click the slider ▸ type **0** ▸ Enter | A jammer stops a radio-guided drone — not one on a fibre-optic wire. | ✅ — ⚠ it stood at **1.00** (every drone on a wire): the first key run jammed in vain and the FPV hit the gunner (J2 red). A drag on the slider stopped at 0.48; Ctrl+click types it |
| M3.7 | 🖥 | (nothing to set) — who may fire at what is doctrine: nobody shoots the recon drone; only the gunner fires at the FPV; the watcher jams it | Report the recon drone · fire at the FPV · jam it. | ✅ |
| M3.8 | 🖥 | *File ▸ Save Scenario As…* ▸ `tut-m3-soldiers-vs-drones` ▸ Save | The answer key. | ✅ |

## 2. What the walk found

| id | what | state |
|---|---|---|
| [CE-6618](../../blueprints/Blueprint_Issues_Tracker.md) | the pickers' search put a RECENT weak match first: *recon* → *Mine Clearer* above *Recon drone*; *Convoy* above *Drone recon*; `tut-14b` → `tut-14-build` | ✅ fixed `9a866ca31` (a weak match never outranks a strong one while searching) |
| [CE-6619](../../blueprints/Blueprint_Issues_Tracker.md) | (found by the picker rails) the boat tasks opened a *Naval* root folder in the task picker | ✅ fixed `9a866ca31` (filed under *Weapons and vehicles*) |
| [CE-6620](../../blueprints/Blueprint_Issues_Tracker.md) | the sky watcher's jammer stayed on for good while the recon drone circled overhead (its OFF rule waited for no air contact at all) | ✅ fixed `2a4f97759` — off 20 s after the last THREATENING drone |
| P3 | *Fibre-optic drones (%)* shows a fraction (1.00), not a percent; a slider drag did not reach 0 | noted |
| P3 | opening a scenario offers to recover an old autosave of it (15:45, hours before) | noted |
| P3 | a freshly created, unedited scenario asks *unsaved changes?* when another is opened | noted (cf. T14 §2) |

## 3. The answer key

`scenarios/tutorials/tut-m3-soldiers-vs-drones` — D1–D3 the drones (front-hold-fire), J0–J4 the sky watcher's jammer (front-jammer-burst).
⭐ **PASS 7/7** (`scripts/scenario-regression.sh`, 427 s: the recon drone over the trench at 0.45 s, the watcher posted at 15.2 s, the jammer ON at 78.05 s, the FPV never within 25 m, OFF at 98.05 s). The models stay green after CE-6620: `front-jammer-burst` 5/5, `front-hold-fire` 9/9.
