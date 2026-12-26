<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R20, CE-13198)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 4, R20) and its outline; this file is T30's takes
  - ../../designs/engineering/DESIGN_Breachable_Obstacle_Walls.md — OWNS the dozer's Clear obstacle and the cut it leaves
  - ../../DESIGN_Terrain_Editor_UX.md — OWNS the Terrain toolbar (walls, the Ground tool's Level / Raise / Lower)
-->
# Tutorial T30 — Shaping the ground

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used.
⭐ What it teaches: the ground tools and the dozer — a wall bars the way, a bulldozer cuts it, the ground beyond is raised; a squad that waits for the
dozer, walks through the cut, crosses a road by the danger-area drill and goes on over the new ground. ⭐ And one order chain: a task that ends when
**another unit** finishes its task.

✅ **Models at the start** (PLAN §1, one run, `JOBS=2`): `tt-ground-shaping` · `tt-dozer-breach` · `va-dozer-breach-wall` · `ua-squad-danger-crossing` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 30.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **test-town** ▸ OK ▸ `tutorials` ▸ `tut-30-shaping-the-ground` ▸ Create | A town, a road running north–south. | ✅ |
| 30.2 | 🖥 | toolbar *Toolbars ▾ ▸ **Terrain*** ▸ *Walls ▾ ▸ Wall* ▸ the walls button (it arms: *Wall — click to start*, 2.0 m) ▸ click (170, 40), (170, 90) ▸ Enter ▸ Esc | A two-metre wall across the way east. | ✅ (⚠ choosing *Wall* in the ▾ only sets the variant — the button must be pressed to draw; first try drew nothing — P3) |
| 30.3 | 🖥 | *Ground ▾ ▸ **Raise*** ▸ the ground button (*Raise by 2.0 m*) ▸ click four corners (230, 55) (255, 55) (255, 80) (230, 80) ▸ Enter ▸ Esc | Beyond the road the engineers raise the ground two metres. | ✅ (the panel reports *625 m² · no road reached · kept out: 0 houses*) |
| 30.4 | 🖥 | right-click west of the wall ▸ *Add Entity ▸ Friendly… ▸ **Bulldozer (D9-class)*** ▸ *Place on map* ▸ **drag** east from (156, 65) ▸ Esc; name `Dozer` | A bulldozer faces the wall. | ✅ |
| 30.5 | 🖥 | Dozer ▸ *Orders ▸ Add task ▸* search *obstacle* ▸ **Clear obstacle** ▸ Add ▸ expand ▸ *At ▸ Pick Map* ▸ click the wall (170, 65) ▸ Apply | Its order: cut through the wall here. | ✅ |
| 30.6 | 🖥 | right-click ▸ *Add Entity ▸ Friendly… ▸ **Infantry Squad*** ▸ *Place on map* ▸ **drag** east from (130, 64) ▸ Esc; name `Squad` | A squad behind the dozer. | ✅ (⚠ it came as *Infantry Squad 2* — the name counter runs on across scenarios in one session — P3) |
| 30.7 | 🖥 | Squad ▸ *Orders ▸ Add task ▸ **Squad hold*** ▸ *then* ▸ **when a unit finishes a task** — it offers *Dozer*, task 1 | It waits until the dozer has done its work. | ✅ |
| 30.8 | 🖥 | *Add task ▸ **Squad march*** ▸ expand ▸ *Objective ▸ Pick Map* (300, 100) ▸ *Danger areas* ✓ ▸ Apply | Then it marches east, and treats the road as a danger area. | ✅ |
| 30.9 | 🖥 | *File ▸ Save*; Play | The dozer pushes through the wall; the squad files through the cut; security watches while pairs cross the road; it goes on over the new rise. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| P3 | the Terrain toolbar's ▾ picks a variant but does not arm the tool (the first wall and the first Raise drew nothing) · a new squad's number runs on across scenarios (*Infantry Squad 2* in a fresh scenario) · the floating Terrain toolbar opens over the ORBAT tree | on CE-6592 |

No editor gap blocked a take.

## 3. The answer key — `scenarios/tutorials/tut-30-shaping-the-ground`

From the three models: the dozer reaches the wall · the squad waits behind it while the dozer cuts (nobody past x 171 before 40 s) · a man walks through
the cut · the squad reaches the road · all nine cross it · a man stands on the raised ground · realism: nobody fires (there is no enemy).

**Result: PASS 7/7** — the dozer at the wall 3.75 s; the first man through the cut 44.5 s; the road 83.25 s; all across 134.75 s; on the rise 205 s; no shot.
