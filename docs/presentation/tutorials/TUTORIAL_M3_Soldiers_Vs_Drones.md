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
| M3.2 | 🖥 | right-click north of the trench (625, 128) ▸ *Add Entity ▸ Hostile…* ▸ search *recon* ▸ *Recon drone* ▸ *Place on map* ▸ click | An enemy recon drone. | ✅ (the search put *Mine Clearer* first — §2) |
| M3.3 | 🖥 | the drone ▸ *Orders ▸ + Add task* ▸ *Drone recon* ▸ *Location ▸ Pick Map* on the trench ▸ *Radius* 60 ▸ *Height agl* 80 ▸ Apply | It circles over the trench, 80 m up — watching, not attacking. | ✅ |
| M3.4 | 🖥 | zoom out; right-click 800 m north ▸ *Add Entity ▸ Hostile…* ▸ *FPV drone* ▸ place | An FPV: a flying bomb with a camera. | ✅ |
| M3.5 | 🖥 | the FPV ▸ *Orders ▸ + Add task* ▸ *Attack* (for a drone it is the air attack) ▸ *Target* ▸ type *1 A Automatic* ▸ *Infantry Squad 1 A Automatic Rifleman* ▸ Apply | It is sent at the machine gunner. | ✅ (⚠ *Platform attack* fits APCs, not drones — *Attack* is the one) |
| M3.6 | 🖥 | ORBAT ▸ *Infantry Squad 1 ▸ A Rifleman* (his *Role*: Wingman) ▸ *Unit ▸ Kit ▸ Equip…* ▸ *Hand jammer* ▸ Equip | The wingman is the fireteam's sky watcher — and he carries a hand jammer. | ✅ |
| M3.7 | 🖥 | (nothing to set) — who may fire at what is doctrine: nobody shoots the recon drone; only the gunner fires at the FPV; the watcher jams it | Report the recon drone · fire at the FPV · jam it. | ✅ |
| M3.8 | 🖥 | *File ▸ Save Scenario As…* ▸ `tut-m3-soldiers-vs-drones` ▸ Save | The answer key. | ✅ |

## 2. What the walk found

| id | what | state |
|---|---|---|
| P3 | the pickers' search ranks a weak match first: *recon* → *Mine Clearer*, *AfghanFighter* above *Recon drone*; in the task picker *Convoy* above *Drone recon*; in Open Asset `tut-14b` → `tut-14-build` first | noted — to fix |
| P3 | opening a scenario offers to recover an old autosave of it (15:45, hours before) | noted |
| P3 | a freshly created, unedited scenario asks *unsaved changes?* when another is opened | noted (cf. T14 §2) |

## 3. The answer key

`scenarios/tutorials/tut-m3-soldiers-vs-drones` — D1–D3 the drones (front-hold-fire), J0–J4 the sky watcher's jammer (front-jammer-burst).
