<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R21, CE-13199)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 4, R21) and its outline; this file is T31's takes
  - ../../OVERVIEW_Behaviour_Building_Blocks.md — the map of the squad drills (fire and movement, bounding overwatch) and the squad's shared contacts
-->
# Tutorial T31 — Fire and movement

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used.
⭐ What it teaches: a squad closing on an enemy it can see — by halves, one suppressing while the other rushes to the next cover — and its fire spread
over both targets; the squad's order and its settings (the rush length, the arrival radius).

✅ **Models at the start** (PLAN §1, one run, `JOBS=2`): `ua-bounding-overwatch` · `ua-fire-and-movement` · `ua-squad-bound-open-ground` · `ua-fire-distribution` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 31.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **test-town** ▸ OK ▸ `tutorials` ▸ `tut-31-fire-and-movement` ▸ Create | Open ground south of the town. | ✅ |
| 31.2 | 🖥 | right-click ▸ *Add Entity ▸ Friendly… ▸ **Infantry Squad*** ▸ *Place on map* ▸ **drag** north from (140, 139) ▸ Esc; name `Squad` | A squad, facing north. | ✅ |
| 31.3 | 🖥 | right-click ▸ *Add Entity ▸ Hostile… ▸ **Rifleman*** ▸ *Place on map* ▸ click (195, 300) and (120, 300) ▸ Esc; names `Hostile 1`, `Hostile 2`; each ▸ *Brain ▸ Assign ▸ SOP* **InertSop** ▸ Apply | Two enemies on the far side. | ✅ |
| 31.4 | 🖥 | drag Hostile 2 on the map from (120, 300) to (215, 300) | — moved out of the trees, where nobody could see him. | ✅ (see §2) |
| 31.5 | 🖥 | Squad ▸ *Orders ▸ Add task ▸* search *fire and* ▸ **Fire and movement** ▸ Add ▸ *Objective ▸ Pick Map* (205, 290) ▸ *Rush* `15` ▸ *Arrival radius* `25` ▸ Apply | Its order: close on them by fire and movement — fifteen-metre rushes. | ✅ |
| 31.6 | 🖥 | *File ▸ Save*; Play | One half fires, the other rushes; they swap; both enemies are under fire; the squad closes. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| ⚠ first take | the first walk ordered **Bounding overwatch** (`ua-bounding-overwatch`'s order) — the picker's squad saw the hostile at once (contact 0.75 s, against the model's 18.5 s) and Hostile 2, in the trees, was never seen; a man fired 0.12 s before the squad's shared contact list had the hostile — his own sight, not a realism fault | the walk took the batch's own lesson instead — **Fire and movement**, one half covering while the other moves (`ua-fire-and-movement`), against two hostiles in the open; the Bounding order was deleted in the Orders tab (*⋮ ▸ Delete*) |
| P3 | the model's immortal men (100 000 HP) cannot be authored — Strength stops at the type's max (already on CE-6592, T25) | both sides mortal; the key says so |

No editor gap blocked a take.

## 3. The answer key — `scenarios/tutorials/tut-31-fire-and-movement`

From the models: the squad runs FireAndMovement · it opens fire · fire distribution — both hostiles engaged · the squad closes (three or more men past
y 195) · realism: no Blue round hits a Blue man.

**Result: PASS 6/6** — the order 0.25 s; first fire 0.63 s; Hostile 2 engaged 1.37 s, Hostile 1 1.67 s; three men past y 195 at 78 s; no friendly fire.
