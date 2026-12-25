<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R13, CE-13191)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 3, R13) and its outline; this file is T23's takes
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab (Man weapon, Observe and fire)
-->
# Tutorial T23 — Indirect fire

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used. ⭐ What it teaches: a fire mission — a mortar section
whose men man their tubes, an observer who sees the target and calls fire, and the rounds that land — set up in the editor.

⚠ **Models at the start** (PLAN §1, one run, `JOBS=2`): `ua-indirect-fire` ✅ · `bt-mortar-roof` ✅.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 23.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **indirect-fire-range** ▸ folder `tutorials` ▸ name `tut-23-indirect-fire` ▸ Create | A firing range, 800 metres across. | ✅ |
| 23.2 | 🖥 | *Add Entity ▸ Friendly…* ▸ search *Mortar* ▸ **81 mm mortar** ▸ *Place on map* (270, 260); again at (270, 300) and (270, 340) | Three 81-millimetre mortars, side by side. | ✅ (placed at x 200 first — the terrain's very edge — and dragged in) |
| 23.3 | 🖥 | *Add Entity ▸ Friendly… ▸ **Artillery Battery*** ▸ (260, 300); expand it in the tree, delete its three **M109** members (*Edit ▸ Delete*); rename *Mortar Section* | A fire unit to command them. | ✅ (⚠ a battery is always placed WITH three howitzers, and there is no mortar-section type — P3) |
| 23.4 | 🖥 | *Add Entity ▸ Friendly… ▸ **Rifleman*** beside each tube ▸ *Mortar Gunner 1–3*; each *Unit ▸ Commander ▸ List… ▸ **Mortar Section*** | Three gunners, under the section. | ✅ (the map pick for *Commander* is hard among stacked icons; *List…* works) |
| 23.5 | 🖥 | each gunner *Orders ▸ + Add task ▸ **Man weapon*** ▸ *Weapon* **81 mm mortar N** ▸ Apply | Each man takes his tube. | ✅ |
| 23.6 | 🖥 | *Add Entity ▸ Hostile… ▸ Rifleman* ×4 at (840–870, 295–305) ▸ *Enemy 1–4*; each *Brain ▸ Assign ▸ Standing procedure* **InertSop** ▸ Apply | The target: an enemy group in the open, 600 metres away. | ✅ |
| 23.7 | 🖥 | *Add Entity ▸ Friendly… ▸ Rifleman* at (840, 500) ▸ *Observer*, SOP **InertSop**; *Orders ▸ + Add task ▸ **Observe and fire*** ▸ *Location* **855, 300**, *Battery* **Mortar Section**, *Rounds* **2**, *Sheaf* **Parallel**, *Danger close* ✓ ▸ Apply | An observer who can see them calls the fire mission — friends are near, so he declares it danger close. | ✅ (first without *Danger close*: the mission was REFUSED, *friends within 600 m* — the range is ~800 m, so the gun crews and the observer are inside it; realistic, kept) |
| 23.8 | 🖥 | *File ▸ Save*; Play | The gunners man the tubes; one tube adjusts; then all three fire for effect on the group. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| P3 | an *Artillery Battery* is always placed with three M109s (no "without its men" / composition choice), and no mortar-section unit exists — the section is a battery stripped by hand | on CE-6592 |
| P3 | the indirect-fire-range terrain is ~800 × 660 m, so the model's 2 km layout does not fit it (the model's mortars sit at x −1700, off the terrain) | noted; this walk compresses the range to ~600 m |
| ⭐ realism | a fire mission with friends within 600 m of the target is refused unless *Danger close* is declared (log: *fire mission refused: danger close*) — correct doctrine for 81 mm; a TAKE, not a defect | take 23.7 |
| P3 | an SOP choice in *Brain ▸ Assign* needs a pause between opening the list, typing and clicking, or the click lands on *Clear* | on CE-6592 |

## 3. The answer key — `scenarios/tutorials/tut-23-indirect-fire`

Rows from `ua-indirect-fire` vignette (1): each gunner mans his tube · each tube fires · three bursts land on the enemy group; plus a REALISM row: no round
lands near the observer.

**Result: PASS 8/8** — the gunners man their tubes at 0.25 s; tube 2 fires the adjusting round at 25 s; all three fire for effect and three bursts land on the group at 67.25 s; nothing lands near the observer. ⚠ The first run: every tube silent — the mission was refused as danger close (take 23.7).
