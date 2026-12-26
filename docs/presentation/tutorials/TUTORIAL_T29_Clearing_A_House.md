<!--STATUS
state: LIVE
updated: 2026-12-26 (29.9 walked: the back / north / south doors locked in the editor, CE-6641) · 2026-12-25 (first walk — ui; PLAN_Tutorials R19, CE-13197)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 4, R19) and its outline; this file is T29's takes
  - ../../designs/group-maneuvers/DESIGN_Building_Clearing.md — OWNS ClearBuilding (the stack, the foothold, room by room) and the CQB test house
  - ../../DESIGN_Building_Interiors.md — OWNS doors (§3j); §3j 5f is the editor gesture this walk uses to lock the doors (CE-6641)
-->
# Tutorial T29 — Clearing a house

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used.
⭐ What it teaches: a squad told to clear a house — it stacks at the door, takes the hallway as its foothold and clears room by room; defenders placed in
rooms hold their posts; civilians in the other rooms are not harmed.

✅ **Models at the start** (PLAN §1, one run, `JOBS=2`): `bc-house-clear` · `bc-room-clear` · `bc-house-defended` · `bt-doors` — 4 of 4 pass.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 29.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **bt-range** ▸ OK ▸ folder `tutorials` ▸ name `tut-29-clearing-a-house` ▸ Create | A test house on an empty range. | ✅ |
| 29.2 | 🖥 | right-click west of the house ▸ *Add Entity ▸ Friendly… ▸ **Infantry Squad*** (with its men) ▸ *Place on map* ▸ **drag** east from (34, 105.5) ▸ Esc; *Unit ▸ Name* `Blue Squad` | A squad stands west of the front door. | ✅ (⚠ the men keep their *Infantry Squad 1 …* names — P3) |
| 29.3 | 🖥 | *Brain ▸ Settings ▸ Proficiency* — Ctrl+click, `0.8` | Veterans. | ✅ (a double-click moves the slider; Ctrl+click types) |
| 29.4 | 🖥 | *Orders ▸ Add task* ▸ search *clear* ▸ **Clear building** ▸ Add ▸ expand ▸ *Building ▸ Pick Map* ▸ click the house (47, 105) ▸ Apply | Their order: clear the house. | ✅ |
| 29.5 | 🖥 | right-click east of the house ▸ *Add Entity ▸ Hostile… ▸ **Rifleman*** ▸ *Place on map* ▸ click (46.3, 109.3) in room A and (53.3, 100.7) in the closet E ▸ Esc; names `Insurgent 1`, `Insurgent 2` | Two defenders: one in a front room, one in the back closet. | ✅ |
| 29.6 | 🖥 | each insurgent ▸ *Brain ▸ Settings ▸ Proficiency* `0.35` (Militia) ▸ *Assign ▸ SOP* **InertSop** ▸ Apply ▸ *ROE ▸ Reactions* **Stay on task** | Poorly trained, and they hold. | ✅ |
| 29.7 | 🖥 | each insurgent ▸ *Assign ▸ What he does ▸ Choose…* ▸ **Combat posture** ▸ *Advance ▸ Objective* and *Post ▸ Point* — Pick Map on his own spot ▸ *Stay* ✓ ▸ *Radius* `2` ▸ Apply | Each keeps his post. | ✅ (⚠ the picker's preview prints raw type names for Advance / Post — P3) |
| 29.8 | 🖥 | right-click south of the house ▸ *Add Entity ▸ Neutral… ▸ **CivilianAdultMale*** ▸ click (51.5, 108.5) in room B and (42.5, 101.5) in room C ▸ Esc; names `Civilian 1`, `Civilian 2` | Two civilians are in the house too. | ✅ |
| 29.9 | 🖥 | zoom in on the house ▸ click the **back** door (its leaf) ▸ *Details ▸ Door ▸ State* **Locked** (the purple lock); right-click the **north** door ▸ *Lock*; right-click the **south** door ▸ *Lock* | Only the front door opens: the other three are locked. | ✅ `2026-12-26` (CE-6641; Ctrl+Z / Ctrl+Y undo and redo a door too) |
| 29.10 | 🖥 | *File ▸ Save*; Play | The stack at the front door; the hallway first; room by room — the defenders fall, the civilians are left alone. | §3 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| ✅ **CE-6641** a door's starting state cannot be set — **fixed `2026-12-26`** (the Door tab, the door menu, the 2-D pick; 29.9 re-walked) | the model locks the back / north / south doors through its file's `TerrainObjects`; in the editor clicking a door selects nothing and the map menu offers no door row. 5e built save/load; the gesture was never built (approved B5, `2026-10-07`) | filed — ui designs and builds it next (Building Interiors §3j); the walk uses closed doors, and the squad still enters by the front, the door that faces it |
| P3 | a renamed squad's men keep the old prefix (*Infantry Squad 1 Leader*) · the task picker's preview shows `Hrot.Map.Definitions.Behavior.CombatP…` for nested params · a proficiency double-click moves the slider instead of typing | on CE-6592 |

## 3. The answer key — `scenarios/tutorials/tut-29-clearing-a-house`

The model's rows, on this squad (nine men, the picker's): the squad runs ClearBuilding · a man takes the hallway foothold · a man reaches the closet E
(only through D — the clear went room by room to the deepest room) · both insurgents down at the end · no round hits a civilian · no civilian hurt ·
realism: no Blue round hits a Blue man. `runFor` 400 (the model's last insurgent falls at ~268 s with six men). ⭐ `2026-12-26` — the key is the editor's save after 29.9: its `TerrainObjects` locks back / north / south, as the model's file does.

**Result: PASS 7/7** (`2026-12-26`, doors locked) — ClearBuilding 0.25 s; the foothold 8.75 s; closet E 130 s; both insurgents down at 400 s; no civilian hit or hurt; no friendly fire. *(`2026-12-25`, doors closed: 7/7, foothold 8.5 s, closet E 125.75 s.)*
